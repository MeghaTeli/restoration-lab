// Assets/Scripts/Presentation/Agents/Staff.cs
// Everyone you hire. Each person is in the scene from the start (so the Scene view shows the whole museum) and is
// hidden until hired, except Sam, who always stands at the ticket booth and only starts collecting once hired.
// Training a role (Staffing.Train, the Staff panel) makes them walk and work faster: Balance.StaffSpeed.
//   Digger   - shards for the current case, and for the commissions of finished halls (crate or pit, basin, bench)
//   Courier  - finished artifacts to their display; then commission pieces from the benches to the booth to sell
//   Restorer - one per finished hall: works on that hall's commissions at its bench
//   Cleaner  - up to two: sweeps up the litter visitors drop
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
                bool hired = Game.I.Has(HireId);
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
            // then commission pieces: bench -> ticket booth
            int hall = 0;
            foreach (int h in new[] { 1, 2 }) if (g.WorkshopOpen(h) && g.WorkshopAt(h).ready.Count > 0) { hall = h; break; }
            if (hall == 0) yield break;
            var bench = Station.In<BenchStation>(hall, b => b.benchIndex == 0);
            var booth = Station.All.OfType<BoothStation>().FirstOrDefault();
            if (bench == null || booth == null) yield break;
            yield return Walk(bench);
            if (!At(bench)) yield break;
            string id = g.CourierTakesCommission(hall);
            if (id == null) yield break;                         // the player took it meanwhile
            stack.Show(0, id);
            yield return Walk(booth);
            stack.Show(0, null);
            g.SellCommission(booth.Top, id);                    // even without a route the piece is never lost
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
            var litter = LitterManager.Nearest(transform.position, this);
            if (litter == null) { yield return new WaitForSeconds(1.5f); yield break; }
            litter.claimedBy = this;
            yield return Walk(litter);
            if (litter == null) yield break;                     // someone else swept it
            yield return new WaitForSeconds(Wait(Balance.CleanerSweepSeconds));
            if (litter != null) litter.Sweep(byStaff: true);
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
