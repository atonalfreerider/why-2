"""The harbour of San Francisco: hourly heights, and two laws that are given the last 365 days."""
import json
import math
import pathlib

import numpy as np

import fits
from clock import law

SOURCES = [dict(what="hourly water height at San Francisco, station 9414290, above mean sea level of 1983 to 2001",
                source="NOAA CO-OPS, Tides and Currents", url="https://api.tidesandcurrents.noaa.gov/api/prod/datagetter?station=9414290&product=hourly_height",
                licence="public domain (United States government)", read="2026-12-27")]
CHANGES = [dict(what="one-wave looks for its period on 4000 steps instead of the 400 that fits.beat takes by itself",
                why="on 400 steps between 10 and 30 hours two neighbours lie further apart than the width of the best period in a year of hours, "
                    "so the grid could step over the wave that fits best", seen_score=False),
           dict(what="moon-and-sun uses the 37 waves that NOAA itself lists for a harbour; M1 gets the nodal swing of O1 and goes round without the Moon's "
                     "near point, L2 gets the swing of M2",
                why="the plan says thirty or so and does not list them", seen_score=False),
           dict(what="the 24 clocks stand 365 hours apart from the first hour of the second year", why="the plan only says spread over it", seen_score=False),
           dict(what="the simple guesses see the line from its first hour (one to two years), not only the last 365 days as the plan says",
                why="clock.py cuts a line only at the clock. Found by the second reader and left so: with 365 days the usual level would miss 0.468 and "
                    "not 0.469 m, and 'it stays' would still be the best of them", seen_score=True)]

NOTE = ("The 37 waves fitted to 1898 alone come near to NOAA's own constants of today (the main lunar wave 0.55 against 0.58 m). "
        "The miss grows from 7 cm after a month to 19 cm after a hundred years, and what grows is the sea: after fifty years the water stands 13 cm higher "
        "than said, after a hundred 19, and without this shift the miss is 8 to 9 cm from the tenth year on. The program does not peek at this case (its "
        "clocks hang on its line); nonsense put after each of the 24 clocks changed no forecast.")

HERE = pathlib.Path(__file__).resolve().parent


def data():
    d = json.loads((HERE / "data/tides.json").read_text())
    return {"main": [(h / 24, mm / 1000) for h, mm in zip(d["hours"], d["mm"])]}       # t in days since 1 January 1900, 0 h


def runs(lines, plan):
    h0 = round(lines["main"][0][0] * 24)
    return [("main", (h0 + 8760 + 365 * i) / 24) for i in range(24)]


def last_year(known):
    p = [(t, x) for t, x in known.main if t > known.clock - 365]
    return np.array([t for t, _ in p]), np.array([x for _, x in p])


# The waves of the tide (Darwin 1883, Schureman 1941): how many times each goes round with the mean Sun's hour angle T and the mean places of
# the Moon s, the Sun h, the Moon's near point p and the Sun's near point p1; a fixed turn in degrees; which nodal swing it has.
WAVES = {
    "SA": (0, 0, 1, 0, 0, 0, ""), "SSA": (0, 0, 2, 0, 0, 0, ""), "MM": (0, 1, 0, -1, 0, 0, "Mm"),
    "MSF": (0, 2, -2, 0, 0, 0, "-M2"), "MF": (0, 2, 0, 0, 0, 0, "Mf"),
    "2Q1": (1, -4, 1, 2, 0, 90, "O1"), "Q1": (1, -3, 1, 1, 0, 90, "O1"), "RHO": (1, -3, 3, -1, 0, 90, "O1"), "O1": (1, -2, 1, 0, 0, 90, "O1"),
    "M1": (1, -1, 1, 0, 0, -90, "O1"), "P1": (1, 0, -1, 0, 0, 90, ""), "S1": (1, 0, 0, 0, 0, 0, ""), "K1": (1, 0, 1, 0, 0, -90, "K1"),
    "J1": (1, 1, 1, -1, 0, -90, "J1"), "OO1": (1, 2, 1, 0, 0, -90, "OO1"),
    "2N2": (2, -4, 2, 2, 0, 0, "M2"), "MU2": (2, -4, 4, 0, 0, 0, "M2"), "N2": (2, -3, 2, 1, 0, 0, "M2"), "NU2": (2, -3, 4, -1, 0, 0, "M2"),
    "M2": (2, -2, 2, 0, 0, 0, "M2"), "LAM2": (2, -1, 0, 1, 0, 180, "M2"), "L2": (2, -1, 2, -1, 0, 180, "M2"), "T2": (2, 0, -1, 0, 1, 0, ""),
    "S2": (2, 0, 0, 0, 0, 0, ""), "R2": (2, 0, 1, 0, -1, 180, ""), "K2": (2, 0, 2, 0, 0, 0, "K2")}
# waves made by two or more others, in shallow water: (which, how many times)
SHALLOW = {"2SM2": [("S2", 2), ("M2", -1)], "MK3": [("M2", 1), ("K1", 1)], "2MK3": [("M2", 2), ("K1", -1)], "MN4": [("M2", 1), ("N2", 1)],
           "M4": [("M2", 2)], "MS4": [("M2", 1), ("S2", 1)], "S4": [("S2", 2)], "M6": [("M2", 3)], "S6": [("S2", 3)], "M8": [("M2", 4)]}


def arguments(t):
    """For each wave the angle it has reached at t (days since 1900) and how strong the Moon's 18.6-year swing makes it: (names, angle, f)."""
    t = np.atleast_1d(np.asarray(t, float))
    c = (t - 36524.5) / 36525                            # Julian centuries from 1 January 2000, noon (mean places after Meeus)
    T = 360 * np.mod(t, 1.0) + 180
    s, h = 218.3165 + 481267.8813 * c, 280.4661 + 36000.7698 * c
    p, p1 = 83.3532 + 4069.0137 * c, 282.9373 + 1.7195 * c
    N = np.radians(125.0445 - 1934.1363 * c)
    cn, sn, one, none = np.cos(N), np.sin(N), np.ones_like(t), np.zeros_like(t)
    swing = {"": (one, none), "M2": (1 - 0.037 * cn, -2.1 * sn), "-M2": (1 - 0.037 * cn, 2.1 * sn), "K1": (1.006 + 0.115 * cn, -8.9 * sn),
             "O1": (1.009 + 0.187 * cn, 10.8 * sn), "K2": (1.024 + 0.286 * cn, -17.7 * sn), "J1": (1.013 + 0.168 * cn, -12.9 * sn),
             "OO1": (1.100 + 0.640 * cn, -36.7 * sn), "Mm": (1 - 0.130 * cn, none), "Mf": (1.043 + 0.414 * cn, -23.7 * sn)}
    got = {}
    for k, (a, b, d, e, g, turn, kind) in WAVES.items():
        f, u = swing[kind]
        got[k] = (a * T + b * s + d * h + e * p + g * p1 + turn + u, f)
    for k, parts in SHALLOW.items():
        got[k] = (sum(n * got[w][0] for w, n in parts), math.prod(got[w][1] ** abs(n) for w, n in parts))
    got["M3"] = (1.5 * got["M2"][0], got["M2"][1] ** 1.5)
    return list(got), np.radians(np.column_stack([v[0] for v in got.values()])), np.column_stack([v[1] for v in got.values()])


def design(t):
    _, V, f = arguments(t)
    return np.column_stack([np.ones(len(V)), f * np.cos(V), f * np.sin(V)])


_waves, _one = {}, {}


@law("moon-and-sun")
def moon_and_sun(known, to):
    k = (known.name, known.clock)
    if k not in _waves:
        ts, ys = last_year(known)
        _waves[k] = np.linalg.lstsq(design(ts), ys, rcond=None)[0]
    return float(design(to)[0] @ _waves[k])


@law("one-wave")
def one_wave(known, to):
    k = (known.name, known.clock)
    if k not in _one:
        ts, ys = last_year(known)
        _one[k] = fits.beat(ts, ys, 10 / 24, 30 / 24, n=4000)[0]
    return _one[k](to)
