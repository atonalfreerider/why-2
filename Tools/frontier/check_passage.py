#!/usr/bin/env python3
"""Checks the table of Passage.cs: every crown of the Tree it names is in chain.json and every strand in predict.json."""
import json
import os
import re
import sys

root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")


def read(*parts):
    with open(os.path.join(root, *parts), encoding="utf-8") as f:
        return f.read()


code = read("Assets", "Scripts", "Frontier", "Next", "Passage.cs")
table = code[code.index("Pairs ="):code.index("};", code.index("Pairs ="))]
pairs = re.findall(r'\("([^"]+)", "([^"]+)"\)', table)
data = ("Assets", "Resources", "Data", "frontier")
crowns = {n["id"] for n in json.loads(read(*data, "chain.json"))["nodes"]}
strands = {s["id"] for s in json.loads(read(*data, "predict.json"))["series"]}

bad = [f"no crown '{c}'" for c, _ in pairs if c not in crowns] + [f"no strand '{s}'" for _, s in pairs if s not in strands]
for side in range(2):
    named = [p[side] for p in pairs]
    bad += [f"named twice: '{x}'" for x in sorted(set(named)) if named.count(x) > 1]
if len(pairs) < 12:
    bad.append(f"only {len(pairs)} pairs read")

for line in bad:
    print(line)
print(f"{len(pairs)} pairs, {len(bad)} faults")
sys.exit(1 if bad else 0)
