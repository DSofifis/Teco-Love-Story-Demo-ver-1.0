using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TecoLoveStory.UI
{
    public sealed class GalleryCard : MonoBehaviour
    {
        [SerializeField] private Image image, lockIcon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button button;
        [SerializeField] private GalleryCardFeedback feedback;
        public void Placeholder()
        {
            image.sprite = null; image.color = Color.clear; lockIcon.gameObject.SetActive(true); label.text = string.Empty;
            button.GetComponent<UIButtonFeedback>()?.SetClickSoundEnabled(false);
            button.interactable = true; button.onClick.RemoveAllListeners(); button.onClick.AddListener(() => feedback?.Denied());
        }
    }
}
