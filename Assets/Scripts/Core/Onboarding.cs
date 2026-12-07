// Assets/Scripts/Core/Onboarding.cs
// Guide Day 23: the first three minutes. Until the first artifact is on display, the HUD shows one step at a
// time (a banner plus an arrow over the station to use). The step is worked out from the save every frame,
// never stored, so it can never get out of step with what the player actually did.
// Each later hall gets the same steps once, for its first case, in that hall. Hall II has one more: its shards are
// dug up in the yard and washed at the basin before the workbench takes them (Excavation).
namespace RL.Core
{
    public enum GuideStep { None, TakeShards, DeliverShards, OpenCase, PickUpArtifact, DisplayArtifact, WashShards }

    public static class Onboarding
    {
        /// <summary>The most steps any hall has (for the dots on the guide card).</summary>
        public const int MaxSteps = 6;
        public static int StepCount(int hall) => Excavation.Dug(hall) ? 6 : 5;

        /// <param name="required">shards the active case needs</param>
        /// <param name="capacity">satchel size</param>
        /// <param name="hall">the hall the current work belongs to</param>
        public static GuideStep Next(SaveData s, int required, int capacity, int hall = 1)
        {
            if (Toured(s, hall)) return GuideStep.None;
            if (s.carriedArtifact.Count > 0) return GuideStep.DisplayArtifact;
            if (s.waiting.Count > 0) return GuideStep.PickUpArtifact;
            if (s.active == null) return GuideStep.None;
            int delivered = s.active.shardsDelivered;
            if (delivered >= required) return GuideStep.OpenCase;
            int carried = Excavation.Carried(s);
            bool enough = carried >= required - delivered || carried >= capacity;
            if (!enough) return GuideStep.TakeShards;
            return s.carriedDirty > 0 ? GuideStep.WashShards : GuideStep.DeliverShards;
        }

        public static bool Toured(SaveData s, int hall) => hall <= 1 ? s.tutorialDone : s.toured.Contains(hall);

        /// <summary>The first display in a hall ends its guide.</summary>
        public static void MarkToured(SaveData s, int hall)
        {
            if (hall <= 1) s.tutorialDone = true;
            else if (!s.toured.Contains(hall)) s.toured.Add(hall);
        }

        /// <summary>1-based step number for the banner ("Step 2 of 5"); in a hall that digs, washing is step 2.</summary>
        public static int Number(GuideStep g, int hall = 1)
        {
            if (!Excavation.Dug(hall)) return g == GuideStep.WashShards ? 2 : (int)g;
            return g == GuideStep.WashShards ? 2 : g == GuideStep.TakeShards || g == GuideStep.None ? (int)g : (int)g + 1;
        }

        /// <summary>What Dr. Nadia, the curator, says for each step. Spoken, not a manual.</summary>
        public static string Text(GuideStep g, bool cabinet, bool keyboard, int hall = 1)
        {
            string act = keyboard ? "press Space" : "tap the big button";
            string move = keyboard ? "Walk with WASD or the arrow keys" : "Drag on the left to walk";
            if (hall >= 2) return RomanText(g, act);
            switch (g)
            {
                case GuideStep.TakeShards:
                    return $"Welcome, Conservator! A broken offering bowl has just come in from the dig. {move}, follow the golden lights to the crates and {act}.";
                case GuideStep.DeliverShards:
                    return $"Careful with those! Follow the lights to Bench 1 and {act} to lay the shards out.";
                case GuideStep.OpenCase:
                    return $"Every piece is here. {char.ToUpper(act[0]) + act.Substring(1)} at Bench 1 to open the case and rebuild it.";
                case GuideStep.PickUpArtifact:
                    return "Beautiful work, it is whole again! Pick it up from Bench 1.";
                case GuideStep.DisplayArtifact:
                    return cabinet ? "Now give it a home: the glowing cabinet. Our first visitors are waiting!"
                                   : "Now give it a home: the glowing pedestal. Our first visitors are waiting!";
                default: return "";
            }
        }

        static string RomanText(GuideStep g, string act)
        {
            switch (g)
            {
                case GuideStep.TakeShards:
                    return $"Welcome to the Roman wing! Rome worked in marble, bronze, clay and glass, and these pieces come straight out of the ground. The dig is in the yard in front of this hall: {act} at a pit to dig.";
                case GuideStep.WashShards:
                    return $"Caked in earth! Wash them at the basin beside the Roman workbench, at the back of the hall, and {act}.";
                case GuideStep.DeliverShards:
                    return $"Clean at last. Now the Roman workbench, right beside the basin. {char.ToUpper(act[0]) + act.Substring(1)} to lay the pieces out.";
                case GuideStep.OpenCase:
                    return $"All here. {char.ToUpper(act[0]) + act.Substring(1)} at the workbench. Watch the styles: Augustan, Flavian and Severan pieces look alike.";
                case GuideStep.PickUpArtifact:
                    return "Magnificent. Pick it up from the workbench.";
                case GuideStep.DisplayArtifact:
                    return "Put it on the glowing display. The first Roman piece on show!";
                default: return "";
            }
        }

        /// <summary>Said once, right after the first display.</summary>
        public const string Finale = "Splendid! Visitors pay to see it, so collect their tickets at the booth. Every artifact you restore brings this hall back to life.";

        /// <summary>Said once, right after the first display in a later hall.</summary>
        public static string FinaleFor(int hall) => hall >= 2
            ? "Rome is on show! Visitors will walk all the way through to see it. Keep the dig busy, and come back after dark for a night tour."
            : Finale;
    }
}
