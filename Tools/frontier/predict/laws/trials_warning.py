"""Does a rival warn us before a thing begins to fall? Odds learned only from cases that had ended."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials_outside import *


def sets(D):
    S = Swaps(D)
    a, e = S.ga, S.ge
    yield 'homes', a, S.for_homes(), np.log(a.raw), a.own
    yield 'energy', e, S.for_energy(), e.v, e.own
    for kind in ('phones', 'electricity'):
        mk, X = panel(D, kind)
        g = mk()
        if kind == 'phones':
            z = np.array([i.endswith('.fixed') for i in g.ids])
            g = Group('fixed', '', '', g.y0, [i for i, q in zip(g.ids, z) if q], [], g.v[z], g.causes, g.X[z], 'usual', own=g.own[z])
            X = X[z]
        yield kind + (' (fixed lines)' if kind == 'phones' else ''), g, X, g.v, g.own


if __name__ == '__main__':
    out = {}
    for nm, g, X, lv, own in sets(Data()):
        n, T = lv.shape
        yr = np.arange(T) + g.y0
        for h in (5, 10):
            hi = H.index(h)
            fell = np.full((n, T), nan)
            fell[:, :-h] = np.where(np.isnan(lv[:, h:]) | np.isnan(lv[:, :-h]), nan, lv[:, h:] < lv[:, :-h] + math.log(0.9))
            ok = np.isfinite(own) & (own >= 0) & np.isfinite(lv)
            x = np.where(np.isfinite(X[:, :, hi]), X[:, :, hi], 0.0)                 # no known rival: nothing to say
            F = np.stack([own, lv, x], -1)
            per = []
            for t in range(T):
                if yr[t] < FIRST_SCORED:
                    continue
                te = np.flatnonzero(ok[:, t] & np.isfinite(fell[:, t]))
                tr = np.argwhere(ok & np.isfinite(fell) & ((np.arange(T) + h) <= t)[None])
                if len(te) == 0 or len(tr) / h < MIN_CASES:
                    continue
                y = fell[tr[:, 0], tr[:, 1]]
                if y.sum() < 3:
                    continue
                u = np.full(len(y), 1.0 / h)
                fx = F[tr[:, 0], tr[:, 1]]
                a = odds_rule(fx[:, :2], y, u)[0](F[te, t][:, :2])[0]
                use, q, w, b = odds_rule(fx, y, u)
                p = use(F[te, t])[0]
                yy = fell[te, t]
                per.append((yr[t], len(te), yy.sum(), ((a - yy) ** 2).sum(), ((p - yy) ** 2).sum(), ((q - yy) ** 2).sum(), w[2], a, p, yy))
            if not per:
                print(nm, h, 'too few')
                continue
            A, B, Q = (np.array([q[i] for q in per]) for i in (4, 3, 5))
            y, p0, p1 = (np.concatenate([q[i] for q in per]) for i in (9, 7, 8))
            auc = lambda p: float((p[y == 1][:, None] > p[y == 0][None]).mean() + 0.5 * (p[y == 1][:, None] == p[y == 0][None]).mean()) if 0 < y.sum() < len(y) else None
            r = dict(first=int(per[0][0]), last=int(per[-1][0]), trials=len(y), fell=int(y.sum()), gain=honest(A, B, LONG * max(h, 5)), against_usual=honest(A, Q, LONG * max(h, 5)), own_against_usual=honest(B, Q, LONG * max(h, 5)), apart_with=auc(p1), apart_without=auc(p0), weight_last=float(per[-1][6]),
                     odds_when_fell=[float(p0[y == 1].mean()), float(p1[y == 1].mean())], odds_when_not=[float(p0[y == 0].mean()), float(p1[y == 0].mean())])
            out[f'{nm}, {h} years'] = r
            print(nm, h, {k: ([None if q is None else round(q, 2) for q in v] if isinstance(v, list) else round(v, 3) if isinstance(v, float) else v) for k, v in r.items()})
    json.dump(out, open(HERE + 'trials/warning.json', 'w'), indent=0)
