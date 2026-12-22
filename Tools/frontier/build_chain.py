#!/usr/bin/env python3
"""The present by cause, for the frontier's second way to see it (Why): who needs what from whom, what it costs, who else could
make it, what each keeps, who holds a gate, who owns and who steers.

Reads the researched rows in research/chain/{peak,life,control,person}.json (each with its source), and writes
Assets/Resources/Data/frontier/chain.json, which ChainNet.cs reads. What is computed here, and nowhere else:

  whole and parts   An industry and its big companies are never counted twice: the industry's own node becomes "everyone else".
                    What was found for the whole industry (it needs power, it buys steel) holds for each of its parts.
  level             Where it stands in the hierarchy: how many steps of work stand beneath it, one on the other, each of which the
                    next cannot do without. What comes out of the earth is at 1, the machines that think at the top: nobody is
                    put there by hand (see levels()).
  gold              what is kept beyond a tenth of what comes in.
  stays             what does not go on to suppliers: pay, profit, rent, taxes and wear (research/chain/stays.json). It is what the
                    leaves of the Tree count. What stands in two trades at once (a supermarket is a shop) has its leaves in one of them.
  rain, rise        money that is no payment for goods: what is invested in a node, and what it pays out to its owners.
  need              of one supplier among several of the same kind: the need of the kind, times this supplier's part of it.
  gate              how much a node's buyers need it, and how long it would take to go round it.
  loss              if this node stops, how much of everything all nodes make is missing a year later (the same rule as
                    ChainShock.cs: of things of one kind the gaps add up, between kinds the scarcest decides).

The same rule draws six years of the past (research/chain/eras.json: 1900, 1929, 1955, 1980, 2000, 2015, the United States) into
chain-past.json, so that one can turn back and see each peak become the floor the next one stands on.

    python3 Tools/frontier/build_chain.py [--out FILE] [--past FILE] [--judge] [--check]
"""
import argparse
import collections
import json
import math
import os
import re
import sys
from concurrent.futures import ThreadPoolExecutor

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
SOURCE = os.path.join(HERE, "research", "chain")
JUDGED = os.path.join(HERE, "chain-judged.json")
OUT = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier", "chain.json")
PAST = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier", "chain-past.json")

CHAINS = [("intelligence", "Machines that think"), ("attention", "Attention"), ("money", "Money"), ("learning", "Learning"), ("health", "Health"),
          ("defence", "Defence"), ("movement", "Movement"), ("goods", "Things"), ("shelter", "Homes"), ("food", "Food"), ("energy", "Energy"), ("matter", "Matter")]
# those who pay without selling anything to another node: what they pay comes in from above
PAYERS = {"households", "firms", "governments", "advertisers", "investors", "abroad", "states", "consumers", "enterprises"}
SAME = {"phones": "phones-and-pcs", "advertising": "advertisers"}   # two researchers, one thing; and those who pay for attention are payers
KINDS = {"company", "industry", "good", "place", "class", "person"}   # a class or a person here is people at work (nurses, those who make AI) or owners at work (landlords)
WORLD = 118619.0         # all that the world made in 2025, billions of dollars (World Bank, NY.GDP.MKTP.CD): what the sizes are measured against
ORDINARY = 0.10          # what an ordinary business keeps of what comes in; above it, it is a spike
MONTHS, PER = 36, 2      # the reach and the step of ChainShock


def say(*a): print(*a, file=sys.stderr)


def read():
    files = {k: json.load(open(p, encoding="utf-8")) for k in ("peak", "life", "control", "person", "added") if os.path.exists(p := os.path.join(SOURCE, k + ".json"))}
    if "peak" not in files: sys.exit(f"no research in {SOURCE}")
    return files


def era(e):
    """One year of the past in the shape of today's research: those who own and steer are holders, not trades, and those who only pay stand above."""
    out = ("owners", "states", "who pays", "households", "firms")
    trades = [n for n in e["nodes"] if n.get("kind") in ("industry", "company", "good", "place") or n.get("kind") == "class" and words(n.get("step")).lower() == "workers"]
    trades = [n for n in trades if words(n.get("step")).lower() not in out]
    who = {h["id"]: h for h in e.get("holders", [])}
    return {"peak": dict(nodes=trades, links=e["links"], asOf=str(e["year"])),
            "control": dict(nodes=[dict(h, does=h.get("does") or h.get("how")) for h in who.values()],
                            holds=[dict(h, who=h["id"]) for h in e.get("holders", []) if h.get("of")],
                            classes=[dict(c, ofPeople=number(c.get("ofPeople")), zone=e.get("land", "USA")) for c in e.get("classes", [])])}


def number(x, other=0.0): return float(x) if isinstance(x, (int, float)) and not isinstance(x, bool) and math.isfinite(x) else other


def merge(files):
    """All nodes that make or do something, once each; the goods and work that pass between them; and the money that is no payment
    for goods: what is invested in them, what they pay out to owners, what a state takes."""
    nodes, notes = collections.OrderedDict(), []
    same = dict(SAME)
    for part in files.values():
        for one, others in (part.get("sameAs") or {}).items():
            for o in others:
                if " " not in o and o not in PAYERS: same[o] = one
    is_ = lambda i: same.get(i, i)
    above = set(PAYERS)                                     # what is paid for its own sake: the ten needs, the state's purse
    for part in ("peak", "life", "control"):
        for n in files.get(part, {}).get("nodes", []):
            n = dict(n, id=is_(n["id"]), inside=is_(n.get("inside")))
            if n.get("kind") == "need" or str(n.get("step", "")).lower() == "who pays": above.add(n["id"])
            if n.get("kind") not in KINDS or n["id"] in above or (part == "control" and n.get("kind") in ("class", "person")): continue
            if n["id"] in nodes:
                old = nodes[n["id"]]
                a, b = number(old.get("revenue")), number(n.get("revenue"))
                if a and b and abs(a - b) > 0.15 * max(a, b): notes.append(f"{n['id']}: revenue {a} in one file, {b} in {part}")
                for k, v in n.items():
                    if old.get(k) in (None, "", 0): old[k] = v
                continue
            nodes[n["id"]] = dict(n)
    # who only decides (an index maker, a rating firm) makes nothing that passes on: it stands among the owners, not on the mountain
    tied = {is_(l.get(k)) for part in ("peak", "life", "control", "added") for l in files.get(part, {}).get("links", []) for k in ("from", "to")}
    for s in files.get("control", {}).get("steers", []):
        if s["who"] in nodes and s["who"] not in tied and not nodes[s["who"]].get("inside"): nodes.pop(s["who"])
    links, other, seen = [], [], {}
    for part in ("peak", "life", "control", "added"):
        for l in files.get(part, {}).get("links", []):
            l = dict(l, **{"from": is_(l.get("from")), "to": is_(l.get("to"))})
            a, b = l["from"], l["to"]
            if l.get("flow") not in (None, "", "goods", "work"): other.append(l); continue
            if a in above or b in above or a == b: continue
            if a not in nodes or b not in nodes:
                notes.append(f"link left out: {a} > {b} ({l.get('what', '')[:40]})"); continue
            if (a, b) in seen:                              # found by two researchers: the one with an amount stays, then the measured one
                old = seen[a, b]
                better = number(l.get("usd")) > 0 and (number(old.get("usd")) <= 0 or old.get("basis") != "measured" and l.get("basis") == "measured")
                adds = old.get("adds") or l.get("adds")
                if better: old.update({k: v for k, v in l.items() if v is not None})
                if adds: old["adds"] = True
                continue
            seen[a, b] = l
            links.append(l)
    return nodes, links, other, notes


def money(n):
    """What goes through it in a year: the newest yearly pace where there is one, else the last full year."""
    return number(n.get("revenueNow")) or number(n.get("revenue"))


def kept(n):
    if n.get("operatingIncomeNow") is not None: return number(n["operatingIncomeNow"])
    if n.get("operatingIncome") is not None:
        k = number(n["operatingIncome"])
        # the income of the last year, carried to the newest yearly pace of sales
        return k * money(n) / number(n["revenue"], 1) if number(n.get("revenue")) and number(n.get("revenueNow")) else k
    return -number(n.get("netLoss"))


def flatten(nodes, links, notes):
    """
    The industry's node becomes everyone else in it; what holds for the industry holds for each of its parts. An industry's link is shared
    out over the firms at both ends by their part of the industry, after what is known of single firms has been taken out of it: a firm's row
    says inside which link its money already is ("within"), and which rung the goods pass on the way ("through"). So what leaves a rung is
    what the rung sells, however many firms are named.
    """
    parts = collections.defaultdict(dict)                   # industry -> its firms and the part of it each one is
    for n in nodes.values():
        whole = n.get("inside")
        if whole not in nodes or whole == n["id"]:
            n["inside"] = None
            continue
        total = money(nodes[whole])
        parts[whole][n["id"]] = number(n.get("ofWhole")) or number(n.get("part")) or (min(1.0, money(n) * number(n.get("ofIndustry"), 1.0) / total) if total else 0.0)
    for n in nodes.values():                                # a firm that sells on several rungs is a part of each
        for whole, of in (n.get("alsoIn") or {}).items():
            if whole in nodes and money(nodes[whole]): parts[whole][n["id"]] = min(1.0, money(n) * number(of) / money(nodes[whole]))
    goods = []
    for l in links:                                         # advert money that feeds a firm: the firm is a part of that trade, not its customer
        if l.get("carries") == "money" and number(l.get("usd")) and nodes[l["to"]]["kind"] == "company" and money(nodes[l["from"]]):
            parts[l["from"]][l["to"]] = min(1.0, number(l["usd"]) / money(nodes[l["from"]]))
        else: goods.append(l)
    links = [l for l in goods if not (l["to"] in parts and l["from"] in parts[l["to"]])]

    rest = {}
    for whole, ps in parts.items():
        w, total, covered = nodes[whole], money(nodes[whole]), sum(ps.values())
        w["whole"], w["wholePeople"] = total, number(w.get("people"))
        if covered < 0.92 or not total:
            of = max(0.0, 1 - covered)
            rest[whole] = of
            w["revenueNow"] = None
            w["revenue"], w["operatingIncome"] = total * of, number(w.get("operatingIncome")) * of if w.get("operatingIncome") is not None else None
            w["people"] = max(0.0, w["wholePeople"] - sum(number(nodes[p].get("people")) for p in ps if nodes[p].get("inside") == whole))
            if covered >= 0.25: w["name"] = "Other " + (w["name"][0].lower() + w["name"][1:] if not w["name"][:2].isupper() else w["name"])
        else:
            for p in ps: ps[p] /= covered
    members = {w: dict(ps, **({w: rest[w]} if w in rest else {})) for w, ps in parts.items()}
    kind_of = {n["id"]: n.get("inside") or n["id"] for n in nodes.values()}
    spread = lambda end: members.get(end) or {end: 1.0}

    # what is known of single firms, by the industry's link it is a part of
    singles = [l for l in links if l["from"] not in members and l["to"] not in members or l.get("within")]
    wholes = [l for l in links if l not in singles]
    inside = collections.defaultdict(list)
    for l in singles:
        usd = number(l.get("withinUsd")) or number(l.get("usd"))
        a, b = kind_of.get(l["from"], l["from"]), kind_of.get(l["to"], l["to"])
        if l.get("within"):
            inside[tuple(l["within"].split(">"))].append((l["from"], l["to"], usd, l))
            if l.get("through"):
                for w in wholes:                            # the same money also lies in what the middle rung sells to the buyer's rung
                    if w["from"] == l["through"] and l["to"] in spread(w["to"]): inside[w["from"], w["to"]].append((None, l["to"], usd, l))
        elif a != l["from"] or b != l["to"]: inside[a, b].append((l["from"], l["to"], usd, l))

    out = [dict(l, bundle=n) for n, l in enumerate(singles)]
    for l in out: l["usd"] = number(l.get("usd"))
    row = {(l["from"], l["to"]): l for l in out}
    for n, l in enumerate(wholes, len(singles)):
        sell, buy = spread(l["from"]), spread(l["to"])
        known, usd = inside[l["from"], l["to"]], number(l.get("usd"))
        if len(sell) == 1 and len(buy) == 1 and not known:
            out.append(dict(l, bundle=n)); continue
        own = collections.defaultdict(set)                  # a buyer with rows of its own for this kind of supplier buys from those only
        for s, b, _, k in known:
            if s in sell and b in buy: own[b].add(s)
        S, B = list(sell), list(buy)
        open_ = np.array([[1.0 if s != b and (b not in own or (s in own[b] and number(row[s, b].get("usd")) <= 0)) else 0.0 for b in B] for s in S])
        gone_s = {s: sum(u for a, _, u, _ in known if a == s) for s in S}
        gone_b = {b: sum(u for _, t, u, _ in known if t == b) for b in B}
        left = max(0.0, usd - sum(u for _, _, u, _ in known))
        supply = np.array([max(0.0, usd * sell[s] - gone_s[s]) for s in S]); demand = np.array([max(0.0, usd * buy[b] - gone_b[b]) for b in B])
        m = open_ * np.maximum(1e-9, np.array([sell[s] for s in S])[:, None] * np.array([buy[b] for b in B])[None, :])
        if left > 0 and m.sum() > 0:
            for _ in range(60):
                for axis, want in ((1, supply), (0, demand)):
                    have = m.sum(axis)
                    can = have > 0
                    f = np.ones_like(have); f[can] = want[can] / have[can]
                    m = m * (f[:, None] if axis == 1 else f[None, :])
                if m.sum() <= 0: break
            m = m * (left / m.sum()) if m.sum() > 0 else open_ * left / open_.sum()
        else: m = m * 0
        among = {b: sum(sell[s] for i, s in enumerate(S) if open_[i, k] or s in own.get(b, ())) or 1.0 for k, b in enumerate(B)}
        for i, s in enumerate(S):
            for k, b in enumerate(B):
                if not open_[i, k]: continue
                if (s, b) in row and s in own.get(b, ()):   # a row of its own without an amount: this is the estimate
                    row[s, b].update(usd=m[i, k], basis="derived"); continue
                if sell[s] <= 0 or buy[b] <= 0: continue
                out.append(dict(l, **{"from": s, "to": b}, usd=m[i, k], need=number(l.get("need")) * sell[s] / among[b], bundle=n,
                                basis="derived" if usd else l.get("basis"), ofSeller=None, ofBuyer=None))
    gone = {w for w in parts if w not in rest}
    keep = {k: n for k, n in nodes.items() if k not in gone}
    for k, n in keep.items(): n["kindOf"] = kind_of.get(k, k)
    return keep, [l for l in out if l["from"] in keep and l["to"] in keep], parts


def streams(links):
    """
    All that passes between the same two is one stream: its money added up; its need, its reason and the time to replace it are those of
    the thing the buyer can least do without. So one supplier that brings two things is not counted twice when it stops.
    """
    pairs = collections.OrderedDict()
    for l in links: pairs.setdefault((l["from"], l["to"]), []).append(l)
    out = []
    for ls in pairs.values():
        first = max(ls, key=lambda l: (number(l.get("need")) * min(1, number(l.get("months"), 12) / 36 + 0.15), bool(l.get("why")), number(l.get("usd"))))
        out.append(dict(first, usd=sum(number(l.get("usd")) for l in ls), need=max(number(l.get("need")) for l in ls)))
        if len(ls) > 1: out[-1].update(ofSeller=None, ofBuyer=None)
    return out


def levels(ids, nodes, links, works):
    """
    Height in the hierarchy: how many steps of work stand beneath a thing, one on the other, each of which the next cannot do without (half
    of its work or more would stop). Counted between kinds of work, so that all makers of one kind stand level. The needs run in circles
    (chips steer the machines that make chips): a circle, and nothing else, is cut where it runs downhill, by the heights that fit all needs
    at once (least squares; the trophic level of a food web, after MacKay, Johnson and Sansom 2020). What comes out of the earth stands at 1.
    A trade of which no need was found stands one step under the first who cannot do without it. People at work in a step belong to the step,
    and so does a firm that works in both of two trades: what it sells to the other is no step between them.
    """
    kind = {k: (n.get("inside") or k) for k, n in nodes.items()}
    kinds = sorted(set(kind.values()))
    at, n = {k: i for i, k in enumerate(kinds)}, len(kinds)
    need, whole = np.zeros((n, n)), np.zeros((n, n), bool)   # from a supplier (row) to a buyer (column)
    adds, together = set(), collections.defaultdict(float)
    for l in links:
        a, b = at[kind[l["from"]]], at[kind[l["to"]]]
        if a == b or kind[l["to"]] in (nodes[l["from"]].get("alsoIn") or {}): continue
        v, plain = min(1.0, number(l.get("need"))), l["from"] in at and l["to"] in at
        if plain == whole[a, b]: need[a, b] = max(need[a, b], v)
        elif plain: need[a, b], whole[a, b] = v, True        # what was found for the whole kind outweighs one firm's case
        if l.get("adds"): adds.add((a, b)); together[b] += v
    people = [at[k] for k in kinds if nodes[k]["kind"] in ("person", "class")]
    W = need / np.maximum(need.sum(0, keepdims=True), 1e-12)
    into, out = W.sum(0), W.sum(1)
    order, *_ = np.linalg.lstsq(np.diag(into + out) - W - W.T, into - out, rcond=None)
    must = need >= 0.5
    for a, b in adds: must[a, b] |= together[b] >= 0.5 and need[a, b] >= 0.2     # one of the sources of power is no must, all of them are
    must[people, :] = False
    reach = must | np.eye(n, dtype=bool)                    # who stands on whom, over any number of steps
    for k in range(n): reach |= reach[:, k, None] & reach[None, k, :]
    must &= ~(reach & reach.T) | (order[:, None] < order[None, :])
    high, via = np.ones(n), np.full(n, -1)
    for _ in range(n):                                      # the longest way down; without circles it settles
        was = high.copy()
        for a, b in zip(*np.nonzero(must)):
            if high[a] + 1 > high[b]: high[b], via[b] = high[a] + 1, a
        if (high == was).all(): break
    earth = {at[kind[k]] for k, w in works.items() if k in kind and nodes[k]["kind"] in ("good", "place") and w[0] + w[1] >= 0.5}
    for a in sorted(range(n), key=lambda i: -order[i]):
        if a not in people and (via[a] >= 0 or a in earth): continue
        over = [high[b] for b in range(n) if need[a, b] >= 0.5] or [high[b] for b in range(n) if need[a, b] > 0]
        if over: high[a] = max(1.0, min(over) - (a not in people))
    return np.array([high[at[kind[k]]] for k in ids]), {k: [kinds[i] for i in walk(via, at[kind[k]])] for k in ids}


def walk(via, i):
    while i >= 0:
        yield i
        i = via[i]


class Shock:
    """The rule of ChainShock.cs, for all nodes at once."""

    def __init__(s, n, links):
        s.n, s.a = n, np.array([l["from"] for l in links], int); s.b = np.array([l["to"] for l in links], int)
        s.need, s.months, s.stock = (np.array([l[k] for l in links], float) for k in ("need", "months", "stock"))
        s.group = np.array([l["group"] for l in links], int); s.groups = int(s.group.max()) + 1 if len(links) else 0
        s.of = np.zeros(s.groups, int); s.of[s.group] = s.b

    def run(s, stopped, months=MONTHS):
        dt, steps = 1 / PER, months * PER + 1
        made = np.ones((steps, s.n)); stock = s.stock.copy(); since = np.full(len(s.a), np.nan)
        for t in range(steps):
            was = made[max(0, t - 1)]
            gap = 1 - was[s.a]; feels = gap >= 0.03
            since = np.where(feels & np.isnan(since), t * dt, since)
            living = feels & (stock > 0)
            stock = np.where(living, stock - gap * dt, stock)
            hurt = feels & ~living
            left = np.where(hurt, s.need * gap * 0.5 ** ((t * dt - np.where(np.isnan(since), 0, since)) / np.maximum(0.5, s.months)), 0)
            by = np.bincount(s.group, weights=left, minlength=s.groups)
            can = np.ones(s.n); np.minimum.at(can, s.of, 1 - np.minimum(1, by))
            can[list(stopped)] = 0
            made[t] = can if t == 0 else np.where(can < was, np.maximum(can, was - 0.5), np.minimum(can, was + 0.1 * dt))
        return made


def words(s, n=400): return re.sub(r"\s+", " ", str(s or "")).strip()[:n]


# ---------------------------------------------------------------- what each works on: three questions, asked one at a time
TIERS = {
    "matter": ("Does the daily work of `actor` handle physical matter or raw energy: digging, burning, melting, building, machining, carrying, cooling?",
               ["Its people work with words, numbers, code, pictures or other people; whatever they touch is a screen", "Some of its people run machines or move things, most do not",
                "About half of its work is making or moving physical things", "Most of its people make, move or run physical things", "All of it is physical: mines, wells, furnaces, plants, ships"]),
    "life": ("Does the daily work of `actor` deal with living things: plants, animals, food, bodies, illness, birth, care?",
             ["Nothing it handles is alive or is eaten, and nobody's body is treated", "Living things or food are a small part of what it does",
              "About half of its work is with food, bodies or living things", "Most of its work is with food, bodies or living things", "All of it: farms, animals, meals, hospitals, medicines"]),
    "mind": ("Is the value `actor` makes mostly knowledge: ideas, design, software, science, news, contracts, money as numbers?",
             ["What it sells is raw stuff; anyone with land and machines makes the same", "Know-how helps, but the thing itself is what is paid for",
              "Half of what is paid for is the design or the knowledge in it", "Most of what is paid for is design, software or science, though a thing carries it", "Only knowledge is sold: software, answers, designs, advice, contracts"]),
}


def judge(nodes, ask):
    done = json.load(open(JUDGED, encoding="utf-8")) if os.path.exists(JUDGED) else {}
    key = lambda n: f"{n['name']} | {n.get('does', '')}"
    todo = {key(n): n for n in nodes.values() if key(n) not in done}
    if todo and ask:
        sys.path[:0] = [os.path.join(ROOT, "Tools")]
        import jev
        if not jev.available(): sys.exit("no Jev credential")

        def one(item):
            k, n = item
            state = {"actor": {"name": n["name"], "is_a": n["kind"], "does": n.get("does", ""), "part_of": f"{n.get('chain', '')}: {n.get('step', '')}"}}
            a = jev.call(state, {t: {"type": "score", "instructions": q, "criteria": c} for t, (q, c) in TIERS.items()})["answers"]
            return k, {t: round(float(a[t]["score"]), 4) for t in TIERS}
        with ThreadPoolExecutor(8) as pool:
            for k, v in pool.map(one, todo.items()): done[k] = v
        json.dump(done, open(JUDGED, "w", encoding="utf-8"), indent=0, ensure_ascii=False, sort_keys=True)
        todo = {}
    guess = {"energy": (1, .03, .08), "matter": (1, .02, .05), "food": (.2, 1, .1), "health": (.1, 1, .5), "shelter": (.9, .15, .15), "movement": (1, .03, .25), "defence": (.8, .05, .5), "goods": (.8, .1, .25)}
    out, missing = {}, 0
    for i, n in nodes.items():
        v = done.get(key(n))
        if v is None:
            missing += 1
            m, l, k = guess.get(n.get("chain"), (.15, .02, 1))
        else:
            m, l, k = v["matter"], v["life"], v["mind"]
        m, l, k = max(0, m), max(0, l), max(0, k)
        s = max(1e-6, m + l + k)
        out[i] = [round(m / s, 3), round(l / s, 3), round(k / s, 3)]
    if missing: say(f"{missing} nodes not judged yet: their colour is guessed from their chain (run with --judge)")
    return out


def staying(year=None):
    """Of a hundred dollars through a thing, how many stay there, in one year; and which things lie inside which (and with what part of its leaves)."""
    path = os.path.join(SOURCE, "stays.json")
    if not os.path.exists(path): return {}, []
    d = json.load(open(path, encoding="utf-8"))
    rows, inside = (d["rows"], d["inside"]) if year is None else (d["past"].get(str(year), []), d["pastInside"].get(str(year), []))
    return {r["id"]: r for r in rows}, inside


def leaves(rows, year=None):
    """What stays with each thing, billions of dollars; -1 where nobody looked it up."""
    part, inside = staying(year)
    at = {n["id"]: n for n in rows}
    for n in rows:
        r = part.get(n["id"])
        n["stays"], n["apart"] = round(max(0.0, number(r.get("draw"), number(r.get("share")))) * n["usd"], 3) if r else -1, 0.0
        if r: n["staysBasis"], n["staysSource"], n["staysHow"] = r.get("basis") or "judged", words(r.get("source"), 160), words(r.get("how"), 240)
    whole = {k: n["stays"] for k, n in at.items()}
    for i in inside:
        n, o = at.get(i["id"]), at.get(i["in"])
        if not n or not o or whole[o["id"]] <= 0: continue
        gone = min(number(i.get("share")) * whole[o["id"]], o["stays"])
        o["stays"], o["apart"] = round(o["stays"] - gone, 3), round(o["apart"] + gone, 3)
    return [n["id"] for n in rows if n["stays"] < 0]


def at_home(nodes, part, year, land="America"):
    """
    The past years show one land. A trade that was only counted for the whole world (copper, memory chips) stands there with the land's part
    of all that the world made; a trade whose row says what it counts ("scope") and a single firm stay as they are.
    """
    for n in nodes.values():
        if not part or n.get("zone") != "world" or n.get("scope") or n["kind"] not in ("industry", "good"): continue
        for k in ("revenue", "revenueNow", "operatingIncome", "operatingIncomeNow", "netLoss", "value", "people", "whole", "wholePeople"):
            if isinstance(n.get(k), (int, float)): n[k] = n[k] * part
        n["period"], n["basis"] = f"{year}, {land}'s part, reckoned at {round(100 * part)} of 100 of the world's", "judged"


def build(files, ask, year=None, part=None):
    """The network of one year from its researched rows, and what is left to say about them."""
    nodes, links, other, notes = merge(files)
    every, found = {k: dict(n) for k, n in nodes.items()}, [dict(l) for l in links]
    works = judge(nodes, ask)
    nodes, links, wholes = flatten(nodes, links, notes)
    at_home(nodes, part, year)
    links = streams(links)
    ids = sorted(nodes, key=lambda k: -money(nodes[k]))
    at = {k: i for i, k in enumerate(ids)}
    lev, under = levels(ids, every, [l for l in found if l["from"] not in wholes.get(l["to"], {}) and l["to"] not in wholes.get(l["from"], {})], works)

    chain_at = {}
    chains = []
    for c, name in CHAINS:
        if any(nodes[k].get("chain") == c for k in ids): chain_at[c] = len(chains); chains.append(dict(id=c, name=name, usd=0.0, people=0.0))
    for need in files.get("life", {}).get("needs", []):
        c = need.get("chain") or need.get("id")
        if c in chain_at: chains[chain_at[c]].update(usd=number(need.get("usd")), people=number(need.get("people") or need.get("workers")))

    steps, step_at = [], {}
    for k in ids:
        n = nodes[k]
        key = (n["chain"], words(n["step"]).lower())
        if key not in step_at:
            step_at[key] = len(steps)
            steps.append(dict(id="/".join(key), name=words(n["step"])[:1].upper() + words(n["step"])[1:], chain=chain_at[n["chain"]], level=0.0, usd=0.0, kept=0.0, people=0.0, pay=0.0, _w=0.0))
    rows = []
    rank = collections.Counter()
    for k in ids:
        n, i = nodes[k], at[k]
        s = steps[step_at[(n["chain"], words(n["step"]).lower())]]
        usd, keeps = money(n), kept(n)
        rows.append(dict(id=k, name=words(n["name"], 60), kind=n["kind"], does=words(n.get("does")), why=words(n.get("why")), zone=n.get("zone") or "world",
                         period=words(n.get("revenueNowPeriod") or n.get("period"), 80), basis=n.get("basis") or "measured", source=words(n.get("source")), inside=None,
                         kindOf=n["kindOf"], chain=s["chain"], step=steps.index(s), level=round(float(lev[i]), 3), works=works[k], usd=round(usd, 3), kept=round(keeps, 3),
                         gold=round(max(0.0, keeps - ORDINARY * usd), 3), value=round(number(n.get("value")), 2), people=round(number(n.get("people"))), pay=round(number(n.get("pay"))),
                         growth=round(number(n.get("growth")), 3), gate=0.0, loss=0.0, rank=rank[s["id"]]))
        rank[s["id"]] += 1
        w = max(usd, 0.01)
        s["usd"] += usd; s["kept"] += keeps; s["people"] += number(n.get("people")); s["level"] += w * float(lev[i]); s["_w"] += w
    unknown = leaves(rows, year)
    if unknown: notes.append(f"{len(unknown)} things of which nobody looked up what stays: " + ", ".join(unknown[:12]))
    for s in steps: s["level"] = round(s["level"] / max(1e-9, s.pop("_w")), 3); s.update({k: round(s[k], 2) for k in ("usd", "kept", "people")})

    out, groups = [], {}
    paid = collections.defaultdict(float)
    for l in links: paid[l["to"]] += number(l.get("usd"))
    for l in links:
        s, b, usd = nodes[l["from"]], nodes[l["to"]], number(l.get("usd"))
        # parts of one whole (the sources of power, the shelves of a shop) add up, as makers of one kind do
        g = groups.setdefault((l["to"], "parts" if l.get("adds") else s["kindOf"]), len(groups))
        need = min(1.0, max(0.0, number(l.get("need"))))
        out.append({"from": at[l["from"]], "to": at[l["to"]], "what": words(l.get("what"), 120), "why": words(l.get("why"), 200), "others": words(l.get("others"), 200), "basis": l.get("basis") or "estimate",
                    "source": words(l.get("source"), 200), "usd": round(usd, 4), "need": round(need, 3), "months": round(number(l.get("months"), 12.0), 1), "stock": round(number(l.get("stock")), 2),
                    "ofSeller": round(number(l.get("ofSeller")) or min(1.0, usd / money(s) if money(s) else 0), 4), "ofBuyer": round(number(l.get("ofBuyer")) or min(1.0, usd / money(b) if money(b) else 0), 4),
                    "group": g, "bundle": l["bundle"]})
    # what stands beneath each: the way down of its longest row of needs, at every step the one it needs most
    feeds_ = collections.defaultdict(list)
    for l in out: feeds_[l["to"]].append(l)
    for i, r in enumerate(rows):
        here, path = i, []
        for k in under[ids[i]][1:]:
            best = max((l for l in feeds_[here] if nodes[ids[l["from"]]]["kindOf"] == k), key=lambda l: (l["need"], l["usd"]), default=None)
            if best is None: break
            here = best["from"]; path.append(here)
        r["under"] = path
    shock = Shock(len(ids), out)
    all_usd = np.array([r["usd"] for r in rows])
    for i, r in enumerate(rows):
        feeds = [l for l in out if l["from"] == i]
        r["gate"] = round(max([l["need"] * min(1, l["months"] / 36) for l in feeds], default=0), 3)
        made = shock.run([i], 12)
        r["loss"] = round(float(((1 - made[-1]) * all_usd).sum() - all_usd[i]) / float(all_usd.sum()), 5)
        r["fromAll"] = round(max(0.0, r["usd"] - sum(l["usd"] for l in feeds)), 3)

    gates = []
    for g in files.get("control", {}).get("gates", []):
        on = g.get("on") or []
        for o in ([on] if isinstance(on, str) else on):
            hit = [o] if o in at else [k for k in ids if nodes[k]["kindOf"] == o]
            for h in hit[:6]:
                gates.append(dict(by=str(g.get("who", "")).upper() if str(g.get("who", "")).upper() in ZONES else str(g.get("who", "")), name=words(g.get("what"), 90), what=words(g.get("what"), 120), why=words(g.get("effect"), 240),
                                  kind=words(g.get("kind"), 40), since=words(g.get("since"), 20), source=words(g.get("source"), 160), link=-1, node=at[h], to=words(g.get("to") or "all", 40), strength=round(number(g.get("strength"), 0.5), 2)))
            if not hit: notes.append(f"gate on unknown {o}: {g.get('what', '')[:50]}")

    known = {n["id"]: n for f in files.values() for k in ("companies", "nodes") for n in f.get(k, [])}
    called = lambda i: words((known.get(i) or {}).get("name") or i.replace("-", " "), 60)
    people = {n["id"]: n for n in files.get("control", {}).get("nodes", [])}
    holders = collections.OrderedDict()
    for h in files.get("control", {}).get("holds", []):
        if h.get("of") not in at: continue
        who = str(h["who"]); q = people.get(who, {})
        o = holders.setdefault(who, dict(id=who, name=called(who) if who in known else words(who.replace("-", " ").title(), 60), kind=q.get("kind", "fund"), role=words(q.get("does"), 120), why="", source=words(h.get("source"), 160), usd=0.0, say=0.0, holds=[]))
        worth = number(nodes[h["of"]].get("value")); own, vote = number(h.get("owns")), number(h.get("votes"), number(h.get("owns")))
        o["holds"].append(dict(node=at[h["of"]], owns=round(own, 4), votes=round(vote, 4), usd=round(own * worth, 2), how=words(h.get("how"), 160)))
        o["usd"] = round(o["usd"] + own * worth, 2)
        o["say"] = round(max(o["say"], min(1.0, vote / 0.5)), 3)
    # what they decide, in words. Someone may steer without owning a share (a central bank, a board), and someone may steer an owner.
    for s in files.get("control", {}).get("steers", []):
        on = [k for o in s.get("of", []) for k in ([o] if o in at else [i for i in ids if nodes[i]["kindOf"] == o][:6])]
        who = [w for w in [s["who"]] + (s.get("with") or []) if w in holders] or [o for o in s.get("of", []) if o in holders][:1]
        if not who and on:
            q = people.get(s["who"], {}); who = [s["who"]]
            holders[s["who"]] = dict(id=s["who"], name=words(s.get("name"), 60), kind=q.get("kind", "fund"), role=words(q.get("does"), 120), why="", source=words(s.get("source"), 160), usd=0.0, say=0.0, holds=[])
        for w in who:
            o = holders[w]
            o.setdefault("steers", []).append(dict(by="" if words(s["name"], 60) == o["name"] else words(s["name"], 60), on=[at[k] for k in on], decides=words(s.get("decides"), 240), limits=words(s.get("limits"), 240), alone=round(number(s.get("alone")), 2), source=words(s.get("source"), 160)))
            o["say"] = round(max(o["say"], number(s.get("alone"))), 3)
    for o in holders.values(): o["holds"].sort(key=lambda h: -h["usd"])
    holders = sorted(holders.values(), key=lambda o: -o["usd"])

    classes = [dict(name=words(c.get("who") or c.get("name"), 60), zone=c.get("zone") or "world", set=words(c.get("set")), source=words(c.get("source"), 160), people=number(c.get("people")), owns=number(c.get("owns") or c.get("usd")),
                    ofPeople=number(c.get("ofPeople")), ofWealth=number(c.get("wealth")), ofShares=number(c.get("shares"))) for c in files.get("control", {}).get("classes", [])]
    dollar = [dict(node=at[d["node"]], keeps=number(d.get("keeps")), pays=number(d.get("pays")), passes=number(d.get("passes")), how=words(d.get("how"), 240)) for d in files.get("peak", {}).get("dollar", []) if d.get("node") in at]
    # money that is no payment for goods: what is put into a node to make it grow, and what its owners and its state take out. A row that is a
    # part of a larger one ("within") takes its amount out of that one, so nothing is counted twice.
    ends = lambda i: at.get(i, next((at[k] for k in ids if nodes[k]["kindOf"] == i), -1))
    parts_of = collections.defaultdict(float)
    for l in other:
        if l.get("within"): parts_of[l["within"]] += number(l.get("usd"))
    flows, same = collections.defaultdict(list), set()
    for l in other:
        giver, taker = l.get("moneyFrom"), l.get("moneyTo")
        if not giver or not taker: giver, taker = (l["from"], l["to"]) if l["flow"] == "capital" else (l["to"], l["from"])
        usd = number(l.get("usd")) - parts_of.get(f"{l['from']}>{l['to']}", 0.0)
        if usd <= 0.05 or (giver, taker, l["flow"]) in same: continue
        same.add((giver, taker, l["flow"]))
        row = dict(what=words(l.get("what"), 120), why=words(l.get("why"), 240), usd=round(usd, 2), period=words(l.get("period"), 60), basis=l.get("basis") or "estimate", source=words(l.get("source"), 160))
        if l["flow"] == "capital":
            flows["rain"].append(dict(row, to=ends(taker), taker=called(taker), by=giver, name=called(giver), node=at.get(giver, -1), whole=taker in wholes))
        else:
            flows["rise"].append(dict(row, **{"from": ends(giver)}, giver=called(giver), by=taker, name=called(taker), node=at.get(taker, -1), kind=l["flow"], whole=giver in wholes))
    return dict(asOf=words(files["peak"].get("asOf")), gdp=WORLD, chains=chains, steps=steps, nodes=rows, links=out, gates=gates, holders=holders, classes=classes, dollar=dollar,
                rain=sorted(flows["rain"], key=lambda f: -f["usd"]), rise=sorted(flows["rise"], key=lambda f: -f["usd"])), notes


def write(data, path):
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    json.dump(data, open(path, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    return f"-> {path} ({os.path.getsize(path) // 1024} kB)"


def past(ask, checking, path):
    """The six years of the past, each by the rule of today. Money is that of its year, and so is all it is measured against."""
    source = os.path.join(SOURCE, "eras.json")
    if not os.path.exists(source): return
    order, moments = {c: i for i, (c, _) in enumerate(CHAINS)}, []
    for e in json.load(open(source, encoding="utf-8"))["eras"]:
        net, notes = build(era(e), ask, e["year"], e.get("partOfWorld"))
        rows, at = net["nodes"], {n["id"]: i for i, n in enumerate(net["nodes"])}
        ids = [c["id"] for c in net["chains"]]
        for n in rows: n["chain"], n["step"] = order[ids[n["chain"]]], -1
        top = max(n["level"] for n in rows)
        moments.append(dict(year=e["year"], land=e.get("land", "USA"), gdp=number(e.get("gdp")), peak=words(e["peak"]), line=words(e.get("line")), why=words(e.get("why")), peaks=[at[k] for k in e.get("peakIds", []) if k in at],
                            nodes=rows, links=net["links"], holders=net["holders"], classes=net["classes"]))
        first = max(range(len(rows)), key=lambda i: (rows[i]["level"], rows[i]["usd"]))
        say(f"{e['year']}: {len(rows)} trades, {len(net['links'])} links, {top:.0f} steps: " + " < ".join([rows[first]["name"]] + [rows[k]["name"] for k in rows[first]["under"]]))
        if checking: check(rows, net["links"], notes)
    say("the past", write(dict(moments=moments), path))


ZONES = set("CAN USA MEX LAC BRA GBR EU27 AFR REU MEA SAU RUS IND SAS CHN SEA TWN KOR OCE JPN".split())


def check(rows, links, notes):
    for n in notes: print("note ", n)
    spend = collections.defaultdict(float)
    for l in links: spend[l["to"]] += l["usd"]
    for i, r in enumerate(rows):
        if r["usd"] and spend[i] > 1.05 * r["usd"]: print(f"money {r['name']}: pays {spend[i]:.1f} of {r['usd']:.1f} that comes in")
        got = sum(l["usd"] for l in links if l["from"] == i)
        if r["usd"] and got > 1.15 * r["usd"]: print(f"money {r['name']}: is paid {got:.1f}, has sales of {r['usd']:.1f}")
        if not any(l["from"] == i or l["to"] == i for l in links): print(f"alone {r['name']}")
    print("what stands beneath the first:", " < ".join([rows[top]["name"]] + [rows[k]["name"] for k in rows[top]["under"]]) if (top := max(range(len(rows)), key=lambda i: rows[i]["level"])) is not None else "")
    print("top by level:", ", ".join(f"{r['name']} {r['level']:.2f}" for r in sorted(rows, key=lambda r: -r["level"])[:24]))
    print("leaves:", f"{sum(r['stays'] for r in rows if r['stays'] > 0):.0f}bn stay in all;", ", ".join(f"{r['name']} {r['stays']:.0f}" for r in sorted(rows, key=lambda r: -r["stays"])[:16]))
    print("gold:", ", ".join(f"{r['name']} {r['gold']:.0f}" for r in sorted(rows, key=lambda r: -r["gold"])[:20]))
    print("loss if it stops, after a year:", ", ".join(f"{r['name']} {100 * r['loss']:.1f}%" for r in sorted(rows, key=lambda r: -r["loss"])[:24]))


def main():
    p = argparse.ArgumentParser(); p.add_argument("--out", default=OUT); p.add_argument("--past", default=PAST); p.add_argument("--judge", action="store_true"); p.add_argument("--check", action="store_true")
    a = p.parse_args()
    data, notes = build(read(), a.judge)
    # the app counts chains by the order they stand in: today's has them all, so the past can point into it
    if [c["id"] for c in data["chains"]] != [c for c, _ in CHAINS]: sys.exit("a chain has no trade today")
    say(f"{len(data['nodes'])} nodes, {len(data['links'])} links (from {len({l['bundle'] for l in data['links']})} found), {len(data['steps'])} steps, {len(data['chains'])} chains, "
        f"{len(data['gates'])} gates, {len(data['holders'])} holders, {len(data['classes'])} classes", write(data, a.out))
    if a.check: check(data["nodes"], data["links"], notes)
    past(a.judge, a.check, a.past)


if __name__ == "__main__":
    main()
