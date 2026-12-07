// Assets/Tests/EditMode/LoaderTests.cs
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class LoaderTests
    {
        [Test] public void Catalog_ListsBothHallsInOrder()
        {
            CollectionAssert.AreEqual(new[] { "T1", "T2", "T3", "M1", "M2", "M3", "E1", "E2", "R1", "R2", "R3", "R4", "R5", "R6" }, TestCases.Catalog());
        }

        [Test] public void EveryCase_Parses()
        {
            foreach (var id in TestCases.Catalog())
                Assert.DoesNotThrow(() => TestCases.Load(id), id);
        }

        [Test] public void T3_HasThreeSlotsAndFourShards()
        {
            var c = TestCases.Load("T3");
            Assert.AreEqual(3, c.SlotCount);
            Assert.AreEqual(4, c.Shards.Count);
            Assert.AreEqual("faience", c.Benches[0].Material);
            Assert.AreEqual("pedestal", c.Display);
        }

        [Test] public void T1_GoesToTheCabinet() => Assert.AreEqual("cabinet", TestCases.Load("T1").Display);

        [Test] public void E2_IsATwinCase()
        {
            var c = TestCases.Load("E2");
            Assert.IsTrue(c.IsTwin);
            Assert.AreEqual(10, c.SlotCount);
            Assert.AreEqual(14, c.Shards.Count);
        }

        [Test] public void BrokenJson_Throws() =>
            Assert.Throws<CaseFormatException>(() => CaseLoader.Parse("{ not json"));

        [Test] public void MissingHints_Throws() =>
            Assert.Throws<CaseFormatException>(() => CaseLoader.Parse(
                "{\"id\":\"X\",\"name\":\"X\",\"tier\":\"Tutorial\",\"benches\":[{\"name\":\"b\",\"mat\":\"alabaster\",\"style\":\"NK-B\",\"tools\":[\"bronze chisel\"],\"slots\":[{\"id\":\"1\",\"shape\":\"rim\",\"mark\":\"plain\"}]}],\"shards\":[{\"id\":\"a\",\"shape\":\"rim\",\"mark\":\"plain\",\"mat\":\"alabaster\",\"style\":\"NK-B\",\"tool\":\"bronze chisel\"}],\"hints\":[\"only one\"]}"));
    }
}

namespace RL.Tests
{
    public class HallLayoutTests
    {
        static RL.Core.HallLayout Load() =>
            RL.Core.HallLayout.Parse(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Halls/hall_egypt").text);

        [NUnit.Framework.Test] public void Museum_Is30By19_WithSixPedestals()
        {
            var h = Load();
            NUnit.Framework.Assert.AreEqual(30, h.Width);
            NUnit.Framework.Assert.AreEqual(19, h.Height, "14 rows of halls plus the 5-row dig yard");
            NUnit.Framework.Assert.AreEqual(6, System.Linq.Enumerable.Count(h.ByRole("pedestal")));
            NUnit.Framework.Assert.AreEqual(2, System.Linq.Enumerable.Count(h.ByRole("crate")), "Hall I only: Roman shards are dug up");
            NUnit.Framework.Assert.AreEqual(2, System.Linq.Enumerable.Count(h.ByRole("dig_site")), "two pits in the yard");
            NUnit.Framework.Assert.AreEqual(1, System.Linq.Enumerable.Count(h.ByRole("basin")));
            NUnit.Framework.Assert.AreEqual(1, System.Linq.Enumerable.Count(h.ByRole("tour")));
            NUnit.Framework.Assert.AreEqual(2, System.Linq.Enumerable.Count(h.ByRole("bench")), "Bench 1 and the Roman workbench");
        }

        [NUnit.Framework.Test] public void Egypt_EveryPedestalIsReachableFromTheEntrance()
        {
            var h = Load();
            var w = h.Walkable(includeLocked: true);
            foreach (var p in h.ByRole("pedestal"))
                NUnit.Framework.Assert.IsNotNull(RL.Core.GridPath.Find(w, (1, 13), (p.C, p.R)), $"pedestal {p.C},{p.R}");
        }

        // Hall II (the Roman wing) is reached through the corridor, and only once its rope gate is open.
        [NUnit.Framework.Test] public void HallII_IsClosedUntilTheGateOpens()
        {
            var h = Load();
            var inHallII = (22, 11);
            NUnit.Framework.Assert.AreEqual(1, System.Linq.Enumerable.Count(h.ByRole("gate")));
            NUnit.Framework.Assert.IsNull(RL.Core.GridPath.Find(h.Walkable(), (1, 13), inHallII), "gate closed");
            h.GateOpen = true;
            NUnit.Framework.Assert.IsNotNull(RL.Core.GridPath.Find(h.Walkable(), (1, 13), inHallII), "gate open");
        }

        [NUnit.Framework.Test] public void TheGapBetweenTheHalls_HasNoFloor()
        {
            var h = Load();
            h.GateOpen = true;
            var w = h.Walkable();
            NUnit.Framework.Assert.IsFalse(h.HasFloor(14, 3));
            NUnit.Framework.Assert.IsFalse(w[15, 12]);
            NUnit.Framework.Assert.IsTrue(w[14, 10] && w[15, 11], "corridor");
        }
    }
}
