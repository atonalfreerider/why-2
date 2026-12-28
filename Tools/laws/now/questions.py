"""Yes or no by the middle of 2027: the questions, how each is settled, and how the chances are put together (PLAN.md, part 4).

    python3 Tools/laws/now/questions.py            every question with its place of settlement; no chance is worked out
    python3 Tools/laws/now/questions.py --chances  what our own number, the markets and the counted forecasters say, and all together
    python3 Tools/laws/now/questions.py --write    writes forecasts-2027-06.json (lines and questions); refuses once there is a LOCK

A question takes our own number from one of four places, in this order:
  line     the share of that line's range beyond the mark, on the day the question is for
  promise  how often dated promises of this kind of firm were kept in time (data/promises.json)
  share    how often such a thing happened in half a year before: (k + 1) of (n + 2)
  nothing  then only the others speak
The others: money on markets counts twice, a forecaster with a counted good record once, our own number once, in log odds. What a language
model judges (Jev as "reader", the writer of these questions as "writer") is locked beside it (reader.json) and never mixed in.
"""
import datetime
import json
import math
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import now                                                 # noqa: E402

HERE = pathlib.Path(__file__).resolve().parent
END = "2027-06-30"
SAID = "A public statement of the firm, of its listed parent or a filing; a newspaper that names the firm's own figure counts. No statement by then: no."
FIRST = "As first published."
Q = []


def ask(id, group, text, settles, by=END, odd="", **how):
    Q.append({"id": id, "group": group, "text": text, "by": by, "settles": settles, "odd": odd, **how})


# ---- What machines can do
G = "What machines can do"
ask("fortnight", G, "A machine finishes, half of the time, tasks that take a person two working weeks (80 hours).", "METR's list of time horizons", odd="The refit of November 2026 or whatever METR puts in its place; the best model released by that day, also if it is measured by 31 August.", line="metr-50-nov", over=4800)
ask("week-surely", G, "A machine finishes, four times in five, tasks that take a person one working week (40 hours).", "METR's list of time horizons", odd="As above.", line="metr-80-nov", over=2400)
ask("paid-projects", G, "Three quarters of the paid remote projects of the Remote Labor Index are done to an acceptable standard by a machine.", "The board of the Remote Labor Index", line="rli", over=75)
ask("last-exam", G, "The best mark on Humanity's Last Exam is 80 per cent or more.", "Epoch AI's or the makers' board, text questions only", line="hle", over=80)
ask("at-the-screen", G, "The best mark for work at a computer screen (OSWorld 2.0, strict) is 75 per cent or more.", "The board of OSWorld 2.0", line="osworld-2", over=75)
ask("new-games", G, "The best mark on ARC-AGI-3 is 95 per cent or more.", "ARC Prize's board, standard harness", line="arc-agi-3", over=95)
ask("run-27", G, "A training run above 10^27 steps of reckoning is known.", "Epoch AI's list of models", odd="Epoch's own estimate counts, also when it is marked as uncertain.", line="compute-max", over=1e27)
ask("china-six", G, "China's best model is less than six months behind America's best.", "Epoch AI's index of abilities, worked out as in the line", line="lag-china", under=6)
ask("gpt-7", G, "OpenAI has released a model called GPT-7.", "OpenAI's own page", by="2027-06-01", odd="Open to paying customers counts; a preview for chosen partners does not (the market's own rule goes before this).", market=["gpt7"])
ask("claude-6", G, "Anthropic has released a model called Claude 6 or higher.", "Anthropic's own page", odd="As above. The one who writes these questions is a model of this firm and knows nothing of its plans.", market=["claude6"])

# ---- What it costs and who uses it
G = "What it costs, who uses it"
ask("google-10", G, "Google says that it works through 10,000 trillion pieces of words or more a month.", "Google's results, I/O in May 2027", odd=SAID, line="tokens-google", over=10000)
ask("chatgpt-1500", G, "OpenAI says that ChatGPT has 1.5 billion users a week or more.", "OpenAI", odd=SAID, line="users-chatgpt-weekly", over=1500)
ask("firms-28", G, "28 of 100 firms in the United States or more use AI.", "Census Bureau, Business Trends and Outlook Survey, last two weeks that end by 30 June", odd=FIRST, line="us_firms_ai_now", over=28)
ask("large-firms-55", G, "55 of 100 American firms with 250 people or more use AI.", "Census Bureau, the same survey", odd=FIRST, line="us_large_firms_ai_now", over=55)
ask("daily-20", G, "One in five American employees uses AI every day at work.", "Gallup, the last survey published by 31 August 2027", odd=FIRST, line="gallup_daily", over=20)
ask("rent-march", G, "An hour on an H100 chip costs more than 2.60 dollars in March 2027.", "The index named in the market's rules (Ornn)", by="2027-03-31", market=["h100-mar"])
ask("rent-june", G, "An hour on an H100 chip costs more than 3 dollars at the end of June.", "Silicon Data's index, last day of June", line="h100-rent-index", over=3)

# ---- Money
G = "The money"
ask("anthropic-150", G, "Anthropic takes in at a pace of 150 billion dollars a year or more.", "Anthropic's filings and results", odd=SAID, line="rev-anthropic", over=150)
ask("openai-75", G, "OpenAI takes in at a pace of 75 billion dollars a year or more.", "OpenAI, or Epoch AI's collection of reports", odd=SAID, line="rev-openai", over=75)
ask("openai-listed", G, "Shares of OpenAI are traded on an exchange.", "The exchange", odd="A first day of trading. The market's own rule goes before this.", promise="listing", market=["openai-poly"])
ask("nvidia-140", G, "NVIDIA sells 140 billion dollars or more to data centres in the quarter that ends in April 2027.", "NVIDIA's results in May 2027", by="2027-04-25", odd=FIRST, line="nvda-dc", over=140)
ask("builders-250", G, "Microsoft, Alphabet, Amazon and Meta spend 250 billion dollars or more on building in January to March 2027.", "Their results in April 2027, counted as in the line", by="2027-03-31", odd=FIRST + " Money paid for land, halls and machines, leases not in; Meta with what it pays on its leases, as it prints it.", line="capex-four", over=250)
ask("builders-less", G, "The four spend less in January to March 2027 than in July to September 2026.", "The same", by="2027-03-31", odd=FIRST, line="capex-four", under="2026-09-30")
ask("tsmc-600", G, "TSMC sells for 600 billion Taiwan dollars or more in May 2027.", "TSMC's monthly report of about 10 June", by="2027-05-31", odd=FIRST, line="tsmc-monthly", over=600)
ask("memory-cheaper", G, "Memory chips get cheaper: contract prices fall in April to June 2027 against January to March.", "TrendForce, conventional DRAM", odd="The middle of the range TrendForce gives; what it says once the quarter is over goes before its forecast.", share=(2, 8, "times since 2023 that prices fell two quarters after one in which they rose"))
ask("ai-venture", G, "Sixty of 100 venture dollars or more go into AI in April to June 2027.", "Crunchbase, first count", odd=FIRST, line="vc-ai-share", over=60)
ask("turbines", G, "GE Vernova has orders for 230 billion dollars or more in its books at the end of March 2027.", "GE Vernova's results in April 2027", by="2027-03-31", odd=FIRST, line="gev-backlog", over=230)

# ---- Power and matter
G = "Power and matter"
ask("more-power", G, "The United States made at least 3 per cent more electricity in the twelve months to April 2027 than in the twelve before.", "EIA, Electric Power Monthly of June 2027", by="2027-04-30", odd=FIRST, line="us-electricity-generation", over=(3, "2026-04-30"))
ask("dearer-power", G, "American homes pay at least 5 per cent more for a unit of electricity in April 2027 than a year before.", "EIA, the same", by="2027-04-30", odd=FIRST, line="us-price-homes", over=5)
ask("oil-80", G, "A barrel of Brent costs more than 80 dollars on the last trading day of June.", "ICE, front month at the close", line="brent", over=80, futures="brent-jun")
ask("china-cars", G, "Two of three new vehicles sold in China in May 2027 run on batteries, at least in part.", "China Association of Automobile Manufacturers", by="2027-05-31", odd=FIRST, line="ev_share_cn", over=66.7)

# ---- Work
G = "Work"
ask("jobless-45", G, "Unemployment in the United States is 4.5 per cent or more in May 2027.", "BLS, report of 4 June", by="2027-05-31", odd=FIRST, line="unemp_all", over=4.5)
ask("young-85", G, "Unemployment at the ages 20 to 24 is 8.5 per cent or more in May 2027.", "BLS, report of 4 June", by="2027-05-31", odd=FIRST, line="unemp_20_24", over=8.5)
ask("call-centres", G, "Fewer than 300,000 people work in American call centres in April 2027.", "BLS, report of 4 June", by="2027-04-30", odd=FIRST, line="jobs_call_centres", under=300)
ask("programmers", G, "Fewer people work in computer systems design in May 2027 than in November 2026.", "BLS, report of 4 June, both as printed then", by="2027-05-31", line="jobs_computer_services", under="2026-11-30")
ask("cuts-ai", G, "American firms name AI for more than 20,000 job cuts in May 2027.", "Challenger, Gray and Christmas, report of early June", by="2027-05-31", odd=FIRST, line="cuts_ai_named", over=20000)
ask("adverts", G, "There are more adverts for software makers than now by a tenth: the index stands at 90 or more.", "Indeed Hiring Lab, last day published by 30 June", odd=FIRST, line="adverts_software", over=90)
ask("output", G, "Output per hour in the United States was 2.5 per cent or more above a year before in January to March 2027.", "BLS, report of 3 June", by="2027-03-31", odd="The revised number of 3 June.", line="output_per_hour", over=2.5)
ask("fiverr", G, "Fewer than 2.2 million people bought on Fiverr in the year to March 2027.", "Fiverr's results in May 2027", by="2027-03-31", odd=FIRST, line="fiverr_buyers", under=2200)
ask("upwork", G, "Less money went through Upwork in January to March 2027 than in July to September 2026.", "Upwork's results in May 2027", by="2027-03-31", odd=FIRST, line="upwork_money", under="2026-09-30")
ask("founders", G, "150,000 or more new firms that are likely to hire are applied for in May 2027.", "Census Bureau, report of 11 June, with the seasons taken out", by="2027-05-31", odd=FIRST, line="business_applications_employer", over=150000)

# ---- Machines that move
G = "Machines that move"
ask("waymo-1500", G, "Waymo gives 1.5 million paid rides a week or more.", "Waymo or Alphabet", odd=SAID, line="waymo_weekly", over=1.5e6)
ask("lorries-million", G, "Aurora's lorries have driven a million miles without a driver.", "Aurora", odd=SAID, line="aurora_miles", over=1e6)
ask("lorries-200", G, "Aurora has more than 200 lorries without a driver by the end of February, as it promised.", "Aurora", by="2027-02-28", odd=SAID, promise="scale")
ask("tesla-owners", G, "Cars of private owners join Tesla's fleet of robot taxis.", "Tesla", odd="Paid rides in at least one town in a car that does not belong to Tesla, without a person watching from inside.", promise="tesla")

# ---- States
G = "States"
ask("fed-475", G, "The American central bank's upper rate is 4.75 per cent or more after the meeting of 9 June.", "Federal Reserve", by="2027-06-09", line="rate_fed", over=4.7, market=["fed-june"])
ask("bond-5", G, "Ten-year American bonds pay 5 per cent or more on the last trading day of June.", "US Treasury, par yield", line="ust10", over=5)
ask("prices-35", G, "American consumer prices are 3.5 per cent or more above a year before in May 2027.", "BLS, report of June 2027", by="2027-05-31", odd=FIRST, line="cpi_us", over=3.5)
ask("growth-2", G, "The American economy grew by more than 2.0 per cent a year in January to March 2027.", "BEA, first estimate of 29 April", by="2027-03-31", odd=FIRST, market=["gdp-q1"])
ask("tariff-8", G, "What is really paid in American tariffs is 8 per cent of imports or more in April 2027.", "Customs receipts over imports, as in the line", by="2027-04-30", odd=FIRST, line="tariff_paid", over=8)
ask("le-pen", G, "Marine Le Pen wins the election for president of France.", "Constitutional Council", by="2027-04-25", odd="The second round, if there is one; if the day is moved again, the day of the last round, up to 31 August.", market=["lepen"])
ask("ceasefire", G, "Russia and Ukraine have agreed a ceasefire.", "The market's own rules", market=["ceasefire"])
ask("hormuz", G, "Ships pass the Strait of Hormuz as they did before.", "The market's own rules", market=["hormuz"])
ask("taiwan", G, "China has invaded Taiwan.", "The market's own rules", market=["taiwan"])
ask("leaders", G, "At least 27 of the 29 states in our register are led by whoever leads them today.", "Tools/laws/today, forecasts-2026-12.json; public record", odd="Whoever holds the real power counts, as named there.", own="leaders")
ask("one-ai-law", G, "A federal law that sets the AI laws of the American states aside has been signed.", "congress.gov", odd="An order of the president does not count.", share=(0, 6, "half-years since the end of 2023 in which one was signed"))

# ---- Prices
G = "Prices"
ask("shares-fall", G, "American shares close at least once a fifth below their highest close before.", "S&P 500, daily closes from 28 December 2026", odd="The highest close ever up to that day.", share=(11, 154, "half-years since 1950 in which such a fall was reached for the first time"), swing=("vix6m", 0.8))
ask("bitcoin-50", G, "A bitcoin costs more than 50,000 dollars at the end of 30 June.", "Coinbase, midnight UTC", line="bitcoin", over=50000)
ask("gold-4000", G, "An ounce of gold costs 4,000 dollars or more on the last trading day of June.", "COMEX, front month at the close", line="gold", over=4000)


def into(p):
    p = min(max(p, 0.01), 0.99)
    return math.log(p / (1 - p))


def back(z):
    return 1 / (1 + math.exp(-z))


def together(ours, market, others):
    """Money twice, each counted forecaster once, our own number once, in log odds."""
    parts = ([(1, ours)] if ours is not None else []) + ([(2, market)] if market is not None else []) + [(1, o["p"]) for o in others]
    return back(sum(w * into(p) for w, p in parts) / sum(w for w, _ in parts)) if parts else None


def normal(x):
    return 0.5 * (1 + math.erf(x / math.sqrt(2)))


class Chances:
    """Works out what each says alone. Needs data/P*.json, data/market.json, data/promises.json, others.json."""

    def __init__(self):
        self.lines = {x.id: x for x in now.load()}
        self.rows, self.q50, self.q80 = now.report(list(self.lines.values()), show=False)
        read = lambda n, d: json.loads((HERE / n).read_text(encoding="utf-8")) if (HERE / n).exists() else d
        self.market = read("data/market.json", {})
        self.promises = read("data/promises.json", {})
        self.others = read("others.json", [])
        self.own = read("data/own.json", {})
        self.reader = read("reader.json", {})

    def mark(self, x, m):
        """A mark is a number, the day whose value is meant, or so many per cent above the value of a day."""
        if isinstance(m, (int, float)):
            return m
        up, d = m if isinstance(m, tuple) else (0, m)
        z = x.truth(now.day(d))
        if z is None:
            sys.exit(f"{x.id}: nobody has counted {d}")
        return now.out(z, x.scale) * (1 + up / 100)

    def line(self, q):
        x = self.lines[q["line"]]
        f = now.forecast(x, self.rows, self.q50, self.q80, target=now.day(q["by"]))
        m = self.mark(x, q["over"] if "over" in q else q["under"])
        p = now.beyond(x, f, m)
        if x.best and x.best * (now.into(m, x.scale) - x.seen(now.TODAY)[-1][1]) <= 0:
            p = 0.99 if x.best > 0 else 0.01               # it stands there already
        return (p if "over" in q else 1 - p), f, m

    def ours(self, q):
        if "line" in q:
            return self.line(q)[0]
        if "promise" in q:
            k, n = self.promises["kept"][q["promise"]]
            return (k + 1) / (n + 2) if n else None        # nothing counted: then only the others speak
        if "share" in q:
            k, n, _ = q["share"]
            return (k + 1) / (n + 2)
        if "own" in q:
            return self.own[q["own"]]["p"]
        return None

    def around(self, q, value):
        """The chance when somebody else names the middle: theirs, with our own breadth around it."""
        x = self.lines[q["line"]]
        f = now.forecast(x, self.rows, self.q50, self.q80, target=now.day(q["by"]))
        p = now.beyond(x, {**f, "z": now.into(value, x.scale)}, self.mark(x, q["over"] if "over" in q else q["under"]))
        return p if "over" in q else 1 - p

    def money(self, q):
        ps = [self.market[m]["p"] for m in q.get("market", [])]
        if ps:
            return back(sum(map(into, ps)) / len(ps))
        if "futures" in q:
            return self.around(q, self.market[q["futures"]]["value"])
        if "swing" in q:                                   # the chance to touch a mark, from what options cost
            name, part = q["swing"]
            v = self.market[name]
            years = (now.day(q["by"]) - now.TODAY).days / 365.25
            far = math.log(part * v["high"] / v["now"]) / (v["value"] / 100 * math.sqrt(years))
            return 2 * normal(far)
        return None

    def all(self):
        for q in Q:
            ours, money = self.ours(q), self.money(q)
            others = [{**o, "p": o["p"] if "p" in o else round(self.around(q, o["value"]), 3)} for o in self.others if o["id"] == q["id"]]
            yield q, ours, money, others, together(ours, money, others)


def main():
    ids = [q["id"] for q in Q]
    assert len(ids) == len(set(ids)), "a name twice"
    if "--chances" not in sys.argv and "--write" not in sys.argv:
        for g in dict.fromkeys(q["group"] for q in Q):
            print(f"\n{g}")
            for q in Q:
                if q["group"] == g:
                    print(f"  {q['id']:<16} by {q['by']}  {q['text']}  [{q['settles']}]")
        return print(f"\n{len(Q)} questions")
    c = Chances()
    done, short = [], lambda p: "  .  " if p is None else f"{100 * p:4.0f} "
    print(f"{'':<18} ours money others all  reader")
    for q, ours, money, others, said in c.all():
        judged = c.reader.get(q["id"], {})
        print(f"{q['id']:<18}{short(ours)}{short(money)}{short(back(sum(into(o['p']) for o in others) / len(others)) if others else None)}{short(said)}{short(judged.get('p'))} {q['text'][:90]}")
        r = lambda p: None if p is None else round(p, 3)
        row = {k: q[k] for k in ("id", "group", "text", "by", "settles", "odd")}
        row |= {"said": r(said), "ours": r(ours), "market": r(money), "others": r(back(sum(into(o["p"]) for o in others) / len(others))) if others else None,
                "who": [{k: o[k] for k in ("who", "p", "said", "url", "how")} for o in others], "reader": r(judged.get("p")), "writer": r(judged.get("writer")),
                "from": q.get("line") or q.get("promise") or q.get("own") or (f"{q['share'][0]} of {q['share'][1]} {q['share'][2]}" if "share" in q else None)}
        done.append(row)
    if "--write" in sys.argv:
        if (HERE / "LOCK").exists():
            sys.exit("Locked. It is never written again.")
        lines = {}
        for x in c.lines.values():
            if not now.silent(x) and (f := now.forecast(x, c.rows, c.q50, c.q80)):
                r4 = lambda v: float(f"{v:.4g}")
                lines[x.id] = {"name": x.name, "unit": x.unit, "kind": x.kind, "law": f["law"], "of": str(x.rows[-1][0]), "now": r4(f["now"]), "middle": r4(f["middle"]), "half": [r4(v) for v in f["half"]], "eighty": [r4(v) for v in f["eighty"]]}
        book = {"made": "2026-12-28", "for": END, "lines": lines, "questions": done}
        (HERE / "forecasts-2027-06.json").write_text(json.dumps(book, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        print(f"\nwritten: {len(lines)} lines, {len(done)} questions")


if __name__ == "__main__":
    main()
