"""What Jev judges on each question, beside the word of the writer: reader.json, written before any chance is worked out (PLAN.md, change 16).

    python3 Tools/laws/now/reader.py           asks Jev and writes reader.json; needs the key that Tools/jev.py finds
    python3 Tools/laws/now/reader.py --show    prints what would be sent, asks nobody (--from DIR: with the lines of another folder)

Jev sees the question, the day it is for, how it is settled and what was last counted; not our number and not what a market says.
Its word is a judgement and no evidence. It is locked, never mixed into a chance, and counted in July 2027 like everybody else's.
"""
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parents[1]))
import now                                                 # noqa: E402
import questions                                           # noqa: E402

# What the writer of the questions gave on 28 December 2026, twenty minutes to ten, after seeing the newest counts and the markets, before any chance from a line.
WRITER = {
    "fortnight": .78, "week-surely": .5, "paid-projects": .66, "last-exam": .42, "at-the-screen": .45, "new-games": .66, "run-27": .5, "china-six": .27, "gpt-7": .45, "claude-6": .68,
    "google-10": .6, "chatgpt-1500": .17, "firms-28": .42, "large-firms-55": .22, "daily-20": .52, "rent-march": .58, "rent-june": .52,
    "anthropic-150": .36, "openai-75": .5, "openai-listed": .5, "nvidia-140": .6, "builders-250": .42, "builders-less": .07, "tsmc-600": .64, "memory-cheaper": .35, "ai-venture": .45, "turbines": .55,
    "more-power": .52, "dearer-power": .2, "oil-80": .45, "china-cars": .57,
    "jobless-45": .07, "young-85": .1, "call-centres": .25, "programmers": .45, "cuts-ai": .3, "adverts": .5, "output": .42, "fiverr": .85, "upwork": .82, "founders": .25,
    "waymo-1500": .38, "lorries-million": .45, "lorries-200": .3, "tesla-owners": .1,
    "fed-475": .72, "bond-5": .47, "prices-35": .12, "growth-2": .53, "tariff-8": .15, "le-pen": .47, "ceasefire": .15, "hormuz": .14, "taiwan": .015, "leaders": .2, "one-ai-law": .04,
    "shares-fall": .17, "bitcoin-50": .47, "gold-4000": .2,
}
# What is known where no line is counted: plain facts from the gathered files, no odds.
KNOWN = {
    "gpt-7": ["GPT-5 came out on 7 August 2025, GPT-6 on 3 September 2026, GPT-6.2 in November 2026."],
    "claude-6": ["The first models of the Claude 5 family came out in June and July 2026, version 5.5 in September and 5.6 in autumn 2026."],
    "rent-march": ["An hour on an H100 chip cost 2.59 dollars at the end of June 2026, 2.92 at the end of October and 3.14 on 27 December, by one index; the index that settles this question stood near 2.70 in December."],
    "openai-listed": ["OpenAI has not published a prospectus yet. Its rival Anthropic was listed in November 2026. OpenAI's income runs at 50 billion dollars a year."],
    "memory-cheaper": ["Contract prices of memory rose by about 48 per cent in the last quarter of 2025, 96 in the first of 2026, and on, more slowly, in every quarter since. TrendForce expects 3 to 8 per cent more for January to March 2027. Nearly half of all purchases stand under long contracts that cap the price."],
    "lorries-200": ["Aurora had driven 500,000 miles without a driver by the end of September 2026, 60,000 of them in the last three months. Then it promised more than 200 lorries without a driver by the end of February 2027."],
    "tesla-owners": ["Tesla's head has promised this since 2019. In December 2026 the paid robot taxis are Tesla's own cars in a few towns. Owners' cars still need a driver who watches."],
    "growth-2": ["The Survey of Professional Forecasters expected 2.1 per cent for this quarter, in November 2026. Unemployment is 4.0 per cent and falling."],
    "le-pen": ["The first round is on 11 April, the second on 25 April 2027."],
    "ceasefire": ["The war has gone on since February 2022. No ceasefire of ten days or more has been kept in it so far."],
    "hormuz": ["The strait has been closed to most ships since March 2026. The United States keeps up a blockade of Iran."],
    "taiwan": [],
    "leaders": ["The register holds 29 large states. Nigeria votes in January, France in April 2027."],
    "one-ai-law": ["The new Congress, with Democratic majorities in both houses, opens on 3 January 2027. No such law has been signed in 2024, 2025 or 2026."],
    "shares-fall": ["The S&P 500 closed at 7,431 on 24 December 2026; its highest close was 7,819 on 6 October. The mark lies at 6,255."],
}


def noul(text, yes, no):
    return {"type": "noul", "instructions": text, "criteria": {"true": yes, "false": no}}


def lines():
    now.HERE = pathlib.Path(sys.argv[sys.argv.index("--from") + 1]) if "--from" in sys.argv else HERE
    return {x.id: x for x in now.load()}


def request(q, line):
    state = {"today": "28 December 2026", "question": q["text"], "day": q["by"], "settled_by": q["settles"]}
    if q["odd"]:
        state["rule"] = q["odd"]
    if line:
        state["counted_so_far"] = {"what": line.name, "unit": line.unit, "values": [f"{int(t)}, {100 * (t % 1):.0f} hundredths of the year gone: {now.out(z, line.scale):,.4g}" for t, z in line.seen(now.TODAY)[-8:]]}
    if KNOWN.get(q["id"]):
        state["known"] = KNOWN[q["id"]]
    return state, {q["id"]: noul("Will what `question` says be true by the end of `day`?", "It is true by the end of that day, and the source named in `settled_by` shows it.", "It is not true by the end of that day, or nobody can show it.")}


def main():
    has = lines()
    assert set(WRITER) == {q["id"] for q in questions.Q}, set(WRITER) ^ {q["id"] for q in questions.Q}
    asks = [request(q, has.get(q.get("line"))) for q in questions.Q]
    if "--show" in sys.argv:
        print(json.dumps(asks[0], indent=1, ensure_ascii=False), json.dumps(asks[24], indent=1, ensure_ascii=False))
        return print(len(asks), "requests, nothing sent")
    if (HERE / "LOCK").exists():
        sys.exit("Locked. It is never written again.")
    from jev import ask_whole, call, written
    out = str(HERE / "reader.json")

    def ask(job):
        r = call(*job)
        return {"model": r.get("model"), "p": {k: round(float(a["noul"]), 3) for k, a in r["answers"].items()}}

    said = ask_whole(ask, asks, 8, lambda j: next(iter(j[1])), lambda j: j, out)
    book = {}
    for a in said:
        for k, p in a["p"].items():
            book[k] = {"p": p, "writer": WRITER[k], "model": a["model"]}
    (HERE / "reader.json").write_text(json.dumps(book, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    written(out)
    print(len(book), "judged by", sorted({a["model"] for a in said if a["model"]}))


if __name__ == "__main__":
    main()
