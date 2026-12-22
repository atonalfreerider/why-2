"""Proof that nobody peeks.

A forecast for a year T must be the same whether the later years exist or not. So for every year T the app starts from, this program writes data files that really END in T:
later numbers are gone, lines that nobody had heard of are gone, and so is the table of who buys from whom, which is of 2024. Then it starts fresh processes
that can read nothing else, and lets them make all forecasts of T and of every year before. All of them must be the same, to the last digit, as in
  1 a fresh run on the full files (every line, every year up to T, every distance: our rule, the simple rivals, both bands, the parts of each cause),
  2 results.json (the forecasts that were scored), and 3 predict.json (the digits a viewer sees).
A few old numbers in the table of industries were not counted in their year but drawn afterwards between two counts. In a second set of files these are gone, too.
Then come files that end in the middle of a year, for the odds made every month and the moves made any day.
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

HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
YEARS = list(range(1950, 2030, 5))
PLANT = [1955, 1965, 1980, 1995, 2015]                    # here the old leak is planted, too
PARTS = ['industry', 'state', 'tech', 'adopt', 'energy', 'wealth', 'rest']
ECO = 'Assets/Resources/Data/economy/'


# ---------------------------------------------------------------- the files that end in T
def cut_files(T, to):
    """to/data and to/repo hold what could be known in T; to/counted is the same table of industries without the numbers drawn later"""
    from engine import REPO, counted
    load = lambda f: json.load(open(f, encoding='utf-8'))

    def save(x, f):
        os.makedirs(os.path.dirname(f), exist_ok=True)
        with open(f, 'w', encoding='utf-8') as o:
            json.dump(x, o)
    keep = lambda p: [q for q in p if q[0] < T + 1]
    for f in ('series.json', 'engine-extra.json'):
        x = load(HERE + 'data/' + f)
        x['series'] = [dict(s, points=keep(s['points'])) for s in x['series'] if keep(s['points'])]
        save(x, f'{to}/data/{f}')
    save([m for m in load(HERE + 'data/moves.json') if int(m['date'][:4]) <= T], f'{to}/data/moves.json')
    h = load(REPO + ECO + 'history.json')['series']['households']
    I = load(REPO + ECO + 'industries.json')
    I = dict(gdp=keep(I['gdp']), deflator=keep(I['deflator']), industries=[dict(i, valueAdded=keep(i['valueAdded'])) for i in I['industries']])
    when = counted([i['id'] for i in I['industries']], 1947, T - 1946) + 1947
    J = dict(I, industries=[dict(i, valueAdded=[q for q in i['valueAdded'] if when[r, int(q[0]) - 1947] <= T]) for r, i in enumerate(I['industries'])])
    for name, x in (('repo', I), ('counted', J)):
        save(dict(series=dict(households=dict(points=keep(h['points'])))), f'{to}/{name}/{ECO}history.json')
        save(x, f'{to}/{name}/{ECO}industries.json')
    return sum(len(i['valueAdded']) for i in I['industries']) - sum(len(i['valueAdded']) for i in J['industries'])


# ---------------------------------------------------------------- one fresh process: everything that can be forecast from one set of files
def child(part, src, repo, out, plant):
    import engine
    import backtest as B
    import numpy as np
    D = engine.Data(src=src, repo=repo)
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
    if plant:
        out_ = [b for b in B.with_bands(*B.solo(B.peeking_tech(D), loo=False)[2])]
        [bundle(b) for b in out_]
    elif part == 'industry':
        new, _, second = B.do_industry(D, loo=False)
        [bundle(b) for b in new]
        [bundle(b, 'in 19 lines ') for b in second]
    elif part == 'counted':
        [bundle(b) for b in B.do_industry(D, loo=False, second=False)[0]]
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
    with open(out, 'wb') as f:
        pickle.dump((got, cast, last, known), f)


def start(args):
    part, src, repo, out, plant = args
    r = subprocess.run([sys.executable, HERE + 'test_no_peek.py', '--child', part, src, repo, out, str(int(plant))], capture_output=True, text=True, cwd=os.path.dirname(out))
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


def without_drawn(got, known, T):
    """forecasts of the two groups of industries, without those that start from a number that nobody had counted by T"""
    import numpy as np
    out = {}
    for k in got:
        name, line = k
        g = name.split(':')[0]
        if g in ('industry', 'industry_size'):
            y0, a = got[k]
            y0, a = y0, np.array(a, float)
            v = got[f'{g}: still', line][1][:, 0]
            ids = [q[1] for q in got if q[0] == name]
            a[np.isnan(v) | (known[g][1][ids.index(line)] > T)] = np.nan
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
    M = json.load(open(HERE + 'data/moves.json', encoding='utf-8'))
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


def test(years, workers=min(32, os.cpu_count() or 1)):
    t0 = time.time()
    from backtest import fingerprints
    from engine import REPO
    marks = fingerprints()
    files = {name: mark(name) for name in ('results.json', 'predict.json')}
    os.makedirs(HERE + 'work', exist_ok=True)
    box = tempfile.mkdtemp(prefix='no_peek_', dir=HERE + 'work')
    try:
        jobs, drawn = {}, {}
        os.makedirs(f'{box}/full')
        for p in PARTS:
            jobs['full', p] = (p, HERE + 'data/', REPO, f'{box}/full/{p}.pkl', False)
        jobs['full', 'planted'] = ('tech', HERE + 'data/', REPO, f'{box}/full/planted.pkl', True)
        for T in years:
            to = f'{box}/{T}'
            drawn[T] = cut_files(T, to)
            assert not os.path.exists(f'{to}/repo/{ECO}circuit.json')
            for p in PARTS:
                jobs[T, p] = (p, to + '/data/', to + '/repo/', f'{to}/{p}.pkl', False)
            if drawn[T]:
                jobs[T, 'counted'] = ('counted', to + '/data/', to + '/counted/', f'{to}/counted.pkl', False)
            if T in PLANT:
                jobs[T, 'planted'] = ('tech', to + '/data/', to + '/repo/', f'{to}/planted.pkl', True)
        order = sorted(jobs, key=lambda k: k[1] not in ('state', 'tech', 'planted', 'rest'))                  # the long ones first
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
        row = dict(year=T, numbers=0, differ=0, casts=0, digits=0, drawnTaken=drawn[T], last=max(res[T, p][2] for p in PARTS), lines=0)
        for p in PARTS:
            n, bad, gap, names = compare(res['full', p][0], res[T, p][0], T)
            assert bad == 0, (T, p, bad, gap, names)
            row['numbers'] += n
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
            n, bad, gap, names = compare(without_drawn(a[0], a[3], T), without_drawn(b[0], a[3], T), T)
            assert bad == 0, (T, 'counted', bad, gap, names)
            row['withoutDrawn'] = n
        if T in PLANT:
            n, bad, gap, names = compare(res['full', 'planted'][0], res[T, 'planted'][0], T)
            assert (bad > 0) == leak_can_show(T), (T, 'the planted leak was not found (or found where it cannot be): this test is blind')
            row['planted'] = bad
        assert row['last'] <= T
        out.append(row)
    months = within_a_year()
    assert fingerprints() == marks and files == {name: mark(name) for name in files}
    assert len(years) < 5 or sum(q.get('planted', 0) > 0 for q in out), 'these years cannot show the old leak: choose others'
    return dict(years=out, withinYear=months, data=marks, files=files, castsProven=len(seen), castsShown=sum(len(s['casts']) for s in P['series']), seconds=round(time.time() - t0, 1))


if __name__ == '__main__':
    if sys.argv[1:2] == ['--child']:
        child(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5], sys.argv[6] == '1')
        sys.exit()
    a = sys.argv[1:]
    X = test(list(range(1950, 2026)) if a == ['all'] else [int(y) for y in a] or YEARS)
    sec = X.pop('seconds')                                # not in the file, so that the file is the same every time
    if len(X['years']) >= 5:
        with open(HERE + ('no_peek_all_years.json' if a == ['all'] else 'no_peek.json'), 'w', encoding='utf-8') as f:
            json.dump(X, f, indent=1)
    for q in X['years']:
        print(f"files that end in {q['year']}: {q['numbers']:>9,} numbers the same to the last digit, {q['casts']:>5,} forecasts the same in results.json, {q['digits']:>7,} numbers the same in predict.json"
              + (f", {q['withoutDrawn']:,} the same without the {q['drawnTaken']} numbers drawn later" if q['drawnTaken'] else '') + (f"; the old leak, planted on purpose, changed {q['planted']:,}" if 'planted' in q else ''))
    print(f"files that end in the middle of a year, for odds made every month and moves made any day: {X['withinYear']:,} numbers the same")
    print(f"{sum(q['numbers'] for q in X['years']):,} numbers in all; {X['castsProven']:,} of the {X['castsShown']:,} forecasts in predict.json were made again from files that end in their own year; {sec:.0f} seconds")
