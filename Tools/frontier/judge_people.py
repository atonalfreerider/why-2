#!/usr/bin/env python3
"""Jev places each of the most-followed people (Assets/Resources/Data/social/people.json) in a land and names what they are known for,
from their public name and one-line description only. Answers are cached in people-judged.json; build.py reads them.

    python3 Tools/frontier/judge_people.py
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [os.path.join(ROOT, "Tools"), HERE]
import jev  # noqa: E402
from zones import REGION, WORD, ZONES  # noqa: E402

OUT = os.path.join(HERE, "people-judged.json")
FIELDS = {
    "music": "Sings, raps, plays or writes music, or is a music group",
    "film_and_television": "Acts in or makes films, series or television shows, or hosts them",
    "sport": "Plays, coaches or is a team in a sport",
    "politics": "Holds or held public office, leads a movement, or comments on politics for a living",
    "business": "Founded, runs or owns a company",
    "internet_creator": "Became known by posting videos, streams or pictures online",
    "fashion_and_modelling": "Models, designs clothes or is known for looks and style",
    "religion": "Preaches or leads a faith",
    "ideas_and_letters": "Writes, teaches, reports or does science",
    "royalty_or_family": "Known first for the family they were born or married into",
}


def ask(part):
    q = {}
    for i, p in part:
        who = f"{p['name']}: {p['desc'] or 'no description'}"
        lands = REGION.get(p["region"], [z[0] for z in ZONES])
        if len(lands) > 1:
            q[f"land_{i}"] = {"type": "choice", "instructions": f"{who}. Where is this person or group from?", "criteria": {WORD[z[0]]: z[2] for z in ZONES if z[0] in lands}}
        q[f"field_{i}"] = {"type": "choice", "instructions": f"{who}. What is this person or group best known for?", "criteria": FIELDS}
    r = jev.call("Widely followed public figures. Each question names one of them with a one-line public description.", q)["answers"]
    back = {v: k for k, v in WORD.items()}
    out = {}
    for i, p in part:
        land, sure = REGION["us"][0], 1.0
        if f"land_{i}" in r:
            a = r[f"land_{i}"]; land, sure = back[a["choice"]], a["probabilities"][a["choice"]]
        a = r[f"field_{i}"]
        out[p["handle"]] = {"name": p["name"], "land": land, "landP": round(sure, 2), "field": a["choice"], "fieldP": round(a["probabilities"][a["choice"]], 2)}
    return out


def main():
    people = json.load(open(os.path.join(ROOT, "Assets/Resources/Data/social/people.json"), encoding="utf-8"))["people"]
    done = json.load(open(OUT, encoding="utf-8")) if os.path.exists(OUT) else {}
    todo = [(i, p) for i, p in enumerate(people) if p["handle"] not in done]
    if todo and not jev.available():
        sys.exit("no Jev credential")
    parts = [todo[i:i + 24] for i in range(0, len(todo), 24)]
    failed = []
    for got in jev.ask_each(ask, parts, 6, lambda part: f"{len(part)} people from {part[0][1]['handle']} on", failed):
        done.update(got)
        json.dump(done, open(OUT, "w", encoding="utf-8"), indent=0, ensure_ascii=False)
    jev.stop_if_failed(failed, len(parts), OUT)
    print(f"{len(done)} people judged ({len(todo)} new)")


if __name__ == "__main__":
    main()
