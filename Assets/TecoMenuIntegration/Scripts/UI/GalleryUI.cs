using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TecoLoveStory.Audio;

namespace TecoLoveStory.UI
{
    public sealed class GalleryUI : MonoBehaviour
    {
        [SerializeField] private GalleryCard[] cards;
        [SerializeField] private TMP_Text pageText, emptyText;
        [SerializeField] private Button previous, next;
        [SerializeField] private GameObject viewer;
        [SerializeField] private Image viewerImage;
        [SerializeField] private TMP_Text viewerTitle, viewerDescription;
        [SerializeField] private CanvasGroup viewerGroup;
        [SerializeField] private bool showEmptyMessage;
        private bool illustrations = true;
        public void ShowIllustrations() { illustrations = true; Refresh(); }
        public void ShowCharacters() { illustrations = false; Refresh(); }
        public void Next() { }
        public void Previous() { }
        public void CloseViewer() { if (viewer != null) viewer.SetActive(false); UIAudioManager.Instance?.Play(UISound.CloseMenu); }
        public void Refresh()
        {
            pageText.text = "1 / 1"; previous.interactable = false; next.interactable = false;
            if (viewer != null) viewer.SetActive(false);
            if (emptyText != null)
            {
                emptyText.gameObject.SetActive(showEmptyMessage);
                emptyText.text = illustrations ? "Las ilustraciones aún no están disponibles." : "Los coleccionables aún no están disponibles.";
            }
            foreach (var card in cards) if (card != null) card.Placeholder();
        }
    }
}
