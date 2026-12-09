#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace TecoLoveStory.Save
{
    // Editor-only runtime walkthrough. It uses the real DialogueRunner and commands,
    // but skips presentation and marks the parking minigame as already completed.
    public sealed class ChapterFlowProbe : DialoguePresenterBase
    {
        private const string IsolationKey = "TecoLoveStory.IsolatedSaveTest";
        private static readonly string[] RouteNames = { "A", "B", "C", "D", "E", "F", "G" };
        private static int requestedRoute;
        private static bool previousIsolation;
        private static Queue<int>? routeQueue;
        private static bool routeQueueFailed;
        public static bool PreviewPhone { get; private set; }
        private readonly List<string> visited = new();
        private readonly List<string> backgrounds = new();
        private readonly HashSet<string> voicesObserved = new();
        private string currentNode = "";
        private int choices;
        private bool homeWithoutFalseBackground, bedroomVisible, musicObserved, rainObserved;

        [MenuItem("Teco Love Story/Probar Yarn ruta A")]
        public static void RunRouteA() => Run(0);

        [MenuItem("Teco Love Story/Probar Yarn ruta B")]
        public static void RunRouteB() => Run(1);
        [MenuItem("Teco Love Story/Probar Yarn ruta C persecución")]
        public static void RunRouteC() => Run(2);
        [MenuItem("Teco Love Story/Probar Yarn ruta D declinar número")]
        public static void RunRouteD() => Run(3);
        [MenuItem("Teco Love Story/Probar Yarn ruta E dar excusa")]
        public static void RunRouteE() => Run(4);
        [MenuItem("Teco Love Story/Probar Yarn ruta F ceder")]
        public static void RunRouteF() => Run(5);
        [MenuItem("Teco Love Story/Probar Yarn ruta G dos mensajes")]
        public static void RunRouteG() => Run(6);
        [MenuItem("Teco Love Story/Probar teléfono visual")]
        public static void RunPhonePreview()
        {
            PreviewPhone = true;
            Run(6);
        }
        [MenuItem("Teco Love Story/Probar Yarn todas las rutas")]
        public static void RunAll()
        {
            PreviewPhone = false;
            if (!Application.isPlaying)
            {
                Debug.LogError("TECO_CHAPTER_PROBE_REQUIRES_PLAY_MODE");
                return;
            }
            routeQueue = new Queue<int>(Enumerable.Range(0, RouteNames.Length));
            routeQueueFailed = false;
            RunNext();
        }

        private static void RunNext()
        {
            if (routeQueue == null) return;
            if (routeQueue.Count == 0)
            {
                Debug.Log(routeQueueFailed ? "TECO_CHAPTER_PROBE_ALL_FAILED" : "TECO_CHAPTER_PROBE_ALL_OK");
                routeQueue = null;
                return;
            }
            Run(routeQueue.Dequeue());
        }

        private static void Run(int route)
        {
            if (!Application.isPlaying)
            {
                Debug.LogError("TECO_CHAPTER_PROBE_REQUIRES_PLAY_MODE");
                return;
            }
            requestedRoute = route;
            previousIsolation = EditorPrefs.GetBool(IsolationKey, false);
            EditorPrefs.SetBool(IsolationKey, true);
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.LoadScene("Historia", LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (scene.name != "Historia")
            {
                EditorPrefs.SetBool(IsolationKey, previousIsolation);
                Debug.LogError("TECO_CHAPTER_PROBE_SCENE_MISSING");
                return;
            }
            var runner = FindAnyObjectByType<DialogueRunner>();
            if (runner == null)
            {
                EditorPrefs.SetBool(IsolationKey, previousIsolation);
                Debug.LogError("TECO_CHAPTER_PROBE_RUNNER_MISSING");
                return;
            }
            runner.autoStart = false;
            var host = new GameObject("TecoChapterFlowProbe");
            var probe = host.AddComponent<ChapterFlowProbe>();
            probe.Execute(runner, requestedRoute);
        }

        private async void Execute(DialogueRunner runner, int route)
        {
            try
            {
                await YarnTask.Yield();
                var save = FindAnyObjectByType<StorySaveBridge>();
                runner.DialoguePresenters = save == null
                    ? new List<DialoguePresenterBase?> { this }
                    : new List<DialoguePresenterBase?> { this, save };
                // This probe tests the chapter after the already-observed parking win.
                runner.VariableStorage.SetValue("$cocheEstacionado", true);
                runner.VariableStorage.SetValue("$tn", "María José");
                await runner.RunDialogue("Start");
                if (visited.LastOrDefault() != "Capitulo1_Final")
                    throw new InvalidOperationException("El diálogo terminó antes de Capitulo1_Final: " + string.Join(" -> ", visited));
                VerifyRoute(runner, route);
                Debug.Log($"TECO_VOICES_PROBE_OK route={RouteNames[route]} sources={string.Join(",", voicesObserved.OrderBy(value => value))}");
                Debug.Log($"TECO_CHAPTER_PROBE_OK route={RouteNames[route]} nodes={visited.Count} choices={choices} backgrounds={string.Join(" -> ", backgrounds)} path={string.Join(" -> ", visited)}");
            }
            catch (Exception error)
            {
                routeQueueFailed = true;
                Debug.LogError($"TECO_CHAPTER_PROBE_FAILED route={RouteNames[route]} node={currentNode} backgrounds={string.Join(" -> ", backgrounds)} error={error}");
            }
            finally
            {
                PreviewPhone = false;
                EditorPrefs.SetBool(IsolationKey, previousIsolation);
                Debug.Log("TECO_CHAPTER_PROBE_ISOLATED_SAVES_RESTORED " + previousIsolation);
                if (routeQueue != null) EditorApplication.delayCall += RunNext;
            }
        }

        public override YarnTask OnNodeEnter(string nodeName, CancellationToken token = default)
        {
            currentNode = nodeName;
            visited.Add(nodeName);
            return YarnTask.CompletedTask;
        }

        private void Update()
        {
            // Short cues can finish during Yarn waits before the next line is presented.
            var audio = FindAnyObjectByType<ControladorAudio>();
            if (audio == null) return;
            foreach (var source in audio.GetComponentsInChildren<AudioSource>(true))
                if (source.name.StartsWith("char_") && source.isPlaying && source.clip != null &&
                    source.clip.length > 0 && source.volume > 0 && !source.mute)
                    voicesObserved.Add(source.name);
        }

        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            var text = line.TextWithoutCharacterName.Text;
            if (text.IndexOf("MINIJUEGO DE SERVIR CAFÉ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("NombreProvicional", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new InvalidOperationException("Marcador o nombre provisional visible: " + text);
            var scenes = FindAnyObjectByType<ControladorEscenas>();
            if (scenes != null)
            {
                scenes.CaptureVisualState(out var id, out var visible, out _, out _);
                if (visible && !string.IsNullOrEmpty(id) && backgrounds.LastOrDefault() != id)
                    backgrounds.Add(id);
                if (text.Contains("Cuando por fin estoy en casa"))
                    homeWithoutFalseBackground = !visible;
                if (text.Contains("Después de prepararme para dormir"))
                    bedroomVisible = visible && id == "Cuarto";
            }
            var audio = FindAnyObjectByType<ControladorAudio>();
            if (audio != null)
            {
                foreach (var source in audio.GetComponentsInChildren<AudioSource>(true))
                {
                    if (source.name.StartsWith("char_") && source.isPlaying && source.clip != null &&
                        source.clip.length > 0 && source.volume > 0 && !source.mute)
                        voicesObserved.Add(source.name);
                    if (source.name == "ES_Sunflowers - Megan Wofford" && source.isPlaying) musicObserved = true;
                    if (source.name.StartsWith("ES_Rain, Water") && source.isPlaying) rainObserved = true;
                }
            }
            return YarnTask.CompletedTask;
        }

        private void VerifyRoute(DialogueRunner runner, int route)
        {
            foreach (var voice in new[] { "char_tn_gasp_01", "char_azrael_sigh_01", "char_marcos_surprised_01",
                route == 1 ? "char_valentino_sad_sigh_01" : "char_valentino_laugh_warm_01" })
                if (!voicesObserved.Contains(voice))
                    throw new InvalidOperationException("No se observó reproducción vocal con volumen: " + voice);
            var expected = route == 1
                ? new[] { "Auditorio2", "Auditorio1", "Cafeteria1", "Enfermeria" }
                : route == 2
                    ? new[] { "Auditorio2", "Cafeteria1", "Explanada", "Cafeteria2", "BanoHombres2", "Cafeteria1", "Explanada", "Enfermeria", "Auditorio2" }
                    : new[] { "Auditorio2", "Cafeteria1", "Explanada", "Enfermeria", "Auditorio2" };
            int next = 0;
            foreach (var background in backgrounds)
                if (next < expected.Length && background == expected[next]) next++;
            if (next != expected.Length)
                throw new InvalidOperationException("Faltó la secuencia de fondos: " + string.Join(" -> ", expected));
            if (!homeWithoutFalseBackground || !bedroomVisible)
                throw new InvalidOperationException("El cierre no mantuvo negro en la sala pendiente o no mostró Cuarto.");
            if (!musicObserved || !rainObserved)
                throw new InvalidOperationException("Música o lluvia no observada en AudioSource durante el recorrido.");
            runner.VariableStorage.TryGetValue<bool>("$valentinoAbrigo", out var abrigo);
            runner.VariableStorage.TryGetValue<bool>("$tnTieneNumeroDeValentino", out var valentino);
            runner.VariableStorage.TryGetValue<bool>("$tnBano", out var bano);
            runner.VariableStorage.TryGetValue<bool>("$marcosTieneNumeroDeTn", out var marcosIncoming);
            runner.VariableStorage.TryGetValue<bool>("$tnTieneNumeroDeMarcos", out var marcosOutgoing);
            if (abrigo != (route != 1) || valentino != (route == 0 || route == 6) || bano != (route == 2) ||
                marcosIncoming != (route == 2 || route == 3 || route == 5 || route == 6) ||
                marcosOutgoing != (route == 0 || route == 1 || route == 4))
                throw new InvalidOperationException("Las variables de abrigo/contactos/persecución no coinciden con la ruta.");
            runner.VariableStorage.TryGetValue<string>("$tn", out var name);
            if (name != "María José") throw new InvalidOperationException("No persistió el nombre del probe.");
            var phone = StorySaveBridge.ComposePhoneMessages(valentino, marcosIncoming, marcosOutgoing, name);
            if (phone.Contains("VALENTINO") != valentino || phone.Contains("MARCOS") != (marcosIncoming || marcosOutgoing) ||
                phone.Contains("T/N"))
                throw new InvalidOperationException("Mensajes del teléfono incompatibles con los contactos.");
        }

        public override YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] options, LineCancellationToken token)
        {
            int target = 0;
            if ((requestedRoute == 2 || requestedRoute == 3 || requestedRoute == 5 || requestedRoute == 6) &&
                currentNode == "EquipoConMarcos") target = 1;
            if ((requestedRoute == 1 || requestedRoute == 2 || requestedRoute == 5) &&
                currentNode == "PrimerEncuentroValentino") target = 1;
            if (currentNode == "Valentino_Reclamarle")
                target = requestedRoute == 1 ? 2 : requestedRoute == 2 ? 1 : 0;
            if (currentNode == "Valentino_NoPasaNada")
                target = requestedRoute == 3 ? 1 : requestedRoute == 4 ? 2 : 0;
            var selected = target < options.Length && options[target].IsAvailable
                ? options[target] : options.FirstOrDefault(option => option.IsAvailable);
            if (selected == null)
                throw new InvalidOperationException("Sin opción disponible en " + currentNode);
            choices++;
            return YarnTask<DialogueOption?>.FromResult(selected);
        }
    }
}
#endif
