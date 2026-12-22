"""What travels along a need? The rivals and the claims of PLAN.md, on the 22 stops of ../data/shocks.json. Run: python3 stops.py        a few seconds; writes stops.json"""
import hashlib
import json
import os
import sys
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
sys.path[:0] = [HERE + '../laws', HERE + '../../']
import numpy as np                                        # noqa: E402
import engine as E                                        # noqa: E402
import build_chain as C                                   # noqa: E402
S = C.Shock
LONGEST = 24
WHEN = np.array([i / S.DAYS for i in range(S.DAYS + 1)] + [1 + i / S.PER for i in range(1, (C.MONTHS - 1) * S.PER + 1)])
GS = np.round(np.arange(0, 1.001, .05), 2)
AS = np.arange(0, 201, 5)
MONEY = {'oil-1973': ('oil_gas', 'manufacturing'), 'oil-1979': ('oil_gas', 'manufacturing'), 'hormuz-2026': ('oil_gas', 'manufacturing'), 'gas-2022': ('oil_gas', 'manufacturing'), 'kobe-1995': ('transport', 'manufacturing'),
         'suez-2021': ('transport', 'trade'), 'redsea-2024': ('transport', 'trade'), 'taiwan-1999': ('hardware', 'hardware'), 'thaifloods-2011': ('hardware', 'hardware'), 'huawei-2020': ('hardware', 'hardware'),
         'rareearths-2010': ('mining_metals', 'manufacturing'), 'magnets-2025': ('mining_metals', 'manufacturing'), 'japan-2011': ('manufacturing', 'manufacturing'), 'carchips-2021': ('hardware', 'manufacturing'), 'grain-2022': ('agriculture', 'manufacturing')}
SPENT = {'oil-1973': .017, 'oil-1979': .042, 'hormuz-2026': .022, 'gas-2022': .013, 'kobe-1995': .005, 'suez-2021': .007, 'redsea-2024': .007}
OUT = 'carchips-2021'


def tree(lost, need, stock, half, ends, G=0.0, price=0.0):
    """the rule of the Tree for one link, step by step; the largest fall, and when. half: months until half is replaced (None: never)"""
    used, since, was, worst, at = 0.0, None, 1.0, 0.0, None
    for k, t in enumerate(WHEN):
        if t > min(ends, LONGEST) + 1e-9 and t > 0:
            break
        dt = t - WHEN[max(0, k - 1)]
        gap = lost
        feels = gap >= S.FEELS and need > 0
        if feels and since is None:
            since = t
        used += gap * dt if feels else 0
        felt = 1 if stock <= 0 else min(1, max(0, (used / stock - 1) / S.SPREAD))
        a = t - since if since is not None else 0
        way = 0 if half is None else 1 - .5 ** (a / half)
        lack = need * gap * felt * (1 - way) * (1 - G * (1 - 2 ** (-a / 3))) if feels else 0
        can = 1 - min(1, lack + price * gap * (1 - way))
        if k:
            can = max(can, was - S.FALLS * dt) if can < was else min(can, was + S.RISES * dt)
        if 1 - can > worst + 1e-12:
            worst, at = 1 - can, float(t)
        was = can
    return worst, at


def same_as_the_app():
    """the rule above against class Shock on full stops: the thing that is needed stops for good, its buyer has no other need"""
    big, n = 0.0, 0
    for need in (.05, .3, .77, 1.0):
        for stock in (0, .5, 2, 6, 14):
            for months in (.5, 3, 12, 40):
                rows = [dict(id='a', kind='company', level=1, usd=10), dict(id='b', kind='company', level=2, usd=10)]
                w = S(rows, [{'from': 0, 'to': 1, 'need': need, 'months': months, 'stock': stock, 'group': 0, 'ofSeller': .1}])
                made, _ = w.run([0])
                app = 1 - made[np.array(w.when) <= LONGEST + 1e-9, 1].min()
                assert np.allclose(w.when, WHEN)
                big, n = max(big, abs(app - tree(1.0, need, stock, months, 99)[0])), n + 1
    return big, n


def events():
    D = E.Data()
    old, plain = E.shocks(D)
    raw = {s['id']: s for s in json.load(open(E.DATA + 'shocks.json', encoding='utf-8'))}
    io = D.cir['io']
    flow = {(a, b): v for a, b, v in io['flows']}
    out = []
    for r in old:
        s = raw[r['id']]
        est = lambda k: s['inputs'][k]['basis'] == 'estimate'
        sets = dict(given=dict(stock=s['stock'], need=s['need'], share=s['others']['share'], within=s['others']['months'], old=-r['said']),
                    plain=dict(stock=plain['stock'] if est('stock') else s['stock'], need=plain['need'] if est('need') else s['need'], share=plain['others'] if est('others') else s['others']['share'], within=12 if est('others') else s['others']['months'], old=-r['plain']))
        for x in sets.values():
            x['half'] = None if x['share'] <= 0 or x['within'] <= 0 else -x['within'] * np.log(2) / np.log(1 - min(x['share'], .99))
        pair = MONEY.get(s['id'])
        assert (pair is None) == (r['mainIs'] == 'seller'), s['id']
        assert (s['id'] in SPENT) == (s['id'] in E.WHOLE)
        out.append(dict(id=s['id'], year=s['year'], kind=s['kind'], seller=r['mainIs'] == 'seller', lost=s['lost'], ends=min(s['months'], LONGEST), happened=-r['happened'], price=s.get('price'), spent=SPENT.get(s['id'], 0.0), cost=flow.get(pair, 0) / io['accounts'][pair[1]]['output'] if pair else None, pair=pair,
                        guessed=[k for k in s['inputs'] if est(k)], **sets))
    return out


def fall(e, kind, G=0.0, A=0.0, known=False):
    x = e[kind]
    if e['seller']:
        return e['lost'] * x['need']
    if known:                                             # the price that really came: knows the ending
        extra = A * e['spent'] * max(0, e['price'] - 1) if e['price'] and e['spent'] else 0.0
        return min(1, tree(e['lost'], x['need'], x['stock'], x['half'], e['ends'], G)[0] + extra)
    return tree(e['lost'], x['need'], x['stock'], x['half'], e['ends'], G, A * e['spent'])[0]


def learn(ev, kind, grid, f):
    """for every event the number with the smallest mean miss on the others (never on carchips-2021), the smaller of equals; and what the rule then says"""
    M = np.array([[abs(f(e, g) - e['happened']) for g in grid] for e in ev])
    fair = np.array([e['id'] != OUT for e in ev])
    said, picked = [], []
    for i, e in enumerate(ev):
        k = fair.copy()
        k[i] = False
        g = grid[int(np.argmin(np.round(M[k].mean(0), 12)))]
        picked.append(g)
        said.append(f(e, g))
    return np.array(said), picked, grid[int(np.argmin(np.round(M[fair].mean(0), 12)))]


def ranks(x):
    o = np.argsort(x, kind='stable')
    r = np.empty(len(x))
    r[o] = np.arange(len(x))
    for v in np.unique(x):
        r[x == v] = r[x == v].mean()
    return r


def marks(said, real):
    m = 100 * np.abs(said - real)
    return dict(middle=float(np.median(m)), mean=float(m.mean()), harm=int(((said >= .02) == (real >= .02)).sum()), of=len(m), order=float(np.corrcoef(ranks(said), ranks(real))[0, 1]) if np.ptp(said) > 0 else None)


def gain(a, b, real, seed=1, n=4000):
    """by how many points the misses of a are smaller than those of b: middle and mean, with 90% ranges from drawing the events again"""
    x, y = 100 * np.abs(a - real), 100 * np.abs(b - real)
    d = np.random.default_rng(seed).integers(0, len(x), (n, len(x)))
    q = lambda v: [round(float(z), 2) for z in np.percentile(v, (5, 95))]
    return dict(middle=float(np.median(y) - np.median(x)), middle_range=q(np.median(y[d], 1) - np.median(x[d], 1)), mean=float((y - x).mean()), mean_range=q((y - x)[d].mean(1)))


def main():
    assert hashlib.sha256(open(HERE + 'PLAN.md', 'rb').read()).hexdigest() == open(HERE + 'PLAN.sha256').read().split()[0], 'the plan was changed'
    gap, n = same_as_the_app()
    assert gap < 1e-9, gap
    ev = events()
    real = np.array([e['happened'] for e in ev])
    fair = np.array([e['id'] != OUT for e in ev])
    R = dict(plan=open(HERE + 'PLAN.sha256').read().split()[0], same_as_the_tree=dict(largest_gap=gap, cases=n), events=[dict(id=e['id'], happened=e['happened'], seller=e['seller'], guessed=e['guessed'], cost=e['cost'], spent=e['spent'], price=e['price']) for e in ev])
    said = {}
    for kind in ('given', 'plain'):
        s = {'nothing': np.zeros(len(ev)), 'all of it': np.array([e['lost'] * e[kind]['need'] for e in ev]), 'money': np.array([e['lost'] * (e[kind]['need'] if e['seller'] else e['cost']) for e in ev]),
             'old': np.array([e[kind]['old'] for e in ev]), 'tree': np.array([fall(e, kind) for e in ev])}
        G = learn(ev, kind, GS, lambda e, g: fall(e, kind, G=g))
        A = learn(ev, kind, AS, lambda e, a: fall(e, kind, A=a))
        s['thrift'], s['price'] = G[0], A[0]
        both = [(g, a) for g in GS for a in AS]
        B = learn(ev, kind, both, lambda e, q: fall(e, kind, G=q[0], A=q[1]))
        s['both (information)'] = B[0]
        K = learn(ev, kind, np.round(np.arange(0, 10.01, .1), 1), lambda e, a: fall(e, kind, A=a, known=True))
        s['known price (information)'] = K[0]
        R[kind] = dict(said={k: [round(float(x), 4) for x in v] for k, v in s.items()}, marks={k: marks(v[fair], real[fair]) for k, v in s.items()},
                       learned=dict(thrift=[float(x) for x in G[1]], thrift_all=float(G[2]), price=[float(x) for x in A[1]], price_all=float(A[2]), known=[float(x) for x in K[1]], known_all=float(K[2])),
                       gains={f'{a} over {b}': gain(s[a][fair], s[b][fair], real[fair]) for a, b in (('thrift', 'tree'), ('price', 'tree'), ('tree', 'nothing'), ('tree', 'money'), ('tree', 'all of it'), ('tree', 'old'), ('known price (information)', 'tree'))},
                       apart={n: {k: marks(v[fair & w], real[fair & w]) for k, v in s.items()} for n, w in (('buyers', np.array([not e['seller'] for e in ev])), ('sellers', np.array([e['seller'] for e in ev])))})
        said[kind] = s
    clip = np.maximum(real, 0)                            # round one counted a rise as "no fall"; the plan did not say so. Shown beside, decides nothing
    R['a rise counts as no fall'] = {kind: {k: marks(v[fair], clip[fair]) for k, v in said[kind].items()} for kind in said}
    ids = [e['id'] for e in ev]
    m, mp = R['given']['marks'], R['plain']['marks']
    t, p = (100 * np.abs(said['given'][k] - real) for k in ('tree', 'price'))
    better = lambda k: all(R[q]['marks'][k][f] < R[q]['marks']['tree'][f] for q in ('given', 'plain') for f in ('middle', 'mean')) and all(R[q]['marks'][k]['harm'] >= R[q]['marks']['tree']['harm'] for q in ('given', 'plain')) and R['given']['gains'][f'{k} over tree']['mean_range'][0] > 0
    oils = [ids.index('oil-1973'), ids.index('oil-1979')]
    spoiled = [ids[i] for i in np.flatnonzero(p > t + 1) if fair[i] and i not in oils]
    R['claims'] = dict(thrift_stands=m['thrift']['middle'] < m['tree']['middle'], thrift_goes_into_the_tree=bool(better('thrift')), price_mends_the_oil=bool(all(p[i] <= t[i] / 2 for i in oils)), price_spoils=spoiled, price_stands=bool(all(p[i] <= t[i] / 2 for i in oils) and not spoiled),
                       price_goes_into_the_tree=bool(better('price')), tree_keeps_its_place=m['tree']['middle'] < min(m['nothing']['middle'], m['money']['middle']), also_with_plain_values=mp['tree']['middle'] < min(mp['nothing']['middle'], mp['money']['middle']))
    R['more_than_all_of_it'] = [e['id'] for e in ev if e['happened'] > e['lost'] * e['given']['need'] + 1e-9]
    json.dump(R, open(HERE + 'stops.json', 'w'), indent=1, default=lambda o: o.item())
    print('as the Tree:', gap, n)
    for i, e in enumerate(ev):
        print(f"{e['id']:20} came {100 * real[i]:6.1f} | " + ' '.join(f"{k.split()[0]} {100 * v[i]:.1f}" for k, v in said['given'].items()), '| G', R['given']['learned']['thrift'][i], 'A', R['given']['learned']['price'][i], '| plain tree', round(100 * said['plain']['tree'][i], 1))
    for kind in ('given', 'plain'):
        print(kind, {k: tuple(round(x, 2) if x is not None else None for x in (v['middle'], v['mean'], v['harm'], v['order'])) for k, v in R[kind]['marks'].items()})
        print('   ', {k: (round(v['middle'], 2), v['middle_range'], round(v['mean'], 2), v['mean_range']) for k, v in R[kind]['gains'].items()})
        print('   ', {n: {k: (round(v['middle'], 1), round(v['mean'], 1)) for k, v in q.items()} for n, q in R[kind]['apart'].items()}, R[kind]['learned']['thrift_all'], R[kind]['learned']['price_all'], R[kind]['learned']['known_all'])
    for kind, q in R['a rise counts as no fall'].items():
        print('rise = no fall', kind, {k: (round(v['middle'], 2), round(v['mean'], 2), v['harm']) for k, v in q.items()})
    print(json.dumps(R['claims'], indent=1), R['more_than_all_of_it'])


if __name__ == '__main__':
    main()
