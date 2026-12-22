#!/usr/bin/env python3
"""Fetches the country panel (DATA.md, "panel") and writes data/panel.json.

Countries by year, 1960 to 2025, ISO3 codes, economies with more than a million people.
Nothing is filled in or spliced: each line comes from one source, and gaps stay gaps.
"""
import csv
import io
import json
import os
import time
import urllib.request
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.expanduser("~/.cache/why2-frontier-build/keep/predict/year/raw")
MADE = "2026-12-22"
FIRST, LAST = 1960, 2025

WB_LICENCE = "CC BY 4.0 (World Bank, World Development Indicators)"
OWID_LICENCE = "CC BY 4.0 (Our World in Data); the named first sources keep their own terms"


def fetch(name, url):
    """The raw file if it is there and less than two days old, else fetched anew."""
    path = os.path.join(RAW, "panel_" + name)
    if os.path.exists(path) and time.time() - os.path.getmtime(path) < 2 * 86400:
        with open(path, "rb") as f:
            return f.read()
    for attempt in range(3):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
            with urllib.request.urlopen(req, timeout=50) as r:
                data = r.read()
            break
        except Exception:
            if attempt == 2:
                raise
            time.sleep(3)
    with open(path + ".part", "wb") as f:
        f.write(data)
    os.replace(path + ".part", path)
    return data


def wb_url(code):
    return "https://api.worldbank.org/v2/country/all/indicator/%s?format=json&per_page=20000" % code


def wb(code):
    """{iso3: {year: value}} and the day the World Bank last changed the table."""
    head, rows = json.loads(fetch("wb_%s.json" % code, wb_url(code)))
    if head["pages"] != 1:
        raise RuntimeError(code + ": more than one page")
    out = {}
    for x in rows:
        if x["value"] is not None:
            out.setdefault(x["countryiso3code"], {})[int(x["date"])] = float(x["value"])
    return out, head.get("lastupdated")


def owid_url(slug):
    return "https://ourworldindata.org/grapher/%s.csv?v=1&csvType=full&useColumnShortNames=true" % slug


def owid(slug):
    text = fetch("owid_%s.csv" % slug, owid_url(slug)).decode("utf-8")
    rows = csv.reader(io.StringIO(text))
    head = next(rows)
    if len(head) < 4 or head[1].lower() != "code":
        raise RuntimeError(slug + ": unexpected columns %s" % head)
    out = {}
    for r in rows:
        if r[3] != "":
            code = "XKX" if r[1] == "OWID_KOS" else r[1]
            out.setdefault(code, {})[int(r[2])] = float(r[3])
    return out


# key: (tier, name, unit, kind, what a rise means, digits)
# World Bank lines: indicator code, first source, note.
WB_LINES = {
    "people": ("life", "People", "persons", "amount", "more people", 0, "SP.POP.TOTL",
               "UN, national offices, Eurostat", "Recent years are estimates."),
    "fertility": ("life", "Children per woman", "births per woman", "amount", "more children born", 3, "SP.DYN.TFRT.IN",
                  "UN World Population Prospects, national offices", ""),
    "life": ("life", "Length of life at birth", "years", "amount", "people live longer", 2, "SP.DYN.LE00.IN",
             "UN World Population Prospects, national offices", ""),
    "under5": ("life", "Children who die before five", "per 1000 births", "amount", "more children die", 2, "SH.DYN.MORT",
               "UN Inter-agency Group for Child Mortality Estimation", "Modelled estimates, smoothed by the source."),
    "working_age": ("life", "Share aged 15 to 64", "percent of people", "share", "more of working age", 3,
                    "SP.POP.1564.TO.ZS", "UN World Population Prospects", "Recent years are estimates."),
    "cereal": ("life", "Cereal yield", "kg per hectare", "amount", "more grain per field", 1, "AG.YLD.CREL.KG",
               "FAO", ""),
    "output": ("mind", "Output per person", "constant 2015 US dollars", "amount", "richer per head", 1, "NY.GDP.PCAP.KD",
               "national accounts, OECD, World Bank", "Growth follows each country's own accounts."),
    "invested": ("mind", "Share of output invested", "percent of GDP", "share", "more is invested", 3, "NE.GDI.FTOT.ZS",
                 "national accounts, OECD, World Bank", "Gross fixed capital formation, without stocks of goods. Noughts and less left out: "
                 "in the source they mostly stand for missing years."),
    "exported": ("mind", "Exports against output", "percent of GDP", "amount", "more is exported", 3, "NE.EXP.GNFS.ZS",
                 "national accounts, OECD, World Bank",
                 "Goods and services. Can pass 100 where goods pass through, so not a share."),
    "urban": ("mind", "Share living in towns", "percent of people", "share", "more live in towns", 3,
              "SP.URB.TOTL.IN.ZS", "UN World Urbanization Prospects", "Countries draw the line of a town differently."),
    "internet": ("mind", "Share on the internet", "percent of people", "share", "more are online", 3, "IT.NET.USER.ZS",
                 "International Telecommunication Union", "Starts in 1990. The newest year has few countries. Holds true noughts and hundreds: take care with odds."),
    "nonfarm": ("mind", "Share of work outside farming", "percent of employed", "share", "fewer work on farms", 3,
                "SL.AGR.EMPL.ZS", "International Labour Organization, modelled estimates",
                "100 less the share in farming, forestry and fishing. Modelled, from 1991; the newest years are nowcasts."),
}

# OWID lines: slug, first source, licence, note, last year to keep.
OWID_LINES = {
    "energy": ("matter", "Energy used per person", "kWh per person", "amount", "more energy used", 1,
               "per-capita-energy-use", "Energy Institute Statistical Review 2026; US EIA; UN population",
               OWID_LICENCE, "Total energy supply, without traditional biomass. Noughts left out.", LAST),
    "electricity": ("matter", "Electricity made per person", "kWh per person", "amount", "more electricity made", 1,
                    "per-capita-electricity-generation", "Ember 2026; Energy Institute 2026", OWID_LICENCE,
                    "Generation, not use. Noughts left out.", LAST),
    "co2": ("matter", "Carbon dioxide per person", "tonnes per person", "amount", "more carbon dioxide", 4,
            "co-emissions-per-capita", "Global Carbon Budget 2026", OWID_LICENCE,
            "From fossil fuels and industry, without land use. Noughts left out.", LAST),
    "warmth": ("matter", "Warmth against the usual", "degrees C from the 1991-2020 mean", "plain", "warmer than usual", 3,
               "annual-temperature-anomalies", "Copernicus ERA5 (contains modified Copernicus Climate Change Service information 2026)",
               "CC BY 4.0 (Our World in Data); Copernicus licence, free with attribution",
               "Air over land, each country against itself. Unsure for very small countries. 2026 left out.", LAST),
    "school": ("mind", "Years of school", "years, adults 25 and older", "amount", "more schooling", 3,
               "average-years-of-schooling", "UNDP, Human Development Report 2026",
               "CC BY 3.0 IGO (UNDP), passed on by Our World in Data",
               "From 1990. The source draws lines between surveys. 2024 and 2025 are left out because "
               "most countries there only repeat 2023.", 2023),
    "school_long": ("mind", "Years of school, long line", "years, ages 15 to 64", "amount", "more schooling", 3,
                    "mean-years-of-schooling-long-run", "Lee and Lee 2016; Barro and Lee 2015", OWID_LICENCE,
                    "Every five years, to 2010. Later values in the source are projections and left out. "
                    "Do not join to 'school': the ages differ.", 2010),
}

PATENTS = "IP.PAT.RESD"


def main():
    os.makedirs(RAW, exist_ok=True)
    codes = [v[6] for v in WB_LINES.values()] + [PATENTS]
    with ThreadPoolExecutor(6) as pool:
        wbs = dict(zip(codes, pool.map(wb, codes)))
        keys = list(OWID_LINES)
        owids = dict(zip(keys, pool.map(lambda k: owid(OWID_LINES[k][6]), keys)))
    countries = json.loads(fetch("wb_countries.json", "https://api.worldbank.org/v2/country?format=json&per_page=400"))[1]
    economies = {c["id"] for c in countries if c["region"]["id"] != "NA"}
    people = wbs["SP.POP.TOTL"][0]
    keep = {c for c in economies if c in people and people[c][max(people[c])] > 1e6}
    keep.add("TWN")  # not listed by the World Bank; Our World in Data has it

    lines = {}

    def add(key, spec, values, source, url, licence, note, last=LAST):
        tier, name, unit, kind, up, digits = spec
        out = {}
        for c in sorted(keep & set(values)):
            pts = []
            for y in sorted(values[c]):
                v = values[c][y]
                if FIRST <= y <= last and not (kind == "amount" and v <= 0 and key != "patents"):
                    pts.append([y, int(round(v)) if digits == 0 else round(v, digits)])
            if pts:
                out[c] = pts
        lines[key] = {"tier": tier, "name": name, "unit": unit, "kind": kind, "up": up,
                      "newest": str(max(p[-1][0] for p in out.values())), "source": source, "url": url,
                      "licence": licence, "note": note, "values": out}

    for key, v in OWID_LINES.items():
        add(key, v[:6], owids[key], v[7] + ", through Our World in Data", owid_url(v[6]), v[8], v[9], v[10])
    for key, v in WB_LINES.items():
        data, changed = wbs[v[6]]
        if key == "nonfarm":
            data = {c: {y: 100.0 - x for y, x in s.items()} for c, s in data.items()}
        if key == "invested":
            data = {c: {y: x for y, x in s.items() if x > 0} for c, s in data.items()}
        add(key, v[:6], data, "%s, through the World Bank, %s (table of %s)" % (v[7], v[6], changed),
            wb_url(v[6]), WB_LICENCE, v[8])
    patents, changed = wbs[PATENTS]
    per_million = {c: {y: x / people[c][y] * 1e6 for y, x in s.items() if y in people.get(c, {})}
                   for c, s in patents.items()}
    add("patents", ("mind", "Patents by residents per million", "applications per million people", "amount",
                    "more invented at home", 3), per_million,
        "World Intellectual Property Organization, through the World Bank, %s divided by SP.POP.TOTL (table of %s)"
        % (PATENTS, changed), wb_url(PATENTS), WB_LICENCE,
        "Applications, not grants, from 1980. A nought is a counted nought: take care with logarithms.")

    order = ["energy", "electricity", "co2", "warmth", "people", "fertility", "life", "under5", "working_age",
             "cereal", "output", "invested", "exported", "urban", "internet", "school", "school_long",
             "patents", "nonfarm"]
    path = os.path.join(HERE, "data", "panel.json")
    with open(path + ".part", "w") as f:
        json.dump({"made": MADE, "lines": {k: lines[k] for k in order}}, f, separators=(",", ":"), ensure_ascii=False)
    os.replace(path + ".part", path)
    for k in order:
        v = lines[k]["values"]
        ys = [p[0] for s in v.values() for p in s]
        newest = max(ys)
        print("%-12s %3d countries %6d points %d-%d, %d in the newest year"
              % (k, len(v), len(ys), min(ys), newest, sum(y == newest for y in ys)))
    print(len(keep), "countries,", os.path.getsize(path), "bytes")


if __name__ == "__main__":
    main()
