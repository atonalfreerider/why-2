"""Fifty thousand generations of twelve lines of E. coli: how much faster than the ancestor they grow, mean of the lines."""
import json
import pathlib

import numpy as np

from clock import law

SOURCES = [dict(what="fitness against the ancestor, mean of the lines on record, generations 0 to 50,000", source="Wiser, Ribeck and Lenski 2013, Science",
                url="https://zenodo.org/records/4983175", licence="CC0", read="2026-12-27")]
CHANGES = [
    dict(what="The two curves are fitted by plain least squares on fitness itself to the mean points up to the clock: b on a fixed grid (refined twice), "
              "a for each b.",
         why="The plan names no fit of fits.py for these forms. The source paper fits its curves to fitness by least squares.", seen_score=False),
    dict(what="The file is taken from Zenodo, not from Dryad.", why="Dryad's download asks for a token now; Zenodo holds the same record.",
         seen_score=False)]
NOTE = ("Means of the lines that have a value: twelve up to 4,000 generations, eleven from 4,500, ten at 32,000, nine from 34,000 on. So the late truths "
        "speak of fewer lines than the known part; with the nine complete lines alone the laws stand in the same order (0.21 and 0.69 of the best simple "
        "guess's miss). The truths between measured generations are the straight line between neighbours.")
_kept = {}


def data():
    return dict(main=json.loads((pathlib.Path(__file__).parent / "data" / "bacteria.json").read_text())["main"])


def _search(points, best_a, lo, hi):
    """The b (and its a) with the smallest squared miss: a grid even in ln b, then twice a finer one round the best."""
    t = np.array([p[0] for p in points], float)
    w = np.array([p[1] for p in points], float)
    lo, hi = np.log(lo), np.log(hi)
    for _ in range(3):
        grid = np.linspace(lo, hi, 200)
        tried = [(*best_a(t, w, b), b) for b in np.exp(grid)]                      # (miss, a, b)
        i = min(range(len(tried)), key=lambda j: tried[j][0])
        lo, hi = grid[max(i - 1, 0)], grid[min(i + 1, len(grid) - 1)]
    return tried[i][1], tried[i][2]


def _power(t, w, b):
    z = np.log1p(b * t)
    a = float((z * np.log(w)).sum() / (z * z).sum())                              # start: the straight line in logarithms
    for _ in range(8):                                                            # then Gauss-Newton on fitness itself
        said = np.exp(a * z)
        slope = z * said
        a += float(((w - said) * slope).sum() / (slope * slope).sum())
    return float(((np.exp(a * z) - w) ** 2).sum()), a


def _top(t, w, b):
    s = t / (t + b)
    a = float((s * (w - 1)).sum() / (s * s).sum())
    return float(((1 + a * s - w) ** 2).sum()), a


@law("no-ceiling")
def no_ceiling(known, to):
    key = ("no-ceiling", known.name, known.clock)
    if key not in _kept:
        _kept[key] = _search(known.main, _power, 1e-7, 10.0)
    a, b = _kept[key]
    return float((1 + b * to) ** a)


@law("ceiling")
def ceiling(known, to):
    key = ("ceiling", known.name, known.clock)
    if key not in _kept:
        _kept[key] = _search(known.main, _top, 1.0, 1e8)
    a, b = _kept[key]
    return float(1 + a * to / (to + b))
