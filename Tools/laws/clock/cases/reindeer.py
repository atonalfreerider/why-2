"""The reindeer of St Paul, counted each autumn."""
import json
import pathlib

import fits
from clock import law

SOURCES = [dict(what="reindeer on St Paul, 1911 to 1941 and 1946 to 1950", source="Scheffer 1951, Scientific Monthly 73, table 1",
                url="https://archive.org/details/sim_scientific-monthly_1951-12_73_6", licence="bare facts from a paper's table", read="2026-12-27")]
CHANGES = []
NOTE = ("Counts are good to about a tenth (Scheffer). No counts for 1942 to 1945, so no forecast is scored there. Nobody won: three simple guesses are "
        "level (0.908, 0.908, 0.911), the better law is 7 in 100 behind, and neither law can make the fall after 1938. For 1950 (8 animals) every "
        "guess runs into the cap.")
_kept = {}


def data():
    return json.loads((pathlib.Path(__file__).parent / "data" / "reindeer.json").read_text())


@law("doubling")
def doubling(known, to):
    key = ("doubling", known.name, known.clock)
    if key not in _kept:
        _kept[key] = fits.doubling(known.main, last=10)[0]
    return _kept[key](to)


@law("limit")
def limit(known, to):
    key = ("limit", known.name, known.clock)
    if key not in _kept:
        _kept[key] = fits.limit(known.main)[0]
    return _kept[key](to)
