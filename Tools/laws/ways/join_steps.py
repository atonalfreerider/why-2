#!/usr/bin/env python3
"""Puts the parts of R26 together: parts/steps-*.json into steps.json, parts/gates-*.json into gates.json."""
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
PARTS = HERE / "parts"

# The two helpers named the groups differently; the order's table gives these four, in this order.
GROUPS = ["a job", "selling one's own work", "selling to a narrow circle", "shocks"]


def group_name(g):
    if g in GROUPS:
        return g
    return GROUPS[int(g) - 1]


def join(names, out):
    parts = [json.loads((PARTS / f"{n}.json").read_text(encoding="utf-8")) for n in names]
    rows = [r for p in parts for r in p["rows"]]
    ids = [r["id"] for r in rows]
    twice = sorted({i for i in ids if ids.count(i) > 1})
    if twice:
        raise SystemExit(f"{out}: ids used twice: {twice}")
    if out == "steps":
        for r in rows:
            r["group"] = group_name(r["group"])
        rows.sort(key=lambda r: GROUPS.index(r["group"]))  # stable: order inside a group stays
    else:
        for r in rows:
            r.setdefault("gate", int(r["id"].split("-")[1]) if r["id"].startswith("gate-") else None)
        rows.sort(key=lambda r: r["gate"])
        if [r["gate"] for r in rows] != list(range(1, 13)):
            raise SystemExit("gates: not exactly one row for each of gates 1 to 12")
    data = {
        "order": "R26",
        "part": out,
        "read": max(p["read"] for p in parts),
        "rows": rows,
        "thin": [t for p in parts for t in p["thin"]],
        "second_reading": {p["part"]: p["second_reading"] for p in parts if "second_reading" in p},
    }
    (HERE / f"{out}.json").write_text(json.dumps(data, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{out}.json: {len(rows)} rows, {len(data['thin'])} lines of thin")


join(["steps-job", "steps-selling"], "steps")
join(["gates-1", "gates-2"], "gates")
