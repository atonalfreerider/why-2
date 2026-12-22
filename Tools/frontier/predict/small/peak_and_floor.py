"""Experiment 7: do things on which others came to stand lose more of an unusual margin than others? Run: python3 peak_and_floor.py        writes peak_and_floor.json"""
import json
import numpy as np
import trees
from trees import C, HERE
DATA = HERE + '../../../../Assets/Resources/Data/frontier/'
PAIRS = [(1900, 1929), (1929, 1955), (1955, 1980), (1980, 2000), (2000, 2026)]
HIGH = .10


def stands_on(tree):
    """kind -> all kinds that cannot do without it, over any number of steps (need of a half or more; sources that add up count together, as in levels())"""
    ids, nodes, links, _ = tree
    kind = {k: n.get('inside') or k for k, n in nodes.items()}
    people = {kind[k] for k, n in nodes.items() if n['kind'] in ('person', 'class')}
    need, together, adds = {}, {}, set()
    for l in links:
        a, b = kind[l['from']], kind[l['to']]
        if a == b or a in people:
            continue
        v = min(1.0, C.number(l.get('need')))
        need[a, b] = max(need.get((a, b), 0), v)
        if l.get('adds'):
            adds.add((a, b))
            together[b] = together.get(b, 0) + v
    must = {(a, b) for (a, b), v in need.items() if v >= .5 or ((a, b) in adds and together[b] >= .5 and v >= .2)}
    over = {}
    for k in set(kind.values()):
        seen, todo = set(), [k]
        while todo:
            x = todo.pop()
            for a, b in must:
                if a == x and b not in seen and b != k:
                    seen.add(b)
                    todo.append(b)
        over[k] = seen
    return over, kind


def shown():
    out = {m['year']: {n['id']: n for n in m['nodes']} for m in json.load(open(DATA + 'chain-past.json', encoding='utf-8'))['moments']}
    out[2026] = {n['id']: n for n in json.load(open(DATA + 'chain.json', encoding='utf-8'))['nodes']}
    return out


def source():
    """the same margins before the app's file rounded them (to a million dollars, which bends the small numbers of 1900)"""
    E = json.load(open(HERE + '../../research/chain/eras.json', encoding='utf-8'))['eras']
    return {(e['year'], n['id']): n['operatingIncome'] / n['revenue'] for e in E for n in e['nodes'] if n.get('operatingIncome') and n.get('revenue')}


def rows(exact=False, renamed={}):
    N, (T, _) = shown(), trees.inputs()
    S = source() if exact else {}
    margin = lambda n, y: None if not (n['usd'] > 0 and n['kept'] != 0) else S.get((y, n['id']), n['kept'] / n['usd'])
    out, gone = [], []
    for a, b in PAIRS:
        over, kind = stands_on(T[b])
        before = {n.get('inside') or k for k, n in T[a][1].items()}
        for k, n in N[a].items():
            m0 = margin(n, a)
            if m0 is None:
                continue
            k1 = renamed.get((k, a), k)
            if k1 not in N[b]:
                gone.append([k, a, round(m0, 3)])
                continue
            m1 = margin(N[b][k1], b)
            if m1 is None:
                gone.append([k, a, round(m0, 3), 'still there, its later margin not known'])
                continue
            new = sorted(over.get(kind.get(k1, k1), set()) - before)
            out.append(dict(id=k, start=a, end=b, before=m0, after=m1, change=m1 - m0, firm=n['kind'] == 'company', built=bool(new), by=new[:6], how_many=len(new)))
    return out, gone


def test(R, seed=7, n=20000, line=None, middle=np.median):
    """line: the pairs through which the straight line is drawn (else R itself); middle: median, or mean"""
    x, y, w = (np.array([r[k] for r in R]) for k in ('before', 'change', 'built'))
    a, b = (np.array([r[k] for r in line or R]) for k in ('before', 'change'))
    slope = np.linalg.lstsq(np.column_stack([np.ones(len(a)), a]), b, rcond=None)[0]
    res = y - np.column_stack([np.ones(len(x)), x]) @ slope
    if min(w.sum(), (~w).sum()) == 0:
        return dict(n=len(R), built=int(w.sum()), difference=None, chance=None)
    diff = lambda w: float(middle(res[w]) - middle(res[~w]))
    r = np.random.default_rng(seed)
    d = np.array([diff(r.permutation(w)) for _ in range(n)])
    return dict(n=len(R), built=int(w.sum()), others=int((~w).sum()), middle_change_built=float(np.median(y[w])), middle_change_others=float(np.median(y[~w])), start_built=float(np.median(x[w])), start_others=float(np.median(x[~w])), difference=diff(w), chance=float((d <= diff(w) + 1e-12).mean()))


if __name__ == '__main__':
    R, gone = rows()
    H = [r for r in R if r['before'] > HIGH]
    main = test(H)
    enough = min(main['built'], main.get('others', 0)) >= 5
    verdict = 'cannot be told' if not enough else 'stands' if main['difference'] < 0 and main['chance'] < .05 else 'goes that way, not proven' if main['difference'] < 0 else 'no'
    one = [[r['id'], r['start'], test([q for q in H if q is not r], n=1)['difference']] for r in H]
    U = [r for r in rows(exact=True)[0] if r['before'] > HIGH]
    E = [r for r in rows(renamed={('standard-oil-nj', 1955): 'exxon'})[0] if r['before'] > HIGH]
    phones = lambda L: [r for r in L if r['id'] != 'telecoms']
    ways = dict(line_through_all_pairs=test(H, line=R), margins_not_rounded=test(U), means_instead_of_middles=test(H, middle=np.mean), with_standard_oil_as_exxon=test(E), trades_without_telephones=test(phones([r for r in H if not r['firm']])),
                all_without_telephones=test(phones(H)), things=len({r['id'] for r in H}))
    out = dict(other_ways_to_count=ways, verdict=verdict, main=main, all_things=test(R), trades=test([r for r in H if not r['firm']]), firms=test([r for r in H if r['firm']]), least=min(one, key=lambda q: q[2]) if enough else None, most=max(one, key=lambda q: q[2]) if enough else None,
               unusual_and_not_counted=[g for g in gone if g[2] > HIGH], rows=R)
    json.dump(out, open(HERE + 'peak_and_floor.json', 'w'), indent=1)
    for r in sorted(R, key=lambda r: (r['before'] <= HIGH, not r['built'], r['start'])):
        print(f"{r['id']:20} {r['start']}-{r['end']} {100 * r['before']:5.0f} -> {100 * r['after']:5.0f} {'built upon by ' + ', '.join(r['by'][:3]) if r['built'] else '-'}{'' if r['before'] > HIGH else '   (ordinary)'}")
    print(json.dumps({k: v for k, v in out.items() if k != 'rows'}, indent=1))
