#!/usr/bin/env python3
"""Which of the clock's three tiers the work behind a thing belongs to: matter, life, mind. For every company on the map, every kind of
work, every kind of goods, everything households buy and everything a state pays for. The three questions are those of build_chain.py, so a
company has one colour on the map and in the network of causes. Jev judges (one question per tier, each on its own); the shares are computed here.

  python3 Tools/frontier/judge_tiers.py            judges what is not judged yet, writes Tools/frontier/tiers-judged.json
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [HERE, os.path.join(ROOT, "Tools")]
from build_chain import TIERS
import jev
OUT = os.path.join(HERE, "tiers-judged.json")

# the work behind it, in words a person would judge by
WORK = {
    "A": ("farming, forestry, fishing", "grow crops, raise animals, cut timber, catch fish"),
    "B": ("mining and drilling", "dig coal and ores, pump oil and gas"),
    "C": ("factories", "make everything from steel and cars to clothes, food and chips"),
    "D": ("electricity and gas supply", "run power plants, grids and gas networks"),
    "E": ("water and waste", "supply water, take away waste, clean up"),
    "F": ("building", "build houses, roads and plants"),
    "G": ("shops and wholesale", "sell and store goods, repair cars"),
    "H": ("transport and storage", "drive trucks, buses and trains, sail ships, fly planes, carry parcels"),
    "I": ("hotels and restaurants", "cook, serve food and drink, keep rooms"),
    "J": ("information and communication", "write software, publish, broadcast, run telephone networks"),
    "K": ("finance and insurance", "lend, insure, manage money"),
    "L": ("real estate", "let, sell and manage homes and offices"),
    "M": ("professions, science and engineering", "advise, design, research, do law and accounts"),
    "N": ("office help, cleaning, guarding, travel agencies", "clean offices, guard doors, answer calls, hire out workers"),
    "O": ("government and defence", "govern, police, defend, collect taxes, pay pensions"),
    "P": ("teaching", "teach children, students and adults"),
    "Q": ("health and care", "treat the sick, care for the old and for children"),
    "R": ("arts, sport and play", "perform, play, run museums, gyms and games"),
    "S": ("personal services and clubs", "cut hair, wash clothes, repair things, run churches and clubs"),
    "T": ("work in other people's homes", "cook, clean and care in private homes"),
    "U": ("embassies and world bodies", "represent countries, run international organisations"),
}
GOODS = {
    "fuels": ("oil, gas and coal", "drill, dig and ship fuel"),
    "ores": ("ores and metals", "mine ore, smelt and roll metal"),
    "food": ("food and farm goods", "grow, catch and pack food"),
    "medicine": ("medicine", "find, test and make medicines"),
    "machines": ("machines, cars and planes", "design and build machines, cars and planes"),
    "chips": ("chips, computers and phones", "design and make chips, computers and phones"),
    "other-goods": ("other factory goods", "make clothes, furniture, plastics, paper, toys, chemicals"),
    "mind": ("services: software, finance, advice, licences", "write software, lend, advise, license ideas"),
    "travel": ("travel and transport", "carry people and freight by ship, plane, train and road"),
}
HOUSEHOLDS = {
    "food": ("food and drink at home", "grow, make and sell food and drink"),
    "home": ("a roof, its power and water, furniture", "build, let and heat homes, bring power and water, make furniture"),
    "health": ("health", "treat the sick, make and sell medicine"),
    "transport": ("getting about", "make cars and fuel, run buses, trains and planes"),
    "clothes": ("clothes", "make and sell clothes and shoes"),
    "communication": ("phone and internet", "run phone networks and the internet"),
    "education": ("learning", "teach"),
    "fun": ("fun, culture, eating out, hotels", "cook, serve, perform, film, run hotels and games"),
    "money": ("insurance and finance", "insure, lend, keep accounts"),
    "other": ("care and the rest", "care for children and the old, cut hair, help in daily life"),
}


def items():
    out = {}
    for k, (name, does) in WORK.items(): out["work/" + k] = {"name": "people who work in " + name, "is_a": "kind of work", "does": does}
    for k, (name, does) in GOODS.items(): out["goods/" + k] = {"name": "the makers of " + name, "is_a": "trade", "does": does}
    for k, (name, does) in HOUSEHOLDS.items(): out["household/" + k] = {"name": "everyone paid when a household buys: " + name, "is_a": "trade", "does": does}
    rivers = os.path.join(HERE, "research", "state-spending.json")
    seen = {}
    if os.path.exists(rivers):
        d = json.load(open(rivers, encoding="utf-8"))
        for z in d.get("zones", []):
            for k in z.get("shares", {}): seen[k] = 1
    for k in seen: out["state/" + str(k)] = {"name": "everyone paid when a state spends on: " + STATE.get(k, (str(k).replace("-", " "), ""))[0], "is_a": "public spending", "does": STATE.get(k, ("", ""))[1]}
    for c in json.load(open(os.path.join(ROOT, "Assets/Resources/Data/frontier/companies.json"), encoding="utf-8"))["companies"]:
        out["company/" + c["id"]] = {"name": c["name"], "is_a": "company", "does": c["sells"], "part_of": c["industry"]}
    return out


STATE = {
    "general_services": ("running the government", "make laws, run offices, collect taxes, keep relations with other states"),
    "debt_interest": ("interest on its debt", "lend money to the state"),
    "defence": ("defence", "serve as soldiers, build weapons, ships and planes"),
    "order_safety": ("police, courts, prisons, fire", "police streets, judge cases, guard prisons, put out fires"),
    "economic_affairs": ("roads, energy, farming and industry", "build roads and railways, support farms, energy and industry"),
    "environment": ("waste, water and nature", "take away waste, clean water, keep nature"),
    "housing_community": ("homes and water supply", "build homes, bring water, light streets"),
    "health": ("health", "run hospitals, treat the sick, supply medicine"),
    "recreation_culture_religion": ("culture, sport and worship", "run museums, broadcasters, sports grounds"),
    "education": ("schools and universities", "teach children, students and adults"),
    "social_protection": ("pensions and help for families, the sick and the jobless", "care for the old, the sick and children, pay pensions"),
}


def main():
    done = json.load(open(OUT, encoding="utf-8")) if os.path.exists(OUT) else {}
    chain = {k.split(" | ")[0]: v for k, v in json.load(open(os.path.join(HERE, "chain-judged.json"), encoding="utf-8")).items()}
    todo = {}
    for k, actor in items().items():
        same = chain.get(actor["name"]) if k.startswith("company/") else None
        if same: done[k] = dict(same, of="chain")
        elif k not in done or done[k].get("of") == "chain": todo[k] = actor
    failed = []
    if todo:
        if not jev.available(): sys.exit("no Jev credential: live judgments are not available")

        def one(item):
            k, actor = item
            a = jev.call({"actor": {f: v for f, v in actor.items() if v}}, {t: {"type": "score", "instructions": q, "criteria": c} for t, (q, c) in TIERS.items()})["answers"]
            return k, {t: round(float(a[t]["score"]), 4) for t in TIERS}
        for k, v in jev.ask_each(one, todo.items(), 8, lambda t: t[0], failed):
            done[k] = v
            jev.save(OUT, done, indent=0, ensure_ascii=False, sort_keys=True)
    jev.save(OUT, done, indent=0, ensure_ascii=False, sort_keys=True)
    jev.stop_if_failed(failed, len(todo), OUT)
    print(len(todo), "judged now,", len(done), "in all")


def shares(v):
    """matter, life, mind as shares of one."""
    a = [max(0.0, v[t]) for t in ("matter", "life", "mind")]
    s = max(1e-6, sum(a))
    return [round(x / s, 3) for x in a]


if __name__ == "__main__": main()
