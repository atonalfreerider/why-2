#!/usr/bin/env python3
"""Tell of gaps in ways.json, narrow.json and weight.json (order R25).

A fault is something to mend and makes the exit code 1. A missing thing is something nobody
has counted or nobody found; it is listed and is not a fault."""
import json
import re
import sys
from pathlib import Path

from join import POINTS, mark_amount

HERE = Path(__file__).resolve().parent
faults, missing = [], []


def load(name):
    return json.loads((HERE / name).read_text(encoding="utf-8"))


def sheet(where, e, need_basis=True):
    for k in ("source", "read") + (("basis",) if need_basis else ()):
        if not e.get(k) and k == "basis" and isinstance(e.get("value"), str) and e.get("what") == "time":
            missing.append(f"{where}: no basis for the words on the usual time (the part gives none)")
        elif not e.get(k):
            faults.append(f"{where}: no {k}")
    if not str(e.get("url") or "").startswith("http"):
        faults.append(f"{where}: no url")


def falls(way, reach):
    """A higher money or count mark cannot be reached by more; fewer are left each year."""
    money, count, left = {}, {}, {}
    for e in reach:
        s, mark = e["share"], e["mark"]
        if s is None:
            continue
        if not 0 <= s <= 100:
            faults.append(f"{way}: share {s} outside 0 to 100: {mark}")
        base = (e["source"], e["who"], str(e["year"]))
        amount = mark_amount(mark)
        if amount:
            span = next((w for w in ("since the start", "a month") if w in mark), "")
            money.setdefault(base + (e["after_years"], amount[1], span), []).append((amount[0], s, mark))
        else:
            numbers = re.findall(r"\d[\d,]*(?:\.\d+)?(?: million)?", mark)
            if len(numbers) == 1:
                n = float(numbers[0].split()[0].replace(",", "")) * (1e6 if "million" in numbers[0] else 1)
                shape = mark.replace(numbers[0], "#")
                count.setdefault(base + (e["after_years"], shape), []).append((n, s, mark))
        if re.match(r"(firm with staff )?still\b", mark) and e["after_years"] is not None:
            left.setdefault((e["source"], e["who"], mark), []).append((e["after_years"], s, mark))
    for ladder in list(money.values()) + list(count.values()) + list(left.values()):
        ladder.sort()
        for (a, sa, ma), (b, sb, mb) in zip(ladder, ladder[1:]):
            if b > a and sb > sa:
                faults.append(f"{way}: share rises from {sa} ({ma}, {a}) to {sb} ({mb}, {b})")


def main():
    ways = load("ways.json")["ways"]
    if len(ways) != 16 or len({w["id"] for w in ways}) != 16:
        faults.append(f"ways: {len(ways)} rows, 16 ways were ordered")
    for w in ways:
        i = w["id"]
        for kind in ("tries", "reach", "spread", "first_money", "needs", "raises", "takes",
                     "drift", "alike_numbers", "other"):
            for n, e in enumerate(w[kind]):
                sheet(f"{i} {kind}[{n}]", e)
            if not w[kind] and kind not in ("alike_numbers", "other"):
                missing.append(f"{i}: nothing under {kind}. {w.get(kind + '_note') or ''}".strip())
        for n, s in enumerate(w["sources"]):
            sheet(f"{i} sources[{n}]", s, need_basis=False)
        for n, e in enumerate(w["reach"]):
            if e["share"] is None and e["value"] is None:
                missing.append(f"{i}: no share for the mark '{e['mark']}'")
        falls(i, w["reach"])
        for n, s in enumerate(w["spread"]):
            have = [(p, s[p]) for p in POINTS[:6] if s[p] is not None]
            if [v for _, v in have] != sorted(v for _, v in have):
                faults.append(f"{i} spread[{n}]: out of order {have}")
        if not any(s["p10"] is not None and s["p90"] is not None for s in w["spread"]):
            missing.append(f"{i}: no spread with a lowest and a best tenth")
        if not any(s["p50"] is not None for s in w["spread"]):
            missing.append(f"{i}: no middle")
        if len(w["raises"]) > 5:
            faults.append(f"{i}: more than five under raises")
        if not w["alike"] and not w["alike_numbers"]:
            missing.append(f"{i}: nothing on whether a first result foretells the next")

    narrow = load("narrow.json")["rows"]
    if not 12 <= len(narrow) <= 20:
        faults.append(f"narrow: {len(narrow)} rows, 12 to 20 were ordered")
    for r in narrow:
        for kind in ("now", "was", "eases", "share", "drift"):
            for n, e in enumerate(r[kind]):
                sheet(f"{r['id']} {kind}[{n}]", e)
            if not r[kind]:
                missing.append(f"narrow {r['id']}: nothing under {kind}")
        for n, e in enumerate(r["stand"]["numbers"]):
            sheet(f"{r['id']} stand[{n}]", e)
        for n, s in enumerate(r["sources"]):
            sheet(f"{r['id']} sources[{n}]", s, need_basis=False)

    weight = load("weight.json")["rows"]
    if len(weight) > 15:
        faults.append(f"weight: {len(weight)} rows, at most 15 were ordered")
    for r in weight:
        for kind in ("how_much", "sources"):
            for n, e in enumerate(r[kind]):
                sheet(f"{r['id']} {kind}[{n}]", e, need_basis=kind == "how_much")
            if not r[kind]:
                faults.append(f"weight {r['id']}: nothing under {kind}")
        for k in ("finding", "how_found", "sure", "failed_again"):
            if not r[k]:
                faults.append(f"weight {r['id']}: no {k}")

    if "-v" in sys.argv or not faults:
        print(f"Missing, not faults ({len(missing)}):")
        for m in missing:
            print("  " + m[:200])
    for f in faults:
        print("FAULT " + f[:300])
    print(f"{len(faults)} faults" if faults else "all is well")
    return 1 if faults else 0


if __name__ == "__main__":
    sys.exit(main())
