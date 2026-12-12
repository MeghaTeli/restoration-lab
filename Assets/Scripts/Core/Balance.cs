// Assets/Scripts/Core/Balance.cs
// Every economy number in one place (GDD section 7). Tune here, never in MonoBehaviours.
using System;
using System.Collections.Generic;
using System.Linq;

namespace RL.Core
{
    public sealed class UnlockDef
    {
        public readonly string Id, Name, Effect;
        public readonly int Cost;
        public readonly string Requires; // another unlock id, or null
        public readonly int Hall;        // 0, or a hall that must be fully restored first (its workshop's restorer)
        public UnlockDef(string id, string name, int cost, string effect, string requires = null, int hall = 0)
        {
            Id = id; Name = name; Cost = cost; Effect = effect; Requires = requires; Hall = hall;
        }
    }

    public static class Balance
    {
        public const int StartCoins = 300;           // Day 20 run: 1,000 bought the Digger before T1; it should come around T3
        public const float StartRating = 3.0f;
        public const float MaxRating = 5.0f;
        public const float MistakePenalty = 0.05f;
        public const float RatingPerStar = 0.1f;
        public const int TicketPrice = 25;
        public const int MaxTicketsWaiting = 9;
        public const int ForgeryBounty = 300;
        public const float OfflineShare = 0.5f;
        public const double OfflineCapSeconds = 4 * 3600;
        public const int BaseSatchel = 6;
        public const int ShardsPerCrateVisit = 2;
        public const float PlayerSpeed = 1.7f;       // world units per second (about 3 tiles/s along a grid axis)
        public const float DiggerSecondsPerShard = 4f;

        // Hall II stage 3: Roman shards are dug up in the yard and washed at the basin before the bench takes them.
        public const int DigStrokesPerFind = 2;      // trowel strokes at a pit for one find
        public const int ShardsPerFind = 2;          // same as a crate visit, so a Roman case costs two presses more per find
        // Night tours: a group follows you past a few displays after dark, once a night.
        public const int TourMinDisplayed = 3;
        public const int TourMaxStops = 4;
        public const int TourPayPerStop = 100;       // tips at each stop
        public const int TourFinishBonus = 300;      // paid only when every stop is seen
        public const float TourRating = 0.1f;        // a finished tour is good word of mouth

        // Day 20 timed run: the first curator request (+2,000 after T3) made everything affordable at M1. Courier
        // (meant for after M2) and the large satchel (meant for late) now cost more than M1 can pay; the M2 payouts
        // (forgery bounty, +1,500 and +2,500 from the curator) reach them.
        public static readonly IReadOnlyList<UnlockDef> Unlocks = new List<UnlockDef>
        {
            new UnlockDef("digger",    "Hire a Digger",     800,  "Brings shards from the dig site to the bench for you"),
            new UnlockDef("satchel8",  "Bigger satchel",    900,  "Carry 8 shards"),
            new UnlockDef("magnifier", "Magnifier desk",    1200, "Tool marks show on the shard itself, not only in the table"),
            new UnlockDef("bench2",    "Bench 2",           1500, "A second bench; needed for the twin jars"),
            new UnlockDef("courier",   "Hire a Courier",    2500, "Carries finished artifacts to their pedestal"),
            new UnlockDef("satchel10", "Large satchel",     3000, "Carry 10 shards", "satchel8"),
            // Endless play: staff that keep finished halls working (Workshop, Litter)
            new UnlockDef("clerk",     "Hire a Ticket clerk", 1500, "Sam collects ticket money at the booth for you"),
            new UnlockDef("cleaner1",  "Hire a Cleaner",    1200, "Mops the dirty floor visitors leave"),
            new UnlockDef("cleaner2",  "Second Cleaner",    2800, "Two cleaners keep both halls spotless", "cleaner1"),
            new UnlockDef("restorer1", "Hall I Restorer",   3000, "Restores collector orders at the Hall I bench", null, 1),
            new UnlockDef("restorer2", "Hall II Restorer",  6000, "Restores collector orders at the Roman workbench", null, 2),
        }.AsReadOnly();

        // ---- endless play: commissions (Workshop) once a hall is fully restored
        public const int CommissionShards = 4;           // shards a commission needs at the bench
        public const float CommissionWork = 10f;         // work to restore one
        public const float WorkPerPress = 2f;            // one press of the action button: 5 presses by hand
        public const float RestorerWorkPerSecond = 0.5f; // a level-1 restorer: 20 s per piece
        public const int CommissionShelf = 3;            // finished pieces waiting at a bench before work stops
        public static int CommissionPay(int hall) => hall >= 2 ? 650 : 400;

        // ---- collectors and the storeroom: finished pieces are kept in the storeroom (the Hall I workshop shelves)
        // until a collector walks in wanting one; their thought cloud shows which piece.
        public const int StoreroomSize = 8;
        public const float CollectorEverySeconds = 50f;  // a new collector at most this often, while a hall takes commissions
        public const float CollectorPatience = 150f;     // seconds a collector waits at the counter before leaving
        public const int MaxCollectors = 2;              // waiting at the same time (two counter spots)
        public const float CollectorWantsStock = 0.6f;   // chance they ask for a piece you already have, when you have any

        // ---- staff levels: every role trains from level 1 to StaffMaxLevel, each level 25% faster
        public const int StaffMaxLevel = 5;
        public static float StaffSpeed(int level) => 1f + 0.25f * (Math.Max(1, Math.Min(StaffMaxLevel, level)) - 1);
        /// <summary>Cost to train a role from this level to the next (0 at the top level).</summary>
        public static int TrainCost(string role, int level)
        {
            if (level >= StaffMaxLevel) return 0;
            int baseCost = role == "restorer" ? 1200 : role == "courier" ? 800 : role == "digger" ? 600 : role == "clerk" ? 500 : 400;
            return baseCost << (level - 1);              // doubles every level
        }
        public const float ClerkSeconds = 10f;           // a level-1 clerk empties the booth this often
        public const float CleanerSweepSeconds = 1.5f;

        // ---- litter: the more visitors, the more litter; each piece lowers the ticket rate until it is swept up,
        // and a museum this dirty closes (no visitors, no tickets) until it is clean enough again.
        public const float LitterbugChance = 0.25f;      // about 1 visitor in 4 drops one piece of litter; the rest are tidy
        public const int MaxLitter = 24;
        public const float LitterPenaltyEach = 0.025f, LitterFloor = 0.7f;
        public const int LitterClosed = 8;               // this much litter closes the museum ...
        public const int LitterReopen = 3;               // ... until it is down to this much
        public const int LitterWarn = 5;                 // a warning before it closes (5, 6, 7 dirty patches)

        /// <summary>The museum's state for the player: open and clean, a warning (closing soon), or closed.</summary>
        public enum Cleanness { Clean, Warning, Closed }
        public static Cleanness CleannessOf(int litter, bool closed) =>
            closed ? Cleanness.Closed : litter >= LitterWarn ? Cleanness.Warning : Cleanness.Clean;

        /// <summary>Closed: how many more patches to mop before it opens again.</summary>
        public static int PatchesToReopen(int litter) => Math.Max(0, litter - LitterReopen);
        /// <summary>Closed for cleaning? Closes at LitterClosed, opens again at LitterReopen or less (in between it
        /// stays as it was, so it does not flicker open and shut with every piece).</summary>
        public static bool ClosedForCleaning(int litter, bool wasClosed) =>
            litter >= LitterClosed || (wasClosed && litter > LitterReopen);

        public static UnlockDef Unlock(string id) => Unlocks.FirstOrDefault(u => u.Id == id);

        public static float VisitorsPerMinute(float rating, int displayed) => 4f + rating * 4f + displayed * 0.5f;

        public static double SecondsPerTicket(float rating, int displayed) => 60.0 / VisitorsPerMinute(rating, displayed);

        /// <summary>Visitors stay away from a messy museum: 1 when clean, 2.5% less per piece of litter, never below 70%.</summary>
        public static float Cleanliness(int litter) => Math.Max(LitterFloor, 1f - LitterPenaltyEach * Math.Max(0, litter));

        public static int SatchelCapacity(ICollection<string> unlocks) =>
            unlocks.Contains("satchel10") ? 10 : unlocks.Contains("satchel8") ? 8 : BaseSatchel;

        /// <summary>Coins earned while away: half the ticket rate, capped at 4 hours, never negative.</summary>
        public static long OfflineCoins(float rating, int displayed, double secondsAway)
        {
            if (secondsAway <= 0 || double.IsNaN(secondsAway)) return 0;
            double s = Math.Min(secondsAway, OfflineCapSeconds);
            double tickets = s / SecondsPerTicket(rating, displayed) * OfflineShare;
            return (long)Math.Floor(tickets) * TicketPrice;
        }

        public static float ClampRating(float r) => Math.Max(0f, Math.Min(MaxRating, r));

        public static float RatingForDisplay(int quality) => quality * RatingPerStar;
    }
}
