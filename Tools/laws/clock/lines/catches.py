"""World catch of each species of fish, from FAO global capture production (the countries added up).

Mended by a second helper on 27 December 2026, before any score was seen: a nought that a country marks N (more than nothing, less than half the unit) is known
to be tiny and no hole; it had been taken as missing and in eight lines filled with the straight line between its neighbours."""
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
RAW, LINES = CACHE / "raw" / "lines-catches", CACHE / "lines"
MOST = 800
URL = "https://www.fao.org/fishery/static/Data/Capture_2025.1.0.zip"


def rows(z, name):
    return csv.DictReader(io.TextIOWrapper(z.open(name), "utf-8-sig"))


def fetch():
    total, guessed, tiny = collections.defaultdict(float), collections.defaultdict(float), set()
    with zipfile.ZipFile(get("Capture_2025.1.0.zip", URL)) as z:
        species = {}
        for r in rows(z, "CL_FI_SPECIES_GROUPS.csv"):
            words, english = r["Scientific_Name"].split(), r["Name_En"]
            # one species, not a genus, a family or "not elsewhere included"
            if r["Major_Group"] == "PISCES" and len(words) == 2 and words[1].islower() and words[1].isalpha() and words[1] != "spp" \
                    and "nei" not in english.lower().split():
                species[r["3A_Code"]] = f"{english or r['Scientific_Name']} ({r['3A_Code']})"
        for r in rows(z, "Capture_Quantity.csv"):
            if r["MEASURE"] == "Q_tlw" and r["SPECIES.ALPHA_3_CODE"] in species:
                k, v = (species[r["SPECIES.ALPHA_3_CODE"]], int(r["PERIOD"])), float(r["VALUE"] or 0)
                total[k] += v
                if r["STATUS"] in ("E", "I"):
                    guessed[k] += v
                elif r["STATUS"] == "N":
                    tiny.add(k)
    lines = collections.defaultdict(dict)
    for (name, year), v in total.items():
        if v > 0 or (name, year) in tiny:  # any other nought is a year without a report
            lines[name][year] = v
    series, out, filled = {}, collections.Counter(), []
    out["no catch in any year"] = len(set(species.values()) - set(lines))
    for k in sorted(lines):
        line, holes = stretch(lines[k], 50)
        if line is None:
            out["shorter than 50 years"] += 1
        elif sum(guessed[k, t] > 0.5 * total[k, t] for t, _ in line if (k, t) in total) * 5 > len(line):
            out["in more than a fifth of the years mostly estimated or imputed"] += 1
        elif flat(line):
            out["more than a third of steps nought"] += 1
        else:
            series[k] = line
            if holes:
                filled.append(k)
    write("catches", series, out, filled, source="FAO Fisheries and Aquaculture: global capture production 1950-2023, release 2025.1.0", url=URL,
          licence="CC BY 4.0 (FAO statistical database terms of use)",
          how="live weight in tonnes of each single species of fish, all countries and sea areas added up, longest stretch of 50 years or more "
              "(a nought stands for a catch reported as less than half the unit)")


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
