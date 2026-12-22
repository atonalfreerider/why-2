"""What our engine, and the best simple guess beside it, say of a line in a year to come. Used once for every edition of the register (make_*.py); changes nothing.
The engine is that of the second round (../laws), the one whose forecasts the app shows. It starts from the last year each line has. For ten lines that is 2026, a year later than in the app,
so the numbers differ from those on the screen; `by` says so.
The simple rival of a line: the rule (nothing changes, last pace, half the last pace, usual pace) that missed least on average in the past, in this group, at the nearest distance."""
import os
import sys
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
sys.path.insert(0, HERE + '../combine')
import place                                              # noqa: E402  puts ../laws on the path
import numpy as np                                        # noqa: E402
from multiprocessing import get_context                   # noqa: E402
from average import bundles                               # noqa: E402
from engine import H, Data, FIRST_SCORED                  # noqa: E402
from backtest import score                                # noqa: E402

SIMPLE = ('still', 'trend', 'half', 'usual')
NAMES = dict(still='nothing changes', trend='the last pace goes on', half='half the last pace goes on', usual='the usual pace of its group')
KIND = {'people': 'state', 'land_people': 'state', 'state': 'state', 'land': 'state', 'total': 'state', 'land_total': 'state', 'industry': 'industry', 'industry_size': 'industry', 'tech': 'tech', 'adopt': 'adopt', 'energy': 'energy', 'wealth': 'wealth'}
WIDER = 1.6449 / 1.2816                                   # from the edges that hold 80 of 100 to those that hold 90, if misses are spread like a bell


def even(g, sign, x):
    """from the number people read to the line that moves evenly"""
    return np.log(x / (100 - x)) if g.odds else np.log(x) * sign


def of_kind(kind):
    """every line of a kind of thing: its last year, and all forecasts from there, in the unit people read"""
    D, out = Data(), {}
    for P in bundles(kind, D):
        for b in P:
            if getattr(b, 'look', None):
                continue
            g, n = b.g, b.g.v.shape[1]
            keep, scores = g.scored, []                    # billionaires are judged apart from the shares of the richest 1%, as in the project's own tables
            for kind_mask in (g.kinds if g.id == 'wealth' else [keep]):
                g.scored = kind_mask
                s = score(g, b.mids, b.half, plan=b.half0)
                scores.append((kind_mask, s, {h: min(SIMPLE, key=lambda k: x['mean_' + k]) for h, x in s.items()}))
            g.scored = keep
            for i, id in enumerate(g.ids):
                ok = [t for t in range(n) if np.isfinite(b.mids['causes'][i, t]).any() and np.isfinite(g.v[i, t])]
                if not ok:
                    continue
                t = ok[-1]
                s, best = next((q for q in scores[1:] if q[0][i]), scores[0])[1:]
                out[g.id + '.' + id] = dict(group=g.id, name=g.names[i], unit=g.units[i], last=int(t + g.y0), now=float(g.real(g.v[i, t] * (1 if g.odds else g.sign[i]))), odds=bool(g.odds), sign=float(g.sign[i]), v=float(g.v[i, t]),
                               mids={k: b.mids[k][i, t].tolist() for k in ('causes',) + SIMPLE}, half=b.half[i, t].tolist(), best=best,
                               miss={h: {k: round(float(x['miss_' + k]), 2) for k in ('causes',) + SIMPLE} for h, x in s.items()})
    return out


def everything(n=6):
    with get_context('fork').Pool(n) as pool:
        got = pool.map(of_kind, ['state', 'tech', 'industry', 'adopt', 'wealth', 'energy'], chunksize=1)
    return {k: v for r in got for k, v in r.items()}


def say(L, year):
    """L: one line of `everything`. Our range (5, 25, 50, 75, 95 of 100 below) and the simple rival for `year`."""
    a, d = year - L['last'], np.array([0] + H, float)
    assert a > 0, (L['name'], year)
    back = (lambda y: 100 / (1 + np.exp(-y))) if L['odds'] else (lambda y: np.exp(y * L['sign']))
    at = lambda xs: float(np.interp(a, d, np.concatenate([[0], np.array(xs, float) - L['v']])))
    w80, w50 = (float(np.interp(a, d, [0] + [h[k] for h in L['half']])) for k in (0, 1))
    if L['odds'] and not np.isfinite(at(L['mids']['causes'])):
        return None
    c = L['v'] + at(L['mids']['causes'])
    q = sorted(float(back(c + s)) for s in (-w80 * WIDER, -w50, 0, w50, w80 * WIDER))
    near = min(L['best'], key=lambda h: abs(h - a))
    k = L['best'][near]
    return dict(q=q, simple=float(back(L['v'] + at(L['mids'][k]))), rule=NAMES[k], ahead=a, miss=L['miss'][near])


if __name__ == '__main__':
    A = everything()
    import json
    json.dump(A, open(sys.argv[1], 'w'))
    print(len(A))
