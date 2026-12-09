using System;
using UnityEngine;

namespace TecoLoveStory.Audio
{
    public enum UISound { Hover, Click, Confirm, Cancel, Back, Error, Locked, Unlocked, PageTurn, Save, AutoSave, Load, OpenMenu, CloseMenu, CharacterUnlock, IllustrationUnlock }

    [Serializable]
    public sealed class UISoundEntry
    {
        public UISound sound;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = .35f;
    }

    [CreateAssetMenu(menuName = "Teco Love Story/UI Audio Profile")]
    public sealed class UIAudioProfile : ScriptableObject
    {
        public UISoundEntry[] entries;

        public UISoundEntry Find(UISound sound)
        {
            if (entries == null) return null;
            foreach (var entry in entries) if (entry != null && entry.sound == sound) return entry;
            return null;
        }
    }
}
