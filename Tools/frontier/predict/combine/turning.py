"""Forecasts that turn round: the thing goes backwards in its starting year (its own pace is below nought), and the middle forecast lets it go forward again after its lowest value,
by at least 1 point (homes) or 1 percent (all other lines). The same question for every group; for homes it is word for word the one of ../laws/ (`comes_back`).
For a technology forward means better: a price that rises goes backwards. For all others forward means more.

We ask the past: was the thing really farther on later than in the year which the forecast called its lowest? By however little: a turn that comes true may still be a small one.

The mark `turns: true` says: do not lean on this turn. It decides nothing about who speaks; it was thought of after the scores of the average were seen.
  Homes: every forecast that turns has the mark. That is the rule of the second round, which also leaves out its numbers after the lowest point.
  All other groups: the mark is given by what was known in the starting year alone. A turn is marked if, of all turns of its group that had ended by then, fewer than two in three had come true, or if fewer than ten had ended.
  (In the first version today's record decided about all years, so the mark of an old forecast knew something of its future. COMBINE.md, log.)

Run: python3 turning.py        writes turning.json (the record of every group, today and in every starting year; all turns in the app's years with their marks; and what is said today of everything past its peak)"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import time
from average import *

LEAST = {True: 1.0, False: 1.0}                           # points of a hundred homes; percent
FEW, PART = 10, 200 / 3                                   # a record of fewer turns is none; of 100 turns so many must have come true
ALWAYS = ('adopt',)                                       # here the second round marks every turn


def path_of(g, mid):
    """today and every distance ahead, in the unit a reader sees (points for homes, the thing itself for all others; the price of a technology upside down)"""
    return np.concatenate([g.real(g.v)[:, :, None], g.real(mid)], 2)


def turning(g, mid):
    """[line, year]: does the forecast turn round, and the place of its lowest value in the path (0 = today)"""
    p = path_of(g, mid)
    there = np.isfinite(p).all(2) & np.isfinite(g.own)
    p = np.where(there[..., None], p, 0.0)
    low = p.argmin(2)
    least = np.take_along_axis(p, low[..., None], 2)[..., 0]
    after = np.where(np.arange(p.shape[2]) >= low[..., None], p, -np.inf).max(2)
    with np.errstate(all='ignore'):
        up = after - least if g.odds else 100 * (after / least - 1)
    return there & (g.own < 0) & (up >= LEAST[bool(g.odds)] - 1e-12), low, there


def turns_of(g, mid, since=1950):
    """All scored forecasts from 1950 on that turned round and about which something is known: line, starting column, place of the lowest value,
    and for every distance beyond it that has ended: the column in which the truth was known, the distance, and whether the thing was farther on than at the lowest point"""
    turn, low, _ = turning(g, mid)
    real, T, out = g.real(g.v), g.v.shape[1], []
    for i, t in zip(*np.nonzero(turn)):
        if t + g.y0 < since or not g.scored[i] or g.drawn[i, t]:
            continue
        a = t + (H[low[i, t] - 1] if low[i, t] else 0)
        if a >= T or not np.isfinite(real[i, a]) or g.when[i, a] >= NEVER:
            continue
        ends = [(int(max(g.when[i, a], g.when[i, t + h])), h, bool(real[i, t + h] > real[i, a])) for h in H if a < t + h < T and np.isfinite(real[i, t + h]) and g.when[i, t + h] < NEVER]
        if ends:
            out.append((int(i), int(t), int(low[i, t]), ends))
    return out


def record(turns, T=NEVER):
    """how many of these turns had ended by the column T, in how many lines, and how many of 100 had come true; each is judged at the farthest distance known by then"""
    known = [(i, max((h, up) for k, h, up in ends if k <= T)[1]) for i, _, _, ends in turns if any(k <= T for k, _, _ in ends)]
    n = len(known)
    return dict(forecasts=n, lines=len({i for i, _ in known}), rose=100 * sum(up for _, up in known) / n if n else None)


def marked(g, r):
    """does a turn of this group get the mark, given the record r of its group?"""
    return g in ALWAYS or r['forecasts'] < FEW or r['rose'] < PART


def made_in(b, i, Y):
    """the column in which the forecast of the starting year Y was made: as in `cast_list`, the newest one that has a forecast"""
    t = min(Y - b.g.y0, b.g.v.shape[1] - 1)
    return next(t - a for a in range(6) if t - a >= 0 and np.isfinite(b.mids['causes'][i, t - a]).all() and np.isfinite(b.half[i, t - a]).all())


def look(kind, D=None):
    D, out, turns, past = D or Data(), {}, [], []
    for P in bundles(kind, D):
        with_bands(*P)
        for e, avg in zip(P, pool_of_averages(*P)):
            if getattr(e, 'look', None):
                continue
            g = e.g
            for who, b in (('engine', e), ('average', avg)):
                turn, low, there = turning(g, b.mids['causes'])
                k = there & (np.arange(there.shape[1]) + g.y0 >= 1950)[None]
                C = turns_of(g, b.mids['causes'])
                then = {Y: record(C, Y - g.y0) for Y in CASTS}
                out.setdefault(g.id, {})[who] = dict(forecasts=int(k.sum()), falling=int((k & (g.own < 0)).sum()), turns=int((turn & k).sum()), atOnce=int((turn & k & (low == 0)).sum()), later=int((turn & k & (low > 0)).sum()),
                                                     past=record(C), then=then)
                for i, c in enumerate(cast_list(b)):                                       # the forecasts the app shows
                    for q in c['casts']:
                        t0 = made_in(b, i, q['start'])
                        way = [x ** g.sign[i] for x in (q['base'], *q['mid'])]
                        low_ = int(np.argmin(way))
                        up = max(way[low_:]) - way[low_] if g.odds else 100 * (max(way[low_:]) / way[low_] - 1)
                        if g.own[i, t0] < 0 and up >= LEAST[bool(g.odds)]:
                            r = then[q['start']]
                            turns.append(dict(group=g.id, id=c['id'], start=q['start'], who=who, lowest=0 if low_ == 0 else H[low_ - 1], up=up, ended=r['forecasts'], rose=r['rose'], mark=marked(g.id, r)))
                        if q['start'] == CASTS[-1] and g.id != 'tech':
                            v = g.real(g.v[i])
                            top = int(np.nanargmax(v[:t0 + 1]))
                            if (v[top] - q['base'] >= 1) if g.odds else (q['base'] < 0.98 * v[top]):
                                past.append(dict(group=g.id, id=c['id'], name=c['name'], who=who, peak=float(v[top]), peakYear=int(top + g.y0), now=q['base'], known=q['known'], falling=bool(g.own[i, t0] < 0), mid=q['mid']))
    return out, turns, past


if __name__ == '__main__':
    with get_context('fork').Pool(6) as pool:
        got = pool.map(look, ['state', 'tech', 'industry', 'adopt', 'wealth', 'energy'], chunksize=1)
    R = {k: v for r in got for k, v in r[0].items()}
    M = [m for r in got for m in r[1]]
    who = [k for k in R if marked(k, R[k]['engine']['then'][CASTS[-1]])]
    json.dump(dict(groups=R, markedToday=who, turns=M, pastPeak=[m for r in got for m in r[2]]), open(HERE + 'turning.json', 'w'), indent=0)
    print(time.strftime('%H:%M:%S'), 'groups whose turns get the mark today:', who)
    for g, w in R.items():
        for name, x in w.items():
            p = x['past']
            n = [m for m in M if m['who'] == name and m['group'] == g]
            print(f"{g:<14}{name:<8} forecasts {x['forecasts']:<6} falling {x['falling']:<5} turn {x['turns']:<5} at once {x['atOnce']:<5} later {x['later']:<5} | came true: " + (f"{p['rose']:.0f} of 100 ({p['forecasts']}, {p['lines']} lines)" if p['forecasts'] else 'none ended')
                  + f" | in the app's years {len(n)}, marked {sum(m['mark'] for m in n)}, today {[m['id'] for m in n if m['start'] == CASTS[-1]]}")
