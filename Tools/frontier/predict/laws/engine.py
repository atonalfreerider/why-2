"""The forecasters. See METHOD.md for the plan and the reasons.

Every number becomes a line v that moves evenly (a logarithm, or log-odds for shares of homes).
A forecast for year T sees only columns up to T of every table, and only pairs (s, s+h) whose end was known in T.
test_no_peek.py proves it: it writes files that really end in T and starts a fresh engine on them.
Plain Python 3 with numpy. Nothing here is random.
"""
import os
os.environ.setdefault('OMP_NUM_THREADS', '1')
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import copy
import json
import math
import re
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
DATA = HERE + '../data/'                 # the numbers of the first engine, untouched
EXTRA = HERE + 'data/laws-data.json'    # the numbers only the laws need
def project(at):
    """the folder of the app: the first one above this file that holds the app's numbers, or the one named by REPO"""
    at = os.environ.get('REPO', at).rstrip('/')
    while not os.path.exists(at + '/Assets/Resources/Data/economy/industries.json'):
        assert at, 'this folder must lie in the project (Tools/frontier/predict), or REPO must name the project'
        at = at.rpartition('/')[0]
    return at + '/'


REPO = project(HERE)
H = [1, 2, 3, 5, 7, 10, 15, 20, 25]
PULL = 20.0            # a cause keeps half its weight when 20 independent past cases back it
MIN_CASES = 10         # independent cases a rule needs
MIN_BAND = 10          # independent ended forecasts a band needs
FIRST_SCORED = 1950
NEVER = 10 ** 6        # the "year" in which a number is confirmed that nobody has confirmed so far
nan = float('nan')


# ====================================================================== small tools on tables [line, year]
OWN = 10               # "its own last pace" is the average of so many years


def pace(v, L=None, lo=None, hi=None):
    """Average yearly change over the last L years: from the known year nearest to T-L, at least lo and at most hi back."""
    if L is None:
        L, lo, hi = OWN, (OWN + 1) // 2, OWN * 3 // 2
    out = np.full(v.shape, nan)
    for d in sorted(range(lo, hi + 1), key=lambda d: (abs(d - L), -d)):
        if d >= v.shape[1]:
            continue
        x = (v[:, d:] - v[:, :-d]) / d
        put = np.isnan(out[:, d:]) & ~np.isnan(x)
        out[:, d:][put] = x[put]
    return out


def asof(v, age):
    """Last known value, at most `age` years old."""
    out = v.copy()
    for d in range(1, age + 1):
        if d >= v.shape[1]:
            break
        put = np.isnan(out[:, d:]) & ~np.isnan(v[:, :-d])
        out[:, d:][put] = v[:, :-d][put]
    return out


def stand(raw, age=10):
    """Lines of the kind "best so far". A record stands until it is broken, as far as anybody can know at the time, so it is carried on, for at most `age` years.
    That it really stood is known only when the source names the next one. `when` holds that year: before it the carried number teaches the rule nothing.
    `point` holds the year of the last record that was really set. (The first version filled records up to the last point of the whole file. That peeked.)"""
    n, T = raw.shape
    when, point = np.full((n, T), NEVER), np.zeros((n, T), int)
    for r in range(n):
        k = np.flatnonzero(~np.isnan(raw[r]))
        nxt = np.searchsorted(k, np.arange(T))
        ok = nxt < len(k)
        when[r, ok] = k[nxt[ok]]
        old = np.searchsorted(k, np.arange(T), 'right') - 1
        point[r, old >= 0] = k[old[old >= 0]]
    return asof(raw, age), when, point


def over(x, f, least=1):
    """f of the known values of each year. Unknown lines are taken out first, so a line that nobody has heard of yet cannot change even the last digit."""
    return np.array([f(c[~np.isnan(c)]) if (~np.isnan(c)).sum() >= least else nan for c in x.T])


def lately(v, n, least=1):
    """Average of the known values of the last n years."""
    k = ~np.isnan(v)
    x = np.where(k, v, 0.0)
    cs = np.concatenate([np.zeros((v.shape[0], 1)), np.cumsum(x, 1)], 1)
    ck = np.concatenate([np.zeros((v.shape[0], 1)), np.cumsum(k, 1)], 1)
    T = v.shape[1]
    a = np.maximum(np.arange(1, T + 1) - n, 0)
    m = ck[:, 1:] - ck[:, a]
    with np.errstate(all='ignore'):
        return np.where(m >= least, (cs[:, 1:] - cs[:, a]) / m, nan)


def sofar(v):
    """Average of everything known so far."""
    return lately(v, 10 ** 6)


def wobble(v, back=20, least=5, when=None):
    """How rough is each line: spread of its yearly changes round their own average, over the last `back` years.
    A change over g years counts as one step of size change / root g. when: years in which the numbers were known, if some were drawn afterwards."""
    n, T = v.shape
    out = np.full((n, T), nan)
    for i in range(n):
        k = np.flatnonzero(~np.isnan(v[i]))
        if len(k) < 2:
            continue
        g = np.diff(k).astype(float)
        d = np.diff(v[i, k])
        a2, ag, gg = np.cumsum(d * d / g), np.cumsum(d), np.cumsum(g)
        e = k[1:]
        seen = e if when is None else when[i, e]
        for t in range(k[1], T):
            j = np.searchsorted(seen, t, 'right')
            j0 = np.searchsorted(e, t - back, 'right')
            m = j - j0
            if m < least:
                continue
            z = lambda c: c[j - 1] - (c[j0 - 1] if j0 else 0.0)
            var = (z(a2) - z(ag) ** 2 / z(gg)) / (m - 1)
            out[i, t] = math.sqrt(max(var, 0.0))
    return out


def rough(w, mid=None):
    """Half its own wobble, half the middle wobble of the group in that year. w: the wobbles."""
    mid = over(w, np.median) if mid is None else mid
    return 0.5 * np.where(np.isnan(w), mid, w) + 0.5 * mid


# ====================================================================== the data
class Data:
    """All numbers. src and repo say where the files lie, so that a test can put files there that really end in some year.
    cut: throw away every later number while loading, before the engine sees anything. A line without a single number is unknown to everybody and is left out."""
    def __init__(self, cut=None, src=DATA, repo=REPO, extra=EXTRA):
        self.cut, self.src = cut, src
        keep = lambda p: [(y, v) for y, v in p if v is not None and (cut is None or y < cut + 1)]
        self.S = {}
        for f in ('series.json', 'engine-extra.json'):
            for s in json.load(open(src + f, encoding='utf-8'))['series']:
                if '.un' in s['id'] and s['group'] == 'births':
                    continue                            # old forecasts of the UN are no counts
                p = keep(s['points'])
                if p:
                    self.S[s['id']] = dict(s, points=p)
        self.eco = repo + 'Assets/Resources/Data/economy/'
        load = lambda f: json.load(open(self.eco + f, encoding='utf-8'))
        I = load('industries.json')
        self.ind = dict(gdp=keep(I['gdp']), deflator=keep(I['deflator']), industries=[dict(id=i['id'], name=i['name'], valueAdded=keep(i['valueAdded'])) for i in I['industries']])
        self.households = keep(load('history.json')['series']['households']['points'])
        X = json.load(open(extra, encoding='utf-8'))
        cutall = lambda x: {k: cutall(v) for k, v in x.items()} if isinstance(x, dict) else keep(x) if isinstance(x, list) and x and isinstance(x[0], list) else x
        self.law = {k: cutall(v) for k, v in X.items() if k != 'opec'}
        self.opec = X['opec']['years']                    # spans of years; whoever asks for year T looks at T only

    @property
    def cir(self):
        """Who buys from whom, in 2024. No forecast may use it: only the shocks (which say so) and the variants 14, 22 and 23."""
        assert self.cut is None, 'this table is of 2024'
        return json.load(open(self.eco + 'circuit.json', encoding='utf-8'))

    def pts(self, i):
        return self.S[i]['points'] if i in self.S else []

    def table(self, ids, y0, y1):
        out = np.full((len(ids), y1 - y0 + 1), nan)
        for r, i in enumerate(ids):
            for y, v in (self.pts(i) if isinstance(i, str) else i):
                if y == int(y) and y0 <= y <= y1:
                    out[r, int(y) - y0] = v
        return out


class Group:
    """One group of lines with the causes known in each year.
    when:  the year (as a column) in which each number was known. Mostly its own year. An outcome teaches the rule, and is scored, only from then on.
    drawn: the number itself was drawn afterwards between two counts, so a forecast that starts from it knows a little of the future. It is not scored.
    point: the year from which a carried number really is.   kinds: lines of one kind that make their bands from their own misses first."""
    def __init__(g, id, name, unit, y0, ids, names, v, causes, X, home, base=True, centre=True, odds=False, sign=None, units=None,
                 own=None, back=20, least=5, single=False, whole=False, scored=None, when=None, drawn=None, point=None, kinds=None):
        g.id, g.name, g.unit, g.y0, g.ids, g.names, g.v = id, name, unit, y0, ids, names, v
        g.causes, g.X, g.home, g.base, g.centre, g.odds = causes, X, home, base, centre, odds
        g.sign = np.ones(len(ids)) if sign is None else np.asarray(sign, float)
        g.units = units or [unit] * len(ids)
        g.own = pace(v) if own is None else own
        g.wob = wobble(v, back, least, None if drawn is None else when)
        g.min_band = 5 if single else MIN_BAND
        g.whole = whole
        g.scored = np.ones(len(ids), bool) if scored is None else scored
        g.when = np.repeat(np.arange(v.shape[1])[None], len(ids), 0) if when is None else when
        g.drawn = np.zeros(v.shape, bool) if drawn is None else drawn
        g.point, g.kinds = point, kinds
        k = g.X.shape[-1]
        g.zero = np.zeros(k, bool)           # laws: measured from nought, and silent where unknown
        g.lead = np.zeros(k)                 # a law with lead 1 is the backbone: the past corrects it instead of proving it
        g.voice = np.zeros(k, bool)          # a law that has too few cases far ahead keeps the weight of the farthest nearer distance that had enough
        g.steps, g.again = False, None       # far ahead step by step: `again(t, years ahead, path)` gives the causes' numbers at a point the forecast itself has reached
        g.speaks = None                      # the column of a law that speaks only where its number is known: all other forecasts are made by the rule that has never heard of it
        g.states = None                      # kinds of starting years [line, year] that make their ranges from their own misses, like `kinds` of lines, up to ten years ahead

    def real(g, v):
        """back from the even line to the number people read"""
        v = np.asarray(v, float)
        if g.odds:
            return 100 / (1 + np.exp(-v))
        return np.exp(v)


# ====================================================================== fitting
def middle(x):
    """the median of numbers without gaps; the same as np.median, without its detours, because `fit` asks for it 100,000 times"""
    n = len(x) // 2
    if len(x) % 2:
        return np.partition(x, n)[n]
    p = np.partition(x, (n - 1, n))
    return (p[n - 1] + p[n]) / 2


def fit(Z, y, u, pull, base, huber=True, rounds=3):
    """Ridge weights: small weights are safer. Rows u = how much each example counts. Far-off rows count less."""
    p = Z.shape[1]
    A = np.concatenate([Z, np.ones((len(y), 1))], 1) if base else Z
    D = np.zeros(A.shape[1])
    D[:p] = pull
    D += 1e-12
    diagonal = np.diag_indices(A.shape[1])
    w = u
    b = np.zeros(A.shape[1])
    for r in range(rounds + 1 if huber else 1):
        Aw = A * w[:, None]
        M = Aw.T @ A
        M[diagonal] += D
        b = np.linalg.solve(M, Aw.T @ y)
        if r == rounds or not huber:
            break
        e = np.abs(y - A @ b)
        s = 1.4826 * middle(e)
        if s <= 0:
            break
        w = u * np.minimum(1.0, 1.345 * s / np.maximum(e, 1e-300))
    return (b[:p], b[p]) if base else (b, 0.0)


def in_order(g, ok, h):
    """Starting years, lines and years of knowing of all pairs (s, s + h) in ok[line, s], in the order in which their ends became known."""
    s, i = np.nonzero(ok.T)
    when = g.when[i, s + h]
    o = np.argsort(when, kind='stable')
    return s[o], i[o], when[o]


class Run:
    """All forecasts of one group by one setting, for every year. mid[line, year, distance]."""
    def __init__(r, g, drop=None, only=None, pull=PULL, huber=True, start=None, guests=(), home=None, first=None, weigh=True, keep=False, steps=True):
        n, T = g.v.shape
        r.g = g
        home = home or g.home
        base = g.base
        k = g.X.shape[-1]
        use = np.ones(k, bool)
        if only is not None:
            use[:] = False
            use[only] = True
        out = drop if isinstance(drop, list) else [] if drop is None else [drop]
        for d in out:
            if d == 'usual':
                base = False
            else:
                use[d] = False
        r.home = home
        r.plain = None
        tables = [g] + list(guests)
        r.mid = [np.full(q.v.shape + (len(H),), nan) for q in tables]
        r.part = [np.zeros(q.v.shape + (len(H), k + 1)) for q in tables] if keep else None
        far = [np.zeros(q.v.shape) for q in tables]            # what goes on beyond the farthest rule
        last = [np.full(q.v.shape, nan) for q in tables]
        r.fitted = np.zeros((T, len(H)), bool)
        r.weights = np.full((T, len(H), k + 1), nan)
        r.rule = {}                                              # the rule of each year and distance, for forecasts made step by step
        first = 0 if first is None else first - g.y0
        somebody = np.any([np.isfinite(q.v).any(0) for q in tables], 0)          # years in which at least one line has a number
        okrow = ~np.isnan(g.v) & ~np.isnan(g.own)
        kept, mid0 = np.full((T, k), nan), np.zeros((T, k))      # weight of each cause per unit of its number, and what it was measured against, from the farthest distance that had enough cases
        if start is not None:
            okrow[:, :max(0, start - g.y0)] = False
        for hi, h in enumerate(H):
            if h >= T:
                continue
            y = (g.v[:, h:] - g.v[:, :-h]) / h
            ok = okrow[:, :-h] & ~np.isnan(y)
            s, i, when = in_order(g, ok, h)                    # an outcome counts from the year in which it was known
            Y = y[i, s] - (g.own[i, s] if home == 'own' else 0.0)
            XX = (g.X[i, s] if g.X.ndim == 3 else g.X[i, s, hi])[:, use]
            K = ~np.isnan(XX)
            X0 = np.where(K, XX, 0.0)
            cen = g.centre & ~g.zero[use]
            if g.lead[use].any():
                Y = Y - X0 @ g.lead[use]
            count = np.searchsorted(when, np.arange(T), 'right')
            u0 = 1.0 / h if weigh else 1.0
            for t in range(max(first, h), T):
                if not somebody[t]:
                    continue
                c = count[t]
                go = c / h >= MIN_CASES
                if go:
                    kk = K[:c]
                    xx = X0[:c]
                    yy = Y[:c]
                    lead = g.lead[use]
                    m = kk.sum(0)
                    on = m / h >= MIN_CASES
                    mm = np.maximum(m, 1)
                    mean = np.where(cen, xx.sum(0) / mm, 0.0)
                    sd = np.sqrt(np.maximum((xx * xx).sum(0) / mm - mean ** 2, 0))
                    on &= sd > 1e-12
                    mute = g.voice[use] & ~on & ~np.isnan(kept[t, use])
                    old = np.where(mute, np.nan_to_num(kept[t, use]), 0.0)
                    if mute.any():
                        yy = yy - np.where(kk, xx - mid0[t, use], 0.0) @ old
                    sd = np.where(on, sd, 1.0)
                    Z = np.where(kk, (xx - mean) / sd, 0.0) * on
                    w, b = fit(Z, yy, np.full(c, u0), pull, base, huber)
                    kept[t, use], mid0[t, use] = np.where(on, w / sd, kept[t, use]), np.where(on, mean, mid0[t, use])
                    r.fitted[t, hi] = True
                    r.rule[t, hi] = (use, on, mean, sd, w, b, lead)
                    full = np.zeros(k)
                    full[use] = np.where(on, w / sd, 0)
                    r.weights[t, hi, :k] = 0
                    r.weights[t, hi, :k][use] = np.where(on, w, 0)
                    r.weights[t, hi, k] = b
                for qi, q in enumerate(tables):
                    if go:
                        xq = (q.X[:, t] if q.X.ndim == 3 else q.X[:, t, hi])[:, use]
                        zq = np.where(np.isnan(xq), 0.0, (xq - mean) / sd) * on
                        parts = zq * w + np.where(np.isnan(xq), 0.0, xq) * lead + np.where(np.isnan(xq), 0.0, xq - mid0[t, use]) * old
                        rate = parts.sum(1) + b
                        usual = np.full(len(rate), b)
                        if home == 'own':
                            rate = rate + q.own[:, t]
                            usual = usual + q.own[:, t]
                        r.mid[qi][:, t, hi] = q.v[:, t] + h * rate
                        last[qi][:, t] = h * rate
                        far[qi][:, t] = usual
                        if keep:
                            p = r.part[qi][:, t, hi]
                            p[:, :k][:, use] = h * parts
                            p[:, k] = h * b
                            if home == 'own':
                                p[:, 0] += h * q.own[:, t]
                    elif hi and r.fitted[t].any():
                        hf = H[np.flatnonzero(r.fitted[t]).max()]
                        more = (h - hf) * far[qi][:, t]
                        r.mid[qi][:, t, hi] = q.v[:, t] + last[qi][:, t] + more
                        if keep:
                            fi = H.index(hf)
                            r.part[qi][:, t, hi] = r.part[qi][:, t, fi]
                            r.part[qi][:, t, hi, k] += more - ((h - hf) * q.own[:, t] if home == 'own' else 0)
                            if home == 'own':
                                r.part[qi][:, t, hi, 0] += (h - hf) * q.own[:, t]
        if g.speaks is not None and use[g.speaks]:
            r.plain = Run(g, drop=out + [g.speaks], only=only, pull=pull, huber=huber, start=start, guests=guests, home=home, first=first + g.y0, weigh=weigh, keep=keep, steps=False)
            for qi, q in enumerate(tables):
                silent = np.isnan(q.X[..., g.speaks])
                silent = silent if silent.ndim == 3 else np.repeat(silent[:, :, None], len(H), 2)
                r.mid[qi] = np.where(silent, r.plain.mid[qi], r.mid[qi])
                if keep:
                    r.part[qi] = np.where(silent[..., None], r.plain.part[qi], r.part[qi])
        if g.steps and steps:
            r.step_by_step(tables, keep)
        for qi, q in enumerate(tables):
            r.mid[qi][np.isnan(q.own)] = nan
            if q.whole:
                r.add_up(qi, q, keep)

    def step_by_step(r, tables, keep=False):
        """Far ahead (15, 20, 25 years) go in steps: the rules of 5 and 10 years are used again on the numbers the forecast itself has reached. `again` of a group says which numbers those are.
        A law that speaks only where its number is known is silent there, so there the rules without it are used."""
        i5, i10 = H.index(5), H.index(10)
        rules = (r.plain or r).rule

        def ahead(q, t, x, hi):
            """what the rule of this distance adds, cause by cause; the last one is the usual pace"""
            use, on, mean, sd, w, b, lead = rules[t, hi]
            out = np.zeros((len(x), len(use) + 1))
            x = x[:, use]
            z = np.where(np.isnan(x), 0.0, (x - mean) / sd) * on
            out[:, :-1][:, use] = z * w + np.where(np.isnan(x), 0.0, x) * lead
            out[:, -1] = b
            return H[hi] * out
        for qi, q in enumerate(tables):
            for t in range(q.v.shape[1]):
                if (t, i5) not in rules or (t, i10) not in rules:
                    continue
                path = {0: q.v[:, t], 5: r.mid[qi][:, t, i5].copy(), 10: r.mid[qi][:, t, i10].copy()}
                part = {10: r.part[qi][:, t, i10].copy()} if keep else None
                for at in (10, 20):
                    x = q.again(t, at, path)
                    for more, hi in ((5, i5), (10, i10)):
                        a = ahead(q, t, x, hi)
                        path[at + more] = path[at] + a.sum(1)
                        if keep:
                            part[at + more] = part[at] + a
                for h in (15, 20, 25):
                    r.mid[qi][:, t, H.index(h)] = path[h]
                    if keep:
                        r.part[qi][:, t, H.index(h)] = part[h]

    def add_up(r, qi, q, keep):
        """Shares of a whole: stretch them so that they add up to what they add up to today. Numbers drawn afterwards have no say in it."""
        now = np.exp(q.v)[:, :, None]
        then = np.exp(r.mid[qi])
        both = ~np.isnan(now) & ~np.isnan(then) & ~q.drawn[:, :, None]
        with np.errstate(all='ignore'):
            shift = np.log(np.where(both, now, 0).sum(0) / np.where(both, then, 0).sum(0))
        r.mid[qi] += shift[None]
        if keep:
            r.part[qi][..., -1] += np.where(np.isfinite(shift), shift, 0)[None]


def still(g):
    return np.repeat(g.v[:, :, None], len(H), 2)


def trend(g, own=None, part=1.0):
    """the last pace goes on; part=0.5: half of it"""
    own = g.own if own is None else own
    return g.v[:, :, None] + part * own[:, :, None] * np.array(H)[None, None]


def usual(g, guests=()):
    """every line grows at the usual pace of its group so far; for shares of a whole that is standing still"""
    if not g.base:
        return [still(q) for q in (g, *guests)]
    return Run(g, only=[], home='usual', guests=guests, steps=False).mid             # a rival stays as it is, also where the engine goes in steps


def truth(g):
    """what came, as far as it is confirmed today"""
    n, T = g.v.shape
    seen = np.where(g.when < NEVER, g.v, nan)
    out = np.full((n, T, len(H)), nan)
    for hi, h in enumerate(H):
        if h < T:
            out[:, :-h, hi] = seen[:, h:]
    return out


# ====================================================================== bands from past misses
def held(m, z, levels):
    """The levels that would have held these shares of the misses, had each stretch of time been judged by the others only. m: misses, z: number of the stretch."""
    c, x = len(m), np.sort(m)
    at = np.searchsorted(x, m, 'right')
    r = np.empty(c)
    for u in range(z.max() + 1):
        w = np.flatnonzero(z == u)
        if len(w):
            r[w] = (at[w] - np.searchsorted(np.sort(m[w]), m[w], 'right')) / max(1, c - len(w))
    r.sort()
    return [min(1.0, r[min(c - 1, math.ceil(q * c) - 1)] + 1 / c) for q in levels]


def misses(tabs, levels=(0.8, 0.5), only=None):
    """Points 1 and 2 of `bands`: half widths where enough forecasts have ended, where that is, and where two whole stretches of time have ended. tabs: (group, mid, lines that count).
    only: the starting years [line, year] whose misses are asked, if there is one group."""
    T = tabs[0][0].v.shape[1]
    mid = over(np.concatenate([g.wob[u] for g, _, u in tabs]), np.median)
    R = [rough(g.wob, mid) for g, _, _ in tabs]
    R = [np.log(np.where(r > 0, r, nan)) for r in R]
    err = np.concatenate([np.where(g.drawn[:, :, None], nan, np.abs(m - truth(g)))[u] for g, m, u in tabs])
    if only is not None:
        err = np.where(only[:, :, None], err, nan)
    logr = np.concatenate([r[u] for r, (_, _, u) in zip(R, tabs)])
    when = np.concatenate([g.when[u] for g, _, u in tabs])
    somebody = np.any([np.isfinite(g.v).any(0) for g, _, _ in tabs], 0)
    line, power, two = np.full((T, len(H), len(levels)), nan), np.zeros((T, len(H))), np.zeros((T, len(H)), bool)
    for hi, h in enumerate(H):
        if h >= T:
            continue
        s, i = np.nonzero((np.isfinite(err[:, :, hi]) & np.isfinite(logr)).T)
        k = when[i, s + h]
        o = np.argsort(k, kind='stable')
        s, i, k = s[o], i[o], k[o]
        e, x, L = err[i, s, hi], logr[i, s], max(h, 5)
        count = np.searchsorted(k, np.arange(T), 'right')
        for t in range(h, T):
            c = count[t]
            if c / h < tabs[0][0].min_band or not somebody[t]:
                continue
            a, b = x[:c], e[:c]
            some = b > 1e-12                                  # how much does a rough line miss more? learned like any other cause
            mean, sd = a[some].mean() if some.any() else 0.0, a[some].std() if some.any() else 0.0
            if sd > 1e-9:
                w, _ = fit(((a[some] - mean) / sd)[:, None], np.log(b[some]), np.full(int(some.sum()), 1.0 / h), PULL, True)
                power[t, hi] = min(1.0, max(0.0, w[0] / sd))
            m = b / np.exp(power[t, hi] * a)
            y = np.sort(m)
            n = len(np.unique(s[:c]))                         # starting years
            two[t, hi] = n / L >= 2
            level = held(m, (t - h - s[:c]) // L, levels) if two[t, hi] else [min(1.0, q * (1 + h / n)) for q in levels]
            line[t, hi] = [y[min(c - 1, math.ceil(q * c - 1e-9) - 1)] for q in level]
    return [line[None] * np.exp(power[None] * r[:, :, None])[..., None] for r in R], np.isfinite(line[:, :, 0]), two


def widen(halves, alive, own, two):
    """Points 3 and 4 of `bands`: distances without enough misses of their own, and never narrower farther ahead.
    halves, alive: for every group of the pool the half widths and which lines have a number, known in its year, in which year. Only these are asked how fast misses grow:
    asking lines that nobody had heard of yet was a small leak, and asking each group alone gave one country two ranges."""
    halves = [x.copy() for x in halves]
    for t in range(len(own)):
        have = two[t] if two[t].any() else own[t]
        for hi in range(1, len(H)):
            if have[hi] or not have[:hi].any():
                continue
            k = np.flatnonzero(have[:hi])
            g = np.ones(halves[0].shape[3])
            if two[t].any() and len(k) > 1:
                r = np.concatenate([np.log(x[a[:, t], t, k[-1]] / x[a[:, t], t, k[-2]]) for x, a in zip(halves, alive)]) / math.log(H[k[-1]] / H[k[-2]])
                r = r[np.isfinite(r).all(1)]
                g = np.clip(np.median(r, 0), 1, 2) if len(r) else g
            for x in halves:
                x[:, t, hi] = x[:, t, k[-1]] * (H[hi] / H[k[-1]]) ** g
    return [np.where(np.isnan(x), nan, np.fmax.accumulate(x, axis=2)) for x in halves]


def bands(tabs):
    """Half width of the band for every line, year and distance: as wide as the same method has missed before. tabs: groups that share one rule, as (group, mid, lines that count).
    1 Lines miss together in the same years, so 51 states in one year are not 51 cases. The level is read off by leaving out one stretch of time after the other
      (as long as the distance, at least 5 years) and asking the others.
    2 How much more a rough line misses is learned from the misses that have ended, pulled toward nothing like every other cause.
    3 A distance at which fewer than two such stretches have ended takes the band of the farthest one that has them, and widens it as fast as the misses have grown with distance so far:
      at least in step with the years, at most with their square. In the first years no distance has two stretches: then 80 of 100 x (1 + distance / starting years), and in step.
    4 Never narrower farther ahead.
    5 One rule, one pool: states and lands miss together, and one country gets one range. But lines of another kind (the calmer records beside the technologies we show,
      the richest 1% beside billionaires) lend their misses only as long as a kind has none of its own.
    6 Kinds of starting years (`states` of a group: things in homes that are falling) do the same up to ten years ahead. Beyond that too few of them have ended:
      there the wider one of two, their own range at ten years and the range of all at that distance."""
    raw, own, two = misses(tabs)
    alive = [np.isfinite(g.v) & (g.when <= np.arange(g.v.shape[1])) & u[:, None] for g, _, u in tabs]
    out = widen(raw, alive, own, two)
    for q, (g, m, _) in enumerate(tabs):
        for kind in g.kinds or ():
            (x,), o, w = misses([(g, m, kind)])
            none = ~o.any(1)
            x[:, none], o[none], w[none] = raw[q][:, none], own[none], two[none]
            out[q][kind] = widen([x], [alive[q] & kind[:, None]], o, w)[0][kind]
        for kind in g.states or ():
            (x,), o, w = misses([(g, m, np.ones(len(g.ids), bool))], only=kind)
            none = ~o.any(1)
            x[:, none], o[none], w[none] = raw[q][:, none], own[none], two[none]
            x, k = widen([x], [alive[q] & kind], o, w)[0], H.index(10) + 1
            x[:, :, k:] = np.fmax(x[:, :, k - 1:k], out[q][:, :, k:])
            out[q][kind] = x[kind]
    return out


def bands_plan(g, mid, lend=None, rough_on=True, window=None, levels=(0.8, 0.5), never=False, years=False):
    """The first rule for the bands, kept to show what changed. Misses are divided by the full roughness of the line; lines x years / distance counts as the number of cases.
    never: never narrower farther ahead (as first published). years: count starting years instead of lines (the repair the critic proposed)."""
    n, T = g.v.shape
    R = rough(g.wob) if rough_on else np.ones(g.v.shape)
    miss = np.where(g.drawn[:, :, None], nan, np.abs(mid - truth(g)) / R[:, :, None])
    miss[~np.isfinite(miss)] = nan
    line = np.full((T, len(H), len(levels)), nan)
    for hi, h in enumerate(H):
        if h >= T:
            continue
        s, i, when = in_order(g, ~np.isnan(miss[:, :-h, hi]), h)
        m = miss[i, s, hi]
        for t in range(h, T):
            c = np.searchsorted(when, t, 'right')
            c0 = np.searchsorted(when, t - window, 'right') if window else 0
            k = (c - c0) / h
            if k >= g.min_band:
                x = np.sort(m[c0:c])
                for a, q in enumerate(levels):
                    lv = min(1.0, q * (1 + (h / len(np.unique(s[c0:c])) if years else 1 / k)))
                    line[t, hi, a] = x[min(len(x) - 1, math.ceil(lv * len(x)) - 1)]
            elif lend is not None and not np.isnan(lend[t, hi, 0]):
                line[t, hi] = lend[t, hi]
            elif hi:
                line[t, hi] = line[t, hi - 1] * h / H[hi - 1]
    if never:
        line = np.where(np.isnan(line), nan, np.fmax.accumulate(line, axis=1))
    return line, line[None] * R[:, :, None, None]


# ====================================================================== scores
def rank(x):
    o = np.argsort(x, kind='stable')
    r = np.empty(len(x))
    r[o] = np.arange(len(x), dtype=float)
    u, inv, cnt = np.unique(x, return_inverse=True, return_counts=True)
    s = np.zeros(len(u))
    np.add.at(s, inv, r)
    return s[inv] / cnt[inv]


def corr(a, b):
    a, b = a - a.mean(), b - b.mean()
    d = math.sqrt((a * a).sum() * (b * b).sum())
    return float((a * b).sum() / d) if d > 0 else 0.0


# Student's t for a 90% range with 1, 2, 3 ... 20 degrees of freedom
T90 = (6.314, 2.920, 2.353, 2.132, 2.015, 1.943, 1.895, 1.860, 1.833, 1.812, 1.796, 1.782, 1.771, 1.761, 1.753, 1.746, 1.740, 1.734, 1.729, 1.725)
LONG = 1.5             # a stretch is 1.5 times as long as the distance, at least 7.5 years
LONG_ALL = 20          # stretch in years for averages over all distances


def spread(x):
    """Half width of the 90% range of a sum of separate stretches x."""
    q = len(x)
    return T90[min(q - 1, len(T90)) - 1] * x.std(ddof=1) * math.sqrt(q)


def stretches(N, L):
    q = int(N // L)
    return np.array_split(np.arange(N), q) if q >= 3 else None


def honest(A, B, L):
    """By how many % the misses A are smaller than the misses B, with a 90% range. A, B: sums per starting year, in order of time.
    Trials of neighbouring years overlap, so only whole stretches of L years count as separate cases. Fewer than three stretches: no range.
    How often such a range errs on made-up numbers with nothing to find: work/lab.py, printed in the log of METHOD.md."""
    N = len(A)
    if N == 0 or B.sum() <= 0:
        return None
    r = A.sum() / B.sum()
    p = stretches(N, L)
    if p is None:
        return [100 * (1 - r), None, None, int(N // L)]
    w = 100 * spread(np.array([(A[i] - r * B[i]).sum() for i in p])) / B.sum()
    return [100 * (1 - r), 100 * (1 - r) - w, 100 * (1 - r) + w, len(p)]


def gain(A, B, C, h):
    """By how many % the average miss A is smaller than B, h years ahead. C: number of trials per starting year."""
    use = C > 0
    return honest(A[use], B[use], LONG * max(h, 5))


ERAS = ((1950, 1972), (1973, 1989), (1990, 2025))


def loss(g, mid):
    """miss of each forecast in the unit people read: % of the number, or points for shares of homes; and the plain size used for averages"""
    t = truth(g)
    if g.odds:
        e = np.abs(g.real(mid) - g.real(t))
        return e, e
    e = np.abs(mid - t)
    return 100 * np.expm1(np.minimum(e, 20)), e


SIMPLE = ('still', 'trend', 'half', 'usual')            # the simple rivals: nobody has to fit anything but an average


def score(g, mids, band=None, since=FIRST_SCORED, plan=None):
    """mids: dict with causes, still, trend, pace, half, usual. All are judged on the same forecasts. plan: the bands as first planned, counted beside the others."""
    T = g.v.shape[1]
    yrs = np.arange(T) + g.y0
    t = truth(g)
    okall = ~np.isnan(t)
    for m in mids.values():
        okall &= ~np.isnan(m)
    okall &= (yrs >= since)[None, :, None] & g.scored[:, None, None] & ~g.drawn[:, :, None]
    out = {}
    L = {k: loss(g, m) for k, m in mids.items()}
    chg = lambda m: m - g.v[:, :, None]
    names = list(mids)
    for hi, h in enumerate(H):
        ok = okall[:, :, hi]
        N = int(ok.sum())
        if N == 0:
            continue
        o = dict(distance=h, trials=N, years=int(ok.any(0).sum()), first=int(yrs[ok.any(0)].min()), last=int(yrs[ok.any(0)].max()))
        for k in names:
            o['miss_' + k] = float(np.median(L[k][0][:, :, hi][ok]))
            o['mean_' + k] = float(L[k][1][:, :, hi][ok].mean())
        sums = {k: np.where(ok, L[k][1][:, :, hi], 0).sum(0) for k in names}
        cnt = ok.sum(0)
        for k in names[1:]:
            o['better_' + k] = gain(sums[names[0]], sums[k], cnt, h)
        o['best_simple'] = min((k for k in SIMPLE if k in mids), key=lambda k: sums[k].sum())       # picked afterwards, so this rival is stronger than anybody could have been then
        o['better_best'] = o['better_' + o['best_simple']]
        a, f = chg(t)[:, :, hi], chg(mids[names[0]])[:, :, hi]
        mv = ok & (a != 0)
        o['direction'] = 100 * float((np.sign(a[mv]) == np.sign(f[mv])).mean()) if mv.any() else None
        up = float((a[mv] > 0).mean()) if mv.any() else 0
        o['usual_direction'] = 100 * max(up, 1 - up)
        # too high or too low? How many of 100 true values came lower than said, by the time the forecast was made
        low = (t[:, :, hi] < mids[names[0]][:, :, hi]) == (g.sign[:, None] > 0)
        o['lower'] = [100 * float(low[z].mean()) if z.sum() >= 20 else None for z in (ok & ((yrs >= a_) & (yrs <= b_))[None] for a_, b_ in ERAS)]
        beat, rk, rkt = [], [], []
        for c in np.flatnonzero(cnt >= 5):
            w = ok[:, c]
            aa, ff = a[w, c], f[w, c]
            ma, mf = np.median(aa), np.median(ff)
            z = (aa != ma) & (ff != mf)
            beat += list(np.sign(aa[z] - ma) == np.sign(ff[z] - mf))
            rk.append(corr(rank(aa), rank(ff)))
            tt = chg(mids['trend'])[w, c, hi]
            rkt.append(corr(rank(aa), rank(tt)))
        o['faster'] = 100 * float(np.mean(beat)) if beat else None
        o['winners'] = float(np.mean(rk)) if rk else None
        o['winners_trend'] = float(np.mean(rkt)) if rkt else None
        if band is not None:
            e = np.abs(mids[names[0]] - t)[:, :, hi]
            for a_, nm in enumerate(('inside80', 'inside50')):
                w = band[:, :, hi, a_]
                z = ok & ~np.isnan(w)
                o[nm] = 100 * float((e[z] <= w[z] + 1e-12).mean()) if z.any() else None
                if plan is not None:
                    w = plan[:, :, hi, a_]
                    o[nm + '_plan'] = 100 * float((e[z] <= w[z] + 1e-12).mean()) if z.any() else None
            w = band[:, :, hi, 0]
            z = ok & ~np.isnan(w)
            o['band_trials'] = int(z.sum())
            dec = [(100 * float((e[q] <= w[q] + 1e-12).mean()), int(a_)) for a_ in range(1950, 2030, 10) for q in [z & ((yrs >= a_) & (yrs < a_ + 10))[None]] if q.sum() >= max(20, g.scored.sum())]
            o['worst80'] = list(min(dec)) if dec else None
            if z.any():                                      # how wide: upper edge / lower edge; for homes the points between them
                m = mids[names[0]][:, :, hi][z]
                o['span80'] = float(np.median(g.real(m + w[z]) - g.real(m - w[z]) if g.odds else np.exp(np.minimum(2 * w[z], 50))))
                o['fine80'] = float((2 * w[z] + 10 * np.maximum(0, e[z] - w[z])).mean())           # width plus a fine for each miss outside: small is good
        out[h] = o
    return out


def worth_of(a, b):
    """a, b: sums of the misses with and without a cause, per starting year and distance"""
    r = b.sum(0) / a.sum(0)
    val = 100 * float(np.mean(r - 1))
    p = stretches(len(a), LONG_ALL)
    if p is None:
        return val, None, None, r
    adds = 100 * np.mean((b - r * a) / a.sum(0), 1)                                    # what each starting year adds
    w = spread(np.array([adds[i].sum() for i in p]))
    return val, val - w, val + w, r


def worth(g, full, less, since=FIRST_SCORED):
    """How much larger the average miss gets without a cause, averaged over the distances, with a 90% range from separate stretches of 20 years.
    With nothing to find this range errs somewhat more often than it should (work/lab.py), so a star must also beat copies from other lines (see backtest.py)."""
    T = g.v.shape[1]
    yrs = np.arange(T) + g.y0
    A, B = loss(g, full)[1], loss(g, less)[1]
    ok = ~np.isnan(A) & ~np.isnan(B) & (yrs >= since)[None, :, None] & g.scored[:, None, None] & ~g.drawn[:, :, None]
    a, b, c = np.where(ok, A, 0).sum(0), np.where(ok, B, 0).sum(0), ok.sum(0)          # year x distance
    use, yr = c.sum(0) > 0, c.sum(1) > 0
    val, lo, hi, r = worth_of(a[yr][:, use], b[yr][:, use])
    return dict(worth=val, low=lo, high=hi, by={int(h): round(100 * float(x - 1), 2) for h, x in zip(np.array(H)[use], r)})


# ====================================================================== the groups and their causes
def C(id, name, says):
    return dict(id=id, name=name, says=says)


def stack(*xs):
    """causes side by side; a cause that depends on the distance has a fourth axis"""
    if any(x.ndim == 3 for x in xs):
        xs = [x if x.ndim == 3 else np.repeat(x[:, :, None], len(H), 2) for x in xs]
        return np.stack(xs, -1)
    return np.stack(xs, -1)


def fill0(x):
    return np.where(np.isnan(x), 0.0, x)


# ---------------------------------------------------------------- industries
# Numbers that were not counted in their year but drawn afterwards (see the notes in industries.json).
CUT_1963 = ('banking', 'finance', 'insurance', 'legal', 'professional', 'other_services', 'software', 'internet', 'media_telecom', 'federal', 'state_local')      # cut out of wider lines with the shares of 1963
COUNTED = (1969, 1975, 1980, 1985, 1990, 1997, 2002, 2007, 2012, 2017)            # software against media: only these years have a figure, the years between are drawn
# The list of industries is of today. A person of 1950 could have listed these lines only together:
INTO = dict(software='professional', legal='professional', internet='media_telecom', hardware='manufacturing', banking='finance', insurance='finance')
CZ_INDUSTRY = dict(own=C('own', 'Its own pace', 'An industry that has been growing has buyers, skills and money, and these last for a while.'),
                   buyers=C('buyers', 'Pace of its buyers', 'If the industries that buy from it grow, it sells more.'),
                   suppliers=C('suppliers', 'Pace of its suppliers', 'Fast suppliers bring new or cheaper things to work with.'),
                   size=C('size', 'How large already', 'A very large industry has less room to grow.'),
                   price=C('price', 'Its price so far', 'What gets cheaper sells more, but earns less for each piece.'),
                   wants=C('wants', 'What richer people want', 'Richer people spend a smaller part on food and a larger part on health.'))


def counted(ids, y0, T):
    """The column in which each number was really known."""
    when, y = np.repeat(np.arange(T)[None], len(ids), 0), np.arange(T) + y0
    for r, k in enumerate(ids):
        if k in CUT_1963:
            when[r, y < 1963] = 1963 - y0
        if k in ('software', 'media_telecom'):
            for a, b in zip(COUNTED, COUNTED[1:]):
                when[r, (y > a) & (y < b)] = b - y0
    return when


def as_listed_in_1950(D):
    """The same economy in 19 lines: software and legal go into professional services, internet into media, computers and chips into manufacturing, banking and insurance into finance."""
    Q = copy.copy(D)
    va = {i['id']: dict(i['valueAdded']) for i in D.ind['industries']}
    pr = {k: {int(y): v for y, v in D.pts(f'ind.{k}.price')} for k in va}
    parts = {}
    for k in va:
        parts.setdefault(INTO.get(k, k), []).append(k)
    Q.S, lines = dict(D.S), []
    for i in D.ind['industries']:
        k = i['id']
        if k in INTO:
            del Q.S[f'ind.{k}.price']
            continue
        m = parts[k]
        lines.append(dict(id=k, name=i['name'], valueAdded=[(y, sum(va[q][y] for q in m)) for y in va[k]]))
        years = sorted(set.intersection(*(set(pr[q]) for q in m)))                     # prices: weighed by size in both years, like the lines themselves
        p, lv = [(years[0], 100.0)], 0.0
        for a, b in zip(years, years[1:]):
            sa, sb = sum(va[q][a] for q in m), sum(va[q][b] for q in m)
            lv += sum(0.5 * (va[q][a] / sa + va[q][b] / sb) * math.log(pr[q][b] / pr[q][a]) for q in m)
            p.append((b, 100 * math.exp(lv)))
        Q.S[f'ind.{k}.price'] = dict(D.S[f'ind.{k}.price'], points=p)
    Q.ind = dict(D.ind, industries=lines)
    return Q


def trade_of_2024(D, ids, own, share, scaled, chain):
    """The first version had two more causes, the pace of an industry's buyers and of its suppliers. They need the table of who buys from whom,
    and we have only the one of 2024. A forecast of the past may not use it, so they are out of the rule and live on as variants."""
    n, at = len(ids), {k: j for j, k in enumerate(ids)}
    F = np.zeros((n, n))
    cir = D.cir
    for a, b, v in cir['io']['flows']:
        if a in at and b in at:
            F[at[a], at[b]] = v
    np.fill_diagonal(F, 0)
    final = np.array([sum(max(0.0, cir['finalDemand'][k].get(q, 0) or 0) for q in ('pce', 'investment', 'government', 'exports')) for k in ids])
    va = np.array([cir['io']['accounts'][k]['valueAdded'] for k in ids])
    size = fill0(np.exp(share))
    out = np.zeros((2,) + own.shape)
    for t in range(own.shape[1]):
        r = size[:, t] / size[:, 2024 - 1947] if scaled else np.ones(n)
        f = F * r[:, None] * r[None]
        with np.errstate(all='ignore'):
            B = fill0(f / (f.sum(1) + final * r)[:, None])       # who buys from i
            A = fill0(f.T / (f.sum(0) + va * r)[:, None])        # whom i buys from
        if chain:
            B, A = np.linalg.solve(np.eye(n) - B, B), np.linalg.solve(np.eye(n) - A, A)
        out[0][:, t], out[1][:, t] = B @ fill0(own[:, t]), A @ fill0(own[:, t])
    return out


def industry(D, trade=None, chain=False):
    """trade: None (the rule), 'as it is' or 'scaled' (variants with the table of 2024)"""
    y0, y1 = 1947, 2025
    I = D.ind['industries']
    ids, names = [i['id'] for i in I], [i['name'] for i in I]
    n, T = len(ids), y1 - y0 + 1
    VA = D.table([i['valueAdded'] for i in I], y0, y1)
    G = D.table([D.ind['gdp'], D.ind['deflator']], y0, y1)
    VA[VA < 0.5] = nan                                    # numbers under half a billion dollars are rounding noise
    share = np.log(100 * VA / G[0])                       # in % of the economy
    whole = np.log(G[0] / G[1])                           # so that share times whole is billions of 2025 dollars
    when = counted(ids, y0, T) if n == 25 else np.where(np.isin(ids, ('other_services', 'federal', 'state_local'))[:, None], np.maximum(np.arange(T), 1963 - y0), np.arange(T))
    drawn = when > np.arange(T)[None]
    own = pace(share)
    there = ~np.isnan(share) & ~drawn                     # the average industry: only numbers that were known
    with np.errstate(all='ignore'):
        size = share - np.where(there, share, 0).sum(0) / there.sum(0)
    price = asof(pace(np.log(D.table([f'ind.{k}.price' for k in ids], y0, y1))), 3)
    inc = np.log(D.table(['USA.own'], y0, y1)[0])
    ok = ~np.isnan(share) & ~np.isnan(inc)
    x, y = np.where(ok, inc[None], 0), np.where(ok, share, 0)
    c = np.cumsum(ok, 1)
    with np.errstate(all='ignore'):
        sx, sy, sxx, sxy = (np.cumsum(q, 1) / c for q in (x, y, x * x, x * y))
        slope = np.where(c >= 10, (sxy - sx * sy) / (sxx - sx * sx), nan)
    grow = np.array([(inc[t] - inc[0]) / t if t else nan for t in range(T)])
    X, cz = dict(own=own, size=size, price=price, wants=slope * grow), ['own', 'size', 'price', 'wants']
    if trade:
        X['buyers'], X['suppliers'] = trade_of_2024(D, ids, own, share, trade == 'scaled', chain)
        cz = list(CZ_INDUSTRY)
    g = Group('industry', 'Industries: share of the US economy', '% of the economy', y0, ids, names, share, [CZ_INDUSTRY[k] for k in cz],
              stack(*(X[k] for k in cz)), 'still', base=False, centre=False, whole=True, when=when, drawn=drawn)
    g.econ = whole
    return g


def economy(g):
    """The whole economy: half the pace of the last ten years, half the pace of all years since 1947."""
    w = g.econ[None]
    p10 = pace(w)
    life = np.array([[(w[0, t] - w[0, 0]) / t if t else nan for t in range(w.shape[1])]])
    return 0.5 * p10 + 0.5 * life


def industry_size(g, run, ep, keep=True):
    """share forecast plus whole economy"""
    v = g.v + g.econ[None]
    cz = [C('economy', 'The whole economy', 'If the whole economy grows, most of its parts grow with it.')] + g.causes
    q = Group('industry_size', 'Industries: size', 'billion dollars of 2025', g.y0, g.ids, g.names, v, cz, g.X, 'still', base=False, when=g.when, drawn=g.drawn)
    add = g.econ[None, :, None] + ep[:, :, None] * np.array(H)
    q.mid = run.mid[0] + add
    if keep:
        p = run.part[0]
        q.part = np.concatenate([np.broadcast_to((ep[:, :, None] * np.array(H))[..., None], p.shape[:3] + (1,)), p], -1)
    return q


# ---------------------------------------------------------------- countries and lands
UNIT_Y = 'dollars a person (prices of 2021)'
CZ_STATE = [C('own', 'Its own pace', 'What grew keeps growing for a while, but fast growers slow down.'),
            C('gap', 'Distance to the richest', 'Who is behind can copy what the richest already know.'),
            C('work', 'People of working age', 'The more people of working age, the more hands for each mouth.'),
            C('towork', 'Workers still to come', 'The workers of the next 15 years are already born, so we can count them.'),
            C('invest', 'Share invested', 'Machines and roads made today are used tomorrow.'),
            C('school', 'Years of school', 'People who learned more can do more.'),
            C('open', 'Trade with others', 'Selling abroad brings ideas and large markets.')]
CZ_PEOPLE = [C('own', 'Its own pace', 'The number of people changes slowly, so the last pace is a good guide.'),
             C('turn', 'Pace turning', 'If growth has begun to slow, it mostly goes on slowing.'),
             C('births', 'Children per woman', "Today's children are tomorrow's parents."),
             C('young', 'Share of children', 'Many children today mean many parents soon.'),
             C('old', 'Share of old people', 'Where many are old, more people die than are born.'),
             C('rich', 'How rich', 'In rich countries people have fewer children, but more people move in.')]


def features_state(D, k, sfx, y0, y1, top5=None, output=None):
    """k: ids of countries or lands, sfx: '' or '.z' """
    J = lambda nm: D.table([f'{i}{sfx}.{nm}' for i in k], y0, y1)
    y = np.log(D.table([f'{i}.own' if sfx == '' else f'{i}.z.output' for i in k], y0, y1) if output is None else output)
    ppl = np.log(J('people'))
    if top5 is None:
        with np.errstate(all='ignore'):
            top5 = np.array([np.mean(np.sort(c[~np.isnan(c)])[-5:]) if (~np.isnan(c)).sum() >= 10 else nan for c in y.T])
    gap = top5[None] - y
    a65, a25, a15, a5, a0 = (asof(J(q), 3) for q in ('a65', 'a25', 'a15', 'a5', 'a0'))
    now = a25 + a15
    pp = pace(ppl, 5, 2, 8)
    come = np.full(y.shape + (len(H),), nan)
    for hi, h in enumerate(H):
        m = min(h, 15)
        then = a15 + a25 * (1 - m / 40) + a5 * min(1, m / 10) + a0 * min(1, max(0, (m - 10) / 5))
        come[:, :, hi] = np.log(then / now) / m - pp
    sch, ex = J('school'), J('exports')
    if sfx == '':
        so, eo = J('school.old'), J('exports.old')
        sch, ex = np.where(np.isnan(sch), so, sch), np.where(np.isnan(ex), eo, ex)
    inv = lately(J('invest'), 5)
    with np.errstate(all='ignore'):
        X = stack(pace(y), gap, 100 * now, come, inv, asof(sch, 5), np.log(lately(ex, 5)))
        XP = stack(pace(ppl), pace(ppl, 3, 2, 4) - pace(ppl), asof(J('births'), 3), asof(J('young'), 3), asof(J('old'), 3), y)
    return y, ppl, X, XP, top5


def states(D, maddison=False):
    y0, y1 = 1900, 2025
    k = [i[:3] for i, s in D.S.items() if s['group'] == 'state' and i.endswith('.people')]
    raw = None
    if maddison:
        raw = D.table([f'{i}.output' for i in k], y0, y1)
    y, ppl, X, XP, top5 = features_state(D, k, '', y0, y1, output=raw)
    nm = [D.S[f'{i}.people']['name'].split(':')[0] for i in k]
    g = Group('state', 'States: output per person', UNIT_Y, y0, k, nm, y, CZ_STATE, X, 'usual')
    p = Group('people', 'States: people', 'million people', y0, k, nm, ppl, CZ_PEOPLE, XP, 'own')
    z = [i[:-9] for i in D.S if i.endswith('.z.output')]
    zn = [D.S[f'{i}.z.output']['name'].split(':')[0] for i in z]
    zy, zp, ZX, ZXP, _ = features_state(D, z, '.z', y0, y1, top5=top5)
    zg = Group('land', 'Lands: output per person', UNIT_Y, y0, z, zn, zy, CZ_STATE, ZX, 'usual')
    zq = Group('land_people', 'Lands: people', 'million people', y0, z, zn, zp, CZ_PEOPLE, ZXP, 'own')
    return g, p, zg, zq


def total(id, name, g, p, mg, mp, pg=None, pp=None):
    """output of a whole country: output per person times people"""
    cz = [C('people', 'More people', 'More people make more things.')] + g.causes
    q = Group(id, name, 'billion dollars (prices of 2021)', g.y0, g.ids, g.names, g.v + p.v - math.log(1000), cz, g.X, 'usual')
    q.mid = mg + mp - math.log(1000)
    if pg is not None:
        q.part = np.concatenate([pp.sum(-1, keepdims=True), pg], -1)
    return q


# ---------------------------------------------------------------- technology
CZ_TECH = [C('own', 'Its own pace', 'A technology that has got better every year mostly goes on at about that pace.'),
           C('life', 'Its pace since birth', 'A long past tells more than the last ten years alone.'),
           C('chance', 'Part that is luck', 'An unsteady line with a short past may owe its pace to chance.'),
           C('made', 'How much is made', 'Practice makes cheap: each doubling of all that was ever made cuts the cost.')]
BITS = 'transistors supercomputer compute_per_dollar ai_training memory disk genome chess broadband gpu_per_dollar price_software transistor_price disk_old memory_old disk_density sea_cable compute_speed'.split()


def tech(D, bits=False, home='own'):
    y0, y1 = 1800, 2026
    S = [s for s in D.S.values() if s['group'] in ('tech', 'tech_more')]
    ids = [s['id'] for s in S]
    raw = D.table(ids, y0, y1)
    sg = np.array([1.0 if s['better'] == 'up' else -1.0 for s in S])
    rec = np.array(['so far' in s['unit'] for s in S])
    v = np.log(raw) * sg[:, None]
    n, T = v.shape
    when, point = np.repeat(np.arange(T)[None], n, 0), np.repeat(np.arange(T)[None], n, 0)
    v[rec], when[rec], point[rec] = stand(v[rec])
    own = pace(v)
    first = np.array([np.flatnonzero(~np.isnan(r))[0] for r in v])
    life = np.full(v.shape, nan)
    for i in range(n):
        t = np.arange(first[i] + 5, T)
        life[i, t] = (v[i, t] - v[i, first[i]]) / (t - first[i])
    w = wobble(v)
    L = np.full(v.shape, nan)
    for i in range(n):
        t = np.arange(T)
        L[i] = np.clip(t - first[i], 5, 10)
    with np.errstate(all='ignore'):
        c = w ** 2 / L
        mean, var, cm = over(own, np.mean, 5), over(own, np.var, 5), over(c, np.mean, 5)
        tau = np.maximum(var - cm, 0.1 * var)
        chance = c / (c + tau) * (mean - own)
    made = asof(pace(np.log(D.table(['made.' + i for i in ids], y0, y1))), 3)
    xs, cz = [own, life - own, chance, made], list(CZ_TECH)
    if bits:
        lab = np.array([1.0 if i.split('.')[1] in BITS else 0.0 for i in ids])
        xs.append(np.repeat(lab[:, None], T, 1))
        cz.append(C('bits', 'Bits, not atoms', 'Things made of information get cheaper faster than things made of matter.'))
    shown = np.array([s['group'] == 'tech' for s in S])
    return Group('tech', 'Technologies: price or performance', 'as named', y0, ids, [s['name'] for s in S], v, cz, stack(*xs), home, sign=sg,
                 units=[s['unit'] for s in S], scored=shown, when=when, point=point, kinds=[shown, ~shown])


# ---------------------------------------------------------------- things in homes
CZ_ADOPT = [C('own', 'Its own pace', 'What spreads fast now mostly goes on spreading for some years.'),
            C('full', 'How full already', 'When nearly everybody has it, few are left to join.'),
            C('fall', 'Past its peak', 'What people have begun to give up seldom comes back.'),
            C('age', 'How old it is', 'Old things have found their buyers already.')]


# Counts that lie on a dead straight line between two others: four or more equal yearly steps in a row, larger than 0.2 points (up to rounding). The source filled them in ("a few single years were filled in by the source").
# From the first to the last count that is taken as real; the years between are drawn. Found by work/straight.py, written down here as a list so that no forecast asks the future for it.
STRAIGHT = dict(electricity=((1938, 1942), (1949, 1953)), landline=((1911, 1920), (1989, 1993)), car=((1922, 1926),), fridge=((1958, 1963),), washer=((1948, 1952), (1960, 1964)),
                aircon=((1973, 1977), (1995, 2000)), stove=((1900, 1904), (1953, 1957)))


def filled(ids, y0, T):
    """the column in which each count of the homes was really known"""
    when = np.repeat(np.arange(T)[None], len(ids), 0)
    for r, k in enumerate(ids):
        for a, b in STRAIGHT.get(k.split('.')[1], ()):
            when[r, a + 1 - y0:b - y0] = b - y0
    return when


def adopt(D):
    y0, y1 = 1860, 2026
    S = [s for s in D.S.values() if s['group'] == 'adopt']
    ids = [s['id'] for s in S]
    raw = D.table(ids, y0, y1)
    homes = D.table([D.households], y0, y1)[0]            # millions
    uk, fr = D.table(['GBR.people', 'FRA.people'], y0, y1) / 2.6
    units = [s['unit'] for s in S]
    for r, s in enumerate(S):
        per = {'thousand phones': homes, 'thousand people': homes}.get(s['unit'])
        if s['id'] == 'adopt.videotex_uk':
            per = uk
        if s['id'] == 'adopt.videotex_fr':
            per = fr
        if per is not None:
            raw[r] = raw[r] / 10 / asof(per[None], 5)[0]
            units[r] = 'per 100 homes'
    p = np.clip(raw, 0.5, 99.5) / 100
    v = np.log(p / (1 - p))
    own = pace(v, 5, 2, 8)
    peak = np.fmax.accumulate(np.where(np.isnan(v), -np.inf, v), 1)
    n, T = v.shape
    age = np.full(v.shape, nan)
    for i in range(n):
        k = np.flatnonzero(~np.isnan(v[i]))
        if len(k):
            age[i, k[0]:] = np.log(1 + np.arange(T - k[0]))
    when = filled(ids, y0, T)
    g = Group('adopt', 'Things in American homes', '% of homes or people', y0, ids, [s['name'] for s in S], v, CZ_ADOPT,
              stack(own, v, peak - v, age), 'usual', odds=True, units=units, own=own, least=3, when=when, drawn=when > np.arange(T)[None])
    g.raw = raw
    return g


# ---------------------------------------------------------------- energy
CZ_ENERGY = [C('own', 'Its own pace', 'Power stations and pipes last for decades, so use changes slowly.'),
             C('turn', 'Pace turning', 'A pace that has begun to change mostly goes on changing.'),
             C('size', 'Share of all energy', 'A large source has less room to grow.'),
             C('price', 'Its price so far', 'A source that gets cheaper wins users.')]


def energy(D):
    y0, y1 = 1800, 2025
    S = [s for s in D.S.values() if s['group'] == 'energy']
    ids = [s['id'] for s in S]
    raw = D.table(ids, y0, y1)
    v = np.log(raw)
    own = pace(v)
    known = asof(raw, 10)
    with np.errstate(all='ignore'):
        size = v - np.log(np.nansum(known, 0))
    pr = {'energy.coal': 'tech.coal', 'energy.oil': 'tech_more.oil', 'energy.sun': 'tech.solar', 'energy.wind': 'tech.wind'}
    price = asof(pace(np.log(D.table([pr.get(i, 'none') for i in ids], y0, y1))), 3)
    return Group('energy', 'World energy by source', 'terawatt-hours a year', y0, ids, [s['name'].replace('World energy from ', '').replace('World energy, ', '').capitalize() for s in S],
                 v, CZ_ENERGY, stack(own, pace(v, 5, 3, 7) - own, size, price), 'usual')


# ---------------------------------------------------------------- wealth at the top
CZ_WEALTH = [C('own', 'Its own pace', 'What has moved for ten years often moves on for a while.'),
             C('high', 'Height against its past', 'A share far above its own past has more room to fall than to rise.'),
             C('cape', 'How dear shares are', 'The rich own most shares, and dear shares seldom stay dear.'),
             C('gains', 'Gains of shares', 'When shares have done much better than usual, the rich are richer for a while.')]


def wealth(D):
    y0, y1 = 1870, 2026
    rich = [i for i, s in D.S.items() if s['group'] == 'rich' and i.endswith('.top1')]
    ids = ['money.top1', 'money.top1.fed'] + rich + ['money.billionwealth', 'money.billionaires']
    raw = D.table(ids, y0, y1)
    world = D.table(['world.usd'], y0, y1)[0]
    raw[-2] = 100 * raw[-2] / world
    v = np.log(raw)
    cape = np.log(D.table(['money.cape'], y0, y1))
    ret = D.table(['money.return'], y0, y1)
    dear = (cape - sofar(cape))[0]
    ten = (lately(ret, 10, 10) - sofar(ret))[0]
    ten = np.concatenate([[nan], ten[:-1]])               # the gain of a year runs to January of the next, so the last one that is known is that of the year before
    us = np.array([i.startswith('money') for i in ids])[:, None]
    names = ['US, richest 1% (long count)', 'US, richest 1% (Fed count)'] + [D.S[i]['name'].split(':')[0] + ', richest 1%' for i in rich] + ['Wealth of all billionaires', 'Number of billionaires']
    units = ['% of all wealth'] * (2 + len(rich)) + ['% of a year of world output', 'people']
    n = len(ids)
    rep = lambda x: np.where(us, np.repeat(x[None], n, 0), nan)
    top = np.array([not i.startswith('money.billion') for i in ids])
    return Group('wealth', 'Wealth at the very top', 'as named', y0, ids, names, v, CZ_WEALTH, stack(pace(v), v - sofar(v), rep(dear), rep(ten)), 'still',
                 base=False, centre=False, units=units, kinds=[top, ~top])


# ====================================================================== yes or no: odds pulled toward the usual
def odds_fit(Z, y, u, pull=PULL, steps=12):
    """Logistic weights with the same pull: half weight at 20 independent cases. Returns weights and the base."""
    n, p = Z.shape
    q = float((u * y).sum() / u.sum())
    q = min(max(q, 1e-4), 1 - 1e-4)
    A = np.concatenate([Z, np.ones((n, 1))], 1)
    D = np.full(p + 1, pull * q * (1 - q))
    D[p] = 1e-9
    diagonal = np.diag_indices(p + 1)
    b = np.zeros(p + 1)
    b[p] = math.log(q / (1 - q))
    for _ in range(steps):
        m = 1 / (1 + np.exp(-np.clip(A @ b, -30, 30)))
        g = A.T @ (u * (y - m)) - D * b
        g[p] += D[p] * b[p]
        W = u * np.maximum(m * (1 - m), 1e-9)
        M = (A * W[:, None]).T @ A
        M[diagonal] += D
        s = np.linalg.solve(M, g)
        big = np.abs(s).max()
        if big > 2:
            s *= 2 / big
        b += s
        if big < 1e-8:
            break
    return b[:p], b[p], q


def odds_rule(X, y, u, least=MIN_CASES):
    """scale the causes, switch off the unknown, fit; gives back a function for new rows and the parts"""
    K = ~np.isnan(X)
    m = K.sum(0)
    ue = u[0]
    on = m * ue >= least
    mm = np.maximum(m, 1)
    X0 = np.where(K, X, 0)
    mean = X0.sum(0) / mm
    sd = np.sqrt(np.maximum((X0 ** 2).sum(0) / mm - mean ** 2, 0))
    on &= sd > 1e-12
    sd = np.where(on, sd, 1)
    Z = np.where(K, (X - mean) / sd, 0) * on
    w, b, q = odds_fit(Z, y, u)

    def use(x):
        z = np.where(np.isnan(x), 0, (x - mean) / sd) * on
        part = z * w
        return 1 / (1 + np.exp(-(part.sum(-1) + b))), part
    return use, q, w * on, b


# ---------------------------------------------------------------- the ten largest companies
BROAD = [('Oil and gas', ('oil', 'natural gas')), ('Telephones', ('telephones', 'mobile phones')), ('Medicine and health', ('medicine', 'health insurance')),
         ('Banks, insurance, payments', ('bank', 'insurance', 'payments', 'home loans')),
         ('Computers, chips, internet', ('computer', 'chip', 'software', 'internet search', 'social media', 'online shop', 'network', 'data storage', 'games', 'internet access', 'telephone equipment', 'artificial', 'phones and')),
         ('Shops', ('shops',)), ('Food, drink, household', ('drink', 'cigarette', 'food', 'soap', 'meat')),
         ('Cars, steel, engines, makers', ('cars', 'engines', 'steel', 'chemicals', 'aircraft', 'rockets', 'valves')), ('Mining, power, other', ('mining', 'electricity', 'energy trading', 'films'))]
FIX = {'nokia': 'Computers, chips, internet', 'spacex': 'Cars, steel, engines, makers', 'jnj': 'Medicine and health', 'abbott': 'Medicine and health', 'cvs': 'Medicine and health', 'unitedhealth': 'Medicine and health',
       'itt': 'Telephones', 'motorola': 'Computers, chips, internet', 'philipmorris': 'Food, drink, household', 'westernelectric': 'Computers, chips, internet', 'lucent': 'Computers, chips, internet'}


def broad(cid, trade):
    if cid in FIX:
        return FIX[cid]
    t = trade.lower()
    for name, words in BROAD:
        if any(w in t for w in words):
            return name
    return 'Mining, power, other'


CZ_TOP = [C('place', 'Place in the list', 'Number one falls out less often than number ten.'),
          C('lead', 'Size against number ten', 'A company far larger than the tenth can shrink and still stay.'),
          C('years', 'Years on the list', 'Who has stayed long has something that lasts.'),
          C('trade', 'Its trade is rising', 'If more companies of its trade enter the list, its trade has the wind behind it.'),
          C('churn', 'A quiet time', 'When few names have changed lately, few will change next.'),
          C('run', 'Its own growth', 'Who grows faster than number ten moves away from the edge.')]
TOP_LAWS = ()          # which of the two laws (4 churn, 5 run) have earned a place in the rule of the ten largest
LISTS = [('top.world.', 'World, by value'), ('top.usvalue.', 'United States, by value'), ('top.us.', 'United States, by sales')]


def top_lists(D):
    out = []
    for pre, name in LISTS:
        years = [int(y) for y, v in D.pts(pre + 'count') if v >= 10]
        L = {}
        for y in years:
            r = []
            for i, s in D.S.items():
                if i.startswith(pre) and i.split('.')[-1] not in ('count', 'all', 'share10'):
                    v = dict(D.pts(i)).get(y)
                    if v is not None:
                        c = i[len(pre):]
                        r.append((v, c, re.sub(r' \((US|the US) list\)|( sales| value)$', '', s['name']), broad(c, s['notes'].split('Trade: ')[1].split('. ')[0])))
            r.sort(key=lambda q: (-q[0], q[1]))
            L[y] = r[:10]
        out.append(dict(id=pre.split('.')[1], name=name, lists=L))
    return out


def same_list(l, a, b):
    """the sales list counted only factories, mines and oil until 1994"""
    return not (l['id'] == 'us' and a <= 1994 < b)


def top_rows(L):
    rows = []
    for li, l in enumerate(L):
        ys = sorted(l['lists'])
        for y in ys:
            r = l['lists'][y]
            prev = [q for q in ys if y - 10 <= q < y and same_list(l, q, y)]
            b5 = [q for q in ys if y - 7 <= q <= y - 3 and same_list(l, q, y)]
            b5 = min(b5, key=lambda q: abs(y - 5 - q)) if b5 else None
            for k, (v, c, nm, tr) in enumerate(r):
                here = sum(c == q[1] for p in prev for q in l['lists'][p]) / len(prev) if prev else nan
                seats = sum(q[3] == tr for q in r) - sum(q[3] == tr for q in l['lists'][b5]) if b5 else nan
                churn = sum(any(q[1] == x[1] for x in r) for q in l['lists'][b5]) / 10 if b5 else nan
                was = [q[0] for q in l['lists'][b5] if q[1] == c] if b5 else []
                run = (math.log(v / was[0]) - math.log(r[9][0] / l['lists'][b5][9][0])) / (y - b5) if was else nan
                stay = [nan] * len(H)
                for hi, h in enumerate(H):
                    if y + h in l['lists'] and same_list(l, y, y + h):
                        stay[hi] = float(any(c == q[1] for q in l['lists'][y + h]))
                rows.append((li, y, k, math.log(k + 1), math.log(v / r[9][0]), here, seats, churn, run, *stay))
    return np.array(rows, float).reshape(len(rows), 9 + len(H))


def top_ten(D, laws=None, deal=None):
    """odds that each of today's ten is still among the ten, and the trades of the ten to come"""
    L = top_lists(D)
    R = top_rows(L)
    if deal is not None:
        R = deal(R)
    cz = [0, 1, 2, 3] + list(TOP_LAWS if laws is None else laws)
    R = R[:, [0, 1, 2] + [3 + j for j in cz] + list(range(9, 9 + len(H)))]
    yr = R[:, 1]
    trades = [b[0] for b in BROAD]
    years = sorted(set(int(y) for y in yr))
    out = []
    ns = len(cz)
    for hi, h in enumerate(H):
        lab = R[:, 3 + ns + hi]
        for t in years:
            if t < FIRST_SCORED:
                continue
            tr = (yr + h <= t) & ~np.isnan(lab)
            now = yr == t
            if tr.sum() / 10 / h < MIN_CASES / 10 or tr.sum() / h < MIN_CASES:
                continue
            u = np.full(tr.sum(), 1.0 / h)
            use, q, w, b = odds_rule(R[tr, 3:3 + ns], lab[tr], u)
            p, part = use(R[now, 3:3 + ns])
            loo = []
            for j in range(ns):
                k = [a for a in range(ns) if a != j]
                us, *_ = odds_rule(R[tr][:, [3 + a for a in k]], lab[tr], u)
                loo.append(us(R[now][:, [3 + a for a in k]])[0])
            for li, l in enumerate(L):
                m = R[now, 0] == li
                if not m.any():
                    continue
                r = l['lists'][t]
                pp = p[m]
                past = l['lists'].get(t - h) if same_list(l, t - h, t) else None
                tn = sum(any(c[1] == x[1] for x in r) for c in past) if past else nan
                ys = [y for y in sorted(l['lists']) if t - 10 <= y <= t and same_list(l, y, t)]
                new = [x[3] for a, b_ in zip(ys, ys[1:]) for x in l['lists'][b_] if not any(x[1] == z[1] for z in l['lists'][a])]
                seat = np.array([sum(x[3] == T for x in r) for T in trades], float)
                come = np.array([new.count(T) for T in trades], float)
                mix = 0.5 * seat / 10 + 0.5 * (come / come.sum() if come.sum() else seat / 10)
                stay = np.array([sum(pp[a] for a in range(10) if r[a][3] == T) for T in trades])
                f = stay + (10 - pp.sum()) * mix
                act = l['lists'].get(t + h) if same_list(l, t, t + h) else None
                out.append(dict(list=l['id'], year=t, distance=h, names=[x[2] for x in r], ids=[x[1] for x in r], trades=[x[3] for x in r], odds=[float(x) for x in pp],
                                expect=float(pp.sum()), usual=10 * q, trend=float(tn), loo=[float(x[m].sum()) for x in loo], loo_odds=[[float(y) for y in x[m]] for x in loo],
                                seats=[float(x) for x in f], seats_now=[float(x) for x in seat],
                                stayed=None if act is None else [bool(any(x[1] == z[1] for z in act)) for x in r],
                                seats_then=None if act is None else [float(sum(x[3] == T for x in act)) for T in trades]))
    return dict(rows=out, trades=trades, causes=[CZ_TOP[j] for j in cz], lists=[(l['id'], l['name'], sorted(l['lists'])) for l in L])


# ---------------------------------------------------------------- recessions, falls and gains of shares
def monthly(D, i, y0=1871, y1=2026):
    out = np.full((y1 - y0 + 1) * 12, nan)
    for y, v in D.pts(i):
        m = round((y - y0) * 12)
        if 0 <= m < len(out):
            out[m] = v
    return out


CZ_REC = [C('spread', 'Long against short rate', 'When long loans cost less than short ones, lenders expect hard times.'),
          C('rise', 'More people without work', 'Once unemployment begins to rise, it mostly rises further.'),
          C('low', 'Few people without work', 'When nearly everybody has work, the next move is mostly down.')]


def recession(D, H_=12, delay=12, outside=False):
    """From every month: is any of the next H_ months a month of recession? A month's label is known `delay` months later.
    outside: the question asked only outside a recession. Then the rule and the usual rate learn only from months outside a recession, too."""
    Y0 = 1948
    R = monthly(D, 'money.recession.month', Y0)
    S = monthly(D, 'money.bond10y.month', Y0) - monthly(D, 'money.bill3m.month', Y0)
    U = monthly(D, 'month.unemployment', Y0)
    n = len(R)
    Uk = U.copy()
    for t in range(1, n):
        if np.isnan(Uk[t]):
            Uk[t] = Uk[t - 1]
    X = np.full((n, 3), nan)
    X[:, 0] = S
    for t in range(13, n):                               # last month's count is the newest one that is out
        w = Uk[t - 13:t]
        if not np.isnan(w).any():
            X[t, 1] = Uk[t - 1] - w.min()
        w = Uk[max(0, t - 120):t]
        w = w[~np.isnan(w)]
        if len(w) >= 60:
            X[t, 2] = Uk[t - 1] - w.mean()
    lab = np.full(n, nan)
    end = int(np.flatnonzero(~np.isnan(R)).max(initial=-1))          # -1: nobody counts recessions yet
    for t in range(n - H_):
        w = R[t + 1:t + 1 + H_]
        if not np.isnan(w).any() and t + H_ + delay <= end:
            lab[t] = float(w.max())
    ok = ~np.isnan(X[:, 0])
    p, base = np.full(n, nan), np.full(n, nan)
    loo = np.full((n, 3), nan)
    parts = np.full((n, 3), nan)
    for t in range(n):
        if not ok[t]:
            continue
        a = np.arange(0, max(0, t - H_ - delay + 1))
        a = a[ok[a] & ~np.isnan(lab[a]) & (R[a] == 0 if outside else True)]
        if len(a) / H_ < MIN_CASES:
            continue
        u = np.full(len(a), 1.0 / H_)
        use, base[t], w, b = odds_rule(X[a], lab[a], u)
        pp, part = use(X[t][None])
        p[t], parts[t] = pp[0], part[0]
        for j in range(3):
            k = [q for q in range(3) if q != j]
            us, *_ = odds_rule(X[a][:, k], lab[a], u)
            loo[t, j] = us(X[t][k][None])[0][0]
    return dict(y0=Y0, p=p, base=base, came=lab, now=R, loo=loo, parts=parts, X=X, causes=CZ_REC, H=H_)


CZ_FALL = [C('cape', 'How dear shares are', 'Dear shares have farther to fall.'),
           C('run', 'Rise of three years', 'After a long rise many buy only because it rose.'),
           C('last', 'Rise of last year', 'Falls often begin slowly: a bad year may bring a worse one.')]


def shares(D):
    y0 = 1871
    I = np.log(monthly(D, 'month.shares', y0))
    ny = len(I) // 12
    jan = I[::12]
    cape = np.full(ny, nan)
    for y, v in D.pts('money.cape'):
        cape[int(y) - y0] = math.log(v)
    X = np.full((ny, 3), nan)
    X[:, 0] = cape
    X[3:, 1] = jan[3:] - jan[:-3]
    X[1:, 2] = jan[1:] - jan[:-1]
    return I, jan, X, y0


def falls(D, years, depth=0.30):
    """From every January: will shares (with dividends, after inflation) stand 30% below today's value at some time within some years?"""
    I, jan, X, y0 = shares(D)
    ny = len(jan)
    lab = np.full(ny, nan)
    for a in range(ny):
        w = I[a * 12 + 1:(a + years) * 12 + 1]
        w = w[~np.isnan(w)]
        full = len(w) == years * 12
        if full and not np.isnan(I[a * 12]):               # only spans that have ended; the first version also counted falls inside spans still running
            lab[a] = float(w.min() <= I[a * 12] + math.log(1 - depth))
    ok = ~np.isnan(X[:, 0]) & ~np.isnan(jan)
    p, base = np.full(ny, nan), np.full(ny, nan)
    loo = np.full((ny, 3), nan)
    parts = np.full((ny, 3), nan)
    for t in range(ny):
        a = np.arange(0, max(0, t - years + 1))
        a = a[ok[a] & ~np.isnan(lab[a])]
        if not ok[t] or len(a) / years < MIN_CASES:
            continue
        u = np.full(len(a), 1.0 / years)
        use, base[t], w, b = odds_rule(X[a], lab[a], u)
        pp, part = use(X[t][None])
        p[t], parts[t] = pp[0], part[0]
        for j in range(3):
            k = [q for q in range(3) if q != j]
            us, *_ = odds_rule(X[a][:, k], lab[a], u)
            loo[t, j] = us(X[t][k][None])[0][0]
    return dict(y0=y0, p=p, base=base, came=lab, loo=loo, parts=parts, X=X, causes=CZ_FALL, H=years)


def returns(D):
    """Real value of US shares with dividends, every January. The usual gain and one cause: how dear shares are."""
    I, jan, X, y0 = shares(D)
    v = jan[None]
    cz = [C('cape', 'How dear shares are', 'Who pays a high price for the same profit earns less later.')]
    g = Group('shares', 'US shares: real value with dividends', '1871 = 1', y0, ['shares'], ['US shares with dividends, after inflation'], v, cz, X[None, :, :1], 'usual', single=True)
    return g


# ---------------------------------------------------------------- shocks
def shock_fall(lost, months, lasting, stock, share, within, need, spread=False, step=0.01, longest=24):
    """Fall in output = need x the largest hole that stock and others leave open.
    others: they replace more and more, the rest halves every `half` months."""
    end = max(months, step)
    if lasting:
        end = min(months, longest)
    t = np.arange(0, end + step / 2, step)
    if share <= 0 or within <= 0:
        rep = np.zeros(len(t))
        half = None
    else:
        s = min(share, 0.99)
        half = -within * math.log(2) / math.log(1 - s)
        rep = 1 - 2.0 ** (-t / half)
    gap = lost * (1 - rep)
    if spread:                                             # variant: a little stock every month
        open_ = np.maximum(0, gap - stock / end)
    else:
        used = np.concatenate([[0], np.cumsum(gap[:-1]) * step])
        open_ = np.where(used >= stock, gap, 0)
    k = int(open_.argmax())
    out = np.flatnonzero(open_ > 0)
    return dict(fall=float(need * open_.max()), at=float(t[k]) if open_.max() > 0 else None, half=half, dry=float(t[out[0]]) if len(out) else None)


HIT = {'oil-1973': 'manufacturing', 'oil-1979': 'manufacturing', 'kobe-1995': 'manufacturing', 'taiwan-1999': 'hardware', 'telecom-2001': 'hardware', 'airtravel-2001': 'manufacturing',
       'housing-2008': 'manufacturing', 'rareearths-2010': 'manufacturing', 'japan-2011': 'manufacturing', 'thaifloods-2011': 'hardware', 'oilrigs-2015': 'manufacturing', 'pandemic-2020': 'manufacturing',
       'huawei-2020': 'hardware', 'carchips-2021': 'manufacturing', 'suez-2021': 'trade', 'grain-2022': 'manufacturing', 'gas-2022': 'manufacturing', 'graphicscards-2022': 'hardware', 'redsea-2024': 'trade',
       'fluids-2024': 'manufacturing', 'magnets-2025': 'manufacturing', 'hormuz-2026': 'manufacturing'}


# Rows whose main effect is the output of a WHOLE industry of the table. The table knows all factories as one line, so the
# fall of one product (aircraft, magnets, bags of fluid) must not be passed on as if every factory had fallen as much.
WHOLE = ('oil-1973', 'oil-1979', 'kobe-1995', 'suez-2021', 'gas-2022', 'redsea-2024', 'hormuz-2026')


def shocks(D, path=DATA + 'shocks.json'):
    X = json.load(open(path, encoding='utf-8'))
    I = [i['id'] for i in D.ind['industries']]
    nm = {i['id']: i['name'] for i in D.ind['industries']}
    io = D.cir['io']
    acc = io['accounts']
    F = {(a, b): v for a, b, v in io['flows']}
    known = lambda k, f: [f(s['inputs'][k]['value']) for s in X if s['inputs'][k]['basis'] != 'estimate']
    yearly = lambda o: 1 - (1 - min(o['share'], 0.99)) ** (12 / o['months']) if o['months'] else 0.0
    plain = dict(stock=float(np.median(known('stock', float))), need=float(np.median(known('need', float))), others=float(np.median(known('others', yearly))))
    out = []
    for s in X:
        o = [q for q in s['observed'] if q.get('main')][0]
        args = (s['lost'], s['months'], s['lasting'], s['stock'], s['others']['share'], s['others']['months'], s['need'])
        a = shock_fall(*args)
        b = shock_fall(*args, spread=True)
        est = lambda k: s['inputs'][k]['basis'] == 'estimate'
        pa = (s['lost'], s['months'], s['lasting'], plain['stock'] if est('stock') else s['stock'], plain['others'] if est('others') else s['others']['share'],
              12 if est('others') else s['others']['months'], plain['need'] if est('need') else s['need'])
        p = shock_fall(*pa)
        hit = HIT[s['id']]
        nxt = []
        for j in I:
            if s['id'] in WHOLE and a['fall'] > 0 and j != hit and (hit, j) in F:
                nxt.append((a['fall'] * F[hit, j] / acc[j]['output'], j))
        nxt.sort(reverse=True)
        out.append(dict(id=s['id'], year=s['year'], title=s['title'], kind=s['kind'], mainIs=s['mainIs'], what=o['what'], said=-a['fall'], happened=o['change'], plain=-p['fall'], spread=-b['fall'],
                        naive=-s['lost'] * s['need'], dry=a['dry'], half=a['half'], price=s.get('price'), why=s['why'], lost=s['lost'], months=s['months'], stock=s['stock'], others=s['others'], need=s['need'],
                        guesses=[k for k in s['inputs'] if est(k)], hit=nm[hit], next=[[nm[j], -v] for v, j in nxt[:3]], circular=bool(s.get('circular'))))
    return out, plain


# ---------------------------------------------------------------- tit for tat
PAIRS = ['USA-CHN', 'USA-EU27', 'CHN-EU27', 'CHN-AUS', 'CHN-JPN', 'USA-SUN']


def turns(M, pair, steps=False, general=True, stream='main'):
    out, seen = [], set()
    for m in M:
        if m['pair'] != pair or m['stream'] != stream or m.get('court') or (m.get('carriesOut') and not steps) or (m.get('general') and not general):
            continue
        if m.get('jointWith') in seen:
            continue
        seen.add(m['id'])
        out.append((m['date'], 'both' if m.get('jointWith') else m['by'], 1 if m['kind'] == 'hostile' else 0, m['id']))
    return sorted(out, key=lambda q: q[0])


def moves(M, steps=False, general=True):
    """Test 1: hostile or friendly? One row per move of one side, with what was known on earlier days only."""
    rows = []
    for pr in PAIRS:
        T = turns(M, pr, steps, general)
        a, b = pr.split('-')
        for i, (d, by, y, _) in enumerate(T):
            if by == 'both':
                continue
            other = b if by == a else a
            early = [q for q in T[:i] if q[0] < d]
            mine = [q[2] for q in early if q[1] in (by, 'both')]
            his = [q[2] for q in early if q[1] in (other, 'both')]
            mo = [q[2] for q in early if q[1] == by]
            if mine and his and mo:
                rows.append([pr, d, by, y, mine[-1], his[-1], int(sum(mo) * 2 >= len(mo))])
    rows.sort(key=lambda r: (r[1], r[0]))
    out = []
    # odds from counts of all earlier moves of all pairs; one hostile and one friendly case are lent to every table
    for i, r in enumerate(rows):
        e = [q for q in rows if q[1] < r[1]]
        def tab(f):
            k = [q[3] for q in e if f(q)]
            return (sum(k) + 1) / (len(k) + 2)
        out.append(dict(pair=r[0], date=r[1], by=r[2], hostile=r[3], own=r[4], other=r[5], most=r[6], known=len(e),
                        p_none=tab(lambda q: True), p_own=tab(lambda q: q[4] == r[4]), p_other=tab(lambda q: q[5] == r[5]), p_both=tab(lambda q: q[4] == r[4] and q[5] == r[5])))
    return out


def day(d):
    import datetime
    p = [int(x) for x in d.split('-')]
    return datetime.date(p[0], p[1] if len(p) > 1 else 1, p[2] if len(p) > 2 else 1).toordinal()


def answers(M, steps=False, general=True, within=30):
    """Test 2: after a hostile day of one side, does a hostile day of the other side come within 30 days more often than after any day of the same year?"""
    import datetime
    out = []
    for pr in PAIRS:
        T = turns(M, pr, steps, general)
        a, b = pr.split('-')
        for by, other in ((a, b), (b, a)):
            his = sorted(set(day(q[0]) for q in T if q[1] == other and q[2]))
            mine = np.array(sorted(set(day(q[0]) for q in T if q[1] == by and q[2])))
            if len(his) < 5 or len(mine) < 5:
                continue
            last = day(T[-1][0])
            his = [d for d in his if d + within <= last]
            hit = lambda d: bool(((mine > d) & (mine <= d + within)).any())
            seen = [hit(d) for d in his]
            before = [bool(((mine < d) & (mine >= d - within)).any()) for d in his]
            cache, usual = {}, []
            for d in his:
                y = datetime.date.fromordinal(d).year
                if y not in cache:
                    ds = range(datetime.date(y, 1, 1).toordinal(), min(datetime.date(y, 12, 31).toordinal(), last - within) + 1)
                    cache[y] = float(np.mean([hit(q) for q in ds]))
                usual.append(cache[y])
            yrs = np.array([datetime.date.fromordinal(d).year for d in his])
            diff = np.array(seen, float) - np.array(before, float)
            u = np.unique(yrs)
            lo = hi = None
            if len(u) >= 4:                                # moves of one year hang together, so whole years are the separate cases
                off = np.array([(diff[yrs == q] - diff.mean()).sum() for q in u])
                w = spread(off) / len(diff)
                lo, hi = 100 * float(diff.mean() - w), 100 * float(diff.mean() + w)
            out.append(dict(pair=pr, answers=by, to=other, cases=len(his), followed=100 * float(np.mean(seen)), usual=100 * float(np.mean(usual)), before=100 * float(np.mean(before)),
                            more=[100 * float(diff.mean()), lo, hi, int(len(u))]))
    return out
