// Assets/Tests/PlayMode/StoreroomAndMopTests.cs
// Playtest: "she took the mop but never put it back", "she took the artifact but it is not visible", and "at the
// storeroom all pieces should be visible and she chooses which one to take".
using System.Collections;
using System.Linq;
using NUnit.Framework;
using RL.Core;
using RL.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RL.PlayTests
{
    public class StoreroomAndMopTests
    {
        const string Key = "rl_storeroom_test";

        static IEnumerator FreePlayHall()
        {
            SaveSystem.Key = Key; PlayerPrefs.DeleteKey(Key);
            SceneManager.LoadScene("Hall_Egypt");
            while (Game.I == null || Hud.I == null || PlayerController.I == null) yield return null;
            yield return null;
            var s = Game.I.Save;
            s.tutorialDone = true;                                         // past the first case and every lesson
            foreach (var id in new[] { "case", "closed", "hud", "tour", "litter", "upgrades", "orders", "staff", "night" }) Tips.MarkDone(s, id);
            for (int i = 0; i < 10; i++) { if (Panels.IsOpen) Panels.CloseForAutopilot(); yield return null; }
        }

        [UnityTest]
        public IEnumerator Storeroom_ShowsEveryPiece_AndYouChooseWhichToTake()
        {
            LogAssert.ignoreFailingMessages = true;
            float volume = AudioListener.volume; AudioListener.volume = 0f;
            try
            {
                yield return FreePlayHall();
                var g = Game.I; var s = g.Save;
                var ids = g.Catalog.Take(3).ToArray();
                foreach (var id in ids) Storeroom.Put(s, id);
                var store = Station.All.OfType<StoreroomStation>().First();
                Assert.AreEqual("Open the storeroom (3)", store.CurrentVerb().Text);
                store.Use();
                yield return null;
                Assert.AreEqual("Storeroom", Panels.OpenName, "Space at the shelf opens the storeroom");
                var rows = Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Where(i => i.name.StartsWith("Row ") && ids.Any(id => i.name == "Row " + id)).ToArray();
                Assert.AreEqual(3, rows.Length, "every stored piece is shown");
                Assert.IsTrue(rows.All(r => r.transform.Find("Picture/Art").GetComponent<Image>().sprite != null), "each with its picture");
                // choose the second one
                var take = rows.First(r => r.name == "Row " + ids[1]).transform.Find("Take").GetComponent<Button>();
                take.onClick.Invoke();
                yield return null;
                Assert.IsFalse(Panels.IsOpen, "the panel closes");
                Assert.AreEqual(ids[1], s.carriedCommission, "Maya carries the piece she chose");
                Assert.AreEqual(2, s.storeroom.Count);
                // and you can see it: the piece is drawn on her
                yield return null;
                var art = PlayerController.I.stack.transform.Find("Artifact").GetComponent<SpriteRenderer>();
                Assert.IsTrue(art.enabled && art.sprite != null, "the piece in her hands is drawn");
                // with the mop in hand there is no tray: it floats over her head, still drawn
                g.HasMop = true;
                for (int i = 0; i < 3; i++) yield return null;
                Assert.IsTrue(art.enabled && art.sprite != null);
                Assert.Greater(art.transform.localPosition.y, 0.5f, "over her head while she holds the mop");
                g.HasMop = false;
                // Space at the shelf while carrying puts it back
                store.Use();
                Assert.IsNull(s.carriedCommission);
                Assert.AreEqual(3, s.storeroom.Count);
            }
            finally { PlayerPrefs.DeleteKey(Key); SaveSystem.Key = SaveSystem.DefaultKey; AudioListener.volume = volume; }
        }

        [UnityTest]
        public IEnumerator CleanFloor_WithTheMopInHand_GuideSaysPutItBack()
        {
            LogAssert.ignoreFailingMessages = true;
            float volume = AudioListener.volume; AudioListener.volume = 0f;
            try
            {
                yield return FreePlayHall();
                var g = Game.I;
                foreach (var l in Station.All.OfType<LitterStation>().ToArray()) l.Sweep(byStaff: false);
                g.HasMop = true;
                for (int i = 0; i < 10; i++) yield return null;
                var mop = Station.All.OfType<MopStation>().First();
                Assert.AreEqual(0, g.Litter);
                Assert.AreEqual(mop, GuideMarkers.Target, "the golden lights lead back to the bucket");
                StringAssert.Contains("Put the mop back", Hud.GuideLine ?? "", "Dr. Nadia asks for the mop back");
                mop.Use();
                for (int i = 0; i < 5; i++) yield return null;
                Assert.IsFalse(g.HasMop);
                Assert.IsFalse((Hud.GuideLine ?? "").Contains("mop"), "and stops asking");
            }
            finally { PlayerPrefs.DeleteKey(Key); SaveSystem.Key = SaveSystem.DefaultKey; AudioListener.volume = volume; }
        }
    }
}
