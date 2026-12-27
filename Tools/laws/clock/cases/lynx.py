"""Lynx skins of the Mackenzie River, year by year."""
import json
import math
import pathlib

import fits
from clock import law

SOURCES = [dict(what="lynx skins a year, 1821 to 1934", source="Elton and Nicholson 1942, as the R data set `lynx` (Rdatasets copy)",
                url="https://vincentarelbundock.github.io/Rdatasets/csv/datasets/lynx.csv", licence="bare facts (R data sets, GPL)", read="2026-12-27"),
           dict(what="the same in the original, all 114 years compared", source="Elton and Nicholson 1942, Journal of Animal Ecology 11, table 4",
                url="https://archive.org/details/journal-of-animal-ecology_1942-11_11_2", licence="bare facts from a paper's table", read="2026-12-27")]
CHANGES = [
    dict(what="1867 is 4245, as the paper prints it, and not 4254 as in the R data set.",
         why="Two figures were turned round in the copy; the total of the paper's row agrees with 4245. The other 113 years are the same in both.",
         seen_score=True)]
NOTE = ("Skins brought in, not lynx alive: trade and trapping are in the numbers too. The company's books have no figures for 1892 to 1896 and 1914; those "
        "come from a private list (Elton and Nicholson, page 226). The memory law and the one wave are level (mean miss 0.7483 and 0.7487), and which is "
        "first hangs on the grid on which fits.beat looks for the period: with 1,600 steps instead of 400 the wave is first (0.7469). The memory is far "
        "the better one year ahead, the wave from three years on.")
_kept = {}


def data():
    return json.loads((pathlib.Path(__file__).parent / "data" / "lynx.json").read_text())


@law("memory")
def memory(known, to):
    key = ("memory", known.name, known.clock)
    if key not in _kept:
        _kept[key] = fits.memory([math.log(x) for _, x in known.main], p=2)[:2]
    c, a = _kept[key]
    return math.exp(fits.run_memory([math.log(x) for _, x in known.main[-2:]], c, a, round(to - known.clock)))


@law("one-wave")
def one_wave(known, to):
    key = ("one-wave", known.name, known.clock)
    if key not in _kept:
        _kept[key] = fits.beat([t for t, _ in known.main], [math.log(x) for _, x in known.main], 6, 15)[0]
    return math.exp(_kept[key](to))


@law("ten-years-ago")
def ten_years_ago(known, to):
    then = to - 10
    while then > known.clock:
        then -= 10
    return dict(known.main)[then]
