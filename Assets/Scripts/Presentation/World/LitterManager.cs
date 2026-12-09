// Assets/Scripts/Presentation/World/LitterManager.cs
// Endless play: visitors sometimes drop litter where they stop to look at a display. Every piece on the floor lowers
// the ticket rate a little (Balance.Cleanliness: -2.5% each, never below 70%) until someone sweeps it up: you (walk
// onto it and press the action button) or a Cleaner. Litter is not saved: the night cleaning crew clears it.
using System.Collections.Generic;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class LitterManager : MonoBehaviour
    {
        public static LitterManager I { get; private set; }
        [Tooltip("Litter sprites (Assets/Art/Sprites/Rendered/litter_*.png), set by SceneBuilder")] public Sprite[] sprites;

        static readonly List<LitterStation> _all = new List<LitterStation>();
        public static int Count => _all.Count;

        void Awake() => I = this;

        /// <summary>A visitor drops litter on this cell (a walkable cell without litter already).</summary>
        public static void Drop((int c, int r) cell)
        {
            if (I == null || I.sprites == null || I.sprites.Length == 0 || _all.Count >= Balance.MaxLitter) return;
            var w = Game.I.Layout.Walkable();
            if (!Game.I.Layout.InBounds(cell.c, cell.r) || !w[cell.c, cell.r]) return;
            foreach (var l in _all) if (l.c == cell.c && l.r == cell.r) return;
            var go = new GameObject($"Litter_{cell.c}_{cell.r}");
            go.transform.SetParent(I.transform, false);
            var p = IsoMath.CellBottom(cell.c, cell.r);
            go.transform.position = new Vector3(p.X + Random.Range(-0.08f, 0.08f), p.Y + Random.Range(0.18f, 0.32f), 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = I.sprites[Random.Range(0, I.sprites.Length)];
            sr.sortingLayerName = "Floor"; sr.sortingOrder = 102;
            sr.flipX = Random.value < 0.5f;
            var st = go.AddComponent<LitterStation>();
            st.c = cell.c; st.r = cell.r; st.reach = 0.6f;
            st.hall = cell.c >= 14 ? 2 : 1;
            _all.Add(st);
            Changed();
        }

        internal static void Removed(LitterStation l)
        {
            if (_all.Remove(l)) Changed();
        }

        static void Changed()
        {
            if (Game.I == null) return;
            Game.I.Litter = _all.Count;
            Game.I.RaiseChanged();                      // the visitors/min pill shows the drop
        }

        /// <summary>The nearest litter nobody else is already walking to.</summary>
        public static LitterStation Nearest(Vector2 from, object who)
        {
            LitterStation best = null; float bestD = float.MaxValue;
            foreach (var l in _all)
            {
                if (l == null || (l.claimedBy != null && !ReferenceEquals(l.claimedBy, who))) continue;
                float d = l.CellDistance(from);
                if (d < bestD) { best = l; bestD = d; }
            }
            return best;
        }

        void OnDestroy() { if (I == this) { I = null; _all.Clear(); } }
    }

    /// <summary>One piece of litter: a station, so you can sweep it with the action button.</summary>
    public class LitterStation : Station
    {
        [System.NonSerialized] public object claimedBy;    // the cleaner walking to it
        public override Verb CurrentVerb() => new Verb("Sweep up litter");
        public override void Use() => Sweep(byStaff: false);

        public void Sweep(bool byStaff)
        {
            if (this == null) return;
            AudioManager.Play("storage");
            if (!byStaff && Game.I != null) Game.I.Say("Litter swept: visitors like a tidy museum. A Cleaner (Staff) does this for you.");
            LitterManager.Removed(this);
            Destroy(gameObject);
        }

        protected override void OnDisable() { base.OnDisable(); LitterManager.Removed(this); }
    }
}
