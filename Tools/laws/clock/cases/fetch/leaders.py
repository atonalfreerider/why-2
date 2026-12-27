"""Archigos 4.1 (Goemans, Gleditsch, Chiozza): one row for each spell in office, 1875 to 2015, with the democracy code of Boix, Miller and Rosato.

No names are kept: a spell is a number, its two days, the day of birth and the code of the state. No licence is stated, so the extract stays in the cache.
Run cases/fetch/democracies.py first (for its raw file).
"""
import csv
import datetime
import io
import json
import pathlib
import struct

import requests

URL = "https://www.rochester.edu/college/faculty/hgoemans/Archigos_4.1_stata14.dta"
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/leaders/Archigos_4.1_stata14.dta"
OUT = RAW.parent / "extract.json"
BMR = RAW.parent.parent / "democracies/bmr4.csv"
# The two books number some states differently. Number in Archigos: (first year, last year, number in the file of democracies)
OTHER = {260: (1991, 2020, 255), 300: (1800, 1918, 305), 340: (1800, 2020, 342), 341: (1800, 2020, 348), 345: (1992, 2006, 347), 347: (1800, 2020, 341),
         365: (1922, 1991, 364), 530: (1993, 2020, 529), 625: (2011, 2020, 624), 678: (1990, 2020, 679), 770: (1947, 1971, 769), 816: (1976, 2020, 818)}


def read_dta(path):
    """A Stata file of release 118 without long strings, as a list of dicts."""
    b = path.read_bytes()

    def at(tag):
        return b.index(b"<" + tag + b">") + len(tag) + 2
    k = struct.unpack_from("<H", b, at(b"K"))[0]
    n = struct.unpack_from("<Q", b, at(b"N"))[0]
    types = struct.unpack_from(f"<{k}H", b, at(b"variable_types"))
    i = at(b"varnames")
    names = [b[i + 129 * j:i + 129 * (j + 1)].split(b"\0")[0].decode() for j in range(k)]
    numbers = {65526: "<d", 65527: "<f", 65528: "<i", 65529: "<h", 65530: "<b"}
    p, rows = at(b"data"), []
    for _ in range(n):
        row = {}
        for name, t in zip(names, types):
            if t in numbers:
                row[name] = struct.unpack_from(numbers[t], b, p)[0]
                p += struct.calcsize(numbers[t])
            else:
                assert t <= 2045
                row[name] = b[p:p + t].split(b"\0")[0].decode("utf-8", "replace")
                p += t
        rows.append(row)
    return rows


def year(day):
    d = datetime.date.fromisoformat(day)
    first = datetime.date(d.year, 1, 1)
    return round(d.year + (d - first).days / (datetime.date(d.year + 1, 1, 1) - first).days, 4)


def number(c, y):
    """The number under which the file of democracies holds, in the year y, the state that is c in Archigos."""
    first, last, other = OTHER.get(c, (1, 0, c))
    return other if first <= y <= last else c


def birthday(r):
    """The day of birth, as a year with its fraction; the middle of the year where only the year is known."""
    if not 1700 < r["yrborn"] < 2010:
        return None
    exact = len(r["borndate"]) == 10 and r["borndate"].startswith(str(r["yrborn"]))
    return year(r["borndate"]) if exact else r["yrborn"] + 0.5


if __name__ == "__main__":
    if not RAW.exists():
        RAW.parent.mkdir(parents=True, exist_ok=True)
        RAW.write_bytes(requests.get(URL, timeout=200).content)
    dem = {}                                                                                 # (COW number, year) -> 0 or 1, at the end of that year
    for r in csv.DictReader(io.StringIO(BMR.read_text(encoding="utf-8", errors="replace"))):
        if r["democracy"] in ("0", "1"):
            dem[int(r["ccode"]), int(r["year"])] = int(r["democracy"])
    units = []
    for i, r in enumerate(read_dta(RAW)):
        start, end = year(r["startdate"]), year(r["enddate"])
        still = r["exit"] == "Still in Office"
        code = {y: dem.get((number(int(r["ccode"]), y), y)) for y in range(int(start) - 2, int(end) + 1)}
        units.append(dict(id=i, start=start, end=None if still else max(end, start + 1 / 365), born=birthday(r),
                          democracy=[[y + 1, v] for y, v in code.items() if v is not None]))                                  # known from 1 January
    OUT.write_text(json.dumps(units, separators=(",", ":")), encoding="utf-8")
    print(len(units), "spells,", sum(u["end"] is None for u in units), "still in office,", sum(u["born"] is None for u in units), "without birth year,",
          sum(not u["democracy"] for u in units), "without a democracy code; last day", max(u["end"] or 0 for u in units))
