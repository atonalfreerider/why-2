"""A third count, for all 13 groups. Written by the critic of this round to break it, and taken over because it covers more than second.py: averages, misses, gains and the five questions of every group.
It reads the raw files (and the engine's own forecasts from tables.npz, because they are the thing averaged) and imports nothing from the other programs. Everything is in plain dictionaries: line -> {year: value on the even scale}.
Changed since: paths, and the counts of homes that were filled in later, which are found again here.
Not counted here: ranges (second.py does some), and the engine's own forecasts (../laws/check.py does some).      Run after average.py: python3 recount.py"""
import bisect
import collections
import json
import math
import os
import time
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
P = HERE + '../'
HH = [1, 2, 3, 5, 7, 10, 15, 20, 25]


def load(f):
    with open(f, encoding='utf-8') as x:
        return json.load(x)


def economy(d=os.environ.get('REPO', HERE)):
    """the app's own numbers: look in every folder from here to the top"""
    while True:
        d = d.rstrip('/')
        if os.path.exists(d + '/Assets/Resources/Data/economy/industries.json'):
            return d + '/Assets/Resources/Data/economy/'
        assert d, 'the numbers of the app are not above this folder'
        d = os.path.dirname(d)


ECO = economy()


def raw():
    S = {}
    for f in ('series.json', 'engine-extra.json'):
        for s in load(P + 'data/' + f)['series']:
            if s['group'] == 'births' and '.un' in s['id']:
                continue
            S[s['id']] = s
    return S


def pts(s, lo=-9999, hi=9999):
    return {int(y): float(v) for y, v in s['points'] if v is not None and y == int(y) and lo <= y <= hi}


CUT63 = {'banking', 'finance', 'insurance', 'legal', 'professional', 'other_services', 'software', 'internet', 'media_telecom', 'federal', 'state_local'}
KNOTS = [1969, 1975, 1980, 1985, 1990, 1997, 2002, 2007, 2012, 2017]


def lines():
    """group -> (kind of unit, {line: {year: value}}, {line: {year: year in which the number was known}}, set of drawn (line, year))"""
    S = raw()
    G, KNOWN, REAL = {}, {}, {}
    st = [i[:3] for i, s in S.items() if s['group'] == 'state' and i.endswith('.people')]
    la = [i[:-9] for i in S if i.endswith('.z.output')]
    lg = lambda d: {y: math.log(v) for y, v in d.items() if v > 0}
    for tag, ids, out, ppl in (('', st, '{}.own', '{}.people'), ('land', la, '{}.z.output', '{}.z.people')):
        a = {i: lg(pts(S[out.format(i)], 1900, 2025)) if out.format(i) in S else {} for i in ids}
        b = {i: lg(pts(S[ppl.format(i)], 1900, 2025)) for i in ids}
        n = ('state', 'people', 'total') if not tag else ('land', 'land_people', 'land_total')
        G[n[0]], G[n[1]] = a, b
        G[n[2]] = {i: {y: a[i][y] + b[i][y] - math.log(1000) for y in a[i] if y in b[i]} for i in ids}
    I = load(ECO + 'industries.json')
    gdp, de = ({int(y): v for y, v in I[k]} for k in ('gdp', 'deflator'))
    G['industry'], G['industry_size'], known = {}, {}, {}
    for i in I['industries']:
        v = {int(y): x for y, x in i['valueAdded'] if x is not None and x >= 0.5 and 1947 <= y <= 2025}
        G['industry'][i['id']] = {y: math.log(100 * x / gdp[y]) for y, x in v.items() if y in gdp}
        G['industry_size'][i['id']] = {y: math.log(100 * x / gdp[y]) + math.log(gdp[y] / de[y]) for y, x in v.items() if y in gdp and y in de}
        k = {}
        for y in v:
            w = y
            if i['id'] in CUT63 and y < 1963:
                w = 1963
            if i['id'] in ('software', 'media_telecom'):
                for a, b in zip(KNOTS, KNOTS[1:]):
                    if a < y < b:
                        w = b
            k[y] = w
        known[i['id']] = k
    KNOWN['industry'] = KNOWN['industry_size'] = known
    # technologies: up is better; records stand up to ten years
    G['tech'], KNOWN['tech'] = {}, {}
    shown = set()
    for i, s in S.items():
        if s['group'] not in ('tech', 'tech_more'):
            continue
        if s['group'] == 'tech':
            shown.add(i)
        sg = 1 if s['better'] == 'up' else -1
        d = {y: sg * v for y, v in lg(pts(s, 1800, 2026)).items()}
        k = {y: y for y in d}
        if 'so far' in s['unit']:
            ys = sorted(d)
            e, kk = {}, {}
            for a, b in zip(ys, ys[1:] + [None]):
                for y in range(a, min(a + 10, 2026) + 1):
                    if b is not None and y >= b:
                        break
                    e[y] = d[a]
                    kk[y] = a if y == a else (b if b is not None else 10 ** 6)
            d, k = e, kk
        G['tech'][i], KNOWN['tech'][i] = d, k
    # homes
    H_ = {int(y): v for y, v in load(ECO + 'history.json')['series']['households']['points'] if v is not None and y == int(y)}
    G['adopt'], KNOWN['adopt'] = {}, {}
    for i, s in S.items():
        if s['group'] != 'adopt':
            continue
        per = None
        if s['unit'] in ('thousand phones', 'thousand people'):
            per = H_
        if i == 'adopt.videotex_uk':
            per = {y: v / 2.6 for y, v in pts(S['GBR.people']).items()}
        if i == 'adopt.videotex_fr':
            per = {y: v / 2.6 for y, v in pts(S['FRA.people']).items()}
        d = {}
        for y, v in pts(s, 1860, 2026).items():
            if per is not None:
                q = [per[y - a] for a in range(6) if y - a in per]
                if not q:
                    continue
                v = v / 10 / q[0]
            p = min(99.5, max(0.5, v)) / 100
            d[y] = math.log(p / (1 - p))
        G['adopt'][i], KNOWN['adopt'][i] = d, {y: y for y in d}
        for a, b in ruled(pts(s)):
            KNOWN['adopt'][i].update({y: b for y in range(a + 1, b)})
    G['energy'] = {i: lg(pts(s, 1800, 2025)) for i, s in S.items() if s['group'] == 'energy'}
    world = pts(S['world.usd'])
    rich = ['money.top1', 'money.top1.fed'] + [i for i, s in S.items() if s['group'] == 'rich' and i.endswith('.top1')]
    G['wealth'] = {i: lg(pts(S[i], 1870, 2026)) for i in rich}
    G['billionaires'] = {'money.billionwealth': {y: math.log(100 * v / world[y]) for y, v in pts(S['money.billionwealth'], 1870, 2026).items() if y in world}, 'money.billionaires': lg(pts(S['money.billionaires'], 1870, 2026))}
    for g in G:
        KNOWN.setdefault(g, {i: {y: y for y in d} for i, d in G[g].items()})
    return G, KNOWN, shown


def ruled(d):
    """stretches drawn with a ruler: at least four yearly steps of one size, more than 0.2 points each, none off by more than 0.05 and no point off the line by more than 0.11 (numbers are printed with one digit)"""
    def fits(a, b):
        if any(y not in d for y in range(a, b + 1)):
            return False
        line = np.linspace(d[a], d[b], b - a + 1)
        v = np.array([d[y] for y in range(a, b + 1)])
        s = (d[b] - d[a]) / (b - a)
        return abs(s) > 0.2 + 1e-9 and np.abs(np.diff(v) - s).max() <= 0.0501 and np.abs(v - line).max() <= 0.11
    out, a = [], min(d)
    while a <= max(d) - 4:
        b = a + 3
        while fits(a, b + 1):
            b += 1
        if b > a + 3:
            out.append((a, b))
            a = b
        else:
            a += 1
    return out


def pace(d, y, L):
    lo, hi = {10: (5, 15), 5: (2, 8)}[L]
    for k in sorted(range(lo, hi + 1), key=lambda k: (abs(k - L), -k)):
        if y - k in d:
            return (d[y] - d[y - k]) / k
    return None


def pct(v):
    return 100 / (1 + math.exp(-v))


T90 = {2: 6.314, 3: 2.920, 4: 2.353, 5: 2.132, 6: 2.015, 7: 1.943, 8: 1.895}


def gain(rows, dist, L):
    """rows: (line, year, h, miss a, miss b)"""
    A, B, n = collections.Counter(), collections.Counter(), collections.Counter()
    for _, y, h, a, b in rows:
        A[h] += a; B[h] += b; n[h] += 1
    ds = [h for h in dist if n[h]]
    if not ds:
        return None
    r = {h: A[h] / B[h] for h in ds}
    g = 100 * (1 - np.mean([r[h] for h in ds]))
    by = collections.defaultdict(float)
    for _, y, h, a, b in rows:
        if h in ds:
            by[y] -= 100 * (a - r[h] * b) / B[h] / len(ds)
    ys = sorted(by)
    q = len(ys) // L
    if q < 3:
        return g, None, None, q
    s = [sum(by[y] for y in z) for z in np.array_split(ys, q)]
    w = T90[q] * np.std(s, ddof=1) * math.sqrt(q)
    return g, g - w, g + w, q


G, KNOWN, shown = lines()
T = np.load(HERE + 'tables.npz')
A = load(HERE + 'average.json')['questions']
VOTE = ['people', 'state', 'total', 'land_people', 'land', 'land_total', 'industry', 'industry_size', 'tech', 'adopt', 'energy', 'wealth', 'billionaires']


def cases(g):
    src = 'wealth' if g == 'billionaires' else g
    ids = [str(i) for i in T[src + '/ids']]
    y0, E, M, W = int(T[src + '/y0']), T[src + '/engine'], T[src + '/average'], T[src + '/half']
    homes = g == 'adopt'
    out, gapmax, n = [], 0, 0
    for r, i in enumerate(ids):
        if i not in G[g]:
            continue
        d, kn = G[g][i], KNOWN[g][i]
        for y, v in d.items():
            p = pace(d, y, 5 if homes else 10)
            for k, h in enumerate(HH):
                e = E[r, y - y0, k]
                if e != e:
                    continue
                assert p is not None
                still, last, half = v, v + p * h, v + p * h / 2
                avg = (e + still + last + half) / 4
                gapmax = max(gapmax, abs(avg - M[r, y - y0, k])); n += 1
                if g == 'tech' and i not in shown:
                    continue
                if y < 1950 or y + h not in d or (kn[y] > y and g != 'tech') or kn[y + h] > 2026:
                    continue
                t = d[y + h]
                out.append(dict(i=i, y=y, h=h, t=t, e=e, a=avg, still=still, last=last, half=half, w=W[r, y - y0, k], now=v, p=p))
    return out, gapmax, n


def miss(x, t, homes):
    return abs(pct(x) - pct(t)) if homes else abs(x - t)


def show(x, t, homes):
    return abs(pct(x) - pct(t)) if homes else 100 * math.expm1(min(20, abs(x - t)))


if __name__ == '__main__':
    t0, total, trials, worst = time.time(), 0, 0, 0.0
    for g in VOTE:
        R, gap, n = cases(g)
        homes = g == 'adopt'
        q = A[g]
        rows = [(c['i'], c['y'], c['h'], miss(c['a'], c['t'], homes), miss(c['e'], c['t'], homes)) for c in R]
        near, far, last = gain(rows, HH[:6], 15), gain(rows, HH, 20), gain(rows, HH[6:], 20)
        wo = {}
        for i in sorted({r[0] for r in rows}):
            z = [r for r in rows if r[0] != i]
            a, b = gain(z, HH[:6], 15), gain(z, HH, 20)
            if a and b:
                wo[i] = (a[0], b[0])
        w1, w2 = (min(wo, key=lambda i: wo[i][k]) for k in (0, 1)) if wo else (None, None)
        # the picker
        pk = []
        for h in HH:
            z = sorted((KNOWN[g][i][y + h], a, b) for i, y, hh, a, b in rows if hh == h)
            when = [x[0] for x in z]
            ca, cb = np.cumsum([0] + [x[1] for x in z]), np.cumsum([0] + [x[2] for x in z])
            for i, y, hh, a, b in rows:
                if hh == h:
                    c = bisect.bisect_right(when, y)
                    pk.append((i, y, h, a if c / h >= 10 and ca[c] < cb[c] else b, b))
        p1, p2 = gain(pk, HH[:6], 15), gain(pk, HH, 20)
        ten = [c for c in R if c['h'] == 10]
        med = {k: float(np.median([show(c[k], c['t'], homes) for c in ten])) for k in ('e', 'a', 'still', 'last', 'half')}
        mean = {k: float(np.mean([miss(c[k], c['t'], homes) for c in ten])) for k in ('e', 'a', 'still', 'last', 'half')}
        f = lambda x: 'none' if x is None else f'{x[0]:+.1f}' + ('' if x[1] is None else f' ({x[1]:+.1f} to {x[2]:+.1f}; {x[3]})')
        yes = [bool(z) for z in [near[1] is not None and near[1] > 0, far[0] > 0, min(v[0] for v in wo.values()) > 0 and min(v[1] for v in wo.values()) > 0, p1[0] > 0 and p2[0] > 0, last[0] >= 0]]
        print(f"{g:<14} trials {len(R)} (average.json: {q['trials']}) avg gap {gap:.0e} of {n} | 10y mid e/a/still/last/half {med['e']:.1f}/{med['a']:.1f}/{med['still']:.1f}/{med['last']:.1f}/{med['half']:.1f} | mean e/a {mean['e']:.4f}/{mean['a']:.4f} | 1-10 {f(near)} | 1-25 {f(far)} | 15-25 {f(last)} | without {wo[w1][0]:+.1f} {w1} / {wo[w2][1]:+.1f} {w2} | picker {p1[0]:+.1f}/{p2[0]:+.1f} | {['no', 'yes'][yes[0]]},{['no', 'yes'][yes[1]]},{['no', 'yes'][yes[2]]},{['no', 'yes'][yes[3]]},{['no', 'yes'][yes[4]]}")
        d = [near[0] - q['near']['gain'], far[0] - q['far']['gain'], last[0] - q['last']['gain'], p1[0] - q['picked']['near']['gain'], p2[0] - q['picked']['far']['gain'], wo[w1][0] - q['without']['near'][0], wo[w2][1] - q['without']['far'][0]]
        for x, y in ((near, q['near']), (far, q['far']), (last, q['last'])):
            assert (x[1] is None) == (y['low'] is None), g
            d += [0.0] if x[1] is None else [x[1] - y['low'], x[2] - y['high']]
        b = q['by']['10']
        d += [med[k] - b['middle'][n] for k, n in (('e', 'engine'), ('a', 'average'), ('still', 'still'), ('last', 'trend'), ('half', 'half'))] + [mean['e'] - b['mean']['engine'], mean['a'] - b['mean']['average']]
        have = [c for c in ten if c['w'][0] == c['w'][0]]                                # some forecasts of the first years have no range yet
        d += [100 * np.mean([abs(c['a'] - c['t']) <= c['w'][0] + 1e-12 for c in have]) - b['inside80']]
        assert len(R) == q['trials'] and gap < 1e-9 and max(map(abs, d)) < 1e-6 and yes == list(q['answers'].values()), (g, len(R), q['trials'], gap, max(map(abs, d)), yes)
        total, trials, worst = total + n, trials + len(R), max(worst, max(map(abs, d)))
    with open(HERE + 'recount.json', 'w', encoding='utf-8') as f:
        json.dump(dict(groups=len(VOTE), averages=total, trials=trials, largestGap=worst, filledIn=sum(k > y for d in KNOWN['adopt'].values() for y, k in d.items())), f)
    print(f"counted a third time: {total:,} averages, {trials:,} scored forecasts and the five questions of all {len(VOTE)} groups; the same as in average.json, largest gap {worst:.0e}; {time.time() - t0:.0f} seconds")
