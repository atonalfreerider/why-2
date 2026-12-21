#!/usr/bin/env python3
"""Each land's wealth curve through time, from the World Inequality Database's country files (net personal wealth of adults aged 20 and over,
equal-split; thweal992j thresholds, ahweal992j averages, npopul992i adults, xlcusx999i exchange rate), pooled over a zone's countries.

    python3 Tools/frontier/wealth.py <folder with the WID country CSVs>      # from wid.world/bulk_download/wid_all_data.zip

Writes wealth-curves.json: for every zone and year, what the person stands to own of whom one in 10^t adults owns more (t = 0, .1, .2 ... 5), in
2025 US dollars at market rates. Many country distributions are modelled by WID; the file keeps no more digits than that deserves."""
import collections
import json
import math
import os
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
YEARS = [2025]                 # the files kept hold 2022 to 2025; earlier years move with income per person (build.py)
T = np.round(np.arange(0, 5.01, .1), 2)
WANT = ("npopul992i", "xlcusx999i", "ahweal992j", "thweal992j")


def bins():
    e = [float(i) for i in range(100)] + [99 + i / 10 for i in range(1, 10)] + [99.9 + i / 100 for i in range(1, 10)] + [99.99 + i / 1000 for i in range(1, 10)] + [100.0]
    f = lambda x: ("%.3f" % x).rstrip("0").rstrip(".")
    return [(f(a), f(b), a, b) for a, b in zip(e, e[1:])]


BINS = bins()


def country(path):
    d = collections.defaultdict(dict)
    with open(path, encoding="utf-8", errors="replace") as fh:
        for line in fh:
            p = line.rstrip("\n").split(";")
            if len(p) >= 5 and p[1] in WANT:
                try:
                    d[p[1], p[2]][int(p[3])] = float(p[4])
                except ValueError:
                    pass
    fx = d.get(("xlcusx999i", "p0p100"), {}).get(2025)
    out = {}
    for y in YEARS:
        n = d.get(("npopul992i", "p0p100"), {}).get(y)
        if not fx or not n:
            continue
        lo = [d.get(("thweal992j", f"p{a}p{b}"), {}).get(y) for a, b, _, _ in BINS]
        av = [d.get(("ahweal992j", f"p{a}p{b}"), {}).get(y) for a, b, _, _ in BINS]
        if any(v is None for v in av) or any(v is None for v in lo):
            continue
        out[y] = (n, np.array(lo) / fx, np.array(av) / fx)
    return out


def pool(parts):
    """w at every rank t for countries taken together: people above a wealth, summed, then inverted."""
    grid = np.concatenate([-np.logspace(7, 1, 90), [0], np.logspace(1, 11.4, 700)])
    above = np.zeros_like(grid)
    total = sum(p[0] for p in parts)
    for n, lo, av in parts:
        share = np.array([1 - a / 100 for _, _, a, _ in BINS])     # who owns more than the bin's threshold
        x, s = np.maximum.accumulate(lo), share
        # past the last threshold: a Pareto tail through the last bin's threshold and average
        b = max(1.05, av[-1] / max(x[-1], 1))
        alpha = b / (b - 1)
        tail = s[-1] * (np.maximum(grid, x[-1]) / max(x[-1], 1)) ** -alpha
        ln = np.interp(grid, x, np.log(s), left=0.0)
        above += n * np.where(grid > x[-1], tail, np.exp(ln))
    above /= total
    t = -np.log10(np.clip(above, 1e-12, 1))
    t = np.maximum.accumulate(t) + np.arange(len(t)) * 1e-9
    return np.interp(T, t, grid), total


def main():
    folder = sys.argv[1]
    wealth = json.load(open(os.path.join(HERE, "zone-members.json"), encoding="utf-8"))
    codes = sorted({c for v in wealth.values() for c in v})
    paths = {c: os.path.join(folder, c + ".csv") for c in codes}
    have = {c: p for c, p in paths.items() if os.path.exists(p)}
    with ProcessPoolExecutor(12) as pool_:
        data = dict(zip(have, pool_.map(country, have.values(), chunksize=4)))
    out = {}
    for z, members in wealth.items():
        out[z] = {}
        for y in YEARS:
            parts = [data[c][y] for c in members if c in data and y in data[c]]
            if not parts:
                continue
            w, n = pool(parts)
            sig = lambda v: float(f"{v:.3g}")
            out[z][str(y)] = {"adults": round(n), "countries": len(parts), "w": [sig(v) for v in w]}
    json.dump({"note": __doc__.split("Writes")[0].strip() + " Values: 2025 US$ at market rates. Modelled by WID for many countries.", "source": "https://wid.world/data/", "file": "wid_all_data.zip, 18 December 2026",
               "t": [float(v) for v in T], "zones": out}, open(os.path.join(HERE, "wealth-curves.json"), "w", encoding="utf-8"), indent=0)
    for z in out:
        r = out[z]
        pick = lambda y, t: r[str(y)]["w"][int(round(t * 10))] if str(y) in r else None
        print(f"{z:5s}", {y: r[str(y)]["countries"] for y in YEARS if str(y) in r}, "median", [pick(y, .3) for y in YEARS], "top 1%", [pick(y, 2) for y in YEARS])


if __name__ == "__main__":
    main()
