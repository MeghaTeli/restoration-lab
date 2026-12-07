// Assets/Scripts/Core/CaseModel.cs
// Immutable definitions of a restoration case. Built once by CaseLoader from JSON; never changed.
using System;
using System.Collections.Generic;
using System.Linq;

namespace RL.Core
{
    public sealed class SlotDef
    {
        public readonly string Id, Shape, Mark;
        public SlotDef(string id, string shape, string mark) { Id = id; Shape = shape; Mark = mark; }
    }

    public sealed class BenchDef
    {
        public readonly string Name, Material, Style;
        public readonly IReadOnlyList<string> Tools;
        public readonly IReadOnlyList<SlotDef> Slots;

        public BenchDef(string name, string material, string style, IEnumerable<string> tools, IEnumerable<SlotDef> slots)
        {
            Name = name; Material = material; Style = style;
            Tools = tools.ToList().AsReadOnly();
            Slots = slots.ToList().AsReadOnly();
        }

        public SlotDef Slot(string id) => Slots.FirstOrDefault(s => s.Id == id);
    }

    public sealed class ShardDef
    {
        public readonly string Id, Shape, Mark, Material, Style, Tool;
        public ShardDef(string id, string shape, string mark, string material, string style, string tool)
        {
            Id = id; Shape = shape; Mark = mark; Material = material; Style = style; Tool = tool;
        }
    }

    public sealed class CaseDef
    {
        public readonly string Id, Name, Tier, Teaches, Display;
        /// <summary>Which hall the artifact belongs to: 1 = Hall I (Egypt), 2 = Hall II (Rome). Its shards come
        /// from that hall's crates, it is restored at that hall's bench and displayed there.</summary>
        public readonly int Hall;
        public readonly IReadOnlyList<BenchDef> Benches;
        public readonly IReadOnlyList<ShardDef> Shards;
        public readonly IReadOnlyList<string> Hints;

        public CaseDef(string id, string name, string tier, string teaches, string display,
                       IEnumerable<BenchDef> benches, IEnumerable<ShardDef> shards, IEnumerable<string> hints, int hall = 1)
        {
            Id = id; Name = name; Tier = tier; Teaches = teaches; Display = display; Hall = hall < 1 ? 1 : hall;
            Benches = benches.ToList().AsReadOnly();
            Shards = shards.ToList().AsReadOnly();
            Hints = hints.ToList().AsReadOnly();
        }

        public ShardDef Shard(string id) => Shards.FirstOrDefault(s => s.Id == id)
            ?? throw new ArgumentException($"Case {Id} has no shard '{id}'");

        public int SlotCount => Benches.Sum(b => b.Slots.Count);

        /// <summary>Two benches = two artifacts (Expert E2), each displayed separately.</summary>
        public bool IsTwin => Benches.Count > 1;
    }
}
