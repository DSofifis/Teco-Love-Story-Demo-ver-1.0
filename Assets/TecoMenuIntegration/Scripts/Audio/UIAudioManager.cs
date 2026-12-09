using UnityEngine;

namespace TecoLoveStory.Audio
{
    // One instance per scene for interface effects; Dani's ControladorAudio owns narrative audio.
    public sealed class UIAudioManager : MonoBehaviour
    {
        public static UIAudioManager Instance { get; private set; }
        [SerializeField] private UIAudioProfile profile;
        [SerializeField] private AudioSource source;
        public UIAudioProfile Profile => profile;
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (source == null) source = GetComponent<AudioSource>();
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }
        public void Play(UISound sound, AudioClip overrideClip = null, float overrideVolume = -1f)
        {
            var entry = profile != null ? profile.Find(sound) : null;
            var clip = overrideClip != null ? overrideClip : entry?.clip;
            if (clip == null || source == null) return;
            float volume = overrideVolume >= 0f ? overrideVolume : entry != null ? entry.volume : .35f;
            source.PlayOneShot(clip, Mathf.Clamp01(volume * MenuPreferences.Effects));
        }
    }
}
