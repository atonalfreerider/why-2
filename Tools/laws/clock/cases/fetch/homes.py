"""Makes cases/data/homes.json: share of US households with each thing of Our World in Data's table."""
import csv
import io
import json
import pathlib

import requests

URL = "https://ourworldindata.org/grapher/technology-adoption-by-households-in-the-united-states.csv?v=1&csvType=full&useColumnShortNames=false"
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/homes/owid.csv"
OUT = pathlib.Path(__file__).resolve().parents[1] / "data/homes.json"

if not RAW.exists():
    RAW.parent.mkdir(parents=True, exist_ok=True)
    RAW.write_bytes(requests.get(URL, headers={"User-Agent": "research-client"}, timeout=90).content)
things = {}
for row in csv.reader(io.StringIO(RAW.read_text(encoding="utf-8"))):
    if row[0] != "Entity":
        things.setdefault(row[0], []).append([int(row[1]), round(float(row[2]), 2)])
OUT.write_text(json.dumps({k: sorted(v) for k, v in sorted(things.items())}, separators=(",", ":")) + "\n", encoding="utf-8")
print(len(things), "things")
