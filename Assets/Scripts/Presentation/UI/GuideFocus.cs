// Assets/Scripts/Presentation/UI/GuideFocus.cs
// Playtest: "when the guide is playing, focus should only be on the things the guide shows; everything else
// should be disabled". While Dr. Nadia guides you (a lesson card, or a hall's first-case guide):
//  - only the station she points at can be used (Space / the action button); for the shard step any crate or dig
//    pit of that hall counts, and with the museum closed for cleaning the mop and the dirt always work;
//  - while her card only explains (Next) or points at a button, no station can be used at all;
//  - the Journal, Upgrades, Staff and Settings buttons are greyed out unless she asks you to click that one;
//  - other stations' bubbles and people's name badges stay hidden, so the hall shows only what she talks about.
// Free play (no lesson, first case done) is not affected, nor are hints and the night tour.
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public static class GuideFocus
    {
        /// <summary>Dr. Nadia is guiding right now: only what she shows works.</summary>
        public static bool On => Coach.Active || (Hud.OnboardingStep != GuideStep.None && !Autopilot.FreePlay);

        /// <summary>The one station she points at (null: none, e.g. while her card only explains).</summary>
        public static Station Target
        {
            get
            {
                if (Coach.Active) return Coach.StepNeedsNext ? null : Coach.WorldTarget;
                return GuideMarkers.Target;
            }
        }

        /// <summary>The station may be used now.</summary>
        public static bool Allows(Station s)
        {
            if (!On || s == null) return true;
            var g = Game.I;
            // a dirty, closed museum always comes first
            if (g != null && g.ClosedForCleaning && (s is MopStation || s is LitterStation)) return true;
            var t = Target;
            if (t == null) return false;
            if (s == t) return true;
            // "take shards": whichever crate (or dig pit) of that hall you walk up to
            if ((t is CrateStation && s is CrateStation || t is DigStation && s is DigStation) && s.hall == t.hall) return true;
            return false;
        }

        /// <summary>A HUD button (Journal, Upgrades, Staff, Settings) may be clicked now.</summary>
        public static bool AllowsButton(RectTransform button)
        {
            if (!On) return true;
            if (Coach.StepNeedsNext) return false;   // she is only pointing it out: Next first
            var ui = Coach.StepUi;
            return ui != null && (ui == button || ui.IsChildOf(button) || button.IsChildOf(ui));
        }
    }
}
