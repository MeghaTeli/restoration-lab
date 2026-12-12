// Assets/Scripts/Presentation/World/DeskStation.cs
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    public class DeskStation : Station
    {
        // The Upgrades desk always opens Upgrades (playtest audit: before the Magnifier was bought it only sold the
        // Magnifier, so "walk to the Upgrades desk and open it" could not work). The Magnifier is a card in there.
        public override Verb CurrentVerb() => new Verb("Upgrades");
        public override void Use() { if (!Autopilot.On || Autopilot.FollowsGuide) Panels.ShowUpgrades(); }   // the autopilot buys without the panel
        public override string Bubble() => Ready() ? "Upgrade ready!" : null;
        public override Color BubbleColor => Palette.Gold;

        static bool Ready() => Panels.LabTab.Any(id => { var u = Balance.Unlock(id); return u != null && !G.Save.Has(u.Id) && G.CanBuy(u); });
    }
}
