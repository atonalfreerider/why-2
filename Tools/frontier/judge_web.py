#!/usr/bin/env python3
"""Judgments behind the picture of one person (research/chain/person.json). Jev sees who somebody is and what they do, never what they earn, so what they
keep can be set against judgments that did not know it. One plain question at a time; every sum is made in code (build_web.py).

  python3 Tools/frontier/judge_web.py [FILE]     judges what is not judged yet, writes Tools/frontier/web-judged.json
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [HERE, os.path.join(ROOT, "Tools")]
from zones import NAMES
OUT = os.path.join(HERE, "web-judged.json")

OTHERS = ["Almost any adult could do it after being shown for a few days", "Many people could do it after some months of training",
          "Only people with years of study, a licence or long practice could do it", "Only a few thousand people, or a few firms, in the whole world could do it",
          "Nobody else could do it today: to build another would take many years"]
GATE = {
    "others": {"type": "score", "instructions": "How many others could take over what `gate` does and do it about as well?", "criteria": OTHERS},
    "choice": {"type": "noul", "instructions": "Can those who pay `gate` easily turn to many others nearby who offer the same?",
               "criteria": {"true": "Many others offer the same thing for a similar price", "false": "There is hardly anyone else they could turn to"}},
    "self": {"type": "noul", "instructions": "Could those who pay `gate` do the job themselves without much trouble?",
             "criteria": {"true": "They could do it themselves in a few hours", "false": "They lack the skill, the machine, the place or the right to do it"}},
    "machine": {"type": "noul", "instructions": "Could a machine or a computer program that exists today do most of what `gate` does?",
                "criteria": {"true": "Machines or programs already do this job in many places", "false": "No machine or program does this job yet"}},
}
KNOWN = {"type": "score", "instructions": "How far does the name of someone who does `thing` usually travel because of it?",
         "criteria": ["Only family, friends and the people they work with know their name", "People in their town or in their trade know their name",
                      "Strangers across their country know their name", "Strangers around the world know their name"]}
TIERS = {
    "matter": ("How much of what `thing` deals with is dead matter: metal, stone, fuel, machines, buildings, vehicles, power?",
               ["Nothing it deals with is matter", "A little of it is matter", "About half of it is matter", "Most of it is matter", "It deals with matter and nothing else"]),
    "life": ("How much of what `thing` deals with is living: bodies, health, food, plants, animals, children, the old?",
             ["Nothing it deals with is living", "A little of it is living", "About half of it is living", "Most of it is living", "It deals with living things and nothing else"]),
    "mind": ("How much of what `thing` deals with is made of thought: words, numbers, programs, money, pictures, rules, knowledge?",
             ["Nothing it deals with is thought", "A little of it is thought", "About half of it is thought", "Most of it is thought", "It deals with thought and nothing else"]),
}


# what is done there, in words a person would judge by: only the colour is asked with them
DOES = {
    "work/cashier": "scans goods, takes money, packs bags", "work/pharmacist": "checks prescriptions, hands out medicines, advises the sick",
    "work/house-agent": "shows houses, bargains over prices, writes contracts", "work/surgeon": "cuts and repairs bodies",
    "work/hospital-nurse": "cares for the sick, gives medicine, watches over patients", "work/home-carer": "washes, feeds and dresses old people",
    "work/landlord": "lets a house, repairs it, collects the rent", "work/truck-driver": "drives a truck full of goods", "work/ride-driver": "drives people through the city",
    "work/meal-courier": "carries meals by car or bicycle", "work/garment-worker": "sews clothes at a machine", "work/franchise-owner": "runs a restaurant, buys food, hires cooks",
    "work/visa": "moves payments between banks", "work/us-tariff": "a charge on goods that cross the border", "work/income-tax": "takes a part of what people earn",
    "work/amazon-shop": "stores and sends goods, runs a web shop", "work/craft-seller": "makes things by hand and sells them", "work/financial-adviser": "tells people how to invest",
    "work/airline-pilot": "flies a plane full of people", "work/blackrock": "buys shares and loans with the savings of others", "work/big-bank": "keeps, lends and moves money",
    "work/buyout-firm": "buys firms and buildings with the savings of others", "work/waiter": "carries food and drink to the tables", "work/fast-food-worker": "cooks and hands out meals",
    "work/hairdresser": "washes, cuts and colours hair", "work/childcare-worker": "minds, feeds and plays with small children", "work/school-teacher": "teaches children to read, write and count",
    "work/software-engineer": "writes programs", "work/ai-lab-worker": "trains machines that think", "work/it-worker-india": "writes and looks after programs for firms abroad",
    "work/phone-assembler": "screws phones together", "work/call-centre-agent": "answers questions on the phone", "work/mobile-money-agent": "changes cash into money on the phone and back",
    "work/us-farmer": "grows corn and soy, raises animals", "work/cocoa-farmer": "grows and dries cocoa beans", "work/author": "writes books", "work/musician": "writes and records songs",
    "work/video-maker-100k": "films, cuts and posts videos", "work/app-maker": "writes a program and sells it", "work/sole-trader": "sells repairs, advice, rides or cleaning, alone",
    "work/big-firm-lawyer": "writes contracts for large firms", "work/basketball-player": "runs, jumps and throws a ball before a crowd", "work/store-manager": "runs a shop: goods, shelves, staff",
    "work/giant-founder": "owns a part of a firm that sends goods and rents out computers", "work/big-firm-boss": "decides for a firm with tens of thousands of workers",
    "work/share-saver": "owns small parts of many firms", "work/member-of-congress": "makes laws, decides what the state pays for", "work/youtube": "shows videos and adverts",
    "work/google-search": "finds web pages, shows adverts", "work/app-store": "sells programs for phones", "work/nvidia": "designs chips for machines that think", "work/tsmc": "makes chips in factories",
    "work/asml": "builds machines that print chips", "work/suez-canal": "lets ships through", "work/hormuz": "lets oil ships through", "work/saudi-oil": "pumps oil out of the ground",
    "work/dot-com": "keeps the list of .com names", "work/lilly-slimming-drug": "makes a medicine that takes away hunger", "work/health-insurer": "collects monthly fees, pays doctors and hospitals",
    "work/booking": "sells nights in hotels on a web page", "work/credit-rater": "marks how safe a debt is", "work/panama-canal": "lets ships through", "work/farmer-india": "grows rice and wheat, keeps a cow",
    "work/index-fund-worker": "looks after the savings of others by computer",
    "centre/ai-tools": "programs that write, answer and draw", "centre/cloud": "halls of computers, rented out by the hour", "centre/data-centres": "raise halls, lay cables, cool machines",
    "centre/electricians": "lay cables, connect machines and houses", "centre/chips": "design and make chips", "centre/elder-care": "wash, feed and dress old people", "centre/slimming-drugs": "medicines that take away hunger",
    "centre/medicines": "medicines for the sick", "centre/hospitals-nursing": "treat and nurse the sick", "centre/mind-care": "talk with people who suffer", "centre/clean-power": "build solar fields, wind mills and batteries",
    "centre/home-repair": "mend roofs, pipes, walls and kitchens", "centre/defence": "soldiers, weapons, ships and planes", "centre/software": "write and rent out programs",
    "centre/cyber-security": "programs and people that keep thieves out of computers", "centre/online-adverts": "sell the attention of people on web pages", "centre/online-video": "films and clips to watch on a screen",
    "centre/games": "games to play on phones and computers", "centre/live-shows": "concerts and sport before a crowd", "centre/online-shops": "sell goods on web pages and send them", "centre/eating-out": "cook and serve food and drink",
    "centre/tourism": "hotels, flights, beaches, guides", "centre/pets": "food, vets and toys for cats and dogs", "centre/beauty": "care for hair, skin and nails", "centre/betting": "bets on games and sport",
    "centre/money-care": "tell people how to save and invest", "centre/rent": "let homes and offices", "centre/weddings": "food, dresses, halls, photographs for one day", "centre/funerals": "coffins, graves, farewells",
    "centre/lessons": "teach grown-ups and children, alone or in small groups", "centre/child-care": "mind, feed and play with small children", "centre/cashiers": "scan goods, take money, pack bags",
    "centre/call-centres": "answer questions on the phone", "centre/bank-counters": "take in and pay out money", "centre/print": "print books, papers, boxes and labels", "centre/cable-tv": "send films and news through a cable",
    "behind/country-of-birth": "its land, its roads and power, its laws, its peace", "behind/parents-income": "food, a home, a good street, help with school", "behind/inheritance": "houses, shares and money from the dead",
}


def noul(a):
    for k in ("noul", "probability", "value", "score"):
        if isinstance(a.get(k), (int, float)): return float(a[k])
    raise KeyError(str(a)[:200])


def things(d):
    """Everything in the picture that needs a colour: id, what Jev is told about it, whether it can make a name known."""
    for g in d["gates"]: yield "work/" + g["id"], {"name": g["who"], "money_in_it": g["flowIs"]}, True
    for o in d["outputs"]: yield "output/" + o["id"], {"name": o["name"], "needs": o["needs"]}, True
    for c in d["centres"]: yield "centre/" + c["id"], {"name": c["name"], "is_a": "kind of business"}, False
    for b in d["behind"]: yield "behind/" + b["id"], {"name": b["cause"], "is_a": "something that shapes what a person will earn"}, False


def main():
    src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "research", "chain", "person.json")
    d = json.load(open(src, encoding="utf-8"))
    done = json.load(open(OUT, encoding="utf-8")) if os.path.exists(OUT) else {}
    todo = []
    for k, thing, known in things(d):
        have = done.get(k, {})
        ask = {t: {"type": "score", "instructions": q, "criteria": c} for t, (q, c) in TIERS.items() if t not in have}
        if ask: todo.append((k, {"thing": {"name": thing["name"], "does": DOES[k]} if k in DOES else thing}, ask))
        if known and "known" not in have: todo.append((k, {"thing": thing}, {"known": KNOWN}))
    for g in d["gates"]:
        k = "work/" + g["id"]
        ask = {q: v for q, v in GATE.items() if q not in done.get(k, {})}
        if ask: todo.append((k, {"gate": {"who": g["who"], "where": NAMES.get(g["zone"], "the world")}}, ask))
    if todo:
        import jev
        if not jev.available(): sys.exit("no Jev credential: live judgments are not available")

        def one(t):
            k, state, ask = t; a = jev.call(state, ask)["answers"]
            return k, {q: round(float(a[q]["score"]) if v["type"] == "score" else noul(a[q]), 3) for q, v in ask.items()}
        failed = []
        def save(): jev.save(OUT, done, indent=0, ensure_ascii=False, sort_keys=True)
        for k, v in jev.ask_each(one, todo, 8, lambda t: f"{t[0]} ({', '.join(t[2])})", failed): done.setdefault(k, {}).update(v); save()
        save()
        jev.stop_if_failed(failed, len(todo), OUT)
    print(len(todo), "asked now,", len(done), "things in all")


if __name__ == "__main__": main()
