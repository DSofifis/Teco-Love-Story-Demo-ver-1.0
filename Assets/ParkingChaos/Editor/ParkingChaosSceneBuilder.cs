using System;
using System.Collections.Generic;
using System.IO;
using ParkingChaos;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ParkingChaos.Editor
{
    public static class ParkingChaosSceneBuilder
    {
        private const string Root = "Assets/ParkingChaos";
        private const string Art = Root + "/Art";
        private const string Audio = Root + "/Audio";
        private const string Prefabs = Root + "/Prefabs";
        private const string Menu = Root + "/Scenes/Menu.unity";
        private const string Gameplay = Root + "/Scenes/Gameplay.unity";
        private static readonly string[] Directions =
            { "norte", "noreste", "este", "sureste", "sur", "suroeste", "oeste", "noroeste" };
        private static readonly string[] Models =
        {
            "compacto_azul", "compacto_blanco", "compacto_gris", "compacto_morado",
            "compacto_naranja", "compacto_rojo", "compacto_turquesa", "compacto_verde",
            "deportivo_azul", "deportivo_rojo", "pickup_azul", "pickup_verde",
            "furgon_blanco", "taxi", "policia", "ambulancia", "compacto_amarillo"
        };

        [Serializable] private sealed class MapData { public SlotData[] slots; public int target_slot; }
        [Serializable] private sealed class SlotData
        {
            public int id;
            public float unity_x;
            public float unity_y;
            public string facing;
            public bool initially_occupied;
        }

        [InitializeOnLoadMethod]
        private static void AutoGenerateFirstTime()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(Gameplay) && !EditorApplication.isPlayingOrWillChangePlaymode)
                    BuildEverything();
            };
        }

        [MenuItem("Parking Chaos/Generar proyecto inicial")]
        public static void BuildEverything()
        {
            if (File.Exists(Menu) || File.Exists(Gameplay))
            {
                Debug.LogWarning("PARKING CHAOS: las escenas ya existen; no se sobrescribe trabajo manual.");
                return;
            }
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();
            PrepareSprites();
            var playerPrefab = CreatePlayerPrefab();
            var npcPrefab = CreateNpcPrefab();
            CreateMenuScene();
            CreateGameplayScene(playerPrefab, npcPrefab);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Gameplay, true),
                new EditorBuildSettingsScene(Menu, true)
            };
            PlayerSettings.companyName = "Parking Chaos";
            PlayerSettings.productName = "PARKING CHAOS";
            PlayerSettings.defaultScreenWidth = 1024;
            PlayerSettings.defaultScreenHeight = 608;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PARKING CHAOS: menú y Gameplay generados; 64 cajones y 12 vehículos móviles configurados.");
        }

        private static void PrepareSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
        private static AudioClip LoadAudio(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "/" + name);

        private static Sprite[] LoadDirections(string model)
        {
            var sprites = new Sprite[8];
            for (int i = 0; i < sprites.Length; i++)
                sprites[i] = LoadSprite(Art + "/Autos/" + model + "/" + Directions[i] + ".png");
            return sprites;
        }

        private static GameObject CreatePlayerPrefab()
        {
            var root = new GameObject("PlayerCar");
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            var collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.62f, 1.02f);
            var visualObject = new GameObject("Visual");
            visualObject.transform.SetParent(root.transform, false);
            var visual = visualObject.AddComponent<SpriteRenderer>();
            visual.sprite = LoadDirections("compacto_rosa")[0];
            visual.sortingOrder = 5;
            var player = root.AddComponent<PlayerCarController>();
            player.ConfigureVisuals(visual, LoadDirections("compacto_rosa"), LoadAudio("claxon_original.wav"));
            string path = Prefabs + "/PlayerCar.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreateNpcPrefab()
        {
            var root = new GameObject("NPCVehicle");
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            var collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.62f, 1.02f);
            var visualObject = new GameObject("Visual");
            visualObject.transform.SetParent(root.transform, false);
            var visual = visualObject.AddComponent<SpriteRenderer>();
            visual.sortingOrder = 5;
            root.AddComponent<NPCVehicleController>();
            string path = Prefabs + "/NPCVehicle.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 9.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.06f, 0.08f, 0.12f);
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreateMenuScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            var game = new GameObject("MenuController").AddComponent<GameManager>();
            game.Configure(true, null, null, null, null);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Menu);
        }

        private static void CreateGameplayScene(GameObject playerPrefab, GameObject npcPrefab)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            var world = new GameObject("ParkingLot");
            var background = new GameObject("EmptyMap").AddComponent<SpriteRenderer>();
            background.transform.SetParent(world.transform, false);
            background.sprite = LoadSprite(Art + "/Mapa/estacionamiento_vacio.png");
            background.sortingOrder = 0;
            var marker = new GameObject("TargetMarker").AddComponent<SpriteRenderer>();
            marker.transform.SetParent(world.transform, false);
            marker.sprite = LoadSprite(Art + "/Mapa/meta_cajon_61.png");
            marker.sortingOrder = 1;
            CreateBarriers(world.transform);

            var mapAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/mapa.json");
            if (mapAsset == null) throw new InvalidOperationException("Falta mapa.json");
            var map = JsonUtility.FromJson<MapData>(mapAsset.text);
            if (map == null || map.slots == null || map.slots.Length != 64 || map.target_slot != 61)
                throw new InvalidOperationException("El mapa requiere 64 cajones y meta 61.");
            var spots = new GameObject("ParkingSpots");
            spots.transform.SetParent(world.transform, false);
            ParkingSpot target = null;
            int occupied = 0;
            foreach (var slot in map.slots)
            {
                var spotObject = new GameObject("Spot_" + slot.id.ToString("00"));
                spotObject.transform.SetParent(spots.transform, false);
                spotObject.transform.position = new Vector2(slot.unity_x, slot.unity_y);
                spotObject.transform.rotation = Quaternion.Euler(0f, 0f, slot.facing == "sur" ? 180f : 0f);
                var zone = spotObject.AddComponent<BoxCollider2D>();
                zone.isTrigger = true;
                zone.size = slot.initially_occupied ? new Vector2(0.89f, 1.27f) : new Vector2(1.10f, 1.45f);
                var parking = spotObject.AddComponent<ParkingSpot>();
                parking.Configure(slot.id, slot.initially_occupied
                    ? ParkingSpot.Occupancy.Occupied : ParkingSpot.Occupancy.AvailableForPlayer);
                if (!slot.initially_occupied) { target = parking; continue; }
                occupied++;
                var parkedObject = new GameObject("ParkedCar");
                parkedObject.transform.SetParent(spotObject.transform, false);
                parkedObject.transform.localRotation = Quaternion.Euler(0f, 0f, slot.facing == "sur" ? 180f : 0f);
                var visual = parkedObject.AddComponent<SpriteRenderer>();
                string model = Models[(slot.id * 7) % Models.Length];
                visual.sprite = LoadSprite(Art + "/Autos/" + model + "/" + slot.facing + ".png");
                visual.sortingOrder = 3;
                var solid = parkedObject.AddComponent<BoxCollider2D>();
                solid.size = new Vector2(0.62f, 1.02f);
            }
            if (target == null || occupied != 63) throw new InvalidOperationException("Ocupación inicial inválida.");

            var playerObject = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerObject.name = "PlayerCar_Rosa";
            playerObject.transform.position = new Vector2(-15.15f, -0.66f);
            playerObject.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            var player = playerObject.GetComponent<PlayerCarController>();

            var trafficObject = new GameObject("TrafficManager");
            var manager = trafficObject.AddComponent<TrafficManager>();
            var vehicles = CreateTraffic(npcPrefab, trafficObject.transform);
            manager.Configure(vehicles, 12);

            var session = new GameObject("GameSession");
            var timer = session.AddComponent<CountdownTimer>();
            var audio = session.AddComponent<StressAudio>();
            audio.Configure(LoadAudio("tension_original.wav"), LoadAudio("ambiente_original.wav"), LoadAudio("alerta_original.wav"));
            var game = session.AddComponent<GameManager>();
            game.Configure(false, player, target, timer, audio);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Gameplay);
        }

        private static NPCVehicleController[] CreateTraffic(GameObject prefab, Transform parent)
        {
            Vector2[][] loops =
            {
                new[] { new Vector2(-13.47f, 7.03f), new Vector2(-0.65f, 7.03f),
                    new Vector2(13.47f, 7.03f), new Vector2(13.47f, 0.65f),
                    new Vector2(13.47f, -7.03f), new Vector2(0.65f, -7.03f),
                    new Vector2(-13.47f, -7.03f), new Vector2(-13.47f, 0.65f) },
                new[] { new Vector2(14.78f, 8.34f), new Vector2(0.65f, 8.34f),
                    new Vector2(-14.78f, 8.34f), new Vector2(-14.78f, 0.65f),
                    new Vector2(-14.78f, -8.34f), new Vector2(-0.65f, -8.34f),
                    new Vector2(14.78f, -8.34f), new Vector2(14.78f, -0.65f) }
            };
            int[] startIndices = { 0, 1, 2, 4, 5, 6 };
            var vehicles = new List<NPCVehicleController>(12);
            for (int loop = 0; loop < loops.Length; loop++)
            for (int i = 0; i < startIndices.Length; i++)
            {
                var vehicle = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                vehicle.name = "NPC_" + (vehicles.Count + 1).ToString("00");
                vehicle.transform.SetParent(parent, true);
                int index = startIndices[i];
                vehicle.transform.position = loops[loop][index];
                var visual = vehicle.transform.Find("Visual").GetComponent<SpriteRenderer>();
                string model = Models[(vehicles.Count * 5 + 2) % Models.Length];
                var sprites = LoadDirections(model);
                visual.sprite = sprites[0];
                var controller = vehicle.GetComponent<NPCVehicleController>();
                controller.Configure(loops[loop], (index + 1) % loops[loop].Length,
                    1.65f + (vehicles.Count % 4) * 0.13f, visual, sprites);
                vehicles.Add(controller);
            }
            return vehicles.ToArray();
        }

        private static void CreateBarriers(Transform parent)
        {
            void Wall(string name, Vector2 position, Vector2 size)
            {
                var wall = new GameObject(name);
                wall.transform.SetParent(parent, false);
                wall.transform.position = position;
                wall.AddComponent<BoxCollider2D>().size = size;
            }
            foreach (float x in new[] { -7.23f, 7.23f })
            foreach (float y in new[] { -4.06f, 4.06f })
                Wall("Planter", new Vector2(x, y), new Vector2(10.9f, 0.63f));
            foreach (float y in new[] { -9.65f, 9.65f })
            {
                Wall("Border", new Vector2(-8.9f, y), new Vector2(14.2f, 0.5f));
                Wall("Border", new Vector2(8.9f, y), new Vector2(14.2f, 0.5f));
            }
            foreach (float x in new[] { -16.2f, 16.2f })
            {
                Wall("Border", new Vector2(x, -5.4f), new Vector2(0.4f, 8f));
                Wall("Border", new Vector2(x, 5.4f), new Vector2(0.4f, 8f));
                Wall("OuterLimit", new Vector2(x < 0f ? -16.6f : 16.6f, 0f), new Vector2(0.4f, 2.8f));
            }
            foreach (float y in new[] { -10.05f, 10.05f })
                Wall("OuterLimit", new Vector2(0f, y), new Vector2(3.1f, 0.4f));
        }

        [MenuItem("Parking Chaos/Compilar macOS")]
        public static void BuildMac()
        {
            if (!File.Exists(Menu) || !File.Exists(Gameplay))
                throw new InvalidOperationException("Genera primero las escenas Menu y Gameplay.");
            string buildPath = Path.GetFullPath("Builds/ParkingChaos.app");
            Directory.CreateDirectory(Path.GetDirectoryName(buildPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Gameplay, Menu },
                locationPathName = buildPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("La compilación macOS falló: " + report.summary.result);
            Debug.Log("PARKING CHAOS build: " + buildPath);
        }
    }
}
