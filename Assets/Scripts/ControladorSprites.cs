using System;
using System.Threading;
using System.Collections.Generic; //Habilita Serializable
using UnityEngine;
using Yarn.Unity;

public class ControladorSprites : MonoBehaviour
{
    
    [Serializable]
    //Catalogación de sprites en emociones
    public struct SpriteEntry
    {
        public string emocion;
        public Sprite sprite;
    }

    //Sprite en escena
    [Header("Sprite en escena")]
    [SerializeField] private SpriteRenderer targetSprite;
    
    //Lista de sprites
    [Header("Sprites")]
    [SerializeField] private List<SpriteEntry> sprites = new();
    
    //Diccionario que junta emoción y sprite
    private Dictionary<string, Sprite> spriteLookup;
    
    //ANIMACIONES
    [Header("Animaciones")]    
    [SerializeField] private Animator targetAnimator;
    [SerializeField] private float defaultWaitSeconds = 0.35f;


    private void Awake()
    {
        //SPRITES
        //Del diccionario creado, crea uno nuevo y este no distingue mayúsculas o minúsculas
        spriteLookup = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in sprites)
        {
            //Ignora entradas vacías y evita excepciones si se repite una clave,
            //sobreescribiendo en lugar de lanzar error.
            if (!string.IsNullOrWhiteSpace(entry.emocion) && entry.sprite != null)
            {
                spriteLookup[entry.emocion] = entry.sprite;
            }
        }
    }

    //SPRITES
    // Uso en Yarn <<set_sprite emocion>>
    [YarnCommand("set_sprite")]
    public void SetSprite(string emocion)
    {
        if (spriteLookup.TryGetValue(emocion, out var nextSprite))
        {
            targetSprite.sprite = nextSprite;
        }
        //Mensaje de advertencia si no está el sprite
        else
        {
            Debug.LogWarning($"[{name}] No se encontró el sprite para '{emocion}'.", this);
        }
    }

    //SPRITES
    //Uso en Yarn: <<flip_sprite true>> o <<flip_sprite false>>
    //[YarnCommand("flip_sprite")]
    //public void FlipSprite(bool flipX)
    //<summary>
    //{
    //</summary>
    //<param name="visible"></param>
        //if (targetSprite != null)
        //{
            //targetSprite.flipX = flipX;
        //}
    //}

    //SPRITES
    // Uso en Yarn: <<set_sprite_visible game object false>>
    [YarnCommand("set_sprite_visible")]
    public void SetVisible(bool visible)
    {
        if (targetSprite != null)
        {
            targetSprite.enabled = visible;
        }
    }

    //ANIMACIÓN
    // Dispara un Trigger en el Animator: <<anim_trigger PersonajeActual "ToHappy">>
    [YarnCommand("anim_trigger")]
    public void TriggerAnimation(string triggerName)
    {
        //Si no se encuentra el nombre, se regresa
        if (string.IsNullOrWhiteSpace(triggerName))
            return;

            //Limpia el string antes de cambiarlo otra vez
        targetAnimator.ResetTrigger(triggerName);
        targetAnimator.SetTrigger(triggerName);
    }

    // Activa o desactiva un parámetro Bool: <<anim_bool PersonajeActual "IsTalking" true>>
    [YarnCommand("anim_bool")]
    public void SetBoolAnimation(string paramName, bool value)
    {
        //Si no se encuentra el nombre, se regresa
        if (string.IsNullOrWhiteSpace(paramName))
            return;

            //Establece el bool
        targetAnimator.SetBool(paramName, value);
    }


    // Dispara un Trigger y espera un tiempo antes de continuar la siguiente línea de Yarn
    // Uso: <<anim_wait PersonajeActual "ToSad" 0.4>>
    [YarnCommand("anim_wait")]
    public async YarnTask TriggerAndWait(string triggerName, float waitSeconds = -1f)
    {
        //Si no encuentra el nombre, se regresa
        if (!string.IsNullOrWhiteSpace(triggerName))
        {
            targetAnimator.ResetTrigger(triggerName);
            targetAnimator.SetTrigger(triggerName);
        }

        //Duración de espera
        float duration = waitSeconds >= 0f ? waitSeconds : defaultWaitSeconds;
        if (duration > 0f)
        {
            await YarnTask.Delay(System.TimeSpan.FromSeconds(duration));
        }
    }    

    public void CaptureVisualState(out string spriteId, out bool visible)
    {
        spriteId = null;
        visible = targetSprite != null && targetSprite.enabled;
        foreach (var entry in sprites)
            if (targetSprite != null && entry.sprite == targetSprite.sprite)
            { spriteId = entry.emocion; break; }
    }

    public void RestoreVisualState(string spriteId, bool visible)
    {
        if (!string.IsNullOrEmpty(spriteId)) SetSprite(spriteId);
        SetVisible(visible);
    }
}
