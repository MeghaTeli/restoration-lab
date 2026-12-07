// Assets/Scripts/Presentation/World/CrateStation.cs
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    public class CrateStation : Station
    {
        /// <summary>Shards come from the crates of the hall the current case belongs to.</summary>
        bool ForThisHall => G.ActiveCase == null || G.ActiveCase.Hall == hall;

        public override Verb CurrentVerb()
        {
            if (!ForThisHall) return new Verb(G.ActiveCase.Hall >= 2 ? "Roman shards: dig in the yard" : "Egyptian shards: Hall I", false);
            if (G.CarryingArtifact) return new Verb("Hands full", false);
            if (G.Carried >= G.Capacity) return new Verb("Satchel full", false);
            return new Verb("Pick up shards");
        }
        public override void Use() { if (ForThisHall) G.TakeShards(Top); }
    }
}
