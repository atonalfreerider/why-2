"""Looks beside the test. All of them were thought of after the scores were seen; they explain, they warn, and they decide nothing.
  1 readings   question 1 asked in eight other ways: would another reading of the plan's words have changed the answer?
  2 far        1 to 25 years with stretches of 15 years; and 15 to 25 years: with stretches of 15 years, without the line that helps most, and by the time in which the forecasts began
  3 whole      the averages of all shares of industries, stretched so that they make the whole again
  4 after      do the ranges hold after the lowest point of a forecast that turns round? How far off are its numbers there?
  5 record     which lines stand behind "came true", and the turns that come at once beside those that come later
  6 without    forecasts that had no range yet, and so stand outside the counts of "inside"

Run after average.py: python3 more.py        writes more.json"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import time
from turning import *

TIMES = (('before 1970', 0, 1970), ('1970 to 1989', 1970, 1990), ('since 1990', 1990, 9999))
three = lambda x: {k: None if x[k] is None else float(x[k]) for k in ('gain', 'low', 'high')} | {'stretches': int(x['stretches'])}


def pooled(A, B, ok, dist, L):
    """all distances in one pot: a far miss counts for as much as it is large"""
    k = [H.index(h) for h in dist]
    a, b = (np.where(ok, np.nan_to_num(x), 0.0)[:, :, k].sum((0, 2)) for x in (A, B))
    some = ok[:, :, k].any((0, 2))
    return dict(zip(('gain', 'low', 'high', 'stretches'), honest(a[some], b[some], L)))


def ways(A, B, SA, SB, ok, year):
    late = lambda y: ok & (year >= y)[None, :, None]
    return {'as fixed': gain_over(A, B, ok, NEAR, STRETCH), 'stretches of 10 years': gain_over(A, B, ok, NEAR, 10), 'stretches of 20 years': gain_over(A, B, ok, NEAR, 20),
            'all distances in one pot': pooled(A, B, ok, NEAR, STRETCH), 'misses in %': gain_over(np.minimum(SA, 1e4), np.minimum(SB, 1e4), ok, NEAR, STRETCH),
            'starts since 1970': gain_over(A, B, late(1970), NEAR, STRETCH), 'starts since 1990': gain_over(A, B, late(1990), NEAR, 10),
            '5 to 10 years only': gain_over(A, B, ok, [5, 7, 10], STRETCH), '10 years only': gain_over(A, B, ok, [10], STRETCH)}


def far_of(g, A, B, ok, year):
    """1 to 25 years ahead with shorter stretches; 15 to 25 years ahead looked at from three sides"""
    out = {'1 to 25 years, stretches of 15 years': three(gain_over(A, B, ok, FAR, 15)), 'as fixed': three(gain_over(A, B, ok, LAST, LONG_ALL)), 'stretches of 15 years': three(gain_over(A, B, ok, LAST, 15))}
    worst = without_each(g, A, B, ok, LAST, LONG_ALL)
    if worst[1]:
        k = ok.copy()
        k[g.ids.index(worst[1])] = False
        out['without the line that helps most'] = dict(three(gain_over(A, B, k, LAST, LONG_ALL)), line=worst[1])
    for name, a, b in TIMES:
        k = ok & ((year >= a) & (year < b))[None, :, None]
        out[name] = three(gain_over(A, B, k, LAST, 15)) if k[:, :, H.index(15):].any() else None
    return out


def after(e):
    """the engine's forecasts that turn round, beyond their lowest point, beside all others of the group"""
    g, mid = e.g, e.mids['causes']
    turn, low, _ = turning(g, mid)
    t, ok = truth(g), counted_trials(g, list(e.mids.values()))
    size = loss(g, mid)[0]                                     # what a reader sees: points, or %
    beyond = np.array(H)[None, None] > np.array([0] + H)[low][:, :, None]
    ranged = np.isfinite(e.half[..., 0])
    inside = np.abs(mid - t) <= e.half[..., 0] + 1e-12
    k, r, ten = ok & beyond & turn[:, :, None], ok & ~turn[:, :, None], H.index(10)
    part = lambda q: dict(cases=int((q & ranged).sum()), inside=100 * float(inside[q & ranged].mean()) if (q & ranged).any() else None, cases10=int(q[:, :, ten].sum()),
                          middle10=float(np.median(size[:, :, ten][q[:, :, ten]])) if q[:, :, ten].any() else None)
    return dict(turning=part(k), others=part(r))


def lines_behind(g, mid):
    """who stands behind the record: for every line its ended turns and how many came true; and the same record for turns at once and for turns that come later"""
    C, by = turns_of(g, mid), {}
    for c in C:
        r = record([c])
        a = by.setdefault(g.ids[c[0]], [g.names[c[0]], 0, 0])
        a[1] += 1
        a[2] += r['rose'] == 100
    return dict(lines=dict(sorted(by.items(), key=lambda z: -z[1][1])), atOnce=record([c for c in C if c[2] == 0]), later=record([c for c in C if c[2] > 0]))


def one(kind):
    D, out = Data(), {}
    for P in bundles(kind, D):
        for b, e in zip(pool_of_averages(*P), with_bands(*P)):
            if getattr(e, 'look', None):
                continue
            g, m = b.g, b.mids
            year = np.arange(g.v.shape[1]) + g.y0
            for id, mask in masks(g.id, g).items():
                if id not in VOTE:
                    continue
                keep, g.scored = g.scored, mask
                ok = counted_trials(g, list(m.values()))
                (SA, A), (SB, B) = loss(g, m['causes']), loss(g, m['engine'])
                out[id] = dict(readings={k: three(v) for k, v in ways(A, B, SA, SB, ok, year).items()}, far=far_of(g, A, B, ok, year))
                none = ok & ~np.isfinite(b.half[..., 0])
                assert (none == (ok & ~np.isfinite(e.half[..., 0]))).all()
                out[id]['noRange'] = {str(h): int(none[:, :, k].sum()) for k, h in enumerate(H) if none[:, :, k].any()}
                out[id]['noRangeYears'] = [int(year[none.any((0, 2))].min()), int(year[none.any((0, 2))].max())] if none.any() else None
                g.scored = keep
            out[g.id].update(after=after(e), record={who: lines_behind(g, m[k]) for who, k in (('engine', 'engine'), ('average', 'causes'))})
            if g.id == 'industry':
                a, v = m['causes'], g.v[:, :, None]
                k = ~np.isnan(a) & ~np.isnan(v)
                with np.errstate(all='ignore'):
                    whole = np.where(k, np.exp(a), 0).sum(0) / np.where(k, np.exp(np.where(k, v, 0)), 0).sum(0)
                ok, S = counted_trials(g, list(m.values())), loss(g, a - np.log(whole)[None])[1]
                B = loss(g, m['engine'])[1]
                out[g.id]['whole'] = {w: three(gain_over(S, B, ok, d, L)) for w, d, L in (('near', NEAR, STRETCH), ('far', FAR, LONG_ALL), ('last', LAST, LONG_ALL))}
    return out


if __name__ == '__main__':
    t0 = time.time()
    with get_context('fork').Pool(6) as pool:
        R = {k: v for r in pool.map(one, ['state', 'tech', 'industry', 'adopt', 'wealth', 'energy'], chunksize=1) for k, v in r.items()}
    json.dump(R, open(HERE + 'more.json', 'w'), indent=0)
    f = lambda x: 'none' if x is None or x['gain'] is None else f"{x['gain']:+.1f}" + (f" ({x['low']:+.1f} to {x['high']:+.1f}, {x['stretches']})" if x['low'] is not None else f" (no range, {x['stretches']})")
    for w in R['state']['readings']:
        yes, no = ([k for k in VOTE if R[k]['readings'][w][z] is not None and s * R[k]['readings'][w][z] > 0] for z, s in (('low', 1), ('high', -1)))
        print(f'{w:<26} whole range above nought: {yes}; below: {no}; states {f(R["state"]["readings"][w])}, lands {f(R["land"]["readings"][w])}')
    for k in VOTE:
        print(f'{k:<14} far ahead: ' + '; '.join(f"{w} {f(x)}{' ' + x['line'] if x and 'line' in x else ''}" for w, x in R[k]['far'].items()) + f" | no range yet {R[k]['noRange']} {R[k]['noRangeYears']}")
    for k in VOTE:
        if 'after' in R[k]:
            a, r = R[k]['after'], R[k]['record']['engine']
            print(f"{k:<14} after the lowest point: {a['turning']} | all others {a['others']} | at once {r['atOnce']} | later {r['later']} | lines {[(i, *v[1:]) for i, v in list(r['lines'].items())[:9]]}")
    print('shares stretched to the whole', {w: f(x) for w, x in R['industry']['whole'].items()}, round(time.time() - t0), 's')
