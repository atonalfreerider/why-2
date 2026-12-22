"""The ranges of things in homes that are falling (own pace below nought in the starting year), and of all others: how many of 100 truths fell inside, how wide, and the fine (width plus ten times what lies outside, on the scale of log-odds).
The rules: as before (one pool), variant 42 (falling things and all others, each from its own past misses), variant 43 (one pool, and for falling things times one factor for all distances),
variant 45 (falling things from their own past misses up to ten years; beyond, the wider one of their own range at ten years and the range of all): the rule of the engine. LAWS.md, log, 02:44 and after.
Run: python3 trials_falling.py        writes trials/falling.json"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from backtest import *


def factor(g, mid, half):
    """variant 43: how much wider would the ranges of ended forecasts of falling things have had to be? One number for all distances, from what had ended by the year; none while fewer than ten separate ones have"""
    t, T = truth(g), g.v.shape[1]
    down = g.own < 0
    e = np.where(g.drawn[:, :, None] | ~down[:, :, None], nan, np.abs(mid - t))
    out = half.copy()
    R, W, Y = [], [], []
    for hi, h in enumerate(H):
        k = np.argwhere(np.isfinite(e[:, :, hi]) & np.isfinite(half[:, :, hi, 0]))
        for i, s in k:
            R.append(e[i, s, hi] / half[i, s, hi])
            W.append(1 / h)
            Y.append(g.when[i, s + h])
    R, W, Y = np.array(R), np.array(W), np.array(Y)
    fs = np.ones((T, 2))
    for y in range(T):
        z = Y <= y
        if W[z].sum() < MIN_CASES:
            continue
        for a, q in enumerate((0.8, 0.5)):
            o = np.argsort(R[z, a])
            c = np.cumsum(W[z][o]) / W[z].sum()
            fs[y, a] = max(1.0, R[z, a][o][min(len(c) - 1, int(np.searchsorted(c, min(1.0, q * (1 + 1 / W[z].sum())))))])
    out = np.where(down[:, :, None, None], half * fs[None, :, None, :], half)
    return np.fmax.accumulate(out, axis=2), fs


def both_kinds(g, mid, pool):
    """variant 42: falling starts and all others, each from its own past misses at every distance"""
    tab, out = (g, mid, np.ones(len(g.ids), bool)), pool.copy()
    (raw,), own, two = misses([tab])
    alive = np.isfinite(g.v) & (g.when <= np.arange(g.v.shape[1]))
    for kind in (g.own < 0, ~(g.own < 0)):
        (x,), o, w = misses([tab], only=kind)
        none = ~o.any(1)
        x[:, none], o[none], w[none] = raw[:, none], own[none], two[none]
        out[kind] = widen([x], [alive & kind], o, w)[0][kind]
    return out


def judge_ranges(g, mid, half, since=FIRST_SCORED, others=()):
    """share inside, share below and above, middle width in points, average fine: for falling starts, for all others, for all"""
    t, yrs = truth(g), np.arange(g.v.shape[1]) + g.y0
    ok = np.isfinite(t) & np.isfinite(mid) & np.isfinite(half[..., 0]) & (yrs >= since)[None, :, None] & ~g.drawn[:, :, None]
    for m in others:
        ok &= np.isfinite(m)
    e = t - mid
    down = np.repeat((g.own < 0)[:, :, None], len(H), 2)
    out = {}
    for name, sel in (('falling', down), ('not falling', ~down), ('all', np.ones_like(down))):
        rows = {}
        for key, hs in [(str(h), [h]) for h in H] + [('5 to 10', [5, 7, 10]), ('1 to 10', [1, 2, 3, 5, 7, 10]), ('15 to 25', [15, 20, 25])]:
            k = np.zeros_like(ok)
            k[:, :, [H.index(h) for h in hs]] = (ok & sel)[:, :, [H.index(h) for h in hs]]
            if k.sum() < 5:
                continue
            w, w5, x, m = half[..., 0][k], half[..., 1][k], e[k], mid[k]
            rows[key] = dict(forecasts=int(k.sum()), things=int(k.any((1, 2)).sum()), inside80=100 * float((np.abs(x) <= w + 1e-12).mean()), inside50=100 * float((np.abs(x) <= w5 + 1e-12).mean()), lower=100 * float((x < -w - 1e-12).mean()), higher=100 * float((x > w + 1e-12).mean()),
                             wide=float(np.median(g.real(m + w) - g.real(m - w))), fine=float((2 * w + 10 * np.maximum(0, np.abs(x) - w)).mean()))
        out[name] = rows
    return out


if __name__ == '__main__':
    D = Data()
    out = {}
    first = adopt(D)
    one_pool = lambda g, mid: bands([(g, mid, np.ones(len(g.ids), bool))])[0]
    g = homes(D)
    R = Run(g)
    only = Run(g, only=[0]).mid[0]
    others = [only, still(g), trend(g), usual(g)[0]]
    keep, g.states = g.states, None
    old = one_pool(g, R.mid[0])
    g.states = keep
    own_ = one_pool(g, R.mid[0])
    fac, fs = factor(g, R.mid[0], old)
    kinds = both_kinds(g, R.mid[0], old)
    f0 = Run(first).mid[0]
    for name, mid, half in (('first engine', f0, one_pool(first, f0)), ('as before', R.mid[0], old), ('42 own ranges for both kinds', R.mid[0], kinds), ('43 one factor', R.mid[0], fac), ('45 the engine', R.mid[0], own_)):
        out[name] = judge_ranges(g, mid, half, others=others)
        print(name)
        for kind, rows in out[name].items():
            print('  ', kind.ljust(12), {k: f"{q['inside80']:.0f}/{q['inside50']:.0f} wide {q['wide']:.0f} fine {q['fine']:.2f} n {q['forecasts']}" for k, q in rows.items()})
    base = {}
    for name in list(out):
        for kind, rows in out[name].items():
            n = sum(rows[str(h)]['forecasts'] for h in H)
            rows['1 to 25'] = dict(forecasts=n, fine=sum(rows[str(h)]['forecasts'] * rows[str(h)]['fine'] for h in H) / n)
    for name in out:
        a, b, z = out[name]['falling'], out['as before']['falling'], out[name]['all']['1 to 25']['fine'] / out['as before']['all']['1 to 25']['fine'] - 1
        q = dict(inside=a['5 to 10']['inside80'], fine_falling=a['5 to 10']['fine'], fine_all_more=100 * z)
        q['passes'] = bool(70 <= q['inside'] <= 90 and q['fine_falling'] < b['5 to 10']['fine'] and q['fine_all_more'] <= 2)
        base[name] = q
        print(name, q)
    out['questions'] = base
    out['factor'] = {int(y): [float(x) for x in fs[y - g.y0]] for y in range(1950, 2030, 5) if y - g.y0 < len(fs)}
    print('factor', out['factor'])
    today = {}
    for n in ('landline', 'pay_tv', 'twitter', 'dialup', 'snapchat', 'mobile', 'aircon'):
        i = g.ids.index('adopt.' + n)
        t = np.flatnonzero(np.isfinite(R.mid[0][i, :, 5]))[-1]
        today[n] = {nm: {h: [round(float(g.real(x)), 1) for x in (R.mid[0][i, t, H.index(h)] - hf[i, t, H.index(h), 0], R.mid[0][i, t, H.index(h)], R.mid[0][i, t, H.index(h)] + hf[i, t, H.index(h), 0])] for h in (5, 10, 20)} for nm, hf in (('as before', old), ('45 the engine', own_))}
        print(n, int(t) + g.y0, 'falling' if g.own[i, t] < 0 else 'not falling', today[n])
    out['today'] = today
    json.dump(out, open(HERE + 'trials/falling.json', 'w'), indent=0)
