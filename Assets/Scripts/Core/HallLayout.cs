// Assets/Scripts/Core/HallLayout.cs
// Parser for Assets/Resources/Halls/<hall>.txt (format documented at the top of that file).
// Used by the editor HallBuilder, by HallGrid at runtime (walkable cells) and mirrored by Tools/art/preview_hall.py.
using System;
using System.Collections.Generic;

namespace RL.Core
{
    public sealed class LegendEntry
    {
        public char Glyph; public string Role, Pack, Sprite, Facing, Blocks; public int W, H;
        // Own: = painted in Krita, Art: = rendered from free 3D kits (Tools/art/render_props.py).
        // Both are one sprite per footprint; Kenney sprites repeat in every cell of the footprint.
        public bool IsOwn => Pack == "Own" || Pack == "Art";
        public bool IsBlocking => Blocks == "yes" || Blocks == "locked";
    }

    public sealed class HallObject
    {
        public LegendEntry Entry; public int C, R;            // anchor = top-left cell of the footprint
        public int FrontC => C + Entry.W - 1;                 // front cell (its bottom vertex is the footprint's bottom vertex)
        public int FrontR => R + Entry.H - 1;
        public float CenterC => C + (Entry.W - 1) * 0.5f;
        public float CenterR => R + (Entry.H - 1) * 0.5f;
    }

    public sealed class HallLayout
    {
        /// <summary>Floor glyph for "no floor here": the desert between the halls. Never walkable.</summary>
        public const char Void = '_';
        public int Width, Height;
        public char[,] Floor;                                 // [column, row]
        /// <summary>Objects with the role "gate" block their cells until this is set (Hall II's doorway opens
        /// when Hall I is fully restored).</summary>
        public bool GateOpen;
        public readonly Dictionary<char, (string pack, string sprite, string tint)> Tiles = new Dictionary<char, (string, string, string)>();
        public readonly Dictionary<char, LegendEntry> Legend = new Dictionary<char, LegendEntry>();
        public readonly List<HallObject> Objects = new List<HallObject>();
        public readonly Dictionary<string, (string pack, string sprite, string facing)> Walls = new Dictionary<string, (string, string, string)>();

        public static HallLayout Parse(string text)
        {
            var L = new HallLayout();
            var floor = new List<string>(); var objects = new List<string>();
            string sec = null;
            foreach (var raw in text.Replace("\r", "").Split('\n'))
            {
                var line = raw.TrimEnd();
                if (line.Trim().Length == 0 || line.TrimStart().StartsWith("#")) continue;
                if (line.StartsWith("[")) { sec = line.Trim('[', ']', ' '); continue; }
                var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                switch (sec)
                {
                    case "floor": floor.Add(line.Trim()); break;
                    case "objects": objects.Add(line.Trim()); break;
                    case "tiles":
                    {
                        var (pack, name) = Split(parts[1]);
                        L.Tiles[parts[0][0]] = (pack, name, parts[2]);
                        break;
                    }
                    case "legend":
                    {
                        if (parts.Length != 6) throw new FormatException("Legend line needs 6 columns: " + line);
                        var wh = parts[2].Split('x');
                        var (pack, name) = Split(parts[3]);
                        L.Legend[parts[0][0]] = new LegendEntry
                        {
                            Glyph = parts[0][0], Role = parts[1], W = int.Parse(wh[0]), H = int.Parse(wh[1]),
                            Pack = pack, Sprite = name, Facing = parts[4], Blocks = parts[5]
                        };
                        break;
                    }
                    case "walls":
                    {
                        var (pack, name) = Split(parts[1]);
                        L.Walls[parts[0]] = (pack, name, parts[2]);
                        break;
                    }
                }
            }
            L.Height = floor.Count;
            if (L.Height == 0 || objects.Count != L.Height) throw new FormatException("[floor] and [objects] must have the same number of rows");
            L.Width = floor[0].Length;
            L.Floor = new char[L.Width, L.Height];
            for (int r = 0; r < L.Height; r++)
            {
                if (floor[r].Length != L.Width || objects[r].Length != L.Width)
                    throw new FormatException($"Row {r} must have {L.Width} characters");
                for (int c = 0; c < L.Width; c++)
                {
                    L.Floor[c, r] = floor[r][c];
                    char g = objects[r][c];
                    if (g == '.' || g == '+') continue;
                    if (floor[r][c] == Void) throw new FormatException($"Object '{g}' at ({c},{r}) stands on no floor");
                    if (!L.Legend.TryGetValue(g, out var e)) throw new FormatException($"Glyph '{g}' at ({c},{r}) is not in [legend]");
                    L.Objects.Add(new HallObject { Entry = e, C = c, R = r });
                }
            }
            return L;
        }

        static (string, string) Split(string packName)
        {
            int i = packName.IndexOf(':');
            if (i < 0) throw new FormatException("Sprite must be Pack:name, got " + packName);
            return (packName.Substring(0, i), packName.Substring(i + 1));
        }

        public bool InBounds(int c, int r) => c >= 0 && r >= 0 && c < Width && r < Height;
        /// <summary>true if the cell has floor (inside a hall or the corridor between them).</summary>
        public bool HasFloor(int c, int r) => InBounds(c, r) && Floor[c, r] != Void;

        /// <summary>true = people can walk here. Blocking footprints, a closed gate and cells with no floor are false.
        /// Day 24: the grid is worked out once per (locked bench, gate) state and shared, because every path search
        /// asks for it. Read the array, never change it.</summary>
        public bool[,] Walkable(bool includeLocked = true)
        {
            int key = (includeLocked ? 1 : 0) + (GateOpen ? 2 : 0);
            if (_walkable[key] == null || _walkableObjects != Objects.Count)
            {
                if (_walkableObjects != Objects.Count) { System.Array.Clear(_walkable, 0, _walkable.Length); _walkableObjects = Objects.Count; }
                _walkable[key] = BuildWalkable(includeLocked);
            }
            return _walkable[key];
        }

        readonly bool[][,] _walkable = new bool[4][,];
        int _walkableObjects = -1;

        bool[,] BuildWalkable(bool includeLocked)
        {
            var w = new bool[Width, Height];
            for (int c = 0; c < Width; c++) for (int r = 0; r < Height; r++) w[c, r] = Floor[c, r] != Void;
            foreach (var o in Objects)
            {
                if (!o.Entry.IsBlocking) continue;
                if (o.Entry.Blocks == "locked" && !includeLocked) continue;
                if (o.Entry.Role == "gate" && GateOpen) continue;
                for (int dc = 0; dc < o.Entry.W; dc++)
                    for (int dr = 0; dr < o.Entry.H; dr++)
                        if (InBounds(o.C + dc, o.R + dr)) w[o.C + dc, o.R + dr] = false;
            }
            return w;
        }

        public IEnumerable<HallObject> ByRole(string role)
        {
            foreach (var o in Objects) if (o.Entry.Role == role) yield return o;
        }
    }
}
