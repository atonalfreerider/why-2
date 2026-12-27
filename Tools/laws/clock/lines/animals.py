"""Yearly counts of animals from the Global Population Dynamics Database, version 2 (KNB copy, no login).

Mended by a second helper on 27 December 2026, before any score was seen: totals of other lines, lines told twice, weights and marks go out; points that the
database itself refutes are unknown; counts that the source gives as logarithms, and the database gives undone, come in."""
import collections
import csv
import json
import pathlib
import random
import re
import statistics

import numpy as np
import requests

CACHE = pathlib.Path.home() / ".cache" / "why2-laws"
RAW, LINES = CACHE / "raw" / "lines-animals", CACHE / "lines"
MOST = 800
KNB = "https://knb.ecoinformatics.org/knb/d1/mn/v2/object/df35b.{}.1"
TABLES = {"data": 233, "main": 234, "timeperiod": 235, "taxon": 236, "datasource": 237, "biotope": 238, "location": 239}
PHYLA = {"Chordata", "Arthropoda", "Mollusca", "Aschelminthes", "Echinodermata", "Cnidaria (Coelenterata)", "Chaetognatha", "Annelida"}
# Weights and covered ground are not counts; standard scores are not amounts; a ratio or a share of an index is worked out from other numbers.
NO_DIMENSION = ("biomass", "area", "percent")
NO_TRANSFORM = {"Standardised", "Proportion", "x 1000 lbs"}
NO_UNIT = {"Tonnes", "Basal area", "Pounds"}

# From here on numbers of lines (MainID). Each was found by a search over all lines and then looked at.
# Totals of other lines: Novak's say so in their remark, the others were found by adding up.
TOTAL = re.compile("Total catch including")
TOTALS = {
    "1314": "foxes of Norway = 1315 + 1316 + 1317",
    "1971": "sockeye of Bristol Bay = 1981 + 2005 + 2008 + 2026",
    "9215": "muskrats of Canada = the provinces 9216, 9217, 9218, 9223, 9224, 9225",
    "9436": "dickcissels of the whole survey = 9437 and 9438 weighed",
    "9491": "muskrats of Saskatchewan = 10146 + 10147 + 10148, a year apart",
    "9502": "coyotes of the prairies = 243 + 9500 + 9501",
    "9890": "foxes of Canada = 9891 + 9892 and the rest", "9891": "foxes = 352 + 354, a year apart", "9892": "foxes = 345 + 347 + 355, a year apart",
    "20546": "foxes of Labrador = the posts 1318 to 1324",
    "20549": "lynx of the northern department = the districts 9371 to 9376",
}
# The same animals of the same years told twice, but for one factor or a shift of a year or two. The second number is the line that stays, as a rule the longer.
COPIES = {
    "1347": "20537", "1870": "1869", "1974": "1973", "1992": "1993", "2012": "1991", "2017": "2759", "2722": "9704", "6529": "20534", "9489": "445",
    "9490": "437", "9493": "346", "9494": "345", "9495": "355", "9496": "347", "9497": "352", "9498": "348", "9499": "351", "9500": "248", "9503": "281",
    "9688": "20541", "9689": "20542", "9690": "20543", "9713": "2721", "9832": "2721", "10008": "9999", "10047": "10045", "10134": "9641", "10139": "20579",
    "10149": "20537", "10164": "20663", "20544": "9641", "20547": "2721", "20552": "9706",
}
NO_COUNT = {
    "1683": "worked out by a model of the stock",
    "7116": "weight, cover, standard score or share",  # its remark counts in tonnes
    **dict.fromkeys(("7052", "7053", "7054", "7055", "7056"), "marks from 1 to 5"),
    **dict.fromkeys(("9308", "10061", "10063", "10064", "10140"), "logarithm wrongly undone"),  # up to 10^22, or not the power of ten of what is given
}
# Years taken as unknown. 9391 reconstructed; 9402 and 9403 averages over several years. In the others the total of the same book refutes the point: the total
# less all other parts leaves eight times as much or as little, or more (a digit lost or doubled, or thousands cut off as for the beavers of 1978). 348 and 351
# have a nought where the other book has skins.
UNKNOWN = {
    "9391": range(1947, 1958), "9402": range(1866, 1879), "9403": range(1866, 1879),
    "138": [1954], "144": [1978], "145": [1978], "146": [1978], "149": [1960], "203": [1960], "280": [1931], "281": [1928], "348": [1956], "351": [1940],
    "355": [1964], "370": [1967], "387": [1973], "406": [1947], "437": [1921],
}


def table(name):
    with open(get(f"{name}.csv", KNB.format(TABLES[name])), encoding="latin-1", newline="") as f:
        return list(csv.DictReader(f))


def fetch():
    main, taxon, place = table("main"), {r["TaxonID"]: r for r in table("taxon")}, {r["LocationID"]: r for r in table("location")}
    rows = collections.defaultdict(list)
    for r in table("data"):
        rows[r["MainID"]].append(r)
    series, out, filled, seen = {}, collections.Counter(), [], set()
    for m in sorted(main, key=lambda m: int(m["MainID"])):
        t = taxon[m["TaxonID"]]
        if t["TaxonomicPhylum"] not in PHYLA:
            out["not an animal"] += 1
            continue
        if m["SamplingFrequency"] != "1":
            out["not counted once a year"] += 1
            continue
        if any(w in m["SourceDimension"].lower() for w in NO_DIMENSION) or m["SamplingUnits"] in NO_UNIT or m["SourceTransform"] in NO_TRANSFORM:
            out["weight, cover, standard score or share"] += 1
            continue
        d, unknown = {}, set(UNKNOWN.get(m["MainID"], ()))
        for r in rows[m["MainID"]]:
            # In nine places the database has multiplied a count by a thousand, each time where the count happens to equal the number of its own line.
            own = r["Population"] == m["MainID"] and m["SourceTransform"] == "None"
            try:
                year, v = int(r["SampleYear"]), float(r["Population" if own else "PopulationUntransformed"])
            except ValueError:
                continue
            if year == 9999:
                continue
            if year in d:
                unknown.add(year)
            d[year] = v
        if len(unknown & set(d)) == len(d) > 0:
            out["two values in one year"] += 1
            continue
        d = {year: v for year, v in d.items() if year not in unknown}
        if not d or min(d.values()) < 0:
            out["empty or below nought"] += 1
            continue
        line, holes = stretch(d, 25)
        if line is None:
            out["shorter than 25 years"] += 1
        elif flat(line):
            out["more than a third of steps nought"] += 1
        elif tuple(line) in seen or m["MainID"] in COPIES:
            seen.add(tuple(line))
            out["told twice"] += 1
        elif TOTAL.search(m["Notes"]) or m["MainID"] in TOTALS:
            seen.add(tuple(line))
            out["a total of other lines"] += 1
        elif m["MainID"] in NO_COUNT:
            out[NO_COUNT[m["MainID"]]] += 1
        else:
            seen.add(tuple(line))
            name = f"{t['TaxonName']}, {place[m['LocationID']]['ExactName']} ({m['MainID']})"
            series[name] = line
            if holes:
                filled.append(name)
    write("animals", series, out, filled, source="Global Population Dynamics Database, version 2 (NERC Centre for Population Biology, 2010)",
          url="https://knb.ecoinformatics.org/view/doi:10.5063/F1BZ63Z8", licence="CC BY 4.0",
          how="yearly series of animals that are counts, densities or indices of abundance, longest stretch of 25 years or more "
              f"(in {len(UNKNOWN)} lines years that the source reconstructs, averages or itself refutes are taken as unknown)")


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
