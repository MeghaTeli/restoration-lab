// Assets/Scripts/Presentation/World/BoothStation.cs
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    public class BoothStation : Station
    {
        public SpriteRenderer cashPile;
        void Update() { if (cashPile != null) cashPile.enabled = G.Save.ticketsWaiting > 0; }
        // Commission pieces are no longer sold here: collectors come for them (CounterStation, next to the booth).
        public override Verb CurrentVerb() =>
            G.Save.ticketsWaiting > 0 ? new Verb($"Collect {G.Save.ticketsWaiting * Balance.TicketPrice}") : Verb.None;
        public override void Use() => G.CollectTickets(Top);
        public override string Bubble()
        {
            if (G.ClosedForCleaning) return "Closed: mop the floor!";
            return G.Save.ticketsWaiting > 0 ? "+" + UIFactory.Coins(G.Save.ticketsWaiting * Balance.TicketPrice) : null;
        }
        public override Color BubbleColor => G.ClosedForCleaning ? Palette.Red : Palette.Gold;
    }
}
