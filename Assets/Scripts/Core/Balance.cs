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
        public UnlockDef(string id, string name, int cost, string effect, string requires = null)
        {
            Id = id; Name = name; Cost = cost; Effect = effect; Requires = requires;
        }
    }

    public static class Balance
    {
        public const int StartCoins = 1000;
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

        public static readonly IReadOnlyList<UnlockDef> Unlocks = new List<UnlockDef>
        {
            new UnlockDef("digger",    "Hire a Digger",     800,  "Brings shards from the dig site to the bench for you"),
            new UnlockDef("satchel8",  "Bigger satchel",    900,  "Carry 8 shards"),
            new UnlockDef("magnifier", "Magnifier desk",    1200, "Tool marks show on the shard itself, not only in the table"),
            new UnlockDef("bench2",    "Bench 2",           1500, "A second bench; needed for the twin jars"),
            new UnlockDef("courier",   "Hire a Courier",    1500, "Carries finished artifacts to their pedestal"),
            new UnlockDef("satchel10", "Large satchel",     2400, "Carry 10 shards", "satchel8"),
        }.AsReadOnly();

        public static UnlockDef Unlock(string id) => Unlocks.FirstOrDefault(u => u.Id == id);

        public static float VisitorsPerMinute(float rating, int displayed) => 4f + rating * 4f + displayed * 0.5f;

        public static double SecondsPerTicket(float rating, int displayed) => 60.0 / VisitorsPerMinute(rating, displayed);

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
