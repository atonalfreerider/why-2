"""How long a task a machine can do: METR's 50% time horizon, the best of all models released up to each month."""
import datetime
import json
import math
import pathlib

import fits
from clock import law

SOURCES = [dict(what="release date and 50% time horizon of 26 models, 2019 to April 2026", source="METR, time horizons, version 1.1",
                url="https://metr.org/assets/benchmark_results_1_1.yaml", licence="CC BY 4.0", read="2026-12-27")]
CHANGES = [dict(what="the line is the best model released up to each month, so a truth is what the best machine could do on that day; the plan's straight "
                "line between two records up to a year apart (gap=1.0) is not used. So from the start, listed only by the check",
                why="the question asks for the best machine, and the table knows it for every month. But the winner hangs on it: with the records alone as "
                "the line, and the truth read between two of them, doubling-lately wins with 0.90 and last-pace has 1.04", seen_score=True)]


def data():
    rows = json.loads((pathlib.Path(__file__).resolve().parent / "data/thinking.json").read_text(encoding="utf-8"))
    records = []
    for day, _, minutes in rows:
        d = datetime.date.fromisoformat(day)
        t = d.year + (d.timetuple().tm_yday - 1) / 365.25
        if not records or minutes > records[-1][1]:
            records.append((t, minutes))
    line, m = [], math.ceil(records[0][0] * 12)
    while m / 12 <= records[-1][0]:                           # the best there is, month by month, as far as the table goes
        line.append((m / 12, max(x for t, x in records if t <= m / 12)))
        m += 1
    return {"main": line, "records": records}


@law("doubling")
def doubling(known, to):
    return fits.doubling(known.lines["records"])[0](to)


@law("doubling-lately")
def doubling_lately(known, to):
    records = known.lines["records"]
    lately = [p for p in records if p[0] > known.clock - 1.5]
    return fits.doubling(lately if len(lately) >= 3 else records[-3:])[0](to)


@law("feeds-itself")
def feeds_itself(known, to):
    return fits.feeds_itself(known.lines["records"])[0](to)


@law("limit")
def limit(known, to):
    return fits.limit(known.lines["records"])[0](to)


NOTE = ("Only 15 forecasts can be checked, on 11 truths, and who wins hangs on how the line is read (see CHANGES): this case does not decide between "
        "last-pace and doubling-lately. The line through 1/x hangs on the tiny first records, so feeds-itself has its endless day before every clock and "
        "says nothing anywhere. METR no longer adds to the table; its last value (17 hours, April 2026) lies after the last truth. Old models were measured "
        "later than their clock.")
