#!/usr/bin/env python3
"""Jev reads what governments spend on, one purpose at a time (the UN's ten functions of government, with the interest on the
debt apart), and says why people let themselves be taxed for it: toward something they want, away from something they fear. Two
separate questions, as for companies (judge_companies.py); the share that is desire is computed here from the two answers.
Answers are cached in purposes-judged.json; build_rivers.py applies them to what each land measured.

    python3 Tools/frontier/judge_states.py
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [os.path.join(ROOT, "Tools"), HERE]
import jev  # noqa: E402

OUT = os.path.join(HERE, "purposes-judged.json")
# in plain words, and what the money buys, so that nobody needs to know the statistical term
PURPOSES = {
    "general_services": ("Running the government", "parliaments, tax offices, elections, embassies, aid to other countries, basic research"),
    "debt_interest": ("Interest on the public debt", "yearly payments to those who lent the government money"),
    "defence": ("Defence", "soldiers, weapons, ships and bases"),
    "order_safety": ("Police, courts, prisons and fire brigades", "patrols, trials, prisons, firefighters"),
    "economic_affairs": ("Roads, railways, energy and help for business", "building and repairing roads and railways, farm and industry support, energy subsidies"),
    "environment": ("Environment", "waste collection, sewers, cleaner air and water, nature parks"),
    "housing_community": ("Housing, water supply and street lighting", "building homes, drinking water, lit streets, planning towns"),
    "health": ("Health care", "hospitals, doctors, medicines, vaccines"),
    "recreation_culture_religion": ("Culture, sport and broadcasting", "museums, theatres, sports grounds, public television, churches"),
    "education": ("Schools and universities", "teachers, school buildings, universities, grants for students"),
    "social_protection": ("Pensions and benefits", "pensions for the old, pay for the sick and the unemployed, support for families and the poor"),
}


def ask(item):
    key, (name, buys) = item
    state = {"public_spending": {"purpose": name, "pays_for": buys}}
    a = jev.call(state, {
        "wants": {"type": "noul", "instructions": "Do most taxpayers support `public_spending` because it brings something they look forward to having?",
                  "criteria": {"true": "It opens chances, growth, beauty, play or a nicer life", "false": "It only keeps things from getting worse: protection, treatment, cover, repayment"}},
        "fears": {"type": "noul", "instructions": "Do most taxpayers support `public_spending` because it keeps something bad from happening?",
                  "criteria": {"true": "They fear attack, crime, illness, poverty, old age without money or collapse", "false": "Nothing bad would follow soon if it were not paid for"}},
    })["answers"]
    out = {"name": name, "wants": round(a["wants"]["noul"], 3), "fears": round(a["fears"]["noul"], 3)}
    out["desire"] = round(out["wants"] / max(1e-6, out["wants"] + out["fears"]), 3)
    return key, out


def main():
    done = json.load(open(OUT, encoding="utf-8")) if os.path.exists(OUT) else {}
    todo = [i for i in PURPOSES.items() if i[0] not in done]
    if todo and not jev.available(): sys.exit("no Jev credential")
    failed = []
    def save(): jev.save(OUT, done, indent=0, ensure_ascii=False)
    for key, out in jev.ask_each(ask, todo, 6, lambda i: i[0], failed): done[key] = out; save()
    save()
    jev.stop_if_failed(failed, len(todo), OUT)
    print(f"{len(done)} purposes judged ({len(todo)} new)")
    for k in sorted(done, key=lambda k: -done[k]["desire"]):
        d = done[k]
        print(f"{d['name'][:48]:48} desire {d['desire']:.2f}  (wants {d['wants']:.2f}, fears {d['fears']:.2f})")


if __name__ == "__main__":
    main()
