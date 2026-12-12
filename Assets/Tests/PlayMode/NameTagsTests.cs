// Assets/Tests/PlayMode/NameTagsTests.cs
// Playtest: name badges on everyone at once cluttered the hall. They now show only when needed: near Maya, for a
// newcomer, or when Dr. Nadia talks about them, and never on top of each other.
using System.Collections;
using System.Linq;
using NUnit.Framework;
using RL.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RL.PlayTests
{
    public class NameTagsTests
    {
        const string Key = "rl_nametags_test";

        static RectTransform[] Visible()
        {
            var layer = Hud.I.Root.Find("Name Tags");
            return layer == null ? new RectTransform[0]
                 : layer.Cast<RectTransform>().Where(t => t.gameObject.activeSelf && t.GetComponent<CanvasGroup>().alpha > 0.5f).ToArray();
        }

        [UnityTest]
        public IEnumerator Badges_ShowOnlyNearMaya_AndNeverOverlap()
        {
            LogAssert.ignoreFailingMessages = true;
            SaveSystem.Key = Key; PlayerPrefs.DeleteKey(Key);
            float volume = AudioListener.volume; AudioListener.volume = 0f;
            try
            {
                SceneManager.LoadScene("Hall_Egypt");
                while (Game.I == null || Hud.I == null || PlayerController.I == null) yield return null;
                for (int i = 0; i < 20; i++) { if (Panels.IsOpen) Panels.CloseForAutopilot(); yield return null; }
                yield return new WaitForSecondsRealtime(1.5f);

                var staff = Object.FindObjectsByType<Staff>(FindObjectsSortMode.None).Where(s => s.gameObject.activeInHierarchy).ToArray();
                Assume.That(staff.Length > 0, "some staff in the hall");
                var maya = PlayerController.I.transform;
                var far = staff.Where(s => Vector2.Distance(s.transform.position, maya.position) > 3f).ToArray();
                int shownFar = Visible().Count(t => far.Any(s => t.name.Contains(Label(s))));
                Debug.Log($"[NameTags] staff {staff.Length}, far {far.Length}, badges shown {Visible().Length}: {string.Join(", ", Visible().Select(v => v.name))}");
                Assert.AreEqual(0, shownFar, "no badges over people far from Maya");

                // walk up to one of them while the first-case guide runs: still no badge (focus on the guide)
                var who = staff[0];
                var rb = maya.GetComponent<Rigidbody2D>();
                var spot = who.transform.position + new Vector3(0.4f, -0.3f, 0);
                if (rb != null) rb.position = spot; maya.position = spot;
                Assert.IsTrue(GuideFocus.On, "a new game starts with the guide");
                for (int i = 0; i < 40; i++) { if (rb != null) rb.position = spot; yield return null; }
                Assert.IsFalse(Visible().Any(t => t.name.Contains(Label(who))), "no badge while Dr. Nadia guides (only what she shows)");
                Assert.IsTrue(PlayerController.I.Nearest == null || PlayerController.I.Nearest == GuideFocus.Target
                              || PlayerController.I.Nearest is CrateStation, "only the guided station can be used");

                // free play (first case and every lesson done): walking up shows the badge
                var s = Game.I.Save;
                s.tutorialDone = true;
                foreach (var id in new[] { "case", "closed", "hud", "tour", "litter", "upgrades", "orders", "staff", "night" }) RL.Core.Tips.MarkDone(s, id);
                for (int i = 0; i < 5; i++) yield return null;
                Assert.IsFalse(GuideFocus.On, "free play");
                float t0 = Time.realtimeSinceStartup;
                while (!Visible().Any(t => t.name.Contains(Label(who))) && Time.realtimeSinceStartup - t0 < 3f)
                { if (rb != null) rb.position = who.transform.position + new Vector3(0.4f, -0.3f, 0); yield return null; }
                Debug.Log($"[NameTags] near {Label(who)}: shown {string.Join(", ", Visible().Select(v => v.name))}");
                Assert.IsTrue(Visible().Any(t => t.name.Contains(Label(who))), "her badge shows when Maya is next to " + Label(who));

                // never two badges on top of each other
                var rects = Visible().Select(Rect).ToArray();
                for (int i = 0; i < rects.Length; i++) for (int j = i + 1; j < rects.Length; j++)
                    Assert.IsFalse(rects[i].Overlaps(rects[j]), "two badges overlap");
            }
            finally
            {
                PlayerPrefs.DeleteKey(Key); SaveSystem.Key = SaveSystem.DefaultKey;
                AudioListener.volume = volume;
            }
        }

        static string Label(Staff s) => s.role == Staff.Role.Cleaner ? "Cleaner" : s.role == Staff.Role.Courier ? "Courier"
                                      : s.role == Staff.Role.Digger ? "Digger" : s.role == Staff.Role.Restorer ? "Restorer" : "Ticket clerk";

        static Rect Rect(RectTransform rt)
        {
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }
    }
}
