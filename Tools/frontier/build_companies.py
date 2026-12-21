#!/usr/bin/env python3
"""The companies of the frontier: Assets/Resources/Data/frontier/companies.json, from research/companies.json (each value with its source) and what
Jev judged about why buyers pay (companies-judged.json). A company floats at the height of its value over its headquarters; bodies that would
overlap are pushed apart (bu, bv), and a thread leads down to the true seat (u, v).

    python3 Tools/frontier/build_companies.py
"""
import json
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import build  # noqa: E402
import land  # noqa: E402

RADIUS = .0065                             # world units for a company of $1bn; the volume of a body is its value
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
SHORT = {"Taiwan Semiconductor Manufacturing Company": "TSMC"}


def relax(P, home, r, steps=900):
    """Bodies push each other apart until none overlap, and drift back toward their seats."""
    P = P.copy()
    for s in range(steps):
        d = P[:, None] - P[None]
        l = np.hypot(d[..., 0], d[..., 1]) + np.eye(len(P)) * 9
        gap = 1.22 * (r[:, None] + r[None]) - l
        push = np.where(gap > 0, gap, 0)[..., None] * d / np.maximum(l, 1e-5)[..., None]
        share = (r[None] / (r[:, None] + r[None]))[..., None]     # the smaller one gives way
        P += .5 * (push * share).sum(1) + .02 * (1 - s / steps) * (home - P)
    return P


def main():
    T = build.tiles()
    items = build.load("research/companies.json")["items"]
    judged = build.load("companies-judged.json")
    tempers = build.load("tempers-judged.json")
    names = {}
    for c in items:
        c["short"] = SHORT.get(c["name"], c["name"])
        for n in {c["short"], c["name"], c["name"].split(" (")[0]}:
            if len(n) > 2: names[n.lower()] = c["id"]
    names.update({"sk hynix": "sk-hynix", "samsung": "samsung", "micron": "micron", "google": "alphabet", "amazon": "amazon", "meta": "meta", "apple": "apple", "tsmc": "tsmc", "asml": "asml", "nvidia": "nvidia", "openai": "openai", "microsoft": "microsoft",
                  "broadcom": "broadcom", "foxconn": "foxconn", "arm": "arm", "tencent": "tencent"})
    out, home, r = [], [], []
    for c in items:
        lon, lat = SEATS[c["hq"]["city"]]
        _, i, u, v = land.place(T, lon, lat, c["zone"])
        w = c["marketValue"]["value"]
        x, z = T[i]["at"][build.YEARS.index(2025)]
        home.append((x + u, z + v)); r.append(RADIUS * w ** (1 / 3))
        get = lambda k: (c.get(k) or {}).get("value")
        j = judged[c["id"]]
        ties = []
        for d in c.get("dependencies") or []:
            who = d["who"].lower()
            hits = [k for n, k in names.items() if k != c["id"] and (n == who or f"{n}," in who or f" {n}" in f" {who}" and (who.endswith(n) or f"{n} and" in who or f"{n}'" in who))]
            for k in dict.fromkeys(hits):
                ties.append({"to": k, "role": d["role"], "what": d["what"], "share": d.get("share") or ""})
        out.append({"id": c["id"], "name": c["short"], "zone": c["zone"], "tile": i, "u": round(u, 4), "v": round(v, 4), "bu": 0, "bv": 0, "r": round(r[-1], 4),
                    "value": w, "valueKind": c["marketValue"].get("kind") or "", "value2025": get("marketValueEnd2025") or 0, "revenue": get("revenue") or 0, "income": get("netIncome") if get("netIncome") is not None else "null",
                    "employees": get("employees") or 0, "ceo": get("ceo") or "", "ceoRole": (c.get("ceo") or {}).get("role") or "", "founded": get("founded") or 0, "city": c["hq"]["city"], "industry": c["industry"]["value"], "group": c["industry"]["group"],
                    "sells": c["sells"]["value"] if isinstance(c.get("sells"), dict) else "", "listed": bool(c["listed"]),
                    "desire": j["desire"], "want": j["want"], "fear": j["fear"], "pays": j["pays"], "temper": build.temper(tempers, "company:" + c["id"]), "ties": ties})
        if out[-1]["income"] == "null": del out[-1]["income"]
    home, r = np.array(home), np.array(r)
    P = relax(home + np.random.default_rng(3).normal(0, 1e-3, home.shape), home, r)
    for o, p in zip(out, P):
        x, z = T[o["tile"]]["at"][build.YEARS.index(2025)]
        o["bu"], o["bv"] = round(float(p[0] - x), 4), round(float(p[1] - z), 4)
    d = np.hypot(*(P[:, None] - P[None]).transpose(2, 0, 1)) + np.eye(len(P)) * 9
    json.dump({"note": "Companies of the frontier. Sources: Tools/frontier/research/companies.json. Money in billions of US dollars, values of 21 December 2026 (private companies: last price paid). desire, want, fear, pays, temper (looks ahead, stakes, guards): judged by Jev. bu, bv: where the body floats, pushed off its neighbours.",
               "asOf": "2026-12-21", "companies": out}, open(os.path.join(build.OUT, "companies.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    print(len(out), "companies,", sum(len(o["ties"]) for o in out), "ties; tightest gap", round(float((d - r[:, None] - r[None]).min()), 4), "; farthest from its seat", round(float(np.hypot(*(P - home).T).max()), 3))


if __name__ == "__main__":
    main()
