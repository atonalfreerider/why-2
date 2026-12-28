"""Brings the checked lines into data/, and only what may be copied.

    python3 Tools/laws/now/collect.py

Reads what was gathered and checked by order R28 (P1 to P4.json) and two open files with prices, all kept in ~/.cache/why2-laws/now28 (NOW28 names another place):
the World Bank's monthly prices of raw materials (CC BY 4.0) and the S&P 500 by the month after Robert Shiller (public domain, PDDL), which take the place of the
same prices from a page whose terms forbid copying. Where there is no open history, only two single facts are kept here: the newest value and that of a year before.
The whole history then stays on the computer that made the forecasts (closed.json) and can be read at the address given.
"""
import csv
import json
import os
import pathlib
import re
import xml.etree.ElementTree as ET
import zipfile

HERE = pathlib.Path(__file__).resolve().parent
FROM = pathlib.Path(os.environ.get("NOW28", pathlib.Path.home() / ".cache/why2-laws/now28"))
SHUT = {"bitcoin": "P4", "sox-close": "P2"}                # no open history: two facts here
CLOSE = {"ust10": ("P4", "2026-12-24", 5.04, 20)}                       # a price said to stay where it is today ends with its last close, like the others (id: pack, day, close, source)
RELEASED = {"hle": ("Gemini 4 Carbon", "2026-11-10"), "hle-diamond": ("Gemini 4 Carbon", "2026-11-10")}      # a model counts from the day on which it was open to everybody, not to chosen users
GONE = {"nvda-share": "P2", "sp500-close": "P2", "dxy": "P4", "brent": "P4", "usgas": "P4", "copper": "P4", "gold": "P4", "food_world": "P4", "gas_eu": "P4", "lng_asia": "P4", "lithium": "P4"}
WORLD = "https://www.worldbank.org/en/research/commodity-markets"
# column in the World Bank's sheet of prices: (id, name, unit, factor from the unit of the newest close to that of the sheet)
OPEN = {"Crude oil, Brent": ("brent", "Brent crude, average of the month; the newest value is a close", "USD a barrel", 1.0),
        "Natural gas, US": ("usgas", "US natural gas (Henry Hub), average of the month; the newest value is a close", "USD/MMBtu", 1.0),
        "Natural gas, Europe": ("gas_eu", "European natural gas, average of the month", "USD/MMBtu", None),
        "Copper": ("copper", "Copper (London), average of the month; the newest value is a close in New York", "USD a tonne", 2204.623),
        "Gold": ("gold", "Gold, average of the month; the newest value is a close", "USD an ounce", 1.0)}


def cells(book, n, words):
    """One sheet of an .xlsx as {row: {column: text}}."""
    ns = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
    rows = {}
    for c in ET.fromstring(book.read(f"xl/worksheets/sheet{n}.xml")).iter(ns + "c"):
        v = c.find(ns + "v")
        if v is not None:
            col, row = re.match(r"([A-Z]+)(\d+)", c.get("r")).groups()
            rows.setdefault(int(row), {})[col] = words[int(v.text)] if c.get("t") == "s" else v.text
    return rows


def month_end(y, m):
    return f"{y}-{m:02d}-{[31, 29 if y % 4 == 0 else 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31][m - 1]}"


def world(newest):
    ns = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
    with zipfile.ZipFile(FROM / "open/cmo.xlsx") as z:
        if sum(i.file_size for i in z.infolist()) > 80e6:
            raise SystemExit("cmo.xlsx is larger than it should be")
        words = ["".join(t.text or "" for t in s.iter(ns + "t")) for s in ET.fromstring(z.read("xl/sharedStrings.xml")).findall(ns + "si")]
        names = [s.get("name") for s in ET.fromstring(z.read("xl/workbook.xml")).iter(ns + "sheet")]
        prices, indices = cells(z, names.index("Monthly Prices") + 1, words), cells(z, names.index("Monthly Indices") + 1, words)
    head = next(r for r in prices.values() if "Crude oil, Brent" in [v.strip() for v in r.values()])
    where = {v.strip(): c for c, v in head.items()}
    food = next(c for r in indices.values() for c, v in r.items() if v.strip().rstrip("* ") == "Food")
    lines = []
    for name, (id, full, unit, factor) in OPEN.items():
        lines.append({"id": id, "name": full, "what": name + ", from the World Bank's monthly list", "unit": unit, "freq": "month", "points": pull(prices, where[name]), "next": "about the second working day of each month"})
        if factor:
            p = newest[id]
            lines[-1]["points"].append({"d": p["d"], "known": p["d"], "v": round(p["v"] * factor, 4), "basis": "reported", "src": 1})
    lines.append({"id": "food_world", "name": "Food prices at world markets, index of the World Bank", "what": "Food, monthly index", "unit": "2010 = 100", "freq": "month", "points": pull(indices, food), "next": "as above"})
    return lines


def pull(rows, col):
    out = []
    for r in rows.values():
        if (m := re.fullmatch(r"(\d{4})M(\d\d)", str(r.get("A", "")))) and int(m[1]) >= 2022 and re.fullmatch(r"-?[\d.]+(E-?\d+)?", str(r.get(col, ""))):
            y, k = int(m[1]), int(m[2])
            out.append({"d": month_end(y, k), "known": f"{y + (k == 12)}-{k % 12 + 1:02d}-04", "v": round(float(r[col]), 4), "basis": "reported", "src": 0})
    return out


def shares(newest):
    with open(FROM / "open/sp500.csv", encoding="utf-8") as f:
        rows = [(r["Date"], float(r["SP500"])) for r in csv.DictReader(f) if r["SP500"] and r["Date"] >= "2022"]
    pts = []
    for d, v in rows[:-1]:                                 # the last row there is the close of a single day
        y, m = int(d[:4]), int(d[5:7])
        pts.append({"d": month_end(y, m), "known": month_end(y, m), "v": round(v, 1), "basis": "measured", "src": 2})
    pts.append({"d": newest["d"], "known": newest["d"], "v": newest["v"], "basis": "reported", "src": 3})
    return {"id": "sp500-close", "name": "S&P 500, average of the month; the newest value is a close", "what": "Average of the daily closes of each month (Robert Shiller's list); then the close of the day named", "unit": "points", "freq": "month", "points": pts, "next": "every day"}


def main():
    packs = {n: json.loads((FROM / f"{n}.json").read_text(encoding="utf-8")) for n in ("P1", "P2", "P3", "P4")}
    line = lambda pack, id: next(x for x in packs[pack]["lines"] if x["id"] == id)
    last = lambda x: max(x["points"], key=lambda p: p["d"])
    newest = {i: last(line("P4", i)) for i in ("brent", "usgas", "copper", "gold")}
    at_home = {i: line(n, i)["points"] for i, n in SHUT.items()}
    five = {"package": "P5", "read": "2026-12-28", "lines": world(newest) + [shares(last(line("P2", "sp500-close")))], "events": [], "priced": [], "not_found": [],
            "sources": [{"name": "World Bank Commodity Price Data (The Pink Sheet), monthly prices, 2 December 2026", "url": WORLD, "licence": "CC BY 4.0"},
                        {"name": "Front-month future, close of 24 December 2026 (Yahoo Finance)", "url": "https://finance.yahoo.com/commodities/", "licence": "a single fact"},
                        {"name": "S&P 500 by the month, after Robert Shiller", "url": "https://datahub.io/core/s-and-p-500", "licence": "ODC-PDDL-1.0"},
                        {"name": "S&P 500, close of 24 December 2026 (Investing.com)", "url": "https://www.investing.com/indices/us-spx-500-historical-data", "licence": "a single fact"}]}
    for i, n in SHUT.items():
        x = line(n, i)
        end = last(x)
        before = min(x["points"], key=lambda p: abs((int(p["d"][:4]) - int(end["d"][:4]) + 1) * 12 + int(p["d"][5:7]) - int(end["d"][5:7])))
        x["points"], x["closed"] = [before, end], "no open history: two single facts are kept here, the rest can be read at the address"
    for i, (n, d, v, src) in CLOSE.items():
        x = line(n, i)
        x["points"] = [p for p in x["points"] if p["d"] != d] + [{"d": d, "known": d, "v": v, "basis": "reported", "src": src}]
        x["name"] += ", average of the month; the newest value is a close"
    for i, (model, d) in RELEASED.items():
        for p in line("P1", i)["points"]:
            if p.get("of") == model:
                p["d"] = d
    for n, pack in packs.items():
        pack["lines"] = [x for x in pack["lines"] if GONE.get(x["id"]) != n]
    (FROM / "closed.json").write_text(json.dumps(at_home), encoding="utf-8")
    (HERE / "data").mkdir(exist_ok=True)
    for n, pack in {**packs, "P5": five}.items():
        text = json.dumps(pack, ensure_ascii=False, indent=None, separators=(",", ":"))
        text = re.sub(r'(?<=[}\]]),(?=\{"id")', ",\n", text)   # one line of the file for each line
        (HERE / f"data/{n}.json").write_text(text + "\n", encoding="utf-8")
        print(n, len(pack["lines"]), "lines,", sum(len(x["points"]) for x in pack["lines"]), "points,", len(text) // 1000, "thousand characters")


if __name__ == "__main__":
    main()
