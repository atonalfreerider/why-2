#!/usr/bin/env python3
"""Checks steps.json and gates.json of R26. Prints what it finds; exit code 1 if something is wrong."""
import datetime
import json
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
READ_BY = datetime.date(2026, 12, 27)
NUMBER_LISTS = ("who_pays", "price", "how_many_stand_there", "rules", "what_a_us_citizen_may_do", "until_when", "trend")
DAY = re.compile(r"(?<![\w/.=%-])(\d{4})-(\d{2})(?:-(\d{2}))?(?![\w/-])")
wrong, notes = [], []


def num(x):
    return isinstance(x, (int, float)) and not isinstance(x, bool)


def real_day(y, m, d):
    try:
        datetime.date(int(y), int(m), int(d or 1))
        return True
    except ValueError:
        return False


def days_in(where, obj):
    """Every text that looks like a day or a month must be one. Addresses are left alone."""
    if isinstance(obj, dict):
        for k, v in obj.items():
            if k not in ("url", "also"):
                days_in(f"{where}.{k}", v)
    elif isinstance(obj, list):
        for i, v in enumerate(obj):
            days_in(f"{where}[{i}]", v)
    elif isinstance(obj, str):
        for m in DAY.finditer(obj):
            y, mo, d = m.groups()
            # "2021-22" style year spans are not months
            if d is None and int(mo) > 12:
                continue
            if not real_day(y, mo, d):
                wrong.append(f"{where}: no such day: {m.group(0)}")


def sourced(where, e):
    for k in ("source", "url", "read"):
        if not str(e.get(k) or "").strip():
            wrong.append(f"{where}: number without {k}")
    if e.get("url") and not str(e["url"]).startswith(("http://", "https://")):
        wrong.append(f"{where}: url is no address: {e['url']}")
    r = str(e.get("read") or "")
    if r:
        try:
            if datetime.date.fromisoformat(r) > READ_BY:
                wrong.append(f"{where}: read after {READ_BY}: {r}")
        except ValueError:
            wrong.append(f"{where}: read is no day: {r}")


def share(where, unit, values):
    u = unit.lower()
    if not u.startswith("share"):
        return
    floor = -1 if re.search(r"change|fall|growth|added", u) else 0
    for v in values:
        if num(v) and not floor <= v <= 1:
            wrong.append(f"{where}: share outside {floor} to 1: {v}")


steps = json.loads((HERE / "steps.json").read_text(encoding="utf-8"))
gates = json.loads((HERE / "gates.json").read_text(encoding="utf-8"))
counts = {"steps rows": len(steps["rows"]), "steps numbers": 0, "gate rows": len(gates["rows"]), "gate numbers": 0}

for name, data in (("steps", steps), ("gates", gates)):
    ids = [r["id"] for r in data["rows"]]
    for i in sorted({i for i in ids if ids.count(i) > 1}):
        wrong.append(f"{name}: id used twice: {i}")
    days_in(name, data["rows"])

for r in steps["rows"]:
    where = f"steps {r['id']}"
    for k in ("group", "what", "unit", "year", "who", "how", "where_it_fails"):
        if r.get(k) in (None, ""):
            wrong.append(f"{where}: empty {k}")
    lo, mid, hi = (r.get(k) for k in ("low", "middle", "high"))
    values = [v for v in (lo, mid, hi) if v is not None]
    for v in values:
        if not num(v):
            wrong.append(f"{where}: not a number: {v!r}")
    counts["steps numbers"] += sum(num(v) for v in values)
    if values:
        sourced(where, r)
    elif r.get("how") != "nobody has counted":
        notes.append(f"{where}: no number, and how does not say nobody has counted")
    for a, b, na, nb in ((lo, mid, "low", "middle"), (mid, hi, "middle", "high"), (lo, hi, "low", "high")):
        if num(a) and num(b) and a > b:
            wrong.append(f"{where}: {na} {a} above {nb} {b}")
    share(where, str(r.get("unit", "")), values)

for r in gates["rows"]:
    for field in NUMBER_LISTS:
        entries = r.get(field)
        if not isinstance(entries, list):
            continue
        for i, e in enumerate(entries):
            where = f"gates {r['id']}.{field}[{i}]"
            if isinstance(e, str):
                if re.search(r"\d", DAY.sub("", e)):
                    notes.append(f"{where}: digits in a text without its own source: {e[:90]}")
                continue
            v = e.get("value")
            is_day = isinstance(v, str) and DAY.fullmatch(v)
            if num(v) or is_day:
                counts["gate numbers"] += 1
                sourced(where, e)
                for k in ("unit", "year", "how"):
                    if e.get(k) in (None, ""):
                        wrong.append(f"{where}: empty {k}")
            share(where, str(e.get("unit", "")), [v])
            lo, hi = e.get("low"), e.get("high")
            if num(lo) and num(hi) and (lo > hi or (num(v) and not lo <= v <= hi)):
                wrong.append(f"{where}: range in the wrong order: {lo}, {v}, {hi}")
    for i, s in enumerate(r.get("sources", [])):
        sourced(f"gates {r['id']}.sources[{i}]", s)

for line in notes:
    print("note:", line)
for line in wrong:
    print("WRONG:", line)
print(", ".join(f"{v} {k}" for k, v in counts.items()))
print(f"{len(wrong)} wrong, {len(notes)} notes")
sys.exit(1 if wrong else 0)
