"""Experiment 11: ranges widened until even the worst past decade held 70 of 100. Run: python3 wide_ranges.py [processes]        writes wide_ranges.json"""
import json
import os
import sys
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
sys.path.insert(0, HERE + '../combine')
import place                                              # noqa: E402,F401
import numpy as np                                        # noqa: E402
from average import FAR, LONG_ALL, VOTE, bundles, counted_trials, gain_over, masks, truth      # noqa: E402
from engine import H, Data                                # noqa: E402
KINDS = ['state', 'tech', 'industry', 'adopt', 'wealth', 'energy']
FACTORS = np.round(np.arange(1, 5.001, .05), 2)
LEAST, TEN = .70, H.index(10)


def decades(inside, yrs, n):
    """coverage of every decade of starting years that has enough forecasts"""
    out = {}
    for a in range(1950, 2030, 10):
        q = (yrs >= a) & (yrs < a + 10)
        if q.sum() >= max(20, n):
            out[a] = float(inside[q].mean())
    return out


def factor(ratio, start, known, T, n):
    """for every year T the smallest factor with which every decade of starting years, as far as its forecasts had ended by T, held 70 of 100. ratio: miss / half width"""
    out = np.ones(T.shape[0])
    for i, t in enumerate(T):
        k = known <= t
        c = 1.0
        for a in range(1950, 2030, 10):
            q = k & (start >= a) & (start < a + 10)
            if q.sum() >= max(20, n):
                r = np.sort(ratio[q])
                need = r[int(np.ceil(LEAST * len(r) - 1e-9)) - 1]
                f = FACTORS[np.searchsorted(FACTORS, need - 1e-12)] if need <= FACTORS[-1] else FACTORS[-1]
                c = max(c, float(f))
        out[i] = c
    return out


def one(kind):
    out = {}
    for P in bundles(kind, Data()):
        for b in P:
            if getattr(b, 'look', None):
                continue
            g = b.g
            for id, m in masks(g.id, g).items():
                if id not in VOTE:
                    continue
                keep, g.scored = g.scored, m
                ok = counted_trials(g, list(b.mids.values())) & np.isfinite(b.half[..., 0])
                t, w, yrs = truth(g), b.half[..., 0], np.arange(g.v.shape[1]) + g.y0
                e = np.abs(b.mids['causes'] - t)
                C, res = np.ones((g.v.shape[1], len(H))), {}
                for hi, h in enumerate(H):
                    i, s = np.nonzero(ok[:, :, hi])
                    if len(i):
                        C[:, hi] = factor(e[i, s, hi] / np.maximum(w[i, s, hi], 1e-12), yrs[s], g.when[i, s + h] + g.y0, yrs, int(m.sum()))
                fine = lambda x: 2 * x + 10 * np.maximum(0, e - x)
                W = w * C[None]
                res['by_distance'] = {}
                for hi, h in enumerate(H):
                    i, s = np.nonzero(ok[:, :, hi])
                    if not len(i):
                        continue
                    a, z = (e[i, s, hi] <= x[i, s, hi] + 1e-12 for x in (w, W))
                    da, dz = decades(a, yrs[s], int(m.sum())), decades(z, yrs[s], int(m.sum()))
                    res['by_distance'][h] = dict(n=len(i), inside=[100 * float(a.mean()), 100 * float(z.mean())], worst=[100 * min(d.values()) if d else None for d in (da, dz)], worst_decade=[min(d, key=d.get) if d else None for d in (da, dz)], best=[100 * max(d.values()) if d else None for d in (da, dz)],
                                                 fine=[float(fine(x)[i, s, hi].mean()) for x in (w, W)], factor=float(C[s, hi].mean()), factor_now=float(C[-1, hi]))
                res['gain_ten'] = gain_over(fine(W), fine(w), ok, [10], LONG_ALL)
                res['gain_all'] = gain_over(fine(W), fine(w), ok, FAR, LONG_ALL)
                g.scored = keep
                out[id] = res
    return out


if __name__ == '__main__':
    from multiprocessing import get_context
    with get_context('fork').Pool(6) as p:
        R = {k: v for r in p.map(one, KINDS, chunksize=1) for k, v in r.items()}
    ten = {k: R[k]['by_distance'][10] for k in VOTE}
    holds = [k for k in VOTE if ten[k]['worst'][1] is not None and ten[k]['worst'][1] >= 70]
    cheap = [k for k in VOTE if ten[k]['fine'][1] <= 1.05 * ten[k]['fine'][0]]
    out = dict(holds_in=holds, held_before=[k for k in VOTE if ten[k]['worst'][0] is not None and ten[k]['worst'][0] >= 70], cannot_be_told=[k for k in VOTE if ten[k]['worst'][1] is None], not_dearer_in=cheap, goes_into_the_app=len(holds) >= 9 and len(cheap) >= 9, groups=R)
    json.dump(out, open(HERE + 'wide_ranges.json', 'w'), indent=1, default=lambda o: o.item())
    for k in VOTE:
        q = ten[k]
        f = lambda x: '-' if x is None else f'{x:.0f}'
        print(f"{k:14} inside {f(q['inside'][0])} -> {f(q['inside'][1])}  worst {f(q['worst'][0])} ({q['worst_decade'][0]}) -> {f(q['worst'][1])} ({q['worst_decade'][1]})  best {f(q['best'][0])} -> {f(q['best'][1])}  score {q['fine'][0]:.3f} -> {q['fine'][1]:.3f} ({100 * (q['fine'][1] / q['fine'][0] - 1):+.1f}%)  factor {q['factor']:.2f} now {q['factor_now']:.2f} | 1-25y gain {R[k]['gain_all']['gain']:.1f}")
    print(json.dumps({k: v for k, v in out.items() if k != 'groups'}, indent=1))
