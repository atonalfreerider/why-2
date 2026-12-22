"""Experiment 5a: does the market pay more for a dollar of profit where the moat was judged longer, growth held equal? Run: python3 market_and_moat.py        writes market_and_moat.json"""
import collections
import csv
import gzip
import json
import math
import os
import re
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
ROOT = HERE + '../../../../'
DATA = ROOT + 'Assets/Resources/Data/frontier/'


def ranks(x):
    x = np.asarray(x, float)
    o = np.argsort(x, kind='stable')
    r = np.empty(len(x))
    r[o] = np.arange(len(x))
    for v in np.unique(x):
        r[x == v] = r[x == v].mean()
    return r


def rest(y, Z):
    X = np.column_stack([np.ones(len(y))] + Z)
    return y - X @ np.linalg.lstsq(X, y, rcond=None)[0]


def partial(x, y, Z=()):
    Z = [ranks(z) for z in Z]
    a, b = rest(ranks(x), Z), rest(ranks(y), Z)
    return float((a @ b) / math.sqrt((a @ a) * (b @ b)))


def chance(x, y, Z=(), n=20000, seed=5):
    """one side: how often shuffled moats do as well"""
    r, Z = np.random.default_rng(seed), [ranks(z) for z in Z]
    b = rest(ranks(y), Z)
    X = np.column_stack([np.ones(len(b))] + Z)
    Q = np.linalg.qr(X)[0]
    a0 = ranks(x)
    P = np.array([r.permutation(a0) for _ in range(n)])
    P = P - (P @ Q) @ Q.T
    c = (P @ b) / np.sqrt((P * P).sum(1) * (b @ b))
    a = a0 - Q @ (Q.T @ a0)
    got = float((a @ b) / math.sqrt((a @ a) * (b @ b)))
    return got, float((c >= got - 1e-12).mean())


def number(item, fields):
    """the firm's own register number, from the sources of its own numbers. Never from `dependencies`: there stand the numbers of others. (The first run took the first number anywhere in the
    record and so gave Airbus the sales of RTX, CATL those of Tesla and SoftBank those of Arm. A skeptic found it.)"""
    for f in fields:
        m = re.search(r'CIK0*(\d+)|edgar/data/(\d+)', json.dumps(item.get(f)))
        if m:
            return m[1] or m[2]


def firms():
    items = {x['id']: x for x in json.load(open(HERE + '../../research/companies.json', encoding='utf-8'))['items']}
    co = {c['id']: c for c in json.load(open(DATA + 'companies.json', encoding='utf-8'))['companies']}
    mo = {m['id']: m for m in json.load(open(DATA + 'moats.json', encoding='utf-8'))['moats']}
    judged = json.load(open(HERE + '../../moats-judged.json', encoding='utf-8'))
    found = {}
    for f in os.listdir(HERE + '../../research/moat'):
        if f.startswith('moats-'):
            found |= {r['id']: r for r in json.load(open(HERE + '../../research/moat/' + f, encoding='utf-8'))['rows']}
    sales = collections.defaultdict(dict)
    with gzip.open(HERE + '../laws/data/firms-accounts.csv.gz', 'rt') as f:
        for r in csv.DictReader(f):
            if r['sales']:
                sales[r['firm']][int(r['year'])] = float(r['sales'])
    out = []
    for k, c in co.items():
        if k not in mo or not c['listed'] or not (c['income'] or 0) > 0 or not c['value']:
            continue
        own, wider = (number(items[k], f) for f in (('netIncome',), ('netIncome', 'revenue', 'employees', 'ceo', 'marketValue')))
        s = sales.get(wider, {})
        out.append(dict(id=k, by_plan=own is not None, group=c['group'], moat=mo[k]['years'], price=c['value'] / c['income'], size=c['value'], margin=c['income'] / c['revenue'] if c['revenue'] else None, per_sales=c['value'] / c['revenue'] if c['revenue'] else None,
                        growth=(s[2025] / s[2022]) ** (1 / 3) - 1 if 2025 in s and 2022 in s else None, tried=found[k]['years'], newcomer=judged[k]['depth'], tenth=judged[k]['price']))
    return out


def main():
    F = firms()
    wide = [f for f in F if f['growth'] is not None]
    A = [f for f in wide if f['by_plan']]                     # as the plan says: the number stands in the source of the profit
    v = lambda k, L=A: [f[k] for f in L]
    main_ = chance(v('moat'), v('price'), [v('growth')])
    out_ = {}
    for g in sorted({f['group'] for f in A}):
        L = [f for f in A if f['group'] != g]
        out_[g] = [len(A) - len(L), partial(v('moat', L), v('price', L), [v('growth', L)])]
    one = {f['id']: partial(v('moat', L), v('price', L), [v('growth', L)]) for f in A for L in [[q for q in A if q is not f]]}
    M = [f for f in A if f['margin']]
    info = dict(size_too=chance(v('moat'), v('price'), [v('growth'), v('size')]), margin_too=chance(v('moat', M), v('price', M), [v('growth', M), v('margin', M)]), without_growth=chance(v('moat'), v('price')), all_firms_without_growth=[len(F), *chance(v('moat', F), v('price', F))],
                value_per_sales=chance(v('moat', M), v('per_sales', M), [v('growth', M)]), margin_and_moat=chance(v('moat', M), v('margin', M)), growth_and_price=chance(v('growth'), v('price')), growth_and_moat=chance(v('moat'), v('growth')),
                parts={k: chance(v(k), v('price'), [v('growth')]) for k in ('tried', 'newcomer', 'tenth')})
    s = sorted(A, key=lambda f: f['moat'])
    third = len(s) // 3
    wider = dict(firms=len(wide), added=[f['id'] for f in wide if not f['by_plan']], main=chance(v('moat', wide), v('price', wide), [v('growth', wide)]))
    R = dict(first_run='49 firms, -0.10, chance 0.76: three of them had the sales of another firm', wider=wider, firms=len(A), correlation=main_[0], chance=main_[1], without_a_group=out_, least_without_one_firm=min(one.items(), key=lambda q: q[1]), most_without_one_firm=max(one.items(), key=lambda q: q[1]),
             claim_stands=bool(main_[0] > 0 and main_[1] < .05 and min(q[1] for q in out_.values()) > 0), information=info,
             thirds=[dict(moats=[p[0]['moat'], p[-1]['moat']], middle_price=float(np.median(v('price', p))), middle_growth=float(np.median(v('growth', p))), middle_per_sales=float(np.median([f['per_sales'] for f in p if f['per_sales']]))) for p in (s[:third], s[third:-third], s[-third:])], rows=A)
    json.dump(R, open(HERE + 'market_and_moat.json', 'w'), indent=1)
    print(json.dumps({k: x for k, x in R.items() if k != 'rows'}, indent=1))


if __name__ == '__main__':
    main()
