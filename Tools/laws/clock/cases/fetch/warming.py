"""Warmth of the Earth (NASA GISTEMP v4) and carbon dioxide (Law Dome ice to 1958, Mauna Loa from 1959), one number a year."""
import json
import pathlib
import time

import requests

HERE = pathlib.Path(__file__).resolve().parent
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/warming"
WARM = "https://data.giss.nasa.gov/gistemp/tabledata_v4/GLB.Ts+dSST.csv"
ICE = "https://www.ncei.noaa.gov/pub/data/paleo/icecore/antarctica/law/law2006.txt"
AIR = "https://gml.noaa.gov/webdata/ccgg/trends/co2/co2_annmean_mlo.txt"


def get(url, name):
    f = RAW / name
    if not f.exists():
        for i in range(5):
            try:
                r = requests.get(url, timeout=120)
                r.raise_for_status()
                break
            except requests.RequestException:
                if i == 4:
                    raise
                time.sleep(5)
        f.write_bytes(r.content)
    return f.read_text(encoding="latin-1").splitlines()


RAW.mkdir(parents=True, exist_ok=True)
warm = []
for line in get(WARM, "gistemp.csv"):
    c = line.split(",")
    if c[0].isdigit() and c[13] != "***":
        warm.append([int(c[0]), float(c[13])])
gas, inside = {}, False
for line in get(ICE, "law2006.txt"):
    if line.startswith("YearAD") and "CO2spl" in line:
        inside = True
        continue
    if inside:
        c = line.split()                             # CH4: year, spline, growth, sometimes NOAA04; then CO2: year, spline, ...
        try:                                          # the CO2 columns begin where the year stands again
            i = next(i for i in (3, 4) if float(c[i]) == float(c[0]))
            y, v = int(float(c[i])), float(c[i + 1])
        except (ValueError, IndexError, StopIteration):
            continue
        if 1850 <= y <= 1958:
            gas[y] = v
for line in get(AIR, "co2_mlo.txt"):
    c = line.split()
    if c and c[0].isdigit():
        gas[int(c[0])] = float(c[1])
(HERE.parent / "data/warming.json").write_text(json.dumps(dict(warm=warm, co2=sorted(gas.items())), separators=(",", ":")))
print(warm[0], warm[-1], len(gas), [(y, gas.get(y)) for y in (1850, 1900, 1958, 1959, 2000, 2025)])
