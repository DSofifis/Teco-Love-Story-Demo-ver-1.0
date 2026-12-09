using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TecoLoveStory.Audio;
using TecoLoveStory.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TecoLoveStory.Editor
{
    public static class MenuIntegrationBuilder
    {
        private const string ScenePath = "Assets/TecoMenuIntegration/Scenes/01_MainMenu.unity";
        private const string ProfilePath = "Assets/TecoMenuIntegration/ScriptableObjects/UIAudioProfile.asset";
        private const string MusicPath = "Assets/TecoMenuIntegration/Audio/unlocking_the_moonOGG.ogg";
        private const string StoryPath = "Assets/Escenas/Historia.unity";
        private const string ParkingPath = "Assets/ParkingChaos/Scenes/Gameplay.unity";

        [MenuItem("Teco Love Story/Integrar menú en copia de Dani")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var menu = roots.SelectMany(r => r.GetComponentsInChildren<MenuUI>(true)).FirstOrDefault();
            if (menu == null) throw new InvalidOperationException("MenuUI is missing from imported scene.");
            var profile = AssetDatabase.LoadAssetAtPath<UIAudioProfile>(ProfilePath);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            if (profile == null || clip == null) throw new InvalidOperationException("Menu audio profile or music clip was not imported.");

            var audioRoot = roots.FirstOrDefault(r => r.name == "TecoMenuAudio");
            if (audioRoot == null) audioRoot = new GameObject("TecoMenuAudio");
            var musicObject = Child(audioRoot.transform, "Music");
            var musicSource = musicObject.GetComponent<AudioSource>();
            if (musicSource == null) musicSource = musicObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false; musicSource.loop = true; musicSource.spatialBlend = 0f;
            var music = musicObject.GetComponent<MenuMusicController>();
            if (music == null) music = musicObject.AddComponent<MenuMusicController>();
            SetReference(music, "clip", clip);

            var effectsObject = Child(audioRoot.transform, "UIEffects");
            var effectsSource = effectsObject.GetComponent<AudioSource>();
            if (effectsSource == null) effectsSource = effectsObject.AddComponent<AudioSource>();
            effectsSource.playOnAwake = false; effectsSource.spatialBlend = 0f;
            var effects = effectsObject.GetComponent<UIAudioManager>();
            if (effects == null) effects = effectsObject.AddComponent<UIAudioManager>();
            SetReference(effects, "profile", profile);
            SetReference(effects, "source", effectsSource);

            foreach (var button in roots.SelectMany(r => r.GetComponentsInChildren<Button>(true)))
                if (button.name == "ContinueButton" || button.name == "LoadButton") button.interactable = false;

            int missing = roots.Sum(CountMissingScripts);
            if (missing != 0) throw new InvalidOperationException($"Imported menu has {missing} missing scripts.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"TECO_MENU_INTEGRATION_OK scene={ScenePath} audioProfile={ProfilePath} music={MusicPath} missingScripts={missing}");
        }

        [MenuItem("Teco Love Story/Configurar escenas de compilación")]
        public static void ConfigureBuildScenes()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(StoryPath) == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(ParkingPath) == null)
                throw new InvalidOperationException("Menu, Historia or Parking scene is missing.");

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var story = scenes.FirstOrDefault(scene => scene.path == StoryPath);
            if (story == null || !story.enabled)
                throw new InvalidOperationException("Historia must remain an enabled build scene.");
            scenes.RemoveAll(scene => scene.path == ScenePath || scene.path == StoryPath || scene.path == ParkingPath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            scenes.Insert(1, new EditorBuildSettingsScene(StoryPath, true));
            scenes.Insert(2, new EditorBuildSettingsScene(ParkingPath, true));

            EditorBuildSettings.scenes = scenes.ToArray();
            var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (enabled.Length != 3 || enabled[0] != ScenePath || enabled[1] != StoryPath || enabled[2] != ParkingPath)
                throw new InvalidOperationException("Unexpected enabled scene order after configuration.");
            Debug.Log("TECO_BUILD_SCENES_OK menu=0 Historia=1 Parking=2 SampleScene=disabled");
        }

        [MenuItem("Teco Love Story/Compilar prueba Windows")]
        public static void BuildSmoke()
        {
            var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (enabled.Length != 3 || enabled[0] != ScenePath || enabled[1] != StoryPath || enabled[2] != ParkingPath)
                throw new InvalidOperationException("Build scenes must be menu, Historia, Parking.");

            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../MigrationEvidence/BuildSmoke/TecoLoveStory.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = enabled,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Build failed: {report.summary.result} errors={report.summary.totalErrors}");
            Debug.Log($"TECO_BUILD_SMOKE_OK output={output} scenes={string.Join(",", enabled)} bytes={report.summary.totalSize}");
        }

        private static GameObject Child(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null) return child.gameObject;
            var result = new GameObject(name);
            result.transform.SetParent(parent, false);
            return result;
        }
        private static void SetReference(UnityEngine.Object target, string name, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(name);
            if (property == null) throw new InvalidOperationException($"Serialized field {name} missing on {target.GetType().Name}");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static int CountMissingScripts(GameObject root)
        {
            int count = 0;
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                count += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
            return count;
        }
    }
}
