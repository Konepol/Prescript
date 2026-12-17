using System;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The text language, English or Thai, switched with L on the title screen and in the pause menu and kept between
    /// sessions. Only slips have Thai text so far; everything else stays English.
    /// </summary>
    public static class Lang
    {
        const string PrefKey = "prescript.lang";
        static int thai = -1;

        public static event Action Changed;

        public static bool Thai
        {
            get
            {
                if (thai < 0) thai = PlayerPrefs.GetInt(PrefKey, 0);
                return thai == 1;
            }
        }

        public static void Toggle()
        {
            thai = Thai ? 0 : 1;
            PlayerPrefs.SetInt(PrefKey, thai);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>The Thai text when Thai is chosen and a translation exists, otherwise the English.</summary>
        public static string Pick(string en, string th) => Thai && !string.IsNullOrEmpty(th) ? th : en;

        /// <summary>The hint for the language key, showing which language a press switches to.</summary>
        public static string KeyHint => Thai ? "[L] ENGLISH" : "[L] ภาษาไทย";
    }
}
