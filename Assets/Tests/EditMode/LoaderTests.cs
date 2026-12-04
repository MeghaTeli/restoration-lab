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
