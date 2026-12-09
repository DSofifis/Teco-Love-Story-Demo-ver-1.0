using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TecoLoveStory.Editor
{
    public static class NarrativeSfxImporter
    {
        private const string ScenePath = "Assets/Escenas/Historia.unity";
        private const string PrefabPath = "Assets/TecoMenuIntegration/Audio/Narrative/SFX_Source.prefab";

        [MenuItem("Teco Love Story/Integrar SFX narrativos")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Sal de Play Mode antes de integrar audio.");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (source == null) throw new InvalidOperationException("Falta SFX_Source.prefab.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var controller = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "ControladorDeAudio");
            if (controller == null || controller.GetComponent<ControladorAudio>() == null)
                throw new InvalidOperationException("Falta ControladorDeAudio en Historia.");
            var targetRoot = controller.transform.Find("SFX");
            if (targetRoot == null) throw new InvalidOperationException("Falta SFX en ControladorDeAudio.");

            int added = 0, updatedClips = 0;
            foreach (var sourceAudio in source.GetComponentsInChildren<AudioSource>(true))
            {
                var path = RelativePath(source.transform, sourceAudio.transform);
                var target = targetRoot.Find(path);
                if (target == null)
                {
                    var slash = path.LastIndexOf('/');
                    var parent = slash < 0 ? targetRoot : EnsurePath(targetRoot, path.Substring(0, slash));
                    var clone = UnityEngine.Object.Instantiate(sourceAudio.gameObject, parent, false);
                    clone.name = sourceAudio.gameObject.name;
                    added++;
                    continue;
                }
                var targetAudio = target.GetComponent<AudioSource>();
                if (targetAudio == null) throw new InvalidOperationException("No hay AudioSource en " + path);
                if (targetAudio.clip != sourceAudio.clip)
                {
                    targetAudio.clip = sourceAudio.clip;
                    updatedClips++;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar el audio en Historia.");
            Debug.Log($"TECO_NARRATIVE_SFX_OK added={added} updatedClips={updatedClips} root={targetRoot.name}");
        }

        private static Transform EnsurePath(Transform root, string path)
        {
            var current = root;
            foreach (var part in path.Split('/'))
            {
                var next = current.Find(part);
                if (next == null)
                {
                    next = new GameObject(part).transform;
                    next.SetParent(current, false);
                }
                current = next;
            }
            return current;
        }

        private static string RelativePath(Transform root, Transform child)
        {
            var path = child.name;
            while (child.parent != root)
            {
                child = child.parent;
                if (child == null) throw new InvalidOperationException("Audio fuera de la raíz SFX.");
                path = child.name + "/" + path;
            }
            return path;
        }
    }
}
