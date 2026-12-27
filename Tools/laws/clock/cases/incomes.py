"""Incomes of countries: what will a head earn in ten and twenty years? Recipes in plan.py ("incomes"). Data: cases/fetch/incomes.py.

"Pace" is the yearly growth of the logarithm. "All countries" are those of the table with a value at the clock and twenty years before it.
The richest four of a stretch are those that were richest where it began; for the way ahead, those richest at the clock. b is one number, fitted through
nought: (own pace - pace of the four) = b ln(mean of the four / own), over every twenty-year stretch of every country that had ended by the clock.
"""
import json
import math
import pathlib

from clock import law

HERE = pathlib.Path(__file__).resolve().parent
CLOCKS = [1900, 1920, 1950, 1960, 1970, 1980, 1990, 2000, 2010]
BACK = 20

SOURCES = [dict(what="output for each head by country and year, dollars of 2011", source="Maddison Project Database 2023 (Bolt and van Zanden 2024)",
                url="https://doi.org/10.34894/INZBF2", licence="CC BY 4.0", read="2026-12-27")]
CHANGES = [
    dict(what="Where the year asked for is missing but lies between two years no further apart than the distance, the straight line between them counts.",
         why="clock.py fills such holes; the plan asks for values in the year itself and gives no way to say so.", seen_score=False),
    dict(what="catching-up: the richest four of a past stretch are those richest where it began; for the way ahead, those richest at the clock.",
         why="The plan does not say when the four are picked.", seen_score=False),
]
NOTE = ("Former states and their parts both stand in the table (Former USSR beside Russia), and few lines reach back far (37 countries at the clock of "
        "1900). 7 of 1818 years asked for were filled from their neighbours. The first two laws lie 4 thousandths apart: with each state counted once "
        "their order turns. catching-up loses by one clock: in 2010 the richest four were Qatar, Norway, Kuwait and the Emirates, and it carries their "
        "8 of 100 a year on for everybody; without 2010 it is the best of all.")


def data():
    return {c: [(y, x) for y, x in v] for c, v in json.loads((HERE / "data/incomes.json").read_text()).items()}


def runs(lines, plan):
    out = []
    for clock in CLOCKS:
        for name, v in sorted(lines.items()):
            years = {y for y, _ in v}
            if clock in years and clock - BACK in years:
                out.append((name, clock))
    return out


def pace(x0, x1):
    return math.log(x1 / x0) / BACK


def of_all(tables, start):
    """{country: (value at start, pace over the twenty years from there)}"""
    return {c: (v[start], pace(v[start], v[start + BACK])) for c, v in tables.items() if start in v and start + BACK in v}


_kept = {}


def learned(known):
    """The fitted numbers, the same for every country at one clock: (pace of all, mean income of the richest four, their pace, b)."""
    if known.clock not in _kept:
        _kept[known.clock] = fit(known.clock, {c: dict(v) for c, v in known.lines.items()})
    return _kept[known.clock]


def fit(clock, tables):
    last = of_all(tables, clock - BACK)
    mean_pace = sum(g for _, g in last.values()) / len(last)
    now = sorted(((tables[c][clock], g) for c, (_, g) in last.items()), reverse=True)[:4]
    four_level, four_pace = sum(x for x, _ in now) / len(now), sum(g for _, g in now) / len(now)
    xy = xx = 0.0
    for s in sorted({y for v in tables.values() for y in v if y + BACK <= clock}):
        there = of_all(tables, s)
        if len(there) < 5:                                                   # four to run after and at least one who runs
            continue
        four = sorted(there.values(), reverse=True)[:4]
        level, speed = sum(x for x, _ in four) / 4, sum(g for _, g in four) / 4
        for x, g in there.values():
            z = math.log(level / x)
            xy += z * (g - speed)
            xx += z * z
    return mean_pace, four_level, four_pace, xy / xx if xx else 0.0


def own(known):
    t = dict(known.main)
    return t[known.clock], pace(t[known.clock - BACK], t[known.clock])


@law("pace-of-all")
def pace_of_all(known, to):
    x, _ = own(known)
    return x * math.exp(learned(known)[0] * (to - known.clock))


@law("own-and-all")
def own_and_all(known, to):
    x, g = own(known)
    return x * math.exp((g + learned(known)[0]) / 2 * (to - known.clock))


@law("catching-up")
def catching_up(known, to):
    x, _ = own(known)
    _, level, speed, b = learned(known)
    return x * math.exp((speed + b * math.log(level / x)) * (to - known.clock))
