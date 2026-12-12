// Assets/Scripts/Core/Tips.cs
// First-time guidance for everything after the first case: Dr. Nadia's card and the golden floor trail (the same
// ones as the first three minutes, Onboarding) explain each new thing the first time it happens and point at
// the next station, step by step, until the player has done it once:
//   orders    - a finished hall takes collector orders: shards, restore, storeroom, hand it to a collector
//               (step by step until the first piece is sold)
//   litter    - the first dirty floor: take the mop, walk over it (until you mop once, or hire a Cleaner)
//   closed    - the museum is closed for cleaning (every time: it is urgent)
//   staff     - after the first sale: staff can run orders for you (until the Upgrades desk is opened)
//   night     - the first night a tour is possible (until a tour starts)
// Like Onboarding, the step is worked out from the save every frame; only "done" is stored (SaveData.tips).
using System.Collections.Generic;

namespace RL.Core
{
    public enum OrderStep { None, BringShards, WashShards, DeliverShards, Restore, TakePiece, Store, FetchFromStore, Give, WaitForCollector }

    public static class Tips
    {
        public const string Orders = "orders", Litter = "litter", Staff = "staff", Night = "night", Closed = "closed";

        public static bool Done(SaveData s, string id) => s.tips.Contains(id);
        public static void MarkDone(SaveData s, string id) { if (!s.tips.Contains(id)) s.tips.Add(id); }

        /// <summary>The next step of a collector order, from what is where right now.</summary>
        /// <param name="benchShards">shards already on the order's bench</param>
        /// <param name="clean">clean shards in the satchel; <paramref name="dirty"/>: muddy ones (Hall II)</param>
        /// <param name="room">shards the satchel can still take</param>
        /// <param name="canWork">the bench has its shards and can be restored</param>
        /// <param name="benchReady">finished pieces waiting on the bench</param>
        /// <param name="carrying">a finished piece in your hands; <paramref name="carryingWanted"/>: one a waiting collector wants</param>
        /// <param name="storeHasWanted">the storeroom has a piece a waiting collector wants</param>
        /// <param name="stored">pieces in the storeroom</param>
        /// <param name="storeFull">the storeroom is full</param>
        public static OrderStep NextOrderStep(int benchShards, int clean, int dirty, int room, bool canWork, int benchReady,
                                              bool carrying, bool carryingWanted, bool storeHasWanted, int stored, bool storeFull)
        {
            if (carrying) return carryingWanted ? OrderStep.Give : storeFull ? OrderStep.WaitForCollector : OrderStep.Store;
            if (storeHasWanted) return OrderStep.FetchFromStore;
            // a piece is already in the storeroom: now a collector has to come (guide bot: the lesson kept sending the
            // player back to make more pieces while the museum was paused, so no collector could ever arrive)
            if (stored > 0) return OrderStep.WaitForCollector;
            if (benchReady > 0 && !storeFull) return OrderStep.TakePiece;
            if (canWork) return OrderStep.Restore;
            int need = Balance.CommissionShards - benchShards;
            if (need > 0)
            {
                bool enough = clean + dirty >= need || room <= 0;
                if (!enough) return OrderStep.BringShards;
                return dirty > 0 ? OrderStep.WashShards : OrderStep.DeliverShards;
            }
            return stored > 0 || benchReady > 0 ? OrderStep.WaitForCollector : OrderStep.None;
        }

        /// <summary>What Dr. Nadia says for each order step. <paramref name="piece"/>: the wanted piece's name, or null.</summary>
        public static string OrderText(OrderStep step, int hall, string act, string piece)
        {
            string bench = hall >= 2 ? "the Roman workbench" : "Bench 1";
            switch (step)
            {
                case OrderStep.BringShards:
                    return (hall >= 2 ? "Rome is complete, so collectors now order copies of its pieces! " : "The hall is complete, so collectors now order copies of its artifacts! ")
                         + $"The bench bubble says \"Collector order: shards 0/4\". Bring 4 shards: follow the lights {(hall >= 2 ? "to a pit in the yard" : "to the crates")} and {act}.";
                case OrderStep.WashShards:
                    return $"Wash the muddy shards at the basin first, then {act}.";
                case OrderStep.DeliverShards:
                    return $"Enough shards. Lay them on {bench}: {act} there.";
                case OrderStep.Restore:
                    return $"Now restore the piece: {act} at {bench} a few times and watch \"Restoring\" fill up to 100%. A Restorer (Staff) can do this for you later.";
                case OrderStep.TakePiece:
                    return $"Finished! Pick the piece up from {bench}.";
                case OrderStep.Store:
                    return "Keep it in the storeroom: the tall shelves in the Hall I workshop. Collectors come for these pieces, and the storeroom holds 8.";
                case OrderStep.FetchFromStore:
                    return $"A collector wants the {piece} piece and you have one: take it out of the storeroom.";
                case OrderStep.Give:
                    return $"The collector waits on the gold mat by the ticket booth; their thought cloud shows the {piece}. Walk up and {act} to hand it over. The bar under their cloud is how long they will wait.";
                case OrderStep.WaitForCollector:
                    return "The piece is ready. Collectors walk in every minute or so; when one comes, their thought cloud shows which piece they want. Keep restoring in the meantime!";
                default: return "";
            }
        }

        public static string LitterText(bool hasMop, string act) => hasMop
            ? "Now walk over the dirty patch: the mop cleans it as you go. Keep the mop while you work and clean as you pass."
            : $"Oh dear, a visitor walked mud in. Take the mop from the blue bucket ({act}), then walk over the dirt to clean it. Dirt puts visitors off, and at {Balance.LitterClosed} patches the museum closes! A Cleaner (Staff) mops for you.";

        public static string ClosedText(int litter, bool hasMop)
        {
            int left = Balance.PatchesToReopen(litter);
            return $"CLOSED FOR CLEANING. No visitors, no collectors, no tickets. Mop {left} more dirty patch{(left == 1 ? "" : "es")} to reopen. "
                 + (hasMop ? "Walk over the dirt with the mop (follow the lights)." : "Take the mop from the blue bucket (follow the lights), then walk over the dirt.");
        }

        public static string WarningText(int litter) =>
            $"The floor is getting dirty: {litter} of {Balance.LitterClosed} patches. At {Balance.LitterClosed} the museum closes and no visitors come in. Mop now!";

        public const string StaffText =
            "Your first sale! Staff can run all of this for you: a Restorer works the bench, the Courier brings collectors their pieces, the Digger brings shards. See them at the Upgrades desk.";

        public const string NightText =
            "Night has fallen. Take a group on a lantern tour: start it at the lantern by the entrance, then walk them to the glowing displays for tips.";
    }
}
