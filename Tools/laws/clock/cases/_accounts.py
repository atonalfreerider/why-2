"""Our own yearly accounts (Tools/frontier/predict/laws/data), for the cases firms and margins. Read in data() only, never while a law speaks."""
import csv
import gzip
import pathlib
import random

FILE = pathlib.Path(__file__).resolve().parents[3] / "frontier/predict/laws/data/firms-accounts.csv.gz"
CLOCKS = [2012, 2014, 2016, 2018, 2020]


def read(column):
    """{firm: {year: figure}} for one column, thousands of dollars."""
    out = {}
    with gzip.open(FILE, "rt", encoding="utf-8", newline="") as f:
        for row in csv.DictReader(f):
            if row[column]:
                out.setdefault(row["firm"], {})[int(row["year"])] = float(row[column])
    return out


def four_years(years, clock):
    return all(clock - k in years for k in range(4))


def drawn():
    """800 firms with sales in four years up to some clock, drawn once. Returns (their numbers, the sales of all firms)."""
    sales = {firm: {y: x for y, x in v.items() if x > 0} for firm, v in read("sales").items()}
    there = sorted((f for f, v in sales.items() if any(four_years(v, c) for c in CLOCKS)), key=int)
    return random.Random(2712).sample(there, 800), sales


SOURCE = dict(what="yearly accounts of firms that file in the USA, 2007 to 2025 (Tools/frontier/predict/laws/data/firms-accounts.csv.gz)",
              source="US Securities and Exchange Commission, data.sec.gov XBRL frames, read 21 December 2026",
              url="https://data.sec.gov/api/xbrl/frames/", licence="public data of a US office; may be used freely", read="2026-12-27")
