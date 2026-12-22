"""On how many lines does a law rest that `may be true`? The two lines that gain most (picked after the fact, so this is the hardest way to ask) are taken out of the learning and out of the count. Asked by a critic (LAWS.md, log, 02:44).
Run after trials.py main: python3 trials_two.py        writes trials/two.json"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials import *


def without(g, names):
    keep = np.array([i not in names for i in g.ids])
    q = Group.__new__(Group)
    q.__dict__.update(g.__dict__)
    for k, x in g.__dict__.items():
        if isinstance(x, np.ndarray) and x.shape[:1] == (len(g.ids),) and k not in ('zero', 'lead', 'voice'):
            setattr(q, k, x[keep])
    q.ids, q.names, q.units = ([a for a, z in zip(x, keep) if z] for x in (g.ids, g.names, g.units))
    return q


def rest(c, law, gid, names):
    G0, G1 = ([without(g, names) for g in G] for G in (tables(c, gid), put(c, [law], gid)))
    q = 1 if gid == 'land' else 0
    R0, R1 = Run(G0[0], guests=G0[1:]), Run(G1[0], guests=G1[1:])
    only = Run(G0[0], guests=G0[1:], only=[0]).mid[q]
    g, k0 = G1[q], len(G0[0].causes)
    ok = counted_trials(g, [R0.mid[q], R1.mid[q], only, *rivals(G0[0], G0[1:])[q].values()]) & own_rows(g, [g.X[..., j] for j in range(k0, g.X.shape[-1])])
    return gain_over(loss(g, R1.mid[q])[1], loss(g, R0.mid[q])[1], ok, NEAR, 15)


if __name__ == '__main__':
    c, M, out = Ctx(), {(r['laws'][0], r['group']): r for r in json.load(open(HERE + 'trials/main.json'))}, {}
    for law, gid in (('erode', 'state'), ('erode', 'land'), ('learn', 'energy'), ('replace', 'energy'), ('replace', 'adopt')):
        per = M[law, gid]['per_line']
        two = sorted(per, key=lambda k: per[k][0] - per[k][1])[:2]
        a, b = rest(c, law, gid, []), rest(c, law, gid, two)
        assert abs(a['gain'] - M[law, gid]['own']['near']['gain']) < 1e-6
        out[f'{law}, {gid}'] = dict(all=a, two=two, without=b)
        print(law, gid, two, {n: f"{q['gain']:+.2f} ({q['low']:+.2f} to {q['high']:+.2f})" for n, q in (('all', a), ('without', b))})
    json.dump(out, open(HERE + 'trials/two.json', 'w'), indent=1)
