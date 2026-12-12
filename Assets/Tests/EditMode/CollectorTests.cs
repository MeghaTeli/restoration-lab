// Assets/Tests/EditMode/CollectorTests.cs
// Collectors and the storeroom (finished commission pieces are kept until a collector wants one), and the
// museum closing for cleaning when the floor is too dirty.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class CollectorTests
    {
        static Dictionary<string, CaseDef> Cases() =>
            TestCases.Catalog().ToDictionary(id => id, TestCases.Load);

        [Test] public void Storeroom_HoldsUpToItsSize_AndGivesTheAskedPiece()
        {
            var s = new SaveData();
            for (int i = 0; i < Balance.StoreroomSize; i++) Assert.IsTrue(Storeroom.Put(s, i % 2 == 0 ? "T1" : "M2"));
            Assert.IsTrue(Storeroom.Full(s));
            Assert.IsFalse(Storeroom.Put(s, "T2"), "full: nothing more fits");
            Assert.AreEqual("M2", Storeroom.Take(s, "M2"));
            Assert.IsNull(Storeroom.Take(s, "E1"), "a piece that is not there");
            Assert.AreEqual("T1", Storeroom.Take(s), "no wish: the oldest");
            Assert.AreEqual(Balance.StoreroomSize - 2, s.storeroom.Count);
        }

        [Test] public void Wish_OnlyFromHallsThatTakeCommissions()
        {
            var cases = Cases(); var s = new SaveData();
            Assert.IsNull(Collectors.Wish(s, cases, new List<int>(), 0.1, 0.5), "no finished hall: no collectors");
            for (double p = 0; p < 1; p += 0.07)
                Assert.AreEqual(1, cases[Collectors.Wish(s, cases, new List<int> { 1 }, 0.9, p)].Hall);
        }

        [Test] public void Wish_OftenAsksForAPieceInStock()
        {
            var cases = Cases(); var s = new SaveData();
            s.storeroom.Add("M3");
            s.workshops.Add(new WorkshopSave { hall = 1, ready = new List<string> { "E1" } });
            var halls = new List<int> { 1 };
            Assert.AreEqual("M3", Collectors.Wish(s, cases, halls, 0.1, 0.0));
            Assert.AreEqual("E1", Collectors.Wish(s, cases, halls, 0.1, 0.99));
            Assert.IsTrue(Collectors.Have(s, "E1"));
            Assert.IsFalse(Collectors.Have(s, "T2"));
        }

        [Test] public void Order_MakesTheWishNext_WhenItIsNotInStock()
        {
            var cases = Cases(); var s = new SaveData();
            s.storeroom.Add("T1");
            Collectors.Order(s, "T1", cases);
            Assert.IsNull(Workshop.Get(s, 1).next, "in stock: nothing to make");
            Collectors.Order(s, "M2", cases);
            var w = Workshop.Get(s, 1);
            Assert.AreEqual("M2", w.next);
            Collectors.Order(s, "E1", cases);
            Assert.AreEqual("M2", w.next, "the first wish keeps its turn");
            Workshop.Deliver(w, 9);
            Assert.AreEqual("M2", Workshop.Work(w, 99f, cases), "the bench makes the wish");
            Assert.IsNull(w.next);
        }

        [Test] public void Bench_TakesTheWantedPieceFirst()
        {
            var w = new WorkshopSave { hall = 1, ready = new List<string> { "T1", "M2", "T3" } };
            Assert.AreEqual("M2", Workshop.Take(w, "M2"));
            Assert.AreEqual("T1", Workshop.Take(w, "E2"), "not there: the oldest");
        }

        [Test] public void Museum_ClosesWhenDirty_AndOpensWhenCleanEnough()
        {
            Assert.IsFalse(Balance.ClosedForCleaning(Balance.LitterClosed - 1, false));
            Assert.IsTrue(Balance.ClosedForCleaning(Balance.LitterClosed, false));
            Assert.IsTrue(Balance.ClosedForCleaning(Balance.LitterReopen + 1, true), "still too dirty to open");
            Assert.IsFalse(Balance.ClosedForCleaning(Balance.LitterReopen, true));
            Assert.IsFalse(Balance.ClosedForCleaning(Balance.LitterReopen + 1, false), "open and not yet too dirty");
        }

        [Test] public void Museum_WarnsBeforeClosing_AndCountsPatchesToReopen()
        {
            Assert.AreEqual(Balance.Cleanness.Clean, Balance.CleannessOf(Balance.LitterWarn - 1, false));
            Assert.AreEqual(Balance.Cleanness.Warning, Balance.CleannessOf(Balance.LitterWarn, false));
            Assert.AreEqual(Balance.Cleanness.Warning, Balance.CleannessOf(Balance.LitterClosed - 1, false));
            Assert.AreEqual(Balance.Cleanness.Closed, Balance.CleannessOf(Balance.LitterReopen + 1, true));
            Assert.Less(Balance.LitterReopen, Balance.LitterWarn);
            Assert.Less(Balance.LitterWarn, Balance.LitterClosed);
            Assert.AreEqual(Balance.LitterClosed - Balance.LitterReopen, Balance.PatchesToReopen(Balance.LitterClosed));
            Assert.AreEqual(0, Balance.PatchesToReopen(Balance.LitterReopen));
            Assert.AreEqual(0, Balance.PatchesToReopen(0));
        }

        [Test] public void ClosedText_SaysHowManyPatchesAreLeft()
        {
            StringAssert.Contains("5 more", Tips.ClosedText(8, true));
            StringAssert.Contains("mop", Tips.ClosedText(8, false).ToLowerInvariant());
            StringAssert.Contains("No visitors", Tips.ClosedText(8, true));
        }

        [Test] public void Save_OldFilesGetAnEmptyStoreroom()
        {
            var s = SaveCodec.FromJson("{\"version\":3,\"coins\":10,\"storeroom\":null}");
            Assert.IsNotNull(s);
            Assert.IsNotNull(s.storeroom);
            Assert.AreEqual(0, s.storeroom.Count);
        }
    }
}
