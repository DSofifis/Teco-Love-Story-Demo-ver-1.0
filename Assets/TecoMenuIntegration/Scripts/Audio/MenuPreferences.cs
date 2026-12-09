using UnityEngine;

namespace TecoLoveStory.Audio
{
    public static class MenuPreferences
    {
        private const string Prefix = "TecoMenuIntegration.";
        public static float Music
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Music", .8f));
            set { PlayerPrefs.SetFloat(Prefix + "Music", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }
        public static float Effects
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Effects", .7f));
            set { PlayerPrefs.SetFloat(Prefix + "Effects", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }
        public static int Speed
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Speed", 1), 0, 2);
            set { PlayerPrefs.SetInt(Prefix + "Speed", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }
    }
}
