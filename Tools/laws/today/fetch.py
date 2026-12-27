"""Tables that the laws for today learn from (learn.py). Fetches, cuts to what is needed, writes small files into data/.

    python3 Tools/laws/today/fetch.py

World Bank, World Development Indicators (CC BY 4.0): output for each head, constant dollars, all countries, 1960 on.
Our World in Data from V-Dem (CC BY 4.0): Regimes of the World by country and year.
UCDP/PRIO Armed Conflict Dataset 26.1 (CC BY 4.0): wars between states with a thousand dead in a year.
UCDP Conflict Onset Dataset 25.1 (CC BY 4.0): which states there were in each year since 1946, with their numbers.
Wikidata (CC0): chief executives by firm, with first day, last day and birth; only numbers are kept.
"""
import csv
import io
import json
import pathlib
import sys
import zipfile

import requests

HERE = pathlib.Path(__file__).resolve().parent
RAW = pathlib.Path.home() / ".cache/why2-laws/raw"
CACHE = RAW / "today"
sys.path.insert(0, str(HERE.parent / "clock/cases/fetch"))
AGENT = {"User-Agent": "research-client"}


def get(name, url, **params):
    path = CACHE / name
    if not path.exists():
        path.parent.mkdir(parents=True, exist_ok=True)
        r = requests.get(url, params=params, headers=AGENT, timeout=250)
        r.raise_for_status()
        path.write_bytes(r.content)
    return path


def put(name, x):
    out = HERE / "data" / name
    out.parent.mkdir(exist_ok=True)
    out.write_text(json.dumps(x, separators=(",", ":")) + "\n", encoding="utf-8")
    print(name, out.stat().st_size // 1000, "kB")


def world_bank():
    land = json.loads(get("wb-countries.json", "https://api.worldbank.org/v2/country/all", format="json", per_page=400).read_text())[1]
    real = {c["id"] for c in land if c["region"]["id"] != "NA"}
    rows = json.loads(get("wb-heads.json", "https://api.worldbank.org/v2/country/all/indicator/NY.GDP.PCAP.KD", format="json", per_page=25000).read_text())[1]
    out = {}
    for r in rows:
        if r["countryiso3code"] in real and r["value"]:
            out.setdefault(r["countryiso3code"], []).append([int(r["date"]), round(r["value"], 1)])
    put("output-heads.json", {k: sorted(v) for k, v in sorted(out.items())})


def maddison():
    from incomes import RAW as BOOK, rows
    it, out = rows(BOOK, 5), {}
    assert list(next(it).values()) == ["countrycode", "country", "region", "year", "gdppc", "pop"]
    for r in it:
        if r.get("E") and int(r["D"]) >= 1950:
            out.setdefault(r["A"], []).append([int(r["D"]), round(float(r["E"]), 1), round(float(r["F"]) / 1000, 2) if r.get("F") else None])
    put("maddison.json", {k: sorted(v) for k, v in sorted(out.items())})


def regimes():
    kinds = ["Closed autocracy", "Electoral autocracy", "Electoral democracy", "Liberal democracy"]
    path = get("regime.csv", "https://ourworldindata.org/grapher/political-regime.csv", v=1, csvType="full", useColumnShortNames="true")
    out = {}
    with path.open(encoding="utf-8", newline="") as f:
        for r in csv.DictReader(f):
            if len(r["code"]) == 3 and int(r["year"]) >= 1945:
                out.setdefault(r["code"], []).append([int(r["year"]), kinds.index(r["regime_row_owid"])])
    put("regimes.json", {k: sorted(v) for k, v in sorted(out.items())})


def wars():
    """For each state (Gleditsch and Ward's number): the years of wars between states in which it stood on one side itself, first years only."""
    z = zipfile.ZipFile(RAW / "wars/ucdp.zip")
    rows = list(csv.DictReader(io.TextIOWrapper(z.open(z.namelist()[0]), encoding="utf-8-sig")))
    years = {}
    for r in rows:
        if r["type_of_conflict"] == "2" and r["intensity_level"] == "2":
            for side in (r["gwno_a"], r["gwno_b"]):
                for g in side.split(","):
                    years.setdefault(int(g), {}).setdefault(r["conflict_id"], []).append(int(r["year"]))
    began = {}
    for g, wars_ in years.items():
        first = []
        for v in wars_.values():
            v = sorted(set(v))
            first += [y for i, y in enumerate(v) if i == 0 or y - v[i - 1] > 5]                # after five quiet years it is a new one
        began[g] = sorted(first)
    put("wars.json", {str(k): v for k, v in sorted(began.items())})


def states():
    """Which states there were: {number: the first and the last year of each stretch}."""
    path = get("ucdp-interstate-country-onset-251.csv", "https://ucdp.uu.se/downloads/onset/ucdp-interstate-country-onset-251.csv")
    there = {}
    for r in csv.DictReader(path.open(encoding="utf-8-sig")):
        there.setdefault(r["gwno_a"], set()).add(int(r["year"]))
    put("states-by-year.json", {k: sorted(y for y in v if y - 1 not in v or y + 1 not in v) for k, v in there.items()})


def chiefs():
    from chiefs import QUERY, RAW as BOOK, stretch, year
    import datetime
    q = "SELECT DISTINCT ?who ?born WHERE { ?firm p:P169 ?s . ?s ps:P169 ?who ; pq:P580 ?start . ?who wdt:P569 ?born }"
    born = {}
    for r in json.loads(get("chiefs-born.json", "https://query.wikidata.org/sparql", query=q, format="json").read_text())["results"]["bindings"]:
        try:
            born[r["who"]["value"]] = datetime.date.fromisoformat(r["born"]["value"][:10]).year + 0.5
        except ValueError:
            pass
    read, firms = year(datetime.date(2026, 12, 27)), {}
    for r in json.loads(BOOK.read_text())["results"]["bindings"]:
        a, b = stretch(r, "start"), stretch(r, "end")
        if a is None or a[0] < 1900 or a[0] > read or ("end" in r and (b is None or b[1] < a[0])):
            continue
        start = (a[0] + (min(a[1], b[1]) if b else a[1])) / 2
        end = (max(b[0], start) + b[1]) / 2 if b else None
        old = firms.setdefault(r["firm"]["value"], {}).get((r["who"]["value"], a))
        if old is None or (end is not None and (old[1] is None or end > old[1])):
            firms[r["firm"]["value"]][r["who"]["value"], a] = (start, end)
    units = []
    for n, (_, entries) in enumerate(sorted(firms.items())):
        if len(entries) < 3:                                                                 # somebody keeps this list
            continue
        for (who, _), (start, end) in entries.items():
            later = [s for s, _ in entries.values() if s > start]
            if end is None and later:
                end = min(later)
            units.append([n, round(start, 2), None if end is None or end > read else round(max(end, start + 0.01), 2), born.get(who)])
    put("chiefs.json", sorted(units, key=lambda u: (u[0], u[1])))
    print("  chiefs", len(units), "at", len({u[0] for u in units}), "firms;", sum(u[3] is not None for u in units), "with a birth;", sum(u[2] is None for u in units), "still there")


if __name__ == "__main__":
    for step in (world_bank, maddison, regimes, wars, states, chiefs):
        if len(sys.argv) < 2 or step.__name__ in sys.argv[1:]:
            step()
