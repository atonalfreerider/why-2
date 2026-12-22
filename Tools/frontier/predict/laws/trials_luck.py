"""How often would a number that means nothing pass the questions of LAWS.md, 1.5? The copies of every law (its numbers dealt out to the wrong lines or years) are asked questions 1, 2, 3 and 5 as if each were a law.
And: with what chance does at least one of so many meaningless laws pass?"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials import *


def ask(a):
    laws, gid, seeds = a
    c = Ctx()
    q = 1 if gid == 'land' else 0
    G0 = tables(c, gid)
    R0 = Run(G0[0], guests=G0[1:], first=FIRST_SCORED)
    only = Run(G0[0], guests=G0[1:], only=[0], first=FIRST_SCORED).mid[q]
    simple = rivals(G0[0], G0[1:])[q]
    real = put(c, laws, gid)[q]
    k0 = len(G0[0].causes)
    own = own_rows(real, [real.X[..., j] for j in range(k0, real.X.shape[-1])])
    out = []
    for s in seeds:
        G = put(c, laws, gid, deal=wrong(s))
        new = Run(G[0], guests=G[1:], first=FIRST_SCORED).mid[q]
        ok = counted_trials(G0[q], [R0.mid[q], new, only, *simple.values()])
        A, B = loss(G0[q], new)[1], loss(G0[q], R0.mid[q])[1]
        n, f, w = gain_over(A, B, ok & own, NEAR, 15), gain_over(A, B, ok & own, FAR, LONG_ALL), gain_over(A, B, ok, FAR, LONG_ALL)
        one, two, three = n['low'] is not None and n['low'] > 0, f['gain'] > 0, w['gain'] >= 0
        five = False
        if one and two and three:
            lines = {G0[q].ids[i]: [i] for i in np.flatnonzero((ok & own).any((1, 2)))}
            five = leave_out(G0[q], A, B, ok & own, lines)[0] > 0
        out.append((bool(one), bool(one and two and three and five), n['gain']))
    return laws[0], gid, out


if __name__ == '__main__':
    todo = [([l], g, list(range(a, a + 11))) for l, g in MAIN for a in range(0, 99, 11)]
    with get_context('spawn').Pool(WORKERS) as pool:
        got = pool.map(ask, todo, chunksize=1)
    R = {}
    for l, g, o in got:
        R.setdefault(f'{l}, {g}', []).extend(o)
    main = {(r['laws'][0], r['group']): r for r in json.load(open(HERE + 'trials/main.json'))}
    out, none = {}, 1.0
    for k, o in R.items():
        o = [(a, b, float(x)) for a, b, x in o]
        best = sorted((x for *_, x in o), reverse=True)[4]                      # question 4: better than all but four of the other copies
        four = sum(b and x > best for _, b, x in o)
        out[k] = dict(copies=len(o), range_above_nought=sum(a for a, _, _ in o), pass_1_2_3_5=sum(b for _, b, _ in o), pass_all=four)
        none *= 1 - four / len(o)
        print(k, out[k])
    out['at least one of the ten passes by luck, %'] = 100 * (1 - none)
    print(out['at least one of the ten passes by luck, %'])
    json.dump(out, open(HERE + 'trials/luck.json', 'w'), indent=1)
