// Assets/Scripts/Core/Workshop.cs
// Endless play. Once a hall is fully restored its workbench does not fall silent: collectors send commissions.
// Bring CommissionShards shards to the bench (Hall II's are dug up and washed, as for its cases), restore the piece
// (presses of the action button, or a Restorer working on their own), carry it to the ticket booth and sell it.
// Up to CommissionShelf finished pieces wait at the bench. Digger, Restorer and Courier can run the whole loop.
// The piece is named after one of the hall's own artifacts (a collector wants "one like it"), in rotation.
using System;
using System.Collections.Generic;
using System.Linq;

namespace RL.Core
{
    [Serializable]
    public sealed class WorkshopSave
    {
        public int hall;
        public int shards;                                // at the bench for the current commission
        public float work;                                // restoration done on it so far
        public int jobs;                                  // commissions finished here (picks the next piece's name)
        public List<string> ready = new List<string>();   // finished pieces waiting to be sold (case ids they copy)
    }

    public static class Workshop
    {
        public static bool Open(int hall, SaveData s, IDictionary<string, CaseDef> cases) =>
            cases.Values.Any(c => c.Hall == hall) && Progression.HallComplete(hall, s, cases);

        public static WorkshopSave Get(SaveData s, int hall)
        {
            var w = s.workshops.FirstOrDefault(x => x.hall == hall);
            if (w == null) { w = new WorkshopSave { hall = hall }; s.workshops.Add(w); }
            return w;
        }

        public static bool ShelfFull(WorkshopSave w) => w.ready.Count >= Balance.CommissionShelf;
        public static bool NeedsShards(WorkshopSave w) => !ShelfFull(w) && w.shards < Balance.CommissionShards;
        public static bool CanWork(WorkshopSave w) => !ShelfFull(w) && w.shards >= Balance.CommissionShards;
        public static float Progress(WorkshopSave w) => Math.Min(1f, w.work / Balance.CommissionWork);

        /// <summary>Lay shards on the bench for the commission. Returns how many it took.</summary>
        public static int Deliver(WorkshopSave w, int carried)
        {
            if (!NeedsShards(w)) return 0;
            int n = Math.Min(carried, Balance.CommissionShards - w.shards);
            w.shards += n;
            return n;
        }

        /// <summary>Restoration work (a press, or a restorer's seconds). Returns the finished piece's id, or null.</summary>
        public static string Work(WorkshopSave w, float amount, IDictionary<string, CaseDef> cases)
        {
            if (!CanWork(w) || amount <= 0f) return null;
            w.work += amount;
            if (w.work < Balance.CommissionWork) return null;
            string id = PieceFor(w.hall, w.jobs, cases);
            w.ready.Add(id);
            w.jobs++; w.shards = 0; w.work = 0f;
            return id;
        }

        /// <summary>Take the oldest finished piece off the bench (you or the Courier). Null if none.</summary>
        public static string Take(WorkshopSave w)
        {
            if (w.ready.Count == 0) return null;
            string id = w.ready[0];
            w.ready.RemoveAt(0);
            return id;
        }

        /// <summary>The hall's artifacts in case order, one after another, forever.</summary>
        public static string PieceFor(int hall, int job, IDictionary<string, CaseDef> cases)
        {
            var ids = cases.Values.Where(c => c.Hall == hall).Select(c => c.Id).OrderBy(id => id, StringComparer.Ordinal).ToList();
            return ids.Count == 0 ? null : ids[job % ids.Count];
        }

        /// <summary>Coins for selling a piece: the hall's price, a little more with a good rating (up to +20% at 5 stars).</summary>
        public static int Price(int hall, float rating) =>
            (int)Math.Round(Balance.CommissionPay(hall) * (1f + 0.1f * Math.Max(0f, rating - 3f)));
    }

    /// <summary>Staff roles, how many of each you may hire, and their trained level.</summary>
    public static class Staffing
    {
        public static int Level(SaveData s, string role) => s.staffLevels.TryGetValue(role, out var l) ? Math.Max(1, l) : 1;
        public static float Speed(SaveData s, string role) => Balance.StaffSpeed(Level(s, role));

        /// <summary>The hire unlocks of a role (more than one = several people, e.g. two cleaners).</summary>
        public static string[] Hires(string role)
        {
            switch (role)
            {
                case "cleaner": return new[] { "cleaner1", "cleaner2" };
                case "restorer": return new[] { "restorer1", "restorer2" };
                default: return new[] { role };
            }
        }

        public static int Hired(SaveData s, string role) => Hires(role).Count(s.Has);

        /// <summary>Raise a role one level. False at the top level, with nobody hired, or without the coins.</summary>
        public static bool Train(SaveData s, string role)
        {
            int lv = Level(s, role), cost = Balance.TrainCost(role, lv);
            if (cost <= 0 || Hired(s, role) == 0 || s.coins < cost) return false;
            s.coins -= cost;
            s.staffLevels[role] = lv + 1;
            return true;
        }
    }
}
