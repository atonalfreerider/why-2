#!/usr/bin/env python3
"""What the frontier's futures are made of: Assets/Resources/Data/frontier/future.json. FrontierFutures.cs runs 200 worlds with it.

Offline, deterministic. Measured (from research/*.json and economy/*.json): how far a growth forecast has missed since 1950, how often shares crashed and what a
crash did to families, what 2020 cost each land, who trades with whom, who imports fuel, what states borrow, ages now and in 2050, what companies were worth ten
years later. Assumed, and marked so ("guess"): the odds of a war, of a pandemic, of machines doing office work; how much a stopped trade costs; how long lands take
to recover.

    python3 Tools/frontier/build_future.py
"""
import json
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import land  # noqa: E402

DATA = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data")
FROM, TO, WORLDS = 2026, 2050, 200
# names short enough for a sentence about one world
SHORT = {"USA": "America", "EU27": "Europe", "REU": "Turkey and Central Asia", "MEA": "the Middle East", "OCE": "Australia", "GBR": "Britain"}


def load(*path):
    with open(os.path.join(*path)) as f:
        return json.load(f)


def val(o):
    return o.get("value") if isinstance(o, dict) else o


def misses(people):
    """How far growth missed a forecast made from the ten years before, in ln income: pooled over all lands and for each land alone."""
    series = {}
    for z in people["zones"]:
        line = {int(p["year"]): p["value"] for p in z["gdpPerPerson"]["line2021"]}
        series[z["id"]] = [math.log(line[y]) for y in range(1950, 2021, 10)]
    before, after = [], {1: [], 2: [], 3: []}
    for s in series.values():
        for i in range(1, len(s) - 1):
            before.append((s[i] - s[i - 1], s[i + 1] - s[i]))
    slope, base = np.polyfit([b for b, _ in before], [a for _, a in before], 1)
    own = {k: [] for k in series}
    for k, s in series.items():
        for i in range(1, len(s) - 1):
            g = s[i] - s[i - 1]
            total = 0
            for n in (1, 2, 3):
                g = base + slope * g                      # the forecast for the next decade, and from it the one after
                total += g
                if i + n >= len(s): break
                miss = s[i + n] - s[i] - total
                after[n].append(miss)
                if n == 1: own[k].append(miss)
    poorer = sum(1 for s in series.values() for i in range(1, len(s)) if s[i] < s[i - 1])
    sd = {n: float(np.std(v)) for n, v in after.items()}
    return sd, {k: float(np.std(v)) for k, v in own.items()}, poorer, sum(len(s) - 1 for s in series.values())


def shape(e, tau):
    """Share of an event's full effect tau years after it began (0: the first year). Mirrors FrontierFutures.Shape."""
    full = min(1, (tau + 1) / e["rise"])
    late = max(0, tau + 1 - e["rise"])
    return full * (e["stay"] + (1 - e["stay"]) * 2 ** (-late / e["half"]))


def main():
    people, mobility, states = (load(HERE, "research", f) for f in ("people.json", "mobility.json", "states.json"))
    econ, history, firms = (load(DATA, "economy", f) for f in ("global.json", "history.json", "companies.json"))
    world, bodies = load(DATA, "frontier", "world.json"), load(DATA, "frontier", "companies.json")
    zones = world["zones"]
    ids = [z["id"] for z in zones]
    n = len(ids)
    at = {k: i for i, k in enumerate(ids)}
    E = econ["economies"]

    # ---------------------------------------------------------------- what the lands are exposed to
    # nominal GDP: measured for 13 economies; for the rest from income per person at the price level such incomes have, set to the world's remainder
    line = {z["id"]: {int(p["year"]): p["value"] for p in z["gdpPerPerson"]["line2021"]} for z in people["zones"]}
    pc = np.array([line[k][2025] for k in ids], float)
    pop = np.array([z["population"][world["years"].index(2025)] for z in zones], float)
    known = [k for k in ids if k in E]
    b, a = np.polyfit([math.log(line[k][2025]) for k in known], [math.log(val(E[k]["gdp"]) / val(E[k]["gdpPpp"])) for k in known], 1)
    gdp = np.array([val(E[k]["gdp"]) if k in E else 0 for k in ids], float)
    guess = np.array([0 if k in E else pc[i] * pop[i] * 1e-6 * math.exp(a + b * math.log(pc[i])) for i, k in enumerate(ids)])
    gdp += guess * val(E["ROW"]["gdp"]) / guess.sum()

    trade = np.zeros((n, n))
    order, matrix = econ["trade"]["order"], econ["trade"]["matrix"]
    for i, f in enumerate(order):
        for j, t in enumerate(order):
            if matrix[i][j] is not None and i != j: trade[at[f], at[t]] = matrix[i][j]
    for f in world["trade"]:
        trade[at[f["from"]], at[f["to"]]] = f["bn"]
    links = trade / gdp[:, None]                          # share of a land's income that it earns by selling to each other land

    worth = np.zeros(n)
    for c in bodies["companies"]: worth[at[c["zone"]]] += c["value"]
    depth = np.minimum(1, worth / gdp)                    # how much of a land's wealth hangs on the companies seated there
    fuel = np.array([val(E[k].get("energyNetImports", 0)) / 100 if k in E else {"SAS": .5, "SEA": .1, "REU": .2, "AFR": .1}.get(k, 0) for k in ids])
    gap = np.array([(val(E[k]["govSpending"]) - val(E[k]["govRevenue"])) / 100 if k in E else np.nan for k in ids])
    gap = np.where(np.isnan(gap), np.nanmean(gap), np.maximum(gap, 0))
    office = np.array([val(E[k]["valueAdded"]["services"]) / 100 if k in E else np.nan for k in ids])
    office = np.where(np.isnan(office), np.nanmean(office) * np.minimum(1, pc / 30000), office)
    rich = np.minimum(1, pc / 60000)

    # ---------------------------------------------------------------- what is measured about the shocks
    series = history["series"]
    cpi = {int(y): v for y, v in series["cpi"]["points"]}
    shares = {int(y): (1 + v / 100) / (cpi[y] / cpi[y - 1]) - 1 for y, v in ((int(p[0]), p[1]) for p in series["equityTotalReturn"]["points"]) if y - 1 in cpi}
    crashes = [y for y, r in shares.items() if r < -.2]
    fall = float(np.mean([shares[y] for y in crashes]))
    middle = {int(p[0]): p[1] / cpi[int(p[0])] for p in series["medianFamilyIncome"]["points"] if int(p[0]) in cpi}
    after = float(np.mean([min(middle[y + k] for k in (0, 1, 2) if y + k in middle) / middle[y - 1] - 1 for y in crashes]))
    crash = next(f for f in mobility["items"]["falls"] if f["id"] == "crash")
    life = {int(p[0]): p[1] for p in series["lifeExpectancy"]["points"]}
    plagues = [y for y in life if y - 1 in life and life[y] - life[y - 1] < -1]
    y0, y1, y2 = (world["years"].index(y) for y in (2010, 2020, 2025))
    dip = np.array([z["income"][y1] / (z["income"][y0] ** (1 / 3) * z["income"][y2] ** (2 / 3)) - 1 for z in zones])
    chips = next(c for c in states["chokepoints"] if c["id"] == "advancedChips")
    strait = next(c for c in states["chokepoints"] if c["id"] == "hormuz")
    tariffs = states["truce"]["averageTariffs"]
    young = np.array([sum(z["ages"][1:4]) for z in zones])
    then = np.array([sum(z["ages2050"][1:4]) for z in zones])
    sixties = next(z for z in zones if z["id"] == "LAC")
    lost = sixties["income"][world["years"].index(1990)] / sixties["income"][world["years"].index(1980)] - 1

    def stopped(pairs):
        """Income lost when parts of a trade stop: what was sold, half of what was bought, half as much again because work hangs on work (assumed)."""
        out = np.zeros(n)
        for f, t, part in pairs:
            i, j = at[f], at[t]
            out[i] -= 1.5 * part * (trade[i, j] + .5 * trade[j, i]) / gdp[i]
            out[j] -= 1.5 * part * (trade[j, i] + .5 * trade[i, j]) / gdp[j]
        return out

    taiwan = stopped([("TWN", k, .5) for k in ids if k != "TWN"] + [("CHN", k, .5) for k in ("USA", "JPN", "KOR", "CAN", "OCE")] + [("CHN", k, .3) for k in ("EU27", "GBR", "SEA")])
    taiwan -= .06 * rich * (np.arange(n) != at["TWN"])
    gulf = np.zeros(n)
    gulf[at["SAU"]], gulf[at["MEA"]] = -.10, -.08

    events = [
        dict(id="crash", name="Market crash", role="capital", **over("USA", -69.5, 40.9), up=4.6, odds=crash["odds"]["value"] / 100, measured=True, chance="10% of years",
             line="Shares are bought with hope and debt. When hope turns, owners lose first and jobs follow.",
             low=after * (.35 + .65 * depth), own=fall * (.45 + .55 * depth), rise=1, half=2, stay=.1,
             source=f"10 of 98 years (Damodaran). Losses: {len(crashes)} such years since 1950 (US Census).",
             fact=("Shares, in such a year", f"{-fall:.0%} lower")),
        dict(id="taiwan", name="War over Taiwan", role="state", **over("TWN", 120.0, 22.6), up=4.2, odds=.02, chance="≈2% of years",
             line="One island makes most of the finest chips. War stops them, and all that is built with them.",
             low=taiwan, own=taiwan * 1.5, rise=1, half=4, stay=.3,
             source="Chips: SIA and BCG. Losses follow today's trade. Odds: a guess.",
             fact=("Finest chips made there", f"{chips['share']['value']}%")),
        dict(id="hormuz", name="Hormuz stays shut", role="state", **over("MEA", 56.4, 26.4), up=3.6, odds=.03, first=.35, until=2033, chance="≈35% in 2027",
             line="A fifth of the world's oil passed here. While ships stay away, fuel and work cost more.",
             low=np.where(fuel > 0, -.05 * fuel, -.018 * fuel) + gulf, own=np.where(fuel > 0, -.05 * fuel, -.03 * fuel) + gulf, rise=1, half=2, stay=.1,
             source="Oil: US EIA. Losses follow fuel imports. Odds: a guess.",
             fact=("Oil that still passes", f"{strait['now']['value'] / strait['now']['beforeWar']['value']:.0%}")),
        dict(id="pandemic", name="Pandemic", role="people", **over("IND", 72.1, 11.6), up=4.0, odds=.02, chance="≈2% of years",
             line="A new germ travels as fast as people fly. It can begin anywhere, and work stops everywhere.",
             low=np.clip(dip * 1.25, -.14, -.02), own=np.full(n, -.06), rise=1, half=1.5, stay=.15,
             source=f"Losses follow 2020, {'the one such year' if len(plagues) == 1 else f'one of {len(plagues)} such years'} since 1946. Odds: a guess.",
             fact=("Life lost in the US in 2020", f"{life[2019] - life[2020]:.1f} years")),
        dict(id="machines", name="Machines do office work", role="capital", **over("USA", -112.3, 39.8), up=5.0, above=True, odds=.05, once=True, chance="≈5% a year",
             line="Machines write, plan and code. Owners gain first; pay falls, then cheaper work lifts most people.",
             low=-.09 * office, later=.22 * office * (.5 + .5 * rich), own=.55 * (.35 + .65 * depth), rise=3, half=3, stay=0, keep=1, lag=6,
             source="Services: World Bank. How much and when: a guess.",
             fact=("US economy that is services", f"{val(E['USA']['valueAdded']['services']):.0f}%")),
        dict(id="debt", name="Debt crisis", role="state", **over("BRA", -50.7, -17.9), up=4.2, odds=.03, chance="≈3% of years",
             line="States spend more than they tax. When lenders stop, spending is cut and incomes fall for years.",
             low=-gap, own=-2 * gap, rise=1, half=5, stay=.3,
             source="Loss: what each state borrows in a year (IMF). Odds: a guess.",
             fact=("Washington borrows of what it spends", f"{gap[at['USA']] / (val(E['USA']['govSpending']) / 100):.0%}")),
        dict(id="truce", name="US and China truce ends", role="state", **over("CHN", 120.2, 40.8), up=4.2, odds=.08, first=.17, until=2032, once=True, chance="≈17% in July 2027",
             line="Their pause in the trade war now ends on 10 July 2027. It was made longer at each of its four ends so far. Without a new one, goods cost more.",
             low=stopped([("CHN", "USA", .5)]) - .003, own=stopped([("CHN", "USA", .5)]) * 2.5 - .02, rise=2, half=6, stay=.5,
             source="Tariffs: Peterson Institute. Losses follow today's trade. Odds: renewed four times of four, so one in six (China Briefing).",
             fact=("US tariff on Chinese goods", f"{tariffs['usOnChina']['value']:.0f}%")),
        dict(id="births", name="Fewer births, older lands", role="people", **over("JPN", 136.0, 38.5), up=4.6, odds=1, since=2033, sure=True, chance="almost certain",
             line="The old of 2050 are already born. Fewer workers carry more people, and some lands shrink.",
             low=then / young - 1, own=np.zeros(n), rise=24, half=99, stay=1,
             source="Working age in 2050 against today: United Nations, middle path.",
             fact=("Koreans over 65 in 2050", f"{zones[at['KOR']]['ages2050'][4]:.0%}")),
        dict(id="online", name="A billion more online", role="people", **over("AFR", 12.3, 3.7), up=3.8, odds=.08, once=True, since=2033, chance="≈8% a year",
             line="The youngest lands join the network. New work, new customers, new fame.",
             low=.10 * np.clip(1 - pc / 25000, 0, 1), own=.12 * np.clip(1 - pc / 25000, 0, 1), rise=10, half=99, stay=1,
             source="Ages: United Nations. Odds and gains: a guess.",
             fact=("Africans under 25", f"{sum(zones[at['AFR']]['ages'][:2]):.0%}")),
    ]

    # the second wave: a land that sells to a land that earns less sells less (a tenth less income there, an eighth less bought: assumed)
    for e in events:
        if e.get("sure"): continue
        wave = 1.25 * links * e["low"][None, :]
        e["wave"], e["via"] = wave.sum(1), np.argmax(np.abs(wave), 1)

    # ---------------------------------------------------------------- how wide the future is
    sd, alone, poorer, decades = misses(people)
    pooled = sd[1]
    # one drift that lasts and a shake that adds up year by year, fitted to the misses after 10 and 20 years
    drift2 = (sd[2] ** 2 - 2 * sd[1] ** 2) / 200
    shake2 = sd[1] ** 2 / 10 - 10 * drift2
    spread = np.array([.5 * pooled + .5 * alone[k] for k in ids])
    span = TO - FROM
    known2 = np.zeros(n)                                  # what the events alone add by 2050
    for e in events:
        if e.get("sure"): continue
        rate = [1 - (1 - e.get("first", e["odds"]) if t == 0 else 1 - e["odds"]) for t in range(span)]
        known2 += sum(r * (np.log1p(e["low"] + e["wave"]) * shape(e, span - 1 - t)) ** 2 for t, r in enumerate(rate))
    total2 = (spread / pooled) ** 2 * (shake2 * span + drift2 * span ** 2)
    part = np.sqrt(np.maximum(.25, 1 - known2 / total2))
    drift, shake = spread / pooled * math.sqrt(drift2) * part, spread / pooled * math.sqrt(shake2) * part

    # owners: shares swing wider and come back (US shares after inflation, spreads over 5 to 25 years)
    years = sorted(shares)
    logs = np.log1p([shares[y] for y in years])
    swing = {k: float(np.std([logs[i:i + k].sum() for i in range(len(logs) - k + 1)])) for k in (5, 10, 20)}

    # ---------------------------------------------------------------- what became of companies in ten years
    classes = []
    for lo, hi in ((0, 20), (20, 100), (100, 1e9)):
        left, gone = [], 0
        for c in firms["companies"]:
            v = {int(p[0]): p[1] * cpi[2025] / cpi[int(p[0])] for p in c["value"] if p[2] == "m"}
            for y, x in v.items():
                if not lo <= x < hi or y + 10 > 2025: continue
                if y + 10 in v: left.append(math.log(v[y + 10] / x))
                elif c["ended"] and c["ended"] <= y + 10: gone += 1
        q = np.quantile(left, np.linspace(0, 1, 41))
        classes.append(dict(below=hi if hi < 1e9 else 0, cases=len(left) + gone, gone=round(gone / (len(left) + gone), 4), change=[round(float(x), 3) for x in q]))

    out = dict(
        note="What the frontier's 200 possible worlds are made of (Tools/frontier/build_future.py). 'low' is an event's effect on income per person at its worst, 'own' on what "
             "owners have, 'later' what comes after; guess: assumed, not measured.",
        first=FROM, last=TO, worlds=WORLDS,
        spread=dict(miss10=round(sd[1], 3), miss20=round(sd[2], 3), miss30=round(sd[3], 3),
                    source="Growth of 20 lands since 1950 against a forecast from the ten years before (Maddison Project 2023, World Bank, IMF)"),
        owners=dict(swing=round(math.sqrt(max(0, swing[10] ** 2 - sd[1] ** 2)), 3), back=.10, source="US shares after inflation, 10-year spans 1946 to 2025"),
        people=.035,
        lands=[dict(id=k, name=SHORT.get(k, zones[i]["name"]), drift=round(float(drift[i]), 5), shake=round(float(shake[i]), 5), ages=zones[i]["ages"], ages2050=zones[i]["ages2050"]) for i, k in enumerate(ids)],
        events=[pack(e) for e in events],
        companies=dict(classes=classes, source="199 US companies, yearly values after inflation. The famous ones are in it, so early failures are missing."))
    path = os.path.join(DATA, "frontier", "future.json")
    with open(path, "w") as f:
        json.dump(out, f, ensure_ascii=False, separators=(",", ":"))

    np.set_printoptions(linewidth=220, precision=3, suppress=True)
    print("misses", {k: round(v, 3) for k, v in sd.items()}, "drift", round(math.sqrt(drift2), 4), "shake", round(math.sqrt(shake2), 4), "poorer decades", poorer, "of", decades)
    print("crashes", crashes, "owners", round(fall, 3), "middle family", round(after, 3), "swings", swing, "plagues", plagues)
    print("event ", "  ".join(f"{k:>5}" for k in ids))
    for e in events: print(f"{e['id']:8}", " ".join(f"{100 * x:6.1f}" for x in e["low"]), "\n    wave", " ".join(f"{100 * x:6.1f}" for x in e.get("wave", [])))
    print("spread  ", " ".join(f"{x:6.3f}" for x in spread), "\ndrift   ", " ".join(f"{x:6.3f}" for x in drift), "\nshake   ", " ".join(f"{x:6.3f}" for x in shake))
    print("companies", [(c["below"], c["cases"], c["gone"], c["change"][4], c["change"][20], c["change"][36]) for c in classes])
    print(os.path.getsize(path), "bytes")


def over(zone, lon, lat):
    """Over a place on Earth, reckoned from the zone's largest tile (it may lie off the coast)."""
    tiles = load(DATA, "frontier", "land.json")["tiles"]
    i, q = max(((i, t) for i, t in enumerate(tiles) if t["zone"] == zone), key=lambda p: p[1]["people"])
    u, v = land.local(dict(q, c=(q["lon"], q["lat"])), lon, lat)
    return dict(tile=i, u=round(float(u), 3), v=round(float(v), 3))


def pack(e):
    """An event for the file: effects as log10 factors."""
    d = {k: v for k, v in e.items() if k not in ("low", "own", "later", "wave", "via")}
    d["low"] = [round(math.log10(1 + max(-.95, float(x))), 4) for x in e["low"]]
    d["own"] = [round(math.log10(1 + max(-.95, float(x))), 4) for x in e["own"]]
    if "wave" in e:
        d["wave"] = [round(math.log10(1 + max(-.95, float(x))), 4) for x in e["wave"]]
        d["via"] = [int(x) for x in e["via"]]
    if "later" in e: d["later"] = [round(math.log10(1 + float(x)), 4) for x in e["later"]]
    d["odds"] = round(float(e["odds"]), 4)
    d["fact"] = list(e["fact"])
    return d


if __name__ == "__main__":
    sys.exit(main())
