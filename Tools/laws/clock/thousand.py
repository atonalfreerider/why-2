"""Thousands of lines from matter, life and mind: which law foretells which kind of thing, and can one tell beforehand?

    python3 Tools/laws/clock/thousand.py            reads the lines, writes thousand.json
    python3 Tools/laws/clock/thousand.py --try      on made-up lines only, to see that the program does what it says

The lines lie outside the repository (LINES below, one file for each group: {"group", "kind", "source", "url", "licence", "read", "series": {name: [[t, x], ...]}});
which groups, how they are drawn and what is expected of each stands here and was locked before the first line was fetched. Words: PLAN.md, part 2.

For every line the clock is set at 50, 60, 70, 80 and 90 of 100 of its length, if at least 20 values are known by then. Distances: 1, 3 and 10 steps.
Amounts are reckoned in logarithms, levels as they are. A miss is counted in usual steps: the mean size of the line's own yearly change before the clock.
"""
import concurrent.futures
import json
import math
import os
import pathlib
import random
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import fits  # noqa: E402

LINES = pathlib.Path(os.environ.get("WHY_LINES", pathlib.Path.home() / ".cache" / "why2-laws" / "lines"))
WORKERS = 8
SEED, MOST, KNOWN, AHEAD, PLACES, CAP = 2712, 400, 20, (1, 3, 10), (.5, .6, .7, .8, .9), 50.0

# group: (tier, kind, how the lines are drawn, the single law that should do best, why)
GROUPS = {
    "sea": ("matter", "level", "yearly sea level at the tide gauges of PSMSL (RLR), 50 years or more", "line",
            "It rises steadily and swings around the rise; what is above the line today will not stay above it."),
    "air": ("matter", "level", "yearly mean temperature at weather stations of GHCN-M v4 (adjusted), 80 years or more", "usual-level",
            "Each year is thrown anew around a level that moves slowly."),
    "rivers": ("matter", "amount", "yearly mean flow of undisturbed rivers of the USGS (HCDN-2009), 50 years or more", "usual-level",
               "Rain has almost no memory; the ground has a little."),
    "ice": ("matter", "level", "mass of glaciers, the yearly balances added up (WGMS), 30 years or more", "usual-pace",
            "What melts adds up. The loss goes on with the warmth that drives it."),
    "animals": ("life", "amount", "yearly counts of animals (Global Population Dynamics Database), 25 years or more", "return",
                "Too many eat too much, few leave room: numbers are pulled back to what the land carries."),
    "harvests": ("life", "amount", "yields of crops by country (FAO), 50 years or more", "line",
                 "A steady rise with weather around it: a bad year is made good in the next one."),
    "catches": ("life", "amount", "yearly catch of fishes by species (FAO), 50 years or more", "stays",
                "Fleets move on, stocks break: there is neither a level nor a pace to go back to."),
    "measles": ("life", "amount", "cases of measles by country and year (WHO), 35 years or more", "line",
                "Vaccines take it down for decades; the outbreaks swing around that road."),
    "incomes": ("mind", "amount", "output for each head by country (Maddison 2023), 60 years or more", "four-fifths",
                "What lasts of a pace is its slow part."),
    "business": ("mind", "amount", "yearly lines of the M4 contest (firms, trades, finance, people), 25 values or more", "bend",
                 "Growth of the last years goes on for a while and fades. Known from the contest itself: the ending is not hidden here."),
    "names": ("mind", "amount", "first names of children in the USA, share of all births, 60 years or more above 100 a year", "bend",
              "People copy what others lately took up: a rise goes on for some years, then it bends."),
    "machines": ("mind", "amount", "use of techniques by country for each head (CHAT, Comin and Hobijn), 30 years or more", "bend",
                 "What spreads runs into those who have it already."),
    "prices": ("mind", "amount", "yearly prices of raw stuffs after inflation (World Bank), 40 years or more", "stays",
               "What is known is in the price."),
}


# ---------------------------------------------------------------- the laws: y (what is known, at most the last 60 values) and h steps ahead

def _memory1(y):
    c, (a,), level = fits.memory(y, 1)
    a = min(max(a, 0.0), 0.98)
    return a, level if y.min() <= level <= y.max() else float(y.mean())


def _pace(y, k):
    k = min(k, len(y) - 1)
    return (y[-1] - y[-1 - k]) / k


def _theta(y, h):
    """The professionals' simple one: the level by fading memory, and half the pace of the straight line."""
    b = fits.straight(np.arange(len(y)), y)[1]
    a = np.linspace(0.05, 1.0, 20)
    s, err = np.full(20, y[0]), np.zeros(20)
    for v in y[1:]:
        err += (v - s) ** 2
        s = s + a * (v - s)
    k = int(np.argmin(err))
    a, s = float(a[k]), float(s[k])
    return s + b / 2 * (h - 1 + 1 / a)


def _limit(y, h):
    f, _ = fits.limit([(i, math.exp(v)) for i, v in enumerate(y)])
    return math.log(max(f(len(y) - 1 + h), 1e-300)) + (y[-1] - math.log(max(f(len(y) - 1), 1e-300)))


def _feeds(y, h):
    f, end = fits.feeds_itself([(i, math.exp(v)) for i, v in enumerate(y)])
    x = f(len(y) - 1 + h)
    return y[-1] + 5.0 if math.isinf(x) or x <= 0 else min(math.log(x), y[-1] + 5.0)


def _memory2(y, h):
    c, a, _ = fits.memory(y, 2)
    v = fits.run_memory(list(y), c, a, h)
    lo, hi = y.min() - 3 * np.ptp(y), y.max() + 3 * np.ptp(y)
    return min(max(v, lo), hi)


LAWS = {
    "stays": ("chance", lambda y, h, amount: y[-1]),
    "usual-level": ("balance", lambda y, h, amount: float(y[-30:].mean())),
    "return": ("balance", lambda y, h, amount: (lambda a, m: m + a**h * (y[-1] - m))(*_memory1(y))),
    "line": ("growth", lambda y, h, amount: (lambda a, b: a + b * (len(y) - 1 + h))(*fits.straight(np.arange(len(y)), y))),
    "usual-pace": ("growth", lambda y, h, amount: y[-1] + h * _pace(y, 30)),
    "last-pace": ("growth", lambda y, h, amount: y[-1] + h * _pace(y, 5)),
    "four-fifths": ("growth", lambda y, h, amount: y[-1] + 0.8 * h * (_pace(y, 5) + _pace(y, 30)) / 2),
    "bend": ("limit", lambda y, h, amount: y[-1] + _pace(y, 5) * sum(0.9**i for i in range(1, h + 1))),
    "limit": ("limit", lambda y, h, amount: _limit(y, h) if amount else y[-1]),
    "feeds-itself": ("growth", lambda y, h, amount: _feeds(y, h) if amount else y[-1]),
    "memory-of-two": ("chase", lambda y, h, amount: _memory2(y, h)),
    "theta": ("balance", lambda y, h, amount: _theta(y, h)),
}


# ---------------------------------------------------------------- what can be seen before the clock, and what it says

def look(y):
    """Five things one can see in a line before the clock."""
    d, n = np.diff(y), len(y) - 1
    t = np.arange(len(y))
    a, b = fits.straight(t, y)
    rest = y - (a + b * t)                                                               # what is left beside the straight line
    sd = float(d.std(ddof=1)) or 1e-12
    k = max(4, n // 5)
    free = np.array([rest[i + k] - rest[i] for i in range(len(y) - k)])
    pull = float((free**2).mean()) / (k * sd**2)                                       # about 1: it wanders freely; near 0: something pulls it back
    if pull < 0.35:                                                                      # is there a steady pace? (the pace, times its error)
        drift = abs(b) * math.sqrt(float(((t - t.mean()) ** 2).sum())) / (float(rest.std(ddof=2)) or 1e-12)
    else:
        drift = abs(float(d.mean())) * math.sqrt(n) / sd
    third = max(n // 3, 2)
    bend = float(d[-third:].mean() - d[:third].mean()) / (sd * math.sqrt(2 / third)) * (1 if d.mean() >= 0 else -1)      # below 0: the pace fades
    keeps = float((rest[1:] * rest[:-1]).sum() / ((rest[:-1] ** 2).sum() or 1e-12))      # how much of a distance from the line is left after one step
    beat = 0.0
    if rest.std() > 1e-12:
        _, (p, q), _ = fits.memory(rest, 2)
        if p * p + 4 * q < 0 and -q > 0:                                                # complex roots: it swings
            size, turn = math.sqrt(-q), 2 * math.pi / math.acos(max(min(p / (2 * math.sqrt(-q)), 1), -1))
            if 3 <= turn <= len(y) / 3:
                beat = size                                                             # how much of a swing is left after one step
    return dict(drift=drift, pull=pull, bend=bend, keeps=keeps, beat=beat)


def rule(s):
    """From what is seen to the law. This is the theory in a few lines."""
    if s["beat"] > 0.8:
        return "memory-of-two"                          # it swings: hunter and hunted
    if s["pull"] < 0.35:                                # something pulls it back
        if s["drift"] >= 3:
            return "line"                               # to a road that rises or falls steadily
        return "return" if s["keeps"] >= 0.3 else "usual-level"      # to a level, slowly or at once
    if s["drift"] < 2:
        return "return" if s["pull"] < 0.5 else "stays"  # no pace: pulled back a little, or wandering freely
    if s["bend"] < -2:
        return "bend"                                   # the pace fades: something is running full
    return "four-fifths"                                # a pace that lasts, less its luck


def inner(y, h, amount):
    """The law that would have been best on the line's own past: up to five earlier clocks, the same distance."""
    miss, n = {k: 0.0 for k in LAWS}, 0
    for back in range(5):
        cut = len(y) - h - back * max(h // 2, 1)
        if cut < 12:
            break
        n += 1
        for k, (_, f) in LAWS.items():
            miss[k] += min(abs(f(y[:cut], h, amount) - y[cut + h - 1]), 1e6)
    return min(miss, key=miss.get) if n else "stays"


# ---------------------------------------------------------------- running

def forecasts(points, amount):
    x = np.array([v for _, v in points], float)
    for place in PLACES:
        n = int(round(place * len(x)))
        if n < KNOWN:
            continue
        known = x[max(0, n - 60):n]
        if amount:
            up = known[known > 0]
            if len(up) < len(known) * 0.5:
                continue
            low = up.min() / 2
            y, after = np.log(np.where(known > 0, known, low)), lambda v, low=low: math.log(v if v > 0 else low)
        else:
            y, after = known, float
        step = float(np.abs(np.diff(y)).mean())
        if step <= 1e-9:
            continue
        seen = look(y)
        for h in AHEAD:
            if n + h > len(x):
                continue
            true = after(x[n + h - 1])
            said = {k: float(f(y, h, amount)) for k, (_, f) in LAWS.items()}
            said = {k: v if math.isfinite(v) else float(y[-1]) for k, v in said.items()}
            said["middle-of-all"] = float(np.median([said[k] for k in LAWS]))
            said["by-the-rule"] = said[rule(seen)]
            said["by-its-own-past"] = said[inner(y, h, amount)]
            yield dict(h=h, n=n, seen=seen, rule=rule(seen), miss={k: min(abs(v - true) / step, CAP) for k, v in said.items()})


def _one(job):
    return list(forecasts(*job))


def group_result(name, series, amount):
    ids = sorted(series)
    rng = random.Random(f"{SEED}{name}")
    rng.shuffle(ids)
    ids = ids[:MOST]
    half = {i: k % 2 for k, i in enumerate(ids)}
    with concurrent.futures.ProcessPoolExecutor(WORKERS) as pool:
        per = dict(zip(ids, pool.map(_one, [(series[i], amount) for i in ids], chunksize=8)))
    names = list(next(r for v in per.values() for r in v)["miss"])

    def mean(h, k, part=None):
        v = [np.mean([r["miss"][k] for r in per[i] if r["h"] == h]) for i in ids if (part is None or half[i] == part) and any(r["h"] == h for r in per[i])]
        return float(np.mean(v)) if v else None

    out = {}
    for h in AHEAD:
        base = mean(h, "stays")
        if not base:
            continue
        row = {k: mean(h, k) / base for k in names}
        best = {p: min(LAWS, key=lambda k: mean(h, k, p)) for p in (0, 1)}              # learned from the other half of its own kind
        a, b = mean(h, best[1], 0), mean(h, best[0], 1)
        n0 = sum(1 for i in ids if half[i] == 0 and any(r["h"] == h for r in per[i]))
        n1 = sum(1 for i in ids if half[i] == 1 and any(r["h"] == h for r in per[i]))
        row["by-its-kind"] = (a * n0 + b * n1) / (n0 + n1) / base
        out[h] = row
    keys = names + ["by-its-kind"]
    total = {k: math.exp(sum(math.log(out[h][k]) for h in out) / len(out)) for k in keys}
    picks = {}
    for v in per.values():
        for r in v:
            picks[r["rule"]] = picks.get(r["rule"], 0) + 1
    seen = {k: float(np.median([r["seen"][k] for v in per.values() for r in v])) for k in ("drift", "pull", "bend", "keeps", "beat")}
    return dict(lines=sum(1 for v in per.values() if v), forecasts=sum(len(v) for v in per.values()), by_distance=out, total=total, picks=picks, seen=seen,
                best=min(LAWS, key=lambda k: total[k]))


def verdict(groups):
    """The questions of the plan, answered by number."""
    keys = list(next(iter(groups.values()))["total"])
    allin = {k: math.exp(sum(math.log(g["total"][k]) for g in groups.values()) / len(groups)) for k in keys}
    single = {}
    for name in groups:                                 # the best single law, chosen on the other groups
        rest = [g for n, g in groups.items() if n != name]
        k = min(LAWS, key=lambda k: sum(math.log(g["total"][k]) for g in rest))
        single[name] = (k, groups[name]["total"][k])
    allin["best-single-of-the-others"] = math.exp(sum(math.log(v) for _, v in single.values()) / len(single))
    hits = {n: GROUPS[n][3] == g["best"] for n, g in groups.items()}
    near = {n: g["total"][GROUPS[n][3]] / g["total"][g["best"]] for n, g in groups.items()}
    wins = {c: sum(groups[n]["total"][c] < single[n][1] for n in groups) for c in ("by-the-rule", "by-its-own-past", "by-its-kind", "middle-of-all")}
    return dict(all=allin, single={n: k for n, (k, _) in single.items()}, hits=hits, near=near, wins=wins, groups=len(groups))


def show(groups):
    v = verdict(groups)
    for n, g in groups.items():
        tier, *_, want, _ = GROUPS[n]
        t = g["total"]
        print(f"{n:9} {tier:6} {g['lines']:4} lines {g['forecasts']:6} forecasts  best {g['best']:13} {t[g['best']]:.3f}  expected {want:12} {t[want]:.3f}  "
              f"rule {t['by-the-rule']:.3f}  own past {t['by-its-own-past']:.3f}  kind {t['by-its-kind']:.3f}  middle {t['middle-of-all']:.3f}")
    print("\nall groups alike (1 = nothing changes):")
    for k, x in sorted(v["all"].items(), key=lambda kv: kv[1]):
        print(f"   {k:26} {x:.3f}")
    print("\nthe expected law was the best in", sum(v["hits"].values()), "of", v["groups"], "groups; choosers better than the best single law of the others in", v["wins"])
    return v


def made_up():
    """Lines whose law is known, to see that each law is found where it rules. Says nothing about the world."""
    rng = np.random.default_rng(1)
    N, S = 80, 40

    def lines(f):
        return {str(i): [[t, float(v)] for t, v in enumerate(f(rng))] for i in range(S)}
    walk = lambda r: np.exp(np.cumsum(r.normal(0, .1, N)))
    pace = lambda r: np.exp(np.cumsum(r.normal(.05, .1, N)))
    level = lambda r: np.exp(3 + r.normal(0, .2, N))
    trend = lambda r: np.exp(1 + .03 * np.arange(N) + r.normal(0, .1, N))

    def back(r):
        y = [0.0]
        for _ in range(N - 1):
            y.append(.6 * y[-1] + r.normal(0, .2))
        return np.exp(np.array(y))

    def swing(r):
        y = [0.0, .3]
        for _ in range(N - 2):
            y.append(1.55 * y[-1] - .95 * y[-2] + r.normal(0, .1))
        return np.exp(np.array(y))
    scurve = lambda r: 100 / (1 + np.exp(-(np.arange(N) - r.uniform(30, 60)) / 6)) * np.exp(r.normal(0, .01, N))
    for name, f in dict(walk=walk, pace=pace, level=level, trend=trend, back=back, swing=swing, scurve=scurve).items():
        g = group_result(name, lines(f), True)
        top = sorted(LAWS, key=lambda k: g["total"][k])[:3]
        print(f"{name:7} best {', '.join(f'{k} {g['total'][k]:.2f}' for k in top)}   rule {g['total']['by-the-rule']:.2f} {dict(sorted(g['picks'].items(), key=lambda kv: -kv[1]))}")


def main(argv):
    if "--try" in argv:
        return made_up()
    groups = {}
    for name, (_, kind, *_) in GROUPS.items():
        f = LINES / f"{name}.json"
        if f.exists():
            groups[name] = group_result(name, json.loads(f.read_text())["series"], kind == "amount")
        else:
            print(name, "is not there yet")
    if groups:
        v = show(groups)
        (HERE / "thousand.json").write_text(json.dumps(dict(groups=groups, verdict=v), indent=1, default=float), encoding="utf-8")


if __name__ == "__main__":
    main(sys.argv[1:])
