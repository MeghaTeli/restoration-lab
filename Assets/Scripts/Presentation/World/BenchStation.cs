// Assets/Scripts/Presentation/World/BenchStation.cs
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    public class BenchStation : Station
    {
        public int benchIndex;          // 0 = Bench 1, 1 = Bench 2 (bought in Upgrades or here)
        public SpriteRenderer[] sprites;

        bool Owned => benchIndex == 0 || G.Has("bench2");

        void Update()
        {
            float a = Owned ? 1f : 0.35f;
            foreach (var s in sprites) if (s != null) s.color = new Color(s.color.r, s.color.g, s.color.b, a);
        }

        // Each hall restores its own cases: Hall I's benches the Egyptian ones, Hall II's workbench the Roman ones.
        bool CaseHere => G.ActiveCase != null && G.ActiveCase.Hall == hall;
        bool ArtifactHere => G.Save.waiting.Count > 0 && G.HallOf(G.Save.waiting[0]) == hall;
        string Elsewhere(int h) => h >= 2 ? "Hall II workbench" : "Hall I bench";

        public override Verb CurrentVerb()
        {
            if (!Owned)
            {
                var u = Balance.Unlock("bench2");
                return new Verb($"Unlock Bench 2 · {u.Cost}", G.Save.coins >= u.Cost);
            }
            if (ArtifactHere && G.CanTakeArtifact) return new Verb("Take artifact");
            if (G.ActiveCase == null && G.Save.waiting.Count == 0) return new Verb(Progression.HallComplete(hall, G.Save, G.Cases) ? "Hall complete" : "Nothing to restore", false);
            if (G.ActiveCase == null) return Verb.None;
            if (!CaseHere) return G.Save.waiting.Count > 0 ? Verb.None : new Verb("Next case: " + Elsewhere(G.ActiveCase.Hall), false);
            if (G.Save.carriedShards > 0 && G.ShardsDelivered < G.ShardsRequired) return new Verb("Deliver shards");
            if (G.Save.carriedDirty > 0 && G.ShardsDelivered < G.ShardsRequired) return new Verb("Wash the shards first", false);
            if (Progression.NeedsBench2(G.ActiveCase, G.Save)) return new Verb("Needs Bench 2", false);
            if (G.CaseOpenable) return new Verb(G.ActiveState.FilledCount > 0 ? "Continue case" : "Open case");
            return new Verb($"Bring shards {G.ShardsDelivered}/{G.ShardsRequired}", false);
        }

        public override void Use()
        {
            if (!Owned) { G.Buy("bench2"); return; }
            if (ArtifactHere && G.CanTakeArtifact) { G.PickUpArtifact(); return; }
            if (!CaseHere) return;
            if (G.Save.carriedShards > 0 && G.ShardsDelivered < G.ShardsRequired) { G.DeliverShards(Top); return; }
            if (G.CaseOpenable) CaseSheet.Open(benchIndex);
        }

        public override string Bubble()
        {
            if (!Owned) return "Bench 2 · " + UIFactory.Coins(Balance.Unlock("bench2").Cost);
            if (benchIndex == 1 && (G.ActiveCase == null || !G.ActiveCase.IsTwin)) return null;
            if (ArtifactHere) return "Artifact ready";
            if (!CaseHere) return null;
            if (!G.CaseOpenable) return "Shards " + G.ShardsDelivered + "/" + G.ShardsRequired;
            return G.ActiveState.FilledCount + "/" + G.ActiveCase.SlotCount;
        }

        public override Color BubbleColor => !Owned ? Palette.Glass : ArtifactHere ? Palette.Gold : Palette.Glass;
    }
}
