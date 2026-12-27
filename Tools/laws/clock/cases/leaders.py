"""Leaders of states: is this leader still in office in one or five years? Recipes in plan.py ("leaders"). Data: cases/fetch/leaders.py.

A time is in years (1900 is the first day of 1900). A unit is one spell in office. The shares are learned like clock.py's base rate:
at thirty earlier moments, from what had happened by the clock, (still there + 1) / (seen + 2).
"""
import bisect
import json
import pathlib

import fits
from clock import law

EXTRACT = pathlib.Path.home() / ".cache/why2-laws/raw/leaders/extract.json"

SOURCES = [dict(what="spells of leaders of states in office, 1875 to 2015, with year of birth", source="Archigos 4.1 (Goemans, Gleditsch and Chiozza 2009)",
                url="https://www.rochester.edu/college/faculty/hgoemans/data.htm", licence="none stated: the extract stays in the cache", read="2026-12-27"),
           dict(what="democracy or not, by state and year", source="Boix, Miller and Rosato, version 4.0", url="https://sites.google.com/site/mkmtwo/data",
                licence="none stated: the extract stays in the cache", read="2026-12-27")]
CHANGES = [
    dict(what="Archigos 4.1 is read, though 5.0 is out.", why="The orders R22 and R24 name 4.1 too, and it covers the last clock.", seen_score=False),
    dict(what="A state is a democracy at a moment if the code of the year before says so; a state without a code counts among the others.",
         why="The code is for whole years; some states are not in the file.", seen_score=False),
    dict(what="The shares are learned at the thirty moments of the base rate.", why="The plan does not say at which moments they are counted.",
         seen_score=False),
    dict(what="States that the two books number differently are matched: Germany from 1991, Serbia, Yugoslavia from 1992, Pakistan to 1971, Kosovo.",
         why="A fault of joining: 51 spells had no code or a wrong one, so Germany from 1998 on counted as no democracy. by-rules went from 0.912 to 0.913.",
         seen_score=True),
    dict(what="Age is reckoned from the day of birth, or from the middle of the year where only the year is known.",
         why="The bare year stood for 1 January, half a year too old on average. by-age went from 0.985 to 0.992.", seen_score=True),
]
NOTE = ("by-rules leans on democracy by whole years from another book; 43 of 3409 spells have no code there and count among the others. Spells of a few "
        "days are units of their own, which weighs on the law of ending. The 55 spells begun before 1875 are in the file only because they lasted till "
        "then, so early moments look too steady; without them the order of the laws is the same.")
LOOK = 2015.99                                                               # Archigos 4.1 ends on the last day of 2015


def data():
    if not EXTRACT.exists():
        raise SystemExit("leaders: run cases/fetch/democracies.py and then cases/fetch/leaders.py (no licence: the extract is not in the repository)")
    return {"units": json.loads(EXTRACT.read_text()), "last_look": LOOK}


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
                if c is not None:
                    seen[c] = seen.get(c, 0) + 1
                    left[c] = left.get(c, 0) + (u["end"] is None or u["end"] > then + ahead)
    return {c: (left[c] + 1) / (seen[c] + 2) for c in seen}


def rules(u, t):
    i = bisect.bisect_right([y for y, _ in u["democracy"]], t) - 1
    democracy = i >= 0 and u["democracy"][i][1] == 1
    years = t - u["start"]
    return democracy, 0 if years < 2 else 1 if years <= 5 else 2


def age(u, t):
    if u["born"] is None:
        return None
    years = t - u["born"]
    return 0 if years < 50 else 1 if years <= 65 else 2


_kept = {}


def kept(key, make):
    if key not in _kept:
        _kept[key] = make()
    return _kept[key]


@law("by-years")
def by_years(known, unit, to):
    k, b = kept(("ending", known.clock), lambda: fits.how_it_ends(known.units, known.clock))
    return fits.still_there(known.clock - unit["start"], to - known.clock, k, b)


@law("by-rules")
def by_rules(known, unit, to):
    ahead = to - known.clock
    return kept(("rules", known.clock, ahead), lambda: shares(known, ahead, rules)).get(rules(unit, known.clock))


@law("by-age")
def by_age(known, unit, to):
    ahead = to - known.clock
    return kept(("age", known.clock, ahead), lambda: shares(known, ahead, age)).get(age(unit, known.clock))
