using UnityEditor;
using UnityEngine;

namespace TecoLoveStory.Editor
{
    public static class IsolatedSaveTest
    {
        private const string Key = "TecoLoveStory.IsolatedSaveTest";

        [MenuItem("Teco Love Story/Pruebas con partidas aisladas")]
        private static void Toggle()
        {
            var enabled = !EditorPrefs.GetBool(Key, false);
            EditorPrefs.SetBool(Key, enabled);
            Menu.SetChecked("Teco Love Story/Pruebas con partidas aisladas", enabled);
            Debug.Log("TECO_ISOLATED_SAVES " + (enabled ? "ON" : "OFF"));
        }

        [MenuItem("Teco Love Story/Pruebas con partidas aisladas", true)]
        private static bool Validate()
        {
            Menu.SetChecked("Teco Love Story/Pruebas con partidas aisladas", EditorPrefs.GetBool(Key, false));
            return true;
        }
    }
}
