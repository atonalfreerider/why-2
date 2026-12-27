#!/usr/bin/env python3
"""Join parts/ into ways.json, narrow.json and weight.json (order R25).

The parts are read and never written. Every list entry gets the same field names; what a part
does not have is null. Money in US dollars of one year also gets `usd2025`, by CPI-U."""
import json
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent

# CPI-U, US city average, annual averages of the Bureau of Labor Statistics, as printed by the
# Federal Reserve Bank of Minneapolis (bls.gov refused the program). Read 2026-12-27.
# 2026 is the bank's figure for a year not yet over.
CPI_URL = ("https://www.minneapolisfed.org/about-us/monetary-policy/inflation-calculator/"
           "consumer-price-index-1913-")
CPI = dict(zip(range(1986, 2027), [
    109.6, 113.6, 118.3, 124.0, 130.7, 136.2, 140.3, 144.5, 148.2, 152.4, 156.9, 160.5, 163.0,
    166.6, 172.2, 177.1, 179.9, 184.0, 188.9, 195.3, 201.6, 207.3, 215.3, 214.5, 218.1, 224.9,
    229.6, 233.0, 236.7, 237.0, 240.0, 245.1, 251.1, 255.7, 258.8, 271.0, 292.7, 304.7, 313.7,
    321.9, 333.2]))

GROUPS = {
    1: ["hired-specialist", "specialist-for-hire", "adviser-to-firms", "public-grants"],
    2: ["new-firm-own-money", "new-firm-venture", "software-subscription-small", "buy-small-firm"],
    3: ["teach_online", "own_audience", "works", "tools_free_few_pay"],
    4: ["shares-broad-or-single", "homes-and-land", "patents-and-licences",
        "public-office-and-civic-posts"],
}

BASE = ["what", "who", "value", "unit", "year", "how", "source", "url", "url2", "read", "basis",
        "note", "compare", "table", "usd2025"]
POINTS = ["p10", "p25", "p50", "p75", "p90", "p99", "mean", "maximum"]
FIELDS = {
    "tries": BASE,
    "reach": BASE + ["mark", "after_years", "share", "share_high", "n", "mark_usd2025"],
    "spread": BASE + POINTS + [p + "_usd2025" for p in POINTS],
    "first_money": BASE, "needs": BASE, "takes": BASE, "drift": BASE, "alike_numbers": BASE,
    "other": BASE,
    "raises": BASE + ["size", "how_found", "strength"],
}
SHEET = ["source", "url", "url2", "read", "basis"]


def money_year(unit, year):
    """The year whose dollars the number is in, or None where one year cannot be told."""
    unit = str(unit or "")
    if not re.match(r"(billion |million )?(US )?(USD|dollars)\b", unit):
        return None
    if re.search(r"since the start", unit):
        return None  # a sum over several years
    base = re.search(r"dollars of (\d{4})\b|in (\d{4}) dollars", unit)
    if base:
        return int(base.group(1) or base.group(2))
    s = str(year)
    years = set(re.findall(r"(?:19|20)\d\d", s))
    if len(years) != 1 or re.search(r"\bto\b|before|since|class|about", s):
        return None
    return int(years.pop())


def to_2025(value, year):
    if year not in CPI or isinstance(value, bool) or not isinstance(value, (int, float)):
        return None
    v = value * CPI[2025] / CPI[year]
    return round(v) if abs(v) >= 100 else round(v, 2)


AMOUNT = re.compile(r"(\d[\d,]*(?:\.\d+)?|\ba\b)( million| billion)? (dollars|USD|EUR|rupees|a year)")


def mark_amount(mark):
    """(amount, currency) of the money a mark names, or None."""
    m = AMOUNT.search(mark)
    if not m or (m.group(1) == "a" and not m.group(2)):
        return None
    n = 1.0 if m.group(1) == "a" else float(m.group(1).replace(",", ""))
    n *= {" million": 1e6, " billion": 1e9, None: 1}[m.group(2)]
    cur = {"a year": "dollars", "USD": "dollars"}.get(m.group(3), m.group(3))
    return n, cur


def entry(kind, src, **over):
    d = dict(src)
    d.update(over)
    for k in ("platform", "kind", "where"):
        if k in d:
            d["who"] = d.get("who") or d[k]
            del d[k]
    notes = [d.get("note")]
    for k, label in (("mended", "mended"), ("added", "added")):
        if d.get(k):
            notes.append(f"{label}: {d.pop(k)}")
    d["note"] = "; ".join(str(n) for n in notes if n) or None
    for k in ("also", "source2"):
        if d.get(k):
            d["url2"] = d.pop(k)
    out = {k: d.pop(k, None) for k in FIELDS[kind]}
    rest = {k: v for k, v in d.items() if k not in ("mended", "added", "also", "source2", "licence")}
    if rest:
        raise SystemExit(f"field not carried over in {kind}: {sorted(rest)} of {src}")
    y = money_year(out["unit"], out["year"])
    out["usd2025"] = to_2025(out["value"], y)
    if kind == "spread":
        for p in POINTS:
            out[p + "_usd2025"] = to_2025(out[p], y)
    return out


def reach_entry(part, x):
    d = dict(x)
    if part == "audience":
        d["who"] = d.pop("platform", None) or d.pop("kind", None)
        d["n"] = d.pop("count")
        d["unit"] = "percent"
    elif part == "hired":
        d["who"] = d.pop("population")
        d.pop("ladder", None)
        assert d["unit"] == "share"
        d["unit"] = "percent"
        for k in ("share", "share_high"):
            if d.get(k) is not None:
                d[k] = round(d[k] * 100, 3)
    else:
        if "counted" in d:
            d["who"] = d.pop("counted")
        if d["unit"] == "percent":
            d["share"] = d.get("share", d.get("value"))
            d.pop("value", None)
    out = entry("reach", d)
    money = mark_amount(out["mark"])
    y = out["year"]
    if money and money[1] == "dollars" and "since the start" not in out["mark"]:
        out["mark_usd2025"] = to_2025(money[0], money_year("dollars", y))
    return out


def spreads(row):
    """The spread as a list of rows with p10 to p99, whatever shape the part has."""
    s = row["spread"]
    if isinstance(s, list):
        return [entry("spread", x) for x in s], []
    out, other = [], []
    names = {"lowest_tenth": "p10", "lowest_quarter": "p25", "middle": "p50",
             "best_quarter": "p75", "best_tenth": "p90", "best_hundredth": "p99", "mean": "mean"}

    def table(node, who, year, extra_note=None):
        cells = {p: node[k] for k, p in names.items() if isinstance(node.get(k), dict)}
        if not cells:
            return
        first = cells.get("p50") or next(iter(cells.values()))
        d = {k: first.get(k) for k in ("unit", "year", "how", "source", "url", "read", "basis")}
        d.update({p: c["value"] for p, c in cells.items()})
        d["who"], d["note"] = who, "; ".join(n for n in (node.get("note"), extra_note) if n)
        d["year"] = d["year"] or year
        out.append(entry("spread", d))

    def single(x, who, what=None, point="p50"):
        d = {k: v for k, v in x.items() if k != "value"}
        d.update({point: x["value"], "who": who, "what": what})
        out.append(entry("spread", d))

    table(s, s.get("who"), s.get("year"))
    for key, v in s.items():
        if key in names or key in ("who", "year", "note"):
            continue
        if key == "middle_incorporated":
            single(v, "self-employed with an incorporated firm")
        elif key == "compare":
            for x in v:
                single(x, "for comparison: employees, not those who tried")
        elif key == "pay_a_year":
            for x in v:
                single(x, "founders or heads still there and paid; see how")
        elif key == "winners":
            single(v, "only heads who sold with a gain")
        elif key == "new_owners_france":
            table(v, v["who"], v.get("year"))
        elif key == "tax_returns":
            single(v["mean"], v["who"], point="mean")
            out[-1]["table"] = v["by_sales"]
            for k2, x in v.items():
                if isinstance(x, dict) and k2 != "mean":
                    other.append(entry("other", x, what=k2, who=v["who"]))
        elif key in ("listed_products", "lone_founders"):
            for k2, x in v.items():
                if isinstance(x, dict):
                    other.append(entry("other", x, what=f"{key}: {k2}", who=v["who"]))
        elif key == "share_of_the_firm":
            other.append(entry("other", v, what=key, who=s["who"]))
        else:
            raise SystemExit(f"spread field not known: {key}")
    return out, other


def named(kind, value):
    """needs and first_money: a list, or a dict of named entries with notes beside them."""
    if isinstance(value, list):
        return [entry(kind, x) for x in value], None
    out, notes = [], []
    sheet = {k: value.get(k) for k in ("source", "url", "url2", "read", "basis")}
    for k, v in value.items():
        if v is None or k in sheet or k == "year":
            continue
        if k.endswith("note"):
            notes.append(v)
        elif isinstance(v, dict) and "value" in v:
            out.append(entry(kind, v, what=k))
        elif isinstance(v, dict):  # a table of its own
            src = {x: v.get(x) for x in ("source", "url", "read", "basis", "note", "mended", "added", "how", "year")}
            body = {x: y for x, y in v.items() if x not in src and x not in ("what", "counted")}
            out.append(entry(kind, src, what=v.get("what", k), who=v.get("counted"), table=body))
        elif isinstance(v, list) and v and isinstance(v[0], dict):
            out.extend(entry(kind, x, what=k) for x in v)
        else:  # words only, under the source of the whole block
            for text in v if isinstance(v, list) else [v]:
                out.append(entry(kind, dict(sheet, year=value.get("year")), what=k, value=text))
    return out, " ".join(notes) or None


def text(v):
    return " ".join(v) if isinstance(v, list) else v


def way(part, row):
    r = dict(row)
    out = {k: r.pop(k) for k in ("id", "name", "what")}
    out["group"] = next(g for g, ids in GROUPS.items() if out["id"] in ids)
    r.pop("group", None)
    notes = {k: r.pop(k, None) for k in ("tries_note", "spread_note", "takes_note", "drift_note")}
    out["tries"] = [entry("tries", x) for x in r.pop("tries")]
    out["reach"] = sorted((reach_entry(part, x) for x in r.pop("reach")),
                          key=lambda e: (str(e["who"]), str(e["year"]), e["after_years"] or 0,
                                         (mark_amount(e["mark"]) or (0, ""))[0], e["mark"]))
    out["spread"], other = spreads(r)
    r.pop("spread")
    out["first_money"], out["first_money_note"] = named("first_money", r.pop("first_money"))
    out["needs"], out["needs_note"] = named("needs", r.pop("needs"))
    out["raises"] = []  # the order of the part is kept: strongest evidence first
    for x in r.pop("raises"):
        x = dict(x)
        x.setdefault("value", x.get("size"))
        out["raises"].append(entry("raises", x))
    takes = r.pop("takes")
    if isinstance(takes, str):
        notes["takes_note"], takes = takes, []
    out["takes"] = [entry("takes", x) for x in takes]
    out["drift"] = sorted((entry("drift", x) for x in r.pop("drift")),
                          key=lambda e: (str(e["year"]), str(e["what"]), str(e["unit"])))
    alike = r.pop("alike", None)
    out["alike"] = alike if isinstance(alike, str) else None
    out["alike_numbers"] = [entry("alike_numbers", x)
                            for x in (alike if isinstance(alike, list) else []) + r.pop("alike_numbers", [])]
    for key in ("context", "earnings_studies", "investor_outcomes", "investor_returns", "other"):
        for x in r.pop(key, []):
            other.append(entry("other", dict(x, what=x.get("what") or key)))
    out["other"] = other
    out.update(notes)
    out["weak"] = text(r.pop("weak"))
    out["mended"] = r.pop("mended", None)
    out["sources"] = sorted(({k: s.get(k) for k in ("source", "url", "read", "licence")}
                             for s in r.pop("sources")), key=lambda s: (s["url"] or "", s["source"]))
    if r:
        raise SystemExit(f"way field not carried over: {out['id']} {sorted(r)}")
    return out


def load(name):
    return json.loads((HERE / "parts" / f"{name}.json").read_text(encoding="utf-8"))


def write(name, body):
    head = {"order": "R25", "read": "2026-12-27",
            "money": {"usd2025": "CPI-U annual averages; null where the year or the currency does "
                                 "not allow it", "url": CPI_URL, "cpi": CPI}}
    (HERE / name).write_text(json.dumps(dict(head, **body), indent=1, ensure_ascii=False) + "\n",
                             encoding="utf-8")


def plain(x, fields):
    """One entry of narrow or weight: the named fields first, all present, money added."""
    d = dict(x)
    notes = [d.pop("note", None)]
    if d.get("added"):
        notes.append(f"added: {d.pop('added')}")
    d.pop("added", None)
    d["note"] = "; ".join(n for n in notes if n) or None
    out = {k: d.pop(k, None) for k in fields}
    if d:
        raise SystemExit(f"field not carried over: {sorted(d)}")
    if "value" in fields:
        out["usd2025"] = to_2025(out["value"], money_year(out["unit"], out["year"]))
    return out


def main():
    ways, thin, readings = [], {}, {}
    for part in ("hired", "firms", "audience", "owning"):
        d = load(part)
        ways += [way(part, row) for row in d["rows"]]
        thin[part] = d["thin"]
        readings[part] = d.get("second_reading")
    order = [i for ids in GROUPS.values() for i in ids]
    ways.sort(key=lambda w: order.index(w["id"]))
    write("ways.json", {"ways": ways, "thin": thin, "second_reading": readings})

    n = load("narrow")
    num = ["what", "value", "unit", "year", "how", "source", "url", "read", "basis", "note"]
    ease = ["who", "says", "year", "source", "url", "read", "basis", "note"]
    rows = []
    for r in sorted(n["rows"], key=lambda r: r["id"]):
        row = dict(r)
        for k in ("now", "was", "share", "drift"):
            row[k] = [plain(x, num) for x in r[k]]
        row["eases"] = [plain(x, ease) for x in r["eases"]]
        row["stand"] = dict(r["stand"], numbers=[plain(x, num) for x in r["stand"]["numbers"]])
        row["weak"] = text(r["weak"])
        rows.append(row)
    write("narrow.json", {"rows": rows, "thin": n["thin"], "second_reading": n["second_reading"]})

    w = load("weight")
    rows = []
    for r in sorted(w["rows"], key=lambda r: r["id"]):
        rows.append(dict(r, how_much=[plain(x, num) for x in r["how_much"]]))
    write("weight.json", {"rows": rows, "thin": w["thin"], "second_reading": w["second_reading"]})


if __name__ == "__main__":
    main()
