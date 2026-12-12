// Assets/Scripts/Presentation/Systems/ScreenshotKey.cs
// F12 saves a screenshot to Pictures\Restoration Lab (guide Day 29: the itch.io page needs 3-5 real screenshots;
// players can use it too). The file name has the date and time; the game says where it went, one frame later so
// the message is not in the picture.
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RL.Presentation
{
    public class ScreenshotKey : MonoBehaviour
    {
        public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Restoration Lab");

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || !k.f12Key.wasPressedThisFrame) return;
            try
            {
                Directory.CreateDirectory(Folder);
                string path = Path.Combine(Folder, $"RestorationLab_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png");
                ScreenCapture.CaptureScreenshot(path);               // written at the end of this frame, with the UI
                StartCoroutine(Saved());
            }
            catch (Exception e) { Debug.LogWarning("Screenshot: " + e.Message); }
        }

        IEnumerator Saved()
        {
            yield return new WaitForEndOfFrame();
            yield return null;
            AudioManager.Play("ui_tap");
            if (Game.I != null) Game.I.Say($"Screenshot saved to Pictures\\Restoration Lab ({Screen.width}x{Screen.height}).");
        }
    }
}
