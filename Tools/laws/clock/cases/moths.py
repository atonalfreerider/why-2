"""The dark moth fades away: selection on the odds against a straight line through the share."""
import functools
import json
import math
import pathlib

from clock import law
from fits import straight

DATA = pathlib.Path(__file__).resolve().parent / "data" / "moths.json"
CHANGES = [
    dict(what="one place only (Caldy Common, 1959-1998), not every place with a long record", seen_score=False,
         why="the other long series found stand behind a login or a refusal (J. Hered. 1996, 1998) or are too short "
         "for a clock up to 1990 (Cambridge 2001-2007)"),
]
SOURCES = [dict(what="black and other peppered moths caught at Caldy Common 1959-1998", source="Grant and Clarke 1999, J. Lepid. Soc. 53: 99, table 1",
                url="https://images.peabody.yale.edu/lepsoc/jls/1990s/1999/1999-53(3)99-Grant.pdf", licence="bare counts from a paper's table",
                read="2026-12-27")]


def data():
    rows = json.loads(DATA.read_text())["Caldy Common"]
    return {"main": [(year, 100 * black / (black + other)) for year, black, other in rows]}


def runs(lines, plan):
    return [("main", c) for c in (1970, 1975, 1980, 1985, 1990) if sum(t <= c for t, _ in lines["main"]) >= 5]


@functools.lru_cache(maxsize=None)
def line_through(points, odds):
    return straight([t for t, _ in points], [math.log(p / (100 - p)) if odds else p for _, p in points])


def last_fifteen(known):
    return tuple((t, p) for t, p in known.main if t > known.clock - 15)


@law("selection")
def selection(known, to):
    a, b = line_through(last_fifteen(known), True)
    return 100 / (1 + math.exp(-(a + b * to)))


@law("straight")
def straight_share(known, to):
    a, b = line_through(last_fifteen(known), False)
    return min(max(a + b * to, 0.0), 100.0)


NOTE = ("One place only. Before 1975 the share had hardly moved, so no curve through fifteen years could see the fall; "
        "the best simple guess is chosen afterwards. The yearly factor of the odds did not stay one number, 0.96 around 1970 and 0.81 in the eighties, "
        "so the fifteen years before a clock mix the old force with the new.")
