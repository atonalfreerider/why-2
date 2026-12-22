"""One year ahead, written anew from PLAN.md section A by a reader who had not seen engine.py. Reads only data/*.json and groups.json. Kept as it was, but for the path.

    python3 rebuild.py
"""
import json, math, sys
import numpy as np

import os
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
TODAY = 2026
METHODS = ['nothing', 'last', 'half', 'usual', 'picked', 'partluck']

# main choices; every one can be switched from the command line, key=value
OPT = dict(
    one_gap=1,        # a mean over 12 months may miss one month (1) or none (0)
    twin_dotmonth=1,  # 'x' and 'x.month' are the same thing (1) or only the _q/_y,_month/_year suffixes (0)
    d_yearlast='lit', # yearly 'last' lines: 'lit' = mid-year of L to end of T+1; 'end' = end to end
    clip='all',       # in learning: clip features and target at 8 ('all') or target only ('y')
    lam='unit',       # 60 cases = 60 on each number ('unit') or 60 * mean square of the feature ('data')
    pick='pooled',    # picked: mean over pooled forecasts, or 'lines' = mean of line means
    p5='change',      # p5: change of 12-month value over 5 years, or 'blocks' = 60 months vs 60 before
    newest_gap=1,     # the rate gap counts as a rate (newest month)
)

def load():
    gr = json.load(open(SRC + '/groups.json'))
    lines = []
    for n in ['matter', 'life', 'us', 'world']:
        for s in json.load(open(f'{SRC}/data/{n}.json'))['series']:
            per = {'month': 12, 'quarter': 4, 'year': 1}[s['freq']]
            pts = {}
            for t, v in s['points']:
                pts[int(round(t * per))] = float(v)   # index = year*per + sub-period
            group = next(g for pre, g in gr['rules'] if s['id'].startswith(pre))
            lines.append(dict(id=s['id'], tier=s['tier'], kind=s['kind'], sum=s['sum'], per=per,
                              pts=pts, group=group))
    return lines, gr

def tr(kind, v):
    if kind == 'amount':
        return math.log(v) if v > 0 else None
    if kind == 'share':
        return math.log(v / (100 - v)) if 0 < v < 100 else None
    return v

def window(L, end):
    """the value of the 'year' of per points ending at index end, transformed"""
    per, pts = L['per'], L['pts']
    if end > L['last']:      # a year that has not ended is not a year, however few months are missing
        return None
    idx = range(end - per + 1, end + 1)
    vals = [pts[i] for i in idx if i in pts]
    if L['sum'] == 'last':
        return tr(L['kind'], pts[end]) if end in pts else None
    need = per
    if L['sum'] == 'mean' and per == 12 and OPT['one_gap']:
        need = 11
    if len(vals) < need:
        return None
    v = sum(vals) / len(vals)
    if L['sum'] == 'sum':
        v *= per
    return tr(L['kind'], v)

def newest_only(L):
    i = L['id']
    if L['per'] != 12:
        return True
    if L['group'] in ('prices', 'shares') or L['kind'] == 'rate':
        return True
    if 'price' in i or i.startswith('mind.us.ai_firms'):
        return True
    if i == 'mind.us.rate_gap' and OPT['newest_gap']:
        return True
    return False

def level(L, end):
    """L: newest three months (or newest point), freed of the season, as a year's value"""
    per, pts, kind = L['per'], L['pts'], L['kind']
    take = 1 if (per != 12 or newest_only(L)) else 3
    x = {}
    def val(i):
        if i not in x:
            x[i] = tr(kind, pts[i]) if i in pts else None
        return x[i]
    got = []
    for i in range(end - take + 1, end + 1):
        v = val(i)
        if v is None:
            continue
        if per > 1:
            h = per // 2
            dev = []
            for k in range(1, 6):
                c = i - per * k
                around = [val(j) for j in range(c - h, c + h + 1)]
                if any(a is None for a in around):
                    continue
                mean = (sum(around) - 0.5 * (around[0] + around[-1])) / per
                dev.append(val(c) - mean)
            if dev:
                v -= sum(dev) / len(dev)
        got.append(v)
    if not got:
        return None, take
    v = sum(got) / len(got)
    if L['sum'] == 'sum' and per > 1:
        if kind == 'amount':
            v += math.log(per)
        else:
            v *= per
    return v, take

def prepare(lines, gr):
    for L in lines:
        per = L['per']
        years = {}
        for i, v in L['pts'].items():
            years.setdefault(i // per, []).append(i)
        L['last'] = max(L['pts'])
        L['year'] = {}
        for y in sorted(years):
            w = window(L, y * per + per - 1)
            if w is not None:
                L['year'][y] = w
        L['nfull'] = len(L['year'])
    byid = {L['id']: L for L in lines}
    drop = set()
    pairs = [tuple(t) for t in gr['twins']]
    for L in lines:
        i = L['id']
        cands = []
        for fine, coarse in pairs:
            if i.endswith(fine) and i[:-len(fine)] + coarse in byid:
                cands.append(byid[i[:-len(fine)] + coarse])
        if OPT['twin_dotmonth']:
            if i.endswith('.month') and i[:-6] in byid:
                cands.append(byid[i[:-6]])
            if '.month.' in i and i.replace('.month.', '.') in byid:
                cands.append(byid[i.replace('.month.', '.')])
        for c in cands:   # L is the finer one
            drop.add(c['id'] if L['nfull'] >= c['nfull'] else i)
    use = [L for L in lines if L['nfull'] >= 16 and L['id'] not in drop]
    for L in use:
        ys = L['year']
        ch = [abs(ys[y] - ys[y - 1]) for y in ys if y - 1 in ys]
        L['scale'] = sum(ch) / len(ch)
    return use, drop

def cases(L):
    """every forecast that can be made for one line: origin T, target T+1"""
    per, ys = L['per'], L['year']
    if not L['pts']:
        return []
    first = min(L['pts']) // per
    out = []
    for T in range(first, TODAY + 1):
        end = L['last'] - per * (TODAY - T)
        if end not in L['pts']:
            continue
        W = window(L, end)
        W1 = window(L, end - per)
        W5 = window(L, end - 5 * per)
        if W is None or W1 is None or W5 is None:
            continue
        lev, take = level(L, end)
        if lev is None:
            continue
        p1 = W - W1
        if OPT['p5'] == 'change':
            p5 = (W - W5) / 5
        else:
            a = [window(L, end - k * per) for k in range(0, 5)]
            b = [window(L, end - k * per) for k in range(5, 10)]
            if any(v is None for v in a + b):
                p5 = (W - W5) / 5
            else:
                p5 = (sum(a) - sum(b)) / 25
        for k in range(30, 0, -1):
            Wk = window(L, end - k * per)
            if Wk is not None:
                pU = (W - Wk) / k
                break
        ten = [window(L, end - k * per) for k in range(10)]
        ten = [v for v in ten if v is not None]
        M = sum(ten) / len(ten)
        mid = (end + 1 - take / 2) / per          # middle of the points in L
        tgt = T + 2 if L['sum'] == 'last' else T + 1.5
        d = tgt - mid
        if OPT['d_yearlast'] == 'end' and L['sum'] == 'last' and per == 1:
            d = T + 1 - end
        # usual change as known then
        known_to = (end + 1) // per - 1           # last calendar year wholly behind end
        ch = [abs(ys[y] - ys[y - 1]) for y in ys if y - 1 in ys and y <= known_to]
        if len(ch) < 3:
            continue
        s = sum(ch) / len(ch)
        if s <= 0:
            continue
        out.append(dict(T=T, tgt=T + 1, L=lev, p1=p1, p5=p5, pU=pU, d=d, M=M, s=s,
                        y=ys.get(T + 1), known=known_to))
    return out

def run():
    lines, gr = load()
    use, drop = prepare(lines, gr)
    groups = sorted({L['group'] for L in use})
    rows = []
    for li, L in enumerate(use):
        lag = TODAY - (L['last'] + 1) // L['per'] + 1   # years between T and last full year known at T
        for c in cases(L):
            c['line'] = li
            c['g'] = L['group']
            # first origin at which the outcome is in the files: tgt <= last full year known then
            c['ends'] = c['tgt'] + (TODAY - ((L['last'] + 1) // L['per'] - 1))
            rows.append(c)
    n = len(rows)
    T = np.array([r['T'] for r in rows])
    g = np.array([groups.index(r['g']) for r in rows])
    li = np.array([r['line'] for r in rows])
    has = np.array([r['y'] is not None for r in rows])
    ends = np.where(has, np.array([r['ends'] for r in rows]), 10**6)
    col = lambda k: np.array([r[k] if r[k] is not None else np.nan for r in rows], float)
    lev, p1, p5, pU, d, M, s, y = map(col, ['L', 'p1', 'p5', 'pU', 'd', 'M', 's', 'y'])
    rp = np.array([use[r['line']]['kind'] in ('rate', 'plain') for r in rows])
    S = np.array([use[r['line']]['scale'] for r in rows])

    F = {m: np.full(n, np.nan) for m in METHODS}
    F['nothing'] = lev
    F['last'] = lev + p1 * d
    F['half'] = lev + p1 * d / 2
    F['usual'] = lev + pU * d
    base = ['nothing', 'last', 'half', 'usual']
    miss = {m: np.abs(y - F[m]) / S for m in base}

    X = np.column_stack([p1 * d / s, p5 * d / s, pU * d / s, np.where(rp, (M - lev) / s, 0.0)])
    z = (y - lev) / s
    zc = np.clip(z, -8, 8)
    Xc = np.clip(X, -8, 8) if OPT['clip'] == 'all' else X
    b0 = np.array([1 / 3, 1 / 3, 1 / 3, 0.0])

    def ridge(mask, prior):
        A, b = Xc[mask], zc[mask]
        if OPT['lam'] == 'unit':
            lam = np.full(4, 60.0)
        else:
            ms = (A ** 2).mean(0) if len(A) else np.ones(4)
            lam = 60.0 * np.where(ms > 0, ms, 1.0)
        return np.linalg.solve(A.T @ A + np.diag(lam), A.T @ b + lam * prior)

    lo10, lo25, hi75, hi90 = (np.full(n, np.nan) for _ in range(4))
    res = np.full(n, np.nan)          # part luck's own miss, signed, in usual changes
    coef = {}
    for t in range(int(T.min()), TODAY + 1):
        now = T == t
        if not now.any():
            continue
        done = ends <= t
        all_b = ridge(done, b0)
        for gi in range(len(groups)):
            m = now & (g == gi)
            if not m.any():
                continue
            gb = ridge(done & (g == gi), all_b)
            coef[(t, groups[gi])] = gb
            F['partluck'][m] = lev[m] + s[m] * (X[m] @ gb)
            # picked
            past = done & (g == gi)
            if not past.any():
                past = done
            if past.any():
                if OPT['pick'] == 'pooled':
                    score = [miss[k][past].mean() for k in base]
                else:
                    cnt = np.bincount(li[past]); on = cnt > 0
                    score = [(np.bincount(li[past], miss[k][past])[on] / cnt[on]).mean() for k in base]
                best = base[int(np.argmin(score))]
            else:
                best = 'nothing'
            F['picked'][m] = F[best][m]
            # ranges
            pool = done & (g == gi) & ~np.isnan(res)
            if pool.sum() < 60:
                pool = done & ~np.isnan(res)
            if pool.sum() >= 10:
                q = np.quantile(res[pool], [0.10, 0.25, 0.75, 0.90])
                for arr, v in zip((lo10, lo25, hi75, hi90), q):
                    arr[m] = F['partluck'][m] + v * s[m]
        res[now] = (y[now] - F['partluck'][now]) / s[now]
    miss['picked'] = np.abs(y - F['picked']) / S
    miss['partluck'] = np.abs(y - F['partluck']) / S
    tgt = T + 1
    scored = has & (tgt >= 1980) & (tgt <= 2026)
    return dict(use=use, drop=drop, groups=groups, miss=miss, scored=scored, li=li, tgt=tgt, y=y,
                lo10=lo10, lo25=lo25, hi75=hi75, hi90=hi90, coef=coef)

def summarize(R):
    use, sc, li, miss = R['use'], R['scored'], R['li'], R['miss']
    nl = len(use)
    cnt = np.bincount(li[sc], minlength=nl)
    on = cnt > 0
    per_line = {m: np.bincount(li[sc], miss[m][sc], minlength=nl) / np.maximum(cnt, 1) for m in METHODS}
    tiers = np.array([L['tier'] for L in use])
    out = {'all': {m: float(per_line[m][on].mean()) for m in METHODS}, 'n_lines': {'all': int(on.sum())},
           'n': int(sc.sum()), 'tiers': {}}
    for t in ['matter', 'life', 'mind']:
        k = on & (tiers == t)
        out['tiers'][t] = {m: float(per_line[m][k].mean()) for m in METHODS}
        out['n_lines'][t] = int(k.sum())
    w = sc & ~np.isnan(R['lo10'])
    y = R['y']
    out['inside80'] = float(100 * ((y[w] >= R['lo10'][w]) & (y[w] <= R['hi90'][w])).mean())
    out['inside50'] = float(100 * ((y[w] >= R['lo25'][w]) & (y[w] <= R['hi75'][w])).mean())
    out['below'] = float(100 * (y[w] < R['lo10'][w]).mean())
    out['above'] = float(100 * (y[w] > R['hi90'][w]).mean())
    out['n_ranges'] = int(w.sum())
    return out

def bootstrap(R, tier=None, draws=2000, seed=1):
    """years drawn again in blocks of three; difference rival - part luck of the line-mean miss"""
    use, sc, li, miss, tgt = R['use'], R['scored'], R['li'], R['miss'], R['tgt']
    years = np.arange(1980, 2027)
    ny, nl = len(years), len(use)
    keep = np.array([tier is None or L['tier'] == tier for L in use])
    C = np.zeros((ny, nl)); C[tgt[sc] - 1980, li[sc]] = 1
    V = {m: np.zeros((ny, nl)) for m in METHODS}
    for m in METHODS:
        V[m][tgt[sc] - 1980, li[sc]] = miss[m][sc]
    rng = np.random.default_rng(seed)
    nb = math.ceil(ny / 3)
    starts = rng.integers(0, ny - 2, size=(draws, nb))
    idx = (starts[:, :, None] + np.arange(3)).reshape(draws, -1)[:, :ny]
    W = np.stack([np.bincount(r, minlength=ny) for r in idx]).astype(float)
    cnt = W @ C[:, keep]
    on = cnt > 0
    means = {m: np.where(on, (W @ V[m][:, keep]) / np.maximum(cnt, 1), 0).sum(1) / on.sum(1) for m in METHODS}
    return {m: [float(v) for v in np.quantile(means[m] - means['partluck'], [0.05, 0.95])] for m in METHODS[:-1]}

if __name__ == '__main__':
    for a in sys.argv[1:]:
        k, v = a.split('=')
        OPT[k] = int(v) if v.isdigit() else v
    R = run()
    out = summarize(R)
    out['opt'] = OPT
    out['diff_range90'] = {'all': bootstrap(R)}
    for t in ['matter', 'life', 'mind']:
        out['diff_range90'][t] = bootstrap(R, t)
    out['dropped_twins'] = sorted(R['drop'])
    print(json.dumps(out, indent=1))
