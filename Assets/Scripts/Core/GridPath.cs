// Assets/Scripts/Core/GridPath.cs
// Breadth-first search on the hall's walkable cells. Used by staff and visitors.
using System.Collections.Generic;

namespace RL.Core
{
    public static class GridPath
    {
        static readonly (int dc, int dr)[] Steps = { (0, -1), (0, 1), (-1, 0), (1, 0) };

        /// <summary>Shortest 4-neighbour path from start to goal (both included), or null if unreachable.
        /// walkable[c, r] must be true for every cell on the path except that start and goal may be blocked
        /// (a station's own cell is usually blocked, the agent stands next to it).</summary>
        public static List<(int c, int r)> Find(bool[,] walkable, (int c, int r) start, (int c, int r) goal)
        {
            int w = walkable.GetLength(0), h = walkable.GetLength(1);
            bool Inside(int c, int r) => c >= 0 && r >= 0 && c < w && r < h;
            if (!Inside(start.c, start.r) || !Inside(goal.c, goal.r)) return null;
            var prev = new Dictionary<(int, int), (int, int)>();
            var q = new Queue<(int c, int r)>();
            q.Enqueue(start); prev[start] = start;
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                if (cur.Equals(goal)) break;
                foreach (var (dc, dr) in Steps)
                {
                    var n = (c: cur.c + dc, r: cur.r + dr);
                    if (!Inside(n.c, n.r) || prev.ContainsKey(n)) continue;
                    if (!walkable[n.c, n.r] && !n.Equals(goal)) continue;
                    prev[n] = cur; q.Enqueue(n);
                }
            }
            if (!prev.ContainsKey(goal)) return null;
            var path = new List<(int c, int r)>();
            for (var p = goal; ; p = prev[p])
            {
                path.Add(p);
                if (p.Equals(start)) break;
            }
            path.Reverse();
            return path;
        }

        /// <summary>The walkable neighbour of a (usually blocked) station cell that is closest to 'from'.</summary>
        public static (int c, int r)? StandCell(bool[,] walkable, (int c, int r) station, (int c, int r) from)
        {
            int w = walkable.GetLength(0), h = walkable.GetLength(1);
            (int c, int r)? best = null; int bestD = int.MaxValue;
            for (int dc = -1; dc <= 1; dc++)
                for (int dr = -1; dr <= 1; dr++)
                {
                    int c = station.c + dc, r = station.r + dr;
                    if ((dc == 0 && dr == 0) || c < 0 || r < 0 || c >= w || r >= h || !walkable[c, r]) continue;
                    int d = System.Math.Abs(c - from.c) + System.Math.Abs(r - from.r);
                    // prefer the side facing the camera (larger c + r is drawn in front): standing behind a tall
                    // shelf hid Maya completely (playtest)
                    d += dc + dr < 0 ? 8 : dc + dr == 0 ? 2 : 0;
                    if (d < bestD) { bestD = d; best = (c, r); }
                }
            return best;
        }
    }
}
