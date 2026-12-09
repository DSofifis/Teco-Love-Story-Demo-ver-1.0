using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;
using System.Collections.Generic;

namespace TecoLoveStory.Audio
{
    // Applies preferences to runtime instances without modifying Dani's scene or prefab assets.
    public static class StorySettingsBridge
    {
        private static readonly Dictionary<AudioSource, float> BaseVolumes = new Dictionary<AudioSource, float>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Apply;
            SceneManager.sceneLoaded += Apply;
        }
        private static void Apply(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Historia") return;
            BaseVolumes.Clear();
            var audio = Object.FindFirstObjectByType<ControladorAudio>();
            if (audio != null)
            {
                RememberVolumes(audio.transform.Find("Musica"));
                RememberVolumes(audio.transform.Find("SFX"));
            }
            ApplyCurrent();
        }

        public static void ApplyCurrent()
        {
            foreach (var presenter in Object.FindObjectsByType<LinePresenter>(FindObjectsSortMode.None))
            {
                int speed = MenuPreferences.Speed == 0 ? 30 : MenuPreferences.Speed == 2 ? 110 : 60;
                presenter.lettersPerSecond = speed;
                if (presenter.Typewriter is LetterTypewriter typewriter) typewriter.CharactersPerSecond = speed;
            }
            var audio = Object.FindFirstObjectByType<ControladorAudio>();
            if (audio == null) return;
            ApplyVolumes(audio.transform.Find("Musica"), MenuPreferences.Music);
            ApplyVolumes(audio.transform.Find("SFX"), MenuPreferences.Effects);
        }
        private static void RememberVolumes(Transform root)
        {
            if (root == null) return;
            foreach (var source in root.GetComponentsInChildren<AudioSource>(true))
                BaseVolumes[source] = source.volume;
        }
        private static void ApplyVolumes(Transform root, float multiplier)
        {
            if (root == null) return;
            foreach (var source in root.GetComponentsInChildren<AudioSource>(true))
                if (BaseVolumes.TryGetValue(source, out var baseVolume))
                    source.volume = Mathf.Clamp01(baseVolume * multiplier);
        }
    }
}
