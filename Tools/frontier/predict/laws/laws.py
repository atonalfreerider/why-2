"""The laws as numbers known in year T. Each function gives a table [line, year] or [line, year, distance] in the unit of the group: so much per year this law pushes a line.
Plain words and reasons: LAWS.md, part 1. Every table is worked out from numbers up to T only; test_no_peek.py throws the later ones away and compares."""
from engine import *

# ====================================================================== replace
FLOOR = 0.01           # a way takes part from one in a hundred on
SMALL = 1e-6


def odds(F):
    F = np.clip(F, SMALL, 1 - SMALL)
    return np.log(F / (1 - F))


class Job:
    """Ways that do the same thing. R: reach of every way [way, year]. slow: things that stand for decades."""
    def __init__(j, id, name, ways, R, y0, slow, carry=3, L=None, floor=FLOOR):
        j.id, j.name, j.ways, j.y0, j.slow = id, name, ways, y0, slow
        with np.errstate(all='ignore'):
            R = np.where(R > 0, R, nan)
        j.raw, j.K = R, asof(R, carry)
        n, T = R.shape
        L = L or (10 if slow else 5)
        lo, hi = (max(1, (L + 1) // 2), L * 3 // 2) if L >= 10 else (2, 8)
        with np.errstate(all='ignore'):
            tot = np.nansum(j.K, 0)
            j.F = np.where((~np.isnan(j.K)).sum(0)[None] >= 2, j.K / tot[None], nan)
        big = np.nan_to_num(j.F) >= floor
        j.inn = np.logical_or.accumulate(big, 1) & ~np.isnan(j.F)            # has it ever reached the floor?
        # the pace of z, measured among the ways that were known in both years
        j.pace = np.full((n, T), nan)
        for d in sorted(range(lo, hi + 1), key=lambda d: (abs(d - L), -d)):
            if d >= T:
                continue
            a, b = j.K[:, :-d], j.K[:, d:]
            both = ~np.isnan(a) & ~np.isnan(b)
            ok = both & (both.sum(0) >= 2)[None]
            za, zb = (odds(np.where(both, q, 0) / np.maximum(np.where(both, q, 0).sum(0), 1e-300)) for q in (a, b))
            x = np.where(ok, (zb - za) / d, nan)
            put = np.isnan(j.pace[:, d:]) & ~np.isnan(x)
            j.pace[:, d:][put] = x[put]
        j.pace[~j.inn] = nan

    def rows(j, h):
        """what was seen of a pace h years later: pace, what came, year of start"""
        n, T = j.K.shape
        if h >= T:
            return np.zeros((0, 3))
        a, b = j.raw[:, :-h], j.raw[:, h:]
        both = ~np.isnan(a) & ~np.isnan(b)
        ok = both & (both.sum(0) >= 2)[None] & ~np.isnan(j.pace[:, :-h])
        za, zb = (odds(np.where(both, q, 0) / np.maximum(np.where(both, q, 0).sum(0), 1e-300)) for q in (a, b))
        s, i = np.nonzero(ok.T)
        return np.stack([j.pace[i, s], ((zb - za) / h)[i, s], s + j.y0], 1)


def lasting(jobs, y0, y1, onward=True):
    """k[year, distance]: which part of the pace of a swap was still there h years later, in cases that had ended by that year.
    onward: the way a swap still goes (h x k) may stand still with distance, but never shrink; else the S-curve would run backwards (log, 02:44)."""
    T = y1 - y0 + 1
    k = np.full((T, len(H)), nan)
    for hi, h in enumerate(H):
        R = np.concatenate([j.rows(h) for j in jobs])
        R = R[np.argsort(R[:, 2], kind='stable')]
        when = R[:, 2] + h - y0
        for t in range(T):
            c = int(np.searchsorted(when, t, 'right'))
            if c / h < MIN_CASES:
                continue
            x, y = R[:c, 0], R[:c, 1]
            sd = math.sqrt((x * x).mean())
            if sd > 1e-12:
                w, _ = fit((x / sd)[:, None], y, np.full(c, 1.0 / h), PULL, False)
                k[t, hi] = min(1.0, max(0.0, w[0] / sd))
    for t in range(T):                                       # too few cases far ahead: the k of the farthest distance that has enough
        have = np.flatnonzero(~np.isnan(k[t]))
        if len(have) == 0:
            k[t] = 1.0
        else:
            for hi in range(len(H)):
                if np.isnan(k[t, hi]):
                    near = have[have < hi]
                    k[t, hi] = k[t, near[-1]] if len(near) else k[t, have[0]]
    return np.maximum.accumulate(k * np.array(H), 1) / np.array(H) if onward else k


def promise(j, k, y0k):
    """share of every way h years on, if the S-curves go on: [way, year, distance]"""
    n, T = j.K.shape
    z = odds(j.F)
    p = np.where(np.isnan(j.pace), 0.0, j.pace)
    kk = k[j.y0 - y0k:j.y0 - y0k + T]                        # the years of this job
    then = z[:, :, None] + np.array(H) * kk[None] * p[:, :, None]
    f = np.where(np.isnan(j.F)[:, :, None], nan, 1 / (1 + np.exp(-then)))
    with np.errstate(all='ignore'):
        f = f / np.nansum(f, 0)[None]
    moving = (j.inn & ~np.isnan(j.pace)).sum(0) >= 1
    rival = j.inn.sum(0) >= 2
    f[:, ~(moving & rival)] = nan
    f[~j.inn] = nan
    return f


JOBS = [('talk', 'talk to someone far away', ['landline', 'mobile', 'payphone', 'cb_radio']),
        ('pocket', 'the phone in the pocket', ['smartphone', 'mobile-smartphone']),
        ('fun', 'news and fun at home', ['radio', 'tv', 'internet']),
        ('listen', 'listen to talk', ['radio', 'podcast']),
        ('signal', 'how television comes in', ['100-cable_tv-satellite_tv', 'cable_tv', 'satellite_tv']),
        ('paytv', 'pay for television', ['pay_tv', 'svod']),
        ('picture', 'the television picture', ['colour_tv', 'tv-colour_tv']),
        ('films', 'films at home', ['vcr', 'dvd', 'dvr', 'svod']),
        ('bigscreen', 'online films on the big screen', ['streaming_box', 'smart_tv']),
        ('online', 'go online', ['compuserve', 'internet']),
        ('line', 'the line into the internet', ['dialup', 'broadband']),
        ('screen', 'a screen of one\'s own', ['computer', 'tablet', 'smartphone']),
        ('books', 'books on a screen', ['ereader', 'tablet']),
        ('music', 'music in the pocket', ['mp3', 'smartphone']),
        ('games', 'games', ['console', 'smartphone']),
        ('meal', 'cook a meal', ['stove', 'microwave']),
        ('cooker', 'the cooker', ['electric_range', 'stove-electric_range']),
        ('posts', 'friends and posts', ['facebook', 'instagram', 'pinterest', 'linkedin', 'twitter', 'snapchat', 'whatsapp', 'tiktok', 'reddit', 'youtube'])]
PARTS = ['automatic_gears', 'power_steering', 'disk_brakes', 'radial_tires', 'electronic_ignition']


def home_jobs(D, g, L=None, floor=FLOOR):
    """the jobs of the group `adopt`, in its own years; g.raw holds the reach in % of homes or people"""
    at = {i.split('.')[1]: r for r, i in enumerate(g.ids)}
    n, T = g.v.shape
    row = lambda w: g.raw[at[w]] if w in at else np.full(T, nan)
    out = []
    for id, name, ways in JOBS:
        R = []
        for w in ways:
            p = w.split('-')
            if len(p) == 1:
                R.append(row(w))
                continue
            a = np.full(T, 100.0) if p[0] == '100' else asof(row(p[0])[None], 3)[0]     # the rest: what is left when the named ways are taken away
            b = np.array([asof(row(q)[None], 3)[0] for q in p[1:]])
            seen = ~np.isnan(b)
            r = a - np.where(seen, b, 0).sum(0)
            real = np.any([~np.isnan(row(q)) for q in p if q != '100'], 0)              # a year in which one of them was really counted
            R.append(np.where(seen.any(0) & ~np.isnan(a) & real & (r > 0), r, nan))
        out.append(Job(id, name, ways, np.array(R), g.y0, False, L=L, floor=floor))
    return out


def other_jobs(D, L=None, floor=FLOOR, y0=1900, y1=2026):
    """jobs outside the groups, only to learn how long the pace of a swap lasts"""
    out = []
    for id, j in D.law['jobs'].items():
        w = list(j['ways'])
        out.append(Job(id, id, w, D.table([j['ways'][k] for k in w], y0, y1), y0, j['slow'], L=None if L is None else L * (2 if j['slow'] else 1), floor=floor))
    for i in PARTS:
        a = D.table(['adopt.' + i], y0, y1)
        out.append(Job(i, i, [i, 'the old way'], np.concatenate([a, 100 - a]), y0, False, L=L, floor=floor))
    return out


def energy_job(D, g, L=None, floor=FLOOR):
    return Job('energy', 'all energy', list(g.ids), np.exp(g.v), g.y0, True, carry=10, L=L, floor=floor)


class Swaps:
    """all jobs of all fields, and what they teach"""
    Y0, Y1 = 1800, 2026

    def __init__(s, D, ga=None, ge=None, floor=FLOOR, L=None, damp=True, onward=True):
        s.ga, s.ge = ga or adopt(D), ge or energy(D)
        s.homes = home_jobs(D, s.ga, L, floor)
        s.energy = energy_job(D, s.ge, None if L is None else 2 * L, floor)
        s.other = other_jobs(D, L, floor)
        s.k = lasting(s.homes + [s.energy] + s.other, s.Y0, s.Y1, onward)
        if not damp:
            s.k = np.ones_like(s.k)

    def for_energy(s):
        f = promise(s.energy, s.k, s.Y0)
        with np.errstate(all='ignore'):
            return (np.log(f) - np.log(s.energy.F)[:, :, None]) / np.array(H)

    def for_homes(s, which=False):
        g = s.ga
        n, T = g.v.shape
        at = {i.split('.')[1]: r for r, i in enumerate(g.ids)}
        tab = [[] for _ in range(n)]
        for j in s.homes + [q for q in s.other if q.id == 'roads']:
            f = promise(j, s.k, s.Y0)
            with np.errstate(all='ignore'):
                more = f / j.F[:, :, None]                    # how many times its share of today
            for a, w in enumerate(j.ways):
                w = 'car' if (j.id, w) == ('roads', 'motor') else w
                if w not in at:
                    continue
                m = np.full((T, len(H)), nan)
                lo = max(j.y0, g.y0)
                m[lo - g.y0:lo - g.y0 + min(T, j.K.shape[1])] = more[a][lo - j.y0:][:T - (lo - g.y0)]
                r = at[w]
                p = np.clip(g.raw[r][:, None] * m, 0.5, 99.5) / 100
                tab[r].append((j, (np.log(p / (1 - p)) - g.v[r][:, None]) / np.array(H)))
        out = np.full((n, T, len(H)), nan)
        for r in range(n):
            if tab[r]:
                x = np.array([q for _, q in tab[r]])
                k = ~np.isnan(x)
                with np.errstate(all='ignore'):
                    out[r] = np.where(k.any(0), np.where(k, x, 0).sum(0) / k.sum(0), nan)
        return (out, tab) if which else out


# ====================================================================== learn
SHARED = {'tech.transistors': 'made.tech_more.transistor_price', 'tech.compute_per_dollar': 'made.tech_more.transistor_price', 'tech.supercomputer': 'made.tech_more.transistor_price',
          'tech_more.disk_density': 'made.tech.disk', 'tech.wind_sea': 'made.tech.wind'}


def slope_so_far(v, q):
    """end to end: how much better per log step of all that was ever made, and how many doublings were seen. Known in every year from the second common point on."""
    n, T = v.shape
    w, dbl = np.full((n, T), nan), np.full((n, T), nan)
    for i in range(n):
        k = np.flatnonzero(~np.isnan(v[i]) & ~np.isnan(q[i]))
        for a, b in zip(k[1:], list(k[2:]) + [T]):
            d = q[i, a] - q[i, k[0]]
            if d > 0.05:
                w[i, a:b], dbl[i, a:b] = (v[i, a] - v[i, k[0]]) / d, d / math.log(2)
    return w, dbl


def middle_record(w, dbl, least=3):
    return over(np.where(dbl >= least, w, nan), np.median)


def pulled(w, dbl, mid):
    """its own record counts D of D + 3, the middle record of all the rest"""
    m = np.where(np.isnan(mid), 0.0, mid)[None]
    own = np.where(np.isnan(w), 0.0, w)
    d = np.where(np.isnan(dbl), 0.0, dbl)
    out = (d * own + 3 * m) / (d + 3)
    out[np.isnan(w) & np.isnan(np.broadcast_to(mid[None], w.shape))] = nan
    return out


def more_made(q, loop=None):
    """q: log of all that was ever made. Growth a year of that log over the next h years, if the yearly output goes on growing at its last pace.
    loop: (strength, learning rate, pace of the price now): then output follows the price."""
    n, T = q.shape
    Q = np.exp(asof(q, 3))
    out3 = np.full((n, T), nan)
    out3[:, 3:] = (Q[:, 3:] - Q[:, :-3]) / 3
    out3[out3 <= 0] = nan
    g = np.full((n, T), nan)
    with np.errstate(all='ignore'):
        g[:, 5:] = np.log(out3[:, 5:] / out3[:, :-5]) / 5
    g = np.where(np.isnan(g), pace(asof(q, 3), 5, 2, 8), g)                   # a short count: the pace of the sum itself
    g = np.clip(g, -0.2, 1.0)
    out = np.full((n, T, len(H)), nan)
    y, S = out3.copy(), Q.copy()
    before = np.log(Q)
    gg = g.copy()
    for step in range(1, H[-1] + 1):
        y = y * np.exp(gg)
        S = S + y
        now = np.log(S)
        if loop is not None:
            strength, w, p0 = loop
            gg = np.clip(g + strength[None] * (w * (now - before) - p0), -0.2, 1.0)
        before = now
        if step in H:
            out[:, :, H.index(step)] = (now - np.log(Q)) / step
    return out


def strength_of_price(v, q):
    """how much faster does output grow when the price falls faster? From all lines with a count, changes over five years, cases up to each year."""
    n, T = v.shape
    p = pace(asof(v, 3), 5, 2, 8)
    Q = np.exp(asof(q, 3))
    o = np.full((n, T), nan)
    o[:, 3:] = (Q[:, 3:] - Q[:, :-3]) / 3
    o[o <= 0] = nan
    g = np.full((n, T), nan)
    with np.errstate(all='ignore'):
        g[:, 5:] = np.log(o[:, 5:] / o[:, :-5]) / 5
    dp, dg = np.full((n, T), nan), np.full((n, T), nan)
    dp[:, 5:], dg[:, 5:] = p[:, 5:] - p[:, :-5], g[:, 5:] - g[:, :-5]
    ok = ~np.isnan(dp) & ~np.isnan(dg)
    t, i = np.nonzero(ok.T)
    x, y = dp[i, t], dg[i, t]
    out = np.zeros(T)
    for a in range(T):
        c = int(np.searchsorted(t, a, 'right'))
        if c / 5 >= MIN_CASES:
            sd = math.sqrt((x[:c] ** 2).mean())
            w, _ = fit((x[:c] / sd)[:, None], y[:c], np.full(c, 0.2), PULL, False)
            out[a] = max(0.0, w[0] / sd)
    return out


def tech_counts(D, g):
    T = g.v.shape[1]
    has = [('made.' + i) if ('made.' + i) in D.S else SHARED.get(i, 'none') for i in g.ids]
    q = np.log(D.table(has, g.y0, g.y0 + T - 1))
    own = np.array([('made.' + i) in D.S for i in g.ids])
    return q, own


def learn_tech(D, g, loop=False, only_own=False):
    q, own = tech_counts(D, g)
    raw = np.where(g.point == np.arange(g.v.shape[1])[None], g.v, nan)          # a record that stands is no new point
    w, dbl = slope_so_far(raw, q)
    mid = middle_record(w[own], dbl[own])
    ww = np.where(dbl >= 1, w, nan) if only_own else pulled(w, dbl, mid)
    ww = np.where(np.isnan(asof(q, 3)), nan, ww)
    lp = None
    if loop:
        lp = (strength_of_price(raw[own], q[own]), ww, np.where(np.isnan(g.own), 0, g.own))
    return ww[:, :, None] * more_made(q, lp) - g.own[:, :, None]


PRICE_OF = {'energy.coal': 'tech.coal', 'energy.oil': 'tech_more.oil', 'energy.sun': 'tech.solar', 'energy.wind': 'tech.wind', 'energy.nuclear': 'tech.nuclear'}


def ever_given(g):
    """log of all energy a source has ever given, at the years in which it was counted; between two counts it is taken to have grown evenly"""
    out = np.full(g.v.shape, nan)
    for i in range(len(g.ids)):
        k = np.flatnonzero(~np.isnan(g.v[i]))
        s = 0.0
        for a, t in enumerate(k):
            e = math.exp(g.v[i, t])
            if a == 0:
                s = 5 * e                                    # what it gave before the first count: five years of that count
            else:
                d = t - k[a - 1]
                s += sum(math.exp(g.v[i, k[a - 1]] + (g.v[i, t] - g.v[i, k[a - 1]]) * m / d) for m in range(1, d + 1))
            out[i, t] = math.log(s)
    return out


def learn_energy(D, g, tech_=None, only_own=False):
    T = g.v.shape[1]
    p = -np.log(D.table([PRICE_OF.get(i, 'none') for i in g.ids], g.y0, g.y0 + T - 1))        # cheaper is up
    q = ever_given(g)
    w, dbl = slope_so_far(p, q)
    gt = tech_ or tech(D)
    qt, own = tech_counts(D, gt)
    raw = np.where(gt.point == np.arange(gt.v.shape[1])[None], gt.v, nan)
    wt, dt = slope_so_far(raw, qt)
    mid = middle_record(wt[own], dt[own])[g.y0 - gt.y0:][:T]
    ww = np.where(dbl >= 1, w, nan) if only_own else pulled(w, dbl, mid)
    seen = np.logical_or.accumulate(~np.isnan(p), 1)          # only sources whose price has been written down
    ww = np.where(seen, ww, nan)
    return ww[:, :, None] * more_made(q)


# ====================================================================== erode, compete
def middle_pace(s):
    """the middle ten-year pace of the 51 states"""
    return over(s.own, np.median, 10)


def star(q, mid, long=False):
    """how much faster than the middle state (or than its own long past)"""
    m = mid[None]
    if long:
        n, T = q.v.shape
        m = np.full((n, T), nan)
        for i in range(n):
            k = np.flatnonzero(~np.isnan(q.v[i]))
            if len(k):
                t = np.arange(k[0] + 20, T)
                m[i, t] = (q.v[i, t] - q.v[i, k[0]]) / (t - k[0])
    return np.maximum(0.0, q.own - m)


def keeps(D, g, own=False):
    T = g.v.shape[1]
    P = D.law['keeps']['points']
    k = D.table([P.get(i, []) for i in g.ids], g.y0, g.y0 + T - 1)
    a = D.table([P['all']], g.y0, g.y0 + T - 1)
    return lately(k, 3) - sofar(k) if own else lately(k - a, 3)


# ====================================================================== the ground
def dear(D, y0, T):
    """log of the real oil price, average of three years, against its average over all years before"""
    y1 = y0 + T - 1
    p = np.log(D.table(['tech_more.oil'], 1861, max(y1, 1861)))
    now = lately(p, 3, 2)[0]
    old = np.concatenate([np.full(3, nan), sofar(p)[0][:-3]]) if p.shape[1] > 3 else np.full(p.shape[1], nan)
    x = now - old
    x[:20] = nan                                             # twenty years of prices before anybody can call one dear
    out = np.full(T, nan)
    a = max(y0, 1861)
    out[a - y0:] = x[a - 1861:]
    return out


def tide(mid):
    """the middle pace of the 51 states against what was usual so far"""
    m = mid[None]
    before = np.concatenate([[nan], sofar(m)[0][:-1]])
    n = np.concatenate([[0], np.cumsum(~np.isnan(mid))[:-1]])
    return np.where(n >= 10, mid - before, nan)


def club(D, ids, y0, T):
    """member of the club of oil sellers in year T"""
    out = np.zeros((len(ids), T), bool)
    for r, i in enumerate(ids):
        for a, b in D.opec.get(i, []):
            y = np.arange(T) + y0
            out[r] |= (y >= a) & (y <= b)
    return out


# ====================================================================== put a law into a group
RIVAL = C('rival', 'Its rivals', 'What does the same job better takes the buyers.')
LEARN = C('learn', 'Practice', 'Every doubling of all that was ever made makes it cheaper.')
STAR = C('star', 'Above the others', 'Who grows much faster than all others mostly comes back to the ordinary.')
KEEPS = C('keeps', 'What it keeps', 'High profit draws rivals, and rivals push the profit down.')
DEAR = C('dear', 'Dear oil', 'When oil is dear, people look for something else.')
TIDE = C('tide', 'The time we live in', 'When all states grow slowly, each of them mostly does too.')
BUYS = C('buys', 'Buys dear oil', 'Dear oil takes money from everybody who must buy it.')
SELLS = C('sells', 'Sells dear oil', 'Dear oil brings money to those who sell it.')


def add(g, causes, xs, lead=0.0, voice=False, here=False):
    """the first engine's causes and, behind them, those of the laws. here: the law speaks only where its number is known; all other forecasts stay as if there were no law"""
    k = len(g.causes)
    if here:
        assert len(xs) == 1 and g.speaks is None
        g.speaks = k
    parts = [g.X[..., j] for j in range(k)] + list(xs)
    if g.X.ndim == 4:
        parts = [g.X[:, :, :, j] for j in range(k)] + list(xs)
    g.X = stack(*parts)
    g.causes = list(g.causes) + list(causes)
    g.zero = np.concatenate([g.zero, np.ones(len(xs), bool)])
    g.lead = np.concatenate([g.lead, np.full(len(xs), float(lead))])
    g.voice = np.concatenate([g.voice, np.full(len(xs), bool(voice))])
    return g


# ---------------------------------------------------------------- far ahead step by step (a repair of the first engine, not a law; see the log)
def homes_in_steps(g):
    """Homes: 15, 20 and 25 years ahead the rules of 5 and 10 years are used again on what the forecast itself has reached. A rival's number is silent there."""
    k = g.X.shape[-1]
    v = g.v
    peak = np.fmax.accumulate(np.where(np.isnan(v), -np.inf, v), 1)
    old = np.exp(g.X[..., 3] if g.X.ndim == 3 else g.X[..., 0, 3])       # 1 + years since the first number

    def again(t, at, path):
        x = np.full((len(v), k), nan)
        now = path[at]
        x[:, 0] = (path[at] - path[at - 5]) / 5
        x[:, 1] = now
        x[:, 2] = np.maximum.reduce([peak[:, t]] + [path[a] for a in path if a <= at]) - now
        x[:, 3] = np.log(old[:, t] + at)
        return x
    g.steps, g.again = True, again
    return g


def comes_back(own, path, least=1.0):
    """Homes: a thing is falling in its starting year (own pace below nought), and the middle forecast (path: today and every distance, in points) lets it rise again, by at least so many points after its lowest value"""
    low = int(np.argmin(path))
    return bool(own < 0 and max(path[low:]) - path[low] >= least)
