#!/usr/bin/env python3
"""Where each dollar goes, land by land: Assets/Resources/Data/frontier/money.json.

The United States is measured: what households spend (BEA, spending.json), what stays with them (the saving rate, research/mobility.json) and what of
each dollar spent becomes wages or goes to owners (BEA value added behind each thing bought, industries.json). How much of it runs toward a desire and
how much away from a fear was judged, category by category (spending.json, fearShare). Every other land has a measured or computed GDP; what its
households spend of it, and how that divides, is assumed and says so.

    python3 Tools/frontier/build_money.py
"""
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
from zones import IDS  # noqa: E402

DATA = os.path.join(ROOT, "Assets/Resources/Data")
OUT = os.path.join(DATA, "frontier/money.json")
GRAIN = 10_000_000  # dollars a day one grain stands for, in every land
# Household spending as a share of GDP, to the nearest twentieth. ASSUMED: from general knowledge of national accounts; the repository holds no
# source for it outside the United States. Replace a value here when it gets one.
SPENT = {"CAN": .55, "MEX": .70, "LAC": .65, "BRA": .65, "GBR": .60, "EU27": .50, "AFR": .65, "REU": .55, "MEA": .50, "SAU": .45, "RUS": .50, "IND": .60,
         "SAS": .80, "CHN": .40, "SEA": .55, "TWN": .50, "KOR": .50, "OCE": .50, "JPN": .55}


def load(name):
    return json.load(open(name, encoding="utf-8"))


def sig(v, n=3):
    return float(f"{v:.{n}g}") if v else 0.0


def fit(xs, ys):
    """A straight line through points, least squares."""
    n, mx, my = len(xs), sum(xs) / len(xs), sum(ys) / len(ys)
    b = sum((x - mx) * (y - my) for x, y in zip(xs, ys)) / sum((x - mx) ** 2 for x in xs)
    return my - b * mx, b


def usa(spending, industries, saving):
    """The measured land: shares of each dollar of income after tax, and of each dollar spent."""
    t = spending["totals"]
    fear = sum(c["fearShare"] * c["pce"] for c in spending["categories"] if c["id"] != "saving")
    for c in spending["categories"]:
        if c["id"] == "jeopardy": fear += c["fearShare"] * t["interestPaid"]
        if c["id"] == "collective": fear += c["fearShare"] * t["transfersPaid"]
    of = {i["id"]: i for i in industries["industries"]}
    wages = owners = bought = 0
    for c in spending["categories"]:
        for i in c["items"] if c["id"] != "saving" else []:
            if i["name"].startswith("Homeowners' housing"): continue          # BEA's rent that owners pay themselves: nobody is paid
            home = i["pce"] * (1 - (i.get("importShare") or 0))
            pay = sum(w * of[k]["compShare"] for k, w in i["industries"].items())
            keep = sum(w * (1 - of[k]["compShare"] - of[k]["taxShare"] - of[k]["depShare"]) for k, w in i["industries"].items())
            wages, owners, bought = wages + home * pay, owners + home * keep, bought + i["pce"]
    return {"spend": t["outlays"], "fear": fear / t["outlays"], "stays": saving, "wages": wages / bought, "owners": owners / bought}


def fears(spending):
    """How much of its spending each fifth of US incomes runs from a fear, against what a person of it spends a day: the ladder other lands stand on."""
    share = {c["id"]: c["fearShare"] for c in spending["categories"]}
    whole, all_units = 0, 0
    out = []
    for q in spending["byQuintile"]:
        f = sum(share[k] * v for k, v in q["pceBasisShares"].items()) / sum(q["pceBasisShares"].values())
        out.append([q["spendingMean"] / q["people"] / 365, f])
        whole += f * q["spendingMean"]
        all_units += q["spendingMean"]
    return out, whole / all_units


def fifths(spending):
    """What a person of each fifth of US incomes spends against the average person, and how much more of it runs from a fear than on average."""
    ladder_, middle = fears(spending)
    people = [q["people"] * q["consumerUnitsK"] for q in spending["byQuintile"]]
    mean = sum(d * p for (d, _), p in zip(ladder_, people)) / sum(people)
    return [[round(d / mean, 3), round(f - middle, 3)] for d, f in ladder_]


def savers(spending):
    """Which fifth of incomes the money that stays belongs to, among the fifths that spend less than they take in."""
    kept = [max(0, q["shares"]["saving"] * q["incomeMean"]) for q in spending["byQuintile"]]
    return [round(k / sum(kept), 3) for k in kept]


def ladder(steps, x):
    """The value at x between the steps of a ladder, its ends held."""
    if x <= steps[0][0]: return steps[0][1]
    for (a, fa), (b, fb) in zip(steps, steps[1:]):
        if x <= b: return fa + (fb - fa) * math.log(x / a) / math.log(b / a)
    return steps[-1][1]


def main():
    spending, industries = load(os.path.join(DATA, "economy/spending.json")), load(os.path.join(DATA, "economy/industries.json"))
    world, economies = load(os.path.join(DATA, "frontier/world.json")), load(os.path.join(DATA, "economy/global.json"))["economies"]
    routes = load(os.path.join(HERE, "research/mobility.json"))["items"]["wealthRoutes"]
    saving = next(r for r in routes if r["id"] == "wages")["typicalSize"]
    zones = {z["id"]: z for z in world["zones"]}
    people = {k: z["population"][world["years"].index(2025)] * 1e3 for k, z in zones.items()}

    # GDP at market rates, in billions: measured for the thirteen economies of global.json. The other lands share the rest of the world's: each by its
    # GDP in international dollars at the price level its income suggests (a line through the measured economies), scaled to the measured rest.
    gdp = {k: economies[k]["gdp"]["value"] for k in IDS if k in economies}
    real = {k: zones[k]["gdpPerPerson"] * people[k] / 1e9 for k in IDS}
    a, b = fit([math.log(zones[k]["gdpPerPerson"]) for k in gdp], [math.log(gdp[k] / real[k]) for k in gdp])
    rest = {k: real[k] * math.exp(a + b * math.log(zones[k]["gdpPerPerson"])) for k in IDS if k not in gdp}
    scale = economies["ROW"]["gdp"]["value"] / sum(rest.values())
    gdp.update({k: v * scale for k, v in rest.items()})

    us = usa(spending, industries, saving["value"] / 100)
    steps, middle = fears(spending)
    lands = []
    for k in IDS:
        if k == "USA":
            spend, fear, stays = us["spend"], us["fear"], us["stays"]
            how = {"spend": "measured", "split": "judged", "stays": "measured", "paid": "measured"}
        else:
            spend, stays = gdp[k] * SPENT[k], None
            # what a person spends a day in US prices places the land on the US ladder; the ladder's middle is the US as a whole
            day = zones[k]["gdpPerPerson"] * (economies["USA"]["gdp"]["value"] * 1e9 / people["USA"] / zones["USA"]["gdpPerPerson"]) * SPENT[k] / 365
            fear = us["fear"] + ladder(steps, day) - middle
            how = {"spend": "assumed", "split": "assumed", "stays": "unknown", "paid": "assumed"}
        a_day = spend * 1e9 / 365
        n = 3 if k == "USA" else 2
        land = {"id": k, "spend": sig(spend, n), "day": sig(a_day, n), "person": sig(a_day / people[k], n), "fear": round(fear, 3 if n == 3 else 2), "wages": round(us["wages"], 2), "owners": round(us["owners"], 2),
                "how": how}
        if stays is not None: land["stays"] = stays
        lands.append(land)

    note = ("What households spend a year (billions of US dollars at market rates), a day, and a person a day; fear: the share of it that runs from a fear (a roof, enough to eat, doctors, insurance, debt), the rest runs toward a "
            "desire (a nicer home, better food, being seen, love, mastery); wages, owners: of each dollar spent, what is paid to those who work for it and what is left to owners (the rest: taxes, wear, what is bought abroad); "
            "stays: of each dollar of income after tax. how: measured, judged, assumed or unknown, a value at a time. "
            "USA: spending BEA 2025 (economy/spending.json; it counts what homeowners' housing would rent for), split judged by category there, wages and owners from BEA value added behind each thing bought, homeowners' housing left out (economy/industries.json), "
            f"stays {saving['value']}% ({saving.get('source', 'BEA')}, {saving['date']}). "
            "Other lands: GDP 2024 measured for 13 economies (IMF, economy/global.json), the rest of the world's shared out by GDP in international dollars and price level; the share of GDP that households spend is assumed to the nearest twentieth, without a source here; "
            "the split is that of the US fifth of incomes that spends as much; wages and owners as in the US; what stays is not known here.")
    json.dump({"note": note, "asOf": "2026-12-21", "grain": GRAIN, "savers": savers(spending), "fifths": fifths(spending),
               "fifthsNote": "The fifths of US incomes, lowest first (BLS Consumer Expenditure Survey 2024). savers: whose what stays is (the two lowest fifths spend more than they take in). fifths: what a person spends against the average, and how much more of it runs from a fear.",
               "lands": lands}, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    for q in lands: print(f"{q['id']:5} {q['spend']:8.0f}bn a year  {q['day'] / 1e9:6.2f}bn a day  ${q['person']:6.1f} a person a day  fear {q['fear']:.2f}  grains {q['day'] / GRAIN:6.0f}  {q['how']['spend']}")
    print("of each dollar spent: wages", round(us["wages"], 3), "owners", round(us["owners"], 3), "; savers", savers(spending), "; all lands", round(sum(q["spend"] for q in lands)), "bn; fifths", [[round(x, 1), round(f, 3)] for x, f in steps], "middle", round(middle, 3), "price level", round(a, 2), round(b, 3), "scale", round(scale, 3))


if __name__ == "__main__":
    main()
