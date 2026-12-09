using System;
using System.Linq;
using TMPro;
using UnityEngine.TextCore.LowLevel;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TecoLoveStory.Editor
{
    public static class VisualRefresh
    {
        private const string Art = "Assets/TecoMenuIntegration/Art/QuickSave/";
        private const string Scene = "Assets/TecoMenuIntegration/Scenes/01_MainMenu.unity";
        private const string Prefab = "Assets/TecoMenuIntegration/Resources/TecoStoryUI.prefab";
        private const string Font = "Assets/TecoMenuIntegration/Fonts/Comfortaa SDF.asset";
        private const string SourceFont = "Assets/TextMesh Pro/Fonts/Comfortaa-VariableFont_wght.ttf";
        private const string Spanish = "¡¿ÁÉÍÓÚÜÑáéíóúüñ";

        [MenuItem("Teco Love Story/Actualizar gráficos y fuentes")]
        public static void Apply()
        {
            foreach (var name in new[] { "borrar.png", "Recurso 40.png", "Recurso 41.png", "titulo.png", "Mesa de trabajo 8.png" })
            {
                var path = Art + name;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("No se importó " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.spriteBorder = name == "Recurso 41.png" || name == "Mesa de trabajo 8.png"
                    ? new Vector4(35, 35, 35, 35) : new Vector4(22, 22, 22, 22);
                importer.SaveAndReimport();
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
            if (font == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFont);
                if (source == null) throw new InvalidOperationException("Falta Comfortaa: " + SourceFont);
                if (!AssetDatabase.IsValidFolder("Assets/TecoMenuIntegration/Fonts"))
                    AssetDatabase.CreateFolder("Assets/TecoMenuIntegration", "Fonts");
                font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
                if (font == null) throw new InvalidOperationException("No se pudo generar Comfortaa SDF");
                font.name = "Comfortaa SDF";
                font.material.name = "Comfortaa SDF Material";
                AssetDatabase.CreateAsset(font, Font);
                AssetDatabase.AddObjectToAsset(font.material, font);
                foreach (var atlas in font.atlasTextures)
                    if (atlas != null) { atlas.name = "Comfortaa SDF Atlas"; AssetDatabase.AddObjectToAsset(atlas, font); }
            }
            var repertoire = new string(Enumerable.Range(32, 95).Select(value => (char)value).ToArray()) + Spanish;
            if (!font.HasCharacters(repertoire))
            {
                font.TryAddCharacters(repertoire, out _);
                if (!font.HasCharacters(repertoire, out var missing))
                    throw new InvalidOperationException("Comfortaa no contiene estos caracteres: " + new string(missing.ToArray()));
            }
            EditorUtility.SetDirty(font);

            var cream = Sprite("borrar.png");
            var pink = Sprite("Recurso 40.png");
            var panel = Sprite("Recurso 41.png");
            var frame = Sprite("Mesa de trabajo 8.png");
            var title = Sprite("titulo.png");

            var opened = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            var sceneRoots = opened.GetRootGameObjects();
            int sceneTexts = FontTexts(sceneRoots, font);
            int sceneButtons = PaintButtons(sceneRoots, cream, pink, font, true);
            int scenePanels = PaintPanels(sceneRoots, panel, frame, title, true);
            EditorSceneManager.MarkSceneDirty(opened);
            EditorSceneManager.SaveScene(opened);

            var prefab = PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                int prefabTexts = FontTexts(new[] { prefab }, font);
                int prefabButtons = PaintButtons(new[] { prefab }, cream, pink, font, false);
                int prefabPanels = PaintPanels(new[] { prefab }, panel, frame, title, false);
                PrefabUtility.SaveAsPrefabAsset(prefab, Prefab);
                AssetDatabase.SaveAssets();
                Debug.Log($"TECO_VISUAL_REFRESH_OK sceneTexts={sceneTexts} prefabTexts={prefabTexts} sceneButtons={sceneButtons} prefabButtons={prefabButtons} scenePanels={scenePanels} prefabPanels={prefabPanels} font={font.name}");
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        private static Sprite Sprite(string name)
        {
            var result = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name);
            if (result == null) throw new InvalidOperationException("Falta sprite: " + name);
            return result;
        }

        private static int FontTexts(GameObject[] roots, TMP_FontAsset font)
        {
            int count = 0;
            foreach (var text in roots.SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true)))
            {
                text.font = font;
                text.fontSharedMaterial = font.material;
                if (text.text.IndexOf("checkpoint", StringComparison.OrdinalIgnoreCase) >= 0)
                    text.text = text.gameObject.name == "Label" ? "Guardar partida" : "";
                EditorUtility.SetDirty(text);
                count++;
            }
            return count;
        }

        private static int PaintButtons(GameObject[] roots, Sprite cream, Sprite pink, TMP_FontAsset font, bool menuScene)
        {
            int count = 0;
            foreach (var button in roots.SelectMany(root => root.GetComponentsInChildren<Button>(true)))
            {
                var name = button.name;
                if (!(name.EndsWith("Button", StringComparison.Ordinal) ||
                      name == "Save" || name == "Pause" || name == "Resume" ||
                      name == "Load" || name == "Settings" || name == "MainMenu" ||
                      name == "Yes" || name == "No")) continue;
                if (name == "SlowButton" || name == "NormalButton" || name == "FastButton" ||
                    name == "IllustrationsButton" || name == "CollectiblesButton") continue;
                if (menuScene)
                {
                    string label = name == "NewGameButton" ? "Nueva partida" :
                        name == "ContinueButton" ? "Continuar" :
                        name == "LoadButton" ? "Partidas guardadas" :
                        name == "GalleryButton" ? "Galería" :
                        name == "SettingsButton" ? "Configuración" :
                        name == "ExitButton" ? "Salir" : null;
                    if (label != null) EnsureLabel(button, label, font);
                }
                var visibleText = button.GetComponentsInChildren<TMP_Text>(true)
                    .Any(text => !string.IsNullOrWhiteSpace(text.text));
                if (!visibleText) continue;
                var image = button.image;
                if (image == null) continue;
                image.sprite = name == "NewGameButton" || name == "ContinueButton" ||
                    name == "Save" || name == "Yes" ? pink : cream;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
                EditorUtility.SetDirty(image);
                count++;
            }
            return count;
        }

        private static void EnsureLabel(Button button, string value, TMP_FontAsset font)
        {
            var existing = button.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                existing.text = value;
                existing.font = font;
                existing.fontSharedMaterial = font.material;
                existing.color = new Color(.38f, .09f, .15f, 1f);
                EditorUtility.SetDirty(existing);
                return;
            }
            var label = new GameObject("QuickSaveLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(button.transform, false);
            var rect = label.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var text = label.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = font;
            text.fontSharedMaterial = font.material;
            text.fontSize = 25;
            text.enableAutoSizing = true;
            text.fontSizeMin = 15;
            text.fontSizeMax = 25;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.38f, .09f, .15f, 1f);
            text.raycastTarget = false;
        }

        private static bool HasAncestor(Transform child, string name)
        {
            for (var current = child.parent; current != null; current = current.parent)
                if (current.name == name) return true;
            return false;
        }

        private static int PaintPanels(GameObject[] roots, Sprite panel, Sprite frame, Sprite title, bool menu)
        {
            int count = 0;
            foreach (var image in roots.SelectMany(root => root.GetComponentsInChildren<Image>(true)))
            {
                var name = image.gameObject.name;
                Sprite replacement = null;
                if (name == "Paper" && HasAncestor(image.transform, "ConfirmationDialog")) replacement = panel;
                else if (name == "Background" && image.transform.parent != null &&
                         (image.transform.parent.name == "StoryLoadPanel" || image.transform.parent.name == "PausePanel"))
                    replacement = panel;
                else if ((name == "Paper" || name == "SettingsPaper" || name == "CardPaper") &&
                         (HasAncestor(image.transform, "SaveSlotsPanel") || HasAncestor(image.transform, "SettingsPanel") ||
                          HasAncestor(image.transform, "PausePanel") || HasAncestor(image.transform, "StoryLoadPanel") ||
                          HasAncestor(image.transform, "StorySettingsPanel")))
                    replacement = panel;
                else if (name == "TitleBackground") replacement = title;
                if (replacement == null) continue;
                image.sprite = replacement;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
                EditorUtility.SetDirty(image);
                count++;
            }
            return count;
        }
    }
}
