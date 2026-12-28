"""Counts the forecasts for 30 June 2027 once their day has come. Knows no forecast that is not in the locked file.

    python3 Tools/laws/now/settle.py           what is settled, how we did, and N3 to N5 of PLAN.md
    python3 Tools/laws/now/settle.py --due     what can be looked up, with the place where the truth stands
    python3 Tools/laws/now/settle.py --lock    writes the fingerprints, once
    python3 Tools/laws/now/settle.py --try     with made-up truths, to see that the counting does what it says

The truths are written by hand into truth.json: {"<id>": {"came": a number, or 1 or 0, "on": "day it was read", "where": "address", "note": ""}, ...}

Rules for odd cases, fixed before anything is known:
  a line is counted for 30 June 2027      the value for the quarter, month or week that ends on that day, as first published; for a record the best published up to that day
  no count ends on that day               the straight line, on the line's own scale, between the last count before it and the first after it (NVIDIA, Micron, Broadcom ...):
                                          then "came" is a list of two pairs, [["2027-04-25", 130.1], ["2027-07-25", 141.9]]
  a line has another way of counting      the old way if it is still printed; else the new number is put on the old scale by the last value that has both; else struck out
  a firm is bought, merged or split       its lines are struck out ("came": null, with the reason)
  a source is late or gone                the next best public count, named in "where"; if none by 31 December 2027, struck out
  a question's own rule                   stands in the question ("settles") and goes before these
"""
import datetime
import hashlib
import json
import math
import pathlib
import random
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import now                                                 # noqa: E402

HERE = pathlib.Path(__file__).resolve().parent
FILE, LOCK, TRUTH = HERE / "forecasts-2027-06.json", HERE / "LOCK", HERE / "truth.json"
LOCKED = ["PLAN.md", "now.py", "kinds.json", "questions.py", "own.py", "others.json", "reader.json", "forecasts-2027-06.json"]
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
    scale = json.loads((HERE / "kinds.json").read_text(encoding="utf-8"))[i]["scale"]
    (a, y), (b, z) = ((now.day(d), now.into(v, scale)) for d, v in came)
    assert a <= END <= b, f"{i}: 30 June does not lie between {a} and {b}"
    return now.out(y + (z - y) * ((END - a).days / max((b - a).days, 1)), scale)


def count(book, truth):
    lines = [(i, x, on_the_day(i, truth[i]["came"])) for i, x in book["lines"].items() if truth.get(i, {}).get("came") is not None]
    asked = [(q, truth[q["id"]]["came"]) for q in book["questions"] if truth.get(q["id"], {}).get("came") is not None]
    struck = [i for i, t in truth.items() if t.get("came") is None]
    out = {"lines": len(lines), "questions": len(asked), "struck": struck}
    if lines:
        out["held 80"] = mean(x["eighty"][0] <= c <= x["eighty"][1] for _, x, c in lines)
        out["held 50"] = mean(x["half"][0] <= c <= x["half"][1] for _, x, c in lines)
        far = lambda x, c: abs(c - x["middle"])
        out["nearer than 'as it stands'"] = mean(far(x, c) < abs(c - x["now"]) for _, x, c in lines)
        fast = [(x, c) for _, x, c in lines if x["kind"] in ("ability", "score", "use")]
        if fast:
            out["N5 too high on machines and their use"] = mean((c < x["middle"]) == (x["middle"] >= x["now"]) for x, c in fast)
        out["worst"] = sorted(((round(far(x, c) / (abs(x["eighty"][1] - x["eighty"][0]) / 2 or 1), 1), i) for i, x, c in lines), reverse=True)[:5]
    if asked:
        who = {"together": "said", "our own number": "ours", "the market": "market", "forecasters": "others", "Jev": "reader", "the writer of the questions": "writer"}
        out["squared miss"] = {w: (round(mean((q[k] - c) ** 2 for q, c in asked if q.get(k) is not None), 4), sum(q.get(k) is not None for q, _ in asked)) for w, k in who.items()}
        both = [(q, c) for q, c in asked if q.get("ours") is not None and (q.get("market") is not None or q.get("others") is not None)]
        if both:
            out["N4 where others spoke too"] = {"together": round(mean((q["said"] - c) ** 2 for q, c in both), 4), "ours alone": round(mean((q["ours"] - c) ** 2 for q, c in both), 4), "of": len(both)}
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
            print(f"{i:<30} {x['name'][:70]:<70} {x['unit']:<26} {x.get('where', '')}")
        for q in book["questions"]:
            print(f"{q['id']:<30} by {q['by']}: {q['text']}  [{q['settles']}]")
        return
    if "--try" in sys.argv:
        rng, truth = random.Random(1), {}
        for i, x in book["lines"].items():
            lo, hi = x["eighty"]
            truth[i] = {"came": rng.gauss((lo + hi) / 2, (hi - lo) / 2.563)}
        for q in book["questions"]:
            truth[q["id"]] = {"came": float(rng.random() < q["said"])}
        r = count(book, truth)
        assert abs(r["held 80"] - 0.8) < 0.13, r["held 80"]
        assert r["squared miss"]["together"][0] <= mean(q["said"] * (1 - q["said"]) for q in book["questions"]) + 0.06
        print("made-up truths:", json.dumps(r, indent=1))
        return
    truth = json.loads(TRUTH.read_text(encoding="utf-8")) if TRUTH.exists() else {}
    unknown = [i for i in truth if i not in book["lines"] and i not in {q["id"] for q in book["questions"]}]
    if unknown:
        sys.exit(f"truth.json names what was never foretold: {unknown}")
    print(json.dumps(count(book, truth), indent=1, ensure_ascii=False) if truth else "nothing is settled yet: truth.json is not there")


if __name__ == "__main__":
    main()
