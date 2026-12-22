"""Tests. Run last: python3 check.py
1 the plan in LAWS.md (part 1) was not touched after the first score
2 all groups without a law, and everything else that no law touches, are the same as in the first engine, to the last digit
3 the proof that nobody peeked (no_peek.json) belongs to these very files, every forecast in the app is in it, and the numbers of the laws are, too
4 slow second counts, written again from the descriptions, without the engine's code: the number of the rival and the forecasts of the homes that use it; one forecast for 51 states, its ranges and its scores
5 the file for the app is whole: sizes, order of ranges, parts that add up, plain words, sayings, examples, and a table of laws that says what the tests said
6 the document"""
import hashlib
import json
import math
import os
import re
import numpy as np
from backtest import do_states, fingerprints
from engine import DATA, Data, H, HERE

PLAN = '7c78ef9dd0c2530275825737629a6ba1111d685e9b695f0c9bc703737ebc0b41'       # taken at 00:43, before the first score; also in plan.sha256
FIVE = ('mid', 'lo80', 'hi80', 'lo50', 'hi50')
T90 = {2: 2.920, 3: 2.353, 4: 2.132, 5: 2.015}            # Student's t, 90%, from any table
nan = float('nan')


def load(f):
    with open(DATA + f[5:] if f.startswith('data/') else HERE + f, encoding='utf-8') as x:
        return json.load(x)


def same(a, b, least=1e-9):
    return abs(a - b) <= least * max(1, abs(a), abs(b))


def plan():
    t = open(HERE + 'LAWS.md', encoding='utf-8').read()
    part = t[t.index('# Part 1.'):t.index('# Part 2. The log')].strip()
    assert hashlib.sha256(part.encode()).hexdigest() == PLAN == open(HERE + 'plan.sha256').read().split()[0], 'the plan was changed'
    return 'the plan of LAWS.md is as it was before the first score'


def unchanged(R):
    """only homes have a new engine"""
    with open(HERE + '../results.json', encoding='utf-8') as x:
        A = json.load(x)
    same_, n = [], 0
    for a, b in zip(A['groups'], R['groups']):
        assert a['judge']['id'] == b['judge']['id'] and (a == b) == (a['judge']['id'] != 'adopt'), a['judge']['id']
        same_.append(a['judge']['id'])
        n += sum(len(c['casts']) for c in b['casts'] or []) if a == b else 0
    for k in ('looks', 'events', 'returns', 'top', 'moves', 'un'):
        assert A[k] == R[k], k
    d = [x['id'] for x, y in zip(A['shocks']['rows'], R['shocks']['rows']) if x != y]
    assert d == ['oil-1973'] and A['shocks']['rows'][0]['said'] == R['shocks']['rows'][0]['said'] == 0
    return f'{len(same_) - 1} of {len(same_)} groups ({n:,} forecasts), the odds, the ten largest and the moves are the same as in the first engine; of the shocks only the course of 1973 differs, not its answer'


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
    assert all(q['laws'] > 1e4 for q in N['years']) and sum(q.get('plantedLaw', 0) > 0 for q in N['years']) >= 5, 'the laws were not tested'
    assert N['castsProven'] == N['castsShown'] == sum(len(s['casts']) for s in P['series'])
    return f"no peeking: {sum(q['numbers'] for q in N['years']):,} numbers of {len(N['years'])} years are the same when the files end in the year, among them all {N['castsProven']:,} forecasts of the app and {sum(q['laws'] for q in N['years']):,} numbers of the laws, also of those that failed; both planted leaks were found"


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


def ridge0(x, y, u, pull):
    """the same for one number without a constant"""
    w = u
    for _ in range(4):
        b = (w * x * y).sum() / ((w * x * x).sum() + pull)
        e = np.abs(y - b * x)
        w = u * np.minimum(1, 1.345 * 1.4826 * np.median(e) / np.maximum(e, 1e-300))
    return b


def straight(reach):
    """counts that lie on a dead straight line: four or more equal yearly steps in a row, larger than 0.2 points, up to rounding. {thing: {year between the ends: year of the later end}}"""
    out = {}
    for w, d in reach.items():
        ys, a = sorted(d), 0
        while a < len(ys) - 1:
            end = None
            for b in range(a + 4, len(ys)):
                n = ys[b] - ys[a]
                step = (d[ys[b]] - d[ys[a]]) / n
                if n != b - a or abs(step) <= 0.2 + 1e-9 or any(abs(d[ys[i + 1]] - d[ys[i]] - step) > 0.0501 for i in range(a, b)) or any(abs(d[ys[i]] - d[ys[a]] - step * (i - a)) > 0.11 for i in range(a, b + 1)):
                    break
                end = b
            if end:
                out.setdefault(w, {}).update({ys[i]: ys[end] for i in range(a + 1, end)})
            a = end or a + 1
    return out


def homes_by_hand(casts, tries=((1990, 5), (1995, 5), (2015, 10), (2025, 10), (2000, 20), (2025, 15), (2025, 20), (2025, 25))):
    """The law "replace", counted again with plain loops from its description in LAWS.md, 1.3 and in the log (02:44): shares, S-curves, how long a pace lasts (the way still to go never shrinks with distance), the rival's number, and the forecasts of all homes that follow.
    Where no rival is known, and in the steps beyond ten years, the rule without the law speaks. A count that was filled in later teaches only from the later end of its straight line on.
    Only the table of the homes (reach in % per year) and the list of jobs are taken over."""
    from engine import adopt
    from laws import JOBS, PARTS
    D = Data()
    g = adopt(D)
    reach = {i[6:]: {g.y0 + t: float(x) for t, x in enumerate(g.raw[r]) if x == x} for r, i in enumerate(g.ids)}
    late = straight({s['id'][6:]: {int(y): v for y, v in s['points'] if y == int(y)} for s in load('data/series.json')['series'] if s['group'] == 'adopt'})
    assert sum(map(len, late.values())) == int(g.drawn.sum()) and all(g.drawn[g.ids.index('adopt.' + w), y - g.y0] for w, d in late.items() for y in d), 'the list of filled-in counts in engine.py is not what the counts say'
    learned = lambda w, y: late.get(w, {}).get(y, y)                                               # the year from which on a count can teach

    def carried(d, y, age):
        for a in range(age + 1):
            if y - a in d:
                return d[y - a]

    def rest(name):
        """what the named ways leave over of the first"""
        a, *b = name.split('-')
        out = {}
        for y in range(1860, 2027):
            whole = 100. if a == '100' else carried(reach[a], y, 3)
            parts = [q for q in (carried(reach[k], y, 3) for k in b) if q is not None]
            if whole is not None and parts and any(y in reach[k] for k in name.split('-') if k != '100') and whole - sum(parts) > 0:
                out[y] = whole - sum(parts)
        return out
    jobs = [({w: rest(w) if '-' in w else {y: v for y, v in reach.get(w, {}).items() if v > 0} for w in ways}, False, 3) for _, _, ways in JOBS]
    E = [s for s in load('data/series.json')['series'] + load('data/engine-extra.json')['series'] if s['group'] == 'energy']
    jobs.append(({s['id']: {int(y): v for y, v in s['points'] if v and y == int(y) and 1800 <= y <= 2025} for s in E}, True, 10))
    with open(HERE + 'data/laws-data.json', encoding='utf-8') as x:
        X = json.load(x)['jobs']
    jobs += [({w: {int(y): v for y, v in p if v and 1900 <= y <= 2026} for w, p in j['ways'].items()}, j['slow'], 3) for j in X.values()]
    for i in PARTS:
        p = {int(y): v for y, v in D.S['adopt.' + i]['points'] if 1900 <= y <= 2026}
        jobs.append(({'new': {y: v for y, v in p.items() if v > 0}, 'old': {y: 100 - v for y, v in p.items() if v < 100}}, False, 3))
    small = lambda F: min(1 - 1e-6, max(1e-6, F))
    z = lambda F: math.log(small(F) / (1 - small(F)))

    def shares(ways, y, age=0):
        k = {w: q for w, d in ways.items() if (q := carried(d, y, age)) is not None}
        return {w: v / sum(k.values()) for w, v in k.items()} if len(k) >= 2 else {}

    def moved(ways, a, b, age):
        """change of every way's z from a to b, among the ways known in both years"""
        k = {w: (carried(d, a, age), carried(d, b, age)) for w, d in ways.items()}
        k = {w: q for w, q in k.items() if None not in q}
        if len(k) < 2:
            return {}
        A, B = (sum(q[c] for q in k.values()) for c in (0, 1))
        return {w: z(q[1] / B) - z(q[0] / A) for w, q in k.items()}
    memo = {}

    def state(n, y):
        """shares, who has taken part so far, and the paces, in job n and year y"""
        if (n, y) not in memo:
            ways, slow, age = jobs[n]
            F = shares(ways, y, age)
            inn = {w for w in F if any(shares(ways, q, age).get(w, 0) >= 0.01 for q in first[n] if q <= y)}
            L, lo, hi = (10, 5, 15) if slow else (5, 2, 8)
            pace = {}
            for d in sorted(range(lo, hi + 1), key=lambda d: (abs(d - L), -d)):
                for w, v in moved(ways, y - d, y, age).items():
                    if w in inn:
                        pace.setdefault(w, v / d)
            memo[n, y] = F, inn, pace
        return memo[n, y]
    first = [sorted({y + a for d in ways.values() for y in d for a in range(age + 1)}) for ways, _, age in jobs]
    of = [sorted({y for d in ways.values() for y in d}) for ways, _, _ in jobs]
    lasts = {}

    def part(t, h):
        """how much of a pace was still there h years later, in all cases that had ended by t"""
        if (t, h) not in lasts:
            x, y = [], []
            for n, (ways, _, _) in enumerate(jobs):
                for s in of[n]:
                    if s + h <= t and s + h in of[n]:
                        p = state(n, s)[2]
                        for w, v in moved(ways, s, s + h, 0).items():
                            if w in p:
                                x.append(p[w])
                                y.append(v / h)
            lasts[t, h] = None
            if len(x) / h >= 10:
                x, y = np.array(x), np.array(y)
                sd = math.sqrt((x * x).mean())
                lasts[t, h] = min(1, max(0, ridge0(x / sd, y, np.full(len(x), 1 / h), 20.) / sd))
        if lasts[t, h] is not None:
            return lasts[t, h]
        return part(t, H[H.index(h) - 1]) if h != H[0] else 1.0

    def k(t, h):
        """the way still to go, h times that part, never shrinks with distance"""
        return max(d * part(t, d) for d in H if d <= h) / h
    inside = lambda p: min(99.5, max(0.5, p)) / 100
    up = lambda p: math.log(inside(p) / (1 - inside(p)))

    def rival(w, t, h):
        out = []
        for n, (ways, _, _) in enumerate(jobs):
            name = 'motor' if w == 'car' and 'motor' in ways else w
            if name not in ways or (n >= len(JOBS) and w != 'car') or t not in reach[w]:
                continue
            F, inn, pace = state(n, t)
            if name not in inn or len(inn) < 2 or not pace:
                continue
            f = {q: 1 / (1 + math.exp(-(z(v) + h * k(t, h) * pace.get(q, 0)))) for q, v in F.items()}
            out.append((up(reach[w][t] * f[name] / sum(f.values()) / F[name]) - up(reach[w][t])) / h)
        return sum(out) / len(out) if out else None

    def own(w, t):
        for d in sorted(range(2, 9), key=lambda d: (abs(d - 5), -d)):
            if t - d in reach[w]:
                return (up(reach[w][t]) - up(reach[w][t - d])) / d

    def numbers(w, t, h):
        v = up(reach[w][t])
        return [own(w, t), v, max(up(p) for y, p in reach[w].items() if y <= t) - v, math.log(1 + t - min(reach[w])), rival(w, t, h)]
    worst, n, law, far = 0, 0, 0, 0
    rules = {}

    def rule(T, h, voice):
        """averages, spreads and weights of the numbers (with or without the rival's), learned from all cases of h years that had ended by T"""
        if (T, h, voice) in rules:
            return rules[T, h, voice]
        rows, ys = [], []
        for w in reach:
            for s in reach[w]:
                if s + h in reach[w] and learned(w, s + h) <= T and own(w, s) is not None:
                    rows.append(numbers(w, s, h)[:4 + voice])
                    ys.append((up(reach[w][s + h]) - up(reach[w][s])) / h)
        X_ = np.array([[nan if v is None else v for v in r] for r in rows])
        m, sd = np.nanmean(X_[:, :4], 0), np.nanstd(X_[:, :4], 0)
        if voice:
            m, sd = np.append(m, 0), np.append(sd, math.sqrt(np.nanmean(X_[:, 4] ** 2)))            # the rival is measured from nought
        assert (~np.isnan(X_)).sum(0).min() / h >= 10
        rules[T, h, voice] = m, sd, ridge(np.nan_to_num((X_ - m) / sd), np.array(ys), np.full(len(ys), 1 / h), 20.)
        return rules[T, h, voice]

    def on(x, T, h):
        voice = x[4] is not None
        m, sd, b = rule(T, h, voice)
        return h * (((np.array(x[:4 + voice]) - m) / sd) @ b[:-1] + b[-1])

    def say(w, T, h):
        """the forecast, on the scale of log-odds"""
        now = up(reach[w][T])
        if h <= 10:
            return now + on(numbers(w, T, h), T, h)
        way = {0: now, 5: now + on(numbers(w, T, 5), T, 5), 10: now + on(numbers(w, T, 10), T, 10)}
        top = max(up(p) for y, p in reach[w].items() if y <= T)
        for at in (10, 20):
            x = [(way[at] - way[at - 5]) / 5, way[at], max([top] + [v for y, v in way.items() if y <= at]) - way[at], math.log(1 + T + at - min(reach[w])), None]
            way[at + 5], way[at + 10] = way[at] + on(x, T, 5), way[at] + on(x, T, 10)
        return way[h]
    for T, h in tries:
        for c in casts:
            w = c['id'][6:]
            for q in c['casts']:
                if q['start'] == T == q['known']:
                    assert q['drawn'] == (learned(w, T) > T)
                    law += numbers(w, T, min(h, 10))[4] is not None
                    far += h > 10
                    worst, n = max(worst, abs(100 / (1 + math.exp(-say(w, T, h))) - q['mid'][H.index(h)])), n + 1
    assert n > 30 and law > 15 and far > 40 and worst < 1e-6, (n, law, far, worst)
    return f'counted again by hand: {n} forecasts for homes, {law} of them with a rival, {far} of them in steps, largest gap {worst:.0e} points; the {sum(map(len, late.values()))} filled-in counts found again'


def trials_again():
    """the table of the laws once more with today's code"""
    from trials import MAIN, Ctx, evaluate
    c, n = Ctx(), 0
    M = {(r['laws'][0], r['group'], r['form']): r for r in load('trials/main.json') + load('trials/here.json')}
    assert len(M) == len(MAIN) + 1
    for law, gid, form in M:
        a, b = evaluate(c, [law], gid, form, full=False), M[law, gid, form]
        for part in ('own', 'whole'):
            for d in ('near', 'far'):
                for k in ('gain', 'low', 'high'):
                    x, y = a[part][d][k], b[part][d][k]
                    assert (x is None) == (y is None) and (x is None or abs(x - y) < 1e-6), (law, gid, part, d, k, x, y)
                    n += x is not None
    return f'the ten tests of the first run, and that of the form the engine uses, come out the same again: {n} gains and ranges'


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
    """the file for the app"""
    size = os.path.getsize(HERE + 'predict.json')
    ten = H.index(10)
    assert size < 1.56e6
    G = {g['id']: g for g in P['groups']}
    for p, x in words(P):
        assert not re.search('[\u2013\u2014]', x), (p, x)
        if '/causes' in p and p.endswith('/name'):
            assert len(x.split()) <= 4, x
    ids = [s['id'] for s in P['series']]
    assert len(ids) == len(set(ids))
    lists = ('trialsAt', 'best', 'miss', 'still', 'trend', 'half', 'usual', 'paceOnly', 'inside80', 'inside50', 'inside80Plan', 'inside50Plan', 'worst80', 'wide80', 'cameLower', 'direction', 'directionAnyway', 'winners', 'betterThanStill', 'betterThanTrend', 'bestSimple', 'betterThanBest')
    assert all(('inside80Falling' in g) == (g['id'] == 'adopt') for g in P['groups'])
    for g in P['groups'] + P['alsoScored']:
        assert all(len(g[k]) == len(g['distances']) for k in lists) and g['verdict'] and g['distances'] == H, g['id']
        assert all(w is None or w[0] <= x for w, x in zip(g['worst80'], g['inside80'])), g['id']
    for g in P['groups']:
        assert g['knowsTooMuch'] and (g['bestThenTen'] or g['id'] == 'billionaires') and all(c['found'] and c['says'] for c in g['causes']), g['id']
        for c in g['causes']:
            assert not c['proven'] or (c['low'] > 0 and (c['copiesAsGood'] or 0) <= 4 and c['found'].startswith('It helps')), (g['id'], c['id'])
            assert (c['id'] == 'rival') == (g['id'] == 'adopt' and c is g['causes'][-2])
    n, off, flips, judged, turned, told, empty, still_ = 0, 0.0, 0, 0, 0, 0, 0, 0
    R = {(g['judge']['id'], c['id']): c['casts'] for g in load('results.json')['groups'] if g['casts'] for c in g['casts']}
    for s in P['series']:
        assert s['src'] and all(P['sources'][k]['url'].startswith('http') for k in s['src'])
        g = G[s['group']]
        y0, v = s['points'][0], s['points'][1:]
        at = lambda y: v[y - y0] if 0 <= y - y0 < len(v) else None
        homes = g['missUnit'] == 'points'
        full = {q['start']: q for q in R['wealth' if g['id'] == 'billionaires' else g['id'], s['id'] if g['id'] in ('tech', 'adopt', 'energy') else s['id'].split('.', 1)[1]]}
        assert bool(s['says']) == bool(s['casts']) and all(y in {c['from'] for c in s['casts']} and w.endswith('.') and len(w) <= 140 for y, w in s['says']), s['id']
        for c in s['casts']:
            n += 1
            assert c['from'] in range(1950, 2030, 5) and c.get('known', c['from']) <= c['from']
            assert len(c['why']) == len(g['causes']) and all(len(c[k]) == len(H) for k in FIVE)
            q = full[c['from']]
            shown = sum(m is not None for m in c['mid'])
            assert all((c[k][i] is None) == (i >= shown) for k in FIVE for i in range(len(H))), (s['id'], c['from'], 'holes in a forecast')
            assert all(a <= b <= m <= d <= e for a, b, m, d, e in zip(*([v for v in c[k] if v is not None] for k in ('lo80', 'lo50', 'mid', 'hi50', 'hi80')))), (s['id'], c['from'])
            assert ('turns' in c or shown == len(H)) and (c['why'][0] is None) == (c['mid'][ten] is None), (s['id'], c['from'])
            empty += len(H) - shown
            if homes:                                         # below half of one in a hundred the rule sees nothing
                assert all(v is None or v >= 0.5 or (v == 0.1 and k.startswith('lo') and q[k][i] < 0.5) for k in FIVE for i, v in enumerate(c[k])), (s['id'], c['from'])
            y = c.get('known', c['from'])                     # a forecast that starts from an older number must add up, too
            if at(y) and c['mid'][ten] is not None:
                m = c['mid'][ten]
                real = m - at(y) if homes else 100 * (m / at(y) - 1)
                gap = abs(sum(c['why']) - real)
                assert gap <= max(1.2, 0.1 * abs(real)), (s['id'], c['from'], real, c['why'])
                if abs(real) < 20:
                    off = max(off, gap)
            if homes:                                         # falling in the starting year, and the forecast rises again by a point or more after its lowest value
                y = c.get('known', c['from'])
                d = next((d for d in sorted(range(2, 9), key=lambda d: (abs(d - 5), -d)) if at(y - d) is not None), None)
                way = [q['base'], *q['mid']]
                low = way.index(min(way))
                falls, up_ = d is not None and min(99.5, max(0.5, at(y))) < min(99.5, max(0.5, at(y - d))), max(way[low:]) - way[low]
                assert ('turns' in c) == (falls and up_ >= 1) and shown == (low if 'turns' in c else len(H)), (s['id'], c['from'], way)
                turned += 'turns' in c
                for k_ in ('hi80', 'hi50'):                   # and where it is falling, its upper edges stand still from ten years on; everywhere else they are those of the engine
                    for i in range(shown):
                        z = max(q[k_][i], q[k_][ten]) if falls and i > ten else q[k_][i]
                        top = max(q['hi80'][i], q['hi80'][ten]) if falls and i > ten else q['hi80'][i]
                        half = 0.505 * 10 ** (math.floor(math.log10(max(0.5, z))) - (1 if top > 3 * q['lo80'][i] else 2))       # half of the last digit that is written
                        assert abs(c[k_][i] - max(0.5, z)) <= half, (s['id'], c['from'], k_, i, c[k_][i], z)
                        still_ += falls and i > ten and c[k_][i] > q[k_][i] + 0.1
            else:
                assert 'turns' not in c
            for k, h in enumerate(H):                         # the few digits in the file must tell the same story as the full numbers
                t = at(c['from'] + h)
                if t is not None and k < shown:
                    judged += 1
                    seen = min(99.5, max(0.5, t)) if homes else t
                    flips += (c['lo80'][k] <= t <= c['hi80'][k]) != (q['lo80'][k] <= seen <= q['hi80'][k])
        # every sentence starts with the way its forecast goes, in homes at every starting year, elsewhere at the last one
        w, say = None, {y: w for y, w in s['says']}
        for c in s['casts'] if homes else s['casts'][-1:]:
            w = say.get(c['from'], w)
            m, now = c['mid'][ten], at(c.get('known', c['from']))
            told += 1
            if m is None:
                assert w.startswith('Hard to say'), (s['id'], c['from'], w)
            elif w.startswith('Hardly any change'):
                assert abs(m - now) < 1.05 if homes else abs(m / now - 1) < 0.0105, (s['id'], c['from'], now, m, w)
            else:
                assert re.match('Up|Down', w) and w.startswith('Up') == (m > now), (s['id'], c['from'], now, m, w)
            if homes and 'the same job' in w:                 # and a rival is named only where it pushes that way
                assert (c['why'][-2] <= 0) == ('it does the same job' not in w) or c['why'][-2] == 0, (s['id'], c['from'], w)
    assert flips < 0.005 * judged and turned > 5, (flips, judged, turned)
    said = {q['id'] for q in P['said']}
    assert len(P['said']) == 26 and all(q['url'].startswith('http') for q in P['said'])
    assert all('prices of 2021' in q['note'] for q in P['said'] if q['id'] in ('samuelson-soviet-1961', 'kahn-japan-1970'))      # two counts of one economy never stand side by side without a word
    assert len(P['events']) == 8 and all(e['line'] and ('hardly luck' in e['verdict']) == (e['better'][1] is not None and e['better'][1] > 0) for e in P['events'])
    assert P['shares']['verdict'] and P['top']['verdict'] and P['moves']['verdict']
    E = P['examples']
    known = set(ids) | {x['id'] for x in P['shocks']}
    assert len(E) == 10 and all(e['hit'] in ('inside', 'near', 'miss') and (e['said'] is None or e['said'] in said) and set(e['series']) <= known for e in E)
    assert E == load('examples.json')
    with open(HERE + '../examples.json', encoding='utf-8') as x:
        first = json.load(x)
    assert [{k: e[k] for k in f} for e, f in zip(E, first)] == first and all(e['engine2'] and e['hit2'] in ('inside', 'near', 'miss') and e['changed'] for e in E), 'the first answers stand as they were'
    L = {q['id']: q for q in P['laws']}
    M = {(r['laws'][0], r['group']): r for r in load('trials/main.json') + load('trials/here.json')}       # homes: the form that the engine uses
    assert set(L) == {'replace', 'learn', 'compete', 'erode', 'big', 'run', 'survive', 'ground', 'return'} and {k for k, q in L.items() if q['helps']} == {'replace', 'big'}
    assert {k for k, r in M.items() if r['helps']} == {('replace', 'adopt')}
    for k, q in L.items():
        assert q['lines'] > 0 and q['words'] and (not q['helps'] or q['range'][0] > 0), k
        assert (q['with'] < q['without']) == (q['gain'] > 0), k
    PLACE = {'things in American homes that have a rival': 'adopt', 'world energy by source': 'energy', 'technologies of which we know how many were made': 'tech', 'sources of energy with a price': 'energy', 'American industries': 'industry', 'states, output per person': 'state', 'lands, output per person': 'land'}
    rows = 0
    for k in ('replace', 'learn', 'compete', 'erode', 'ground'):              # misses, gain and range of a row are of the same distances, 1 to 10 years, each counting the same
        for q in [L[k], *L[k]['alsoTried']]:
            r = M[k, PLACE[q['where']]]['own']
            pairs = [(r['by'][str(h)]['mean_first'], r['by'][str(h)]['mean_new']) for h in (1, 2, 3, 5, 7, 10)]
            plain = (lambda x: x) if q['unit'] == 'points' else (lambda x: 100 * (math.exp(x) - 1))
            digit = 0.0051 if q['unit'] == 'points' else 0.051
            assert q['ahead'] == 10 and abs(plain(sum(a for a, _ in pairs) / 6) - q['without']) < digit and abs(plain(sum(b for _, b in pairs) / 6) - q['with']) < digit, (k, q['where'])
            assert abs(100 * sum(1 - b / a for a, b in pairs) / 6 - q['gain']) < 0.051 and abs(r['near']['low'] - q['range'][0]) < 0.051 and abs(r['near']['high'] - q['range'][1]) < 0.051 and q['range'][0] <= q['gain'] <= q['range'][1], (k, q['where'])
            rows += 1
    for k in ('big', 'run', 'survive', 'return'):                             # odds: the gain must follow from the two misses, as far as four digits can tell
        assert abs(100 * (1 - L[k]['with'] / L[k]['without']) - L[k]['gain']) < 0.6, k
    assert rows == 10
    return f"predict.json: {size:,} bytes, {len(ids)} lines, {n:,} forecasts, ranges in order, parts add up (for changes below 20% rounding leaves a gap of at most {off:.1f} points), {flips} of {judged:,} verdicts change by rounding, {len(said)} sayings, {len(E)} examples, {len(P['laws'])} laws, {sum(q['helps'] for q in P['laws'])} of which help; {told} sentences go the way of their forecast; {turned} forecasts for falling things that rise again are marked, and their {empty} numbers after the lowest point are left out; {still_} upper edges stand still more than ten years ahead"


def documents():
    t = open(HERE + 'LAWS.md', encoding='utf-8').read()
    assert not re.search('[\u2013\u2014]', t)
    at = [int(a) * 60 + int(b) for a, b in re.findall(r'^\* \*\*(\d\d):(\d\d)\*\*', t, re.M)]
    assert at == sorted(at) and len(at) > 15, 'the log is not in the order of the clock'
    assert all(q in t for q in ('# Part 1.', '# Part 2. The log', '# Part 3.', '# Part 4.'))
    return f"LAWS.md: {t.count(chr(10))} lines, {len(at)} entries in the log, in the order of the clock"


if __name__ == '__main__':
    R, P = load('results.json'), load('predict.json')
    B = do_states(Data(), loo=False)[0]
    pick = {b.g.id: b for b in B}
    state = next(g for g in R['groups'] if g['judge']['id'] == 'state')
    old = [c for c in state['casts'] if any(q['start'] == 1990 for q in c['casts'])]
    house = next(g for g in R['groups'] if g['judge']['id'] == 'adopt')['casts']
    for t in (plan, lambda: unchanged(R), lambda: peeking(R, P), lambda: homes_by_hand(house), trials_again, lambda: forecast_by_hand(old), lambda: ranges_by_hand([pick['state'], pick['land']], old), lambda: scores_by_hand(pick['state'], state['judge']), lambda: export(P), documents):
        print('ok ', t(), flush=True)
