// Assets/Tests/PlayMode/GuideVisualsTests.cs
// Playtest: "where is the golden light?" and a blank portrait on Dr. Nadia's card.
// 1. The trail's generated sprites were cached in statics with ??=; with domain reload off they died when Play
//    stopped and the next Play drew nothing. Simulated here by destroying them and loading the hall again.
// 2. Her sprite stands at the bottom of a tall empty canvas, so the frame showed only empty space: the portrait
//    must be a crop around her (much shorter than the 512 px canvas).
using System.Collections;
using System.Linq;
using NUnit.Framework;
using RL.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RL.PlayTests
{
    public class GuideVisualsTests
    {
        const string Key = "rl_visuals_test";

        [UnityTest]
        public IEnumerator GoldenTrail_StillShows_AfterItsSpritesWereDestroyed_AndPortraitShowsNadia()
        {
            LogAssert.ignoreFailingMessages = true;
            // a test before this one may still have a scene reload pending (leaving the guide demo reloads the hall
            // one frame later and switches the save slot): let it land before we pick our slot and load
            for (int i = 0; i < 5; i++) yield return null;
            SaveSystem.Key = Key; PlayerPrefs.DeleteKey(Key);
            SaveSystem.Frozen = true;    // the hall still open (from an earlier test) must not save itself into our new slot as it closes
            float volume = AudioListener.volume; AudioListener.volume = 0f;
            try
            {
                SceneManager.LoadScene("Hall_Egypt");
                yield return WaitForTrail();
                var dot = GuideMarkers.I.GetComponentsInChildren<SpriteRenderer>(true).First().sprite;
                Assert.IsTrue(dot != null, "trail sprite on the first Play");

                // what leaving Play mode does to them with domain reload off
                foreach (var sr in GuideMarkers.I.GetComponentsInChildren<SpriteRenderer>(true))
                { if (sr.sprite != null) { Object.Destroy(sr.sprite.texture); Object.Destroy(sr.sprite); } }
                yield return null;
                PlayerPrefs.DeleteKey(Key);
                SaveSystem.Frozen = true;                                  // (Game.Awake clears it)
                SceneManager.LoadScene("Hall_Egypt");
                yield return null; yield return null;
                yield return WaitForTrail();
                var renderers = GuideMarkers.I.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.IsTrue(renderers.All(r => r.sprite != null), "every light has a live sprite on the next Play");
                Assert.IsTrue(renderers.Any(r => r.enabled && r.name.StartsWith("Trail")), "the trail is lit");
                Assert.IsTrue(renderers.First(r => r.name == "Target Ring").enabled, "ring under the crates");
                Assert.IsTrue(renderers.First(r => r.name == "Target Arrow").enabled, "arrow over the crates");

                var face = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(i => i.name == "Nadia");
                Assert.IsTrue(face.sprite != null && face.enabled, "portrait has a picture");
                Debug.Log($"[Visuals] portrait crop {face.sprite.rect}");
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Assert.Less(face.sprite.rect.height, 200f, "cropped to her head and shoulders, not the empty 512 px canvas");
            }
            finally
            {
                PlayerPrefs.DeleteKey(Key); SaveSystem.Key = SaveSystem.DefaultKey;
                AudioListener.volume = volume;
            }
        }

        static IEnumerator WaitForTrail()
        {
            float t0 = Time.realtimeSinceStartup;
            while ((GuideMarkers.I == null || GuideMarkers.Target == null) && Time.realtimeSinceStartup - t0 < 20f)
            {
                if (Panels.IsOpen) Panels.CloseForAutopilot();
                yield return null;
            }
            for (int i = 0; i < 10; i++) yield return null;
            var g = Game.I;
            Assert.IsNotNull(GuideMarkers.Target, "the first step points at the crates. State: key " + SaveSystem.Key
                + ", demo " + Autopilot.DemoMode + ", follows " + Autopilot.FollowsGuide + ", autopilot " + Autopilot.On
                + ", markers " + (GuideMarkers.I != null) + ", step " + Hud.OnboardingStep + ", coach " + Coach.Active
                + ", panel " + Panels.OpenName + ", tutorialDone " + (g != null && g.Save.tutorialDone)
                + ", active " + (g?.Save.active?.caseId) + ", timeScale " + Time.timeScale);
        }
    }
}
