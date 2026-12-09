using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Yarn.Unity;

namespace TecoLoveStory.Save
{
    [Serializable]
    public sealed class StorySaveRecord
    {
        public int version = 1;
        public int slot = 1;
        public string node;
        public long savedUtcTicks;
        public FloatValue[] floats;
        public StringValue[] strings;
        public BoolValue[] bools;
        public bool hasVisualState;
        public string backgroundId, characterId, cinematicId;
        public bool backgroundVisible, characterVisible, cinematicVisible;

        [Serializable] public struct FloatValue { public string key; public float value; }
        [Serializable] public struct StringValue { public string key; public string value; }
        [Serializable] public struct BoolValue { public string key; public bool value; }
    }

    public static class StorySaveSystem
    {
        public const int SlotCount = 3;
        private const string Prefix = "teco_story_";
        public static StorySaveRecord PendingLoad { get; set; }
        public static string PendingName { get; set; }
        public static int CurrentSlot { get; set; } = 1;

        public static StorySaveRecord Capture(string node, VariableStorageBehaviour storage)
        {
            var all = storage.GetAllVariables();
            var record = new StorySaveRecord
            {
                node = node,
                slot = CurrentSlot,
                savedUtcTicks = DateTime.UtcNow.Ticks,
                floats = all.FloatVariables.Select(pair => new StorySaveRecord.FloatValue { key = pair.Key, value = pair.Value }).ToArray(),
                strings = all.StringVariables.Select(pair => new StorySaveRecord.StringValue { key = pair.Key, value = pair.Value }).ToArray(),
                bools = all.BoolVariables.Select(pair => new StorySaveRecord.BoolValue { key = pair.Key, value = pair.Value }).ToArray()
            };
            var scenes = UnityEngine.Object.FindAnyObjectByType<ControladorEscenas>();
            var sprites = UnityEngine.Object.FindAnyObjectByType<ControladorSprites>();
            if (scenes != null && sprites != null)
            {
                scenes.CaptureVisualState(out record.backgroundId, out record.backgroundVisible,
                    out record.cinematicId, out record.cinematicVisible);
                sprites.CaptureVisualState(out record.characterId, out record.characterVisible);
                record.hasVisualState = true;
            }
            return record;
        }

        public static void Apply(StorySaveRecord record, VariableStorageBehaviour storage)
        {
            storage.SetAllVariables(
                record.floats.ToDictionary(item => item.key, item => item.value),
                record.strings.ToDictionary(item => item.key, item => item.value),
                record.bools.ToDictionary(item => item.key, item => item.value));
            if (record.hasVisualState)
            {
                var scenes = UnityEngine.Object.FindAnyObjectByType<ControladorEscenas>();
                var sprites = UnityEngine.Object.FindAnyObjectByType<ControladorSprites>();
                scenes?.RestoreVisualState(record.backgroundId, record.backgroundVisible,
                    record.cinematicId, record.cinematicVisible);
                sprites?.RestoreVisualState(record.characterId, record.characterVisible);
            }
        }

        public static bool WriteAuto(StorySaveRecord record) => Write("auto" + CurrentSlot, record);
        public static bool WriteSlot(int slot, StorySaveRecord record)
        {
            if (!ValidSlot(slot) || !Valid(record)) return false;
            var copy = JsonUtility.FromJson<StorySaveRecord>(JsonUtility.ToJson(record));
            copy.slot = slot;
            copy.savedUtcTicks = DateTime.UtcNow.Ticks;
            return Write("slot" + slot, copy);
        }
        public static bool ReadAuto(int slot, out StorySaveRecord record)
        {
            record = null;
            return ValidSlot(slot) && (Read("auto" + slot, out record) || (slot == 1 && Read("auto", out record)));
        }
        public static bool ReadSlot(int slot, out StorySaveRecord record)
        {
            record = null;
            return ValidSlot(slot) && Read("slot" + slot, out record);
        }

        public static bool ReadNewest(out StorySaveRecord record)
        {
            record = null;
            for (var slot = 1; slot <= SlotCount; slot++)
            {
                if (ReadSlot(slot, out var manual) && (record == null || manual.savedUtcTicks > record.savedUtcTicks)) record = manual;
                if (ReadAuto(slot, out var auto) && (record == null || auto.savedUtcTicks > record.savedUtcTicks)) record = auto;
            }
            return record != null;
        }

        public static bool ReadBestForSlot(int slot, out StorySaveRecord record)
        {
            record = null;
            if (ReadSlot(slot, out var manual)) record = manual;
            if (ReadAuto(slot, out var auto) && (record == null || auto.savedUtcTicks > record.savedUtcTicks)) record = auto;
            return record != null;
        }

        public static bool DeleteSlot(int slot)
        {
            if (!ValidSlot(slot)) return false;
            try
            {
                foreach (var name in slot == 1
                    ? new[] { "slot" + slot, "auto" + slot, "auto" }
                    : new[] { "slot" + slot, "auto" + slot })
                {
                    var path = PathFor(name);
                    if (File.Exists(path)) File.Delete(path);
                    if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
                }
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError("No se pudo borrar la partida: " + error.Message);
                return false;
            }
        }

        public static string Description(StorySaveRecord record)
        {
            if (record == null) return "Vacía";
            return "Guardado el " + new DateTime(record.savedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM HH:mm");
        }

        private static bool ValidSlot(int slot) => slot >= 1 && slot <= SlotCount;
        private static string DataDirectory
        {
            get
            {
#if UNITY_EDITOR
                if (UnityEditor.EditorPrefs.GetBool("TecoLoveStory.IsolatedSaveTest", false))
                    return Path.GetFullPath(Path.Combine(Application.dataPath, "../../MigrationEvidence/IsolatedTestSaves"));
#endif
                return Application.persistentDataPath;
            }
        }
        private static string PathFor(string name) => Path.Combine(DataDirectory, Prefix + name + ".json");

        private static bool Write(string name, StorySaveRecord record)
        {
            if (!Valid(record)) return false;
            var path = PathFor(name);
            var temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(DataDirectory);
                File.WriteAllText(temporary, JsonUtility.ToJson(record));
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError("No se pudo guardar la partida: " + error.Message);
                return false;
            }
        }

        private static bool Read(string name, out StorySaveRecord record)
        {
            record = null;
            return ReadFile(PathFor(name), name, out record) || ReadFile(PathFor(name) + ".bak", name, out record);
        }

        private static bool ReadFile(string path, string name, out StorySaveRecord record)
        {
            record = null;
            try
            {
                if (!File.Exists(path)) return false;
                var candidate = JsonUtility.FromJson<StorySaveRecord>(File.ReadAllText(path));
                if (candidate != null && candidate.slot == 0 && (name == "auto" || name == "slot1")) candidate.slot = 1;
                if (!Valid(candidate)) return false;
                record = candidate;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Partida dañada o inaccesible (" + name + "): " + error.Message);
                return false;
            }
        }

        private static bool Valid(StorySaveRecord record)
        {
            if (record == null || record.version != 1 || !ValidSlot(record.slot) ||
                string.IsNullOrWhiteSpace(record.node) || record.savedUtcTicks <= 0 ||
                record.savedUtcTicks > DateTime.MaxValue.Ticks || record.floats == null ||
                record.strings == null || record.bools == null) return false;
            var keys = new HashSet<string>();
            foreach (var value in record.floats)
                if (string.IsNullOrWhiteSpace(value.key) || !keys.Add(value.key) || float.IsNaN(value.value) || float.IsInfinity(value.value)) return false;
            keys.Clear();
            foreach (var value in record.strings) if (string.IsNullOrWhiteSpace(value.key) || !keys.Add(value.key)) return false;
            keys.Clear();
            foreach (var value in record.bools) if (string.IsNullOrWhiteSpace(value.key) || !keys.Add(value.key)) return false;
            return true;
        }
    }
}
