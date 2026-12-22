#!/usr/bin/env python3
"""Which of the clock's three tiers things on the map belong to, and how much of each: Assets/Resources/Data/frontier/tiers.json.

Red is matter, green is life, blue is mind. How much a kind of work, a kind of goods, a purpose or a company deals with each was judged by AI (Jev,
judge_tiers.py -> tiers-judged.json); everything here is computed from that table and from measured shares:

- work: the people at work in each land by what they do (research/tiers/work.json). A light has one colour, that of the tier its work deals with most;
  when two are level (within LEVEL of the most, as in ChainNet.Tier) it is the higher one. In the order of what they own the four groups are farming, making and moving, care
  and kitchens, knowing. Farming, industry and services are measured (or marked assumed) for 1980 to 2025; how services divide is measured for 2025
  only. For the years before it is ASSUMED: the land's own division of 2025, moved along the line that joins the lands of 2025 by income per person.
  After 2025 all of it is a PROJECTION: farming shrinks and services shift as incomes grow, at the pace the lands showed until now.
- goods: what sails on each way of power.json, by kind (research/tiers/trade.json); services other than travel and transport go beside them as words.
- households and states: the tier of every purpose; a state's arms carry the names build_rivers.py gives them.
- companies: the three judged scores as shares of one.
- keeps: gold is what a company keeps of what it sells, beyond a tenth. Where most of a reported profit is not from its work (a stake that rose,
  another firm's profit) that is what the work keeps, by the checked margins of research/moat, and not the profit.
- events of the future lens: named by hand in EVENTS, so ASSUMED.
- one person's wants and fears: the tiers of what is bought for them, as BEA counts it for the US; which purposes serve which is named in MOTIVES, so ASSUMED.

    python3 Tools/frontier/build_tiers.py
"""
import json
import math
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
from judge_tiers import GOODS, HOUSEHOLDS, WORK, shares  # noqa: E402
from zones import IDS  # noqa: E402

DATA = os.path.join(ROOT, "Assets/Resources/Data/frontier")
OUT = os.path.join(DATA, "tiers.json")
TIERS = ("matter", "life", "mind")
LEVEL = 0.1           # of one: two shares as close as this are level, and the higher tier counts (the same in ChainNet.Tier)
MIXED = ("chips",)    # goods of two tiers at once: their grains are divided by the scores
FAINT = 0.1           # of one: a tier with less than this gives a mixed thing no grain
YEARS = list(range(1980, 2051, 5))
GROUPS = ("farming", "making and moving", "care and kitchens", "knowing")
# "They live from ...": each kind of work in a few plain words
FROM = {"A": "farming", "B": "mining", "C": "factory work", "D": "power and gas", "E": "water and waste", "F": "building", "G": "shop work", "H": "transport", "I": "kitchens and hotels", "J": "software and media", "K": "banking", "L": "property",
        "M": "science and advice", "N": "cleaning and guarding", "O": "government", "P": "teaching", "Q": "health and care", "R": "art and sport", "S": "repairs and services", "T": "housework for others", "U": "world bodies"}


# What an event of future.json strikes or brings (ASSUMED: named by hand, by what it is about). One that is not here is about the wealth of owners
# (gold) or a quarrel of states (steel), as its role there says.
EVENTS = {"hormuz": 0, "pandemic": 1, "births": 1, "machines": 2, "online": 2}


# What a person buys to answer each of the ten wants and fears of person.json (ASSUMED: named by hand, as the purposes of build_money.py). Of a kind of
# spending that holds none of them it is all the kind buys.
MOTIVES = {
    "a nicer home": "home", "better food and pleasure": "food eating leisure", "being seen and belonging": "clothes transport eating leisure other", "love and family": "eating clothes health other",
    "mastery": "education leisure communication", "going without": "food home clothes transport", "illness and cold": "health home", "being alone": "communication leisure eating other", "harm": "money transport other",
    "no children": "health clothes other"}


# Where the work of a company keeps less than this part of its reported profit, the gold goes by the work.
WORKS = 0.5

# What is said of the rest there, each after its row in research/moat ("marginIs", "tried", "note").
REST = {
    "softbank": "Nearly all of its profit is a gain on paper, on OpenAI.",
    "prosus": "Its slice of Tencent brought more than all it sold.",
    "naspers": "What it earns comes from its slice of Tencent, bought in 2001."}

# Said where the research marks a profit as moving with the prices of shares, yet has no figure for the work alone: the gold there goes by the whole profit.
SWINGS = "Its profit, and so its gold, swings with the prices of the shares it holds."


def load(*parts):
    return json.load(open(os.path.join(*parts), encoding="utf-8"))


def tier(v):
    """The tier a thing deals with most; the higher one of those that are level. 0 matter, 1 life, 2 mind."""
    a = shares(v)
    return max(i for i, x in enumerate(a) if x >= max(a) - LEVEL)


def tint(v, mixed):
    """What colours its grains have, as shares: one alone, or those of its two tiers."""
    if not mixed: return [1.0 if i == tier(v) else 0.0 for i in range(3)]
    a = [x if x >= FAINT else 0 for x in shares(v)]
    return [round(x / sum(a), 3) for x in a]


def line(points):
    """The slope of a straight line through points, least squares."""
    mx, my = sum(x for x, _ in points) / len(points), sum(y for _, y in points) / len(points)
    return sum((x - mx) * (y - my) for x, y in points) / sum((x - mx) ** 2 for x, _ in points)


def between(xs, ys, x):
    """The value at x on a line through knots, its ends held."""
    if x <= xs[0]: return ys[0]
    for a, b, fa, fb in zip(xs, xs[1:], ys, ys[1:]):
        if x <= b: return fa + (fb - fa) * (x - a) / (b - a)
    return ys[-1]


def logit(p):
    p = min(max(p, 1e-4), 1 - 1e-4)
    return math.log(p / (1 - p))


def work(judged, world):
    """The four groups of every land by year, and each kind of work in 2025."""
    of = {}
    for k in WORK:
        t = tier(judged["work/" + k])
        of[k] = 0 if k == "A" else 1 if t == 0 else 2 if t == 1 else 3
    if tier(judged["work/A"]) != 1: sys.exit("farming is not green any more: the order of the groups needs a new thought")
    land = {z["id"]: z for z in load(HERE, "research/tiers/work.json")["zones"]}
    facts = {z["id"]: z for z in world["zones"]}

    def rich(z, year):
        """Income per person on a scale of e, in the prices all lands share."""
        i = facts[z]["income"]
        return math.log(facts[z]["gdpPerPerson"]) + between(world["years"], [math.log(x) for x in i], year)

    services = "GHIJKLMNOPQRSTU"
    now = {z: {k: (q["fine"]["shares"].get(k) or 0) for k in WORK} for z, q in land.items()}
    split = {z: [sum(s[k] for k in services if of[k] == g) for g in (1, 2, 3)] for z, s in now.items()}
    # how services divide as lands grow rich: care against making and moving, knowing against making and moving
    care = line([(rich(z, 2025), math.log(s[1] / s[0])) for z, s in split.items()])
    know = line([(rich(z, 2025), math.log(s[2] / s[0])) for z, s in split.items()])
    # how farming shrinks as a land grows rich: within lands, over the measured years
    pace = []
    for z, q in land.items():
        b = q["broad"]
        x, y = [rich(z, t) for t in b["years"]], [logit(f) for f in b["farming"]]
        mx, my = sum(x) / len(x), sum(y) / len(y)
        pace += [(a - mx, c - my) for a, c in zip(x, y)]
    farm = min(-0.2, line(pace))
    print(f"as income per person grows by e: farming's odds times {math.exp(farm):.2f}, care against making times {math.exp(care):.2f}, knowing against making times {math.exp(know):.2f}")

    out = []
    for z in IDS:
        q, b = land[z], land[z]["broad"]
        rows, basis = [], ""
        for year in YEARS:
            grown = rich(z, year) - rich(z, 2025)
            if year <= 2025:
                f, i, s = (between(b["years"], b[k], year) for k in ("farming", "industry", "services"))
                basis += q["broadBasis"][b["years"].index(year)][0]
            else:
                f = 1 / (1 + math.exp(-logit(b["farming"][-1]) - farm * grown))
                rest = (1 - f) / (1 - b["farming"][-1])
                i, s = b["industry"][-1] * rest, b["services"][-1] * rest
                basis += "p"
            a = split[z]
            w = [a[0], a[1] * math.exp(care * grown), a[2] * math.exp(know * grown)]
            w = [x / sum(w) * s for x in w]
            row = [f, i + w[0], w[1], w[2]]
            rows.append([round(x / sum(row), 4) for x in row])
        out.append({"id": z, "shares": rows, "basis": basis, "fine": [round(now[z][k], 4) for k in sorted(WORK)]})
    kinds = [{"id": k, "name": WORK[k][0], "from": FROM[k], "tier": tier(judged["work/" + k]), "group": of[k]} for k in sorted(WORK)]
    return kinds, out


def ways(judged):
    """What sails on each way of power.json, there and back: the parts of its goods in each colour, and services beside them against its goods."""
    trade = load(HERE, "research/tiers/trade.json")
    goods = {(w["from"], w["to"]): w["shares"] for w in trade["ways"]}
    words = {(w["from"], w["to"]): (w["mind"], next(x["usd"] for x in trade["ways"] if (x["from"], x["to"]) == (w["from"], w["to"]))) for w in trade["serviceRoads"]}
    colour = {k: tint(judged["goods/" + k], k in MIXED) for k in GOODS}
    out = []
    for w in load(DATA, "power.json")["ways"]:
        pair = []
        for a, b in ((w["from"], w["to"]), (w["to"], w["from"])):
            s = goods[(a, b)]
            row = [sum(v * colour[k][t] for k, v in s.items()) for t in range(3)]
            mind, usd = words.get((a, b), (0, 1))
            pair += [round(x / sum(row), 3) for x in row] + [round(mind / usd, 3)]
        out.append(pair)
    return colour, out


def motives(judged):
    """What the money of each want and each fear buys, kind of spending by kind: the shares of matter and of life (the rest is mind), weighed by what the US spends on every thing."""
    from build_money import EATING, named, purpose_of
    person, spending = load(DATA, "person.json"), load(ROOT, "Assets/Resources/Data/economy/spending.json")
    colour = {p: tier(judged["household/" + p]) for p in HOUSEHOLDS if p != "fun"}
    colour["eating"], colour["leisure"] = tier(judged["work/I"]), tier(judged["household/fun"])
    rows = []
    for kind in person["kinds"]:
        spent = {}
        for i in next(c for c in spending["categories"] if c["id"] == kind["id"])["items"]:
            p = purpose_of(i["name"], kind["id"])
            if p == "fun": p = "eating" if named(i["name"], EATING) else "leisure"
            spent[p] = spent.get(p, 0) + i["pce"]
        row = []
        for m in person["wants"] + person["fears"]:
            of = {p: v for p, v in spent.items() if p in MOTIVES[m].split()} or spent
            row.append([round(sum(v for p, v in of.items() if colour[p] == t) / sum(of.values()), 3) for t in (0, 1)])
        rows.append(row)
    return rows


def keeps():
    """The companies whose profit is mostly not from their work, what that keeps of a dollar sold, and what to say of the rest."""
    rows = {r["id"]: r for n in ("machines", "matter", "life", "minds") for r in load(HERE, "research", "moat", "moats-%s.json" % n)["rows"]}
    out = {}
    for c in load(DATA, "companies.json")["companies"]:
        r = rows.get(c["id"])
        if not r or not r.get("margin") or not c.get("income") or not c["revenue"]: continue
        if "swings with share prices" in r["marginIs"]:
            out[c["id"]] = {"says": SWINGS}
            continue
        # nobody gives what is left without a gain on paper that is "nearly all" of a profit: then nothing is
        part = 0 if "paper gain" in r["marginIs"] else r["margin"][-1][1] if r["marginIs"].startswith("operating") else None
        net = c["income"] / c["revenue"]
        if part is not None and net > 0.1 and part < WORKS * net: out[c["id"]] = {"work": max(0, part), "says": REST.get(c["id"], "")}
    lost = set(REST) - set(out)
    if lost: sys.exit("no longer so, or not in the research: " + ", ".join(sorted(lost)))
    return out


def colours():
    """The law's colours stand in C# for what is written and in HLSL for what is drawn, twice: stops where one of them has moved alone."""
    text = lambda *path: open(os.path.join(ROOT, "Assets", *path), encoding="utf-8").read()
    style, law, tiers = text("Scripts", "Core", "GraphStyle.cs"), text("Scripts", "Frontier", "FrontierLaw.cs"), text("Scripts", "Frontier", "FrontierTiers.cs")
    shaders = {"FR": text("Resources", "Shaders", "WhyFrontier.hlsl"), "CH": text("Resources", "Shaders", "WhyMountain.hlsl")}

    def told(name, where, pattern):
        found = re.search(pattern + r"\(([^)]*)\)", where)
        if not found: sys.exit("no colour found: " + name)
        return [float(x.strip().rstrip("f")) for x in found.group(1).split(",")[:3]]

    for name, sheet, here in (("MATTER", style, "Matter"), ("LIFE", style, "Life"), ("MIND", style, "Humans"), ("GOLD", law, "Capital"), ("STEEL", law, "State")):
        want = told(here, sheet, r"Color " + here + r" = new Color")
        for sign, shader in shaders.items():
            has = told(sign + "_" + name, shader, "#define " + sign + "_" + name + r"\s+float3")
            if has != want: sys.exit(f"{sign}_{name} is {has}, {here} is {want}")
    # green is lighter to the eye than red and blue, and shines so much less
    less = re.search(r"FR_LIFE \* ([0-9.]+)", shaders["FR"]), re.search(r"Tier\.Life \? new Color\(([0-9.]+)f", tiers)
    if None in less or float(less[0].group(1)) != float(less[1].group(1)): sys.exit("green shines otherwise in FrTierLight than in FrontierTiers.Light")


def main():
    colours()
    judged, world = load(HERE, "tiers-judged.json"), load(DATA, "world.json")
    kinds, lands = work(judged, world)
    colour, sails = ways(judged)
    from build_rivers import FEARS, WANTS
    state = {k.split("/")[1]: tier(v) for k, v in judged.items() if k.startswith("state/")}
    arms = {names[k]: state[k] for names in (WANTS, FEARS) for k in names}
    companies = {k.split("/")[1]: shares(v) for k, v in judged.items() if k.startswith("company/")}
    missing = [c["id"] for c in load(DATA, "companies.json")["companies"] if c["id"] not in companies]
    if missing: sys.exit("not judged: " + ", ".join(missing))
    unknown = set(EVENTS) - {e["id"] for e in load(DATA, "future.json")["events"]}
    if unknown: sys.exit("no such event: " + ", ".join(sorted(unknown)))
    note = ("Tiers: 0 matter, 1 life, 2 mind, judged by AI (Jev) and compared here; where two are level the higher one counts. work: kinds of work and the group they stand in (0 farming, 1 making and moving, 2 care and kitchens, "
            "3 knowing). zones: shares of the people at work in the four groups, by year (basis: m measured, a assumed, p projected; for the years before 2025 that holds for farming, industry and services, how services divide is "
            "assumed), and the shares of the kinds of work A to U in 2025. Work: ILO, national counts. ways: of what is sent on each way of power.json, there and back, the parts that are red, green and blue, and services beside them "
            "against its goods (UN Comtrade, OECD, WTO). companies: matter, life, mind as shares of one. keeps: companies whose reported profit is mostly not from their work, and what that keeps of a dollar sold (checked margins, research/moat; no number: not known). events: what those of the future lens strike or bring "
            "(assumed). motives: of what one person's money buys, kind of spending by kind and want by want, fear by fear (person.json), the shares of matter and life (which purposes serve which is assumed).")
    out = {"note": note, "asOf": "2026-12-21", "groups": GROUPS, "years": YEARS, "work": kinds, "zones": lands, "goods": colour, "buys": {k: tier(judged["household/" + k]) for k in HOUSEHOLDS}, "state": state, "arms": arms,
           "ways": sails, "companies": companies, "keeps": keeps(), "events": EVENTS, "motives": motives(judged)}
    json.dump(out, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    for k in kinds: print(k["id"], ("red  ", "green", "blue ")[k["tier"]], k["name"])
    print("goods", {k: ("red", "green", "blue")[v.index(1)] if 1 in v else v for k, v in colour.items()})
    print("households", {k: ("red", "green", "blue")[v] for k, v in out["buys"].items()})
    print("states", {k: ("red", "green", "blue")[v] for k, v in state.items()})
    for z in lands:
        i, j, k = YEARS.index(1980), YEARS.index(2000), YEARS.index(2025)
        print(f"{z['id']:5}" + "   ".join(f"{YEARS[n]} " + " ".join(f"{100 * x:4.0f}" for x in z["shares"][n]) for n in (i, j, k, len(YEARS) - 1)), z["basis"])
    print("gold by their work, not by their profit", out["keeps"])
    print("tiers.json", os.path.getsize(OUT) // 1024, "KB,", len(companies), "companies,", len(sails), "ways")


if __name__ == "__main__":
    main()
