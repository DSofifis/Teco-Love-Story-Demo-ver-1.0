using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using TMPro;
using TecoLoveStory.Audio;
using TecoLoveStory.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

namespace TecoLoveStory.Save
{
    // Attaches the imported original UI before Dani's auto-starting runner begins.
    public sealed class StorySaveBridge : DialoguePresenterBase
    {
        private DialogueRunner runner;
        private StorySaveRecord checkpoint;
        private string resumeNode;
        private GameObject pausePanel, loadPanel, settingsPanel, autosaveIndicator;
        private TMP_Text indicatorText, checkpointNote, slotsTitle;
        private Button[] loadButtons = new Button[StorySaveSystem.SlotCount];
        private TMP_Text[] loadDescriptions = new TMP_Text[StorySaveSystem.SlotCount];
        private TMP_Text[] loadButtonLabels = new TMP_Text[StorySaveSystem.SlotCount];
        private LineAdvancer[] advancers;
        private bool paused, savingMode;
        private int confirmSaveSlot;
        private float confirmUntil;
        private Coroutine hideIndicator;
        private bool parkingCommandRegistered;
        private bool phoneCommandRegistered;
        private GameObject phoneRoot, phoneContents;
        private Button phoneButton, phoneFinish;
        private TMP_Text phoneHint, phoneTitle, phoneMessages, phoneFinishLabel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Historia") return;
            var storyRunner = FindFirstObjectByType<DialogueRunner>();
            if (storyRunner == null)
            {
                Debug.LogError("No se encontró el DialogueRunner de Historia para el guardado.");
                return;
            }
            var objectInStory = new GameObject("TecoStorySave");
            var bridge = objectInStory.AddComponent<StorySaveBridge>();
            bridge.runner = storyRunner;
            storyRunner.AddPresenter(bridge);
            var parking = objectInStory.AddComponent<ParkingNarrativeBridge>();
            parking.Initialize(storyRunner);
            // Yarn 3.3.2 treats a direct instance delegate as requiring a target name
            // in the script. A capturing lambda is registered as a local command.
            storyRunner.AddCommandHandler("play_parking_minigame", new Func<YarnTask>(() => parking.PlayParkingMinigame()));
            bridge.parkingCommandRegistered = true;
            storyRunner.AddCommandHandler("open_phone", new Func<YarnTask>(() => bridge.OpenPhone()));
            bridge.phoneCommandRegistered = true;
            var pending = StorySaveSystem.PendingLoad;
            StorySaveSystem.PendingLoad = null;
            var pendingName = StorySaveSystem.PendingName;
            StorySaveSystem.PendingName = null;
            // The source scene still points to Dani's Pruebas node. New games use the
            // actual narrative opening; saved games keep their recorded node below.
            if (pending == null && storyRunner.Dialogue.NodeExists("Start"))
                storyRunner.startNode = "Start";
            if (pending == null && !string.IsNullOrWhiteSpace(pendingName))
                storyRunner.VariableStorage.SetValue("$tn", pendingName);
            if (pending != null)
            {
                if (storyRunner.Dialogue.NodeExists(pending.node))
                {
                    storyRunner.autoStart = false;
                    StorySaveSystem.CurrentSlot = pending.slot;
                    StorySaveSystem.Apply(pending, storyRunner.VariableStorage);
                    bridge.resumeNode = pending.node;
                }
                else Debug.LogWarning("El nodo de la partida ya no existe: " + pending.node);
            }
            bridge.ImportOriginalControls();
        }

        private void OnDestroy()
        {
            // Yarn 3.3.2 stores delegate commands globally. Release the handler
            // before Historia is loaded again, so it never points at an old bridge.
            if (parkingCommandRegistered)
            {
                ActionInvoker.RemoveCommandHandler("play_parking_minigame");
                parkingCommandRegistered = false;
            }
            if (phoneCommandRegistered)
            {
                ActionInvoker.RemoveCommandHandler("open_phone");
                phoneCommandRegistered = false;
            }
        }

        private async void Start()
        {
            if (string.IsNullOrEmpty(resumeNode)) return;
            await YarnTask.Yield();
            await runner.RunDialogue(resumeNode);
        }

        private void Update()
        {
            if (!ParkingNarrativeBridge.IsActive && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) TogglePause();
            if (confirmSaveSlot != 0 && Time.unscaledTime > confirmUntil)
            {
                confirmSaveSlot = 0;
                if (loadPanel != null && loadPanel.activeSelf) RefreshSlotCards();
            }
        }

        public override YarnTask OnNodeEnter(string nodeName, CancellationToken token = default)
        {
            checkpoint = StorySaveSystem.Capture(nodeName, runner.VariableStorage);
            var success = StorySaveSystem.WriteAuto(checkpoint);
            ShowIndicator(success ? "Guardado automático" : "Error al autoguardar");
            UIAudioManager.Instance?.Play(success ? UISound.AutoSave : UISound.Error);
            return YarnTask.CompletedTask;
        }

        private void ImportOriginalControls()
        {
            var prefab = Resources.Load<GameObject>("TecoStoryUI");
            if (prefab == null)
            {
                Debug.LogError("Falta TecoStoryUI.prefab; ejecutar Teco Love Story > Importar interfaz original de pausa.");
                return;
            }
            var ui = Instantiate(prefab, transform);
            var hud = Required(ui.transform, "HUD");
            pausePanel = Required(ui.transform, "PausePanel").gameObject;
            loadPanel = Required(ui.transform, "StoryLoadPanel").gameObject;
            settingsPanel = Required(ui.transform, "StorySettingsPanel").gameObject;
            autosaveIndicator = Required(hud, "AutosaveIndicator").gameObject;
            indicatorText = autosaveIndicator.GetComponent<TMP_Text>();
            checkpointNote = Required(pausePanel.transform, "CheckpointNote").GetComponent<TMP_Text>();
            slotsTitle = Required(loadPanel.transform, "Title").GetComponent<TMP_Text>();

            Bind(hud, "Save", SaveManual);
            Bind(hud, "Pause", TogglePause);
            Bind(pausePanel.transform, "Resume", TogglePause);
            Bind(pausePanel.transform, "Save", SaveManual);
            Bind(pausePanel.transform, "Load", OpenLoad);
            Bind(pausePanel.transform, "Settings", OpenSettings);
            Bind(pausePanel.transform, "MainMenu", GoToMenu);
            Bind(loadPanel.transform, "BackButton", BackToPause);
            Bind(settingsPanel.transform, "BackButton", BackToPause);
            for (var index = 0; index < StorySaveSystem.SlotCount; index++)
            {
                var slot = index + 1;
                var card = Required(loadPanel.transform, "LoadSlot" + slot.ToString("00"));
                loadButtons[index] = Bind(card, "LoadButton", () => SelectSlot(slot));
                loadButtonLabels[index] = loadButtons[index].GetComponentInChildren<TMP_Text>(true);
                loadDescriptions[index] = Required(card, "Details").GetComponent<TMP_Text>();
            }
            advancers = FindObjectsByType<LineAdvancer>(FindObjectsSortMode.None);
            pausePanel.SetActive(false);
            loadPanel.SetActive(false);
            settingsPanel.SetActive(false);
            autosaveIndicator.SetActive(false);
            ImportPhoneControls(ui.transform);
        }

        private void ImportPhoneControls(Transform ui)
        {
            var prefab = Resources.Load<GameObject>("TecoPhoneUI");
            if (prefab == null) throw new InvalidOperationException("Falta TecoPhoneUI.prefab.");
            phoneRoot = Instantiate(prefab, ui).gameObject;
            phoneButton = Required(phoneRoot.transform, "PhoneButton").GetComponent<Button>();
            phoneHint = Required(phoneRoot.transform, "PhoneHint").GetComponent<TMP_Text>();
            phoneContents = Required(phoneRoot.transform, "PhoneContents").gameObject;
            phoneTitle = Required(phoneContents.transform, "PhoneTitle").GetComponent<TMP_Text>();
            phoneMessages = Required(phoneContents.transform, "PhoneMessages").GetComponent<TMP_Text>();
            phoneFinish = Required(phoneContents.transform, "PhoneFinish").GetComponent<Button>();
            phoneFinishLabel = phoneFinish.GetComponentInChildren<TMP_Text>(true);
            if (phoneButton == null || phoneHint == null || phoneTitle == null || phoneMessages == null ||
                phoneFinish == null || phoneFinishLabel == null)
                throw new InvalidOperationException("La interfaz del teléfono está incompleta.");
            phoneRoot.SetActive(false);
        }

        private async YarnTask OpenPhone()
        {
#if UNITY_EDITOR
            // The route probe skips visual presentation; the phone is exercised in Play Mode separately.
            if (FindAnyObjectByType<ChapterFlowProbe>() != null && !ChapterFlowProbe.PreviewPhone) return;
#endif
            if (phoneRoot == null) throw new InvalidOperationException("No se pudo mostrar el teléfono.");
            var storage = runner.VariableStorage;
            storage.TryGetValue<string>("$tn", out var chosenName);
            storage.TryGetValue<bool>("$tnTieneNumeroDeValentino", out var valentinoContact);
            storage.TryGetValue<bool>("$marcosTieneNumeroDeTn", out var marcosIncoming);
            storage.TryGetValue<bool>("$tnTieneNumeroDeMarcos", out var marcosOutgoing);
            var messageText = ComposePhoneMessages(valentinoContact, marcosIncoming, marcosOutgoing, chosenName);
            var hasIncoming = valentinoContact || marcosIncoming;
            var completed = false;
            phoneRoot.SetActive(true);
            phoneContents.SetActive(false);
            phoneButton.gameObject.SetActive(true);
            phoneHint.gameObject.SetActive(true);
            phoneButton.onClick.RemoveAllListeners();
            phoneButton.onClick.AddListener(() =>
            {
                phoneButton.gameObject.SetActive(false);
                phoneHint.gameObject.SetActive(false);
                phoneTitle.text = "MENSAJES";
                phoneMessages.text = messageText;
                phoneFinishLabel.text = "Terminar capítulo";
                phoneContents.SetActive(true);
                if (hasIncoming) FindAnyObjectByType<ControladorAudio>()?.PlaySfx("ui_phone_notification_01");
                phoneFinish.onClick.RemoveAllListeners();
                phoneFinish.onClick.AddListener(() =>
                {
                    completed = true;
                    phoneTitle.text = "FIN DEL CAPÍTULO 1";
                    phoneMessages.text = string.Empty;
                    phoneFinishLabel.text = "Volver al menú";
                    phoneFinish.onClick.RemoveAllListeners();
                    phoneFinish.onClick.AddListener(GoToMenu);
                });
            });
            while (!completed) await YarnTask.Yield();
        }

        public static string ComposePhoneMessages(bool valentinoContact, bool marcosIncoming,
            bool marcosOutgoing, string chosenName)
        {
            var name = string.IsNullOrWhiteSpace(chosenName) ? "T/N" : chosenName.Trim();
            var messages = new List<string>();
            if (valentinoContact) messages.Add("VALENTINO\nHolaa, soy Valentino c: El del café.");
            if (marcosIncoming) messages.Add("MARCOS\nHola " + name + ", soy Marcos.");
            if (marcosOutgoing) messages.Add("TÚ → MARCOS\nHola Marcos, soy " + name + ", tu pareja");
            return messages.Count == 0 ? "No hay mensajes nuevos." : string.Join("\n\n", messages);
        }

        public void TogglePause()
        {
            if (pausePanel == null || ParkingNarrativeBridge.IsActive) return;
            paused = !paused;
            pausePanel.SetActive(paused);
            loadPanel.SetActive(false);
            settingsPanel.SetActive(false);
            foreach (var advancer in advancers) if (advancer != null) advancer.enabled = !paused;
            UIAudioManager.Instance?.Play(paused ? UISound.OpenMenu : UISound.CloseMenu);
        }

        private void SaveManual()
        {
            if (ParkingNarrativeBridge.IsActive) return;
            if (checkpoint == null)
            {
                ShowIndicator("Podrás guardar al comenzar la historia");
                return;
            }
            OpenSlots(true);
        }

        private void OpenLoad() => OpenSlots(false);

        private void OpenSlots(bool save)
        {
            savingMode = save;
            confirmSaveSlot = 0;
            paused = true;
            foreach (var advancer in advancers) if (advancer != null) advancer.enabled = false;
            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
            loadPanel.SetActive(true);
            if (slotsTitle != null) slotsTitle.text = save ? "GUARDAR PARTIDA" : "CARGAR PARTIDA";
            RefreshSlotCards();
            UIAudioManager.Instance?.Play(UISound.OpenMenu);
        }

        private void RefreshSlotCards()
        {
            for (var index = 0; index < StorySaveSystem.SlotCount; index++)
            {
                var exists = StorySaveSystem.ReadBestForSlot(index + 1, out var record);
                loadButtons[index].interactable = savingMode || exists;
                if (loadButtonLabels[index] != null) loadButtonLabels[index].text = savingMode ? "Guardar" : "Cargar";
                loadDescriptions[index].text = exists ? StorySaveSystem.Description(record) : "Vacía";
            }
        }

        private void OpenSettings()
        {
            pausePanel.SetActive(false);
            settingsPanel.SetActive(true);
            settingsPanel.GetComponent<SettingsUI>()?.Refresh();
            UIAudioManager.Instance?.Play(UISound.OpenMenu);
        }

        private void BackToPause()
        {
            confirmSaveSlot = 0;
            loadPanel.SetActive(false);
            settingsPanel.SetActive(false);
            pausePanel.SetActive(true);
            UIAudioManager.Instance?.Play(UISound.Back);
        }

        private void SelectSlot(int slot)
        {
            if (savingMode)
            {
                if (StorySaveSystem.ReadBestForSlot(slot, out _) && confirmSaveSlot != slot)
                {
                    confirmSaveSlot = slot;
                    confirmUntil = Time.unscaledTime + 5f;
                    RefreshSlotCards();
                    loadDescriptions[slot - 1].text = "Pulsa Guardar otra vez para sobrescribir";
                    UIAudioManager.Instance?.Play(UISound.Confirm);
                    return;
                }
                confirmSaveSlot = 0;
                var success = StorySaveSystem.WriteSlot(slot, checkpoint);
                if (success) StorySaveSystem.CurrentSlot = slot;
                ShowIndicator(success ? "Partida guardada" : "Error al guardar");
                UIAudioManager.Instance?.Play(success ? UISound.Save : UISound.Error);
                if (success) BackToPause();
                return;
            }
            if (!StorySaveSystem.ReadBestForSlot(slot, out var record)) return;
            StorySaveSystem.PendingLoad = record;
            UIAudioManager.Instance?.Play(UISound.Load);
            SceneManager.LoadScene("Historia", LoadSceneMode.Single);
        }

        private void GoToMenu() => SceneManager.LoadScene("01_MainMenu", LoadSceneMode.Single);

        private void ShowIndicator(string message)
        {
            if (autosaveIndicator == null) return;
            if (indicatorText != null) indicatorText.text = message;
            autosaveIndicator.SetActive(true);
            if (hideIndicator != null) StopCoroutine(hideIndicator);
            hideIndicator = StartCoroutine(HideIndicator());
        }

        private IEnumerator HideIndicator()
        {
            yield return new WaitForSecondsRealtime(2f);
            if (autosaveIndicator != null) autosaveIndicator.SetActive(false);
            hideIndicator = null;
        }

        private static Transform Required(Transform parent, string name)
        {
            foreach (var child in parent.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            throw new InvalidOperationException("Falta el elemento original de UI: " + name);
        }

        private static Button Bind(Transform parent, string name, UnityEngine.Events.UnityAction action)
        {
            var button = Required(parent, name).GetComponent<Button>();
            if (button == null) throw new InvalidOperationException("Falta el botón original: " + name);
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
            return button;
        }
    }
}
