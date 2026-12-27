"""Transistors on a chip: the largest processor so far, in each year that has one in the table (K. Rupp's table through Our World in Data)."""
import json
import pathlib

import fits
from clock import law

SOURCES = [dict(what="transistors per microprocessor, 1971 to 2021", source="Karl Rupp, Microprocessor Trend Data, through Our World in Data",
                url="https://ourworldindata.org/grapher/transistors-per-microprocessor", licence="CC BY 4.0", read="2026-12-27")]
CHANGES = [dict(what="the line holds only the 39 years that are in the table; until the check the 12 years without a row were filled with the last value",
                why="the plan takes a truth between two rows up to 5 years apart (gap=5), and a filled year is no measurement: at the clocks 1976 and 1980 "
                "it slowed the pace that the simple guesses see. Against the best of them two-years had 0.63 and doubling 0.64, now 0.88 and 0.93",
                seen_score=True)]


def data():
    rows = json.loads((pathlib.Path(__file__).resolve().parent / "data/chips.json").read_text(encoding="utf-8"))
    return {"main": [tuple(p) for p in rows]}                 # Our World in Data gives the largest so far already


def records(line):
    return [p for i, p in enumerate(line) if not i or p[1] > line[i - 1][1]]


@law("two-years")
def two_years(known, to):
    t, x = known.main[-1]
    return x * 2 ** ((to - t) / 2)


@law("doubling")
def doubling(known, to):
    return fits.doubling(records(known.main))[0](to)


@law("limit")
def limit(known, to):
    return fits.limit(records(known.main))[0](to)


NOTE = ("The free table ends in 2021, so the clock 2015 ten years on has no truth. It is a choice of known processors: 12 of its 51 years have no row, and "
        "one chip stands for 1985 to 1988. two-years wins however one reads the holes, but by 12 of 100 with the rows as they are and by 37 of 100 with the "
        "holes filled.")
