// Assets/Scripts/Presentation/World/StoreroomStation.cs
// The storeroom: store finished pieces, take out the one a collector wants.
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    /// <summary>The storeroom: the tall shelves in the Hall I workshop ('S' in the layout). Finished commission
    /// pieces are kept here (up to Balance.StoreroomSize) until a collector wants one.</summary>
    public class StoreroomStation : Station
    {
        public override Verb CurrentVerb()
        {
            int n = G.Save.storeroom.Count;
            if (G.CarryingPiece)
                return Storeroom.Full(G.Save) ? new Verb($"Storeroom full ({n})", false)
                     : new Verb($"Store the {PieceName(G.Save.carriedCommission)}");
            if (G.TrayFull) return Verb.None;
            return n > 0 ? new Verb($"Open the storeroom ({n})") : Verb.None;
        }

        /// <summary>Carrying a piece: it goes on the shelf. Hands free: the storeroom opens and shows every piece
        /// kept there, and you choose which one to take out (playtest: you could not see what was inside).</summary>
        public override void Use()
        {
            if (G.CarryingPiece) { G.StorePiece(Top); return; }
            if (G.Save.storeroom.Count == 0) return;
            if (Autopilot.FreePlay) { var want = Wanted(); if (want != null) G.TakeFromStoreroom(want); return; }
            Panels.ShowStoreroom();
        }

        /// <summary>A piece in the storeroom that a waiting collector wants (and nobody is bringing yet).</summary>
        public static string Wanted()
        {
            foreach (var c in Collector.Waiting)
                if (c.AtCounter && Game.I.Save.storeroom.Contains(c.Wish) && Game.I.Save.carriedCommission != c.Wish) return c.Wish;
            return null;
        }

        public override string Bubble()
        {
            int n = G.Save.storeroom.Count;
            if (n == 0 && !G.CarryingPiece) return null;
            return Wanted() != null ? "Collector's piece!" : $"Storeroom {n}/{Balance.StoreroomSize}";
        }
        public override Color BubbleColor => Wanted() != null ? Palette.Gold : Palette.Teal;

        static string PieceName(string id) => Game.I.Cases.TryGetValue(id, out var c) ? c.Name : id;
    }
}
