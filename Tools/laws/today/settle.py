"""Counts the forecasts of 27 December 2026 once their day has come. Knows no forecast that is not in the locked file.

    python3 Tools/laws/today/settle.py              what is due, what is settled, and how the laws, the reader and the plain guesses did
    python3 Tools/laws/today/settle.py --due 2028   what can be looked up by the end of that year, with the place where the truth stands
    python3 Tools/laws/today/settle.py --try        with made-up truths, to see that the counting does what it says

The truths are written by hand into truth.json: {"<id>": {"came": 1 or 0 or a number, "on": "day it was read", "where": "address", "note": ""}, ...}

Rules for odd cases, fixed before anything is known:
  a firm is bought, merged or split    its sales, margin and place among the ten are struck out ("came": null, with the reason); its chief counts as gone if the firm no longer stands alone
  two people share the top             the one named in the forecast counts as there while he or she holds the title
  a state changes its name or borders  the one that keeps the seat at the United Nations is meant
  a source is late or gone             the next best public count, named in "where"; if none, struck out
  the ten most valuable firms          companiesmarketcap.com on the last day of the year as it prints them, for TSMC thus the price in New York, as today; where its figure for a firm
                                       near the tenth place lies more than a tenth away from all shares of the firm times the price, shares times price counts
  the ten richest                      the Forbes list of that spring as printed; who stands there with a family is one entry, whatever the family is called
  an acting or suspended chief         counts as there only if he or she holds the title on the last day of the year
"""
import hashlib
import json
import math
import pathlib
import random
import sys

HERE = pathlib.Path(__file__).resolve().parent
FILE, LOCK, TRUTH = HERE / "forecasts-2026-12.json", HERE / "LOCK", HERE / "truth.json"


def same_as_locked():
    if not LOCK.exists():
        return "not locked yet"
    was = dict(reversed(line.split("  ", 1)) for line in LOCK.read_text(encoding="utf-8").splitlines() if line.strip())
    bad = [n for n, h in was.items() if hashlib.sha256((HERE / n).read_bytes()).hexdigest() != h]
    return "as it was locked" if not bad else "CHANGED since the lock: " + ", ".join(bad)


def group(x):
    """head-2027 of any state is one group; so is sales-next of any firm. The ten firms and the ten richest are two."""
    return ("richest-" if x["kind"] == "person" else "") + x["id"].rsplit(".", 1)[1]


def mean(v):
    return sum(v) / len(v) if v else float("nan")


def count(forecasts, truth):
    """Two tables: yes-or-no questions (mean squared miss of the law, the reader and the plain share) and amounts (held in the range, miss against 'as it is now')."""
    chances, amounts = {}, {}
    for x in forecasts:
        t = truth.get(x["id"])
        if not t or t.get("came") is None:
            continue
        came = float(t["came"])
        if "chance" in x:
            chances.setdefault(group(x), []).append((x["chance"], x.get("reader"), came))
        else:
            amounts.setdefault(group(x), []).append((x["low"], x["middle"], x["high"], x["now"], came, group(x).split("-")[0] in ("people", "sales")))
    out = []
    for g, v in sorted(chances.items()):
        share = mean([p for p, _, _ in v])                                                  # the plain guess: everybody gets the mean chance of the group
        read = [(r - c) ** 2 for _, r, c in v if r is not None]
        out.append(dict(group=g, kind="chance", n=len(v), said=round(100 * share, 1), came=round(100 * mean([c for *_, c in v]), 1), law=round(mean([(p - c) ** 2 for p, _, c in v]), 4),
                        reader=round(mean(read), 4) if read else None, plain=round(mean([(share - c) ** 2 for *_, c in v]), 4)))
    for g, v in sorted(amounts.items()):
        def far(a, b, times):
            return abs(math.log(a / b)) if times and a > 0 and b > 0 else abs(a - b)
        out.append(dict(group=g, kind="amount", n=len(v), held=round(100 * mean([lo <= c <= hi for lo, _, hi, _, c, _ in v]), 1), law=round(mean([far(m, c, t) for _, m, _, _, c, t in v]), 4),
                        plain=round(mean([far(n, c, t) for *_, n, c, t in v]), 4)))
    return out


def show(table):
    for r in table:
        if r["kind"] == "chance":
            print(f"{r['group']:16} {r['n']:4}   said {r['said']:5.1f} of 100, came {r['came']:5.1f}   miss: law {r['law']:.3f}, plain share {r['plain']:.3f}" +
                  (f", reader {r['reader']:.3f}" if r["reader"] is not None else ""))
        else:
            print(f"{r['group']:16} {r['n']:4}   in the range {r['held']:5.1f} of 100 (meant: 80)   miss: law {r['law']:.3f}, 'as it is now' {r['plain']:.3f}")
    both = [r for r in table if r["kind"] == "chance" and r["reader"] is not None]
    if both:
        n = sum(r["n"] for r in both)
        law, read = (sum(r[k] * r["n"] for r in both) / n for k in ("law", "reader"))
        print(f"Q12: the reader's miss is {100 * read / law:.0f} of 100 of the laws' over {n} questions (it stands at 95 or less, with all questions settled by the end of 2027)")


def main():
    book = json.loads(FILE.read_text(encoding="utf-8"))
    forecasts = book["forecasts"]
    if "--try" in sys.argv:                                                                  # truths drawn from the forecasts themselves: law must come out honest
        rng, truth = random.Random(1), {}
        for x in forecasts:
            if "chance" in x:
                truth[x["id"]] = dict(came=int(rng.random() < x["chance"]))
            else:
                side = rng.random() < 0.5
                wide = abs((x["high"] if side else x["low"]) - x["middle"]) / 1.2816
                truth[x["id"]] = dict(came=x["middle"] + (1 if side else -1) * abs(rng.gauss(0, 1)) * wide)
        return show(count(forecasts, truth))
    print(len(forecasts), "forecasts,", same_as_locked())
    if "--due" in sys.argv:
        year = sys.argv[sys.argv.index("--due") + 1]
        for x in forecasts:
            if (x["settle"]["when"] or "")[-4:] <= year or x["settle"]["when"][:4] <= year and x["settle"]["when"][:4].isdigit():
                print(f"{x['settle']['when']:18} {x['id']:34} {x['asks']}   [{x['settle']['where']}]")
        return None
    truth = json.loads(TRUTH.read_text(encoding="utf-8")) if TRUTH.exists() else {}
    unknown = set(truth) - {x["id"] for x in forecasts}
    if unknown:
        raise SystemExit(f"truths for questions that were never asked: {sorted(unknown)}")
    print(len(truth), "truths so far")
    return show(count(forecasts, truth))


if __name__ == "__main__":
    main()
