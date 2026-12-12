// Assets/Scripts/Presentation/World/CounterStation.cs
// A collectors' counter spot by the ticket booth (the gold mats, 'c' in the hall layout). A collector waits here
// with a thought cloud of the piece they want; stand next to them and press the action button to hand it over.
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class CounterStation : Station
    {
        [System.NonSerialized] public Collector Current;

        Collector Ready => Current != null && Current.AtCounter ? Current : null;

        public override Verb CurrentVerb()
        {
            var who = Ready;
            if (who == null) return Verb.None;
            string name = G.Cases.TryGetValue(who.Wish, out var c) ? c.Name : who.Wish;
            if (G.CarryingPiece && G.Save.carriedCommission == who.Wish)
                return new Verb($"Give the {name} +{UIFactory.Coins(Workshop.Price(c.Hall, G.Save.rating))}");
            if (G.CarryingPiece) return new Verb($"They want the {name}", false);
            if (G.Save.storeroom.Contains(who.Wish)) return new Verb($"Wants the {name}: it's in the storeroom", false);
            if (G.Save.workshops.Exists(w => w.ready.Contains(who.Wish))) return new Verb($"Wants the {name}: it's on the bench", false);
            return new Verb($"Wants the {name}: being made", false);
        }

        public override void Use()
        {
            var who = Ready;
            if (who != null && G.CarryingPiece) G.GiveToCollector(who, Top);
        }
    }
}
