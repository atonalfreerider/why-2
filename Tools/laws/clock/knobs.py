"""What does one more knob cost? Curves with one to eight knobs on thousands of measured lines (the law `every-knob`).

    python3 Tools/laws/clock/knobs.py             reads the lines of thousand.py (outside the repository), writes knobs.json
    python3 Tools/laws/clock/knobs.py --try       made-up lines whose law is known: noise round a level, and round a bent curve

Of each line 40 values in a row are taken, the last before nine tenths of its length. A curve with k knobs is a polynomial of k numbers in time.

same pot   every other year sets the knobs, the 20 years between were kept away. How many times larger is the squared miss there?
           Akaike 1970: (n + k) / (n - k), if the misses of the years have nothing to do with each other and no knob is missing.
later      20 years in a row set the knobs, the ten that follow are foretold. The law does not speak of this: later years are not from the same pot.

Which number of knobs is taken: always the same one, the one that fits the 20 years best (always the most knobs), or the one Akaike's rule takes
(least n ln(squared miss) + 2k, with the correction for few cases by Hurvich and Tsai 1989).
"""
import json
import math
import pathlib
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from thousand import GROUPS, LINES  # noqa: E402

N, AHEAD, MOST, SEED = 20, 10, 8, 2712
SPAN = 2 * N


def basis(t):
    """Eight columns of time, each at right angles to the others as nearly as the years allow (Legendre), t from -1 to 1."""
    return np.polynomial.legendre.legvander(t, MOST - 1)


def misses(y, set_by, away):
    """Mean squared miss for 1 to 8 knobs: on the years that set them, on the others, and what the exact form of the law says for these years."""
    inside, outside, said = np.empty(MOST), np.empty((MOST, len(away))), np.empty(MOST)
    middle, half = (set_by[0] + set_by[-1]) / 2, (set_by[-1] - set_by[0]) / 2
    in_time, away_time = basis((set_by - middle) / half), basis((away - middle) / half)
    for k in range(1, MOST + 1):
        X, Z = in_time[:, :k], away_time[:, :k]
        b, *_ = np.linalg.lstsq(X, y[set_by], rcond=None)
        inside[k - 1] = np.mean((y[set_by] - X @ b) ** 2)
        outside[k - 1] = (y[away] - Z @ b) ** 2
        lever = np.einsum("ij,jk,ik->i", Z, np.linalg.inv(X.T @ X), Z)
        said[k - 1] = np.mean(1 + lever) / (1 - k / len(set_by))
    return inside, outside, said


def taken(inside, n=N):
    """How many knobs Akaike's rule takes, corrected for few cases."""
    k = np.arange(1, MOST + 1)
    with np.errstate(divide="ignore", invalid="ignore"):
        worth = n * np.log(np.maximum(inside, 1e-300)) + 2 * (k + 1) + 2 * (k + 1) * (k + 2) / (n - k - 2)
    return int(np.argmin(worth))


def group(series, amount):
    in_, out, said, later, rule_out, rule_later, picks = [], [], [], [], [], [], []
    for points in series:
        y = np.array([x for _, x in points], float)
        if amount:
            if (y <= 0).any():
                continue
            y = np.log(y)
        end = int(0.9 * len(y))
        if end < SPAN:
            continue
        y = y[end - SPAN:end]
        spread = np.mean((y - y.mean()) ** 2)
        if spread <= 1e-12:
            continue
        y = (y - y.mean()) / math.sqrt(spread)
        # both ways: the even years foretell the odd ones, and the other way round
        even, odd = np.arange(0, SPAN, 2), np.arange(1, SPAN, 2)
        both = [misses(y, even, odd), misses(y, odd, even)]
        in_.append(np.mean([i for i, _, _ in both], axis=0))
        out.append(np.mean([o.mean(axis=1) for _, o, _ in both], axis=0))
        said.append(np.mean([s for _, _, s in both], axis=0))
        rule_out.append(np.mean([o[taken(i)].mean() for i, o, _ in both]))
        i, o, _ = misses(y, np.arange(SPAN - AHEAD - N, SPAN - AHEAD), np.arange(SPAN - AHEAD, SPAN))
        k = taken(i)
        later.append(np.sqrt(o.mean(axis=1)))
        rule_later.append(math.sqrt(o[k].mean()))
        picks.append(k + 1)
    if len(in_) < 10:
        return None
    A, B, C, F = map(np.array, (in_, out, said, later))
    f = lambda v: [round(float(x), 3) for x in v]
    ks = np.arange(1, MOST + 1)
    # how far the number would move with other lines of the same kind: drawn anew 1,000 times
    rng = np.random.default_rng(SEED)
    anew = [rng.integers(0, len(A), len(A)) for _ in range(1000)]
    error = np.std([B[j].mean(axis=0) / A[j].mean(axis=0) for j in anew], axis=0)
    return dict(lines=len(in_), inside=f(A.mean(axis=0)), outside=f(B.mean(axis=0)), times=f(B.mean(axis=0) / A.mean(axis=0)), error=f(error), said=f((N + ks) / (N - ks)),
                said_exactly=f(C.mean(axis=0)), by_rule=round(float(np.mean(rule_out)), 3), best_between=int(ks[np.argmin(B.mean(axis=0))]), later=f(np.median(F, axis=0)), best_later=int(ks[np.argmin(np.median(F, axis=0))]), later_by_rule=round(float(np.median(rule_later)), 3),
                knobs_taken=round(float(np.mean(picks)), 2))


def show(name, g):
    print(f"\n{name}: {g['lines']} lines")
    print("  knobs                    " + "".join(f"{k:8d}" for k in range(1, MOST + 1)))
    for key, word in [("inside", "squared miss, fitted"), ("outside", "squared miss, kept away"), ("times", "times larger"), ("said", "the law says"),
                      ("said_exactly", "for these very years"), ("later", "miss on the next ten")]:
        print(f"  {word:25s}" + "".join(f"{v:8.2f}" for v in g[key]))
    print(f"  least on the years kept away with {g['best_between']}, on the next ten with {g['best_later']}")
    print(f"  Akaike's rule: {g['by_rule']} on the years kept away, {g['later_by_rule']} on the next ten, {g['knobs_taken']} knobs in the mean")


def main(argv):
    if "--try" in argv:
        rng = np.random.default_rng(SEED)
        t = np.linspace(-1, 1, 45)
        show("noise round a level", group([list(enumerate(rng.normal(size=45))) for _ in range(400)], False))
        show("noise round a bent curve", group([list(enumerate(3 * t * t - 2 * t + rng.normal(size=45))) for _ in range(400)], False))
        return
    out = {}
    for name, (tier, kind, *_rest) in GROUPS.items():
        d = json.loads((LINES / f"{name}.json").read_text(encoding="utf-8"))
        series = [d["series"][k] for k in sorted(d["series"])]
        g = group(series, kind == "amount")
        if g is None:
            print(name, "too few lines of 40 years")
            continue
        out[name] = dict(tier=tier, **g)
        show(name, g)
    all_ = list(out.values())
    # the middle one of the kinds, as typical misses in the line's own spread
    middle = {word: [round(float(np.median([way(g[key][k]) for g in all_])), 3) for k in range(MOST)]
              for word, key, way in (("set", "inside", math.sqrt), ("between", "outside", math.sqrt), ("later", "later", float))}
    print(f"\nOf {len(all_)} kinds, {sum(l['lines'] for l in all_)} lines: the curve with eight knobs fitted best in {sum(np.argmin(l['inside']) == MOST - 1 for l in all_)} and foretold the next ten years "
          f"worst in {sum(np.argmax(l['later']) == MOST - 1 for l in all_)}; best later with one knob in {sum(l['best_later'] == 1 for l in all_)}, two in {sum(l['best_later'] == 2 for l in all_)}, "
          f"three in {sum(l['best_later'] == 3 for l in all_)}; Akaike's rule beat the best fixed number between the years in {sum(l['by_rule'] < min(l['outside']) for l in all_)}, on the next ten in "
          f"{sum(l['later_by_rule'] < min(l['later']) for l in all_)}, and straight lines there in {sum(l['later_by_rule'] < l['later'][1] for l in all_)}")
    (HERE / "knobs.json").write_text(json.dumps(dict(note=f"{N} years set the knobs, the {N} between them were kept away; squared misses as a share of the line's own spread; later: the ten years after 20 in a row; middle: the middle one of the kinds, typical misses", lines=sum(g["lines"] for g in all_), middle=middle, groups=out),
                                                indent=1) + "\n", encoding="utf-8")
    print("\nknobs.json written", middle)


if __name__ == "__main__":
    main(sys.argv[1:])
