#!/usr/bin/env python3
"""One person in the river of value: research/chain/person.json + web-judged.json -> web.json (what the app draws).

What somebody keeps is set against three things that can be seen from outside: how much money passes through their hands (measured), how few others could do it
(Jev, who never saw the pay) and what their land makes for each person (measured). The fit over 42 kinds of work is the law behind the three handles in the
picture. It is a pattern, not a proof; how far it misses is told with it.

  python3 Tools/frontier/build_web.py [--from FILE] [--out FILE] [--print]
"""
import json, math, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
SRC = os.path.join(HERE, "research", "chain", "person.json"); JUDGED = os.path.join(HERE, "web-judged.json")
OUT = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier", "web.json")
FIRMS = "visa amazon-shop blackrock big-bank buyout-firm youtube google-search app-store nvidia tsmc asml saudi-oil dot-com lilly-slimming-drug health-insurer booking credit-rater".split()
STATES = "us-tariff income-tax suez-canal panama-canal hormuz".split()
RARE = ["anyone, after a few days", "many, after months of training", "few: years of study, or a licence", "a few thousand in the world", "nobody else today"]
# the pool of the mountain (chain.json) each river comes from, and where each centre of value lies in it: a plain lookup, made by hand
WORK_AT = dict(p.split(":") for p in """cashier:supermarkets pharmacist:drug-distributors house-agent:landlords surgeon:hospitals hospital-nurse:hospitals home-carer:doctors-nurses landlord:landlords
truck-driver:delivery ride-driver:roads meal-courier:restaurants garment-worker:clothes franchise-owner:restaurants visa:visa us-tariff:ports amazon-shop:amazon craft-seller:shops
financial-adviser:asset-managers airline-pilot:airlines blackrock:asset-managers big-bank:banks buyout-firm:asset-managers waiter:restaurants fast-food-worker:restaurants hairdresser:shops
childcare-worker:schools school-teacher:schools software-engineer:meta ai-lab-worker:anthropic it-worker-india:clouds phone-assembler:foxconn call-centre-agent:telecoms mobile-money-agent:telecoms
us-farmer:farmers cocoa-farmer:farmers author:writing-and-pictures musician:television video-maker-100k:google app-maker:apple sole-trader:shops big-firm-lawyer:banks basketball-player:television
store-manager:walmart giant-founder:amazon big-firm-boss:shops share-saver:asset-managers youtube:google google-search:google app-store:apple nvidia:nvidia tsmc:tsmc asml:asml
suez-canal:suez-canal hormuz:strait-of-hormuz saudi-oil:saudi-aramco dot-com:telecoms lilly-slimming-drug:eli-lilly health-insurer:health-insurers booking:restaurants credit-rater:banks
panama-canal:shipping farmer-india:farmers index-fund-worker:asset-managers""".split())  # a tax on income and a member of a parliament stand in no pool
CENTRE_AT = dict(p.split(":") for p in """ai-tools:ai-models cloud:clouds data-centres:data-centres electricians:grid chips:nvidia elder-care:doctors-nurses slimming-drugs:eli-lilly medicines:medicines
hospitals-nursing:hospitals mind-care:doctors-nurses pets:shops defence:arms-makers clean-power:sun-and-wind online-video:social-media online-adverts:google software:microsoft
cyber-security:clouds money-care:asset-managers online-shops:amazon eating-out:restaurants beauty:shops live-shows:television games:games betting:games home-repair:builders rent:landlords
tourism:airlines weddings:restaurants lessons:schools child-care:schools cashiers:supermarkets call-centres:telecoms bank-counters:banks print:writing-and-pictures cable-tv:television""".split())
# what goes on paying while its maker sleeps (judged): nobody has to be there
ASLEEP = "made-once capital money-lent business content rented-home".split()


def arg(name, other=None): return sys.argv[sys.argv.index(name) + 1] if name in sys.argv else other


def shares(v):
    a = [max(0.0, v[t]) for t in ("matter", "life", "mind")]; s = max(1e-6, sum(a))
    return [round(x / s, 3) for x in a]


def near(x, digits=3): return None if x is None else float(f"{x:.{digits}g}")


def lands():
    """What a land makes a year for each person, at its own prices (world.json); "world" is all of them together."""
    z = json.load(open(os.path.join(ROOT, "Assets", "Resources", "Data", "frontier", "world.json"), encoding="utf-8"))["zones"]
    people = {x["id"]: sum(x["ages"][-1] if isinstance(x["ages"][0], list) else x["ages"]) for x in z}
    out = {x["id"]: x["gdpPerPerson"] for x in z}
    out["world"] = near(sum(out[k] * people[k] for k in people) / sum(people.values()))
    return out


def law(rows, land):
    """log10(keeps) = a + river log10(flows) + rare others + land log10(what the land makes for each person). The miss is that of rows the fit has not seen (each left out once)."""
    y = np.log10([r["keeps"] for r in rows]); var = ((y - y.mean()) ** 2).sum()
    x = np.stack([np.ones(len(rows)), np.log10([r["flows"] for r in rows]), [r["rare"] for r in rows], np.log10([land[r["zone"]] for r in rows])], 1)
    fit = lambda k, c: np.linalg.lstsq(x[k][:, c], y[k], rcond=None)[0]
    every = np.ones(len(y), bool); whole = [0, 1, 2, 3]; b = fit(every, whole); e = y - x @ b
    unseen = np.array([y[i] - x[i] @ fit(np.arange(len(y)) != i, whole) for i in range(len(y))])
    sure = b / np.sqrt(np.diag((e @ e) / (len(y) - 4) * np.linalg.inv(x.T @ x)))
    explains = lambda c: round(float(1 - ((y - x[:, c] @ fit(every, c)) ** 2).sum() / var), 3)
    return {"a": round(float(b[0]), 4), "river": round(float(b[1]), 4), "rare": round(float(b[2]), 4), "land": round(float(b[3]), 4), "kinds": len(rows), "explains": explains(whole),
            "alone": {"river": explains([0, 1]), "rare": explains([0, 2]), "land": explains([0, 3])}, "miss": round(float(10 ** np.sqrt((unseen ** 2).mean())), 2), "sure": [round(float(v), 1) for v in sure[1:]],
            "tenTimesRiver": round(float(10 ** b[1]), 2), "oneStepRarer": round(float(10 ** b[2]), 2), "tenTimesLand": round(float(10 ** b[3]), 2)}


def main():
    d = json.load(open(arg("--from", SRC), encoding="utf-8")); judged = json.load(open(JUDGED, encoding="utf-8"))
    work = []
    for g in d["gates"]:
        j = judged["work/" + g["id"]]; kind = "firm" if g["id"] in FIRMS else "state" if g["id"] in STATES else "person"
        work.append({"id": g["id"], "who": g["who"], "kind": kind, "zone": g["zone"], "chain": g["chain"], "at": WORK_AT.get(g["id"]), "flows": near(g["flows"], 4), "flowIs": g["flowIs"], "keeps": near(g["keeps"], 4),
                     "share": None if not g.get("keeps") else near(g["keeps"] / g["flows"]), "gate": g["gate"], "rare": round(j["others"], 2), "machine": round(j["machine"], 2), "known": round(j["known"], 2),
                     "hours": g.get("hours"), "scale": g["scale"], "people": near(g.get("people")), "growth": g.get("growth"), "tiers": shares(j), "stock": bool(g.get("stock")), "source": g["source"], "url": g["url"], "basis": g["basis"]})
    people = [w for w in work if w["kind"] == "person" and w["flows"] and w["keeps"]]; land = lands(); l = law(people, land)
    for w in people: w["law"] = near(10 ** (l["a"] + l["river"] * math.log10(w["flows"]) + l["rare"] * w["rare"] + l["land"] * math.log10(land[w["zone"]])))
    outputs = []
    for o in d["outputs"]:
        j = judged["output/" + o["id"]]; p = o["pays"]
        outputs.append({k: o.get(k) for k in ("id", "name", "needs", "until", "untilIs", "fails", "failsIs", "grows", "growsHow", "reaches", "source", "url", "basis")} |
                       {"low": p["low"], "middle": p["middle"], "high": p["high"], "per": p["per"], "paysWhat": p["what"], "worth": o.get("worth"), "asleep": o["id"] in ASLEEP, "known": round(j["known"], 2), "tiers": shares(j)})
    centres = [{k: c.get(k) for k in ("id", "name", "chain", "zone", "trend", "usd", "usdIs", "growth", "growthIs", "pay", "payIs", "workers", "workersAre", "room", "roomIs", "nextShare", "next", "why", "source", "url")} |
               {"at": CENTRE_AT.get(c["id"]), "tiers": shares(judged["centre/" + c["id"]])} for c in d["centres"]]
    behind = [{k: b.get(k) for k in ("id", "cause", "explains", "share", "effect", "unit", "of", "source", "url")} | {"tiers": shares(judged["behind/" + b["id"]])} for b in d["behind"]]
    seen = {s["id"]: s for s in d["seen"]}; by = lambda i: [[x["name"], x["value"]] for x in seen[i]["by"]]
    fame = {"accounts": [[n, seen[i]["value"]] for n, i in ((1e3, "over-1k"), (1e4, "over-10k"), (1e5, "over-100k"), (1e6, "over-1m"), (1e7, "over-10m"))],
            "middle": by("middle-account"), "halfLifeMinutes": by("post-life"), "seesOnePost": by("who-sees-followers"), "strangers": by("who-sees-strangers"), "viewsPerPost": by("views-per-post"),
            "per1000Views": by("pay-per-1000-views"), "income": [[f, v[1]] for f, v in zip((5e3, 1e4, 5e4, 1e5, 5e5, 1e6), by("income-by-followers"))], "climb": by("climb"), "topicHours": by("topic-life"),
            "says": [{k: s.get(k) for k in ("id", "group", "text", "source", "url", "basis")} for s in d["seen"]]}
    pay = next(o for o in d["outputs"] if o["id"] == "hours")["pays"]
    web = {"asOf": d["asOf"], "law": l, "rareIs": RARE, "land": land, "landIs": "what a land makes in a year for each person, at its own prices", "goldFrom": pay["high"], "goldFromIs": "what one in ten people who work full time in the US earns or passes; beyond it, what stays is drawn as gold",
           "work": work, "outputs": outputs, "centres": centres, "behind": behind, "fame": fame, "notes": d["notes"]}
    out = arg("--out", OUT); json.dump(web, open(out, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":")); print(out, os.path.getsize(out) // 1024, "KB")
    print(l)
    if "--print" in sys.argv:
        for w in sorted(people, key=lambda w: w["keeps"] / w["law"]): print(f"{w['who'][:46]:<46} river ${w['flows']:>14,.0f} keeps ${w['keeps']:>13,.0f} of $100: {100 * w['share']:5.1f} rare {w['rare']:.1f} law ${w['law']:>13,.0f} x{w['keeps'] / w['law']:.2f}")


if __name__ == "__main__": main()
