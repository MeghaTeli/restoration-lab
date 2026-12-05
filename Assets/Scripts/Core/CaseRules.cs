// Assets/Scripts/Core/CaseRules.cs
// Every rule of a restoration case, as pure functions. Decide() is a line-by-line port of
// decide() in Tools/validator/rl_validate.py; ParityTests.cs proves both agree on every case.
using System.Collections.Generic;
using System.Linq;

namespace RL.Core
{
    public static class CaseRules
    {
        /// <summary>The single correct action for a shard. Order matters and matches Python:
        /// 1) modern tool marks = forgery, 2) exactly one matching slot = place, 3) otherwise store.</summary>
        public static Decision Decide(CaseDef c, ShardDef sh)
        {
            if (Clues.IsModern(sh.Tool)) return new Decision(ActionKind.Flag, -1, null, Clue.Tool);

            var fits = new List<(int bench, string slot)>();
            for (int b = 0; b < c.Benches.Count; b++)
            {
                var bench = c.Benches[b];
                if (sh.Material != bench.Material || sh.Style != bench.Style || !bench.Tools.Contains(sh.Tool)) continue;
                foreach (var s in bench.Slots)
                    if (s.Shape == sh.Shape && s.Mark == sh.Mark) fits.Add((b, s.Id));
            }
            if (fits.Count == 1) return new Decision(ActionKind.Place, fits[0].bench, fits[0].slot, Clue.None);
            if (fits.Count > 1) throw new CaseFormatException($"{c.Id}: shard {sh.Id} fits {fits.Count} slots");

            foreach (var bench in c.Benches)
                foreach (var s in bench.Slots)
                    if (s.Shape == sh.Shape && s.Mark == sh.Mark)
                        return new Decision(ActionKind.Store, -1, null, sh.Material != bench.Material ? Clue.Material : Clue.Style);
            return new Decision(ActionKind.Store, -1, null, Clue.Shape);
        }

        public static Decision Decide(CaseDef c, string shardId) => Decide(c, c.Shard(shardId));

        /// <summary>Try an action. Refused actions return the same state (plus a mistake when it counts).</summary>
        public static ActionResult TryAction(CaseDef c, CaseState s, string shardId, ActionKind kind, int bench = -1, string slot = null)
        {
            var sh = c.Shard(shardId);
            if (s.IsPlaced(shardId) || s.IsFlagged(shardId))
                return new ActionResult(false, false, Clue.None, "already_resolved", s);

            var d = Decide(c, sh);
            switch (kind)
            {
                case ActionKind.Place:
                    if (bench < 0 || bench >= c.Benches.Count || c.Benches[bench].Slot(slot) == null)
                        return new ActionResult(false, false, Clue.None, "no_slot", s);
                    if (s.IsFilled(bench, slot))
                        return new ActionResult(false, false, Clue.None, "slot_full", s);
                    if (d.Kind == ActionKind.Place && d.Bench == bench && d.Slot == slot)
                    {
                        var placed = s.IsStored(shardId) ? s.WithStored(shardId, false) : s;
                        return new ActionResult(true, false, Clue.None, "placed", placed.WithFilled(bench, slot, shardId));
                    }
                    return Mistake(s, WrongPlaceClue(c, sh, d, bench, slot));

                case ActionKind.Flag:
                    if (d.Kind == ActionKind.Flag)
                        return new ActionResult(true, false, Clue.Tool, "flagged", s.WithStored(shardId, false).WithFlagged(shardId));
                    return Mistake(s, Clue.Tool, "flag_genuine");

                case ActionKind.Store:
                    if (s.IsStored(shardId)) return new ActionResult(false, false, Clue.None, "already_stored", s);
                    if (d.Kind == ActionKind.Flag)
                        return new ActionResult(false, false, Clue.Tool, "store_fake", s);
                    // Storing a shard this case needs is allowed and reversible (no softlock): no mistake.
                    return new ActionResult(true, false, d.Clue, d.Kind == ActionKind.Store ? "stored" : "stored_needed",
                                            s.WithStored(shardId, true));
            }
            return new ActionResult(false, false, Clue.None, "unknown", s);
        }

        /// <summary>Take a stored shard back into the tray. Always allowed.</summary>
        public static CaseState Retrieve(CaseState s, string shardId) => s.IsStored(shardId) ? s.WithStored(shardId, false) : s;

        static (Clue clue, string key) WrongPlaceClue(CaseDef c, ShardDef sh, Decision d, int bench, string slot)
        {
            if (d.Kind == ActionKind.Flag) return (Clue.Tool, "place_fake");
            var target = c.Benches[bench];
            var sd = target.Slot(slot);
            if (sd.Shape != sh.Shape || sd.Mark != sh.Mark) return (Clue.Shape, "wrong_shape");
            if (sh.Material != target.Material) return (Clue.Material, "wrong_material");
            if (sh.Style != target.Style) return (Clue.Style, c.IsTwin ? "wrong_jar" : "wrong_style");
            return (Clue.Tool, "wrong_tool");
        }

        static ActionResult Mistake(CaseState s, (Clue clue, string key) why) => Mistake(s, why.clue, why.key);
        static ActionResult Mistake(CaseState s, Clue clue, string key) => new ActionResult(false, true, clue, key, s.WithMistake());

        public static bool IsComplete(CaseDef c, CaseState s)
        {
            for (int b = 0; b < c.Benches.Count; b++)
                foreach (var slot in c.Benches[b].Slots)
                    if (!s.IsFilled(b, slot.Id)) return false;
            return true;
        }

        public static bool IsBenchComplete(CaseDef c, CaseState s, int bench) =>
            c.Benches[bench].Slots.All(slot => s.IsFilled(bench, slot.Id));

        /// <summary>3 stars minus mistakes, at least 1; at most 2 after the level-3 hint (GDD section 6).</summary>
        public static int Quality(CaseState s)
        {
            int q = System.Math.Max(1, 3 - s.Mistakes);
            return s.HintLevel >= 3 ? System.Math.Min(q, 2) : q;
        }

        public static CaseState RevealHint(CaseState s) => s.HintLevel >= 3 ? s : s.WithHint(s.HintLevel + 1);

        /// <summary>Same format as rl_validate.py solution_string(): "a>0.1 b>flag c>store".</summary>
        public static string Solution(CaseDef c) =>
            string.Join(" ", c.Shards.Select(sh =>
            {
                var d = Decide(c, sh);
                return d.Kind == ActionKind.Place ? $"{sh.Id}>{d.Bench}.{d.Slot}" : $"{sh.Id}>{d.Kind.ToString().ToLowerInvariant()}";
            }));
    }
}
