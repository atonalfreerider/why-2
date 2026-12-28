"""Who wins among firms, and what was there before (PLAN.md, part 1). Needs numpy.

    python3 Tools/laws/wins/firms.py --try     made-up firms whose winners are known: does the program find them?
    python3 Tools/laws/wins/firms.py           the test, what was looked at afterwards, and the counter-tests of the second reader; writes firms.json
"""
import csv
import gzip
import json
import pathlib
import sys
from collections import defaultdict

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[2]
ACCOUNTS = ROOT / "Tools/frontier/predict/laws/data"
# consumer prices of the United States, yearly mean, 2025 = 1 (BLS CPI-U: 207.342 in 2007 ... ; the last from the months known)
CPI = {2007: 207.342, 2008: 215.303, 2009: 214.537, 2010: 218.056, 2011: 224.939, 2012: 229.594, 2013: 232.957, 2014: 236.736, 2015: 237.017, 2016: 240.007, 2017: 245.120,
       2018: 251.107, 2019: 255.657, 2020: 258.811, 2021: 270.970, 2022: 292.655, 2023: 304.702, 2024: 313.689, 2025: 322.0}
CLOCKS, AHEAD, LEAST = range(2012, 2021), 5, 50e6
# trait: (sign for gain as named, what else was named)
SIGN = {"margin": -1, "gross": 1, "research": 1, "growing": 0, "building": -1, "cash": 1, "debt": -1, "size": 0, "steady": 1, "light": 1, "real": 1}
ALSO = {("margin", "keep"): 1, ("growing", "grow"): 1, ("size", "gone"): -1, ("size", "grow"): -1}
DRAWS = 1000


def load():
    firms = defaultdict(dict)
    with gzip.open(ACCOUNTS / "firms-names.csv.gz", "rt", encoding="utf-8") as f:
        us = {r["firm"] for r in csv.DictReader(f) if r["place"].startswith("US")}
    with gzip.open(ACCOUNTS / "firms-accounts.csv.gz", "rt", encoding="utf-8") as f:
        for r in csv.DictReader(f):
            if r["firm"] in us:
                y = int(r["year"])
                k = 1e3 * CPI[2025] / CPI[y]
                firms[int(r["firm"])][y] = {q: float(r[q]) * k for q in ("sales", "op", "net", "ocf", "assets", "eq", "cash", "rd", "gp") if r[q]}
    return firms


def places(v):
    """Places from 0 to 1 among those that have a value; the others stay empty."""
    out, ok = np.full(len(v), np.nan), ~np.isnan(v)
    x = v[ok]
    order = np.argsort(x, kind="stable")
    rank = np.empty(len(x))
    rank[order] = np.arange(len(x))
    u, inv = np.unique(x, return_inverse=True)            # equal values share their place
    mean = np.bincount(inv, rank) / np.bincount(inv)
    out[ok] = (mean[inv] + 0.5) / max(1, len(x))
    return out


def traits(f, c):
    y, b, a = f.get(c, {}), f.get(c - 1, {}), f.get(c - 3, {})
    s, nan = y.get("sales"), float("nan")
    ratio = lambda p, q: p / q if p is not None and q else nan
    t = {"margin": ratio(y.get("op"), s), "gross": ratio(y.get("gp"), s), "research": ratio(y.get("rd"), s), "size": np.log(s),
         "growing": np.log(s / a["sales"]) if a.get("sales", 0) > 0 else nan, "building": np.log(y["assets"] / b["assets"]) if y.get("assets", 0) > 0 and b.get("assets", 0) > 0 else nan,
         "cash": ratio(y.get("cash"), y.get("assets")), "debt": 1 - y["eq"] / y["assets"] if y.get("assets") and y.get("eq") is not None else nan, "light": ratio(s, y.get("assets")),
         "real": ratio(y["ocf"] - y["net"], y.get("assets")) if y.get("ocf") is not None and y.get("net") is not None else nan}
    g = [np.log(f[q]["sales"] / f[q - 1]["sales"]) for q in (c - 2, c - 1, c) if f.get(q, {}).get("sales", 0) > 0 and f.get(q - 1, {}).get("sales", 0) > 0]
    t["steady"] = -float(np.std(g)) if len(g) == 3 else nan
    return t


def table(firms, start=1):
    """start: from the mean of how many years the gain is counted (the plan: from the year of the clock alone)."""
    rows = []
    for c in CLOCKS:
        for k, f in firms.items():
            y = f.get(c, {})
            if y.get("sales", 0) < LEAST or y.get("op") is None:
                continue
            e = f.get(c + AHEAD, {})
            there = any(q >= c + AHEAD for q in f)
            nan = float("nan")
            from_ = [f[q]["op"] for q in range(c - start + 1, c + 1) if f.get(q, {}).get("op") is not None]
            if len(from_) < start:
                continue
            gain = (e["op"] - sum(from_) / start) / y["sales"] if e.get("op") is not None else nan
            grow = np.log(e["sales"] / y["sales"]) if e.get("sales", 0) > 0 else nan
            keep = e["op"] / e["sales"] if e.get("op") is not None and e.get("sales", 0) > 0 else nan
            if there and np.isnan(gain):
                continue                                   # there, but the figure is missing: nothing can be said
            rows.append((k, c, traits(f, c), gain, grow, keep, float(not there)))
    firm, clock = np.array([r[0] for r in rows]), np.array([r[1] for r in rows])
    T = {t: np.array([r[2][t] for r in rows], float) for t in SIGN}
    O = {n: np.array([r[i] for r in rows], float) for i, n in ((3, "gain"), (4, "grow"), (5, "keep"), (6, "gone"))}
    win = np.zeros(len(rows))
    P = {t: np.full(len(rows), np.nan) for t in SIGN}
    for c in np.unique(clock):
        m = clock == c
        g = np.where(np.isnan(O["gain"][m]), -np.inf, O["gain"][m])
        win[m] = g >= np.sort(g)[int(np.ceil(0.8 * m.sum()))]
        for t in SIGN:
            P[t][m] = places(T[t][m])
    O["win"] = win
    return firm, clock, T, P, O


def gap(p, o, m, w=None):
    """Best fifth less worst fifth by a trait: difference of the means of an outcome."""
    ok = m & ~np.isnan(p) & ~np.isnan(o)
    hi, lo = ok & (p >= 0.8), ok & (p < 0.2)
    if w is None:
        return o[hi].mean() - o[lo].mean() if hi.sum() > 20 and lo.sum() > 20 else np.nan
    a, b = (w * hi).sum(), (w * lo).sum()
    return (w * hi * np.nan_to_num(o)).sum() / a - (w * lo * np.nan_to_num(o)).sum() / b if a and b else np.nan


def judge(firm, clock, p, o, sign, m, rng):
    by = [gap(p, o, m & (clock == c)) for c in np.unique(clock)]
    by = [b for b in by if not np.isnan(b)]
    ids, inv = np.unique(firm, return_inverse=True)
    draws = [gap(p, o, m, np.bincount(rng.integers(0, len(ids), len(ids)), minlength=len(ids))[inv].astype(float)) for _ in range(DRAWS)]
    lo, hi = np.nanpercentile(draws, [5, 95])
    halves = [gap(p, o, m & (firm % 2 == h)) for h in (0, 1)]
    whole = gap(p, o, m)
    right = sum(np.sign(b) == sign for b in by) if sign else 0
    holds = bool(sign and right >= np.ceil(7 / 9 * len(by)) and all(np.sign(h) == sign for h in halves) and np.sign(lo) == np.sign(hi) == sign)
    against = bool(sign and np.sign(lo) == np.sign(hi) == -sign and sum(np.sign(b) == -sign for b in by) >= np.ceil(7 / 9 * len(by)))
    return {"gap": whole, "low": lo, "high": hi, "clocks_right": int(right), "clocks": len(by), "holds": holds, "against": against, "n": int((m & ~np.isnan(p) & ~np.isnan(o)).sum())}


def recipe(P):
    named = [t for t in SIGN if SIGN[t]]
    z = np.stack([P[t] if SIGN[t] > 0 else 1 - P[t] for t in named])
    enough = (~np.isnan(z)).sum(0) >= 6
    return np.where(enough, np.nanmean(np.where(np.isnan(z).all(0), 0.5, z), 0), np.nan)


def best_tenth(score, clock, win, m, share=0.1):
    out = {}
    for c in np.unique(clock[m]):
        k = m & (clock == c) & ~np.isnan(score)
        cut = np.quantile(score[k], 1 - share)
        top = k & (score >= cut)
        out[int(c)] = (win[top].mean(), win[k].mean(), int(top.sum()))
    return out


def streaks(firms, what, first=2011, last=2024, need=10, rng=None):
    """How many firms stand in the best fifth in at least ten of fourteen years, and how many would if every year were drawn from the last one by the same shares for all."""
    years = list(range(first, last + 1))
    v = {}
    for y in years:
        w = {}
        for k, f in firms.items():
            a, b = f.get(y, {}), f.get(y - 1, {})
            if a.get("sales", 0) < LEAST:
                continue
            if what == "margin" and a.get("op") is not None:
                w[k] = a["op"] / a["sales"]
            if what == "growth" and b.get("sales", 0) > 0:
                w[k] = np.log(a["sales"] / b["sales"])
        ks = list(w)
        fifth = np.minimum(4, (places(np.array([w[k] for k in ks])) * 5).astype(int))
        v[y] = dict(zip(ks, fifth))
    full = [k for k in v[years[0]] if all(k in v[y] for y in years)]
    seq = np.array([[v[y][k] for y in years] for k in full])
    seen = int(((seq == 4).sum(1) >= need).sum())
    move = np.zeros((5, 5))
    for a, b in zip(seq[:, :-1].ravel(), seq[:, 1:].ravel()):
        move[a, b] += 1
    move /= move.sum(1, keepdims=True)
    cum = move.cumsum(1)
    many = []
    for _ in range(200):
        s = seq[:, 0].copy()
        n = (s == 4).astype(int)
        for _ in years[1:]:
            s = np.minimum(4, (rng.random(len(s))[:, None] > cum[s]).sum(1))
            n += s == 4
        many.append((n >= need).sum())
    return {"who": [k for k, s in zip(full, seq) if (s == 4).sum() >= need] if what == "growth" else [], "firms": len(full), "seen": seen, "luck": float(np.mean(many)), "stay_in_best_fifth": float(move[4, 4])}


def study(firms, show=True):
    rng = np.random.default_rng(28)
    firm, clock, T, P, O = table(firms)
    alls, fast = np.ones(len(firm), bool), np.nan_to_num(T["research"]) >= 0.05
    say = print if show else (lambda *a, **k: None)
    say(f"{len(firm):,} firm-years, {len(np.unique(firm)):,} firms; winners {100 * O['win'].mean():.0f} of 100; gone after five years {100 * O['gone'].mean():.0f} of 100; research firms {100 * fast.mean():.0f} of 100")
    res = {"cases": len(firm), "firms": int(len(np.unique(firm))), "gone": float(O["gone"].mean()), "traits": {}}
    say(f"\n{'trait':<10}{'named':>6} | best fifth less worst fifth, share of winners (points of 100) |  all: low..high, clocks | fast fields | other fields")
    for t, s in SIGN.items():
        a, b, d = (judge(firm, clock, P[t], O["win"], s or 1, m, rng) for m in (alls, fast, ~fast))
        res["traits"][t] = {"named": s, "win": a, "win_fast": b, "win_other": d}
        mark = "holds" if a["holds"] and s else "AGAINST" if a["against"] and s else "not named" if not s else "no"
        say(f"{t:<10}{'+' if s > 0 else '-' if s < 0 else '0':>6} | {100 * a['gap']:+6.1f} ({100 * a['low']:+.1f}..{100 * a['high']:+.1f}) {a['clocks_right']}/{a['clocks']} {mark:<9} | {100 * b['gap']:+6.1f} ({100 * b['low']:+.1f}..{100 * b['high']:+.1f}) | {100 * d['gap']:+6.1f} ({100 * d['low']:+.1f}..{100 * d['high']:+.1f})   n {a['n']:,}")
    say("\nthe other things named:")
    for (t, o), s in ALSO.items():
        a = judge(firm, clock, P[t], O[o], s, alls, rng)
        res["traits"][t][o] = {"named": s, **a}
        say(f"  {t} -> {o}: {a['gap']:+.3f} ({a['low']:+.3f}..{a['high']:+.3f}) {a['clocks_right']}/{a['clocks']} {'holds' if a['holds'] else 'AGAINST' if a['against'] else 'no'}")
    z = recipe(P)
    res["recipe"] = {}
    for name, m in (("all", alls), ("fast", fast), ("other", ~fast)):
        b = best_tenth(z, clock, O["win"], m)
        lift = [v[0] for v in b.values()]
        n = sum(v[2] for v in b.values())
        share, base = sum(v[0] * v[2] for v in b.values()) / n, O["win"][m & ~np.isnan(z)].mean()
        w = best_tenth(-z, clock, O["win"], m)
        worst = sum(v[0] * v[2] for v in w.values()) / sum(v[2] for v in w.values())
        res["recipe"][name] = {"best_tenth": share, "of_all": base, "worst_tenth": worst, "by_clock": {c: v[0] for c, v in b.items()}, "n": n}
        say(f"recipe, {name:<6}: {100 * share:.0f} of 100 in its best tenth are winners, {100 * worst:.0f} in its worst, {100 * base:.0f} of all; by clock {' '.join(f'{100 * v:.0f}' for v in lift)}")
    r = res["recipe"]
    lo = sum(v > 0.2 for v in r["all"]["by_clock"].values())
    res["W1"] = bool(r["all"]["best_tenth"] >= 0.26 and lo >= len(r["all"]["by_clock"]) - 1)
    res["W2"] = bool(r["fast"]["best_tenth"] - r["fast"]["of_all"] > r["other"]["best_tenth"] - r["other"]["of_all"])
    a = {k for k, c, w in zip(firm, clock, O["win"]) if c == 2012 and w}
    b = {k: w for k, c, w in zip(firm, clock, O["win"]) if c == 2017}
    again = [b[k] for k in a if k in b]
    res["again"] = {"winners_2012": len(a), "seen_2017": len(again), "win_again": float(np.mean(again)) if again else None}
    res["W3"] = bool(again and np.mean(again) >= 0.26)
    res["streaks"] = {w: streaks(firms, w, rng=rng) for w in ("margin", "growth")}
    q = res["streaks"]
    res["W4"] = bool(q["margin"]["seen"] > 2 * q["margin"]["luck"] and q["growth"]["seen"] <= 2 * max(q["growth"]["luck"], 0.5))
    say(f"\nwin again: {res['again']}\nlong runs: {q}\n" + "\n".join(f"{w}: {'stands' if res[w] else 'falls'}" for w in ("W1", "W2", "W3", "W4")))
    return res


def afterwards(firms, res, show=True):
    """Looked at after the first run and so without a verdict: does a trait bring winners, or only more of both ends? Who are the long runners?"""
    rng = np.random.default_rng(29)
    firm, clock, T, P, O = table(firms)
    say = print if show else (lambda *a, **k: None)
    lose = np.zeros(len(firm))
    for c in np.unique(clock):
        m = clock == c
        g = np.where(np.isnan(O["gain"][m]), np.inf, O["gain"][m])
        lose[m] = g <= np.sort(g)[int(np.floor(0.2 * m.sum())) - 1]
    O["lose"], O["net"] = lose, O["win"] - lose
    fast = np.nan_to_num(T["research"]) >= 0.05
    # places by a trait among firms with the same margin at the clock: residual of its place on the place of the margin, in ten steps
    def equal(p):
        out = np.full(len(p), np.nan)
        for c in np.unique(clock):
            for d in range(10):
                m = (clock == c) & (np.minimum(9, (P["margin"] * 10).astype(int)) == d)
                out[m] = places(p[m])
        return out
    after = {}
    say(f"\nafterwards (no verdict). Best fifth less worst fifth by a trait, points of 100\n{'trait':<10}{'winners':>9}{'losers':>9}{'gone':>7} | winners less losers, all | at equal margin | in fast fields | in others")
    for t in SIGN:
        s = 1
        w, l, g = (100 * gap(P[t], O[o], np.ones(len(firm), bool)) for o in ("win", "lose", "gone"))
        n, e, f, h = (judge(firm, clock, p, O["net"], s, m, rng) for p, m in ((P[t], np.ones(len(firm), bool)), (equal(P[t]), np.ones(len(firm), bool)), (P[t], fast), (P[t], ~fast)))
        after[t] = {"winners": w / 100, "losers": l / 100, "gone": g / 100, "net": n, "net_equal_margin": e, "net_fast": f, "net_other": h}
        show_ = lambda q: f"{100 * q['gap']:+6.1f} ({100 * q['low']:+.0f}..{100 * q['high']:+.0f}) {max(q['clocks_right'], q['clocks'] - q['clocks_right'])}/{q['clocks']}" if not np.isnan(q["gap"]) else "     -"
        say(f"{t:<10}{w:>+9.1f}{l:>+9.1f}{g:>+7.1f} | {show_(n):<24} | {show_(e):<24} | {show_(f):<24} | {show_(h)}")
    names = {}
    with gzip.open(ACCOUNTS / "firms-names.csv.gz", "rt", encoding="utf-8") as fh:
        names = {int(q["firm"]): q["name"] for q in csv.DictReader(fh)}
    after["long_growers"] = [names.get(k, "?") for k in res["streaks"]["growth"].get("who", [])]
    say("ten of fourteen years among the fastest fifth:", ", ".join(after["long_growers"]))
    return after


def second(firms, show=True):
    global DRAWS
    DRAWS = 300                                            # enough for a range to the nearest point; this runs in a process of its own
    """The counter-tests of the second reader (28 December 2026), worked out here anew. No verdict of the plan hangs on them; what they knock down is no longer said."""
    rng, out = np.random.default_rng(30), {}
    say = print if show else (lambda *a, **k: None)
    pct = lambda v: round(100 * float(np.mean(v)), 1)

    def ends_(O, clock):
        """Winners and losers among those still there; the gone are neither."""
        w, l = np.full(len(clock), np.nan), np.full(len(clock), np.nan)
        for c in np.unique(clock):
            m = (clock == c) & ~np.isnan(O["gain"])
            p = places(O["gain"][m])
            w[m], l[m] = p >= 0.8, p < 0.2
        return w, l

    for start in (1, 3):
        firm, clock, T, P, O = table(firms, start)
        w, l = ends_(O, clock)
        fast = np.nan_to_num(T["research"]) >= 0.05
        booked = T["margin"] > 0
        every = np.ones(len(firm), bool)
        o = out[f"counted from the mean of {start} year{'s' if start > 1 else ''}"] = {}
        for name, t, m in (("cash above profit, all", "real", every), ("cash above profit, firms with a booked profit", "real", booked), ("cash above profit, research", "real", fast),
                           ("size, research", "size", fast), ("size, others", "size", ~fast), ("building, research", "building", fast), ("building, firms with a booked profit", "building", booked)):
            q = judge(firm, clock, P[t], w - l, 1, m, rng)
            o[name] = {"winners less losers": pct(q["gap"]), "low": pct(q["low"]), "high": pct(q["high"]), "clocks": f"{max(q['clocks_right'], q['clocks'] - q['clocks_right'])} of {q['clocks']}"}
        steps = lambda t, m: [pct((w - l)[m & ~np.isnan(w) & (np.minimum(4, np.floor(np.nan_to_num(P[t], nan=-1) * 5)) == s)]) for s in range(5)]
        o["in five steps, winners less losers"] = {"building": steps("building", every), "margin": steps("margin", every)}
        if start == 1:
            # of all, also those that are gone: a fifth of all are winners
            win, big, small = O["win"], fast & (P["size"] >= 0.8), fast & (P["size"] < 0.2)
            sales = lambda m: [round(float(np.quantile(np.exp(T["size"][m]), q)) / 1e9, 2) for q in (0, 0.5, 1)]
            o["research firms"] = {"large: winners, losers, gone of 100": [pct(win[big]), pct(l[big & ~np.isnan(l)]), pct(O["gone"][big])], "small: the same": [pct(win[small]), pct(l[small & ~np.isnan(l)]), pct(O["gone"][small])],
                                   "large means sales in billion dollars from": sales(big)[0], "small means up to": sales(small)[2], "large firms": int(len(set(firm[big]))), "small firms": int(len(set(firm[small])))}
            o["after a booked loss: winners, gone of 100"] = [pct(win[~booked]), pct(O["gone"][~booked])]
            o["after a booked profit: the same"] = [pct(win[booked]), pct(O["gone"][booked])]
            stay, mid = [], []
            for c in CLOCKS:
                m = (clock == c) & (P["margin"] >= 0.8) & ~np.isnan(O["keep"])
                r = np.full(len(firm), np.nan)
                k = (clock == c) & ~np.isnan(O["keep"])
                r[k] = places(O["keep"][k])
                stay += list(r[m] >= 0.8)
                mid.append((np.median(T["margin"][m]), np.median(O["keep"][m])))
            o["best fifth by margin, still there: of 100 again in it"] = pct(stay)
            o["their middle margin, then and five years on"] = [round(100 * float(np.mean([a for a, _ in mid])), 1), round(100 * float(np.mean([b for _, b in mid])), 1)]
            again, lost = [], []
            for c in (2012, 2013, 2014, 2015):
                a = {k: (x, y) for k, cc, x, y in zip(firm, clock, win, l) if cc == c}
                b = {k: x for k, cc, x in zip(firm, clock, win) if cc == c + AHEAD}
                again += [b[k] for k, (x, _) in a.items() if x and k in b]
                lost += [b[k] for k, (_, y) in a.items() if y == 1 and k in b]
                if c == 2012:
                    o["winners of 2012 to 2017 that win again, losers that win next, of 100"] = [pct(again), pct(lost)]
            o["over four starts, the same"] = [pct(again), pct(lost)]
    # who grows fast for long: could one have picked them half way?
    years, v = range(2011, 2025), {}
    for y in years:
        g = {k: np.log(f[y]["sales"] / f[y - 1]["sales"]) for k, f in firms.items() if f.get(y, {}).get("sales", 0) >= LEAST and f.get(y - 1, {}).get("sales", 0) > 0}
        v[y] = dict(zip(g, places(np.array(list(g.values()))) >= 0.8))
    full = [k for k in v[2011] if all(k in v[y] for y in years)]
    first, then = {k: sum(v[y][k] for y in range(2011, 2018)) for k in full}, {k: sum(v[y][k] for y in range(2018, 2025)) for k in full}
    early = [k for k in full if first[k] >= 5]
    out["fast in five of the first seven years"] = {"firms": len(early), "again in the next seven": sum(then[k] >= 5 for k in early)}
    say("\nthe second reader's counter-tests")
    for k, x in out.items():
        say(f" {k}")
        for n, q in x.items():
            say(f"   {n}: {q}")
    return out


def made_up(seed):
    """2,000 firms whose profit grows with research and falls with debt, nothing else. Returns what was found that is not there."""
    rng = np.random.default_rng(seed)
    firms = {}
    for k in range(2000):
        rd, debt, m, s = rng.uniform(0, 0.2), rng.uniform(0.1, 0.9), rng.normal(0.1, 0.05), 10 ** rng.uniform(8, 10)
        f, own = {}, s * rng.uniform(0.5, 2)
        for y in range(2009, 2026):
            m += 0.05 * (rd - 0.1) - 0.01 * (debt - 0.5) + rng.normal(0, 0.01)
            s *= float(np.exp(rng.normal(0.02, 0.05)))
            f[y] = {"sales": s, "op": m * s, "net": m * s * 0.7, "ocf": m * s * 0.7 + own * rng.uniform(-0.1, 0.1), "assets": own * rng.uniform(0.95, 1.05), "eq": own * (1 - debt), "cash": own * rng.uniform(0, 0.4), "rd": rd * s, "gp": s * rng.uniform(0.2, 0.8)}
        firms[k] = f
    r = study(firms, show=False)["traits"]
    assert r["research"]["win"]["holds"] and r["debt"]["win"]["holds"], "what makes winners must be found"
    assert abs(places(np.array([3.0, 1.0, np.nan, 2.0, 2.0]))[3] - places(np.array([3.0, 1.0, np.nan, 2.0, 2.0]))[4]) < 1e-12
    return [t for t in ("gross", "cash", "real", "building", "steady") if r[t]["win"]["holds"]]


if __name__ == "__main__":
    if "--try" in sys.argv:
        DRAWS = 200
        false = [made_up(seed) for seed in range(1, 13)]
        n = sum(map(len, false))
        assert n <= 6, f"what does nothing is found too often: {false}"
        print(f"made-up firms, twelve times: research and debt are found every time; of 60 looks at traits that do nothing {n} said they do")
    else:
        firms = load()
        r = study(firms, show="--after" not in sys.argv)
        import multiprocessing                             # the two looks side by side: a minute instead of two
        with multiprocessing.get_context("fork").Pool(2) as pool:
            a, b = pool.apply_async(afterwards, (firms, r)), pool.apply_async(second, (firms,))
            r["after"], r["second"] = a.get(), b.get()
        (HERE / "firms.json").write_text(json.dumps(r, indent=1, default=float) + "\n", encoding="utf-8")
