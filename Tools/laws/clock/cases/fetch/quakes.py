"""Earthquakes of size 7 or more in each year from 1918 to 2025, counted by the USGS catalogue (ComCat)."""
import json
import pathlib

import requests

HERE = pathlib.Path(__file__).resolve().parent
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/quakes"
URL = "https://earthquake.usgs.gov/fdsnws/event/1/count"

RAW.mkdir(parents=True, exist_ok=True)
f = RAW / "counts.json"
have = json.loads(f.read_text()) if f.exists() else {}
for y in range(1918, 2026):
    if str(y) not in have:
        r = requests.get(URL, params=dict(format="text", starttime=f"{y}-01-01", endtime=f"{y + 1}-01-01", minmagnitude=7, eventtype="earthquake"), timeout=120)
        r.raise_for_status()
        have[str(y)] = int(r.text)
        f.write_text(json.dumps(have))
rows = [[y, have[str(y)]] for y in range(1918, 2026)]
(HERE.parent / "data/quakes.json").write_text(json.dumps(rows, separators=(",", ":")))
print(rows[:5], rows[-5:], sum(v for _, v in rows) / len(rows))
