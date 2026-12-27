"""Wiser, Ribeck and Lenski 2013, the data on Zenodo (the copy of the Dryad package, which asks for a login now).

As in the authors' script for figure 2: first the mean of the replicates of each of the twelve lines at each generation, then the mean of the lines that
have a value at that generation (lines whose record stops early count as long as they have one).
"""
import csv
import io
import json
import pathlib
import statistics

import requests

URL = "https://zenodo.org/records/4983175/files/Concatenated.LTEE.data.all.csv?download=1"

raw = pathlib.Path.home() / ".cache/why2-laws/raw/bacteria"
raw.mkdir(parents=True, exist_ok=True)
f = raw / "Concatenated.LTEE.data.all.csv"
if not f.exists():
    f.write_bytes(requests.get(URL, timeout=120).content)
by = {}
for r in csv.DictReader(io.StringIO(f.read_text())):
    if r["Fitness"] not in ("", "NA"):
        by.setdefault(int(r["Generation"]), {}).setdefault(r["Population"], []).append(float(r["Fitness"]))
main = [[g, round(statistics.mean(statistics.mean(v) for v in by[g].values()), 5)] for g in sorted(by)]
out = pathlib.Path(__file__).resolve().parent.parent / "data" / "bacteria.json"
out.write_text(json.dumps(dict(main=main, lines=[len(by[g]) for g in sorted(by)])) + "\n")
