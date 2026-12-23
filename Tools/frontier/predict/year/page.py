"""Turns scores.json, second.json (the second cut: ranges, newer lines, marks) and arrows.json into Docs/theory/year/data.js, which the page beside it reads, and into Assets/Resources/Data/frontier/year.json for the app.
The words that depend on the results stand in words.json.

    python3 page.py
"""
import json, os
from sources import open_to_all

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "..", "..", "Docs", "theory", "year", "data.js")
APP = os.path.join(HERE, "..", "..", "..", "..", "Assets", "Resources", "Data", "frontier", "year.json")


MARKS = dict(finer="from newer quarters", old="old: newest value 2023 or before", misjudged="missed to one side five years running")


def main(here=HERE, out=OUT, app=APP, full=False):
    """full: also the values of the lines whose publishers name no open licence. Only for a page that is not public."""
    s = json.load(open(os.path.join(here, "scores.json")))
    w = json.load(open(os.path.join(here, "words.json")))
    a = json.load(open(os.path.join(here, "arrows.json"))) if os.path.exists(os.path.join(here, "arrows.json")) else None
    source = {l["id"]: (l["source"], l["url"]) for n in ("matter", "life", "us", "world") for l in json.load(open(os.path.join(here, "data", n + ".json")))["series"]}
    second = json.load(open(os.path.join(here, "second.json")))
    for f in s["forecasts"]:
        f.update(second["lines"].get(f["line"], {}))
    lines = [dict(id=f["line"], name=f["name"], unit=f["unit"], tier=f["tier"], kind=f["kind"], source=source[f["line"]][0], before=f["before"], beforeYear=f["before_year"], middle=f["middle"], fifty=f["fifty"], eighty=f["eighty"], miss=f["miss"], one=f.get("one"), note=" · ".join(MARKS[n] for n in f.get("note", []) if n in MARKS),
                  years=[[int(y), v] for y, v in f["years"].items() if int(y) >= 1970], past=[[int(y), *v] for y, v in f["past"].items()]) for f in s["forecasts"]]
    if not full:
        shut = {l["id"] for n in ("matter", "life", "us", "world") for l in json.load(open(os.path.join(here, "data", n + ".json")))["series"] if not open_to_all(l)}
        for l in lines:
            if l["id"] in shut:
                l.update(years=[], past=[], before=None, shut=True)
    lines.sort(key=lambda l: ({"matter": 0, "life": 1, "mind": 2}[l["tier"]], l["name"]))
    names = dict(luck="Ours: part luck", picked="Each line's best simple guess so far", stay="Nothing changes", usual="Usual pace goes on", half="Half the last pace", last="Last pace goes on")
    miss = {k: [[names[m], v["miss"][m], m == "luck"] for m in names] for k, v in (("all", s["all"]), *s["tiers"].items())}
    for k in miss:
        miss[k].insert(1, ["One number, found afterwards", second["miss"][k]["one"], False])
    now = {f["line"]: f for f in s["forecasts"]}
    said = {p["line"]: next((g for g in p["all"] if g["year"] == 2027), None) for p in s["professionals"]}
    pros = [[p["name"], f"{p['years'][0]} to {p['years'][1]}", f"{p['miss']['survey']:.2f}", f"{p['miss']['luck']:.2f}", f"{p['miss']['mix']:.2f}", f"{p['miss']['stay']:.2f}", *((f"{said[p['line']]['survey']:.1f}", f"{said[p['line']]['luck']:.1f}") if said[p["line"]] else ("", ""))] for p in s["professionals"]]
    flat = [dict(l, past=[p[:4] for p in l["past"]]) for l in lines]     # the page draws one range for a year of the past, the app two
    data = dict(words=w["words"], limits=w["limits"], tierWords=w["tierWords"], first=w["first"], cards=w["cards"], big=w["big"], lines=flat, miss=miss, pros=pros, arrows=a["plain"]["tiers"] if a else None, judged=w.get("judged", []), inside=[[int(y), v] for y, v in second["inside_by_year"].items()])
    open(out, "w", encoding="utf-8").write("window.YEAR = " + json.dumps(data, ensure_ascii=False, separators=(",", ":")) + ";\n")
    print(len(lines), "lines,", round(os.path.getsize(out) / 1000), "kB")
    if app:
        by = {l["id"]: l for l in lines}
        link = {l["id"]: l["url"] for n in ("matter", "life", "us", "world") for l in json.load(open(os.path.join(here, "data", n + ".json")))["series"]}
        show = [dict({k: by[i][k] for k in ("id", "unit", "tier", "kind", "source", "before", "beforeYear", "middle", "fifty", "eighty", "past")}, name=name, full=by[i]["name"], url=link[i], say=say,
                     years=[p for p in by[i]["years"] if p[0] >= 1978]) for i, name, say in w["show"]]
        # for the year to come: how much nearer the rule came than the two plain guesses, by the mean miss over all lines
        m = s["all"]["miss"]
        assert m["luck"] < m["stay"] and m["luck"] < m["usual"], "the rule no longer beats the plain guesses: word appMissed anew"
        missed = w["appMissed"].format(**{k: round(100 * (1 - m["luck"] / m[k])) for k in ("stay", "usual")})
        json.dump(dict(made=s.get("made", ""), score=w["score"], missed=missed, first=w["appFirst"], events=w.get("events", {}), lines=show), open(app, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
        print(len(show), "lines for the app,", round(os.path.getsize(app) / 1000), "kB")


if __name__ == "__main__":
    main()
