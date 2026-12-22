"""Big grows on big: size against number ten is a cause of the first engine already. What is lost when it is taken out? For the table only."""
from trials_top import *

def dealt_sizes(seed):
    def deal(R):
        r = np.random.default_rng([seed, 78])
        R = R.copy()
        for li, y in {(a, b) for a, b in R[:, :2]}:
            k = np.flatnonzero((R[:, 0] == li) & (R[:, 1] == y))
            R[k, 4] = R[r.permutation(k), 4]
        return R
    return deal


def copy(seed):
    return flat(top_ten(Data(), deal=dealt_sizes(seed)))[0]


if __name__ == '__main__':
    T = top_ten(Data())
    j = [c['id'] for c in T['causes']].index('lead')
    whole, _ = flat(T)
    less, _ = flat(dict(T, rows=[dict(r, odds=r['loo_odds'][j]) for r in T['rows']]))
    n = whole['n']
    names = {c for l in top_lists(Data()) for r in l['lists'].values() for c in [x[1] for x in r]}
    R = dict(near=g_over(whole['sq'], less['sq'], n, NEAR, 15), far=g_over(whole['sq'], less['sq'], n, FAR, LONG_ALL), companies=len(names),
             by={h: dict(new=float(whole['sq'][:, i].sum() / n[:, i].sum()), first=float(less['sq'][:, i].sum() / n[:, i].sum()), gain=gain(whole['sq'][:, i], less['sq'][:, i], n[:, i], h)) for i, h in enumerate(H) if n[:, i].sum()})
    with get_context('spawn').Pool(WORKERS) as pool:
        cp = pool.map(copy, range(COPIES), chunksize=3)
    R['copies'] = sum(g_over(c['sq'], less['sq'], n, NEAR, 15)['gain'] >= R['near']['gain'] for c in cp)

    def without(keep):
        a, _ = flat(dict(T, rows=[r for r in T['rows'] if keep(r)]))
        b, _ = flat(dict(T, rows=[dict(r, odds=r['loo_odds'][j]) for r in T['rows'] if keep(r)]))
        return g_over(a['sq'], b['sq'], a['n'], NEAR, 15)['gain']
    R['without'] = {**{l[0]: without(lambda r: r['list'] != l[0]) for l in T['lists']}, **{f'{y} to {y + 9}': without(lambda r: not y <= r['year'] < y + 10) for y in range(1950, 2030, 10)}}
    json.dump(R, open(HERE + 'trials/big.json', 'w'), indent=0)
    print({k: v for k, v in R.items() if k != 'by'})
