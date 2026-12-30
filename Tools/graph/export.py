"""Writes the graph of causes for the app: Assets/Resources/Data/graph/graph.json.

    python3 Tools/graph/export.py            works everything out and writes it (about half a minute)
    python3 Tools/graph/export.py --check    says whether the file is what would be written

What stands in it:
    laws      246 laws of the book and the one open step between matter and life (laws.py), sixteen more rules (rules.py)
    players   a person, an organisation, a swarm, a state; ten wants and fears each; eight things each that can get better or worse
    causes    some 550 causes at their level, each between the wants and fears it works through and the outcome it lifts or lowers
    named     44 firms and 29 states between getting smaller and getting bigger: now, 2027, 2029
    goods     fifteen streams of what swarms buy, with the throat of each
    coming    what is foretold for the lines of swarms in 2027 (Tools/laws/swarms, locked), on the card of the swarm

The size of a body is what rests on it. Every law counts one, every want or fear one, a kind of player four, a cause among people a
fifth; each hands its count down to what it stands on, in equal parts. So a law is large because much stands on it, near or far, and
not because somebody finds it important. `size` is the radius that goes with that count: the disc on the screen grows with the count.
"""
import collections
import hashlib
import json
import math
import pathlib
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path[:0] = [str(HERE), str(ROOT / "Tools")]
import causes  # noqa: E402
import judge  # noqa: E402
import laws as own  # noqa: E402
import layout  # noqa: E402
import named  # noqa: E402
import players  # noqa: E402
import pushes  # noqa: E402
import rules  # noqa: E402
import flows  # noqa: E402
import streams  # noqa: E402

OUT = ROOT / "Assets/Resources/Data/graph/graph.json"
MOMENTS = ROOT / "Assets/Resources/Data/causes.json"
TIER = {"matter": 0, "life": 1, "mind": 2}
CAUSE, PLAYER = 0.2, 4.0
# since when a rule that is not in the book of laws has been at work (years ago)
SINCE = {"many-judges": 2500, "vote-each-step": 1, "talk-overhead": 10000, "agents-help-or-hurt": 1, "agent-contagion": 2, "critical-middleman": 5000,
         "two-sellers-cost": 5000, "entry-cuts-toll": 5000, "price-scatter": 5000, "learning-prices": 5, "pay-the-checker": 500, "good-name-premium": 5000,
         "two-sided-price": 700, "bet-a-fraction": 5000, "pay-for-certainty": 680, "queue-patience": 5000}
GROUPS = [
    ("person", "People", "What lifts and lowers a single life."),
    ("firm", "Organisations", "What makes firms and other organisations grow or shrink."),
    ("swarm", "Swarms", "What keeps a swarm of agents running, and what stops it."),
    ("state", "States", "What holds a state up, and what brings it down."),
    ("names", "By name", "44 large firms and 29 states, between getting smaller and getting bigger."),
    ("streams", "Streams", "What swarms buy. Gold walls: few can supply it. Gold behind them: money that small sellers really take."),
]


def r3(p):
    return [round(float(x), 3) for x in p]


def graph():
    """nodes {id: dict}, links [(below, above, kind, why, part, sign)] without places"""
    B, nodes, links = judge.book(), {}, []
    moments = {m["id"]: m["yearsAgo"] for m in json.loads(MOMENTS.read_text(encoding="utf-8"))["nodes"]}
    stands = {**own.STANDS_ON}
    for i in own.order():
        if i in B:
            b = B[i]
            nodes[i] = {"id": i, "kind": "law", "level": "", "tier": TIER[b["tier"]], "name": b["name"], "says": b["says"], "ago": b.get("ago") if b.get("ago") is not None else -1}
        else:
            o = own.OPEN[i]
            nodes[i] = {"id": i, "kind": "open", "level": "", "tier": TIER[o["tier"]], "name": o["name"], "says": o["says"], "title": o.get("title", ""), "ago": o.get("ago", 4000000000)}
    for i, r in rules.RULES.items():
        nodes[i] = {"id": i, "kind": "rule", "level": "", "tier": 2, "ago": SINCE[i], **{k: r[k] for k in ("name", "says", "title", "who", "line", "said", "measured", "breaks", "source", "url")},
                    "signs": [{"sign": a, "means": b} for a, b in r["signs"]], "grade": r["grade"]}
        stands[i] = r["on"]
    for child, on in stands.items():
        links += [(p, child, "stands", why, 1.0, 1) for p, why in on.items()]
    name = lambda x, level: x if ":" in x or x in nodes else f"{level}:{x}"
    for level, p in players.PLAYERS.items():
        ago = 0 if p["moment"] == "now" else moments[p["moment"]]
        nodes[level] = {"id": level, "kind": "player", "level": level, "tier": 2, "ago": ago, **{k: p[k] for k in ("name", "says", "left", "right", "weights_how")}}
        if level == "swarm":
            nodes[level]["coming"] = coming()
        for i, title, side, share, says, on, face in players.drives(level):
            d = f"{level}:{i}"
            nodes[d] = {"id": d, "kind": "drive", "level": level, "tier": 2, "ago": ago, "name": title, "says": says, "side": 1 if side == "want" else -1, "share": round(share, 3), "faces": f"{level}:{face}"}
            links += [(x, d, "stands", why, 1.0, 1) for x, why in on.items()]
            links.append((d, level, "moves", "", round(share, 3), 1 if side == "want" else -1))
        for i, title, says, feeds, quiets in players.OUTCOMES[level]:
            o = f"{level}:={i}"
            nodes[o] = {"id": o, "kind": "outcome", "level": level, "tier": 2, "ago": ago, "name": title, "says": says, "side": 0}
            links += [(o, f"{level}:{d}", "feeds", "", s, 1) for d, s in feeds.items()] + [(o, f"{level}:{d}", "quiets", "", s, -1) for d, s in quiets.items()]
    for c in causes.causes()[0]:
        level, i = c["level"], f"{c['level']}:*{c['id']}"
        nodes[i] = {"id": i, "kind": "cause", "level": level, "tier": 2, "ago": nodes[level]["ago"], "name": c["name"], "says": c["says"], "side": c["sign"], "strength": c["strength"], "grade": c["grade"],
                    "acts": c["acts"], "found": c["size"], "how": c["how"], "against": c["against"], "source": c["source"], "url": c["url"], "for": f"{level}:={c['effect']}"}
        links += [(x, i, "works", why, 1.0, 1) for x, why in zip(c["laws"], c["whys"])]
        links += [(f"{level}:{d['id']}", i, "through", "", round(d["share"], 2), 1) for d in c["drives"]]
        links.append((i, f"{level}:={c['effect']}", "acts", "", round(c["strength"] / 3, 2), c["sign"]))
    links += [(a, b, "push", why, abs(w), 1 if w > 0 else -1) for a, b, w, why in pushes.LINKS]
    for s in streams.streams():
        i = f"good:{s['id']}"
        nodes[i] = {"id": i, "kind": "good", "level": "swarm", "tier": 2, "ago": 0, **{k: s[k] for k in ("name", "says", "few", "open", "giant", "room", "pay", "number", "source", "url")},
                    "sellers": [{"name": w["name"], "sells": w["sells"], "price": w["price"], "income": streams.INCOME.get(w["id"], ""), "url": w["url"]} for w in s["who"]],
                    "taken": flows.taken(s["id"]), "paid": flows.paid(s["id"]),
                    "past": [{"name": q["name"], "text": q["throat"], "since": q["since"] or 0, "broke": q["broke_by"] or "", "url": q["url"]} for q in s["past"]]}
        links += [(f"swarm:{d}", i, "stream", "", share, 1 if any(d == w[0] and w[2] == "want" for w in players.drives("swarm")) else -1) for d, share in s["push"].items()]
        links += [(x, i, "works", why, 1.0, 1) for x, why in s["rules"].items()]
    for kind, rows in (("firm", named.firms()), ("state", named.states())):
        largest = [max(r["size"][k] for r in rows) for k in range(3)]
        for r in rows:
            i = f"name:{r['id']}"
            nodes[i] = {"id": i, "kind": "named", "level": kind, "tier": 2, "ago": 0, "name": r["name"], "says": "",
                        "when": [{"at": named.WHEN[k], "growth": round(r["growth"][k], 4), "sold": r["size"][k], "tone": named.tone(r["size"][k], largest[k]), "says": r["said"][k]} for k in range(3)]}
    lost = [(a, b, k) for a, b, k, *_ in links if a not in nodes or b not in nodes]
    if lost:
        sys.exit(f"links to nowhere: {lost[:10]}")
    return nodes, links


# what each forecast on swarms is called on the card, and how its numbers are written (Tools/laws/swarms/ahead.py)
AHEAD = {
    "x402-organic-usd": ("Real sales over the payment protocol x402, in 30 days", "$"),
    "x402-organic-sellers": ("Sellers who really earn there", ""),
    "mcp-registry-servers": ("Tools in the official list for agents", ""),
    "mcp-npm-downloads": ("Downloads of the tool kit in a month", ""),
    "openrouter-agentic-token-share": ("Of 100 words machines work on, those sent by agents (OpenRouter)", ""),
    "cloudflare-bot-html-share": ("Of 100 pages asked for on the web, those asked by bots (Cloudflare)", ""),
    "kpmg-agents-building": ("Of 100 large American firms, those that build or run agents (KPMG)", ""),
    "adyen-agentic-share": ("Of 100 online payments, those made by an agent (Adyen, end of November)", ""),
}


def plain(v, sign):
    """1,080,000 is "$1.1 million", 401,300 is "400,000", 95.9 is "96", 0.8 stays"""
    for lim, word in ((1e9, " billion"), (1e6, " million")):
        if v >= lim:
            x = v / lim
            return f"{sign}{round(x, -1 if x >= 100 else 0):.0f}{word}" if x >= 20 else f"{sign}{x:.1f}".removesuffix(".0") + word
    if v < 10:
        return f"{sign}{v:.1f}".removesuffix(".0")
    step = 10 ** max(0, math.floor(math.log10(v)) - 1)
    return f"{sign}{round(v / step) * step:,.0f}"


def coming():
    """The lines of swarms: now, June and the end of 2027, as locked on 30 December 2026."""
    F = json.loads((ROOT / "Tools/laws/swarms/forecasts-2027.json").read_text(encoding="utf-8"))["lines"]
    said = {"2027-05-31": "May 2027", "2027-06-30": "June 2027", "2027-11-30": "November 2027", "2027-12-31": "December 2027"}
    return [{"name": name, "now": ("under " if i == "adyen-agentic-share" else "") + plain(F[i]["now"], sign), "why": F[i]["why"], "url": F[i]["url"],
             "then": [{"at": said[t["at"]], "middle": plain(t["middle"], sign), "low": plain(t["low"], sign), "high": plain(t["high"], sign)} for t in F[i]["then"]]} for i, (name, sign) in AHEAD.items()]


UP = ("stands", "works", "through", "moves")            # the kinds of links that mean "cannot do without"


def carried(nodes, links):
    """{id: count that rests on it} and {id: (laws above it, causes above it)}"""
    below, above = collections.defaultdict(list), collections.defaultdict(list)
    for a, b, kind, *_ in links:
        if kind in UP and nodes[b]["kind"] != "good":
            below[b].append(a)
            above[a].append(b)
    order, state = [], {}

    def visit(x):
        stack = [(x, iter(below[x]))]
        state[x] = 1
        while stack:
            y, it = stack[-1]
            for z in it:
                if state.get(z) == 1:
                    sys.exit(f"a ring: {z} and {y}")
                if z not in state:
                    state[z] = 1
                    stack.append((z, iter(below[z])))
                    break
            else:
                state[y] = 2
                order.append(y)
                stack.pop()

    for x in nodes:
        if x not in state:
            visit(x)
    count = {x: {"player": PLAYER, "cause": CAUSE, "outcome": 0.0, "named": 0.0, "good": 0.0}.get(n["kind"], 1.0) for x, n in nodes.items()}
    reach = {x: set() for x in nodes}
    for x in reversed(order):
        for y in below[x]:
            count[y] += count[x] / len(below[x])
            reach[y] |= reach[x] | {x}
    laws = {x for x, n in nodes.items() if n["kind"] in ("law", "rule", "open")}
    people = {x for x, n in nodes.items() if n["kind"] == "cause"}
    return count, {x: (len(r & laws), len(r & people)) for x, r in reach.items()}


# half the height of the heads that stand over names, in units of the graph (the app: CgHeads.High is the whole height, CgPlaces.Unit = 0.8 one unit)
HEAD = {"firm": 0.5 * 1.35 / 0.8, "state": 0.5 * 1.75 / 0.8}


#: So many players are named while "By name" is open (CgNames says as many), and what their names take there, in units of the graph at the distance
#: from which the open group is seen: the breadth of a letter, what the plate adds on each side, the height of a line with the gap over it, and the
#: gap the app keeps between two names (measured in the app: a name of n letters is 7 n + 14.6 px broad, the gap is 8.5 px).
SAID = {"wide": {"firm": 12, "state": 8}, "tall": {"firm": 6, "state": 4}}
LETTER = {"wide": (0.058, 0.062, 0.19, 0.075), "tall": (0.084, 0.09, 0.24, 0.09)}


def cloud(rows, shape, level, head, when):
    """The players by name as a cloud over their kind: from left to right how fast they grow (as large as before stands left of the head, for most grow), the
    largest lowest. Whoever finds the place taken settles as near to it as there is room. The head is an upright oval none of them may touch, and under each
    of the largest there is room for its name."""
    broad = {"wide": {"firm": 3.6, "state": 2.9}, "tall": {"firm": 2.1, "state": 1.8}}[shape][level]
    dx, dy = np.meshgrid(np.arange(-1.8, 1.81, 0.03), np.arange(0, 3.61, 0.03))
    cost = (1.5 * dx) ** 2 + dy ** 2
    tall = HEAD[level]
    out, taken = {}, []

    def clear(x, y, more):
        return (x / (0.80 * tall + more)) ** 2 + (y / (tall + more + 0.06)) ** 2 > 1

    for k, r in enumerate(sorted(rows, key=lambda r: -r["when"][when]["sold"])):
        size = r["sizes"][when]
        named_ = k < SAID[shape][level]
        half, line = (0.5 * LETTER[shape][0] * len(r["name"]) + LETTER[shape][1], LETTER[shape][2]) if named_ else (0, 0)
        x, y = (named.along(level, r["when"][when]["growth"]) - 0.35) * broad + dx, 0.62 + size + dy
        free = clear(x, y, size)
        if named_:
            # the app keeps names off the box round the head (CgNames.Lay; its breadth is CgHeads.Broad), and the head's own name stands beside it
            foot = y - size - line
            free &= (np.abs(x) - half > 0.72 * tall + 0.08) | (foot > tall + 0.08)
            free &= foot > 0.6 * tall
        for a, b, s, h, l in taken:
            # stone from stone; the name of either from the stone of the other; name from name
            free &= (x - a) ** 2 + (y - b) ** 2 > ((size + s) * 1.12 + 0.03) ** 2
            if h:
                gx, gy = np.abs(x - a) - h, np.abs(y - (b - s - 0.5 * l)) - 0.5 * l
                free &= np.maximum(gx, 0) ** 2 + np.maximum(gy, 0) ** 2 > (size + 0.02) ** 2
            if named_:
                gx, gy = np.abs(x - a) - half, np.abs(y - size - 0.5 * line - b) - 0.5 * line
                free &= np.maximum(gx, 0) ** 2 + np.maximum(gy, 0) ** 2 > (s + 0.02) ** 2
            if h and named_:
                free &= (np.abs(x - a) > half + h + LETTER[shape][3]) | (np.abs(y - size - 0.5 * line - (b - s - 0.5 * l)) > 0.5 * (line + l) + 0.02)
        best = np.unravel_index(np.where(free, cost, np.inf).argmin(), cost.shape)
        taken.append((x[best], y[best], size, half, line))
        out[r["id"]] = (head[0] + x[best], head[1] + y[best], head[2] + 0.18 * math.sin(2.4 * k))
    return out


def necks(shape, head, goods, place):
    """The throats: under and beside the head of the swarm, outside its fan, in the order in which their wants and fears stand around it."""
    turn = lambda i: math.atan2(sum(s * -(place[d][1] - head[1]) for d, s in goods[i].items()), sum(s * (place[d][0] - head[0]) for d, s in goods[i].items()))
    order = sorted(goods, key=turn)
    far, flat, first, last = ((3.05, 3.85), 1.12, 2, 122) if shape == "wide" else ((2.75, 3.55), 0.52, 8, 128)
    out = {}
    for k, i in enumerate(order):
        a, r = math.radians(first + (last - first) * k / (len(order) - 1)), far[k % 2]
        out[i] = (head[0] + r * flat * math.cos(a), head[1] - r * math.sin(a), head[2] - 0.35 + 0.25 * (k % 3 - 1))
    return out


def _laws(job):
    return layout.laws(*job[:2], shapes=(job[2],))


def _crown(job):
    return layout.crown(*job)


def build():
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(8) as pool:
        return _build(pool)


def _build(pool):
    nodes, links = graph()
    count, above = carried(nodes, links)
    lawlike = [i for i, n in nodes.items() if n["kind"] in ("law", "rule", "open")]
    stands = [(a, b) for a, b, kind, *_ in links if kind == "stands" and nodes[a]["kind"] in ("law", "rule", "open") and nodes[b]["kind"] in ("law", "rule", "open")]
    at, top, size = {}, {}, {}
    for a, b, c in pool.map(_laws, [([(i, nodes[i]["tier"], count[i]) for i in lawlike], stands, shape) for shape in layout.SHAPE]):
        at.update(a), top.update(b), size.update(c)
    for i in lawlike:
        nodes[i].update(size=round(float(size[i]), 4), wide=r3(at["wide"][i]), tall=r3(at["tall"][i]))
    for i, n in nodes.items():
        n["count"] = round(count[i], 1)
        n["laws"], n["people"] = above[i]
        if n["kind"] == "player":
            n["size"] = 0.34
        elif n["kind"] == "drive":
            n["size"] = round(0.055 + 0.26 * n["share"], 4)
        elif n["kind"] == "outcome":
            n["size"] = 0.085
        elif n["kind"] == "cause":
            n["size"] = round((0.026 + 0.017 * n["strength"]) * (0.85 if n["grade"] == "weak" else 1), 4)
        elif n["kind"] == "good":
            n["size"] = round(0.05 + 0.16 * (1 - n["few"]), 4)     # half the width of the neck
        elif n["kind"] == "named":
            most = 797.0 if n["level"] == "firm" else 44555.0
            n["sizes"] = [round(0.03 + 0.17 * math.sqrt(w["sold"] / most), 4) for w in n["when"]]
            n["size"] = n["sizes"][0]
    through = collections.defaultdict(dict)
    for a, b, kind, why, part, sign in links:
        if kind == "through":
            through[b][a] = part
    jobs = []
    for shape in layout.SHAPE:
        for level in players.PLAYERS:
            hx, hy, hz = layout.SHAPE[shape][level]
            head = (hx, top[shape] + hy, hz)
            nodes[level][shape] = r3(head)
            drives = [i for i, n in nodes.items() if n["kind"] == "drive" and n["level"] == level]
            rows = [(i, k % 5, nodes[i]["side"], nodes[i]["size"]) for k, i in enumerate(drives)]
            outcomes = [i for i, n in nodes.items() if n["kind"] == "outcome" and n["level"] == level]
            mine = [(i, n["size"], n["side"], n["strength"], through[i], n["for"]) for i, n in nodes.items() if n["kind"] == "cause" and n["level"] == level]
            jobs.append((shape, head, rows, outcomes, mine))
    for job, (opened, shut) in zip(jobs, pool.map(_crown, jobs)):
        for i in opened:
            nodes[i][job[0]], nodes[i][job[0] + "Open"] = r3(shut[i]), r3(opened[i])
    for shape in layout.SHAPE:
        for level in ("firm", "state"):
            rows = [n for n in nodes.values() if n["kind"] == "named" and n["level"] == level]
            for k in range(3):
                for i, p in cloud(rows, shape, level, nodes[level][shape], k).items():
                    nodes[i]["when"][k][shape] = r3(p)
        push = {i: {a: part for a, b, kind, why, part, sign in links if kind == "stream" and b == i} for i, n in nodes.items() if n["kind"] == "good"}
        for i, p in necks(shape, nodes["swarm"][shape], push, {d: nodes[d][shape + "Open"] for d in nodes if d.startswith("swarm:") and nodes[d]["kind"] == "drive"}).items():
            nodes[i][shape] = r3(p)
    result = json.loads((HERE / "test/result2.json").read_text(encoding="utf-8"))
    book = {"note": "Written by Tools/graph/export.py. What rests on what: laws below, players above. Do not edit by hand.",
            "made": "2026-12-30",
            "top": {s: round(top[s], 3) for s in top},
            "groups": [{"id": a, "name": b, "says": c, "many": sum(1 for n in nodes.values() if (n["kind"] == "cause" and n["level"] == a) or (a == "names" and n["kind"] == "named") or (a == "streams" and n["kind"] == "good"))} for a, b, c in GROUPS],
            "tested": {"links": round(result["both"][0], 2), "news": round(result["good news, bad news"]["both"][0], 2), "shocks": result["both"][2],
                       "says": "Tried on 71 past shocks: the links foretold the direction no better than knowing whether the news was good or bad (71 against 70 of 100). They show ways, they are no forecast."},
            "nodes": list(nodes.values()),
            "links": [{"from": a, "to": b, "kind": k, **({"why": why} if why else {}), **({"part": part} if part != 1.0 else {}), **({"sign": sign} if sign != 1 else {})} for a, b, k, why, part, sign in links]}
    return book


def written(book):
    head = json.dumps({k: v for k, v in book.items() if k not in ("nodes", "links")}, ensure_ascii=False)[:-1]
    rows = lambda key: f'"{key}": [\n' + ",\n".join(json.dumps(x, ensure_ascii=False, separators=(",", ":")) for x in book[key]) + "\n]"
    return head + ",\n" + rows("nodes") + ",\n" + rows("links") + "}\n"


if __name__ == "__main__":
    book = build()
    text = written(book)
    if sys.argv[1:] == ["--check"]:
        if not OUT.exists() or OUT.read_text(encoding="utf-8") != text:
            sys.exit("graph.json is not what would be written: run python3 Tools/graph/export.py")
        print("graph.json is up to date")
        sys.exit()
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(text, encoding="utf-8")
    kinds = collections.Counter(n["kind"] for n in book["nodes"])
    print(len(book["nodes"]), "nodes", dict(kinds), "|", len(book["links"]), "links", dict(collections.Counter(l["kind"] for l in book["links"])), "|", len(text) // 1024, "KB |", hashlib.sha256(text.encode()).hexdigest()[:12], "| top", book["top"])
    for n in sorted((n for n in book["nodes"] if n["kind"] in ("law", "rule", "open")), key=lambda n: -n["count"])[:32]:
        print(f"  {n['count']:6.1f} r {n['size']:.3f} laws {n['laws']:3} people {n['people']:3} {'RGB'[n['tier']]} {n['id']:22} {n['name']}")
