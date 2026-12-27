"""Hourly heights at San Francisco (NOAA CO-OPS 9414290): the first two years of the record, and the hours that are asked for later."""
import datetime as dt
import json
import pathlib

import requests

HERE = pathlib.Path(__file__).resolve().parent
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/tides"
URL = ("https://api.tidesandcurrents.noaa.gov/api/prod/datagetter?station=9414290&product=hourly_height&datum=MSL&units=metric&time_zone=gmt&format=csv"
       "&begin_date={y}0101&end_date={y}1231")
ZERO = dt.datetime(1900, 1, 1)


def year(y):
    f = RAW / f"h{y}.csv"
    if not f.exists():
        r = requests.get(URL.format(y=y), timeout=120)
        r.raise_for_status()
        f.write_text(r.text)
    out = {}
    for row in f.read_text().splitlines()[1:]:
        p = row.split(",")
        if len(p) > 1 and p[1]:
            out[int((dt.datetime.strptime(p[0], "%Y-%m-%d %H:%M") - ZERO).total_seconds() // 3600)] = float(p[1])
    return out


RAW.mkdir(parents=True, exist_ok=True)
hours = year(1898)
first = min(hours)                                   # the record starts here
hours.update(year(1899))
hours.update(year(1900))
keep = {h: v for h, v in hours.items() if h <= first + 2 * 8760}
# 24 clocks, 365 hours apart, through the second year, and the five distances of the plan; one hour on each side so that a rounded moment is found
want = {first + 8760 + 365 * i + 24 * a + d for i in range(24) for a in (30, 365, 3650, 18262, 36524) for d in (-1, 0, 1)}
for y in sorted({(ZERO + dt.timedelta(hours=h)).year for h in want}):
    hours.update(year(y))
keep.update({h: hours[h] for h in want if h in hours})
rows = sorted(keep.items())
out = dict(first=first, hours=[h for h, _ in rows], mm=[round(v * 1000) for _, v in rows])
(HERE.parent / "data/tides.json").write_text(json.dumps(out, separators=(",", ":")))
print(len(rows), "hours, first", ZERO + dt.timedelta(hours=first), "missing of the wanted", len(want - set(keep)))
