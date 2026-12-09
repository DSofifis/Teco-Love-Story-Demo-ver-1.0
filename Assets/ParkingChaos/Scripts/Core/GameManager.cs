using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

namespace ParkingChaos
{
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] private bool menuScene;
        [SerializeField] private PlayerCarController player;
        [SerializeField] private ParkingSpot targetSpot;
        [SerializeField] private CountdownTimer timer;
        [SerializeField] private StressAudio sound;
        [SerializeField, Min(0.1f)] private float parkingHoldSeconds = 0.5f;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.7f;
        [SerializeField] private UnityEvent onCompleted;

        private bool started;
        private bool paused;
        private bool won;
        private float parkedFor;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle timerStyle;

        public bool IsCompleted => won;
        public event Action Completed;

        public void SetHostVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = masterVolume;
        }

        public void Configure(bool isMenu, PlayerCarController controlledCar, ParkingSpot goal,
            CountdownTimer clock, StressAudio audioSystem)
        {
            menuScene = isMenu;
            player = controlledCar;
            targetSpot = goal;
            timer = clock;
            sound = audioSystem;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            AudioListener.volume = masterVolume;
            if (menuScene) return;
            if (timer != null)
            {
                timer.ResetTimer();
                timer.ReachedZero += OnZero;
            }
            Begin();
        }

        private void OnDestroy()
        {
            if (timer != null) timer.ReachedZero -= OnZero;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (menuScene || !started || won) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                paused = !paused;
                Time.timeScale = paused ? 0f : 1f;
                if (player != null) player.SetDriving(!paused);
            }
            if (paused) return;
            if (timer != null && sound != null) sound.SetRemaining(timer.Remaining);
            parkedFor = targetSpot != null && targetSpot.Accepts(player) ? parkedFor + Time.deltaTime : 0f;
            if (parkedFor >= parkingHoldSeconds) Win();
        }

        private void OnZero()
        {
            if (sound != null) sound.AtZero();
        }

        private void Begin()
        {
            if (started) return;
            started = true;
            paused = false;
            parkedFor = 0f;
            Time.timeScale = 1f;
            if (player != null) player.SetDriving(true);
            if (timer != null) timer.StartTimer();
            if (sound != null) sound.Begin();
        }

        private void Win()
        {
            if (won) return;
            won = true;
            if (targetSpot != null) targetSpot.MarkPlayerParked();
            if (timer != null) timer.StopTimer();
            if (sound != null) sound.StopAll();
            if (player != null) player.SetDriving(false);
            Time.timeScale = 0f;
            onCompleted?.Invoke();
            Completed?.Invoke();
        }

        private void Load(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }

        private static string Clock(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return string.Format("{0:00}:{1:00}", total / 60, total % 60);
        }

        private void OnGUI()
        {
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(Screen.width / 1024f, Screen.height / 608f, 1f));
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                titleStyle.normal.textColor = new Color(1f, 0.93f, 0.65f);
                bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 23, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                bodyStyle.normal.textColor = Color.white;
                timerStyle = new GUIStyle(GUI.skin.label) { fontSize = 38, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            if (menuScene)
            {
                Panel("PARKING CHAOS", "Encuentra el único cajón libre.", "Jugar", () => Load("Gameplay"));
                return;
            }

            DrawPanel(new Rect(426, 8, 172, 58));
            timerStyle.normal.textColor = timer != null && timer.Remaining <= 10f && timer.Remaining > 0f
                ? new Color(1f, 0.25f, 0.25f) : Color.white;
            GUI.Label(new Rect(434, 10, 156, 52), Clock(timer == null ? 60f : timer.Remaining), timerStyle);

            if (won)
                Panel("COMPLETADO", "Encontraste el cajón libre.", "Volver a jugar", () => Load("Gameplay"));
            else if (!started)
                Panel("PARKING CHAOS", "Tienes 60 segundos para estacionarte.\nWASD o flechas: conducir · Espacio: claxon · Esc: pausa", "Comenzar", Begin);
            else if (paused)
                Panel("PAUSA", "El tiempo y el tráfico están detenidos.", "Continuar", () =>
                {
                    paused = false;
                    Time.timeScale = 1f;
                    if (player != null) player.SetDriving(true);
                });
        }

        private void Panel(string title, string message, string button, System.Action action)
        {
            DrawPanel(new Rect(192, 129, 640, 350));
            GUI.Label(new Rect(222, 155, 580, 60), title, titleStyle);
            GUI.Label(new Rect(232, 226, 560, 96), message, bodyStyle);
            if (GUI.Button(new Rect(392, 337, 240, 46), button)) action();
            if (menuScene)
            {
                if (GUI.Button(new Rect(392, 394, 240, 40), "Salir")) Application.Quit();
            }
            float volume = GUI.HorizontalSlider(new Rect(423, 453, 178, 16), masterVolume, 0f, 1f);
            if (!Mathf.Approximately(volume, masterVolume))
            {
                masterVolume = volume;
                AudioListener.volume = volume;
            }
            GUI.Label(new Rect(430, 433, 164, 24), "Volumen", bodyStyle);
        }

        private static void DrawPanel(Rect area)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0.025f, 0.035f, 0.07f, 0.94f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
