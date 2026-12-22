"""Homes far ahead step by step: a repair, not a law. Judged on the whole group against the first engine and against the engine with the rival."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials import *
from laws import homes_in_steps

if __name__ == '__main__':
    c = Ctx()
    f = lambda q: 'none' if q['gain'] is None else f"{q['gain']:+.1f}" + (f" ({q['low']:+.1f} to {q['high']:+.1f}, {q['stretches']} stretches)" if q['low'] is not None else ' (no range)')
    LAST = [15, 20, 25]
    out = []
    for name, laws, against in (('steps against the first engine', [], []), ('steps and rival against the first engine', ['replace'], []), ('steps and rival against rival', ['replace'], ['replace'])):
        make = lambda l: put(c, l, 'adopt', 'here')[0] if l else tables(c, 'adopt')[0]      # the law in the form that the engine uses
        g0, g1 = make(against), homes_in_steps(make(laws))
        R0, R1 = Run(g0), Run(g1)
        only = Run(tables(c, 'adopt')[0], only=[0]).mid[0]
        sim = rivals(g0, [])[0]
        ok = counted_trials(g0, [R0.mid[0], R1.mid[0], only, *sim.values()])
        M = {k: loss(g0, m) for k, m in dict(new=R1.mid[0], first=R0.mid[0], **sim).items()}
        A, B = M['new'][1], M['first'][1]
        E_ = by_ended(g0, A, B, ok)
        worst = min((gain_over(A, B, ok & (np.arange(len(g0.ids)) != i)[:, None, None], LAST, LONG_ALL)['gain'], g0.ids[i]) for i in np.flatnonzero(ok.any((1, 2))))
        far = [H.index(h) for h in LAST]
        some = np.flatnonzero(ok[:, :, far].any((1, 2)))
        fewer = [int(i) for i in some if np.where(ok[i], A[i], 0)[:, far].sum() < np.where(ok[i], B[i], 0)[:, far].sum()]
        half = gain_over(A, M['half'][1], ok, LAST, LONG_ALL)
        most = sorted((int(i) for i in some), key=lambda i: np.where(ok[i], A[i] - B[i], 0)[:, far].sum())[:3]                       # the three that gain most, picked after the fact
        lean = dict(without=[g0.ids[i].split('.')[1] for i in most], **gain_over(A, B, ok & ~np.isin(np.arange(len(g0.ids)), most)[:, None, None], LAST, LONG_ALL))
        r = dict(name=name, things=len(some), things_at=[int(ok[:, :, k].any(1).sum()) for k in far], better=len(fewer), against_half=half, lean=lean, near=gain_over(A, B, ok, NEAR, 15), far=gain_over(A, B, ok, FAR, LONG_ALL), long=gain_over(A, B, ok, LAST, LONG_ALL), picked=gain_over(E_, B, ok, LAST, LONG_ALL), worst=worst, by=by_distance(g0, M, ok))
        print(name, '| 1-10', f(r['near']), '| 1-25', f(r['far']), '| 15-25', f(r['long']), '| picked by ended 15-25', f(r['picked']), '| without one line', worst, '| things', r['things'], r['things_at'], 'better', r['better'], '| against half the last pace', f(half), '| without the best three', lean['without'], f(lean))
        for h, q in r['by'].items():
            if int(h) >= 10:
                print('   ', h, {k: (round(v, 2) if isinstance(v, float) else v) for k, v in q.items()})
        t = 2025 - g0.y0
        P = lambda m: np.round(100 / (1 + np.exp(-m)), 1)
        for n in ('landline', 'pay_tv', 'mobile', 'tv', 'radio', 'dvd', 'chatgpt', 'aircon'):
            i = [k for k, x in enumerate(g0.ids) if x == 'adopt.' + n]
            if i:
                print('     today', n, 'before', P(R0.mid[0][i[0], t]), 'steps', P(R1.mid[0][i[0], t]))
        out.append(r)
    json.dump(out, open(HERE + 'trials/steps.json', 'w'), indent=0)
