// Assets/Scripts/Presentation/Agents/Staff.cs
// Everyone you hire. Each person is in the scene from the start (so the Scene view shows the whole museum) and is
// hidden until hired, except Sam, who always stands at the ticket booth and only starts collecting once hired.
// Training a role (Staffing.Train, the Staff panel) makes them walk and work faster: Balance.StaffSpeed.
//   Digger   - shards for the current case, and for the commissions of finished halls (crate or pit, basin, bench)
//   Courier  - finished artifacts to their display; then collectors' pieces (storeroom or bench -> the collector),
//              then finished pieces from the benches to the storeroom
//   Restorer - one per finished hall: works on that hall's commissions at its bench
//   Cleaner  - up to two: mops the dirty floor visitors leave
//   Clerk    - Sam: empties the ticket booth every few seconds
// Staff never teleport: if there is no route they wait and try again (StaffPathTests checks the layout).
using System.Collections;
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class Staff : MonoBehaviour
    {
        public enum Role { Digger, Courier, Restorer, Cleaner, Clerk }
        public Role role;
        public PathWalker walker;
        public CarryStack stack;
        [Tooltip("Unlock that hires this person (empty = the role's name: digger, courier, clerk)")] public string hireId;
        [Tooltip("Restorer: the hall whose bench they work at")] public int hall = 1;

        float _baseSpeed = -1f;
        bool _storyTurn = true;            // the Digger takes turns between the current case and commissions

        string RoleKey => role.ToString().ToLowerInvariant();
        string HireId => string.IsNullOrEmpty(hireId) ? RoleKey : hireId;
        float Speed => Staffing.Speed(Game.I.Save, RoleKey);
        float Wait(float seconds) => seconds / Speed;

        IEnumerator Start()
        {
            if (walker != null) _baseSpeed = walker.speed;
            while (true)
            {
                yield return new WaitForSeconds(0.5f);
                bool hired = Game.I.Has(HireId) && (hall < 2 || HallGate.Opened);   // Hall II staff wait for the hall to open
                var sr = walker != null && walker.body != null ? walker.body.GetComponent<SpriteRenderer>() : null;
                if (sr != null && role != Role.Clerk) sr.enabled = hired;
                if (!hired) { if (stack != null) stack.Show(0, null); continue; }
                if (walker != null) walker.speed = _baseSpeed * Speed;
                switch (role)
                {
                    case Role.Digger: yield return DiggerLoop(); break;
                    case Role.Courier: yield return CourierLoop(); break;
                    case Role.Restorer: yield return RestorerLoop(); break;
                    case Role.Cleaner: yield return CleanerLoop(); break;
                    case Role.Clerk: yield return ClerkLoop(); break;
                }
            }
        }

        IEnumerator Walk(Station to)
        {
            if (to == null || !walker.GoTo(to.StandCell(walker.Cell))) { yield return new WaitForSeconds(2f); yield break; }
            while (!walker.Idle) yield return null;
        }

        bool At(Station s) => s != null && s.CellDistance(transform.position) <= s.reach + 0.6f;

        // ------------------------------------------------------------------ digger
        IEnumerator DiggerLoop()
        {
            var g = Game.I;
            bool story = g.ActiveCase != null && g.ShardsDelivered < g.ShardsRequired;
            int commission = 0;                                   // a finished hall whose bench needs shards
            foreach (int h in new[] { 1, 2 })
                if (g.CommissionsAt(h) && Workshop.NeedsShards(g.WorkshopAt(h))) { commission = h; break; }
            if (!story && commission == 0) yield break;
            if (story && commission != 0) { story = _storyTurn; _storyTurn = !_storyTurn; }   // take turns
            int hall = story ? g.ActiveCase.Hall : commission;
            bool dug = Excavation.Dug(hall);               // Roman shards: a pit in the yard, then the wash basin
            Station source = dug ? (Station)Station.In<DigStation>(hall) : Station.In<CrateStation>(hall);
            var basin = dug ? Station.In<BasinStation>(hall) : null;
            var bench = Station.In<BenchStation>(hall, b => b.benchIndex == 0);
            if (source == null || bench == null || (dug && basin == null)) yield break;
            yield return Walk(source);
            if (!At(source)) yield break;
            yield return new WaitForSeconds(Wait(dug ? 2.5f : 1f));
            stack.Show(2, null, dug ? 2 : 0);
            if (dug)
            {
                yield return Walk(basin);
                if (!At(basin)) { stack.Show(0, null); yield break; }
                AudioManager.Play("splash");
                yield return new WaitForSeconds(Wait(1f));
                stack.Show(2, null);
            }
            yield return Walk(bench);
            stack.Show(0, null);
            if (!At(bench)) yield break;
            if (story) { g.DiggerDelivers(); g.DiggerDelivers(); }
            else g.DiggerDeliversToWorkshop(hall, 2);
            yield return new WaitForSeconds(Wait(Balance.DiggerSecondsPerShard));
        }

        // ------------------------------------------------------------------ courier
        IEnumerator CourierLoop()
        {
            var g = Game.I;
            if (g.Save.waiting.Count > 0) { yield return CarryArtifact(); yield break; }
            // 1. a waiting collector whose piece we have: storeroom or bench -> the collector
            foreach (var who in Collector.Waiting.ToList())
            {
                if (!who.AtCounter || g.Save.carriedCommission == who.Wish) continue;
                if (g.Save.storeroom.Contains(who.Wish)) { yield return Deliver(who, Station.All.OfType<StoreroomStation>().FirstOrDefault(), true); yield break; }
                int h = g.Save.workshops.Where(w => w.ready.Contains(who.Wish)).Select(w => w.hall).FirstOrDefault();
                if (h != 0) { yield return Deliver(who, Station.In<BenchStation>(h, b => b.benchIndex == 0), false); yield break; }
            }
            // 2. finished pieces: bench -> storeroom
            if (Storeroom.Full(g.Save)) yield break;
            int hall = 0;
            foreach (int h in new[] { 1, 2 }) if (g.WorkshopOpen(h) && g.WorkshopAt(h).ready.Count > 0) { hall = h; break; }
            if (hall == 0) yield break;
            var bench = Station.In<BenchStation>(hall, b => b.benchIndex == 0);
            var store = Station.All.OfType<StoreroomStation>().FirstOrDefault();
            if (bench == null || store == null) yield break;
            yield return Walk(bench);
            if (!At(bench)) yield break;
            string id = g.CourierTakesCommission(hall);
            if (id == null) yield break;                         // the player took it meanwhile
            stack.Show(0, id);
            var waiting = g.CollectorWants(id);                  // someone came for it while we walked: straight there
            if (waiting != null && waiting.Counter != null) { yield return HandOver(waiting, id); yield break; }
            yield return Walk(store);
            if (g.CourierStores(id)) { stack.Show(0, null); AudioManager.Play("storage"); yield break; }
            // the storeroom filled up meanwhile: back on the bench shelf, never lost
            g.WorkshopAt(hall).ready.Add(id);
            stack.Show(0, null);
        }

        /// <summary>Fetch a collector's piece from the storeroom or a bench and hand it over.</summary>
        IEnumerator Deliver(Collector who, Station from, bool storeroom)
        {
            var g = Game.I;
            if (from == null) yield break;
            yield return Walk(from);
            if (!At(from) || who == null || !who.AtCounter) yield break;
            int hall = from.hall;
            string id = storeroom ? g.CourierTakesFromStoreroom(who.Wish) : g.CourierTakesCommission(hall, who.Wish);
            if (id == null) yield break;
            if (id != who.Wish)                                    // the wanted one went meanwhile: put this one back
            {
                if (storeroom) g.CourierStores(id); else g.WorkshopAt(hall).ready.Add(id);
                yield break;
            }
            stack.Show(0, id);
            yield return HandOver(who, id);
        }

        IEnumerator HandOver(Collector who, string id)
        {
            var g = Game.I;
            if (who != null && who.Counter != null) yield return Walk(who.Counter);
            stack.Show(0, null);
            if (who != null && who.AtCounter && g.GiveToCollector(who, who.Counter.Top, id)) yield break;
            // they left meanwhile: the piece goes to the storeroom (or back to its bench), never lost
            if (!g.CourierStores(id) && g.Cases.TryGetValue(id, out var c)) g.WorkshopAt(c.Hall).ready.Add(id);
        }

        IEnumerator CarryArtifact()
        {
            var g = Game.I;
            string id = g.Save.waiting[0];
            var bench = Station.In<BenchStation>(g.HallOf(id), b => b.benchIndex == 0);
            var target = Station.All.OfType<PedestalStation>().FirstOrDefault(p => p.Accepts(id));
            if (bench == null || target == null) yield break;
            yield return Walk(bench);
            if (!g.Save.waiting.Contains(id) || !At(bench)) yield break;       // the player took it meanwhile
            stack.Show(0, id);
            yield return Walk(target);
            stack.Show(0, null);
            if (g.Save.waiting.Contains(id) && At(target)) g.DisplayArtifact(id, target.Top, fromCourier: true);
        }

        // ------------------------------------------------------------------ restorer
        IEnumerator RestorerLoop()
        {
            var g = Game.I;
            var bench = Station.In<BenchStation>(hall, b => b.benchIndex == 0);
            if (bench == null || !g.WorkshopOpen(hall)) yield break;
            if (!At(bench)) { yield return Walk(bench); yield break; }
            // at the bench: restore while there is work (the bench bubble shows the percentage)
            float t = 0f;
            while (g.CommissionsAt(hall) && Workshop.CanWork(g.WorkshopAt(hall)) && t < 5f)
            {
                g.WorkOnCommission(hall, Balance.RestorerWorkPerSecond * Speed * Time.deltaTime, bench.Top, byHand: false);
                t += Time.deltaTime;
                yield return null;
            }
        }

        // ------------------------------------------------------------------ cleaner
        IEnumerator CleanerLoop()
        {
            // the nearest dirt this cleaner can actually walk to (a Hall II cleaner cannot reach Hall I while the
            // corridor gate is shut); before, an unreachable patch was cleaned from afar without anyone moving
            var walk = Game.I.Layout.Walkable();
            LitterStation litter = null;
            foreach (var l in LitterManager.ByDistance(transform.position, this))
                if (GridPath.Find(walk, walker.Cell, l.StandCell(walker.Cell)) != null) { litter = l; break; }
            if (litter == null) { yield return new WaitForSeconds(1.5f); yield break; }
            litter.claimedBy = this;
            yield return Walk(litter);
            if (litter == null) yield break;                     // the player mopped it meanwhile
            if (!At(litter)) { litter.claimedBy = null; yield break; }   // did not get there: never clean from afar
            yield return new WaitForSeconds(Wait(Balance.CleanerSweepSeconds));
            if (litter != null && At(litter)) litter.Sweep(byStaff: true);
        }

        // ------------------------------------------------------------------ clerk
        IEnumerator ClerkLoop()
        {
            yield return new WaitForSeconds(Wait(Balance.ClerkSeconds));
            var g = Game.I;
            var booth = Station.All.OfType<BoothStation>().FirstOrDefault();
            if (g.Save.ticketsWaiting > 0 && booth != null) g.CollectTickets(booth.Top);
        }
    }
}
