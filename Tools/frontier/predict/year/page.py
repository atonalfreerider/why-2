"""Turns scores.json and arrows.json into Docs/theory/year/data.js, which the page beside it reads. The words that depend on the results stand in words.json.

    python3 page.py
"""
import json, os

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "..", "..", "Docs", "theory", "year", "data.js")


def main(here=HERE, out=OUT):
    s = json.load(open(os.path.join(here, "scores.json")))
    w = json.load(open(os.path.join(here, "words.json")))
    a = json.load(open(os.path.join(here, "arrows.json"))) if os.path.exists(os.path.join(here, "arrows.json")) else None
    source = {l["id"]: (l["source"], l["url"]) for n in ("matter", "life", "us", "world") for l in json.load(open(os.path.join(here, "data", n + ".json")))["series"]}
    lines = [dict(id=f["line"], name=f["name"], unit=f["unit"], tier=f["tier"], kind=f["kind"], source=source[f["line"]][0], before=f["before"], beforeYear=f["before_year"], middle=f["middle"], fifty=f["fifty"], eighty=f["eighty"], miss=f["miss"], by=f["by"],
                  years=[[int(y), v] for y, v in f["years"].items() if int(y) >= 1970], past=[[int(y), *v] for y, v in f["past"].items()]) for f in s["forecasts"]]
    lines.sort(key=lambda l: ({"matter": 0, "life": 1, "mind": 2}[l["tier"]], l["name"]))
    names = dict(luck="Ours: part luck", picked="Best simple guess so far", stay="Nothing changes", usual="Usual pace goes on", half="Half the last pace", last="Last pace goes on")
    miss = {k: [[names[m], v["miss"][m], m == "luck"] for m in names] for k, v in (("all", s["all"]), *s["tiers"].items())}
    now = {f["line"]: f for f in s["forecasts"]}
    said = {p["line"]: next((g for g in p["all"] if g["year"] == 2027), None) for p in s["professionals"]}
    pros = [[p["name"], f"{p['years'][0]} to {p['years'][1]}", f"{p['miss']['survey']:.2f}", f"{p['miss']['luck']:.2f}", f"{p['miss']['mix']:.2f}", f"{p['miss']['stay']:.2f}", *((f"{said[p['line']]['survey']:.1f}", f"{said[p['line']]['luck']:.1f}") if said[p["line"]] else ("", ""))] for p in s["professionals"]]
    data = dict(words=w["words"], limits=w["limits"], tierWords=w["tierWords"], first=w["first"], cards=w["cards"], big=w["big"], lines=lines, miss=miss, pros=pros, arrows=a["plain"]["tiers"] if a else None)
    open(out, "w", encoding="utf-8").write("window.YEAR = " + json.dumps(data, ensure_ascii=False, separators=(",", ":")) + ";\n")
    print(len(lines), "lines,", round(os.path.getsize(out) / 1000), "kB")


if __name__ == "__main__":
    main()
