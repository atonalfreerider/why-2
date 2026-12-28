"""The three locked files of forecasts as the picture "What we said" shows them (order C, package D of S31).

    python3 Tools/frontier/predict/register/export.py            writes Assets/Resources/Data/frontier/said.json from the locked files and what has come since
    python3 Tools/frontier/predict/register/export.py --check    says whether that file still is what this program would write
    python3 Tools/frontier/predict/register/export.py --try F    writes to F with made-up truths, to see what the picture looks like once some are read

The locked files are read, never touched: this folder's 2026-12.json (22 December 2026), Tools/laws/today/forecasts-2026-12.json (27 December) and
Tools/laws/now/forecasts-2027-06.json (28 December). What came is read from outcomes.json beside this file (how: score.py) and from truth.json in the two
other folders (how: their settle.py); none is there before something has come. Who was nearer is reckoned by those programs' own rules. All words and
numbers come ready made: the app reckons nothing.
"""
import datetime
import importlib.util
import json
import math
import pathlib
import random
import sys

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[3]
LAWS = ROOT / "Tools/laws/today"
HALF = ROOT / "Tools/laws/now"
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(LAWS))
import score                                                                                  # noqa: E402
import settle                                                                                 # noqa: E402

OUT = ROOT / "Assets/Resources/Data/frontier/said.json"
TODAY = ROOT / "Assets/Resources/Data/laws/today.json"                                       # for how often such ranges held in the past
CHAIN = ROOT / "Assets/Resources/Data/frontier/chain.json"                                   # what each firm works on, for its colour
EDITION = "2026-12"
MONTHS = "January February March April May June July August September October November December".split()
STEEL, MATTER, LIFE, MIND = 3, 0, 1, 2
GROUPS = [("all", "All"), ("states", "States"), ("firms", "Firms"), ("people", "People"), ("technology", "Technology"), ("matter", "Matter")]
BUILDERS = ("Anthropic", "OpenAI", "Google", "Alphabet", "Meta", "Mistral")                   # who makes such models, or competes with its maker


# ------------------------------------------------------------------ small words

def day(s):
    """2030-12-31 -> 31 December 2030."""
    y, m, d = s.split("-")
    return f"{int(d)} {MONTHS[int(m) - 1]} {y}"


def month(s):
    """2031-09 -> September 2031."""
    y, m = s.split("-")[:2]
    return f"{MONTHS[int(m) - 1]} {y}"


def when(s):
    """A day of reading as settle.py knows it -> (months since January 2027, the words for it). A bare year counts as read by its end."""
    p = str(s).split()
    if len(p) == 1 and "-" in p[0]:
        y, m = p[0].split("-")
        return (int(y) - 2027) * 12 + int(m) - 1, month(p[0])
    if p[0] == "spring":
        return (int(p[1]) - 2027) * 12 + 3, s
    if len(p) == 1:
        return (int(p[0]) - 2027) * 12 + 11, p[0]
    return (int(p[-1]) - 2027) * 12 + MONTHS.index(p[-2]), f"{p[-2]} {p[-1]}"


def num(x, places=None):
    """A number as it was written down, with the thousands set apart; rounded only where places says so."""
    out = f"{x:,.{places}f}" if places is not None else f"{x:,}"
    if places is None and out.endswith(".0"):
        out = out[:-2]
    if out.strip("-0.,") == "":
        out = out.lstrip("-")
    return out.replace("-", "\u2212")


def of100(p):
    n = round(100 * p)
    return "fewer than 1" if n < 1 else "more than 99" if n > 99 else str(n)


def short_by(s):
    """What the simple guess is, without what stands in brackets behind it."""
    return s.split(" (")[0].split(":")[0]


def who(s):
    """Who will tell: the first source, without the small print."""
    s = s.replace(" (settle.py)", "").split(";")[0].split(" (")[0].split(":")[0].strip()
    return s if s.startswith(("its ", "the ", "who ")) else s[:1].upper() + s[1:]


def cap(s):
    return s[:1].upper() + s[1:]


# ------------------------------------------------------------------ the 106 of 22 December

LANDS = dict(USA="the United States", CHN="China", IND="India", JPN="Japan", RUS="Russia", DEU="Germany", GBR="the United Kingdom")
INDUSTRY = dict(manufacturing="making things", software="software", internet="platforms and clouds", health="health and care", construction="building", hardware="computers and chips")
ENERGY = dict(sun="Energy from the sun", wind="Energy from wind", coal="Energy from coal", oil="Energy from oil", gas="Energy from gas", nuclear="Nuclear power")
TOOLS = dict(solar=("Price of solar panels", MATTER), battery=("Price of a battery", MATTER), supercomputer=("The fastest computer", MIND), house=("Price of a house", MATTER))
HOMES = dict(landline="Homes with a landline", mobile_only="Homes with only mobiles", youtube="Americans on YouTube", facebook="Americans on Facebook", reddit="Americans on Reddit",
             chatgpt="Americans using ChatGPT", pay_tv="Homes paying for TV")
FIRMS = {"nvidia": "NVIDIA", "spacex": "SpaceX", "anthropic": "Anthropic", "tsmc": "TSMC", "meta": "Meta", "openai": "OpenAI", "coreweave": "CoreWeave", "mistral": "Mistral", "intel": "Intel",
         "microsoft": "Microsoft", "visa": "Visa", "asml": "ASML", "google": "Google", "airbus": "Airbus", "arm": "Arm", "catl": "CATL", "samsung": "Samsung", "amazon": "Amazon",
         "eli-lilly": "Eli Lilly", "sk-hynix": "SK hynix"}
# a firm that stands on no Tree has the colour of its trade there
TRADES = {"alphabet": "google", "lilly": "eli-lilly", "abbvie": "medicines", "jnj": "medicines", "roche": "medicines", "berkshire": "insurers", "icbc": "banks", "jpmorgan": "banks",
          "mastercard": "cards", "chevron": "oil", "exxon": "oil", "cisco": "electronics", "coca_cola": "food-makers", "pg": "food-makers", "costco": "supermarkets",
          "palantir": "code", "palo-alto-networks": "code", "spacex": "telecoms", "tencent": "social-media", "tesla": "carmakers"}
_WORKS = {}


def firm_tier(i):
    """The colour of a firm, as on the Tree: of the tier most of its work is in (chain.json, by its own place there, else by its trade)."""
    if not _WORKS:
        _WORKS.update({n["id"]: n["works"] for n in json.loads(CHAIN.read_text(encoding="utf-8"))["nodes"]})
    w = _WORKS.get(i) or _WORKS.get(TRADES.get(i, ""))
    if w is None:
        raise SystemExit(f"{i}: no colour for this firm (chain.json has neither it nor its trade)")
    return max((MATTER, LIFE, MIND), key=lambda t: w[t])


# after a quarter has ended its report is out within two months
UNTIL_REPORT = 2
REPORTED = ("sales-next", "sales-third", "keeps-third")


# the pushes: word, group, colour
PUSHES = {"plug-cars": ("New cars with a plug", "technology", MATTER), "slimming": ("Americans on slimming drugs", "people", LIFE), "tariff": ("America\u2019s customs duty", "states", STEEL),
          "oil-price": ("Price of oil", "matter", MATTER), "hormuz": ("Oil through Hormuz", "matter", MATTER), "arms": ("World spending on arms", "states", STEEL),
          "capex": ("What four clouds build", "technology", MIND), "nvidia-china": ("NVIDIA\u2019s AI chips to China", "technology", MIND), "warmest": ("The warmest year", "matter", MATTER),
          "truce": ("The trade truce holds", "states", STEEL), "taiwan": ("Taiwan\u2019s waters dangerous", "states", STEEL)}


def register_name(q):
    """A few words for a question: what it is about and the year it closes. Group and colour with it."""
    p, year = q["id"].split("."), q["closes"][:4]
    family = p[0]
    if family == "people":
        return f"People in {LANDS[p[1]]}, {year}", "people", LIFE
    if family == "output":
        return f"Output a head, {LANDS[p[1]]}, {year}", "states", STEEL
    if family == "industry":
        return f"America\u2019s {INDUSTRY[p[1]]}, {year}", "states", STEEL
    if family == "energy":
        return f"{ENERGY[p[1]]}, {year}", "matter", MATTER
    if family == "tech":
        word, tier = TOOLS[p[1]]
        return f"{word}, {year}", "technology", tier
    if family == "homes":
        return f"{HOMES[p[1]]}, {year}", "people", MIND
    if family == "wealth":
        return (f"Wealth of the richest, {year}" if p[1] == "top1" else f"Number of billionaires, {year}"), "people", MIND
    if family == "power":
        return (f"Power of {LANDS[p[2]]}, {year}" if p[1] == "power" else f"Output share of {LANDS[p[2]]}, {year}"), "states", STEEL
    if family == "ten":
        word = "Ten largest that stay" if p[1] == "stay" else "A young firm among the ten" if p[1] == "newcomer" else f"{FIRMS[p[1]]} among the ten"
        return f"{word}, {year}", "firms", MIND if p[1] in ("stay", "newcomer") else firm_tier(p[1])
    if family == "gone":
        return (f"Firms gone, {year}", "firms", MIND) if p[1] == "count" else (f"{FIRMS[p[1]]} gone or bought, {year}", "firms", firm_tier(p[1]))
    if family == "kept":
        return f"What {FIRMS[p[1]]} keeps, {year}", "firms", firm_tier(p[1])
    if family == "sales":
        return f"{FIRMS[p[1]]}\u2019s sales, {p[2]}", "firms", firm_tier(p[1])
    if family == "hold":
        return (f"Leads lost by half, {year}", "firms", MIND) if p[1] == "count" else (f"{FIRMS[p[1]]}\u2019s lead lost, {year}", "firms", firm_tier(p[1]))
    if family == "recession":
        return f"A recession in America, {year}", "states", STEEL
    if family == "shares":
        return (f"US shares fall hard, {year}" if p[1] == "fall" else f"What US shares gain, {year}"), "states", STEEL
    if family == "push":
        word, group, tier = PUSHES[p[1]]
        return f"{word}, {year}", group, tier
    raise SystemExit(f"{q['id']}: no words for this question")


def rail(values, lo=None, hi=None, mid=None, q1=None, q3=None, simple=None, came=None, chance=False):
    """Where the marks stand on the rail, 0 at its left end to 1 at its right. A chance has the rail from 0 to 100; else the marks fill it with a margin."""
    if chance:
        at = lambda v: None if v is None else round(v, 4)
        return dict(left="0", right="100", lo=None, hi=None, mid=at(mid), q1=None, q3=None, simple=at(simple), came=at(came))
    all_ = [v for v in values if v is not None]
    a, b = min(all_), max(all_)
    pad = (b - a) * 0.07 or abs(a) * 0.1 or 1
    a, b = a - pad, b + pad
    at = lambda v: None if v is None else round((v - a) / (b - a), 4)
    return dict(left="", right="", lo=at(lo), hi=at(hi), mid=at(mid), q1=at(q1), q3=at(q3), simple=at(simple), came=at(came))


def verdict(ours, simple):
    """(were we nearer, were we farther off) from the two misses; None where neither was: the two said the same, or missed by as much."""
    if abs(ours - simple) <= 1e-9:
        return None, False
    return ours < simple, ours > simple


def register_plates(came):
    d, mark_now, mark = score.load(EDITION)
    if mark != mark_now:
        raise SystemExit("nothing is written: 2026-12.json is not the file that was locked")
    rows = {r["id"]: r for r in score.score(d, came)}
    out = []
    for q in d["questions"]:
        name, group, tier = register_name(q)
        at, read = when(q["read"])
        judged = q["by"] == "judged"
        sign = "\u2248 " if judged else ""
        o = came.get(q["id"])
        c = None if not o or o["came"] == "void" else o["came"]
        x, s, h = q["ours"], q["simple"], q["hunch"]
        unit = "" if not q["unit"] else " " + q["unit"].replace("% of", "of 100").replace("2010 = 100", "(2010 was 100)")
        if q["unit"] == "%":
            unit = " in 100"
        interested = " Its maker is among those asked about." if any(b in q["text"] for b in BUILDERS) else ""
        if q["kind"] == "chance":
            ours = f"{sign}{of100(x)} in 100"
            simple = f"{of100(s)} in 100, {short_by(q['simple_by'])}"
            model = None if h is None else f"A language model said \u2248 {of100(h)} in 100."
            bar = rail([], mid=x, simple=s, came=None if c is None else float(c), chance=True)
            was = None if c is None else "It happened." if c else "It did not happen."
        else:
            ours = f"{sign}{num(x[2])}{unit}; nine of ten between {num(x[0])} and {num(x[4])}"
            simple = f"{num(s[2])}, {short_by(q['simple_by'])}"
            model = None if h is None else f"A language model said \u2248 {num(h[2])}."
            bar = rail([x[0], x[4], s[2], c], lo=x[0], hi=x[4], mid=x[2], q1=x[1], q3=x[3], simple=s[2], came=c)
            bar["left"], bar["right"] = num(x[0]), num(x[4])
            was = None if c is None else f"{num(c)}{unit}."
        nearer, farther = None, False
        if c is not None:
            r = rows[q["id"]]
            nearer, farther = verdict(r["ours"], r["simple"])
        out.append(dict(id=q["id"], edition=0, group=group, tier=tier, month=at, read=read, locked=day(d["locked"]), name=name, ask=q["text"], ours=ours,
                        judged="No rule of ours speaks here: this is judged." if judged else "", simple=simple,
                        model="" if model is None else model + interested, closes=day(q["closes"]), who=who(q["settles"]), note="",
                        came=was, nearer=nearer, farther=farther, rail=bar))
    return out


# ------------------------------------------------------------------ the 522 of 27 December

def today_name(x):
    """A few words for a forecast of 27 December, its group and colour."""
    i, what = x["id"].rsplit(".", 1)
    name = x["who"].split(" (")[0]
    end = str(x["settle"]["when"])[-4:]
    year = lambda: x["asks"].split("2027-")[0] and when(x["settle"]["when"])[1][-4:]
    if x["kind"] == "person":
        return f"{name} among the richest, {end}", "people", MIND
    if x["kind"] == "state":
        word = {"people-2031": f"People in {name}, 2031", "growth-2031": f"{name}\u2019s growth to 2031", "voters-2030": f"{name} a democracy, 2030",
                "war-2031": f"A new war for {name}", "party-2028": "The same party wins, 2028"}.get(what)
        if what.startswith("head-"):
            word = f"{x['person']} in office, {what[5:]}"
        return word, "people" if what == "people-2031" else "states", LIFE if what == "people-2031" else STEEL
    if what.startswith("chief-"):
        return f"{x['person']} at {name}, {what[6:]}", "people", MIND
    y = str(x["settle"]["when"])[:4]
    if what.startswith("sales-"):
        return f"{name}\u2019s sales, {y}", "firms", firm_tier(i)
    if what == "keeps-third":
        return f"What {name} keeps, {y}", "firms", firm_tier(i)
    if what.startswith("ten-"):
        return f"{name} among the ten, {what[4:]}", "firms", firm_tier(i)
    raise SystemExit(f"{x['id']}: no words for this forecast")


def plain_words(text):
    """2027-09 in a sentence -> September 2027."""
    out = []
    for word in text.split(" "):
        bare = word.rstrip("?.,")
        if len(bare) == 7 and bare[4] == "-" and bare[:4].isdigit():
            word = month(bare) + word[len(bare):]
        out.append(word)
    return " ".join(out)


def far(a, b, times):
    """As settle.py counts a miss of an amount."""
    return abs(math.log(a / b)) if times and a > 0 and b > 0 else abs(a - b)


def today_plates(truth):
    state = settle.same_as_locked()
    if state != "as it was locked":
        raise SystemExit("nothing is written: " + state)
    book = json.loads(settle.FILE.read_text(encoding="utf-8"))
    held = json.loads(TODAY.read_text(encoding="utf-8"))["held"]
    chances = {}
    for x in book["forecasts"]:
        if "chance" in x:
            chances.setdefault(settle.group(x), []).append(x["chance"])
    share = {g: sum(v) / len(v) for g, v in chances.items()}                                  # the plain guess of settle.py: everybody gets the mean chance of the group
    of_ours = {g: len(v) for g, v in chances.items()}
    out = []
    for x in book["forecasts"]:
        name, group, tier = today_name(x)
        what = x["id"].rsplit(".", 1)[1]
        at, read = when(x["settle"]["when"])
        if what in REPORTED:
            at += UNTIL_REPORT
            read = f"{MONTHS[at % 12]} {2027 + at // 12}"
        t = truth.get(x["id"])
        c = None if not t or t.get("came") is None else float(t["came"])
        judged = x["id"].split(".")[0].upper() in LOST
        sign = "\u2248 " if judged else ""
        notes = x.get("notes") or []
        note = "Hardly any firm like it in the past: read the range, not the middle." if any(n.startswith("hardly") for n in notes) else ""
        nearer, farther, was = None, False, None
        if "chance" in x:
            ours = f"{sign}{of100(x['chance'])} in 100"
            plain = share[settle.group(x)]
            many = of_ours[settle.group(x)]
            simple = f"{of100(plain)} in 100, the mean of our own {many} answers" if many > 1 else f"{of100(plain)} in 100, our own answer: there is only one such question"
            r = x.get("reader")
            model = "" if r is None else f"A reading model said \u2248 {of100(r)} in 100. It is not counted."
            bar = rail([], mid=x["chance"], simple=plain, came=c, chance=True)
            if c is not None:
                was = "It happened." if c else "It did not happen."
                nearer, farther = verdict((x["chance"] - c) ** 2, (plain - c) ** 2)
        else:
            places = 1 if what == "growth-2031" or what == "people-2031" and x["high"] - x["low"] < 3 and x["high"] < 100 else 0
            unit = dict([("people-2031", " million people"), ("growth-2031", " in 100 a year"), ("sales-next", " billion dollars"), ("sales-third", " billion dollars"),
                         ("keeps-third", " cents of a dollar")])[what]
            n = lambda v: num(v, places)
            ours = f"{n(x['middle'])}{unit}; eight times of ten between {n(x['low'])} and {n(x['high'])}"
            simple = f"{n(x['now'])}, as it is now"
            model = ""
            bar = rail([x["low"], x["high"], x["now"], c], lo=x["low"], hi=x["high"], mid=x["middle"], simple=x["now"], came=c)
            bar["left"], bar["right"] = n(x["low"]), n(x["high"])
            if what.startswith("sales") or what == "keeps-third":
                kind = "sales" if what.startswith("sales") else "keeps"
                note = (note + "\n" if note else "") + held[kind]
            if c is not None:
                was = f"{n(c)}{unit}."
                times = settle.group(x).split("-")[0] in ("people", "sales")
                nearer, farther = verdict(far(x["middle"], c, times), far(x["now"], c, times))
        out.append(dict(id=x["id"], edition=1, group=group, tier=tier, month=at, read=read, locked=day(book["made"]), name=name, ask=plain_words(x["asks"]), ours=ours,
                        judged="This number is judged, not counted." if judged else "", simple=simple, model=model, closes=plain_words(str(x["settle"]["when"])),
                        who=who(x["settle"]["where"]), note=note, came=was, nearer=nearer, farther=farther, rail=bar))
    return out


# ------------------------------------------------------------------ the half-year: 28 December

ASKED = {"fortnight": "Two weeks\u2019 work in one go", "week-surely": "A week\u2019s work, four times in five", "paid-projects": "Three of four paid projects", "last-exam": "80 of 100 in the hardest exam",
         "at-the-screen": "75 of 100 at the screen", "new-games": "95 of 100 in new games", "run-27": "A training run above 10\u00b2\u2077", "china-six": "China less than six months behind",
         "gpt-7": "GPT-7 is out", "claude-6": "Claude 6 is out", "google-10": "Google reads 10,000 trillion pieces", "chatgpt-1500": "1.5 billion on ChatGPT", "firms-28": "28 of 100 firms use AI",
         "large-firms-55": "55 of 100 large firms use AI", "daily-20": "One in five uses AI daily", "rent-march": "Rent of a chip in March", "rent-june": "Rent of a chip in June",
         "anthropic-150": "Anthropic at 150 billion a year", "openai-75": "OpenAI at 75 billion a year", "openai-listed": "OpenAI on an exchange", "nvidia-140": "NVIDIA sells for 140 billion",
         "builders-250": "Four builders spend 250 billion", "builders-less": "Four builders spend less", "tsmc-600": "TSMC sells for 600 billion", "memory-cheaper": "Memory gets cheaper",
         "ai-venture": "60 of 100 venture dollars into AI", "turbines": "Turbines ordered for 230 billion", "more-power": "America makes more electricity", "dearer-power": "Electricity dearer at home",
         "oil-80": "Oil above 80 dollars", "china-cars": "Two of three new cars with a plug", "jobless-45": "Unemployment at 4.5", "young-85": "Unemployment of the young at 8.5",
         "call-centres": "Call centres under 300,000", "programmers": "Fewer work in systems design", "cuts-ai": "20,000 jobs cut for AI", "adverts": "More adverts for software makers",
         "output": "Output an hour up by 2.5", "fiverr": "Fewer buyers on Fiverr", "upwork": "Less money through Upwork", "founders": "150,000 new firms", "waymo-1500": "1.5 million rides a week",
         "lorries-million": "A million miles without a driver", "lorries-200": "200 lorries without a driver", "tesla-owners": "Owners\u2019 cars as robot taxis", "fed-475": "America\u2019s interest at 4.75",
         "bond-5": "Ten-year bonds at 5", "prices-35": "American prices up by 3.5", "growth-2": "America grows by more than 2", "tariff-8": "Tariffs paid at 8 of 100", "le-pen": "Le Pen wins in France",
         "ceasefire": "A ceasefire in Ukraine", "hormuz": "60 ships a day through Hormuz", "taiwan": "China attacks Taiwan", "leaders": "27 of 29 leaders still there",
         "one-ai-law": "One AI law for America", "shares-fall": "US shares fall by a fifth", "bitcoin-50": "A bitcoin above 50,000", "gold-4000": "Gold at 4,000"}
PLACE = {"Machines": "technology", "Use": "technology", "Wheels": "technology", "Money": "firms", "Building": "matter", "Work": "people", "States": "states", "Prices": "states"}
TOPIC = {"What machines can do": "Machines", "What it costs, who uses it": "Use", "The money": "Money", "Power and matter": "Building", "Work": "Work", "Machines that move": "Wheels", "States": "States", "Prices": "Prices"}


def beside(name):
    """A module of the half-year's folder under a name of its own: settle is there twice."""
    if str(HALF) not in sys.path:
        sys.path.append(str(HALF))
    spec = importlib.util.spec_from_file_location("half_" + name, HALF / (name + ".py"))
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


def three(v):
    """A number with three figures, as one says it."""
    if v is None:
        return ""
    if abs(v) >= 1e15:
        m, e = f"{v:.1e}".split("e")
        return m + " \u00d7 10" + "".join("\u2070\u00b9\u00b2\u00b3\u2074\u2075\u2076\u2077\u2078\u2079"[int(c)] for c in str(int(e)))
    return (f"{v:,.0f}" if abs(v) >= 100 else f"{v:.3g}").replace("-", "\u2212")


def tier_of(made, group):
    return {"matter": MATTER, "life": LIFE, "mind": MIND}.get(made, STEEL if group in ("States", "Prices") else MIND)


def half_plates(truth):
    half = beside("settle")
    state = half.same_as_locked()
    if state != "as it was locked":
        raise SystemExit("nothing is written: the half-year's forecasts: " + state)
    words, book = beside("words"), json.loads(half.FILE.read_text(encoding="utf-8"))
    scales = json.loads((HALF / "kinds.json").read_text(encoding="utf-8"))
    out = []
    for i, x in book["lines"].items():
        name, topic, made, unit, _ = words.W[i]
        unit = unit if unit.startswith(",") else " " + unit
        t = truth.get(i)
        c = None if not t or t.get("came") is None else half.on_the_day(i, t["came"])
        lo, hi = min(x["eighty"]), max(x["eighty"])
        bar = rail([lo, hi, x["now"], c], lo=lo, hi=hi, mid=x["middle"], q1=min(x["half"]), q3=max(x["half"]), simple=x["now"], came=c)
        bar["left"], bar["right"] = three(lo), three(hi)
        nearer, farther = None, False
        if c is not None:
            on = lambda v: half.now.into(v, scales[i]["scale"])
            nearer, farther = verdict(abs(on(x["middle"]) - on(c)), abs(on(x["now"]) - on(c)))
        note = "Our rule foretold twice this step. Of steps as large as that about half came before, so half is said." if "whole" in x else ""
        out.append(dict(id="half." + i, edition=2, group=PLACE[topic], tier=tier_of(made, topic), month=7, read="August 2027", locked=day(book["made"]), name=f"{name}, June 2027",
                        ask=f"{name}{',' if not unit.startswith(',') else ''}{unit}: where does it stand on 30 June 2027?", ours=f"{three(x['middle'])}{unit}; eight times of ten between {three(lo)} and {three(hi)}",
                        judged="", simple=f"{three(x['now'])}, as it is now", model="", closes="30 June 2027", who=who(x["where"]), note=note,
                        came=None if c is None else f"{three(c)}{unit}.", nearer=nearer, farther=farther, rail=bar))
    plain = sum(q["said"] for q in book["questions"]) / len(book["questions"])
    for q in book["questions"]:
        t = truth.get(q["id"])
        c = None if not t or t.get("came") is None else float(t["came"])
        nearer, farther = verdict((q["said"] - c) ** 2, (plain - c) ** 2) if c is not None else (None, False)
        y, m, _ = (int(v) for v in q["by"].split("-"))
        at = (y - 2027) * 12 + m                           # read in the month after the day it closes
        said = [f"Money on markets said {of100(q['market'])} in 100; it is counted in."] if q["market"] is not None else []
        said += [f"A reading model said \u2248 {of100(q['reader'])} in 100. It is not counted."] if q["reader"] is not None else []
        topic = TOPIC[q["group"]]
        out.append(dict(id="half." + q["id"], edition=2, group=PLACE[topic], tier=tier_of("matter" if topic in ("Building", "Wheels") else "mind" if topic not in ("States", "Prices") else "", topic),
                        month=at, read=f"{MONTHS[at % 12]} {2027 + at // 12}", locked=day(book["made"]), name=f"{ASKED[q['id']]}, 2027", ask=q["text"], ours=f"{of100(q['said'])} in 100",
                        judged="", simple=f"{of100(plain)} in 100, the mean of our own {len(book['questions'])} answers", model=" ".join(said), closes=day(q["by"]), who=who(q["settles"]), note="",
                        came=None if c is None else "It happened." if c else "It did not happen.", nearer=nearer, farther=farther, rail=rail([], mid=q["said"], simple=plain, came=c, chance=True)))
    return out


def stand(plates, total):
    """The two lines over the wall for a set of plates: how many there are, and how they stand. total: of all, where only a group is shown."""
    read = [p for p in plates if p["came"] is not None]
    if total is None:
        days = [str(n) for n in sorted({int(p["locked"].split()[0]) for p in plates})]
        # the days and their month stay on one line
        count = f"{len(plates)} forecasts, made on {', '.join(days[:-1])} and{chr(160)}{days[-1]}{chr(160)}December."
    else:
        count = f"{len(plates)} of the {total} forecasts."
    if not read:
        state = f"None is due yet. The first: {min(plates, key=lambda p: (p['month'], p['edition']))['read']}."
    else:
        state = f"Ours farther off than the simple guess in {sum(p['farther'] for p in read)} of {len(read)}."
    return count, state


def build(came, truth, asof, halves=None):
    plates = register_plates(came) + today_plates(truth) + (half_plates(halves or {}) if (HALF / "LOCK").exists() else [])
    groups = []
    for i, w in GROUPS:
        count, state = stand(plates if i == "all" else [p for p in plates if p["group"] == i], None if i == "all" else len(plates))
        groups.append(dict(id=i, word=w, count=count, state=state))
    about = "Every plate is one question, answered and locked in December 2026. It turns solid when the truth is in."
    if any(p["came"] is not None for p in plates):
        about += " Cracked: the simple guess was nearer."
    for p in plates:
        del p["farther"]
    return dict(about=about, first=2027, asof=asof, groups=groups, plates=plates)


def came_so_far():
    register = HERE / "outcomes.json"
    came = json.loads(register.read_text(encoding="utf-8")).get(EDITION, {}) if register.exists() else {}
    truth = json.loads(settle.TRUTH.read_text(encoding="utf-8")) if settle.TRUTH.exists() else {}
    halves = json.loads((HALF / "truth.json").read_text(encoding="utf-8")) if (HALF / "truth.json").exists() else {}
    # the curtain of today stands after the last month something was read in, and never before the day of locking (December 2026)
    days = [o["read"] for o in came.values() if o.get("read")] + [o["on"] for o in [*truth.values(), *halves.values()] if o.get("on")]
    asof = max([(int(d[:4]) - 2027) * 12 + int(d[5:7]) - 1 for d in days] + [-1])
    return came, truth, asof, halves


def made_up(until="2028-06"):
    """Truths drawn from what was said, for everything that could be read by then: to look at the picture, never for the app."""
    rng, came, truth = random.Random(3), {}, {}
    last = when(until)[0]
    for q in score.load(EDITION)[0]["questions"]:
        if when(q["read"])[0] > last:
            continue
        if q["kind"] == "chance":
            came[q["id"]] = dict(came=rng.random() < q["ours"])
        else:
            x = q["simple" if rng.random() < 0.4 else "ours"]
            came[q["id"]] = dict(came=round(x[2] + rng.uniform(-0.6, 0.6) * (x[4] - x[0]), 2))
    for x in json.loads(settle.FILE.read_text(encoding="utf-8"))["forecasts"]:
        if when(x["settle"]["when"])[0] > last:
            continue
        if "chance" in x:
            truth[x["id"]] = dict(came=int(rng.random() < x["chance"]))
        else:
            side = 1 if rng.random() < 0.5 else -1
            truth[x["id"]] = dict(came=round(x["middle"] + side * abs(rng.gauss(0, 0.8)) * abs(x["high"] - x["low"]) / 2.5, 3))
    halves = {}
    if (HALF / "LOCK").exists():
        book = json.loads((HALF / "forecasts-2027-06.json").read_text(encoding="utf-8"))
        halves = {i: dict(came=rng.uniform(min(x["eighty"]), max(x["eighty"]))) for i, x in book["lines"].items()} | {q["id"]: dict(came=int(rng.random() < q["said"])) for q in book["questions"]}
    return came, truth, last, halves


def write(data):
    return json.dumps(data, ensure_ascii=False, separators=(",", ":")) + "\n"


LOST = None


def main():
    global LOST
    import heads                                                                              # the states whose head lost an election: their number is judged
    LOST = {i.upper() for i in heads.LOST}
    if "--try" in sys.argv:
        to = pathlib.Path(sys.argv[sys.argv.index("--try") + 1])
        to.write_text(write(build(*made_up())), encoding="utf-8")
        print("made-up truths ->", to)
        return
    text = write(build(*came_so_far()))
    if "--check" in sys.argv:
        ok = OUT.exists() and OUT.read_text(encoding="utf-8") == text
        print("as it should be" if ok else "DIFFERENT from what this program writes")
        raise SystemExit(0 if ok else 1)
    OUT.write_text(text, encoding="utf-8")
    print(OUT.relative_to(ROOT), len(text) // 1000, "kB,", datetime.date.today().isoformat())


if __name__ == "__main__":
    main()
