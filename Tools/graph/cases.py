#!/usr/bin/env python3
"""Validate and summarize the public True-Desire / True-Fear thought-experiment cases against graph.json.

Usage:
    python3 Tools/graph/cases.py
"""
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
GRAPH = ROOT / "Assets/Resources/Data/graph/graph.json"
CASES = HERE / "cases.json"


def main():
    g = json.loads(GRAPH.read_text(encoding="utf-8"))
    nodes = {n["id"]: n for n in g["nodes"]}
    cases = json.loads(CASES.read_text(encoding="utf-8"))["cases"]
    errors = []
    for c in cases:
        for cid in c["graph_causes"]:
            if cid not in nodes or nodes[cid].get("kind") != "cause":
                errors.append(f"{c['id']}: missing cause '{cid}' in graph.json")
        for lid in c["governing_laws"]:
            if lid not in nodes or nodes[lid].get("kind") not in ("law", "rule"):
                errors.append(f"{c['id']}: missing law/rule '{lid}' in graph.json")
        for did in c["drives"]:
            if did not in nodes or nodes[did].get("kind") != "drive":
                errors.append(f"{c['id']}: missing drive '{did}' in graph.json")
    if errors:
        print("CASEBOOK VALIDATION FAILED:")
        for e in errors:
            print("  -", e)
        sys.exit(1)
    print(f"OK: {len(cases)} true-desire/true-fear thought-experiment cases verified against graph.json ({len(nodes)} nodes).")
    for c in cases:
        gap = c.get("law_audit", {}).get("law_gap_discovered")
        print(f"  - {c['id']} | causes={len(c['graph_causes'])} laws={len(c['governing_laws'])} drives={len(c['drives'])}" + (f" | GAP: {gap}" if gap else ""))


if __name__ == "__main__":
    main()
