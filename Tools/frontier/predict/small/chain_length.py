"""Experiment 12: the length of the chain when every judged need is shaken by as much as two judges differ. Run after second_judge.py: python3 chain_length.py [processes]        writes chain_length.json"""
import json
import os
import sys
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import numpy as np
import trees
from trees import C, HERE
BINS = [.25, .5, .75]
THROWS = 1000


def second():
    J = json.load(open(HERE + 'second-judge.json', encoding='utf-8'))
    return {k: float(np.interp(v, range(5), C.NEED)) for k, v in J.items()}


def top(tree, needs=None, only=None):
    """the longest chain of one Tree with other needs; only: the kinds of work that may stay"""
    ids, nodes, links, works = tree
    L = links if needs is None else [dict(l, need=v) for l, v in zip(links, needs)]
    if only is not None:
        kind = lambda k: nodes[k].get('inside') or k
        nodes = {k: n for k, n in nodes.items() if kind(k) in only}
        ids = [k for k in ids if k in nodes]
        L = [l for l in L if l['from'] in nodes and l['to'] in nodes]
        works = {k: w for k, w in works.items() if k in nodes}
    return float(C.levels(ids, nodes, L, works)[0].max())


def of_common(tree, both):
    """the most kinds out of `both` that stand one on the other on any thing's longest way down, in the whole Tree. Taking the others out first and counting again is no fair way: it moves the
    place where a circle is cut (ordinary chips and chip tools change places) and loses two steps that are there. A skeptic found that."""
    return max(sum(k in both for k in way) for way in C.levels(*tree)[1].values())


def one(seed):
    r, out = np.random.default_rng(seed), {}
    for y, t in T.items():
        a = own[y]
        d = np.array([pool[b][r.integers(len(pool[b]))] for b in np.digitize(a, BINS)])
        flip = r.choice([-1, 1], len(a))
        out[y] = (top(t, np.clip(a + np.abs(d) * flip, 0, 1)), top(t, np.clip(a + d, 0, 1)))
    return out


def cut(seed):
    r = np.random.default_rng(10 ** 6 + seed)
    ids, nodes, links, works = T[2026]
    kinds = sorted({n.get('inside') or k for k, n in nodes.items()})
    path = C.levels(ids, nodes, links, works)
    first = max(ids, key=lambda k: path[0][ids.index(k)])
    keep = {nodes[first].get('inside') or first} | set(r.choice(kinds, n15 - 1, replace=False).tolist())
    return top(T[2026], only=keep)


T, SHOWN = trees.inputs()
SEC = second()
own = {y: np.array([min(1.0, C.number(l.get('need'))) for l in t[2]]) for y, t in T.items()}
other = {y: np.array([SEC[f"{y}/{l['from']}>{l['to']}"] for l in t[2]]) for y, t in T.items()}
A, B = np.concatenate(list(own.values())), np.concatenate(list(other.values()))
pool = [(B - A)[np.digitize(A, BINS) == b] for b in range(4)]
kinds_of = lambda y: {n.get('inside') or k for k, n in T[y][1].items()}
n15 = len(kinds_of(2015))

if __name__ == '__main__':
    from multiprocessing import get_context
    assert all(top(t) == SHOWN[y] for y, t in T.items())
    with get_context('fork').Pool(int(sys.argv[1]) if len(sys.argv) > 1 else 16) as p:
        R = p.map(one, range(THROWS), chunksize=10)
        cuts = p.map(cut, range(200), chunksize=5)
    Y = list(T)
    X = {v: np.array([[q[y][i] for y in Y] for q in R]) for i, v in enumerate(('shaken', 'true sign'))}
    x = X['shaken']
    longest = lambda x: float((x[:, -1] > x[:, :-1].max(1)).mean())
    share = lambda a, b: float((x[:, Y.index(a)] > x[:, Y.index(b)]).mean())
    both = kinds_of(2015) & kinds_of(2026)
    out = dict(judges=dict(needs=len(A), middle_difference=float(np.median(np.abs(B - A))), mean_difference=float((B - A).mean()), same_side_of_half=float(((A >= .5) == (B >= .5)).mean()), correlation=float(np.corrcoef(A, B)[0, 1]),
                           pools=[dict(n=len(q), middle=float(np.median(np.abs(q))), mean=float(q.mean())) for q in pool]),
               shown=SHOWN, kinds={y: len(kinds_of(y)) for y in Y}, throws=THROWS, today_longest=longest(x), today_longest_true_sign=longest(X['true sign']), claim_stands=longest(x) >= .9,
               spread={y: dict(low=float(np.percentile(x[:, i], 5)), middle=float(np.median(x[:, i])), high=float(np.percentile(x[:, i], 95)), mean=float(x[:, i].mean())) for i, y in enumerate(Y)},
               longer_than_the_one_before={f'{b} over {a}': [share(b, a), float((x[:, Y.index(a)] == x[:, Y.index(b)]).mean())] for a, b in zip(Y, Y[1:])},
               today_over_2015=share(2026, 2015),
               longer_than_1900={y: [share(y, 1900), float((x[:, Y.index(y)] == x[:, 0]).mean())] for y in Y[1:]},
               six_steps_or_more={y: float((x[:, i] >= 6).mean()) for i, y in enumerate(Y)},
               second_judge_alone={y: top(t, other[y]) for y, t in T.items()}, mean_of_two={y: top(t, (own[y] + other[y]) / 2) for y, t in T.items()},
               common_kinds=dict(n=len(both), in_the_whole_trees={2015: of_common(T[2015], both), 2026: of_common(T[2026], both)}, today_way=max(C.levels(*T[2026])[1].values(), key=len)[::-1], counted_anew_y2015=top(T[2015], only=both), counted_anew_y2026=top(T[2026], only=both)),
               cut_to_2015=dict(kinds=n15, mean=float(np.mean(cuts)), share_longer_than_2015=float(np.mean(np.array(cuts) > SHOWN[2015])), high=float(np.percentile(cuts, 95))))
    json.dump(out, open(HERE + 'chain_length.json', 'w'), indent=1)
    print(json.dumps(out, indent=1))
