"""Which way do the arrows point between matter, life and mind? (PLAN.md, question B)

    python3 arrows.py try     on made-up countries whose truth is known
    python3 arrows.py run     the test, writes arrows.json (needs PLAN.md locked)
"""
import json, os, sys, warnings
from multiprocessing import Pool
import numpy as np
from engine import HERE, f, locked

warnings.simplefilter("ignore", RuntimeWarning)
SHAMS = 200      # how often all sources are handed to other countries by lot
SKIP = ("people", "school_long")
H, FIRST, LAST = (1, 5, 10), 1960, 2025
ORDER = ("matter", "life", "mind")


def panel(d):
    names = sorted({c for k, l in d["lines"].items() if k not in SKIP for c in l["values"]})
    out = {}
    for k, l in d["lines"].items():
        if k in SKIP:
            continue
        A = np.full((len(names), LAST - FIRST + 1), np.nan)
        for c, pts in l["values"].items():
            for t, v in pts:
                if FIRST <= int(t) <= LAST and v is not None:
                    A[names.index(c), int(t) - FIRST] = f(l["kind"], v)
        out[k] = (l["tier"], A)
    return names, out


def parts(A):
    """Level and change of five years, and the mean change of the world in the five years before."""
    five = np.full_like(A, np.nan)
    five[:, 5:] = A[:, 5:] - A[:, :-5]
    with np.errstate(all="ignore"):
        world = np.tile(np.nanmean(five, axis=0), (len(A), 1))
    return A, five, world


def nearest(A):
    """Every gap filled with the country's nearest known year."""
    out = A.copy()
    t = np.arange(A.shape[1])
    for r in out:
        ok = np.isfinite(r)
        if ok.any():
            k = t[ok]
            r[:] = r[k[np.abs(t[:, None] - k).argmin(1)]]
    return out


def one(job):
    """One target at one distance. Squared misses per country without and with every source, and the gain of the same source when every country is handed another country's line."""
    lines, y, h, given, seed, shams = job
    C, Y = lines[y][1].shape
    fold = np.random.default_rng(seed).permutation(C) % 5
    order = np.argsort(fold, kind="stable")
    goal = np.full((C, Y), np.nan)
    goal[:, :-h] = lines[y][1][:, h:] - lines[y][1][:, :-h]
    base = list(parts(lines[y][1])) + ([] if given is None or y == given else list(parts(lines[given][1])[:2]))
    base = np.stack([np.ones((C, Y)), *base], -1)
    n = base.shape[2]
    starts = [s for s in range(1985 - FIRST, Y, 5)]
    rows_of = [np.where(fold == k)[0] for k in range(5)]
    fine = np.isfinite(base).all(-1) & np.isfinite(goal)

    def run(level, five):
        ok = fine & np.isfinite(level) & np.isfinite(five)
        Z = np.concatenate([base, level[..., None], five[..., None], goal[..., None]], -1)
        Z[~ok] = 0
        p = n + 2
        M = np.zeros((5, len(starts), p + 1, p + 1))          # sums of products, per fold, of all years whose outcome was known at the start of the stretch
        for k, r in enumerate(rows_of):
            before = 0
            for j, s in enumerate(starts):
                q = Z[r, before:max(s - h + 1, before)].reshape(-1, p + 1)
                M[k, j] = (M[k, j - 1] if j else 0) + q.T @ q
                before = max(s - h + 1, before)
        L = M.sum(0)[None] - M
        num = L[..., 0, 0]
        good = num >= 200
        num = np.where(good, num, 1)[..., None]
        mean = L[..., 0, :] / num
        cov = L - mean[..., None] * mean[..., None, :] * num[..., None]
        sd = np.sqrt(np.maximum(np.einsum("...ii->...i", cov) / num, 0)) + 1e-9
        cor = cov / sd[..., None] / sd[..., None, :]
        miss, many = np.zeros((C, 2)), np.zeros(C)
        beta = np.zeros((2, 5, len(starts), p))
        for w, m in enumerate((p - 2, p)):
            A = cor[..., 1:m, 1:m] + np.eye(m - 1)
            A[~good] = np.eye(m - 1)
            beta[w][..., 1:m] = np.linalg.solve(A, cor[..., 1:m, p][..., None])[..., 0] * sd[..., p][..., None] / sd[..., 1:m]
        beta[..., 0] = mean[..., p] - (beta[..., 1:] * mean[..., 1:p]).sum(-1)
        for k, r in enumerate(rows_of):
            for j, s in enumerate(starts):
                if good[k, j]:
                    here, X = ok[r, s:s + 5], Z[r, s:s + 5]
                    for w in (0, 1):
                        miss[r, w] += (np.where(here, X[..., :p] @ beta[w, k, j] - X[..., p], 0) ** 2).sum(1)
                    many[r] += here.sum(1)
        return miss / np.where(many > 0, many, np.nan)[:, None], many

    out = {}
    for x in sorted(lines):
        if x == y or x == given:
            continue
        level, five, _ = parts(lines[x][1])
        miss, many = run(level, five)
        if (many > 0).sum() < 40 or many.sum() < 300:
            continue
        have = np.where(np.isfinite(lines[x][1]).any(1))[0]
        real = np.isfinite(level) & np.isfinite(five)
        whole, whole5 = nearest(level), nearest(five)               # an empty line has no gaps of its own: the same cases as the real one, else the shorter one loses by being short
        empty = []
        for q in range(shams):
            lot = np.random.default_rng([seed, q]).permutation(C)       # the same lot for all sources: they stay as alike as they are
            to = np.arange(C)
            to[have] = have[np.argsort(lot[have])]
            empty.append(float(gain(run(np.where(real, whole[to], np.nan), np.where(real, whole5[to], np.nan))[0], np.ones((1, C)))[0]))
        out[x, y, h] = (miss, np.array(empty), int(many.sum()))
    return out


def test(lines, given=None, seed=3, pool=None, shams=SHAMS):
    out = {}
    jobs = [(lines, y, h, given, seed, shams) for y in lines for h in H]
    for r in (pool.imap_unordered(one, jobs) if pool else map(one, jobs)):
        out.update(r)
    return dict(sorted(out.items()))


def gain(m, W):
    """By how much of 100 the squared miss falls, once for every row of weights."""
    a, b = (W @ np.nan_to_num(m)).T
    return 100 * (1 - b / np.where(a > 0, a, np.nan))


def say(real, empty, rnd):
    """The gain beyond the empty one. Doubt: countries drawn again, and on top of it how far empty lines scatter."""
    v = real[0] - empty.mean()
    draws = real[1:] - empty.mean() + empty[rnd.integers(0, len(empty), len(real) - 1)] - empty.mean()
    lo, hi = np.quantile(draws, [.05, .95])
    return dict(value=round(float(v), 2), low=round(float(lo), 2), high=round(float(hi), 2), answer="yes" if lo > 0 else "no" if hi < 0 else "not proven")


def summary(out, lines, times=1000, seed=7):
    tier = {k: ORDER.index(t) for k, (t, _) in lines.items()}
    C = len(next(iter(out.values()))[0])
    rnd = np.random.default_rng(seed)
    W = np.array([np.ones(C)] + [np.bincount(rnd.integers(0, C, C), minlength=C).astype(float) for _ in range(times)])
    G = {k: gain(m, W) for k, (m, _, _) in out.items()}
    E = {k: e for k, (_, e, _) in out.items()}
    way = lambda x, y: "up" if tier[x] < tier[y] else "down" if tier[x] > tier[y] else "same"
    mean = lambda keys: (np.nanmean([G[k] for k in keys], axis=0), np.nanmean([E[k] for k in keys], axis=0))
    res = {"arrows": [dict(source=k[0], target=k[1], h=k[2], way=way(*k[:2]), forecasts=out[k][2], **say(G[k], E[k], rnd)) for k in G], "tiers": [], "means": {}}
    D = {}
    for h in H:
        for d in ("up", "down", "same"):
            keys = [k for k in G if k[2] == h and way(*k[:2]) == d]
            if keys:
                D[d, h] = mean(keys)
                res["means"][f"{d} {h}"] = say(*D[d, h], rnd)
        for a in range(3):
            for b in range(3):
                keys = [k for k in G if k[2] == h and tier[k[0]] == a and tier[k[1]] == b]
                if keys:
                    res["tiers"].append(dict(source=ORDER[a], target=ORDER[b], h=h, arrows=len(keys), **say(*mean(keys), rnd)))
    lead = lambda h: [D["up", h][i] - D["down", h][i] for i in (0, 1)]
    ten, year = lead(10), lead(1)
    res["H1"] = say(*ten, rnd)
    res["H2"] = say(-year[0], -year[1], rnd)
    res["H3"] = say(ten[0] - year[0], ten[1] - year[1], rnd)
    return res


def made_up(seed=2):
    """The lower line drives the upper one slowly; nothing runs back."""
    rnd = np.random.default_rng(seed)
    C, Y = 150, LAST - FIRST + 1
    A = {k: np.zeros((C, Y)) for k in ("m1", "m2", "l1", "l2", "i1", "i2")}
    for k in A:
        A[k][:, 0] = rnd.normal(size=C)
    for y in range(1, Y):
        for a, b in (("m1", None), ("m2", None), ("l1", "m1"), ("l2", "m2"), ("i1", "l1"), ("i2", "l2")):
            A[a][:, y] = A[a][:, y - 1] + 0.1 * rnd.normal(size=C) + (0.05 * (A[b][:, y - 1] - A[a][:, y - 1]) if b else 0)
    return [str(i) for i in range(C)], {k: ({"m": "matter", "l": "life", "i": "mind"}[k[0]], v) for k, v in A.items()}


def show(r):
    print("  ".join(f"{k}: {v['value']}" for k, v in r["means"].items()))
    for k in ("H1", "H2", "H3"):
        print("", k, r[k])


if __name__ == "__main__":
    with Pool(12) as pool:
        if sys.argv[1] == "try":
            names, lines = made_up()
            r = summary(test(lines, pool=pool, shams=60), lines)
            show(r)
        else:
            locked()
            names, lines = panel(json.load(open(os.path.join(HERE, "data", "panel.json"))))
            res = {"plain": summary(test(lines, pool=pool), lines), "given output": summary(test(lines, "output", pool=pool), lines)}
            json.dump(res, open(os.path.join(HERE, "arrows.json"), "w"), indent=1)
            for k, r in res.items():
                print(k)
                show(r)
