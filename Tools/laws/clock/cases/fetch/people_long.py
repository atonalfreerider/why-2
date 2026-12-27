"""World population from Our World in Data (HYDE, Gapminder, UN), at the steps of HYDE: centuries to 1700, then decades."""
import json
import pathlib
import urllib.request

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/people-long"
OUT = pathlib.Path(pathlib.Path(__file__).resolve().parents[1] / "data/people-long.json")


def get(name, url):
    """The file as it came, fetched once."""
    RAW.mkdir(parents=True, exist_ok=True)
    if not (RAW / name).exists():
        with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "generic-client"}), timeout=120) as r:
            (RAW / name).write_bytes(r.read())
    return RAW / name


import csv

world = {int(r["Year"]): float(r["Population"]) / 1e6 for r in
         csv.DictReader(open(get("population.csv", "https://ourworldindata.org/grapher/population.csv?v=1&csvType=full"), encoding="utf-8"))
         if r["Entity"] == "World"}
years = list(range(0, 1700, 100)) + list(range(1700, 2021, 10))
OUT.parent.mkdir(exist_ok=True)
OUT.write_text(json.dumps([[y, round(world[y], 1)] for y in years], separators=(",", ":")), encoding="utf-8")
