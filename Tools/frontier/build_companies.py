#!/usr/bin/env python3
"""The companies of the frontier: Assets/Resources/Data/frontier/companies.json, from research/companies.json (each value with its source) and what
Jev judged about why buyers pay (companies-judged.json). A company floats at the height of its value over its headquarters; bodies that would
overlap are pushed apart (bu, bv), and a thread leads down to the true seat (u, v). What a state owns, who can replace the chief and who sells to,
buys from and owns whom come from the same research, from economy/regimes.json (state holdings, from filings) and from economy/advantage.json (votes, stakes).

    python3 Tools/frontier/build_companies.py
"""
import json
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import build  # noqa: E402
import land  # noqa: E402

RADIUS = .0057                             # world units for a company of $1bn; the volume of a body is its value
# headquarters: longitude, latitude (geographic fact)
SEATS = {
    "Abu Dhabi": (54.4, 24.5), "Ahmedabad": (72.6, 23.0), "Amsterdam": (4.9, 52.4), "Ankara": (32.8, 39.9), "Arlington": (-77.1, 38.9), "Armonk": (-73.7, 41.1), "Arteixo": (-8.5, 43.3), "Astana": (71.4, 51.2), "Atlanta": (-84.4, 33.8),
    "Auckland": (174.8, -36.9), "Austin": (-97.7, 30.3), "Aventura": (-80.1, 26.0), "Bagsværd": (12.5, 55.8), "Basel": (7.6, 47.6), "Beijing": (116.4, 39.9), "Bentonville": (-94.2, 36.4), "Blagnac": (1.4, 43.6), "Bogotá": (-74.1, 4.7),
    "Boise": (-116.2, 43.6), "Calgary": (-114.1, 51.1), "Cambridge": (.1, 52.2), "Cape Town": (18.4, -33.9), "Casablanca": (-7.6, 33.6), "Charlotte": (-80.8, 35.2), "Cincinnati": (-84.5, 39.1), "Clichy": (2.3, 48.9), "Cupertino": (-122.0, 37.3),
    "Dallas": (-96.8, 32.8), "Dhahran": (50.1, 26.3), "Dhaka": (90.4, 23.8), "Doha": (51.5, 25.3), "Eden Prairie": (-93.5, 44.9), "Evendale": (-84.4, 39.3), "Hangzhou": (120.2, 30.3), "Hanoi": (105.8, 21.0), "Hefei": (117.3, 31.9),
    "Hong Kong": (114.2, 22.3), "Houston": (-95.4, 29.8), "Hsinchu": (121.0, 24.8), "Icheon": (127.4, 37.3), "Indianapolis": (-86.2, 39.8), "Irving": (-97.0, 32.8), "Islamabad": (73.0, 33.7), "Issaquah": (-122.0, 47.5), "Jakarta": (106.8, -6.2),
    "Johannesburg": (28.0, -26.2), "Kyiv": (30.5, 50.5), "Lagos": (3.4, 6.5), "London": (-.1, 51.5), "Los Gatos": (-122.0, 37.2), "Melbourne": (145.0, -37.8), "Menlo Park": (-122.2, 37.5), "Mexico City": (-99.1, 19.4), "Montevideo": (-56.2, -34.9),
    "Moscow": (37.6, 55.8), "Mountain View": (-122.1, 37.4), "Mumbai": (72.9, 19.1), "Munich": (11.6, 48.1), "Nairobi": (36.8, -1.3), "New Brunswick": (-74.4, 40.5), "New Delhi": (77.2, 28.6), "New Taipei City": (121.5, 25.0), "New York City": (-74.0, 40.7),
    "Ningde": (119.5, 26.7), "North Chicago": (-87.8, 42.3), "Omaha": (-96.0, 41.3), "Ottawa": (-75.7, 45.4), "Palo Alto": (-122.1, 37.4), "Paris": (2.4, 48.9), "Purchase": (-73.7, 41.0), "Rahway": (-74.3, 40.6), "Redmond": (-122.1, 47.7),
    "Renhuai": (106.4, 27.8), "Rio de Janeiro": (-43.2, -22.9), "Riyadh": (46.7, 24.7), "Saint Petersburg": (30.3, 59.9), "San Francisco": (-122.4, 37.8), "San Jose": (-121.9, 37.3), "Santa Clara": (-122.0, 37.4), "Santiago": (-70.7, -33.4),
    "Seattle": (-122.3, 47.6), "Seoul": (127.0, 37.6), "Shanghai": (121.5, 31.2), "Shenzhen": (114.1, 22.5), "Singapore": (103.8, 1.3), "Spring": (-95.4, 30.1), "Stamford": (-73.5, 41.1), "Starbase": (-97.2, 26.0), "Stavanger": (5.7, 59.0),
    "Suwon": (127.0, 37.3), "Sydney": (151.2, -33.9), "São Paulo": (-46.6, -23.6), "Tel Aviv": (34.8, 32.1), "Tokyo": (139.7, 35.7), "Toronto": (-79.4, 43.7), "Toyota City": (137.2, 35.1), "Veldhoven": (5.4, 51.4), "Vevey": (6.8, 46.5),
    "Walldorf": (8.6, 49.3), "Waltham": (-71.2, 42.4), "Wolfsburg": (10.8, 52.4)}
SHORT = {"Taiwan Semiconductor Manufacturing Company": "TSMC", "Meta Platforms": "Meta", "Samsung Electronics": "Samsung", "Micron Technology": "Micron"}

# The part of a company a state owns: share, whose, where the repo says so. A share of None: the state holds the majority or the control, which is common
# knowledge, but no file of the repo has the figure; it is drawn as half and marked assumed. A fourth entry is said after the figure: what it is a part of, if not of the shares.
STATE = {
    "saudi-aramco": (.9748, "the Saudi state", "regimes.json: 81.48% directly, 16% through its fund"),
    "petrochina": (.825, "the Chinese state", "regimes.json: 82.5% through CNPC"),
    "icbc": (.5, "the Chinese state", "regimes.json: government owned 50% or more (Fortune)", " or more"),
    "ecopetrol": (.8849, "the Colombian state", "research/companies.json: 88.49% of the voting shares", " of the votes"),
    "equinor": (.67, "the Norwegian state", "research/companies.json: 67% of the shares"),
    "petrobras": (.5026, "the Brazilian state", "research/companies.json: 50.26% of the common shares", " of the votes"),
    "safaricom": (.2, "the Kenyan state", "research/companies.json: 20% of the shares"),
    "intel": (.084, "the US government", "regimes.json: 8.4% (2026 proxy)"),
    "ccb": (None, "the Chinese state", ""), "moutai": (None, "the Chinese state", ""), "gazprom": (None, "the Russian state", ""), "rosneft": (None, "the Russian state", ""),
    "sberbank": (None, "the Russian state", ""), "kazatomprom": (None, "the Kazakh state", ""), "qnb": (None, "the Qatari state", ""), "ogdc": (None, "the Pakistani state", ""),
}
# Who can replace the chief, where the repo knows more than "the board": votes and stakes from advantage.json (owners-*), regimes.json and research/companies.json.
CHIEF = {
    "meta": "He owns about 13% of the shares but has 61% of the votes. Nobody can vote him out.",
    "spacex": "He holds more than 82% of the votes. Nobody can vote him out.",
    "alphabet": "The founders, Larry Page and Sergey Brin, hold 52.7% of the votes and can replace him.",
    "tesla": "He owns about 20% of the shares, the largest part.",
    "oracle": "Its founder, Larry Ellison, owns about 40%.",
    "openai": "Microsoft owns about 27%, the OpenAI foundation 26%, SoftBank 13%.",
    "arm": "SoftBank owns about 86% and can replace him.",
    "saudi-aramco": "The Saudi state owns 97% and can replace him.",
    "petrochina": "The Chinese state owns 82% and can replace him.",
    "icbc": "The Chinese state owns more than half and can replace him.",
    "ecopetrol": "The Colombian state has 88% of the votes and can replace him.",
    "equinor": "The Norwegian state owns 67% and can replace him.",
    "petrobras": "The Brazilian state has 50.3% of the votes and can replace her.",
    "kyivstar": "VEON owns about 84% and can replace him.",
    "safaricom": "Vodacom owns 55% and can replace him; the Kenyan state owns 20%.",
    "itau": "Two families hold 51.7% of the votes and can replace him.",
    "loreal": "The Bettencourt Meyers family owns 34.8%, Nestlé 20.2%.",
    "amazon": "Jeff Bezos, its founder, still owns about 9%.",
    "nvidia": "He owns about 3.5%; the largest owners are funds, BlackRock with 8.1%.",
    "apple": "Nobody owns much: the largest owners are funds, BlackRock with 8.0%.",
    "microsoft": "Nobody owns much: the largest owners are funds, BlackRock with 8.2%.",
    "broadcom": "Nobody owns much: the largest owners are funds, BlackRock with 8.3%.",
    "berkshire": "Its largest listed owner is a fund, Vanguard with 8.4%.",
    "palantir": "The largest listed owner is a fund, BlackRock with 8.7%.",
    "intel": "The US government owns 8.4%, NVIDIA 4%.",
}
# The ring at the crown: the largest single holder of votes (or of shares, where the words say "owns"), who that is to the company (its chief, a state, another
# owner), and the words beside it. From the same files as CHIEF; a state's part is taken from STATE.
RING = {
    "meta": (.61, "chief", "holds 61% of the votes"), "spacex": (.82, "chief", "holds over 82% of the votes"), "tesla": (.20, "chief", "owns about 20% of it"),
    "nvidia": (.035, "chief", "owns about 3.5% of it"), "alphabet": (.527, "owner", "its two founders hold 53% of the votes"), "oracle": (.40, "owner", "its founder owns about 40%"),
    "amazon": (.09, "owner", "its founder owns about 9%"), "openai": (.27, "owner", "Microsoft owns about 27%"), "arm": (.86, "owner", "SoftBank owns about 86%"),
    "kyivstar": (.84, "owner", "VEON owns about 84%"), "safaricom": (.55, "owner", "Vodacom owns 55%"), "itau": (.517, "owner", "two families hold 52% of the votes"),
    "loreal": (.348, "owner", "one family owns 35%"),
}
# Stakes one company holds in another, in percent (0: a stake of unknown size). The research files them under "owner" on one side and "partner" on the other.
STAKES = {("microsoft", "openai"): 27, ("softbank", "openai"): 13, ("softbank", "arm"): 86, ("prosus", "tencent"): 22, ("nestle", "loreal"): 20, ("mufg", "morgan_stanley"): 24,
          ("naspers", "prosus"): 0, ("tencent", "sea"): 17, ("asml", "mistral"): 0, ("tencent", "deepseek"): 0, ("catl", "deepseek"): 0, ("nvidia", "intel"): 4,
          # advantage.json, owners-*: what the great technology companies hold of each other
          ("alphabet", "spacex"): 7, ("alphabet", "anthropic"): 0, ("amazon", "anthropic"): 0, ("nvidia", "openai"): 0, ("amazon", "openai"): 0}
# What part of a seller's income one buyer brings, in percent, where the research says it ("what" of the dependency).
PART = {("nvidia", "tsmc"): 22, ("apple", "tsmc"): 18, ("nvidia", "sk-hynix"): 13, ("walmart", "pg"): 16, ("airbus", "rtx"): 14, ("apple", "foxconn"): 29,
        ("microsoft", "nvidia"): 15, ("meta", "nvidia"): 14, ("alphabet", "nvidia"): 12, ("amazon", "nvidia"): 11}


# the view the bodies are laid out for: north up, looking down at 33 degrees from the distance at which a land fills the screen
DOWN, UP = math.sin(math.radians(33)), math.cos(math.radians(33)) * .16 * .60


NAME = .04                                                          # room for a line of text over or under one that carries its name over a land


def inland(at, seat, r):
    """
    Where a body would like to float: over its seat; where many crowd on one coast, as far inland as the room they need together, so that the
    crowd hangs over its land and not over the sea.
    """
    near = np.hypot(*(at[:, None] - at[None]).transpose(2, 0, 1)) < .30
    crowd = np.sqrt((near * r[None] ** 2).sum(1) - r ** 2)
    way = np.hypot(*seat.T)
    return at - seat / np.maximum(way, 1e-6)[:, None] * np.minimum(1.15 * crowd, .8 * way)[:, None]


def relax(P, home, r, high, steps=1500):
    """
    Bodies push each other apart until none covers another, seen from above and seen as the camera looks at a land (a body farther north
    or higher up stands higher on the screen), and drift back toward their seats. Small ones may stand partly behind large ones.
    """
    P = P.copy()
    both = r[:, None] + r[None]
    share = (r[None] / both)[..., None]                               # the smaller one gives way
    large = (r > 6.77 * RADIUS) & (r[:, None] > 6.77 * RADIUS)                          # about $310 billion: those that carry a name from afar
    named = large & ((r > 9 * RADIUS) | (r[:, None] > 9 * RADIUS))    # about $730 billion
    room = np.where(large, 1.12 * both + .02, np.where(np.minimum(r, r[:, None]) > 4.6 * RADIUS, .95, .7) * both)
    for s in range(steps):
        d = P[:, None] - P[None]
        far = np.eye(len(P)) * 9
        l = np.hypot(d[..., 0], d[..., 1]) + far
        push = np.where(l < 1.1 * both, 1.1 * both - l, 0)[..., None] * d / np.maximum(l, 1e-5)[..., None]
        seen = np.stack([d[..., 0], (d[..., 1] * DOWN + (high[:, None] - high[None]) * UP) * np.where(named, both / (both + NAME), 1)], -1)
        l = np.hypot(seen[..., 0], seen[..., 1]) + far
        part = np.where(l < room, room - l, 0)[..., None] * seen / np.maximum(l, 1e-5)[..., None]
        push += part * (.8, .8 / DOWN * .6)
        P += .35 * (push * share).sum(1) + .012 * (1 - s / steps) * (home - P)
    return P


def links(items):
    """Who sells to whom and who owns whom, each pair once: from the one who pays (or owns) to the one who gets it (or is owned)."""
    trade = {}
    for c in items:
        for d in c.get("dependencies") or []:
            for k in d.get("ids") or []:
                pair = (c["id"], k) if d["role"] == "supplier" else (k, c["id"]) if d["role"] == "customer" else None
                if pair and pair not in trade: trade[pair] = PART.get(pair, 0)
    return [{"from": a, "to": b, "owns": False, "part": n} for (a, b), n in trade.items()] + [{"from": a, "to": b, "owns": True, "part": n} for (a, b), n in STAKES.items()]


def main():
    T = build.tiles()
    items = build.load("research/companies.json")["items"]
    judged = build.load("companies-judged.json")
    tempers = build.load("tempers-judged.json")
    for c in items: c["short"] = SHORT.get(c["name"], c["name"])
    out, home, r = [], [], []
    for c in items:
        lon, lat = SEATS[c["hq"]["city"]]
        _, i, u, v = land.place(T, lon, lat, c["zone"])
        w = c["marketValue"]["value"]
        x, z = T[i]["at"][build.YEARS.index(2025)]
        home.append((x + u, z + v)); r.append(RADIUS * w ** (1 / 3))
        get = lambda k: (c.get(k) or {}).get("value")
        j = judged[c["id"]]
        ties = [{"to": k, "role": d["role"], "what": d["what"], "share": d.get("share") or ""} for d in c.get("dependencies") or [] for k in d.get("ids") or []]
        state = STATE.get(c["id"], (0, "", ""))
        of = state[3] if len(state) > 3 else ""
        ring = RING.get(c["id"], (0, "", ""))
        if state[1] and (state[0] is None or state[0] >= .5): ring = (.5 if state[0] is None else state[0], "state", state[1] + " can replace the chief")
        out.append({"id": c["id"], "name": c["short"], "zone": c["zone"], "tile": i, "u": round(u, 4), "v": round(v, 4), "bu": 0, "bv": 0, "r": round(r[-1], 4),
                    "value": w, "valueKind": c["marketValue"].get("kind") or "", "value2025": get("marketValueEnd2025") or 0, "revenue": get("revenue") or 0, "income": get("netIncome") if get("netIncome") is not None else "null",
                    "employees": get("employees") or 0, "ceo": get("ceo") or "", "ceoRole": (c.get("ceo") or {}).get("role") or "", "founded": get("founded") or 0, "city": c["hq"]["city"], "industry": c["industry"]["value"], "group": c["industry"]["group"],
                    "sells": c["sells"]["value"] if isinstance(c.get("sells"), dict) else "", "listed": bool(c["listed"]),
                    "desire": j["desire"], "want": j["want"], "fear": j["fear"], "pays": j["pays"], "temper": build.temper(tempers, "company:" + c["id"]),
                    "state": .5 if state[0] is None else state[0], "stateBy": state[1], "stateOf": of, "stateAssumed": state[0] is None, "chief": CHIEF.get(c["id"], ""), "held": ring[0], "holder": ring[1], "ring": ring[2], "ties": ties})
        if out[-1]["income"] == "null": del out[-1]["income"]
    home, r = np.array(home), np.array(r)
    high = np.log10(1 + np.array([c["value"] for c in out]) * 1e6)
    wish = inland(home, np.array([(c["u"], c["v"]) for c in out]), r)
    P = relax(wish + np.random.default_rng(3).normal(0, 1e-3, home.shape), wish, r, high)
    for o, p in zip(out, P):
        x, z = T[o["tile"]]["at"][build.YEARS.index(2025)]
        o["bu"], o["bv"] = round(float(p[0] - x), 4), round(float(p[1] - z), 4)
    d = np.hypot(*(P[:, None] - P[None]).transpose(2, 0, 1)) + np.eye(len(P)) * 9
    json.dump({"note": "Companies of the frontier. Sources: Tools/frontier/research/companies.json. Money in billions of US dollars, values of 21 December 2026 (private companies: last price paid). desire, want, fear, pays, temper (looks ahead, stakes, guards): judged by Jev. bu, bv: where the body floats, pushed off its neighbours. state: the part a state owns (stateAssumed: it controls the company, its share is not in the research and drawn as half). links: from who pays to who sells, or from who owns to who is owned; part in percent of the seller's income or of the shares, 0 where unknown.",
               "asOf": "2026-12-21", "companies": out, "links": links(items)}, open(os.path.join(build.OUT, "companies.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    print(len(out), "companies,", sum(len(o["ties"]) for o in out), "ties; tightest gap", round(float((d - r[:, None] - r[None]).min()), 4), "; farthest from its seat", round(float(np.hypot(*(P - home).T).max()), 3))


if __name__ == "__main__":
    main()
