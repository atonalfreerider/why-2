"""What the reading model (Jev) says to every yes-or-no question of the forecasts, names and facts of today in hand. PLAN.md, section 2.

    python3 Tools/laws/today/beside.py           asks what has not been asked yet, writes beside.json
    python3 Tools/laws/today/beside.py --show    prints its word beside that of the laws

Its word has no weight in a forecast: on 1,281 past cases it added nothing (../reads/RESULT.md). It is locked beside the laws and counted from the end of 2027 on (Q12).
Only facts that stand in states.json, firms.json and lists.json are sent: public offices, public firms, public lists.
"""
import concurrent.futures
import json
import pathlib
import sys
import time

HERE = pathlib.Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parents[1])]
OUT = HERE / "beside.json"
TODAY = "27 December 2026"


def noul(text, yes, no):
    return {"type": "noul", "instructions": text, "criteria": {"true": yes, "false": no}}


def rows(name):
    return json.loads((HERE / name).read_text(encoding="utf-8"))["rows"]


def requests():
    """(name, state, {id of the forecast: question}) for each state, firm and the list of the richest."""
    out = []
    for s in rows("states.json"):
        e = s.get("next_election") or {}
        facts = {"today": TODAY, "country": s["name"], "leader": s["leader"], "office": s["office"], "in_office_since": s["since"], "born": s["born"], "came_to_office": s["came"],
                 "next_election": f"{e.get('day')}: {e.get('what')}" if isinstance(e, dict) else e, "may_stand_again": s.get("can_stand"), "why_not": s.get("can_stand_why"),
                 "term_ends": s.get("ends"), "announced": [a["what"] for a in s.get("announced") or [] if isinstance(a, dict)], "kind_of_rule_in_2025": s["rule"], "note": s.get("note")}
        facts = {k: v for k, v in facts.items() if v not in (None, "", [], "None: None")}
        i, q = s["id"].lower(), {}
        for y in ("2027", "2028", "2030"):
            q[f"{i}.head-{y}"] = noul(f"Will {s['leader']} still be the leader of {s['name']} on 31 December {y}?", f"{s['leader']} still holds the office on that day.",
                                      f"Somebody else holds the office on that day, for whatever reason.")
        q[f"{i}.voters-2030"] = noul(f"Will {s['name']} be a democracy in the year 2030?", "Its voters can change the government in free and fair elections.",
                                     "Elections are missing, or they are not free and fair enough to change the government.")
        q[f"{i}.war-2031"] = noul(f"Will {s['name']} enter a new war against another country between January 2027 and December 2031, with at least a thousand dead in battle within one year?",
                                  "Its army begins to fight the army of another country, and at least a thousand people fall in one year.", "It enters no such war in these five years.")
        if s["id"] == "USA":
            q["usa.party-2028"] = noul("Will the candidate of the Republican Party win the election for President of the United States in November 2028?", "The Republican candidate wins.",
                                       "The candidate of another party wins.")
        out.append((s["name"], facts, q))
    firms = rows("firms.json")
    listed = sorted((f for f in firms if f["value_kind"] == "market cap"), key=lambda f: -float(f["value"]))
    ranks = [f"{n}. {f['name']}: {float(f['value']):,.0f} billion dollars" for n, f in enumerate(listed[:20], 1)]
    for f in firms:
        c, sold = f["chief"][0], [x for x in f["sales"] if x.get("usd_bn")]
        facts = {"today": TODAY, "firm": f["name"], "chief": c["name"], "title": c.get("title"), "chief_since": c.get("since"), "chief_born": c.get("born"), "chief_founded_the_firm": c.get("founder"),
                 "note": c.get("note"), "announced": [a["what"] for a in f.get("announced") or [] if isinstance(a, dict) and a.get("what")],
                 "sales_in_billion_dollars": {x["end"]: round(x["usd_bn"], 1) for x in sold[-4:]}, "value_today": f"{float(f['value']):,.0f} {f['value_unit']}"}
        q = {f"{f['id']}.chief-{y}": noul(f"Will {c['name']} still be the chief of {f['name']} on 31 December {y}?", f"{c['name']} still leads the firm on that day.",
                                          "Somebody else leads the firm on that day, for whatever reason.") for y in ("2027", "2029")}
        if f in listed:
            facts["most_valuable_listed_firms_today"] = ranks
            q |= {f"{f['id']}.ten-{y}": noul(f"Will {f['name']} be one of the ten most valuable listed firms in the world on 31 December {y}?", "It stands among the first ten on that day.",
                                             "Ten or more listed firms are worth more on that day.") for y in ("2027", "2031")}
        out.append((f["name"], {k: v for k, v in facts.items() if v not in (None, "", [], {})}, q))
    import learn
    top = [t for t in json.loads((HERE / "lists.json").read_text(encoding="utf-8"))["richest"] if t["year"] == 2026][0]["top"][:10]
    q = {}
    for name in top:
        plain = name.replace(" & family", "")
        for y in ("2027", "2031"):
            q[f"{learn.person(name).replace(' ', '-')}.ten-{y}"] = noul(f"Will {plain} be among the first ten of the Forbes list of the richest people in spring {y}?",
                                                                       "The name stands on one of the first ten places.", "Ten or more others stand higher, or the name is not on the list.")
    out.append(("the richest", {"today": TODAY, "first_ten_of_the_list_of_spring_2026": [f"{n}. {t}" for n, t in enumerate(top, 1)]}, q))
    return out


def ask():
    from jev import available, call_jev
    if not available():
        raise SystemExit("No credential for Jev on this machine.")
    have = json.loads(OUT.read_text(encoding="utf-8"))["says"] if OUT.exists() else {}
    todo = [(n, s, {k: v for k, v in q.items() if k not in have}) for n, s, q in requests()]
    todo = [t for t in todo if t[2]]

    def one(t):
        for wait in (0, 3, 10, 30):
            time.sleep(wait)
            try:
                return t[0], {k: round(float(a["noul"]), 3) for k, a in call_jev(t[1], t[2]).items()}
            except RuntimeError as e:
                last = str(e)
        return t[0], last[:200]                                                               # a failed call is a failure, never an answer

    failed = []
    with concurrent.futures.ThreadPoolExecutor(8) as pool:
        for name, a in pool.map(one, todo):
            if isinstance(a, dict):
                have |= a
            else:
                failed.append((name, a))
    OUT.write_text(json.dumps(dict(about="What the reading model Jev said on 27 December 2026 to each yes-or-no question, with the names and the facts of our files. No weight in the forecasts.",
                                   asked="2026-12-27", model="Jev", says=dict(sorted(have.items()))), indent=1, ensure_ascii=False) + "\n", encoding="utf-8")
    print(len(have), "answers; failed:", failed)


if __name__ == "__main__":
    if "--show" in sys.argv:
        import today
        says = json.loads(OUT.read_text(encoding="utf-8"))["says"]
        both = [(x["id"], x["chance"], says.get(x["id"])) for x in today.everything()["forecasts"] if "chance" in x]
        print("not asked:", [i for i, _, r in both if r is None])
        for i, p, r in sorted((b for b in both if b[2] is not None), key=lambda b: -abs(b[1] - b[2])):
            print(f"{i:36} law {p:.2f}   reader {r:.2f}")
    else:
        ask()
