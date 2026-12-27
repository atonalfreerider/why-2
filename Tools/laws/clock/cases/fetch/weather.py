"""Daily mean warmth, (highest + lowest) / 2, at twelve places, 1960 to January 2025. NOAA GHCN-Daily, and for De Bilt KNMI itself.

The places: at least 90 of 100 days of 1960 to 2024 there, without the values that GHCN has from ECA&D (those may not be passed on); where a continent
has no such place, the fullest one; Moscow and Irkutsk (83 of 100) besides. Values that failed a quality check are left out.
East London (SF000068858) has more days than Kimberley, but from July 2001 on GHCN gives it the numbers of Gough Island, 6 K colder.
"""
import datetime as dt
import io
import json
import pathlib
import zipfile

import requests

HERE = pathlib.Path(__file__).resolve().parent
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/weather"
GHCN = "https://www.ncei.noaa.gov/pub/data/ghcn/daily/all/{}.dly"
KNMI = "https://cdn.knmi.nl/knmi/map/page/klimatologie/gegevens/daggegevens/etmgeg_260.zip"
TOWNS = {"New York": "USW00094728", "San Francisco": "USW00023234", "Estevan": "CAN04012400", "Trelew": "AR000087828", "De Bilt": None,
         "Moscow": "RSM00027612", "Balkhash": "KZ000035796", "Irkutsk": "RSM00030710", "Kimberley": "SF000068438", "Darwin": "ASN00014015",
         "Sydney": "ASN00066062", "South Orkneys": "AYM00088968"}
FIRST, LAST = dt.date(1960, 1, 1), dt.date(2025, 1, 31)


def get(url, name):
    f = RAW / name
    if not f.exists():
        r = requests.get(url, timeout=300)
        r.raise_for_status()
        f.write_bytes(r.content)
    return f.read_bytes()


def ghcn(code):
    days = {}
    for line in get(GHCN.format(code), code + ".dly").decode("ascii").splitlines():
        y, m, what = int(line[11:15]), int(line[15:17]), line[17:21]
        if what not in ("TMAX", "TMIN") or y < FIRST.year:
            continue
        for d in range(31):
            c = line[21 + 8 * d:29 + 8 * d]
            if int(c[:5]) != -9999 and c[6] == " " and c[7] != "E":
                days.setdefault(dt.date(y, m, d + 1), {})[what] = int(c[:5])
    return {d: (v["TMAX"] + v["TMIN"]) / 2 for d, v in days.items() if len(v) == 2}


def knmi():
    text = zipfile.ZipFile(io.BytesIO(get(KNMI, "knmi260.zip"))).read("etmgeg_260.txt").decode("latin-1").splitlines()
    head = next(i for i, line in enumerate(text) if line.startswith("# STN"))
    names = [c.strip() for c in text[head].lstrip("# ").split(",")]
    out = {}
    for line in text[head + 1:]:
        c = [x.strip() for x in line.split(",")]
        if len(c) != len(names):
            continue
        row = dict(zip(names, c))
        if row["TX"] and row["TN"]:
            d = dt.datetime.strptime(row["YYYYMMDD"], "%Y%m%d").date()
            out[d] = (int(row["TX"]) + int(row["TN"])) / 2
    return out


RAW.mkdir(parents=True, exist_ok=True)
span = [FIRST + dt.timedelta(days=i) for i in range((LAST - FIRST).days + 1)]
out = {}
for name, code in TOWNS.items():
    have = ghcn(code) if code else knmi()
    # in tenths of a degree C, halves kept as .5
    out[name] = [have.get(d) for d in span]
    out[name] = [None if v is None else (int(v) if v == int(v) else v) for v in out[name]]
    print(name, code, round(sum(v is not None for v in out[name]) / len(span), 3))
(HERE.parent / "data/weather.json").write_text(json.dumps(dict(first=str(FIRST), tenths=out), separators=(",", ":")))
