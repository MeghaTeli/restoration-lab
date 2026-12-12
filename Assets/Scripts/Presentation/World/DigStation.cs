// Assets/Scripts/Presentation/World/DigStation.cs
// A pit in the excavation yard in front of Hall II (stage 3). Each press is one trowel stroke; every
// Balance.DigStrokesPerFind strokes turn up muddy Roman shards, which go to the wash basin before the workbench.
// Only the current Roman case's shards are dug here; Egyptian ones still come from Hall I's crates.
using System.Collections;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class DigStation : Station
    {
        int _strokes;          // progress towards the next find at this pit (not saved: a find is only a few presses)
        bool _shaking;

        bool StoryHere => G.ActiveCase != null && G.ActiveCase.Hall == hall;
        bool ForThisHall => StoryHere || G.CommissionsAt(hall);    // a finished hall digs for its commissions

        public override Verb CurrentVerb()
        {
            if (!ForThisHall) return G.ActiveCase == null ? new Verb("Nothing to dig for", false) : new Verb("Egyptian shards: Hall I crates", false);
            if (StoryHere && G.ShardsDelivered + G.Carried >= G.ShardsRequired) return new Verb("Enough shards dug", false);
            if (!StoryHere && G.Carried >= Balance.CommissionShards - G.WorkshopAt(hall).shards) return new Verb("Enough shards dug", false);
            if (G.TrayFull) return new Verb("Hands full", false);
            if (G.Carried >= G.Capacity) return new Verb("Satchel full", false);
            return new Verb(_strokes > 0 ? $"Dig {_strokes + 1}/{Balance.DigStrokesPerFind}" : "Dig");
        }

        public override void Use()
        {
            if (!ForThisHall) return;
            G.DigShards(ref _strokes, Top);
            if (!_shaking) StartCoroutine(Shake());
        }

        public override string Bubble() => _strokes > 0 && ForThisHall ? $"Digging {_strokes}/{Balance.DigStrokesPerFind}" : null;
        public override Color BubbleColor => Palette.Hex("8A6A48");

        /// <summary>The pit's sprite gives a little jolt with each stroke, so the press is felt.</summary>
        IEnumerator Shake()
        {
            _shaking = true;
            var srs = GetComponentsInChildren<SpriteRenderer>();
            var start = new Vector3[srs.Length];
            for (int i = 0; i < srs.Length; i++) start[i] = srs[i].transform.localPosition;
            for (float t = 0; t < 0.18f; t += Time.unscaledDeltaTime)
            {
                float y = Mathf.Sin(t / 0.18f * Mathf.PI) * 0.04f;
                for (int i = 0; i < srs.Length; i++) if (srs[i].name == "Sprite") srs[i].transform.localPosition = start[i] + new Vector3(0, -y, 0);
                yield return null;
            }
            for (int i = 0; i < srs.Length; i++) srs[i].transform.localPosition = start[i];
            _shaking = false;
        }
    }
}
