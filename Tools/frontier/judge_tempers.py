#!/usr/bin/env python3
"""Jev judges the temper of companies and states, with the three settings the app gives every person: how far they look ahead, how
much they stake on things that may fail, and how much of what they do is guarding against others. Only public facts are sent. The
three are kept apart; what follows from them (who presses, who guards) is worked out in code. Cached in tempers-judged.json.

    python3 Tools/frontier/judge_tempers.py
"""
import json
import os
import sys
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [os.path.join(ROOT, "Tools"), HERE]
import jev  # noqa: E402

OUT = os.path.join(HERE, "tempers-judged.json")
AHEAD = ["Lives from one quarter or election to the next", "Plans two or three years ahead", "Builds things that pay back in about ten years", "Works toward aims a generation away"]
BOLD = ["Repeats what already works", "Tries small new things beside its main business", "Puts a large part of its money into things that may fail", "Stakes its existence on one bet"]
GUARD = ["Hardly thinks about rivals or attackers", "Keeps ordinary defences", "Many of its moves answer a rival or a threat", "Most of what it does is meant to stop others from taking what it has"]


def questions(what):
    return {
        "ahead": {"type": "score", "instructions": f"How far ahead does `{what}` plan and invest?", "criteria": AHEAD},
        "bold": {"type": "score", "instructions": f"How much does `{what}` stake on things that may fail?", "criteria": BOLD},
        "guard": {"type": "score", "instructions": f"How much of what `{what}` does is meant to protect it from rivals or attackers?", "criteria": GUARD},
    }


def value(o):
    return o.get("value") if isinstance(o, dict) else o


def read(a):
    # the position 0..3 as a share, with how sure Jev was of it
    out = {}
    for k in ("ahead", "bold", "guard"):
        out[k], out[k + "P"] = round(a[k]["score"] / 3, 3), round(a[k].get("confidence", 0), 2)
    return out


def company(c):
    s = {"company": {"name": c["name"], "country": c["country"], "industry": value(c["industry"]), "sells": value(c.get("sells")), "founded": value(c.get("founded")),
                     "worth_billion_usd": value(c["marketValue"]), "revenue_billion_usd": value(c.get("revenue")), "profit_billion_usd": value(c.get("netIncome")), "employees": value(c.get("employees"))}}
    s["company"] = {k: v for k, v in s["company"].items() if v is not None}
    return "company:" + c["id"], read(jev.call(s, questions("company"))["answers"])


def state(z, name, f):
    s = {"state": {"name": name, "kind": value(f.get("kindOfState")), "democracy_0_to_1": value(f.get("electoralDemocracyIndex")), "public_spending_percent_of_income": value(f.get("governmentSpending")),
                   "military_spending_billion_usd": value(f.get("militarySpending")), "nuclear_warheads": value(f.get("nuclearWarheads"))}}
    s["state"] = {k: v for k, v in s["state"].items() if v is not None}
    return "state:" + z, read(jev.call(s, questions("state"))["answers"])


def main():
    from zones import NAMES
    items = json.load(open(os.path.join(HERE, "research/companies.json"), encoding="utf-8"))["items"]
    zones = json.load(open(os.path.join(HERE, "research/states.json"), encoding="utf-8"))["zones"]
    done = json.load(open(OUT, encoding="utf-8")) if os.path.exists(OUT) else {}
    if not jev.available():
        sys.exit("Live Jev calls are unavailable: no key. The cached judgments stay as they are.")
    jobs = [(company, (c,)) for c in items if "company:" + c["id"] not in done] + [(state, (z, NAMES[z], f)) for z, f in zones.items() if "state:" + z not in done]
    failed = []

    def run(j):
        try:
            return j[0](*j[1])
        except Exception as e:                      # a failed call is no judgment
            failed.append(str(e)[:120])
            return None

    with ThreadPoolExecutor(8) as pool:
        for r in pool.map(run, jobs):
            if r: done[r[0]] = r[1]; jev.save(OUT, dict(sorted(done.items())), indent=0)
    jev.save(OUT, dict(sorted(done.items())), indent=0)
    print(len(done), "judged,", len(failed), "failed", failed[:3])


if __name__ == "__main__":
    main()
