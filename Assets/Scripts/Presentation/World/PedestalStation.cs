// Assets/Scripts/Presentation/World/PedestalStation.cs
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    public class PedestalStation : Station
    {
        public int index;                 // order in which pedestals fill
        public bool cabinet;              // the small-artifact cabinet (T1, T2) instead of a pedestal
        [Tooltip("Which artifacts it shows: the case file's display (pedestal, cabinet, plinth, showcase)")]
        public string group = "pedestal";
        public SpriteRenderer artifact;   // child renderer that shows the displayed artifact
        public SpriteRenderer glow;       // child renderer: soft ring shown when this is the target
        public Light2D spot;              // turns on when something is displayed
        string _last;

        void Update()
        {
            string shown = Shown();
            if (artifact != null)
            {
                artifact.enabled = shown != null;
                if (shown != null && shown != _last) { artifact.sprite = ArtifactArt.Get(shown); _last = shown; }
            }
            if (spot != null) spot.enabled = shown != null;
            if (glow != null)
            {
                glow.enabled = IsTarget() || TourStation.NextStop == this;   // also the night tour's next stop
                if (glow.enabled) glow.color = new Color(1f, 0.85f, 0.4f, 0.45f + 0.35f * Mathf.Sin(Time.time * 3f));
            }
        }

        string Group => cabinet ? "cabinet" : group;

        /// <summary>The artifact on show here, or null.</summary>
        public string Shown()
        {
            var list = Progression.DisplayOrder(G.Save, G.Cases, Group);
            if (cabinet) return list.Count > 0 ? list[list.Count - 1] : null;
            return index < list.Count ? list[index] : null;
        }

        /// <summary>This is where that artifact goes next: the right kind of display, and the next free one of its kind.</summary>
        public bool Accepts(string artifactId)
        {
            if (artifactId == null || !G.Cases.TryGetValue(artifactId, out var c) || c.Display != Group) return false;
            return cabinet || index == Progression.DisplayOrder(G.Save, G.Cases, Group).Count;
        }

        public bool IsTarget() => G.CarryingArtifact && Accepts(G.Save.carriedArtifact[0]);

        public override Verb CurrentVerb() => IsTarget() ? new Verb("Display") : Verb.None;

        public override void Use()
        {
            if (!IsTarget()) return;
            G.DisplayArtifact(G.Save.carriedArtifact[0], Top);
        }

        public override string Bubble() => TourStation.NextStop == this ? $"Tour stop {TourStation.StopNumber}/{TourStation.StopTotal}"
                                         : IsTarget() ? "Next display" : null;
        public override Color BubbleColor => TourStation.NextStop == this ? Palette.Purple : Palette.Glass;
    }
}
