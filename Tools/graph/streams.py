"""What swarms of agents buy, from whom, and where the stream gets narrow.

A swarm wants five things and fears five (players.py). Whatever it cannot make itself it has to get from others: that is a stream.
Each stream runs from the wants and fears that push it, through a throat (the few who can supply it), to those who supply it.
Fifteen streams, drawn up on 30 December 2026 from 75 sellers, 46 open needs and 58 throats of the past, each read again by a
second reader (data/streams-raw.json holds the rows used here with their sources).

Three numbers of each stream are judged, not measured, and are shown with "≈":
    few     how few can supply it: 0 anybody, 1 one alone. The narrower, the smaller the neck in the picture.
    open    how badly the need is met today: 0 well, 1 not at all.
    giant   how likely it is that a large platform gives it away within two years.
room = few x open x (1 - giant): what is left for a small seller in the throat. It sets the glow of the ring.

    python3 Tools/graph/streams.py raw DIR   takes the rows used here out of the research packages into data/streams-raw.json
    python3 Tools/graph/streams.py           prints the streams by the room they leave
"""
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
RAW = HERE / "data/streams-raw.json"

# id: name, what a swarm gets, pushed by {want or fear: share}, few, open, giant, who stands there today (sellers), needs it answers,
#     throats of the past that held the same kind of place, rules at work in the throat {rule: why (at most nine words)}
STREAMS = {
    "facts": {
        "name": "Facts and search", "says": "Pages, papers and answers from the open web.",
        "push": {"truth": 0.7, "poisoned": 0.2, "run-out": 0.1}, "few": 0.35, "open": 0.35, "giant": 0.9,
        "sellers": ["exa", "parallel", "tavily", "firecrawl", "search1api"], "needs": ["small-language-facts", "readable-catalogue"],
        "past": ["stackoverflow", "chegg"], "rules": {"entry-cuts-toll": "Each new search service cuts the price.", "scaling-laws": "Bigger models know more by themselves."}},
    "fresh": {
        "name": "Fresh data", "says": "What changed today, and what it was before: prices, stock, posts, weather.",
        "push": {"truth": 0.6, "poisoned": 0.4}, "few": 0.45, "open": 0.6, "giant": 0.6,
        "sellers": ["soldcomps", "xquik", "finds", "wikimedia-ent", "contextbolt"], "needs": ["fresh-local-facts", "live-price-stock"],
        "past": ["darksky", "camel", "exchangerate"], "rules": {"two-sellers-cost": "Two who sell the same end at cost.", "signal-detection": "Old facts look just like new ones."}},
    "private": {
        "name": "Data nobody else has", "says": "Records, work and knowledge that are not on the open web.",
        "push": {"truth": 0.8, "budget": 0.2}, "few": 0.85, "open": 0.5, "giant": 0.55,
        "sellers": ["datavendor", "aidata-broker", "cloudflare-ppu", "tollbit", "getlead"], "needs": ["real-world-traces", "publisher-paid", "merchant-data-terms"],
        "past": ["carfax", "domaintools", "pushshift"], "rules": {"hidden-knowledge": "It cannot be judged before it is bought.", "critical-middleman": "There is no second copy to go to."}},
    "compute": {
        "name": "Chips and models", "says": "Thinking by the token and machines by the second.",
        "push": {"budget": 0.6, "run-out": 0.3, "cut-off": 0.1}, "few": 0.5, "open": 0.3, "giant": 0.85,
        "sellers": ["openrouter", "e2b", "modal", "daytona"], "needs": ["uptime-fallback", "cost-explain", "spend-limit"],
        "past": [], "rules": {"power-queue": "Chips and power take years to build.", "rebound": "Cheaper thinking is used up by more."}},
    "memory": {
        "name": "Memory", "says": "What was learnt yesterday, at hand today.",
        "push": {"run-again": 0.6, "run-out": 0.4}, "few": 0.15, "open": 0.3, "giant": 0.95,
        "sellers": ["mem0", "zep", "supermemory"], "needs": ["memory"],
        "past": ["pinboard"], "rules": {"entry-cuts-toll": "Any swarm can keep its own files."}},
    "tools": {
        "name": "Tools and actions", "says": "A browser, a mailbox, a key to other programs.",
        "push": {"let-in": 0.7, "budget": 0.3}, "few": 0.2, "open": 0.4, "giant": 0.75,
        "sellers": ["conductor", "posteverywhere", "opentweet", "browserbase", "agentmail", "composio"], "needs": ["integration", "agent-ready-api"],
        "past": ["tweetbot", "apollo"], "rules": {"margin-fade": "High profit calls rivals.", "choke-point": "The platform behind the tool can close it."}},
    "access": {
        "name": "Being let in", "says": "Proof of who it is, so that a gate opens.",
        "push": {"cut-off": 0.6, "let-in": 0.4}, "few": 0.65, "open": 0.55, "giant": 0.75,
        "sellers": ["webbotauth", "skyfire", "agentkit", "anchor"], "needs": ["legit-access", "agent-identity", "shop-access-right", "sms-phone-verify"],
        "past": ["ssl", "duns", "lei"], "rules": {"one-for-all": "A pass is worth something where all accept it.", "choke-point": "One gate can shut it out."}},
    "payment": {
        "name": "Paying", "says": "A way to pay a cent, or a hundred dollars, without a person.",
        "push": {"budget": 0.6, "mandate": 0.4}, "few": 0.75, "open": 0.3, "giant": 0.95,
        "sellers": ["cdp-facilitator", "nevermined", "payman"], "needs": ["agent-pay-small", "sell-to-agents"],
        "past": ["visa", "escrow"], "rules": {"two-sided-price": "Buyers come for sellers and sellers for buyers.", "one-for-all": "Everybody wants one way to pay."}},
    "checking": {
        "name": "Checking and tests", "says": "Somebody else who looks whether the work is right.",
        "push": {"poisoned": 0.4, "truth": 0.4, "thrown-away": 0.2}, "few": 0.45, "open": 0.6, "giant": 0.45,
        "sellers": ["1lookup", "braintrust", "langsmith", "billionverify"], "needs": ["accept-work", "eval-tasks-niche", "domain-experts-check", "fake-offer-check", "tool-vetting"],
        "past": ["ul", "dnv", "virustotal"], "rules": {"many-judges": "A second view helps if it differs.", "pay-the-checker": "Who pays the checker bends the check."}},
    "reputation": {
        "name": "Who can be trusted", "says": "A record of who delivered and who cheated.",
        "push": {"poisoned": 0.5, "truth": 0.3, "mandate": 0.2}, "few": 0.8, "open": 0.8, "giant": 0.5,
        "sellers": ["trustgate", "blindoracle"], "needs": ["seller-reputation"],
        "past": ["carfax", "moodys", "hibp", "lloyds-register"], "rules": {"reputation": "Those who will meet again behave.", "good-name-premium": "A record that grew cannot be copied."}},
    "guarantee": {
        "name": "A guarantee", "says": "Somebody who pays, or mends it, when it goes wrong.",
        "push": {"switched-off": 0.7, "mandate": 0.3}, "few": 0.8, "open": 0.7, "giant": 0.45,
        "sellers": ["aiuc", "armilla", "klaimee"], "needs": ["insurance-cover", "assurance-evidence", "undo-recover"],
        "past": ["reinsurance", "title"], "rules": {"pay-for-certainty": "People pay to be rid of a rare loss.", "bet-a-fraction": "Cover only what one can lose."}},
    "hands": {
        "name": "Hands, eyes and a voice", "says": "A person who goes there, looks, calls or carries.",
        "push": {"let-in": 0.5, "truth": 0.5}, "few": 0.35, "open": 0.65, "giant": 0.25,
        "sellers": ["rentahuman", "humanpages", "askexpert"], "needs": ["physical-presence", "phone-call-errand"],
        "past": ["craigslist", "chrobinson"], "rules": {"gravity-trade": "Whoever is near gets there first.", "task-automation": "Machines take what needs no body."}},
    "signature": {
        "name": "A person who answers for it", "says": "A signature, an approval, a name the law accepts.",
        "push": {"mandate": 0.7, "switched-off": 0.3}, "few": 0.6, "open": 0.6, "giant": 0.4,
        "sellers": ["proof"], "needs": ["human-signer", "human-approval", "delegation-chain"],
        "past": ["notary"], "rules": {"agent-owner": "Somebody has to stand behind the one who acts.", "costly-signal": "A name at risk says more than words."}},
    "disputes": {
        "name": "Settling a quarrel", "says": "Money held until the work is done; a judge both accept.",
        "push": {"budget": 0.4, "mandate": 0.4, "switched-off": 0.2}, "few": 0.75, "open": 0.75, "giant": 0.55,
        "sellers": ["internet-court", "aaa-ai"], "needs": ["escrow-dispute", "merchant-dispute-proof"],
        "past": ["escrow", "dtcc"], "rules": {"reciprocity": "Strangers deal when cheating costs.", "punishment": "A cheat must fear the bill."}},
    "found": {
        "name": "Being found", "says": "To be the one that other agents call.",
        "push": {"thrown-away": 0.5, "let-in": 0.3, "run-again": 0.2}, "few": 0.5, "open": 0.6, "giant": 0.75,
        "sellers": ["profound", "agentic-market", "taboola-ai"], "needs": ["tool-discovery", "agent-visibility", "buyer-agent-for-me"],
        "past": ["com", "alexa", "craigslist"], "rules": {"tribal-copying": "What many use is taken by more.", "price-scatter": "Nobody compares everything."}},
    "migration": {
        "name": "Moving firms onto agents", "says": "Rebuilding human workflows, CRMs and legacy stacks as managed swarms.",
        "push": {"mandate": 0.45, "let-in": 0.35, "budget": 0.2}, "few": 0.7, "open": 0.8, "giant": 0.35,
        "sellers": ["palantir-aip", "sierra", "decagon"], "needs": ["org-agent-migration"],
        "past": ["accenture-cloud"], "rules": {"firm-boundary": "Inside work is messy and bespoke.", "learning-curve": "Each migrated stack makes the next faster."}},
    "brokerage": {
        "name": "Information & deal brokerage", "says": "Asymmetric intelligence, hidden-supply matching and success-fee deal flow.",
        "push": {"truth": 0.55, "budget": 0.3, "let-in": 0.15}, "few": 0.75, "open": 0.75, "giant": 0.3,
        "sellers": ["mercor", "glg", "alphasense"], "needs": ["asymmetric-deal-flow"],
        "past": ["bloomberg"], "rules": {"brokers": "Bridges between isolated pools earn the spread.", "hidden-knowledge": "Sellers pay for buyers they cannot see."}},
    "production": {
        "name": "Bespoke video, 3D & creative", "says": "Commercial video, 3D/VR assets and campaigns produced at swarm speed.",
        "push": {"budget": 0.5, "run-again": 0.3, "thrown-away": 0.2}, "few": 0.65, "open": 0.7, "giant": 0.4,
        "sellers": ["runway-studios", "heygen", "wonder-dynamics"], "needs": ["swarm-video-production"],
        "past": ["pixar-render"], "rules": {"cost-disease": "Swarms break the hand-crafted labour bottleneck.", "stars-and-luck": "Distinct visual taste commands a premium."}},
    "making": {
        "name": "Remote making & physical-digital", "says": "Zero-headcount brands pairing software IP with contract-manufactured physical goods.",
        "push": {"let-in": 0.4, "budget": 0.35, "mandate": 0.25}, "few": 0.75, "open": 0.7, "giant": 0.2,
        "sellers": ["xometry", "jlcpcb", "pcbway"], "needs": ["swarm-factory-loop"],
        "past": ["swatch"], "rules": {"choke-point": "Physical tooling and brand resist instant copying.", "gravity-trade": "Remote factories supply global buyers directly."}},
}


# What a card says of a seller's income: a month, and how it is known. (data/streams-raw.json holds the longer notes of the research.)
INCOME = {
    "exa": "about $100M a year (an estimate, September 2026)", "search1api": "$1,470 a month, 47 subscriptions, measured in November 2026",
    "soldcomps": "$30,653 a month, 619 subscriptions, measured", "xquik": "$3,482 a month, 116 subscriptions, measured", "wikimedia-ent": "$3.4M in the year to June 2024 (reported)",
    "contextbolt": "$1,220 a month, 68 subscriptions, measured", "getlead": "$2,522 a month, 53 subscriptions, measured", "openrouter": "about $160M a year (an estimate, August 2026)",
    "e2b": "at least $120M a year (its own word, October 2026)", "mem0": "about $1M in 2024 (an estimate)", "conductor": "$61,828 a month, 453 subscriptions, measured",
    "posteverywhere": "$13,167 a month, 651 subscriptions, measured", "opentweet": "$4,466 a month, 217 subscriptions, measured", "browserbase": "about $45M a year (an estimate, October 2026)",
    "composio": "over $1M a year (its own word)", "1lookup": "$243,278 a month, 695 subscriptions, measured", "billionverify": "$1,292 a month, 24 subscriptions, measured in April 2026",
    "blindoracle": "$11.36 in four months from 36 buyers (its own count)", "rentahuman": "$20,000 a month in its first two weeks (its own word)",
    "palantir-aip": "over $4B annual run rate (public filings, 2026)", "sierra": "over $100M ARR in under two years (reported)",
    "mercor": "over $100M ARR run rate (reported, 2026)", "heygen": "over $100M ARR (reported)", "xometry": "over $550M annual revenue (public filings)"}


def raw(folder):
    folder = pathlib.Path(folder)
    B = {s["id"]: s for s in json.loads((folder / "swarm-buys.json").read_text(encoding="utf-8"))["sellers"]}
    N = {n["id"]: n for n in json.loads((folder / "needs.json").read_text(encoding="utf-8"))["needs"]}
    T = {c["id"]: c for c in json.loads((folder / "throats.json").read_text(encoding="utf-8"))["cases"]}
    take = lambda d, keys: {k: d.get(k) for k in keys}
    out = {"note": "Rows of the research of 30 December 2026 on which the streams rest, each read again by a second reader. basis: measured, study, reported, claimed.",
           "sellers": {i: take(B[i], ("name", "sells", "price", "income", "fate", "source", "url", "opened")) for s in STREAMS.values() for i in s["sellers"]},
           "needs": {i: dict(take(N[i], ("need", "paid_today")), evidence=[take(e, ("what", "number", "unit", "date", "source", "url", "opened", "basis")) for e in N[i]["evidence"]]) for s in STREAMS.values() for i in s["needs"]},
           "past": {i: take(T[i], ("name", "throat", "toll", "kept_of_100", "since", "held_by", "broke_by", "lesson", "source", "url")) for s in STREAMS.values() for i in s["past"]}}
    RAW.write_text(json.dumps(out, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print({k: len(v) for k, v in out.items() if isinstance(v, dict)})


# what stands on the card: what is paid, one number that shows the need, and what became of those who stood in such a place before.
# (text, source, url) with the numbers as they stand in data/streams-raw.json
SAID = {
    "facts": ("$1 to $15 for 1,000 searches", "Hindi questions on the same day's news: 79 of 100 right, against 89 to 91 in other languages.", "small-language-facts", 0),
    "fresh": ("$10 to $200 a month, or cents for a question", "Where a shopping assistant had the price wrong, it was off by $300 in the middle case.", "live-price-stock", 0),
    "private": ("€20 to €200 a month; $500 to $1,500 offered for one good test task", "Makers of models pay up to seven figures a quarter for records of real work.", "real-world-traces", 0),
    "compute": ("$0.05 for an hour of one processor; 5.5 in 100 on top of model credits", "Of the calls to models that failed, 60 in 100 failed because a limit was reached.", "spend-limit", 2),
    "memory": ("free, then $20 to $400 a month", "Of 20 teams studied, 85 in 100 built their own.", "memory", 0),
    "tools": ("$10 to $20 a month; $0.06 to $0.12 for an hour of browsing", "46 in 100 firms say that connecting agents to what they have is the largest obstacle.", "integration", 0),
    "access": ("mostly free, or not made public", "Of 542 failures on live web sites, 93 came from a gate against bots.", "legit-access", 0),
    "payment": ("$0.001 for a payment, or 1 to 2 in 100", "Of the $25.6 million checked, at most 7.5 in 100 was clearly paid by agents.", "agent-pay-small", 1),
    "checking": ("$0 to $249 a month; cents for a score", "74 in 100 teams still have a person look at what their agents did.", "accept-work", 0),
    "reputation": ("$0.01 for a question", "Half of what was paid to sellers falls away once those who paid themselves are taken out.", "seller-reputation", 0),
    "guarantee": ("not made public; cover up to $25 to $50 million", "Only 6 in 100 firms can watch, catch and undo what most of their agents do.", "undo-recover", 0),
    "hands": ("$5 for an errand, $20 for a question to an expert", "Pick-ups, queueing and standing in for somebody are already sold to agents, for $5 each.", "physical-presence", 0),
    "signature": ("$5 for a paper delivered and signed", "68 in 100 agents at work stop for a person within ten steps.", "human-approval", 0),
    "disputes": ("about $0.50 for a claim, not confirmed", "Two thirds of merchants want one rule for who pays when an agent bought wrongly.", "merchant-dispute-proof", 1),
    "found": ("a price for each click; directories are free", "38 in 100 makers of interfaces have done nothing to be found by agents.", "tool-discovery", 0),
    "migration": ("$10,000 to $150,000 per sprint, plus $2,500 to $15,000 a month managed", "Most mid-market firms want agentic operations but lack engineers who can wire live CRMs, data and guardrails.", "org-agent-migration", 0),
    "brokerage": ("$5,000 to $50,000 finder fees, or 3 to 15 in 100 of deal value", "Fragmented off-market inventory, data rights, leads and specialist talent carry wide spreads that swarms can surface continuously.", "asymmetric-deal-flow", 0),
    "production": ("$2,500 to $35,000 per commercial video or 3D/VR campaign", "Brands and creators pay for finished visual outcomes, not raw generation credits; swarm direction cuts studio cost 10x.", "swarm-video-production", 0),
    "making": ("$150 to $1,200+ retail per unit at 55 to 75 in 100 gross margin", "Contract factories in Asia and Europe handle small-batch precision runs while a swarm runs CAD prep, QC, app sync and acquisition.", "swarm-factory-loop", 0),
}


def room(s):
    return s["few"] * s["open"] * (1 - s["giant"])


def streams():
    """[{id, name, says, push, few, open, giant, room, pay, number, source, url, who: [{name, price, income, url}], past: [{...}], rules}]"""
    R = json.loads(RAW.read_text(encoding="utf-8"))
    out = []
    for i, s in STREAMS.items():
        pay, number, need, k = SAID[i]
        e = R["needs"][need]["evidence"][k]
        out.append(dict(id=i, name=s["name"], says=s["says"], push=s["push"], few=s["few"], open=s["open"], giant=s["giant"], room=round(room(s), 3), pay=pay, number=number,
                        source=e["source"], url=e["url"], date=e["date"], basis=e["basis"], rules=s["rules"],
                        who=[dict(R["sellers"][x], id=x) for x in s["sellers"]], past=[dict(R["past"][x], id=x) for x in s["past"]]))
    return out


if __name__ == "__main__":
    if sys.argv[1:2] == ["raw"]:
        raw(sys.argv[2])
    import laws
    import players
    import rules
    known, own = {*laws.STANDS_ON, *rules.RULES}, {d[0] for d in players.drives("swarm")}
    for i, s in STREAMS.items():
        bad = [r for r in s["rules"] if r not in known] + [d for d in s["push"] if d not in own] + ([] if abs(sum(s["push"].values()) - 1) < 1e-9 else ["shares"]) + [w for w in s["rules"].values() if len(w.split()) > 9]
        if bad:
            print("wrong:", i, bad)
    for s in sorted(streams(), key=lambda s: -s["room"]):
        print(f"{s['room']:.3f} {s['name']:30} few {s['few']:.2f} open {s['open']:.2f} giant {s['giant']:.2f} | {s['number']} [{s['source'][:50]}]")
