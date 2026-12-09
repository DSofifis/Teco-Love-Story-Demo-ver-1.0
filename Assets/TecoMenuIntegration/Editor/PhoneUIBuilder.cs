using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TecoLoveStory.Editor
{
    public static class PhoneUIBuilder
    {
        private const string Output = "Assets/TecoMenuIntegration/Resources/TecoPhoneUI.prefab";
        private const string SourceUI = "Assets/TecoMenuIntegration/Resources/TecoStoryUI.prefab";
        private const string Paper = "Assets/TecoMenuIntegration/Art/QuickSave/Recurso 41.png";
        private const string Icon = "Assets/TecoMenuIntegration/Art/Original/Texto y Botones/boton de celular.png";
        private const string Option = "Assets/TecoMenuIntegration/Art/Original/Texto y Botones/opcion.png";

        [MenuItem("Teco Love Story/Integrar teléfono del capítulo")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Sal de Play Mode antes de generar el teléfono.");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SourceUI);
            var paper = AssetDatabase.LoadAssetAtPath<Sprite>(Paper);
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon);
            var option = AssetDatabase.LoadAssetAtPath<Sprite>(Option);
            var font = source?.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault()?.font;
            if (source == null || paper == null || icon == null || option == null || font == null)
                throw new InvalidOperationException("Falta algún recurso visual original del teléfono.");

            var root = Rect("TecoPhoneUI", null, Vector2.zero, new Vector2(1920, 1080));
            var phoneButton = Rect("PhoneButton", root.transform, new Vector2(805, 210), new Vector2(125, 125));
            var phoneImage = phoneButton.AddComponent<Image>();
            phoneImage.sprite = icon;
            phoneImage.preserveAspect = true;
            phoneButton.AddComponent<Button>();
            Text("PhoneHint", root.transform, font, "Pulsa el teléfono", new Vector2(560, 210),
                new Vector2(350, 65), 33, new Color(0.42f, 0.13f, 0.19f), TextAlignmentOptions.MidlineRight);

            var contents = Rect("PhoneContents", root.transform, Vector2.zero, new Vector2(1920, 1080));
            contents.AddComponent<Image>().color = new Color(0.15f, 0.06f, 0.09f, 0.58f);
            var panel = Rect("PhonePaper", contents.transform, Vector2.zero, new Vector2(850, 820));
            panel.AddComponent<Image>().sprite = paper;
            Text("PhoneTitle", contents.transform, font, "MENSAJES", new Vector2(0, 315),
                new Vector2(730, 100), 60, new Color(0.42f, 0.13f, 0.19f), TextAlignmentOptions.Center);
            var messages = Text("PhoneMessages", contents.transform, font, string.Empty,
                new Vector2(0, 5), new Vector2(670, 550), 33,
                new Color(0.42f, 0.13f, 0.19f), TextAlignmentOptions.TopLeft);
            messages.overflowMode = TextOverflowModes.Ellipsis;

            var finish = Rect("PhoneFinish", contents.transform, new Vector2(0, -315), new Vector2(440, 100));
            var finishImage = finish.AddComponent<Image>();
            finishImage.sprite = option;
            finishImage.preserveAspect = false;
            finish.AddComponent<Button>();
            Text("Label", finish.transform, font, "Terminar capítulo", Vector2.zero,
                new Vector2(385, 75), 32, new Color(0.42f, 0.13f, 0.19f), TextAlignmentOptions.Center);
            contents.SetActive(false);
            root.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, Output);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("TECO_PHONE_UI_BUILT prefab=" + Output);
        }

        private static GameObject Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var result = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            if (parent != null) result.transform.SetParent(parent, false);
            var rect = result.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return result;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, string value,
            Vector2 position, Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            var obj = Rect(name, parent, position, size);
            var text = obj.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }
    }
}
