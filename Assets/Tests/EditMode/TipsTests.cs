// Assets/Tests/EditMode/TipsTests.cs
// First-time guidance for collector orders: each situation leads to exactly one next step.
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class TipsTests
    {
        static OrderStep Step(int bench = 0, int clean = 0, int dirty = 0, int room = 6, bool canWork = false, int ready = 0,
                              bool carrying = false, bool wanted = false, bool storeWanted = false, int stored = 0, bool full = false) =>
            Tips.NextOrderStep(bench, clean, dirty, room, canWork, ready, carrying, wanted, storeWanted, stored, full);

        [Test] public void Order_WalksThroughEveryStep_InOrder()
        {
            Assert.AreEqual(OrderStep.BringShards, Step());
            Assert.AreEqual(OrderStep.BringShards, Step(clean: 2), "4 are needed");
            Assert.AreEqual(OrderStep.DeliverShards, Step(clean: 4));
            Assert.AreEqual(OrderStep.WashShards, Step(clean: 2, dirty: 2), "Hall II: wash first");
            Assert.AreEqual(OrderStep.DeliverShards, Step(bench: 2, clean: 2));
            Assert.AreEqual(OrderStep.Restore, Step(bench: 4, canWork: true));
            Assert.AreEqual(OrderStep.TakePiece, Step(ready: 1));
            Assert.AreEqual(OrderStep.Store, Step(carrying: true));
            Assert.AreEqual(OrderStep.WaitForCollector, Step(stored: 1, bench: 4), "stored, bench has shards but no collector yet");
            Assert.AreEqual(OrderStep.FetchFromStore, Step(storeWanted: true, stored: 1));
            Assert.AreEqual(OrderStep.WaitForCollector, Step(stored: 1, ready: 1), "one piece in store: wait for a collector, not make more");
            Assert.AreEqual(OrderStep.WaitForCollector, Step(stored: 1, bench: 4, canWork: true));
            Assert.AreEqual(OrderStep.Give, Step(carrying: true, wanted: true));
        }

        [Test] public void Order_FullSatchel_DeliversWhatItHas()
        {
            Assert.AreEqual(OrderStep.DeliverShards, Step(clean: 2, room: 0));
        }

        [Test] public void Order_FullStoreroom_NeverSendsYouToStoreMore()
        {
            Assert.AreEqual(OrderStep.WaitForCollector, Step(carrying: true, full: true));
            Assert.AreNotEqual(OrderStep.TakePiece, Step(ready: 1, full: true));
        }

        [Test] public void Tips_AreRememberedOnce()
        {
            var s = new SaveData();
            Assert.IsFalse(Tips.Done(s, Tips.Orders));
            Tips.MarkDone(s, Tips.Orders); Tips.MarkDone(s, Tips.Orders);
            Assert.IsTrue(Tips.Done(s, Tips.Orders));
            Assert.AreEqual(1, s.tips.Count);
            Assert.IsNotNull(SaveCodec.FromJson("{\"version\":3,\"tips\":null}").tips, "old saves get an empty list");
        }

        [Test] public void Texts_ExistForEveryStep()
        {
            foreach (OrderStep st in System.Enum.GetValues(typeof(OrderStep)))
                if (st != OrderStep.None) Assert.IsNotEmpty(Tips.OrderText(st, 1, "press Space", "Canopic Jar"), st.ToString());
        }
    }
}
