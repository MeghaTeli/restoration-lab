// Assets/Scripts/Presentation/World/BasinStation.cs
// The wash basin beside the Roman workbench (stage 3): one press washes every muddy shard in the satchel.
// The workbench only takes clean shards.
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class BasinStation : Station
    {
        public override Verb CurrentVerb()
        {
            if (G.Save.carriedDirty > 0) return new Verb($"Wash {G.Save.carriedDirty} shard{(G.Save.carriedDirty == 1 ? "" : "s")}");
            if (G.Save.carriedShards > 0) return new Verb("Shards are clean", false);
            return Verb.None;
        }

        public override void Use() => G.WashShards(Top);

        public override string Bubble() => G.Save.carriedDirty > 0 ? "Wash here" : null;
        public override Color BubbleColor => Palette.Hex("3E8FA3");
    }
}
