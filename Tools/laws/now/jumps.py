"""Change 31 of PLAN.md: seven ways to treat a foretold jump that is larger than the range around it, compared on past cases only.

    python3 Tools/laws/now/jumps.py

Set before looking (28 December 2026): the measure is the mean pinball loss at 10, 25, 50, 75 and 90 of 100, in the line's usual steps, each single loss cut at 5;
a way must also be honest: 5 to 15 of 100 under the near edge and 5 to 15 beyond the far one. Within 3 of 100 of the best the simplest wins; then it must hold
when any one clock is left out. The winner, "half, from today to the far edge", is what now.py does. All of it on the cases on which the fault was found.
"""
import math
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import now                                                 # noqa: E402

lines = now.load(); rows, q50, q80 = now.report(lines, show=False)
M, T8, T5 = now.mean, 1.476, 0.727
bold = []
for x in rows:
    others = [y for y in rows if y['line'] != x['line']]
    law = now.speaks(x['kind'], rows, x['line'])
    w = now.width(None, x['kind'], law, others, x['unit'])
    z, was, t = x['said'][law], x['said']['stays'], x['truth']
    j = z - was
    if abs(j) > q80 * w: bold.append(dict(line=x['line'], kind=x['kind'], clock=str(x['clock']), j=abs(j), R=q80 * w, H=q50 * w, t=(t - was) * (1 if j > 0 else -1), step=x['step']))
P = (.1, .25, .5, .75, .9)
def two(m, near, far):      # a middle and the two edges of 80 of 100: Student's t with five degrees, each side with its own breadth
    a, b = (m - near) / T8 * T5, (far - m) / T8 * T5
    return [near, m - a, m, m + b, far]
def pick(v, p):
    v = sorted(v); return v[min(len(v) - 1, max(0, math.ceil(p * len(v)) - 1))]
WAYS = {
    'as it is': lambda r, o: [r['j'] - r['R'], r['j'] - r['H'], r['j'], r['j'] + r['H'], r['j'] + r['R']],
    'near edge back to today': lambda r, o: two(r['j'], 0, r['j'] + r['R']),
    'jump cut at its range': lambda r, o: [0, r['R'] - r['H'], r['R'], r['R'] + r['H'], 2 * r['R']],
    'cut, far edge kept': lambda r, o: two(r['R'], 0, r['j'] + r['R']),
    'half, from today to the far edge': lambda r, o: two(r['j'] / 2, 0, r['j'] + r['R']),
    'cut up to twice, then half': lambda r, o: two(max(r['j'] / 2, r['R']) if r['j'] < 2 * r['R'] else r['j'] / 2, 0, r['j'] + r['R']),
    'shares learned from the others': lambda r, o: [r['j'] * pick([q['t'] / q['j'] for q in o], p) for p in P],
}
def loss(q, r):
    return M(min(5, (p * (r['t'] - a) if r['t'] > a else (1 - p) * (a - r['t'])) / r['step'] * 2) for p, a in zip(P, q))
print(len(bold), 'cases,', len({r['line'] for r in bold}), 'lines')
def run(cases, name=''):
    out = {}
    for k, f in WAYS.items():
        got = [(f(r, [o for o in cases if o['line'] != r['line']]), r) for r in cases]
        under = lambda i: 100 * M(r['t'] < q[i] - 1e-9 for q, r in got)
        out[k] = (M(loss(q, r) for q, r in got), under(0), under(1), under(2), under(3), under(4))
    return out
full = run(bold)
for k, v in full.items(): print(f"{k:<36} loss {v[0]:.3f} | came under the 10, 25, 50, 75, 90 mark in {v[1]:.0f}, {v[2]:.0f}, {v[3]:.0f}, {v[4]:.0f}, {v[5]:.0f} of 100")
print('each clock left out: loss')
for c in sorted({r['clock'] for r in bold}):
    v = run([r for r in bold if r['clock'] != c]); print(' without', c, ' '.join(f"{v[k][0]:.3f}" for k in WAYS))
