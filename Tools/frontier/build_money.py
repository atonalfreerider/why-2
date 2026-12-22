#!/usr/bin/env python3
"""Where each dollar goes, land by land: Assets/Resources/Data/frontier/money.json.

What households spend and what they spend it on is measured for nearly every land (research/tiers/spending.json: national accounts, the World Bank's
price comparison); so is what stays with them, where the source is national accounts. For the United States spending is BEA's (spending.json), what
stays the saving rate (research/mobility.json), and what of each dollar spent becomes wages or goes to owners is BEA's value added behind each thing
bought (industries.json); the other lands get the last two from there and say so.

What a dollar buys gives it its colour: every purpose has a tier (tiers-judged.json by the rule of build_tiers.py; eating out and hotels go with the
kitchens that live from them). How much of a purpose runs from a fear and how much toward a desire was judged for the United States, kind by kind
(spending.json, fearShare). A poorer land runs more from fear: its total is that of the US fifth of incomes that spends as much, and every purpose is
moved by the same factor until they add up to it. That is ASSUMED.

    python3 Tools/frontier/build_money.py
"""
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
from build_tiers import tier  # noqa: E402
from zones import IDS  # noqa: E402

DATA = os.path.join(ROOT, "Assets/Resources/Data")
OUT = os.path.join(DATA, "frontier/money.json")
GRAIN = 10_000_000  # dollars a day one grain stands for, in every land
PURPOSES = ("food", "home", "health", "transport", "clothes", "communication", "education", "fun", "money", "other")
# Which purpose each thing the US buys belongs to (UN classification), by its name in economy/spending.json; what is not named here goes by its category.
KINDS = {
    "food": "Bread Meat Milk Fruit Snacks Soft Beer Tobacco", "home": "Rent Homeowners' Electricity Water Heating Cleaning Furniture Appliances Domestic", "transport": "Gasoline Cars Tires Car Transit Boats Air",
    "clothes": "Clothing Laundry", "communication": "Phone Internet Computers Postage Cable", "fun": "Meals Alcohol Full-service Fast Hotels Travel Gyms Books Musical Museums Flowers Photo",
    "money": "Health_insurance Life_insurance Auto_& Bank, Banking Pension Investment", "health": "Doctors Dentists Home_health Outpatient Hospitals Prescription Over-the-counter Medical"}
LEFT = {"necessities": "other", "escapism": "fun", "jeopardy": "other", "status": "other", "growth": "education", "collective": "other"}
EATING = "Meals Alcohol Full-service Fast Hotels"   # of fun: kitchens and hotels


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


def named(name, words):
    return any(name.startswith(w.replace("_", " ")) for w in words.split())


def purpose_of(item, category):
    """The purpose a thing belongs to; longer names first, so that health insurance is money and not health."""
    for k in ("money", "health", "home", "food", "transport", "clothes", "communication", "fun"):
        if named(item, KINDS[k]): return k
    return LEFT[category]


def fear_by_purpose(spending):
    """How much of each purpose runs from a fear in the United States: the judged share of the category of every thing bought, weighted by what is spent on it."""
    all_, fear = {}, {}
    for c in spending["categories"]:
        for i in c["items"] if c["id"] != "saving" else []:
            k = purpose_of(i["name"], c["id"])
            if k == "fun": k = "eating" if named(i["name"], EATING) else "leisure"
            all_[k] = all_.get(k, 0) + i["pce"]
            fear[k] = fear.get(k, 0) + i["pce"] * c["fearShare"]
    return {k: fear[k] / v for k, v in all_.items()}


def bought(z):
    """A land's spending by purpose as parts of one, fun in its two halves."""
    parts = {k: v for k, v in z["shares"].items() if k != "fun"}
    eating, leisure = z["inside"]["fun: eating out and hotels"], z["inside"]["fun: leisure and culture"]
    whole = eating + leisure
    parts["eating"], parts["leisure"] = z["shares"]["fun"] * eating / whole, z["shares"]["fun"] * leisure / whole
    total = sum(parts.values())
    return {k: v / total for k, v in parts.items()}


def two_rivers(parts, tiers, fears_, total):
    """What the river from fear and the one toward desire are made of, as shares of matter and life (the rest is mind), when so much of all runs from a fear."""
    lo, hi = 0.0, 20.0
    for _ in range(60):
        k = (lo + hi) / 2
        if sum(v * min(1, k * fears_[p]) for p, v in parts.items()) < total: lo = k
        else: hi = k
    from_fear = {p: v * min(1, lo * fears_[p]) for p, v in parts.items()}
    toward = {p: v - from_fear[p] for p, v in parts.items()}

    def mix(river):
        s = sum(river.values())
        return [round(sum(v for p, v in river.items() if tiers[p] == t) / s, 3) for t in (0, 1)]

    return mix(from_fear), mix(toward)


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
    measured = {z["id"]: z for z in load(os.path.join(HERE, "research/tiers/spending.json"))["zones"]}
    judged = load(os.path.join(HERE, "tiers-judged.json"))
    tiers = {p: tier(judged["household/" + p]) for p in PURPOSES if p != "fun"}
    tiers["eating"], tiers["leisure"] = tier(judged["work/I"]), tier(judged["household/fun"])
    by_purpose = fear_by_purpose(spending)
    lands = []
    for k in IDS:
        z = measured[k]
        parts = bought(z)
        if k == "USA":
            spend, fear, stays = us["spend"], us["fear"], us["stays"]
            how = {"spend": "measured", "split": "judged", "stays": "measured", "paid": "measured"}
        else:
            spend = z["spend2025"]
            # what a person spends a day in US prices places the land on the US ladder; the ladder's middle is the US as a whole
            day = zones[k]["gdpPerPerson"] * (economies["USA"]["gdp"]["value"] * 1e9 / people["USA"] / zones["USA"]["gdpPerPerson"]) * (z["spend"] / gdp[k]) / 365
            fear = us["fear"] + ladder(steps, day) - middle
            # what stays after homes and tools have worn, where it is published; else before wear, and it says so
            net = z.get("savingNet")
            stays = round(net if net is not None else z["saving"], 3)
            how = {"spend": "measured" if z["spend2025Basis"].startswith("measured") else "projected", "split": "assumed", "stays": "assumed" if z["savingBasis"].startswith("assumed") else "measured" if net is not None else "before wear", "paid": "assumed"}
        from_fear, toward = two_rivers(parts, tiers, by_purpose, fear)
        a_day = spend * 1e9 / 365
        n = 3 if how["spend"] == "measured" else 2
        land = {"id": k, "spend": sig(spend, n), "day": sig(a_day, n), "person": sig(a_day / people[k], n), "fear": round(fear, 3 if k == "USA" else 2), "wages": round(us["wages"], 2), "owners": round(us["owners"], 2),
                "stays": stays, "food": round(z["shares"]["food"], 3), "buys": [round(sum(v for p, v in parts.items() if tiers[p] == t), 3) for t in range(3)], "needs": from_fear, "wants": toward, "how": how}
        lands.append(land)

    note = ("What households spend a year (billions of US dollars at market rates), a day, and a person a day; fear: the share of it that runs from a fear (a roof, enough to eat, doctors, insurance, debt), the rest runs toward a "
            "desire (a nicer home, better food, being seen, love, mastery); wages, owners: of each dollar spent, what is paid to those who work for it and what is left to owners (the rest: taxes, wear, what is bought abroad); "
            "stays: of each dollar of income after tax. buys: of each dollar spent, what buys matter, life and mind; needs, wants: the shares of matter and life in the river from fear and in the one toward desire (the rest is mind); "
            "food: the share of food and drink at home. how: measured, projected from 2024, judged, assumed, or before wear (homes and tools), a value at a time. "
            "USA: spending BEA 2025 (economy/spending.json; it counts what homeowners' housing would rent for), split judged by category there, wages and owners from BEA value added behind each thing bought, homeowners' housing left out (economy/industries.json), "
            f"stays {saving['value']}% ({saving.get('source', 'BEA')}, {saving['date']}). "
            "Other lands: national accounts and the World Bank's price comparison of 2021, land by land in Tools/frontier/research/tiers/spending.json; the share that runs from a fear is that of the US fifth of incomes that spends as much; "
            "wages and owners as in the US.")
    json.dump({"note": note, "asOf": "2026-12-21", "grain": GRAIN, "savers": savers(spending), "fifths": fifths(spending),
               "fifthsNote": "The fifths of US incomes, lowest first (BLS Consumer Expenditure Survey 2024). savers: whose what stays is (the two lowest fifths spend more than they take in). fifths: what a person spends against the average, and how much more of it runs from a fear.",
               "lands": lands}, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    for q in lands: print(f"{q['id']:5} {q['spend']:8.0f}bn a year  ${q['person']:6.1f} a person a day  fear {q['fear']:.2f}  stays {q['stays']:.3f} {q['how']['stays']:11}  buys {q['buys']}  from fear {q['needs']}  toward desire {q['wants']}  {q['how']['spend']}")
    print("runs from a fear, by purpose", {k: round(v, 2) for k, v in by_purpose.items()})
    print("of each dollar spent: wages", round(us["wages"], 3), "owners", round(us["owners"], 3), "; savers", savers(spending), "; all lands", round(sum(q["spend"] for q in lands)), "bn; fifths", [[round(x, 1), round(f, 3)] for x, f in steps], "middle", round(middle, 3), "price level", round(a, 2), round(b, 3), "scale", round(scale, 3))


if __name__ == "__main__":
    main()
