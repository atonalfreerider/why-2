"""The next six months for the app: Assets/Resources/Data/frontier/months.json, from the locked forecasts and the lines they stand on.

    python3 Tools/laws/now/export.py            writes the file (the titles are checked against the lines, the dates against what was read)
    python3 Tools/laws/now/export.py --check    says whether it is up to date
    python3 Tools/laws/now/export.py --words    writes only the words of the file anew (words.py); no number in it changes
    python3 Tools/laws/now/export.py --try DIR  true lines, INVENTED forecasts and chances: only for building the picture ("try": true in the file)
"""
import json
import math
import pathlib
import random
import re
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import dates                                               # noqa: E402
import now                                                 # noqa: E402
import questions                                           # noqa: E402
import words                                               # noqa: E402

HERE = pathlib.Path(__file__).resolve().parent
OUT = HERE.parents[2] / "Assets/Resources/Data/frontier/months.json"
BACK = 3.05                                                # years of the past that the picture may show
MADE = {"Machines that move": "Wheels", "What machines can do": "Machines", "What it costs, who uses it": "Use", "The money": "Money", "Power and matter": "Building", "Work": "Work", "States": "States", "Prices": "Prices"}

INSIDE = re.compile(r"\.(json|py|md|txt|csv)\b|\b(Tools|Docs|Assets|Builds|LocalPersonal)/")


def r4(v):
    return float(f"{v:.4g}")


def sources():
    """Where each line was read: where most of its counts stand, and where the last one does if that is another place."""
    out = {}
    for p in sorted((now.HERE / "data").glob("P*.json")):
        d = json.loads(p.read_text(encoding="utf-8"))
        for x in d["lines"]:
            at = [q["src"] for q in x["points"] if isinstance(q.get("src"), int) and 0 <= q["src"] < len(d["sources"])]
            most = max(reversed(at), key=at.count) if at else None
            s, last = (d["sources"][most], d["sources"][at[-1]]) if at else ({}, {})
            out[x["id"]] = {"name": x["name"], "source": s.get("name", "") + ("; the last count: " + last["name"] if last.get("name") and last is not s else ""), "url": s.get("url", "")}
    return out


def past(x, rows, q50, q80):
    """What this way of reckoning, learned on all other lines, would have said at the six clocks before, and what came."""
    out, others = [], [r for r in rows if r["line"] != x.id]
    for clock, target in now.CLOCKS:
        if target == now.TODAY:
            newest = max((d for d, _, k in x.rows if k <= now.TODAY), default=clock) if not x.best else now.TODAY
            target = min(target, newest)
            if (target - clock).days < 90:
                continue
        f, came = now.forecast(x, others, q50, q80, clock, target) if len(x.seen(clock)) >= 2 else None, x.truth(target)
        if f is not None and came is not None:
            out.append([round(now.at(clock), 3), round(now.at(target), 3), r4(f["middle"]), r4(now.out(came, x.scale))])
    return out


def called(x):
    """A line as it stands on the screen; what a piece of a word is, is said wherever one is counted."""
    short, group, made, unit, say = words.W[x["id"]]
    if "pieces of words" in unit:
        say = (say + " " + words.PIECE).strip()
    return {**x, "name": short, "unit": unit, "group": group, "made": made, "glance": words.GLANCE.index(x["id"]) + 1 if x["id"] in words.GLANCE else 0, "say": say}


def asked(q):
    """A question as it stands on the screen."""
    return {**q, **words.ASKS.get(q["id"], {}), "matters": words.MATTERS.index(q["id"]) + 1 if q["id"] in words.MATTERS else 0}


def readable(b):
    """No word for the screen may speak of our own files."""
    for x in b["lines"] + b["asks"] + b["dates"] + [{"id": k, "white": w, "grey": g} for k, (w, g) in b["titles"].items()]:
        for k, v in x.items():
            if k != "url" and isinstance(v, str) and INSIDE.search(v):
                sys.exit(f"{x['id']}: \"{v}\" names a file; say it in words (words.py)")
    return b


def read(what):
    """The raw data of the readers, package by package."""
    return [json.loads(p.read_text(encoding="utf-8"))[what] for p in sorted((now.HERE / "data").glob("P*.json"))]


def counted():
    """The lines that are only counted: their points, where they stand and where they were read; no range, for nothing was foretold."""
    raw = {x["id"]: x for lines in read("lines") for x in lines}
    where, out = sources(), []
    for i, (name, group, made, unit, say) in words.COUNTED.items():
        pts = sorted((now.day(p["d"]), p["v"]) for p in raw[i]["points"] if now.day(p["d"]) <= now.TODAY)
        out.append({"id": i, "name": name, "full": raw[i]["name"], "unit": unit, "group": group, "made": made, "glance": 0, "scale": "log", "record": False, "counted": True, "say": say,
                    "of": str(pts[-1][0]), "now": r4(pts[-1][1]), "points": [[round(now.at(d), 3), r4(v)] for d, v in pts], "asks": [], "source": where[i]["source"], "url": where[i]["url"]})
    return out


def year_on_year(line):
    """The last count by the one a year before it, on a scale of tens between two counts; None where no count is a year older."""
    pts = line["points"]
    then = pts[-1][0] - 1
    if pts[0][0] > then + 0.004:
        return None
    for (t0, v0), (t1, v1) in zip(pts, pts[1:]):
        if then <= t1:
            share = max(0, min(1, (then - t0) / (t1 - t0))) if t1 > t0 else 1
            return pts[-1][1] / math.exp(math.log(v0) + share * (math.log(v1) - math.log(v0)))


def titles(lines, say=words.TITLES):
    """What each page says at its top. Every number in it is named with the line it rests on, and a title whose number is wrong is refused."""
    by = {x["id"]: x for x in lines}
    out = {}
    for page, (white, grey, numbers) in say.items():
        for i, kind, low, high in numbers:
            x = by.get(i)
            v = None if x is None else x["now"] if kind == "now" else x.get("middle") if kind == "middle" else x["middle"] / x["now"] if kind == "times" and "middle" in x else year_on_year(x) if kind == "year" else None
            if v is None or not low <= v <= high:
                raise ValueError(f"the title of \"{page}\": the {kind} of {i} is {v}, not between {low} and {high} (words.py)")
        out[page] = [white, grey]
    return out


def calendar(lines, asks):
    """What is set for which day: the words from dates.py, the day, how sure it is and where it was read from the data; a day that differs is refused."""
    events, sources_of = read("events"), read("sources")
    ids = {x["id"] for x in lines} | {q["id"] for q in asks}
    out = []
    for package, n, day, name, made, say, hangs in dates.D:
        k = int(package[1:]) - 1
        e = events[k][n]
        if e["d"] != day:
            sys.exit(f"{package}-{n} \"{name}\": dates.py says {day}, the data say {e['d']}")
        if hangs and hangs not in ids:
            sys.exit(f"{package}-{n} \"{name}\": nothing called {hangs} hangs on it")
        s = sources_of[k][e["src"]]
        sure, when = dates.told(package, n, day, e["sure"])
        out.append({"id": f"{package}-{n}", "day": day, "when": when, "sure": sure, "name": name, "made": made, "say": say, "hangs": hangs, "named": (package, n) in dates.NAMED,
                    "source": s.get("name", ""), "url": s.get("url", "")})
    return sorted(out, key=lambda d: d["day"])


def whole(head, lines, asks):
    """The file, from its lines that have a forecast, those only counted and its questions."""
    lines = [called(x) for x in lines] + counted()
    asks = [asked(q) for q in asks]
    return {**head, "groups": words.GROUPS, "laws": words.LAWS, "titles": titles(lines), "sure": dates.SURE, "lines": lines, "asks": asks, "dates": calendar(lines, asks)}


def reworded():
    """The file that is there, its words written anew."""
    b = json.loads(OUT.read_text(encoding="utf-8"))
    return whole({k: b[k] for k in ("try", "made", "for", "today", "end") if k in b}, [x for x in b["lines"] if not x.get("counted")], b["asks"])


def book(tried=None):
    if tried:
        now.HERE = pathlib.Path(tried)                     # its data/P*.json; kinds.json from here
        kinds = json.loads((HERE / "kinds.json").read_text(encoding="utf-8"))
        (now.HERE / "kinds.json").write_text(json.dumps(kinds), encoding="utf-8")
    lines = {x.id: x for x in now.load()}
    rows, q50, q80 = now.report(list(lines.values()), show=False)
    where, rng = sources(), random.Random(6)
    if tried:
        said, asks = {}, []
        for i, x in lines.items():
            if now.silent(x):
                continue
            z = x.seen(now.TODAY)[-1][1]
            s = now.step(x, now.TODAY) or 0.05
            m, w = z + rng.uniform(-0.2, 1) * s * (x.best or 1), s * rng.uniform(0.6, 1.6)
            v = lambda a: r4(now.out(a, x.scale))
            clip = (lambda a: x.best * max(x.best * a, x.best * z)) if x.best else (lambda a: a)
            said[i] = {"law": now.NAMED[x.kind], "of": str(x.rows[-1][0]), "now": v(z), "middle": v(clip(m)), "half": sorted((v(clip(m - 0.6 * w)), v(clip(m + 0.6 * w)))), "eighty": sorted((v(clip(m - 1.3 * w)), v(clip(m + 1.3 * w))))}
        for q in questions.Q:
            p = rng.random() ** 1.2
            asks.append({**{k: q[k] for k in ("id", "group", "text", "by", "settles", "odd")}, "said": round(p, 3), "ours": round(min(1, p * rng.uniform(.7, 1.2)), 3), "market": round(p, 3) if "market" in q else None, "others": None, "who": [], "reader": round(rng.random(), 3), "from": q.get("line")})
    else:
        locked = json.loads((HERE / "forecasts-2027-06.json").read_text(encoding="utf-8"))
        said, asks = locked["lines"], locked["questions"]
    out = []
    for i in words.W:
        if i not in said:
            continue
        x, f = lines[i], said[i]
        short, group, made, unit, say = words.W[i]
        pts = [p for p in x.seen(now.TODAY) if p[0] >= now.at(now.TODAY) - BACK]
        before = now.when(x.seen(now.TODAY), now.at(now.TODAY) - BACK)
        if x.closed:                                       # its history may not be copied: two single facts
            pts, before = [min(pts, key=lambda p: abs(p[0] - pts[-1][0] + 1)), pts[-1]], None
        if before is not None and pts and pts[0][0] > now.at(now.TODAY) - BACK + 0.02:
            pts = [(now.at(now.TODAY) - BACK, before if not x.best else [z for t, z in x.seen(now.TODAY) if t <= now.at(now.TODAY) - BACK][-1])] + pts
        full = where.get(i) or {"name": x.name, "source": where.get("capex-msft-cash", {}).get("source", ""), "url": where.get("capex-msft-cash", {}).get("url", "")}
        out.append({"id": i, "name": short, "full": x.name, "unit": unit, "group": group, "made": made, "glance": words.GLANCE.index(i) + 1 if i in words.GLANCE else 0, "scale": x.scale, "record": bool(x.best),
                    "say": say, "law": f["law"], "of": f["of"], "now": f["now"], "middle": f["middle"], "half": f["half"], "eighty": f["eighty"],
                    "points": [[round(t, 3), r4(now.out(z, x.scale))] for t, z in pts], "past": [] if x.closed else past(x, rows, q50, q80), **{k: f[k] for k in ("whole", "halved", "beside") if f.get(k)},
                    "asks": [q["id"] for q in asks if q.get("from") == i], "source": full["source"], "url": full["url"]})
    made = {x["id"]: x["made"] for x in out}
    for q in asks:
        q["group"] = MADE[q["group"]]
        q["made"] = made.get(q.get("from")) or {"Machines": "mind", "Use": "mind", "Wheels": "matter", "Building": "matter", "Work": "mind"}.get(q["group"], "money")
    return whole({**({"try": True} if tried else {}), "made": "2026-12-28", "for": questions.END, "today": round(now.at(now.TODAY), 3), "end": round(now.at(now.TARGET), 3)}, out, asks)


def refuses(lines):
    """A title with a wrong number must not get into the file."""
    try:
        titles(lines, {"Machines": ("", "", [("metr-50-nov", "now", 1, 2)])})
    except ValueError:
        return
    sys.exit("a title whose number is wrong was let through")


def main():
    tried = sys.argv[sys.argv.index("--try") + 1] if "--try" in sys.argv else None
    text = json.dumps(readable(reworded() if "--words" in sys.argv else book(tried)), ensure_ascii=False, separators=(",", ":")) + "\n"
    if "--check" in sys.argv:
        refuses(json.loads(text)["lines"])
        sys.exit(0 if OUT.exists() and OUT.read_text(encoding="utf-8") == text else "months.json is older than what it is made from: run export.py")
    OUT.write_text(text, encoding="utf-8")
    b = json.loads(text)
    print(f"{len(b['lines'])} lines, {len(b['asks'])} questions, {len(text) // 1000} thousand characters" + (", INVENTED forecasts" if tried else ""))


if __name__ == "__main__":
    main()
