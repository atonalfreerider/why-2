"""Democracies: is this democracy still one in five or ten years? Recipes in plan.py ("democracies"). Data: cases/fetch/democracies.py.

A time is a year, and what is coded for a year is known at its end. A democracy is an unbroken run of democratic years in one state.
The shares are learned like clock.py's base rate: at thirty earlier moments, from what had happened by the clock, (still there + 1) / (seen + 2).
The income of a moment is the last one known, not older than ten years. The thirds are those of all democratic years up to the clock.
"""
import bisect
import json
import math
import pathlib

import numpy as np

import fits
from clock import law

EXTRACT = pathlib.Path.home() / ".cache/why2-laws/raw/democracies/extract.json"

SOURCES = [dict(what="democracy or not, by state and year, 1800 to 2020", source="Boix, Miller and Rosato, dichotomous coding of democracy, version 4.0",
                url="https://sites.google.com/site/mkmtwo/data", licence="none stated: the extract stays in the cache", read="2026-12-27"),
           dict(what="output for each head, dollars of 2011", source="Maddison Project Database 2023", url="https://doi.org/10.34894/INZBF2",
                licence="CC BY 4.0", read="2026-12-27")]
CHANGES = [
    dict(what="West Germany goes on as Germany, Czechoslovakia as the Czech Republic, the last Yugoslavia as Serbia: one spell.",
         why="The file gives them a new number; their rule did not end.", seen_score=False),
    dict(what="The income at a moment is the last one in Maddison up to ten years old; without one by-income and by-both say nothing.",
         why="Many small states are not in Maddison.", seen_score=False),
    dict(what="The thirds are cut over all democratic years up to the clock, and the shares learned at the thirty moments of the base rate.",
         why="The plan does not say at which moments they are counted.", seen_score=False),
    dict(what="Sweden now has its income.", why="A fault of joining: SWD in the one file is SWE in the other. by-income went from 0.892 to 0.893.",
         seen_score=True),
]
NOTE = ("150 of 1030 forecasts have no income (small states that Maddison leaves out): by-income and by-both are silent there and get the miss of the "
        "base rate; where there is an income, by-income stands at 0.88. Age adds next to nothing once the income is known. The coding ends in 2020, and "
        "occupations in war are filled in as if the rule went on.")
LOOK = 2020


def data():
    if not EXTRACT.exists():
        raise SystemExit("democracies: run cases/fetch/incomes.py and then cases/fetch/democracies.py (no licence: the extract is not in the repository)")
    return {"units": json.loads(EXTRACT.read_text()), "last_look": LOOK}


def at(series, t, oldest):
    i = bisect.bisect_right([y for y, _ in series], t) - 1
    return series[i][1] if i >= 0 and t - series[i][0] <= oldest else None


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


_kept = {}


def ending(known):
    if known.clock not in _kept:
        _kept[known.clock] = fits.how_it_ends(known.units, known.clock)
    return _kept[known.clock]


def cuts(known):
    v = [x for u in known.units for y, x in u["income"] if y >= u["start"] and (u["end"] is None or y < u["end"])]
    return tuple(np.quantile(v, [1 / 3, 2 / 3]))


_boxes = {}


def classes(known, ahead):
    box = _boxes.setdefault((known.clock, ahead), {})
    if not box:
        low, high = cuts(known)

        def third(u, t):
            x = at(u["income"], t, 10)
            return None if x is None else int(x > low) + int(x > high)
        box.update(third=third, share=shares(known, ahead, third))
    return box


@law("by-age")
def by_age(known, unit, to):
    k, b = ending(known)
    return fits.still_there(known.clock - unit["start"], to - known.clock, k, b)


@law("by-income")
def by_income(known, unit, to):
    box = classes(known, to - known.clock)
    return box["share"].get(box["third"](unit, known.clock))


@law("by-both")
def by_both(known, unit, to):
    p = [by_age(known, unit, to), by_income(known, unit, to)]
    if p[1] is None:
        return None
    z = [math.log(q / (1 - q)) for q in (min(max(q, 0.01), 0.99) for q in p)]
    return 1 / (1 + math.exp(-sum(z) / 2))
