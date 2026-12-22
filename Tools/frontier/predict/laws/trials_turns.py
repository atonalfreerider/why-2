"""Falling things in American homes: how many forecasts let them rise again, before and after the repair, and what had become of falling things in the past. For information.
Run: python3 trials_turns.py        writes trials/turns.json"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import warnings
from backtest import *
from laws import comes_back
warnings.filterwarnings('ignore')

D = Data()
g0, g1 = adopt(D), homes(D)
pc = lambda m: 100 / (1 + np.exp(-m))
first = FIRST_SCORED - g1.y0
out = {}
for name, g in (('first engine', g0), ('new engine', g1)):
    m = Run(g).mid[0]
    falling = [(g.ids[i], int(t) + g.y0) for i, t in np.argwhere(np.isfinite(m).all(-1) & (g.own < 0)) if t >= first]
    at = {k: i for i, k in enumerate(g.ids)}
    back = {(k, y) for k, y in falling if comes_back(g.own[at[k], y - g.y0], [pc(g.v[at[k], y - g.y0]), *pc(m[at[k], y - g.y0])])}
    out[name] = dict(falling=len(falling), comes_back=len(back), things=sorted({k[6:] for k, _ in back}), today=sorted(k[6:] for k, y in back if y == 2025))
for h in (10, 20):
    a = [(g1.ids[i][6:], bool(g1.v[i, t + h] > g1.v[i, t])) for i in range(len(g1.ids)) for t in range(first, g1.v.shape[1] - h) if g1.own[i, t] < 0 and np.isfinite(g1.v[i, t + h])]
    out[f'{h} years later'] = dict(falling=len(a), stood_higher=sum(u for _, u in a), higher=sorted({k for k, u in a if u}), not_higher=sorted({k for k, u in a if not u}))
print(json.dumps(out, indent=1))
json.dump(out, open(HERE + 'trials/turns.json', 'w'), indent=1)
