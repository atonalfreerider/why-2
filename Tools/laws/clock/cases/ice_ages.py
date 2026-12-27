"""Ice ages: oxygen-18 in the shells of the deep sea (the more, the more ice on land), and the summer Sun at 65 degrees north."""
import json
import math
import pathlib

import numpy as np

import fits
from clock import law

SOURCES = [dict(what="stack of 57 records of oxygen-18 in deep-sea shells, the last 1.6 million years",
                source="Lisiecki and Raymo 2005, Paleoceanography 20, PA1003",
                url="https://lorraine-lisiecki.com/LR04stack.txt", licence="CC BY 3.0 (so PANGAEA gives out the same data, doi 10.1594/PANGAEA.704257)",
                read="2026-12-27"),
           dict(what="insolation at 65 degrees north, middle of July, one value a thousand years", source="Berger and Loutre 1991, NOAA Paleoclimatology",
                url="https://www.ncei.noaa.gov/pub/data/paleo/climate_forcing/orbital_variations/insolation/orbit91", licence="open data of NOAA, to be cited",
                read="2026-12-27")]
CHANGES = [dict(what="the line begins 1,600 thousand years ago, so that the earliest clock has 800 thousand years behind it",
                why="the plan does not say where the line begins; it matters for the usual level, the memory and the orbit law", seen_score=False),
           dict(what="the height of the Sun is that of Berger and Loutre 1991, mid-July",
                why="nearest thing to Berger 1978 that is given ready", seen_score=False),
           dict(what="orbit: b on 0, 0.05 ... 0.95 and T on 1, 2 ... 60 thousand years, height and level by fits.straight; fitted as a free run, "
                     "the forecast starts from the measured ice at the clock", why="the plan does not say how", seen_score=False),
           dict(what="20 points before 1,500 thousand years ago keep their half thousands (1,502.5 and so on); they had been cut to whole thousands",
                why="a fault of programming, found by the second reader; no mean miss moved by more than 0.0001", seen_score=True)]
NOTE = ("LR04 set its ages by matching an ice model of this very kind to the summer Sun at 65 north (b 0.6, T 15 thousand years; read in the paper), so the "
        "data lean towards the orbit law. On a record whose ages come from the depth of the mud alone (Huybers 2006, NOAA) it wins too, by less: 0.277 "
        "against 0.284 for the memory. The win hangs on the start: begun from the model's own ice and not from the measured one, it would lose to the "
        "memory (0.86 against 0.83 of the usual level's miss). The fit takes a quick and very lopsided answer (b 0.85 to 0.9, T 2 to 4), not the 0.6 and "
        "17 of Imbrie and Imbrie, and explains only a third of the ups and downs.")

HERE = pathlib.Path(__file__).resolve().parent


def data():
    d = json.loads((HERE / "data/ice-ages.json").read_text())
    return {"main": [(t, x) for t, x in d["ice"]], "sure:sun": [(t, x) for t, x in d["sun"]]}


B = np.repeat(np.arange(20) * 0.05, 60)
TAU = np.tile(np.arange(1.0, 61.0), 20)
START = -1800                                           # the model runs 200 thousand years before the line begins, to forget how it started


def push(known):
    """What the ice would be drawn to, a number for each thousand years from START: less where the summer Sun is high."""
    sun = dict(known.lines["sure:sun"])
    return lambda t: -(sun[t] - 440.0) / 20.0


def step(z, x, b, tau):
    """One thousand years: towards x, slowly when the ice grows, fast when it melts (Imbrie and Imbrie 1980)."""
    return z + (x - z) * -np.expm1(-np.where(x > z, 1 - b, 1 + b) / tau)


_orbit, _wave, _memory = {}, {}, {}


@law("orbit")
def orbit(known, to):
    k = (known.name, known.clock)
    x = push(known)
    if k not in _orbit:
        ts = [t for t, _ in known.main]
        ys = np.array([v for _, v in known.main])
        z = np.full(len(B), x(START))
        path = {START: z}
        for t in range(START + 1, int(ts[-1]) + 1):
            z = path[t] = step(z, (x(t - 1) + x(t)) / 2, B, TAU)
        Z = np.array([(path[math.floor(t)] + path[math.ceil(t)]) / 2 for t in ts])           # before -1500 some points lie on half thousands
        best = None
        for j in range(len(B)):
            level, height = fits.straight(Z[:, j], ys)
            if height > 0:
                miss = float(((level + height * Z[:, j] - ys) ** 2).sum())
                if best is None or miss < best[0]:
                    best = miss, float(B[j]), float(TAU[j]), level, height
        _orbit[k] = best[1:]
    b, tau, level, height = _orbit[k]
    z = (known.now - level) / height
    for t in range(int(known.clock) + 1, int(to) + 1):
        z = float(step(z, (x(t - 1) + x(t)) / 2, b, tau))
    return level + height * z


@law("one-wave")
def one_wave(known, to):
    k = (known.name, known.clock)
    if k not in _wave:
        p = [(t, v) for t, v in known.main if t >= known.clock - 800]
        _wave[k] = fits.beat([t for t, _ in p], [v for _, v in p], 60, 140)[0]
    return _wave[k](to)


@law("memory")
def memory(known, to):
    ts = [t for t, _ in known.main]
    back = np.arange(known.clock, ts[0] - 1e-9, -5.0)[::-1]
    ys = [float(v) for v in np.interp(back, ts, [v for _, v in known.main])]
    k = (known.name, known.clock)
    if k not in _memory:
        _memory[k] = fits.memory(ys, 2)[:2]
    return fits.run_memory(ys, *_memory[k], round((to - known.clock) / 5))
