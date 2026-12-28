#!/usr/bin/env python3
"""What moves one person, for the frontier: Assets/Resources/Data/frontier/person.json.

Splits a day's money of anyone, rich or poor, into what they want, what they fear and what stays. Measured: what households of
each fifth of incomes buy and save (economy/spending.json, history.json), how far temper is inherited and how often people give
back (research/mobility.json). Judged there: which motive a purchase serves. A key that ends in "~" was assumed here.

    python3 Tools/frontier/build_person.py
"""
import json
import math
import os

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
DATA = os.path.join(ROOT, "Assets/Resources/Data")
OUT = os.path.join(DATA, "frontier/person.json")

# the desires and fears of the economy scene, named apart so that no dollar is counted twice
WANTS = [("home", "a nicer home"), ("pleasure", "better food and pleasure"), ("seen", "being seen and belonging"), ("love", "love and family"), ("mastery", "mastery")]
FEARS = [("without", "going without"), ("ill", "illness and cold"), ("alone", "being alone"), ("harm", "harm"), ("childless", "having no children")]
DESIRE = {"shelter": "home", "food": "pleasure", "collective": "seen", "law": "seen", "sex": "love"}
FEAR = {"starvation": "without", "exposure": "ill", "isolation": "alone", "murder": "harm", "childless": "childless"}
KINDS = ["necessities", "escapism", "jeopardy", "status", "growth", "collective"]
TRAITS = ["openness", "conscientiousness", "extraversion", "agreeableness", "neuroticism"]
WORKERS = 0.5        # workers per person of a household: about half of all people in the US work
FEAR_PER_SD = 0.35   # log odds of buying safety for one standard deviation more anxiety
NEED_PER_TENFOLD = 0.3   # poorer than any fifth of the US, more of food and a roof is having enough and less is having it nicer


def load(path):
    return json.load(open(path, encoding="utf-8"))


def r(v, n=4):
    return round(float(v), n)


def main():
    spending = load(os.path.join(DATA, "economy/spending.json"))
    psyche = load(os.path.join(DATA, "economy/psyche.json"))
    history = load(os.path.join(DATA, "economy/history.json"))["series"]["savingRateByPercentile"]
    top = next(g for g in load(os.path.join(DATA, "economy/circuit.json"))["groups"] if g["id"] == "top1")
    items = load(os.path.join(HERE, "research/mobility.json"))["items"]
    kinds = {c["id"]: c for c in spending["categories"]}

    # what a kind of spending is for: how much of it answers a fear, and which drives share each side
    parts = []
    for k in KINDS:
        c = kinds[k]
        wants, fears = dict.fromkeys([w for w, _ in WANTS], 0.0), dict.fromkeys([f for f, _ in FEARS], 0.0)
        for d, w in c["desire"].items():
            wants["mastery" if k == "growth" else DESIRE[d]] += w
        for d, w in c["fear"].items():
            fears[FEAR[d]] += w
        a, b = sum(wants.values()), sum(fears.values())
        parts.append({
            "id": k, "fear": c["fearShare"],
            "wants": [r(wants[w] / a) for w, _ in WANTS], "fears": [r(fears[f] / b) for f, _ in FEARS],
            "tilts": [psyche["tilts"][k][t] for t in TRAITS],
        })

    # what households of each fifth of incomes buy, by the income of one worker
    fifths = []
    for q in spending["byQuintile"]:
        share = q["pceBasisShares"]
        total = sum(share[k] for k in KINDS)
        fifths.append({"income~": round(q["incomeMean"] / (q["people"] * WORKERS)), "shares": [r(share[k] / total) for k in KINDS]})

    # poorer than the poorest fifth of the US: food and a roof take more of each dollar, as they do from fifth to fifth (Engel's law)
    xs, ys = [math.log10(q["income~"]) for q in fifths], [q["shares"][0] for q in fifths]
    mx, my = sum(xs) / 5, sum(ys) / 5
    engel = sum((x - mx) * (y - my) for x, y in zip(xs, ys)) / sum((x - mx) ** 2 for x in xs)

    pay, no_pay = (items["cooperation"]["repeatedNoFixedEnd"][k]["value"] / 100 for k in ("canPay", "cannotPay"))
    twin = items["personality"]["heritability"]
    by = {t: twin["byTraitMetaAnalysis"][t]["value"] / 100 for t in ("openness", "conscientiousness", "extraversion", "neuroticism")}

    out = {
        "note": "One person's day: money towards what they want, away from what they fear, and what stays. Keys ending in ~ are assumed.",
        "wants": [n for _, n in WANTS], "fears": [n for _, n in FEARS],
        "kinds": parts, "fifths": fifths, "necessitiesPerTenfold": r(engel),
        "mostNecessities~": 0.8, "needPerTenfold~": NEED_PER_TENFOLD, "fearPerAnxiety~": FEAR_PER_SD,
        "saving": {
            "percentile": [p[0] for p in history["points"]] + [99.5], "percent": [p[1] for p in history["points"]] + [r(100 * top["savingRate"], 1)],
            "perTrait": [psyche["savingRatePp"][t] for t in TRAITS],
            "ageFrom": [18, 25, 35, 45, 55, 65, 75], "perAge": psyche["lifeStageTilts"]["savingRatePp"],
        },
        # who gives back: some give even when it cannot pay, some only when they will meet again, the rest take
        "answers": {"generous": r(no_pay), "strict": r(pay - no_pay), "taking": r(1 - pay), "strangers": items["cooperation"]["averageRates"]["prisonersDilemma"]["value"] / 100, "slip~": 0.05, "forgive~": 0.34},
        "inherited": {"all": twin["allTraits"]["value"] / 100, "twins": twin["twinStudies"]["value"] / 100,
                      "ahead": by["conscientiousness"], "bold": r((by["openness"] + by["extraversion"]) / 2), "guard": by["neuroticism"]},
        "sources": {
            "spending": "BLS Consumer Expenditure Survey 2024 and BEA 2025, by fifth of incomes (economy/spending.json)",
            "motive": "Judged for each kind of spending (economy/spending.json: fearShare, desire, fear); tilts by trait from psyche.json",
            "saving": "BEA and BLS 2024, saving by fifth of incomes (economy/history.json: savingRateByPercentile); the richest hundredth from economy/circuit.json",
            "answers": items["cooperation"]["repeatedNoFixedEnd"]["canPay"]["source"],
            "strangers": items["cooperation"]["averageRates"]["prisonersDilemma"]["source"],
            "inherited": twin["twinStudies"]["source"],
        },
    }
    json.dump(out, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    print(f"{OUT}: {os.path.getsize(OUT)} bytes; necessities {engel:+.3f} per tenfold income")
    for q in fifths:
        fear = sum(s * p["fear"] for s, p in zip(q["shares"], parts))
        print(f"  a worker on {q['income~']:>7,}: fear {fear:.2f}, wants {1 - fear:.2f}")


if __name__ == "__main__":
    main()
