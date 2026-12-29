"""What is praised, and what holds, for the app: Assets/Resources/Data/laws/wins.json (order S36).

    python3 Tools/laws/wins/export.py            writes the file from data/ideas.json, ../now/data/forecasters.json and words.py
    python3 Tools/laws/wins/export.py --check    says whether it is up to date and free of the words that only the workshop reads

The data keep the words of those who counted. On the way out they are put into words for readers who never had lessons in statistics: piece by
piece from words.SAY, then by one rule for all (our own codes go, an inner name becomes the name on the screen, a t says how sure a number is, our
counts of states read alike, and where "clearly" stands for one step of a count its cases say how much that is). No number changes on the way.
Whatever words of the workshop are left stop the program, with where they stand.
"""
import collections
import json
import pathlib
import re
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import words                                               # noqa: E402

OUT = HERE.parents[2] / "Assets/Resources/Data/laws/wins.json"
WORDS = {"strong": "well tested", "fair": "holds in part", "weak": "weak so far", "fell": "tested, and it fell"}
RECORDS = {"good": "good", "mixed": "mixed", "poor": "poor", "not scored": "not settled yet"}
KINDS = {"state": "States", "firm": "Firms", "person": "Persons"}
ORDER = list(WORDS)

# so many ideas head each column of "In times of change" on the page (the app shows five at first)
FOREMOST = 6

# our own codes and the words of the workshop; who made a number stays
CODES = [(r"\(package P\d, ", "("), (r"\bestimates in P\d", "estimates"), (r"\bown reckoning in P\d", "our own reckoning"), (r", in P\d(?=[;)])", ""), (r"\(P\d; ", "("), (r" \(P\d\)", ""),
         (r"\bworked out for this file from dated statements", "our own count of dated statements"), (r"\bworked out for this file from", "our own count from"), (r"\bcounted for this file", "counted by us")]

# what must not come back
STRANGE = {"a code of our own": r"\bP\d\b|\bpackage P",
           "a pointer by an inner name": r"\(see (?!\")",
           "a word of the workshop": r"\bthis file\b|own_test|under 'says'|\b(next|last) (entry|line)\b|what was opened",
           "a word of statisticians": r"\bt (\d|below)|\bp 0?\.\d|[Cc]orrelat|standard (deviation|step|error)|\blog\b|\(error |\bBrier\b|[Mm]edian|control group|elasticit|squared? error|mean square"
                                      r"|95 ?% range|usual spread|held equal|base rate|calibrat|\b[Oo]ne step (more|of)\b|usual step|firm-year|coefficient|percentile"
                                      r"|\brange \d|\b\d\dth place\b|\b(nothing|never|no longer|not|less|as|but|moderately|neither|stays?) firm\b|\b(not|go|goes|went) firmly\b",
           "a mark that only export.py reads": r"learly\[",
           "a person's sex": r"\b([Hh]e|[Hh]im|[Hh]is|[Hh]imself|[Ss]he|[Hh]er|[Hh]ers|[Hh]erself)\b|\b(lay|chair)m[ae]n\b"}

# one of our own counts of states, as the data have it
COUNT = re.compile(r"(\d+) states with a million people or more; sign: (.+); growth of output a head 2000 to 2025, income of 2000 held equal")
WENT = re.compile(r"one standard step more(?: even)?( \([^)]*\))? went with ([+-]?\d\.\d\d) points of growth a year \(t (\d+\.\d)\); differences in growth explained: (\d+)% without the sign, (\d+)% with it; "
                  r"set on 2000 to 2012 and tried on 2012 to 2025, its guesses correlate (\d\.\d\d) with what came \(income alone (\d\.\d\d)\)(?:; (.+))?")

NUMBER = re.compile(r"\d+(?:,\d{3})*(?:\.\d+)?")
STEP = re.compile(r"(?<=learly)\[([^\]]+)\]")               # "clearly[states]": one step of a count, as much as states usually lie from the average

found = collections.Counter()                              # how often each piece of words.py was met
names = {}                                                 # id: the name an idea has on the screen


def clean(s):
    """One line of plain signs."""
    return re.sub(r"\s+", " ", str(s or "")).strip().replace("`", "").replace(" — ", ": ").replace("—", ": ").replace("’", "'")


def said(i, s):
    """What the data say of `i`, with the pieces that words.SAY says otherwise."""
    s = clean(s)
    for n, (old, new) in enumerate(words.SAY.get(i, [])):
        found[i, n] += s.count(old)
        s = s.replace(old, new)
    return s


def chance(t):
    """How sure a difference is, from the t of those who counted: its size over its margin of error."""
    return "far beyond chance" if t >= 3 else "hardly chance" if t >= 2 else "may be chance"


def ruled(s):
    """What one rule can say for all."""
    for old, new in CODES:
        s = re.sub(old, new, s)
    # "(see return-to-average)" and "(see 'Working well with others')": by the name on the screen
    s = re.sub(r"\(see ([a-z]+(?:-[a-z]+)*)\)", lambda m: f'(see "{names[m[1]]}")' if m[1] in names else m[0], s)
    s = re.sub(r"\(see (?:the idea )?'(.+?)'\)", lambda m: f'(see "{m[1]}")' if m[1] in names.values() else m[0], s)
    s = re.sub(r"(\(|, )t (\d+\.\d)(?=\))", lambda m: m[1] + chance(float(m[2])), s)
    return re.sub(r"95 % range (\S+) to (\S+?)( %)?(?=[;:,)]|$)", r"\1 to \2\3 once chance is allowed for", s)


def plain(i, s):
    """What the data say of `i`, in everyday words."""
    return ruled(said(i, s))


def counted(cases, result):
    """One of our own counts of states: both sentences are made anew from its numbers, so that all of them read alike."""
    states, sign = COUNT.fullmatch(cases).groups()
    size, points, t, alone, both, foretold, income, tail = WENT.fullmatch(result).groups()
    found["sign", sign] += 1
    if tail and not tail[0].isupper():
        sys.exit(f"words.SAY has no sentence for the rest of a count of states: {tail}")
    times = "(log" in sign
    sign, where = words.SIGNS[sign]
    if times and "how many times" not in sign + (tail or ""):
        sys.exit(f"nothing says that this is counted by how many times more, and not by how many more: {sign}")
    more, sure = float(points), chance(float(t))
    went = f"grew {abs(more):.2f} points a year {'faster' if more > 0 else 'more slowly'}, {'which ' if sure.startswith('may') else ''}{sure}" if float(t) else f"grew just as fast ({points} points of difference)"
    than = f"income alone for {alone}%" if alone != both else "no more than income alone"
    ahead = round(100 * float(foretold)) - round(100 * float(income))
    better = "better" if ahead > 4 else "hardly better" if ahead > 0 else "no better"
    return (f"{states} states with a million people or more: {sign}, and growth of output a head from 2000 to 2025, allowing for how rich each was in 2000",
            f"{where.replace('clearly', 'clearly[states]')}{size or ''}, output a head {went}. Together with income this accounts for {both}% of the differences in growth between states, {than}. "
            f"A rule drawn from 2000 to 2012 and tried on 2012 to 2025 foretold growth {better} than income alone: {foretold} against {income} {words.SCALE}{'. ' + tail if tail else ''}")


def deed(s):
    """What one would do by it, begun with the deed: "One would take more school ..." is "Take more school ..."."""
    if not s.startswith("One would "):
        return s
    s = re.sub(r"^One would (not )?(\w)", lambda m: "Do not " + m[2] if m[1] else m[2].upper(), s)
    return s.replace(", and would ", ", and ")


def tester(s):
    """Who tested it. A count of ours is said to be ours; where it is described stands in ideas.json."""
    return re.sub(r"^own (?=count|check|look)", "our own ", re.sub(r" \(method: see own_test\)", "", s))


def test(i, t):
    cases, result = said(i, t.get("cases")), said(i, t["result"])
    if COUNT.fullmatch(cases):
        cases, result = counted(cases, result)
    whose = sorted(set(STEP.findall(result)))
    if len(whose) > 1:
        sys.exit(f"{i}: one 'clearly' cannot stand for {' and '.join(whose)}: {result}")
    if whose:
        cases, result = f"{cases}{'. ' if cases else ''}'Clearly' means by as much as {whose[0]} usually lie from the average", STEP.sub("", result)
    return {"who": tester(plain(i, t.get("who"))), "year": t.get("year"), "cases": ruled(cases), "result": ruled(result), "for": {True: 1, False: -1}.get(t.get("for"), 0), "url": t["url"]}


def number(s):
    """What a forecaster says, as a reader reads it: "64 of 100", "29.5 (22 to 40)", "1,712 to 1,797"."""
    many = lambda v: (f"{v:,.4g}" if abs(v) < 1000 else f"{v:,.0f}") if isinstance(v, (int, float)) else str(v)
    r = s.get("range")
    if s.get("value") is not None:
        return many(s["value"]) + (f" ({many(r[0])} to {many(r[1])})" if r else "")
    if s.get("p") is None:
        return "" if not r else f"{100 * r[0]:.0f} to {100 * r[1]:.0f} of 100" if max(r) <= 1 else f"{many(r[0])} to {many(r[1])}"
    return f"{100 * s['p']:.0f} of 100" + (f" ({100 * r[0]:.0f} to {100 * r[1]:.0f})" if r else "")


def statement(text, value):
    """What somebody says, and its number: "...: more than" belongs before the number, which stands first."""
    m = re.search(r":? (more than|at least|less than|at most)$", text)
    return {"text": text[:m.start()], "number": f"{m[1]} {value}"} if m and value else {"text": text, "number": value}


def surplus(r):
    """How many more tests speak for an idea than against it."""
    return sum({True: 1, False: -1}.get(t.get("for"), 0) for t in r["tests"])


def ideas():
    rows = json.loads((HERE / "data/ideas.json").read_text(encoding="utf-8"))
    ids = {r["id"] for r in rows}
    lost = [i for i in [*words.FIRST, *words.SHORT, *words.KNOWN, *words.SOUGHT] if i not in ids]
    if lost:
        sys.exit(f"words.py names ideas that are not there: {lost}")
    names.update({r["id"]: words.SHORT.get(r["id"], clean(r["name"])) for r in rows})
    # in times of change: tested ones that do not live from calm, the better tested first, then those with more tests for them than against, then those
    # that the change makes count more, then what one can act on, then those the picture names first
    pick = lambda r: (ORDER.index(r["grade"]), -surplus(r), {"changing": 0, "both": 1}[r["when"]], -r["more"], not r["act"], r["id"] not in words.FIRST)
    change = {}
    for about in KINDS:
        some = sorted((r for r in rows if r["about"] == about and r["grade"] in ("strong", "fair") and r["when"] != "calm" and r["more"] >= 0 and r["act"] and r.get("practice")), key=pick)
        change.update({r["id"]: n + 1 for n, r in enumerate(some)})
        torn = [r["id"] for r in some[:FOREMOST] if surplus(r) <= 0]
        if torn:
            sys.exit(f"in times of change, among the first {FOREMOST} of {about}, as many tests speak against as for: {torn}")
    out = []
    for r in sorted(rows, key=lambda r: (list(KINDS).index(r["about"]), ORDER.index(r["grade"]))):
        i, name = r["id"], names[r["id"]]
        if len(name) > 40:
            sys.exit(f"{i}: a shorter name for the picture, please, in words.SHORT ({len(name)}: {name})")
        out.append({"id": i, "about": r["about"], "name": name, "known_as": words.KNOWN.get(i, []), "sought_as": words.SOUGHT.get(i, []), "who": plain(i, r["who"]), "year": r["year"], "grade": r["grade"],
                    "claim": plain(i, r["claim"]), "tests": sorted((test(i, t) for t in r["tests"]), key=lambda t: str(t["year"])), "against": plain(i, r.get("against")), "do": deed(plain(i, r.get("practice"))), "when": plain(i, r.get("holds_when")),
                    "now": plain(i, r.get("now")), "watch": plain(i, r.get("sign")), "url": r["url"], "first": i in words.FIRST, "change": change.get(i, 0)})
    return out


def count(i, n, s):
    """One count of somebody's record: by whom, of what, what came out, what its number says, and what stands beside it."""
    what, result, against, measure = plain(i, s["what"]), plain(i, s["result"]), plain(i, s.get("against")), clean(s["measure"])
    if measure not in words.MEASURES:
        sys.exit(f"{i}: words.MEASURES does not say what this counts: {measure}")
    found["measure", measure] += 1
    # "58 % (299)" says of how many: "58 % (299 of 518)"
    m = re.match(r"(\d+) %( hit)? \((\d+)\)", result)
    if m:
        of = next((k for k in NUMBER.findall(what) if int(k.replace(",", "")) and round(100 * int(m[3]) / int(k.replace(",", ""))) == int(m[1])), None)
        if of is None:
            sys.exit(f"{i}: of how many are these? {m[0]}; {what}")
        result = f"{m[1]} %{m[2] or ''} ({m[3]} of {of}){result[m.end():]}"
    return {"by": re.sub(r"^(he him|she her)self\b", words.FORECASTERS[i][0], plain(i, s["by"])), "home": bool(s.get("own")), "what": what, "result": result,
            "says_what": words.BESIDE.get((i, n), words.MEASURES[measure]), "against": "" if against == "none" else against, "url": s.get("url") or ""}


def forecasters():
    d = json.loads((HERE.parent / "now/data/forecasters.json").read_text(encoding="utf-8"))
    ids = [r["id"] for r in d["records"]]
    if sorted(ids) != sorted(words.FORECASTERS):
        sys.exit(f"words.FORECASTERS and the data differ: {set(ids) ^ set(words.FORECASTERS)}")
    out = []
    for i, (name, line) in words.FORECASTERS.items():
        r = next(x for x in d["records"] if x["id"] == i)
        says = [{**statement(plain(i, s["claim"]), number(s)), "for": s["for"], "said": s["said"], "url": s["url"]} for s in d["says"] if s["who"] == i and s["for"] <= "2027-12-31"] if r["grade"] in ("good", "mixed") else []
        out.append({"id": i, "name": name, "line": line, "grade": r["grade"], "field": plain(i, r["field"]), "why": plain(i, r.get("why")), "counts": [count(i, n, s) for n, s in enumerate(r["scored"])], "says": says})
    return sorted(out, key=lambda r: list(RECORDS).index(r["grade"]))


def texts(b):
    """Every sentence of the book with its place, but for the names that others gave an idea and the words by which it is looked for."""
    for r in b["ideas"]:
        yield from ((f"{r['id']}.{k}", r[k]) for k in ("name", "who", "claim", "against", "do", "when", "now", "watch"))
        yield from ((f"{r['id']}.tests[{n}].{k}", t[k]) for n, t in enumerate(r["tests"]) for k in ("who", "cases", "result"))
    for r in b["forecasters"]:
        yield from ((f"{r['id']}.{k}", r[k]) for k in ("name", "line", "field", "why"))
        yield from ((f"{r['id']}.counts[{n}].{k}", c[k]) for n, c in enumerate(r["counts"]) for k in ("by", "what", "result", "says_what", "against"))
        yield from ((f"{r['id']}.says[{n}].{k}", s[k]) for n, s in enumerate(r["says"]) for k in ("text", "number"))


def strange(b):
    """The words that only the workshop reads, each with its place."""
    for place, s in texts(b):
        for what, pattern in STRANGE.items():
            # He is a family name as well
            m = re.search(pattern, re.sub(r"\bHe\b", "", s) if place.endswith(".who") else s)
            if m:
                yield f"{place}: {what}, \"{m[0]}\": {s}"


def loose():
    """Pieces of words.py that meet nothing, meet twice, bring a number that the data do not have there, or say "clearly" for a step and not for whose."""
    for i, some in words.SAY.items():
        for n, (old, new) in enumerate(some):
            if found[i, n] != 1:
                yield f"words.SAY[{i!r}]: found {found[i, n]} times, not once: {old}"
            # 0 and 1 are the ends of a scale
            own = set(NUMBER.findall(new)) - set(NUMBER.findall(old)) - {"0", "1"} - {k for j, k in words.RECKONED if j == i}
            if own:
                yield f"words.SAY[{i!r}] brings {', '.join(sorted(own))}, which the data do not have there: {new}"
            if re.search(r"\bstep\b", old) and re.search(r"learly(?!\[)", new):
                yield f"words.SAY[{i!r}] says 'clearly' for one step and not for whose, as in clearly[states]: {new}"
    yield from (f"words.SIGNS: met {found['sign', s]} times, not once: {s}" for s in words.SIGNS if found["sign", s] != 1)
    yield from (f"words.MEASURES: never met: {m}" for m in words.MEASURES if not found["measure", m])
    for i in {**words.KNOWN, **words.SOUGHT}:
        some = [k.lower() for k in (names[i], *words.KNOWN.get(i, []), *words.SOUGHT.get(i, []))]
        yield from (f"words.KNOWN or words.SOUGHT, {i!r}: its name or a word before it says so already: {k}" for n, k in enumerate(some) if any(k in before for before in some[:n]))


def book():
    a, b = ideas(), forecasters()
    return {"note": "Written by Tools/laws/wins/export.py. The tests were counted; how well an idea is tested was judged from them, when it holds was judged by a reading model.", "read": "2026-12-28",
            "grades": WORDS, "records": RECORDS, "kinds": KINDS, "ideas": a, "forecasters": b}


def main():
    b = book()
    wrong = [*loose(), *strange(b)]
    if wrong:
        sys.exit("\n".join(wrong))
    text = json.dumps(b, ensure_ascii=False, separators=(",", ":")) + "\n"
    if "--check" in sys.argv:
        ok = OUT.exists() and OUT.read_text(encoding="utf-8") == text
        print("wins.json is", "up to date" if ok else "not what would be written: python3 Tools/laws/wins/export.py")
        sys.exit(0 if ok else 1)
    OUT.write_text(text, encoding="utf-8")
    n = lambda about, g: sum(r["about"] == about and r["grade"] == g for r in b["ideas"])
    print(f"{len(b['ideas'])} ideas ({', '.join(k + ' ' + '/'.join(str(n(k, g)) for g in WORDS) for k in KINDS)}), {len(b['forecasters'])} forecasters with {sum(len(f['says']) for f in b['forecasters'])} statements; {len(text):,} bytes")


if __name__ == "__main__":
    main()
