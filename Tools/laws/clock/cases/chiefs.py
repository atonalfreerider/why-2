"""Heads of large firms: is this chief still there in one, three or five years? Recipes in plan.py ("chiefs"). Data: cases/fetch/chiefs.py.

A time is in years. A unit is one statement in Wikidata: its first day and, where there is one, its last. No person and no firm is kept.
A day that is known only to the year or the month stands in the middle of it.
The shares are learned like clock.py's base rate: at thirty earlier moments, from what had happened by the clock, (still there + 1) / (seen + 2).
"""
import json
import pathlib

import fits
from clock import law

HERE = pathlib.Path(__file__).resolve().parent

SOURCES = [dict(what="chief executives with a first day (P169, P580, P582) and how exact each day is", source="Wikidata, query service",
                url="https://query.wikidata.org/", licence="CC0", read="2026-12-27")]
CHANGES = [
    dict(what="One without a last day whose firm has a newer entry is taken to have left on the day the next one came.",
         why="The plan says he does not count as still there, but not when he left.", seen_score=False),
    dict(what="Every body in Wikidata with a chief executive counts, large or not, firm or not.",
         why="The plan says all chief executives with a first day.", seen_score=False),
    dict(what="The shares are learned at the thirty moments of the base rate.", why="The plan does not say at which moments they are counted.",
         seen_score=False),
    dict(what="An entry whose end is given as unknown, or lies before its beginning, is left out (18 entries).", why="Nobody can say when he left.",
         seen_score=False),
    dict(what="Two statements whose first day lies before the year 1600 (the years 15 and 24) are left out.",
         why="Slips in the entry; they set the first moment of the shares, and of the base rate, two thousand years back.", seen_score=True),
    dict(what="A day known only to the year or the month stands in the middle of it; one known only to the decade or less is no day at all (11 entries).",
         why="Half of the first days are bare years, which Wikidata writes as 1 January: people were asked about who had not begun, and who left in a year was "
             "gone on its first day. 20058 forecasts became 19131; by-class went from 0.990 to 0.992.", seen_score=True),
]
NOTE = ("The truth is weak. Four of five bodies have a single entry, and nobody may have written down that its holder left: such chiefs stay five years "
        "in 94 of 100 forecasts, those at bodies with three or more entries in 46. So the case measures who notes a leaving, not how long chiefs last; its "
        "law of ending says nothing about chiefs. 148 of the 4424 who count as still there are dead or their body is closed.")
LOOK = 2026.0


def data():
    v = json.loads((HERE / "data/chiefs.json").read_text())
    return {"units": [dict(id=i, start=a, end=b) for i, (a, b) in enumerate(v)], "last_look": LOOK}


def shares(known, ahead, kind):
    """The share of each class that was still there `ahead` later, counted at earlier moments only."""
    seen, left = {}, {}
    first = min(u["start"] for u in known.units)
    for k in range(1, 31):
        then = known.clock - ahead - (k - 1) * (known.clock - ahead - first) / 30
        if then <= first:
            break
        for u in known.units:
            if u["start"] <= then and (u["end"] is None or u["end"] > then):
                c = kind(u, then)
                seen[c] = seen.get(c, 0) + 1
                left[c] = left.get(c, 0) + (u["end"] is None or u["end"] > then + ahead)
    return {c: (left[c] + 1) / (seen[c] + 2) for c in seen}


def years_in(u, t):
    years = t - u["start"]
    return 0 if years < 2 else 1 if years <= 5 else 2 if years <= 10 else 3


_kept = {}


def kept(key, make):
    if key not in _kept:
        _kept[key] = make()
    return _kept[key]


@law("by-years")
def by_years(known, unit, to):
    k, b = kept(("ending", known.clock), lambda: fits.how_it_ends(known.units, known.clock))
    return fits.still_there(known.clock - unit["start"], to - known.clock, k, b)


@law("by-class")
def by_class(known, unit, to):
    ahead = to - known.clock
    return kept(("class", known.clock, ahead), lambda: shares(known, ahead, years_in)).get(years_in(unit, known.clock))
