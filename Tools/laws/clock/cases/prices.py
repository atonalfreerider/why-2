"""Raw stuffs: the World Bank's yearly prices in constant dollars."""
import json
import math
import pathlib

import fits
from clock import law

SOURCES = [dict(what="yearly prices of 68 goods in 2010 US dollars, 1960 to 2025", source="World Bank, Commodity Price Data (The Pink Sheet), 2 September 2026",
                url="https://www.worldbank.org/en/research/commodity-markets", licence="CC BY 4.0 (World Bank data)", read="2026-12-27")]
CHANGES = [dict(what="the table's index of natural gas and its deflator (the MUV index) are not counted as goods; the averages of crude oil and of tea are. "
                "So from the start, listed only by the check",
                why="an index made of other lines is nothing one can buy; with the gas index counted in, nothing changes (stays 1.00, return 1.14)",
                seen_score=False)]
CLOCKS = list(range(1980, 2021, 5))


def data():
    goods = json.loads((pathlib.Path(__file__).resolve().parent / "data/prices.json").read_text(encoding="utf-8"))
    return {k: [tuple(p) for p in v] for k, v in goods.items()}


def runs(lines, plan):
    return [(k, c) for k in lines for c in CLOCKS if any(t == c for t, _ in lines[k])]


def stretch(line):
    """The last years without a gap."""
    i = len(line) - 1
    while i and line[i][0] - line[i - 1][0] == 1:
        i -= 1
    return line[i:]


@law("return")
def returns(known, to):
    ys = [math.log(x) for _, x in stretch(known.main)]
    if len(ys) < 3:
        return None
    c, a, _ = fits.memory(ys, 1)
    return math.exp(fits.run_memory(ys, c, a, to - known.clock))


@law("half-the-pace")
def half_the_pace(known, to):
    t1, x1 = known.main[-1]
    before = [p for p in known.main[:-1] if p[0] <= t1 - (to - known.clock)]
    t0, x0 = before[-1] if before else known.main[0]
    return x1 * math.exp(0.5 * math.log(x1 / x0) / (t1 - t0) * (to - t1))


NOTE = ("Some goods are near copies of one another (three crude oils and their average, three teas and their average), so there are fewer independent lines "
        "than 68. return says nothing in 13 forecasts: 12 at holes in the Bank's table (Cameroon sawnwood, Thai rice), one where a line through four years "
        "runs away (Japanese gas, 1980). The prices are deflated with the Bank's latest index, not the one known at the clock.")
