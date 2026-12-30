"""The test laid down in PLAN.md: does a push that spreads through the graph go the way things went after sixty past shocks?

    python3 Tools/graph/test/shocks.py gather DIR    puts the four gathered files together into shocks.json
    python3 Tools/graph/test/shocks.py ask           asks Jev (blind to the readings) and writes coded.json
    python3 Tools/graph/test/shocks.py               scores and writes result.json
"""
import collections
import json
import pathlib
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent), str(HERE.parents[1])]
import players  # noqa: E402
import pushes  # noqa: E402

CASES, CODED, RESULT = HERE / "shocks.json", HERE / "coded.json", HERE / "result.json"
LEVELS = ("person", "firm", "state")
STRUCK = 0.6
WHO = {"person": "the people of that place", "firm": "the firms of that place", "state": "the state or states concerned"}


def gather(folder):
    out = []
    for area in ("war", "money", "machines", "people"):
        for s in json.loads((pathlib.Path(folder) / f"shocks-{area}.json").read_text(encoding="utf-8"))["shocks"]:
            out.append({"id": s["id"], "area": area, "name": s["name"], "where": s["where"], "from": s["from"], "to": s["to"], "what": s["what"],
                        "readings": [{k: r.get(k) for k in ("level", "outcome", "change", "size", "span", "against", "who", "source", "url", "opened")} for r in s["readings"]]})
    head = {"note": "Past shocks and what was measured afterwards, gathered and read again on 30 December 2026 by helpers who did not know the graph. change: 1 up, -1 down, 0 no change found."}
    CASES.write_text(json.dumps(head)[:-1] + ',\n "shocks": [\n' + ",\n".join("  " + json.dumps(s, ensure_ascii=False) for s in out) + "\n ]}\n", encoding="utf-8")
    print(len(out), "shocks,", sum(len(s["readings"]) for s in out), "readings")


def cases():
    return json.loads(CASES.read_text(encoding="utf-8"))["shocks"]


def words(level, i):
    o = next(o for o in players.OUTCOMES[level] if o[0] == i)
    return f"{o[1]} ({o[2]})"


def ask():
    from jev import ask_whole, call_jev, written

    def request(s):
        q = {}
        for level in LEVELS:
            for o in players.OUTCOMES[level]:
                for way, word in ((1, "raise"), (-1, "lower")):
                    q[f"{level}:={o[0]}|{way}"] = {
                        "type": "noul", "instructions": f"Did `event.what` itself {word} this at once, for {WHO[level]}: {words(level, o[0])}",
                        "criteria": {"true": f"The change described in `event.what` is directly a change of this thing, or cannot happen without {'raising' if way > 0 else 'lowering'} it in the same moment.",
                                     "false": "It could follow later or by a detour, or the event has nothing to do with it."}}
        q["good"] = {"type": "noul", "instructions": f"Was `event.what` good news for those whom it struck?",
                     "criteria": {"true": "Most of those whom it struck would have been glad of it at the time.", "false": "Most of those whom it struck would have been harmed or frightened by it at the time."}}
        return {"event": {"name": s["name"], "where": s["where"], "years": f"{s['from']} to {s['to']}", "what": s["what"]}}, q

    def request_out(s):
        q = {}
        for k, r in enumerate(s["readings"]):
            q[str(k)] = {"type": "noul", "instructions": f"In the ten years after `event`, did this go up for {WHO[r['level']]}, compared with before or with places that had no such event: {words(r['level'], r['outcome'])}",
                         "criteria": {"true": "It went up.", "false": "It went down."}}
        return {"event": {"name": s["name"], "where": s["where"], "years": f"{s['from']} to {s['to']}", "what": s["what"]}}, q

    S = cases()
    take = lambda req: (lambda s: {k: round(float(v["noul"]), 3) for k, v in call_jev(*req(s)).items()})
    first = ask_whole(take(request), S, 8, lambda s: s["id"], request, str(CODED) + ".first")
    outright = ask_whole(take(request_out), S, 8, lambda s: s["id"], request_out, str(CODED) + ".out")
    head = {"note": "Jev, 30 December 2026. struck: chance that the event itself raised (|1) or lowered (|-1) the outcome at once; good: good news; outright: chance that the reading went up."}
    rows = [{"id": s["id"], "good": f.pop("good"), "struck": {k: v for k, v in f.items() if v >= 0.2}, "outright": [o[str(k)] for k in range(len(s["readings"]))]} for s, f, o in zip(S, first, outright)]
    CODED.write_text(json.dumps(head)[:-1] + ',\n "shocks": [\n' + ",\n".join("  " + json.dumps(r) for r in rows) + "\n ]}\n", encoding="utf-8")
    written(str(CODED) + ".first")
    written(str(CODED) + ".out")


def first_push(c):
    push = collections.Counter()
    for k, v in c["struck"].items():
        o, way = k.split("|")
        if v >= STRUCK:
            push[o] += int(way)
    return {k: float(np.sign(v)) for k, v in push.items() if v}


def score(guess, S, keep=lambda s, r, k: True):
    """share of readings with the right direction, each shock weighing the same; a guess of 0 counts one half"""
    per, n = [], 0
    for s in S:
        hits = []
        for k, r in enumerate(s["readings"]):
            if r["change"] and keep(s, r, k):
                g = guess(s, r, k)
                hits.append(0.5 if g == 0 else float(np.sign(g) == np.sign(r["change"])))
        if hits:
            per.append(np.mean(hits))
            n += len(hits)
    return (float(np.mean(per)) if per else float("nan")), n, len(per)


def main():
    S = cases()
    C = {c["id"]: c for c in json.loads(CODED.read_text(encoding="utf-8"))["shocks"]}
    first = {s["id"]: first_push(C[s["id"]]) for s in S}
    spread = {s["id"]: pushes.spread(first[s["id"]]) for s in S}
    key = lambda r: f"{r['level']}:={r['outcome']}"
    changes = [r["change"] for s in S for r in s["readings"]]
    common = 1 if changes.count(1) >= changes.count(-1) else -1
    guesses = {
        "the graph": lambda s, r, k: spread[s["id"]][key(r)] if abs(spread[s["id"]][key(r)]) > 1e-9 else 0,
        "all the same": lambda s, r, k: common,
        "good news, bad news": lambda s, r, k: C[s["id"]]["good"] - 0.5,
        "asked outright": lambda s, r, k: C[s["id"]]["outright"][k] - 0.5,
    }
    near = lambda s, r, k: key(r) in first[s["id"]]
    parts = {"all": lambda s, r, k: True, "not struck at once": lambda s, r, k: not near(s, r, k), "struck at once": near}
    out = {"shocks": len(S), "readings": len(changes), "up": changes.count(1), "down": changes.count(-1), "none": changes.count(0),
           "shocks without a first push": sum(not first[s["id"]] for s in S), "right": {}}
    for part, keep in parts.items():
        out["right"][part] = {g: [round(v, 3), n, m] for g, f in guesses.items() for v, n, m in [score(f, S, keep)]}
    # the ends of the links dealt out anew
    rng, by_chance = np.random.default_rng(30), {p: [] for p in parts}
    names = pushes.names()
    for _ in range(500):
        ends = list(rng.permutation(len(pushes.LINKS)))
        dealt = [(a, pushes.LINKS[j][1], w, "") for (a, b, w, _), j in zip(pushes.LINKS, ends)]
        sp = {i: pushes.spread(first[i], dealt) for i in first}
        for p, keep in parts.items():
            by_chance[p].append(score(lambda s, r, k: sp[s["id"]][key(r)] if abs(sp[s["id"]][key(r)]) > 1e-9 else 0, S, keep)[0])
    for p in parts:
        b = np.array(by_chance[p])
        out["right"][p]["links by chance"] = [round(float(b.mean()), 3), round(float(np.quantile(b, 0.95)), 3), round(float((b < out["right"][p]["the graph"][0]).mean()), 3)]
    # how sure is the difference? shocks drawn again
    boot, ids = [], np.arange(len(S))
    for _ in range(2000):
        pick = [S[i] for i in rng.choice(ids, len(S))]
        boot.append([score(guesses[g], pick)[0] for g in ("the graph", "good news, bad news", "all the same")])
    boot = np.array(boot)
    out["the graph, 9 in 10"] = [round(float(q), 3) for q in np.quantile(boot[:, 0], [0.05, 0.95])]
    out["graph less good news, 9 in 10"] = [round(float(q), 3) for q in np.quantile(boot[:, 0] - boot[:, 1], [0.05, 0.95])]
    out["graph less all the same, 9 in 10"] = [round(float(q), 3) for q in np.quantile(boot[:, 0] - boot[:, 2], [0.05, 0.95])]
    # does a larger push foretell better?
    size = [(abs(spread[s["id"]][key(r)]), float(np.sign(spread[s["id"]][key(r)]) == np.sign(r["change"]))) for s in S for r in s["readings"] if r["change"] and abs(spread[s["id"]][key(r)]) > 1e-9]
    size.sort()
    third = len(size) // 3
    out["by size of the push"] = {n: [round(float(np.mean([h for _, h in part])), 3), len(part)] for n, part in (("small", size[:third]), ("middle", size[third:-third]), ("large", size[-third:]))}
    per = collections.defaultdict(list)
    for s in S:
        for r in s["readings"]:
            if r["change"]:
                per[key(r)].append(float(np.sign(spread[s["id"]][key(r)]) == np.sign(r["change"])))
    out["by outcome"] = {k: [round(float(np.mean(v)), 2), len(v)] for k, v in sorted(per.items(), key=lambda t: -len(t[1]))}
    RESULT.write_text(json.dumps(out, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps(out, indent=1, ensure_ascii=False))


if __name__ == "__main__":
    if sys.argv[1:2] == ["gather"]:
        gather(sys.argv[2])
    elif sys.argv[1:] == ["ask"]:
        ask()
    else:
        main()
