// Assets/Tests/PlayMode/JournalClipTests.cs
// Playtest: the How to play clips were too small to follow, "this should be clickable so the user can see an enlarged view".
using System.Collections;
using NUnit.Framework;
using RL.Core;
using RL.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RL.PlayTests
{
    public class JournalClipTests
    {
        const string Key = "rl_journal_clip_test";

        [UnityTest]
        public IEnumerator HowToPlay_ClickAClip_ShowsItLarge_AndAClickCloses()
        {
            LogAssert.ignoreFailingMessages = true;
            float volume = AudioListener.volume; AudioListener.volume = 0f;
            try
            {
                SaveSystem.Key = Key; PlayerPrefs.DeleteKey(Key);
                SceneManager.LoadScene("Hall_Egypt");
                while (Game.I == null || Hud.I == null || PlayerController.I == null) yield return null;
                yield return null;
                var s = Game.I.Save; s.tutorialDone = true;
                foreach (var id in new[] { "case", "closed", "hud", "tour", "litter", "upgrades", "orders", "staff", "night" }) Tips.MarkDone(s, id);
                for (int i = 0; i < 10; i++) { if (Panels.IsOpen) Panels.CloseForAutopilot(); yield return null; }

                Panels.ShowJournal(0);
                yield return null;
                var panel = GameObject.Find("Panel Journal");
                Assert.IsNotNull(panel, "the Journal is open");
                var frame = panel.transform.Find("Card/Scroll/Content/Page shards/Clip") ?? FindDeep(panel.transform, "Page shards")?.Find("Clip");
                Assert.IsNotNull(frame, "the first page has its clip");
                var still = frame.Find("Video").GetComponent<RawImage>();
                var uv = still.uvRect;
                for (int i = 0; i < 30; i++) yield return null;
                Assert.AreEqual(uv, still.uvRect, "in the list the clip is a still until clicked");
                Assert.IsNotNull(frame.Find("Play"), "with a play button");
                var button = frame.GetComponent<Button>();
                Assert.IsNotNull(button, "the clip can be clicked");
                button.onClick.Invoke();
                yield return null;
                var big = panel.transform.Find("Enlarged shards");
                Assert.IsNotNull(big, "clicking shows the clip large");
                var video = big.Find("Card/Clip/Video").GetComponent<RawImage>();
                Assert.IsNotNull(video.texture, "the large view shows the clip");
                var first = video.uvRect;
                for (int i = 0; i < 60 && video.uvRect == first; i++) yield return null;
                Assert.AreNotEqual(first, video.uvRect, "and plays it");
                Assert.Greater(((RectTransform)big.Find("Card/Clip")).rect.width, 1200f, "it is large");
                Assert.AreEqual(1f, big.Find("Card").GetComponent<Image>().color.a, 0.001f, "on a solid card: nothing shows through the text");
                Assert.AreEqual(panel.transform.childCount - 1, big.GetSiblingIndex(), "on top of the Journal");
                big.GetComponent<Button>().onClick.Invoke();
                yield return null;
                Assert.IsNull(panel.transform.Find("Enlarged shards"), "a click closes the large view");
                Assert.IsTrue(Panels.IsOpen, "and the Journal stays open");
            }
            finally
            {
                AudioListener.volume = volume;
                if (Panels.IsOpen) Panels.CloseForAutopilot();
                PlayerPrefs.DeleteKey(Key); SaveSystem.Key = SaveSystem.DefaultKey;
            }
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
            return null;
        }
    }
}
