"""Carlson's yeast, hour by hour: values read off a curve that he evened out over three like runs."""
import json
import pathlib

import fits
from clock import law

SOURCES = [dict(what="quantity of yeast, hours 0 to 18", source="Carlson 1913 as printed by Pearl 1925, The biology of population growth, table 4",
                url="https://archive.org/details/biologyofpopulat0000raym", licence="public domain (printed 1925); bare facts", read="2026-12-27"),
           dict(what="the same 19 figures in the original, with the hours and how they were made",
                source="Carlson 1913, Biochemische Zeitschrift 57, pages 321 to 326, table VIII",
                url="https://archive.org/details/sim_biochemische-zeitschrift-beitraege-zur-chemischen_1913_57", licence="bare facts from a paper's table",
                read="2026-12-27")]
CHANGES = []
NOTE = ("Not one flask and no raw counts: Carlson evened out three like runs (about 150 measurements) into one curve and read these values off it. So a "
        "point before the clock was smoothed together with points after it; the raw values are not printed. With noise of 5 or 10 in 100 put on the "
        "known points the limit still wins. Pearl's table calls the hours days. At hour 4 the ceiling looked for in the curve is 156 (it ended near "
        "662); from hour 6 on it lies between 538 and 728.")
_kept = {}


def data():
    return json.loads((pathlib.Path(__file__).parent / "data" / "yeast.json").read_text())


@law("doubling")
def doubling(known, to):
    key = ("doubling", known.name, known.clock)
    if key not in _kept:
        _kept[key] = fits.doubling(known.main)[0]
    return _kept[key](to)


@law("limit")
def limit(known, to):
    key = ("limit", known.name, known.clock)
    if key not in _kept:
        _kept[key] = fits.limit(known.main)[0]
    return _kept[key](to)
