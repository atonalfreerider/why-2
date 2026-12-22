"""Tests. Run last: python3 check.py
1 the plan and my readings of it were not touched after the first score
2 the engine beside the average is the one of the second round: its scores are those of LAWS/results.json, and there is no copy of it here
3 the decision follows from the numbers by the words of the plan (worked out again here)
4 the proof that nobody peeked belongs to these very files, and holds for the average, the marks and every forecast handed over
5 the second and the third program agreed
6 the file for the app is that of the second round plus marks and two texts; the marks stand where the points in the file say so
7 the records behind the marks, counted again from the raw files
8 the causes add up to the change, in the file and in the average, from an older number, too; the ten examples say what the files say
9 the documents"""
import hashlib
import json
import math
import os
import re
from place import HERE, LAWS

H = [1, 2, 3, 5, 7, 10, 15, 20, 25]
TEN = H.index(10)
SEEN, LONG = '125ba895173e25ee772cfaaa0250e2a4bc2f398dfb4be4ebc4dd78c618853208', 7291       # the first 7,291 bytes of COMBINE.md: all that stood there at 02:07, before the first score
PLAN = '9c538b3fa12a81bfa1af3b9e27b198078dbb6f2dc34aea57e690b20390181915'                    # COMBINE-PLAN.md


def raw(f):
    with open(f if f.startswith('/') else HERE + f, 'rb') as x:
        return x.read()


sha = lambda f: hashlib.sha256(raw(f)).hexdigest()
load = lambda f: json.loads(raw(f))
WHERE = {'results.json': LAWS + 'results.json', 'average.json': 'average.json', 'turning.json': 'turning.json', 'predict.json': 'predict.json'}


def plan():
    assert sha('../COMBINE-PLAN.md') == PLAN and PLAN in raw('../COMBINE-PLAN.sha256').decode()
    assert hashlib.sha256(raw('COMBINE.md')[:LONG]).hexdigest() == SEEN, 'the plan or its readings were changed after the first score'
    return 'the plan is as it was, and so are the readings of it written down before the first score'


def engine(A, R):
    assert not [f for f in ('engine.py', 'laws.py', 'says.py', 'trials.py', 'backtest.py', 'export.py', 'results.json') if os.path.exists(HERE + f)], 'a copy of the engine lies here'
    k = 0
    J = {g['judge']['id']: g['judge'] for g in R['groups']} | {g['id']: g for g in R['looks']}
    for id, q in A['questions'].items():
        for h, x in q.get('by', {}).items():
            s = J[id]['scores'][h]
            assert s['trials'] == x['trials'] and all(abs(a - b) < 1e-9 for a, b in ((s['miss_causes'], x['middle']['engine']), (s['mean_causes'], x['mean']['engine']), (s['miss_still'], x['middle']['still']), (s['miss_half'], x['middle']['half']))), (id, h)
            assert (s['inside80'] is None) == (x['inside80_engine'] is None) and abs((s['inside80'] or 0) - (x['inside80_engine'] or 0)) < 1e-9
            k += 1
    return f'the engine beside the average has the scores of the second round at all {k} places, and no copy of it lies here'


def decision(A):
    """the words of the plan, from the numbers"""
    Q = A['questions']
    vote = ['people', 'state', 'total', 'land_people', 'land', 'land_total', 'industry', 'industry_size', 'tech', 'adopt', 'energy', 'wealth', 'billionaires']
    yes = []
    for k in vote:
        q = Q[k]
        a = [q['near']['low'] is not None and q['near']['low'] > 0, q['far']['gain'] > 0, q['without']['near'][0] > 0 and q['without']['far'][0] > 0, q['picked']['near']['gain'] > 0 and q['picked']['far']['gain'] > 0, q['last']['gain'] >= 0]
        assert a == list(q['answers'].values()) and all(a) == q['passes'], k
        assert q['missing'] == 0 or q['missing'] is None
        if all(a):
            yes.append(k)
    everywhere = 3 * len(yes) >= 2 * len(vote)
    who = {k: ('engine' if min(Q[k]['near']['gain'], Q[k]['far']['gain']) < -2 else 'average') if everywhere else ('average' if k in yes else 'engine') for k in vote}
    assert who == A['decision']['who'] and yes == A['decision']['passed'] and set(who.values()) == {'engine'}
    return f'by the words of the plan the average passes in {len(yes)} of {len(vote)} groups (9 are needed): the engine speaks everywhere'


def peeking(P):
    N, O = load('no_peek.json'), load(LAWS + 'no_peek.json')
    assert N['files'] == {f: sha(at) for f, at in WHERE.items()}, 'run test_no_peek.py again'
    assert O['files'] == {f: sha(LAWS + f) for f in O['files']}, 'the proof of the second round belongs to other files'
    froms = {c['from'] for s in P['series'] for c in s['casts']}
    assert froms <= {q['year'] for q in N['years']} and all(q['last'] <= q['year'] and q['average'] > 1e5 for q in N['years'])
    assert N['castsProven'] == N['castsShown'] == sum(len(s['casts']) for s in P['series'])
    assert sum(q.get('planted average', 0) > 0 and q['planted ranges'] > 0 for q in N['years']) == 5 and sum(q['leakedMarks'] > 0 for q in N['years']) >= 5
    assert N['years'][-1]['marks'] == N['marksShown'] == sum('turns' in c for s in P['series'] for c in s['casts'])
    return (f"no peeking: {sum(q['numbers'] for q in N['years']):,} numbers the same, {sum(q['average'] for q in N['years']):,} of the average; all {N['castsProven']:,} forecasts and {N['marksShown']} marks of the file are among them; "
            f"all three planted leaks were found")


def others():
    S, T = load('second.json'), load('recount.json')
    assert S['averages'] >= 200 and S['ranges'] >= 200 and max(S['averageGap'], S['rangeGap']) < 1e-9 and T['groups'] == 13 and T['largestGap'] < 1e-6 and S['filledIn'] == T['filledIn'] == 43
    assert all(os.path.getmtime(HERE + f) >= os.path.getmtime(HERE + 'tables.npz') for f in ('second.json', 'recount.json')), 'run second.py and recount.py again'
    return f"counted again by two other programs: {S['averages']:,} averages and {S['ranges']:,} ranges; {T['averages']:,} averages, {T['trials']:,} scored forecasts and the five questions of all 13 groups"


def line_of(s):
    g = 'wealth' if s['group'] == 'billionaires' else s['group']
    return g, s['id'] if g in ('tech', 'adopt', 'energy') else s['id'].split('.', 1)[1]


def file(P, T):
    from hand_over import back
    old = raw(LAWS + 'predict.json').decode()
    assert back(P, old) == old and raw('predict.json').decode() == json.dumps(P, ensure_ascii=False, separators=(',', ':'))
    G = {g['id']: g for g in P['groups']}
    turns = {(m['group'], m['id'], m['start']): m for m in T['turns'] if m['who'] == 'engine'}
    n, close, here = 0, 0, 0
    for s in P['series']:
        homes = G[s['group']]['missUnit'] == 'points'
        y0, v = s['points'][0], s['points'][1:]
        at = lambda y: v[y - y0] if 0 <= y - y0 < len(v) else None
        g, line = line_of(s)
        for c in s['casts']:
            m = turns.get((g, line, c['from']))
            assert c.get('turns', True) is True and ('turns' in c) == bool(m and m['mark']), (s['id'], c['from'])
            n += 'turns' in c
            if m:                                                 # the mark follows from the record of the starting year
                r = T['groups'][g]['engine']['then'][str(c['from'])]
                assert (m['ended'], m['rose']) == (r['forecasts'], r['rose']) and m['mark'] == (g == 'adopt' or r['forecasts'] < 10 or 3 * r['rose'] < 200), (s['id'], c['from'])
            if g == 'tech' or homes:                              # some of these count downwards, and a record is carried on; and homes are checked in the second round (their numbers after the lowest point are left out)
                continue
            y = c.get('known', c['from'])
            d = next((d for d in sorted(range(5, 16), key=lambda d: (abs(d - 10), -d)) if at(y - d) is not None), None)
            if d is None or at(y) is None:
                assert not m, (s['id'], y)
                continue
            way = [at(y), *c['mid']]
            low = way.index(min(way))
            up = 100 * (max(way[low:]) / way[low] - 1)
            if bool(m) != (at(y) < at(y - d) and up >= 1):         # only rounding may tell them apart
                assert abs(up - 1) < 1.1 or abs(at(y) / at(y - d) - 1) < 0.004, (s['id'], c['from'], way, at(y - d))
                close += 1
            here += 1
    for w in ('turns', 'known'):
        x = P['words'][w]
        assert not re.search('[\u2013\u2014]', x) and x.endswith('.') and 'Homes only' not in x
    for g, what in (('adopt', 'things in homes'), ('industry', 'shares of industries')):          # ../app/finish.py reads these two numbers out of the text
        assert int(re.search(r'(\d+) of 100 for ' + what, P['words']['turns']).group(1)) == round(T['groups'][g]['engine']['past']['rose']), g
    new = n - sum('turns' in c for s in json.loads(old)['series'] for c in s['casts'])
    return f'predict.json is the file of the second round plus {new} marks and two texts, to the last byte; for {here:,} forecasts the points in the file say the same about turning round ({close} on the edge differ by rounding); {len(raw("predict.json")):,} bytes'


def records(T):
    """the turns of the past and how many came true by each starting year, counted with plain loops from the raw files (the engine's forecasts from tables.npz)"""
    import recount as K
    n = 0
    for g in ('state', 'land', 'industry', 'industry_size', 'tech', 'adopt', 'energy'):
        ids, y0, E, homes = [str(i) for i in K.T[g + '/ids']], int(K.T[g + '/y0']), K.T[g + '/engine'], g == 'adopt'
        real, got = (K.pct if homes else math.exp), []
        for r, i in enumerate(ids):
            if g == 'tech' and i not in K.shown:
                continue
            d, known = K.G[g][i], K.KNOWN[g][i]
            for y in d:
                p = K.pace(d, y, 5 if homes else 10)
                if y < 1950 or p is None or p >= 0 or (known[y] > y and g != 'tech'):
                    continue
                way = [real(x) for x in (d[y], *E[r, y - y0])]
                if any(x != x for x in way):
                    continue
                low = way.index(min(way))
                if (max(way[low:]) - way[low] if homes else 100 * (max(way[low:]) / way[low] - 1)) < 1 - 1e-12:
                    continue
                a = y + ([0] + H)[low]
                if a in d and known[a] < 9999:
                    ends = [(max(known[a], known[y + h]), h, real(d[y + h]) > real(d[a])) for h in H if y + h > a and y + h in d and known[y + h] < 9999]
                    got += [ends] if ends else []
        for Y, r in T['groups'][g]['engine']['then'].items():
            true = [max(e for e in ((h, up) for k, h, up in ends if k <= int(Y)))[1] for ends in got if any(k <= int(Y) for k, _, _ in ends)]
            assert len(true) == r['forecasts'] and (not true or abs(100 * sum(true) / len(true) - r['rose']) < 1e-9), (g, Y, len(true), r)
            n += 1
    return f'counted again from the raw files: the turns that had ended, and how many had come true, for 7 groups in 16 starting years each ({n} records)'


def parts_and_examples(A, P):
    n = older = 0
    for g, C in A['casts'].items():
        for c in C:
            for q in c['casts']:
                m = q['mid'][TEN]
                want = m - q['base'] if g == 'adopt' else 100 * (m / q['base'] - 1)
                assert abs(sum(q['why']) - want) < 1e-6 * max(1, abs(want)), (g, c['id'], q['start'], sum(q['why']), want)
                n, older = n + 1, older + (q['known'] != q['start'])
                assert all(a <= b <= m <= d <= e for a, b, m, d, e in zip(q['lo80'], q['lo50'], q['mid'], q['hi50'], q['hi80'])), (g, c['id'], q['start'])
    G, k, late, gap = {g['id']: g for g in P['groups']}, 0, 0, 0.0
    for s in P['series']:
        homes = G[s['group']]['missUnit'] == 'points'
        for c in s['casts']:
            m, now = c['mid'][TEN], s['points'][1 + c.get('known', c['from']) - s['points'][0]]
            if m is None:
                assert set(c['why']) == {None}
                continue
            want = m - now if homes else 100 * (m / now - 1)
            assert abs(sum(c['why']) - want) <= max(1.2, 0.1 * abs(want)), (s['id'], c['from'], c['why'], want)
            k, late = k + 1, late + ('known' in c)
            gap = max(gap, abs(sum(c['why']) - want)) if abs(want) < 20 else gap
    E, O = load('examples.json'), load(LAWS + 'examples.json')
    assert len(E) == 10 and [{x: e[x] for x in o} for e, o in zip(E, O)] == O and P['examples'] == O
    S = {s['id']: s for s in P['series']}
    for e in E:
        if e['sideBySide'] is None:
            assert e['average'] is None and e['series'][0] not in S
            continue
        s, x = S[e['series'][0]], e['sideBySide']
        i = H.index(e['until'] - e['year'])
        c = next(c for c in s['casts'] if c['from'] == e['year'])
        assert x['engine'] == c['mid'][i] and x['truth'] == s['points'][1 + e['until'] - s['points'][0]] and x['engineRange'] == [c['lo80'][i], c['hi80'][i]]
        z = (lambda p: math.log(min(99.5, max(.5, p)) / (100 - min(99.5, max(.5, p))))) if s['group'] == 'adopt' else math.log
        assert abs((z(x['engine']) + z(x['still']) + z(x['lastPace']) + z(x['halfPace'])) / 4 - z(x['average'])) < 0.02, e['id']            # one quarter each, from the three digits shown
        assert (e['hitAverage'] == 'inside') == (x['averageRange'][0] <= x['truth'] <= x['averageRange'][1])
    casts = {(g, c['id']): c['casts'] for g, C in A['casts'].items() for c in C}
    of = lambda i, y, h: next(q for q in casts['total', i] if q['start'] == y)['mid'][H.index(h)]
    part = 100 * of('SUN', 1960, 25) / of('USA', 1960, 25)
    assert f'{part:.0f}% of the American one' in E[0]['average'] and 'well below' not in E[0]['average']
    return (f'the causes add up to the change: in all {n:,} averages ({older} of them from an older number) to the last digit, in all {k:,} forecasts of the file that have causes ({late} from an older number) up to rounding '
            f'(changes below 20%: at most {gap:.1f} points off); the ten examples say what the files say')


def documents():
    c, p = raw('COMBINE.md').decode(), raw('PREDICTION.md').decode()
    for t in (c[c.index('# Part 2'):], p):
        assert not re.search('[\u2013\u2014]', t), 'a dash'
    assert all(c.count(f'\n# Part {k}. ') == 1 for k in range(1, 6))
    log = c[c.index('# Part 2'):c.index('\n# Part 3.')]
    at = [int(a) * 60 + int(b) for a, b in re.findall(r'^\* \*\*(\d\d):(\d\d)\*\*', log, re.M)]
    assert at == sorted(at) and len(at) > 20, 'the log is not in the order of the clock'
    assert len(p.split()) < 1150 and 'None' not in p and 'nan' not in p.lower().split() and 'None' not in c[c.index('\n# Part 3.'):]
    return f'the log has {len(at)} entries in the order of the clock; the two pages for strangers have {len(p.split()):,} words, the table included'


if __name__ == '__main__':
    A, R, P, T = load('average.json'), load(LAWS + 'results.json'), load('predict.json'), load('turning.json')
    assert A['plan'] == PLAN and A['data'] == R['data']
    for t in (plan, lambda: engine(A, R), lambda: decision(A), lambda: peeking(P), others, lambda: file(P, T), lambda: records(T), lambda: parts_and_examples(A, P), documents):
        print('ok ', t(), flush=True)
