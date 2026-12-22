"""On which side of a swap does the gain of `replace` lie, does the S-curve promise falls too early, and why was a law silent in a given year? Thought of after the scores, while checking the sentences of part 3. For information.
Run: python3 trials_sides.py        writes trials/sides.json"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials import *
from trials_outside import panel


def cases(c, gid, laws, t, h):
    """ended cases of h years, known in t, in which the law had a number"""
    g = put(c, laws, gid)[0]
    a, X = t - g.y0, g.X[..., -1]
    X = X if X.ndim == 2 else X[:, :, H.index(h)]
    s = np.arange(0, a - h + 1)
    k = ~np.isnan(g.v[:, s]) & ~np.isnan(g.own[:, s]) & ~np.isnan(g.v[:, s + h]) & ~np.isnan(X[:, s])
    rule = Run(g).rule.get((a, H.index(h)))
    return dict(cases=int(k.sum()), separate=float(k.sum() / h), things=[g.ids[i] for i in np.flatnonzero(k.any(1))], speaks=bool(rule and rule[1][-1]))


def higher(v, X, keep, h):
    """of the things that the S-curve said would fall, how many stood higher h years later than it had said"""
    x = X if X.ndim == 2 else X[:, :, H.index(h)]
    q, real = v[:, :-h] + h * x[:, :-h], v[:, h:]
    m = ~np.isnan(q) & ~np.isnan(real) & (x[:, :-h] < 0) & keep[:, None]
    return int(m.sum()), 100 * float((real > q)[m].mean())


if __name__ == '__main__':
    c, out = Ctx(), {}
    G0, G1 = tables(c, 'adopt'), put(c, ['replace'], 'adopt')
    R0, R1, only = Run(G0[0]), Run(G1[0]), Run(G0[0], only=[0]).mid[0]
    g = G1[0]
    sim = rivals(G0[0], [])[0]
    ok = counted_trials(g, [R0.mid[0], R1.mid[0], only, *sim.values()])
    A, B = loss(g, R1.mid[0])[1], loss(g, R0.mid[0])[1]
    k = ok & own_rows(g, [g.X[..., -1]])
    x = g.X[..., -1]
    x5 = x if x.ndim == 2 else x[:, :, H.index(5)]
    for name, s in (('rising', g.own > 0), ('not rising', g.own <= 0), ('promised to win', x5 > 0), ('promised to lose', x5 < 0)):
        m = k & s[:, :, None]
        out[name] = gain_over(A, B, m, NEAR, 15) | dict(things=int(m.any((1, 2)).sum()))
    mk, X = panel(c.D, 'phones')
    p = mk()
    fixed = np.array([i.endswith('.fixed') for i in p.ids])
    for h in (5, 10):
        out[f'fixed lines, {h} years, cases'], out[f'fixed lines came higher, {h} years'] = higher(p.v, X, fixed, h)
        out[f'homes, {h} years, cases'], out[f'homes came higher, {h} years'] = higher(g.v, x, np.ones(len(g.ids), bool), h)
    for name, a in (('landline 2000, 20 years', ('adopt', ['replace'], 2000, 20)), ('chips 1980, 25 years', ('tech', ['learn'], 1980, 25)), ('sun 2010, 15 years', ('energy', ['learn'], 2010, 15)), ('sun 2015, 10 years', ('energy', ['learn'], 2015, 10))):
        q = cases(c, *a)
        out[name], out[name + ', cases'] = q, q['separate']
    # the landline of 2000: what the law itself said, how much say the past had given it, and what had become of things that a rival was said to beat
    from backtest import homes
    f = homes(c.D)
    R = Run(f, keep=True)
    i, t, ten, twenty = f.ids.index('adopt.landline'), 2000 - f.y0, H.index(10), H.index(20)
    word = lambda h: f.v[i, t] + h * (f.X[i, t, H.index(h), -1])
    pc = lambda q: float(100 / (1 + np.exp(-q)))
    a = np.argwhere(~np.isnan(f.v[:, :-10]) & ~np.isnan(f.v[:, 10:]) & ~np.isnan(f.own[:, :-10]) & (f.X[:, :-10, ten, -1] < 0))
    a = a[a[:, 1] + 10 <= t]
    out['landline 2000'] = dict(now=pc(f.v[i, t]), law_at_its_word={h: pc(word(h)) for h in (10, 20)}, say_of_the_law=float(R.part[0][i, t, ten, -2] / (10 * f.X[i, t, ten, -1])), new_engine=pc(R.mid[0][i, t, twenty]), said_to_lose=len(a), lost=int(sum(f.v[x, y + 10] < f.v[x, y] for x, y in a)),
                               lost_a_tenth=int(sum(pc(f.v[x, y + 10]) < 0.9 * pc(f.v[x, y]) for x, y in a)), things=sorted({f.ids[x][6:] for x, _ in a}))
    for n, q in out.items():
        print(n, q)
    json.dump(out, open(HERE + 'trials/sides.json', 'w'), indent=1, default=float)
