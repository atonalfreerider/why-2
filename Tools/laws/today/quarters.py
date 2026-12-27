"""The last four reported quarters of each firm and the four before, so that a forecast does not start from a year that is long over.

    python3 Tools/laws/today/quarters.py      SEC filers from data.sec.gov (public data); the others stand in data/quarters-by-hand.json; writes data/quarters.json

Last four quarters = last business year + this year so far - the same months of the year before. Billions of dollars.
"""
import concurrent.futures
import datetime
import json
import pathlib
import re

import requests

HERE = pathlib.Path(__file__).resolve().parent
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/today/sec"
HAND = HERE / "data/quarters-by-hand.json"
REPORTS = ("10-K", "10-Q", "20-F", "40-F", "6-K")                                            # yearly and quarterly reports; a proxy statement repeats the figures rounded


def facts(cik):
    path = RAW / f"{cik}.json"
    if not path.exists():
        path.parent.mkdir(parents=True, exist_ok=True)
        r = requests.get(f"https://data.sec.gov/api/xbrl/companyfacts/CIK{cik:010d}.json", headers={"User-Agent": "research-client"}, timeout=50)
        if r.status_code != 200:
            return None
        path.write_bytes(r.content)
    return json.loads(path.read_text())["facts"]


def day(s):
    return datetime.date.fromisoformat(s)


def spans(book, tag):
    """{(first day, last day): value in billions}, the newest report wins."""
    for part in ("us-gaap", "ifrs-full"):
        units = book.get(part, {}).get(tag, {}).get("units", {})
        if "USD" in units:
            out = {}
            for f in sorted((f for f in units["USD"] if "start" in f and f["form"].startswith(REPORTS)), key=lambda f: f["filed"]):
                out[f["start"], f["end"]] = f["val"] / 1e9
            return out
    return {}


def months(a, b):
    return round((day(b) - day(a)).days / 30.44)


def last_four(v, end):
    """(sum of the last four quarters, the sum of the four before, last day), from a business year that ends on `end`."""
    year = {b: x for (a, b), x in v.items() if 11 <= months(a, b) <= 13}
    near = lambda table, d: next((x for b, x in table.items() if abs((day(b) - d).days) <= 10), None)
    whole = year.get(end) or near(year, day(end))
    before = near(year, day(end) - datetime.timedelta(days=365))
    if whole is None or before is None:
        return None
    so_far = {(months(a, b), b): x for (a, b), x in v.items() if day(b) > day(end) and 0 < (day(a) - day(end)).days <= 10 and months(a, b) in (3, 6, 9)}
    if not so_far:
        return whole, before, end
    n, b = max(so_far, key=lambda k: k[1])
    same = {e: x for (a, e), x in v.items() if months(a, e) == n}
    one = near(same, day(b) - datetime.timedelta(days=365))
    two = near(same, day(b) - datetime.timedelta(days=730))
    if one is None:
        return whole, before, end
    first = near(year, day(end) - datetime.timedelta(days=730))
    return whole + so_far[n, b] - one, (before + one - two) if two is not None and first is not None else None, b


def one(firm):
    if not firm.get("cik"):
        return firm["id"], None
    book = facts(int(firm["cik"]))
    if book is None:
        return firm["id"], None
    how = " ".join(s.get("how", "") for s in firm["sources"] if "sales" in s["for"])
    tag = re.search(r"XBRL tags (\w+) and (\w+)", how)
    if not tag:
        return firm["id"], None
    got = last_four(spans(book, tag.group(1)), firm["sales"][-1]["end"])
    if got is None:
        return firm["id"], None
    kept = last_four(spans(book, tag.group(2)), firm["sales"][-1]["end"]) if not tag.group(2).startswith("IncomeLossFrom") else None
    row = dict(end=got[2], sales=round(got[0], 3), sales_before=None if got[1] is None else round(got[1], 3), source="SEC, data.sec.gov company facts, " + tag.group(1))
    if kept and kept[2] == got[2]:
        row["kept"] = round(kept[0], 3)
    return firm["id"], row


if __name__ == "__main__":
    firms = json.loads((HERE / "firms.json").read_text(encoding="utf-8"))["rows"]
    with concurrent.futures.ThreadPoolExecutor(6) as pool:
        out = {k: v for k, v in pool.map(one, firms) if v}
    if HAND.exists():
        out |= {k: v for k, v in json.loads(HAND.read_text(encoding="utf-8"))["rows"].items()}
    (HERE / "data/quarters.json").write_text(json.dumps(dict(read="2026-12-27", unit="billion dollars", rows=out), indent=1) + "\n", encoding="utf-8")
    for f in firms:
        q = out.get(f["id"])
        s = f["sales"][-1]
        print(f"{f['id']:20} year to {s['end']}: {s['usd_bn']:8.1f}   four quarters to {q['end']}: {q['sales']:8.1f}  before {q['sales_before'] or 0:8.1f}  kept {q.get('kept')}" if q
              else f"{f['id']:20} year to {s['end']}: {s['usd_bn']:8.1f}   -")
