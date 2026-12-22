"""Repair, not a law: a cause that has too few cases far ahead keeps the weight of the farthest nearer distance. Whole groups, against the first engine."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials import *


def one(a):
    gid, laws = a
    c = Ctx()
    D = c.D
    if gid in ('people', 'land_people'):
        s, p, zs, zp = states(D)
        G0, G1 = [p, zp], [q for q in (states(D)[1], states(D)[3])]
    elif gid == 'wealth':
        G0, G1 = [wealth(D)], [wealth(D)]
    else:
        G0, G1 = tables(c, gid), put(c, laws, gid) if laws else tables(c, gid)
    q = 1 if gid in ('land', 'land_people') else 0
    for g in G1:
        g.voice[:] = True
    R0, R1 = Run(G0[0], guests=G0[1:]), Run(G1[0], guests=G1[1:])
    only = Run(G0[0], guests=G0[1:], only=[0]).mid[q]
    sim = rivals(G0[0], G0[1:])[q]
    g = G0[q]
    ok = counted_trials(g, [R0.mid[q], R1.mid[q], only, *sim.values()])
    M = {k: loss(g, m) for k, m in dict(new=R1.mid[q], first=R0.mid[q], **sim).items()}
    A, B = M['new'][1], M['first'][1]
    E_ = by_ended(g, A, B, ok)
    lines = {g.ids[i]: [i] for i in np.flatnonzero(ok.any((1, 2)))}
    return dict(group=gid, laws=laws, near=gain_over(A, B, ok, NEAR, 15), far=gain_over(A, B, ok, FAR, LONG_ALL), long=gain_over(A, B, ok, [15, 20, 25], LONG_ALL), by=by_distance(g, M, ok), picked=gain_over(E_, B, ok, FAR, LONG_ALL),
                without=min((gain_over(A, B, ok & (np.arange(len(g.ids)) != i[0])[:, None, None], FAR, LONG_ALL)['gain'], n) for n, i in lines.items()))


if __name__ == '__main__':
    todo = [(g, []) for g in ('adopt', 'energy', 'tech', 'state', 'land', 'people', 'land_people', 'industry', 'wealth')] + [('adopt', ['replace'])]
    with get_context('spawn').Pool(WORKERS) as pool:
        out = pool.map(one, todo, chunksize=1)
    f = lambda q: 'none' if q['gain'] is None else f"{q['gain']:+.1f}" + (f" ({q['low']:+.1f} to {q['high']:+.1f})" if q['low'] is not None else ' (no range)')
    for r in out:
        print(r['group'], r['laws'], '| 1-10', f(r['near']), '| 1-25', f(r['far']), '| 15-25', f(r['long']), '| picked by ended', f(r['picked']), '| worst without one line', r['without'])
        print('     by distance:', {h: f"{q['miss_new']:.1f}/{q['miss_first']:.1f}/{q['miss_half']:.1f} {q['against_first'][0]:+.1f}" for h, q in r['by'].items()})
    json.dump(out, open(HERE + 'trials/all_voices.json', 'w'), indent=0)
