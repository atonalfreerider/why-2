"""Boix, Miller and Rosato, democracy 0/1 by country and year (version 4.0, 1800 to 2020), into spells with the income of Maddison 2023.

Run cases/fetch/incomes.py first. The authors state no licence, so the extract stays in the cache.
"""
import csv
import io
import json
import pathlib

import requests

URL = "https://drive.google.com/uc?export=download&id=1P9fBqJejGktGLlRMSDgTkjyKMnVFcXac"    # "Excel" (a CSV) on sites.google.com/site/mkmtwo/data
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/democracies/bmr4.csv"
OUT = RAW.parent / "extract.json"
INCOMES = pathlib.Path(__file__).resolve().parent.parent / "data/incomes.json"
NAMES = {"ROM": "ROU", "SWD": "SWE"}                                                         # letters of the file -> letters of Maddison
BY_NUMBER = {"260": "DEU", "345": "YUG", "347": "SRB", "342": "SRB", "348": "MNE"}           # by COW number, where the letters are missing or differ
GOES_ON = {"260": "255", "315": "316", "347": "342"}                                         # West Germany, Czechoslovakia, the last Yugoslavia

if __name__ == "__main__":
    if not RAW.exists():
        RAW.parent.mkdir(parents=True, exist_ok=True)
        RAW.write_bytes(requests.get(URL, timeout=200).content)
    dem, code = {}, {}
    for r in csv.DictReader(io.StringIO(RAW.read_text(encoding="utf-8", errors="replace"))):
        c, y = r["ccode"], int(r["year"])
        code[c] = BY_NUMBER.get(c, NAMES.get(r["abbreviation"], r["abbreviation"]))
        if r["democracy"] == "1":
            dem.setdefault(c, set()).add(y)
    spells = []                                                                              # [number, first year, last year]
    for c, years in dem.items():
        for y in sorted(years):
            if spells and spells[-1][0] == c and y == spells[-1][2] + 1:
                spells[-1][2] = y
            else:
                spells.append([c, y, y])
    for old, new in GOES_ON.items():                                                         # one spell where the state goes on under another number
        for a in [s for s in spells if s[0] == old]:
            for b in [s for s in spells if s[0] == new and a[1] < s[1] <= a[2] + 1]:
                b[1] = a[1]
                b.append(old)
                spells.remove(a)
                break
    income = json.loads(INCOMES.read_text())
    units = []
    for s in spells:
        c, first, last = s[:3]
        series = dict(income.get(code[c], []))
        for old in s[3:]:                                                                    # before the change of number, the income of the old state
            series.update({y: x for y, x in income.get(code[old], []) if y < 1991})
        years = [y for y in sorted(series) if y >= 1800]
        units.append(dict(id=f"{c}-{first}", start=first, end=None if last == 2020 else last + 1,
                          income=[[y, series[y]] for y in years], democratic=[[y, 1] for y in range(first, last + 1)]))
    OUT.write_text(json.dumps(units, separators=(",", ":")), encoding="utf-8")
    print(len(units), "spells,", sum(u["end"] is None for u in units), "still there in 2020,", sum(not u["income"] for u in units), "without income")
