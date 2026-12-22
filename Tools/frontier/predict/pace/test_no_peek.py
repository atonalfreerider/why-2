"""Proof that nobody peeks in experiment 2. For a year T files are written that really END in T (the function is that of round two, ../laws/test_no_peek.py). Fresh processes that can read nothing else learn the fading times and make all forecasts
of T and of every year before; all must be the same, to the last digit, as from the full files. A planted leak (the fading time that the whole file teaches, used in every year) must be found.
Run: python3 test_no_peek.py [years]        without years: 1965, 1985, 2005 and 2015; writes no_peek.json"""
import importlib.util
import json
import os
import pickle
import shutil
import subprocess
import sys
import tempfile
from multiprocessing.pool import ThreadPool
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
sys.path.insert(0, HERE)
import pace as P                                            # noqa: E402
import numpy as np                                          # noqa: E402
LAWS = HERE + '../laws/'
_ = importlib.util.spec_from_file_location('laws_peek', LAWS + 'test_no_peek.py')
OLD = importlib.util.module_from_spec(_)
_.loader.exec_module(OLD)


def child(kind, src, repo, out, plant):
    extra = src + 'laws-data.json'
    D = P.Data(src=src, repo=repo, extra=extra if os.path.exists(extra) else LAWS + 'data/laws-data.json')
    got = {}
    for id, b, judged, tg, tl in P.groups_of(kind, D):
        g, m = b.g, b.mids
        there = np.isfinite(m['causes'])

        def put(name, x):
            for i in np.flatnonzero(judged):
                got[f'{id}: {name}', g.ids[i]] = (g.y0, np.where(there[i], np.asarray(x)[i], np.nan))
        tau, _, _ = P.learned(tg, tl)
        if plant:
            put('fading, planted', P.fading(g, tau[-1]))
            continue
        got[f'{id}: fading time', 'all'] = (g.y0, np.where(np.isinf(tau), 1e9, tau))
        put('fading', P.fading(g, tau))
        half, trend, still = (tg.v[:, :, None] + k * tg.own[:, :, None] * np.array(P.H) for k in (.5, 1, 0))
        _, who = P.picked(tg, tl, dict(still=still, half=half, trend=trend))
        rule = np.full(g.v.shape[1], 1.0)
        for t, k in who.items():
            rule[t] = dict(still=0, half=1, trend=2)[k]
        got[f'{id}: picked rule', 'all'] = (g.y0, rule)
        u = (m['usual'] - g.v[:, :, None]) / np.array(P.H)
        if tg is g:
            put('toward the usual pace', P.fading(g, P.learned(g, tl, u)[0], u))
        put('free shares', g.v[:, :, None] + g.own[:, :, None] * (P.free_shares(tg, tl) * np.array(P.H))[None])
    last = max(int(p[-1][0]) for p in (s['points'] for s in D.S.values()))
    with open(out, 'wb') as f:
        pickle.dump((got, last), f)


def start(a):
    r = subprocess.run([sys.executable, HERE + 'test_no_peek.py', '--child', *map(str, a)], capture_output=True, text=True)
    assert r.returncode == 0, r.stderr[-3000:]
    with open(a[3], 'rb') as f:
        return pickle.load(f)


def test(years):
    from engine import DATA, REPO
    marks = P.fingerprints()
    os.makedirs(HERE + 'work', exist_ok=True)
    box = tempfile.mkdtemp(dir=HERE + 'work')
    try:
        jobs = {('full', k, pl): (k, DATA, REPO, f'{box}/full-{k}-{pl}.pkl', pl) for k in P.KINDS for pl in (0, 1)}
        for T in years:
            OLD.cut_files(T, f'{box}/{T}')
            jobs |= {(T, k, pl): (k, f'{box}/{T}/data/', f'{box}/{T}/repo/', f'{box}/{T}/{k}-{pl}.pkl', pl) for k in P.KINDS for pl in (0, 1)}
        with ThreadPool(12) as pool:
            res = dict(zip(jobs, pool.map(start, jobs.values(), chunksize=1)))
    finally:
        shutil.rmtree(box, ignore_errors=True)
        if not os.listdir(HERE + 'work'):
            os.rmdir(HERE + 'work')
    out = []
    for T in years:
        row = dict(year=T, numbers=0, leaked={})
        for k in P.KINDS:
            assert res[T, k, 0][1] <= T
            n, bad, gap, names = OLD.compare(res['full', k, 0][0], res[T, k, 0][0], T)
            assert bad == 0, (T, k, bad, gap, names)
            row['numbers'] += n
            row['leaked'][k] = OLD.compare(res['full', k, 1][0], res[T, k, 1][0], T)[1]
        assert sum(row['leaked'].values()) > 0, (T, 'the planted leak was not found: this test is blind')
        out.append(row)
    assert P.fingerprints() == marks
    return dict(data=marks, years=out)


if __name__ == '__main__':
    if sys.argv[1:2] == ['--child']:
        child(*sys.argv[2:6], sys.argv[6] == '1')
        sys.exit()
    X = test([int(y) for y in sys.argv[1:]] or [1965, 1985, 2005, 2015])
    with open(HERE + 'no_peek.json', 'w') as f:
        json.dump(X, f, indent=1)
    for q in X['years']:
        print(f"files that end in {q['year']}: {q['numbers']:,} numbers the same to the last digit; the planted leak changed {q['leaked']}")
