using System.Collections;
using UnityEngine;

namespace TecoLoveStory.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class MenuMusicController : MonoBehaviour
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(.05f, 3f)] private float fadeSeconds = .65f;
        private AudioSource source;
        private float fade = 0f;
        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false; source.loop = true; source.spatialBlend = 0f;
            source.clip = clip; source.volume = 0f;
        }
        private void Start()
        {
            if (clip == null) { Debug.LogWarning("Menu music clip is missing."); return; }
            source.Play(); StartCoroutine(FadeIn());
        }
        private void Update() { if (source != null) source.volume = fade * MenuPreferences.Music; }
        private IEnumerator FadeIn()
        {
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            { fade = Mathf.Clamp01(t / fadeSeconds); yield return null; }
            fade = 1f;
        }
        public IEnumerator FadeOut()
        {
            float start = fade;
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            { fade = Mathf.Lerp(start, 0f, Mathf.Clamp01(t / fadeSeconds)); yield return null; }
            fade = 0f; source.Stop();
        }
    }
}
