using System;
using System.Collections.Generic;
using CsvHelper.Configuration.Attributes;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public class ControladorEscenas : MonoBehaviour
{
    [Serializable]
    public struct BackgroundEntry
    {
        public string backgroundId;
        public Sprite sprite;
    }

    [Header("Componentes de fondo")]
    [SerializeField] private SpriteRenderer worldRenderer;
    [SerializeField] private Animator transitionAnimator;

    [Header("Catálogo de fondos")]
    [SerializeField] private List<BackgroundEntry> backgrounds = new();

    private Dictionary<string, Sprite> backgroundLookup;

    //IMÁGENES DESBLOQUEABLES
    [Serializable]
    public struct CinematicEntry
    {
        public string cinematicId;
        public Sprite imagen;
    }

    [HeaderPrefix("Imágenes Desbloqueables")]
    [SerializeField] private SpriteRenderer iamgenRenderer;
    [Header("Catálogo de Imágenes Desbloqueables")]
    [SerializeField] private List<CinematicEntry> imagenes = new();

    private Dictionary<string, Sprite> cutsceneLookup;



    private void Awake()
    {
        backgroundLookup = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in backgrounds)
        {
            if (!string.IsNullOrWhiteSpace(entry.backgroundId) && entry.sprite != null)
            {
                backgroundLookup[entry.backgroundId] = entry.sprite;
            }
        }

        cutsceneLookup = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in imagenes)
        {
            if (!string.IsNullOrWhiteSpace(entry.cinematicId) && entry.imagen != null)
            {
                cutsceneLookup[entry.cinematicId] = entry.imagen;
            }
        }
    }

    // Cambia el fondo: <<set_bg ControladordeEscenas "Auditorio2">>
    [YarnCommand("set_bg")]
    public void SetBackground(string backgroundId)
    {
        if (string.IsNullOrWhiteSpace(backgroundId))
            return;

        if (!backgroundLookup.TryGetValue(backgroundId, out var nextSprite))
        {
            Debug.LogWarning($"[{name}] No se encontró el fondo '{backgroundId}'.", this);
            return;
        }

        ApplySprite(nextSprite);
    }

    // Cambia el fondo y dispara un Trigger de transición en el Animator si existe
    // Uso: <<set_bg_anim ControladordeEscenas "cafeteria" "FadeIn">>
    [YarnCommand("set_bg_anim")]
    public void SetBackgroundWithTrigger(string backgroundId, string triggerName)
    {
        SetBackground(backgroundId);

        if (transitionAnimator != null && !string.IsNullOrWhiteSpace(triggerName))
        {
            transitionAnimator.ResetTrigger(triggerName);
            transitionAnimator.SetTrigger(triggerName);
        }
    }

    // Muestra u oculta el fondo: <<set_bg_visible FondoController false>>
    [YarnCommand("set_bg_visible")]
    public void SetVisible(bool visible)
    {
        if (worldRenderer != null)
            worldRenderer.enabled = visible;
    }

    // Cambia el fondo y espera unos segundos antes de continuar el diálogo
  // Uso: <<set_bg_wait ControladordeEscenas "playa" 0.5>>
[YarnCommand("set_bg_wait")]
public async YarnTask SetBackgroundAndWait(string backgroundId, float waitSeconds)
{
    SetBackground(backgroundId);

    if (waitSeconds > 0f)
    {
        await YarnTask.Delay(TimeSpan.FromSeconds(waitSeconds));
    }
}

    private void ApplySprite(Sprite sprite)
    {
        bool assigned = false;

        if (worldRenderer != null)
        {
            worldRenderer.sprite = sprite;
            assigned = true;
        }

        if (!assigned)
        {
            Debug.LogWarning($"[{name}] BackgroundController no tiene ni SpriteRenderer ni UI.Image asignado.", this);
        }
    }

    // Uso en Yarn: <<set_cutscene CutsceneController "prologo_01">>
    [YarnCommand("set_cutscene")]
    public void SetCutscene(string cinematicId)
    {
        if (iamgenRenderer == null)
        {
            Debug.LogWarning($"[{name}] CutsceneController no tiene SpriteRenderer asignado.", this);
            return;
        }

        if (cutsceneLookup.TryGetValue(cinematicId, out var nextSprite))
        {
            iamgenRenderer.sprite = nextSprite;
        }
        else
        {
            Debug.LogWarning($"[{name}] No se encontró la cinemática para '{cinematicId}'.", this);
        }
    }

    // Uso en Yarn: <<set_cutscene_visible CutsceneController false>>
    [YarnCommand("set_cutscene_visible")]
    public void SetVisibleImagenes(bool visible)
    {
        if (iamgenRenderer != null)
        {
            iamgenRenderer.enabled = visible;
        }
    }

    public void CaptureVisualState(out string backgroundId, out bool backgroundVisible,
        out string cinematicId, out bool cinematicVisible)
    {
        backgroundId = null;
        backgroundVisible = worldRenderer != null && worldRenderer.enabled;
        cinematicId = null;
        cinematicVisible = iamgenRenderer != null && iamgenRenderer.enabled;
        foreach (var entry in backgrounds)
            if (worldRenderer != null && entry.sprite == worldRenderer.sprite)
            { backgroundId = entry.backgroundId; break; }
        foreach (var entry in imagenes)
            if (iamgenRenderer != null && entry.imagen == iamgenRenderer.sprite)
            { cinematicId = entry.cinematicId; break; }
    }

    public void RestoreVisualState(string backgroundId, bool backgroundVisible,
        string cinematicId, bool cinematicVisible)
    {
        if (!string.IsNullOrEmpty(backgroundId)) SetBackground(backgroundId);
        SetVisible(backgroundVisible);
        if (!string.IsNullOrEmpty(cinematicId)) SetCutscene(cinematicId);
        SetVisibleImagenes(cinematicVisible);
    }
}
