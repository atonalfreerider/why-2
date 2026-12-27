"""Influenza in an English boarding school, January and February 1978. t = day of the table, 22 January = 1."""
import functools
import json
import pathlib

import numpy as np

import fits
from clock import law

SOURCES = [dict(what="boys in bed, day by day, 22 January to 4 February 1978",
                source="Anonymous, Influenza in a boarding school, British Medical Journal, 4 March 1978, read off its figure by De Vries and others, "
                       "A Course in Mathematical Biology (2006); table influenza_england_1978_school of the R package outbreaks",
                url="https://github.com/reconhub/outbreaks/blob/master/data/influenza_england_1978_school.RData",
                licence="package MIT; bare counts", read="2026-12-27")]
CHANGES = [dict(what="the epidemic is fitted anew: g may go down to nought, and the search ends at the least miss",
                why="before, g was held above 0.05 a day, a limit the plan does not name, and the search stopped short of the least miss. On days 4 and 5 "
                    "this decided the forecast and helped the law: 0.71 of the best simple guess before, 0.77 after", seen_score=True)]
NOTE = ("The counts were read off a printed figure, so copies differ a little. The plan does not say whether the first day is 0 or 1; it is 1 here, and all 20 "
        "forecasts have a truth. On days 4 and 5 the best fit is that nobody gets well (g = 0), so the law puts nearly all 763 to bed; from day 6 it bends. "
        "In the end 512 of the 763 fell ill, not nearly all, as the law has it at every clock, and the beds emptied faster than it says.")

BOYS = 763                    # the number of boys in the school, printed with the report of 4 March 1978; known to the school before anybody fell ill
DATA = json.loads((pathlib.Path(__file__).resolve().parent / "data/flu-school.json").read_text(encoding="utf-8"))


def data():
    return {"main": [(t + 1, n) for t, n in enumerate(DATA["in_bed"])]}


@law("doubling")
def doubling(known, to):
    return fits.doubling(known.main)[0](to)


@law("limit")
def limit(known, to):
    return fits.limit(known.main)[0](to)


def sick(b, g, first, until, step=0.1):
    """Those who have it on day 1, 2, ..., until, for arrays of b, g and those sick on day 1 (Runge and Kutta, fourth order)."""
    S, I = BOYS - first, first + 0.0
    out = [I]
    per_day = round(1 / step)
    for _ in range(int(until) - 1):
        for _ in range(per_day):
            def flow(s, i):
                new = b * s * i / BOYS
                return -new, new - g * i
            a1, c1 = flow(S, I)
            a2, c2 = flow(S + step / 2 * a1, I + step / 2 * c1)
            a3, c3 = flow(S + step / 2 * a2, I + step / 2 * c2)
            a4, c4 = flow(S + step * a3, I + step * c3)
            S = S + step / 6 * (a1 + 2 * a2 + 2 * a3 + a4)
            I = I + step / 6 * (c1 + 2 * c2 + 2 * c3 + c4)
        out.append(I)
    return np.array(out)


@functools.lru_cache(maxsize=None)
def fitted(name, clock, seen):
    """b, g and the start with the least squared miss of the logarithms, on fixed grids. The early points fix the pace b - g at which it grows, and hardly g.
    So for each g (from 0, nobody gets well, to 3 a day) the best pace (0.02 to 10 a day) and the best start (0.1 to 50 boys) are looked for first, on a grid
    that gets half as wide each time; then the best g is taken, and the same is done for a finer row of g around it."""
    seen = np.log(np.array(seen, float))[:, None, None, None]
    side, row = np.linspace(-1, 1, 11), np.linspace(0, 3, 31)
    for _ in range(4):
        pace, first, wide, at = np.full(len(row), -0.8), np.full(len(row), 0.8), 3.1, np.arange(len(row))
        for _ in range(18):
            g, r, start = np.broadcast_arrays(row[:, None, None], pace[:, None, None] + wide * side[:, None], first[:, None, None] + wide * side)
            said = sick(np.exp(r) + g, g, np.exp(start), len(seen))
            miss = ((np.log(np.maximum(said, 1e-12)) - seen) ** 2).sum(0).reshape(len(row), -1)
            k = miss.argmin(1)
            pace, first, wide = r.reshape(len(row), -1)[at, k], start.reshape(len(row), -1)[at, k], wide / 2
        j = int(miss.min(1).argmin())
        best = float(np.exp(pace[j]) + row[j]), float(row[j]), float(np.exp(first[j]))
        row = np.linspace(max(row[j] - (row[1] - row[0]), 0), row[j] + (row[1] - row[0]), 17)
    return best


@law("epidemic")
def epidemic(known, to):
    b, g, first = fitted(known.name, known.clock, tuple(x for _, x in known.main))     # the table starts on day 1 and has no gap
    return float(sick(np.array([b]), np.array([g]), np.array([first]), to)[-1, 0])
