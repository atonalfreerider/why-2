"""Is this empire still there 50 or 100 years on?"""
import json
import pathlib

import fits
from clock import law

SOURCES = [dict(what="168 empires with their first and last year, 2500 BC on",
                source="Gokmen, Vermeulen and Vezina (2020), Imperial Roots of Global Trade, empire and country dataset, version 20200107",
                url="https://www.wnvermeulen.com/empires/", licence="CC BY-SA 4.0 (the extract, names and two years each, is passed on under the same)",
                read="2026-12-27")]

CHANGES = [dict(what="Mended by the second reader: the Qin Dynasty lasts from -221 to -206, as the country rows of the same file say. Its main row has lost "
                     "the minus signs (221 to 206), so it ended before it began and counted as a life of no length.",
                why="A slip in the source. It bent the law of ending at every clock from 300 on (k 0.68 instead of 0.91 at 300). by-age goes from "
                    "1.02 to 1.01 of the base rate; the winner stays.", seen_score=True)]
_fits = {}

NOTE = ("The list was drawn up in 2020 by people who knew every end, with rough years, and it takes whole dynasties and colonial empires as one. It "
        "counts each from its small beginnings (Rome from -800, Venice from 697) and leaves out those that never grew: that flatters the chance to "
        "last, for the law and for the base rate alike.")


def data():
    rows = json.loads((pathlib.Path(__file__).resolve().parent / "data/empires.json").read_text(encoding="utf-8"))
    _fits.clear()
    return {"units": [dict(id=n, start=a, end=b) for n, a, b in rows], "last_look": 2020}


@law("by-age")
def by_age(known, unit, to):
    if known.clock not in _fits:
        _fits[known.clock] = fits.how_it_ends(known.units, known.clock)
    k, b = _fits[known.clock]
    return fits.still_there(known.clock - unit["start"], to - known.clock, k, b)
