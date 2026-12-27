"""Sales of firms. What the laws learn from all firms is counted year by year from the years up to that year; the clock cuts the rest away."""
import math
import pathlib
import sys

import numpy as np

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import _accounts
import fits
from clock import law

SOURCES = [_accounts.SOURCE]
CHANGES = []


def data():
    firms, sales = _accounts.drawn()
    lines = {f: [(y, 1000 * x) for y, x in sorted(sales[f].items())] for f in firms}
    growth = {}                                               # year -> {firm: ln(sales / sales the year before)}, all firms
    for f, v in sales.items():
        for y, x in v.items():
            if y - 1 in v:
                growth.setdefault(y, {})[f] = math.log(x / v[y - 1])
    years = sorted(growth)
    middle = {y: float(np.median([g for s in years if y - 2 <= s <= y for g in growth[s].values()])) for y in years}
    own, then, lines["all"] = [], [], []
    for y in years:                                           # pairs (growth the year before, growth), both from the middle known the year before
        for f, g in growth[y].items():
            if f in growth.get(y - 1, {}):
                own.append(growth[y - 1][f] - middle[y - 1])
                then.append(g - middle[y - 1])
        r = fits.straight(own, then)[1] if own else 0.0
        lines["all"].append((y, (middle[y], r)))
    return lines


def runs(lines, plan):
    return [(f, c) for f, v in lines.items() if f != "all" for c in _accounts.CLOCKS if _accounts.four_years({y for y, _ in v}, c)]


@law("fade")
def fade(known, to):
    middle, r = known.lines["all"][-1][1]
    (_, before), (t, now) = known.main[-2:]
    last = math.log(now / before)
    return now * math.exp(sum(middle + r ** h * (last - middle) for h in range(1, int(to - t) + 1)))


@law("pace-of-all")
def pace_of_all(known, to):
    t, now = known.main[-1]
    return now * math.exp(known.lines["all"][-1][1][0] * (to - t))


NOTE = ("800 firms that file in the USA, drawn once; a firm counts at a clock if it has sales for that year and the three before. A firm that was bought or "
        "left the register is missing afterwards, and the figures are as last restated, so both laws and truths lean to the survivors. For a few firms our "
        "accounts hold only a part of the sales (a hotel trust's food); without the 18 firms that show more income than sales or one almost empty year the "
        "ratios of the laws stay the same, here and in margins. Least squares over all firms gives r of about -0.05, because the wildest firms settle it, so "
        "fade is here pace-of-all under another name. Looked at after the score: among firms whose sales changed by less than a factor of two r is 0.16 to "
        "0.25, and fade does no better with it.")
