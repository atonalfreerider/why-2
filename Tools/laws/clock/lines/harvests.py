"""Yields of crops by country, from the bulk file of FAOSTAT (crops and livestock products)."""
import collections
import csv
import io
import json
import pathlib
import random
import statistics
import zipfile

import numpy as np
import requests

CACHE = pathlib.Path.home() / ".cache" / "why2-laws"
RAW, LINES = CACHE / "raw" / "lines-harvests", CACHE / "lines"
MOST = 800
URL = "https://bulks-faostat.fao.org/production/Production_Crops_Livestock_E_All_Data_(Normalized).zip"
MEMBER = "Production_Crops_Livestock_E_All_Data_(Normalized).csv"
# 5412 is the yield of crops in kg for each hectare. Item codes that begin with F are sums of crops; area codes from 5000 are regions, 351 is China with
# Hong Kong, Macao and Taiwan added up.


def fetch():
    lines, flags = collections.defaultdict(dict), collections.defaultdict(dict)
    with zipfile.ZipFile(get("faostat.zip", URL)) as z:
        for r in csv.DictReader(io.TextIOWrapper(z.open(MEMBER), "utf-8")):
            if r["Element Code"] != "5412" or r["Item Code (CPC)"].lstrip("'").startswith("F") or int(r["Area Code"]) >= 5000 or r["Area Code"] == "351":
                continue
            if r["Flag"] == "M" or not r["Value"] or float(r["Value"]) <= 0:
                continue
            k = f"{r['Item']}, {r['Area']}"
            lines[k][int(r["Year"])] = float(r["Value"])
            flags[k][int(r["Year"])] = r["Flag"]
    series, out, filled = {}, collections.Counter(), []
    for k in sorted(lines):
        line, holes = stretch(lines[k], 50)
        if line is None:
            out["shorter than 50 years"] += 1
        elif sum(flags[k].get(t) in ("E", "I") for t, _ in line) * 5 > len(line):
            out["more than a fifth estimated or imputed"] += 1
        elif flat(line):
            out["more than a third of steps nought"] += 1
        else:
            series[k] = line
            if holes:
                filled.append(k)
    write("harvests", series, out, filled, source="FAOSTAT, Production: crops and livestock products, element Yield (file of 31 December 2025)", url=URL,
          licence="CC BY 4.0 (FAO statistical database terms of use)",
          how="yield of each crop in each country, sums of crops and regions left out, longest stretch of 50 years or more, nought taken as not known")


def stretch(d, need):
    """The longest run of years without a gap. Only if that is shorter than `need`: holes of at most two years, at most a twentieth in all, filled straight."""
    years, best = sorted(d), []
    run = []
    for t in years:
        run = run + [t] if run and t == run[-1] + 1 else [t]
        best = max(best, run, key=len)
    if len(best) >= need:
        return [(t, d[t]) for t in best], 0
    best = []
    for i, a in enumerate(years):
        for j in range(i, len(years)):
            if j > i and years[j] - years[j - 1] > 3:
                break
            span = years[j] - a + 1
            if (span - (j - i + 1)) * 20 <= span and span > len(best):
                best = list(range(a, years[j] + 1))
    if len(best) < need:
        return None, 0
    known = [t for t in best if t in d]
    fill = dict(zip(best, np.interp(best, known, [d[t] for t in known]).tolist()))
    return [(t, fill[t]) for t in best], len(best) - len(known)


def flat(line):
    """More than a third of all steps are nought."""
    v = [x for _, x in line]
    return sum(a == b for a, b in zip(v, v[1:])) * 3 > len(v) - 1


def get(name, url):
    f = RAW / name
    if not f.exists():
        RAW.mkdir(parents=True, exist_ok=True)
        r = requests.get(url, timeout=900)
        r.raise_for_status()
        f.write_bytes(r.content)
    return f


def write(group, series, out, filled, **about):
    drawn = f"{len(series)} lines fitted"
    if len(series) > MOST:
        series = {k: series[k] for k in random.Random(2712).sample(sorted(series), MOST)}
        drawn += f", {MOST} of them drawn with random.Random(2712)"
    else:
        drawn += ", all taken"
    about["drawn"] = about.pop("how") + f"; {drawn}; left out: {dict(out)}; holes filled in {len(set(filled) & set(series))} of the lines taken."
    data = dict(group=group, kind="amount", read="2026-12-27", **about,
                series={k: [[t, float(f"{v:.6g}")] for t, v in series[k]] for k in sorted(series)})
    LINES.mkdir(parents=True, exist_ok=True)
    (LINES / f"{group}.json").write_text(json.dumps(data), encoding="utf-8")
    print(group, len(series), "lines, median length", statistics.median(map(len, series.values())), "|", data["drawn"])


if __name__ == "__main__":
    fetch()
