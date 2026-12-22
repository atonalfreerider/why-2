"""A second program, written from the words of ../COMBINE-PLAN.md, of ../METHOD.md (the simple guesses, the units, the groups) and of the description of `bands` in engine.py (the ranges).
It shares no line of code with average.py, backtest.py or engine.py. It reads the raw data files with plain loops. The engine's own forecasts are taken from a table (tables.npz); they are the thing averaged, not the thing tested here.
It counts again:
  1 the average of every line, year and distance, for output per person of states and lands, things in homes, sources of energy and wealth
  2 the ranges of some years, for states, lands, homes and energy, but only at distances that stand on enough misses of their own. Ranges that are borrowed from nearer distances are not counted again anywhere
  3 the five questions of the plan, for states, lands, homes and energy
and compares with tables.npz and average.json. All 13 groups, without ranges: recount.py.   Run after average.py: python3 second.py"""
import bisect
import json
import math
import os
import time

HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
AHEAD = (1, 2, 3, 5, 7, 10, 15, 20, 25)
STUDENT = {2: 6.314, 3: 2.920, 4: 2.353, 5: 2.132, 6: 2.015}                      # for a 90% range, by number of stretches


def app():
    """where the app keeps its numbers: in the first folder above this file that has them (or in the folder named by REPO)"""
    d, rest = os.environ.get('REPO', HERE).rstrip('/'), 'Assets/Resources/Data/economy/'
    while not os.path.isdir(f'{d}/{rest}'):
        d = d[:d.rindex('/')]
    return f'{d}/{rest}'


def read():
    s = {}
    for f in ('series.json', 'engine-extra.json'):
        with open(HERE + '../data/' + f, encoding='utf-8') as x:
            for q in json.load(x)['series']:
                s[q['id']] = q
    with open(app() + 'history.json', encoding='utf-8') as x:
        s['homes'] = dict(points=json.load(x)['series']['households']['points'])
    return s


def yearly(q, last=2026):
    out = {}
    for y, v in q['points']:
        if y == int(y) and y <= last and v is not None and v > 0:
            out[int(y)] = float(v)
    return out


def groups(S, ids):
    """group -> line -> {year: number in the unit in which the group is reckoned}"""
    out = {}
    for g in ('state', 'land'):
        key = '.own' if g == 'state' else '.z.output'                             # the 20 lands of the app, some of them made of many countries, have their own lines
        out[g] = {i: {y: math.log(v) for y, v in yearly(S[i + key], 2025).items() if y >= 1900} for i in ids[g]}
    out['energy'] = {i: {y: math.log(v) for y, v in yearly(S[i], 2025).items()} for i in ids['energy']}
    homes = yearly(S['homes'])
    out['adopt'] = {}
    for i in ids['adopt']:
        unit, d = S[i]['unit'], yearly(S[i])
        per = homes if unit in ('thousand phones', 'thousand people') else {y: v / 2.6 for y, v in yearly(S['GBR.people']).items()} if i == 'adopt.videotex_uk' else {y: v / 2.6 for y, v in yearly(S['FRA.people']).items()} if i == 'adopt.videotex_fr' else None
        line = {}
        for y, v in d.items():
            if per is not None:
                k = next((per[y - a] for a in range(6) if y - a in per), None)
                if k is None:
                    continue
                v = v / 10 / k
            p = min(99.5, max(0.5, v)) / 100
            line[y] = math.log(p / (1 - p))                                     # "have it" against "have it not"
        out['adopt'][i] = line
    world = yearly(S['world.usd'])
    out['wealth'] = {}
    for i in ids['wealth']:
        d = yearly(S[i])
        out['wealth'][i] = {y: math.log(100 * v / world[y]) if i == 'money.billionwealth' else math.log(v) for y, v in d.items() if i != 'money.billionwealth' or y in world}
    return out


def filled_in(d):
    """Counts of homes on a dead straight line, which the source drew in later: four or more equal yearly steps in a row, each larger than 0.2 points, up to rounding (0.05 in a step, 0.11 from the line).
    {year between the two ends: year of the later end, the first in which anybody could know it}"""
    late, first = {}, min(d)
    while first < max(d):
        last = None
        for end in range(first + 1, max(d) + 1):
            if end not in d:
                break
            n = end - first
            a = (d[end] - d[first]) / n
            if n >= 4:
                if abs(a) <= 0.2 + 1e-9 or any(abs(d[y + 1] - d[y] - a) > 0.0501 or abs(d[y] - d[first] - a * (y - first)) > 0.11 for y in range(first, end)):
                    break
                last = end
        if last:
            late.update({y: last for y in range(first + 1, last)})
        first = last or min((y for y in d if y > first), default=max(d))
    return late


def last_pace(d, y, far=10):
    """the average of the last 10 years (at least 5, at most 15), for homes of the last 5 (at least 2, at most 8): from the known year nearest to that, the older one if two are as near"""
    lo, hi = (5, 15) if far == 10 else (2, 8)
    best = None
    for back in range(lo, hi + 1):
        if y - back in d:
            k = (abs(back - far), -back)
            if best is None or k < best[0]:
                best = (k, back)
    return None if best is None else (d[y] - d[y - best[1]]) / best[1]


def averages(lines, engine, homes):
    """line -> (year, distance) -> the plain average of: the engine, nothing changes, the last pace, half of it"""
    out = {}
    for i, d in lines.items():
        out[i] = {}
        for y, v in d.items():
            p = last_pace(d, y, 5 if homes else 10)
            for h in AHEAD:
                e = engine.get((i, y, h))
                if e is None:
                    continue
                four = [e, v] + ([v + p * h, v + p * h / 2] if p is not None else [])
                out[i][y, h] = sum(four) / len(four)
    return out


# ---------------------------------------------------------------- ranges
def middle(x):
    x = sorted(x)
    n = len(x)
    return x[n // 2] if n % 2 else (x[n // 2 - 1] + x[n // 2]) / 2


def wobble(d, y, least, late):
    """spread of the yearly changes round their own average over the last 20 years; a change over g years counts as one step of size change / root g. Only numbers that were known by then"""
    k = [q for q in sorted(d) if late.get(q, q) <= y]
    steps = [(d[b] - d[a], b - a) for a, b in zip(k, k[1:]) if b > y - 20]
    if len(steps) < least:
        return None
    total, years = sum(c for c, _ in steps), sum(g for _, g in steps)
    return math.sqrt(max(0.0, (sum(c * c / g for c, g in steps) - total * total / years) / (len(steps) - 1)))


def slope(x, y, weight):
    """how much more a rough line misses: a straight line through log miss over log roughness, pulled toward nothing with the weight of 20 cases; far-off ones count less (three rounds)"""
    u = [weight] * len(x)
    for turn in range(4):
        s, sx, sy = sum(u), sum(a * b for a, b in zip(u, x)), sum(a * b for a, b in zip(u, y))
        sxx, sxy = sum(a * b * b for a, b in zip(u, x)), sum(a * b * c for a, b, c in zip(u, x, y))
        w = (sxy - sx * sy / s) / (sxx + 20 - sx * sx / s)
        c = (sy - w * sx) / s
        off = [abs(b - w * a - c) for a, b in zip(x, y)]
        cut = 1.345 * 1.4826 * middle(off)
        u = [weight * min(1.0, cut / max(o, 1e-300)) for o in off]
    return w


def ranges(pool, said, asked, year, least, late, teach=lambda i, y: True, dist=AHEAD):
    """half widths for the asked lines in that year, for all distances that stand on their own misses. pool: lines that teach (each country once); teach: which of their starting years may;
    late: for every line the numbers that were filled in later. Such a number teaches nothing as a start, and as an outcome only from the year in which it was known"""
    first = min(min(d) for d in pool.values() if d)
    rough = {}
    for y in range(first, year + 1):
        w = {i: wobble(d, y, least, late.get(i, {})) for i, d in {**asked, **pool}.items()}
        known = [w[i] for i in pool if w[i] is not None]
        if known:
            m = middle(known)
            rough[y] = {i: 0.5 * (m if v is None else v) + 0.5 * m for i, v in w.items()}
    out, wide = {}, {}
    for h in dist:
        cases = [(y, abs(said[i][y, h] - d[y + h]), math.log(rough[y][i])) for i, d in pool.items() for y in d if y + h in d and late.get(i, {}).get(y + h, y + h) <= year and (y, h) in said[i]
                 and y not in late.get(i, {}) and y in rough and rough[y][i] > 0 and teach(i, y)]
        long, starts = max(h, 5), len({c[0] for c in cases})
        if len(cases) / h < 10 or starts / long < 2:
            break                                                                # from here on the rule borrows; not counted again here
        some = [(x, math.log(e)) for _, e, x in cases if e > 1e-12]
        mean = sum(x for x, _ in some) / len(some)
        sd = math.sqrt(sum((x - mean) ** 2 for x, _ in some) / len(some))
        power = min(1.0, max(0.0, slope([(x - mean) / sd for x, _ in some], [e for _, e in some], 1 / h) / sd))
        miss = [e / math.exp(power * x) for _, e, x in cases]
        part = [(year - h - c[0]) // long for c in cases]                         # stretches of time, counted back from the last start
        order, by = sorted(miss), {}
        for m, z in zip(miss, part):
            by.setdefault(z, []).append(m)
        for z in by:
            by[z].sort()
        share = sorted((bisect.bisect_right(order, m) - bisect.bisect_right(by[z], m)) / (len(miss) - len(by[z])) for m, z in zip(miss, part))
        for k, promise in enumerate((0.8, 0.5)):
            level = min(1.0, share[math.ceil(promise * len(miss)) - 1] + 1 / len(miss))
            size = order[math.ceil(level * len(miss) - 1e-9) - 1]
            for i in asked:
                if year in asked[i] and (year, h) in said[i]:
                    wide[i, k] = max(wide.get((i, k), 0.0), size * rough[year][i] ** power)          # never narrower farther ahead
                    out[i, h, k] = wide[i, k]
    return out


# ---------------------------------------------------------------- the five questions
def trials(lines, said, engine, homes, late):
    """line, year, distance, miss of the average, miss of the engine, year in which the truth was known. A start that was filled in later is not scored"""
    show = (lambda v: 100 / (1 + math.exp(-v))) if homes else (lambda v: v)
    return [(i, y, h, abs(show(a) - show(lines[i][y + h])), abs(show(engine[i, y, h]) - show(lines[i][y + h])), late.get(i, {}).get(y + h, y + h))
            for i, q in said.items() for (y, h), a in q.items() if y >= 1950 and y + h in lines[i] and y not in late.get(i, {})]


def gain(rows, dist, long):
    """by how many % the average miss of the first is smaller, every distance counting the same; the range from separate stretches of time"""
    A, B, by = dict.fromkeys(dist, 0.0), dict.fromkeys(dist, 0.0), {}
    for i, y, h, a, b, _ in rows:
        if h in A:
            A[h] += a
            B[h] += b
            q = by.setdefault(y, {}).setdefault(h, [0.0, 0.0])
            q[0] += a
            q[1] += b
    dist = [h for h in dist if B[h] > 0]
    r = {h: A[h] / B[h] for h in dist}
    out = 100 * (1 - sum(r.values()) / len(r))
    years = sorted(by)
    n = len(years) // long
    if n < 3:
        return out, None, None
    adds = [-100 * sum((by[y][h][0] - r[h] * by[y][h][1]) / B[h] for h in dist if h in by[y]) / len(dist) for y in years]
    at, sums = 0, []
    for z in range(n):
        c = len(years) // n + (z < len(years) % n)
        sums.append(sum(adds[at:at + c]))
        at += c
    m = sum(sums) / n
    w = STUDENT[n] * math.sqrt(sum((x - m) ** 2 for x in sums) / (n - 1)) * math.sqrt(n)
    return out, out - w, out + w


def picker(rows):
    """in every year and for every distance: the one with the smaller sum of misses in all forecasts that have ended, the engine until ten separate cases have"""
    out = []
    for h in AHEAD:
        mine = sorted((k, a, b) for i, y, d, a, b, k in rows if d == h)
        ends = [e for e, _, _ in mine]
        sa, sb = [0.0], [0.0]
        for _, a, b in mine:
            sa.append(sa[-1] + a)
            sb.append(sb[-1] + b)
        for i, y, d, a, b, k in rows:
            if d == h:
                c = bisect.bisect_right(ends, y)
                out.append((i, y, h, a if c / h >= 10 and sa[c] < sb[c] else b, b, k))
    return out


if __name__ == '__main__':
    import numpy as np                                                          # only to open the table
    t0 = time.time()
    T = np.load(HERE + 'tables.npz')
    ids = {g: [str(i) for i in T[f'{g}/ids']] for g in ('state', 'land', 'energy', 'adopt', 'wealth')}
    S = read()
    lines = groups(S, ids)
    late = {i: filled_in({int(y): v for y, v in S[i]['points'] if y == int(y)}) for i in ids['adopt']}
    engine, there, bands = {}, {}, {}
    for g in ids:
        y0, E, M, W = int(T[f'{g}/y0']), T[f'{g}/engine'].tolist(), T[f'{g}/average'].tolist(), T[f'{g}/half'].tolist()
        engine[g], there[g], bands[g] = {}, {}, {}
        for i, a, b, c in zip(ids[g], E, M, W):
            for t in range(len(a)):
                for k, h in enumerate(AHEAD):
                    if a[t][k] == a[t][k]:
                        engine[g][i, y0 + t, h], there[g][i, y0 + t, h], bands[g][i, y0 + t, h] = a[t][k], b[t][k], c[t][k]
    said, n, worst = {}, 0, 0.0
    for g in ids:
        said[g] = averages(lines[g], engine[g], g == 'adopt')
        mine = {(i, y, h): v for i, q in said[g].items() for (y, h), v in q.items()}
        assert mine.keys() == there[g].keys(), (g, len(mine), len(there[g]))
        gap = max(abs(mine[k] - there[g][k]) for k in mine)
        print(f'averages of {g:<7} {len(mine):>7,} counted again, largest gap {gap:.0e}')
        n, worst = n + len(mine), max(worst, gap)
    assert worst < 1e-9
    out = dict(averages=n, averageGap=worst, filledIn=sum(map(len, late.values())))

    n, worst, years = 0, 0.0, {}
    seen = set(ids['state'])
    both = {('state', i): d for i, d in lines['state'].items()} | {('land', i): d for i, d in lines['land'].items() if i not in seen}
    everybody = {(g, i): d for g in ('state', 'land') for i, d in lines[g].items()}
    talk = {(g, i): q for g in ('state', 'land') for i, q in said[g].items()}
    for y in (1990, 2010, 2025):
        years.setdefault('state and land', []).append((y, ranges(both, talk, everybody, y, 5, {})))
    for g, least, when in (('adopt', 3, (1995, 2010, 2025)), ('energy', 5, (2010, 2020, 2025))):
        P, Q, L = {(g, i): d for i, d in lines[g].items()}, {(g, i): q for i, q in said[g].items()}, {(g, i): late.get(i, {}) for i in lines[g]}
        falls = lambda k, y: g == 'adopt' and y in P[k] and (last_pace(P[k], y, 5) or 0) < 0
        for y in when:
            years.setdefault(g, []).append((y, ranges(P, Q, {k: d for k, d in P.items() if not falls(k, y)}, y, least, L)))
            if g == 'adopt':                                                    # things that are falling: from the misses of falling things alone, up to ten years ahead
                years.setdefault('falling homes', []).append((y, ranges(P, Q, {k: d for k, d in P.items() if falls(k, y)}, y, least, L, falls, AHEAD[:6])))
    for name, X in years.items():
        c, gap = 0, 0.0
        for y, W in X:
            for ((g, i), h, k), w in W.items():
                gap = max(gap, abs(w - bands[g][i, y, h][k]) / w)
                c += 1
        print(f"ranges of {name:<15} {c:>6,} counted again ({', '.join(f'{y}: up to {max(h for _, h, _ in W)} years ahead' if W else f'{y}: none' for y, W in X)}), largest gap {gap:.0e} of their width")
        n, worst = n + c, max(worst, gap)
    assert worst < 1e-9 and n >= 200
    out.update(ranges=n, rangeGap=worst)

    with open(HERE + 'average.json', encoding='utf-8') as x:
        Q = json.load(x)['questions']
    near = AHEAD[:6]
    c = 0
    for g in ('state', 'land', 'adopt', 'energy'):
        rows = trials(lines[g], said[g], engine[g], g == 'adopt', late if g == 'adopt' else {})
        q = Q[g]
        assert len(rows) == q['trials'], (g, len(rows), q['trials'])
        p = picker(rows)
        names = sorted({r[0] for r in rows})
        less = lambda dist, long: min((gain([r for r in rows if r[0] != i], dist, long)[0], i) for i in names)
        mine = dict(near=gain(rows, near, 15), far=gain(rows, AHEAD, 20), last=gain(rows, AHEAD[6:], 20), picked=(gain(p, near, 15)[0], gain(p, AHEAD, 20)[0]), without=(less(near, 15), less(AHEAD, 20)))
        want = dict(near=[q['near'][k] for k in ('gain', 'low', 'high')], far=[q['far'][k] for k in ('gain', 'low', 'high')], last=[q['last'][k] for k in ('gain', 'low', 'high')],
                    picked=[q['picked'][k]['gain'] for k in ('near', 'far')], without=[tuple(q['without'][k]) for k in ('near', 'far')])
        for k in mine:
            for a, b in zip(mine[k], want[k]):
                a, b = (a, b) if isinstance(a, tuple) else ((a,), (b,))
                assert all(u == v or abs(u - v) < 1e-6 for u, v in zip(a, b)), (g, k, mine[k], want[k])
                c += 1
        yes = [mine['near'][1] is not None and mine['near'][1] > 0, mine['far'][0] > 0, mine['without'][0][0] > 0 and mine['without'][1][0] > 0, min(mine['picked']) > 0, mine['last'][0] >= 0]
        assert yes == list(q['answers'].values()) and all(yes) == q['passes'], (g, yes)
        print(f"the five questions of {g:<7} from {len(rows):,} forecasts: {', '.join('yes' if v else 'no' for v in yes)}; all numbers as in average.json (1 to 10 years: {mine['near'][0]:+.1f}, {mine['near'][1]:+.1f} to {mine['near'][2]:+.1f})")
    out.update(questionNumbers=c)
    with open(HERE + 'second.json', 'w', encoding='utf-8') as x:
        json.dump(out, x, indent=0)
    print(f"counted again from the words: {out['averages']:,} averages, {out['ranges']:,} ranges, {c} numbers of the five questions, {out['filledIn']} filled-in counts of homes; {time.time() - t0:.0f} seconds")
