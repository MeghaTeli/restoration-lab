#!/usr/bin/env python3
"""Restoration Lab reference validator.

Reads every case JSON file in a folder (the same files Unity loads from
Assets/Resources/Cases), decides the correct action for every shard, checks the
case rules from the LDD and prints the difficulty metrics.

Usage (run from the Unity project root):
    python Tools/validator/rl_validate.py Assets/Resources/Cases
    python Tools/validator/rl_validate.py Assets/Resources/Cases --check Assets/Resources/Cases/expected.json
    python Tools/validator/rl_validate.py Assets/Resources/Cases --write-expected Assets/Resources/Cases/expected.json

Exit code 0 = every case passes (and matches expected.json when --check is used).
The C# parity test (Assets/Tests/EditMode/ParityTests.cs) reads expected.json and
requires CaseRules.Decide to produce exactly the same solution strings.
"""
import argparse, json, os, sys

MODERN = {"rotary drill", "diamond saw"}
VOCAB = {
    # Hall I (Egypt) and Hall II (Rome)
    "mat": {"alabaster", "limestone", "faience", "granite", "marble", "bronze", "terracotta", "glass"},
    "style": {"NK-B", "MK-A", "LP-C", "AUG-A", "FLA-B", "SEV-C"},
    "tool": {"bronze chisel", "copper chisel", "iron point", "iron chisel", "casting file", "potter's wheel",
             "blowpipe", "clay mould", "rotary drill", "diamond saw"},
    "mark": {"plain", "glyph", "lotus", "cartouche", "eyes", "laurel", "letters"},
}
TIER_TARGETS = {  # GDD section 8
    "Tutorial": dict(max_shards=5, max_slots=4, max_look=1, max_contested=1),
    "Mastery": dict(),
    "Expert": dict(min_shards=10, min_slots=6, min_look=4, min_contested=4, min_odds=16,
                   need_clues={"mat", "style", "tool"}),
}


def load_cases(folder):
    cat = json.load(open(os.path.join(folder, "catalog.json"), encoding="utf-8"))["cases"]
    return [json.load(open(os.path.join(folder, cid + ".json"), encoding="utf-8")) for cid in cat]


def decide(sh, benches):
    """Return (kind, (bench_index, slot_id) or None, deciding_clue). Same order as CaseRules.Decide in C#."""
    if sh["tool"] in MODERN:
        return "flag", None, "tool"
    fits = [(bi, s["id"]) for bi, b in enumerate(benches) for s in b["slots"]
            if s["shape"] == sh["shape"] and s["mark"] == sh["mark"]
            and sh["mat"] == b["mat"] and sh["style"] == b["style"] and sh["tool"] in b["tools"]]
    if len(fits) == 1:
        return "place", fits[0], None
    if len(fits) > 1:
        raise ValueError("shard %s fits %s" % (sh["id"], fits))
    for b in benches:
        for s in b["slots"]:
            if s["shape"] == sh["shape"] and s["mark"] == sh["mark"]:
                return "store", None, ("mat" if sh["mat"] != b["mat"] else "style")
    return "store", None, "shape"


def solution_string(case):
    benches = case["benches"]
    parts = []
    for sh in case["shards"]:
        kind, target, _ = decide(sh, benches)
        if kind == "place":
            bi, sid = target
            parts.append("%s>%d.%s" % (sh["id"], bi, sid))
        else:
            parts.append("%s>%s" % (sh["id"], kind))
    return " ".join(parts)


def validate(case):
    benches, shards = case["benches"], case["shards"]
    errors, clues, filled = [], set(), {}
    for b in benches:
        for key in ("mat", "style"):
            if b[key] not in VOCAB[key]:
                errors.append("bench %s: unknown %s '%s'" % (b["name"], key, b[key]))
        for s in b["slots"]:
            if s["mark"] not in VOCAB["mark"]:
                errors.append("slot %s: unknown mark '%s'" % (s["id"], s["mark"]))
    for sh in shards:
        for key in ("mat", "style", "tool", "mark"):
            if sh[key] not in VOCAB[key]:
                errors.append("shard %s: unknown %s '%s'" % (sh["id"], key, sh[key]))
    acts = {}
    for sh in shards:
        try:
            kind, target, clue = decide(sh, benches)
        except ValueError as e:
            errors.append(str(e)); continue
        acts[sh["id"]] = (kind, target)
        if clue:
            clues.add(clue)
        if kind == "place":
            filled.setdefault(target, []).append(sh["id"])
    for bi, b in enumerate(benches):
        for s in b["slots"]:
            got = filled.get((bi, s["id"]), [])
            if len(got) != 1:
                errors.append("slot %s/%s is filled by %s (must be exactly one shard)" % (b["name"], s["id"], got))
    for sh in shards:  # twin rule
        if acts.get(sh["id"], ("",))[0] == "flag":
            ok = any(decide(dict(sh, tool=t), benches)[0] == "place" for b in benches for t in b["tools"])
            if not ok:
                errors.append("forgery %s is not a twin of a placeable shard" % sh["id"])
    if len(case.get("hints", [])) != 3:
        errors.append("case needs exactly 3 hints")
    look = sum(1 for sh in shards if acts.get(sh["id"], ("",))[0] != "place" and any(
        s["shape"] == sh["shape"] and s["mark"] == sh["mark"] for b in benches for s in b["slots"]))
    contested, odds = 0, 1
    for b in benches:
        for s in b["slots"]:
            k = sum(1 for sh in shards if sh["shape"] == s["shape"] and sh["mark"] == s["mark"])
            contested += 1 if k > 1 else 0
            odds *= max(1, k)
    if len(benches) > 1:
        clues |= {"style", "bench"}
    n = {k: sum(1 for a in acts.values() if a[0] == k) for k in ("place", "flag", "store")}
    m = dict(slots=sum(len(b["slots"]) for b in benches), shards=len(shards), look=look,
             contested=contested, odds=odds, clues=sorted(clues), **n)
    t = TIER_TARGETS.get(case["tier"], {})
    if "max_shards" in t and m["shards"] > t["max_shards"]: errors.append("too many shards for Tutorial")
    if "max_slots" in t and m["slots"] > t["max_slots"]: errors.append("too many slots for Tutorial")
    if "max_look" in t and look > t["max_look"]: errors.append("too many look-alikes for Tutorial")
    if "max_contested" in t and contested > t["max_contested"]: errors.append("too many contested slots for Tutorial")
    if "min_shards" in t and m["shards"] < t["min_shards"]: errors.append("Expert needs >= 10 shards")
    if "min_slots" in t and m["slots"] < t["min_slots"]: errors.append("Expert needs >= 6 slots")
    if "min_look" in t and look < t["min_look"]: errors.append("Expert needs >= 4 look-alikes")
    if "min_contested" in t and contested < t["min_contested"]: errors.append("Expert needs >= 4 contested slots")
    if "min_odds" in t and odds < t["min_odds"]: errors.append("Expert shape-only odds must be 1 in 16 or worse")
    if "need_clues" in t and not t["need_clues"] <= clues: errors.append("Expert must need material, style and tool")
    return errors, m


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("folder")
    ap.add_argument("--check")
    ap.add_argument("--write-expected")
    a = ap.parse_args()
    cases = load_cases(a.folder)
    bad = 0
    expected = {}
    print("%-4s %-9s %5s %6s %13s %5s %9s %10s  %s" % ("case", "tier", "slots", "shards", "place/flag/st", "look", "contested", "odds", "clues"))
    for c in cases:
        errors, m = validate(c)
        expected[c["id"]] = solution_string(c) if not errors else None
        print("%-4s %-9s %5d %6d %13s %5d %9d %10s  %s" % (
            c["id"], c["tier"], m["slots"], m["shards"], "%d/%d/%d" % (m["place"], m["flag"], m["store"]),
            m["look"], m["contested"], "1 in %d" % m["odds"], ",".join(m["clues"]) or "-"))
        for e in errors:
            print("     ERROR:", e); bad += 1
    if a.write_expected:
        json.dump({"solutions": [{"id": k, "solution": v} for k, v in expected.items()]},
                  open(a.write_expected, "w", encoding="utf-8"), indent=2)
        print("wrote", a.write_expected)
    if a.check:
        exp = {e["id"]: e["solution"] for e in json.load(open(a.check, encoding="utf-8"))["solutions"]}
        for k, v in expected.items():
            if exp.get(k) != v:
                print("     MISMATCH %s: expected %s, got %s" % (k, exp.get(k), v)); bad += 1
    print("ALL CASES OK" if bad == 0 else "%d PROBLEM(S)" % bad)
    sys.exit(0 if bad == 0 else 1)


if __name__ == "__main__":
    main()
