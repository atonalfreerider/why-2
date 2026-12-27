"""Makes cases/data/learning.json: {thing: [[year, price, all ever made by the end of that year], ...]}.

Performance Curve Database (Santa Fe Institute, CC BY 3.0), from a public copy of 29 August 2020, and Our World in Data for solar modules. The database's own
site gives each curve without a login (https://pcdb.santafe.edu/process_download.php?curve=<number>&typ=csv): compared on 27 December 2026, all points the
same. Kept: prices in money, a thing with at least 15 calendar years of price and amount; one series for each thing."""
import csv
import io
import json
import pathlib
import tarfile

import requests

URL = "https://codeload.github.com/noanabeshima/performance-curve-database/tar.gz/HEAD"
SOLAR = "https://ourworldindata.org/grapher/solar-pv-prices-vs-cumulative-capacity.csv?v=1&csvType=full"
HERE = pathlib.Path.home() / ".cache/why2-laws/raw/learning"
OUT = pathlib.Path(__file__).resolve().parents[1] / "data/learning.json"
NOT_MONEY = {"Automotive_(US)", "Corn_(US)", "Wheat_(US)", "Milk_(US)"}                  # fuel a mile, acres or cows for an amount
TWICE = {"Photovoltaics", "Photovoltaics_4", "Fotovoltaica",                             # solar modules: Our World in Data's line is longer
         "Aluminum", "Magnesium", "PolyethyleneLD"}                                       # the longer line of the same stuff is kept

HERE.mkdir(parents=True, exist_ok=True)
for name, url in (("pcdb.tar.gz", URL), ("solar-pv-prices-vs-cumulative-capacity.csv", SOLAR)):
    if not (HERE / name).exists():
        (HERE / name).write_bytes(requests.get(url, headers={"User-Agent": "research-client"}, timeout=120).content)

things = {}
with tarfile.open(HERE / "pcdb.tar.gz") as tar:
    for member in tar.getmembers():
        path = pathlib.PurePosixPath(member.name)
        if path.parent.name != "without-missing-variables" or path.suffix != ".json" or path.stem in NOT_MONEY | TWICE:
            continue
        line = []
        for row in json.load(tar.extractfile(member))[1:]:
            price, year, made, before = row[:4]
            if price and year and made and before is not None:           # "previous" is all made before that year
                if float(price) > 0:
                    line.append([round(float(year), 3), float(f"{float(price):.5g}"), float(f"{float(before or 0) + float(made):.6g}")])
        if len({int(p[0]) for p in line}) >= 15:
            things[path.stem] = sorted(line)
text = (HERE / "solar-pv-prices-vs-cumulative-capacity.csv").read_text(encoding="utf-8")
solar = [[int(r["Year"]), float(f"{float(r['Solar PV module cost']):.5g}"), float(f"{float(r['Cumulative installed solar PV capacity']):.6g}")]
         for r in csv.DictReader(io.StringIO(text)) if r["Solar PV module cost"] and r["Cumulative installed solar PV capacity"]]
things["Solar_modules"] = sorted(solar)
OUT.write_text(json.dumps(dict(sorted(things.items())), separators=(",", ":")) + "\n", encoding="utf-8")
print(len(things), "things:", ", ".join(f"{k} {int(v[0][0])}-{int(v[-1][0])}" for k, v in sorted(things.items())))
