// Assets/Tests/EditMode/PerformanceTests.cs
// Day 24: the walkable grid is shared between path searches instead of rebuilt each time. It must still change
// when the gate opens, and match a freshly built grid.
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class PerformanceTests
    {
        static HallLayout Load() => HallLayout.Parse(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Halls/hall_egypt").text);

        [Test] public void Walkable_IsShared_ForTheSameState()
        {
            var h = Load();
            Assert.AreSame(h.Walkable(), h.Walkable());
            Assert.AreNotSame(h.Walkable(includeLocked: true), h.Walkable(includeLocked: false));
        }

        [Test] public void Walkable_FollowsTheGate()
        {
            var h = Load();
            var shut = h.Walkable();
            h.GateOpen = true;
            var open = h.Walkable();
            Assert.AreNotSame(shut, open);
            var gate = System.Linq.Enumerable.First(h.ByRole("gate"));
            Assert.IsFalse(shut[gate.C, gate.R]);
            Assert.IsTrue(open[gate.C, gate.R]);
            h.GateOpen = false;
            Assert.AreSame(shut, h.Walkable(), "closing it again gives the first grid back");
        }

        [Test] public void Walkable_MatchesAFreshLayout()
        {
            var a = Load(); var b = Load();
            a.Walkable(); a.GateOpen = true; a.Walkable();   // warm the cache in another state first
            a.GateOpen = false;
            var wa = a.Walkable(); var wb = b.Walkable();
            for (int c = 0; c < a.Width; c++)
                for (int r = 0; r < a.Height; r++)
                    Assert.AreEqual(wb[c, r], wa[c, r], $"cell {c},{r}");
        }
    }
}
