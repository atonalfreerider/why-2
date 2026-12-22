"""How long does a pace last? The rule, the rivals and the questions of PLAN.md.

    x(T + h) = x(T) + p * tau * (1 - exp(-h / tau))        p: the last pace of the line; tau: the fading time of its kind, learned from forecasts that had ended by T

Everything else (data, groups, engine, simple rivals, which forecasts count, misses, ranges, the five questions) is that of rounds two and three and is taken from ../laws and ../combine, not copied.
Run: python3 pace.py [number of processes]        writes pace.json; about half a minute"""
import hashlib
import json
import math
import os
import sys
import time
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
sys.path.insert(0, HERE + '../combine')
import place                                                # noqa: E402,F401
from average import ask, bundles, gain_over, counted_trials, NEAR, FAR, STRETCH, LONG_ALL, VOTE, ENOUGH, WORSE, masks, loss, truth   # noqa: E402
from backtest import fingerprints                         # noqa: E402
from engine import H, MIN_CASES, NEVER, FIRST_SCORED, nan, Data   # noqa: E402
import numpy as np                                          # noqa: E402

TAUS = [0, .5, 1, 1.5, 2, 3, 4, 5, 7, 10, 14, 20, 30, 50, 100, math.inf]
FIRST_GUESS = 10.0
SHARES = np.round(np.arange(0, 1.51, .05), 2)                # variant c
SPLIT = 1990


def lasts(tau, h):
    """how many years' worth of the last pace is still to come within h years"""
    h = np.asarray(h, float)
    return np.zeros_like(h) if tau == 0 else h if math.isinf(tau) else tau * -np.expm1(-h / tau)


def fading(g, tau, toward=None):
    """tau: one number, or one for each year. toward: the usual pace [line, year, distance] to which the pace returns (variant a); else nought"""
    T = g.v.shape[1]
    f = np.array([lasts(t, H) for t in np.broadcast_to(np.asarray(tau, float), T)])       # year x distance
    if toward is None:
        return g.v[:, :, None] + g.own[:, :, None] * f[None]
    return g.v[:, :, None] + toward * np.array(H) + (g.own[:, :, None] - toward) * f[None]


class Past:
    """All pairs (s, s + h) of some lines, in the order in which their ends became known, and what each candidate would have missed on them."""
    def __init__(p, g, lines, tables, began=None):
        """tables: the forecasts of every candidate [line, year, distance]; began: only pairs that began in this year or later"""
        t, T = truth(g), g.v.shape[1]
        ok = np.isfinite(t) & np.isfinite(g.own)[:, :, None] & ~g.drawn[:, :, None] & lines[:, None, None]
        for m in tables:
            ok &= np.isfinite(m)
        if began is not None:
            ok &= (np.arange(T) + g.y0 >= began)[None, :, None]
        still = loss(g, np.repeat(g.v[:, :, None], len(H), 2))[1]
        L = [loss(g, m)[1] for m in tables]
        p.T, p.when, p.sums, p.base = T, [], [], []
        for hi, h in enumerate(H):
            if h >= T:
                p.when.append(np.zeros(0)); p.sums.append(np.zeros((len(tables), 0))); p.base.append(np.zeros(0)); continue
            i, s = np.nonzero(ok[:, :-h, hi])
            w = g.when[i, s + h]
            o = np.argsort(w, kind='stable')
            i, s = i[o], s[o]
            p.when.append(w[o])
            p.sums.append(np.cumsum(np.stack([x[i, s, hi] for x in L]), 1))
            p.base.append(np.cumsum(still[i, s, hi]))

    def at(p, t):
        """for every candidate the average miss against 'nothing changes' in the pairs that had ended by column t: [candidate, distance], nan where too few had"""
        out = np.full((p.sums[0].shape[0], len(H)), nan)
        for hi, h in enumerate(H):
            c = int(np.searchsorted(p.when[hi], t, 'right'))
            if c / h >= MIN_CASES and p.base[hi][c - 1] > 0:
                out[:, hi] = p.sums[hi][:, c - 1] / p.base[hi][c - 1]
        return out

    def best(p, t):
        """the candidate that missed least (the first of equals), or None; and the curve over the candidates"""
        a = p.at(t)
        k = np.isfinite(a).all(0)
        if not k.any():
            return None, None
        m = a[:, k].mean(1)
        return int(np.argmin(np.round(m, 12))), m


def learned(g, lines, toward=None):
    p = Past(g, lines, [fading(g, t, toward) for t in TAUS])
    out, curves = np.full(g.v.shape[1], FIRST_GUESS), {}
    for t in range(g.v.shape[1]):
        k, m = p.best(t)
        if k is not None:
            out[t], curves[t] = TAUS[k], m
    return out, curves, p


def two_halves(g, lines):
    """C: tau from pairs that ended before SPLIT, and from pairs that began in SPLIT or later"""
    tabs = [fading(g, t) for t in TAUS]
    a, _ = Past(g, lines, tabs).best(SPLIT - 1 - g.y0)
    b, _ = Past(g, lines, tabs, began=SPLIT).best(g.v.shape[1] - 1)
    x, y = (None if k is None else min(TAUS[k], 100) for k in (a, b))
    agree = x is not None and y is not None and (x == y or (min(x, y) > 0 and max(x, y) <= 2 * min(x, y)))
    return dict(until1989=x, since1990=y, agree=bool(agree), told=x is not None and y is not None)


def picked(g, lines, m):
    """whoever of the three simple rules had missed least in ended forecasts; before that half the last pace"""
    names = ('still', 'half', 'trend')
    p = Past(g, lines, [m[k] for k in names])
    out, who = m['half'].copy(), {}
    for t in range(g.v.shape[1]):
        k, _ = p.best(t)
        if k is not None:
            out[:, t], who[t] = m[names[k]][:, t], names[k]
    return out, who


def free_shares(g, lines):
    """variant c: for each distance the part of the pace that was left, learned without a formula; [year, distance]"""
    h = np.array(H, float)
    p = Past(g, lines, [g.v[:, :, None] + s * g.own[:, :, None] * h for s in SHARES])
    T, out = g.v.shape[1], None
    out = np.tile(lasts(FIRST_GUESS, H) / h, (T, 1))
    for t in range(T):
        a = p.at(t)
        for hi in range(len(H)):
            if np.isfinite(a[:, hi]).all():
                out[t, hi] = SHARES[int(np.argmin(np.round(a[:, hi], 12)))]
            elif hi:
                out[t, hi] = out[t, hi - 1]                  # nothing known so far ahead: as at the distance before
    return out


def groups_of(kind, D):
    """(id, bundle, lines that are judged, group that teaches, lines that teach)"""
    for P in bundles(kind, D):
        for b in P:
            if getattr(b, 'look', None):
                continue
            for id, m in masks(b.g.id, b.g).items():
                if id in VOTE:
                    teach = P[0].g if kind == 'state' else b.g
                    yield id, b, m, teach, (m if kind == 'wealth' else np.ones(len(teach.ids), bool))


def from_today(g, lines, mids):
    """for every line: its last year and number, and what each says of 5, 10 and 25 years later, in the unit people read"""
    out = {}
    for i in np.flatnonzero(lines):
        ok = [t for t in range(g.v.shape[1]) if np.isfinite(mids['engine'][i, t]).any()]
        if ok:
            t, sg = ok[-1], 1 if g.odds else g.sign[i]
            out[g.ids[i]] = dict(name=g.names[i], unit=g.units[i], year=int(t + g.y0), number=float(f'{float(g.real(g.v[i, t] * sg)):.5g}'), **{k: [float(f'{float(g.real(m[i, t, H.index(h)] * sg)):.5g}') for h in (5, 10, 25)] for k, m in mids.items()})
    return out


def questions(kind, D=None):
    out, D = {}, D or Data()
    for id, b, judged, tg, tl in groups_of(kind, D):
        g, m = b.g, b.mids
        tau, curves, past = learned(tg, tl)
        assert tg.y0 == g.y0 and tg.v.shape[1] == g.v.shape[1]
        fade = np.where(np.isnan(m['causes']), nan, fading(g, tau))
        pick, who = picked(tg, tl, dict(still=np.repeat(tg.v[:, :, None], len(H), 2), half=tg.v[:, :, None] + .5 * tg.own[:, :, None] * np.array(H), trend=tg.v[:, :, None] + tg.own[:, :, None] * np.array(H)))
        if tg is not g:                                       # lands follow what the states have taught
            pick = m['half'].copy()
            for t, k in who.items():
                pick[:, t] = m[k][:, t]
        b.mids = dict(causes=fade, still=m['still'], trend=m['trend'], pace=m['pace'], half=m['half'], usual=m['usual'], engine=m['causes'])
        r = dict(tau={int(t + g.y0): float(tau[t]) if np.isfinite(tau[t]) else 'inf' for t in range(len(tau))}, picked_rule={int(t + g.y0): k for t, k in who.items()})
        q = ask(b, judged)
        q.pop('variants')
        keep, g.scored = g.scored, judged
        ok = counted_trials(g, list(b.mids.values()))
        A = loss(g, fade)[1]
        far = lambda B: dict(near=gain_over(A, B, ok, NEAR, STRETCH), far=gain_over(A, B, ok, FAR, LONG_ALL))
        r.update(five=q, against_picked=far(loss(g, pick)[1]), halves=two_halves(tg, tl), now=r['tau'][max(r['tau'])],
                 curve={('inf' if math.isinf(t) else t): round(float(x), 4) for t, x in zip(TAUS, curves[max(curves)])} if curves else None)
        r['law'] = all(q['against'][k]['far']['gain'] > 0 for k in ('still', 'trend', 'half'))
        r['proven_over_picked'] = (r['against_picked']['near']['low'] or -1) > 0
        # for information
        if id == 'tech':                                      # the other reading of "all pairs": only the lines that are scored teach
            r['tech_only_scored'] = dict(far(loss(g, np.where(np.isnan(fade), nan, fading(g, learned(g, keep)[0])))[1]), tau_now=float(learned(g, keep)[0][-1]))
        u = (m['usual'] - g.v[:, :, None]) / np.array(H)
        if tg is g:
            ta, _, _ = learned(g, tl, u)
            r['toward_usual'] = far(loss(g, np.where(np.isnan(fade), nan, fading(g, ta, u)))[1])
        s = free_shares(tg, tl)
        r['free'] = far(loss(g, np.where(np.isnan(fade), nan, g.v[:, :, None] + g.own[:, :, None] * (s * np.array(H))[None]))[1])
        r['shares_now'] = {h: [round(float(s[-1, i]), 2), round(float(lasts(tau[-1], h) / h), 2)] for i, h in enumerate(H)}
        r['middle'] = {h: {k: round(float(np.median(loss(g, t)[0][:, :, i][ok[:, :, i]])), 2) for k, t in dict(b.mids, picked=pick, fading=fade).items() if k not in ('causes', 'pace')} for i, h in enumerate(H) if ok[:, :, i].any()}
        r['today'] = from_today(g, judged, dict(engine=m['causes'], fading=fade, still=m['still'], trend=m['trend'], half=m['half']))
        r['norm'] = {int(t + g.y0): [float(x) for x in c] for t, c in curves.items()}
        g.scored = keep
        out[id] = r
    return out


def one_for_all(R, kind_of, n):
    """variant b: one tau for all groups, learned from the mean of the groups' curves (lands left out, they learn from the states)"""
    own = [k for k in R if not k.startswith('land')]
    tau = {}
    for y in range(1850, 2030):
        c = [R[k]['norm'][y] for k in own if y in R[k]['norm']]
        if c:
            tau[y] = TAUS[int(np.argmin(np.round(np.mean(c, 0), 12)))]
    return tau


def judge_one(args):
    kind, tau = args
    out, D = {}, Data()
    for id, b, judged, tg, tl in groups_of(kind, D):
        g, m = b.g, b.mids
        own, _, _ = learned(tg, tl)
        t = np.array([tau.get(int(y + g.y0), FIRST_GUESS) for y in range(g.v.shape[1])], float)
        ok_m = np.isnan(m['causes'])
        keep, g.scored = g.scored, judged
        ok = counted_trials(g, [m[k] for k in m])
        A, B = (loss(g, np.where(ok_m, nan, fading(g, x)))[1] for x in (own, t))
        out[id] = dict(near=gain_over(A, B, ok, NEAR, STRETCH), far=gain_over(A, B, ok, FAR, LONG_ALL))
        g.scored = keep
    return out


def decide(R):
    law = [k for k in VOTE if R[k]['law']]
    proven = [k for k in law if R[k]['proven_over_picked']]
    five = [k for k in VOTE if R[k]['five']['passes']]
    agree = [k for k in VOTE if R[k]['halves']['agree']]
    return dict(A_holds_in=law, A_is_a_law=len(law) >= 9, A_proven_in=proven, A_proven=len(law) >= 9 and len(proven) >= 5,
                B_passes_in=five, B_everywhere=len(five) >= ENOUGH * len(VOTE) - 1e-9, C_agree_in=agree, C_cannot_be_told=[k for k in VOTE if not R[k]['halves']['told']], C_belongs_to_the_kind=len(agree) >= 9)


KINDS = ['state', 'tech', 'industry', 'adopt', 'wealth', 'energy']
if __name__ == '__main__':
    from multiprocessing import get_context
    t0 = time.time()
    plan = hashlib.sha256(open(HERE + 'PLAN.md', 'rb').read()).hexdigest()
    assert plan == open(HERE + 'PLAN.sha256').read().split()[0], 'the plan was changed'
    with get_context('fork').Pool(int(sys.argv[1]) if len(sys.argv) > 1 else 6) as pool:
        got = pool.map(questions, KINDS, chunksize=1)
        R = {k: v for r in got for k, v in r.items()}
        tau = one_for_all(R, None, None)
        for r in pool.map(judge_one, [(k, tau) for k in KINDS], chunksize=1):
            for k, v in r.items():
                R[k]['against_one_for_all'] = v
    W = decide(R)
    for r in R.values():
        r.pop('norm')
    json.dump(dict(plan=plan, data=fingerprints(), decision=W, one_for_all={k: ('inf' if math.isinf(v) else v) for k, v in tau.items()}, groups=R), open(HERE + 'pace.json', 'w'), indent=0, default=lambda o: o.item() if hasattr(o, 'item') else str(o))
    f = lambda x: 'none' if x['gain'] is None else f"{x['gain']:+.1f}" + (f" ({x['low']:+.1f} to {x['high']:+.1f})" if x['low'] is not None else ' (no range)')
    print(round(time.time() - t0), 's')
    for k in VOTE:
        r = R[k]
        a = r['five']['against']
        print(f"{k:14} tau now {r['now']!s:5} 1955-85-2005: {[r['tau'].get(y) for y in (1955, 1985, 2005)]} halves {r['halves']['until1989']}/{r['halves']['since1990']} {'agree' if r['halves']['agree'] else '-'} | law {r['law']} | 1-25: still {f(a['still']['far'])} trend {f(a['trend']['far'])} half {f(a['half']['far'])}"
              f" | picked 1-10 {f(r['against_picked']['near'])} 1-25 {f(r['against_picked']['far'])} | engine 1-10 {f(r['five']['near'])} 1-25 {f(r['five']['far'])} passes {[x[0] for x, v in r['five']['answers'].items() if v]}")
    print(json.dumps(W, indent=1))
