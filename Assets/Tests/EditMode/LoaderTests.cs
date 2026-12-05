// Assets/Tests/EditMode/LoaderTests.cs
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class LoaderTests
    {
        [Test] public void Catalog_HasEightCasesInOrder()
        {
            CollectionAssert.AreEqual(new[] { "T1", "T2", "T3", "M1", "M2", "M3", "E1", "E2" }, TestCases.Catalog());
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

        [NUnit.Framework.Test] public void Egypt_Is14By14_WithSixPedestals()
        {
            var h = Load();
            NUnit.Framework.Assert.AreEqual(14, h.Size);
            NUnit.Framework.Assert.AreEqual(6, System.Linq.Enumerable.Count(h.ByRole("pedestal")));
            NUnit.Framework.Assert.AreEqual(2, System.Linq.Enumerable.Count(h.ByRole("crate")));
        }

        [NUnit.Framework.Test] public void Egypt_EveryPedestalIsReachableFromTheEntrance()
        {
            var h = Load();
            var w = h.Walkable(includeLocked: true);
            foreach (var p in h.ByRole("pedestal"))
                NUnit.Framework.Assert.IsNotNull(RL.Core.GridPath.Find(w, (1, 13), (p.C, p.R)), $"pedestal {p.C},{p.R}");
        }
    }
}
