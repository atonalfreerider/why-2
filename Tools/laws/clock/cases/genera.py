"""Who dies out: does age say anything about a genus, or its spread?"""
import json
import pathlib

import fits
from clock import law

DATA = pathlib.Path(__file__).resolve().parent / "data" / "genera.json"
CHANGES = [
    dict(what="finds dated no closer than 20 million years are left out (11,753); a genus runs from the older end of its first find to the younger end "
         "of its last; drawn from those begun by -30", why="the plan does not say how a find or a range is dated", seen_score=False),
    dict(what="the three classes are 0 or 1, 2 to 5, 6 or more finds; the shares are learned at moments 10, 20, ... million years before the clock",
         why="the plan does not give the bounds or the earlier clocks", seen_score=False),
    dict(what="the database's mark 'living' is not believed for ammonoids and trilobites, nor for a genus not found for 150 million years. Of the 1,500 "
         "drawn this ends Rostricellula and Hercotrema at -426.7 and Baculites at -56, with their youngest finds", seen_score=True,
         why="found by a second helper: Sepkoski's compendium lets Rostricellula end in the Silurian and Baculites in the Cretaceous; here they lived on "
         "through every clock. by-age went from 0.93 to 0.94, by-spread from 0.97 to 0.98, the winner stays"),
]
SOURCES = [dict(what="ranges and dated finds of 1,500 genera of brachiopods, bivalves, ammonoids and trilobites", source="Paleobiology Database",
                url="https://paleobiodb.org/data1.2/occs/list.csv?base_name=Brachiopoda&show=class", licence="CC BY 4.0", read="2026-12-27")]
kept = {}


def data():
    d = json.loads(DATA.read_text())
    return dict(last_look=d["last_look"], units=[dict(id=u["id"], start=u["start"], end=u["end"], feature=[tuple(p) for p in u["finds"]]) for u in d["units"]])


@law("by-age")
def by_age(known, unit, to):
    key = ("age", known.clock)
    if key not in kept:
        kept[key] = fits.how_it_ends(known.units, known.clock)
    k, b = kept[key]
    return fits.still_there(known.clock - unit["start"], to - known.clock, k, b)


def kind(unit, then):
    """How widely found in the ten million years up to `then`: 0 (at most one find), 1 (two to five), 2 (six or more)."""
    n = sum(c for t, c in unit["feature"] if then - 10 < t <= then)
    return 0 if n <= 1 else 1 if n <= 5 else 2


def shares(known, ahead):
    """For each class the share still there `ahead` later, over the moments 10, 20, ... million years before the clock."""
    seen, left = [0, 0, 0], [0, 0, 0]
    first = min(u["start"] for u in known.units)
    then = known.clock - ahead
    while then > first:
        for u in known.units:
            if u["start"] <= then and (u["end"] is None or u["end"] > then):
                c = kind(u, then)
                seen[c] += 1
                left[c] += u["end"] is None or u["end"] > then + ahead
        then -= 10
    return [(left[c] + 1) / (seen[c] + 2) for c in range(3)]


@law("by-spread")
def by_spread(known, unit, to):
    key = ("spread", known.clock, to)
    if key not in kept:
        kept[key] = shares(known, to - known.clock)
    return kept[key][kind(unit, known.clock)]


NOTE = ("A genus counts as there at the clock if it is found again later, so one without any find just before the clock is there only because it "
        "comes back: the class with the fewest finds lasts best, which is this bias and not a gain from being rare. "
        "Among those found at least once in the last ten million years the widely found do last better (83 against 73 of 100).")
