// Assets/Scripts/Presentation/World/MopStation.cs
// The mop bucket in Hall I ('&' in the layout). Take the mop and every dirty patch you walk over is cleaned;
// you can still carry shards, artifacts and pieces while you hold it. Put it back here when you like.
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class MopStation : Station
    {
        public override Verb CurrentVerb() => G.HasMop ? new Verb("Put the mop back") : new Verb("Take the mop");

        public override void Use()
        {
            G.HasMop = !G.HasMop;
            AudioManager.Play(G.HasMop ? "pickup" : "storage");
            if (G.HasMop) G.Say(G.Litter > 0 ? "Got the mop. Walk over the dirty patches to clean them." : "Got the mop. Walk over dirty patches to clean them.");
        }

        public override string Bubble() => !G.HasMop && G.Litter > 0 ? "Mop" : null;
        public override Color BubbleColor => G.ClosedForCleaning ? Palette.Red : Palette.Teal;
    }
}
