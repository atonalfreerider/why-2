"""On how many lines does the gain of `replace` in homes rest? The lines that gain most are taken out one after the other (picked after the fact, so this is the hardest way to ask)."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials import *

if __name__ == '__main__':
    c = Ctx()
    G0, G1 = tables(c, 'adopt'), put(c, ['replace'], 'adopt')
    R0, R1, only = Run(G0[0]), Run(G1[0]), Run(G0[0], only=[0]).mid[0]
    g = G1[0]
    sim = rivals(G0[0], [])[0]
    ok = counted_trials(g, [R0.mid[0], R1.mid[0], only, *sim.values()])
    A, B = loss(g, R1.mid[0])[1], loss(g, R0.mid[0])[1]
    own = own_rows(g, [g.X[..., -1]])
    k = ok & own
    near = [H.index(h) for h in NEAR]
    left, out, gone = k.copy(), [], []
    print('all', gain_over(A, B, left, NEAR, 15))
    better = sum(np.where(k[i], A[i], 0)[:, near].sum() < np.where(k[i], B[i], 0)[:, near].sum() for i in np.flatnonzero(k[:, :, near].any((1, 2))))
    print('lines with a smaller sum of misses', int(better), 'of', int(k[:, :, near].any((1, 2)).sum()))
    for _ in range(8):
        best = None
        for i in np.flatnonzero(left[:, :, near].any((1, 2))):
            m = left.copy()
            m[i] = False
            q = gain_over(A, B, m, NEAR, 15)
            if best is None or q['gain'] < best[0]['gain']:
                best = (q, i, m)
        left = best[2]
        gone.append(g.ids[best[1]][6:])
        out.append(dict(without=list(gone), **{a: best[0][a] for a in ('gain', 'low', 'high')}))
        print(gone, {a: (None if best[0][a] is None else round(float(best[0][a]), 2)) for a in ('gain', 'low', 'high')})
    json.dump(dict(better=int(better), of=int(k[:, :, near].any((1, 2)).sum()), steps=out), open(HERE + 'trials/lean.json', 'w'), indent=1)
