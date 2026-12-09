using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TecoLoveStory.Audio;

namespace TecoLoveStory.UI
{
    public sealed class SettingsUI : MonoBehaviour
    {
        [SerializeField] private Slider musicSlider, effectsSlider;
        [SerializeField] private TMP_Text musicValue, effectsValue;
        [SerializeField] private Button slow, normal, fast;
        [SerializeField] private Color selected = new Color(.46f, .12f, .2f);
        [SerializeField] private Color unselected = new Color(.98f, .91f, .86f);
        [SerializeField] private Sprite speedSelectionSprite;
        private Coroutine preview;

        private void Start()
        {
            musicSlider.onValueChanged.AddListener(v => { MenuPreferences.Music = v; RefreshLabels(); StorySettingsBridge.ApplyCurrent(); });
            effectsSlider.onValueChanged.AddListener(v => { MenuPreferences.Effects = v; RefreshLabels(); StorySettingsBridge.ApplyCurrent(); SchedulePreview(); });
            slow.onClick.AddListener(() => SetSpeed(0)); normal.onClick.AddListener(() => SetSpeed(1)); fast.onClick.AddListener(() => SetSpeed(2));
            Refresh();
        }
        public void Refresh()
        {
            musicSlider.SetValueWithoutNotify(MenuPreferences.Music);
            effectsSlider.SetValueWithoutNotify(MenuPreferences.Effects);
            RefreshLabels(); PaintSpeed();
        }
        private void RefreshLabels()
        {
            musicValue.text = $"{Mathf.RoundToInt(musicSlider.value * 100)}%";
            effectsValue.text = $"{Mathf.RoundToInt(effectsSlider.value * 100)}%";
        }
        private void SetSpeed(int speed) { MenuPreferences.Speed = speed; PaintSpeed(); StorySettingsBridge.ApplyCurrent(); }
        private void SchedulePreview() { if (preview != null) StopCoroutine(preview); preview = StartCoroutine(PreviewAfterAdjustment()); }
        private IEnumerator PreviewAfterAdjustment()
        {
            yield return new WaitForSecondsRealtime(.3f);
            UIAudioManager.Instance?.Play(UISound.Hover);
            preview = null;
        }
        private void PaintSpeed()
        {
            var buttons = new[] { slow, normal, fast };
            for (int i = 0; i < buttons.Length; i++)
            {
                if (speedSelectionSprite != null) buttons[i].image.sprite = speedSelectionSprite;
                buttons[i].image.color = speedSelectionSprite != null ? i == MenuPreferences.Speed ? Color.white : Color.clear : i == MenuPreferences.Speed ? selected : unselected;
                buttons[i].GetComponentInChildren<TMP_Text>().color = i == MenuPreferences.Speed ? Color.white : selected;
                buttons[i].GetComponent<UIButtonFeedback>()?.CaptureCurrentVisual();
            }
        }
    }
}
