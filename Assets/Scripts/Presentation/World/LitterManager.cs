// Assets/Scripts/Presentation/World/LitterManager.cs
// Dirty floor: some visitors (Balance.LitterbugChance) bring in mud and leave a dirty patch with footprints
// where they stood (the code still says "litter"). Every patch lowers the ticket rate a little
// (Balance.Cleanliness: -2.5% each), and at Balance.LitterClosed patches the museum closes for cleaning: no
// visitors, no tickets, until it is down to Balance.LitterReopen. Take the mop from the bucket (MopStation) and
// walk over the patches to mop them, or hire Cleaners, who mop whatever appears. Not saved: the night crew cleans.
using System.Collections.Generic;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class LitterManager : MonoBehaviour
    {
        public static LitterManager I { get; private set; }
        [Tooltip("Old paper-litter sprites, only used if the dirt art (Resources/UI/dirt_*.png) is missing")] public Sprite[] sprites;
        static Sprite[] _dirt;

        static readonly List<LitterStation> _all = new List<LitterStation>();
        public static int Count => _all.Count;

        void Awake() => I = this;

        /// <summary>A visitor drops litter on this cell (a walkable cell without litter already).</summary>
        public static void Drop((int c, int r) cell)
        {
            if (I == null || _all.Count >= Balance.MaxLitter) return;
            if (_dirt == null)
            {
                var d = new List<Sprite>();
                foreach (var n in new[] { "UI/dirt_a", "UI/dirt_b" }) { var s = Resources.Load<Sprite>(n); if (s != null) d.Add(s); }
                _dirt = d.Count > 0 ? d.ToArray() : I.sprites;
            }
            if (_dirt == null || _dirt.Length == 0) return;
            var w = Game.I.Layout.Walkable();
            if (!Game.I.Layout.InBounds(cell.c, cell.r) || !w[cell.c, cell.r]) return;
            foreach (var l in _all) if (l.c == cell.c && l.r == cell.r) return;
            var go = new GameObject($"Litter_{cell.c}_{cell.r}");
            go.transform.SetParent(I.transform, false);
            var p = IsoMath.CellBottom(cell.c, cell.r);
            go.transform.position = new Vector3(p.X + Random.Range(-0.05f, 0.05f), p.Y + Random.Range(0.22f, 0.28f), 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _dirt[Random.Range(0, _dirt.Length)];
            sr.sortingLayerName = "Floor"; sr.sortingOrder = 102;
            sr.flipX = Random.value < 0.5f;
            if (_dirt != I.sprites) go.transform.localScale = Vector3.one * 0.5f;   // a 200x100 UI sprite: about one floor tile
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
            Game.I.SetLitter(_all.Count);               // the visitors/min pill shows the drop; too much closes the museum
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

        /// <summary>Dirt nobody else is walking to, nearest first.</summary>
        public static List<LitterStation> ByDistance(Vector2 from, object who)
        {
            var list = new List<LitterStation>();
            foreach (var l in _all)
                if (l != null && (l.claimedBy == null || ReferenceEquals(l.claimedBy, who))) list.Add(l);
            list.Sort((a, b) => a.CellDistance(from).CompareTo(b.CellDistance(from)));
            return list;
        }

        void OnDestroy() { if (I == this) { I = null; _all.Clear(); } }
    }

    /// <summary>One dirty patch: walk over it with the mop to clean it (or use the action button).</summary>
    public class LitterStation : Station
    {
        [System.NonSerialized] public object claimedBy;    // the cleaner walking to it
        /// <summary>Dirty patches the player has mopped this session (Coach lessons).</summary>
        public static int MoppedByPlayer;
        public override Verb CurrentVerb() => Game.I != null && Game.I.HasMop ? new Verb("Mop the floor")
                                                                            : new Verb("Dirty floor: take the mop from the bucket", false);
        public override void Use() { if (Game.I != null && Game.I.HasMop) Sweep(byStaff: false); }

        public void Sweep(bool byStaff)
        {
            if (this == null) return;
            AudioManager.Play("storage");
            if (!byStaff) MoppedByPlayer++;
            if (!byStaff && Game.I != null)
            {
                if (!Tips.Done(Game.I.Save, Tips.Litter))
                    Game.I.Say("Clean! Keep the mop and walk over dirty patches as you go. A Cleaner (Staff) mops for you.");
                Tips.MarkDone(Game.I.Save, Tips.Litter);       // the first-time tip has done its job
            }
            LitterManager.Removed(this);
            Destroy(gameObject);
        }

        protected override void OnDisable() { base.OnDisable(); LitterManager.Removed(this); }
    }
}
