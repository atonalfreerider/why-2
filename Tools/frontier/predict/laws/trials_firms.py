"""Spend more than comes in, and you die: does it help to see which company will stop reporting? Learned in every year only from cases that had ended."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import io
import pickle
from laws import *


class Plain(pickle.Unpickler):
    def find_class(self, module, name):
        if module == 'collections' and name in ('defaultdict', 'OrderedDict'):
            return getattr(__import__('collections'), name)
        if module == 'builtins' and name in ('dict', 'list', 'set', 'tuple'):
            return getattr(__import__('builtins'), name)
        raise pickle.UnpicklingError(f'{module}.{name}')


def rows(path=HERE + 'raw/moat-laws-work/clean.pkl'):
    F, last, P = Plain(open(path, 'rb')).load()
    out = []
    for k, f in F.items():
        if not (f['loc'] or '').startswith('US'):
            continue
        for y in range(2009, 2025):
            r = f['y'].get(y, {})
            a = r.get('assets')
            if not a or a * P[y] < 20e6 or r.get('ocf') is None:
                continue
            store = r.get('cashsti')
            if not store:
                c = r.get('cash') if r.get('cash') is not None else r.get('cash2')
                store = None if c is None else c + max([r.get(q) or 0 for q in ('sti', 'msc', 'afsd', 'afs')])
            o = r['ocf']
            law = 0.0 if o >= 0 else nan if store is None else min(4.0, -o / max(store, 1.0))
            out.append((y, math.log(a * P[y]), law, last[k]))
    return np.array(out, float)


if __name__ == '__main__':
    R = rows()
    LASTYEAR = 2024
    print('company years', len(R), 'losing cash', int((R[:, 2] > 0).sum()), 'store unknown', int(np.isnan(R[:, 2]).sum()))
    res = {}
    for h in (1, 2, 3, 5):
        gone = (R[:, 3] < R[:, 0] + h).astype(float)
        per = []
        for T in range(2009, LASTYEAR - h + 1):
            tr, te = R[:, 0] + h <= T, R[:, 0] == T
            if tr.sum() < 200 or not te.any():
                continue
            u = np.full(int(tr.sum()), 1.0 / h)
            y = gone[te]
            b = {}
            base = gone[tr].mean()
            b['usual'] = ((base - y) ** 2).sum()
            size = odds_rule(R[tr][:, [1]], gone[tr], u)[0](R[te][:, [1]])[0]
            both, q, w, _ = odds_rule(R[tr][:, [1, 2]], gone[tr], u)
            p = both(R[te][:, [1, 2]])[0]
            b['size'], b['law'] = ((size - y) ** 2).sum(), ((p - y) ** 2).sum()
            z = R[te][:, 2]
            hi, lo = z >= 1, z == 0
            per.append(dict(year=T, n=len(y), gone=float(y.mean()), **{k: float(v) for k, v in b.items()}, weight=float(w[1]), said_short=float(p[hi].mean()) if hi.any() else None, came_short=float(y[hi].mean()) if hi.any() else None,
                            said_none=float(p[lo].mean()), came_none=float(y[lo].mean()), short=int(hi.sum()),
                            apart_law=float((p[y == 1][:, None] > p[y == 0][None]).mean()), apart_size=float((size[y == 1][:, None] > size[y == 0][None]).mean())))
        s = {k: sum(q[k] for q in per) for k in ('usual', 'size', 'law', 'n')}
        up = sum(q['law'] < q['size'] for q in per)
        res[h] = dict(years=len(per), first=per[0]['year'], last=per[-1]['year'], trials=int(s['n']), against_size=100 * (1 - s['law'] / s['size']), against_usual=100 * (1 - s['law'] / s['usual']), size_against_usual=100 * (1 - s['size'] / s['usual']), better_years=up, per=per,
                      brier={k: s[k] / s['n'] for k in ('usual', 'size', 'law')}, short_said=float(np.average([q['said_short'] for q in per], weights=[q['short'] for q in per])), short_came=float(np.average([q['came_short'] for q in per], weights=[q['short'] for q in per])),
                      none_came=float(np.average([q['came_none'] for q in per], weights=[q['n'] for q in per])), apart_law=float(np.mean([q['apart_law'] for q in per])), apart_size=float(np.mean([q['apart_size'] for q in per])))
        print(h, {k: (round(v, 4) if isinstance(v, float) else v) for k, v in res[h].items() if k != 'per'})
    os.makedirs(HERE + 'trials', exist_ok=True)
    json.dump(res, open(HERE + 'trials/firms.json', 'w'), indent=0)
