#!/usr/bin/env python3
"""R23 B: gaps in firms.json (rows without source, days in the wrong order, a chief in office before birth)."""
import json, pathlib, sys

here = pathlib.Path(__file__).resolve().parent
root = here.parents[2]
doc = json.load(open(here / "firms.json"))
app = json.load(open(root / "Assets/Resources/Data/frontier/companies.json"))
value = {c["id"]: c["value"] for c in app["companies"]}
today = doc["read"]
bad, gaps = [], []
ids = [r["id"] for r in doc["rows"]]
if len(ids) != len(set(ids)):
    bad.append("an id twice")
for i in sorted(value, key=value.get, reverse=True)[:40]:
    if i not in ids:
        bad.append(f"{i}: among the forty, no row")
for r in doc["rows"]:
    k = r["id"]
    if value.get(k) != r["value"]:
        bad.append(f"{k}: value is not the app's")
    if not r["sources"] or any(not s.get("url", "").startswith("https://") or not s.get("read") for s in r["sources"]):
        bad.append(f"{k}: source or day of reading missing")
    if not any(s["for"] == "chief" for s in r["sources"]):
        bad.append(f"{k}: no source for the chief")
    for key in ("sales", "op"):
        ends = [x["end"] for x in r[key]]
        if ends != sorted(set(ends)) or any(e > today for e in ends):
            bad.append(f"{k}: {key} years out of order or after today")
        for x in r[key]:
            rate = 1 if x["currency"] == "USD" else doc["fx"]["rates"][x["currency"]][x["end"][:4]]
            usd = x["amount_bn"] * rate if x["currency"] == "EUR" else x["amount_bn"] / rate
            if abs(usd - x["usd_bn"]) > max(0.002, abs(usd) * 1e-4):
                bad.append(f"{k}: {key} {x['end']} does not convert")
        if len(r[key]) < 5:
            gaps.append(f"{k}: {key} has {len(r[key])} of 5 years")
    for x in r["sales"]:
        if x["usd_bn"] <= 0:
            bad.append(f"{k}: sales not positive {x['end']}")
    for a, b in zip(r["sales"], r["sales"][1:]):
        if a["usd_bn"] > 1 and b["usd_bn"] / a["usd_bn"] > 3:
            gaps.append(f"{k}: sales more than tripled to {b['end']} (look)")
        if not 360 <= (__import__('datetime').date.fromisoformat(b["end"]) - __import__('datetime').date.fromisoformat(a["end"])).days <= 372:
            gaps.append(f"{k}: not one year between {a['end']} and {b['end']}")
    for c in r["chief"]:
        if not c["since"]:
            gaps.append(f"{k}: {c['name']} no first day")
        elif c["since"] > today:
            bad.append(f"{k}: {c['name']} takes office after today")
        if not c["born"]:
            gaps.append(f"{k}: {c['name']} no year of birth")
        elif c["since"] and int(c["since"][:4]) - c["born"] < 18:
            bad.append(f"{k}: {c['name']} in office before 18")
    for p in r["chief_before"]:
        if p["first"] and p["last"] and p["first"][:len(p["last"])] > p["last"]:
            bad.append(f"{k}: {p['name']} last day before first")
print(len(ids), "rows;", len(bad), "errors;", len(gaps), "gaps")
for x in bad:
    print("ERROR", x)
for x in gaps:
    print("gap  ", x)
sys.exit(1 if bad else 0)
