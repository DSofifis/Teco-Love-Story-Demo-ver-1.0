using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TecoLoveStory.Audio;

namespace TecoLoveStory.Editor
{
    public static class StoryUIImporter
    {
        private const string Source = "Assets/TecoMenuIntegration/Editor/SourceStoryUI.unity";
        private const string Output = "Assets/TecoMenuIntegration/Resources/TecoStoryUI.prefab";

        [MenuItem("Teco Love Story/Importar interfaz original de pausa")]
        public static void Import()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Source) == null)
                throw new InvalidOperationException("Falta la copia temporal de la escena original de UI.");
            var scene = EditorSceneManager.OpenScene(Source, OpenSceneMode.Additive);
            GameObject clone = null;
            try
            {
                GameObject canvas = null;
                foreach (var root in scene.GetRootGameObjects())
                    if (root.name == "StoryCanvas") canvas = root;
                if (canvas == null) throw new InvalidOperationException("StoryCanvas no se encontró en la escena fuente.");
                clone = UnityEngine.Object.Instantiate(canvas);
                clone.name = "TecoStoryUI";
                foreach (var name in new[] { "StoryBackground", "CharacterSprite", "DialogueBox", "OptionsPanel" })
                {
                    var child = clone.transform.Find(name);
                    if (child == null) throw new InvalidOperationException("Falta el elemento original " + name);
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
                foreach (var transform in clone.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
                foreach (var button in clone.GetComponentsInChildren<Button>(true))
                    button.onClick = new Button.ButtonClickedEvent();
                var canvasComponent = clone.GetComponent<Canvas>();
                canvasComponent.sortingOrder = 200;
                var audioProfile = AssetDatabase.LoadAssetAtPath<UIAudioProfile>(
                    "Assets/TecoMenuIntegration/ScriptableObjects/UIAudioProfile.asset");
                if (audioProfile == null) throw new InvalidOperationException("Falta el perfil de audio de la interfaz.");
                var audioObject = new GameObject("TecoUIAudio", typeof(AudioSource), typeof(UIAudioManager));
                audioObject.transform.SetParent(clone.transform, false);
                var source = audioObject.GetComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                var serialized = new SerializedObject(audioObject.GetComponent<UIAudioManager>());
                serialized.FindProperty("profile").objectReferenceValue = audioProfile;
                serialized.FindProperty("source").objectReferenceValue = source;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (clone.transform.Find("HUD") == null || clone.transform.Find("PausePanel") == null ||
                    clone.transform.Find("StoryLoadPanel") == null || clone.transform.Find("StorySettingsPanel") == null)
                    throw new InvalidOperationException("Falta un panel de la interfaz original.");
                var prefab = PrefabUtility.SaveAsPrefabAsset(clone, Output);
                if (prefab == null) throw new InvalidOperationException("No se pudo crear el prefab de pausa.");
                Debug.Log("TECO_STORY_UI_IMPORTED " + Output);
            }
            finally
            {
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
