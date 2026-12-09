
using UnityEngine;

namespace ParkingChaos
{
    public sealed class StressAudio : MonoBehaviour
    {
        [Header("Audio Clips")]
        [SerializeField] private AudioClip tensionMusic;
        [SerializeField] private AudioClip ambientLoop;
        [SerializeField] private AudioClip countdownAlert;
        [SerializeField] private AudioClip collisionSound;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] 
        private float musicVolume = 0.35f;

        [SerializeField, Range(0f, 1f)] 
        private float ambientVolume = 0.25f;

        [SerializeField, Range(0f, 1f)] 
        private float alertVolume = 0.4f;

        [SerializeField, Range(0f, 1f)] 
        private float collisionVolume = 0.6f;

        [Header("Collision Settings")]
        [SerializeField, Min(0f)]
        private float collisionCooldown = 0.5f;

        private AudioSource music;
        private AudioSource ambient;
        private AudioSource alert;
        private AudioSource sfx;

        private bool active;
        private bool expired;

        private float nextCollisionTime;

        public static StressAudio Instance { get; private set; }

        public void Configure(
            AudioClip musicClip,
            AudioClip ambienceClip,
            AudioClip alertClip)
        {
            tensionMusic = musicClip;
            ambientLoop = ambienceClip;
            countdownAlert = alertClip;

            if (music != null) music.clip = tensionMusic;
            if (ambient != null) ambient.clip = ambientLoop;
            if (alert != null) alert.clip = countdownAlert;
        }

        private AudioSource NewSource(
            string sourceName,
            AudioClip clip,
            bool loop,
            float volume)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);

            var source = child.AddComponent<AudioSource>();

            source.playOnAwake = false;
            source.clip = clip;
            source.loop = loop;
            source.volume = volume;
            source.spatialBlend = 0f;

            return source;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            music = NewSource(
                "TensionMusic", tensionMusic, true, musicVolume);

            ambient = NewSource(
                "ParkingAmbient", ambientLoop, true, ambientVolume);

            alert = NewSource(
                "CountdownAlert", countdownAlert, true, alertVolume);

            sfx = NewSource(
                "CollisionSFX", null, false, collisionVolume);
        }

        public void PlayCollision()
        {
            if (sfx == null || collisionSound == null)
                return;

            if (Time.unscaledTime < nextCollisionTime)
                return;

            nextCollisionTime = Time.unscaledTime + collisionCooldown;

            sfx.PlayOneShot(collisionSound);
        }

        public void Begin()
        {
            StopAll();

            expired = false;
            active = true;
            nextCollisionTime = 0f;

            music.pitch = 1f;

            if (ambient.clip != null) ambient.Play();
            if (music.clip != null) music.Play();
        }

        public void SetRemaining(float seconds)
        {
            if (!active || expired) return;

            music.pitch = seconds <= 3f ? 1.42f :
                          seconds <= 10f ? 1.28f :
                          seconds <= 30f ? 1.13f : 1f;

            if (countdownAlert == null) return;

            if (seconds <= 10f && seconds > 0f)
            {
                if (!alert.isPlaying) alert.Play();
            }
            else if (alert.isPlaying)
            {
                alert.Stop();
            }
        }

        public void AtZero()
        {
            expired = true;

            music.Stop();
            alert.Stop();

            // El sonido ambiental continúa.
        }

        public void StopAll()
        {
            active = false;

            if (music != null) music.Stop();
            if (ambient != null) ambient.Stop();
            if (alert != null) alert.Stop();
            if (sfx != null) sfx.Stop();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
