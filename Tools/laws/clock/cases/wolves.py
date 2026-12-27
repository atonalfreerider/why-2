"""Wolves and moose on Isle Royale: does it help to know the other animal?"""
import functools
import json
import math
import pathlib

import numpy as np
from clock import law

DATA = pathlib.Path(__file__).resolve().parent / "data" / "wolves.json"
OTHER = {"wolves": "moose", "moose": "wolves"}
CHANGES = []
SOURCES = [
    dict(what="wolves and moose 1959-2019", source="Wolf-Moose Project, Data_wolves_moose_Isle_Royale_June2019.xlsx (Internet Archive)",
         url="https://web.archive.org/web/20231225063259/https://isleroyalewolf.org/sites/default/files/documents/Data_wolves_moose_Isle_Royale_June2019.xlsx",
         licence="no licence stated; bare yearly counts", read="2026-12-27"),
    dict(what="wolves and moose 2020, 2022-2024, 2026", source="Wolf-Moose Project, yearly reports 2019-20 to 2025-26",
         url="https://isleroyalewolf.org/annual-reports", licence="no licence stated; bare yearly counts", read="2026-12-27"),
]


def data():
    return {k: [tuple(p) for p in v] for k, v in json.loads(DATA.read_text()).items()}


def runs(lines, plan):
    return [(name, clock) for clock in range(1980, 2016, 5) for name in ("wolves", "moose")]


@functools.lru_cache(maxsize=None)
def fitted(name, clock, pairs):
    """g = ln x(t+1) - ln x(t) = a + b ln own [+ c ln other], over all pairs of years that follow one another. pairs: (own, other, own next)."""
    X = np.array([[1.0, math.log(a)] + ([math.log(b)] if b else []) for a, b, _ in pairs])
    g = np.array([math.log(c / a) for a, _, c in pairs])
    return tuple(float(w) for w in np.linalg.lstsq(X, g, rcond=None)[0])


def pairs(known, name, together):
    own, other = dict(known.lines[name]), dict(known.lines[OTHER[name]])
    return tuple((own[t], other[t] if together else None, own[t + 1]) for t in sorted(own) if t + 1 in own)


def bounded(x):
    return math.exp(min(max(x, -20.0), 20.0))


@law("chase")
def chase(known, to):
    now = {k: known.lines[k][-1][1] for k in OTHER}
    w = {k: fitted((k, "both"), known.clock, pairs(known, k, True)) for k in OTHER}
    for _ in range(round(to - known.clock)):
        now = {k: bounded(math.log(now[k]) + w[k][0] + w[k][1] * math.log(now[k]) + w[k][2] * math.log(now[OTHER[k]])) for k in OTHER}
    return now[known.name]


@law("own-memory")
def own_memory(known, to):
    a, b = fitted((known.name, "own"), known.clock, pairs(known, known.name, False))
    x = known.now
    for _ in range(round(to - known.clock)):
        x = bounded(math.log(x) + a + b * math.log(x))
    return x


NOTE = ("There was no count in 2021 and 2025: what is scored for 2025 (ten years after 2015) is the straight line between 2024 and 2026. "
        "Moose before 2002 were reckoned back from the bones of the dead, so with hindsight; 19 wolves were brought in in 2018-19, which no law could know. "
        "The winner is a coin's toss: chase, own-memory and the usual level lie within 3 of 100, and leaving out one clock can change which of them wins.")
