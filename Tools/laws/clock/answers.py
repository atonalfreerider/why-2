"""The answers to Q1, Q5 and Q6 of the plan, from results.json. Written before the first score.   python3 Tools/laws/clock/answers.py"""
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from plan import CASES  # noqa: E402

PLAN = {c["id"]: c for c in CASES}
RANGES = {"genera": (0.7, 1.0), "empires": (0.9, 1.4), "democracies": (0.5, 0.9), "leaders": (0.7, 1.0), "chiefs": (1.0, 1.6)}


def better(id_, ratio):
    return ratio is not None and ratio <= (0.97 if PLAN[id_]["kind"] == "chance" else 0.90)


def by_class(results):
    """For each case the best law of each class and whether it is better than the best simple guess."""
    out = {}
    for id_, r in results.items():
        for law, _, numbers, *_ in PLAN[id_]["laws"]:
            if numbers in ("simple", "given") or law not in r["laws"]:
                continue
            x = r["laws"][law].get("ratio")
            if x is not None and (numbers not in out.setdefault(id_, {}) or x < out[id_][numbers][1]):
                out[id_][numbers] = (law, x, better(id_, x))
    return out


def share(best, classes, tier=None, without=None):
    """Of 100 cases that have a law of these classes: in how many is the best of them better?"""
    v = [any(c[k][2] for k in classes if k in c) for i, c in best.items() if any(k in c for k in classes) and i != without and (tier is None or PLAN[i]["tier"] == tier)]
    return (100 * sum(v) / len(v), len(v)) if v else (None, 0)


def q1(best, without=None):
    out, curve = share(best, ["outside"], without=without)[0], share(best, ["curve"], without=without)[0]
    tiers = {}
    for t in ("matter", "life", "mind"):
        a, b = share(best, ["outside", "others"], t, without)[0], share(best, ["curve"], t, without)[0]
        tiers[t] = (a, b, a is not None and b is not None and a > b)
    return dict(outside=out, curve=curve, tiers=tiers, stands=out is not None and curve is not None and out - curve >= 25 and sum(v[2] for v in tiers.values()) >= 2)


def q5(results):
    rows = [(i, PLAN[i]["expect"][0], PLAN[i]["expect"][1], r["won"], r["won"] == PLAN[i]["expect"][0]) for i, r in results.items()]
    hits = sum(r[4] for r in rows)
    sure = [r for r in rows if r[2] >= 80]
    return dict(hits=hits, of=len(rows), hoped=sum(r[2] for r in rows) / 100, brier=sum((r[2] / 100 - r[4]) ** 2 for r in rows) / max(len(rows), 1),
                surest=(sum(r[4] for r in sure), len(sure)), rows=rows)


def q6(results):
    import clock
    import fits
    out = {}
    for id_, (lo, hi) in RANGES.items():
        mod = clock.load(id_)
        if mod is None:
            continue
        d = mod.data()
        last = d.get("last_look") or max(u["end"] or u["start"] for u in d["units"])
        k, b = fits.how_it_ends(clock.cut_units(d["units"], last), last)
        out[id_] = dict(k=k, b=b, lies=lo <= k <= hi, units=len(d["units"]))
    return out


def sight(results):
    """How far each law sees, in the thing's own clock: the longest distance up to which it is better than the best simple guess, without a gap."""
    out = {}
    for id_, r in results.items():
        p = PLAN[id_]
        if p["kind"] != "line" or not p.get("own"):
            continue
        for law, _, numbers, *_ in p["laws"]:
            far = 0
            for a in p["ahead"]:
                x = r["laws"].get(law, {}).get("ratio_by", {}).get(str(a))
                if not better(id_, x):
                    break
                far = a
            out[f"{id_}/{law}"] = (numbers, far / p["own"], max(p["ahead"]) / p["own"])
    return out


def main():
    results = json.loads((HERE / "results.json").read_text())
    best = by_class(results)
    print("Q1  where the numbers come from")
    for k in ("outside", "others", "half", "curve"):
        s, n = share(best, [k])
        print(f"    {k:8} better in {s if s is None else round(s)} of 100 of {n} cases")
    a = q1(best)
    print("    by tier (outside and others against curve):", {t: tuple(None if x is None else round(x) if not isinstance(x, bool) else x for x in v) for t, v in a["tiers"].items()})
    print("    ", "STANDS" if a["stands"] else "FALLS")
    turned = [i for i in best if q1(best, i)["stands"] != a["stands"]]
    print("     turns if one leaves out:", turned or "none")
    b = q5(results)
    print(f"Q5  I named the winner in {b['hits']} of {b['of']} (hoped for {b['hoped']:.1f}); of the surest {b['surest'][0]} of {b['surest'][1]}; Brier {b['brier']:.3f}")
    for i, want, sure, won, ok in b["rows"]:
        print(f"    {'+' if ok else '-'} {i:16} {want:20} {sure:3}   won: {won}")
    c = q6(results)
    print("Q6  the law of ending")
    for i, v in c.items():
        print(f"    {i:12} k = {v['k']:.2f}  b = {v['b']:.3g}  {'as said' if v['lies'] else 'NOT as said'} {RANGES[i]}  ({v['units']} cases)")
    s = sight(results)
    (HERE / "answers.json").write_text(json.dumps(dict(q1=a, q1_turns=turned, best=best, q5=b, q6=c, sight=s), indent=1), encoding="utf-8")
    print("How far they see, in the thing's own clock")
    for k in ("outside", "others", "half", "curve"):
        v = sorted(x[1] for x in s.values() if x[0] == k)
        print(f"    {k:8} middle {v[len(v) // 2] if v else None}   all {[round(x, 1) for x in v]}")


if __name__ == "__main__":
    main()
