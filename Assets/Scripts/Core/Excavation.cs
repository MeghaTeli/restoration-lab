// Assets/Scripts/Core/Excavation.cs
// Hall II stage 3: Roman shards do not come in crates. You dig them up at a pit in the yard in front of Hall II
// (a few trowel strokes per find), carry them in caked in earth, and wash them at the basin beside the Roman
// workbench. The bench only takes clean shards. Hall I's crates still hold clean, catalogued Egyptian shards.
using System;

namespace RL.Core
{
    public static class Excavation
    {
        /// <summary>true if this hall's shards are dug up and washed instead of taken from a crate.</summary>
        public static bool Dug(int hall) => hall >= 2;

        /// <summary>Everything in the satchel, clean and dirty: this is what the capacity limits.</summary>
        public static int Carried(SaveData s) => s.carriedShards + s.carriedDirty;

        /// <summary>One trowel stroke at a pit. strokes is the pit's progress so far; it comes back reset after a
        /// find. Returns the dirty shards found (0 on the strokes before the find, or with a full satchel).</summary>
        public static int Dig(SaveData s, ref int strokes, int capacity)
        {
            int room = capacity - Carried(s);
            if (room <= 0) return 0;
            strokes++;
            if (strokes < Balance.DigStrokesPerFind) return 0;
            strokes = 0;
            int n = Math.Min(room, Balance.ShardsPerFind);
            s.carriedDirty += n;
            return n;
        }

        /// <summary>Wash every dirty shard in the satchel. Returns how many were washed.</summary>
        public static int Wash(SaveData s)
        {
            int n = s.carriedDirty;
            s.carriedShards += n;
            s.carriedDirty = 0;
            return n;
        }
    }
}
