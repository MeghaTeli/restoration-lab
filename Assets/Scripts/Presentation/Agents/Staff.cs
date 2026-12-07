// Assets/Scripts/Presentation/Agents/Staff.cs
using System.Collections;
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class Staff : MonoBehaviour
    {
        public enum Role { Digger, Courier }
        public Role role;
        public PathWalker walker;
        public CarryStack stack;

        IEnumerator Start()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.5f);
                bool hired = Game.I.Has(role == Role.Digger ? "digger" : "courier");
                if (walker.body != null) walker.body.GetComponent<SpriteRenderer>().enabled = hired;
                if (!hired) { stack.Show(0, null); continue; }
                if (role == Role.Digger) yield return DiggerLoop();
                else yield return CourierLoop();
            }
        }

        IEnumerator DiggerLoop()
        {
            var g = Game.I;
            if (g.ActiveCase == null || g.ShardsDelivered >= g.ShardsRequired) yield break;
            int hall = g.ActiveCase.Hall;                  // dig for the hall the case belongs to
            bool dug = Excavation.Dug(hall);               // Roman shards: a pit in the yard, then the wash basin
            Station source = dug ? (Station)Station.In<DigStation>(hall) : Station.In<CrateStation>(hall);
            var basin = dug ? Station.In<BasinStation>(hall) : null;
            var bench = Station.In<BenchStation>(hall, b => b.benchIndex == 0);
            if (source == null || bench == null || (dug && basin == null)) yield break;
            // No route (should not happen: StaffPathTests checks the layout): wait and try again, never teleport.
            if (!walker.GoTo(source.StandCell(walker.Cell))) { yield return new WaitForSeconds(2f); yield break; }
            while (!walker.Idle) yield return null;
            yield return new WaitForSeconds(dug ? 2.5f : 1f);
            stack.Show(2, null, dug ? 2 : 0);
            if (dug)
            {
                if (!walker.GoTo(basin.StandCell(walker.Cell))) { stack.Show(0, null); yield return new WaitForSeconds(2f); yield break; }
                while (!walker.Idle) yield return null;
                AudioManager.Play("splash");
                yield return new WaitForSeconds(1f);
                stack.Show(2, null);
            }
            if (!walker.GoTo(bench.StandCell(walker.Cell))) { stack.Show(0, null); yield return new WaitForSeconds(2f); yield break; }
            while (!walker.Idle) yield return null;
            g.DiggerDelivers(); g.DiggerDelivers();
            stack.Show(0, null);
            yield return new WaitForSeconds(Balance.DiggerSecondsPerShard);
        }

        IEnumerator CourierLoop()
        {
            var g = Game.I;
            if (g.Save.waiting.Count == 0) yield break;
            string id = g.Save.waiting[0];
            var bench = Station.In<BenchStation>(g.HallOf(id), b => b.benchIndex == 0);
            var target = TargetFor(id);
            if (bench == null || target == null) yield break;
            if (!walker.GoTo(bench.StandCell(walker.Cell))) { yield return new WaitForSeconds(2f); yield break; }
            while (!walker.Idle) yield return null;
            if (!g.Save.waiting.Contains(id)) yield break;       // the player took it meanwhile
            stack.Show(0, id);
            if (!walker.GoTo(target.StandCell(walker.Cell))) { stack.Show(0, null); yield return new WaitForSeconds(2f); yield break; }
            while (!walker.Idle) yield return null;
            stack.Show(0, null);
            if (g.Save.waiting.Contains(id)) g.DisplayArtifact(id, target.Top, fromCourier: true);
        }

        static PedestalStation TargetFor(string id) => Station.All.OfType<PedestalStation>().FirstOrDefault(p => p.Accepts(id));
    }
}
