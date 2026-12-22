"""The new engine: the first engine, and in American homes one cause more, the rival (law "replace"), the only law that passed all five questions of LAWS.md, part 1.
Homes also go in steps from 15 years on (a repair of the first engine, not a law; LAWS.md, log).
Runs every forecast and scores it. Writes laws/results.json. The variants of the first engine are not run again (see ../METHOD.md); the laws one by one are in trials.py. The test for peeking is test_no_peek.py.
Run: python3 backtest.py [number of processes]        (the same numbers every time)"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import hashlib
import sys
import time
from contextlib import nullcontext
from engine import *
from laws import RIVAL, Swaps, add, comes_back, homes_in_steps
from functools import partial
from multiprocessing import get_context

T0 = time.time()
SHOCKS = HERE + 'data/shocks.json'                        # as in the first engine, but the stop of 1973 with its true course


def homes(D):
    """things in American homes: the first engine's causes and, behind them, the rival, where one is known; from 15 years on step by step (a repair, not a law);
    things that are falling take their ranges from the past misses of falling things (another repair)"""
    g = adopt(D)
    g = homes_in_steps(add(g, [RIVAL], [Swaps(D, ga=g).for_homes()], here=True))
    g.states = [g.own < 0]
    return g


CASTS = list(range(1950, 2025, 5)) + [2025]
BASE = {'usual': C('usual', 'The usual pace', 'What all of the group did on average in the past.'),
        'own': C('usual', 'What trends miss', 'How far trends were off on average in the past: most paces calm down.'),
        'sum': C('sum', 'All add to 100', 'All shares together make 100%, so if one gains, others must give.')}


def rnd(x, d=3):
    if isinstance(x, dict):
        return {k: rnd(v, d) for k, v in x.items()}
    if isinstance(x, (list, tuple)):
        return [rnd(v, d) for v in x]
    if isinstance(x, (float, np.floating)):
        return None if not math.isfinite(x) else float(f'{x:.{d}g}') if abs(x) < 1 else round(float(x), 2)
    if isinstance(x, (np.integer,)):
        return int(x)
    if isinstance(x, (np.bool_,)):
        return bool(x)
    return x


# ---------------------------------------------------------------- one bundle: the forecasts of a group by all methods
class Bundle:
    def __init__(b, g, mids, part, less, base):
        b.g, b.mids, b.part, b.less, b.base = g, mids, part, less, base


def with_bands(*B):
    """Bands for bundles that share one rule. Lines that stand in more than one of them count once."""
    seen, tabs = set(), []
    for b in B:
        tabs.append((b.g, b.mids['causes'], np.array([i not in seen for i in b.g.ids])))
        seen |= set(b.g.ids)
    lend = None
    for b, half in zip(B, bands(tabs)):
        b.half = half
        line, b.half0 = bands_plan(b.g, b.mids['causes'], lend=lend)             # as first planned
        lend = line if lend is None else lend
    return list(B)


def solo(g, guests=(), loo=True):
    """main run, the simple rivals, pace only, and one run without each cause (loo); for the group and for its guests"""
    main = Run(g, guests=guests, keep=True)
    only = Run(g, guests=guests, only=[0])
    calm = usual(g, guests)
    less = []
    if loo:
        for j in [*range(len(g.causes))] + ['usual'] * g.base:
            less.append(Run(g, guests=guests, drop=j, first=FIRST_SCORED).mid)
    out = []
    for q, h in enumerate([g] + list(guests)):
        mids = dict(causes=main.mid[q], still=still(h), trend=trend(h), pace=only.mid[q], half=trend(h, part=0.5), usual=calm[q])
        out.append(Bundle(h, mids, main.part[q], [m[q] for m in less], BASE['sum'] if g.whole else BASE[g.home] if g.base else None))
    return main, only, out


def do_industry(D, loo=True, second=True):
    g = industry(D)
    main, only, out = solo(g, loo=loo)
    ep = economy(g)
    size = industry_size(g, main, ep)
    size.own = pace(size.v)
    grow = ep[:, :, None] * np.array(H)
    less = [size.mid - grow] + [m + g.econ[None, :, None] + grow for m in out[0].less]
    mids = dict(causes=size.mid, still=still(size), trend=trend(size), pace=only.mid[0] + g.econ[None, :, None] + grow, half=trend(size, part=0.5), usual=still(size) + grow)
    b = Bundle(size, mids, size.part, less, BASE['sum'])
    o = solo(industry(as_listed_in_1950(D)), loo=loo)[2] if second else []
    return with_bands(*out) + with_bands(b), main, with_bands(*o) if second else []


def do_states(D, loo=True):
    s, p, zs, zp = states(D)
    m1, o1, a = solo(s, [zs], loo)
    m2, o2, b = solo(p, [zp], loo)
    k = -math.log(1000)
    T = []
    for q, (id, name) in enumerate((('total', 'States: whole output'), ('land_total', 'Lands: whole output'))):
        A, B = a[q], b[q]
        t = total(id, name, A.g, B.g, A.mids['causes'], B.mids['causes'], A.part, B.part)
        mids = dict(causes=t.mid, still=still(t), trend=trend(t), pace=A.mids['pace'] + B.mids['pace'] + k, half=trend(t, part=0.5), usual=A.mids['usual'] + B.mids['usual'] + k)
        less = [A.mids['causes'] + still(B.g) + k] + [m + B.mids['causes'] + k for m in A.less]
        T.append(Bundle(t, mids, t.part, less, BASE['usual']))
    with_bands(*a), with_bands(*b), with_bands(*T)
    return [a[0], b[0], T[0], a[1], b[1], T[1]], (m1, m2)


def do_one(D, f, loo=True):
    main, only, out = solo(f(D), loo=loo)
    return with_bands(*out), main


# ---------------------------------------------------------------- scores
def judge(b, since=FIRST_SCORED, mask=None):
    g = b.g
    keep = g.scored
    if mask is not None:
        g.scored = mask
    s = score(g, b.mids, b.half, since, plan=b.half0)
    cz = []
    for j, c in enumerate(g.causes + ([b.base] if b.base else [])):
        w = worth(g, b.mids['causes'], b.less[j], since) if j < len(b.less) else dict(worth=None, low=None, high=None, by={})
        cz.append(dict(c, **w))
    others = worth(g, b.mids['causes'], b.mids['pace'], since)
    then = best_then(g, b.mids, since)
    n = int(g.scored.sum())
    g.scored = keep
    return dict(id=g.id, name=g.name, unit=g.unit, lines=n, points=g.odds, scores=s, causes=cz, together=others, best_then=then)


def falling(b, since=FIRST_SCORED):
    """Forecasts for things that were falling in the starting year, by themselves: how many there are, and how many of 100 truths fell into the wide range. Same forecasts as in `score`.
    shown: how many of these numbers the file for the app would show, that is, not after the lowest point of a forecast that lets the thing rise again; shownInside: how many of them came inside."""
    g, t = b.g, truth(b.g)
    ok = np.isfinite(t) & ((np.arange(g.v.shape[1]) + g.y0) >= since)[None, :, None] & g.scored[:, None, None] & ~g.drawn[:, :, None] & (g.own < 0)[:, :, None] & np.isfinite(b.half[..., 0])
    for m in b.mids.values():
        ok &= np.isfinite(m)
    e = np.abs(b.mids['causes'] - t) <= b.half[..., 0] + 1e-12
    show = np.zeros_like(ok)
    for i, s in np.argwhere(ok.any(2)):
        way = [float(z) for z in g.real(np.r_[g.v[i, s], b.mids['causes'][i, s]])]
        show[i, s, :way.index(min(way)) if comes_back(g.own[i, s], way) else len(H)] = True
    show &= ok
    return {h: dict(trials=int(ok[:, :, hi].sum()), things=int(ok[:, :, hi].any(1).sum()), inside80=100 * float(e[:, :, hi][ok[:, :, hi]].mean()) if ok[:, :, hi].any() else None,
                    shown=int(show[:, :, hi].sum()), shownInside=int((show & e)[:, :, hi].sum())) for hi, h in enumerate(H)}


def best_then(g, mids, since):
    """Who had missed least, as far as one could know in each starting year? None: too few cases had ended."""
    t, T = truth(g), g.v.shape[1]
    yrs = np.arange(T) + g.y0
    ok = np.isfinite(t) & (yrs >= since)[None, :, None] & g.scored[:, None, None] & ~g.drawn[:, :, None]
    for m in mids.values():
        ok &= np.isfinite(m)
    out = {Y: [None] * len(H) for Y in CASTS}
    for hi, h in enumerate(H):
        s, i, when = in_order(g, ok[:, :-h, hi], h)
        e = {k: np.cumsum(loss(g, m)[1][i, s, hi]) for k, m in mids.items()}
        for Y in CASTS:
            c = np.searchsorted(when, min(Y - g.y0, T - 1), 'right')
            if c / h >= MIN_CASES:
                out[Y][hi] = min(mids, key=lambda k: e[k][c - 1])
    return out


def cast_list(b):
    """the forecasts the app shows: every five years, and the last full year"""
    g = b.g
    v = g.v
    n, T = v.shape
    causes = g.causes + ([b.base] if b.base else [])
    out = []
    ten = H.index(10)
    for i in range(n):
        sg = g.sign[i]
        real = lambda x: g.real(np.asarray(x) * sg) if not g.odds else g.real(x)
        rows = []
        for Y in CASTS:
            t = Y - g.y0
            if t < 0:
                continue
            t = min(t, T - 1)
            back = 5 if Y == CASTS[-1] else 3
            for a in range(0, back + 1):
                t0 = t - a
                if t0 >= 0 and np.isfinite(b.mids['causes'][i, t0]).all() and np.isfinite(b.half[i, t0]).all():
                    break
            else:
                continue
            a = Y - (t0 + g.y0)
            known = int((t0 if g.point is None else g.point[i, t0]) + g.y0)          # a record is carried on, but its number is of the year in which it was set
            if Y - known > back:
                continue
            d = np.array([0] + H, float)
            chg = np.concatenate([[0], b.mids['causes'][i, t0] - v[i, t0]])
            hw = np.concatenate([np.zeros((1, 2)), b.half[i, t0]])
            x = np.array(H, float) + a

            def at(y):
                r = np.interp(x, d, y)
                far = x > d[-1]
                r[far] = y[-1] + (x[far] - d[-1]) * (y[-1] - y[-2]) / (d[-1] - d[-2])
                return r
            c, w8, w5 = v[i, t0] + at(chg), at(hw[:, 0]), at(hw[:, 1])
            q = dict(mid=real(c), lo80=real(c - sg * w8), hi80=real(c + sg * w8), lo50=real(c - sg * w5), hi50=real(c + sg * w5))
            dv = at(chg)[ten]                                                        # what is shown for ten years after `start`; from an older number that is a little farther than ten years
            step = (real(v[i, t0] + dv) - real(v[i, t0])) if abs(dv) > 1e-9 else None
            if g.odds:
                k = step / dv if step is not None else 1.0
            else:
                k = 100 * step / real(v[i, t0]) / dv if step is not None else 100.0 * sg
            why = np.array([at(np.concatenate([[0], p]))[ten] for p in b.part[i, t0].T]) * k      # the causes are read at the same place (mended in round three: ../combine/COMBINE.md), so they add up to it
            why = why[:len(causes)]
            rows.append(dict(start=Y, known=known, drawn=bool(g.drawn[i, t0]), base=float(real(v[i, t0])), why=[float(z) for z in why], **{k_: [float(z) for z in u] for k_, u in q.items()}))
            if g.id == 'adopt' and g.own[i, t0] < 0:
                rows[-1]['falls'] = True
                if comes_back(g.own[i, t0], [rows[-1]['base'], *rows[-1]['mid']]):
                    rows[-1]['turns'] = True
        out.append(dict(id=g.ids[i], name=g.names[i], unit=g.units[i], casts=rows))
    return out


# ---------------------------------------------------------------- events
def brier_gain(p, base, y, years, per):
    """by how many % the squared gap between odds and outcome is smaller than with the usual rate; range from separate stretches of time, as for the groups"""
    return honest((p - y) ** 2, (base - y) ** 2, LONG * max(years, 5) * per)


def judge_event(e, id, name, says, per, mask=None, since=FIRST_SCORED):
    n = len(e['p'])
    yr = e['y0'] + np.arange(n) / per
    ok = np.isfinite(e['p']) & np.isfinite(e['came']) & (yr >= since)
    if mask is not None:
        ok &= mask
    p, b, y = e['p'][ok], e['base'][ok], e['came'][ok]
    out = dict(id=id, name=name, says=says, trials=int(ok.sum()), came=int(y.sum()), share=100 * float(y.mean()), first=float(yr[ok].min()), last=float(yr[ok].max()),
               brier=float(((p - y) ** 2).mean()), brier_base=float(((b - y) ** 2).mean()), better=brier_gain(p, b, y, e['H'] / per, per))
    out['odds_when_came'] = 100 * float(p[y == 1].mean()) if y.any() else None
    out['odds_when_not'] = 100 * float(p[y == 0].mean()) if (y == 0).any() else None
    pos, neg = p[y == 1], p[y == 0]
    if len(pos) and len(neg):
        out['told_apart'] = 100 * float((pos[:, None] > neg[None]).mean() + 0.5 * (pos[:, None] == neg[None]).mean())
    cz = []
    for j, c in enumerate(e['causes']):
        q = e['loo'][ok, j]
        cz.append(dict(c, worth=100 * float(((q - y) ** 2).sum() / ((p - y) ** 2).sum() - 1)))
    out['causes'] = cz
    bins = []
    for lo, hi in ((0, .1), (.1, .2), (.2, .35), (.35, .5), (.5, 1.01)):
        z = (p >= lo) & (p < hi)
        if z.any():
            bins.append([round(100 * float(p[z].mean()), 1), round(100 * float(y[z].mean()), 1), int(z.sum())])
    out['bins'] = bins
    k = np.flatnonzero(np.isfinite(e['p']))
    out['now'] = dict(when=float(yr[k[-1]]), odds=100 * float(e['p'][k[-1]]), usual=100 * float(e['base'][k[-1]]), parts=[float(z) for z in e['parts'][k[-1]]])
    pick = [q for q in k if q % per == 0 and (mask is None or mask[q] or not np.isfinite(e['now'][q]))]
    out['line'] = [[round(float(yr[q]), 3), round(100 * float(e['p'][q]), 1), round(100 * float(e['base'][q]), 1), None if not np.isfinite(e['came'][q]) else int(e['came'][q])] for q in pick if yr[q] >= since]
    return out


def event_rules(D):
    """the odds of every month or January, by our rule and by the usual rate"""
    raw = {}
    for H_ in (12, 24):
        raw[f'rec{H_}'], raw[f'rec{H_}.new'] = recession(D, H_), recession(D, H_, outside=True)
    for y in (1, 3, 5, 10):
        raw[f'fall{y}'] = falls(D, y)
    return raw


def do_events(D):
    raw, out = event_rules(D), []
    for H_, nm in ((12, 'a year'), (24, 'two years')):
        e, q = raw[f'rec{H_}'], raw[f'rec{H_}.new']
        R = e['now']
        out.append(judge_event(e, f'recession{H_}', f'US recession within {nm}', f'Is any of the next {H_} months a month of recession?', 12))
        st = [t for t in range(1, len(R)) if R[t] == 1 and R[t - 1] == 0]                     # before each recession: the highest odds in the 12 months before it began
        out[-1]['before'] = [[round(e['y0'] + t / 12, 2), round(100 * float(np.nanmax(e['p'][t - 12:t])), 1), round(100 * float(e['base'][t - 1]), 1)] for t in st if np.isfinite(e['p'][t - 12:t]).any()]
        out.append(judge_event(q, f'recession{H_}.new', 'The same, asked only outside a recession', 'Only months that were no recession themselves, for the rule, for the usual rate and for the test. While nobody has announced a recession, this is the one to read.', 12, mask=R == 0))
        ok = np.isfinite(e['p']) & np.isfinite(q['p']) & np.isfinite(e['came']) & (R == 0) & (e['y0'] + np.arange(len(R)) / 12 >= FIRST_SCORED)
        out[-1]['first_version'] = brier_gain(e['p'][ok], q['base'][ok], e['came'][ok], H_ / 12, 12)      # the rule that learned from all months, against the fair rival
    for y in (1, 3, 5, 10):
        out.append(judge_event(raw[f'fall{y}'], f'fall{y}', f'US shares fall by 30% within {y} year' + ('s' if y > 1 else ''), 'Will shares, with dividends and after inflation, stand 30% below today at some time?', 1))
    return out


def rule_returns(D):
    """the return of shares for the next years, from every January"""
    g = returns(D)
    main, only, out = solo(g)
    b, = with_bands(*out)
    n = g.v.shape[1]
    avg = np.array([(g.v[0, t] - g.v[0, 0]) / t if t else nan for t in range(n)])
    b.mids = dict(causes=b.mids['causes'], still=g.v[:, :, None] + avg[None, :, None] * np.array(H), trend=trend(g), flat=still(g))
    return b


def judge_returns(D):
    b = rule_returns(D)
    g = b.g
    n = g.v.shape[1]
    s = score(g, b.mids, b.half)
    t = truth(g)
    res = []
    for hi, h in enumerate(H):
        ok = np.isfinite(t[0, :, hi]) & np.isfinite(b.mids['causes'][0, :, hi]) & np.isfinite(b.mids['trend'][0, :, hi]) & (np.arange(n) + g.y0 >= FIRST_SCORED)
        e = {k: 100 * np.abs(m[0, ok, hi] - t[0, ok, hi]) / h for k, m in b.mids.items()}
        res.append(dict(distance=h, trials=int(ok.sum()), a_year={k: float(np.median(x)) for k, x in e.items()}, mean_a_year={k: float(x.mean()) for k, x in e.items()},
                        order=corr(rank(t[0, ok, hi] - g.v[0, ok]), rank(b.mids['causes'][0, ok, hi] - g.v[0, ok]))))
    ten = H.index(10)
    line = []
    for y in range(n):
        if np.isfinite(b.mids['causes'][0, y, ten]) and y + g.y0 >= FIRST_SCORED:
            f = lambda m: round(100 * float(np.expm1((m - g.v[0, y]) / 10)), 2)
            w = b.half[0, y, ten]
            line.append([y + g.y0, f(b.mids['causes'][0, y, ten]), f(b.mids['causes'][0, y, ten] - w[0]), f(b.mids['causes'][0, y, ten] + w[0]), f(b.mids['still'][0, y, ten]),
                         f(b.mids['trend'][0, y, ten]), f(t[0, y, ten]) if np.isfinite(t[0, y, ten]) else None])
    return dict(scores=s, yearly=res, line=line), b


# ---------------------------------------------------------------- top ten
def judge_top(T):
    R = [r for r in T['rows'] if r['stayed'] is not None]
    out = []
    for h in H:
        q = [r for r in R if r['distance'] == h]
        if not q:
            continue
        seen = np.array([sum(r['stayed']) for r in q], float)
        ex, us, tr = (np.array([r[k] for r in q]) for k in ('expect', 'usual', 'trend'))
        yrs = np.array([r['year'] for r in q])
        o = dict(distance=h, trials=len(q), first=int(yrs.min()), last=int(yrs.max()), seen=float(seen.mean()), expected=float(ex.mean()))
        o['miss'] = float(np.abs(ex - seen).mean())
        o['miss_still'] = float(np.abs(10 - seen).mean())
        o['miss_usual'] = float(np.abs(us - seen).mean())
        z = np.isfinite(tr)
        o['miss_trend'] = float(np.abs(tr[z] - seen[z]).mean()) if z.any() else None
        o['trend_trials'] = int(z.sum())
        o['miss_on_trend_years'] = float(np.abs(ex[z] - seen[z]).mean()) if z.any() else None
        p = np.array([a for r in q for a in r['odds']])
        y = np.array([float(a) for r in q for a in r['stayed']])
        b0 = np.array([r['usual'] / 10 for r in q for _ in range(10)])
        o['brier'], o['brier_base'] = float(((p - y) ** 2).mean()), float(((b0 - y) ** 2).mean())
        o['told_apart'] = 100 * float((p[y == 1][:, None] > p[y == 0][None]).mean()) if y.any() and (y == 0).any() else None
        st = lambda k: float(np.mean([0.5 * np.abs(np.array(r[k]) - np.array(r['seats_then'])).sum() for r in q]))
        o['seats_miss'], o['seats_still'] = st('seats'), st('seats_now')
        o['loo'] = [100 * float((((np.array([a for r in q for a in r['loo_odds'][j]])) - y) ** 2).mean() / o['brier'] - 1) for j in range(len(T['causes']))]
        L = {}
        for l, nm, ys in T['lists']:
            z = [i for i, r in enumerate(q) if r['list'] == l]
            if z:
                L[l] = dict(trials=len(z), seen=float(seen[z].mean()), expected=float(ex[z].mean()), miss=float(np.abs(ex[z] - seen[z]).mean()))
        o['lists'] = L
        # band: how far the count was off in earlier forecasts that had ended, all lists together
        inside, tried = 0, 0
        for i, r in enumerate(q):
            e = [abs(ex[j] - seen[j]) for j in range(len(q)) if q[j]['year'] + h <= r['year']]
            if len(e) / h >= 5 or (len(e) >= 10 and h <= 2):
                w = sorted(e)[min(len(e) - 1, math.ceil(0.8 * (1 + h / len(e)) * len(e)) - 1)]
                inside += abs(ex[i] - seen[i]) <= w
                tried += 1
        o['inside80'], o['band_trials'] = (100 * inside / tried if tried else None), tried
        out.append(o)
    return out


# ---------------------------------------------------------------- shocks and moves
def judge_shocks(X):
    seen = np.array([max(0.0, -x['happened']) for x in X])
    ch = np.array([-x['happened'] for x in X])
    out = {}
    for nm, k in (('engine', 'said'), ('plain values', 'plain'), ('stock spread evenly', 'spread'), ('need x lost only', 'naive'), ('nothing happens', None)):
        f = np.array([-x[k] if k else 0.0 for x in X])
        e = 100 * np.abs(f - seen)
        r = dict(middle_miss=float(np.median(e)), mean_miss=float(e.mean()), harm_right=int(((f >= 0.02) == (ch >= 0.02)).sum()), of=len(X), order=corr(rank(f), rank(ch)) if k else None)
        nc = np.array([not x['circular'] for x in X])
        r['middle_miss_without_circular'] = float(np.median(e[nc]))
        for w in ('buyer', 'seller', 'near'):
            z = np.array([x['mainIs'] == w for x in X])
            r[w] = [int(z.sum()), float(np.median(e[z])), int(((f >= 0.02) == (ch >= 0.02))[z].sum())]
        out[nm] = r
    return out


def judge_moves(M):
    out = []
    for nm, steps, gen in (('main', False, True), ('with acts that carry out earlier ones', True, True), ('without acts that hit all states', False, False)):
        R = [r for r in moves(M, steps, gen)]
        R = [r for r in R if r['known'] >= 10]
        o = dict(version=nm, pairs=[], answers=answers(M, steps, gen))
        for pr in ['all'] + PAIRS:
            q = [r for r in R if pr in ('all', r['pair'])]
            if len(q) < 10:
                continue
            y = np.array([r['hostile'] for r in q], float)
            right = lambda k: 100 * float((np.array([r[k] for r in q]) == y).mean())
            br = lambda k: float(((np.array([r[k] for r in q]) - y) ** 2).mean())
            hh = [r['hostile'] for r in q if r['other'] == 1]
            hf = [r['hostile'] for r in q if r['other'] == 0]
            oh = [r['hostile'] for r in q if r['own'] == 1]
            of = [r['hostile'] for r in q if r['own'] == 0]
            m = lambda x: [len(x), round(100 * float(np.mean(x)), 1) if x else None]
            row = dict(pair=pr, moves=len(q), hostile=100 * float(y.mean()), right_most=right('most'), right_own=right('own'), right_other=right('other'),
                       brier_none=br('p_none'), brier_own=br('p_own'), brier_other=br('p_other'), brier_both=br('p_both'),
                       after_hostile=m(hh), after_friendly=m(hf), after_own_hostile=m(oh), after_own_friendly=m(of))
            if pr == 'all':
                q2 = {k: np.array([r[k] for r in q]) for k in ('p_none', 'p_own', 'p_other', 'p_both')}
                f = lambda a, b: honest((q2[a] - y) ** 2, (q2[b] - y) ** 2, 45)            # 45 moves in a row count as one case
                row['other_adds_to_own'] = f('p_both', 'p_own')
                row['other_beats_none'] = f('p_other', 'p_none')
                row['own_beats_none'] = f('p_own', 'p_none')
            o['pairs'].append(row)
        out.append(o)
    return out


# ---------------------------------------------------------------- is a cause more than luck?
COPIES, CHUNK, LUCKY = 99, 11, 4       # a star needs a worth that at most 4 of 99 copies reach


def masks(gid, g):
    """the groups that are judged with one rule"""
    if gid == 'tech':
        return {'tech': g.scored, 'tech_all': np.ones(len(g.ids), bool)}
    if gid == 'wealth':
        return dict(wealth=g.kinds[0], billionaires=g.kinds[1])
    return {gid: g.scored}


def copies(args):
    """Give every line the value that ANOTHER line has for one cause (or for all but its own pace), the same other line in all years, and fit again.
    Such a copy means nothing. How many copies are worth as much as the real cause? Asked only for causes whose range lies above zero (ask: in which groups)."""
    gid, j, part, ask = args
    g = GROUPS[gid](Data())
    since = dict(first=FIRST_SCORED)
    M = masks(gid, g)

    def value(full, less, m):
        keep, g.scored = g.scored, m
        w = worth(g, full, less)
        g.scored = keep
        return w
    full, less = Run(g, **since).mid[0], (Run(g, only=[0], **since) if j == 'all' else Run(g, drop=j, **since)).mid[0]
    real = {k: value(full, less, M[k])['worth'] for k in ask}
    good, n, X = {k: 0 for k in ask}, len(g.ids), g.X
    for q in range(part * CHUNK, (part + 1) * CHUNK):
        r = np.random.default_rng([q, 0 if j == 'all' else j + 1])
        p = r.permutation(n)
        while (p == np.arange(n)).all():
            p = r.permutation(n)
        g.X = X.copy()
        g.X[..., 1:] = X[p][..., 1:] if j == 'all' else g.X[..., 1:]
        if j != 'all':
            g.X[..., j] = X[p][..., j]
        m = Run(g, **since).mid[0]
        for k in ask:
            good[k] += value(m, less, M[k])['worth'] >= real[k]
    return gid, j, good


# ---------------------------------------------------------------- the variants of METHOD.md, part 10
import engine

GROUPS = {'industry': industry, 'state': lambda D: states(D)[0], 'people': lambda D: states(D)[1], 'tech': tech, 'adopt': homes, 'energy': energy, 'wealth': wealth}


def compare(g, main, other):
    w = worth(g, main, other)
    return dict(worse=w['worth'], low=w['low'], high=w['high'], by=w['by'])


def variant(args):
    nr, name, gid = args
    D = Data()
    f = GROUPS[gid]
    g = f(D)
    main = Run(g).mid[0]
    row = dict(nr=nr, variant=name, group=gid)
    if name == 'pull 5':
        o = Run(g, pull=5).mid[0]
    elif name == 'pull 80':
        o = Run(g, pull=80).mid[0]
    elif name == 'no Huber weights':
        o = Run(g, huber=False).mid[0]
    elif name in ('pace of 5 years', 'pace of 20 years'):
        engine.OWN = 5 if '5' in name else 20
        try:
            q = f(D)
        finally:
            engine.OWN = 10
        o = Run(q).mid[0]
        row['trend'] = compare(g, trend(g), trend(q))
    elif name == 'plain average of the three':
        o = (still(g) + trend(g) + main) / 3
    elif name == 'home is its own pace':
        o = Run(g, home='own').mid[0]
    elif name.startswith('only the past since'):
        o = Run(g, start=int(name.split()[-1])).mid[0]
    elif name == 'buyers and suppliers, table of 2024, whole chain':
        o = Run(industry(D, trade='as it is', chain=True)).mid[0]
    elif name == 'buyers and suppliers, table of 2024 (as first published)':
        o = Run(industry(D, trade='as it is')).mid[0]
    elif name == 'the same table scaled to the sizes of each year':
        o = Run(industry(D, trade='scaled')).mid[0]
    elif name == 'records filled to the last point of the file (as first published, peeks)':
        o = Run(peeking_tech(D)).mid[0]
    elif name == 'half of its own last pace':
        o = trend(g, part=0.5)
    elif name == 'the usual pace of the group':
        o = usual(g)[0]
    elif name == 'home is the usual pace of the group':
        o = Run(tech(D, home='usual')).mid[0]
    elif name == 'one more cause: bits, not atoms':
        o = Run(tech(D, bits=True)).mid[0]
    elif name == 'trend as a straight line in points':
        p = np.clip(100 / (1 + np.exp(-g.v)), 0, 100)
        q = np.clip(p[:, :, None] + pace(p, 5, 2, 8)[:, :, None] * np.array(H), 0.5, 99.5) / 100
        a, b = trend(g), np.log(q / (1 - q))
        return dict(row, of='the trend itself', **compare(g, a, b), main_against=compare(g, main, b))
    else:
        raise ValueError(name)
    return dict(row, **compare(g, main, o))


def peeking_tech(D):
    """The first version of the technologies: a record was filled up to the last point of the whole file. Kept to show that the leak earned nothing, and that the test can see it."""
    keep = engine.stand

    def filled(raw):
        v = raw.copy()
        for r in v:
            k = list(np.flatnonzero(~np.isnan(r)))
            for a, b in zip(k, k[1:] + [k[-1] + 1]):
                r[a:b] = r[a]
        t = np.repeat(np.arange(raw.shape[1])[None], len(raw), 0)
        return v, t, t
    engine.stand = filled
    try:
        return tech(D)
    finally:
        engine.stand = keep


BAND_RULES = [(0, 'the rule now', None), (21, 'as first planned', {}), (26, 'as first published: never narrower farther ahead', dict(never=True)), (27, "the critic's repair: counts starting years", dict(never=True, years=True)),
              (6, 'as first planned, without the roughness', dict(rough_on=False)), (7, 'as first planned, only the last 30 years', dict(window=30))]


def variant_bands(gid):
    D = Data()
    g = GROUPS[gid](D)
    mid = Run(g).mid[0]
    out = []
    for nr, name, kw in BAND_RULES:
        half = bands([(g, mid, np.ones(len(g.ids), bool))])[0] if kw is None else bands_plan(g, mid, **kw)[1]
        for k, m in masks(gid, g).items():
            keep, g.scored = g.scored, m
            s = score(g, dict(causes=mid, trend=trend(g)), half)
            g.scored = keep
            out.append(dict(nr=nr, variant=name, group=k, bands={h: [x['inside80'], x['inside50'], (x['worst80'] or [None])[0], x['span80'], x['fine80']] for h, x in s.items() if x.get('inside80') is not None}))
    return out


def variant_maddison(_):
    D = Data()
    g = states(D, maddison=True)[0]
    s = score(g, dict(causes=Run(g).mid[0], still=still(g), trend=trend(g)))
    return dict(nr=11, variant='Maddison figures as they are', group='state', by={h: dict(causes=round(x['miss_causes'], 1), still=round(x['miss_still'], 1), trend=round(x['miss_trend'], 1), better_trend=rnd(x['better_trend'])) for h, x in s.items()})


def versus_un(_):
    """Growth of people as the UN forecast it in 1982, 2000 and 2012, beside our forecast made in the same year."""
    D = Data()
    g = states(D)[1]
    mid = Run(g).mid[0]
    raw = {s['id']: dict(map(tuple, s['points'])) for s in json.load(open(DATA + 'series.json', encoding='utf-8'))['series'] if '.people.un' in s['id']}
    out = []
    for made, a, b in ((1982, 1985, 2000), (2000, 2001, 2015), (2012, 2015, 2025)):
        rows = []
        for i, k in enumerate(g.ids):
            u = raw.get(f'{k}.people.un{made}')
            if not u or a not in u or b not in u:
                continue
            t = made - g.y0
            d = np.array([0] + H, float)
            c = np.concatenate([[0], mid[i, t] - g.v[i, t]])
            real = g.v[i, b - g.y0] - g.v[i, a - g.y0]
            ours = float(np.interp(b - made, d, c) - np.interp(a - made, d, c))
            rows.append((k, abs(math.log(u[b] / u[a]) - real), abs(ours - real), abs(g.own[i, t] * (b - a) - real), abs(real)))
        x = np.array([r[1:] for r in rows])
        m = lambda j: [round(100 * float(np.median(x[:, j])), 2), round(100 * float(x[:, j].mean()), 2)]
        out.append(dict(made=made, start=a, end=b, countries=len(rows), un=m(0), ours=m(1), trend=m(2), still=m(3), closer=int((x[:, 1] < x[:, 0]).sum())))
    return out


def leader(gid):
    """After the first score: in every year and for every distance use the forecaster whose average miss was smallest in all trials whose end was known by then."""
    D = Data()
    g = GROUPS[gid](D)
    m = [Run(g).mid[0], Run(g, only=[0]).mid[0], trend(g), still(g)]
    t, T = truth(g), g.v.shape[1]
    ok = np.isfinite(t) & ~g.drawn[:, :, None]
    for x in m:
        ok &= np.isfinite(x)
    o = m[0].copy()
    for hi, h in enumerate(H):
        s, i, when = in_order(g, ok[:, :-h, hi], h)
        e = np.array([np.cumsum(np.abs(x[i, s, hi] - t[i, s, hi])) for x in m])
        count = np.searchsorted(when, np.arange(T), 'right')
        for y in np.flatnonzero(count / h >= MIN_CASES):
            o[:, y, hi] = m[int(e[:, count[y] - 1].argmin())][:, y, hi]
    return dict(nr=20, variant='whoever was best so far', group=gid, after=True, **compare(g, m[0], o))


PLAN = ([(1, 'pull 5', g) for g in GROUPS] + [(2, 'pull 80', g) for g in GROUPS] + [(3, 'no Huber weights', g) for g in GROUPS]
        + [(4, 'pace of 5 years', g) for g in GROUPS if g != 'adopt'] + [(5, 'pace of 20 years', g) for g in GROUPS if g != 'adopt']
        + [(8, 'plain average of the three', g) for g in GROUPS] + [(9, 'home is its own pace', 'state'), (10, 'only the past since 1950', 'state'), (12, 'home is its own pace', 'industry'),
           (13, 'only the past since 1963', 'industry'), (14, 'buyers and suppliers, table of 2024, whole chain', 'industry'), (15, 'home is the usual pace of the group', 'tech'), (16, 'one more cause: bits, not atoms', 'tech'),
           (17, 'trend as a straight line in points', 'adopt'), (18, 'home is its own pace', 'adopt')])
# tried after the first score, when two critics had read the work
LATER = ([(22, 'buyers and suppliers, table of 2024 (as first published)', 'industry'), (23, 'the same table scaled to the sizes of each year', 'industry'),
          (24, 'records filled to the last point of the file (as first published, peeks)', 'tech')]
         + [(25, 'half of its own last pace', g) for g in GROUPS] + [(28, 'the usual pace of the group', g) for g in GROUPS if g not in ('industry', 'wealth')])


# ---------------------------------------------------------------- all together
def task(a):
    kind, x = a
    D = Data() if kind not in ('variant', 'bands', 'maddison', 'copies', 'moves', 'un', 'leader') else None
    if kind == 'group':
        looks = []
        if x == 'industry':
            B, main, old = do_industry(D)
            looks.append(dict(judge(old[0]), id='industry_1950', name='The same economy in 19 lines that a person of 1950 could have listed'))
        elif x == 'state':
            B, main = do_states(D)
        else:
            B, main = do_one(D, dict(tech=tech, adopt=homes, energy=energy, wealth=wealth)[x])
        res = []
        for b in B:
            M = masks(b.g.id, b.g)
            for id, m in M.items():
                j = judge(b, mask=m)
                if id == 'adopt':
                    j['falling'] = falling(b)
                j.update(id=id, name=dict(tech_all='All 87 records of technology', wealth='Wealth of the richest 1%', billionaires='Billionaires').get(id, b.g.name))
                res.append(dict(judge=j, casts=None))
            res[-len(M)]['casts'] = cast_list(b)
            if b.g.id == 'people':
                r = np.array([i in REGISTER for i in b.g.ids])
                looks += [dict(judge(b, mask=r), id='people_register', name='The 22 countries that count births and deaths every year'), dict(judge(b, mask=~r), id='people_census', name='The 29 other states, counted only every ten years or so')]
        return dict(groups=res, looks=looks, weights={q.g.id: q.weights[[t - q.g.y0 for t in (1990, 2025)]].tolist() for q in (main if isinstance(main, tuple) else (main,))})
    if kind == 'events':
        return do_events(D)
    if kind == 'returns':
        return judge_returns(D)[0]
    if kind == 'top':
        T = top_ten(D)
        return dict(scores=judge_top(T), rows=[r for r in T['rows'] if r['distance'] in (5, 10, 20) and (r['year'] % 5 == 0 or r['year'] == 2025)], trades=T['trades'], causes=T['causes'], lists=T['lists'])
    if kind == 'shocks':
        X, plain = shocks(D, SHOCKS)
        return dict(rows=X, plain=plain, scores=judge_shocks(X))
    if kind == 'moves':
        return judge_moves(json.load(open(DATA + 'moves.json', encoding='utf-8')))
    if kind == 'variant':
        return variant(x)
    if kind == 'bands':
        return variant_bands(x)
    if kind == 'copies':
        return copies(x)
    if kind == 'maddison':
        return variant_maddison(x)
    if kind == 'un':
        return versus_un(x)
    if kind == 'leader':
        return leader(x)


# States that count births and deaths every year (Czechoslovakia: its parts do). For the others the years between two censuses are drawn as a smooth curve, with the next census known.
REGISTER = 'DNK SWE NOR FIN NLD BEL CHE AUT DEU HUN CSK GBR FRA ITA ESP USA CAN AUS JPN PRT GRC POL'.split()


def fingerprints():
    """which data these results were made from; check.py compares"""
    eco = REPO + 'Assets/Resources/Data/economy/'
    f = {n: DATA + n for n in ('series.json', 'engine-extra.json', 'moves.json', 'said.json')} | {n: HERE + 'data/' + n for n in ('shocks.json', 'laws-data.json')} | {n: eco + n for n in ('industries.json', 'circuit.json', 'history.json')}
    out = {}
    for n, p in f.items():
        with open(p, 'rb') as x:
            out[n] = hashlib.sha256(x.read()).hexdigest()
    return out


def run_all(workers=None):
    marks = fingerprints()
    jobs = [('group', x) for x in ('state', 'tech', 'industry', 'adopt', 'wealth', 'energy')] + [('events', 0), ('returns', 0), ('top', 0), ('shocks', 0), ('moves', 0), ('un', 0)]
    get = lambda k: [r for j, r in zip(jobs, res) if j[0] == k]
    workers = workers or min(6, os.cpu_count() or 1)
    with (get_context('fork').Pool(workers) if workers > 1 else nullcontext()) as pool:
        start = (lambda j: pool.apply_async(task, (j,)).get) if pool else (lambda j: partial(task, j))          # gives back a function that waits for the result
        wait, done, more = {j: start(j) for j in jobs}, {}, []
        for x, judged in (('energy', dict(energy=['energy'])), ('wealth', dict(wealth=['wealth', 'billionaires'])), ('adopt', dict(adopt=['adopt'])), ('industry', dict(industry=['industry'])),
                          ('tech', dict(tech=['tech', 'tech_all'])), ('state', dict(state=['state'], people=['people']))):
            done['group', x] = wait['group', x]()         # as soon as a group is ready, its causes that look good are compared with copies
            J = {g['judge']['id']: g['judge'] for g in done['group', x]['groups']}
            for gid, own in judged.items():
                ask = {}
                for k in own:
                    for j, c in [('all', J[k]['together'])] + [(j, c) for j, c in enumerate(J[k]['causes']) if c['id'] not in ('usual', 'sum')]:
                        if (c['low'] or 0) > 0:
                            ask.setdefault(j, []).append(k)
                more += [start(('copies', (gid, j, part, k))) for j, k in ask.items() for part in range(COPIES // CHUNK)]
        res = [done[j] if j in done else wait[j]() for j in jobs]
        luck = {}
        for w in more:
            gid, j, good = w()
            for k, n in good.items():
                luck[k, j] = luck.get((k, j), 0) + n
    G = [g for r in get('group') for g in r['groups']]
    J = {g['judge']['id']: g['judge'] for g in G}
    for q in J.values():
        for j, c in enumerate(q['causes']):
            c['copies'] = luck.get((q['id'], j))
        q['together']['copies'] = luck.get((q['id'], 'all'))
    assert fingerprints() == marks, 'the data changed while the test ran'
    return dict(asOf='2026-12-21', data=marks, groups=G, looks=[x for r in get('group') for x in r['looks']], weights={k: v for r in get('group') for k, v in r['weights'].items()},
                events=get('events')[0], returns=get('returns')[0], top=get('top')[0], shocks=get('shocks')[0], moves=get('moves')[0], un=get('un')[0])


if __name__ == '__main__':
    R = run_all(int(sys.argv[1]) if len(sys.argv) > 1 else None)
    with open(HERE + 'results.json', 'w') as f:
        json.dump(R, f, separators=(',', ':'), default=lambda o: o.item() if hasattr(o, 'item') else o.tolist())
    print('seconds', round(time.time() - T0, 1), 'size', os.path.getsize(HERE + 'results.json'))
