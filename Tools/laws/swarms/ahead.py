"""Where the lines of agent swarms stand at the end of June and at the end of 2027: the rule, my own word, the mean of both (PLAN.md).

    python3 Tools/laws/swarms/ahead.py            prints rule, word and mean, writes nothing
    python3 Tools/laws/swarms/ahead.py write      writes forecasts-2027.json, once
    python3 Tools/laws/swarms/ahead.py lock       compares the fingerprints in LOCK (lock --write makes it, once)
    python3 Tools/laws/swarms/ahead.py settle F   F: {"lines": {id: {day: value}}, "questions": {id: 0 or 1}, "giants": {id: 0 or 1}}
"""
import datetime
import hashlib
import json
import math
import pathlib
import statistics
import sys

HERE = pathlib.Path(__file__).resolve().parent
OUT = HERE / "forecasts-2027.json"
MADE = "2026-12-30"

# id: (scale, rule, [(day, middle, low, high, what is counted that day)], why). Scale: log or share (per cent, log of done to not done).
# The writer's own word, 30 December 2026, a little after nine, before the rule was run on any of them.
WORD = {
    "x402-organic-usd": ("log", "level", [("2027-06-30", 1.6e6, .5e6, 5e6, "x402stats, report of July 2027, thirty days to the end of June"), ("2027-11-30", 2.2e6, .5e6, 9e6, "x402stats, report of December 2027")],
                         "It rose fourfold in five months and fell by a third twice on the way; few sellers make most of it."),
    "x402-organic-sellers": ("log", "level", [("2027-06-30", 100, 60, 200, "x402stats, report of July 2027"), ("2027-11-30", 120, 55, 330, "x402stats, report of December 2027")],
                             "The number of those who really earn has not grown for half a year."),
    "mcp-registry-servers": ("log", "fades", [("2027-06-30", 280e3, 150e3, 550e3, "entries of the official MCP registry"), ("2027-11-30", 450e3, 190e3, 1.2e6, "the same")],
                             "About a thousand new ones a day in December. Whoever keeps the list may begin to clear it."),
    "mcp-npm-downloads": ("log", "fades", [("2027-05-31", 780e6, 480e6, 1.35e9, "npm, @modelcontextprotocol/sdk, the month of May 2027"), ("2027-11-30", 1.25e9, 6e8, 2.8e9, "the same, November 2027")],
                          "Machines fetch it again at every build; it grew elevenfold in a year and by two fifths in the last two months."),
    "openrouter-agentic-token-share": ("share", "fades", [("2027-06-30", 85, 75, 92, "OpenRouter, share of tokens sent by agent-like keys, or the next State of AI"), ("2027-11-30", 88, 75, 95, "the same")],
                                       "What is left are people who chat, and they do not vanish."),
    "cloudflare-bot-html-share": ("share", "fades", [("2027-12-31", 66, 59, 74, "Cloudflare, review of the year 2027")],
                                  "Agents open far more pages than people for the same question."),
    "adyen-agentic-share": ("share", None, [("2027-11-30", .8, .2, 3, "Adyen, online payments of the Black Friday weekend 2027")],
                            "Under 0.5 in 2026. Shops, not machines, are slow here; there is no second point for a rule."),
    "adobe-ai-traffic-growth": ("growth", "fades", [("2027-11-30", 55, 20, 120, "Adobe, Cyber Monday 2027 against 2026")],
                                "693, 393, 91: it falls as the base grows."),
    "salesforce-cyberweek-ai-share": ("share", "fades", [("2027-12-05", 25, 22, 31, "Salesforce, Cyber Week 2027")],
                                      "From 19.9 to 22.0 in a year: slow."),
    "kpmg-agents-building": ("share", "fades", [("2027-06-30", 70, 59, 80, "KPMG AI Pulse, second quarter 2027")],
                             "Asked of about 300 leaders of large American firms; such answers swing by five."),
    "salesforce-awu": ("log", "fades", [("2027-04-30", 32, 21, 50, "Salesforce, agentic work units to date, quarter to April 2027, billion")],
                       "It more than doubled in the last quarter; the firm counts it itself."),
}

# id: (text, by, how it is settled, chance)
QUESTIONS = {
    "sellers-200": ("At least 200 sellers really earn over the payment protocol x402 in thirty days.", "2027-11-30", "x402stats, any monthly report of 2027, organic sellers", .22),
    "organic-5m": ("Real sales over x402 pass 5 million dollars in thirty days.", "2027-11-30", "x402stats, any monthly report of 2027", .2),
    "agents-100k": ("An outside study puts what agents themselves spend over x402 above 100,000 dollars a month.", "2027-12-31", "TRM Labs or another firm that checks chains and does not sell to agents", .35),
    "cards-count": ("Visa or Mastercard prints a number of payments made by agents in a quarter or a month.", "2027-12-31", "their reports or press pages; a word such as 'hundreds' does not count", .4),
    "public-score": ("A large platform shows anybody a score or a record of how well a seller to agents has delivered.", "2027-12-31", "any of the twelve firms of part 4 of PLAN.md; stars given by people for apps do not count", .35),
    "registry-use": ("The official MCP registry shows beside each server how often it is used or how well it works.", "2027-12-31", "registry.modelcontextprotocol.io", .25),
    "directory-charge": ("Anthropic or OpenAI lets any maker charge for a connector or app through its own bill.", "2027-12-31", "their pages for makers; pilots with chosen partners do not count", .5),
    "insurer-pays": ("A newspaper or an insurer reports a payment for a loss that an AI agent caused, by name of the insurer.", "2027-12-31", "any paper of record or the insurer itself", .35),
    "court-agent": ("A court of appeal in America or England decides whether a purchase or promise made by an AI agent binds its owner.", "2027-12-31", "the judgement itself", .2),
    "cancelled-40": ("Gartner, or another house with a counted survey, reports that at least 40 of 100 agent projects have been stopped.", "2027-12-31", "a counted survey, not a forecast", .3),
}


def day(s):
    y, m, d = (s.split("-") + ["15", "15"])[:3] if s.count("-") == 1 else s.split("-")
    return datetime.date(int(y), int(m), int(d))


def to(scale, v):
    return {"log": lambda: math.log(v), "share": lambda: math.log(v / (100 - v)), "growth": lambda: math.log(1 + v / 100)}[scale]()


def back(scale, x):
    return {"log": lambda: math.exp(x), "share": lambda: 100 / (1 + math.exp(-x)), "growth": lambda: 100 * (math.exp(x) - 1)}[scale]()


def rule(points, scale, how, at):
    """level: the middle of all points. fades: the pace of the last twelve months, which halves every twelve months."""
    if how is None or len(points) < 2:
        return None
    P = sorted((day(d), to(scale, v)) for d, v in points)
    if how == "level":
        return back(scale, statistics.median(x for _, x in P))
    t1, x1 = P[-1]
    if scale == "growth":                          # what grows is the base; the growth itself halves every twelve months
        return back(scale, x1 * 2 ** -((at - t1).days / 365.25))
    t0, x0 = min(P[:-1], key=lambda p: abs((t1 - p[0]).days - 365))
    if (t1 - t0).days < 120:                       # PLAN.md, change 1: a pace taken from two or three months is no pace of a year
        return None
    years = (t1 - t0).days / 365.25
    pace, ahead = (x1 - x0) / years, (at - t1).days / 365.25
    return back(scale, x1 + pace * (1 - 2 ** -ahead) / math.log(2))


def forecasts():
    L = json.loads((HERE / "lines.json").read_text(encoding="utf-8"))["lines"]
    out = {}
    for i, (scale, how, words, why) in WORD.items():
        points = [(p["day"], p["value"]) for p in L[i]["points"]]
        rows = []
        for at, m, lo, hi, what in words:
            r = rule(points, scale, how, day(at))
            mid = back(scale, (to(scale, r) + to(scale, m)) / 2) if r else m
            shift = to(scale, mid) - to(scale, m)
            rows.append({"at": at, "middle": mid, "low": back(scale, to(scale, lo) + shift), "high": back(scale, to(scale, hi) + shift), "rule": r, "word": m, "what": what})
        out[i] = {"name": L[i]["name"], "unit": L[i]["unit"], "scale": scale, "rule": how, "why": why, "now": points[-1][1], "of": points[-1][0], "url": L[i]["points"][-1]["url"], "then": rows}
    return out


def short(v):
    for lim, name in ((1e9, "bn"), (1e6, "m"), (1e3, "k")):
        if abs(v) >= lim:
            return f"{v / lim:.3g}{name}"
    return f"{v:.3g}"


def lock(write):
    files = ["PLAN.md", "ahead.py", "lines.json", "forecasts-2027.json"]
    now = "\n".join(f"{hashlib.sha256((HERE / f).read_bytes()).hexdigest()}  {f}" for f in files) + "\n"
    if write:
        if (HERE / "LOCK").exists():
            sys.exit("There is a LOCK already. It is never written twice.")
        (HERE / "LOCK").write_text(now)
    same = (HERE / "LOCK").exists() and (HERE / "LOCK").read_text() == now
    print("locked and unchanged" if same else "NOT what was locked")
    return 0 if same else 1


def settle(path):
    F, T = json.loads(OUT.read_text(encoding="utf-8")), json.loads(pathlib.Path(path).read_text(encoding="utf-8"))
    inside, miss = [], {"middle": [], "rule": [], "word": []}
    for i, days in T.get("lines", {}).items():
        f = F["lines"][i]
        for at, v in days.items():
            r = next(x for x in f["then"] if x["at"] == at)
            inside.append(r["low"] <= v <= r["high"])
            for k in miss:
                if r["rule"] is not None:
                    miss[k].append(abs(to(f["scale"], v) - to(f["scale"], r[k])))
            print(f"{'in ' if inside[-1] else 'OUT'} {f['name']}: {short(v)}, foretold {short(r['middle'])} ({short(r['low'])} to {short(r['high'])})")
    print(f"inside {sum(inside)} of {len(inside)}; mean miss", {k: round(statistics.mean(v), 3) for k, v in miss.items() if v})
    for name in ("questions", "giants"):
        got = [(F[name][i]["chance"], y) for i, y in T.get(name, {}).items()]
        if got:
            print(name, "mean squared miss", round(statistics.mean((p - y) ** 2 for p, y in got), 3), "of", len(got))


if __name__ == "__main__":
    what = sys.argv[1:2]
    if what == ["lock"]:
        sys.exit(lock("--write" in sys.argv))
    if what == ["settle"]:
        settle(sys.argv[2])
        sys.exit()
    F = forecasts()
    for i, f in F.items():
        for r in f["then"]:
            print(f"{f['name'][:52]:52} {r['at']} now {short(f['now']):>6} | rule {short(r['rule']) if r['rule'] else '-':>6} word {short(r['word']):>6} | {short(r['middle']):>6} ({short(r['low'])} to {short(r['high'])})")
    if what == ["write"]:
        if OUT.exists():
            sys.exit("forecasts-2027.json stands already. It is never written twice.")
        sys.path.insert(0, str(HERE.parents[1] / "graph"))
        import streams
        G = {i: {"stream": s["name"], "by": "2028-12-30", "chance": s["giant"]} for i, s in streams.STREAMS.items()}
        Q = {i: {"text": t, "by": b, "settles": s, "chance": c} for i, (t, b, s, c) in QUESTIONS.items()}
        OUT.write_text(json.dumps({"made": MADE, "lines": F, "questions": Q, "giants": G}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        print("written", OUT.name)
