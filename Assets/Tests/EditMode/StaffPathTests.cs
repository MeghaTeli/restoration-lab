// Assets/Tests/EditMode/StaffPathTests.cs
// Day 19 (QA SF-01..03) in code: on the real Hall I layout, the Digger, the Courier and visitors can reach the
// cell where they stand to use each station, with Bench 2 locked or bought. A failure names the station and cell,
// which is what the guide asks to write in a P1 issue.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class StaffPathTests
    {
        static readonly (int c, int r) DiggerSpawn = (3, 3), CourierSpawn = (7, 6), Entrance = (1, 17), PlayerSpawn = (3, 6);

        // Gate open: Hall II's stations are only used once its corridor is open (LoaderTests checks it is shut before).
        static HallLayout Load()
        {
            var h = HallLayout.Parse(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Halls/hall_egypt").text);
            h.GateOpen = true;
            return h;
        }

        /// <summary>Same rule as Station.StandCell: a walkable neighbour of the station's front cell.</summary>
        static (int c, int r)? Stand(bool[,] w, HallObject o, (int c, int r) from) =>
            GridPath.StandCell(w, (o.C + o.Entry.W - 1, o.R + o.Entry.H - 1), from);

        static void AssertReach(bool[,] w, (int c, int r) from, IEnumerable<HallObject> stations, string who)
        {
            foreach (var o in stations)
            {
                var s = Stand(w, o, from);
                Assert.IsTrue(s.HasValue, $"{who}: {o.Entry.Role} at {o.C},{o.R} has no free cell next to it");
                Assert.IsNotNull(GridPath.Find(w, from, s.Value), $"{who}: cannot walk from {from} to {o.Entry.Role} at {o.C},{o.R} (stand cell {s.Value})");
            }
        }

        static IEnumerable<bool[,]> BothBenchStates(HallLayout h)
        {
            yield return h.Walkable(includeLocked: true);    // Bench 2 still locked: its cells block
            yield return h.Walkable(includeLocked: false);
        }

        [Test] public void Spawns_AreOnWalkableCells()
        {
            var w = Load().Walkable(includeLocked: true);
            // the restorers at the two benches and the two cleaners (SceneBuilder) start on free cells too
            foreach (var (c, r) in new[] { DiggerSpawn, CourierSpawn, Entrance, PlayerSpawn, (7, 2), (27, 2), (5, 12), (20, 9) })
                Assert.IsTrue(w[c, r], $"spawn {c},{r} is blocked");
        }

        [Test] public void Digger_ReachesCratesAndBench1_AndBack()
        {
            var h = Load();
            foreach (var w in BothBenchStates(h))
            {
                AssertReach(w, DiggerSpawn, h.ByRole("crate"), "Digger");
                AssertReach(w, DiggerSpawn, h.ByRole("bench"), "Digger");
                var bench = Stand(w, h.ByRole("bench").First(), DiggerSpawn).Value;
                AssertReach(w, bench, h.ByRole("crate"), "Digger (bench to crates)");
            }
        }

        // Stage 3: in Hall II the Digger goes pit -> basin -> Roman workbench.
        [Test] public void Digger_ReachesThePits_TheBasin_AndTheRomanBench()
        {
            var h = Load();
            var w = h.Walkable();
            AssertReach(w, DiggerSpawn, h.ByRole("dig_site"), "Digger");
            var pit = Stand(w, h.ByRole("dig_site").First(), DiggerSpawn).Value;
            AssertReach(w, pit, h.ByRole("basin"), "Digger (pit to basin)");
            var basin = Stand(w, h.ByRole("basin").Single(), pit).Value;
            AssertReach(w, basin, h.ByRole("bench").Where(o => o.C >= 14), "Digger (basin to Roman bench)");
        }

        [Test] public void Courier_ReachesBench1_EveryPedestalAndTheCabinet()
        {
            var h = Load();
            foreach (var w in BothBenchStates(h))
            {
                AssertReach(w, CourierSpawn, h.ByRole("bench"), "Courier");
                var bench = Stand(w, h.ByRole("bench").First(), CourierSpawn).Value;
                AssertReach(w, bench, h.ByRole("pedestal").Concat(h.ByRole("cabinet")), "Courier (bench to display)");
            }
        }

        [Test] public void Visitors_ReachEveryDisplay_FromTheEntrance()
        {
            var h = Load();
            AssertReach(h.Walkable(includeLocked: true), Entrance, h.ByRole("pedestal").Concat(h.ByRole("cabinet")), "Visitor");
        }

        [Test] public void Player_ReachesEveryStation()
        {
            var h = Load();
            var roles = new[] { "crate", "bench", "bench2", "desk", "booth", "pedestal", "cabinet", "dig_site", "basin", "tour", "plinth", "showcase" };
            AssertReach(h.Walkable(includeLocked: false), PlayerSpawn, h.Objects.Where(o => roles.Contains(o.Entry.Role)), "Player");
        }
    }
}
