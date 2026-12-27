"""Yearly mean sunspot number, version 2, from SILSO (Royal Observatory of Belgium), CC BY-NC 4.0: it stays outside the repository."""
import json
import pathlib

import requests

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/sunspots"
URL = "https://www.sidc.be/SILSO/DATA/SN_y_tot_V2.0.txt"

RAW.mkdir(parents=True, exist_ok=True)
f = RAW / "SN_y_tot_V2.0.txt"
if not f.exists():
    r = requests.get(URL, timeout=120)
    r.raise_for_status()
    f.write_text(r.text)
rows = [[int(float(p[0])), float(p[1])] for p in (line.split() for line in f.read_text().splitlines()) if p and float(p[1]) >= 0]
(RAW / "sunspots.json").write_text(json.dumps(rows, separators=(",", ":")))
print(len(rows), "years", rows[0], rows[-1])
