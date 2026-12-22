"""A sketch, not a part of the app: the seven Trees of the app's own data as points in one space, to see what becomes of "Where", "Why" and "What next" if they are one world.
Run: python3 make.py            writes avenue.html (open it in a browser; drag to turn, wheel to come nearer, buttons for the forms)
Needs numpy. Reads Assets/Resources/Data/frontier (chain-past, chain, chain-places, field, land). The limbs are drawn more simply than in the app."""
import base64
import json
import math
import os
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
D = HERE + '../../../../Assets/Resources/Data/frontier/'
R = np.random.default_rng(4)
YEARS = [1900, 1929, 1955, 1980, 2000, 2015, 2026]
LEAVES, WOOD = 5200, 6500                                 # points of one Tree
T = lambda year: (year - 1900) / 126
load = lambda f: json.load(open(D + f, encoding='utf-8'))
past, today, field = {m['year']: m for m in load('chain-past.json')['moments']}, load('chain.json'), load('field.json')
trees = {y: past.get(y, today) for y in YEARS}
places = {}
for l in open(D + 'chain-places.txt'):
    if l.startswith('wide'):
        t = l.split()
        places[2026 if t[1] == 'today' else int(t[1])] = {t[i]: (float(t[i + 1]), float(t[i + 2])) for i in range(2, len(t), 3)}
points = []                                               # rows of x, y, w, t, colour, size, kind


def put(x, y, w, t, colour, size, kind=0):
    n = len(x)
    f = lambda v: np.broadcast_to(np.asarray(v, float), n)
    points.append(np.column_stack([f(x), f(y), f(w), f(t), f(colour), f(size), f(kind)]))


def shades(works, gold, n):
    """every leaf and fibre has one pure colour: 0 matter, 1 life, 2 mind, 3 gold"""
    p = np.array(works, float) + 1e-9
    c = R.choice(3, n, p=p / p.sum())
    c[R.random(n) < gold] = 3
    return c


def layout(y):
    N, L = trees[y]['nodes'], trees[y]['links']
    keep = range(len(N)) if y != 2026 else sorted(set(sorted(range(len(N)), key=lambda i: -N[i]['stays'])[:62]) | {i for i, n in enumerate(N) if n['id'] in ('tsmc', 'asml', 'openai', 'anthropic', 'nvidia', 'silicon-wafers', 'silicon-metal', 'servers', 'fabs', 'chips-advanced', 'coal', 'electricity', 'high-purity-quartz')})
    keep = [i for i in keep if N[i]['kind'] != 'person']
    at, total = {}, sum(N[i]['stays'] for i in keep)
    near = {i: [] for i in keep}
    for l in L:
        if l['from'] in near and l['to'] in near:
            near[l['to']].append((l['need'], l['from']))
            near[l['from']].append((.6 * l['need'], l['to']))
    for i in keep:
        p = places[y].get(N[i]['id'])
        at[i] = [p[0], p[1]] if p else None
    loose = [i for i in keep if at[i] is None]
    for i in loose:
        v = N[i]['level']
        at[i] = [R.normal(0, .3), .71 + .47 * v if v > 1 else -.62 - .25 * R.random()]
    rad = {i: max(.07, 1.75 * math.sqrt(N[i]['stays'] / total)) for i in keep}
    for step in range(400):                               # what has no place yet settles between those it deals with, and out of the way of the others
        for i in loose:
            if near[i]:
                s = sum(a for a, _ in near[i]) + .4
                x = sum(a * at[j][0] for a, j in near[i]) / s
                at[i][0] += .08 * ((1.6 if N[i]['level'] == 1 else .8) * x - at[i][0])
            for j in keep:
                dy = at[i][1] - at[j][1]
                gap = (rad[i] + rad[j] + (.16 if at[i][1] > 0 else .3)) - abs(at[i][0] - at[j][0])
                if i != j and abs(dy) < .33 and gap > 0:
                    at[i][0] += .25 * gap * (1 if at[i][0] > at[j][0] or at[i][0] == at[j][0] and i > j else -1)
    return N, keep, at, rad, near, total


def curve(a, b, c, d, u):
    a, b, c, d = (np.array(q, float) for q in (a, b, c, d))
    u = u[:, None]
    return (1 - u) ** 3 * a + 3 * (1 - u) ** 2 * u * b + 3 * (1 - u) * u ** 2 * c + u ** 3 * d


def crown(x, y, r, n):
    """a flat dome of leaves"""
    a, q = R.random(n) * 2 * math.pi, np.sqrt(R.random(n))
    return x + r * q * np.cos(a), y + .42 * r * np.sqrt(1 - q ** 2 * .96) + .05 * r * R.normal(size=n), r * q * np.sin(a)


made = {}
for y in YEARS:
    N, keep, at, rad, near, total = layout(y)
    made[y] = (N, keep, at, rad, total)
    whole = sum(math.sqrt(N[i]['stays'] / total) for i in keep)
    for i in keep:
        n, (x, h), r = N[i], at[i], rad[i]
        part = n['stays'] / total
        k = max(14, int(LEAVES * part))
        g = min(1, n['gold'] / n['stays']) if n['stays'] else 0
        px, py, pw = crown(x, h, r, k)
        put(px, py, pw, T(y), shades(n['works'], g, k), 1.0, 0)
        # wood: from the crown down to the trunk, and through it to the root of what it can least do without
        k = int(WOOD * math.sqrt(part) / whole) + 30
        thick = .30 * math.sqrt(part) + .012
        side = .30 * math.tanh(x / 2.2)
        down = max([(a, j) for a, j in near[i] if at[j][1] < h - .1], default=(0, None))[1]
        u, c = np.sort(R.random(k)), shades(n['works'], 0, k)
        off = R.normal(size=(k, 2)) * thick * (.45 + .55 * R.random((k, 1)))
        if n['level'] == 1:                               # a root comes up into the trunk
            p = curve((x, h), (x * .55, -.45), (side, -.35), (side * .8, .55), u)
        elif down is not None and abs(at[down][0] - x) < 1.5 and at[down][1] > .6:
            q = at[down]
            p = curve((x, h), (x + .1 * (q[0] - x), h - .4 * (h - q[1])), (q[0], q[1] + .35 * (h - q[1])), q, u)
        else:
            p = curve((x, h), (x * .92, h - .75), (side * 1.6 + .25 * x, 1.0), (side * .8, .45), u)
        put(p[:, 0] + off[:, 0], p[:, 1] + .5 * off[:, 1], off[:, 1], T(y), c, .62, 1)
    k = 900                                               # the trunk
    u, a = R.random(k), R.random(k) * 2 * math.pi
    w = .20 + .22 * np.abs(u - .55) ** 1.5 * 3
    put(w * np.cos(a), -.45 + 1.35 * u, w * np.sin(a), T(y), R.choice(3, k, p=[.62, .2, .18]), .62, 1)
    k = 700                                               # the ground
    a, q = R.random(k) * 2 * math.pi, 5.4 * np.sqrt(R.random(k))
    put(q * np.cos(a), R.normal(-.02, .015, k), .5 * q * np.sin(a), T(y), R.choice(2, k, p=[.55, .45]), .4, 2)

for a, b in zip(YEARS, YEARS[1:]):                        # the same thing in two Trees: a strand of grain through the years
    Na, ka, pa, _, sa = made[a]
    Nb, kb, pb, _, sb = made[b]
    ib = {Nb[j]['id']: j for j in kb}
    for i in ka:
        j = ib.get(Na[i]['id'])
        if j is None:
            continue
        part = .5 * (Na[i]['stays'] / sa + Nb[j]['stays'] / sb)
        k = int(30 + 3000 * part * (T(b) - T(a)) / .16)
        u = R.random(k)
        s = u * u * (3 - 2 * u)
        off = R.normal(size=(k, 2)) * (.02 + .16 * math.sqrt(part))
        put(pa[i][0] + s * (pb[j][0] - pa[i][0]) + off[:, 0], pa[i][1] + s * (pb[j][1] - pa[i][1]) + off[:, 1], 0, T(a) + u * (T(b) - T(a)), shades(Nb[j]['works'], 0, k), .5, 3)

N, keep, at, rad, total = made[2026]
odds = field['odds']
for ahead, col in ((5, 2), (10, 3)):                      # what may come: each crown thrown a few times with the chances the app shows
    for i in keep:
        n = N[i]
        q = odds['firms'][n['id']]['q'][col] if n['id'] in odds['firms'] else odds['goods' if n['kind'] == 'good' else 'trades'][col]
        for throw in range(9):
            m = float(np.interp(R.random(), np.linspace(0, 1, len(q)), q))
            r = rad[i] * math.sqrt(max(m, 0))
            k = int(min(260, max(2, .11 * LEAVES * n['stays'] / total * max(m, .02))))
            if m <= 0:
                continue
            px, py, pw = crown(at[i][0], at[i][1], r * 1.05, k)
            put(px + R.normal(0, .05 * ahead / 5, k), py + R.normal(0, .06 * ahead / 5, k), pw, T(2026 + ahead) + R.normal(0, .004, k), shades(n['works'], min(1, n['gold'] / n['stays']) if n['stays'] else 0, k), .72, 4)

L = load('land.json')                                     # the lands beneath today's Tree, as large as their power, seen flat
power = next(m for m in L['maps'] if m['id'] == 'power')['at']
hegemony = {l['id']: l['shares'][0][-1] for l in load('hegemony.json')['lands']}
count = {}
for t in L['tiles']:
    count[t['zone']] = count.get(t['zone'], 0) + 1
GROUND = -1.9
for t, a in zip(L['tiles'], power):
    x, z = a[-1]
    r = 1.9 * math.sqrt(hegemony.get(t['zone'], .01) / count[t['zone']])
    k = int(5200 * hegemony.get(t['zone'], .01) / count[t['zone']]) + 20
    an, q = R.random(k) * 2 * math.pi, np.sqrt(R.random(k))
    wob = 1 + .16 * np.sin(3 * an + x) + .1 * np.sin(7 * an + 2 * z)
    put(1.15 * x + r * q * wob * np.cos(an), GROUND + R.normal(0, .015, k), 1.0 * -z + r * q * wob * np.sin(an), T(2026), 2, .55, 5)
    if t['id'] == 'TWN':
        taiwan = (1.15 * x, GROUND, -z)

ix = {N[i]['id']: i for i in keep}                        # picked: TSMC, what it stands on, and the place where it stands
way = ['tsmc'] + [N[j]['id'] for j in N[ix['tsmc']]['under']]
way = [w for w in way if w in ix]
for a, b in zip(way, way[1:]):
    (x0, h0), (x1, h1) = at[ix[a]], at[ix[b]]
    k = 260
    p = curve((x0, h0), (x0, h0 - .4 * (h0 - h1)), (x1, h1 + .3 * (h0 - h1)), (x1, h1), np.sort(R.random(k)))
    off = R.normal(size=(k, 2)) * .03
    put(p[:, 0] + off[:, 0], p[:, 1], .5 * off[:, 1] + .05, T(2026), shades(N[ix[a]]['works'], 0, k), 1.0, 6)
k = 900
x0, h0 = at[ix['tsmc']]
p = curve((x0, h0, 0), (x0 + .4, .8, .2), (.2 * taiwan[0], -.6, .2 * taiwan[2]), taiwan, np.sort(R.random(k)))
put(p[:, 0] + R.normal(0, .025, k), p[:, 1], p[:, 2] + R.normal(0, .025, k), T(2026), 2, .9, 6)
k = 260
an, q = R.random(k) * 2 * math.pi, .16 * np.sqrt(R.random(k))
put(taiwan[0] + q * np.cos(an), taiwan[1] + .03, taiwan[2] + q * np.sin(an), T(2026), 3, 1.3, 6)

above = [i for i in keep if ix['tsmc'] in N[i]['under']]   # and what could not go on without it: those crowns stay lit
for i in above:
    k = max(60, int(1.5 * LEAVES * N[i]['stays'] / total))
    px, py, pw = crown(at[i][0], at[i][1], rad[i] * 1.05, k)
    put(px, py + .01, pw, T(2026), shades(N[i]['works'], min(1, N[i]['gold'] / N[i]['stays']) if N[i]['stays'] else 0, k), 1.15, 8)
    k = 70
    p = curve((x0, h0), (x0, h0 + .4 * (at[i][1] - h0)), (at[i][0], at[i][1] - .4 * (at[i][1] - h0)), at[i], np.sort(R.random(k)))
    off = R.normal(size=(k, 2)) * .02
    put(p[:, 0] + off[:, 0], p[:, 1], off[:, 1] + .05, T(2026), shades(N[i]['works'], 0, k), .8, 8)

k = 2600                                                  # the ring of those who own it: over every Tree, as wide as the Tree is tall (its shape is told only for today)
an = R.random(k) * 2 * math.pi
put(1.9 * np.cos(an) + R.normal(0, .02, k), 7.0 + R.normal(0, .02, k), .7 * np.sin(an) + R.normal(0, .02, k), T(2026), 3, .7, 7)

P = np.vstack(points)
assert np.abs(P[:, :3]).max() < 13 and P[:, 3].max() < 1.25
raw = np.zeros(len(P), dtype=[('p', '<i2', 4), ('c', 'u1', 4)])
raw['p'][:, :3] = np.round(P[:, :3] * 2500)
raw['p'][:, 3] = np.round(P[:, 3] * 25000)
raw['c'][:, 0], raw['c'][:, 1], raw['c'][:, 2] = P[:, 4], np.round(100 * P[:, 5]), P[:, 6]
raw['c'][:, 3] = R.integers(0, 255, len(P))
names = []                                                # few: the top of each Tree, and today the four a stranger is told of
for y in YEARS:
    N, keep, at, rad, total = made[y]
    top = max(keep, key=lambda i: (N[i]['level'], N[i]['stays']))
    show = [top] if y != 2026 else [i for i in keep if N[i]['id'] in ('nvidia', 'tsmc', 'shops', 'farmers')] + [ix['openai']]
    names += [dict(text=N[i]['name'], at=[at[i][0], at[i][1] + .45 * rad[i] + .12, 0, T(y)], year=0) for i in show]
    names.append(dict(text=str(y) if y != 2026 else 'Today', at=[0, -1.25, 0, T(y)], year=1))
names.append(dict(text='2036', at=[0, -1.25, 0, T(2036)], year=1))
page = open(HERE + 'page.html', encoding='utf-8').read()
page = page.replace('/*DATA*/', base64.b64encode(raw.tobytes()).decode()).replace('/*NAMES*/', json.dumps(names)).replace('/*STEPS*/', json.dumps([T(y) for y in YEARS] + [T(2031), T(2036)])).replace('/*TAIWAN*/', json.dumps([taiwan[0], taiwan[1], taiwan[2], 1]))
open(HERE + 'avenue.html', 'w', encoding='utf-8').write(page)
print('above TSMC:', [N[i]['id'] for i in above])
print(len(P), 'points', round(os.path.getsize(HERE + 'avenue.html') / 1e6, 2), 'MB', 'today:', way)
