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
                glow.enabled = IsTarget();
                if (glow.enabled) glow.color = new Color(1f, 0.85f, 0.4f, 0.45f + 0.35f * Mathf.Sin(Time.time * 3f));
            }
        }

        string Shown()
        {
            var list = cabinet ? Progression.CabinetOrder(G.Save, G.Cases) : Progression.PedestalOrder(G.Save, G.Cases);
            if (cabinet) return list.Count > 0 ? list[list.Count - 1] : null;
            return index < list.Count ? list[index] : null;
        }

        bool IsTarget()
        {
            if (!G.CarryingArtifact) return false;
            string type = G.NextPedestalArtifactType;
            if (cabinet) return type == "cabinet";
            return type == "pedestal" && index == G.PedestalsFilled;
        }

        public override Verb CurrentVerb() => IsTarget() ? new Verb("Display") : Verb.None;

        public override void Use()
        {
            if (!IsTarget()) return;
            G.DisplayArtifact(G.Save.carriedArtifact[0], Top);
        }

        public override string Bubble() => IsTarget() ? "Next display" : null;
        public override Color BubbleColor => Palette.Glass;
    }
}
