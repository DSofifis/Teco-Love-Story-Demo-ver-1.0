using TecoLoveStory.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TecoLoveStory.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] private bool effectsEnabled = true;
        [SerializeField, Range(1f, 1.15f)] private float hoverScale = 1.035f;
        [SerializeField, Range(.02f, .5f)] private float duration = .12f;
        [SerializeField] private Color hoverColor = new Color(1f, .9f, .92f, 1f);
        [SerializeField, Range(0f, 1f)] private float colorIntensity = .25f;
        [SerializeField] private AudioClip hoverClip;
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private UISound clickSound = UISound.Click;
        [SerializeField] private bool playClick = true;
        private Button button;
        private Graphic graphic;
        private Vector3 baseScale;
        private Color baseColor;
        private bool pointerInside;
        private bool selected;
        private bool highlighted;

        private void Awake()
        {
            button = GetComponent<Button>();
            graphic = button.targetGraphic;
            baseScale = transform.localScale;
            baseColor = graphic != null ? graphic.color : Color.white;
        }
        private void OnEnable()
        {
            if (button == null) button = GetComponent<Button>();
            if (graphic == null) graphic = button.targetGraphic;
            baseScale = transform.localScale;
            baseColor = graphic != null ? graphic.color : Color.white;
            pointerInside = selected = highlighted = false;
        }
        private void OnDisable()
        {
            pointerInside = selected = highlighted = false;
            transform.localScale = baseScale;
            if (graphic != null) graphic.color = baseColor;
        }
        private void Update()
        {
            if (!effectsEnabled) return;
            bool active = (pointerInside || selected) && button != null && button.interactable;
            float step = Mathf.Clamp01(Time.unscaledDeltaTime / Mathf.Max(.02f, duration));
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * (active ? hoverScale : 1f), step);
            if (graphic != null) graphic.color = Color.Lerp(graphic.color, active ? Color.Lerp(baseColor, hoverColor, colorIntensity) : baseColor, step);
        }
        private void RefreshHighlight()
        {
            bool active = effectsEnabled && button != null && button.interactable && (pointerInside || selected);
            if (active && !highlighted) UIAudioManager.Instance?.Play(UISound.Hover, hoverClip);
            highlighted = active;
        }
        public void CaptureCurrentVisual() { if (graphic != null) baseColor = graphic.color; }
        public void SetClickSoundEnabled(bool enabled) { playClick = enabled; }
        public void OnPointerEnter(PointerEventData eventData) { pointerInside = true; RefreshHighlight(); }
        public void OnPointerExit(PointerEventData eventData) { pointerInside = false; RefreshHighlight(); }
        public void OnSelect(BaseEventData eventData) { selected = true; RefreshHighlight(); }
        public void OnDeselect(BaseEventData eventData) { selected = false; RefreshHighlight(); }
        public void OnPointerClick(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left) PlayClick(); }
        public void OnSubmit(BaseEventData eventData) => PlayClick();
        private void PlayClick() { if (effectsEnabled && playClick && button != null && button.interactable) UIAudioManager.Instance?.Play(clickSound, clickClip); }
    }
}
