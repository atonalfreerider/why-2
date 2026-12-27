"""Wikidata (CC0): every statement "chief executive officer" (P169) with a first day (P580), firm by firm, into cases/data/chiefs.json.

Only numbers and days are kept: no person, no firm. The raw answer stays in the cache. Wikidata writes a bare year as 1 January and says beside it how
exact the date is. What is known only to the month or the year counts as the middle of that stretch, cut so that nobody ends before he began.
"""
import datetime
import json
import pathlib

import requests

URL = "https://query.wikidata.org/sparql"
QUERY = """SELECT ?firm ?who ?start ?startExact ?end ?endExact WHERE {
  ?firm p:P169 ?s . ?s ps:P169 ?who ; pq:P580 ?start ; wikibase:rank ?rank . FILTER(?rank != wikibase:DeprecatedRank)
  OPTIONAL { ?s pqv:P580 ?a . ?a wikibase:timeValue ?start ; wikibase:timePrecision ?startExact . }
  OPTIONAL { ?s pq:P582 ?end . OPTIONAL { ?s pqv:P582 ?b . ?b wikibase:timeValue ?end ; wikibase:timePrecision ?endExact . } } }"""
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/chiefs/p169-exact.json"
OUT = pathlib.Path(__file__).resolve().parent.parent / "data/chiefs.json"


def year(d):
    first = datetime.date(d.year, 1, 1)
    return d.year + (d - first).days / (datetime.date(d.year + 1, 1, 1) - first).days


READ = year(datetime.date(2026, 12, 27))


def stretch(row, name):
    """The first and the last moment of a date known to the day (11), the month (10) or the year (9). None if it is unknown or coarser than a year."""
    try:
        d, exact = datetime.date.fromisoformat(row[name]["value"][:10]), row[name + "Exact"]["value"]
    except (KeyError, ValueError):                                                           # none, "unknown value", or a year before the calendar
        return None
    if exact == "11":
        return year(d), year(d)
    if exact == "10":
        return year(d.replace(day=1)), year((d.replace(day=28) + datetime.timedelta(days=4)).replace(day=1))
    return (float(d.year), d.year + 1.0) if exact == "9" else None


if __name__ == "__main__":
    if not RAW.exists():
        RAW.parent.mkdir(parents=True, exist_ok=True)
        r = requests.get(URL, params=dict(query=QUERY, format="json"), headers={"User-Agent": "research-script/1.0 (python-requests)"}, timeout=200)
        r.raise_for_status()
        RAW.write_bytes(r.content)
    firms, bad = {}, 0
    for r in json.loads(RAW.read_text())["results"]["bindings"]:
        a, b = stretch(r, "start"), stretch(r, "end")
        if a is None or a[0] < 1600 or a[0] > READ or ("end" in r and (b is None or b[1] < a[0])):
            bad += 1
            continue
        start = (a[0] + (min(a[1], b[1]) if b else a[1])) / 2
        end = (max(b[0], start) + b[1]) / 2 if b else None
        key = (r["who"]["value"], a)                                                         # one entry for each person and first day
        old = firms.setdefault(r["firm"]["value"], {}).get(key)
        if old is None or (end is not None and (old[1] is None or end > old[1])):
            firms[r["firm"]["value"]][key] = (start, end)
    units, closed = [], 0
    for _, entries in sorted(firms.items()):
        for start, end in entries.values():
            later = [s for s, _ in entries.values() if s > start]
            if end is None and later:                                                        # no last day, but a newer entry: gone when the next one came
                end, closed = min(later), closed + 1
            if end is not None and end > READ:
                end = None
            units.append([round(start, 3), None if end is None else round(max(end, start + 0.003), 3)])
    units.sort(key=lambda u: (u[0], u[1] or 9999))
    OUT.write_text(json.dumps(units, separators=(",", ":")), encoding="utf-8")
    print(len(units), "entries at", len(firms), "firms;", sum(u[1] is None for u in units), "still there;", closed, "closed by a newer entry;", bad, "dropped")
