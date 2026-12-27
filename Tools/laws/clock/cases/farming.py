"""Fields move into Europe: how far from the first centres the dated sites of early farming reach."""
import json
import math
import pathlib

import numpy as np
from clock import law

SOURCES = [dict(what="735 Neolithic sites with calibrated radiocarbon dates, and ten probable centres of origin (Table S1; its 30 Arabian rows left out)",
                source="Pinhasi, Fort and Ammerman (2005), Tracing the origin and spread of agriculture in Europe, PLoS Biology 3(12) e410",
                url="https://doi.org/10.1371/journal.pbio.0030410", licence="CC BY", read="2026-12-27")]

CHANGES = [dict(what="The first centres are the ten probable centres of origin of the paper (nine early sites and the point of Ammerman and "
                     "Cavalli-Sforza). The line has a point for every 100 years from the first dated site on.",
                why="The plan says 'the first centres' and gives no list and no step.", seen_score=False),
           dict(what="Mended by the second reader: the first version took the raw radiocarbon ages (column J of the table) for calibrated ones. "
                     "Now the calibrated ages (column L) are used; most sites become 700 to 1,000 years older, the oldest up to 1,900.",
                why="The plan's t is the calendar year. A fault of data, not of a law; the first score (won by last-pace) came from the wrong time scale.",
                seen_score=True),
           dict(what="The 30 Arabian rows are left out; what remains are the 735 sites of the paper's own analysis.",
                why="Their 'calibrated' age in the table is the raw age plus 1950, to the year: there is no calendar date for them. With them, dated "
                    "wrongly or by the table's other rows, the order of the laws stays the same (wave 0.94 to 0.96 of the best simple guess).",
                seen_score=True),
           dict(what="The line is carried on to the year -3000 at its last value.",
                why="The plan asks for it (-5000 and 2,000 years on). All sites are dated by -3190, so nine tenths of them lie within the same "
                    "distance ever after. Decided before the new score was seen; without this one forecast the wave stands at 0.88 instead of 0.96.",
                seen_score=True)]

NOTE = ("The measure stays at 150 to 260 km until 7000 BC, runs to 2,600 km by 5000 BC and crawls after that; it tells what was dug and dated as much "
        "as how farming moved, and the centres were picked in 2005, knowing all the dates. The plan calls one kilometre a year a number from peoples of "
        "today, but the paper of 1971 measured it on 53 dated sites of Europe; births and moves of peoples of today give 0.6 to 1.1 (Pinhasi and others "
        "2005). The lead of the wave is not firm: with one clock left out it stands anywhere from 0.81 to 1.19 of the best simple guess.")


def data():
    d = json.loads((pathlib.Path(__file__).resolve().parent / "data/farming.json").read_text(encoding="utf-8"))
    lat, lon, year = (np.array(v, float) for v in zip(*d["sites"]))
    a, b = np.radians(lat), np.radians(lon)
    far = []
    for _, c_lat, c_lon in d["centres"]:
        h = np.sin((a - math.radians(c_lat)) / 2) ** 2 + np.cos(a) * math.cos(math.radians(c_lat)) * np.sin((b - math.radians(c_lon)) / 2) ** 2
        far.append(2 * 6371 * np.arcsin(np.sqrt(h)))
    far = np.min(far, axis=0)
    first = 100 * math.ceil(year.min() / 100)
    return {"main": [(t, float(np.quantile(far[year <= t], 0.9, method="inverted_cdf"))) for t in range(first, -3000 + 1, 100)]}


@law("wave")
def wave(known, to):
    """One kilometre a year from the place reached at the clock, as the plan says (Ammerman and Cavalli-Sforza 1971; where it comes from: see NOTE)."""
    return known.now + 1.0 * (to - known.clock)
