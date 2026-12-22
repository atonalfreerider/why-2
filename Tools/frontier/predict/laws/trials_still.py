"""Is it the rival that helps, or only the bend of the curve? The law `replace` once more, with a rival that stands still where it is today, and (in other countries) with a made-up rival of 30 or 60 phones for every 100 people.
In 159 other countries: phones. At home: all jobs. Asked after the scores, by a critic (LAWS.md, log, 02:44). Run: python3 trials_still.py        writes trials/still.json"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials_outside import *


def abroad(c):
    D, S = c.D, c.swaps()
    mk, X = panel(D, 'phones')
    g0 = mk()
    n, T = g0.v.shape
    k = S.k[g0.y0 - S.Y0:][:T]

    def curve(level):
        """the S-curve of each line at its own pace, against a rival that does not move"""
        Y = np.full(X.shape, nan)
        for r, i in enumerate(g0.ids):
            land, way = i.split('.')
            if level is None:
                F = asof(D.table([D.law['phones']['lands'][land]['fixed' if way == 'mobile' else 'mobile']], g0.y0, g0.y0 + T - 1), 3)[0]
            else:
                F = np.full(T, float(level))
            with np.errstate(all='ignore'):
                z = g0.v[r] - np.log(np.where(F > 0, F, nan))
                then = z[:, None] + np.array(H) * k * g0.own[r][:, None]
                x = (np.log(1 / (1 + np.exp(-then))) - np.log(1 / (1 + np.exp(-z)))[:, None]) / np.array(H)
            Y[r] = np.where(np.isfinite(X[r]), x, nan)
        return Y
    law = add(mk(), [RIVAL], [X])
    runs = {'first engine': Run(g0).mid[0], 'the real rival': Run(law).mid[0]}
    for name, level in (('a rival that stands still', None), ('a made-up rival of 30', 30), ('a made-up rival of 60', 60)):
        runs[name] = Run(add(mk(), [RIVAL], [curve(level)])).mid[0]
    ok = counted_trials(g0, [*runs.values(), *rivals(g0, [])[0].values()]) & own_rows(law, [X])
    L = {q: loss(g0, m)[1] for q, m in runs.items()}
    way = np.array([i.split('.')[1] for i in g0.ids])
    out = {}
    for w in ('mobile', 'fixed'):
        m = ok & (way == w)[:, None, None]
        out[w] = {q: gain_over(L[q], L['first engine'], m, [1, 2, 3, 5], 7.5) for q in runs if q != 'first engine'}
        out[w]['the real one against the still one'] = gain_over(L['the real rival'], L['a rival that stands still'], m, [1, 2, 3, 5], 7.5)
    return out


def at_home(c):
    S = c.swaps()
    g = put(c, ['replace'], 'adopt')[0]
    real, T = g.X[..., -1], g.v.shape[1]
    at = {i.split('.')[1]: r for r, i in enumerate(g.ids)}
    k = S.k[g.y0 - S.Y0:][:T]
    own = pace(np.log(np.where(g.raw > 0, g.raw, nan)), 5, 2, 8)
    total, count = np.zeros(real.shape), np.zeros(real.shape)
    for j in S.homes + [q for q in S.other if q.id == 'roads']:
        f = promise(j, S.k, S.Y0)
        for a, w in enumerate(j.ways):
            w = 'car' if (j.id, w) == ('roads', 'motor') else w
            if w not in at:
                continue
            r, lo = at[w], max(j.y0, g.y0)
            F, speaks = np.full(T, nan), np.zeros(real.shape[1:], bool)
            q = j.F[a][lo - j.y0:][:T - (lo - g.y0)]
            F[lo - g.y0:lo - g.y0 + len(q)] = q
            speaks[lo - g.y0:lo - g.y0 + len(q)] = np.isfinite(f[a][lo - j.y0:][:len(q)])
            z = odds(F)[:, None] + np.array(H) * k * np.nan_to_num(own[r])[:, None]
            p = np.clip(g.raw[r][:, None] / (1 + np.exp(-z)) / F[:, None], 0.5, 99.5) / 100
            x = (np.log(p / (1 - p)) - g.v[r][:, None]) / np.array(H)
            there = speaks & np.isfinite(x)
            total[r] += np.where(there, np.nan_to_num(x), 0)
            count[r] += there
    with np.errstate(all='ignore'):
        still_ = np.where(count > 0, total / count, nan)
    assert (np.isfinite(still_) == np.isfinite(real)).all()
    first = lambda: tables(c, 'adopt')[0]
    M = dict(law=Run(put(c, ['replace'], 'adopt', 'here')[0]).mid[0], first=Run(first()).mid[0], still=Run(add(first(), [RIVAL], [still_], here=True)).mid[0])
    ok = counted_trials(g, [*M.values(), Run(first(), only=[0]).mid[0], *rivals(first(), [])[0].values()]) & own_rows(g, [real])
    L = {q: loss(g, m)[1] for q, m in M.items()}
    return {'the real rivals': gain_over(L['law'], L['first'], ok, NEAR, 15), 'rivals that stand still': gain_over(L['still'], L['first'], ok, NEAR, 15), 'the real ones against the still ones': gain_over(L['law'], L['still'], ok, NEAR, 15)}


if __name__ == '__main__':
    c = Ctx()
    out = dict(abroad=abroad(c), home=at_home(c))
    f = lambda q: f"{q['gain']:+.2f}" + (f" ({q['low']:+.2f} to {q['high']:+.2f})" if q['low'] is not None else ' (no range)')
    for a, x in (('abroad, mobile', out['abroad']['mobile']), ('abroad, fixed', out['abroad']['fixed']), ('at home', out['home'])):
        print(a, {k: f(q) for k, q in x.items()})
    json.dump(out, open(HERE + 'trials/still.json', 'w'), indent=1)
