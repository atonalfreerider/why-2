"""Second round of the test (PLAN.md): the first push is asked for in two parts, and the causes of the graph join in.

    python3 Tools/graph/test/round2.py ask       asks Jev, blind to the readings, and writes coded2.json
    python3 Tools/graph/test/round2.py open      compares the four ways on the half that was looked at
    python3 Tools/graph/test/round2.py closed    scores the way that was chosen on the other half, once
"""
import hashlib
import json
import pathlib
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent), str(HERE.parents[1])]
import causes  # noqa: E402
import players  # noqa: E402
import pushes  # noqa: E402
import shocks  # noqa: E402

CODED, RESULT = HERE / "coded2.json", HERE / "result2.json"
STRUCK, CASE = 0.5, 0.7
half = lambda i: int(hashlib.sha256(i.encode()).hexdigest(), 16) % 2


def event(s):
    return {"name": s["name"], "where": s["where"], "years": f"{s['from']} to {s['to']}", "what": s["what"]}


def ask():
    from jev import ask_whole, call_jev, written
    C = [c for c in causes.causes()[0] if c["level"] in shocks.LEVELS]

    def request(s):
        q = {}
        for level in shocks.LEVELS:
            for o in players.OUTCOMES[level]:
                k = f"{level}:={o[0]}"
                q[k + "|hit"] = {"type": "noul", "instructions": f"Did `event.what` itself change this, right then, for {shocks.WHO[level]}: {o[1]} ({o[2]})",
                                 "criteria": {"true": "The event is itself a change of this thing, or changed it in the same moment.",
                                              "false": "It could change later or by a detour, or the event has nothing to do with it."}}
                q[k + "|way"] = {"type": "choice", "instructions": f"`event.what` happened. Which way does that push this for {shocks.WHO[level]}: {o[1]} ({o[2]})",
                                 "criteria": {"more_or_better": "There is more of it, or it is better than before.", "less_or_worse": "There is less of it, or it is worse than before."}}
        return {"event": event(s)}, q

    def request_case(job):
        s, part = job
        return {"event": event(s)}, {f"{c['level']}:{c['id']}": {
            "type": "noul", "instructions": f"Is `event` a case of this, on the scale of a country or a region: \"{c['cause']}\"? In studies elsewhere: {c['says']}",
            "criteria": {"true": "What happened in `event.what` is an instance of this cause, for many of those concerned.",
                         "false": "It is something else, its opposite, or only in the same field."}} for c in part}

    S = shocks.cases()
    first = ask_whole(lambda s: call_jev(*request(s)), S, 8, lambda s: s["id"], request, str(CODED) + ".first")
    parts = [C[i:i + 80] for i in range(0, len(C), 80)]
    jobs = [(s, p) for s in S for p in parts]
    second = ask_whole(lambda j: {k: round(float(v["noul"]), 3) for k, v in call_jev(*request_case(j)).items()}, jobs, 8, lambda j: j[0]["id"], request_case, str(CODED) + ".case")
    rows = []
    for i, (s, a) in enumerate(zip(S, first)):
        hit = {}
        for level in shocks.LEVELS:
            for o in players.OUTCOMES[level]:
                k = f"{level}:={o[0]}"
                w = a[k + "|way"].get("probabilities") or a[k + "|way"].get("options")
                hit[k] = [round(float(a[k + "|hit"]["noul"]), 3), round(float(w["more_or_better"]) - float(w["less_or_worse"]), 3)]
        case = {}
        for j in range(len(parts)):
            case.update({k: v for k, v in second[i * len(parts) + j].items() if v >= 0.5})
        rows.append({"id": s["id"], "hit": hit, "case": case})
    head = {"note": "Jev, 30 December 2026, second round. hit: [chance that the event itself changed the outcome, better less worse]; case: chance that the event is a case of this cause of the graph."}
    CODED.write_text(json.dumps(head)[:-1] + ',\n "shocks": [\n' + ",\n".join("  " + json.dumps(r) for r in rows) + "\n ]}\n", encoding="utf-8")
    written(str(CODED) + ".first")
    written(str(CODED) + ".case")


def forecasts(way, weight):
    """{shock: {outcome: number}} for one of the four ways"""
    C2 = {c["id"]: c for c in json.loads(CODED.read_text(encoding="utf-8"))["shocks"]}
    good = {c["id"]: c["good"] for c in json.loads(shocks.CODED.read_text(encoding="utf-8"))["shocks"]}
    by = {f"{c['level']}:{c['id']}": c for c in causes.causes()[0]}
    out = {}
    for s in shocks.cases():
        push = {}
        for k, (hit, turn) in C2[s["id"]]["hit"].items():
            if hit >= STRUCK:
                push[k] = push.get(k, 0) + hit * turn
        if "cause" in way:
            seen = {(r.get("url") or "").split("#")[0] for r in s["readings"]}
            for k, p in C2[s["id"]]["case"].items():
                c = by.get(k)
                if c and p >= CASE and (c.get("url") or "").split("#")[0] not in seen:
                    o = f"{c['level']}:={c['effect']}"
                    push[o] = push.get(o, 0) + c["sign"] * c["strength"] / 3 * p
        sp = pushes.spread(push)
        out[s["id"]] = {k: v + (weight * 2 * (good[s["id"]] - 0.5) if "news" in way else 0) for k, v in sp.items()}
    return out


def right(way, weight, which):
    F = forecasts(way, weight)
    S = [s for s in shocks.cases() if which is None or half(s["id"]) == which]
    return shocks.score(lambda s, r, k: F[s["id"]][f"{r['level']}:={r['outcome']}"], S)


def news(which):
    good = {c["id"]: c["good"] for c in json.loads(shocks.CODED.read_text(encoding="utf-8"))["shocks"]}
    return shocks.score(lambda s, r, k: good[s["id"]] - 0.5, [s for s in shocks.cases() if which is None or half(s["id"]) == which])


WAYS = [("struck", 0), ("struck cause", 0)] + [(w, x) for w in ("struck news", "struck cause news") for x in (0.1, 0.2, 0.4, 0.8)]

if __name__ == "__main__":
    if sys.argv[1] == "ask":
        ask()
    elif sys.argv[1] == "open":
        print("good news, bad news", [round(x, 3) for x in news(0)])
        for w, x in WAYS:
            print(f"{w:20} {x}", [round(v, 3) for v in right(w, x, 0)])
    elif sys.argv[1] == "closed":
        way, weight = sys.argv[2], float(sys.argv[3])
        out = {"way": way, "weight": weight, "open half": right(way, weight, 0), "closed half": right(way, weight, 1), "both": right(way, weight, None),
               "good news, bad news": {"open half": news(0), "closed half": news(1), "both": news(None)}}
        RESULT.write_text(json.dumps(out, indent=1) + "\n", encoding="utf-8")
        print(json.dumps(out, indent=1))
