"""The average of four ways of guessing, and the questions it has to answer before it may speak (../COMBINE-PLAN.md; how its words are read: COMBINE.md, log).

For every line, year and distance that the engine forecasts:
    average = one quarter each of  1 the engine   2 nothing changes   3 the last pace goes on   4 half the last pace,
in the unit in which the group is reckoned: the logarithm for amounts, the log of "have it" against "have it not" for homes.
Where one of the four is missing, the rest are averaged. No weights, no exceptions, the same for all groups.
Its ranges come from its own past misses by the engine's own rule (`bands` in engine.py).
Nothing in here picks anything, so nothing in here can peek, as long as the four do not. test_no_peek.py proves it.

Run: python3 average.py [number of processes]        the five questions of every group, the scores by distance, the variants, the forecasts; writes average.json and tables.npz"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import sys
import time
import place
from backtest import *
from trials import FAR, NEAR, by_ended, counted_trials, gain_over
from place import HERE, LAWS                              # results go into this folder, not into that of the engine

LAST = [15, 20, 25]                                       # the far half
STRETCH = 15                                              # years of one stretch of time for "1 to 10 years"
FOUR = ('causes', 'still', 'trend', 'half')               # the engine is called `causes` in a bundle
VOTE = ['people', 'state', 'total', 'land_people', 'land', 'land_total', 'industry', 'industry_size', 'tech', 'adopt', 'energy', 'wealth', 'billionaires']      # the 13 groups of the table in PREDICTION.md
ENOUGH = 2 / 3                                            # so large a part of the groups must pass before the average speaks everywhere
WORSE = 2.0                                               # a group in which it is worse by more than so many % keeps the engine


# ====================================================================== the average
def mean_of(xs, where):
    """plain average of those that are known, only where the engine speaks"""
    x = np.stack(xs)
    k = ~np.isnan(x)
    with np.errstate(all='ignore'):
        m = np.where(k, x, 0.0).sum(0) / k.sum(0)
    return np.where(where, m, nan)


def average(mids, engine=None):
    """one quarter each. engine: another forecast in the engine's place (without a cause, say)"""
    e = mids['causes'] if engine is None else engine
    return mean_of([e, mids['still'], mids['trend'], mids['half']], ~np.isnan(e))


def averaged(b):
    """A bundle with the average in the engine's place (so that every function that scores the engine scores the average); the engine becomes one more rival.
    The parts: the engine's own causes count one quarter, and "its own pace" gets what the three simple rules say. They add up to the whole change."""
    g, m = b.g, b.mids
    own = [c['id'] for c in g.causes].index('own')
    there = ~np.isnan(m['causes'])
    k = sum((~np.isnan(m[x])).astype(float) for x in FOUR)                             # how many of the four are known
    now = g.v[:, :, None]
    simple = np.nan_to_num(m['trend'] - now) + np.nan_to_num(m['half'] - now)          # "nothing changes" adds nothing
    with np.errstate(all='ignore'):
        part = np.where(there[..., None], b.part / k[..., None], 0.0)
        part[..., own] += np.where(there, simple / k, 0.0)
    mids = dict(causes=average(m), still=m['still'], trend=m['trend'], pace=average(m, m['pace']), half=m['half'], usual=m['usual'], engine=m['causes'])
    less = [mean_of([x, m['still'], m['still'], m['still']], ~np.isnan(x)) if j == own else average(m, x) for j, x in enumerate(b.less)]      # without its own pace the simple rules, too, see nothing move
    q = Bundle(g, mids, part, less, b.base)
    q.missing = int((there & (k < 4)).sum())
    return q


def pool_of_averages(*B):
    """the same bundles with the average in them, and its ranges from its own past misses; what shared one pool of misses before shares it now"""
    return with_bands(*[averaged(b) for b in B])


# ====================================================================== variants, only for information
def middle_of(m):
    """b) the middle one of the four: the average of the two in the middle"""
    x = np.sort(np.stack([m[k] for k in FOUR]), 0)            # unknown ones go to the end
    n = (~np.isnan(x)).sum(0)
    at = lambda i: np.take_along_axis(x, np.clip(i, 0, 3)[None], 0)[0]
    return np.where(np.isnan(m['causes']), nan, 0.5 * (at((n - 1) // 2) + at(n // 2)))


def learned(g, m):
    """d) weights from ended forecasts: each of the four counts 1 / (average of its squared misses in all forecasts of the group that had ended); equal until ten independent cases have"""
    t, T = truth(g), g.v.shape[1]
    ok = np.isfinite(t) & g.scored[:, None, None] & ~g.drawn[:, :, None]
    for k in FOUR:
        ok &= np.isfinite(m[k])
    x = np.stack([m[k] for k in FOUR])
    out = average(m)
    for hi, h in enumerate(H):
        if h >= T:
            continue
        s, i, when = in_order(g, ok[:, :-h, hi], h)
        if not len(s):
            continue
        e = np.cumsum(np.stack([loss(g, m[k])[1][i, s, hi] for k in FOUR]) ** 2, 1)
        count = np.searchsorted(when, np.arange(T), 'right')
        for y in np.flatnonzero(count / h >= MIN_CASES):
            w = 1 / np.maximum(e[:, count[y] - 1], 1e-300)
            z = x[:, :, y, hi]
            k = ~np.isnan(z)
            with np.errstate(all='ignore'):
                a = (np.where(k, z, 0) * w[:, None]).sum(0) / (k * w[:, None]).sum(0)
            out[:, y, hi] = np.where(np.isnan(m['causes'][:, y, hi]), nan, a)
    return out


VARIANTS = {'without nothing changes': lambda g, m: mean_of([m['causes'], m['trend'], m['half']], ~np.isnan(m['causes'])),
            'the middle one of the four': lambda g, m: middle_of(m),
            'engine and last pace only': lambda g, m: mean_of([m['causes'], m['trend']], ~np.isnan(m['causes'])),
            'weights learned from ended forecasts': learned}


# ====================================================================== the five questions
def without_each(g, A, B, ok, dist, L):
    """the smallest gain when any one line is not counted, and which line that is"""
    worst = (math.inf, None)
    for i in np.flatnonzero(ok.any((1, 2))):
        k = ok.copy()
        k[i] = False
        q = gain_over(A, B, k, dist, L)
        if q['gain'] is not None and q['gain'] < worst[0]:
            worst = (q['gain'], g.ids[i])
    return list(worst) if worst[1] else [None, None]


def ask(b, mask=None):
    """b: a bundle with the average at `causes` and the engine at `engine`. The five questions of the plan, and what is shown beside them."""
    g, m = b.g, b.mids
    keep = g.scored
    if mask is not None:
        g.scored = mask
    try:
        ok = counted_trials(g, list(m.values()))
        A, B = loss(g, m['causes'])[1], loss(g, m['engine'])[1]
        near, far, last = gain_over(A, B, ok, NEAR, STRETCH), gain_over(A, B, ok, FAR, LONG_ALL), gain_over(A, B, ok, LAST, LONG_ALL)
        w = dict(near=without_each(g, A, B, ok, NEAR, STRETCH), far=without_each(g, A, B, ok, FAR, LONG_ALL))
        E = by_ended(g, A, B, ok)
        p = dict(near=gain_over(E, B, ok, NEAR, STRETCH), far=gain_over(E, B, ok, FAR, LONG_ALL))
        more = lambda x: x is not None and x > 0
        a = {'1 smaller for 1 to 10 years, whole range above nought': more(near['low']),
             '2 smaller for 1 to 25 years': more(far['gain']),
             '3 smaller without any one line': more(w['near'][0]) and more(w['far'][0]),
             '4 who picks by ended forecasts gains': more(p['near']['gain']) and more(p['far']['gain']),
             '5 far half not worse': last['gain'] is not None and last['gain'] >= 0}
        others = {k: dict(near=gain_over(A, loss(g, m[k])[1], ok, NEAR, STRETCH), far=gain_over(A, loss(g, m[k])[1], ok, FAR, LONG_ALL)) for k in SIMPLE}
        var = {}
        real = dict(m, causes=m['engine'])
        for name, f in VARIANTS.items():
            x = f(g, real)
            assert (np.isnan(x) == np.isnan(real['causes'])).all(), name
            V = loss(g, x)[1]
            var[name] = dict(near=gain_over(V, B, ok, NEAR, STRETCH), far=gain_over(V, B, ok, FAR, LONG_ALL), last=gain_over(V, B, ok, LAST, LONG_ALL), against_average=gain_over(V, A, ok, FAR, LONG_ALL))
        return dict(near=near, far=far, last=last, without=w, picked=p, answers=a, passes=all(a.values()), against=others, variants=var, lines=int(ok.any((1, 2)).sum()),
                    trials=int(ok.sum()), missing=getattr(b, 'missing', None))
    finally:
        g.scored = keep


def decide(Q):
    """the rule of the plan for all groups. Q: id of a group -> its answers. Gives who speaks in each group, and why."""
    yes = [k for k in VOTE if Q[k]['passes']]
    everywhere = len(yes) >= ENOUGH * len(VOTE) - 1e-9
    who, why = {}, {}
    for k in VOTE:
        worst = min(x for x in (Q[k]['near']['gain'], Q[k]['far']['gain']) if x is not None)
        if everywhere:
            who[k] = 'engine' if worst < -WORSE else 'average'
            why[k] = f'worse by {-worst:.1f}%' if worst < -WORSE else 'passes' if Q[k]['passes'] else 'the rule for all groups'
        else:
            who[k] = 'average' if Q[k]['passes'] else 'engine'
            why[k] = 'passes' if Q[k]['passes'] else 'no: ' + ', '.join(a[0] for a, v in Q[k]['answers'].items() if not v)
    return dict(groups=len(VOTE), needed=math.ceil(ENOUGH * len(VOTE) - 1e-9), passed=yes, everywhere=everywhere, who=who, why=why)


# ====================================================================== the run of the questions alone
def bundles(kind, D):
    """the bundles of one kind of thing with the engine in them, in the pools that share their misses"""
    if kind == 'industry':
        b, _, old = do_industry(D, loo=False)
        old[0].look = 'industry_1950'
        return [b[:1], b[1:], old]
    if kind == 'state':
        b, _ = do_states(D, loo=False)
        return [[b[0], b[3]], [b[1], b[4]], [b[2], b[5]]]
    return [do_one(D, dict(tech=tech, adopt=homes, energy=energy, wealth=wealth)[kind], loo=False)[0]]


def by_distance_of(b, e, mask=None):
    """every distance alone: the average beside the engine and the simple rivals, on the same forecasts. b: bundle with the average, e: the same with the engine"""
    g = b.g
    keep = g.scored
    if mask is not None:
        g.scored = mask
    try:
        s, t = score(g, b.mids, b.half, plan=b.half0), score(g, e.mids, e.half, plan=e.half0)
    finally:
        g.scored = keep
    out = {}
    for h, x in s.items():
        y = t[h]
        assert x['trials'] == y['trials'] and all(abs(x[f'{a}_engine'] - y[f'{a}_causes']) < 1e-12 for a in ('miss', 'mean')), 'not the same forecasts'
        out[h] = dict(trials=x['trials'], years=x['years'], first=x['first'], last=x['last'],
                      middle=dict(average=x['miss_causes'], engine=x['miss_engine'], **{k: x['miss_' + k] for k in SIMPLE}), mean=dict(average=x['mean_causes'], engine=x['mean_engine'], **{k: x['mean_' + k] for k in SIMPLE}),
                      better={k: x['better_' + k] for k in ('engine', *SIMPLE)}, inside80=x['inside80'], inside50=x['inside50'], worst80=x['worst80'], wide80=x['span80'], came_lower=x['lower'],
                      inside80_engine=y['inside80'], inside50_engine=y['inside50'], worst80_engine=y['worst80'], wide80_engine=y['span80'], came_lower_engine=y['lower'])
    return out


def questions(kind):
    """one kind of thing: the answers, the scores by distance, and the forecasts of the starting years the app shows"""
    D, out, casts, sums, table = Data(), {}, {}, None, {}
    for P in bundles(kind, D):
        for b, e in zip(pool_of_averages(*P), P):
            look = getattr(e, 'look', None)
            for id, m in ({look: b.g.scored} if look else masks(b.g.id, b.g)).items():
                out[id] = dict(ask(b, m), by=by_distance_of(b, e, m))
            if not look:
                casts[b.g.id] = cast_list(b)
                table[b.g.id] = dict(ids=np.array(b.g.ids), y0=b.g.y0, engine=b.mids['engine'], average=b.mids['causes'], half=b.half)
            if b.g.id == 'people':
                r = np.array([i in REGISTER for i in b.g.ids])
                for id, m in (('people_register', r), ('people_census', ~r)):
                    out[id] = dict(ask(b, m), by=by_distance_of(b, e, m))
            if b.g.id == 'industry' and not look:              # do the averages of all shares still make 100? (the engine stretches its own; the plan does not say so for the average)
                a, v = np.exp(b.mids['causes']), np.exp(b.g.v)[:, :, None]
                k = ~np.isnan(a) & ~np.isnan(v)
                with np.errstate(all='ignore'):
                    q = np.where(k, a, 0).sum(0) / np.where(k, v, 0).sum(0)
                sums = {str(h): [float(np.nanmin(q[FIRST_SCORED - b.g.y0:, hi])), float(np.nanmax(q[FIRST_SCORED - b.g.y0:, hi])), float(q[-1, hi])] for hi, h in enumerate(H)}
            if b.g.id == 'adopt':                              # for information: the engine without the repair that goes in steps
                g = b.g
                g.steps = False
                old_ = solo(g, loo=False)[2][0]
                g.steps = True
                out['adopt_without_steps'] = ask(averaged(old_))
    return out, casts, sums, table


def line(k, q):
    f = lambda x: 'none' if x['gain'] is None else f"{x['gain']:+.1f}" + (f" ({x['low']:+.1f} to {x['high']:+.1f}, {x['stretches']})" if x['low'] is not None else ' (no range)')
    n = [a[0] for a, v in q['answers'].items() if not v]
    return (f"{k:<20}{'PASSES' if q['passes'] else 'no: ' + ','.join(n):<14} 1-10 {f(q['near']):<28} 1-25 {f(q['far']):<28} 15-25 {f(q['last']):<28} without one line {q['without']['near'][0]:+.1f} {q['without']['near'][1]} / {q['without']['far'][0]:+.1f} {q['without']['far'][1]}"
            f" | picked {q['picked']['near']['gain']:+.1f} / {q['picked']['far']['gain']:+.1f} | {q['trials']} trials, {q['lines']} lines, one of four missing {q['missing']}")


if __name__ == '__main__':
    t0 = time.time()
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 6
    marks = fingerprints()
    with get_context('fork').Pool(n) as pool:
        got = pool.map(questions, ['state', 'tech', 'industry', 'adopt', 'wealth', 'energy'], chunksize=1)
    R = {k: v for r in got for k, v in r[0].items()}
    W = decide(R)
    assert fingerprints() == marks, 'the data changed while the test ran'
    out = dict(data=marks, plan=hashlib.sha256(open(HERE + '../COMBINE-PLAN.md', 'rb').read()).hexdigest(), decision=W, questions=R, sharesOfToday=next(r[2] for r in got if r[2]), casts={k: v for r in got for k, v in r[1].items()})
    json.dump(out, open(HERE + 'average.json', 'w'), separators=(',', ':'), default=lambda o: o.item() if hasattr(o, 'item') else str(o))
    np.savez_compressed(HERE + 'tables.npz', **{f'{g}/{k}': x for r in got for g, t in r[3].items() for k, x in t.items()})       # every number of the engine and of the average, for the second program
    print(time.strftime('%H:%M:%S'), round(time.time() - t0), 's', os.path.getsize(HERE + 'average.json'), 'bytes')
    for k in VOTE + [k for k in R if k not in VOTE]:
        print(line(k, R[k]))
    print(json.dumps(W, indent=1))
