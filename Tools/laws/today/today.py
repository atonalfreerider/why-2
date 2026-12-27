"""The forecasts from today for states, firms and the people at their head (PLAN.md). Fetches nothing.

    python3 Tools/laws/today/today.py            works them out and prints them, writes nothing
    python3 Tools/laws/today/today.py --write    writes forecasts-2026-12.json, unless it is locked
    python3 Tools/laws/today/today.py --lock     writes LOCK with the fingerprints; from then on nothing is written any more

One entry: id, kind (state, firm, person), who, asks (the question in one sentence), chance or low / middle / high with unit, law, learned (from what),
beside (other numbers that did not win), now (the value of today), settle (when and where the truth will stand).
"""
import datetime
import hashlib
import json
import math
import pathlib
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import accounts                                                                              # noqa: E402
import heads                                                                                 # noqa: E402
import learn                                                                                 # noqa: E402

ON, OUT, LOCK = "2026-12-27", HERE / "forecasts-2026-12.json", HERE / "LOCK"
THE = {"USA", "GBR", "NLD", "PHL", "COD"}                                                    # the United States, the Netherlands
NET, BEFORE_TAX = {"berkshire", "jpmorgan", "icbc"}, {"exxon"}                               # what `op` in firms.json is for them: net income; income before taxes
PARTS = ["PLAN.md", "fetch.py", "learn.py", "accounts.py", "heads.py", "quarters.py", "today.py", "beside.py", "settle.py", "states.json", "firms.json", "lists.json", "beside.json",
         *sorted(f"data/{p.name}" for p in (HERE / "data").glob("*.json")), "forecasts-2026-12.json"]


def rows(name):
    return json.loads((HERE / name).read_text(encoding="utf-8"))["rows"]


def r2(x, k=3):
    """Three figures."""
    return 0.0 if not x else round(x, max(0, k - 1 - int(math.floor(math.log10(abs(x))))))


def states():
    out, table = [], rows("states.json")
    g, book = learn.Growth(), {c: dict(v) for c, v in learn.read("output-heads.json").items()}
    all_ = learn.of_all(book, 2025, first=1960)
    regimes, wars = learn.regimes(), learn.wars()
    world = heads.World(*heads.load())
    chances = heads.today(table, heads.Seats(world))
    led = sum(r[0] >= 1975 for r in world.rows)                                              # the years that heads.py learns from
    began = learn.read("wars.json")
    pop = {k: v for k, v in json.loads((HERE / "data/people-2016.json").read_text()).items() if k != "note"}
    years = {c: dict(v) for c, v in learn.read("regimes.json").items()}
    for s in table:
        who = dict(kind="state", who=s["name"], state=s["id"])
        land = ("the " if s["id"] in THE else "") + s["name"]
        p = s["people_2031"]
        out.append(dict(id=f"{s['id'].lower()}.people-2031", **who, asks=f"How many people live in {land} in the middle of 2031?", unit="million", now=s["people"],
                        low=p["low"], middle=p["middle"], high=p["high"],
                        law="the UN's reckoning by age, its middle and its own 80 of 100; for the whole world the last pace came nearer over five years (clock people-now)",
                        settle=dict(when="2032", where="UN World Population Prospects, the edition of 2032 or the next")))
        ten = [s["growth"][str(y)] for y in range(2017, 2027)]
        people = math.log(s["people"] / pop[s["id"]]) / 10
        own = sum(math.log(1 + x / 100) for x in ten) / 10 - people
        five = sum(math.log(1 + x / 100) for x in ten[5:]) / 5 - people
        head = (own + all_) / 2
        heads_now = 1000 * s["output_ppp"] / s["people"]
        lo, mid, hi = np.quantile(g.alike("own-and-all", (math.log(s["people"]), math.log(heads_now / 1.55), five)), (0.1, 0.5, 0.9))   # 2026 money into that of 2011
        wide = g.widened("own-and-all", heads_now / 1.55)
        lo, hi = mid - wide * (mid - lo), mid + wide * (hi - mid)
        more = math.log(p["middle"] / s["people"]) / 5
        out.append(dict(id=f"{s['id'].lower()}.growth-2031", **who, asks=f"How fast does output grow in {land}, on the mean of the years 2027 to 2031?", unit="percent a year",
                        now=round(100 * (math.exp(five + people) - 1), 1), low=round(100 * (math.exp(head + lo + more) - 1), 1), middle=round(100 * (math.exp(head + more) - 1), 1),
                        high=round(100 * (math.exp(head + hi + more) - 1), 1), law="half its own pace of ten years, half that of all countries, plus the growth of people",
                        learned=f"{len(g.rows)} five-year stretches of countries since 1960",
                        beside=dict(IMF_2027=s["growth"]["2027"], IMF_2031=s["growth"]["2031"]), settle=dict(when="October 2032", where="IMF World Economic Outlook, real growth 2027 to 2031"),
                        makes_2031=r2(s["output_ppp"] * math.exp(5 * (head + more))), makes_2026=s["output_ppp"]))
        c = chances[s["id"]]
        for y in ("2027", "2028", "2030"):
            out.append(dict(id=f"{s['id'].lower()}.head-{y}", **who, asks=f"Is {s['leader']} still {s['office'].split(' (')[0]} of {land} on 31 December {y}?" if s["id"] not in ("CHN", "VNM", "ETH", "IRN", "SAU")
                            else f"Does {s['leader']} still lead {land} on 31 December {y}?", person=s["leader"], chance=c["p"][y],
                            law=f"the calendar of elections; counted as {c['counted_as']}, {c['seat']}", learned=f"{led:,} years of leaders in office, 1975 to 2015", notes=c["marks"],
                            next_election=s["next_election"], settle=dict(when=f"31 December {y}", where="who holds the office that day")))
        v = years[s["id"]]
        k = v[2025]
        young = any((v.get(z, k) >= 2) != (k >= 2) for z in range(2015, 2025))
        won = regimes["won"]
        key = {"by-class": k, "by-class-and-age": (k, young), "share": 0}[won]
        out.append(dict(id=f"{s['id'].lower()}.voters-2030", **who, asks=f"Is {land} a democracy in V-Dem's class for 2030?", now=s["rule"], chance=regimes["shares"][f"{won}: {key}"],
                        law="how often states of its class were democracies five years later" + (", the class having changed in the last ten years" if young else ""),
                        learned="all states since 1950", settle=dict(when="March 2031", where="V-Dem, Regimes of the World, classes 2 and 3")))
        past = any(2006 <= y < 2026 for y in began.get(str(heads.CODES[s["id"]]), []))
        large = heads.CODES[s["id"]] in wars["largest"]
        out.append(dict(id=f"{s['id'].lower()}.war-2031", **who, asks=f"Does {land} enter a new war between states, with a thousand dead in a year, between 2027 and 2031?",
                        chance=round(wars["shares"]["share: 0"], 3), law="the plain share of all states since 1946; no other law beat it",
                        beside=dict(by_size=round(wars["shares"][f"by-size: {large}"], 3), by_its_past=round(wars["shares"][f"by-past: {past}"], 3)),
                        learned="{1:,} stretches of five years with {0} such entries".format(*wars["seen"]["share: 0"]),
                        settle=dict(when="June 2032", where="UCDP/PRIO Armed Conflict Dataset, intensity 2, type 2; a war that goes on, or comes back within five years, is not new")))
    return out


def lonely(share):
    """A mark for firms that have hardly a like in the past."""
    return {"notes": [f"hardly a firm like it in the past: {share} of 100 large ones had their 300 nearer; read the range, not the middle"]} if share >= 95 else {}


def four_quarters_on(end, years):
    d = datetime.date.fromisoformat(end)
    return f"{d.year + years}-{d.month:02d}"


def firms():
    """Sales start from the last four reported quarters (quarters.py), not from a business year that may be long over."""
    out, table = [], rows("firms.json")
    quarters = json.loads((HERE / "data/quarters.json").read_text(encoding="utf-8"))["rows"]
    s = accounts.Sales()
    margins = {k: accounts.Margins(s.sales, k) for k in ("op", "net")}
    chiefs = learn.chiefs()
    units = learn.read("chiefs.json")
    share = {a: learn.chief_shares(units, 2026.98, a)[0] for a in (1, 3)}
    for f in table:
        who = dict(kind="firm", who=f["name"], firm=f["id"])
        q = quarters.get(f["id"])
        where = "its reports, in dollars at the mean rate" if f["value_kind"] == "market cap" else "the press, as in the numbers of today; its reports once it is listed"
        if q and q["sales_before"]:
            now, before, end = q["sales"], q["sales_before"], q["end"]
            size, last = math.log(1e6 * now), math.log(now / before)
            for a, name in ((1, "next"), (3, "third")):
                lo, mid, hi = (now * math.exp(x) for x in s.near(a, (size, last)))
                out.append(dict(id=f"{f['id']}.sales-{name}", **who, asks=f"How much does {f['name']} sell in the four quarters that end in {four_quarters_on(end, a)}?", unit="billion dollars",
                                now=r2(now), last_growth=round(100 * (now / before - 1), 1), low=r2(lo), middle=r2(mid), high=r2(hi), law="what the 300 firms did that looked most like it",
                                learned=f"{len(s.rows[a]):,} firm-years, 2008 to {2025 - a}", **lonely(s.alone(a, (size, last))), settle=dict(when=four_quarters_on(end, a), where=where)))
            kept = {x["end"]: x["usd_bn"] for x in f.get("op") or [] if x.get("usd_bn") is not None}
            sold = {x["end"]: x["usd_bn"] for x in f["sales"] if x.get("usd_bn")}
            years = [100 * kept[e] / sold[e] for e in sorted(sold) if e in kept]
            if q.get("kept") is not None and len(years) >= 2 and f["id"] not in BEFORE_TAX:
                net = f["id"] in NET
                m = margins["net" if net else "op"]
                cents = 100 * q["kept"] / now
                three = (cents + sum(years[-2:])) / 3 if end not in kept else sum(years[-3:]) / len(years[-3:])
                lo, mid, hi = m.near(3, (size, cents, three))
                out.append(dict(id=f"{f['id']}.keeps-third", **who, asks=f"What does {f['name']} keep of each dollar of sales in the four quarters that end in {four_quarters_on(end, 3)}?",
                                unit="cents, after interest and tax" if net else "cents, before interest and tax", now=round(cents, 1), low=round(lo, 1), middle=round(mid, 1), high=round(hi, 1), law="what the 300 firms did that looked most like it",
                                learned=f"{len(m.rows[3]):,} firm-years", **lonely(m.alone(3, (size, cents, three))), settle=dict(when=four_quarters_on(end, 3), where=f"its reports, {'net' if net else 'operating'} income over sales")))
        c = f["chief"][0]
        since = str(c.get("since") or "")
        start = heads.when((since + "-07-01")[:10] if len(since) == 4 else (since + "-15")[:10] if len(since) == 7 else since) if since else 2020.0
        born = c["born"] + 0.5 if c.get("born") else None
        for y, a in ((2027, 1), (2029, 3)):
            won = chiefs[str(a)]["won"]
            p = learn.chief_chance(share[a], 2026.98, start, born)
            out.append(dict(id=f"{f['id']}.chief-{y}", **who, person=c["name"], asks=f"Is {c['name']} still at the head of {f['name']} on 31 December {y}?", chance=round(float(p[won]), 3),
                            law={"share": "the plain share of chiefs; no other law beat it", "by-age": "how often chiefs of that age were still there", "by-years": "by years in office",
                                 "by-both": "by age and years in office"}[won], beside={k.replace("-", "_"): round(float(v), 3) for k, v in p.items() if k != won},
                            learned=f"{len(units):,} chiefs of 430 firms and offices in Wikidata", settle=dict(when=f"31 December {y}", where="the firm's own page or filing")))
    listed = sorted((f for f in table if f["value_kind"] == "market cap"), key=lambda f: -float(f["value"]))
    values, forty = [float(f["value"]) for f in listed], sum(f["in_top40"] for f in listed)     # the list of forty holds firms that are not listed too
    law = learn.ten()
    walk = {a: learn.walked(values, law[str(a)]["sigma"], a, draws=40000) for a in (1, 5)}
    for rank, f in enumerate(listed):
        for y, a in ((2027, 1), (2031, 5)):
            t = law[str(a)]
            if t["won"] == "walk":
                p, said = walk[a][rank], f"values take random steps, {round(100 * t['sigma'])} in 100 a year, the width that foretold the lists since 2006 best"
            elif rank < 10:
                p, said = t["by_rank"][learn.group(rank)], "how often firms at that place were still in the ten"
            else:                                                                            # the places that become free, shared out by the walk
                free = 10 - sum(t["by_rank"][learn.group(r)] for r in range(10))
                p = min(free * walk[a][rank] / walk[a][10:].sum() * 0.75, t["by_rank"][2])     # who stands below the ten is not likelier than the last of them
                said = "the places that become free, shared out by closeness, nobody more than the last four of the ten; a quarter and more goes to firms not in this table (judged)"
            out.append(dict(id=f"{f['id']}.ten-{y}", kind="firm", who=f["name"], firm=f["id"], asks=f"Is {f['name']} among the ten most valuable listed firms on 31 December {y}?", now=f"place {rank + 1}" if f["in_top40"] else f"not among the first {forty}",
                            chance=round(min(max(float(p), 0.01), 0.99), 3), law=said, learned=f"{t['years']} pairs of lists since 2006", settle=dict(when=f"31 December {y}", where="companiesmarketcap.com; checked against shares times price near the tenth place (settle.py)")))
    return out


def people():
    out, law = [], learn.richest()
    lists = json.loads((HERE / "lists.json").read_text(encoding="utf-8"))
    top = [t for t in lists["richest"] if t["year"] == 2026][0]["top"][:10]
    for rank, name in enumerate(top):
        for y, a in ((2027, 1), (2031, 5)):
            t = law[str(a)]
            p = t["by_rank"][learn.group(rank)] if t["won"] == "by-rank" else t["share"]
            out.append(dict(id=f"{learn.person(name).replace(' ', '-')}.ten-{y}", kind="person", who=name.replace(" & family", ""), person=name.replace(" & family", ""),
                            asks=f"Is {name.replace(' & family', '')} among the first ten of the Forbes list of {y}?", now=f"place {rank + 1}", chance=p, law="how often people at that place were still there",
                            learned=f"{t['years']} pairs of lists since 1987", settle=dict(when=f"spring {y}", where="Forbes, The World's Billionaires")))
    w = learn.white_house()["kept_of_seen"]["one term"]
    out.append(dict(id="usa.party-2028", kind="state", who="United States", state="USA", asks="Does the Republican Party win the presidency again in November 2028?", chance=round((w[0] + 1) / (w[1] + 2), 3),
                    law="how often a party kept the White House after its first term", learned="ten such elections since 1948: seven kept, three lost", beside=dict(all_elections_since_1948=round(10 / 22, 3)),
                    notes=["In nine of the ten the president himself stood again; in 2028 he may not. The count is a poor likeness."], settle=dict(when="7 November 2028", where="the vote of the electors")))
    return out


def everything():
    f = states() + firms() + people()
    ids = [x["id"] for x in f]
    assert len(ids) == len(set(ids)), [i for i in ids if ids.count(i) > 1]
    word = HERE / "beside.json"                                                              # what the reading model says to the same questions: beside the laws, without weight
    says = json.loads(word.read_text(encoding="utf-8"))["says"] if word.exists() else {}
    for x in f:
        if "chance" in x and x["id"] in says:
            x["reader"] = says[x["id"]]
    return dict(edition="2026-12", made=ON, plan="PLAN.md", note="Chances and ranges of tested laws, no advice. Every range is meant to hold 80 of 100; those for sales held 77 at past clocks, those for margins 72. "
                "`reader` is the word of a reading model that knows the names; it has no weight.", forecasts=f)


def prints():
    return {n: hashlib.sha256((HERE / n).read_bytes()).hexdigest() for n in PARTS}


if __name__ == "__main__":
    if "--lock" in sys.argv:
        if LOCK.exists():
            raise SystemExit("already locked")
        LOCK.write_text("".join(f"{h}  {n}\n" for n, h in prints().items()), encoding="utf-8")
        print("locked", len(PARTS), "files")
    else:
        res = everything()
        if "--write" in sys.argv:
            if LOCK.exists():
                raise SystemExit("locked: a new forecast is a new edition")
            OUT.write_text(json.dumps(res, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
            print(len(res["forecasts"]), "forecasts ->", OUT.name)
        else:
            for x in res["forecasts"]:
                print(f"{x['id']:34}", x.get("chance") if "chance" in x else f"{x['low']} {x['middle']} {x['high']} {x['unit']} (now {x['now']})", x.get("beside", ""))
