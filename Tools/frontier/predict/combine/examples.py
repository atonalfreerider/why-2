"""The ten examples, asked again of the average and set beside the two engines and what happened. Worked out whatever came out of the test (../COMBINE-PLAN.md).
The questions, the first engine's and the second engine's answers are those of the second round (LAWS/examples.json), untouched. New per example:
  average      the same sentence with the average's own number and its own range (null for the two shocks: the average is for lines, a shock is a fall)
  hitAverage   inside = in its wide range (80 of 100); near = outside, but by no more than half the way from the middle to that edge; miss = farther out. The same ruler as before.
  sideBySide   the bare numbers: engine, nothing changes, last pace, half the last pace, average with its range, truth
  closer       who came closer to the truth, the average or the engine
Run after average.py: python3 examples.py        writes examples.json"""
import importlib.util
import json
import math
import re
from place import HERE, LAWS
from export import cast_row                               # the digits of the app's file

H = [1, 2, 3, 5, 7, 10, 15, 20, 25]
_ = importlib.util.spec_from_file_location('laws_examples', LAWS + 'examples.py')
OLD = importlib.util.module_from_spec(_)
_.loader.exec_module(OLD)                                 # the same ruler and the same way to write a number
DEC = {'richest-1980': 1, 'internet-1995': 2, 'landline-2000': 1}
three = lambda x: float(f'{x:.3g}')


def load(f):
    with open(f, encoding='utf-8') as x:
        return json.load(x)


def make():
    import numpy as np
    P, A, R, T = load(LAWS + 'predict.json'), load(HERE + 'average.json')['casts'], load(LAWS + 'results.json'), np.load(HERE + 'tables.npz')
    S, G = {s['id']: s for s in P['series']}, {g['id']: g for g in P['groups']}
    out = []
    for e in load(LAWS + 'examples.json'):
        o = dict(e, average=None, hitAverage=None, sideBySide=None, closer=None)
        out.append(o)
        if e['series'][0] not in S:
            continue
        s = S[e['series'][0]]
        gid = s['group']
        line = s['id'] if gid in ('tech', 'adopt', 'energy') else s['id'].split('.', 1)[1]
        k = H.index(e['until'] - e['year'])
        pick = lambda C: next(q for c in C if c['id'] == line for q in c['casts'] if q['start'] == e['year'])
        eng, avg = pick(next(g['casts'] for g in R['groups'] if g['judge']['id'] == gid)), pick(A[gid])
        shown = lambda q: [cast_row(q, gid)[f][k] for f in ('mid', 'lo80', 'hi80')]
        mine = next(c for c in s['casts'] if c['from'] == e['year'])
        old, new = shown(eng), shown(avg)
        assert old == [mine[f][k] for f in ('mid', 'lo80', 'hi80')] and None not in new, e['id']
        homes = G[gid]['missUnit'] == 'points'
        truth = s['points'][1 + e['until'] - s['points'][0]]
        n = lambda x: OLD.n(x, DEC.get(e['id']))
        text = e['engine2']
        a, ranged = n(old[0]), f'(range {n(old[1])} to {n(old[2])})'
        assert a in text and text.count(ranged) == 1, (e['id'], text)
        text = text.replace(ranged, f'(range {n(new[1])} to {n(new[2])})')
        i = text.index(a)
        text = text[:i] + n(new[0]) + text[i + len(a):]
        if e['id'] == 'soviet-1960':                          # the old sentence says "well below America": true for the engine (69% of it), not for the average
            of = lambda i: next(q for c in A['total'] if c['id'] == i for q in c['casts'] if q['start'] == 1960)['mid'][k]
            part = 100 * of('SUN') / of('USA')
            assert 75 <= part < 95 and text.count('well below America') == 1
            text = text.replace('well below America', f'{part:.0f}% of the American one')
        o['average'] = text
        o['hitAverage'] = OLD.ruler(truth, *new, homes)
        size = (lambda x: abs(x - truth)) if homes else (lambda x: abs(math.log(x / truth)))
        o['closer'] = 'average' if size(new[0]) < size(old[0]) else 'engine'
        o['sideBySide'] = dict(today=three(avg['base']), engine=old[0], engineRange=old[1:], average=new[0], averageRange=new[1:], truth=truth, **simple(T, gid, line, e['year'], k, avg['base']))
    return out


def simple(T, gid, line, year, k, base):
    """the three simple rules, from the table that average.py wrote: average x 4 - engine = the three together; still and the pace follow"""
    i, t = list(T[f'{gid}/ids']).index(line), year - int(T[f'{gid}/y0'])
    odds = lambda b: math.log(min(99.5, max(0.5, b)) / (100 - min(99.5, max(0.5, b))))
    v = odds(base) if gid == 'adopt' else math.log(base)
    move = (4 * T[f'{gid}/average'][i, t, k] - T[f'{gid}/engine'][i, t, k] - 3 * v) / 1.5                # v + (v + p h) + (v + p h / 2) = 3 v + 1.5 p h
    back = (lambda z: 100 / (1 + math.exp(-z))) if gid == 'adopt' else math.exp
    return dict(still=three(back(v)), lastPace=three(back(v + move)), halfPace=three(back(v + move / 2)))


if __name__ == '__main__':
    X = make()
    with open(HERE + 'examples.json', 'w', encoding='utf-8') as f:
        json.dump(X, f, indent=1, ensure_ascii=False)
    for e in X:
        print(e['id'], '|', e['hit'], '|', e['hit2'], '|', e['hitAverage'], '|', e['closer'])
        print('   engine: ', e['engine2'])
        print('   average:', e['average'])
        print('   truth:  ', e['happened'])
        print('   ', e['sideBySide'])
