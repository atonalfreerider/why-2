"""New things in homes: all things in Our World in Data's table of what US households have."""
import json
import pathlib
import statistics

import fits
from clock import law

SOURCES = [dict(what="share that has each of 45 things, 1860 to 2019: US households for 31, US persons for 6, new cars for 5, boilers, ports, central banks",
                source="Our World in Data, from Comin and Hobijn (2004) and others",
                url="https://ourworldindata.org/grapher/technology-adoption-by-households-in-the-united-states", licence="CC BY 4.0 (Our World in Data)",
                read="2026-12-27")]
CHANGES = []
GAP = 5


def data():
    things = json.loads((pathlib.Path(__file__).resolve().parent / "data/homes.json").read_text(encoding="utf-8"))
    return {k: [tuple(p) for p in v] for k, v in things.items()}


def runs(lines, plan):
    """A clock each year in which a thing is first seen to have passed 10, 20, 40 or 60 of 100 (or to start exactly there)."""
    out = []
    for name, v in lines.items():
        for level in (10, 20, 40, 60):
            for i, (t, x) in enumerate(v):
                if x >= level:
                    if (i and v[i - 1][1] < level) or (not i and x == level):
                        out.append((name, t))
                    break
    return sorted(set(out))


@law("limit")
def limit(known, to):
    top = max(x for _, x in known.main)
    if 100 / top <= 1.02:
        return fits.limit(known.main, ceiling=100)[0](to)
    return fits.limit(known.main, highest=100 / top)[0](to)


@law("limit-all-homes")
def limit_all_homes(known, to):
    return fits.limit(known.main, ceiling=100)[0](to)


def when(points, level):
    """The first time the line was seen to reach the level, on the straight line between two points no more than GAP years apart."""
    if points and points[0][1] == level:
        return points[0][0]
    for (a, x), (b, y) in zip(points, points[1:]):
        if x < level <= y:
            return a + (b - a) * (level - x) / (y - x) if b - a <= GAP else None
    return None


def value(points, t):
    for (a, x), (b, y) in zip(points, points[1:]):
        if a <= t <= b:
            if t in (a, b):
                return x if t == a else y
            return x + (y - x) * (t - a) / (b - a) if b - a <= GAP else None
    return None


@law("like-those-before")
def like_those_before(known, to):
    became = []
    for name, points in known.lines.items():
        start = when(points, known.now) if name != known.name else None
        if start is not None:
            x = value(points, start + to - known.clock)
            if x is not None:
                became.append(x)
    return statistics.median(became) if became else None


NOTE = ("The table is wider than its title: 8 lines are no homes at all (parts of new cars, port cranes, boilers, payment systems of central banks), 6 count "
        "persons, and some things stand in it twice; all were kept, as the plan says. The result hangs on those 8: without their 69 forecasts usual-pace is "
        "best and limit-all-homes has 1.04. Where like-those-before speaks (258 of 297) it has the smallest miss of all, by a hair; its silence costs it the "
        "case. Several lines have gaps of decades, where no truth is taken.")
