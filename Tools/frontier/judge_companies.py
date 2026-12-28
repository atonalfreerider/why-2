#!/usr/bin/env python3
"""Jev reads what each company sells (research/companies.json) and says why its buyers pay: toward something they want, away from
something they fear, and which. Only public facts are sent: the name, the country and a line about what it sells. The share of its
income that comes from desire is computed here from two separate probabilities. Answers are cached in companies-judged.json.

    python3 Tools/frontier/judge_companies.py
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [os.path.join(ROOT, "Tools"), HERE]
import jev  # noqa: E402

OUT = os.path.join(HERE, "companies-judged.json")
WANTS = {
    "food_and_drink": "Eating, drinking and the pleasure of it",
    "belonging": "Being with others, being seen, liked and part of something",
    "order_and_mastery": "Getting things done, understanding, winning, being in control",
    "a_good_home": "A comfortable place to live, travel, warmth and nice things",
    "love_and_family": "Attraction, looks, partners and children",
}
FEARS = {
    "going_without": "Running out of money, food, fuel or parts",
    "being_alone": "Being left out, cut off or forgotten",
    "harm": "Attack, crime, war, theft or a rival destroying them",
    "illness_and_cold": "Sickness, pain, death, cold and breakdown",
    "a_childless_future": "Having no children, or children who do worse",
}
PAYS = {
    "households": "People buying for themselves or their family",
    "companies": "Businesses buying to run or grow",
    "governments": "States, armies and public bodies",
}


def ask(c):
    state = {"company": {"name": c["name"], "country": c["country"], "industry": c["industry"]["value"], "sells": c["sells"]["value"] if isinstance(c.get("sells"), dict) else c.get("sells")}}
    a = jev.call(state, {
        "wants": {"type": "noul", "instructions": "Do most buyers pay `company` for something they look forward to having?",
                  "criteria": {"true": "Fun, food they enjoy, looks, status, growth, a nicer life", "false": "Something they would rather not need: cover, treatment, repairs, weapons, fuel to keep going"}},
        "fears": {"type": "noul", "instructions": "Do most buyers pay `company` to keep something bad from happening?",
                  "criteria": {"true": "They fear illness, attack, loss, going without or falling behind", "false": "Nothing bad would follow if they did not buy"}},
        "want": {"type": "choice", "instructions": "Which desire does what `company` sells serve most?", "criteria": WANTS},
        "fear": {"type": "choice", "instructions": "Which fear does what `company` sells answer most?", "criteria": FEARS},
        "pays": {"type": "choice", "instructions": "Who pays `company` most of its money?", "criteria": PAYS},
    })["answers"]
    out = {"wants": round(a["wants"]["noul"], 3), "fears": round(a["fears"]["noul"], 3)}
    out["desire"] = round(out["wants"] / max(1e-6, out["wants"] + out["fears"]), 3)
    for k in ("want", "fear", "pays"):
        out[k], out[k + "P"] = a[k]["choice"], round(a[k]["probabilities"][a[k]["choice"]], 2)
    return c["id"], out


def main():
    items = json.load(open(os.path.join(HERE, "research/companies.json"), encoding="utf-8"))["items"]
    done = json.load(open(OUT, encoding="utf-8")) if os.path.exists(OUT) else {}
    todo = [c for c in items if c["id"] not in done]
    if todo and not jev.available(): sys.exit("no Jev credential")
    failed = []
    def save(): jev.save(OUT, done, indent=0, ensure_ascii=False)
    for key, out in jev.ask_each(ask, todo, 10, lambda c: c["id"], failed): done[key] = out; save()
    save()
    jev.stop_if_failed(failed, len(todo), OUT)
    print(f"{len(done)} companies judged ({len(todo)} new)")
    for c in sorted(items, key=lambda c: -done[c["id"]]["desire"]):
        d = done[c["id"]]
        print(f"{c['id'][:22]:22} desire {d['desire']:.2f}  want {d['want']:18}{d['wantP']:.2f}  fear {d['fear']:18}{d['fearP']:.2f}  {d['pays']}")


if __name__ == "__main__":
    main()
