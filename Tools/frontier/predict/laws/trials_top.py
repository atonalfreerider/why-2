"""The two laws of the ten largest companies: a quiet time stays quiet (churn), who stands still falls out (run). Same rules of the test as trials.py."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import sys
import time
from trials import *

FORMS = dict(main=(4, 5), churn=(4,), run=(5,))


def flat(T):
    """squared misses of the odds: [year of start, distance] sums and counts, for our odds and for the usual rate"""
    Y = np.arange(1950, 2027)
    out = {k: np.zeros((len(Y), len(H))) for k in ('sq', 'base', 'n')}
    cells = {}
    for r in T['rows']:
        if r['stayed'] is None:
            continue
        a, b = r['year'] - 1950, H.index(r['distance'])
        y = np.array(r['stayed'], float)
        out['sq'][a, b] += ((np.array(r['odds']) - y) ** 2).sum()
        out['base'][a, b] += ((r['usual'] / 10 - y) ** 2).sum()
        out['n'][a, b] += len(y)
        cells[r['list'], r['year'], r['distance']] = (abs(r['expect'] - y.sum()), abs(r['usual'] - y.sum()), y.sum(), r['expect'])
    return out, cells


def g_over(A, B, n, dist, L):
    hs = [H.index(h) for h in dist]
    ok = n > 0
    return gain_over(A[None], B[None], ok[None], [H[h] for h in hs], L)


def dealt(seed):
    def deal(R):
        r = np.random.default_rng([seed, 77])
        R = R.copy()
        for li in np.unique(R[:, 0]):
            z = R[:, 0] == li
            ys = np.unique(R[z, 1])
            by = r.integers(3, max(4, len(ys) - 3))
            v = np.array([R[z & (R[:, 1] == y), 7][0] for y in ys])
            v = np.roll(v, by)
            for y, w in zip(ys, v):
                k = np.flatnonzero(z & (R[:, 1] == y))
                R[k, 7] = w
                kn = k[~np.isnan(R[k, 8])]
                if len(kn) > 1:
                    R[kn, 8] = R[r.permutation(kn), 8]
        return R
    return deal


def one(a):
    laws, seed = a
    T = top_ten(Data(), laws=laws, deal=None if seed is None else dealt(seed))
    return flat(T)


if __name__ == '__main__':
    t0 = time.time()
    with get_context('spawn').Pool(WORKERS) as pool:
        base, cb = pool.apply(one, (((), None),))
        res = {}
        for nm, laws in FORMS.items():
            new, cn = pool.apply(one, ((laws, None),))
            near, far = g_over(new['sq'], base['sq'], base['n'], NEAR, 15), g_over(new['sq'], base['sq'], base['n'], FAR, LONG_ALL)
            r = dict(form=nm, near=near, far=far, by={h: dict(new=float(new['sq'][:, i].sum() / new['n'][:, i].sum()), first=float(base['sq'][:, i].sum() / base['n'][:, i].sum()), usual=float(base['base'][:, i].sum() / base['n'][:, i].sum()),
                     gain=gain(new['sq'][:, i], base['sq'][:, i], base['n'][:, i], h), trials=int(base['n'][:, i].sum()),
                     count_miss_new=float(np.mean([v[0] for k, v in cn.items() if k[2] == h])), count_miss_first=float(np.mean([v[0] for k, v in cb.items() if k[2] == h])),
                     seen=float(np.mean([v[2] for k, v in cb.items() if k[2] == h])), said_new=float(np.mean([v[3] for k, v in cn.items() if k[2] == h])), said_first=float(np.mean([v[3] for k, v in cb.items() if k[2] == h]))) for i, h in enumerate(H) if base['n'][:, i].sum()})
            cp = pool.map(one, [(laws, s) for s in range(COPIES)], chunksize=3)
            gs = [g_over(c['sq'], base['sq'], base['n'], NEAR, 15)['gain'] for c, _ in cp]
            r['copies'] = sum(g >= near['gain'] for g in gs)
            res[nm] = r
            print(nm, 'near', near, 'far', far, 'copies as good', r['copies'])
            for h, q in r['by'].items():
                print('  ', h, {k: (round(v, 4) if isinstance(v, float) else v) for k, v in q.items() if k != 'gain'}, [None if x is None else round(x, 1) for x in q['gain']])
    json.dump(res, open(HERE + 'trials/top.json', 'w'), indent=0)
    print(round(time.time() - t0), 's')
