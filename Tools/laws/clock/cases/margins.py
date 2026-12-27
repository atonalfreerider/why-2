"""What firms keep: operating income over sales, in cents, of the same firms as in the case firms."""
import pathlib
import sys

import numpy as np

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import _accounts
import fits
from clock import law

SOURCES = [_accounts.SOURCE]
CHANGES = [dict(what="what a firm keeps is its operating income (column op) over sales, not the income before tax",
                why="our accounts have the income of the work itself and the net after tax, none before tax", seen_score=False)]


def data():
    firms, sales = _accounts.drawn()
    op = _accounts.read("op")
    cents = {f: {y: 100 * op[f][y] / x for y, x in v.items() if y in op.get(f, {})} for f, v in sales.items()}
    lines = {f: sorted(cents[f].items()) for f in firms if cents[f]}
    years = sorted({y for v in cents.values() for y in v})
    middle = {y: float(np.median([v[y] for v in cents.values() if y in v])) for y in years}
    own, then, lines["all"] = [], [], []
    for y in years:                                           # distance to the middle of the year before, then and a year later
        for v in cents.values():
            if y in v and y - 1 in v:
                own.append(v[y - 1] - middle[y - 1])
                then.append(v[y] - middle[y - 1])
        kept = fits.straight(own, then)[1] if own else 1.0
        lines["all"].append((y, (middle[y], kept)))
    return lines


def runs(lines, plan):
    return [(f, c) for f, v in lines.items() if f != "all" for c in _accounts.CLOCKS if _accounts.four_years({y for y, _ in v}, c)]


@law("fade")
def fade(known, to):
    middle, kept = known.lines["all"][-1][1]                  # kept = 1 - the share lost each year
    t, now = known.main[-1]
    return middle + kept ** int(to - t) * (now - middle)


@law("three-year-mean")
def three_year_mean(known, to):
    return sum(x for _, x in known.main[-3:]) / 3


NOTE = ("Margins here are before interest and tax (operating income). Some firms have almost no sales and lose hundreds or thousands of times as much; "
        "nothing was trimmed, so they settle the share that fade learns by least squares: the part kept each year is 0.36, 0.99, 0.24, 0.19 and 0.20 at the "
        "five clocks. Looked at after the score: among firms with margins between -100 and 100 cents it is 0.7, and with that fade loses to stays at every "
        "clock. 417 of the 4878 forecasts are about firms that lost more than their sales; they make 31 of 100 of the miss of stays, although the cap of 60 "
        "cents bounds them.")
