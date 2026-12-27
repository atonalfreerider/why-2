"""Makes cases/data/chips.json: transistors per microprocessor by year, as Our World in Data passes on K. Rupp's table."""
import csv
import io
import json
import pathlib

import requests

URL = "https://ourworldindata.org/grapher/transistors-per-microprocessor.csv?v=1&csvType=full"
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/chips/owid.csv"
OUT = pathlib.Path(__file__).resolve().parents[1] / "data/chips.json"

if not RAW.exists():
    RAW.parent.mkdir(parents=True, exist_ok=True)
    RAW.write_bytes(requests.get(URL, headers={"User-Agent": "research-client"}, timeout=90).content)
rows = [[int(r["Year"]), round(float(r["Transistors per microprocessor"]))] for r in csv.DictReader(io.StringIO(RAW.read_text(encoding="utf-8")))]
OUT.write_text(json.dumps(sorted(rows), separators=(",", ":")) + "\n", encoding="utf-8")
print(len(rows), "years")
