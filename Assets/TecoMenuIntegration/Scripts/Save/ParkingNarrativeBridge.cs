using System;
using System.Collections.Generic;
using ParkingChaos;
using TecoLoveStory.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace TecoLoveStory.Save
{
    // Attached to Historia's existing save root; no second DialogueRunner is created.
    public sealed class ParkingNarrativeBridge : MonoBehaviour
    {
        private const string ParkingScene = "Gameplay";
        private DialogueRunner runner;
        private readonly List<(Behaviour component, bool enabled)> visuals = new();
        private readonly List<(Renderer component, bool enabled)> renderers = new();
        private readonly List<AudioSource> pausedSources = new();
        private float previousVolume;
        private float previousTimeScale;
        public static bool IsActive { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => IsActive = false;

        public void Initialize(DialogueRunner dialogueRunner) => runner = dialogueRunner;

        public async YarnTask PlayParkingMinigame()
        {
            if (IsActive || runner == null) throw new InvalidOperationException("Parking Chaos ya está activo o falta el diálogo.");
            if (runner.VariableStorage.TryGetValue<bool>("$cocheEstacionado", out var alreadyParked) && alreadyParked)
                return;
            if (!Application.CanStreamedLevelBeLoaded(ParkingScene))
                throw new InvalidOperationException("Parking Chaos no está en la lista de escenas del build.");

            IsActive = true;
            previousVolume = AudioListener.volume;
            previousTimeScale = Time.timeScale;
            var parking = default(Scene);
            var won = false;
            try
            {
                HideNarrative();
                var loading = SceneManager.LoadSceneAsync(ParkingScene, LoadSceneMode.Additive);
                if (loading == null) throw new InvalidOperationException("No se pudo cargar Parking Chaos.");
                while (!loading.isDone) await YarnTask.Yield();
                parking = SceneManager.GetSceneByName(ParkingScene);
                if (!parking.IsValid() || !parking.isLoaded) throw new InvalidOperationException("Parking Chaos no quedó cargado.");
                var manager = FindManager(parking);
                if (manager == null) throw new InvalidOperationException("Falta GameManager en Parking Chaos.");
                manager.SetHostVolume(Mathf.Min(MenuPreferences.Music, MenuPreferences.Effects));
                bool completed = manager.IsCompleted;
                void OnCompleted() => completed = true;
                manager.Completed += OnCompleted;
                try
                {
                    while (!completed)
                    {
                        if (manager == null) throw new InvalidOperationException("Parking Chaos se cerró sin completar la partida.");
                        await YarnTask.Yield();
                    }
                }
                finally { if (manager != null) manager.Completed -= OnCompleted; }

                runner.VariableStorage.SetValue("$cocheEstacionado", true);
                won = true;
            }
            finally
            {
                Time.timeScale = 1f;
                if (parking.IsValid() && parking.isLoaded)
                {
                    var unloading = SceneManager.UnloadSceneAsync(parking);
                    if (unloading != null) while (!unloading.isDone) await YarnTask.Yield();
                }
                Time.timeScale = previousTimeScale;
                AudioListener.volume = previousVolume;
                RestoreNarrative();
                IsActive = false;
            }
            if (won)
            {
                var record = StorySaveSystem.Capture("LlegandoAUni", runner.VariableStorage);
                if (!StorySaveSystem.WriteAuto(record))
                    Debug.LogError("Parking Chaos terminó, pero no se pudo guardar el avance automático.");
            }
        }

        private void HideNarrative()
        {
            var story = gameObject.scene;
            foreach (var root in story.GetRootGameObjects())
            {
                foreach (var camera in root.GetComponentsInChildren<Camera>(true)) Disable(camera);
                foreach (var listener in root.GetComponentsInChildren<AudioListener>(true)) Disable(listener);
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true)) Disable(canvas);
                foreach (var advancer in root.GetComponentsInChildren<LineAdvancer>(true)) Disable(advancer);
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    renderers.Add((renderer, renderer.enabled));
                    renderer.enabled = false;
                }
                foreach (var source in root.GetComponentsInChildren<AudioSource>(true))
                    if (source.isPlaying) { source.Pause(); pausedSources.Add(source); }
            }
        }

        private void Disable(Behaviour component)
        {
            visuals.Add((component, component.enabled));
            component.enabled = false;
        }

        private void RestoreNarrative()
        {
            foreach (var state in visuals)
                if (state.component != null) state.component.enabled = state.enabled;
            visuals.Clear();
            foreach (var state in renderers)
                if (state.component != null) state.component.enabled = state.enabled;
            renderers.Clear();
            foreach (var source in pausedSources)
                if (source != null) source.UnPause();
            pausedSources.Clear();
        }

        private static GameManager FindManager(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var manager = root.GetComponentInChildren<GameManager>(true);
                if (manager != null) return manager;
            }
            return null;
        }
    }
}
