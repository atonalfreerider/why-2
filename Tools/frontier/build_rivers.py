#!/usr/bin/env python3
"""The two rivers of every state (Data/frontier/rivers.json): what public money is spent on, by purpose, and which part of it runs
toward something wanted and which away from something feared.

- What is spent by purpose: research/state-spending.json (the UN's ten functions of government, the interest on the debt apart).
- Why: purposes-judged.json (judge_states.py). A purpose's money is divided by its judged share, here, and then added up.
- Where from: the capital of the land's most populous country (Brussels for the European Union), at its true place on the land.

    python3 Tools/frontier/build_rivers.py
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
import land  # noqa: E402

OUT = os.path.join(ROOT, "Assets/Resources/Data/frontier/rivers.json")
CAPITALS = {
    "CAN": ("Ottawa", -75.7, 45.3), "USA": ("Washington", -77.1, 38.9), "MEX": ("Mexico City", -99.1, 19.4), "LAC": ("Bogotá", -74.1, 4.7), "BRA": ("Brasília", -47.9, -15.8),
    "GBR": ("London", -.2, 51.5), "EU27": ("Brussels", 4.4, 50.8), "REU": ("Ankara", 32.8, 39.9), "AFR": ("Abuja", 7.4, 9.1), "MEA": ("Tehran", 51.4, 35.7), "SAU": ("Riyadh", 46.7, 24.7),
    "RUS": ("Moscow", 37.6, 55.7), "IND": ("Delhi", 77.2, 28.6), "SAS": ("Islamabad", 73.1, 33.6), "CHN": ("Beijing", 116.4, 39.9), "SEA": ("Jakarta", 106.8, -6.4), "TWN": ("Taipei", 121.4, 24.95),
    "KOR": ("Seoul", 127.0, 37.5), "JPN": ("Tokyo", 139.6, 35.8), "OCE": ("Canberra", 149.1, -35.3),
}
# a purpose's plain name in each river: what the money goes toward, what it holds off
WANTS = {"education": "schools", "economic_affairs": "roads and business", "housing_community": "homes and water", "environment": "clean land", "recreation_culture_religion": "culture and sport", "health": "better health",
         "social_protection": "help for families", "general_services": "good government", "order_safety": "justice", "defence": "standing", "debt_interest": "trust"}
FEARS = {"social_protection": "old age, no work", "health": "illness", "defence": "attack", "order_safety": "crime", "debt_interest": "debt", "general_services": "disorder", "education": "falling behind",
         "economic_affairs": "standstill", "housing_community": "no home", "environment": "dirt", "recreation_culture_religion": "forgetting"}
MOST = 5   # a river has at most so many arms; the smaller purposes go with the last of them


def arms(shares, part, names):
    """The largest parts of one river, as shares of all spending: [name, share]."""
    all_ = sorted(((part(k) * s, k) for k, s in shares.items()), reverse=True)
    out = [[names[k], v] for v, k in all_[:MOST]]
    rest = sum(v for v, _ in all_[MOST:])
    for a in out: a[1] += rest * a[1] / max(1e-9, sum(v for v, _ in all_[:MOST]))
    return [[n, round(v, 4)] for n, v in out]


def main():
    rows = json.load(open(os.path.join(HERE, "research/state-spending.json"), encoding="utf-8"))["zones"]
    judged = json.load(open(os.path.join(HERE, "purposes-judged.json"), encoding="utf-8"))
    tiles = land.cached(os.path.join(HERE, "land-cache.npz"))[0]
    states = json.load(open(os.path.join(HERE, "research/states.json"), encoding="utf-8"))["zones"]
    order = list(CAPITALS)
    out = []
    for r in sorted(rows, key=lambda r: order.index(r["id"])):
        total = sum(r["shares"].values())
        if abs(total - 100) > .8: sys.exit(f"{r['id']}: the shares add to {total}")
        shares = {k: v / total for k, v in r["shares"].items()}
        want = lambda k: judged[k]["desire"]
        fear = lambda k: 1 - judged[k]["desire"]
        desire = sum(want(k) * s for k, s in shares.items())
        name, lon, lat = CAPITALS[r["id"]]
        _, tile, u, v = land.place(tiles, lon, lat, r["id"])
        out.append({"id": r["id"], "capital": name, "tile": tile, "u": round(u, 4), "v": round(v, 4), "desire": round(desire, 3), "year": r["year"], "covers": r["covers"],
                    "rough": r["basis"] == "estimate", "wants": arms(shares, want, WANTS), "fears": arms(shares, fear, FEARS)})
        print(f"{r['id']:5}{name:12} tile {tile:2} {u:6.3f} {v:6.3f}  desire {desire:.2f}  defence {100 * shares['defence']:4.1f}%  {r['basis'][:28]:28}  " + ", ".join(f"{n} {100 * s:.0f}" for n, s in out[-1]["fears"][:3]) + " | " + ", ".join(f"{n} {100 * s:.0f}" for n, s in out[-1]["wants"][:3]))
    missing = [z for z in states if z not in {o["id"] for o in out}]
    if missing: sys.exit("no spending for " + ", ".join(missing))
    json.dump({"note": "What the states of each land spend, all levels of government together, divided into what runs toward something wanted and away from something feared. The amounts by purpose are published (or estimated where 'rough'); "
                       "the division was judged by AI (Jev), one purpose at a time.", "asOf": "2026-12-21", "zones": out}, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    print("rivers.json", os.path.getsize(OUT) // 1024, "KB")


if __name__ == "__main__":
    main()
