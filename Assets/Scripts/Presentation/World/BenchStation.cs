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
            if (benchIndex == 0 && G.CommissionsAt(hall)) return CommissionVerb();
            if (G.ActiveCase == null && G.Save.waiting.Count == 0) return new Verb(Progression.HallComplete(hall, G.Save, G.Cases) ? "Hall complete" : "Nothing to restore", false);
            if (G.ActiveCase == null) return Verb.None;
            if (!CaseHere) return G.Save.waiting.Count > 0 ? Verb.None : new Verb("Next case: " + Elsewhere(G.ActiveCase.Hall), false);
            if (G.Save.carriedShards > 0 && G.ShardsDelivered < G.ShardsRequired) return new Verb("Deliver shards");
            if (G.Save.carriedDirty > 0 && G.ShardsDelivered < G.ShardsRequired) return new Verb("Wash the shards first", false);
            if (Progression.NeedsBench2(G.ActiveCase, G.Save)) return new Verb("Needs Bench 2", false);
            if (G.CaseOpenable) return new Verb(G.ActiveState.FilledCount > 0 ? "Continue case" : "Open case");
            return new Verb($"Bring shards {G.ShardsDelivered}/{G.ShardsRequired}", false);
        }

        // ---------------------------------------------------------------- commissions (endless play)
        // Once this hall is fully restored, Bench 1 / the Roman workbench takes collectors' commissions.
        WorkshopSave W => G.WorkshopAt(hall);

        Verb CommissionVerb()
        {
            var w = W;
            if (w.ready.Count > 0 && !G.TrayFull)
            {
                string want = w.ready.Find(id => G.CollectorWants(id) != null);
                return new Verb(want != null ? $"Take the {G.Cases[want].Name} for the collector" : $"Take finished piece ({w.ready.Count} ready)");
            }
            if (G.Save.carriedShards > 0 && Workshop.NeedsShards(w)) return new Verb("Deliver shards");
            if (G.Save.carriedDirty > 0 && Workshop.NeedsShards(w)) return new Verb("Wash the shards first", false);
            if (Workshop.CanWork(w)) return new Verb($"Restore the piece {Mathf.RoundToInt(Workshop.Progress(w) * 100)}%");
            if (Workshop.ShelfFull(w)) return new Verb("Bench full: take pieces to the storeroom", false);
            return new Verb($"Collector order: bring shards {w.shards}/{Balance.CommissionShards}", false);
        }

        void UseCommission()
        {
            var w = W;
            if (w.ready.Count > 0 && !G.TrayFull) { G.TakeCommission(hall); return; }
            if (G.Save.carriedShards > 0 && Workshop.NeedsShards(w)) { G.DeliverToWorkshop(hall, Top); return; }
            if (Workshop.CanWork(w)) G.WorkOnCommission(hall, Balance.WorkPerPress, Top, byHand: true);
        }

        public override void Use()
        {
            if (!Owned) { G.Buy("bench2"); return; }
            if (ArtifactHere && G.CanTakeArtifact) { G.PickUpArtifact(); return; }
            if (benchIndex == 0 && G.CommissionsAt(hall)) { UseCommission(); return; }
            if (!CaseHere) return;
            if (G.Save.carriedShards > 0 && G.ShardsDelivered < G.ShardsRequired) { G.DeliverShards(Top); return; }
            if (G.CaseOpenable) CaseSheet.Open(benchIndex);
        }

        public override string Bubble()
        {
            if (!Owned) return "Bench 2 · " + UIFactory.Coins(Balance.Unlock("bench2").Cost);
            if (benchIndex == 1 && (G.ActiveCase == null || !G.ActiveCase.IsTwin)) return null;
            if (ArtifactHere) return "Artifact ready";
            if (benchIndex == 0 && G.CommissionsAt(hall))
            {
                var w = W;
                if (w.ready.Exists(id => G.CollectorWants(id) != null)) return "Collector's piece!";
                if (w.ready.Count > 0) return $"{w.ready.Count} finished";
                return Workshop.CanWork(w) ? $"Restoring {Mathf.RoundToInt(Workshop.Progress(w) * 100)}%" : $"Collector order: shards {w.shards}/{Balance.CommissionShards}";
            }
            if (!CaseHere) return null;
            if (!G.CaseOpenable) return "Shards " + G.ShardsDelivered + "/" + G.ShardsRequired;
            return G.ActiveState.FilledCount + "/" + G.ActiveCase.SlotCount;
        }

        public override Color BubbleColor => !Owned ? Palette.Glass : ArtifactHere || (benchIndex == 0 && G.CommissionsAt(hall) && W.ready.Count > 0) ? Palette.Gold : Palette.Glass;
    }
}
