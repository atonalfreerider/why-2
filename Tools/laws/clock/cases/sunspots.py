"""Spots on the Sun: yearly mean numbers from 1700."""
import json
import pathlib

import fits
from clock import law

SOURCES = [dict(what="yearly mean total sunspot number, version 2.0, 1700 to 2025", source="WDC-SILSO, Royal Observatory of Belgium, Brussels",
                url="https://www.sidc.be/SILSO/DATA/SN_y_tot_V2.0.txt", licence="CC BY-NC 4.0, so it is not in the repository", read="2026-12-27")]
CHANGES = []
NOTE = ("Version 2.0 was set anew in 2015, so the early clocks see numbers that nobody had then. "
        "At 11 and at 22 years 'eleven years ago' is by its recipe the same as 'it stays', and both are nearer than the memory and the mean. "
        "The numbers may not be passed on: without the fetch script this case does not run.")

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/sunspots/sunspots.json"


def data():
    if not RAW.exists():
        raise SystemExit("sunspots: the numbers of SILSO are not passed on. Fetch them with: python3 Tools/laws/clock/cases/fetch/sunspots.py")
    return {"main": [(y, x) for y, x in json.loads(RAW.read_text())]}


_memory, _wave = {}, {}


@law("memory")
def memory(known, to):
    ys = [x for _, x in known.main]
    k = (known.name, known.clock)
    if k not in _memory:
        _memory[k] = fits.memory(ys, 9)[:2]
    return fits.run_memory(ys, *_memory[k], to - known.clock)


@law("eleven-years-ago")
def eleven_years_ago(known, to):
    back = 22 if to - known.clock == 22 else 11
    return dict(known.main).get(to - back)


@law("one-wave")
def one_wave(known, to):
    k = (known.name, known.clock)
    if k not in _wave:
        _wave[k] = fits.beat([t for t, _ in known.main], [x for _, x in known.main], 8, 15)[0]
    return _wave[k](to)
