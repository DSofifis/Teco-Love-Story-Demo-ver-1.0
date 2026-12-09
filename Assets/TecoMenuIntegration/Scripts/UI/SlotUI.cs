using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TecoLoveStory.Save;

namespace TecoLoveStory.UI
{
    public sealed class SlotUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text title, details;
        [SerializeField] private Button mainButton, deleteButton;
        [SerializeField] private MenuUI menu;
        private int slot;

        public void Bind(int number, MenuUI owner)
        {
            slot = number;
            menu = owner;
            if (mainButton != null)
            {
                mainButton.onClick.RemoveAllListeners();
                mainButton.onClick.AddListener(() => menu.SelectSlot(slot));
            }
            if (deleteButton != null)
            {
                deleteButton.onClick.RemoveAllListeners();
                deleteButton.onClick.AddListener(() => menu.DeleteSlot(slot));
            }
            Refresh();
        }

        public void Refresh()
        {
            var exists = StorySaveSystem.ReadBestForSlot(slot, out var record);
            if (title != null) title.text = "Ranura " + slot;
            if (details != null) details.text = exists ? StorySaveSystem.Description(record) : "Vacía";
            if (mainButton != null) mainButton.interactable = (menu != null && menu.IsCreatingNew) || exists;
            if (deleteButton != null) deleteButton.interactable = exists;
        }
    }
}
