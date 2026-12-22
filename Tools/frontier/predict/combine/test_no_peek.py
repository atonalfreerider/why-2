"""Proof that nobody peeks, for every new number of this round: the average, its ranges, its parts, the four variants, the marks and the records behind them; and once more for the engine, whose forecasts are handed over.

How: the test of the second round, whose functions are used here (LAWS/test_no_peek.py). For every year T the app starts from, files are written that really END in T; fresh processes that can read nothing else make all forecasts
of T and of every year before; all must be the same, to the last digit, as in a fresh run on the full files, as in average.json, results.json, turning.json and predict.json (digits and marks).
A few old numbers of industries and homes were filled in later, between two counts; in a second set of files these are gone, too.
Three leaks are planted and must be found: weights of the four guesses learned from the whole file, ranges as wide as the misses of the whole file, and marks given by the record of the whole file
(the third one is no invention: until 04:12 the marks were made like that).

Run, after hand_over.py: python3 test_no_peek.py            all 16 years the app starts from; writes no_peek.json
                         python3 test_no_peek.py 1965 1980  only these"""
import hashlib
import importlib.util
import json
import os
import pickle
import shutil
import subprocess
import sys
import tempfile
import time
from multiprocessing.pool import ThreadPool

os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from place import HERE, LAWS
_ = importlib.util.spec_from_file_location('laws_peek', LAWS + 'test_no_peek.py')
OLD = importlib.util.module_from_spec(_)
_.loader.exec_module(OLD)
YEARS = OLD.YEARS
PARTS = ['industry', 'state', 'tech', 'adopt', 'energy', 'wealth']
PLANT = [1955, 1965, 1980, 1995, 2015]
FILES = {'results.json': LAWS, 'average.json': HERE, 'turning.json': HERE, 'predict.json': HERE}


def child(part, src, repo, out, plant, extra):
    import numpy as np
    import average as A
    import backtest as B
    import turning as U
    D = A.Data(src=src, repo=repo, extra=extra)
    got, cast, known, marks, then, leaky = {}, {}, {}, set(), {}, set()

    def put(name, g, x):
        for i, k in enumerate(g.ids):
            got[name, k] = (g.y0, np.asarray(x[i]))
    again = part in ('counted', 'known')                       # the second set of files
    if part == 'counted':
        a = B.do_industry(D, loo=False, second=False)[0]
        pools = [a[:1], a[1:]]
    else:
        pools = A.bundles('adopt' if part == 'known' else part, D)
    for P in pools:
        looks = [getattr(e, 'look', None) for e in P]
        E = B.with_bands(*P)
        for b, e, look in zip(A.pool_of_averages(*P), E, looks):
            g, tag = b.g, 'in 19 lines ' if look else ''
            there = np.isfinite(b.mids['causes'])
            if plant:                                          # two of the leaks
                m = dict(b.mids, causes=b.mids['engine'])
                t, w = B.truth(g), []
                for k in A.FOUR:
                    d = (m[k] - t) ** 2
                    w.append(1 / np.array([np.nanmean(d[:, :, h]) if np.isfinite(d[:, :, h]).any() else 1.0 for h in range(len(B.H))]))
                put(f'{tag}{g.id}: average with weights from the whole file', g, sum(m[k] * q for k, q in zip(A.FOUR, w)) / sum(w))
                put(f'{tag}{g.id}: ranges from the whole file', g, np.where(there[..., None], b.half[:, -1:], np.nan))
                continue
            for name, x in dict(average=b.mids['causes'], average_of_the_pace=b.mids['pace'], engine=b.mids['engine'], still=b.mids['still'], trend=b.mids['trend'], half=b.mids['half'], usual=b.mids['usual']).items():
                put(f'{tag}{g.id}: {name}', g, x)
            real = dict(b.mids, causes=b.mids['engine'])
            for name, f in A.VARIANTS.items():
                put(f'{tag}{g.id}: variant {name}', g, f(g, real))
            for name, q in (('average', b), ('engine', e)):
                put(f'{tag}{g.id}: ranges of the {name}', g, np.where(there[..., None], q.half, np.nan))
                put(f'{tag}{g.id}: ranges of the {name} as first planned', g, np.where(there[..., None], q.half0, np.nan))
                put(f'{tag}{g.id}: parts of the {name}', g, np.where(there[..., None], q.part, np.nan))
                turn, low, full = U.turning(g, q.mids['causes'])
                put(f'{tag}{g.id}: turns of the {name}', g, np.where(full, turn * (1.0 + low), np.nan))
            if g.drawn.any() and not tag:
                known[g.id] = (g.y0, g.when + g.y0)
            if not tag and not again:
                for name, q in (('average', b), ('engine', e)):
                    for c in B.cast_list(q):
                        cast[name, g.id, c['id']] = c['casts']
    if not again and not plant:
        groups, turns, _ = U.look(part, D)
        marks = {(m['who'], m['group'], m['id'], m['start'], m['mark'], m['ended'], m['rose']) for m in turns}
        then = {(w, g, Y): tuple(r.values()) for g, x in groups.items() for w, q in x.items() for Y, r in q['then'].items()}
        leaky = {(m['who'], m['group'], m['id'], m['start'], U.marked(m['group'], groups[m['group']][m['who']]['past'])) for m in turns}      # the third leak
    last = max(int(p[-1][0]) for p in (s['points'] for s in D.S.values()))
    with open(out, 'wb') as f:
        pickle.dump((got, cast, last, known, marks, then, leaky), f)


def start(args):
    part, src, repo, out, plant = args
    extra = src + 'laws-data.json' if os.path.exists(src + 'laws-data.json') else LAWS + 'data/laws-data.json'
    r = subprocess.run([sys.executable, HERE + 'test_no_peek.py', '--child', part, src, repo, out, str(int(plant)), extra], capture_output=True, text=True, cwd=os.path.dirname(out))
    assert r.returncode == 0, r.stderr[-3000:]
    with open(out, 'rb') as f:
        return pickle.load(f)


def sha(name):
    with open(FILES[name] + name, 'rb') as f:
        return hashlib.sha256(f.read()).hexdigest()


def load(name):
    with open(FILES[name] + name, encoding='utf-8') as f:
        return json.load(f)


def test(years, workers=6):
    t0 = time.time()
    from backtest import fingerprints
    from engine import DATA, REPO
    from export import cast_row, line_id
    marks, files = fingerprints(), {f: sha(f) for f in FILES}
    os.makedirs(HERE + 'work', exist_ok=True)
    box = tempfile.mkdtemp(prefix='no_peek_', dir=HERE + 'work')
    try:
        jobs, drawn = {}, {}
        os.makedirs(f'{box}/full')
        for p in PARTS:
            jobs['full', p] = (p, DATA, REPO, f'{box}/full/{p}.pkl', False)
        jobs['full', 'planted'] = ('adopt', DATA, REPO, f'{box}/full/planted.pkl', True)
        for T in years:
            to = f'{box}/{T}'
            drawn[T] = OLD.cut_files(T, to)                    # how many numbers of industries, and of homes, were filled in later
            for p in PARTS:
                jobs[T, p] = (p, to + '/data/', to + '/repo/', f'{to}/{p}.pkl', False)
            if drawn[T][0]:
                jobs[T, 'counted'] = ('counted', to + '/data/', to + '/counted/', f'{to}/counted.pkl', False)
            if drawn[T][1]:
                jobs[T, 'known'] = ('known', to + '/known/', to + '/repo/', f'{to}/known.pkl', False)
            if T in PLANT:
                jobs[T, 'planted'] = ('adopt', to + '/data/', to + '/repo/', f'{to}/planted.pkl', True)
        order = sorted(jobs, key=lambda k: k[1] not in ('state', 'tech'))
        with ThreadPool(workers) as pool:
            res = dict(zip(order, pool.map(start, [jobs[k] for k in order], chunksize=1)))
    finally:
        shutil.rmtree(box, ignore_errors=True)
    R, A, U, P = map(load, FILES)
    assert R['data'] == A['data'] == marks, 'made from other data: run average.py first'
    said = {('engine', g['judge']['id'], c['id']): c['casts'] for g in R['groups'] if g['casts'] for c in g['casts']}
    said |= {('average', g, c['id']): c['casts'] for g, C in A['casts'].items() for c in C}
    all_marks = {(m['who'], m['group'], m['id'], m['start'], m['mark'], m['ended'], m['rose']) for m in U['turns']}
    records = {(w, g, int(Y)): tuple(r.values()) for g, x in U['groups'].items() for w, q in x.items() for Y, r in q['then'].items()}
    shown = {s['id']: (s['group'], {c['from']: c for c in s['casts']}) for s in P['series']}
    out, seen = [], set()
    for T in years:
        row = dict(year=T, numbers=0, average=0, casts=0, digits=0, marks=0, turns=0, records=0, leakedMarks=0, drawnTaken=sum(drawn[T]), last=max(res[T, p][2] for p in PARTS))
        for p in PARTS:
            full, cut = res['full', p], res[T, p]
            n, bad, gap, names = OLD.compare(full[0], cut[0], T)
            assert bad == 0, (T, p, bad, gap, names)
            row['numbers'] += n
            only = {k: v for k, v in full[0].items() if 'engine' not in k[0] and not any(k[0].endswith(x) for x in (': still', ': trend', ': half', ': usual'))}
            row['average'] += OLD.compare(only, {k: v for k, v in cut[0].items() if k in only}, T)[0]
            for k, casts in cut[1].items():
                casts = [c for c in casts if c['start'] <= T]
                if not casts:
                    continue
                assert casts == [c for c in said[k] if c['start'] <= T], (T, k, 'not the forecasts that were scored')
                row['casts'] += len(casts)
                sid = line_id(*k[1:])
                if k[0] == 'engine' and sid in shown:
                    gid, there = shown[sid]
                    mine = {c['start']: cast_row(c, gid) for c in casts if c['start'] in there}
                    want = {Y: {f: x for f, x in c.items() if f != 'turns' or gid == 'adopt'} for Y, c in there.items() if Y <= T}
                    assert mine == want, (T, k, 'predict.json')
                    row['digits'] += sum(len(c[f]) for c in mine.values() for f in ('mid', 'lo80', 'hi80', 'lo50', 'hi50', 'why'))
                    seen |= {(sid, Y) for Y in mine if Y == T}               # only here the files end in the very year of the forecast
                    here = {m[3] for m in cut[4] if m[:3] == k and m[3] <= T and m[4] and m[3] in there}
                    assert here == {Y for Y, c in there.items() if c.get('turns') and Y <= T}, (T, k, 'marks')
                    row['marks'] += len(here)
            groups = {g for _, g, _ in cut[1]}
            a, b = {m for m in cut[4] if m[3] <= T}, {m for m in all_marks if m[3] <= T and m[1] in groups}
            assert a == b == {m for m in full[4] if m[3] <= T}, (T, p, 'turns, their marks or the counts behind them')
            row['turns'] += len(a)
            a, b = {k: v for k, v in cut[5].items() if k[2] <= T}, {k: v for k, v in records.items() if k[2] <= T and k[1] in groups}
            assert a == b, (T, p, 'the records')
            row['records'] += len(a)
            row['leakedMarks'] += len({m for m in cut[6] if m[3] <= T} ^ {m for m in full[6] if m[3] <= T}) // 2
        for part, name, groups, n in (('industry', 'counted', ('industry', 'industry_size'), drawn[T][0]), ('adopt', 'known', ('adopt',), drawn[T][1])):
            if n:
                a, b = res['full', part], res[T, name]
                n, bad, gap, names = OLD.compare(OLD.without_drawn(a[0], a, T, groups), OLD.without_drawn(b[0], a, T, groups), T)
                assert bad == 0 and n > 1000, (T, name, n, bad, gap, names)
                row['withoutDrawn'] = row.get('withoutDrawn', 0) + n
        if T in PLANT:
            for what in ('average with weights', 'ranges'):
                a, b = ({k: v for k, v in res[x, 'planted'][0].items() if what in k[0]} for x in ('full', T))
                n, bad, gap, names = OLD.compare(a, b, T)
                assert bad > 0, (T, what, 'the planted leak was not found: this test is blind')
                row['planted ' + what.split()[0]] = bad
        assert row['last'] <= T
        out.append(row)
    assert fingerprints() == marks and files == {f: sha(f) for f in FILES}
    assert len(years) < len(YEARS) or sum(q['leakedMarks'] > 0 for q in out) >= 5, 'marks made with the record of the whole file were not found: this test is blind'
    return dict(years=out, data=marks, files=files, castsProven=len(seen), castsShown=sum(len(s['casts']) for s in P['series']), marksShown=sum('turns' in c for s in P['series'] for c in s['casts'])), time.time() - t0


if __name__ == '__main__':
    if sys.argv[1:2] == ['--child']:
        child(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5], sys.argv[6] == '1', sys.argv[7])
        sys.exit()
    X, sec = test([int(y) for y in sys.argv[1:]] or YEARS)
    if len(X['years']) == len(YEARS):
        with open(HERE + 'no_peek.json', 'w', encoding='utf-8') as f:
            json.dump(X, f, indent=1)
    for q in X['years']:
        print(f"files that end in {q['year']}: {q['numbers']:>9,} numbers the same to the last digit, {q['average']:>9,} of them of the average and its variants; {q['casts']:>5,} forecasts as scored, {q['digits']:>7,} digits and {q['marks']} marks as in predict.json, {q['turns']} turns and {q['records']} records as in turning.json"
              + (f"; {q['withoutDrawn']:,} the same without the {q['drawnTaken']} numbers filled in later" if 'withoutDrawn' in q else '') + (f"; planted leaks changed {q['planted average']:,} averages and {q['planted ranges']:,} ranges" if 'planted average' in q else '')
              + (f"; marks by the record of the whole file would differ {q['leakedMarks']} times" if q['leakedMarks'] else ''))
    print(f"{sum(q['numbers'] for q in X['years']):,} numbers in all, {sum(q['average'] for q in X['years']):,} of the average; {X['castsProven']:,} of the {X['castsShown']:,} forecasts in predict.json were made again from files that end in their own year; {sec:.0f} seconds")
