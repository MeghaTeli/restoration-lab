// Assets/Scripts/Core/Clues.cs
// Vocabulary shared by the rules, the UI and the Python validator (Tools/validator/rl_validate.py).
using System.Collections.Generic;

namespace RL.Core
{
    /// <summary>The three things a player can do with a shard on the case sheet.</summary>
    public enum ActionKind { Place, Flag, Store }

    /// <summary>The clue that decided a shard. Shown in feedback and recorded in the Journal.</summary>
    public enum Clue { None, Shape, Material, Style, Tool }

    public static class Clues
    {
        /// <summary>Tool marks that no ancient workshop could make. A shard with one of these is always a forgery.</summary>
        public static readonly HashSet<string> ModernTools = new HashSet<string> { "rotary drill", "diamond saw" };

        public static bool IsModern(string tool) => ModernTools.Contains(tool);

        /// <summary>"NK-B" -> "New Kingdom, style B" for the case file and detail table.</summary>
        public static string StyleName(string code)
        {
            switch (code)
            {
                case "NK-B": return "New Kingdom, style B";
                case "MK-A": return "Middle Kingdom, style A";
                case "LP-C": return "Late Period, style C";
                case "AUG-A": return "Augustan, style A";
                case "FLA-B": return "Flavian, style B";
                case "SEV-C": return "Severan, style C";
                default: return code;
            }
        }

        /// <summary>"NK-B" -> "B" (the letter on the cartouche icon).</summary>
        public static string StyleLetter(string code) => string.IsNullOrEmpty(code) ? "" : code.Substring(code.Length - 1);
    }

    /// <summary>The correct action for one shard, as decided by CaseRules.Decide.</summary>
    public readonly struct Decision
    {
        public readonly ActionKind Kind;
        public readonly int Bench;      // -1 unless Kind == Place
        public readonly string Slot;    // null unless Kind == Place
        public readonly Clue Clue;      // the clue that makes it a flag or a store; None for Place

        public Decision(ActionKind kind, int bench, string slot, Clue clue)
        {
            Kind = kind; Bench = bench; Slot = slot; Clue = clue;
        }

        public override string ToString() => Kind == ActionKind.Place ? $"place {Bench}.{Slot}" : Kind.ToString().ToLowerInvariant();
    }

    /// <summary>What happened when the player tried an action. A refused action never changes the case.</summary>
    public sealed class ActionResult
    {
        public readonly bool Accepted;
        public readonly bool Mistake;        // true = rating penalty and mistake counter +1
        public readonly Clue Clue;           // the clue the feedback should talk about
        public readonly string FeedbackKey;  // see Feedback.cs
        public readonly CaseState State;     // new state (same object when refused)

        public ActionResult(bool accepted, bool mistake, Clue clue, string feedbackKey, CaseState state)
        {
            Accepted = accepted; Mistake = mistake; Clue = clue; FeedbackKey = feedbackKey; State = state;
        }
    }
}
