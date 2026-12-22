"""Does a law help? The first engine with and without it, on the same forecasts. Rules of the test: LAWS.md, 1.5.
Run: python3 trials.py main | here | variants | together | voice        at most six processes; the same numbers every time. Writes trials/<name>.json
`main` is the plan as written. `here` is the form that the engine uses: the rival's law speaks only where a rival is known (LAWS.md, log, 02:44)."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import sys
import time
from laws import *
from multiprocessing import get_context

NEAR, FAR = [1, 2, 3, 5, 7, 10], H
WORKERS = 6
COPIES = 99


# ====================================================================== the groups, and what each law says in them
class Ctx:
    """everything the laws need, built once"""
    def __init__(c, D=None):
        c.D = D or Data()
        c._ = {}

    def get(c, name, f):
        if name not in c._:
            c._[name] = f()
        return c._[name]

    def swaps(c, **kw):
        return c.get(('swaps', tuple(sorted(kw.items()))), lambda: Swaps(c.D, **kw))

    def tech(c):
        return c.get('tech', lambda: tech(c.D))

    def states(c):
        return c.get('states', lambda: states(c.D))


def tables(c, gid):
    """fresh group and guests, so that causes can be added"""
    D = c.D
    if gid in ('state', 'land'):
        s, p, zs, zp = states(D)
        return [s, zs]
    return [dict(adopt=adopt, energy=energy, tech=tech, industry=industry)[gid](D)]


def numbers(c, law, gid, G, form='main'):
    """causes and, for the group and its guests, their numbers"""
    D, g = c.D, G[0]
    T = g.v.shape[1]
    if law == 'replace':
        kw = dict(no_floor=dict(floor=0.0), floor5=dict(floor=0.05), undamped=dict(damp=False), long=dict(L=10), backwards=dict(onward=False)).get(form, {})
        S = c.swaps(**kw)
        return [RIVAL], [[S.for_homes() if gid == 'adopt' else S.for_energy()]]
    if law == 'learn':
        kw = dict(only_own=form == 'only_own')
        if gid == 'tech':
            return [LEARN], [[learn_tech(D, g, loop=form == 'loop', **kw)]]
        return [LEARN], [[learn_energy(D, g, c.tech(), **kw)]]
    if law == 'erode':
        m = middle_pace(G[0])
        return [STAR], [[star(q, m, long=form == 'own_past')] for q in G]
    if law == 'compete':
        return [KEEPS], [[keeps(D, g, own=form == 'own_past')]]
    if law == 'ground' and gid == 'energy':
        d = dear(D, g.y0, T)
        sg = np.array([-1.0 if i == 'energy.oil' else 1.0 for i in g.ids])
        return [DEAR], [[sg[:, None] * d[None]]]
    if law == 'ground':
        d, m = dear(D, g.y0, T), tide(middle_pace(G[0]))
        cz, out = [TIDE, BUYS, SELLS], []
        for q in G:
            k = club(D, q.ids, q.y0, T)
            n = len(q.ids)
            out.append([np.repeat(m[None], n, 0), np.where(k, nan, d[None]), np.where(k, d[None], nan)])
        pick = dict(tide=[0], oil=[1, 2]).get(form, [0, 1, 2])
        return [cz[a] for a in pick], [[o[a] for a in pick] for o in out]
    raise KeyError(law)


def put(c, laws, gid, form='main', deal=None):
    """group and guests with the numbers of these laws added; deal: hand the numbers to the wrong lines or years"""
    G = tables(c, gid)
    for law in laws:
        cz, xs = numbers(c, law, gid, G, form)
        if deal is not None:
            xs = deal(law, gid, G, xs)
        for q, x in zip(G, xs):
            add(q, cz, x, lead=1.0 if form == 'backbone' else 0.0, voice=form == 'voice', here=form == 'here')
    return G


def wrong(seed):
    """the same numbers, dealt out to the wrong lines (or, if a number is the same for all lines, to the wrong years)"""
    def deal(law, gid, G, xs):
        r = np.random.default_rng([seed, sum(map(ord, law + gid))])
        out = []
        for q, X in zip(G, xs):
            n, T = q.v.shape
            key = r.permutation(n)
            new = []
            for a, x in enumerate(X):
                if law == 'ground':
                    by = r.integers(10, T - 10)
                    y = np.full(x.shape, nan)
                    line = np.array([(c_[~np.isnan(c_)][np.abs(c_[~np.isnan(c_)]).argmax()] if (~np.isnan(c_)).any() else nan) for c_ in x.T]) if gid == 'energy' else over(x, np.max)
                    k = np.flatnonzero(~np.isnan(line))
                    turned = np.full(T, nan)
                    turned[k] = np.roll(np.abs(line[k]) * np.sign(line[k]), by)
                    if gid == 'energy':
                        sg = np.array([-1.0 if i == 'energy.oil' else 1.0 for i in q.ids])
                        other = np.nanmax(np.where(sg[:, None] > 0, x, nan), 0) if n > 1 else line
                        k = np.flatnonzero(~np.isnan(other))
                        turned = np.full(T, nan)
                        turned[k] = np.roll(other[k], by)
                        y = sg[:, None] * turned[None]
                    else:
                        member = ~np.isnan(x)
                        y = np.where(member[key] if a else member, turned[None], nan)      # the club goes to other states, the price to other years
                    new.append(y)
                    continue
                y = np.full(x.shape, nan)
                known = np.isfinite(x).any(-1) if x.ndim == 3 else np.isfinite(x)
                for t in range(T):
                    k = np.flatnonzero(known[:, t])
                    if len(k) < 2:
                        continue
                    k = k[np.argsort(key[k])]
                    y[k, t] = x[np.roll(k, 1), t]
                new.append(y)
            out.append(new)
        return out
    return deal


# ====================================================================== what counts and by how much
def rivals(g, guests):
    calm = usual(g, guests)
    return [dict(still=still(q), trend=trend(q), half=trend(q, part=0.5), usual=calm[i]) for i, q in enumerate([g] + list(guests))]


def counted_trials(g, mids):
    """the same forecasts as in the first engine's scores"""
    t = truth(g)
    ok = ~np.isnan(t)
    for m in mids:
        ok &= ~np.isnan(m)
    return ok & ((np.arange(g.v.shape[1]) + g.y0) >= FIRST_SCORED)[None, :, None] & g.scored[:, None, None] & ~g.drawn[:, :, None]


def gain_over(A, B, ok, dist, L):
    """by how many % the average miss A is smaller than B, each distance counting the same; 90% range from separate stretches of L years"""
    hs = [H.index(h) for h in dist]
    a, b = (np.where(ok, np.nan_to_num(q), 0.0)[:, :, hs].sum(0) for q in (A, B))
    n = ok[:, :, hs].sum(0)
    use = (n.sum(0) > 0) & (b.sum(0) > 0)
    a, b, n = a[:, use], b[:, use], n[:, use]
    if not use.any():
        return dict(gain=None, low=None, high=None, trials=0, stretches=0)
    r = a.sum(0) / b.sum(0)
    val = 100 * float(1 - r.mean())
    yr = np.flatnonzero(n.sum(1) > 0)
    adds = -100 * np.mean((a - r * b) / b.sum(0), 1)[yr]
    p = stretches(len(yr), L)
    lo = hi = None
    if p is not None:
        w = spread(np.array([adds[i].sum() for i in p]))
        lo, hi = val - w, val + w
    return dict(gain=val, low=lo, high=hi, trials=int(n.sum()), stretches=0 if p is None else len(p), years=len(yr))


def by_distance(g, M, ok):
    """middle miss and gain with range at every distance. M: name -> loss tables (shown, plain)"""
    out = {}
    names = list(M)
    for hi, h in enumerate(H):
        k = ok[:, :, hi]
        if not k.any():
            continue
        o = dict(trials=int(k.sum()), years=int(k.any(0).sum()))
        for nm in names:
            o['miss_' + nm] = float(np.median(M[nm][0][:, :, hi][k]))
            o['mean_' + nm] = float(M[nm][1][:, :, hi][k].mean())
        s = {nm: np.where(k, M[nm][1][:, :, hi], 0).sum(0) for nm in names}
        for nm in names[1:]:
            o['against_' + nm] = gain(s[names[0]], s[nm], k.sum(0), h)
        out[h] = o
    return out


def own_rows(g, xs):
    """the forecasts a law is made for: its number is known and not nought. [line, year, distance]"""
    out = np.zeros(g.v.shape + (len(H),), bool)
    for x in xs:
        x = x if x.ndim == 3 else np.repeat(x[:, :, None], len(H), 2)
        out |= np.isfinite(x) & (x != 0)
    return out


def leave_out(g, A, B, ok, sets):
    """the smallest gain when one line, or one whole job, is not counted"""
    worst = []
    for nm, idx in sets.items():
        k = ok.copy()
        k[idx] = False
        q = gain_over(A, B, k, NEAR, 15)
        if q['gain'] is not None:
            worst.append((q['gain'], nm))
    return min(worst) if worst else (None, None)


def by_ended(g, A, B, ok):
    """Somebody who, in every year and for every distance, takes the engine that has missed less in the forecasts that had ended. Before any has ended: the first engine.
    Gives the loss table of that person."""
    out = B.copy()
    n, T = g.v.shape
    for hi, h in enumerate(H):
        k = ok[:, :, hi]
        a, b = np.where(k, np.nan_to_num(A[:, :, hi]), 0), np.where(k, np.nan_to_num(B[:, :, hi]), 0)
        when = np.where(k, np.pad(g.when[:, h:], ((0, 0), (0, min(h, T))), constant_values=NEVER)[:, :T] if h < T else NEVER, NEVER)
        order = np.argsort(when, axis=None, kind='stable')
        w = when.ravel()[order]
        ca, cb = np.cumsum(a.ravel()[order]), np.cumsum(b.ravel()[order])
        for t in range(T):
            c = int(np.searchsorted(w, t, 'right'))
            if c / h >= MIN_CASES and ca[c - 1] < cb[c - 1]:
                out[:, t, hi] = A[:, t, hi]
    return out


# ====================================================================== one law in one group
def evaluate(c, laws, gid, form='main', full=True):
    G0 = tables(c, gid)
    q = 1 if gid == 'land' else 0
    R0 = Run(G0[0], guests=G0[1:])
    only = Run(G0[0], guests=G0[1:], only=[0]).mid[q]
    G = put(c, laws, gid, 'main' if form == 'alone' else form)
    k0 = len(G0[0].causes)
    k = len(G[0].causes)
    kw = dict(only=list(range(k0, k))) if form == 'alone' else {}
    R1 = Run(G[0], guests=G[1:], keep=full, **kw)
    g = G[q]
    simple = rivals(G0[0], G0[1:])[q]
    old, new = R0.mid[q], R1.mid[q]
    ok = counted_trials(g, [old, new, only, *simple.values()])
    M = {nm: loss(g, m) for nm, m in dict(new=new, first=old, **simple).items()}
    A, B = M['new'][1], M['first'][1]
    own = own_rows(g, [g.X[..., j] if g.X.ndim == 4 else g.X[..., j] for j in range(k0, k)])
    res = dict(laws=laws, group=gid, form=form, lines=int((ok & own).any((1, 2)).sum()), of=int(ok.any((1, 2)).sum()))
    for nm, kk in (('own', ok & own), ('whole', ok)):
        res[nm] = dict(near=gain_over(A, B, kk, NEAR, 15), far=gain_over(A, B, kk, FAR, LONG_ALL), by=by_distance(g, M, kk),
                       best_simple={r: gain_over(A, M[r][1], kk, NEAR, 15) for r in simple})
    lines = {g.ids[i]: [i] for i in np.flatnonzero((ok & own).any((1, 2)))}
    res['without_one_line'] = leave_out(g, A, B, ok & own, lines)
    if gid == 'adopt' and 'replace' in laws:
        at = {i.split('.')[1]: i_ for i_, i in enumerate(g.ids)}
        jobs = {j[0]: [at[w] for w in j[2] if w in at] for j in JOBS}
        jobs['roads'] = [at['car']]
        res['without_one_job'] = leave_out(g, A, B, ok & own, jobs)
    E_ = by_ended(g, A, B, ok & own)
    res['picked_by_ended'] = dict(near=gain_over(E_, B, ok & own, NEAR, 15), far=gain_over(E_, B, ok & own, FAR, LONG_ALL))
    E_ = by_ended(g, A, B, ok)                                # the same person, who looks at the whole group
    res['picked_whole'] = dict(near=gain_over(E_, B, ok, NEAR, 15), far=gain_over(E_, B, ok, FAR, LONG_ALL))
    if full:                                                 # the weight of the law, in the years when it was used, and its sign
        w = R1.weights[:, :, k0:k] if form != 'alone' else R1.weights[:, :, k0:k]
        years = np.arange(w.shape[0]) + G[0].y0
        res['weights'] = {G[0].causes[k0 + a]['id']: {str(y): [None if not np.isfinite(z) else round(float(z), 5) for z in w[y - G[0].y0, :, a]] for y in (1960, 1980, 2000, 2015, 2025) if y - G[0].y0 < len(years)} for a in range(k - k0)}
        res['per_line'] = {}
        for nm, i in lines.items():
            z = (ok & own)[i[0]]
            res['per_line'][nm] = [round(float(np.nansum(np.where(z, x[i[0]], 0)[:, [H.index(h) for h in NEAR]])), 4) for x in (A, B)] + [int(z[:, [H.index(h) for h in NEAR]].sum())]
    return res


_C = None


def copy_gain(a):
    """gains of a chunk of copies on the lines the law is made for"""
    global _C
    if _C is None:
        _C = Ctx()
    c, (laws, gid, form, seeds) = _C, a
    q = 1 if gid == 'land' else 0
    G0 = tables(c, gid)
    R0 = Run(G0[0], guests=G0[1:], first=FIRST_SCORED)
    only = Run(G0[0], guests=G0[1:], only=[0], first=FIRST_SCORED).mid[q]
    simple = rivals(G0[0], G0[1:])[q]
    real = put(c, laws, gid, form)[q]
    k0 = len(G0[0].causes)
    own = own_rows(real, [real.X[..., j] for j in range(k0, real.X.shape[-1])])
    out = []
    for s in seeds:
        G = put(c, laws, gid, form, deal=wrong(s))
        new = Run(G[0], guests=G[1:], first=FIRST_SCORED).mid[q]
        ok = counted_trials(G0[q], [R0.mid[q], new, only, *simple.values()]) & own
        A, B = loss(G0[q], new)[1], loss(G0[q], R0.mid[q])[1]
        out.append((gain_over(A, B, ok, NEAR, 15)['gain'], gain_over(A, B, ok, FAR, LONG_ALL)['gain']))
    return out


def with_copies(pool, res, laws, gid, form='main'):
    ch = [list(range(a, min(a + 9, COPIES))) for a in range(0, COPIES, 9)]
    r = [x for z in pool.map(copy_gain, [(laws, gid, form, s) for s in ch], chunksize=1) for x in z]
    n, f = res['own']['near']['gain'], res['own']['far']['gain']
    res['copies'] = dict(as_good_near=sum(x is not None and n is not None and x >= n for x, _ in r), as_good_far=sum(x is not None and f is not None and x >= f for _, x in r),
                         middle_near=float(np.median([x for x, _ in r if x is not None])), middle_far=float(np.median([x for _, x in r if x is not None])))
    return res


def verdict(r):
    """the five questions of the plan"""
    o, w = r['own'], r['whole']
    v = {}
    v['1 range above nought, 1 to 10 years'] = bool(o['near']['gain'] is not None and o['near']['low'] is not None and o['near']['low'] > 0)
    v['2 gain above nought, 1 to 25 years'] = bool(o['far']['gain'] is not None and o['far']['gain'] > 0)
    v['3 whole group not worse'] = bool(w['far']['gain'] is not None and w['far']['gain'] >= 0)
    v['4 at most 4 of 99 copies as good'] = bool('copies' in r and r['copies']['as_good_near'] <= 4)
    left = [r[k][0] for k in ('without_one_line', 'without_one_job') if k in r and r[k][0] is not None]
    v['5 stays without any one line'] = bool(left and min(left) > 0)
    r['answers'] = v
    r['helps'] = all(v.values())
    return r


def short(r):
    f = lambda q: 'none' if q['gain'] is None else f"{q['gain']:+.1f}" + (f" ({q['low']:+.1f} to {q['high']:+.1f})" if q['low'] is not None else ' (no range)')
    ten = lambda q: next((f"{q['by'][h]['miss_new']:.1f}/{q['by'][h]['miss_first']:.1f}/{q['by'][h]['miss_still']:.1f}/{q['by'][h]['miss_trend']:.1f}/{q['by'][h]['miss_half']:.1f}/{q['by'][h]['miss_usual']:.1f}" for h in (10,) if h in q['by']), 'none')
    c = r.get('copies')
    return (f"{'+'.join(r['laws'])} {r['group']} {r['form']}: lines {r['lines']} of {r['of']} | own 1-10 {f(r['own']['near'])}, 1-25 {f(r['own']['far'])} | whole 1-10 {f(r['whole']['near'])}, 1-25 {f(r['whole']['far'])}"
            f" | ten years, own, new/first/still/pace/half/usual {ten(r['own'])}; whole {ten(r['whole'])} | worst without {r['without_one_line']}{r.get('without_one_job', '')}"
            f" | picked by ended {f(r['picked_by_ended']['near'])}" + (f" | copies as good {c['as_good_near']} near, {c['as_good_far']} far" if c else '') + (f" | HELPS {r['helps']} {[k[0] for k, v in r['answers'].items() if not v]}" if 'helps' in r else ''))


MAIN = [('replace', 'adopt'), ('replace', 'energy'), ('learn', 'tech'), ('learn', 'energy'), ('erode', 'state'), ('erode', 'land'), ('compete', 'industry'), ('ground', 'energy'), ('ground', 'state'), ('ground', 'land')]


def job(a):
    global _C
    if _C is None:
        _C = Ctx()
    laws, gid, form = a
    return evaluate(_C, laws, gid, form)


if __name__ == '__main__':
    what = sys.argv[1]
    os.makedirs(HERE + 'trials', exist_ok=True)
    t0 = time.time()
    with get_context('spawn').Pool(WORKERS) as pool:
        todo = dict(main=[([l], g, 'main') for l, g in MAIN],
                    here=[(['replace'], 'adopt', 'here')],
                    together=[(['replace', 'learn', 'ground'], 'energy', 'main'), (['erode', 'ground'], 'state', 'main'), (['erode', 'ground'], 'land', 'main')],
                    voice=[([l], g, 'voice') for l, g in MAIN if l != 'compete'] + [(['replace', 'learn', 'ground'], 'energy', 'voice')],
                    variants=[(['replace'], g, f) for g in ('adopt', 'energy') for f in ('no_floor', 'floor5', 'undamped', 'long', 'backbone', 'alone', 'backwards')]
                    + [(['learn'], 'tech', f) for f in ('loop', 'only_own', 'alone')] + [(['learn'], 'energy', f) for f in ('only_own', 'alone')]
                    + [(['erode'], g, 'own_past') for g in ('state', 'land')] + [(['compete'], 'industry', 'own_past')] + [(['ground'], g, f) for g in ('state', 'land') for f in ('tide', 'oil')])[what]
        out = pool.map(job, todo, chunksize=1)
        if what in ('main', 'here', 'together', 'voice'):
            for (l, g, f), r in zip(todo, out):
                with_copies(pool, r, l, g, f)
                verdict(r)
    print(time.strftime('%H:%M:%S'), what, round(time.time() - t0), 's')
    for r in out:
        print(short(r))
    json.dump(out, open(HERE + f'trials/{what}.json', 'w'), indent=0, default=lambda o: o.item() if hasattr(o, 'item') else str(o))
