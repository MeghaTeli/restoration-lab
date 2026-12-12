// Assets/Tests/PlayMode/SmoothScrollTests.cs
// Playtest: the Settings list jumped on each wheel notch. One notch must now glide over several frames,
// land about one row further, and stop at the ends.
using System.Collections;
using NUnit.Framework;
using RL.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RL.PlayTests
{
    public class SmoothScrollTests
    {
        [UnityTest]
        public IEnumerator SettingsList_WheelNotch_GlidesAndStopsAtTheEnds()
        {
            LogAssert.ignoreFailingMessages = true;
            string yours = PlayerPrefs.GetString(SaveSystem.DefaultKey, null);
            float volume = AudioListener.volume; AudioListener.volume = 0f;
            try
            {
                SceneManager.LoadScene("Hall_Egypt");
                while (Game.I == null || Hud.I == null) yield return null;
                yield return null;
                Panels.ShowSettings();
                yield return null; yield return null;
                var smooth = Object.FindAnyObjectByType<SmoothScroll>();
                Assert.IsNotNull(smooth, "the settings list scrolls smoothly");
                var rect = smooth.GetComponent<ScrollRect>();
                Canvas.ForceUpdateCanvases();
                float max = rect.content.rect.height - rect.viewport.rect.height;
                Assume.That(max > 200f, "list taller than the window");

                var e = new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -6f) };   // one notch down
                float start = rect.content.anchoredPosition.y;
                smooth.OnScroll(e);
                yield return null;
                float afterOne = rect.content.anchoredPosition.y - start;
                Assert.Greater(afterOne, 0f, "it starts moving at once");
                Assert.Less(afterOne, 100f, "but does not jump the whole way in one frame");
                for (int i = 0; i < 60; i++) yield return null;
                Assert.AreEqual(start + 120f, rect.content.anchoredPosition.y, 1f, "one notch = one row");

                for (int i = 0; i < 40; i++) smooth.OnScroll(e);                 // spin the wheel hard
                for (int i = 0; i < 90; i++) yield return null;
                Assert.AreEqual(max, rect.content.anchoredPosition.y, 1f, "stops at the bottom");
                e.scrollDelta = new Vector2(0, 6f);
                for (int i = 0; i < 40; i++) smooth.OnScroll(e);
                for (int i = 0; i < 90; i++) yield return null;
                Assert.AreEqual(0f, rect.content.anchoredPosition.y, 1f, "and at the top");
            }
            finally
            {
                if (yours != null) PlayerPrefs.SetString(SaveSystem.DefaultKey, yours);
                AudioListener.volume = volume;
            }
        }
    }
}
