"""Whose forecasts came true: data/forecasters.json and the page FORECASTERS.md.

    python3 Tools/laws/now/whose.py            takes in the checked file (order R28, F.json in ~/.cache/why2-laws/now28)
    python3 Tools/laws/now/whose.py --check    both are as the program writes them, and others.json quotes only forecasters with a good record

A grade follows the counted result, not fame. "own" marks a count that the forecaster made of itself: such counts come out better than those of others.
Only public statements and scores, each with its page; what a market says is a single fact of the day it was read.
"""
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
FROM = pathlib.Path.home() / ".cache/why2-laws/now28/F.json"
GRADES = {"good": "Good", "mixed": "Mixed", "poor": "Poor", "not scored": "Not settled yet"}
# who speaks beside us in others.json -> the record that lets them
BESIDE = {"Survey of Professional Forecasters": "spf", "The superforecasters (Good Judgment)": "superforecasters", "NVIDIA's own outlook": "nvidia-outlook", "Deloitte": "deloitte"}


def gathered():
    d = json.loads(FROM.read_text(encoding="utf-8"))
    for r in d["records"]:
        assert r["grade"] in GRADES, r["id"]
        assert r["grade"] == "not scored" or any(s.get("url") for s in r["scored"]), r["id"]
    ids = {r["id"] for r in d["records"]}
    assert all(s["who"] in ids and s.get("url") for s in d["says"])
    return {"read": d["read"], "how_to_read": d["how_to_read"], "records": d["records"], "says": sorted(d["says"], key=lambda s: (s["for"], s["who"])), "not_found": d["not_found"]}


def number(s):
    many = lambda v: f"{v:,}" if isinstance(v, (int, float)) else str(v)
    span = f" ({' to '.join(many(v) if s.get('value') is not None else f'{100 * v:.0f}' for v in s['range'])})" if s.get("range") else ""
    if s.get("value") is not None:
        return many(s["value"]) + span
    return f"{100 * s['p']:.0f} in 100{span}" if s.get("p") is not None else "no number given"


def page(d):
    n = {g: sum(r["grade"] == g for r in d["records"]) for g in GRADES}
    name = {r["id"]: r["name"] for r in d["records"]}
    out = ["# Whose forecasts came true", "",
           f"{len(d['records'])} persons, groups, markets and methods whose forecasts somebody has counted: {n['good']} with a good record, {n['mixed']} mixed, {n['poor']} poor, {n['not scored']} not settled yet.",
           "Gathered and read twice on 28 December 2026; written by `whose.py`, not by hand. A grade follows the counted result, not fame, and holds for the field named and for how far ahead they look.",
           "Counts that somebody made of themselves are marked: they come out better. Our own forecasts are counted the same way in July 2027 ([PLAN.md](PLAN.md)).", ""]
    for g, title in GRADES.items():
        out += [f"## {title}", ""]
        for r in (r for r in d["records"] if r["grade"] == g):
            lean = {"too early": " Leans too early: more, or sooner, than comes.", "too late": " Leans too late: less, or later, than comes."}.get(r.get("leans"), "")
            out += [f"**{r['name']}** ({r['field'].rstrip('.')}). {r['why'].rstrip('.')}.{lean}", ""]
            for s in r["scored"]:
                rival = f" Beside it: {s['against'].rstrip('.')}." if s.get("against") else ""
                where = f" [Source]({s['url']})" if s.get("url") else ""
                out.append(f"- {s['what'][:1].upper() + s['what'][1:].rstrip('.')}. {s['measure'][:1].upper() + s['measure'][1:].rstrip('.')}: {s['result'].rstrip('.')}.{rival} Counted by {s['by'].rstrip('.')}{' (by themselves)' if s.get('own') else ''}.{where}")
            out.append("")
    soon = [s for s in d["says"] if s["for"] <= "2027-12-31"]
    out += ["## What they say until the end of 2027", "", "Only forecasters with a good or mixed record, and markets. As read on 28 December 2026.", "", "| for | who | what | how much |", "|---|---|---|---|"]
    out += [f"| {s['for']} | {name[s['who']].split(' (')[0]} | {s['claim'].replace('|', '/')} [Source]({s['url']}) | {number(s)} |" for s in soon]
    return "\n".join(out) + "\n"


def main():
    d = gathered()
    data, text = json.dumps(d, ensure_ascii=False, indent=1) + "\n", page(d)
    grade = {r["id"]: r["grade"] for r in d["records"]}
    for o in json.loads((HERE / "others.json").read_text(encoding="utf-8")):
        assert grade[BESIDE[o["who"]]] == "good", o["who"]
    if "--check" in sys.argv:
        assert (HERE / "data/forecasters.json").read_text(encoding="utf-8") == data and (HERE / "FORECASTERS.md").read_text(encoding="utf-8") == text, "write them anew: python3 Tools/laws/now/whose.py"
        return print("forecasters.json and FORECASTERS.md are as the program writes them:", len(d["records"]))
    (HERE / "data/forecasters.json").write_text(data, encoding="utf-8")
    (HERE / "FORECASTERS.md").write_text(text, encoding="utf-8")
    print(len(d["records"]), "records,", len(d["says"]), "statements,", len(text) // 1000, "thousand characters")


if __name__ == "__main__":
    main()
