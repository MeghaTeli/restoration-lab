// Assets/Scripts/Presentation/World/CrateStation.cs
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    public class CrateStation : Station
    {
        public override Verb CurrentVerb()
        {
            if (G.CarryingArtifact) return new Verb("Hands full", false);
            if (G.Save.carriedShards >= G.Capacity) return new Verb("Satchel full", false);
            return new Verb("Pick up shards");
        }
        public override void Use() => G.TakeShards(Top);
    }
}
