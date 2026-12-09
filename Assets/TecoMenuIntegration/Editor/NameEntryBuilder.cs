using System;
using System.Linq;
using TMPro;
using TecoLoveStory.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TecoLoveStory.Editor
{
    public static class NameEntryBuilder
    {
        private const string ScenePath = "Assets/TecoMenuIntegration/Scenes/01_MainMenu.unity";
        private const string LabelPath = "Assets/TecoMenuIntegration/Art/Original/Texto y Botones/nombres.png";

        [MenuItem("Teco Love Story/Integrar pantalla de nombre")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Sal de Play Mode antes de modificar el menú.");

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(LabelPath);
            if (sprite == null) throw new InvalidOperationException("Falta el arte original nombres.png.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var menu = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MenuUI>(true)).FirstOrDefault();
            if (menu == null) throw new InvalidOperationException("Falta MenuUI en la escena de menú.");

            var confirmation = menu.transform.Find("ConfirmationDialog");
            if (confirmation == null)
                confirmation = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .FirstOrDefault(item => item.name == "ConfirmationDialog");
            if (confirmation == null) throw new InvalidOperationException("Falta el cuadro original de confirmación.");

            var old = confirmation.parent.Find("NameEntryPanel");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var panel = UnityEngine.Object.Instantiate(confirmation.gameObject, confirmation.parent, false);
            panel.name = "NameEntryPanel";
            panel.transform.SetAsLastSibling();

            var paper = Require<RectTransform>(panel.transform, "Paper");
            paper.sizeDelta = new Vector2(900, 520);
            var question = Require<TMP_Text>(panel.transform, "Question");
            question.text = "¿Cómo te llamas?";
            question.rectTransform.anchoredPosition = new Vector2(0, 145);
            question.rectTransform.sizeDelta = new Vector2(760, 95);
            question.fontSize = 49;

            var yes = Require<Button>(panel.transform, "Yes");
            var no = Require<Button>(panel.transform, "No");
            yes.onClick = new Button.ButtonClickedEvent();
            no.onClick = new Button.ButtonClickedEvent();
            yes.GetComponentInChildren<TMP_Text>(true).text = "Continuar";
            no.GetComponentInChildren<TMP_Text>(true).text = "Volver";
            yes.GetComponent<RectTransform>().anchoredPosition = new Vector2(-180, -150);
            no.GetComponent<RectTransform>().anchoredPosition = new Vector2(180, -150);

            var entryObject = new GameObject("NameInput", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(TMP_InputField));
            entryObject.transform.SetParent(panel.transform, false);
            var entryRect = (RectTransform)entryObject.transform;
            entryRect.anchoredPosition = new Vector2(0, 10);
            entryRect.sizeDelta = new Vector2(650, 150);
            var image = entryObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = false;
            image.raycastTarget = true;

            var inputText = TextChild(entryRect, "InputText", question, new Color(0.38f, 0.11f, 0.16f));
            inputText.text = string.Empty;
            var placeholder = TextChild(entryRect, "Placeholder", question,
                new Color(0.38f, 0.11f, 0.16f, 0.55f));
            placeholder.text = "Escribe tu nombre";
            var input = entryObject.GetComponent<TMP_InputField>();
            input.textViewport = entryRect;
            input.textComponent = inputText;
            input.placeholder = placeholder;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.characterLimit = 32;
            input.caretColor = new Color(0.38f, 0.11f, 0.16f);
            input.selectionColor = new Color(0.87f, 0.55f, 0.62f, 0.5f);

            var serialized = new SerializedObject(menu);
            Set(serialized, "namePanel", panel);
            Set(serialized, "nameInput", input);
            Set(serialized, "confirmNameButton", yes);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar el menú.");
            Debug.Log("TECO_NAME_ENTRY_BUILT scene=" + ScenePath);
        }

        private static T Require<T>(Transform parent, string child) where T : Component
        {
            var target = parent.Find(child);
            if (target == null || !target.TryGetComponent<T>(out var component))
                throw new InvalidOperationException("Falta " + child + " en el cuadro original.");
            return component;
        }

        private static TextMeshProUGUI TextChild(RectTransform parent, string name, TMP_Text source, Color color)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            child.transform.SetParent(parent, false);
            var rect = (RectTransform)child.transform;
            rect.anchorMin = new Vector2(0, 0);
            rect.anchorMax = new Vector2(1, 1);
            rect.offsetMin = new Vector2(55, 18);
            rect.offsetMax = new Vector2(-55, -18);
            var text = child.GetComponent<TextMeshProUGUI>();
            text.font = source.font;
            text.fontSize = 38;
            text.color = color;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            return text;
        }

        private static void Set(SerializedObject objectToEdit, string field, UnityEngine.Object value)
        {
            var property = objectToEdit.FindProperty(field);
            if (property == null) throw new InvalidOperationException("Falta el campo " + field + " de MenuUI.");
            property.objectReferenceValue = value;
        }
    }
}
