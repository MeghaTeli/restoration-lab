// Assets/Scripts/Core/CaseState.cs
// Immutable snapshot of one case in progress. Every rule returns a NEW CaseState,
// so a refused action is simply "return the old object", and saving is trivial.
using System.Collections.Generic;
using System.Linq;

namespace RL.Core
{
    public sealed class CaseState
    {
        // key = "<bench>.<slot>"  value = shard id
        readonly Dictionary<string, string> _filled;
        readonly HashSet<string> _flagged;
        readonly HashSet<string> _stored;

        public readonly int Mistakes;
        public readonly int HintLevel; // 0..3

        CaseState(Dictionary<string, string> filled, HashSet<string> flagged, HashSet<string> stored, int mistakes, int hint)
        {
            _filled = filled; _flagged = flagged; _stored = stored; Mistakes = mistakes; HintLevel = hint;
        }

        public static CaseState Start() =>
            new CaseState(new Dictionary<string, string>(), new HashSet<string>(), new HashSet<string>(), 0, 0);

        /// <summary>Rebuild from a save file. Keys are "bench.slot".</summary>
        public static CaseState FromSave(IDictionary<string, string> filled, IEnumerable<string> flagged,
                                         IEnumerable<string> stored, int mistakes, int hint) =>
            new CaseState(new Dictionary<string, string>(filled), new HashSet<string>(flagged), new HashSet<string>(stored), mistakes, hint);

        public static string Key(int bench, string slot) => bench + "." + slot;

        public bool IsFilled(int bench, string slot) => _filled.ContainsKey(Key(bench, slot));
        public string ShardIn(int bench, string slot) => _filled.TryGetValue(Key(bench, slot), out var s) ? s : null;
        public bool IsPlaced(string shard) => _filled.ContainsValue(shard);
        public bool IsFlagged(string shard) => _flagged.Contains(shard);
        public bool IsStored(string shard) => _stored.Contains(shard);
        /// <summary>Resolved shards leave the tray (stored shards can be taken back).</summary>
        public bool IsResolved(string shard) => IsPlaced(shard) || IsFlagged(shard) || IsStored(shard);
        public int FilledCount => _filled.Count;

        public IReadOnlyDictionary<string, string> Filled => _filled;
        public IEnumerable<string> Flagged => _flagged;
        public IEnumerable<string> Stored => _stored;

        // ----- copy-with helpers (internal: only CaseRules creates new states) -----
        internal CaseState WithFilled(int bench, string slot, string shard)
        {
            var f = new Dictionary<string, string>(_filled) { [Key(bench, slot)] = shard };
            return new CaseState(f, _flagged, _stored, Mistakes, HintLevel);
        }

        internal CaseState WithFlagged(string shard)
        {
            var f = new HashSet<string>(_flagged) { shard };
            return new CaseState(_filled, f, _stored, Mistakes, HintLevel);
        }

        internal CaseState WithStored(string shard, bool stored)
        {
            var s = new HashSet<string>(_stored);
            if (stored) s.Add(shard); else s.Remove(shard);
            return new CaseState(_filled, _flagged, s, Mistakes, HintLevel);
        }

        internal CaseState WithMistake() => new CaseState(_filled, _flagged, _stored, Mistakes + 1, HintLevel);
        internal CaseState WithHint(int level) => new CaseState(_filled, _flagged, _stored, Mistakes, level);

        public override bool Equals(object obj)
        {
            if (!(obj is CaseState o)) return false;
            return Mistakes == o.Mistakes && HintLevel == o.HintLevel &&
                   _filled.Count == o._filled.Count && !_filled.Except(o._filled).Any() &&
                   _flagged.SetEquals(o._flagged) && _stored.SetEquals(o._stored);
        }

        public override int GetHashCode() => (_filled.Count * 31 + _flagged.Count) * 31 + _stored.Count + Mistakes * 7;
    }
}
