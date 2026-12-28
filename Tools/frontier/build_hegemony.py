#!/usr/bin/env python3
"""The shares of the world's power, for the map: Assets/Resources/Data/frontier/hegemony.json. A land is drawn as large as its share.

From research/moat/hegemony.json (twenty lands, every fifth year from 1980 to 2025, seven levers of power, each a share of the world, their plain
mean, "mean7"), research/moat/republics.json (the people of the fifteen Soviet republics) and research/moat/parts.json (what the parts of four lands
make). Everything here follows from those three files: run it again when they change, then land.py --layout, then the builders of places (build.py, build_companies.py, build_rivers.py, build_power.py, build_sky.py).

- The end of the Soviet Union (25 December 1991) is a jump: the year stands twice in the list, before and after. Until then Ukraine, Belarus,
  Moldova and Central Asia are parts of Moscow's land. Where a land is drawn in several tiles, "parts" says
  what lies on each.
- What comes after the last year is not known. Two rules for the middle were tested on the same rows, each land judged by the others: "a land that
  gained goes on gaining" and "it stays as it is". The second misses by less and is taken. How far shares strayed from it within 5, 10, 15, 20
  and 25 years gives the field.

    python3 Tools/frontier/build_hegemony.py
"""
import json
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
from zones import IDS, NAMES  # noqa: E402

OUT = os.path.join(ROOT, "Assets/Resources/Data/frontier/hegemony.json")
LEVERS = ["make", "fight", "bombs", "pay", "know", "own", "need"]
MEAN = "mean7"                                                    # the file keeps the mean without the bombs as well, for comparison
MEASURES = ["power"] + LEVERS
# the word on a button, the word beside a bar, and what is counted
WORDS = {"power": ("All", "Power", "The plain mean of seven shares: what a land makes, what it spends on arms, its atom bombs, how far its money is used, what it spends on research, what its firms are worth, what it sells abroad."),
         "make": ("Makes", "Makes", "What a land makes in a year."), "fight": ("Arms", "Arms", "What it spends on its armed forces."),
         "bombs": ("Bombs", "Bombs", "How many of the world's atom bombs it holds; careful estimates."),
         "pay": ("Currency", "Currency", "How much others keep its money in store and trade in it."), "know": ("Knows", "Knows", "What it spends on research, by what that money buys there."),
         "own": ("Owns", "Owns", "What its listed firms are worth."), "need": ("Sells", "Sells", "What it sells to others, goods and services.")}
UNION = "RUS"                                                     # the land that broke
BREAK = 1991.98                                                   # 25 December 1991
UNION_TILES = ["REU.east", "REU.asia"]                            # drawn as parts of the Soviet Union until then
# Russia alone in 1992, in hundredths of the world (hegemony.json, breaks: "how"); checked below against the mean given there
ALONE = {"make": 1.9, "fight": 1.1, "bombs": 64.6, "pay": 0, "know": 1.6, "own": 0, "need": 1.5}      # the bombs: what the mean of seven after the break leaves for them
# what a card says of a land in the years before it was what it is now
BEFORE = {"EU27": {"until": 1993.83, "name": "Today's EU", "text": "It is not one union yet. Six of these lands stood in Moscow's alliance until 1991."},
          "REU": {"until": BREAK, "name": "Rest of Europe", "text": "Turkey, Yugoslavia, Switzerland and Norway are counted here. Ukraine and Central Asia are Soviet."}}
# in what a land grew or shrank most
IN = {"make": "in what it makes", "fight": "in what it spends on arms", "bombs": "in atom bombs", "pay": "in how much its money is used", "know": "in what it spends on research",
      "own": "in what its companies are worth", "need": "in what it sells abroad"}
LEAST = .0006                                                     # a lever a land does not have still leaves an islet to point at
HORIZONS = [5, 10, 15, 20, 25]


def shares(H):
    """measure x land x year, 0 to 1, with the year of the break twice."""
    R = {(r["land"], r["year"]): r for r in H["rows"]}
    years = sorted({y for _, y in R})
    S = np.array([[[R[z, y][MEAN if m == "power" else m] for y in years] for z in IDS] for m in MEASURES])
    assert np.abs(S.sum(1) - 1).max() < 2e-3, "the shares of a year do not add up"
    S /= S.sum(1, keepdims=True)
    b = next(b for b in H["breaks"] if b["land"] == UNION)
    assert b["when"].startswith("1991-12"), b["when"]
    before = {m: S[i, IDS.index(UNION), years.index(1990)] for i, m in enumerate(MEASURES)}
    after = {m: ALONE[m] / 100 for m in LEVERS}
    after["power"] = sum(after.values()) / len(LEVERS)
    assert abs(100 * before["power"] - b["before7"]) < .11 and abs(100 * after["power"] - b["after7"]) < .06, ("the file's break no longer fits ALONE", before["power"], after["power"], b)
    # all others keep their sizes among each other, on the way from 1990 to 1995
    u, i0, i1 = IDS.index(UNION), years.index(1990), years.index(1995)
    f = (BREAK - 1990) / 5
    two = []
    for own in (before, after):
        v = np.zeros(S.shape[:2])
        for i, m in enumerate(MEASURES):
            rest = [S[i, :, k] / (1 - S[i, u, k]) for k in (i0, i1)]
            v[i] = ((1 - f) * rest[0] + f * rest[1]) * (1 - own[m])
            v[i, u] = own[m]
        two.append(v / v.sum(1, keepdims=True))
    S = np.concatenate([S[..., :i0 + 1], np.stack(two, -1), S[..., i1:]], -1)
    return years[:i0 + 1] + [BREAK, BREAK] + years[i1:], S


def logit(s): return np.log(s / (1 - s))


def strays(years, S, h):
    """How the shares moved within h years: (start, change), changes on the scale ln(s / (1 - s)), which a share of the whole can use up. Not across the break."""
    out = []
    file_years = [y for y in years if y != BREAK]
    at = {y: years.index(y) for y in file_years}
    for i, z in enumerate(IDS):
        for y in file_years:
            if y + h not in at or z == UNION and y < BREAK < y + h: continue
            a, b = S[i, at[y]], S[i, at[y + h]]
            if a < .002 or b < .0005: continue                    # a lever hardly there yet
            out.append((z, y, a, logit(b) - logit(a)))
    return out


def rule(years, S):
    """Does a land that gained go on gaining? Each land is judged by the strength of that habit among all others. Mean miss in points of the world's 100."""
    out = []
    file_years = [y for y in years if y != BREAK]
    at = {y: years.index(y) for y in file_years}
    for h in HORIZONS:
        for back in (5, 10, 15):
            rows = []
            for i, z in enumerate(IDS):
                for y in file_years:
                    if y + h not in at or y - back not in at or z == UNION and y - back < BREAK < y + h: continue
                    rows.append((i, 100 * (S[i, at[y]] - S[i, at[y - back]]), 100 * (S[i, at[y + h]] - S[i, at[y]])))
            if len(rows) < 30: continue
            who, x, d = (np.array(v) for v in zip(*rows))
            miss = np.zeros(len(d))
            for i in range(len(IDS)):
                o = who == i
                if o.any(): miss[o] = d[o] - (x[~o] * d[~o]).sum() / (x[~o] ** 2).sum() * x[o]
            out.append(dict(years=h, back=back, cases=len(d), stays=round(float(np.sqrt((d ** 2).mean())), 2), goesOn=round(float(np.sqrt((miss ** 2).mean())), 2)))
    return out


def spread(years, S):
    """The width of the field: a stray is typically c (h / 10)^p (s / .05)^-q, large lands less than small ones. Fitted by likelihood, two-sided, then the
    tail is counted: how many widths a share moved up (or down) with a chance of 1/2, .45 ... 1/20."""
    rows = [(h, a, abs(d)) for h in HORIZONS for _, _, a, d in strays(years, S, h)]
    h, a, d = (np.array(v) for v in zip(*rows))
    best = None
    for p in np.arange(.2, 1.01, .02):
        for q in np.arange(-.1, .51, .02):
            w = (h / 10) ** p * (a / .05) ** -q
            c = (d / w).mean()
            cost = np.log(c * w).sum() + len(d)
            if best is None or cost < best[0]: best = (cost, c, p, q)
    _, c, p, q = best
    z = d / (c * (h / 10) ** p * (a / .05) ** -q)
    return dict(c=round(float(c), 4), p=round(float(p), 2), q=round(float(q), 2), tail=[round(float(np.quantile(z, k)), 3) for k in np.arange(0, .91, .1)], cases=len(d))


def later(share, f, years):
    """The share that one in twenty futures falls short of, and the one that one in twenty goes beyond."""
    w = f["c"] * (years / 10) ** f["p"] * (share / .05) ** -f["q"] * f["tail"][-1]
    x = logit(share)
    return 1 / (1 + math.exp(w - x)), 1 / (1 + math.exp(-w - x))


def num(v): return f"{100 * v:.0f}" if v >= .0995 else f"{100 * v:.1f}"


def together(H, years, lever):
    """What all lands together spend on arms (billion dollars of that year), or how many atom bombs they hold, at the years of the shares."""
    all = {}
    for r in H["rows"]: all[r["year"]] = all.get(r["year"], 0) + ((r["raw"] or {}).get(lever) or 0)
    return [round(float(np.interp(y, sorted(all), [all[k] for k in sorted(all)])), 1) for y in years]


def since(z, years, S):
    """Why a land is as large as it is: the lever that moved most the way its whole share went since 1980, in one sentence made of the numbers; and for some lands
    what one must know besides."""
    i = IDS.index(z)
    s, now = S[0, i], {m: S[k, i, -1] for k, m in enumerate(MEASURES)}
    was = lambda k: {m: S[n, i, k] for n, m in enumerate(MEASURES)}
    a, b, top = s[0], s[-1], max((k for k, y in enumerate(years) if y != BREAK), key=lambda k: s[k])
    if z == "USA":
        assert .47 < now["pay"] < .53 and (s == S[0].max(0)).all(), now
        return f"It has led in every year since 1980. Half of the money the world saves and trades is dollars, and its companies are worth {num(now['own'])} of every 100."
    if z == UNION:
        without = sum(now[m] for m in LEVERS if m != "bombs") / (len(LEVERS) - 1) / now["power"]
        assert .22 < without < .285, without                      # "a quarter"
        return (f"About {num(now['bombs'])} of every 100 atom bombs, {100 * now['make']:.0f} of every 100 dollars made. Without its bombs it would be a quarter as large. "
                f"Until 1991 it was the Soviet Union, with {num(s[years.index(BREAK)])}.")
    if b > 5 * a:
        assert z == "CHN", z
        return f"It had next to nothing in 1980. Today it makes {num(now['make'])} of every 100 dollars, sells {num(now['need'])}, and pays {num(now['know'])} of every 100 spent on research."
    if s[top] > 1.25 * max(a, b):
        then, m = was(top), max(LEVERS, key=lambda m: was(top)[m] - now[m])
        assert m == "own", (z, m)
        return f"It was largest in {years[top]:.0f}, when its companies were worth {num(then[m])} of every 100. Now they are worth {num(now[m])}."
    first, up = was(0), b > a
    far = lambda m: (now[m] - first[m]) * (1 if up else -1)
    m, second = sorted(LEVERS, key=far)[:-3:-1]
    said = f"It {'grew' if up else 'shrank'} most {IN[m]}"
    if far(second) > .88 * far(m) and num(now[m]) != num(now[second]): return said + f" and {IN[second]}: {num(first[m])} and {num(first[second])} of every 100 in 1980, {num(now[m])} and {num(now[second])} now."
    said += ": "
    if first[m] < .0005: said += f"none in 1980, about {num(now[m])} of every 100 now."
    else: said += f"{num(first[m])} of every 100 in 1980, {num(now[m])} now."
    if z == "SAS":
        assert m == "bombs"
        said = said[:-1] + ", all of them Pakistan's."
    if z == "REU":
        assert m == "fight"                                       # hegemony.json, how: Ukraine 84 of 156 billion
        said = said[:-1] + ", over half of it Ukraine's. Switzerland and Norway are counted here too."
    return said


def people(years):
    """Thousand people of every tile and of the lands that changed with the break, at the years of the shares."""
    from shapes import TILES
    pop = {z: {int(y): v for y, v in s.items()} for z, s in json.load(open(os.path.join(HERE, "population.json"), encoding="utf-8"))["thousands"].items()}
    R = json.load(open(os.path.join(HERE, "research/moat/republics.json"), encoding="utf-8"))
    at = lambda z, y: float(np.interp(y, sorted(pop[z]), [pop[z][k] for k in sorted(pop[z])]))
    rep = lambda k, y: float(np.interp(y, R["years"], R["thousands"][k]))
    tiles, lands = {}, {z: [] for z in IDS}
    for n, y in enumerate(years):
        union = y < BREAK or y == BREAK and years.index(y) == n
        gone = {k: rep(k, y) for k in ("REU.east", "REU.asia", "caucasus", "baltic")}
        now = {z: at(z, y) for z in IDS}
        if union:
            now["RUS"] += sum(gone.values())
            now["REU"] -= gone["REU.east"] + gone["REU.asia"] + gone["caucasus"]
            now["EU27"] -= gone["baltic"]
        for z in IDS: lands[z].append(now[z])
        for tid, z, part, _ in TILES:
            if tid in UNION_TILES: v = gone[tid]
            elif tid == "RUS": v = now["RUS"] - (gone["REU.east"] + gone["REU.asia"] if union else 0)
            elif tid == "REU.turkey": v = now["REU"] - (0 if union else gone["REU.east"] + gone["REU.asia"])       # Turkey, the Caucasus and the rest of Europe
            else: v = now[z] * (part / sum(p for _, q, p, _ in TILES if q == z) if part else 1)
            tiles.setdefault(tid, []).append(v)
    return tiles, lands


def parts(years, S, tiles):
    """What lies on each tile of a land that is drawn in several, of all the land holds, by measure and step. A land's levers lie where its output is
    made (research/moat/parts.json), the Soviet Union's where its people lived; but its bombs were Moscow's and went to Russia, and South Asia's
    are Pakistan's."""
    from shapes import TILES
    made = json.load(open(os.path.join(HERE, "research/moat/parts.json"), encoding="utf-8"))
    bombs = {UNION: UNION, "SAS": "SAS.west"}
    whose = {t[0]: t[1] for t in TILES}
    out = {t: np.ones((len(MEASURES), len(years))) for t in whose}
    for n, y in enumerate(years):
        union = n <= years.index(BREAK)
        at = {t: UNION if union and t in UNION_TILES else z for t, z in whose.items()}
        for i, z in enumerate(IDS):
            on = [t for t in whose if at[t] == z]
            if len(on) == 1: continue
            by = np.array([tiles[t][n] if z == UNION else np.interp(y, made["years"], made["output"][t]) for t in on], float)
            by = np.tile(by / by.sum(), (len(MEASURES), 1))
            if z in bombs: by[MEASURES.index("bombs")] = [1 - .004 * (len(on) - 1) if t == bombs[z] else .004 for t in on]      # a trace, so that nothing is of no size
            held = S[1:, i, n]
            by[0] = (held[:, None] * by[1:]).sum(0) / held.sum()
            for t, row in zip(on, by.T): out[t][:, n] = row
    return {t: v for t, v in out.items() if (v < 1).any()}


def weights(now):
    """That the seven levers count alike is a choice: who would lead under others, tried on many random ones?"""
    mean = np.random.default_rng(1).dirichlet(np.ones(len(now)), 20000) @ now
    order = np.argsort(-mean, 1)
    who = lambda place: ", ".join(f"{IDS[i]} {n / len(order):.1%}" for i, n in sorted(((i, (order[:, place] == i).sum()) for i in range(len(IDS))), key=lambda p: -p[1])[:3])
    us = 100 * np.percentile(mean[:, IDS.index("USA")], [5, 95])
    print(f"other weights: first {who(0)}; second {who(1)}; the United States between {us[0]:.0f} and {us[1]:.0f} of 100 in nine of ten")


def main():
    H = json.load(open(os.path.join(HERE, "research/moat/hegemony.json"), encoding="utf-8"))
    years, S = shares(H)
    tiles, lands = people(years)
    held = parts(years, S, tiles)
    tests = rule(years, S[0])
    better = np.mean([t["goesOn"] < t["stays"] for t in tests])
    print("which rule misses by less (points of 100, root mean square):", *(f"\n  {t['years']:2d} years ahead, looking {t['back']:2d} back: stays {t['stays']:.2f}, goes on {t['goesOn']:.2f}  ({t['cases']} cases)" for t in tests))
    assert better < .5, "the habit of gaining now forecasts better than staying: change the middle of the field"
    fields = [spread(years, S[i]) for i in range(len(MEASURES))]
    now = S[..., -1]
    for m, f in zip(MEASURES, fields): print(f"{m:6s} typical stray in 10 years {f['c']:.2f} (at 5 of 100), grows as years^{f['p']}, shrinks with size^{f['q']}, one in twenty at {f['tail'][-1]:.2f} widths, {f['cases']} cases")
    for z in ("USA", "EU27", "CHN", "JPN", "IND", "RUS", "TWN", "AFR", "SAS"):
        i = IDS.index(z)
        print(f"  {z:5s} {100 * now[0, i]:5.1f} now; " + "; ".join("%d: %.1f to %.1f" % (2025 + h, *(100 * v for v in later(now[0, i], fields[0], h))) for h in (5, 10, 25)), "|", since(z, years, S))
    weights(now[1:])
    said = {z: since(z, years, S) for z in IDS}
    out = {"note": "Shares of the world's power, 1 = all of it. Made by Tools/frontier/build_hegemony.py from research/moat/hegemony.json (every value there with its source, basis and how). The power of a land is the plain mean of the seven levers; the "
                   "choice of the seven is judged. 'years' holds the end of the Soviet Union twice, before and after. 'field': how far shares strayed since 1980 (derived); the middle of the future is 'as it is', which missed by less than 'goes on as before' (tests).",
           "asOf": H.get("date", ""), "years": years, "least": LEAST, "arms": together(H, years, "fight"), "warheads": together(H, years, "bombs"),
           "measures": [{"id": m, "button": WORDS[m][0], "word": WORDS[m][1], "what": WORDS[m][2], "source": H["levers"][m]["source"] if m in H["levers"] else "", "url": H["levers"][m]["url"] if m in H["levers"] else "", "field": f} for m, f in zip(MEASURES, fields)],
           "lands": [dict({"id": z, "shares": [[round(float(v), 5) for v in S[m, i]] for m in range(len(MEASURES))], "people": [round(v) for v in lands[z]], "since": said[z]}, **({"before": BEFORE[z]} if z in BEFORE else {})) for i, z in enumerate(IDS)],
           "tiles": [dict({"id": t, "people": [round(v) for v in p]}, **({"parts": [[round(float(v), 4) for v in row] for row in held[t]]} if t in held else {})) for t, p in tiles.items()],
           "union": {"land": UNION, "name": "Soviet Union", "until": BREAK, "tiles": UNION_TILES}, "tests": tests}
    json.dump(out, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    print(os.path.getsize(OUT) // 1024, "KB;", "Union's people 1980 %.0fM, 1991 %.0fM" % (lands["RUS"][0] / 1e3, lands["RUS"][years.index(BREAK)] / 1e3), "; the names", len(NAMES))


if __name__ == "__main__":
    main()
