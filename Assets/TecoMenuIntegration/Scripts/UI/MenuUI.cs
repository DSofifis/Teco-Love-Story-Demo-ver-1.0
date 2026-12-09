using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TecoLoveStory.Audio;
using TecoLoveStory.Save;

namespace TecoLoveStory.UI
{
    // Entry point for Dani's Historia scene and its existing auto-starting DialogueRunner.
    public sealed class MenuUI : MonoBehaviour
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private GameObject homePanel, slotsPanel, settingsPanel, galleryPanel, confirmPanel;
        [SerializeField] private TMP_Text slotHeading, confirmationText;
        [SerializeField] private SlotUI[] slots;
        [SerializeField] private SettingsUI settings;
        [SerializeField] private GalleryUI gallery;
        [SerializeField] private GameObject namePanel;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private Button confirmNameButton;
        private Action confirmation;
        private bool openingStory;
        private Button loadButton;
        private bool creatingNew;
        private int pendingNewSlot;
        public bool IsCreatingNew => creatingNew;

        private void Start()
        {
            foreach (var button in homePanel.GetComponentsInChildren<Button>(true))
                if (button.name == "LoadButton") loadButton = button;
            if (slots != null)
                for (var index = 0; index < slots.Length; index++)
                    if (slots[index] != null) slots[index].Bind(index + 1, this);
            if (namePanel != null && nameInput != null && confirmNameButton != null)
            {
                nameInput.onValueChanged.AddListener(_ => RefreshNameEntry());
                confirmNameButton.onClick.RemoveAllListeners();
                confirmNameButton.onClick.AddListener(ConfirmName);
                var back = namePanel.transform.Find("No")?.GetComponent<Button>();
                if (back != null)
                {
                    back.onClick.RemoveAllListeners();
                    back.onClick.AddListener(CancelName);
                }
            }
            ShowHome();
        }
        public void ShowHome()
        {
            creatingNew = false;
            homePanel.SetActive(true); slotsPanel.SetActive(false); settingsPanel.SetActive(false);
            galleryPanel.SetActive(false); confirmPanel.SetActive(false);
            if (namePanel != null) namePanel.SetActive(false);
            continueButton.interactable = StorySaveSystem.ReadNewest(out _);
            if (loadButton != null) loadButton.interactable = true;
            RefreshSlots();
        }
        public void NewGame()
        {
            if (openingStory) return;
            creatingNew = true;
            homePanel.SetActive(false);
            slotsPanel.SetActive(true);
            if (slotHeading != null) slotHeading.text = "NUEVA PARTIDA · ELIGE UNA CASILLA";
            RefreshSlots();
        }
        private IEnumerator OpenHistoria()
        {
            openingStory = true;
            var music = FindFirstObjectByType<MenuMusicController>();
            if (music != null) yield return music.FadeOut();
            if (Application.CanStreamedLevelBeLoaded("Historia")) SceneManager.LoadScene("Historia", LoadSceneMode.Single);
            else
            {
                Debug.LogError("Historia no está habilitada en Build Settings.");
                openingStory = false;
            }
        }
        public void LoadGame()
        {
            creatingNew = false;
            homePanel.SetActive(false);
            slotsPanel.SetActive(true);
            if (slotHeading != null) slotHeading.text = "CARGAR PARTIDA";
            RefreshSlots();
        }
        public void Continue()
        {
            if (!openingStory && StorySaveSystem.ReadNewest(out var record)) LoadRecord(record);
        }
        public void SelectSlot(int slot)
        {
            if (openingStory) return;
            if (creatingNew)
            {
                if (StorySaveSystem.ReadBestForSlot(slot, out _))
                    Confirm("¿Sobrescribir la casilla y su autoguardado?", () => BeginNameEntry(slot));
                else BeginNameEntry(slot);
            }
            else if (StorySaveSystem.ReadBestForSlot(slot, out var record)) LoadRecord(record);
        }
        public void DeleteSlot(int slot)
        {
            if (!StorySaveSystem.ReadBestForSlot(slot, out _)) return;
            Confirm("¿Borrar la partida y el autoguardado de la ranura " + slot + "?", () =>
            {
                if (StorySaveSystem.DeleteSlot(slot)) RefreshSlots();
            });
        }
        private void LoadRecord(StorySaveRecord record)
        {
            StorySaveSystem.CurrentSlot = record.slot;
            StorySaveSystem.PendingLoad = record;
            StorySaveSystem.PendingName = null;
            StartCoroutine(OpenHistoria());
        }
        private void BeginNameEntry(int slot)
        {
            if (namePanel == null || nameInput == null || confirmNameButton == null)
            {
                Debug.LogError("Falta la pantalla de nombre en el menú integrado.");
                return;
            }
            pendingNewSlot = slot;
            slotsPanel.SetActive(false);
            namePanel.SetActive(true);
            nameInput.text = string.Empty;
            RefreshNameEntry();
            nameInput.Select();
            nameInput.ActivateInputField();
        }
        private void RefreshNameEntry()
        {
            if (confirmNameButton != null && nameInput != null)
                confirmNameButton.interactable = !string.IsNullOrWhiteSpace(nameInput.text);
        }
        private void CancelName()
        {
            pendingNewSlot = 0;
            namePanel.SetActive(false);
            slotsPanel.SetActive(true);
            RefreshSlots();
            UIAudioManager.Instance?.Play(UISound.Back);
        }
        private void ConfirmName()
        {
            var chosenName = nameInput.text.Trim();
            if (pendingNewSlot < 1 || string.IsNullOrWhiteSpace(chosenName)) return;
            var slot = pendingNewSlot;
            if (!StorySaveSystem.DeleteSlot(slot)) return;
            pendingNewSlot = 0;
            StorySaveSystem.CurrentSlot = slot;
            StorySaveSystem.PendingLoad = null;
            StorySaveSystem.PendingName = chosenName;
            UIAudioManager.Instance?.Play(UISound.Confirm);
            StartCoroutine(OpenHistoria());
        }
        private void RefreshSlots()
        {
            if (slots != null) foreach (var slot in slots) if (slot != null) slot.Refresh();
        }
        public void ShowSettings() { homePanel.SetActive(false); settingsPanel.SetActive(true); settings.Refresh(); }
        public void ShowGallery() { homePanel.SetActive(false); galleryPanel.SetActive(true); gallery.Refresh(); }
        public void AskExit() => Confirm("¿Salir de Teco Love Story?", Application.Quit);
        public void Confirm(string message, Action yes) { confirmation = yes; confirmationText.text = message; confirmPanel.SetActive(true); }
        public void ConfirmYes() { confirmPanel.SetActive(false); confirmation?.Invoke(); confirmation = null; }
        public void ConfirmNo() { confirmPanel.SetActive(false); confirmation = null; }
    }
}
