"""A small world of people who work, are seen and own: do tools that think open the ladder or make it steeper?

    python3 ladder.py            writes ladder.json (about a minute)

A thought worked out in numbers, no forecast: what comes out follows from what is put in. It is here to find out WHICH of the five things that the studies of
Docs/theory/sources-3.md speak about would decide the matter, so that one knows what to watch. Every size is marked: measured (m), judged (j) or assumed (a).

Everybody has a skill that changes slowly, some wealth, and a name (how many remember them). A year's income has three parts:
  set work     paid by what one gets done                                                                  (share SET of all pay)
  open work    buyers look at a few offers, more often at known names, and take the best                    (the rest of all pay)
  owning       a share of everything goes to owners, by wealth                                              (OWN of all income)
Tools change five things, each of which can be switched on alone:
  lift      in set work a user of the tool closes part of the gap to the best tenth                         (m: the lowest fifth of helpers +36%, the best nothing)
  access    those higher up use it more                                                                     (m: 32 of 100 without a degree, 58 with a higher one)
  reach     agents look at more offers before they choose                                                   (a: 3 offers become 10 to 30)
  bargain   the stronger agent gets the better price, and money buys the stronger one                       (m once, 69 people: about a fifth of the price; a: how closely it follows money)
  owners    a larger share of everything goes to those who own the machines                                 (a: 0 to 6 points of 100)
"""
import json, os
from multiprocessing import Pool
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
N, BEFORE, YEARS = 4000, 40, 10
CHANNELS = ("lift", "access", "reach", "bargain", "owners")
BASE = dict(SET=0.75, OWN=0.27, close=0.33, looks=20, price=0.2, follows=0.6, more=0.03, fame=0.8)
SCAN = dict(SET=(0.4, 0.95), close=(0.1, 0.6), looks=(5, 40), price=(0.0, 0.3), follows=(0.0, 1.0), more=(0.0, 0.06), fame=(0.4, 1.1))


def rank(x):
    out = np.empty(len(x))
    out[np.argsort(x, kind="stable")] = np.arange(len(x)) / (len(x) - 1)
    return out


def gini(x):
    x = np.sort(x)
    n = len(x)
    return float(2 * (np.arange(1, n + 1) @ x) / (n * x.sum()) - (n + 1) / n)


def life(seed, on=(), **k):
    p = {**BASE, **k}
    r = np.random.default_rng(seed)
    skill = r.normal(0, 0.62, N)
    wealth, name = np.exp(r.normal(0, 1.6, N)), np.ones(N)
    start = None
    for t in range(BEFORE + YEARS + 1):
        now = t > BEFORE
        tools = set(on) if now else set()
        skill = 0.975 * skill + r.normal(0, 0.62 * np.sqrt(1 - 0.975 ** 2), N)
        luck = r.normal(0, 0.42, N)
        draw, look, taste = r.random(N), r.random((3 * N, 40)), r.normal(0, 0.9, (3 * N, 40))
        a = rank(skill)
        user = draw < ((0.32 + 0.26 * a) if "access" in tools else 0.45)
        done = skill.copy()
        if "lift" in tools:
            best = np.quantile(skill, 0.9)
            done += np.where(user, p["close"] * np.maximum(best - skill, 0), 0)
        work = np.exp(done + luck)
        many = int(round(p["looks"])) if "reach" in tools else 3
        chance = np.cumsum((1 + name) ** p["fame"])
        seen = np.searchsorted(chance, look[:, :many] * chance[-1])
        taken = seen[np.arange(3 * N), np.argmax(skill[seen] + taste[:, :many], 1)]
        count = np.bincount(taken, minlength=N).astype(float)
        price = np.ones(N)
        if "bargain" in tools:
            strong = p["follows"] * (rank(wealth) - 0.5) * 2 + (1 - p["follows"]) * r.uniform(-1, 1, N)
            price += p["price"] * strong
            work = work * (1 + p["price"] * strong)
        openly = count * price
        own = p["OWN"] + (p["more"] if "owners" in tools else 0)
        pay = p["SET"] * work / work.mean() + (1 - p["SET"]) * openly / openly.mean()
        income = (1 - own) * pay + own * wealth / wealth.mean()
        name = 0.7 * name + count
        wealth = 0.955 * wealth / wealth.mean() + 0.045 * np.maximum(income, 0) ** 1.35 / np.mean(np.maximum(income, 0) ** 1.35)
        if t == BEFORE:
            start = rank(income), rank(name), income, name.copy()
    i0, n0, _, _ = start
    i1, n1 = rank(income), rank(name)
    low = i0 < 0.2
    top = lambda x, q: float(np.sort(x)[-int(q * N):].sum() / x.sum())
    return dict(leave=float(np.mean(i1[low] > 0.2)), far=float(np.mean(i1[low] > 0.8)), gini=gini(income), top1=top(income, 0.01), seen1=top(name, 0.01), climbs=float(np.mean(n1[n0 < 0.5] > 0.9)), both=float(np.corrcoef(i1, n1)[0, 1]))


def job(a):
    seed, on, k = a
    return life(seed, on, **k)


def main():
    keys = ("leave", "far", "gini", "top1", "seen1", "climbs", "both")
    seeds = range(24)
    cases = [("none", ())] + [(c, (c,)) for c in CHANNELS] + [("lift and access", ("lift", "access")), ("all", CHANNELS)]
    r = np.random.default_rng(1)
    draws = [{q: float(r.uniform(*v)) for q, v in SCAN.items()} for _ in range(400)]
    jobs = [(s, on, {}) for _, on in cases for s in seeds]
    jobs += [(1000 + i, on, d) for i, d in enumerate(draws) for on in ((), CHANNELS)]
    with Pool(14) as pool:
        got = pool.map(job, jobs, 8)
    A = np.array([[g[k] for k in keys] for g in got])
    n = len(seeds)
    out = {"about": "simulated; see ladder.py", "cases": {}, "matters": {}}
    none = A[:n]
    for j, (name, _) in enumerate(cases):
        d = A[j * n:(j + 1) * n] - (0 if name == "none" else none)
        out["cases"][name] = {k: [round(float(d[:, i].mean()), 4), round(float(d[:, i].std(ddof=1) / np.sqrt(n)), 4)] for i, k in enumerate(keys)}
    B = A[len(cases) * n:].reshape(len(draws), 2, -1)
    D = B[:, 1] - B[:, 0]
    X = np.array([[d[q] for q in SCAN] for d in draws])
    Z = np.column_stack([np.ones(len(X)), (X - X.mean(0)) / X.std(0)])
    for i, k in enumerate(keys):
        b, *_ = np.linalg.lstsq(Z, D[:, i], rcond=None)
        left = D[:, i] - Z @ b
        out["matters"][k] = {"mean": round(float(D[:, i].mean()), 4), "better in": round(float(np.mean(D[:, i] > 0)), 3), "explained": round(1 - float(left.var() / D[:, i].var()), 3), **{q: round(float(b[1 + j]), 4) for j, q in enumerate(SCAN)}}
    json.dump(out, open(os.path.join(HERE, "ladder.json"), "w"), indent=1)
    for part in ("cases", "matters"):
        print(part)
        for k, v in out[part].items():
            print(f"  {k:16}", {a: (b[0] if isinstance(b, list) else b) for a, b in v.items()})


if __name__ == "__main__":
    main()
