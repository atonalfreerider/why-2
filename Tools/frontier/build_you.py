#!/usr/bin/env python3
"""The rates the frontier's hundred lives run on (FrontierLife.cs): pay by age, saving, returns, home, study, companies, followers, and what goes
wrong. Writes Assets/Resources/Data/frontier/you.json from the research files; offline, deterministic, a second.

Every rate keeps its kind: "measured" (a published number), "derived" (computed here from published numbers, "how" says it), "fitted" (chosen so that the
lives end where the measured ones do, "how" says against what), "judged" (Jev's scores in economy/actor-priors.json) or "assumed" (nothing measured was found).

    python3 Tools/frontier/build_you.py
"""
import json
import math
import os

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data")
MOBILITY = json.load(open(os.path.join(HERE, "research", "mobility.json"), encoding="utf-8"))["items"]
ECONOMY = os.path.join(DATA, "economy")
SPENDING = json.load(open(os.path.join(ECONOMY, "spending.json"), encoding="utf-8"))
PSYCHE = json.load(open(os.path.join(ECONOMY, "psyche.json"), encoding="utf-8"))
PRIORS = json.load(open(os.path.join(ECONOMY, "actor-priors.json"), encoding="utf-8"))
BENCH = json.load(open(os.path.join(ECONOMY, "mobility-benchmarks.json"), encoding="utf-8"))
WORLD = json.load(open(os.path.join(DATA, "frontier", "world.json"), encoding="utf-8"))
LIFE = json.load(open(os.path.join(DATA, "demography.json"), encoding="utf-8"))["lifeTables"]
HISTORY = json.load(open(os.path.join(ECONOMY, "history.json"), encoding="utf-8"))

rates = {}


def entries(x):
    """Every {label, value} in a branch of the research."""
    if isinstance(x, dict):
        if "label" in x and "value" in x:
            yield x
        else:
            for v in x.values():
                yield from entries(v)
    elif isinstance(x, list):
        for v in x:
            yield from entries(v)


def found(branch, words):
    """The one entry whose label starts with these words."""
    hits = [e for e in entries(branch) if e["label"].startswith(words)]
    assert hits, f"no entry '{words}'"
    return hits[0]


def route(rid):
    return next(r for r in MOBILITY["wealthRoutes"] if r["id"] == rid)


def rate(key, values, kind, source=None, how=None):
    values = values if isinstance(values, list) else [values]
    r = {"v": [round(float(v), 6) for v in values], "kind": kind}
    if source is not None:
        s = source if isinstance(source, dict) else {"source": source}
        r["source"] = s.get("source")
        for k in ("url", "date"):
            if s.get(k):
                r[k] = s[k]
    if how:
        r["how"] = how
    rates[key] = r


def measured(key, branch, words, scale=1.0, how=None):
    e = found(branch, words)
    rate(key, e["value"] * scale, "measured", e, how)
    return e["value"] * scale


# ---------------------------------------------------------------- pay
w = route("wages")
ages = [("Pay growth at ages 18 to 24", 18), ("Pay growth at ages 25-34, all", 25), ("Pay growth at ages 35-44, all", 35),
        ("Pay growth at ages 45-54, all", 45), ("Pay growth at ages 55-58, all", 55)]
rate("payAge", [a for _, a in ages], "measured", found(w, ages[0][0]))
rate("payGrow", [found(w, words)["value"] / 100 for words, _ in ages], "measured", found(w, ages[1][0]))
rate("retire", [66, 0.42], "assumed", how="age at which pay stops, and the share of it a pension replaces")
rate("paySwing", [0.06, 0.22, 0.04, 1.0], "fitted", how="yearly swing of pay that lasts, that passes, the odds of a year that changes it a lot, and how much: fitted to the US Treasury's panel of incomes 1996-2005 (income fifths after nine years)")
measured("layoff", route("jobloss"), "Adults laid off during the year", .01)
measured("layoffCut", route("jobloss"), "Pay lost after a mass layoff in good times", -.01)
measured("displaced", route("jobloss"), "Yearly odds that a job disappears for good", .01)
measured("displacedBack", route("jobloss"), "Laid-off workers back in full-time work who earn as much", .01)
rate("displacedLasting", 0.80, "derived", found(route("jobloss"), "Laid-off workers back in full-time work who earn at least 20% less"),
     "those who do not get their pay back keep about four fifths of it")

# ---------------------------------------------------------------- the body
m = route("medical")
rate("hospital", [found(m, "People with at least one night")["value"] / 100, found(m, "Hospital stay in the year, ages 45")["value"] / 100,
                  found(m, "Hospital stay in the year, ages 65")["value"] / 100], "measured", found(m, "People with at least one night"), "all ages (used under 45), 45 to 64, 65 and over")
measured("hospitalCut", m, "Pay lost after a hospital stay", -.01)
measured("bill", m, "Adults with a large medical bill", .01)
measured("billSize", m, "Middle size of a large medical bill")

# ---------------------------------------------------------------- family
g = route("marriage")
rate("divorce", found(g, "Divorces")["value"] / 1000, "measured", found(g, "Divorces"))
rate("divorceKeeps", 1 + found(g, "Divorce after 50, women")["value"] / 100, "measured", found(g, "Divorce after 50, women"),
     "what is left after a divorce past 50; the study of all ages finds a deeper fall (-77% against a single person)")
rate("married", 0.5, "assumed", how="share of adults who are married")
h = route("inheritance")
measured("gift", h, "Yearly odds of an inheritance", .01)
# by where one stands already: who ever received one, and the middle amount
LEVELS = MOBILITY["wealthLevels"]
starts = [0] + [found(LEVELS, f"Net worth at the {p} percentile")["value"] for p in ("25th", "50th", "75th", "90th", "99th")]
bands = [(start, b["share"]["value"], b["median"]["value"]) for start, b in zip(starts, h["byWealth"])]
FAMILY = found(LEVELS, "Middle net worth of all families")["value"] / next(z for z in WORLD["zones"] if z["id"] == "USA")["median"]
rate("perAdult", 1 / FAMILY, "derived", found(LEVELS, "Middle net worth of all families"), "surveys count families, the land counts adults: the middle family's wealth against the middle adult's")
rate("giftFrom", [b[0] / FAMILY for b in bands], "derived", found(LEVELS, "Net worth at the 25th percentile"), "wealth from which a band starts, per adult")
rate("giftOdds", [b[1] / found(h, "Families that ever received")["value"] for b in bands], "derived", found(h, "Families that ever received"), "who ever received one in each band of wealth, against all")
rate("giftSize", [b[2] / FAMILY for b in bands], "derived", found(h, "Middle amount received in all"), "middle amount in each band of wealth, per adult")
rate("giftSpread", 1.35, "derived", found(h, "Money carried by the 2% of inheritances above"), "half are below $50,000 and 2% above $1 million: the spread of a log-normal through both")

# ---------------------------------------------------------------- what stays, and what it earns
fear = {c["id"]: c["fearShare"] for c in SPENDING["categories"]}
income, split_fear, split_desire, split_stays, after = [], [], [], [], []
for q in SPENDING["byQuintile"]:
    spent = {k: v for k, v in q["shares"].items() if k != "saving"}
    f = sum(v * fear[k] for k, v in spent.items())
    d = sum(v * (1 - fear[k]) for k, v in spent.items())
    income.append(q["incomeBeforeTaxes"])
    after.append(q["incomeMean"] / q["incomeBeforeTaxes"])
    split_fear.append(f / (f + d))
    split_stays.append(max(0.0, q["shares"]["saving"]))
SRC = {"source": "Consumer Expenditure Survey and national accounts, spending.json (each kind of spending carries a judged share that answers a fear)"}
rate("splitIncome", income, "measured", SRC, "income before taxes of each fifth of US households")
rate("splitFear", split_fear, "judged", SRC, "share of what is spent that moves away from something: health, insurance, interest, the basic home")
rate("splitStays", split_stays, "measured", SRC, "share of take-home income not spent, by fifth; the lowest two spend more than comes in and count as nothing")
rate("staysScale", [0.35, 0.025], "fitted", found(LEVELS, "Middle net worth, age 45-54"), "share of the measured part that builds wealth, and the least that stays: lives run from 22 on end up spread as the families of the 2025 survey are (quarters, tenth, share in debt)")
rate("afterTax", [min(1.0, a) for a in after] + [0.62], "measured", SRC, "share left after taxes at those incomes, and assumed at a million a year")
rate("staysSpread", [0.05, 0.14], "fitted", found(w, "Families that saved"), "how far saving differs between people for good, and from year to year: a little over half save in a year")
rate("spendsOn", 0.5, "assumed", how="when pay falls, spending falls by half as much: the rest comes out of what one owns")
rate("bare", 0.8, "assumed", how="how much harder a layoff, an illness or a bill hits someone who spends nothing on insurance, care and repairs")
pp = PSYCHE["savingRatePp"]
rate("staysTrait", [pp["conscientiousness"] / 100, pp["extraversion"] / 100, pp["neuroticism"] / 100], "measured", {"source": "psyche.json: saving against the five traits"},
     "points of income more that stay for one standard deviation more: looks ahead, bold, on guard")
v = route("invest")
measured("ownStocks", v, "Families that own stocks", .01)
measured("stocks", v, "US stocks, compound return since 1928", .01)
measured("stocksSwing", v, "US stocks: typical swing", .01)
measured("mix", v, "60/40 mix, compound return", .01)
measured("mixSwing", v, "60/40 mix: typical swing", .01)
measured("cash", v, "Long-run return of US Treasury bills", .01)
rate("debt", 0.04, "assumed", how="what debts grow by a year above inflation")

# ---------------------------------------------------------------- a home
o = route("home")
measured("homeOwn", o, "Families that own their home", .01)
rate("homeHalf", found(o, "Middle value of the home minus")["value"] / found(o, "Middle net worth of owners")["value"], "derived", found(o, "Middle value of the home minus"), "share of the middle owner's wealth that is the home")
rate("home", [3.5, 0.10, 0.01, 0.07, 0.025], "assumed", how="price against a year's pay, share paid down, yearly growth above inflation and its swing, inflation that wears the loan down")
rate("homeBuy", 0.11, "fitted", found(o, "Families that own their home"), "yearly odds that someone who can pay the first tenth buys: ends at two thirds of families")

# ---------------------------------------------------------------- a company
c = route("company")
years = [("New workplaces still open after 1 year", 1), ("Still open after 5", 5), ("Still open after 10", 10), ("Still open after 15", 15), ("Still open after 20", 20)]
open_ = [1.0] + [found(c, words)["value"] / 100 for words, _ in years]
at = [0] + [y for _, y in years]
rate("openYears", at, "measured", found(c, years[0][0]))
rate("open", open_, "measured", found(c, years[1][0]))
life = sum(0.5 * (open_[i] + open_[i + 1]) * (at[i + 1] - at[i]) for i in range(5)) + open_[-1] / 0.06
own_firm = found(c, "Families that own a private business")["value"] / 100
rate("firmStart", own_firm / life, "derived", found(c, "Families that own a private business"), f"families that own one, over the {life:.1f} years a company lasts on average")


def quantile(p):
    lo, hi = -8.0, 8.0
    for _ in range(80):
        mid = (lo + hi) / 2
        if 0.5 * (1 + math.erf(mid / math.sqrt(2))) < p:
            lo = mid
        else:
            hi = mid
    return lo


a, b = found(c, "Firms with staff and sales of $1 million")["value"] / 100, found(c, "Firms with staff and sales of $10 million")["value"] / 100
spread = math.log(10) / (quantile(1 - b) - quantile(1 - a))
over = found(c, "Survivors with sales above $1 million in their seventh")["value"] / 100
rate("firmSpread", spread, "derived", found(c, "Firms with staff and sales of $10 million"), "log-normal through the shares of firms above $1 million and $10 million of sales")
rate("firmWorth", [0.7, 0.30], "assumed", how="what a small company is worth against a year's sales, and what its owner takes home of them")
rate("firmOver", over, "measured", found(c, "Survivors with sales above $1 million in their seventh"))
rate("firmCost", [0.25, 0.65], "assumed", how="share of what one owns that goes in at the start (at least $5,000), and the pay one lives on in the first two years against before")
rate("firmSorts", 0.35, "assumed", how="how much likelier the small ones are to close")

# ---------------------------------------------------------------- study, a richer land
e = route("education")
rate("study", [4, found(e, "Extra yearly pay of a typical graduate")["value"] / 47000, 0.60, 0.30], "derived", found(e, "Extra yearly pay of a typical graduate"),
     "years, extra pay after them ($80,000 against $47,000), share who finish (assumed), and the share of pay earned meanwhile (assumed)")
measured("studyReturn", e, "Yearly return on the cost of a degree", .01)
MOVE = json.load(open(os.path.join(HERE, "research", "mobility.json"), encoding="utf-8"))["zones"]
move = {}
for z in WORLD["zones"]:
    p = (MOVE.get(z["id"], {}).get("placePremium") or {})
    if p.get("value"):
        move[z["id"]] = round(p["value"], 2)
mv = route("moving")
rate("moveOdds", found(mv, "People who live outside")["value"] / 100, "measured", found(mv, "People who live outside"))
rate("moveLow", 3.95 / 4.5, "derived", found(mv, "Same pay gap, middle country: careful"), "careful lower bound of the pay gap against the plain one: who moves is not chance")

# ---------------------------------------------------------------- being seen
s = MOBILITY["visibility"]
passing = s["oddsOfPassing"]
up = [found(passing, "Instagram accounts under 2k"), found(passing, "Instagram accounts with 2k to 10k"), found(passing, "Instagram accounts with 10k to 100k"), found(passing, "Instagram accounts with 100k to 1M")]
rate("tierFrom", [2e3, 1e4, 1e5, 1e6], "measured", up[0])
rate("tierOdds", [u["value"] / 100 for u in up], "measured", up[2], "accounts that plan their posts: more active than most")
tiers = s["incomeByTier"]["byTier"]
rate("seenFrom", [5e3, 1e4, 5e4, 1e5, 5e5, 1e6], "measured", tiers[0]["median"])
rate("seenPay", [t["median"]["value"] for t in tiers], "measured", tiers[0]["median"], "middle income of creators who answered a survey: those who gave up are missing")
rate("seenSpread", 1.65, "derived", tiers[3]["median"], "from the share who earn more than $50,000 with 100,000 to 500,000 followers")
rate("seenHours", 0.10, "assumed", how="share of pay given up for the time it takes")
rate("seenStops", 0.18, "assumed", how="yearly odds of giving up: the planners' numbers leave out those who did")
per = [s["accountsByTier"]["usersPerAccount"][k]["100k"] for k in ("instagram", "tiktok", "youtube")]
rate("oneIn", [min(p["value"] for p in per), max(p["value"] for p in per)], "measured", per[0], "users for each account with 100,000 followers: the best and the worst of three platforms")

# how many people are watched by more: accounts of three platforms, one person in seven counted twice; below 1,000 through the middle account
people = sum(z["population"][5] for z in WORLD["zones"]) * 1000
acc = s["accountsByTier"]
seen = []
for t, n in (("1k", 1e3), ("10k", 1e4), ("100k", 1e5), ("1M", 1e6), ("10M", 1e7), ("100M", 1e8)):
    total = sum(acc[k][t]["value"] for k in ("instagram", "tiktok", "youtube"))
    seen.append((n, 0.85 * total / people))
middle = acc["medianInstagram"]["value"]
below = [(0, 0.58), (10, 0.50), (middle, 0.5 * acc["users"]["instagram"]["value"] / people)]
ladder = below + seen
rate("watchedBy", [x for x, _ in ladder], "derived", acc["allThree"]["ge1k"], "followers")
rate("watchedMore", [y for _, y in ladder], "derived", acc["allThree"]["ge1k"],
     "share of the world's people followed by more: accounts on Instagram, TikTok and YouTube over 8 billion people, 15% taken off for people with two; below 1,000 through the middle Instagram account; who has none is assumed")

# ---------------------------------------------------------------- the life so far
marks = [("Middle net worth, age under 35", 28), ("Middle net worth, age 35-44", 40), ("Middle net worth, age 45-54", 50), ("Middle net worth, age 55-64", 60), ("Middle net worth, age 65-74", 70), ("Middle net worth, age 75", 80)]
rate("pastAge", [0, 16] + [y for _, y in marks], "measured", found(LEVELS, marks[0][0]))
rate("pastOwn", [0, 0.01] + [found(LEVELS, words)["value"] / found(LEVELS, marks[1][0])["value"] for words, _ in marks], "measured", found(LEVELS, marks[1][0]), "middle wealth at each age against that at 40")

# ---------------------------------------------------------------- how long a life is
today = next(t for t in LIFE if t["fromYear"] <= 2026 <= t["toYear"])
usual = HISTORY["series"]["lifeExpectancy"]
year, american = usual["points"][-1]


def expectancy(power):
    left = [v ** power for v in today["survival"]]
    return sum(0.5 * (left[i] + left[i + 1]) * (today["ages"][i + 1] - today["ages"][i]) for i in range(len(left) - 1))


low, high = 0.2, 2.0
for _ in range(50):
    power = 0.5 * (low + high)
    low, high = (power, high) if expectancy(power) > american else (low, power)
rate("aliveAge", today["ages"], "derived", "demography.json, life table " + today["id"])
rate("alive", [v ** power for v in today["survival"]], "derived",
     f"history.json, life expectancy in the United States {year}: {american} years (NCHS/CDC); demography.json, life table {today['id']} (UN World Population Prospects 2024)",
     f"share of those born who are alive at an age: today's world table to the power {power:.2f}, at which a life lasts as long as an American one. The same for rich and poor (assumed)")

fame = [{"from": f, "happiness": t["happiness"]["score"], "fear": t["fearExposure"]["score"], "freedom": t["autonomy"]["score"]}
        for f, t in zip((0, 1e3, 25e3, 5e5, 2e7), PRIORS["fameTiers"])]
prices = {x["id"]: {"risk": x["downsideRisk"]["score"], "capital": x["capitalBarrier"]["score"], "network": x["networkDependency"]["score"]} for x in PRIORS["channels"]}

falls = {}
for f in MOBILITY["falls"]:
    falls[f["id"]] = {"name": f["name"], "odds": f["odds"]["value"], "unit": f["odds"].get("unit"), "period": f["period"], "source": f["odds"]["source"], "url": f["odds"].get("url")}

treasury = BENCH["decade"][0]
out = {
    "note": "What the hundred lives of FrontierLife.cs run on. US records throughout; other lands use them with amounts scaled by income per person. Wealth in 2025 dollars above inflation.",
    "asOf": WORLD["asOf"],
    "rates": rates,
    "move": move,
    "fame": {"kind": "judged", "source": "Jev, economy/actor-priors.json: 0 to 4", "tiers": fame},
    "prices": {"kind": "judged", "source": "Jev, economy/actor-priors.json: 0 to 4", "ways": prices},
    "falls": falls,
    "bench": {"label": treasury["label"], "years": 9, "matrix": treasury["matrix"], "source": treasury["source"]},
}
path = os.path.normpath(os.path.join(DATA, "frontier", "you.json"))
with open(path, "w", encoding="utf-8") as fh:
    json.dump(out, fh, ensure_ascii=False, separators=(",", ":"))
print(f"{path}: {os.path.getsize(path) / 1024:.0f} KB, {len(rates)} rates")
for k, r in rates.items():
    print(f"  {k:16} {r['kind']:9} {r['v']}")
