using System;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

public class ControladorAudio : MonoBehaviour
{
    [SerializeField] private Transform sfxRoot;
    [SerializeField] private Transform musicRoot;

    private readonly Dictionary<string, AudioSource> sfxLookup =
        new Dictionary<string, AudioSource>(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, AudioSource> musicLookup =
        new Dictionary<string, AudioSource>(StringComparer.OrdinalIgnoreCase);

    private AudioSource currentMusicSource;
    private AudioSource currentAmbienceSource;

    private void Awake()
    {
        if (sfxRoot == null)
            sfxRoot = transform.Find("SFX");

        if (musicRoot == null)
            musicRoot = transform.Find("Musica");

        RegisterSources(sfxRoot, sfxLookup);
        RegisterSources(musicRoot, musicLookup);
    }

private void RegisterSources(Transform root, Dictionary<string, AudioSource> targetDict)
{
    targetDict.Clear();
    if (root == null) return;

    AudioSource[] sources = root.GetComponentsInChildren<AudioSource>(true);
    foreach (AudioSource source in sources)
    {
        if (source == null) continue;

        string objectName = source.gameObject.name.Trim();
        if (!string.IsNullOrEmpty(objectName))
        {
            targetDict[objectName] = source;
        }

        string relativePath = GetRelativePath(root, source.transform);
        if (!string.IsNullOrEmpty(relativePath))
        {
            targetDict[relativePath] = source;
        }
    }
}

private string GetRelativePath(Transform root, Transform target)
{
    List<string> segments = new List<string>();
    Transform current = target;

    while (current != null && current != root)
    {
        segments.Add(current.name.Trim());
        current = current.parent;
    }

    if (current != root || segments.Count == 0)
        return string.Empty;

    segments.Reverse();
    return string.Join("/", segments);
}

    // Reproduce un sonido: <<play_sfx ControladorAudio "PuertaAbrir">>
    [YarnCommand("play_sfx")]
    public void PlaySfx(string sfxName)
    {
        if (!sfxLookup.TryGetValue(sfxName, out AudioSource source) || source == null)
        {
            Debug.LogWarning($"[{name}] No se encontró el SFX '{sfxName}'.", this);
            return;
        }

        if (!source.gameObject.activeInHierarchy)
            source.gameObject.SetActive(true);

        if (source.clip != null)
        {
            source.PlayOneShot(source.clip);
        }
        else
        {
            source.Play();
        }
    }

    // Detiene un sonido específico: <<stop_sfx ControladorAudio "PuertaAbrir">>
    [YarnCommand("stop_sfx")]
    public void StopSfx(string sfxName)
    {
        if (sfxLookup.TryGetValue(sfxName, out AudioSource source) && source != null)
        {
            source.Stop();
        }
    }

    [YarnCommand("play_ambience")]
    public void PlayAmbience(string ambienceName)
    {
        if (!sfxLookup.TryGetValue(ambienceName, out var source) || source == null || source.clip == null)
        {
            Debug.LogWarning($"[{name}] No se encontró el ambiente '{ambienceName}'.", this);
            return;
        }
        if (currentAmbienceSource != null && currentAmbienceSource != source)
            currentAmbienceSource.Stop();
        if (!source.gameObject.activeInHierarchy)
            source.gameObject.SetActive(true);
        source.loop = true;
        if (!source.isPlaying) source.Play();
        currentAmbienceSource = source;
    }

    [YarnCommand("stop_ambience")]
    public void StopAmbience()
    {
        if (currentAmbienceSource == null) return;
        currentAmbienceSource.Stop();
        currentAmbienceSource = null;
    }

    // Reproduce una canción (detiene la canción actual si hay otra sonando):
    // Uso: <<play_music ControladorAudio "TemaPueblo">>
    [YarnCommand("play_music")]
    public void PlayMusic(string musicName)
    {
        if (!musicLookup.TryGetValue(musicName, out AudioSource nextSource) || nextSource == null)
        {
            Debug.LogWarning($"[{name}] No se encontró la canción '{musicName}'.", this);
            return;
        }

        if (currentMusicSource != null && currentMusicSource != nextSource)
        {
            currentMusicSource.Stop();
        }

        if (!nextSource.gameObject.activeInHierarchy)
            nextSource.gameObject.SetActive(true);

        nextSource.loop = true;
        if (!nextSource.isPlaying)
        {
            nextSource.Play();
        }

        currentMusicSource = nextSource;
    }

    // Detiene la canción actual (o una en específico si pasas su nombre):
    // Uso: <<stop_music ControladorAudio>>
    [YarnCommand("stop_music")]
    public void StopMusic(string musicName = "")
    {
        if (!string.IsNullOrWhiteSpace(musicName))
        {
            if (musicLookup.TryGetValue(musicName, out AudioSource specificSource) && specificSource != null)
            {
                specificSource.Stop();
                if (currentMusicSource == specificSource)
                    currentMusicSource = null;
            }
            return;
        }

        if (currentMusicSource != null)
        {
            currentMusicSource.Stop();
            currentMusicSource = null;
        }
    }
}
