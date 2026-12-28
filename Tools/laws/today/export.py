"""The locked forecasts as the app shows them: who stays, and the coming years of firms and states (order S25, packages A, C and D).

    python3 Tools/laws/today/export.py            writes Assets/Resources/Data/laws/today.json, only from a file that is locked and unchanged
    python3 Tools/laws/today/export.py --check    says whether the file still is what this program would write
    python3 Tools/laws/today/export.py --draft F  writes to F from forecasts that are not locked yet, to look at

All texts are ready made; the app reckons nothing. No sex, no face: the count knows the seat, not the person.
"""
import datetime
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import heads                                                                                 # noqa: E402
import learn                                                                                 # noqa: E402
import settle                                                                                # noqa: E402
import today                                                                                 # noqa: E402

OUT = HERE.parents[2] / "Assets/Resources/Data/laws/today.json"
FRONT = 14                                                                                   # as many names at first glance
HELD_SALES, HELD_KEEPS = 77, 72                                                              # of 100 such ranges, so many held when tried on the past
MONTHS = "January February March April May June July August September October November December".split()


def day(s):
    """2014-05-26 -> 26 May 2014; 2002-05 -> May 2002; 2005 -> 2005."""
    p = str(s).split("-")
    return " ".join(([str(int(p[2]))] if len(p) > 2 else []) + ([MONTHS[int(p[1]) - 1]] if len(p) > 1 else []) + [p[0]])


def of100(p):
    n = round(100 * p)
    return "fewer than 1" if n < 1 else "more than 99" if n > 99 else str(n)


def money(x):
    return f"{x / 1000:.2f} trillion dollars" if x >= 1000 else f"{x:,.0f} billion dollars" if x >= 10 else f"{x:.1f} billion dollars"


def between(a, b):
    """"290 and 560 billion dollars": the unit once where both ends have the same."""
    x, y = money(a), money(b)
    unit = y[y.index(" "):]
    return f"{x[:-len(unit)] if x.endswith(unit) else x} and {y}"


def bare(x):
    """The number alone, where the sentence has already named billions of dollars."""
    return money(x).replace(" billion dollars", "")


def cents(x):
    """Whole cents, without a minus before nothing."""
    return f"{round(x) + 0}"


def keeps_text(a):
    """What it keeps of each dollar, and before or after what: that is in the unit of the locked forecast."""
    when = a["unit"].split(", ", 1)[1]
    now = f"Keeps {cents(a['now'])} cents of each dollar {when}. In three years: {cents(a['middle'])}"
    if a["now"] < 0:
        now = f"Loses {cents(-a['now'])} cents of each dollar it takes in, {when}. In three years it " + (f"loses {cents(-a['middle'])}" if round(a["middle"]) < 0 else f"keeps {cents(a['middle'])}")
    return f"{now}, eight times of ten between {cents(a['low'])} and {cents(a['high'])}."


def alone_in_2026(s, g):
    """The year that is ending, where it went far from the mean of the five that stands beside it."""
    x, mean = s["growth"]["2026"], g["now"]
    if abs(x - mean) < 2 and (x < 0) == (mean < 0):
        return ""
    return f" In 2026 alone, by the IMF, it {'shrinks' if x < 0 else 'grows'} by {abs(x):.1f}."


def growth_held(s):
    """What became of such ranges in the past, for states as rich as this one: as they were, or only after they were widened."""
    held, wider = json.loads((HERE / "learned.json").read_text(encoding="utf-8"))["growth"]["held_and_widened_by_wealth"][
        ("under 8,000", "8,000 to 20,000", "over 20,000")[learn.Growth.wealth(1000 * s["output_ppp"] / s["people"] / 1.55)]]       # in the money of 2011, as today.py reckons it
    return "Widened until 80 of 100 held in the past." if wider > 1 else f"Of 100 such ranges, {round(100 * held)} held in the past."


def counted_lists(a, b):
    n, m = a["learned"].split()[0], b["learned"].split()[0]
    return f"Counted from {n} pairs of lists since 2006" + ("." if n == m else f" for 2027, {m} for 2031.")


def why_state(s):
    e, office = s["next_election"], s["office"]
    vote = f"The next vote is due by {day(e['day'])}." if e["day"] else ""
    if s["id"] in heads.LOST:
        return "Lost the last election and governs only until a successor is chosen."
    if s["can_stand"] == "no":
        return f"May not stand again. The term ends on {day(s['ends'])}."
    if s["id"] in ("IRN", "SAU"):
        return "No term and no vote."
    if s["id"] in ("CHN", "VNM", "ETH"):
        return f"Chosen by the party or the parliament, not by the voters. The next choice is due by {day(e['day'])}."
    if "Prime Minister" in office or "Chancellor" in office:
        return "Can fall any day when parliament wishes. " + vote
    if s["can_stand"] == "unclear":
        return "Has a fixed term; whether the rules allow one more is open. " + vote
    return "Has a fixed term and may stand again. " + vote


def in_office(c, words):
    """The sentence about since when: from words.json where the row's day is not the day the title was taken up, and with every break."""
    if "since" in words:
        return words["since"]
    out = "In office since " + day(c["since"])
    for b in c.get("breaks", []):
        a, z = day(b["from"]), day(b["to"])
        if b["from"][:7] == b["to"][:7]:
            a = a.split()[0]
        out += f", with a break from {a} to {z}"
    return out + "."


def why_firm(f, c, words):
    years = today.heads.when(today.ON) - today.heads.when((str(c["since"]) + "-07-01")[:10] if len(str(c["since"])) == 4 else (str(c["since"]) + "-15")[:10] if len(str(c["since"])) == 7 else c["since"])
    # whole years that are full: whoever does the sum from the day above must find no error
    said = [("Founded the firm. " if words.get("founder", c.get("founder")) else "") + (f"At the head for {int(years)} years" if years >= 2 else "At the head for a year" if years >= 0.9 else "At the head for less than a year")]
    if c.get("born"):
        said.append(f", born in {c['born']}")
    return "".join(said) + "."


def such_chief(x, c, year):
    """What the count says about chiefs like this one."""
    n = of100(x["chance"])
    if x["law"].startswith("the plain share"):
        return f"Of 100 chiefs, {n} were still there a year later."
    age = 2026.98 - c["born"] - 0.5 if c.get("born") else None
    who = "chiefs" if age is None else "chiefs under 55" if age < 55 else "chiefs of 55 to 62" if age < 62 else "chiefs over 62"
    return f"Of 100 {who}, {n} were still there three years later."


def build(book, locked):
    f = {x["id"]: x for x in book["forecasts"]}
    states, firms = today.rows("states.json"), today.rows("firms.json")
    lists = json.loads((HERE / "lists.json").read_text(encoding="utf-8"))
    words = json.loads((HERE / "words.json").read_text(encoding="utf-8"))
    unknown = set(words) - {"about"} - {s["id"].lower() for s in states} - {s["id"] for s in firms}
    assert not unknown, f"words.json speaks of seats that are not there: {sorted(unknown)}"
    word = lambda x: x.get("reader")
    out = []

    # leaders of states, the largest outputs first
    big = sorted(states, key=lambda s: -s["output_ppp"])
    for n, s in enumerate(big):
        i, land = s["id"].lower(), ("the " if s["id"] in today.THE else "") + s["name"]
        x = [f[f"{i}.head-{y}"] for y in ("2027", "2028", "2030")]
        w, judged = words.get(i, {}), s["id"] in heads.LOST
        out.append(dict(id=i, group="states", front=n < FRONT, seat=f"Leader of {land}", name=s["leader"], office=w.get("office", s["office"].split(" (")[0]), since=in_office(s, w),
                        size=round(s["output_ppp"]), chance=[a["chance"] for a in x], reader=[word(a) for a in x], why=why_state(s),
                        such=["This number is judged, not counted." if judged else f"Of 100 in such a seat, {of100(a['chance'])} would still be there at the end of {y}." for a, y in zip(x, ("2027", "2028", "2030"))],
                        judged=judged))
    # chiefs of firms, the most valuable first
    for n, s in enumerate(sorted(firms, key=lambda s: -float(s["value"]))):
        c, x = s["chief"][0], [f[f"{s['id']}.chief-{y}"] for y in ("2027", "2029")]
        w = words.get(s["id"], {})
        out.append(dict(id=s["id"], group="firms", front=n < FRONT, seat=f"Chief of {s['name']}", name=c["name"], office=w.get("office", c.get("title") or "chief executive officer"), since=in_office(c, w),
                        size=round(float(s["value"])), chance=[a["chance"] for a in x], reader=[word(a) for a in x], why=why_firm(s, c, w),
                        such=[such_chief(a, c, y) for a, y in zip(x, ("2027", "2029"))], judged=False))
    # the ten richest
    first = [t for t in lists["richest"] if t["year"] == 2026][0]["top"][:10]
    place = ("on the first three places", "on places four to six", "on places seven to ten")
    for n, name in enumerate(first):
        i, plain = learn.person(name).replace(" ", "-"), name.replace(" & family", "")
        x = [f[f"{i}.ten-{y}"] for y in ("2027", "2031")]
        # the place stands over the card and in the sentence about such places; a third time would be noise
        out.append(dict(id="rich-" + i, group="richest", front=True, seat=f"Place {n + 1} of the richest", name=plain, office="On the Forbes list of 2026", since="",
                        size=10 - n, chance=[a["chance"] for a in x], reader=[word(a) for a in x], why="",
                        such=[f"Of 100 {place[learn.group(n)]}, {of100(a['chance'])} were still among the ten {w} later." for a, w in zip(x, ("a year", "five years"))], judged=False))

    seen = {g["group"]: g for g in settle.count(book["forecasts"], {})}                      # nothing is settled yet; the shape stays the same afterwards
    assert not seen
    led = f["usa.head-2027"]["learned"].split(" years")[0]
    foot = "Locked on 27 December 2026. The date will tell." if locked else "Not locked yet."
    groups = [dict(id="states", name="Leaders of states", steel=True, dates=[dict(at=2027.0, name="today"), dict(at=2028.0, name="end of 2027"), dict(at=2029.0, name="end of 2028"), dict(at=2031.0, name="end of 2030")],
                   counted=f"Counted from {led} years of leaders in office, 1975 to 2015.", tried="Tried on 11,279 past cases first: it missed 9 in 100 less than the next best count.", foot=foot),
              dict(id="firms", name="Chiefs of large firms", steel=False, dates=[dict(at=2027.0, name="today"), dict(at=2028.0, name="end of 2027"), dict(at=2030.0, name="end of 2029")],
                   counted=f"Counted from {f['nvidia.chief-2027']['learned'].split(' chiefs')[0]} chiefs of 430 firms and offices.", tried="Tried on 1,467 past cases first. For one year nothing beats the plain share; for three years age helps a little.", foot=foot),
              dict(id="richest", name="The richest", steel=False, dates=[dict(at=2027.0, name="today"), dict(at=2027.25, name="spring 2027"), dict(at=2031.25, name="spring 2031")],
                   counted="Counted from the lists since 1987.", tried="Tried on 39 lists first: by place it missed 14 in 100 less than the plain share.", foot=foot)]

    def span(x, how):
        return dict(now=x["now"], low=x["low"], middle=x["middle"], high=x["high"], text=how(x).replace(" -", " \u2212"))

    def marks(x, form):                                                                       # the numbers at the marks, as the sentence writes them
        return [form(x[k]).replace("-", "\u2212") for k in ("now", "low", "middle", "high")]

    lands = []
    for s in big:
        i = s["id"].lower()
        p, g, v, w = (f[f"{i}.{k}"] for k in ("people-2031", "growth-2031", "voters-2030", "war-2031"))
        makes = [round(g["makes_2026"]), round(g["makes_2031"])]
        span5 = [round(g["makes_2026"] * (1 + g[k] / 100) ** 5) for k in ("low", "high")]      # the same range as of the growth, over the five years
        yes = lambda a, text: dict(chance=a["chance"], reader=word(a), says=f"reading model: \u2248 {of100(word(a))} of 100", text=text)
        d = 1 if p["high"] - p["low"] < 3 and p["high"] < 100 else 0                                # "between 22 and 23" says nothing
        unit = g["makes_2026"] >= 1000
        worth = lambda v: f"{v / 1000:.2f}" if unit else f"{v:,.0f}"
        lands.append(dict(id=s["id"], name=s["name"],
                          people=dict(span(p, lambda x: f"{x['now']:,.{d}f} million people today. 2031: {x['middle']:,.{d}f} million, eight times of ten between {x['low']:,.{d}f} and {x['high']:,.{d}f}."),
                                      marks=marks(p, lambda v: f"{v:,.{d}f}"), post="today", basis="The UN\u2019s count and its own range."),
                          growth=dict(span(g, lambda x: f"Grew {x['now']} in 100 a year over the last five years.{alone_in_2026(s, x)} To 2031: {x['middle']} a year, eight times of ten between {x['low']} and {x['high']}."
                                                        f" The IMF expects {x['beside']['IMF_2027']} in 2027 and {x['beside']['IMF_2031']} in 2031."), marks=marks(g, lambda v: f"{v:.1f}"), post="last five years", basis=growth_held(s),
                                      brief=f"{g['middle']} in 100 a year, eight times of ten between {g['low']} and {g['high']}. {growth_held(s)}".replace("-", "\u2212")),
                          makes=makes, makesRange=span5, makesPosts=["today", "2031"], makesMarks=[worth(v) for v in (g["makes_2026"], span5[0], g["makes_2031"], span5[1])],
                          makesHead=f"What it makes in a year, {'trillion' if unit else 'billion'} dollars",
                          makesText=f"Makes {money(g['makes_2026'])} worth a year, by what money buys there. 2031: about {money(g['makes_2031'])} in today\u2019s prices, eight times of ten between {between(*span5)}.",
                          voters=yes(v, f"Ruled by its voters in 2030: {of100(v['chance'])} of 100 states like it."),
                          war=yes(w, f"A new war against another state, with a thousand dead in a year, by 2031: {of100(w['chance'])} of 100 states in any five years. No other law did better.")))
    made = []
    for s in firms:
        i, x = s["id"], {}
        name = s["name"].split(" (")[0]
        if f"{i}.sales-next" in f:
            sold = money(f[f"{i}.sales-next"]["now"])
            date = lambda a: f"{MONTHS[int(a['settle']['when'][5:]) - 1]} {a['settle']['when'][:4]}"
            x["sales"] = [dict(at=float(a["settle"]["when"][:4]) + int(a["settle"]["when"][5:]) / 12, rare=bool(a.get("notes")),
                               **span(a, lambda x, a=a: f"{date(a)}: {money(x['middle'])} in a year, eight times of ten between {between(x['low'], x['high'])}."),
                               # short, for the Tree, where only a few lines have room
                               brief=f"{sold} in its last four quarters. {date(a)}: {bare(a['middle'])}, eight times of ten between {bare(a['low'])} and {bare(a['high'])}; of 100 such ranges, {HELD_SALES} held.")
                          for a in (f[f"{i}.sales-next"], f[f"{i}.sales-third"])]
            x["salesNow"] = f"Sold {money(f[f'{i}.sales-next']['now'])} worth in its last four quarters."
        if f"{i}.keeps-third" in f:
            a = f[f"{i}.keeps-third"]
            x["keeps"] = dict(span(a, keeps_text), rare=bool(a.get("notes")))
        if f"{i}.ten-2027" in f:
            x["ten"] = [dict(at=float(y) + 1, chance=f[f"{i}.ten-{y}"]["chance"], reader=word(f[f"{i}.ten-{y}"]), text=f"Among the ten most valuable at the end of {y}: {of100(f[f'{i}.ten-{y}']['chance'])} of 100.",
                             brief=f"Among the ten most valuable at the end of {y}: {of100(f[f'{i}.ten-{y}']['chance'])} of 100. Counted from {f[f'{i}.ten-{y}']['learned'].split()[0]} pairs of lists since 2006.") for y in ("2027", "2031")]
            x["tenBasis"] = counted_lists(f[f"{i}.ten-2027"], f[f"{i}.ten-2031"])
            x["place"] = f[f"{i}.ten-2027"]["now"]
        made.append(dict(id=i, name=name, **x))
    return dict(made=book["made"], locked=locked, title="A head is as solid as its chance.", never="Health, scandals and plans are not in the count. This is not about the person.",
                readerIs="A reading model that knows the names gives its own word. It has no weight here; from the end of 2027 on we count who was nearer.",
                rare="Hardly any firm like it in the past: read the range, not the middle.",
                held=dict(sales=f"Of 100 such ranges, {HELD_SALES} held in the past.", keeps=f"Of 100 such ranges, {HELD_KEEPS} held in the past."),
                groups=groups, heads=out, states=lands, firms=made)


def main():
    if "--draft" in sys.argv:
        to = pathlib.Path(sys.argv[sys.argv.index("--draft") + 1])
        to.write_text(json.dumps(build(today.everything(), False), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        print("draft ->", to)
        return
    state = settle.same_as_locked()
    if state != "as it was locked":
        raise SystemExit("nothing is written: " + state)
    text = json.dumps(build(json.loads(settle.FILE.read_text(encoding="utf-8")), True), ensure_ascii=False, separators=(",", ":")) + "\n"
    if "--check" in sys.argv:
        print("as it should be" if OUT.exists() and OUT.read_text(encoding="utf-8") == text else "DIFFERENT from what this program writes")
        return
    OUT.write_text(text, encoding="utf-8")
    print(OUT.relative_to(HERE.parents[2]), len(text) // 1000, "kB")


if __name__ == "__main__":
    assert datetime.date.fromisoformat(today.ON)
    main()
