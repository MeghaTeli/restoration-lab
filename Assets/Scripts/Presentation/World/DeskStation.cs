// Assets/Scripts/Presentation/World/DeskStation.cs
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    public class DeskStation : Station
    {
        public override Verb CurrentVerb()
        {
            if (!G.Has("magnifier")) { var u = Balance.Unlock("magnifier"); return new Verb($"Magnifier · {u.Cost}", G.Save.coins >= u.Cost); }
            return new Verb("Upgrades");
        }
        public override void Use()
        {
            if (!G.Has("magnifier")) G.Buy("magnifier");
            else Panels.ShowUpgrades();
        }
        public override string Bubble() => G.Has("magnifier") ? null : "!";
        public override Color BubbleColor => Palette.Red;
    }
}
