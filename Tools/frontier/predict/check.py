"""Tests. Run last: python3 check.py
1 the plan in METHOD.md was not touched after the first score
2 the proof that nobody peeked (no_peek.json) belongs to these very files, and every forecast in the app is in it
3 a slow second count, written again from the descriptions, without the engine's code: one forecast for 51 states, its ranges, and its scores
4 the file for the app is whole: sizes, order of ranges, parts that add up, plain words, sayings and examples
5 the document"""
import hashlib
import json
import math
import os
import re
import numpy as np
from backtest import do_states, fingerprints
from engine import Data, H, HERE

PLAN = 'c2c13accbf39724c8e8110174d8b8c1775e2c01e7cb418194b2951c56a6e58a9'
T90 = {2: 2.920, 3: 2.353, 4: 2.132, 5: 2.015}            # Student's t, 90%, from any table
nan = float('nan')


def load(f):
    with open(HERE + f, encoding='utf-8') as x:
        return json.load(x)


def same(a, b, least=1e-9):
    return abs(a - b) <= least * max(1, abs(a), abs(b))


def plan():
    with open(HERE + 'METHOD.md', encoding='utf-8') as x:
        t = x.read()
    top = t[:t.index('## Log\n') + len('## Log\n')]
    assert hashlib.sha256(top.encode()).hexdigest() == PLAN, 'the plan was changed'
    return 'the plan is as it was before the first score'


def peeking(R, P):
    N = load('no_peek.json')
    for name, m in N['files'].items():
        with open(HERE + name, 'rb') as x:
            assert hashlib.sha256(x.read()).hexdigest() == m, name + ' is not the file that was tested: run test_no_peek.py again'
    assert N['data'] == R['data'] == fingerprints(), 'the data changed: run everything again'
    froms = {c['from'] for s in P['series'] for c in s['casts']}
    assert froms <= {q['year'] for q in N['years']} and len(N['years']) >= 5, 'a starting year of the app was not tested'
    assert all(q['differ'] == 0 and q['last'] <= q['year'] and q['numbers'] > 1e5 for q in N['years'])
    assert any(q.get('planted', 0) > 0 for q in N['years']), 'the test never found the leak that was planted'
    assert N['castsProven'] == N['castsShown'] == sum(len(s['casts']) for s in P['series'])
    return f"no peeking: {sum(q['numbers'] for q in N['years']):,} numbers of {len(N['years'])} years are the same when the files end in the year, among them all {N['castsProven']:,} forecasts of the app; the planted leak was found"


# ---------------------------------------------------------------- the slow second count
def ridge(X, y, u, pull):
    """weights that fit y best and are pulled toward zero; the last one is a constant without pull; far-off rows count less"""
    A = np.c_[X, np.ones(len(y))]
    w = u
    for _ in range(4):
        b = np.linalg.solve(A.T @ (A * w[:, None]) + np.diag([pull] * X.shape[1] + [0]), A.T @ (w * y))
        e = np.abs(y - A @ b)
        w = u * np.minimum(1, 1.345 * 1.4826 * np.median(e) / np.maximum(e, 1e-300))
    return b


def forecast_by_hand(casts, T=1990, h=10):
    """output per person of 51 states, ten years ahead from 1990, from the data files alone"""
    S = {s['id']: dict(map(tuple, s['points'])) for f in ('engine-extra', 'series') for s in load(f'data/{f}.json')['series']}
    ids = [c['id'] for c in casts]

    def L(i, y):
        v = S[i + '.own'].get(y)
        return None if v is None else math.log(v)

    def own(i, t):
        a = L(i, t)
        if a is not None:
            for d in sorted(range(5, 16), key=lambda d: (abs(d - 10), -d)):
                if L(i, t - d) is not None:
                    return (a - L(i, t - d)) / d

    def last(key, y, age):
        for a in range(age + 1):
            if y - a in S.get(key, {}):
                return S[key][y - a]

    def late(key, y, n, older=None):
        d = {**S.get(older, {}), **S.get(key, {})}
        v = [d[q] for q in range(y - n + 1, y + 1) if q in d]
        return sum(v) / len(v) if v else None

    def causes(i, t):
        top = sorted(L(j, t) for j in ids if L(j, t) is not None)[-5:]
        f = [own(i, t), sum(top) / 5 - L(i, t)]
        P = [last(f'{i}.{q}', t, 3) for q in ('a65', 'a25', 'a15', 'a5', 'a0')]
        if P[0] is None:
            f += [None, None]
        else:
            f.append(100 * (P[1] + P[2]))
            m, pp, p = min(h, 15), None, S[i + '.people']
            then = P[2] + P[1] * (1 - m / 40) + P[3] * min(1, m / 10) + P[4] * min(1, max(0, (m - 10) / 5))
            if t in p:
                for d in sorted(range(2, 9), key=lambda d: (abs(d - 5), -d)):
                    if t - d in p:
                        pp = math.log(p[t] / p[t - d]) / d
                        break
            f.append(None if pp is None else math.log(then / (P[1] + P[2])) / m - pp)
        f.append(late(i + '.invest', t, 5))
        sc = {**S.get(i + '.school.old', {}), **S.get(i + '.school', {})}
        f.append(next((sc[t - a] for a in range(6) if t - a in sc), None))
        o = late(i + '.exports', t, 5, i + '.exports.old')
        return f + [None if o is None else math.log(o)]

    rows, ys = [], []
    for s in range(1900, T - h + 1):
        for i in ids:
            if L(i, s) is not None and L(i, s + h) is not None and own(i, s) is not None:
                rows.append(causes(i, s))
                ys.append((L(i, s + h) - L(i, s)) / h)
    X, y = np.array([[nan if v is None else v for v in r] for r in rows]), np.array(ys)
    m, sd = np.nanmean(X, 0), np.nanstd(X, 0)
    b = ridge(np.nan_to_num((X - m) / sd), y, np.full(len(y), 1 / h), 20.)
    worst, n = 0, 0
    for c in casts:
        q = [q for q in c['casts'] if q['start'] == T]
        if q:
            z = np.nan_to_num((np.array([nan if v is None else v for v in causes(c['id'], T)]) - m) / sd)
            worst, n = max(worst, abs(L(c['id'], T) + h * (z @ b[:7] + b[7]) - math.log(q[0]['mid'][H.index(h)]))), n + 1
    assert n == len(ids) and worst < 1e-9, (n, worst)
    return f'counted again by hand: {n} forecasts of {T} for {T + h} from {len(y):,} earlier examples, largest gap {worst:.0e}'


def ranges_by_hand(B, casts, T=1990, h=10):
    """the ranges of the same forecasts, as the description of `bands` in engine.py says: states and lands in one pool, each country once"""
    lines, seen = [], set()
    for b in B:
        for i, k in enumerate(b.g.ids):
            lines.append(dict(id=k, first=k not in seen, group=b.g.id, v={b.g.y0 + t: x for t, x in enumerate(b.g.v[i]) if x == x}, mid={(b.g.y0 + t, d): x for t, r in enumerate(b.mids['causes'][i]) for d, x in zip(H, r) if x == x}))
        seen |= set(b.g.ids)
    pool = [q for q in lines if q['first']]

    def wobble(q, t):
        ys = sorted(y for y in q['v'] if y <= t)
        steps = [(q['v'][b] - q['v'][a], b - a) for a, b in zip(ys, ys[1:]) if b > t - 20]
        if len(steps) >= 5:
            return math.sqrt(max(0, (sum(d * d / g for d, g in steps) - sum(d for d, _ in steps) ** 2 / sum(g for _, g in steps)) / (len(steps) - 1)))
    years = range(min(min(q['v']) for q in pool), T + 1)
    W = {(q['id'], q['group'], t): wobble(q, t) for q in lines for t in years}
    middle = {t: float(np.median(w)) for t in years if (w := [W[q['id'], q['group'], t] for q in pool if W[q['id'], q['group'], t] is not None])}

    def rough(q, t):
        if t in middle:
            w = W[q['id'], q['group'], t]
            return 0.5 * (middle[t] if w is None else w) + 0.5 * middle[t]
    half = {}
    for d in H[:H.index(h) + 1]:
        cases = [(s, abs(q['mid'][s, d] - q['v'][s + d]), math.log(rough(q, s))) for s in years if s + d <= T for q in pool if (s, d) in q['mid'] and s + d in q['v'] and rough(q, s)]
        s, e, a = (np.array(x) for x in zip(*cases))
        L, n = max(d, 5), len(set(s.tolist()))
        assert n >= 2 * L                                 # two stretches of time have ended, so this distance stands on its own misses
        o = e > 1e-12
        z = (a[o] - a[o].mean()) / a[o].std()
        power = min(1, max(0, ridge(z[:, None], np.log(e[o]), np.full(int(o.sum()), 1 / d), 20.)[0] / a[o].std()))
        m = e / np.exp(power * a)
        part = (T - d - s) // L
        share = np.sort([(m[part != part[j]] <= m[j]).mean() for j in range(len(m))])
        for q in lines:
            if q['group'] == 'state' and rough(q, T):
                for level in (0.8, 0.5):
                    lv = min(1, share[math.ceil(level * len(m)) - 1] + 1 / len(m))
                    w = np.sort(m)[min(len(m), math.ceil(lv * len(m) - 1e-9)) - 1] * rough(q, T) ** power
                    half[q['id'], level] = max(w, half.get((q['id'], level), 0))         # never narrower farther ahead
    worst, n = 0, 0
    for c in casts:
        for q in c['casts']:
            if q['start'] == T:
                k = H.index(h)
                for level, lo, hi in ((0.8, 'lo80', 'hi80'), (0.5, 'lo50', 'hi50')):
                    worst = max(worst, abs(math.log(q[hi][k] / q['mid'][k]) - half[c['id'], level]), abs(math.log(q['mid'][k] / q[lo][k]) - half[c['id'], level]))
                    n += 1
    assert n == 2 * len(casts) and worst < 1e-9, (n, worst)
    return f'counted again by hand: their {n} ranges from {len(cases):,} earlier misses, largest gap {worst:.0e}'


def scores_by_hand(b, j, h=10):
    """the scores of all these forecasts since 1950, with plain loops"""
    k, g = H.index(h), b.g
    rows = []
    for i in range(len(g.ids)):
        for t in range(1950 - g.y0, g.v.shape[1] - h):
            real, all_ = g.v[i, t + h], [b.mids[m][i, t, k] for m in b.mids]
            if real == real and all(x == x for x in all_):
                rows.append((g.y0 + t, real, g.v[i, t], {m: abs(b.mids[m][i, t, k] - real) for m in b.mids}, b.mids['causes'][i, t, k], b.half[i, t, k]))
    q = j['scores'][str(h)]
    assert q['trials'] == len(rows)
    n = 0
    for m in b.mids:
        assert same(q['miss_' + m], float(np.median([100 * (math.exp(r[3][m]) - 1) for r in rows])), 1e-7) and same(q['mean_' + m], sum(r[3][m] for r in rows) / len(rows)), m
        n += 2
    years = sorted({r[0] for r in rows})
    parts = int(len(years) // (1.5 * h))
    cut = [len(years) // parts + (x < len(years) % parts) for x in range(parts)]
    for m in ('still', 'trend', 'pace', 'half', 'usual'):
        A, B = ([sum(r[3][x] for r in rows if r[0] == y) for y in years] for x in ('causes', m))
        ratio, x, at = sum(A) / sum(B), [], 0
        for c in cut:
            x.append(sum(a - ratio * b_ for a, b_ in zip(A[at:at + c], B[at:at + c])))
            at += c
        mean = sum(x) / parts
        w = 100 * T90[parts - 1] * math.sqrt(sum((v - mean) ** 2 for v in x) / (parts - 1)) * math.sqrt(parts) / sum(B)
        lead = 100 * (1 - ratio)
        assert all(same(u, v, 1e-7) for u, v in zip(q['better_' + m], (lead, lead - w, lead + w, parts))), (m, q['better_' + m], lead, w, parts)
        n += 3
    for name, x in (('inside80', 0), ('inside50', 1)):
        assert same(q[name], 100 * sum(r[3]['causes'] <= r[5][x] + 1e-12 for r in rows) / len(rows), 1e-7)
        n += 1
    tens = {a: [r[3]['causes'] <= r[5][0] + 1e-12 for r in rows if a <= r[0] < a + 10] for a in range(1950, 2030, 10)}
    assert same(q['worst80'][0], min(100 * sum(x) / len(x) for x in tens.values() if len(x) >= max(20, len(g.ids))), 1e-7)
    moved = [(r[1] - r[2], r[4] - r[2]) for r in rows if r[1] != r[2]]
    assert same(q['direction'], 100 * sum((a > 0) == (f > 0) for a, f in moved) / len(moved), 1e-7)
    return f"counted again by hand: {n + 2} scores of {len(rows):,} forecasts, all the same"


# ---------------------------------------------------------------- the file for the app
def words(x, path=''):
    if isinstance(x, dict):
        for k, v in x.items():
            yield from words(v, f'{path}/{k}')
    elif isinstance(x, list):
        for v in x:
            yield from words(v, path + '[]')
    elif isinstance(x, str):
        yield path, x


def export(P):
    size = os.path.getsize(HERE + 'predict.json')
    assert size < 1.5e6
    G = {g['id']: g for g in P['groups']}
    for p, x in words(P):
        assert not re.search('[\u2013\u2014]', x), (p, x)
        if '/causes' in p and p.endswith('/name'):
            assert len(x.split()) <= 4, x
    ids = [s['id'] for s in P['series']]
    assert len(ids) == len(set(ids))
    lists = ('trialsAt', 'best', 'miss', 'still', 'trend', 'half', 'usual', 'paceOnly', 'inside80', 'inside50', 'inside80Plan', 'inside50Plan', 'worst80', 'wide80', 'cameLower', 'direction', 'directionAnyway', 'winners', 'betterThanStill', 'betterThanTrend', 'bestSimple', 'betterThanBest')
    for g in P['groups'] + P['alsoScored']:
        assert all(len(g[k]) == len(g['distances']) for k in lists) and g['verdict'] and g['distances'] == H, g['id']
        assert all(w is None or w[0] <= x for w, x in zip(g['worst80'], g['inside80'])), g['id']
    for g in P['groups']:
        assert g['knowsTooMuch'] and (g['bestThenTen'] or g['id'] == 'billionaires') and all(c['found'] and c['says'] for c in g['causes']), g['id']
        for c in g['causes']:
            assert not c['proven'] or (c['low'] > 0 and (c['copiesAsGood'] or 0) <= 4 and c['found'].startswith('It helps')), (g['id'], c['id'])
    n, off, flips, judged = 0, 0.0, 0, 0
    R = {(g['judge']['id'], c['id']): c['casts'] for g in load('results.json')['groups'] if g['casts'] for c in g['casts']}
    for s in P['series']:
        assert s['src'] and all(P['sources'][k]['url'].startswith('http') for k in s['src'])
        g = G[s['group']]
        y0, v = s['points'][0], s['points'][1:]
        at = lambda y: v[y - y0] if 0 <= y - y0 < len(v) else None
        homes = g['missUnit'] == 'points'
        full = {q['start']: q for q in R['wealth' if g['id'] == 'billionaires' else g['id'], s['id'] if g['id'] in ('tech', 'adopt', 'energy') else s['id'].split('.', 1)[1]]}
        for c in s['casts']:
            n += 1
            assert c['from'] in range(1950, 2030, 5) and c.get('known', c['from']) <= c['from']
            assert len(c['why']) == len(g['causes']) and all(len(c[k]) == len(H) for k in ('mid', 'lo80', 'hi80', 'lo50', 'hi50'))
            assert all(a <= b <= m <= d <= e for a, b, m, d, e in zip(c['lo80'], c['lo50'], c['mid'], c['hi50'], c['hi80'])), (s['id'], c['from'])
            y = c.get('known', c['from'])                     # a forecast that starts from an older number must add up, too
            if at(y):
                m = c['mid'][H.index(10)]
                real = m - at(y) if homes else 100 * (m / at(y) - 1)
                gap = abs(sum(c['why']) - real)
                assert gap <= max(1.2, 0.1 * abs(real)), (s['id'], c['from'], real, c['why'])
                if abs(real) < 20:
                    off = max(off, gap)
            for k, h in enumerate(H):                         # the few digits in the file must tell the same story as the full numbers
                t = at(c['from'] + h)
                if t is not None:
                    judged += 1
                    q = full[c['from']]
                    flips += (c['lo80'][k] <= t <= c['hi80'][k]) != (q['lo80'][k] <= t <= q['hi80'][k])
    assert flips < 0.005 * judged, (flips, judged)
    said = {q['id'] for q in P['said']}
    assert len(P['said']) == 26 and all(q['url'].startswith('http') for q in P['said'])
    assert all('prices of 2021' in q['note'] for q in P['said'] if q['id'] in ('samuelson-soviet-1961', 'kahn-japan-1970'))      # two counts of one economy never stand side by side without a word
    assert len(P['events']) == 8 and all(e['line'] and ('hardly luck' in e['verdict']) == (e['better'][1] is not None and e['better'][1] > 0) for e in P['events'])
    assert P['shares']['verdict'] and P['top']['verdict'] and P['moves']['verdict']
    E = P['examples']
    known = set(ids) | {x['id'] for x in P['shocks']}
    assert len(E) == 10 and all(e['hit'] in ('inside', 'near', 'miss') and (e['said'] is None or e['said'] in said) and set(e['series']) <= known for e in E)
    assert E == load('examples.json')
    return f"predict.json: {size:,} bytes, {len(ids)} lines, {n:,} forecasts, ranges in order, parts add up (for changes below 20% rounding leaves a gap of at most {off:.1f} points), {flips} of {judged:,} verdicts change by rounding, {len(said)} sayings, {len(E)} examples"


def documents():
    with open(HERE + 'METHOD.md', encoding='utf-8') as x:
        t = x.read()
    assert not re.search('[\u2013\u2014]', t)
    return f"METHOD.md {t.count(chr(10))} lines"


if __name__ == '__main__':
    R, P = load('results.json'), load('predict.json')
    B = do_states(Data(), loo=False)[0]
    pick = {b.g.id: b for b in B}
    state = next(g for g in R['groups'] if g['judge']['id'] == 'state')
    old = [c for c in state['casts'] if any(q['start'] == 1990 for q in c['casts'])]
    for t in (plan, lambda: peeking(R, P), lambda: forecast_by_hand(old), lambda: ranges_by_hand([pick['state'], pick['land']], old), lambda: scores_by_hand(pick['state'], state['judge']), lambda: export(P), documents):
        print('ok ', t(), flush=True)
