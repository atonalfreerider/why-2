#!/usr/bin/env python3
"""One person in the river: the words of each kind of work -> person-work.json (read by PersonNet.cs beside web.json).

web.json knows what runs past, what stays and what else someone can put out; moats.json what keeps others from doing it as well (build_moats.py). This adds
what is in neither: how each kind is called, who pays, whom of the map it may stand for, and which of the outputs is its own work. How the sales of large
firms really changed (SEC filings) comes along for whoever lives from owning a slice of one.

  python3 Tools/frontier/build_work.py [LAWS.json]      from a file given the firms are copied to research/chain/firms-large.json first
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE)); DATA = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier")
KEPT = os.path.join(HERE, "research", "chain", "firms-large.json"); WEB = os.path.join(DATA, "web.json"); OUT = os.path.join(DATA, "person-work.json")

# title | who pays | many of them | which people of the map it may stand for
WORDS = """cashier|A cashier|a customer|customers|serving
pharmacist|A pharmacist|a customer|customers|knowing
house-agent|A house agent|a home buyer|home buyers|serving
surgeon|A surgeon|a patient|patients|knowing
hospital-nurse|A nurse|a patient|patients|knowing
home-carer|A home carer|an old person|old people|serving
landlord|A landlord of one house|a tenant|tenants|
truck-driver|A truck driver|a shop|shops|serving
ride-driver|A ride app driver|a passenger|passengers|serving
meal-courier|A meal courier|a guest|guests|serving
garment-worker|A sewing worker in Bangladesh|a buyer|buyers|making
franchise-owner|The owner of one McDonald's|a guest|guests|serving
craft-seller|A craft seller|a buyer|buyers|making
financial-adviser|A money adviser|a saver|savers|knowing
airline-pilot|An airline pilot|a passenger|passengers|knowing
waiter|A waiter|a guest|guests|serving
fast-food-worker|A fast food worker|a guest|guests|serving
hairdresser|A hairdresser|a customer|customers|serving
childcare-worker|A child care worker|a small child|small children|serving
school-teacher|A school teacher|a pupil|pupils|knowing
software-engineer|A software engineer|a user|users|knowing
ai-lab-worker|An AI lab worker|a user|users|knowing
it-worker-india|A software worker in India|a firm|firms|knowing
phone-assembler|A phone assembler in China|a buyer|buyers|making
call-centre-agent|A call centre worker|a caller|callers|serving
mobile-money-agent|A mobile money agent in Kenya|a sender|senders|serving
us-farmer|A farmer in the US|someone who eats|people who eat|farming
cocoa-farmer|A cocoa farmer in Ivory Coast|someone who eats|people who eat|farming
farmer-india|A farmer in India|someone who eats|people who eat|farming
author|A writer of books|a reader|readers|knowing
musician|A musician|a listener|listeners|knowing
video-maker-100k|A video maker with 100,000 followers|a viewer|viewers|knowing
app-maker|An app maker|a user|users|knowing
sole-trader|Someone who works for themselves|a customer|customers|making
big-firm-lawyer|A lawyer at a top firm|a client|clients|knowing
basketball-player|A basketball player|a fan|fans|
store-manager|The manager of a big store|a customer|customers|serving
giant-founder|A founder who still owns 8% of a giant firm|a customer|customers|
big-firm-boss|The boss of a giant firm|a customer|customers|
share-saver|A saver with $100,000|a firm|firms|
member-of-congress|A member of Congress|a taxpayer|taxpayers|
index-fund-worker|An index fund worker|a saver|savers|knowing"""
# as they are called beside their light in the field of all kinds of work
SHORT = ("cashier:Cashier|fast-food-worker:Fast food worker|meal-courier:Meal courier|waiter:Waiter|mobile-money-agent:Mobile money agent, Kenya|"
         "phone-assembler:Phone assembler, China|share-saver:Saver with $100,000|landlord:Landlord of one house|craft-seller:Craft seller|"
         "call-centre-agent:Call centre worker|ride-driver:Ride app driver|sole-trader:Self-employed|farmer-india:Farmer, India|"
         "childcare-worker:Child care worker|home-carer:Home carer|garment-worker:Sewing worker, Bangladesh|cocoa-farmer:Cocoa farmer, Ivory Coast|"
         "us-farmer:Farmer, US|app-maker:App maker|it-worker-india:Software worker, India|truck-driver:Truck driver|store-manager:Manager of a big store|"
         "house-agent:House agent|video-maker-100k:Video maker, 100,000 followers|hairdresser:Hairdresser|financial-adviser:Money adviser|"
         "school-teacher:School teacher|franchise-owner:Owner of one McDonald's|hospital-nurse:Nurse|author:Writer of books|musician:Musician|"
         "pharmacist:Pharmacist|software-engineer:Software engineer|big-firm-lawyer:Lawyer, top firm|index-fund-worker:Index fund worker|surgeon:Surgeon|"
         "airline-pilot:Airline pilot|member-of-congress:Member of Congress|ai-lab-worker:AI lab worker|basketball-player:Basketball player|"
         "big-firm-boss:Boss of a giant firm|giant-founder:Founder|booking:Booking|youtube:YouTube|amazon-shop:Amazon's shop|google-search:Google search|"
         "credit-rater:Moody's|big-bank:JPMorgan|buyout-firm:Blackstone|visa:Visa|health-insurer:UnitedHealth|blackrock:BlackRock|nvidia:NVIDIA|"
         "app-store:App Store|saudi-oil:Saudi oil|dot-com:Keeper of .com|lilly-slimming-drug:Slimming drug|tsmc:TSMC|asml:ASML|us-tariff:US tariff|"
         "income-tax:US income tax|suez-canal:Suez Canal|hormuz:Strait of Hormuz|panama-canal:Panama Canal")
# the output that is their own work; all others sell hours
FIRST = {k: o for o, ks in dict(craft="craft-seller hairdresser sole-trader us-farmer cocoa-farmer farmer-india", business="franchise-owner mobile-money-agent financial-adviser",
                                **{"made-once": "author musician app-maker", "content": "video-maker-100k", "rented-home": "landlord", "capital": "share-saver", "founder-share": "giant-founder"}).items() for k in ks.split()}
SHIFTS = "cashier pharmacist surgeon hospital-nurse home-carer airline-pilot waiter fast-food-worker phone-assembler call-centre-agent garment-worker store-manager".split()
FARMS = "us-farmer cocoa-farmer farmer-india".split()
OWN = {"giant-founder": "Their slice of the firm", "franchise-owner": "The restaurant", "mobile-money-agent": "The stall"}
# sources said again without guessing whether somebody is a man or a woman
SOURCES = {"giant-founder": "Amazon annual report 2025; Revenue Memo on the share report of November 2026"}
# of a hundred parts of the firm, how many somebody owns; the same number stands in the title and in build_companies.py
PARTS = {"giant-founder": 8}
# the outputs as they are called beside their light
NAMES = {"hours": "Work", "craft": "A craft", "made-once": "Made once, sold often", "capital": "Savings", "money-lent": "Savings lent", "business": "A firm", "founder-share": "A slice of a young firm",
         "teaching": "Teaching", "kin-care": "A child", "content": "Posts", "good-name": "A good name", "votes-and-time": "A vote, an evening", "own-learning": "Learning", "rented-home": "A rented home"}


def main():
    if len(sys.argv) > 1:
        laws = json.load(open(sys.argv[1], encoding="utf-8"))
        rows = [r for r in laws["bases"]["firms"]["recent"]["rows"] if r["size"] == "over50"]
        kept = {"asOf": laws["asOf"], "firms": rows, "firmsFrom": "every US firm with yearly figures at the SEC, 2010 to 2025, over $50bn of sales a year: how their sales changed after rising prices"}
        json.dump(kept, open(KEPT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    kept = json.load(open(KEPT, encoding="utf-8")); web = json.load(open(WEB, encoding="utf-8"))
    known = {w["id"] for w in web["work"]}; words = {}; short = dict(q.split(":") for q in SHORT.split("|"))
    for line in WORDS.split("\n"):
        id, title, payer, many, stands = line.split("|"); words[id] = (title, payer, many, stands)
    out = []
    for w in web["work"]:
        id = w["id"]; r = {"id": id}
        r["short"] = short.get(id, w["who"])
        if id in words:
            title, payer, many, stands = words[id]; first = FIRST.get(id, "hours")
            r.update(title=title, payer=payer, many=many, stands=stands, first=first, called=OWN.get(id) or ("The harvest" if id in FARMS else "Shifts" if id in SHIFTS else NAMES[first]))
        if id in SOURCES: r["source"] = SOURCES[id]
        if id in PARTS: r["parts"] = PARTS[id]
        out.append(r)
    missing = [w["id"] for w in web["work"] if w["kind"] == "person" and w["id"] not in words]; extra = [k for k in words if k not in known]
    if missing or extra: raise SystemExit(f"no words for {missing}, words for nobody {extra}")
    big = {str(r["years"]): r["times"] for r in kept["firms"]}
    json.dump({"asOf": kept["asOf"], "work": out, "names": NAMES, "firms": {"what": kept["firmsFrom"], "shares": [5, 10, 25, 50, 75, 90, 95], "times": big}}, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    print(OUT, os.path.getsize(OUT) // 1024, "KB,", len(out), "kinds,", sum("title" in r for r in out), "of them people")


if __name__ == "__main__": main()
