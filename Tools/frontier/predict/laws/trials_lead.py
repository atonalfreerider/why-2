"""Do the big stay, or do they pull away? Companies at least twice as large as number ten of their list: how many are still among the ten later, and does their lead over number ten grow or shrink?
Asked by a critic (LAWS.md, log, 02:44). Run: python3 trials_lead.py        writes trials/lead.json"""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials import *


def cases(L, h):
    for l in L:
        for y, r in l['lists'].items():
            if y < FIRST_SCORED or y + h not in l['lists'] or not same_list(l, y, y + h):
                continue
            then = l['lists'][y + h]
            size = {q[1]: q[0] for q in then}
            for v, c, *_ in r:
                yield y, c, math.log(v / r[9][0]), math.log(size[c] / then[9][0]) if c in size else None


def average(year, x, L):
    """average with a 90% range from separate stretches of L years"""
    yrs = np.arange(min(year), max(year) + 1)
    s, n = (np.array([w[year == y].sum() for y in yrs]) for w in (x, np.ones(len(x))))
    p, m = stretches(len(yrs), L), x.mean()
    w = spread(np.array([(s[i] - m * n[i]).sum() for i in p])) / n.sum() if p is not None else None
    return dict(middle=100 * float(m), low=None if w is None else 100 * float(m - w), high=None if w is None else 100 * float(m + w), stretches=0 if p is None else len(p))


if __name__ == '__main__':
    L, out = top_lists(Data()), {}
    for h in (5, 10, 20):
        R = list(cases(L, h))
        big, rest = [r for r in R if r[2] >= math.log(2)], [r for r in R if r[2] < math.log(2)]
        stayed = [r for r in big if r[3] is not None]
        out[h] = dict(cases=len(big), companies=len({r[1] for r in big}), stayed=100 * len(stayed) / len(big), others_stayed=100 * float(np.mean([r[3] is not None for r in rest])),
                      lead_a_year=average(np.array([r[0] for r in stayed]), np.array([(r[3] - r[2]) / h for r in stayed]), LONG * max(h, 5)), lead_grew=100 * float(np.mean([r[3] > r[2] for r in stayed])))
        print(h, out[h])
    json.dump(out, open(HERE + 'trials/lead.json', 'w'), indent=1)
