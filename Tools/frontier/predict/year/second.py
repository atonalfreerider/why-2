"""The second cut, made after the scores were seen (22 December 2026). PLAN.md, engine.py and report.py stay as they were locked.

Two checkers went over the first cut. What they found, and what is mended here:
 1. The ranges held 80 of 100 only on average: 20 lines far too narrow, 27 far too wide (all people on Earth: 8.1 to 8.6 billion). Now each line's range is as wide
    as its own past misses ask for, pulled toward its group as strongly as ten years would. Tried on the past, walking forward: see "ranges" in second.json.
 2. Some yearly lines stop in 2025 although months or quarters of 2026 are known. Now the finer line is taken where it is newer.
 3. Lines whose newest value is of 2023 or older are marked "old": what is said about 2027 is then four years ahead or more.
 4. Lines missed to the same side in each of the last five known years, by more than a usual change on average, are marked "misjudged"
    (the articles of Wikipedia: always too many forecast; births: always too many; NVIDIA: always too little).
 5. One number does as well as our four for each group: today's level plus w times the mean of the five-year and the thirty-year pace, w learned from what had ended (about 0.8).
    It stands beside ours for 2027, so that the year can decide.
Tried and left out, for it did not help on the past: correcting a line by its own mean error of the last ten years.

    python3 second.py            writes second.json
"""
import json, os
import numpy as np
from engine import HERE, STAND, CUT, back, f, features, forecast, load, locked, rows, scored, Line

PULL_OWN, NARROW, WIDE = 10, 0.25, 3
LATER = [("matter.electricity.%s" % k, "matter.electricity.month.%s" % k) for k in ("all", "sun", "wind", "coal", "nuclear")] + [("life.us.deaths", "life.us.deaths.month"), ("life.us.people", "life.us.people.month")]
FIRST = dict(prices="picked", nature="picked", parts="picked")   # where the picked guess won, as the plan says


def thisyear(l, T, L):
    """The year T as one reckons it at its end: the months known, the others at the level now with the usual season of that month put back.
    (nowcast in report.py leaves the season out: a year of electricity whose summer is known came out 1 to 5 of 100 too high.)"""
    x, n = l.cut(T), l.n
    a, e = T * n - l.k0, len(l.cut(T)) - 1
    raw = []
    for i in range(n):
        if a + i <= e and np.isfinite(x[a + i]):
            raw.append(back(l.kind, x[a + i]))
            continue
        off = []
        for j in range(1, 6):
            c = a + i - j * n
            lo, hi = c - n // 2, c + n // 2
            if lo < 0 or hi > e or l.sum != "sum" or n < 4:          # rates and yearly rates are freed of the season by their offices
                continue
            q, g = x[lo:hi + 1], np.ones(n + 1)
            g[0] = g[-1] = 0.5
            if np.isfinite(q).all():
                off.append(x[c] - (q * g).sum() / g.sum())
        raw.append(back(l.kind, L + (float(np.mean(off)) if len(off) >= 2 else 0.0)))
    return float(f(l.kind, np.mean(raw)))


def fine():
    """The finer twins that the first cut dropped for having fewer full years: id of the yearly line -> Line."""
    G = json.load(open(os.path.join(HERE, "groups.json")))
    have = {l.id for l in load()}
    out = {}
    for name in ("matter", "life", "us", "world"):
        for s in json.load(open(os.path.join(HERE, "data", name + ".json")))["series"]:
            for a, b in G["twins"]:
                if s["id"].endswith(a) and s["id"] not in have and s["id"][:-len(a)] + b in have:
                    out[s["id"][:-len(a)] + b] = Line(s, next(g for start, g in G["rules"] if s["id"].startswith(start)))
    return out


def own(R, pool, T):
    """How much wider than its group a line's range has to be, from its own misses known at T."""
    e = [h["u"] for h in R if h["known"] <= T and "u" in h]
    c = pool[T]
    return float(np.clip((PULL_OWN * c + sum(e)) / ((PULL_OWN + len(e)) * c), NARROW, WIDE))


def run():
    lines = load()
    rs = rows(lines)
    numbers = forecast(rs, json.load(open(os.path.join(HERE, "causes.json")))["arrows"], lines)
    sc, use = scored(rs, lines)
    of, spread, w = {}, {}, {}
    # the finer twins get the numbers of their group, without teaching them
    twins = fine()
    coarse = {l.id: i for i, l in twins.items()}
    extra = [dict(r, line="+" + coarse[r["line"]]) for r in rows(list(twins.values()))]
    for r in rs:
        if "range" in r:
            spread[r["T"], r["group"]] = [(q - r["luck"]) / r["s"] for q in r["range"]]
    for r in extra:
        b = numbers.get((r["T"], r["group"]))
        r["luck"] = r["L"] + r["s"] * float(r["x"] @ b)
        if (r["T"], r["group"]) in spread:
            r["range"] = [r["luck"] + r["s"] * q for q in spread[r["T"], r["group"]]]
    for r in rs + extra:
        of.setdefault(r["line"], []).append(r)
        r["mid"] = r[FIRST.get(r["group"], "luck")]
        if "range" in r:
            lo, hi = r["range"][0] - r["luck"], r["range"][3] - r["luck"]
            r["gap"] = [q - r["luck"] for q in r["range"]]
            if np.isfinite(r["Y"]):
                e = r["Y"] - r["mid"]
                r["u"] = min(abs(e) / max(hi if e > 0 else -lo, 1e-12), 6)
    pool = {}
    for T in range(1960, STAND + 1):
        e = [r["u"] for r in rs if "u" in r and r["known"] <= T]
        pool[T] = float(np.mean(e)) if len(e) > 50 else 0.6
        d = [r for r in rs if r["known"] <= T and np.isfinite(r["Y"])]
        x = np.array([(r["p5"] + r["pU"]) / 2 * r["d"] / r["s"] for r in d])
        z = np.clip([(r["Y"] - r["L"]) / r["s"] for r in d], -CUT, CUT)
        w[T] = float(x @ z / (x @ x)) if len(d) > 50 else 0.8
    for r in rs + extra:
        if r["T"] >= 1960:
            r["one"] = r["L"] + w[r["T"]] * (r["p5"] + r["pU"]) / 2 * r["d"]
            if "gap" in r and r["T"] >= 1979:
                k = own(of[r["line"]], pool, r["T"])
                r["own"] = [r["mid"] + k * q for q in r["gap"]]
    # do the ranges hold better than before?
    held = {}
    for name in ("range", "own"):
        by, dear = {}, {}
        for r in sc:
            if name in r and "own" in r:
                a, b = r[name][0], r[name][3]
                by.setdefault(r["line"], []).append(a <= r["Y"] <= b)
                dear.setdefault(r["line"], []).append(min(((b - a) + 10 * max(a - r["Y"], 0) + 10 * max(r["Y"] - b, 0)) / use[r["line"]], 60))
        v = np.array([np.mean(q) for q in by.values()])
        held[name] = dict(inside80=round(100 * float(np.mean([x for q in by.values() for x in q])), 1), lines=len(v), below60=int((v < .6).sum()), above95=int((v > .95).sum()), cost=round(float(np.mean([np.mean(q) for q in dear.values()])), 2))
    ids = sorted(use)
    tier = {l.id: l.tier for l in lines}
    off = lambda m, i, a=1980, b=STAND: float(np.mean([abs(r[m] - r["Y"]) / use[i] for r in of[i] if a <= r["T"] + 1 <= b and np.isfinite(r["Y"])] or [np.nan]))
    miss = {k: {m: round(float(np.mean([off(m, i) for i in ids if k in ("all", tier[i])])), 4) for m in ("luck", "one", "usual")} for k in ("all", "matter", "life", "mind")}
    times = {"%d to %d" % (a, b): {m: round(float(np.nanmean([off(m, i, a, b) for i in ids])), 3) for m in ("luck", "one", "usual")} for a, b in ((1980, 1994), (1995, 2009), (2010, 2021), (2022, 2025))}
    inyear = {y: round(100 * float(np.mean([r["own"][0] <= r["Y"] <= r["own"][3] for r in sc if r["T"] + 1 == y and "own" in r]))) for y in range(1980, STAND)}
    out = {}
    byid = {l.id: l for l in lines}
    for l in lines:
        r = next((r for r in of.get(l.id, []) if r["T"] == STAND), None)
        if r is None or "own" not in r:
            continue
        note, src = [], l
        t = twins.get(l.id)
        r2 = next((q for q in of.get("+" + l.id, []) if q["T"] == STAND), None)
        if t is not None and r2 is not None and "own" in r2 and t.newest * t.step > l.newest * l.step + l.step:
            r, src = dict(r2), t
            R = [h for h in of[l.id] if "u" in h] + [h for h in of["+" + l.id] if "u" in h]     # its own past: both lines'
            k = own(R, pool, STAND)
            r["own"] = [r["mid"] + k * q for q in r["gap"]]
            note.append("finer")
        many = src.n if src.sum == "sum" else 1
        val = lambda z: float(f"{float(back(src.kind, z)) * many:.6g}")
        full = {y: src.year(y) for y in range(src.k0 // src.n, STAND + 1)}
        full = {y: v for y, v in full.items() if np.isfinite(v)}
        newest = src.newest // src.n
        if src.n > 1 and newest == STAND:
            before, year = thisyear(src, STAND, r["L"]) if src.sum != "last" else r["L"], STAND
        else:
            year = max(full) if full else newest
            before = full.get(year, r["L"])
        if year <= 2023:
            note.append("old")
        e = [(h["Y"] - h["mid"]) / l.usual()[0] for h in of[l.id] if np.isfinite(h["Y"])][-5:]
        if len(e) == 5 and (min(e) > 0 or max(e) < 0) and np.mean(np.abs(e)) > 1:
            note.append("misjudged")
        later = dict(LATER).get(l.id)
        if later in byid:
            note.append("see " + later)
        out[l.id] = dict(before=val(before), before_year=year, middle=val(r["mid"]), fifty=[val(r["own"][1]), val(r["own"][2])], eighty=[val(r["own"][0]), val(r["own"][3])], one=val(r["one"]), note=note,
                         past={h["T"] + 1: [val2(l, h["mid"]), *(val2(l, h["own"][q]) for q in (0, 3, 1, 2))] for h in of[l.id] if "own" in h and h["T"] < STAND})
    json.dump(dict(made="2026-12-22, after the scores of the first cut were seen", w=round(w[STAND], 3), miss=miss, times=times, inside_by_year=inyear, ranges=held, lines=out), open(os.path.join(HERE, "second.json"), "w"), indent=0)
    print("miss", miss, "w", round(w[STAND], 2), "\ntimes", times, "\ninside by year", inyear)
    for k, v in held.items():
        print(k, v)
    for n in ("finer", "old", "misjudged"):
        print(n, [i for i, v in out.items() if n in v["note"]])
    return out


def val2(l, z):
    return float(f"{float(back(l.kind, z)) * (l.n if l.sum == 'sum' else 1):.6g}")


if __name__ == "__main__":
    locked()
    run()
