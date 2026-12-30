"""How much money really runs through each stream today, as far as small sellers show it. Two measurements of 30 December 2026.

streams.py judges where the neck is narrow and the need open. That says nothing about money.

THE SHOP. Apify runs the largest shop of small tools that people and agents call by the piece; its open interface gives of every tool how
many used it in the last thirty days. The first 34,000 of its 146,089 places were read, the best used ones (by samples the rest holds about 8
in 100 of the uses of other makers' tools, and none of a thousand looked at there has more than three users). Jev said of each of the 6,486
tools with ten users or more in which stream it stands and where its data come from; tools of the shop's own house are left out of the sums
for makers. Apify says it paid its makers $1.9 million in the last month, about $1.74 for each user of a tool; most of it goes to a few, and a
new maker should reckon with less.

WHO GETS THERE. A table of makers by the number of their tools, made from the places read, counts survivors: it said that 26 in 100 of those
with 20 to 49 tools have 500 users a month. A sceptic showed the fault. whole() answers for all makers of the shop from two small draws.

THE SELLERS. 132 products that the research had looked at one by one, with what they took in the last thirty days as TrustMRR reads it from
the payment provider. They were chosen because they sell to agents or to those who build them, not drawn at random, and who shows his income
there wants to be seen. A random draw would mean to read that directory in bulk, which its rules do not allow; for the same reason only the
sums stand here and the single incomes stay outside.

    python3 Tools/graph/flows.py take FILE [OUT]    Jev sorts the products of FILE, OUT is written beside it
    python3 Tools/graph/flows.py sort LIST OUT      Jev sorts the living tools of the shop's list (folder of pages as the interface gives them, cut down)
    python3 Tools/graph/flows.py sum RAW LIST OUT   adds both up into data/flows.json, with the corrections by hand below
    python3 Tools/graph/flows.py                    prints what runs in each stream, beside what streams.py judges
"""
import json
import math
import pathlib
import random
import statistics
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]
SUMS = HERE / "data/flows.json"
READ = "30 December 2026"
SURE = .5           # below this Jev's yes does not count
# After reading every row: where the machine was wrong, or where the page says less than the seller's own site. "" = counts in no stream
HAND = {"didit": "checking", "llm-gateway": "compute", "hypeproxies": "access", "b2c-b2b-proxy-company": "access", "stella-proxies": "access", "audn-ai": "checking", "rank-prompt": "found",
        "mobileapi": "private", "postal-form": "hands", "postiz": "tools", "adspirer": "tools", "post-bridge": "tools", "aisdr-inc": "", "distribb": "", "superfruits": ""}
KINDS = {           # the streams as a stranger would know them from what a product says of itself
    "facts": "Answers and pages from the open web: a search, a page read, a site crawled.",
    "fresh": "Data as they are now or were on a past day: prices, sold prices, stock, posts, ranks, odds, weather, news.",
    "private": "Records that are not on the open web: lists of firms or people to write to, specifications, private code, records of real work.",
    "compute": "Words, pictures, voices or films made by models and sold by the credit or call, or machines on which programs run.",
    "memory": "A store where an agent keeps what it has learnt.",
    "tools": "A way to act inside another program or account: to post, send, book, read and write there.",
    "access": "Getting through a gate: proxies, solved bot checks, a signed identity.",
    "payment": "Taking, moving or paying money.",
    "checking": "A test whether something is right: an address, a number, a web site, a piece of work, a running service.",
    "reputation": "A score or a record of who can be trusted.",
    "guarantee": "Insurance or a warranty: somebody pays when it goes wrong.",
    "hands": "Something done in the real world: letters posted, signs put up, people who test or go there.",
    "signature": "A person or a firm that signs, approves or stands in where the law wants one.",
    "disputes": "A judge for a quarrel, or money held until the work is done.",
    "found": "Being found or chosen: a place in search, in directories or in the answers of assistants, and advertising.",
    "migration": "High-ticket migration of firms, CRMs and operations onto managed agentic swarms.",
    "brokerage": "Information, data-rights, inventory or deal brokerage run by an agentic swarm for fees or spreads.",
    "production": "Finished commercial video, 3D/VR or bespoke creative assets produced at swarm speed for paying clients.",
    "making": "Remote-manufactured physical-digital products where swarms run sourcing, QC, software sync and sales."}


def take(file, to):
    import jev
    import streams
    rows = json.loads(pathlib.Path(file).read_text(encoding="utf-8"))
    assert set(KINDS) == set(streams.STREAMS)

    def ask(r):
        state = {"product": {k: r[k] for k in ("name", "what", "value", "problem", "pricing", "target") if r.get(k)}}
        a = jev.call_jev(state, {
            "stream": {"type": "choice", "instructions": "Which of these does `product` sell?", "criteria": KINDS},
            "any": {"type": "noul", "instructions": "Does `product` sell data, checks, connections, messages, thinking by the token or errands that another program can use?",
                    "criteria": {"true": "another program gets something from it: records, a check, a connection, a message sent, a paper posted, words from a model", "false": "it is an app, a course, a template, an agency or a web page that a person uses by hand"}},
            "called": {"type": "noul", "instructions": "Does the text of `product` say that it can be called by a program: an API, an MCP server, a command line or a development kit?"},
            "agents": {"type": "noul", "instructions": "Does the text of `product` name AI agents or AI assistants as those who use it?"}})
        return dict(r, a=a)

    failed, keep = [], []
    for x in jev.ask_each(ask, rows, 8, lambda r: r["slug"], failed):
        a = x.pop("a")
        p, top = a["stream"]["probabilities"], a["stream"]["choice"]
        yes = lambda k: round(float(a[k]["noul"]), 2)
        keep.append({k: x[k] for k in ("slug", "name", "what", "founded", "last30", "mrr", "subs", "all", "synced", "team")} | {"stream": top, "p": round(p[top], 2), "any": yes("any"), "called": yes("called"), "agents": yes("agents")})
    print(len(keep), "answered;", failed[:3])
    pathlib.Path(to).write_text(json.dumps({"read": READ, "products": keep}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


# ---------------------------------------------------------------- the shop
LIVES = 10          # users in thirty days from which on a tool counts as living
EACH = 1.74         # dollars that a user of a tool brings its maker in a month, on the average: $1.9M paid out over 1.01M uses read and about 0.08M in the rest
DRAWN = [3, 4, 5, 5, 5, 6, 8, 10, 11, 11, 12, 15, 15, 16, 16, 26, 36, 38, 48, 50, 63, 66, 66, 90, 101, 109, 110, 140, 145, 145, 210, 235, 266, 329, 418, 1344]
                    # 36 places drawn at random from the whole shop: how many tools the maker of each keeps there (a maker of many is drawn more often)
BIG = [3, 3, 4, 6, 11, 26, 33, 35, 39, 42, 42, 58, 77, 109, 212, 229, 266, 342, 422, 840]        # the same of 20 drawn from the makers with 500 users or more
GREW = [["2026-04-09", 23938, 2000, 1.0], ["2026-12-30", 165042, 10100, 1.9]]    # tools, makers, millions of dollars paid out in a month, as the shop says of itself
HOUSE = "apify"
WHERE = {
    "public": "Does `tool` take its data from a government office, a court, a public register or another body that publishes them for everybody to use?",
    "persons": "Does `tool` return data about single persons: their profiles, names, e-mail addresses, phone numbers, home addresses or followers?",
    "social": "Does `tool` read a social network, a messenger or a video platform?",
    "platform": "Does `tool` copy pages of one private company's site: a shop, a marketplace, a job board, a map or a booking site?",
    "own": "Does `tool` work on something the caller hands in, such as a file, an address, a text or the caller's own site, rather than collect data from somebody else's site?"}


def shop(folder):
    return [x for f in sorted(pathlib.Path(folder).glob("*.json")) for x in json.loads(f.read_text(encoding="utf-8"))["items"]]


def sort(folder, to):
    import jev
    live = [x for x in shop(folder) if (x["u30"] or 0) >= LIVES]
    ask = lambda x: (x["id"], jev.call_jev({"tool": {"title": x["title"], "name": x["name"], "description": x["what"]}}, {
        "stream": {"type": "choice", "instructions": "Which of these does `tool` sell?", "criteria": KINDS}, **{k: {"type": "noul", "instructions": q} for k, q in WHERE.items()}}))
    failed, out = [], {}
    for i, a in jev.ask_each(ask, live, 24, lambda x: x["id"], failed):
        out[i] = {"stream": a["stream"]["choice"], **{k: round(float(a[k]["noul"]), 2) for k in WHERE}}
    print(len(out), "of", len(live), "answered;", failed[:3])
    pathlib.Path(to).write_text(json.dumps(out), encoding="utf-8")


def whence(x):
    """where a tool's data come from, in one word"""
    if x["public"] >= .6 and x["persons"] < .5 and x["social"] < .5:
        return "public"
    if x["own"] >= .6 and x["persons"] < .5:
        return "own"
    return "persons" if x["persons"] >= .5 else "social" if x["social"] >= .5 else "platform" if x["platform"] >= .5 else "rest"


def whole(read, makers):
    """of all makers in the shop, how many keep how many tools and which share of them has 500 users a month: from the two draws, with the span of 80 in 100 when the draws are drawn again"""
    big, bands = sum(u >= 500 for u in makers.values()), ((1, 9), (10, 49), (50, 99), (100, 10 ** 6))

    def of(drawn, some):
        return [(146089 / len(drawn) * sum(1 / n for n in drawn if lo <= n <= hi), big * sum(lo <= n <= hi for n in some) / len(some)) for lo, hi in bands]

    dice, again = random.Random(5), [[] for _ in bands]
    for _ in range(4000):
        for k, (m, g) in enumerate(of(dice.choices(DRAWN, k=len(DRAWN)), dice.choices(BIG, k=len(BIG)))):
            if m:
                again[k].append(g / m)
    out = []
    for (lo, hi), (m, g), a in zip(bands, of(DRAWN, BIG), again):
        a.sort()
        out.append({"from": lo, "to": hi, "makers": round(m, -1), "over500": round(g / m, 3), "low": round(a[len(a) // 10], 3), "high": round(a[9 * len(a) // 10], 3)})
    return {"makers": GREW[-1][2], "over500": big, "bands": out}


def count(folder, sorted_file):
    """the shop added up: each stream; where the data come from; who gets to 500 users"""
    said, all_ = json.loads(pathlib.Path(sorted_file).read_text(encoding="utf-8")), shop(folder)
    live = [dict(x, **said[x["id"]]) for x in all_ if x["id"] in said and x["by"] != HOUSE]
    makers = {}
    for x in all_:
        if x["by"] != HOUSE:
            makers[x["by"]] = makers.get(x["by"], 0) + x["u30"]
    for x in live:
        x["from"] = whence(x)
    two = lambda v: int(float(f"{v:.2g}")) if v >= 10 else round(v)

    def of(xs):
        m = {}
        for x in xs:
            m[x["by"]] = m.get(x["by"], 0) + x["u30"]
        return {"tools": len(xs), "makers": len(m), "users": two(sum(m.values())), "middle": two(statistics.median(m.values())) if m else 0, "largest": round(max(m.values()) / sum(m.values()), 2) if m else 0}

    return {"note": "Uses of small tools in Apify's shop in the thirty days before 30 December 2026; the shop's own tools left out. Sorted by Jev.", "source": "Apify Store, open interface", "url": "https://docs.apify.com/api/v2/store-get",
            "places": len(all_), "of": 146089, "living": len(live), "paid_out": 1900000, "each": EACH, "grew": GREW, "whole": whole(len(all_), makers),
            "streams": {s: of([x for x in live if x["stream"] == s]) for s in KINDS},
            "whence": {w: of([x for x in live if x["from"] == w]) for w in ("social", "persons", "platform", "own", "public", "rest")}}


def add(raw, folder, sorted_file):
    """data/flows.json: of each stream how many were looked at, how many earn, the middle one of these and the largest; and the shop"""
    import streams
    looked, kept = json.loads(pathlib.Path(raw).read_text(encoding="utf-8"))["products"], {s: [] for s in streams.STREAMS}
    known = {x["slug"] for x in looked}
    assert set(HAND) <= known, set(HAND) - known
    for x in looked:
        s = HAND.get(x["slug"], x["stream"] if x["any"] >= SURE and max(x["called"], x["agents"]) >= SURE else "")
        if s:
            kept[s].append(x)
    out = {}
    for s, xs in kept.items():
        e = sorted(x["last30"] for x in xs if x["last30"] >= 1)
        two = lambda v: int(float(f"{v:.2g}")) if v >= 10 else round(v)
        out[s] = {"read": len(xs), "earn": len(e), "middle": two(statistics.median(e)) if e else 0, "most": two(e[-1]) if e else 0}
    SUMS.write_text(json.dumps({"note": f"Dollars taken in the thirty days before {READ} by small products that a program can call or that are made for agents. Chosen, not drawn at random; sorted by Jev, every row read again. Incomes as TrustMRR reads them from the payment provider (two figures kept).",
                                "source": "TrustMRR", "url": "https://trustmrr.com", "looked": len(looked), "sold": sum(map(len, kept.values())),
                                "sum": {s: round(sum(x["last30"] for x in xs), -3) for s, xs in kept.items()}, "streams": out, "shop": count(folder, sorted_file)}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


def all_():
    return json.loads(SUMS.read_text(encoding="utf-8"))


def taken(stream):
    """what the card of a stream says about money"""
    d = all_()
    f, m = d["streams"][stream], d["shop"]["streams"][stream]
    return {**f, "makers": m["makers"], "tools": m["tools"], "users": m["middle"], "source": "TrustMRR" if f["read"] else "", "url": "https://trustmrr.com" if f["read"] else "",
            "shop": d["shop"]["source"] if m["makers"] else "", "shopUrl": d["shop"]["url"] if m["makers"] else ""}


def paid(stream):
    """as what share of its strands that is drawn: the dollars a month seen in both places, in tenfold steps, nothing at $1,000, all at $2,000,000"""
    d = all_()
    seen = d["sum"][stream] + EACH * d["shop"]["streams"][stream]["users"]
    return round(max(0, min(1, (math.log10(max(seen, 1)) - 3) / 3.3)), 2)


def told():
    import streams
    d, S = all_(), streams.STREAMS
    print(f"{'stream':12} few open giant room | sellers: looked at, earn, middle, most $ in 30 days | the shop: tools, makers, uses, uses of the middle maker | drawn gold")
    for i, f in sorted(d["streams"].items(), key=lambda x: -paid(x[0])):
        s, m = S[i], d["shop"]["streams"][i]
        print(f"{i:12} {s['few']:.2f} {s['open']:.2f} {s['giant']:.2f} {streams.room(s):.3f} | {f['read']:3} {f['earn']:3} {f['middle']:8,} {f['most']:9,} | {m['tools']:5} {m['makers']:4} {m['users']:8,} {m['middle']:4} | {paid(i):.2f}")
    ran = [i for i in S if d["shop"]["streams"][i]["makers"] >= 10]
    place = lambda v: [sum(v[j] < v[i] for j in ran) for i in ran]
    print(f"few x open against the uses of the middle maker, {len(ran)} streams: rank correlation {statistics.correlation(place({i: S[i]['few'] * S[i]['open'] for i in ran}), place({i: d['shop']['streams'][i]['middle'] for i in ran})):.2f}")
    print("where the data come from:", ", ".join(f"{w} {m['users']:,} ({m['makers']} makers, middle {m['middle']})" for w, m in d["shop"]["whence"].items()))
    w = d["shop"]["whole"]
    print(f"of {w['makers']:,} makers {w['over500']} have 500 users a month or more, {w['over500'] / w['makers']:.1%}")
    for r in w["bands"]:
        print(f"  with {r['from']} to {r['to']} tools: about {r['makers']:,.0f} makers, of whom {r['over500']:.1%} get there ({r['low']:.1%} to {r['high']:.1%})")


if __name__ == "__main__":
    if sys.argv[1:2] == ["take"]:
        take(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else str(pathlib.Path(sys.argv[2]).with_name("flows-raw.json")))
    elif sys.argv[1:2] == ["sum"]:
        add(*sys.argv[2:5])
    elif sys.argv[1:2] == ["sort"]:
        sort(*sys.argv[2:4])
        sys.exit()
    told()
