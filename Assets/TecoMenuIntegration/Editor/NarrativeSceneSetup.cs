using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TecoLoveStory.Editor
{
    public static class NarrativeSceneSetup
    {
        private const string ScenePath = "Assets/Escenas/Historia.unity";
        private const string AzraelPath = "Assets/Cinematicas/ID_Azrael.PNG";

        [MenuItem("Teco Love Story/Preparar renderizado narrativo")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Sal de Play Mode antes de guardar la escena narrativa.");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var character = Find(scene, "PersonajeActual");
            var characterRenderer = character.GetComponent<SpriteRenderer>();
            if (characterRenderer == null) throw new InvalidOperationException("PersonajeActual no tiene SpriteRenderer.");

            var cinematic = FindOptional(scene, "CinematicaActual");
            if (cinematic == null)
            {
                var group = Find(scene, "03 - Cinematicas");
                cinematic = new GameObject("CinematicaActual");
                cinematic.transform.SetParent(group.transform, false);
                cinematic.transform.localPosition = Vector3.zero;
            }

            var cinematicRenderer = cinematic.GetComponent<SpriteRenderer>();
            if (cinematicRenderer == null) cinematicRenderer = cinematic.AddComponent<SpriteRenderer>();
            if (cinematicRenderer.sprite == null)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AzraelPath);
                if (sprite == null) throw new InvalidOperationException("ID_Azrael.PNG no está importado como Sprite.");
                cinematicRenderer.sprite = sprite;
            }

            var controller = Find(scene, "ControladordeEscenas").GetComponent<ControladorEscenas>();
            if (controller == null) throw new InvalidOperationException("Falta ControladorEscenas.");
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("iamgenRenderer").objectReferenceValue = cinematicRenderer;
            var catalog = serialized.FindProperty("imagenes");
            if (catalog.arraySize == 0)
            {
                catalog.arraySize = 1;
                catalog.GetArrayElementAtIndex(0).FindPropertyRelative("cinematicId").stringValue = "ID_Azrael";
                catalog.GetArrayElementAtIndex(0).FindPropertyRelative("imagen").objectReferenceValue = cinematicRenderer.sprite;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            character.SetActive(true);
            cinematic.SetActive(true);
            characterRenderer.enabled = false;
            cinematicRenderer.enabled = false;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar Historia.");
            Debug.Log($"TECO_NARRATIVE_RENDER_OK characterActive={character.activeSelf} characterVisible={characterRenderer.enabled} cinematicActive={cinematic.activeSelf} cinematicVisible={cinematicRenderer.enabled} cinematicSprite={cinematicRenderer.sprite.name}");
        }

        private static GameObject Find(UnityEngine.SceneManagement.Scene scene, string name) =>
            FindOptional(scene, name) ?? throw new InvalidOperationException("Falta el objeto " + name);

        private static GameObject FindOptional(UnityEngine.SceneManagement.Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var match = FindRecursive(root.transform, name);
                if (match != null) return match.gameObject;
            }
            return null;
        }

        private static Transform FindRecursive(Transform current, string name)
        {
            if (current.name == name) return current;
            foreach (Transform child in current)
            {
                var found = FindRecursive(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
