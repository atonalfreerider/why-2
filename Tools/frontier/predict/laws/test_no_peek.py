"""Proof that nobody peeks: the first engine's own test, and with it every new number of the laws, those that helped and those that did not.

A forecast for a year T must be the same whether the later years exist or not. So for every year T the app starts from, this program writes data files that really END in T:
later numbers are gone, lines that nobody had heard of are gone, and so is the table of who buys from whom, which is of 2024. Then it starts fresh processes
that can read nothing else, and lets them make all forecasts of T and of every year before. All of them must be the same, to the last digit, as in
  1 a fresh run on the full files (every line, every year up to T, every distance: our rule, the simple rivals, both bands, the parts of each cause),
  2 results.json (the forecasts that were scored), and 3 predict.json (the digits a viewer sees).
A few old numbers in the table of industries and in the counts of homes were not counted in their year but drawn afterwards between two counts. In a second set of files these are gone, too.
Then come files that end in the middle of a year, for the odds made every month and the moves made any day.
New here:
  part `laws`: all numbers of all laws (shares, how long a pace lasts, learning, keeps, dear oil, the tide, the club, churn, run), in every form that was tried, also those the engine does not use
  part `tried`: all forecasts of the trial engines of LAWS.md (every law alone, in every group where it was tried; and homes step by step)
  a second planted leak: how long a pace lasts, learned from the whole file.
In five of the years the program also plants the leak of the first version (a record that is known to stand because the file goes on) and must find it. A test that cannot fail proves nothing.

Run, after backtest.py and export.py: python3 test_no_peek.py            all 16 years the app starts from; writes no_peek.json
                                     python3 test_no_peek.py 1965 1980   only these; also written if there are at least five
                                     python3 test_no_peek.py all         every single year from 1950 to 2025 (some minutes); writes no_peek_all_years.json"""
import hashlib
import json
import math
import os
import pickle
import shutil
import subprocess
import sys
import tempfile
import time
from multiprocessing.pool import ThreadPool

os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')            # six processes on six cores; the fresh processes inherit it

HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
YEARS = list(range(1950, 2030, 5))
PLANT = [1955, 1965, 1980, 1995, 2015]                    # here the old leak is planted, too
PARTS = ['industry', 'state', 'tech', 'adopt', 'energy', 'wealth', 'rest', 'laws', 'tried_a', 'tried_b']
ECO = 'Assets/Resources/Data/economy/'


# ---------------------------------------------------------------- the files that end in T
def cut_files(T, to):
    """to/data and to/repo hold what could be known in T; to/counted is the same table of industries without the numbers drawn later, to/known the same data without the counts of homes that were filled in later.
    Returns how many numbers are missing in these two."""
    from engine import DATA, REPO, STRAIGHT, counted
    load = lambda f: json.load(open(f, encoding='utf-8'))

    def save(x, f):
        os.makedirs(os.path.dirname(f), exist_ok=True)
        with open(f, 'w', encoding='utf-8') as o:
            json.dump(x, o)
    keep = lambda p: [q for q in p if q[0] < T + 1]
    for f in ('series.json', 'engine-extra.json'):
        x = load(DATA + f)
        x['series'] = [dict(s, points=keep(s['points'])) for s in x['series'] if keep(s['points'])]
        save(x, f'{to}/data/{f}')
    save([m for m in load(DATA + 'moves.json') if int(m['date'][:4]) <= T], f'{to}/data/moves.json')
    def cut(x):
        if isinstance(x, dict):
            return {k: cut(v) for k, v in x.items()}
        return keep(x) if isinstance(x, list) and x and isinstance(x[0], list) else x
    x = load(HERE + 'data/laws-data.json')
    club = {k: [[a, b if b <= T else 9999] for a, b in v if a <= T] for k, v in x['opec']['years'].items()}      # nobody in T knows who will leave later
    x = cut({k: v for k, v in x.items() if k != 'opec'})
    save(dict(x, opec=dict(years={k: v for k, v in club.items() if v})), f'{to}/data/laws-data.json')
    h = load(REPO + ECO + 'history.json')['series']['households']
    I = load(REPO + ECO + 'industries.json')
    I = dict(gdp=keep(I['gdp']), deflator=keep(I['deflator']), industries=[dict(i, valueAdded=keep(i['valueAdded'])) for i in I['industries']])
    when = counted([i['id'] for i in I['industries']], 1947, T - 1946) + 1947
    J = dict(I, industries=[dict(i, valueAdded=[q for q in i['valueAdded'] if when[r, int(q[0]) - 1947] <= T]) for r, i in enumerate(I['industries'])])
    for name, x in (('repo', I), ('counted', J)):
        save(dict(series=dict(households=dict(points=keep(h['points'])))), f'{to}/{name}/{ECO}history.json')
        save(x, f'{to}/{name}/{ECO}industries.json')
    late = {'adopt.' + k: {y for a, b in v if b > T for y in range(a + 1, b)} for k, v in STRAIGHT.items()}
    x = load(f'{to}/data/series.json')
    y = dict(x, series=[dict(s, points=[p for p in s['points'] if p[0] not in late.get(s['id'], ())]) for s in x['series']])
    n = [sum(len(s['points']) for s in q['series']) for q in (x, y)]
    if n[0] > n[1]:
        shutil.copytree(f'{to}/data', f'{to}/known')
        save(y, f'{to}/known/series.json')
    return sum(len(i['valueAdded']) for i in I['industries']) - sum(len(i['valueAdded']) for i in J['industries']), n[0] - n[1]


# ---------------------------------------------------------------- one fresh process: everything that can be forecast from one set of files
def child(part, src, repo, out, plant, extra):
    import engine
    import backtest as B
    import numpy as np
    D = engine.Data(src=src, repo=repo, extra=extra)
    got, cast, known = {}, {}, {}

    def put(name, ids, y0, x):
        for i, k in enumerate(ids):
            got[name, k] = (y0, np.asarray(x[i]))

    def bundle(b, tag=''):
        g = b.g
        for k, m in b.mids.items():
            put(f'{tag}{g.id}: {k}', g.ids, g.y0, m)
        there = np.isfinite(b.mids['causes'])[..., None]       # a range or a cause without a forecast is nothing
        put(f'{tag}{g.id}: bands', g.ids, g.y0, np.where(there, b.half, np.nan))
        put(f'{tag}{g.id}: bands as first planned', g.ids, g.y0, np.where(there, b.half0, np.nan))
        put(f'{tag}{g.id}: parts', g.ids, g.y0, np.where(there, b.part, np.nan))
        if g.drawn.any() and not tag:
            known[g.id] = (g.y0, g.when + g.y0)
        if not tag:
            for c in B.cast_list(b):
                cast[g.id, c['id']] = c['casts']
    if plant and part == 'laws':
        law_numbers(D, got, put, peek=True)
    elif part == 'laws':
        law_numbers(D, got, put)
    elif part in ('tried_a', 'tried_b'):
        tried(D, put, part)
    elif plant:
        out_ = [b for b in B.with_bands(*B.solo(B.peeking_tech(D), loo=False)[2])]
        [bundle(b) for b in out_]
    elif part == 'industry':
        new, _, second = B.do_industry(D, loo=False)
        [bundle(b) for b in new]
        [bundle(b, 'in 19 lines ') for b in second]
    elif part == 'counted':
        [bundle(b) for b in B.do_industry(D, loo=False, second=False)[0]]
        cast.clear()
    elif part == 'known':
        [bundle(b) for b in B.do_one(D, B.GROUPS['adopt'], loo=False)[0]]
        cast.clear()
    elif part == 'state':
        [bundle(b) for b in B.do_states(D, loo=False)[0]]
    elif part in ('tech', 'adopt', 'energy', 'wealth'):
        [bundle(b) for b in B.do_one(D, B.GROUPS[part], loo=False)[0]]
    else:
        for k, e in B.event_rules(D).items():
            for f in ('p', 'base', 'loo', 'parts'):
                got[f'yes or no: {f}', k] = ((e['y0'], 12 if k.startswith('rec') else 1), np.asarray(e[f]))
        bundle(B.rule_returns(D))
        cast.clear()
        for q in B.top_ten(D)['rows']:
            got['ten largest', (q['list'], q['year'], q['distance'])] = (q['year'], q['names'], q['trades'], np.array(q['odds'] + [q['expect'], q['usual'], q['trend']] + q['loo'] + q['seats'] + q['seats_now']))
        for i, q in enumerate(B.moves(json.load(open(src + 'moves.json', encoding='utf-8')))):
            got['tit for tat', i] = (int(q['date'][:4]), [q[k] for k in ('pair', 'date', 'by', 'hostile', 'own', 'other', 'most', 'known')], [], np.array([q[k] for k in ('p_none', 'p_own', 'p_other', 'p_both')]))
    last = max(int(p[-1][0]) for p in (s['points'] for s in D.S.values()))

    def ends(x):
        if isinstance(x, dict):
            return max([ends(v) for v in x.values()], default=0)
        return max([int(q[0]) for q in x], default=0) if isinstance(x, list) and x and isinstance(x[0], (list, tuple)) else 0
    last = max(last, ends(D.law))
    with open(out, 'wb') as f:
        pickle.dump((got, cast, last, known), f)


def law_numbers(D, got, put, peek=False):
    """every number that any law gave any line, in every form that was tried"""
    import laws as L
    import numpy as np
    np.seterr(all='ignore')
    E = L.energy(D)
    for form, kw in (dict(main={}) if peek else dict(main={}, no_floor=dict(floor=0.0), floor5=dict(floor=0.05), undamped=dict(damp=False), long=dict(L=10), backwards=dict(onward=False))).items():
        A = L.adopt(D)
        S = L.Swaps(D, ga=A, ge=E, **kw)
        if peek:
            S.k = np.repeat(S.k[-1:], len(S.k), 0)          # the leak: what the whole file teaches about how long a pace lasts, used in every year
        got[f'replace {form}: how long a pace lasts', 'all jobs'] = (S.Y0, S.k)
        put(f'replace {form}: homes', A.ids, A.y0, S.for_homes())
        put(f'replace {form}: energy', E.ids, S.energy.y0, S.for_energy())
        for j in S.homes + [S.energy] + S.other:
            put(f'replace {form}: shares of {j.id}', j.ways, j.y0, j.F)
            put(f'replace {form}: paces of {j.id}', j.ways, j.y0, j.pace)
    if peek:
        return
    G = L.tech(D)
    for form, kw in dict(main={}, loop=dict(loop=True), only_own=dict(only_own=True)).items():
        put(f'learn {form}: technologies', G.ids, G.y0, L.learn_tech(D, G, **kw))
    for form, kw in dict(main={}, only_own=dict(only_own=True)).items():
        put(f'learn {form}: energy', E.ids, E.y0, L.learn_energy(D, E, G, **kw))
    s, _, z, _ = L.states(D)
    m = L.middle_pace(s)
    for q in (s, z):
        for long in (False, True):
            put(f'erode {long}: {q.id}', q.ids, q.y0, L.star(q, m, long=long))
        put(f'ground: club, {q.id}', q.ids, q.y0, L.club(D, q.ids, q.y0, q.v.shape[1]).astype(float))
    got['ground: tide', 'all states'] = (s.y0, L.tide(m))
    got['ground: dear oil', 'world'] = (E.y0, L.dear(D, E.y0, E.v.shape[1]))
    I = L.industry(D)
    for own in (False, True):
        put(f'compete {own}: industries', I.ids, I.y0, L.keeps(D, I, own=own))
    for r in L.top_rows(L.top_lists(D)):
        got['churn and run of the ten largest', (int(r[0]), int(r[1]), int(r[2]))] = (int(r[1]), [], [], r[3:9])


def tried(D, put, part):
    """the forecasts of all trial engines"""
    import trials as X
    from laws import homes_in_steps
    c = X.Ctx(D)
    for law, gid in X.MAIN:
        if (gid in ('state', 'land')) != (part == 'tried_b') or gid == 'land':
            continue                                       # a run for the states gives the lands, too
        G = X.put(c, [law], gid)
        R = X.Run(G[0], guests=G[1:])
        for q, m in zip(G, R.mid):
            put(f'trial engine with {law}: {q.id}', q.ids, q.y0, m)
    if part == 'tried_a':
        for name, laws in (('all laws', ['replace', 'learn', 'ground']),):
            G = X.put(c, laws, 'energy')
            put(f'trial engine with {name}: energy', G[0].ids, G[0].y0, X.Run(G[0]).mid[0])
        g = homes_in_steps(X.put(c, ['replace'], 'adopt')[0])
        put('trial engine step by step: adopt', g.ids, g.y0, X.Run(g).mid[0])
        for laws in (['churn'], ['run'], ['churn', 'run']):
            for q in X.top_ten(D, laws=[dict(churn=4, run=5)[k] for k in laws])['rows']:
                put_top(put, laws, q)


def put_top(put, laws, q):
    import numpy as np
    n = len(q['odds'])
    a = np.full((1, n), np.nan)
    a[0] = q['odds']
    put('ten largest with ' + ' and '.join(laws) + f": {q['list']} {q['distance']}", [str(q['year'])], q['year'], a[None])


def start(args):
    part, src, repo, out, plant = args
    extra = src + 'laws-data.json' if os.path.exists(src + 'laws-data.json') else HERE + 'data/laws-data.json'
    r = subprocess.run([sys.executable, HERE + 'test_no_peek.py', '--child', part, src, repo, out, str(int(plant)), extra], capture_output=True, text=True, cwd=os.path.dirname(out))
    assert r.returncode == 0, r.stderr[-3000:]
    with open(out, 'rb') as f:
        return pickle.load(f)


# ---------------------------------------------------------------- compare
def upto(x, T):
    """what a forecaster of T or earlier had said, and its place in time"""
    import numpy as np
    if len(x) == 4:
        return (x[1], x[2], x[3]) if x[0] <= T else None
    y0, a = x
    if isinstance(y0, tuple):
        return a[:(T + 1 - y0[0]) * y0[1]]
    return a[:T + 1 - y0] if T >= y0 else np.zeros(0)


def without_drawn(got, full, T, groups=('industry', 'industry_size')):
    """forecasts of these groups, without those that start from a number that nobody had counted by T. full: what the process with all files gave; its marks follow its own list of lines, which is longer than that of a file that ends early"""
    import numpy as np
    out = {}
    for k in got:
        name, line = k
        g = name.split(':')[0]
        if g in groups:
            y0, a = got[k]
            y0, a = y0, np.array(a, float)
            v = got[f'{g}: still', line][1][:, 0]
            ids = [q[1] for q in full[0] if q[0] == name]
            a[np.isnan(v) | (full[3][g][1][ids.index(line)] > T)] = np.nan
            out[k] = (y0, a)
    return out


def compare(full, cut, T):
    """numbers compared, numbers that differ, largest gap, names of the first that differ"""
    import numpy as np
    n, bad, gap, names = 0, 0, 0.0, []
    for k in sorted(set(full) | set(cut), key=str):
        a, b = (upto(q[k], T) if k in q else None for q in (full, cut))
        if isinstance(a, tuple) or isinstance(b, tuple):
            if a is None or b is None or a[:2] != b[:2]:
                if a is not None or b is not None:
                    bad += 1
                    names.append(k)
                continue
            a, b = a[2], b[2]
        nothing = np.full(np.shape(a if a is not None else b), np.nan)
        a, b = nothing if a is None else a, nothing if b is None else b          # a line nobody had heard of: no forecast in the full run either
        n += int((np.isfinite(a) | np.isfinite(b)).sum())
        d = ~((a == b) | (np.isnan(a) & np.isnan(b)))
        if d.any():
            bad += int(d.sum())
            gap = max(gap, float(np.nanmax(np.where(d, np.abs(a - b), 0))) if (np.isfinite(a) & np.isfinite(b) & d).any() else math.inf)
            names.append(k)
    return n, bad, gap, names[:5]


def leak_can_show(T):
    """The old leak filled a record up to its next point. It shows in T only if some record has a point before T, one after T, and none in T itself."""
    from engine import Data
    lines = [[int(y) for y, v in s['points']] for s in Data().S.values() if s['group'] in ('tech', 'tech_more') and 'so far' in s['unit']]
    return any(min(p) < T < max(p) and T not in p for p in lines)


def within_a_year():
    """Months and days: the odds of a recession are made every month and tit for tat goes by the day, so here the files end in the middle of a year."""
    import numpy as np
    import engine as E
    n = 0
    D = E.Data()
    ask = [(h, o) for h in (12, 24) for o in (False, True)]
    full = {k: E.recession(D, k[0], outside=k[1]) for k in ask}
    for y, mo in ((1969, 6), (1980, 3), (1990, 7), (2001, 4), (2007, 11), (2020, 2)):
        C = E.Data()
        for s in C.S.values():
            s['points'] = [p for p in s['points'] if p[0] <= y + (mo - 1) / 12 + 0.01]
        C.S = {k: s for k, s in C.S.items() if s['points']}
        m = (y - 1948) * 12 + mo
        for k in ask:
            c = E.recession(C, k[0], outside=k[1])
            for f in ('p', 'base', 'loo', 'parts'):
                a, b = np.asarray(full[k][f])[:m], np.asarray(c[f])[:m]
                assert ((a == b) | (np.isnan(a) & np.isnan(b))).all(), (y, mo, k, f)
                n += int(np.isfinite(a).sum())
            assert not np.isfinite(np.asarray(c['p'])[m:]).any()
    M = json.load(open(E.DATA + 'moves.json', encoding='utf-8'))
    every = E.moves(M)
    ask = ('pair', 'date', 'by', 'p_none', 'p_own', 'p_other', 'p_both')
    for day in ('1985-06-15', '2002-04-10', '2018-07-20', '2022-10-15', '2025-05-20'):
        cut = E.moves([m for m in M if m['date'] <= day])
        there = [q for q in every if q['date'] <= day]
        assert [[q[k] for k in ask] for q in cut] == [[q[k] for k in ask] for q in there], day
        n += 4 * len(cut)
    return n


def mark(name):
    """fingerprint of a result file, so that check.py can tell whether this proof belongs to it"""
    with open(HERE + name, 'rb') as f:
        return hashlib.sha256(f.read()).hexdigest()


def test(years, workers=min(6, os.cpu_count() or 1)):
    t0 = time.time()
    from backtest import fingerprints
    from engine import DATA, REPO
    marks = fingerprints()
    files = {name: mark(name) for name in ('results.json', 'predict.json')}
    os.makedirs(HERE + 'work', exist_ok=True)
    box = tempfile.mkdtemp(prefix='no_peek_', dir=HERE + 'work')
    try:
        jobs, drawn, late = {}, {}, {}
        os.makedirs(f'{box}/full')
        for p in PARTS:
            jobs['full', p] = (p, DATA, REPO, f'{box}/full/{p}.pkl', False)
        jobs['full', 'planted'] = ('tech', DATA, REPO, f'{box}/full/planted.pkl', True)
        jobs['full', 'planted law'] = ('laws', DATA, REPO, f'{box}/full/planted_law.pkl', True)
        for T in years:
            to = f'{box}/{T}'
            drawn[T], late[T] = cut_files(T, to)
            assert not os.path.exists(f'{to}/repo/{ECO}circuit.json')
            for p in PARTS:
                jobs[T, p] = (p, to + '/data/', to + '/repo/', f'{to}/{p}.pkl', False)
            if drawn[T]:
                jobs[T, 'counted'] = ('counted', to + '/data/', to + '/counted/', f'{to}/counted.pkl', False)
            if late[T]:
                jobs[T, 'known'] = ('known', to + '/known/', to + '/repo/', f'{to}/known.pkl', False)
            if T in PLANT:
                jobs[T, 'planted'] = ('tech', to + '/data/', to + '/repo/', f'{to}/planted.pkl', True)
                jobs[T, 'planted law'] = ('laws', to + '/data/', to + '/repo/', f'{to}/planted_law.pkl', True)
        order = sorted(jobs, key=lambda k: k[1] not in ('state', 'tech', 'planted', 'rest', 'laws', 'tried_b', 'planted law'))                  # the long ones first
        with ThreadPool(workers) as pool:
            res = dict(zip(order, pool.map(start, [jobs[k] for k in order], chunksize=1)))
    finally:
        shutil.rmtree(box, ignore_errors=True)
    with open(HERE + 'results.json', encoding='utf-8') as r, open(HERE + 'predict.json', encoding='utf-8') as p:
        R, P = json.load(r), json.load(p)
    assert R['data'] == marks, 'results.json was made from other data: run backtest.py first'
    from export import cast_row, line_id
    scored = {(g['judge']['id'], c['id']): c['casts'] for g in R['groups'] if g['casts'] for c in g['casts']}
    shown = {s['id']: (s['group'], {c['from']: c for c in s['casts']}) for s in P['series']}
    out, seen = [], set()
    for T in years:
        row = dict(year=T, numbers=0, differ=0, casts=0, digits=0, drawnTaken=drawn[T] + late[T], last=max(res[T, p][2] for p in PARTS), lines=0, laws=0)
        for p in PARTS:
            n, bad, gap, names = compare(res['full', p][0], res[T, p][0], T)
            assert bad == 0, (T, p, bad, gap, names)
            row['numbers'] += n
            if p in ('laws', 'tried_a', 'tried_b'):
                row['laws'] += n
            row['differ'] += bad
            for k, casts in res[T, p][1].items():
                casts = [c for c in casts if c['start'] <= T]
                if not casts:
                    continue
                row['lines'] += 1
                assert casts == [c for c in scored[k] if c['start'] <= T], (T, k, 'results.json')
                row['casts'] += len(casts)
                sid = line_id(*k)
                if sid in shown:
                    gid, there = shown[sid]
                    mine = {c['start']: cast_row(c, gid) for c in casts if c['start'] in there}
                    assert mine == {Y: c for Y, c in there.items() if Y <= T}, (T, k, 'predict.json')
                    row['digits'] += sum(len(c[f]) for c in mine.values() for f in ('mid', 'lo80', 'hi80', 'lo50', 'hi50', 'why'))
                    seen |= {(sid, Y) for Y in mine if Y == T}               # only here the files end in the very year of the forecast
        row['withoutDrawn'] = 0
        if drawn[T]:
            a, b = res['full', 'industry'], res[T, 'counted']
            n, bad, gap, names = compare(without_drawn(a[0], a, T), without_drawn(b[0], a, T), T)
            assert bad == 0, (T, 'counted', bad, gap, names)
            row['withoutDrawn'] = n
        if late[T]:
            a, b = res['full', 'adopt'], res[T, 'known']
            n, bad, gap, names = compare(without_drawn(a[0], a, T, ['adopt']), without_drawn(b[0], a, T, ['adopt']), T)
            assert bad == 0 and n > 1000, (T, 'known', bad, gap, names)
            row['withoutDrawn'] += n
        if T in PLANT:
            n, bad, gap, names = compare(res['full', 'planted'][0], res[T, 'planted'][0], T)
            assert (bad > 0) == leak_can_show(T), (T, 'the planted leak was not found (or found where it cannot be): this test is blind')
            row['planted'] = bad
            n, bad, gap, names = compare(res['full', 'planted law'][0], res[T, 'planted law'][0], T)
            assert bad > 0, (T, 'the leak planted in a law was not found: this test is blind')
            row['plantedLaw'] = bad
        assert row['last'] <= T
        out.append(row)
    months = within_a_year()
    assert fingerprints() == marks and files == {name: mark(name) for name in files}
    assert len(years) < 5 or sum(q.get('planted', 0) > 0 for q in out), 'these years cannot show the old leak: choose others'
    return dict(years=out, withinYear=months, data=marks, files=files, castsProven=len(seen), castsShown=sum(len(s['casts']) for s in P['series']), seconds=round(time.time() - t0, 1))


if __name__ == '__main__':
    if sys.argv[1:2] == ['--child']:
        child(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5], sys.argv[6] == '1', sys.argv[7])
        sys.exit()
    a = sys.argv[1:]
    X = test(list(range(1950, 2026)) if a == ['all'] else [int(y) for y in a] or YEARS)
    sec = X.pop('seconds')                                # not in the file, so that the file is the same every time
    if len(X['years']) >= 5:
        with open(HERE + ('no_peek_all_years.json' if a == ['all'] else 'no_peek.json'), 'w', encoding='utf-8') as f:
            json.dump(X, f, indent=1)
    for q in X['years']:
        print(f"files that end in {q['year']}: {q['numbers']:>9,} numbers the same to the last digit, {q['casts']:>5,} forecasts the same in results.json, {q['digits']:>7,} numbers the same in predict.json"
              + (f", {q['withoutDrawn']:,} the same without the {q['drawnTaken']} numbers drawn later" if q['drawnTaken'] else '') + (f"; the old leak, planted on purpose, changed {q['planted']:,}, the leak planted in a law {q['plantedLaw']:,}" if 'planted' in q else '') + f"; {q['laws']:,} of the numbers belong to the laws")
    print(f"files that end in the middle of a year, for odds made every month and moves made any day: {X['withinYear']:,} numbers the same")
    print(f"{sum(q['numbers'] for q in X['years']):,} numbers in all; {X['castsProven']:,} of the {X['castsShown']:,} forecasts in predict.json were made again from files that end in their own year; {sec:.0f} seconds")
