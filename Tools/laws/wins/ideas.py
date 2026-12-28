"""The best-known ideas on why firms, states and persons win, each with its tests: data/ideas.json and the page IDEAS.md.

    python3 Tools/laws/wins/ideas.py           takes in the checked files, writes data/ideas.json and IDEAS.md
    python3 Tools/laws/wins/ideas.py --ask     asks Jev when an idea holds, whether one can act on it, and what the present change does to it (judged.json);
                                               needs the key that Tools/jev.py finds. --show prints what would be sent and asks nobody
    python3 Tools/laws/wins/ideas.py --check   the two files are as the program writes them, every idea is judged

Gathered and read twice on 28 December 2026 (order R28; the raw files stay in ~/.cache/why2-laws/now28). The words are ours, the numbers are from the pages named.
A grade says how well an idea is tested, not how much it helps: strong = several people, many cases, repeated; fair = good tests, but they hold
in part: in one field, one place or one time, or others speak against it; weak = few tests, or tests that point both ways; fell = tested, and it failed. What Jev says is a judgement on our own words and no evidence.
"""
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
RAW = pathlib.Path.home() / ".cache/why2-laws/now28"
sys.path.insert(0, str(HERE.parents[1]))

FILES = {"firm": "H1", "state": "H2", "person": "H3"}
GRADES = ("strong", "fair", "weak", "fell")
KEEP = ("id", "about", "name", "who", "year", "claim", "predicts", "size", "for_whom", "held_2025_26", "foretold", "against", "grade", "why_this_grade", "holds_when", "now", "sign", "practice", "url")
WHEN = {"changing_times": "It holds best, or only, while techniques, markets or rules change fast.",
        "calm_times": "It holds best, or only, while little changes: settled trades, steady rules, long quiet spans.",
        "both_alike": "It holds in calm and in changing times much alike, or it hangs on something else altogether."}
MORE = {"counts_more": "`now` says that the change under way makes what the idea speaks of matter more, or makes the idea truer.",
        "counts_less": "`now` says that the change under way takes away its ground, or makes the idea less true.",
        "says_neither": "`now` says neither; it only describes, or leaves it open."}


def gathered():
    out = []
    for about, name in FILES.items():
        for r in json.loads((RAW / f"{name}.json").read_text(encoding="utf-8"))["ideas"]:
            assert r["about"] == about and r["grade"] in GRADES, r["id"]
            row = {k: r[k] for k in KEEP if r.get(k) not in (None, "")}
            row["tests"] = [{k: t[k] for k in ("who", "year", "cases", "result", "for", "url") if t.get(k) not in (None, "")} for t in r["tests"]]
            out.append(row)
    ids = [r["id"] for r in out]
    assert len(ids) == len(set(ids)), sorted(i for i in ids if ids.count(i) > 1)
    return out


def request(r):
    state = {"idea": r["name"], "claim": r["claim"], "holds_when": r["holds_when"], "now": r["now"], "practice": r["practice"]}
    return state, {
        r["id"] + "|when": {"type": "choice", "instructions": "By `holds_when`, in what times does the idea hold best?", "criteria": WHEN},
        r["id"] + "|act": {"type": "noul", "instructions": f"Does the idea name something that a {r['about']} can decide to do by itself?",
                           "criteria": {"true": f"It names a way of acting that a {r['about']} can take up by its own choice.", "false": "It names a condition that is given: a place, a time, an age, a size, luck or what others do."}},
        r["id"] + "|more": {"type": "choice", "instructions": "What does `now` say the present spread of machines that do thinking work does to this idea?", "criteria": MORE}}


def ask():
    asks = [request(r) for r in gathered()]
    if "--show" in sys.argv:
        print(json.dumps(asks[0], indent=1, ensure_ascii=False))
        return print(len(asks), "requests of three questions, nothing sent")
    from jev import ask_whole, call, written
    out = str(HERE / "judged.json")

    def one(job):
        a = call(*job)
        got = {}
        for k, v in a["answers"].items():
            got[k] = round(float(v["noul"]), 3) if k.endswith("|act") else {o: round(float(p), 3) for o, p in v["probabilities"].items()}
        return {"model": a.get("model"), "a": got}

    said, book = ask_whole(one, asks, 8, lambda j: next(iter(j[1])).split("|")[0], lambda j: j, out), {}
    for s in said:
        for k, v in s["a"].items():
            i, q = k.split("|")
            book.setdefault(i, {})[q] = v
    (HERE / "judged.json").write_text(json.dumps(dict(model=sorted({s["model"] for s in said if s["model"]}), ideas=book), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    written(out)
    print(len(book), "ideas judged")


def judged(rows):
    book = json.loads((HERE / "judged.json").read_text(encoding="utf-8"))["ideas"]
    for r in rows:
        j = book[r["id"]]
        when = max(j["when"], key=j["when"].get)
        r["when"] = {"changing_times": "changing", "calm_times": "calm", "both_alike": "both"}[when] if j["when"][when] >= 0.5 else "both"
        r["act"] = j["act"] >= 0.5
        more = max(j["more"], key=j["more"].get)
        r["more"] = {"counts_more": 1, "counts_less": -1, "says_neither": 0}[more] if j["more"][more] >= 0.5 else 0
    return rows


def page(rows):
    whom = {"firm": "Firms", "state": "States", "person": "Persons"}
    n = {a: sum(r["about"] == a for r in rows) for a in whom}
    out = ["# Why firms, states and persons win: the known ideas and their tests", "",
           f"{len(rows)} ideas: {n['firm']} on firms, {n['state']} on states, {n['person']} on persons. Gathered on 28 December 2026 and read twice; written by `ideas.py`, not by hand.",
           "The words are ours, the numbers stand on the pages named. A grade says how well an idea is tested, not how much it helps: strong = many cases, several people, repeated; fair = good tests, but it holds in part, in one field, place or time, or others speak against it;",
           "weak = few tests, or tests that point both ways; fell = tested, and it failed. Most tests are links, not causes; most are American;",
           "many were read as the authors' own summary only. Our own tests on firms and states are in [RESULT.md](RESULT.md).", "",
           "| | strong | fair | weak | fell |", "|---|---|---|---|---|"]
    for a in whom:
        out.append(f"| {whom[a]} | " + " | ".join(str(sum(r["about"] == a and r["grade"] == g for r in rows)) for g in GRADES) + " |")
    for a in whom:
        out += ["", f"## {whom[a]}"]
        for g in GRADES:
            some = [r for r in rows if r["about"] == a and r["grade"] == g]
            if some:
                out += ["", f"### {g.capitalize()}"]
            for r in some:
                times = {"changing": "best in changing times", "calm": "best in calm times", "both": "in calm and changing times, or not known"}[r["when"]]
                out += ["", f"**{r['name']}** ({r['who']}, {r['year']}; {times}). {r['claim']} [Source]({r['url']})", ""]
                out += [f"- {'For' if t['for'] else 'Against'}: {t['who']}, {t['year']}: {t.get('cases', '').rstrip('.')}. {t['result'][:1].upper() + t['result'][1:].rstrip('.')}. [Source]({t['url']})" for t in r["tests"]]
                out += [f"- The best case against it: {r['against']}", f"- Now: {r['now']}", f"- What one would do by it: {r['practice']}"]
    return "\n".join(out) + "\n"


def main():
    if "--ask" in sys.argv:
        return ask()
    rows = judged(gathered())
    data, text = json.dumps(rows, ensure_ascii=False, indent=1) + "\n", page(rows)
    if "--check" in sys.argv:
        assert (HERE / "data/ideas.json").read_text(encoding="utf-8") == data and (HERE / "IDEAS.md").read_text(encoding="utf-8") == text, "write them anew: python3 Tools/laws/wins/ideas.py"
        return print("ideas.json and IDEAS.md are as the program writes them:", len(rows))
    (HERE / "data/ideas.json").write_text(data, encoding="utf-8")
    (HERE / "IDEAS.md").write_text(text, encoding="utf-8")
    import collections
    for key in ("grade", "when", "more", "act"):
        print(key, {a: dict(collections.Counter(r[key] for r in rows if r["about"] == a)) for a in FILES})


if __name__ == "__main__":
    main()
