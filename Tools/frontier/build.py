#!/usr/bin/env python3
"""Assembles the frontier's data for the app: Assets/Resources/Data/frontier/world.json.

Reads the gathered research (research/*.json, every value with its source and url), the wealth curves (wealth.py), the lands (land.py) and what Jev judged
(people-judged.json, companies-judged.json, moves-judged.json). Measured values stay apart from assumed ones: a key that ends in "~" was assumed here.

    python3 Tools/frontier/build.py
"""
import json
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
import land  # noqa: E402
from cities import CITIES  # noqa: E402
from zones import IDS, NAMES  # noqa: E402

OUT = os.path.join(ROOT, "Assets/Resources/Data/frontier")
YEARS = [1980, 1990, 2000, 2010, 2020, 2025, 2030, 2040, 2050]
T_MAX, T_STEP = 9.0, .1
AWAY = 200 / 6371      # so far from where it is on Earth may a city's hill lie, and its street half as far again (radii of the Earth)


def load(name):
    p = os.path.join(HERE, name)
    return json.load(open(p, encoding="utf-8")) if os.path.exists(p) else None


def value(o):
    return o.get("value") if isinstance(o, dict) else None


def sig(v, n=3):
    return float(f"{v:.{n}g}")


def tiles():
    """The tiles of land.py's last run, with the two fields a place needs, where they lie in every one of YEARS and how much wider a person
    stands there than where the map is as large as its people."""
    meta = json.load(open(os.path.join(OUT, "land.json"), encoding="utf-8"))
    cache, ranks = (np.load(os.path.join(HERE, f)) for f in ("land-cache.npz", "land-ranks.npz"))
    N = meta["size"]
    power = next(m["at"] for m in meta["maps"] if m["id"] == "power")
    when = [meta["years"].index(y) for y in YEARS]
    for i, q in enumerate(meta["tiles"]):
        q["at"] = [power[i][k] for k in when]
        q["wide"] = math.sqrt(q["area"] / (q["people"] / 1000 * meta["landPerMillion"]))
        a = (np.arange(N) + .5) / N * 2 * q["half"] - q["half"]
        q["U"], q["V"] = np.meshgrid(a, a)
        q["cell"] = 2 * q["half"] / N
        q["sdf"], q["t"] = cache[q["id"] + "|sdf"], ranks[q["id"]]
        q["c"] = (q["lon"], q["lat"])
    return meta["tiles"]


def own(q, u, v, others):
    """The ground nearer to a city than to any other."""
    d = np.hypot(q["U"] - u, q["V"] - v)
    return np.all([d < np.hypot(q["U"] - a, q["V"] - b) for a, b in others] + [q["sdf"] > 0], 0)


def climb(q, u, v, reach, own):
    """The highest ground within reach of a place: where a city's name and its owners belong."""
    d = np.hypot(q["U"] - u, q["V"] - v)
    k = np.unravel_index(np.argmax(np.where((d < reach) & own, q["t"] - 2.2 * d / reach, -1)), d.shape)
    return float(q["U"][k]), float(q["V"][k])


def street(q, u, v, reach, own):
    """A gentle slope beside a city's summit where about one in eleven owns more: where a visitor lands among its people."""
    d = np.hypot(q["U"] - u, q["V"] - v)
    gy, gx = np.gradient(q["t"], q["cell"])
    near = (d < reach) & own & (q["sdf"] > .5 * q["cell"])
    k = np.unravel_index(np.argmin(np.where(near, 1.6 * np.abs(q["t"] - 1.05) + .9 * d / reach + .018 * q["wide"] * np.hypot(gx, gy), 1e9)), d.shape)
    return float(q["U"][k]), float(q["V"][k])


def curve(knots, adults, richest):
    """What the person owns of whom one in 10^t adults owns more, t = 0 .. 9: WID's curve to one in 100,000, then straight to the richest."""
    t = np.arange(0, 5.01, .1)
    end = math.log10(adults)
    xs, ys = list(t), [float(v) for v in knots]
    lg = lambda v: math.log10(max(v, 1))
    out = []
    last = min(4.6, end - .4)             # the last bins of a modelled tail are the least sure: leave the curve a little earlier
    for i in range(int(T_MAX / T_STEP) + 1):
        x = i * T_STEP
        if x <= last:
            v = float(np.interp(x, xs, ys))
        else:
            a, b = lg(np.interp(last, xs, ys)), lg(richest)
            v = 10 ** (a + (b - a) * min(1, (x - last) / (end - last)))
        out.append(sig(v))
    return out


def temper(judged, key):
    """How far an actor looks ahead, how much it stakes, how much it guards, 0 to 1 (judge_tempers.py)."""
    j = judged[key]
    return [round(j[k], 2) for k in ("ahead", "bold", "guard")]


def ages(groups):
    v = [g["value"] for g in groups]
    return [round(x / sum(v), 4) for x in v]


def main():
    people, summit, states, wealth = (load("research/" + n) for n in ("people.json", "summit.json", "states.json", "wealth.json"))
    curves = load("wealth-curves.json")
    tempers = load("tempers-judged.json")
    P = {z["id"]: z for z in people["zones"]}
    T = tiles()
    rich = {z: max([value(r["netWorth"]) for r in summit["zones"][z]["richest"]] or [0]) for z in IDS}
    zones = []
    for z in IDS:
        w = curves["zones"][z]["2025"]
        pop = {int(p["year"]): p["value"] for p in P[z]["population"]}
        line = {int(p["year"]): p["value"] for p in P[z]["gdpPerPerson"]["line2021"]}
        base = line[2025]
        income = {y: line.get(y) for y in YEARS}
        # past the IMF's last year (2031): growth eases by half every fifteen years toward 1% (assumed)
        g31 = (line[2031] / line[2025]) ** (1 / 6) - 1
        v = line[2031]
        for y in range(2032, 2051):
            v *= 1 + .01 + (g31 - .01) * .5 ** ((y - 2031) / 15)
            if y in YEARS:
                income[y] = v
        s = states["zones"][z]
        sv = lambda k: value(s.get(k))
        zones.append({
            "id": z, "name": NAMES[z], "adults": w["adults"], "population": [round(pop[y]) for y in YEARS], "income": [sig(income[y] / base) for y in YEARS], "gdpPerPerson": round(base),
            "ages": ages(P[z]["ages"]["2025"]), "ages2050": ages(P[z]["ages"]["2050"]),
            "curve": curve(w["w"], w["adults"], max(rich[z], .8) * 1e9), "mean": round(value(wealth["zones"][z]["wid2025"]["mean_wealth_usd"])), "median": round(value(wealth["zones"][z]["wid2025"]["median_wealth_usd"])),
            "top1": value(wealth["zones"][z]["wid2025"]["top1_share_pct"]), "billionaires": value(summit["zones"][z]["billionaires"]), "billionaireWealth": value(summit["zones"][z]["billionaireWealth"]), "richest": rich[z],
            "state": {"kind": sv("kindOfState"), "democracy": sv("electoralDemocracyIndex"), "spending": sv("governmentSpending"), "military": sv("militarySpending"), "warheads": sv("nuclearWarheads"), "owned": sv("stateOwnedShare"),
                      "blocs": [b["bloc"] for b in s.get("blocs", [])], "temper": temper(tempers, "state:" + z)}})
    byname = {}
    cities = []
    seats = [land.place(T, lon, lat, z)[1:] for z, _, lon, lat, _ in CITIES]
    for (z, name, _, _, w), (i, u, v) in zip(CITIES, seats):
        ranges = math.sqrt(T[i]["wide"])          # its ranges go half way with the land's size (land.form)
        mine = own(T[i], u, v, [(a, b) for j, a, b in seats if j == i and (a, b) != (u, v)])
        u, v = climb(T[i], u, v, min((.07 + .05 * w) * ranges, AWAY * T[i]["scale"]), mine)
        byname[name] = (i, u, v)
        u, v = street(T[i], u, v, min(.10 * ranges, .5 * AWAY * T[i]["scale"]), mine)
        cities.append({"name": name, "zone": z, "tile": i, "u": round(u, 4), "v": round(v, 4), "weight": w})
    # the richest stand over the seat of what made them rich, not where they live
    SEAT = {"Elon Musk": "Austin", "Larry Page": "San Francisco Bay", "Sergey Brin": "San Francisco Bay", "Jeff Bezos": "Seattle", "Mark Zuckerberg": "San Francisco Bay", "Larry Ellison": "Austin", "Bernard Arnault & family": "Paris",
            "Jensen Huang": "San Francisco Bay", "Warren Buffett": "Omaha", "Amancio Ortega": "Madrid", "Rob Walton & family": "Bentonville", "Jim Walton & family": "Bentonville", "Michael Dell": "Austin", "Alice Walton": "Bentonville",
            "Steve Ballmer": "Seattle", "Carlos Slim Helu & family": "Mexico City", "Changpeng Zhao": "Vancouver", "Michael Bloomberg": "New York", "Bill Gates": "Seattle", "Francoise Bettencourt Meyers & family": "Paris", "Mukesh Ambani": "Mumbai",
            "Giancarlo Devasini": "Milan", "Thomas Peterffy": "New York", "Julia Koch & family": "New York", "Charles Koch & family": "Omaha", "Zhang Yiming": "Beijing", "Zhong Shanshan": "Hangzhou", "Jeff Yass": "New York", "Dieter Schwarz": "Frankfurt",
            "Germán Larrea Mota Velasco & family": "Mexico City", "Gautam Adani": "Ahmedabad", "Tadashi Yanai & family": "Tokyo", "Ma Huateng": "Shenzhen", "Robin Zeng": "Shenzhen", "Iris Fontbona & family": "Santiago", "Masayoshi Son": "Tokyo",
            "Ken Griffin": "Miami", "Jacqueline Mars": "Washington", "John Mars": "Washington", "Lukas Walton": "Bentonville"}
    summit_, gone = [], {r["name"] for r in summit.get("since", []) if r.get("died")}
    for r in summit["items"]["top40"]:
        if r["name"] in gone:
            continue
        i, u, v = byname[SEAT[r["name"]]]
        summit_.append({"name": r["name"].replace(" & family", ""), "zone": r["zone"], "bn": value(r["netWorth"]), "from": r["sourceOfWealth"], "seat": SEAT[r["name"]], "tile": i, "u": round(u, 4), "v": round(v, 4)})
    trade = []
    for f in states["trade"]["flows"]:
        trade.append({"from": f["from"], "to": f["to"], "bn": f["value"]})
    blocs = [{"id": b["id"], "name": b["name"], "kind": b["kind"], "zones": {z: [len(m["members"]), m["of"]] for z, m in b["byZone"].items()}} for b in states["blocs"]]
    world = {"note": "The frontier's world. Sources: Tools/frontier/research/*.json (each value with its url). Wealth curves: WID.world, 2025; other years move with income per person (assumed); the last stretch runs straight to the land's richest person (Forbes, March 2026).",
             "asOf": "2026-12-21", "years": YEARS, "tStep": T_STEP, "zones": zones, "cities": cities, "summit": summit_, "trade": trade, "blocs": blocs,
             "dollar": {"reserves": value(states["dollar"]["reserves"]), "payments": value(states["dollar"]["payments"]), "fx": value(states["dollar"]["fxTrades"])}}
    json.dump(world, open(os.path.join(OUT, "world.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    for z in zones:
        c = z["curve"]
        print(f"{z['id']:5s} pop {z['population'][5] / 1000:7.1f}M median {c[3]:>9,.0f} top1% {c[20]:>11,.0f} 1:10k {c[40]:>13,.0f} richest {z['richest']:6.1f}bn billionaires {z['billionaires']} income {z['income'][0]:.2f}..{z['income'][-1]:.2f} {z['state']['kind']}")
    print(len(cities), "cities", len(summit_), "named", len(trade), "trade flows", len(blocs), "blocs", os.path.getsize(os.path.join(OUT, "world.json")) // 1024, "KB")


if __name__ == "__main__":
    main()
