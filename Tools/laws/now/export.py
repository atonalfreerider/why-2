"""The next six months for the app: Assets/Resources/Data/frontier/months.json, from the locked forecasts and the lines they stand on.

    python3 Tools/laws/now/export.py            writes the file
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
    for x in b["lines"] + b["asks"]:
        for k, v in x.items():
            if k != "url" and isinstance(v, str) and INSIDE.search(v):
                sys.exit(f"{x['id']}: \"{v}\" names a file; say it in words (words.py)")
    return b


def reworded():
    """The file that is there, its words written anew."""
    b = json.loads(OUT.read_text(encoding="utf-8"))
    return {**b, "groups": words.GROUPS, "laws": words.LAWS, "lines": [called(x) for x in b["lines"]], "asks": [asked(q) for q in b["asks"]]}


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
    return {**({"try": True} if tried else {}), "made": "2026-12-28", "for": questions.END, "today": round(now.at(now.TODAY), 3), "end": round(now.at(now.TARGET), 3), "groups": words.GROUPS, "laws": words.LAWS, "lines": [called(x) for x in out], "asks": [asked(q) for q in asks]}


def main():
    tried = sys.argv[sys.argv.index("--try") + 1] if "--try" in sys.argv else None
    text = json.dumps(readable(reworded() if "--words" in sys.argv else book(tried)), ensure_ascii=False, separators=(",", ":")) + "\n"
    if "--check" in sys.argv:
        sys.exit(0 if OUT.exists() and OUT.read_text(encoding="utf-8") == text else "months.json is older than what it is made from: run export.py")
    OUT.write_text(text, encoding="utf-8")
    b = json.loads(text)
    print(f"{len(b['lines'])} lines, {len(b['asks'])} questions, {len(text) // 1000} thousand characters" + (", INVENTED forecasts" if tried else ""))


if __name__ == "__main__":
    main()
