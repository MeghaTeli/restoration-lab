// Assets/Scripts/Presentation/Systems/SaveSystem.cs
// Stores the save JSON in PlayerPrefs. PlayerPrefs works the same on Android, Windows and WebGL
// (on WebGL it is kept in the browser's IndexedDB), so there is no file-system sync to get wrong.
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public static class SaveSystem
    {
        public const string DefaultKey = "restoration_lab_save_v1";
        /// <summary>The PlayerPrefs key. Tests (the guide bot) use their own, so they never touch your real save.</summary>
        public static string Key = DefaultKey;
        /// <summary>The guide demo (F7) plays on this key, so your own museum is never touched.</summary>
        public const string DemoKey = "restoration_lab_guide_demo";
        /// <summary>True while the scene is being swapped (guide demo on/off): nothing is written to the wrong slot.</summary>
        public static bool Frozen;

        public static SaveData Load() => SaveCodec.FromJson(PlayerPrefs.GetString(Key, ""));

        public static void Write(SaveData s)
        {
            if (Frozen) return;
            PlayerPrefs.SetString(Key, SaveCodec.ToJson(s));
            PlayerPrefs.Save();
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
