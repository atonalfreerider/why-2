"""Does the upper law really stand on the lower one? Three voices, then a rule in code.

  1. laws.py: the links written down by hand for the graph (30 December 2026).
  2. The book itself: each of the seventeen eras names for its laws what they need and what they hand on ("needs", "hands_on").
     Those lists were written in December 2026 by other hands, before anybody thought of a graph.
  3. Jev: the probability that the upper law rests on the lower one, that it is the other way about, and that the lower one is a
     near reason. It sees the words of the two laws, never who named the link. Beside the named links it is asked about laws
     drawn by chance from below, so that one can see how often it says yes to nonsense.

    python3 Tools/graph/judge.py ask      asks Jev (key: see Tools/jev.py) and writes Tools/graph/laws-judged.json
    python3 Tools/graph/judge.py          prints how the three voices agree

What becomes a link in the picture is decided in build.py, not here.
"""
import html
import json
import pathlib
import random
import re
import sys

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path[:0] = [str(HERE), str(ROOT / "Tools")]
import laws as own  # noqa: E402

OUT = HERE / "laws-judged.json"
CHANCE = 3      # laws drawn by chance beside each law's named ones


def book():
    return {x["id"]: x for x in json.loads((ROOT / "Assets/Resources/Data/laws/laws.json").read_text(encoding="utf-8"))["laws"]}


def named_in_the_book():
    """(below, above) pairs from the eras' own lists, only between laws that stand in the graph."""
    out = set()
    for f in sorted((ROOT / "Tools/laws/eras").glob("*.json")):
        if f.stem == "chemistry":       # waits (Docs/handoff): not read, not used
            continue
        for x in json.loads(f.read_text(encoding="utf-8"))["laws"]:
            out |= {(n, x["id"]) for n in x.get("needs", [])} | {(x["id"], h) for h in x.get("hands_on", [])}
    return {(a, b) for a, b in out if a in own.STANDS_ON and b in own.STANDS_ON}


def plain(s):
    return html.unescape(re.sub(r"<[^>]+>", "", s or "")).strip()


def words(law):
    return f"\"{plain(law['name'])}\" ({plain(law['title'])}). {plain(law['says'])} It foretells: {plain(law['foretells'])}"


def heights():
    high = {}
    for x in own.order():
        high[x] = 1 + max((high[p] for p in own.STANDS_ON[x]), default=-1)
    return high


def jobs():
    """(law above, the laws below it that are asked about, in a mixed order)"""
    B, high, rng = book(), heights(), random.Random(3012)
    theirs = named_in_the_book()
    out = []
    for x in own.order():
        if x in own.OPEN:
            continue
        mine = [p for p in own.STANDS_ON[x] if p not in own.OPEN]
        other = sorted(a for a, b in theirs if b == x and a not in mine)
        pool = sorted(i for i in B if i in own.STANDS_ON and i != x and i not in mine and i not in other and high[i] < max(high[x], 1))
        ids = mine + other + rng.sample(pool, min(CHANCE, len(pool)))
        if not ids:
            continue
        rng.shuffle(ids)
        out.append((x, ids))
    return out


def ask():
    from jev import ask_whole, available, call_jev, written
    if not available():
        sys.exit("No credential for Jev on this machine.")
    B = book()

    def request(job):
        x, ids = job
        q = {}
        for i in ids:
            low = words(B[i])
            q["rests|" + i] = {"type": "noul", "instructions": f"Does what `law` describes rest on this other law of nature or of behaviour? The other law: {low}",
                               "criteria": {"true": "In a world where the other law did not hold, what `law` describes would not happen, or would happen quite differently.",
                                            "false": "What `law` describes would go on in the same way in a world where the other law did not hold, or the two have nothing to do with each other."}}
            q["turned|" + i] = {"type": "noul", "instructions": f"Does this other law rest on what `law` describes? The other law: {low}",
                                "criteria": {"true": "In a world where `law` did not hold, what the other law describes would not happen, or would happen quite differently.",
                                             "false": "What the other law describes would go on in the same way in a world where `law` did not hold, or the two have nothing to do with each other."}}
            q["near|" + i] = {"type": "noul", "instructions": f"Would somebody who explains to a friend why `law` holds have to name this other law? The other law: {low}",
                              "criteria": {"true": "The other law is one of the next reasons why `law` holds.",
                                           "false": "The explanation can be given without the other law, or the other law lies many steps further down."}}
        return {"law": words(B[x])}, q

    def one(job):
        x, ids = job
        a = call_jev(*request(job))
        return x, {i: [round(float(a[k + i]["noul"]), 3) for k in ("rests|", "turned|", "near|")] for i in ids}

    todo = jobs()
    got = dict(ask_whole(one, todo, 8, lambda j: j[0], request, str(OUT)))
    theirs, rows = named_in_the_book(), []
    for x, ids in todo:
        for i in sorted(ids):
            who = "both" if i in own.STANDS_ON[x] and (i, x) in theirs else "graph" if i in own.STANDS_ON[x] else "book" if (i, x) in theirs else "chance"
            rows.append([i, x, who, *got[x][i]])
    head = {"note": "below, above, who named it (graph: Tools/graph/laws.py; book: needs and hands_on of the eras; both; chance: drawn), "
                    "Jev: above rests on below, below rests on above, below is a next reason (30 December 2026)"}
    lines = ",\n".join("  " + json.dumps(r) for r in rows)
    OUT.write_text(json.dumps(head)[:-1] + ',\n "links": [\n' + lines + "\n ]}\n", encoding="utf-8")
    written(str(OUT))


def judged():
    return json.loads(OUT.read_text(encoding="utf-8"))["links"]


if __name__ == "__main__":
    if sys.argv[1:] == ["ask"]:
        ask()
    J = judged()
    for who in ("both", "graph", "book", "chance"):
        r = [x for x in J if x[2] == who]
        yes = [x for x in r if x[3] >= 0.5]
        print(f"{who:7} {len(r):4} links: rests {len(yes) / max(1, len(r)):.0%}, mean {sum(x[3] for x in r) / max(1, len(r)):.2f}; "
              f"turned {sum(x[4] >= 0.5 for x in r) / max(1, len(r)):.0%}; near {sum(x[5] >= 0.5 for x in r) / max(1, len(r)):.0%}, mean {sum(x[5] for x in r) / max(1, len(r)):.2f}")
