"""Reported cases of measles by country and year, from the Global Health Observatory of the WHO."""
import collections
import json
import pathlib
import random
import statistics

import numpy as np
import requests

CACHE = pathlib.Path.home() / ".cache" / "why2-laws"
RAW, LINES = CACHE / "raw" / "lines-measles", CACHE / "lines"
MOST = 800
URL = "https://ghoapi.azureedge.net/api/WHS3_62"


def fetch():
    lines = collections.defaultdict(dict)
    for r in json.loads(get("gho.json", URL).read_text(encoding="utf-8"))["value"]:
        if r["SpatialDimType"] == "COUNTRY" and r["NumericValue"] is not None:
            lines[r["SpatialDim"]][int(r["TimeDim"])] = float(r["NumericValue"])
    series, out, filled = {}, collections.Counter(), []
    for k in sorted(lines):
        line, holes = stretch(lines[k], 35)
        if line is None:
            out["shorter than 35 years"] += 1
        elif flat(line):
            out["more than a third of steps nought"] += 1
        else:
            series[k] = line
            if holes:
                filled.append(k)
    write("measles", series, out, filled, source="WHO Global Health Observatory, indicator WHS3_62, measles: number of reported cases", url=URL,
          licence="WHO terms and conditions for its datasets: free to use for public health with credit to WHO and the countries, not to be sold or altered",
          how="reported cases for each country (three-letter code), longest stretch of 35 years or more")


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
