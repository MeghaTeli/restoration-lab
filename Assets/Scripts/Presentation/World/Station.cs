// Assets/Scripts/Presentation/World/Station.cs
// Base class for everything the player can use: crates, benches, pedestals, the booth, the desk.
// The player's InteractionSensor picks the nearest station in reach and shows its Verb on the action button.
using System.Collections.Generic;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public readonly struct Verb
    {
        public readonly string Text; public readonly bool Enabled;
        public Verb(string text, bool enabled = true) { Text = text; Enabled = enabled; }
        public static readonly Verb None = new Verb(null, false);
        public bool IsNone => Text == null;
    }

    public abstract class Station : MonoBehaviour
    {
        public static readonly List<Station> All = new List<Station>();

        [Header("Footprint (cells), set by HallBuilder")]
        public int c, r, w = 1, h = 1;
        [Tooltip("How close (in cells) the player must be to use it")] public float reach = 0.9f;
        [Tooltip("1 = Hall I (Egypt), 2 = Hall II (Rome), set by SceneBuilder")] public int hall = 1;

        /// <summary>The station of this type in a hall (the first one, if there are several).</summary>
        public static T In<T>(int hall, System.Func<T, bool> where = null) where T : Station
        {
            foreach (var s in All) if (s is T t && t.hall == hall && (where == null || where(t))) return t;
            return null;
        }

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        /// <summary>Text for the action button, or Verb.None if nothing can be done here right now.</summary>
        public abstract Verb CurrentVerb();
        public abstract void Use();
        /// <summary>Short text for the bubble above the station, or null.</summary>
        public virtual string Bubble() => null;
        public virtual Color BubbleColor => Palette.Teal;

        /// <summary>World point above the footprint, for bubbles and coin pops.</summary>
        public Vector3 Top
        {
            get
            {
                var p = IsoMath.CellCenter(c + (w - 1) * 0.5f, r + (h - 1) * 0.5f);
                return new Vector3(p.X, p.Y + 0.75f, 0f);
            }
        }

        /// <summary>Distance in cells from a world point to the footprint rectangle (0 when inside).</summary>
        public virtual float CellDistance(Vector2 world)
        {
            var f = IsoMath.WorldToCellF(world.x, world.y);
            float dx = Mathf.Max(c - 0.5f - f.X, 0f, f.X - (c + w - 0.5f));
            float dy = Mathf.Max(r - 0.5f - f.Y, 0f, f.Y - (r + h - 0.5f));
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Where staff stand to use this station.</summary>
        public virtual (int c, int r) StandCell((int c, int r) from)
        {
            var w8 = Game.I.Layout.Walkable();
            var best = GridPath.StandCell(w8, (c + w - 1, r + h - 1), from);
            return best ?? (c, r + h);
        }

        protected static Game G => Game.I;

        /// <summary>In Hall II while it is still closed: no bubble, no action, nobody works here.</summary>
        public bool Locked => hall >= 2 && !HallGate.Opened;
    }
}
