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
        // The booth also buys finished commission pieces (endless play): selling comes first when you carry one.
        public override Verb CurrentVerb()
        {
            if (G.CarryingPiece && G.Cases.TryGetValue(G.Save.carriedCommission, out var c))
                return new Verb($"Sell commission +{UIFactory.Coins(Workshop.Price(c.Hall, G.Save.rating))}");
            return G.Save.ticketsWaiting > 0 ? new Verb($"Collect {G.Save.ticketsWaiting * Balance.TicketPrice}") : Verb.None;
        }
        public override void Use()
        {
            if (G.CarryingPiece) { G.SellCommission(Top); return; }
            G.CollectTickets(Top);
        }
        public override string Bubble() => G.Save.ticketsWaiting > 0 ? "+" + UIFactory.Coins(G.Save.ticketsWaiting * Balance.TicketPrice) : null;
        public override Color BubbleColor => Palette.Gold;
    }
}
