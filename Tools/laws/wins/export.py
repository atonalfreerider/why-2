"""What is praised, and what holds, for the app: Assets/Resources/Data/laws/wins.json (order S36).

    python3 Tools/laws/wins/export.py            writes the file from data/ideas.json, ../now/data/forecasters.json and words.py
    python3 Tools/laws/wins/export.py --check    says whether it is up to date
"""
import json
import pathlib
import re
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import words                                               # noqa: E402

OUT = HERE.parents[2] / "Assets/Resources/Data/laws/wins.json"
WORDS = {"strong": "well tested", "fair": "holds in part", "weak": "hardly tested", "fell": "tested, and it fell"}
RECORDS = {"good": "good", "mixed": "mixed", "poor": "poor", "not scored": "not settled yet"}
KINDS = {"state": "States", "firm": "Firms", "person": "Persons"}
ORDER = list(WORDS)


def clean(s):
    """One line of plain signs."""
    return re.sub(r"\s+", " ", str(s or "")).strip().replace("`", "").replace(" — ", ": ").replace("—", ": ").replace("’", "'")


def deed(s):
    """What one would do by it, begun with the deed: "One would take more school ..." is "Take more school ..."."""
    s = clean(s)
    if not s.startswith("One would "):
        return s
    s = re.sub(r"^One would (not )?(\w)", lambda m: "Do not " + m[2] if m[1] else m[2].upper(), s)
    return s.replace(", and would ", ", and ")


def tester(s):
    """Who tested it. A count of ours is said to be ours; where it is described stands in ideas.json."""
    return re.sub(r"^own (?=count|check|look)", "our own ", re.sub(r" \(method: see own_test\)", "", clean(s)))


def number(s):
    """What a forecaster says, as a reader reads it: "64 of 100", "29.5 (22 to 40)"."""
    many = lambda v: (f"{v:,.4g}" if abs(v) < 1000 else f"{v:,.0f}") if isinstance(v, (int, float)) else str(v)
    r = s.get("range")
    if s.get("value") is not None:
        return many(s["value"]) + (f" ({many(r[0])} to {many(r[1])})" if r else "")
    if s.get("p") is None:
        return ""
    return f"{100 * s['p']:.0f} of 100" + (f" ({100 * r[0]:.0f} to {100 * r[1]:.0f})" if r else "")


def ideas():
    rows = json.loads((HERE / "data/ideas.json").read_text(encoding="utf-8"))
    ids = {r["id"] for r in rows}
    lost = [i for i in list(words.FIRST) + list(words.SHORT) if i not in ids]
    if lost:
        sys.exit(f"words.py names ideas that are not there: {lost}")
    # in times of change: tested ones that do not live from calm, the better tested first, then those that the change makes count more, then what one can act on
    pick = lambda r: (ORDER.index(r["grade"]), {"changing": 0, "both": 1}[r["when"]], -r["more"], not r["act"])
    change = {}
    for about in KINDS:
        some = sorted((r for r in rows if r["about"] == about and r["grade"] in ("strong", "fair") and r["when"] != "calm" and r["more"] >= 0 and r["act"] and r.get("practice")), key=pick)
        change.update({r["id"]: n + 1 for n, r in enumerate(some)})
    out = []
    for r in sorted(rows, key=lambda r: (list(KINDS).index(r["about"]), ORDER.index(r["grade"]))):
        name = words.SHORT.get(r["id"], clean(r["name"]))
        if len(name) > 40:
            sys.exit(f"{r['id']}: a shorter name for the picture, please, in words.SHORT ({len(name)}: {name})")
        tests = [{"who": tester(t.get("who")), "year": t.get("year"), "cases": clean(t.get("cases")), "result": clean(t["result"]), "for": {True: 1, False: -1}.get(t.get("for"), 0), "url": t["url"]} for t in r["tests"]]
        out.append({"id": r["id"], "about": r["about"], "name": name, "who": clean(r["who"]), "year": r["year"], "grade": r["grade"], "claim": clean(r["claim"]),
                    "tests": sorted(tests, key=lambda t: str(t["year"])), "against": clean(r.get("against")), "do": deed(r.get("practice")), "when": clean(r.get("holds_when")), "now": clean(r.get("now")),
                    "watch": clean(r.get("sign")), "url": r["url"], "first": r["id"] in words.FIRST, "change": change.get(r["id"], 0)})
    return out


def forecasters():
    d = json.loads((HERE.parent / "now/data/forecasters.json").read_text(encoding="utf-8"))
    ids = [r["id"] for r in d["records"]]
    if sorted(ids) != sorted(words.FORECASTERS):
        sys.exit(f"words.FORECASTERS and the data differ: {set(ids) ^ set(words.FORECASTERS)}")
    out = []
    for i, (name, line) in words.FORECASTERS.items():
        r = next(x for x in d["records"] if x["id"] == i)
        says = [{"text": clean(s["claim"]), "number": number(s), "for": s["for"], "said": s["said"], "url": s["url"]} for s in d["says"] if s["who"] == i and s["for"] <= "2027-07-31"] if r["grade"] in ("good", "mixed") else []
        out.append({"id": i, "name": name, "line": line, "grade": r["grade"], "field": clean(r["field"]), "why": clean(r.get("why")),
                    "counts": [{"by": clean(s["by"]), "home": bool(s.get("own")), "what": clean(s["what"]), "measure": clean(s["measure"]), "result": clean(s["result"]), "against": "" if clean(s.get("against")) == "none" else clean(s.get("against")), "url": s.get("url") or ""} for s in r["scored"]],
                    "says": says})
    return sorted(out, key=lambda r: list(RECORDS).index(r["grade"]))


def book():
    a, b = ideas(), forecasters()
    return {"note": "Written by Tools/laws/wins/export.py. How well an idea is tested was counted; when it holds was judged by a reading model.", "read": "2026-12-28",
            "grades": WORDS, "records": RECORDS, "kinds": KINDS, "ideas": a, "forecasters": b}


def main():
    b = book()
    text = json.dumps(b, ensure_ascii=False, separators=(",", ":")) + "\n"
    if "--check" in sys.argv:
        ok = OUT.exists() and OUT.read_text(encoding="utf-8") == text
        print("wins.json is", "up to date" if ok else "not what would be written: python3 Tools/laws/wins/export.py")
        sys.exit(0 if ok else 1)
    OUT.write_text(text, encoding="utf-8")
    n = lambda about, g: sum(r["about"] == about and r["grade"] == g for r in b["ideas"])
    print(f"{len(b['ideas'])} ideas ({', '.join(k + ' ' + '/'.join(str(n(k, g)) for g in WORDS) for k in KINDS)}), {len(b['forecasters'])} forecasters with {sum(len(f['says']) for f in b['forecasters'])} statements; {len(text):,} bytes")


if __name__ == "__main__":
    main()
