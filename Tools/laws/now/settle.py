"""Counts the forecasts for 30 June 2027 once their day has come. Knows no forecast that is not in the locked file.

    python3 Tools/laws/now/settle.py           what is settled, how we did, N4 and N5 of PLAN.md, and whether the ranges held; what is still open
    python3 Tools/laws/now/settle.py --due     what can be looked up, with the place where the truth stands
    python3 Tools/laws/now/settle.py --lock    writes the fingerprints, once
    python3 Tools/laws/now/settle.py --try     with made-up truths, to see that the counting does what it says

The truths are written by hand into truth.json: {"<id>": {"came": a number, or 1 or 0, "on": "day it was read", "where": "address", "note": ""}, ...}

Rules for odd cases, fixed before anything is known:
  a line is counted for 30 June 2027      the value for the quarter, month or week that ends on that day, as first published
  a list of records                       the best of what was released up to that day, as printed on 31 October 2027; the same for a question on such a list, unless it names a day of its own.
                                          "Released" means open to everybody who pays; a preview for chosen partners does not count
  no count ends on that day               the straight line, on the line's own scale, between the last count before it and the first after it (NVIDIA, Micron, Broadcom, what a firm says now and then):
                                          then "came" is a list of two pairs, [["2027-04-25", 130.1], ["2027-07-25", 141.9]]; with one of them only, that one, as a number
  the name says "average of the month"    the average of June 2027; the questions on oil, gold and bonds go by the close of the last trading day
  a line has another way of counting      the old way if it is still printed; else the new number is put on the old scale by the last value that has both; else struck out.
                                          The yearly new level of all American job counts (with the report for January) and a new fit of a list are such a change
  when                                    a first count in August, the final one on 31 October 2027. What is missing then is counted when it comes, at the latest on 31 December
  a firm is bought, merged or split       its lines are struck out ("came": null, with the reason)
  a source is late or gone                the next best public count, named in "where"; if none by 31 December 2027, struck out
  a question's own rule                   stands in the question ("settles" and "odd") and goes before these
  a question with a line behind it        counts what that line's "what", "unit" and "changed" say (--due prints them), unless its own words say otherwise
"""
import datetime
import hashlib
import json
import math
import pathlib
import random
import statistics
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import now                                                 # noqa: E402

HERE = pathlib.Path(__file__).resolve().parent
FILE, LOCK, TRUTH = HERE / "forecasts-2027-06.json", HERE / "LOCK", HERE / "truth.json"
LOCKED = ["PLAN.md", "now.py", "kinds.json", "beside.json", "questions.py", "own.py", "others.json", "reader.json", "first-run.txt", "jumps.py", "settle.py", "forecasts-2027-06.json"]
HAIR = 0.001                                               # the edges are printed with four figures: so much of the value is forgiven
END = datetime.date(2027, 6, 30)


def prints():
    names = [n for n in LOCKED if (HERE / n).exists()] + sorted(str(p.relative_to(HERE)) for p in (HERE / "data").glob("*.json"))
    return "".join(f"{hashlib.sha256((HERE / n).read_bytes()).hexdigest()}  {n}\n" for n in names)


def same_as_locked():
    if not LOCK.exists():
        return "not locked yet"
    was = dict(reversed(r.split("  ", 1)) for r in LOCK.read_text(encoding="utf-8").splitlines() if r.strip())
    bad = [n for n, h in was.items() if not (HERE / n).exists() or hashlib.sha256((HERE / n).read_bytes()).hexdigest() != h]
    return "as it was locked" if not bad else "CHANGED since the lock: " + ", ".join(bad)


def mean(v):
    v = list(v)
    return sum(v) / len(v) if v else float("nan")


def on_the_day(i, came):
    """What it was on 30 June 2027: the count itself, or between two counts on the line's own scale."""
    if not isinstance(came, list):
        return came
    assert len(came) == 2, f"{i}: two counts, one before and one after 30 June, or a single number"
    scale = json.loads((HERE / "kinds.json").read_text(encoding="utf-8"))[i]["scale"]
    (a, y), (b, z) = ((now.day(d), now.into(v, scale)) for d, v in came)
    assert a <= END <= b, f"{i}: 30 June does not lie between {a} and {b}"
    return now.out(y + (z - y) * ((END - a).days / max((b - a).days, 1)), scale)


def count(book, truth):
    lines = [(i, x, on_the_day(i, truth[i]["came"])) for i, x in book["lines"].items() if truth.get(i, {}).get("came") is not None]
    asked = [(q, truth[q["id"]]["came"]) for q in book["questions"] if truth.get(q["id"], {}).get("came") is not None]
    if wrong := [q["id"] for q, c in asked if c not in (0, 1)]:
        sys.exit(f"a yes or no is 1 or 0, not a number: {wrong}")
    struck = [i for i, t in truth.items() if t.get("came") is None]
    out = {"lines": len(lines), "questions": len(asked), "struck": struck, "open": [i for i in [*book["lines"], *(q["id"] for q in book["questions"])] if i not in truth]}
    inside = lambda r, c: min(r) - HAIR * abs(min(r)) <= c <= max(r) + HAIR * abs(max(r))
    if lines:
        out["held 80 (honest between 0.7 and 0.9)"] = mean(inside(x["eighty"], c) for _, x, c in lines)
        out["held 50"] = mean(inside(x["half"], c) for _, x, c in lines)
        far = lambda x, c: abs(c - x["middle"])
        moved = [(x, c) for _, x, c in lines if x["middle"] != x["now"]]
        out["nearer than 'as it stands' (only lines that we let move)"] = [round(mean(far(x, c) < abs(c - x["now"]) for x, c in moved), 3), len(moved)]
        leapt = [(i, x, c) for i, x, c in lines if "whole" in x]
        if leapt:
            scales = json.loads((HERE / "kinds.json").read_text(encoding="utf-8"))
            on = lambda i, v: now.into(v, scales[i]["scale"])
            share = [(on(i, c) - on(i, x["now"])) / (on(i, x["whole"]) - on(i, x["now"])) for i, x, c in leapt]
            under = [(i, x, c) for i, x, c in lines if "halved" in x]
            nearer = lambda i, a, b, c: abs(on(i, a) - on(i, c)) < abs(on(i, b) - on(i, c))
            out["jumps larger than their range (change 31)"] = {"lines": len(leapt), "held 80": round(mean(inside(x["eighty"], c) for _, x, c in leapt), 3), "share of the jump that came, in the middle": round(statistics.median(share), 2),
                                                                "half the jump was nearer than the whole": sum(nearer(i, x["middle"], x["whole"], c) for i, x, c in leapt),
                                                                "just under the border, where we said the whole jump": {"lines": len(under), "half would have been nearer": sum(nearer(i, x["halved"], x["middle"], c) for i, x, c in under)}}
        fast = [(x, c) for _, x, c in lines if x["kind"] in ("ability", "score", "use")]
        if fast:
            out["N5 share of machines and their use that ended under our middle"] = mean(c < x["middle"] for x, c in fast)
            out["   the same, had we said the whole jump"] = mean(c < x.get("whole", x["middle"]) for x, c in fast)
        named = [(i, x, c) for i, x, c in lines if "usual" in x]
        if named:
            scales = json.loads((HERE / "kinds.json").read_text(encoding="utf-8"))
            off = lambda i, v, c: abs(now.into(v, scales[i]["scale"]) - now.into(c, scales[i]["scale"]))
            out["ability and what gets cheaper: how often the usual pace was nearer than the fading one"] = [sum(off(i, x["usual"], c) < off(i, x.get("whole", x["middle"]), c) for i, x, c in named), len(named)]
            out["   the same, against what we said (half of a large jump)"] = [sum(off(i, x["usual"], c) < off(i, x["middle"], c) for i, x, c in named), len(named)]
        out["worst"] = sorted(((round(far(x, c) / (abs(x["eighty"][1] - x["eighty"][0]) / 2 or 1), 1), i) for i, x, c in lines), reverse=True)[:5]
    if asked:
        who = {"together": "said", "our own number": "ours", "the market": "market", "forecasters": "others", "Jev": "reader", "the writer of the questions": "writer"}
        out["squared miss"] = {w: (round(mean((q[k] - c) ** 2 for q, c in asked if q.get(k) is not None), 4), sum(q.get(k) is not None for q, _ in asked)) for w, k in who.items()}
        if other := [(q, c) for q, c in asked if "whole" in q]:
            out["questions on a jump larger than its range: squared miss"] = {"as we said": round(mean((q["said"] - c) ** 2 for q, c in other), 4), "by the whole jump": round(mean((q["whole"] - c) ** 2 for q, c in other), 4), "of": len(other)}
        both = [(q, c) for q, c in asked if q.get("ours") is not None and (q.get("market") is not None or q.get("others") is not None)]
        if both:
            out["N4 where others spoke too (few: it says little)"] = {"together": round(mean((q["said"] - c) ** 2 for q, c in both), 4), "ours alone": round(mean((q["ours"] - c) ** 2 for q, c in both), 4), "of": len(both)}
        out["by what was said"] = {f"{lo} to {lo + 20} in 100": (round(100 * mean(c for q, c in asked if lo <= 100 * q["said"] < lo + 20 + (lo == 80)), 0), sum(lo <= 100 * q["said"] < lo + 20 + (lo == 80) for q, _ in asked))
                                   for lo in range(0, 100, 20) if any(lo <= 100 * q["said"] < lo + 20 + (lo == 80) for q, _ in asked)}
    return out


def main():
    if "--lock" in sys.argv:
        if LOCK.exists():
            sys.exit("There is a LOCK already. It is never written twice.")
        LOCK.write_text(prints(), encoding="utf-8")
        return print(LOCK.read_text(encoding="utf-8"))
    book = json.loads(FILE.read_text(encoding="utf-8"))
    print(same_as_locked())
    if "--due" in sys.argv:
        for i, x in book["lines"].items():
            print(f"{i:<30} {x['name'][:70]:<70} {x['unit']:<26} {x['freq']:<10} {x['where'][:60]} {x['url']}")
        for q in book["questions"]:
            print(f"{q['id']:<30} by {q['by']}: {q['text']}  [{q['settles']}] {q['odd']}")
            if q.get("from") in book["lines"]:
                x = book["lines"][q["from"]]
                print(f"{'':<30} counts: {x['what'][:300]} | {x['unit']} | {x['changed'][:160]}")
        return
    if "--try" in sys.argv:
        rng, truth = random.Random(1), {}
        scales = json.loads((HERE / "kinds.json").read_text(encoding="utf-8"))
        for i, x in book["lines"].items():                 # each side of the middle has its own breadth, on the line's own scale
            lo, mid, hi = (now.into(v, scales[i]["scale"]) for v in (x["eighty"][0], x["middle"], x["eighty"][1]))
            far = abs(rng.gauss(0, 1)) / 1.2816
            truth[i] = {"came": now.out(mid + far * (hi - mid) if rng.random() < 0.5 else mid - far * (mid - lo), scales[i]["scale"])}
        for q in book["questions"]:
            truth[q["id"]] = {"came": float(rng.random() < q["said"])}
        r = count(book, truth)
        held = next(v for k, v in r.items() if k.startswith("held 80"))
        assert abs(held - 0.8) < 0.13, held
        jumps = r["jumps larger than their range (change 31)"]
        assert abs(jumps["share of the jump that came, in the middle"] - 0.5) < 0.25, jumps
        r.pop("open")
        full = count(book, {i: {"came": x.get("whole", x["middle"])} for i, x in book["lines"].items()})      # had the laws that speak come true in full
        assert next(v for k, v in full.items() if k.startswith("ability and what gets cheaper"))[0] == 0, "then the usual pace was never nearer"
        assert full["jumps larger than their range (change 31)"]["share of the jump that came, in the middle"] == 1
        assert r["squared miss"]["together"][0] <= mean(q["said"] * (1 - q["said"]) for q in book["questions"]) + 0.06
        print("made-up truths:", json.dumps(r, indent=1))
        return
    truth = json.loads(TRUTH.read_text(encoding="utf-8")) if TRUTH.exists() else {}
    unknown = [i for i in truth if i not in book["lines"] and i not in {q["id"] for q in book["questions"]}]
    if unknown:
        sys.exit(f"truth.json names what was never foretold: {unknown}")
    print(json.dumps(count(book, truth), indent=1, ensure_ascii=False) if truth else "nothing is settled yet: truth.json is not there")
    places = {i: x["where"] for i, x in book["lines"].items()} | {q["id"]: f"{q['settles']} | {q['odd']}" for q in book["questions"]}
    for i in [i for i in places if i not in truth] if truth else []:
        print("open:", i, "|", places[i])


if __name__ == "__main__":
    main()
