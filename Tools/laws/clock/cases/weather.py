"""Twelve towns: the daily mean warmth, and two laws that know the 30 years before the clock."""
import datetime as dt
import json
import pathlib
import random

import numpy as np

import fits
from clock import law

SOURCES = [dict(what="highest and lowest warmth of each day at eleven places", source="NOAA NCEI, GHCN-Daily (Menne et al. 2012)",
                url="https://www.ncei.noaa.gov/pub/data/ghcn/daily/all/", licence="CC0 1.0, so NOAA gives out this collection "
                "(registry.opendata.aws/noaa-ghcn); values from ECA&D, which may not be passed on, are left out",
                read="2026-12-27"),
           dict(what="highest and lowest warmth of each day at De Bilt (station 260)", source="KNMI, daily values",
                url="https://cdn.knmi.nl/knmi/map/page/klimatologie/gegevens/daggegevens/etmgeg_260.zip", licence="CC BY 4.0", read="2026-12-27")]
CHANGES = [dict(what="a day's mean is (highest + lowest) / 2", why="most stations have no mean of their own for the whole time", seen_score=False),
           dict(what="De Bilt from KNMI, no other station's ECA&D values; a station has at least 90 of 100 days of 1960 to 2024, or is the fullest of its "
                     "continent (Trelew, South Orkneys, 81 to 83); Moscow and Irkutsk (83) stand beside De Bilt and Balkhash",
                why="the plan names no towns; in GHCN most of Europe comes from ECA&D, which forbids passing on", seen_score=False),
           dict(what="Kimberley instead of East London, which was the African town at first",
                why="a fault in the source, found by the second reader: from July 2001 on GHCN-Daily gives East London the numbers of Gough Island in the "
                    "South Atlantic (every daily mean of 2003 and 2010 is the same), 6 K colder; its later clocks stood in one place and remembered another. "
                    "Kimberley is the next town of the African mainland with 90 of 100 days. fades-back went from 0.84 to 0.81, the usual for the date from "
                    "0.94 to 0.90; who won did not change", seen_score=True),
           dict(what="the usual for a date is the mean of the days within seven days of it in the 30 years up to the clock; the share that stays from one day "
                     "to the next is the slope through pairs of neighbouring days of those 30 years (fits.straight)",
                why="the plan leaves the sum open", seen_score=False)]

NOTE = ("No comparison with a great computing centre was made. Four stations have only 81 to 83 of 100 days, so 204 of 3,360 forecasts have no truth and "
        "Moscow has no clock after April 2013. The days themselves were on average 0.4 °C warmer than the usual of the 30 years before. The program does not "
        "peek at this case; nonsense put after each of the 480 clocks changed no forecast.")

HERE = pathlib.Path(__file__).resolve().parent
YEAR = 365.2425


def day(d):
    return (d - dt.date(1900, 1, 1)).days


def data():
    d = json.loads((HERE / "data/weather.json").read_text())
    t0 = day(dt.date.fromisoformat(d["first"]))
    return {name: [(float(t0 + i), v / 10) for i, v in enumerate(row) if v is not None] for name, row in d["tenths"].items()}


def runs(lines, plan):
    rng = random.Random(2712)
    a, b = day(dt.date(1990, 1, 1)), day(dt.date(2024, 12, 31))
    return [(name, c) for name, p in lines.items() for c in sorted(rng.sample([t for t, _ in p if a <= t <= b], 40))]


_known = {}


def learned(known):
    """(the usual for each day of the year, the share of today's distance that is left a day later), from the 30 years up to the clock."""
    k = (known.name, known.clock)
    if k not in _known:
        p = [(t, x) for t, x in known.main if t > known.clock - 30 * YEAR]
        t, x = np.array([a for a, _ in p]), np.array([b for _, b in p])
        of = (np.mod(t, YEAR)).astype(int)                                           # 0 ... 365
        total, many = np.bincount(of, x, 366), np.bincount(of, minlength=366).astype(float)
        usual = sum(np.roll(total, i) for i in range(-7, 8)) / sum(np.roll(many, i) for i in range(-7, 8))
        off = x - usual[of]
        next_day = np.diff(t) == 1
        share = fits.straight(off[:-1][next_day], off[1:][next_day])[1]
        _known[k] = usual, float(share)
    return _known[k]


def usual_of(usual, t):
    return float(usual[int(np.mod(t, YEAR))])


@law("usual-for-the-date")
def usual_for_the_date(known, to):
    return usual_of(learned(known)[0], to)


@law("fades-back")
def fades_back(known, to):
    usual, share = learned(known)
    return usual_of(usual, to) + (known.now - usual_of(usual, known.clock)) * share ** (to - known.clock)
