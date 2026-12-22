#!/usr/bin/env python3
"""The field everyone stands in: the laws of competition, what pushes the field, how fast each thing grows, and what may become of each firm and each trade.
Reads research/moat/{laws,shifts}.json (every number with its source), moats.json (build_moats.py), chain.json (build_chain.py) and the trades of the United
States since 1947 (Data/economy/industries.json); writes Assets/Resources/Data/frontier/field.json.

  python3 Tools/frontier/build_field.py [--out=DIR] [--chain=FILE] [--moats=FILE] [--print]

THE ODDS OF A FIRM are read off what became of others like it: every firm in the US register, 2010 to 2025 (research/moat/laws.json, "bases").
  1. What comes in: how much the sales of firms of its size and with its growth of the last year had changed after 1, 3 and 5 years. For ten years the five
     years after its growth and five more years of any firm of its size are put end to end, and moved so that their middle is the one that was counted.
  2. What it keeps: how the kept share of firms that kept as much had changed. Firms whose sales grow keep more as well: both are drawn with a common part
     (HAND_IN_HAND). A kept share never goes over MOST.
  3. Leaves are what stays: pay, wear and what is kept. Pay and wear stay the same part of sales.
  4. Whether it is still there: the share of firms of its size that were gone or bought, more for each year of losses in a row, less with a deep moat, as counted.
  5. Of what it keeps beyond the ordinary (what the middle firm keeps), so much is left after so many years: counted, behind a deep moat and without one.
A trade is not gone or bought. Its odds are how much the 25 trades of the United States really changed in every 1, 3, 5 and 10 years since 1947; for goods those
trades that make goods. The world's trades have not been counted for as long: they stand in for them.
Nothing here is a forecast of one firm. It says: this happened to firms like this one.
"""
import json, math, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
RESEARCH = os.path.join(HERE, "research", "moat"); DATA = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier")
YEARS = [1, 3, 5, 10]                                   # how far ahead
SHARES = [1, 2.5, 5, 10, 15, 20, 25, 30, 40, 50, 60, 70, 75, 80, 85, 90, 95, 97.5, 99]   # of 100 futures so many are smaller than the number in the same place
READ = [5, 10, 25, 50, 75, 90, 95]                      # the places at which the base rates were counted
DRAWS = 60000
HAND_IN_HAND = .5                                       # how much sales and the kept share move together; assumed, between not at all and wholly
MOST = .80                                              # of a dollar of sales nobody has kept more for long
GOODS = {"agriculture", "oil_gas", "mining_metals", "utilities", "manufacturing", "hardware"}     # trades that make things one can weigh


def load(name): return json.load(open(os.path.join(RESEARCH, name), encoding="utf-8"))


def normal(rng): return rng.standard_normal(DRAWS)


def at(z, q, log=True):
    """The value at a place of the bell curve, read between the counted places; beyond the outer ones it runs on as steeply as between the last two."""
    zs = np.array([-1.644854, -1.281552, -.67449, 0, .67449, 1.281552, 1.644854]); q = np.asarray(q, float); q = np.log(np.maximum(q, 1e-3)) if log else q
    y = np.interp(z, zs, q); y = np.where(z < zs[0], q[0] + (z - zs[0]) * (q[1] - q[0]) / (zs[1] - zs[0]), y)
    y = np.where(z > zs[-1], q[-1] + (z - zs[-1]) * (q[-1] - q[-2]) / (zs[-1] - zs[-2]), y)
    return np.exp(y) if log else y


def hazard(p): return -math.log(max(1e-9, 1 - p))


def row(rows, **k): return next(r for r in rows if all(r.get(a) == b for a, b in k.items()))


def size_of(usd): return "under1" if usd < 1 else "1to10" if usd < 10 else "10to50" if usd < 50 else "over50"


def pace_of(g):
    return "very fast (over 30%)" if g > .30 else "fast (15 to 30%)" if g > .15 else "growing (5 to 15%)" if g > .05 else "flat (-5 to 5%)" if g >= -.05 else "shrinking (below -5%)"


def start_of(m): return "loses money" if m < 0 else "0 to 5" if m < .05 else "5 to 10" if m < .10 else "10 to 15" if m < .15 else "15 to 20" if m < .20 else "20 to 30" if m < .30 else "over 30"


def losses(margin):
    """Years in a row, up to the last one known, in which more went out than came in."""
    n = 0
    for _, m in reversed([x for x in margin or [] if x[1] is not None]):
        if m >= 0: break
        n += 1
    return n


def lasted(n):
    return "no loss, sales over $100m" if n == 0 else "a loss in 1 year, sales over $100m" if n == 1 else "losses 2 years in a row, sales over $100m" if n == 2 else \
        "losses 3 to 4 years in a row, sales over $100m" if n < 5 else "losses 5 or more years in a row, sales over $100m"


def firm(n, moat, grow, bases):
    """Of 100 futures: how many times as much stays with it (0: gone or bought), and in how many it is gone."""
    F, M, C = bases["firms"], bases["margins"], bases["cash"]; rng = np.random.default_rng(1947)
    usd, kept, stays = n["usd"], n.get("kept"), n.get("stays"); size, pace = size_of(usd), pace_of(grow); big = size if size in ("under1", "1to10") else "over10"
    recent = lambda y, s=size: row(F["recent"]["rows"], size=s, years=y); after = lambda y: row(F["afterGrowth"]["rows"], size=big, before=pace, years=y)["times"]
    bad = losses((moat or {}).get("margin")); bad = max(bad, 1) if kept is not None and kept < 0 else bad
    m = kept / usd if kept is not None and usd > 0 else None; other = max(0.0, (stays - max(kept, 0)) / usd) if m is not None and stays is not None else None
    loss = m is not None and m < 0; leaves = not loss and other is not None and stays > .5        # one that loses money has no leaves to count: there it is what comes in
    margins = "over $10bn" if usd > 10 else "over $1bn" if usd > 1 else "$100m to $1bn"; start = start_of(m) if m is not None else None
    deep = (moat or {}).get("word") == "deep"; both = normal(rng); own, later, share, luck = normal(rng), normal(rng), normal(rng), rng.random(DRAWS)
    c, s = math.sqrt(HAND_IN_HAND), math.sqrt(1 - HAND_IN_HAND); out = {"gone": [], "q": []}
    for y in YEARS:
        if y < 10: sales = at(c * both + s * own, after(y))
        else:
            five, ten = recent(5)["times"], recent(10)["times"]
            sales = at(c * both + s * own, after(5)) * at(later, five) * (ten[3] / five[3] ** 2)
        times = sales
        if leaves:
            rows = [r for r in M["byStart"]["rows"] if r["size"] == margins and r["start"] == start and r["years"] == y] or [row(M["byStart"]["rows"], size="over $1bn", start=start, years=y)]
            then = np.minimum(m + at(c * both + s * share, rows[0]["change"], log=False), max(MOST, m)); times = sales * np.maximum(0, then + other) / (m + other)
        # gone or bought: between the middles of the size classes on the scale of doublings
        base = math.exp(np.interp(math.log(max(usd, .01)), [math.log(x) for x in (.3, 3.2, 22, 150)], [math.log(hazard(recent(y, k)["gone"])) for k in ("under1", "1to10", "10to50", "over50")]))
        mine, more, less = [row(C["rows"], who=w) for w in (lasted(bad), "sales over $100m, more comes in", "sales over $100m, more goes out")]
        every = (more["gone"][str(y)] * more["cases"] + less["gone"][str(y)] * less["cases"]) / (more["cases"] + less["cases"]); cash = hazard(mine["gone"][str(y)]) / hazard(every)
        wall = 1.0
        if deep:
            b = {r["moat"]: hazard(r["gone"]) for r in M["byMoat"]["rows"] if r["years"] == (10 if y == 10 else 5)}; wall = b["deep"] / b["look-alike"]
        gone = 1 - math.exp(-base * cash * wall); times = np.where(luck < gone, 0, times)
        out["gone"].append(round(gone, 3)); out["q"].append([round(float(v), 3) for v in np.percentile(times, SHARES)])
    out["of"] = "leaves" if leaves else "sales"; out["like"] = {"size": recent(1)["label"], "pace": pace, "losses": bad, "deep": deep}
    if leaves: out["like"]["keeps"] = start
    return out


def lead(M):
    """Of what a firm keeps beyond the middle firm, how much is left after so many years. Without a deep moat: counted for all firms over $1bn. Behind one: counted after five and ten
    years, against look-alikes; the first years are laid between as the others fall, for nobody has counted them."""
    others = [row(M["lead"]["rows"], size="over $1bn")["left"][str(y)] for y in YEARS]; ends = {"loses money": (-.3, 0), "0 to 5": (0, .05), "5 to 10": (.05, .10), "10 to 15": (.10, .15), "15 to 20": (.15, .20), "20 to 30": (.20, .30), "over 30": (.30, .60)}
    def ordinary(y):
        rows = sorted((ends[r["start"]], r["cases"]) for r in M["byStart"]["rows"] if r["size"] == "over $1bn" and r["years"] == y); half, below = sum(c for _, c in rows) / 2, 0
        for (lo, hi), c in rows:
            if below + c >= half: return lo + (hi - lo) * (half - below) / c
            below += c
    deep = {y: (r["middleLater"] - ordinary(y)) / (r["middleNow"] - ordinary(y)) for y in (5, 10) for r in [row(M["byMoat"]["rows"], moat="deep", years=y)]}
    five = YEARS.index(5); walls = [1 - (1 - deep[5]) * (1 - o) / (1 - others[five]) if y < 5 else deep[y] for y, o in zip(YEARS, others)]
    return {"deep": [round(v, 2) for v in walls], "others": others, "from": {"basis": "derived", "what": "how much of a lead over the middle firm is left after so many years, 2010 to 2025; behind a deep moat 57 firms, against look-alikes",
            "source": M["lead"]["source"], "url": M["lead"]["url"]}}


def trades(ids=None):
    """How many times as large the trades of the United States really were after so many years, all start years since 1947 together."""
    d = json.load(open(os.path.join(ROOT, "Assets", "Resources", "Data", "economy", "industries.json"), encoding="utf-8")); defl = {int(y): v for y, v in d["deflator"]}; out, cases = [], []
    for y in YEARS:
        r = []
        for i in d["industries"]:
            if ids and i["id"] not in ids: continue
            v = {int(a): b / defl[int(a)] for a, b in i["valueAdded"] if int(a) in defl and b > 0 and int(a) <= 2024}; r += [v[a + y] / v[a] for a in v if a + y in v]
        out.append([round(float(x), 3) for x in np.percentile(r, SHARES)]); cases.append(len(r))
    return out, cases


def first(e): return {k: e[k] for k in ("basis", "source", "url") if e.get(k)}


def build(chain, moats):
    L, S = load("laws.json"), load("shifts.json"); known = {n["id"]: n for n in chain["nodes"]}; by = {m["id"]: m for m in moats["moats"]}; grow = {g["id"]: g for g in S["growth"] if g.get("now") is not None}; missing = set()
    def here(ids):
        missing.update(i for i in ids if i not in known); return [i for i in ids if i in known]
    laws = []
    for l in L["laws"]:
        e = l["example"]; k = {"id": l["id"], "says": l["says"], "more": l["more"], "number": l["number"], "holds": l["holds"]["how"], "but": l["holds"]["but"], "against": l["against"], "wrongIf": l["wrongIf"],
             "seen": [{"id": s["id"], "why": s["why"]} for s in l["seenIn"] if here([s["id"]])], "example": e["says"], "exampleFrom": first(e), "from": first(l["evidence"][0]), "what": l["evidence"][0]["what"]}
        if l.get("curve"): k["curve"], k["curveOf"] = l["curve"], l["curveOf"]
        laws.append(k)
    pushes = []
    for p in S["between"]:
        k = {"name": p["name"], "kind": p["kind"], "from": p["from"], "to": p["to"], "when": p["when"], "did": p["did"], "number": p["number"], "up": here(p["lifted"]), "down": here(p["sank"]), **first(p)}
        if p.get("size") is not None: k["size"], k["sizeOf"] = p["size"], p["sizeOf"]
        for a, b in (("liftedNames", "upNames"), ("sankNames", "downNames")):
            if p.get(a): k[b] = p[a]
        pushes.append(k)
    now = [{"id": u["id"], "name": u["name"], "kind": u["kind"], "says": u["says"], "speed": u["speed"], "since": u["since"], "up": here(u["gains"]), "down": here(u["loses"]), **first(u)} for u in S["underWay"]]
    firms = {n["id"]: firm(n, by.get(n["id"]), grow[n["id"]]["now"] if n["id"] in grow else 0.0, L["bases"]) for n in chain["nodes"] if n["kind"] == "company" and n.get("usd")}
    every, cases = trades(); things, few = trades(GOODS); F = L["bases"]["firms"]["recent"]
    odds = {"years": YEARS, "shares": SHARES, "firms": firms, "trades": every, "goods": things, "lead": lead(L["bases"]["margins"]), "firmsFrom": {"basis": "derived", "what": "what became of 5,900 American firms, 2010 to 2025", "source": F["source"], "url": F["url"]},
            "tradesFrom": {"basis": "derived", "what": "how much 25 trades of the United States changed in every ten years since 1947", "source": "US Bureau of Economic Analysis, value added by industry", "url": "https://www.bea.gov/data/gdp/gdp-industry", "cases": cases, "goodsCases": few}}
    if missing: print("not in the chain:", ", ".join(sorted(missing)))
    return {"asOf": L["asOf"], "laws": laws, "pushes": pushes, "now": now, "whole": S["whole"]["now"], "growth": {k: [round(g["now"], 4), None if g.get("five") is None else round(g["five"], 4), g["basis"]] for k, g in grow.items() if k in known}, "odds": odds}


def onein(p): return "never" if p < .005 else f"1 in {1 / p:.0f}"


def main():
    opt = {a.split("=", 1)[0]: a.split("=", 1)[1] for a in sys.argv[1:] if a.startswith("--") and "=" in a}; out = opt.get("--out", DATA)
    chain = json.load(open(opt.get("--chain", os.path.join(DATA, "chain.json")), encoding="utf-8")); moats = json.load(open(opt.get("--moats", os.path.join(DATA, "moats.json")), encoding="utf-8")); f = build(chain, moats)
    path = os.path.join(out, "field.json"); json.dump(f, open(path, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    if "--print" in sys.argv:
        place = {s: i for i, s in enumerate(SHARES)}
        for k, o in sorted(f["odds"]["firms"].items(), key=lambda x: -x[1]["gone"][-1]):
            q = o["q"][-1]; print(f"{k:22}{o['of']:7} ten years: gone {o['gone'][-1]:.2f} ({onein(o['gone'][-1])}); 1 in 10 under {q[place[10]]:.2f}, half {q[place[25]]:.2f} to {q[place[75]]:.2f}, middle {q[place[50]]:.2f}, 1 in 10 over {q[place[90]]:.2f}   {o['like']}")
        for name in ("trades", "goods"): print(name, [(y, [r[place[s]] for s in (5, 10, 25, 50, 75, 90, 95)]) for y, r in zip(YEARS, f["odds"][name])])
    print(len(f["laws"]), "laws,", len(f["pushes"]), "pushes,", len(f["now"]), "under way,", len(f["growth"]), "paces,", len(f["odds"]["firms"]), "firms' odds;", os.path.getsize(path) // 1024, "KB")


if __name__ == "__main__": main()
