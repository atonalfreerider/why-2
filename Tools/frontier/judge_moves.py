#!/usr/bin/env python3
"""Jev reads each dated move between states (Assets/Resources/Data/economy/global.json, events) and says what it was: opening or
withholding, done together or by one side, a reply or a first move. What follows from that (gave, withheld, answered in kind) is
decided here in code. Only the public event's name, date and quoted claim are sent. The 91 tariff rounds need no judgment: which
rate moved, and which way, is in the numbers (build_power.py). Answers are cached in moves-judged.json.

    python3 Tools/frontier/judge_moves.py
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [os.path.join(ROOT, "Tools"), HERE]
import jev  # noqa: E402

OUT = os.path.join(HERE, "moves-judged.json")
NAME = {"USA": "United States", "CHN": "China", "EU27": "European Union", "DEU": "Germany", "GBR": "United Kingdom", "CAN": "Canada", "MEX": "Mexico",
        "JPN": "Japan", "KOR": "South Korea", "TWN": "Taiwan", "IND": "India", "BRA": "Brazil", "SAU": "Saudi Arabia", "RUS": "Russia",
        "ROW": "a country outside the list"}
YES, NO = 0.7, 0.3


def questions(e):
    parties = [NAME[p] for p in e["parties"]]
    q = {
        "together": {"type": "noul", "instructions": "Did the states in `event` do this together, as a deal, a pact or an alliance?",
                     "criteria": {"true": "They signed, agreed or joined something", "false": "One side did it to another, or they fought"}},
        "opens": {"type": "noul", "instructions": "Does `event` open trade, lower a barrier or give a state something it wants?",
                  "criteria": {"true": "Tariffs are cut, supplies released, money or protection promised", "false": "Nothing is given: trade, goods or safety get scarcer"}},
        "withholds": {"type": "noul", "instructions": "Does `event` put a cost on a state or keep something from it?",
                      "criteria": {"true": "A tariff, a ban, a sanction, a blockade or an attack", "false": "A deal or help without a penalty"}},
        "reply": {"type": "noul", "instructions": "Is `event` an answer to something another state did first?",
                  "criteria": {"true": "It retaliates, returns a favour or ends a dispute the other side began", "false": "It starts something new"}},
        "hit_back": {"type": "noul", "instructions": "Within `event`, did the state on the receiving end answer with a penalty of its own?",
                     "criteria": {"true": "It put its own tariff, ban or attack in place", "false": "It took the blow, gave in, or there was no blow"}},
    }
    if len(parties) > 1:
        q["first"] = {"type": "choice", "instructions": "Which state acted first in `event`?", "criteria": {n: f"{n} made the first move" for n in dict.fromkeys(parties)}}
    return q


def ask(e):
    state = {"event": {"name": e["name"], "kind": e["kind"], "began": e["start"], "states": [NAME[p] for p in e["parties"]], "what_happened": e.get("claim") or e.get("quote") or ""}}
    if e.get("end"): state["event"]["ended"] = e["end"]
    a = jev.call(state, questions(e))["answers"]
    out = {k: round(a[k]["noul"], 2) for k in ("together", "opens", "withholds", "reply", "hit_back")}
    if "first" in a:
        back = {NAME[p]: p for p in reversed(e["parties"])}
        out["first"], out["firstP"] = back[a["first"]["choice"]], round(a["first"]["probabilities"][a["first"]["choice"]], 2)
    else: out["first"], out["firstP"] = e["parties"][0], 1.0
    return e["id"], out


def decide(j):
    """The truth table: what the move was, and whether it was answered in kind."""
    costs, opens, deal = j["withholds"] >= YES, j["opens"] >= YES, j["together"] >= YES
    if costs and (opens or deal): move = "mixed"                              # a deal at a price
    elif costs: move = "withheld"
    elif opens or deal and j["withholds"] <= NO: move = "given"
    else: move = "unclear"
    return move, "answered" if j["hit_back"] >= YES else "not answered" if j["hit_back"] <= NO else "unclear"


def main():
    events = json.load(open(os.path.join(ROOT, "Assets/Resources/Data/economy/global.json"), encoding="utf-8"))["events"]
    done = json.load(open(OUT, encoding="utf-8")) if os.path.exists(OUT) else {}
    todo = [e for e in events if e["id"] not in done]
    if todo and not jev.available(): sys.exit("no Jev credential")
    failed = []
    def save():
        for j in done.values(): j["move"], j["inKind"] = decide(j)
        jev.save(OUT, done, indent=0, ensure_ascii=False)
    for key, out in jev.ask_each(ask, todo, 8, lambda e: e["id"], failed): done[key] = out; save()
    save()
    jev.stop_if_failed(failed, len(todo), OUT)
    print(f"{len(done)} moves judged ({len(todo)} new)")
    for e in events:
        d = done[e["id"]]
        print(f"{e['id'][:26]:26} {d['move']:9} {d['inKind']:13} first={d['first']:5}{d['firstP']:.2f} together={d['together']:.2f} opens={d['opens']:.2f} withholds={d['withholds']:.2f} reply={d['reply']:.2f} back={d['hit_back']:.2f}")


if __name__ == "__main__":
    main()
