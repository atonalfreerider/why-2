#!/usr/bin/env python3
"""Gaps and nonsense in states.json (order R23, part A). Exit code 1 if anything is wrong."""
import datetime as dt
import json
import pathlib
import sys

d = json.loads((pathlib.Path(__file__).parent / "states.json").read_text(encoding="utf-8"))
bad = []
today = dt.date.fromisoformat(d["read"])
day = dt.date.fromisoformat
classes = ["closed autocracy", "electoral autocracy", "electoral democracy", "liberal democracy"]
ids = [r["id"] for r in d["rows"]]
if len(ids) != len(set(ids)):
    bad.append("an id twice")
if sorted(ids) != d["together"]:
    bad.append("rows are not the union of the two lists, Taiwan and the Netherlands")
for key, field in (("top20_people", "people"), ("top20_output_ppp", "output_ppp")):
    top = d[key]
    by = {r["id"]: r[field] for r in d["rows"]}
    if len(top) != 20 or [by[i] for i in top] != sorted((by[i] for i in top), reverse=True):
        bad.append(f"{key}: not twenty in order")
for r in d["rows"]:
    def b(text):
        bad.append(f"{r['id']}: {text}")
    if not r.get("sources") or any(not s.get("url") or not s.get("read") or not s.get("basis") for s in r["sources"]):
        b("source without link, day or basis")
    covered = " ".join(s["for"] for s in r.get("sources", []))
    for word in ("people", "output_ppp", "growth", "rule", "leader", "since", "born", "next_election", "can_stand"):
        if word not in covered:
            b(f"no source for {word}")
    for f in ("people", "output_ppp", "output_usd", "rule", "leader", "office", "since", "born", "came", "before", "can_stand"):
        if r.get(f) in (None, ""):
            b(f"gap: {f}")
    p = r["people_2031"]
    if not p["low"] < p["middle"] < p["high"]:
        b("people_2031 not low < middle < high")
    if not 0.8 < p["middle"] / r["people"] < 1.25:
        b("people jumps")
    if set(r["growth"]) != {str(y) for y in list(range(2016, 2028)) + [2031]}:
        b("growth years")
    if any(not -30 < v < 30 for v in r["growth"].values()):
        b("growth out of range")
    if r["rule"] not in classes or r["democracy"] != (r["rule"] in classes[2:]):
        b("rule and democracy disagree")
    since = day(r["since"])
    if since > today:
        b("took office after the day of reading")
    if not 18 <= since.year - r["born"] <= 95:
        b("age on taking office")
    if r["came"] not in ("regular", "irregular", "foreign") or r["can_stand"] not in ("yes", "no", "unclear"):
        b("unknown word in came or can_stand")
    n = r["next_election"]["day"]
    if n and day(n) <= today:
        b("next election in the past")
    if r["ends"]:
        if day(r["ends"]) <= today or r["can_stand"] != "no":
            b("ends in the past, or ends although another term is open")
        if n and r["id"] != "BRA" and day(n) >= day(r["ends"]):
            b("election after the end of the term")
    elif r["can_stand"] == "no":
        b("may not stand again, but no day on which the time in office ends")
    for a in r["announced"]:
        if not a.get("url") or day(a["made_public"]) > today:
            b("announced without link, or made public later than the day of reading")
print(f"{len(d['rows'])} rows, {sum(r['democracy'] for r in d['rows'])} democracies, {sum(len(r['announced']) for r in d['rows'])} announcements")
print("\n".join(bad) or "no gaps")
sys.exit(1 if bad else 0)
