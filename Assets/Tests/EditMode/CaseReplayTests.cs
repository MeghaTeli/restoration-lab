// Assets/Tests/EditMode/CaseReplayTests.cs
// Day 11 (QA Test Plan section 6) in code: every reference solution replays to a 3-star finish, and every
// look-alike tried in the slot it resembles is refused with the clue the guide's table names.
// The same checks are then done by hand in the game; this makes a broken rule show up before that.
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class CaseReplayTests
    {
        [TestCase("T1", "a>0.1 b>0.2 c>0.3")]
        [TestCase("T2", "a>0.1 b>0.2 c>0.3 d>0.4 e>store")]
        [TestCase("T3", "a>0.1 b>0.2 c>0.3 d>flag")]
        [TestCase("M1", "a>0.1 b>0.2 c>0.3 d>0.4 e>store f>store")]
        [TestCase("M2", "a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>flag g>store h>store")]
        [TestCase("M3", "a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>flag g>store h>store")]
        [TestCase("E1", "a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>0.6 g>flag h>flag i>store j>store")]
        [TestCase("E2", "a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>1.1 g>1.3 h>1.2 i>1.4 j>1.5 k>flag l>flag m>store n>store")]
        public void Solution_ReplaysToThreeStars(string id, string solution)
        {
            var c = TestCases.Load(id);
            var s = CaseState.Start();
            foreach (var step in solution.Split(' '))
            {
                var p = step.Split('>');
                string shard = p[0], target = p[1];
                ActionResult r;
                if (target == "store") r = CaseRules.TryAction(c, s, shard, ActionKind.Store);
                else if (target == "flag") r = CaseRules.TryAction(c, s, shard, ActionKind.Flag);
                else
                {
                    var bs = target.Split('.');
                    r = CaseRules.TryAction(c, s, shard, ActionKind.Place, int.Parse(bs[0]), bs[1]);
                }
                Assert.IsTrue(r.Accepted, $"{id}: step {step} was refused ({r.FeedbackKey})");
                s = r.State;
            }
            Assert.IsTrue(CaseRules.IsComplete(c, s), id + " is not complete after its solution");
            Assert.AreEqual(3, CaseRules.Quality(s), id + " should finish with 3 stars");
        }

        [TestCase("T2", "e", 0, "3", Clue.Material)]
        [TestCase("T3", "d", 0, "1", Clue.Tool)]
        [TestCase("M1", "e", 0, "2", Clue.Style)]
        [TestCase("M2", "g", 0, "3", Clue.Material)]
        [TestCase("M2", "h", 0, "3", Clue.Style)]
        [TestCase("M2", "f", 0, "5", Clue.Tool)]
        [TestCase("M3", "g", 0, "3", Clue.Style)]
        [TestCase("E1", "g", 0, "2", Clue.Tool)]
        [TestCase("E1", "h", 0, "4", Clue.Tool)]
        [TestCase("E1", "i", 0, "3", Clue.Material)]
        [TestCase("E1", "j", 0, "6", Clue.Style)]
        [TestCase("E2", "g", 0, "3", Clue.Style)]
        public void LookAlike_IsRefusedWithItsClue(string id, string shard, int bench, string slot, Clue clue)
        {
            var r = CaseRules.TryAction(TestCases.Load(id), CaseState.Start(), shard, ActionKind.Place, bench, slot);
            Assert.IsFalse(r.Accepted, $"{id}: {shard} was accepted in slot {slot}");
            Assert.AreEqual(clue, r.Clue, $"{id}: {shard} in slot {slot} gave {r.FeedbackKey}");
        }
    }
}
