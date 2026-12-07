// Assets/Scripts/Core/CaseLoader.cs
// Turns the JSON text of Assets/Resources/Cases/<id>.json into a CaseDef.
// The JSON format is exactly what Tools/validator/rl_validate.py reads.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace RL.Core
{
    public class CaseFormatException : Exception
    {
        public CaseFormatException(string message) : base(message) { }
    }

    public static class CaseLoader
    {
        // Data-transfer objects: field names match the JSON keys exactly.
#pragma warning disable 0649
        class SlotJson { public string id, shape, mark; }
        class BenchJson { public string name, mat, style; public List<string> tools; public List<SlotJson> slots; }
        class ShardJson { public string id, shape, mark, mat, style, tool; }
        class CaseJson
        {
            public string id, name, tier, teaches, display;
            public int hall;
            public List<BenchJson> benches; public List<ShardJson> shards; public List<string> hints;
        }
        class CatalogJson { public List<string> cases; }
        class SolutionJson { public string id, solution; }
        class ExpectedJson { public List<SolutionJson> solutions; }
#pragma warning restore 0649

        public static CaseDef Parse(string json)
        {
            CaseJson c;
            try { c = JsonConvert.DeserializeObject<CaseJson>(json); }
            catch (JsonException e) { throw new CaseFormatException("Invalid JSON: " + e.Message); }
            if (c == null) throw new CaseFormatException("Empty case file");
            Require(c.id, "id"); Require(c.name, "name"); Require(c.tier, "tier");
            if (c.benches == null || c.benches.Count == 0) throw new CaseFormatException($"{c.id}: no benches");
            if (c.shards == null || c.shards.Count == 0) throw new CaseFormatException($"{c.id}: no shards");
            if (c.hints == null || c.hints.Count != 3) throw new CaseFormatException($"{c.id}: needs exactly 3 hints");

            var benches = c.benches.Select(b =>
            {
                Require(b.name, "bench name"); Require(b.mat, "bench mat"); Require(b.style, "bench style");
                if (b.tools == null || b.tools.Count == 0) throw new CaseFormatException($"{c.id}: bench {b.name} has no tools");
                if (b.slots == null || b.slots.Count == 0) throw new CaseFormatException($"{c.id}: bench {b.name} has no slots");
                return new BenchDef(b.name, b.mat, b.style, b.tools,
                    b.slots.Select(s => new SlotDef(Req(s.id, "slot id"), Req(s.shape, "slot shape"), Req(s.mark, "slot mark"))));
            }).ToList();

            var shards = c.shards.Select(s => new ShardDef(Req(s.id, "shard id"), Req(s.shape, "shape"), Req(s.mark, "mark"),
                                                           Req(s.mat, "mat"), Req(s.style, "style"), Req(s.tool, "tool"))).ToList();
            if (shards.Select(s => s.Id).Distinct().Count() != shards.Count)
                throw new CaseFormatException($"{c.id}: duplicate shard id");

            return new CaseDef(c.id, c.name, c.tier, c.teaches ?? "", string.IsNullOrEmpty(c.display) ? "pedestal" : c.display,
                               benches, shards, c.hints, c.hall);
        }

        public static List<string> ParseCatalog(string json)
        {
            var cat = JsonConvert.DeserializeObject<CatalogJson>(json);
            if (cat?.cases == null) throw new CaseFormatException("catalog.json has no 'cases' list");
            return cat.cases;
        }

        /// <summary>expected.json written by rl_validate.py: case id -> solution string.</summary>
        public static Dictionary<string, string> ParseExpected(string json)
        {
            var e = JsonConvert.DeserializeObject<ExpectedJson>(json);
            if (e?.solutions == null) throw new CaseFormatException("expected.json has no 'solutions' list");
            return e.solutions.ToDictionary(s => s.id, s => s.solution);
        }

        static void Require(string v, string what)
        {
            if (string.IsNullOrEmpty(v)) throw new CaseFormatException($"Missing '{what}'");
        }

        static string Req(string v, string what) { Require(v, what); return v; }
    }
}
