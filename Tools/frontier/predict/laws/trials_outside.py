"""The swap law in places from which nothing was learned: phones and electricity in all other countries."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials import *


def panel(D, kind):
    S = Swaps(D)
    y0, y1 = (1960, 2025) if kind == 'phones' else (1985, 2025)
    ids, names, V, X = [], [], [], []
    for c, land in D.law[kind]['lands'].items():
        ways = dict(fixed=land['fixed'], mobile=land['mobile']) if kind == 'phones' else land['ways']
        R = D.table(list(ways.values()), y0, y1)
        if kind == 'phones':
            here = np.logical_or.accumulate(np.nan_to_num(R[0]) >= 5)
            R[:, ~here] = nan
        j = Job(c, c, list(ways), R, y0, kind != 'phones')
        f = promise(j, S.k, S.Y0)
        with np.errstate(all='ignore'):
            x = (np.log(f) - np.log(j.F)[:, :, None]) / np.array(H)
            v = np.log(np.where(R >= (0.1 if kind == 'phones' else 0.5), R, nan))
        for a, w in enumerate(ways):
            if np.isfinite(x[a]).any() and np.isfinite(v[a]).sum() >= 5:
                ids.append(f'{c}.{w}')
                names.append(f"{land['name']}: {w}")
                V.append(v[a])
                X.append(x[a])
    V, X = np.array(V), np.array(X)
    own = pace(V, 5, 2, 8) if kind == 'phones' else pace(V)
    mk = lambda: Group(kind, kind, '', y0, ids, names, V, [C('own', '', ''), C('full', '', '')], stack(own, V), 'usual', own=own)
    return mk, X


if __name__ == '__main__':
    D, out = Data(), {}
    for kind in ('phones', 'electricity'):
        mk, X = panel(D, kind)
        g0, g1 = mk(), add(mk(), [RIVAL], [X])
        r0, r1 = Run(g0).mid[0], Run(g1).mid[0]
        alone = g0.v[:, :, None] + X * np.array(H)
        sim = rivals(g0, [])[0]
        ok = counted_trials(g0, [r0, r1, *sim.values()]) & own_rows(g1, [X])
        M = {k: loss(g0, m)[1] for k, m in dict(new=r1, first=r0, law=alone, **sim).items()}
        ways = np.array([i.split('.')[1] for i in g0.ids])
        falling = np.repeat((X[:, :, [H.index(5)]] < 0), len(H), 2)
        sets = {'all': ok}
        if kind == 'phones':
            sets |= {'fixed': ok & (ways == 'fixed')[:, None, None], 'fixed, promised to fall': ok & (ways == 'fixed')[:, None, None] & falling, 'mobile': ok & (ways == 'mobile')[:, None, None]}
        else:
            sets |= {'promised to fall': ok & falling, 'promised to rise': ok & ~falling}
        out[kind] = dict(lines=len(g0.ids), places=len({i.split('.')[0] for i in g0.ids}))
        for nm, k in sets.items():
            o = {}
            for d, L in (([1, 2, 3, 5], 7.5), (NEAR, 15)):
                o[f'1 to {d[-1]}'] = dict(with_rival=gain_over(M['new'], M['first'], k, d, L), law_against_first=gain_over(M['law'], M['first'], k, d, L), law_against_pace=gain_over(M['law'], M['trend'], k, d, L), law_against_half=gain_over(M['law'], M['half'], k, d, L),
                                          new_against_half=gain_over(M['new'], M['half'], k, d, L), new_against_pace=gain_over(M['new'], M['trend'], k, d, L))
            out[kind][nm] = o
            t = out[kind][nm]['1 to 5']
            f = lambda q: f"{q['gain']:+.1f}" + (f" ({q['low']:+.1f} to {q['high']:+.1f})" if q['low'] is not None else '')
            print(kind, nm, 'trials', t['with_rival']['trials'], 'years', t['with_rival']['years'], '| 1-5:', {a: f(b) for a, b in t.items()}, '| 1-10:', {a: f(b) for a, b in out[kind][nm]['1 to 10'].items()})
            print('     middle miss % at 5 and 10 years', {a: [round(100 * float(np.expm1(np.median(m[:, :, H.index(h)][k[:, :, H.index(h)]]))), 1) if k[:, :, H.index(h)].any() else None for h in (5, 10)] for a, m in M.items()})
    json.dump(out, open(HERE + 'trials/outside.json', 'w'), indent=0)
