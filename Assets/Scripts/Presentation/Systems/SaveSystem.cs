// Assets/Scripts/Presentation/Systems/SaveSystem.cs
// Stores the save JSON in PlayerPrefs. PlayerPrefs works the same on Android, Windows and WebGL
// (on WebGL it is kept in the browser's IndexedDB), so there is no file-system sync to get wrong.
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public static class SaveSystem
    {
        const string Key = "restoration_lab_save_v1";

        public static SaveData Load() => SaveCodec.FromJson(PlayerPrefs.GetString(Key, ""));

        public static void Write(SaveData s)
        {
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
