using System.Collections;
using TecoLoveStory.Audio;
using UnityEngine;

namespace TecoLoveStory.UI
{
    public sealed class GalleryCardFeedback : MonoBehaviour
    {
        [SerializeField] private RectTransform lockIcon;
        [SerializeField, Range(1f, 20f)] private float shakeDistance = 8f;
        [SerializeField, Range(.05f, .5f)] private float shakeDuration = .22f;
        private Coroutine shaking;
        private Vector2 initialPosition;

        public void Denied()
        {
            UIAudioManager.Instance?.Play(UISound.Locked);
            if (lockIcon == null) return;
            if (shaking != null) StopCoroutine(shaking);
            lockIcon.anchoredPosition = initialPosition;
            shaking = StartCoroutine(Shake());
        }
        private void Awake() { if (lockIcon != null) initialPosition = lockIcon.anchoredPosition; }
        private IEnumerator Shake()
        {
            float elapsed = 0f;
            while (elapsed < shakeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float decay = 1f - Mathf.Clamp01(elapsed / shakeDuration);
                lockIcon.anchoredPosition = initialPosition + Vector2.right * (Mathf.Sin(elapsed * 75f) * shakeDistance * decay);
                yield return null;
            }
            lockIcon.anchoredPosition = initialPosition;
            shaking = null;
        }
        private void OnDisable() { if (lockIcon != null) lockIcon.anchoredPosition = initialPosition; }
    }
}
