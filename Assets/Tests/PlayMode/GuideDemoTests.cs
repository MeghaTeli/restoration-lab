// Assets/Tests/PlayMode/GuideDemoTests.cs
// F7 guide demo: it starts a brand-new museum on its own save slot, Maya follows the lessons (and waits on each card
// so you can read it), and F7 again brings back your own museum exactly as it was.
using System.Collections;
using NUnit.Framework;
using RL.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RL.PlayTests
{
    public class GuideDemoTests
    {
        [UnityTest]
        public IEnumerator GuideDemo_PlaysFreshMuseum_AndLeavesYourSaveAlone()
        {
            LogAssert.ignoreFailingMessages = true;
            string yours = PlayerPrefs.GetString(SaveSystem.DefaultKey, null);   // put back at the end, whatever happens
            float volume = AudioListener.volume;
            AudioListener.volume = 0f;
            try
            {
                SaveSystem.Key = SaveSystem.DefaultKey;
                SceneManager.LoadScene("Hall_Egypt");
                while (Game.I == null || Autopilot.I == null || Hud.I == null) yield return null;
                yield return null;
                Game.I.Save.coins = 4321; Game.I.Persist();          // a museum that is clearly "yours"
                string before = PlayerPrefs.GetString(SaveSystem.DefaultKey);

                Autopilot.I.SwitchDemo();
                yield return null; yield return null;
                while (Game.I == null || Autopilot.I == null || Hud.I == null) yield return null;
                float t0 = Time.realtimeSinceStartup;
                while (!Autopilot.On && Time.realtimeSinceStartup - t0 < 5f) yield return null;
                Assert.IsTrue(Autopilot.DemoMode, "demo mode on");
                Assert.IsTrue(Autopilot.On, "Maya plays by herself in the demo");
                Assert.AreEqual(SaveSystem.DemoKey, SaveSystem.Key);
                Assert.AreNotEqual(4321, Game.I.Save.coins, "the demo is a brand-new museum");
                Assert.IsFalse(Game.I.Save.tutorialDone);

                // she reaches the first lesson card and gives you time to read it
                t0 = Time.realtimeSinceStartup;
                while (!Coach.Active && Time.realtimeSinceStartup - t0 < 90f) yield return null;
                Assert.IsTrue(Coach.Active, "the first lesson appears in the demo");
                string first = Coach.LessonId + Coach.StepIndex;
                float shown = Time.realtimeSinceStartup;
                while (Coach.Active && Coach.LessonId + Coach.StepIndex == first && Time.realtimeSinceStartup - shown < 30f) yield return null;
                Assert.Greater(Time.realtimeSinceStartup - shown, 1.5f, "the card stays up long enough to read");
                Debug.Log($"[GuideDemo] first card '{first}' read for {Time.realtimeSinceStartup - shown:0.0}s");

                Autopilot.I.SwitchDemo();
                yield return null; yield return null;
                while (Game.I == null || Autopilot.I == null) yield return null;
                yield return null;
                Assert.IsFalse(Autopilot.DemoMode);
                Assert.IsFalse(Autopilot.On, "back in your museum you are in control");
                Assert.AreEqual(SaveSystem.DefaultKey, SaveSystem.Key);
                Assert.AreEqual(4321, Game.I.Save.coins, "your museum came back as it was");
                Assert.AreEqual(before.Length > 0, PlayerPrefs.GetString(SaveSystem.DefaultKey).Length > 0);
                Assert.IsFalse(PlayerPrefs.HasKey(SaveSystem.DemoKey), "the demo slot is cleared");
            }
            finally
            {
                if (Autopilot.DemoMode && Autopilot.I != null) Autopilot.I.SwitchDemo();
                SaveSystem.Key = SaveSystem.DefaultKey;
                SaveSystem.Frozen = false;
                Autopilot.FollowsGuide = false;
                if (yours != null) PlayerPrefs.SetString(SaveSystem.DefaultKey, yours); else PlayerPrefs.DeleteKey(SaveSystem.DefaultKey);
                PlayerPrefs.DeleteKey(SaveSystem.DemoKey);
                PlayerPrefs.Save();
                Time.timeScale = 1f;
                AudioListener.volume = volume;
            }
        }
    }
}
