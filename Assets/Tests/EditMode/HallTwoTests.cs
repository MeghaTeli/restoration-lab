// Assets/Tests/EditMode/HallTwoTests.cs
// Hall II (Rome): its six cases, when they become available, where they are displayed, and its first-case guide.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class HallTwoTests
    {
        static Dictionary<string, CaseDef> Cases() => TestCases.Catalog().ToDictionary(id => id, TestCases.Load);
        static HallLayout Layout() => HallLayout.Parse(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Halls/hall_egypt").text);

        static SaveData HallIDone(Dictionary<string, CaseDef> cases, bool displayed)
        {
            var s = SaveCodec.Fresh();
            foreach (var c in cases.Values.Where(c => c.Hall == 1))
            {
                s.cases[c.Id] = new CaseRecord { done = true, quality = 2 };
                if (displayed) s.displayed.Add(c.Id); else s.waiting.Add(c.Id);
            }
            s.tutorialDone = true;
            return s;
        }

        [Test] public void RomanCases_AreHallTwo_AndFitItsDisplays()
        {
            var cases = Cases();
            var roman = cases.Values.Where(c => c.Hall == 2).ToList();
            CollectionAssert.AreEqual(new[] { "R1", "R2", "R3", "R4", "R5", "R6" }, roman.Select(c => c.Id));
            Assert.IsTrue(cases.Values.Where(c => c.Id[0] != 'R').All(c => c.Hall == 1), "Egyptian cases stay in Hall I");
            var h = Layout();
            foreach (var display in new[] { "plinth", "showcase" })
                Assert.AreEqual(h.ByRole(display).Count(), roman.Count(c => c.Display == display), "one Hall II " + display + " per artifact");
        }

        [Test] public void RomanCases_WaitUntilHallIIsOnDisplay()
        {
            var cases = Cases();
            var s = HallIDone(cases, displayed: false);
            Assert.IsNull(Progression.NextCase(TestCases.Catalog(), s, cases), "Hall I finished but not displayed: nothing new yet");
            Assert.IsFalse(Progression.HallOpen(2, s, cases));
            Assert.AreEqual(1, Progression.CurrentHall(s, cases));
            s = HallIDone(cases, displayed: true);
            Assert.AreEqual("R1", Progression.NextCase(TestCases.Catalog(), s, cases));
            Assert.IsTrue(Progression.HallOpen(2, s, cases));
            Assert.AreEqual(2, Progression.CurrentHall(s, cases));
            Assert.AreEqual((0, 6), Progression.HallCount(2, s, cases));
        }

        [Test] public void DisplaysFillPerKind()
        {
            var cases = Cases();
            var s = HallIDone(cases, displayed: true);
            s.displayed.AddRange(new[] { "R1", "R4", "R2" });
            CollectionAssert.AreEqual(new[] { "R1", "R2" }, Progression.DisplayOrder(s, cases, "plinth"));
            CollectionAssert.AreEqual(new[] { "R4" }, Progression.DisplayOrder(s, cases, "showcase"));
            Assert.AreEqual(6, Progression.PedestalOrder(s, cases).Count, "Hall I pedestals are unchanged");
        }

        [Test] public void HallII_GetsItsOwnFirstCaseGuide()
        {
            var cases = Cases();
            var s = HallIDone(cases, displayed: true);
            s.active = new ActiveCaseSave { caseId = "R1" };
            Assert.AreEqual(GuideStep.None, Onboarding.Next(s, 7, 6, hall: 1), "Hall I's guide is over");
            Assert.AreEqual(GuideStep.TakeShards, Onboarding.Next(s, 7, 6, hall: 2));
            StringAssert.Contains("Roman", Onboarding.Text(GuideStep.TakeShards, false, true, hall: 2));
            Onboarding.MarkToured(s, 2);
            Assert.AreEqual(GuideStep.None, Onboarding.Next(s, 7, 6, hall: 2));
        }

        [Test] public void HallII_Workshop_IsReachableThroughTheCorridor()
        {
            var h = Layout();
            h.GateOpen = true;
            var w = h.Walkable();
            var bench = h.ByRole("bench").Single(o => o.C >= 14);
            foreach (var o in new[] { bench }.Concat(h.ByRole("basin")).Concat(h.ByRole("dig_site")).Concat(h.ByRole("plinth")).Concat(h.ByRole("showcase")))
            {
                var stand = GridPath.StandCell(w, (o.C + o.Entry.W - 1, o.R + o.Entry.H - 1), (1, 17));
                Assert.IsTrue(stand.HasValue, $"{o.Entry.Role} at {o.C},{o.R} has no free cell");
                Assert.IsNotNull(GridPath.Find(w, (1, 17), stand.Value), $"{o.Entry.Role} at {o.C},{o.R} unreachable from the entrance");
            }
        }
    }
}
