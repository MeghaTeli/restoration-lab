// Assets/Tests/EditMode/CaseRulesTests.cs
// The rules from GDD sections 4-6, one test per row of the "action resolution" table.
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class CaseRulesTests
    {
        [Test] public void T3_ShardD_IsAForgery()
        {
            var c = TestCases.Load("T3");
            var d = CaseRules.Decide(c, "d");
            Assert.AreEqual(ActionKind.Flag, d.Kind);
            Assert.AreEqual(Clue.Tool, d.Clue);
        }

        [Test] public void T2_ShardE_IsStoredForMaterial()
        {
            var d = CaseRules.Decide(TestCases.Load("T2"), "e");
            Assert.AreEqual(ActionKind.Store, d.Kind);
            Assert.AreEqual(Clue.Material, d.Clue);
        }

        [Test] public void M1_ShardE_IsStoredForStyle() =>
            Assert.AreEqual(Clue.Style, CaseRules.Decide(TestCases.Load("M1"), "e").Clue);

        [Test] public void Place_CorrectSlot_IsAccepted()
        {
            var c = TestCases.Load("T3");
            var r = CaseRules.TryAction(c, CaseState.Start(), "a", ActionKind.Place, 0, "1");
            Assert.IsTrue(r.Accepted);
            Assert.IsFalse(r.Mistake);
            Assert.AreEqual("a", r.State.ShardIn(0, "1"));
        }

        [Test] public void Place_WrongShape_IsAMistakeAndChangesNothingElse()
        {
            var c = TestCases.Load("T3");
            var start = CaseState.Start();
            var r = CaseRules.TryAction(c, start, "a", ActionKind.Place, 0, "2");
            Assert.IsFalse(r.Accepted);
            Assert.IsTrue(r.Mistake);
            Assert.AreEqual(Clue.Shape, r.Clue);
            Assert.AreEqual(1, r.State.Mistakes);
            Assert.AreEqual(0, r.State.FilledCount);
        }

        [Test] public void Place_Forgery_IsRefusedWithToolClue()
        {
            var r = CaseRules.TryAction(TestCases.Load("T3"), CaseState.Start(), "d", ActionKind.Place, 0, "1");
            Assert.IsFalse(r.Accepted);
            Assert.AreEqual("place_fake", r.FeedbackKey);
            Assert.AreEqual(Clue.Tool, r.Clue);
        }

        [Test] public void Flag_Genuine_IsAMistake()
        {
            var r = CaseRules.TryAction(TestCases.Load("T3"), CaseState.Start(), "a", ActionKind.Flag);
            Assert.IsFalse(r.Accepted);
            Assert.IsTrue(r.Mistake);
        }

        [Test] public void Store_Forgery_IsRefusedWithoutMistake()
        {
            var r = CaseRules.TryAction(TestCases.Load("T3"), CaseState.Start(), "d", ActionKind.Store);
            Assert.IsFalse(r.Accepted);
            Assert.IsFalse(r.Mistake);
            Assert.AreEqual(0, r.State.Mistakes);
        }

        [Test] public void Store_NeededShard_IsReversible_NoSoftlock()
        {
            var c = TestCases.Load("T3");
            var s = CaseRules.TryAction(c, CaseState.Start(), "a", ActionKind.Store).State;
            Assert.IsTrue(s.IsStored("a"));
            s = CaseRules.Retrieve(s, "a");
            Assert.IsFalse(s.IsStored("a"));
            Assert.IsTrue(CaseRules.TryAction(c, s, "a", ActionKind.Place, 0, "1").Accepted);
        }

        [Test] public void E2_WrongJar_SaysWrongJar()
        {
            var r = CaseRules.TryAction(TestCases.Load("E2"), CaseState.Start(), "g", ActionKind.Place, 0, "3");
            Assert.AreEqual("wrong_jar", r.FeedbackKey);
        }

        [Test] public void FullReplay_CompletesWithThreeStars()
        {
            var c = TestCases.Load("M2");
            var s = CaseState.Start();
            foreach (var sh in c.Shards)
            {
                var d = CaseRules.Decide(c, sh);
                var r = CaseRules.TryAction(c, s, sh.Id, d.Kind, d.Bench, d.Slot);
                Assert.IsTrue(r.Accepted, sh.Id);
                s = r.State;
            }
            Assert.IsTrue(CaseRules.IsComplete(c, s));
            Assert.AreEqual(3, CaseRules.Quality(s));
        }

        [Test] public void Quality_FloorIsOne_AndHintThreeCapsAtTwo()
        {
            var c = TestCases.Load("T3");
            var s = CaseState.Start();
            for (int i = 0; i < 5; i++) s = CaseRules.TryAction(c, s, "a", ActionKind.Flag).State;
            Assert.AreEqual(1, CaseRules.Quality(s));
            var h = CaseRules.RevealHint(CaseRules.RevealHint(CaseRules.RevealHint(CaseState.Start())));
            Assert.AreEqual(3, h.HintLevel);
            Assert.AreEqual(2, CaseRules.Quality(h));
        }

        [Test] public void Refusal_ReturnsTheSameStateObject_WhenNotAMistake()
        {
            var c = TestCases.Load("T3");
            var s = CaseRules.TryAction(c, CaseState.Start(), "a", ActionKind.Place, 0, "1").State;
            var r = CaseRules.TryAction(c, s, "b", ActionKind.Place, 0, "1"); // slot already full
            Assert.AreSame(s, r.State);
        }
    }
}
