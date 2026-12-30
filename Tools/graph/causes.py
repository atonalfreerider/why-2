"""The hundreds of further causes at the human end: what lifts or lowers one of the eight things that count for a person, an
organisation, a swarm or a state (players.OUTCOMES), each with its size, how sure it is, what speaks against it and a source.

They come from two gatherings: causes-*.json (30 December 2026: 110 for each kind of player, every row read again by a second
reader) and the tested ideas on who wins (Tools/laws/wins/data/ideas.json, December 2026), brought into the same form. Where
both hold the same cause, the better tested row stays and names the other.

Jev judges three things here, code decides:
    same      do two rows about the same outcome speak of the same cause?
    law       which rule of the graph does the work in this cause? (a choice among the rules of life and mind, then a yes or no
              for the four likeliest)
    acts      can one do this oneself, or does it happen to one?

    python3 Tools/graph/causes.py gather DIR       merges the gathered files into Tools/graph/data/causes-raw.json
    python3 Tools/graph/causes.py ask              asks Jev and writes Tools/graph/data/causes-judged.json
    python3 Tools/graph/causes.py edit DIR         merges what the four editors wrote into Tools/graph/data/causes-edited.json
    python3 Tools/graph/causes.py                  prints what came of it

The editors (30 December 2026, one for each kind of player) had Jev's answers before them. They gave every cause one voice, put it on
the outcome that was measured, and named the rule at work with a reason of at most nine words. Their word stands where it differs from
Jev's; `causes()` says how often it does.
"""
import collections
import json
import pathlib
import re
import sys

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path[:0] = [str(HERE), str(ROOT / "Tools")]
import judge  # noqa: E402
import laws as own  # noqa: E402
import players  # noqa: E402

RAW, JUDGED, EDITED = HERE / "data/causes-raw.json", HERE / "data/causes-judged.json", HERE / "data/causes-edited.json"
LEVELS = ("person", "firm", "swarm", "state")
GRADE = {"well": 3, "part": 2, "weak": 1, "fell": 0}
KEEP = ("id", "cause", "effect", "sign", "says", "size", "strength", "grade", "drives", "how", "cases", "against", "source", "url", "opened")
SAME, WORKS = 0.75, 0.6
# looked at after the editing: no effect was found, or the row speaks of something else
OUT = {("state", "joblessness-no-insurgency"): "no rise in attacks was found", ("state", "both-sides-nuclear"): "no effect was found"}
SMALL = {("state", "corporate-tax-cut"), ("state", "development-aid"), ("state", "fiscal-rules"), ("state", "return-to-average"), ("firm", "growth-rarely-lasts"),
         ("firm", "blue-ocean"), ("person", "exercise-for-mind"), ("person", "show-luxury-labels"), ("swarm", "chat-channel-for-coders")}   # next to nothing: strength 1, weak


def gather(folder):
    folder = pathlib.Path(folder)
    rows, wrong = [], []
    for level in LEVELS:
        files = [(f, "new") for f in sorted((folder / "research").glob(f"causes-{level}-*.json"))]
        older = folder / f"work/ideas/{level}-causes.json"
        files += [(older, "ideas")] if older.exists() else []
        seen, pairs = set(), {d[0]: d[2] for d in players.drives(level)}
        outcomes = {o[0] for o in players.OUTCOMES[level]}
        for f, kind in files:
            for x in json.loads(f.read_text(encoding="utf-8"))["rows"]:
                r = {k: x[k] for k in KEEP if k in x}
                r["id"] = re.sub(r"[^a-z0-9]+", "-", x["id"].lower()).strip("-")
                if r["id"] in seen:
                    r["id"] += "-2"
                seen.add(r["id"])
                r["drives"] = [{"id": d["id"], "share": round(float(d["share"]), 2)} for d in x["drives"] if d["id"] in pairs]
                r.update(level=level, of=kind, sign=1 if x["sign"] > 0 else -1, strength=int(x["strength"]))
                if x["effect"] not in outcomes or not r["drives"] or x["grade"] not in GRADE or len(r["drives"]) != len(x["drives"]):
                    wrong.append((level, r["id"], x["effect"], x["drives"]))
                    if x["effect"] not in outcomes or not r["drives"]:
                        continue
                rows.append(r)
    RAW.parent.mkdir(exist_ok=True)
    head = {"note": "Causes at the level of a person, an organisation, a swarm and a state, gathered 29 and 30 December 2026. sign: +1 raises the effect. "
                    "strength: 1 small, 2 middle, 3 large, judged. grade: well, part, weak, fell. of: new or ideas (Tools/laws/wins)."}
    write(RAW, head, "rows", rows)
    print(len(rows), "rows;", collections.Counter((r["level"], r["of"]) for r in rows), "\nto look at:", wrong)


def write(path, head, key, rows):
    lines = ",\n".join("  " + json.dumps(r, ensure_ascii=False) for r in rows)
    path.write_text(json.dumps(head, ensure_ascii=False)[:-1] + f',\n "{key}": [\n' + lines + "\n ]}\n", encoding="utf-8")


def raw():
    return json.loads(RAW.read_text(encoding="utf-8"))["rows"]


def outcome(level, i):
    o = next(o for o in players.OUTCOMES[level] if o[0] == i)
    return f"{o[1]}: {o[2]}"


WHO = {"person": "a person", "firm": "an organisation, such as a firm", "swarm": "a swarm of AI agents that works, buys and sells for its owner", "state": "a state"}


def told(r):
    return {"for": WHO[r["level"]], "cause": r["cause"], "what happens": r["says"], "what it raises" if r["sign"] > 0 else "what it lowers": outcome(r["level"], r["effect"]),
            "how it works": r["how"]}


def pool():
    """The rules that can do the work in a cause among people: all rules of mind, and those rules of life that stand below them or
    speak of bodies and behaviour."""
    B = judge.book()
    return [x for x in own.order() if x in B and B[x]["tier"] in ("mind", "life")]


def ask():
    from jev import ask_whole, available, call_jev, written
    if not available():
        sys.exit("No credential for Jev on this machine.")
    B, rows = judge.book(), raw()
    ids = pool()

    # 1. the same cause twice
    pairs = []
    for level in LEVELS:
        for o in players.OUTCOMES[level]:
            mine = [r for r in rows if r["level"] == level and r["effect"] == o[0]]
            pairs += [(a["id"], b["id"], level) for i, a in enumerate(mine) for b in mine[i + 1:]]
    by = {(r["level"], r["id"]): r for r in rows}
    near = [(a, b, v) for a, b, v in pairs if alike(by[v, a], by[v, b])]

    def request_same(job):
        q = {}
        for a, b, v in job:
            x, y = by[v, a], by[v, b]
            q[f"{v}|{a}|{b}"] = {"type": "noul", "instructions": f"Do these two notes speak of the same cause? First: \"{x['cause']}\": {x['says']} Second: \"{y['cause']}\": {y['says']}",
                                 "criteria": {"true": "Somebody who acts on the first would be doing the same thing as somebody who acts on the second.",
                                              "false": "They name different things that one can do or that can happen, even if both work on the same outcome."}}
        return {"notes": "Each question holds two short notes from studies on what helps or harms people, organisations, states or programs."}, q

    groups = [near[i:i + 25] for i in range(0, len(near), 25)]
    same = {}
    for a in ask_whole(lambda j: {k: round(float(v["noul"]), 3) for k, v in call_jev(*request_same(j)).items()}, groups, 8, lambda j: j[0][0], request_same, str(JUDGED) + ".same"):
        same.update(a)

    # 2. the rule that does the work
    options = {judge.plain(B[i]["name"]): judge.plain(B[i]["says"])[:170] for i in ids}
    named = {judge.plain(B[i]["name"]): i for i in ids}

    def request_law(r):
        return {"cause": told(r)}, {"rule": {"type": "choice", "instructions": "Which of these general rules is at work in `cause`: the one that somebody would name who explains to a friend why this cause has this effect?",
                                             "criteria": options},
                                    "acts": {"type": "noul", "instructions": f"Is `cause.cause` something that {WHO[r['level']]} can decide to do?",
                                             "criteria": {"true": "It is a choice or an action of its own.", "false": "It happens to it: a trait it was born with, the weather, what others or chance do."}}}

    def one_law(r):
        a = call_jev(*request_law(r))
        p = a["rule"].get("probabilities") or a["rule"].get("options") or {}
        top = sorted(p.items(), key=lambda t: -t[1])[:4]
        return {"top": [[named[k], round(float(v), 3)] for k, v in top], "acts": round(float(a["acts"]["noul"]), 3)}

    first = ask_whole(one_law, rows, 8, lambda r: r["id"], request_law, str(JUDGED) + ".law")

    def request_works(job):
        r, f = job
        q = {}
        for i, p in f["top"]:
            q[i] = {"type": "noul", "instructions": f"Is this general rule at work in `cause`? The rule: {judge.words(B[i])}",
                    "criteria": {"true": "The rule explains why this cause has this effect; without it the effect would be missing or much smaller.",
                                 "false": "The rule speaks of something else, or only sounds alike."}}
        return {"cause": told(r)}, q

    def one_works(job):
        return {k: round(float(v["noul"]), 3) for k, v in call_jev(*request_works(job)).items()}

    second = ask_whole(one_works, list(zip(rows, first)), 8, lambda j: j[0]["id"], request_works, str(JUDGED) + ".works")
    out = [{"level": r["level"], "id": r["id"], "acts": f["acts"], "laws": sorted([[i, p, s[i]] for i, p in f["top"]], key=lambda t: -t[2])} for r, f, s in zip(rows, first, second)]
    head = {"note": "Jev, 30 December 2026. laws: [rule, how likely as the one best rule, how likely that it is at work at all]; acts: the player can decide it; same: how likely that two rows speak of the same cause.",
            "same": same}
    write(JUDGED, head, "rows", out)
    for k in ("same", "law", "works"):
        written(str(JUDGED) + "." + k)


STOP = set("a an the of to and or in on for by with from at as is are be being having than more less not its own one who that which after before into over up out".split())


def bag(r):
    w = re.findall(r"[a-z]+", (r["cause"] + " " + r["says"]).lower())
    return {x[:6] for x in w if x not in STOP}


def alike(a, b):
    x, y = bag(a), bag(b)
    return len(x & y) >= 2


def edit(folder):
    rows = []
    for level in LEVELS:
        for r in json.loads((pathlib.Path(folder) / f"{level}-edited.json").read_text(encoding="utf-8"))["rows"]:
            rows.append({"level": level, **{k: r[k] for k in ("id", "name", "effect", "sign", "drives", "rules", "same_as")}})
    write(EDITED, {"note": "The causes edited on 30 December 2026 by four editors: name on the screen, outcome, sign, wants and fears it works through, rules at work with a reason, better twin."}, "rows", rows)
    print(len(rows), "edited")


def causes():
    """The causes that stand in the graph: rows that fell or say the same as a better one are left out."""
    judged = {(x["level"], x["id"]): x for x in json.loads(JUDGED.read_text(encoding="utf-8"))["rows"]}
    edited = {(x["level"], x["id"]): x for x in json.loads(EDITED.read_text(encoding="utf-8"))["rows"]}
    rows = raw()
    out, left = [], []
    for r in rows:
        k = (r["level"], r["id"])
        e = edited.get(k)
        if r["grade"] == "fell" or r["strength"] <= 0 or k in OUT or e is None:
            left.append((k, OUT.get(k, "it fell")))
            continue
        if e["same_as"] and not edited[r["level"], e["same_as"]]["same_as"]:
            left.append((k, "the same as " + e["same_as"]))
            continue
        j = judged[k]
        r = dict(r, name=e["name"], effect=e["effect"], sign=1 if e["sign"] > 0 else -1, drives=e["drives"], laws=[x["id"] for x in e["rules"]], whys=[x["why"] for x in e["rules"]], acts=j["acts"] >= 0.5)
        if k in SMALL:
            r.update(strength=1, grade="weak")
        out.append(r)
    return out, left


def agree():
    """How often the editors' rule is also the one that Jev thinks likeliest, or among its four"""
    judged = {(x["level"], x["id"]): x for x in json.loads(JUDGED.read_text(encoding="utf-8"))["rows"]}
    first = among = n = 0
    for c in causes()[0]:
        if c["laws"]:
            four = [i for i, p, w in sorted(judged[c["level"], c["id"]]["laws"], key=lambda t: -t[1])]
            n, first, among = n + 1, first + (c["laws"][0] == four[0]), among + (c["laws"][0] in four)
    return n, first, among


if __name__ == "__main__":
    if sys.argv[1:2] == ["gather"]:
        gather(sys.argv[2])
        sys.exit()
    if sys.argv[1:] == ["ask"]:
        ask()
    if sys.argv[1:2] == ["edit"]:
        edit(sys.argv[2])
    C, left = causes()
    print(len(C), "causes stand;", len(left), "left out")
    print(collections.Counter(r["level"] for r in C), collections.Counter(r["grade"] for r in C))
    print("without a rule:", sum(not r["laws"] for r in C), "; can be done oneself:", sum(r["acts"] for r in C))
    print(collections.Counter(i for r in C for i in r["laws"]).most_common(25))
    print("with a rule, the same as Jev's first, among Jev's four:", agree())
