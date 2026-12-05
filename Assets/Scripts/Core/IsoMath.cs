// Assets/Scripts/Core/IsoMath.cs
// Grid <-> world maths for the 2:1 isometric view (no UnityEngine types, so it is testable in EditMode).
// Cell (c, r): c runs down-right along the back-right wall, r runs down-left along the back-left wall.
// 1 world unit = 256 px = one tile width. Row 0 / column 0 are at the back (top of the screen).
using System;

namespace RL.Core
{
    public readonly struct Float2
    {
        public readonly float X, Y;
        public Float2(float x, float y) { X = x; Y = y; }
        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }

    public static class IsoMath
    {
        public const float HalfWidth = 0.5f;   // half a tile, horizontally
        public const float HalfHeight = 0.25f; // half a tile, vertically

        /// <summary>Centre of the cell's floor diamond.</summary>
        public static Float2 CellCenter(float c, float r) => new Float2((c - r) * HalfWidth, -(c + r) * HalfHeight);

        /// <summary>Bottom vertex of the cell's floor diamond = where a Kenney sprite's bottom-centre pivot goes.</summary>
        public static Float2 CellBottom(float c, float r) => new Float2((c - r) * HalfWidth, -(c + r) * HalfHeight - HalfHeight);

        /// <summary>Fractional cell coordinates of a world point (inverse of CellCenter).</summary>
        public static Float2 WorldToCellF(float x, float y) => new Float2(x - 2f * y, -x - 2f * y);

        /// <summary>The cell that contains a world point.</summary>
        public static (int c, int r) WorldToCell(float x, float y)
        {
            var f = WorldToCellF(x, y);
            return ((int)Math.Round(f.X, MidpointRounding.AwayFromZero), (int)Math.Round(f.Y, MidpointRounding.AwayFromZero));
        }
    }
}
