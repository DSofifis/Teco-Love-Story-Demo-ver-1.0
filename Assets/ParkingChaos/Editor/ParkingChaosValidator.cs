using System;
using System.IO;
using System.Linq;
using ParkingChaos;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ParkingChaos.Editor
{
    public static class ParkingChaosValidator
    {
        private const string ScenePath = "Assets/ParkingChaos/Scenes/Gameplay.unity";
        private const string ReportPath = "Documentacion/VERIFICACION_UNITY.md";
        private const string PreviewPath = "Documentacion/Previews/Gameplay.png";

        [InitializeOnLoadMethod]
        private static void ScheduleFirstValidation()
        {
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(ScenePath) && !File.Exists(ReportPath) && !EditorApplication.isPlayingOrWillChangePlaymode)
                    ValidateScene();
            };
        }

        [MenuItem("Parking Chaos/Verificar escena Gameplay")]
        public static void ValidateScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException("No se pudo abrir Gameplay.unity");
            var spots = UnityEngine.Object.FindObjectsByType<ParkingSpot>();
            var moving = UnityEngine.Object.FindObjectsByType<NPCVehicleController>();
            var players = UnityEngine.Object.FindObjectsByType<PlayerCarController>();
            var timers = UnityEngine.Object.FindObjectsByType<CountdownTimer>();
            var audio = UnityEngine.Object.FindObjectsByType<StressAudio>();
            var managers = UnityEngine.Object.FindObjectsByType<GameManager>();
            var cameras = UnityEngine.Object.FindObjectsByType<Camera>();
            int occupied = spots.Count(x => x.State == ParkingSpot.Occupancy.Occupied);
            int available = spots.Count(x => x.State == ParkingSpot.Occupancy.AvailableForPlayer);
            bool target61 = spots.Any(x => x.SlotId == 61 && x.State == ParkingSpot.Occupancy.AvailableForPlayer);
            bool pinkPlayer = players.Length == 1 && AssetDatabase.GetAssetPath(
                players[0].GetComponentInChildren<SpriteRenderer>()?.sprite).Contains("/compacto_rosa/");
            bool pinkNpc = moving.Any(x => AssetDatabase.GetAssetPath(
                x.GetComponentInChildren<SpriteRenderer>()?.sprite).Contains("/compacto_rosa/"));
            bool correct = spots.Length == 64 && occupied == 63 && available == 1 && target61
                && moving.Length == 12 && players.Length == 1 && timers.Length == 1
                && audio.Length == 1 && managers.Length == 1 && cameras.Length == 1 && pinkPlayer && !pinkNpc;
            string previewResult;
            try { CaptureCamera(cameras.FirstOrDefault()); previewResult = PreviewPath; }
            catch (Exception exception) { previewResult = "Error: " + exception.Message; correct = false; }
            Directory.CreateDirectory("Documentacion");
            string report = "# Verificación de escena en Unity\n\n"
                + "Fecha: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " (hora local del equipo).\n"
                + "Editor: " + Application.unityVersion + ". Escena abierta: " + scene.path + ".\n\n"
                + "| Comprobación | Resultado |\n| --- | --- |\n"
                + "| Cajones | " + spots.Length + " |\n"
                + "| Ocupados inicialmente | " + occupied + " |\n"
                + "| Disponibles para jugadora | " + available + " |\n"
                + "| Meta 61 disponible | " + target61 + " |\n"
                + "| NPC móviles | " + moving.Length + " |\n"
                + "| Automóviles controlables | " + players.Length + " |\n"
                + "| Un temporizador/audio/manager/cámara | " + timers.Length + "/" + audio.Length + "/" + managers.Length + "/" + cameras.Length + " |\n"
                + "| Sprite rosa exclusivo de la protagonista | " + (pinkPlayer && !pinkNpc) + " |\n"
                + "| Captura de cámara | " + previewResult + " |\n\n"
                + "Resultado estructural: **" + (correct ? "coincide con los conteos esperados" : "requiere corrección") + "**. "
                + "Esta comprobación no ejecuta Play Mode ni valida conducción, sonido, IA, victoria o build.\n";
            File.WriteAllText(ReportPath, report);
            AssetDatabase.Refresh();
            Debug.Log("PARKING CHAOS verificación de Gameplay: " + (correct ? "conteos correctos" : "hay diferencias") + ". Ver " + ReportPath);
        }

        private static void CaptureCamera(Camera camera)
        {
            if (camera == null) throw new InvalidOperationException("Falta la cámara");
            const int width = 1024;
            const int height = 608;
            var texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            try
            {
                camera.targetTexture = texture;
                camera.Render();
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(PreviewPath));
                File.WriteAllBytes(PreviewPath, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                UnityEngine.Object.DestroyImmediate(image);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
