#!/usr/bin/env python3
"""Reads the book of laws, works out every check anew, and says what is wrong.

    python3 Tools/laws/check.py                 all eras; writes Tools/laws/results.json
    python3 Tools/laws/check.py planets stars   only these; writes nothing
    python3 Tools/laws/check.py planets --all   also prints the laws whose check is fine
    python3 Tools/laws/check.py --table         the table of README.md, counted anew, and what else the pages say in numbers

A law is an entry in eras/<era>.json and up to three functions in eras/<era>.py (@law, @check, @curve; see core.py). What a law
foretells is never typed in: this program calls the function. An entry that breaks a rule of the book is reported and makes the
program end with 1.
"""
import importlib.util
import json
import math
import os
import statistics
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import core  # noqa: E402
import plan  # noqa: E402
import tex  # noqa: E402

GRADES = {
    "law": "tested to the last digit we can measure, and never seen to fail where it applies",
    "rule": "holds on the whole, with a known miss, also on cases it was not made from",
    "model": "explains what was seen; its forecasts are mixed or not yet tried",
    "conjecture": "nobody could test it yet",
    "fell": "was tested and failed; kept because its failure teaches something",
}
BASIS = ("measured", "study", "reported", "derived", "estimate")
LONGEST = {"name": 38, "title": 60, "says": 110, "line": 60, "foretells": 220, "holds": 200, "breaks": 220, "why_grade": 260}
NEEDED = ("id", "name", "title", "who", "forms", "grade", "why_grade", "tex", "line", "says", "symbols", "starts", "still", "foretells", "sees",
          "holds", "breaks", "needs", "hands_on", "sources")
ERA_OF = {i: era for era, _, _, laws in plan.ERAS for i in laws}


def load_functions(era):
    path = os.path.join(HERE, "eras", era + ".py")
    if not os.path.exists(path):
        return f"{era}.py is missing"
    spec = importlib.util.spec_from_file_location("laws_" + era.replace("-", "_"), path)
    module = importlib.util.module_from_spec(spec)
    try:
        spec.loader.exec_module(module)
    except Exception as e:
        return f"{era}.py: {type(e).__name__}: {e}"
    return None


def number(x):
    return isinstance(x, (int, float)) and not isinstance(x, bool) and math.isfinite(x)


def look_at(era, entry, known, problems, asked):
    i = entry.get("id", "?")

    def bad(text):
        problems.append(f"{era}/{i}: {text}")

    for k in NEEDED:
        if k not in entry:
            bad(f"'{k}' is missing")
    for k, n in LONGEST.items():
        v = entry.get(k)
        if v is not None and (not isinstance(v, str) or not v.strip()):
            bad(f"'{k}' is no text")
        elif v and len(v) > n:
            bad(f"'{k}' has {len(v)} characters, {n} are allowed")
    for k in ("name", "says", "foretells", "holds", "breaks", "why_grade"):
        if "\u2014" in str(entry.get(k, "")) or "\u2013 " in str(entry.get(k, "")):
            bad(f"'{k}' has a long dash")
    if entry.get("grade") not in GRADES:
        bad(f"grade '{entry.get('grade')}' is none of {', '.join(GRADES)}")
    forms = entry.get("forms") or []
    if not 1 <= len(forms) <= 2 or any(f not in plan.FORMS for f in forms):
        bad(f"forms {forms}: one or two of {', '.join(plan.FORMS)}")
    try:
        tex.mathml(entry.get("tex", ""))
    except Exception as e:
        bad(f"tex: {e}")
    for s in entry.get("symbols") or []:
        if not (isinstance(s, list) and len(s) == 3 and all(isinstance(x, str) for x in s)):
            bad(f"symbol {s}: [sign, what it means, unit]")
    starts = entry.get("starts") or {}
    if not (number(starts.get("years_ago")) or number(starts.get("after_bang_years"))):
        bad("starts: {\"years_ago\": n} or {\"after_bang_years\": n}")
    sees = entry.get("sees") or {}
    if not (sees.get("how_far") and sees.get("what_ends_it")):
        bad("sees: {\"how_far\": ..., \"what_ends_it\": ...}")
    for k in ("needs", "hands_on"):
        for o in entry.get(k) or []:
            if o not in known:
                bad(f"{k}: there is no law '{o}'")
            if o == i:
                bad(f"{k}: itself")
    if not entry.get("sources"):
        bad("no source")
    for s in entry.get("sources") or []:
        if not (s.get("what") and s.get("source")):
            bad("a source needs 'what' and 'source'")
    words = entry.get("words") or []
    if not isinstance(words, list) or len(words) > 12 or any(not isinstance(w, str) or not w.strip() or w != w.strip() for w in words) or len(set(words)) != len(words):
        bad("words: up to twelve different words or phrases")
    if i not in core.LAWS:
        bad("no @law function")
    c = entry.get("check")
    out = {"era": era}
    if c is None:
        if entry.get("grade") not in ("conjecture",):
            bad("no check (only a conjecture may go without)")
        elif not entry.get("why_no_check"):
            bad("a conjecture without a check says why in 'why_no_check'")
    else:
        for k in ("question", "measured", "unit", "basis", "source", "fitted"):
            if k not in c:
                bad(f"check: '{k}' is missing")
        if c.get("basis") not in BASIS:
            bad(f"check: basis '{c.get('basis')}' is none of {', '.join(BASIS)}")
        if not number(c.get("measured")):
            bad("check: 'measured' is no number")
        if i not in core.CHECKS:
            bad("no @check function")
        else:
            t = time.process_time()
            try:
                p = core.CHECKS[i]()
            except Exception as e:
                p = None
                bad(f"@check: {type(e).__name__}: {e}")
            if time.process_time() - t > 8:
                bad(f"@check took {time.process_time() - t:.0f} s, 8 are allowed")
            if p is not None and not number(p):
                bad(f"@check gave {p!r}, one number is wanted")
                p = None
            if p is not None and number(c.get("measured")):
                m, e = c["measured"], c.get("error") or 0
                miss = p - m
                out.update(predicted=float(f"{p:.6g}"), measured=m, error=e, unit=c["unit"], fitted=bool(c.get("fitted")),
                           miss_percent=round(100 * miss / m, 2) if m else None, sigmas=round(abs(miss) / e, 1) if e else None)
    if i in core.CURVES:
        t = time.process_time()
        try:
            k = core.CURVES[i]()
            if not all(x in k for x in ("x", "xunit", "y", "yunit", "line")):
                bad("@curve needs x, xunit, y, yunit, line")
            elif not 8 <= len(k["line"]) <= 400 or not all(number(a) and number(b) for a, b in k["line"]):
                bad("@curve: line wants 8 to 400 pairs of numbers")
            elif (k.get("logx") and min(a for a, _ in k["line"]) <= 0) or (k.get("logy") and min(b for _, b in k["line"]) <= 0):
                bad("@curve: nought or less on a log axis")
            elif k.get("points") and not k.get("source"):
                bad("@curve: measured points need a source")
            elif k.get("second") and not (len(k.get("names") or ()) == 2 and 8 <= len(k["second"]) <= 400 and all(number(a) and number(b) for a, b in k["second"])):
                bad("@curve: a second line wants 8 to 400 pairs of numbers, and names for both")
            else:
                out["curve"] = True
                if i in core.TURNS:
                    turned(i, bad)
        except Exception as e:
            bad(f"@curve: {type(e).__name__}: {e}")
        if time.process_time() - t > 8:
            bad("@curve is too slow")
    return out


def turned(i, bad):
    """The number a reader may turn: its values, the line for each, and what the law says then."""
    t = core.TURNS[i]
    if not all(k in t for k in ("name", "unit", "values", "start", "tell")):
        return bad("turn needs name, unit, values, start, tell")
    v = list(t["values"])
    if not 4 <= len(v) <= 9 or sorted(set(v)) != sorted(v) or v not in (sorted(v), sorted(v, reverse=True)) or t["start"] not in v:
        return bad("turn: four to nine values in order, and the start among them")
    plain = core.CURVES[i]()
    for x in v:
        k = core.CURVES[i](x)
        if x == t["start"] and [tuple(r) for r in k["line"]] != [tuple(r) for r in plain["line"]]:
            bad("turn: with its start value the picture must be the plain one")
        if not 8 <= len(k["line"]) <= 400 or not all(number(a) and number(b) for a, b in k["line"]):
            bad(f"turn: at {x} the line is no line")
        what, said, unit = t["tell"](x)
        if not (isinstance(what, str) and what and number(said) and isinstance(unit, str)):
            bad(f"turn: at {x} 'tell' wants words, a number and a unit")
    if len({t["tell"](x)[0] for x in v}) != 1:
        bad("turn: 'tell' speaks of the same thing at every value")


def run(eras, show_all=False, quiet=False):
    known = set(ERA_OF)
    entries, problems, results = {}, [], {}
    for era in eras:
        path = os.path.join(HERE, "eras", era + ".json")
        if not os.path.exists(path):
            problems.append(f"{era}.json is missing")
            continue
        try:
            book = json.load(open(path, encoding="utf-8"))
        except Exception as e:
            problems.append(f"{era}.json: {e}")
            continue
        entries[era] = book.get("laws") or []
        known |= {x.get("id") for x in entries[era]}
        wrong = load_functions(era)
        if wrong:
            problems.append(wrong)
        asked = [x for e, _, _, l in plan.ERAS if e == era for x in l]
        have = [x.get("id") for x in entries[era]]
        for x in asked:
            if x not in have and x not in (book.get("left_out") or {}):
                problems.append(f"{era}/{x}: asked for, not there, and not in 'left_out'")
        for x in set(have):
            if have.count(x) > 1:
                problems.append(f"{era}/{x}: twice")
            if ERA_OF.get(x, era) != era:
                problems.append(f"{era}/{x}: belongs to {ERA_OF[x]}")
    for era, laws in entries.items():
        if not quiet:
            print(f"\n{era}: {len(laws)} laws")
        for x in laws:
            r = look_at(era, x, known, problems, None)
            results[x.get("id")] = r
            if quiet or "predicted" not in r:
                if not quiet and show_all:
                    print(f"  {x.get('id'):24} {x.get('grade'):11} no check")
                continue
            m = r["miss_percent"]
            near = (r["sigmas"] is not None and r["sigmas"] <= 2) or (m is not None and abs(m) <= 10)
            if show_all or not near:
                print(f"  {x.get('id'):24} {x.get('grade'):11} says {r['predicted']:<12g} measured {r['measured']:<12g} {r['unit'][:22]:22} "
                      f"off by {m if m is not None else 0:+.1f}%{'' if r['sigmas'] is None else f', {r['sigmas']} sigma'}{'  (fitted)' if r['fitted'] else ''}")
    return entries, results, problems


def times_off(r):
    """How far off, in 100: the larger of the two numbers against the smaller, so that half and double miss by the same."""
    a, b = sorted((abs(r["predicted"]), abs(r["measured"])))
    return 0 if a == b else 100 * (b / a - 1) if a else math.inf


def table(entries, results):
    """The numbers README.md, THEORY-4.md and the handoff pages give of the book, on numbers a law was not fitted to."""
    names = {era: name for era, name, _, _ in plan.ERAS}
    tier_of = {era: tier for era, _, tier, _ in plan.ERAS}
    missed = {}
    for era in names:
        if era not in entries:
            print(f"| {names[era]} | | | | *waits, see below* |")
            continue
        grades = [x["grade"] for x in entries[era]]
        v = [times_off(results[x["id"]]) for x in entries[era] if "predicted" in results[x["id"]] and not results[x["id"]]["fitted"]]
        missed.setdefault(tier_of[era], []).extend(v)
        weak = str(grades.count("model")) + "".join(f" + {n} {word}" for n, word in ((grades.count("conjecture"), "untried"), (grades.count("fell"), "fell")) if n)
        print(f"| {names[era]} | {len(grades)} | {grades.count('law') + grades.count('rule')} | {weak} | {statistics.median(v):.0f} |")
    for tier, v in missed.items():
        print(f"{tier}: middle miss {statistics.median(v):.1f} in 100, {100 * sum(x <= 10 for x in v) / len(v):.0f} of 100 within a tenth ({len(v)} checks)")
    every = [(era, x["grade"]) for era, laws in entries.items() for x in laws]
    print(", ".join(f"{g}: {sum(1 for _, k in every if k == g)}" for g in GRADES))
    print("laws never seen to fail, by tier:", ", ".join(f"{t} {sum(1 for era, k in every if k == 'law' and tier_of[era] == t)}" for t in missed))


if __name__ == "__main__":
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    every = [e for e, _, _, _ in plan.ERAS]
    for a in args:
        if a not in every:
            sys.exit(f"no era '{a}'. There are: {', '.join(every)}")
    entries, results, problems = run(args or [e for e in every if e not in plan.WAITING], "--all" in sys.argv, "--table" in sys.argv)
    if "--table" in sys.argv:
        table(entries, results)
    n = sum(len(x) for x in entries.values())
    checked = [r for r in results.values() if "predicted" in r]
    print(f"\n{n} laws, {len(checked)} with a check, {sum(1 for r in checked if not r['fitted'])} of them on a number the law was not fitted to, "
          f"{sum(1 for r in results.values() if r.get('curve'))} with a picture")
    for era, why in plan.WAITING.items():
        if era not in args:
            print(f"not in the book yet: {era} ({why})")
    if problems:
        print(f"\n{len(problems)} problems")
        for p in problems[:200]:
            print("  " + p)
    if not args:
        json.dump({"laws": results, "problems": problems}, open(os.path.join(HERE, "results.json"), "w"), indent=1)
    sys.exit(1 if problems else 0)
