// Assets/Tests/EditMode/MathAndEconomyTests.cs
using System;
using System.Collections.Generic;
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class MathAndEconomyTests
    {
        [Test] public void IsoMath_RoundTripsEveryCell()
        {
            for (int c = 0; c < 14; c++)
                for (int r = 0; r < 14; r++)
                {
                    var p = IsoMath.CellCenter(c, r);
                    Assert.AreEqual((c, r), IsoMath.WorldToCell(p.X, p.Y));
                }
        }

        [Test] public void IsoMath_BackCornerIsAtTheTop()
        {
            Assert.Greater(IsoMath.CellCenter(0, 0).Y, IsoMath.CellCenter(13, 13).Y);
            Assert.AreEqual(-0.25f, IsoMath.CellBottom(0, 0).Y, 1e-5);
        }

        [Test] public void Visitors_FollowGddFormula() =>
            Assert.AreEqual(16f, Balance.VisitorsPerMinute(3f, 0), 1e-4);

        [Test] public void Offline_TwoHours_IsHalfTheRate()
        {
            // 16 visitors/min * 120 min * 0.5 = 960 tickets * 25 coins
            Assert.AreEqual(960L * 25, Balance.OfflineCoins(3f, 0, 7200));
        }

        [Test] public void Offline_IsCappedAndNeverNegative()
        {
            Assert.AreEqual(Balance.OfflineCoins(3f, 0, 4 * 3600), Balance.OfflineCoins(3f, 0, 99 * 3600));
            Assert.AreEqual(0L, Balance.OfflineCoins(3f, 0, -500));
        }

        [Test] public void Satchel_UsesBestUnlock()
        {
            Assert.AreEqual(6, Balance.SatchelCapacity(new List<string>()));
            Assert.AreEqual(10, Balance.SatchelCapacity(new List<string> { "satchel8", "satchel10" }));
        }

        [Test] public void Save_RoundTrips()
        {
            var s = SaveCodec.Fresh();
            s.coins = 4250; s.unlocks.Add("bench2");
            s.cases["T1"] = new CaseRecord { done = true, quality = 3 };
            s.active = new ActiveCaseSave { caseId = "M2", shardsDelivered = 8 };
            s.active.filled["0.1"] = "a";
            var back = SaveCodec.FromJson(SaveCodec.ToJson(s));
            Assert.AreEqual(4250L, back.coins);
            Assert.IsTrue(back.Has("bench2"));
            Assert.AreEqual("a", back.active.filled["0.1"]);
            Assert.AreEqual(3, back.cases["T1"].quality);
        }

        [Test] public void Save_CorruptTextGivesNull()
        {
            Assert.IsNull(SaveCodec.FromJson("{{{ broken"));
            Assert.IsNull(SaveCodec.FromJson(""));
        }

        [Test] public void Save_ClockBackwardsCountsAsZero()
        {
            var s = SaveCodec.Fresh();
            s.lastOnlineUtc = DateTime.UtcNow.AddDays(1).ToString("o");
            Assert.AreEqual(0.0, SaveCodec.SecondsAway(s, DateTime.UtcNow), 1e-9);
        }

        [Test] public void GridPath_FindsShortestAndRespectsWalls()
        {
            var w = new bool[5, 5];
            for (int c = 0; c < 5; c++) for (int r = 0; r < 5; r++) w[c, r] = true;
            Assert.AreEqual(9, GridPath.Find(w, (0, 0), (4, 4)).Count);
            for (int r = 0; r < 5; r++) w[2, r] = false;
            Assert.IsNull(GridPath.Find(w, (0, 0), (4, 4)));
        }

        [Test] public void Progression_NextCaseSkipsDone()
        {
            var s = SaveCodec.Fresh();
            s.cases["T1"] = new CaseRecord { done = true, quality = 2 };
            Assert.AreEqual("T2", Progression.NextCase(TestCases.Catalog(), s));
        }

        [Test] public void Curator_CountsDisplayedStyle()
        {
            var cases = new Dictionary<string, CaseDef>();
            foreach (var id in TestCases.Catalog()) cases[id] = TestCases.Load(id);
            var req = new CuratorRequest { kind = "display_style", value = "NK-B", count = 3 };
            var s = SaveCodec.Fresh();
            s.displayed.AddRange(new[] { "T3", "M3", "E2" }); // M3 is LP-C; E2 has a New Kingdom jar (Imsety)
            Assert.AreEqual(2, Curator.Progress(req, s, cases));
        }
    }
}
