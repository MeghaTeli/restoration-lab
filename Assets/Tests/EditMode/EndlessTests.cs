// Assets/Tests/EditMode/EndlessTests.cs
// Endless play: commissions in finished halls, staff hires and training, litter.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class EndlessTests
    {
        static Dictionary<string, CaseDef> Cases() =>
            TestCases.Catalog().ToDictionary(id => id, TestCases.Load);

        [Test] public void Workshop_OpensWhenItsHallIsFullyDisplayed()
        {
            var cases = Cases(); var s = new SaveData();
            Assert.IsFalse(Workshop.Open(1, s, cases));
            s.displayed.AddRange(cases.Values.Where(c => c.Hall == 1).Select(c => c.Id));
            Assert.IsTrue(Workshop.Open(1, s, cases));
            Assert.IsFalse(Workshop.Open(2, s, cases));
            Assert.IsFalse(Workshop.Open(9, s, cases), "a hall with no cases never opens");
        }

        [Test] public void Commission_ShardsThenWork_MakesAPiece_ThenStartsOver()
        {
            var cases = Cases(); var w = new WorkshopSave { hall = 1 };
            Assert.IsNull(Workshop.Work(w, 100f, cases), "no work without shards");
            Assert.AreEqual(2, Workshop.Deliver(w, 2));
            Assert.AreEqual(2, Workshop.Deliver(w, 6), "takes only what it still needs");
            Assert.IsFalse(Workshop.NeedsShards(w));
            for (int i = 1; i < Balance.CommissionWork / Balance.WorkPerPress; i++) Assert.IsNull(Workshop.Work(w, Balance.WorkPerPress, cases));
            string id = Workshop.Work(w, Balance.WorkPerPress, cases);
            Assert.IsNotNull(id);
            Assert.AreEqual(1, cases[id].Hall, "a Hall I commission copies a Hall I artifact");
            Assert.AreEqual(0, w.shards); Assert.AreEqual(0f, w.work); Assert.AreEqual(1, w.ready.Count);
        }

        [Test] public void Commission_ShelfFull_StopsWork_UntilAPieceIsTaken()
        {
            var cases = Cases(); var w = new WorkshopSave { hall = 2 };
            for (int i = 0; i < Balance.CommissionShelf; i++) { Workshop.Deliver(w, 9); Workshop.Work(w, 99f, cases); }
            Assert.IsTrue(Workshop.ShelfFull(w));
            Assert.AreEqual(0, Workshop.Deliver(w, 4));
            Assert.IsNotNull(Workshop.Take(w));
            Assert.IsTrue(Workshop.NeedsShards(w));
        }

        [Test] public void Commission_PiecesRotateThroughTheHall_Forever()
        {
            var cases = Cases();
            var hallTwo = cases.Values.Where(c => c.Hall == 2).Select(c => c.Id).OrderBy(x => x, System.StringComparer.Ordinal).ToList();
            var names = Enumerable.Range(0, hallTwo.Count * 2).Select(j => Workshop.PieceFor(2, j, cases)).ToList();
            CollectionAssert.AreEqual(hallTwo.Concat(hallTwo).ToList(), names);
        }

        [Test] public void Commission_Price_GrowsWithHallAndRating()
        {
            Assert.AreEqual(Balance.CommissionPay(1), Workshop.Price(1, 3f));
            Assert.Greater(Workshop.Price(2, 3f), Workshop.Price(1, 3f));
            Assert.Greater(Workshop.Price(1, 5f), Workshop.Price(1, 3f));
            Assert.AreEqual(Workshop.Price(1, 3f), Workshop.Price(1, 1f), "a low rating never cuts the price");
        }

        [Test] public void Staff_TrainsUpToTheTopLevel_EachLevelFaster()
        {
            var s = new SaveData { coins = 1_000_000 };
            Assert.IsFalse(Staffing.Train(s, "digger"), "nobody hired yet");
            s.unlocks.Add("digger");
            float last = Staffing.Speed(s, "digger");
            for (int lv = 1; lv < Balance.StaffMaxLevel; lv++)
            {
                Assert.IsTrue(Staffing.Train(s, "digger"));
                Assert.Greater(Staffing.Speed(s, "digger"), last); last = Staffing.Speed(s, "digger");
            }
            Assert.AreEqual(Balance.StaffMaxLevel, Staffing.Level(s, "digger"));
            Assert.IsFalse(Staffing.Train(s, "digger"), "top level");
        }

        [Test] public void Staff_TrainingCostsCoins_AndDoubles()
        {
            var s = new SaveData { coins = Balance.TrainCost("cleaner", 1) };
            s.unlocks.Add("cleaner1");
            Assert.AreEqual(Balance.TrainCost("cleaner", 1) * 2, Balance.TrainCost("cleaner", 2));
            Assert.IsTrue(Staffing.Train(s, "cleaner"));
            Assert.AreEqual(0, s.coins);
            Assert.IsFalse(Staffing.Train(s, "cleaner"), "not enough coins for the next level");
        }

        [Test] public void Staff_AreLimited()
        {
            var s = new SaveData();
            Assert.AreEqual(2, Staffing.Hires("cleaner").Length);
            Assert.AreEqual(2, Staffing.Hires("restorer").Length, "one per hall");
            Assert.AreEqual(1, Staffing.Hires("digger").Length);
            s.unlocks.Add("cleaner1");
            Assert.AreEqual(1, Staffing.Hired(s, "cleaner"));
        }

        [Test] public void Litter_LowersVisitors_ButNeverBelowTheFloor()
        {
            Assert.AreEqual(1f, Balance.Cleanliness(0));
            Assert.Less(Balance.Cleanliness(4), 1f);
            Assert.AreEqual(Balance.LitterFloor, Balance.Cleanliness(1000));
        }

        [Test] public void OldSaves_LoadWithEmptyWorkshopsAndLevelOne()
        {
            var s = SaveCodec.FromJson("{\"version\":1,\"coins\":5}");
            Assert.IsNotNull(s.workshops); Assert.IsEmpty(s.workshops);
            Assert.AreEqual(1, Staffing.Level(s, "courier"));
            var round = SaveCodec.FromJson(SaveCodec.ToJson(new SaveData { workshops = { new WorkshopSave { hall = 1, ready = { "T1" } } } }));
            Assert.AreEqual("T1", round.workshops[0].ready[0]);
        }
    }
}
