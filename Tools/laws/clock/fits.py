"""The ways of fitting a law to what was known, one for all cases, so that nobody can tune a single one.

Everything here is plain least squares, by formula or on a fixed grid. No random numbers. Points are lists of (t, x).
"""
import math

import numpy as np


def straight(ts, ys):
    """The straight line through the points: (at t = 0, slope)."""
    t, y = np.asarray(ts, float), np.asarray(ys, float)
    if len(t) < 2 or np.ptp(t) == 0:
        return float(y[-1]), 0.0
    b = ((t - t.mean()) * (y - y.mean())).sum() / ((t - t.mean()) ** 2).sum()
    return float(y.mean() - b * t.mean()), float(b)


def doubling(points, last=None):
    """Steady growth: x = a e^(g t), fitted to the logarithms of the last points (all if last is None). Goes through the fitted line, not the last point."""
    p = [(t, x) for t, x in (points[-last:] if last else points) if x > 0]
    a, g = straight([t for t, _ in p], [math.log(x) for _, x in p])
    return lambda t: math.exp(a + g * t), g


def limit(points, ceiling=None, highest=100.0):
    """An S-curve x = K / (1 + e^(-r (t - m))). K is given, or looked for between 1.02 and `highest` times the largest value so far.
    For each K the rest follows from a straight line through ln(x / (K - x)); the K with the smallest squared miss in ln x is taken."""
    p = [(t, x) for t, x in points if x > 0]
    t = np.array([a for a, _ in p], float)
    x = np.array([b for _, b in p], float)
    top = x.max()

    dt = t - t.mean()
    spread = float((dt**2).sum()) or 1e-12

    def fit(Ks):                                        # all ceilings at once: a straight line through ln(x / (K - x)) for each
        Ks = np.atleast_1d(np.asarray(Ks, float))[:, None]
        z = np.log(x / (Ks - x))
        r = (z * dt).sum(1) / spread
        a = z.mean(1) - r * t.mean()
        said = np.log(Ks) - np.logaddexp(0, -(a[:, None] + r[:, None] * t))
        return ((said - np.log(x)) ** 2).sum(1), a, r

    if ceiling is not None:
        K = max(ceiling, 1.001 * top)
    else:
        grid = np.exp(np.linspace(math.log(1.02 * top), math.log(highest * top), 80))
        best = int(np.argmin(fit(grid)[0]))
        fine = np.linspace(grid[max(best - 1, 0)], grid[min(best + 1, len(grid) - 1)], 60)
        K = float(fine[int(np.argmin(fit(fine)[0]))])
    _, a, r = fit(K)
    a, r = float(a[0]), float(r[0])
    return lambda s: float(K / (1 + math.exp(-min(max(a + r * s, -700), 700)))), dict(K=float(K), r=float(r), middle=float(-a / r) if r else None)


def feeds_itself(points):
    """Growth that feeds itself: x = C / (T - t). A straight line through 1/x. Returns the law and the day T on which it would be endless."""
    a, b = straight([t for t, _ in points], [1 / x for _, x in points])
    if b >= 0:
        return (lambda t: points[-1][1]), None
    end = -a / b
    return (lambda t: 1 / (a + b * t) if t < end else math.inf), end


def memory(ys, p=1):
    """A line that remembers its last p values: y(t) = c + a1 y(t-1) + ... + ap y(t-p), by least squares. Returns (c, [a1 ... ap], usual level)."""
    y = np.asarray(ys, float)
    X = np.column_stack([np.ones(len(y) - p)] + [y[p - k - 1:len(y) - k - 1] for k in range(p)])
    w, *_ = np.linalg.lstsq(X, y[p:], rcond=None)
    s = float(w[1:].sum())
    level = float(w[0] / (1 - s)) if abs(1 - s) > 1e-6 else float(y.mean())
    return float(w[0]), [float(a) for a in w[1:]], level


def run_memory(ys, c, a, steps):
    """The most likely way on from the last values of ys, `steps` steps far (whole number)."""
    y = list(ys[-len(a):])
    for _ in range(int(steps)):
        y.append(c + sum(ak * y[-k - 1] for k, ak in enumerate(a)))
    return y[-1]


def beat(ts, ys, shortest, longest, n=400):
    """The one wave that fits best: y = m + b t' + A cos + B sin with the period looked for on a fixed grid. Returns (law, period, share of the spread it explains).
    The slope b is left out (level only) so that a wave is not taken for a rise."""
    t, y = np.asarray(ts, float), np.asarray(ys, float)
    best = None
    for P in np.exp(np.linspace(math.log(shortest), math.log(longest), n)):
        X = np.column_stack([np.ones(len(t)), np.cos(2 * math.pi * t / P), np.sin(2 * math.pi * t / P)])
        w, *_ = np.linalg.lstsq(X, y, rcond=None)
        s = float(((X @ w - y) ** 2).sum())
        if best is None or s < best[0]:
            best = (s, P, w)
    s, P, w = best
    total = float(((y - y.mean()) ** 2).sum())
    return (lambda u: float(w[0] + w[1] * math.cos(2 * math.pi * u / P) + w[2] * math.sin(2 * math.pi * u / P))), float(P), 1 - s / total if total else 0.0


def how_it_ends(units, clock, shapes=None):
    """The law of ending S(a) = exp(-(a / b)^k), fitted by greatest likelihood to those that had ended and those still there at the clock.
    k = 1: age does not matter. Above 1: it wears out. Below 1: what has lasted goes on lasting. Returns (k, b)."""
    ended = np.array([max(u["end"] - u["start"], 1e-6) for u in units if u["end"] is not None], float)
    still = np.array([max(clock - u["start"], 1e-6) for u in units if u["end"] is None], float)
    if len(ended) < 3:
        return 1.0, float(max(np.concatenate([ended, still]).mean(), 1e-6))
    both, best = np.concatenate([ended, still]), None
    for k in shapes if shapes is not None else np.exp(np.linspace(math.log(0.2), math.log(6), 120)):
        b = (float((both ** k).sum()) / len(ended)) ** (1 / k)
        L = len(ended) * (math.log(k) - k * math.log(b)) + (k - 1) * float(np.log(ended).sum()) - float(((both / b) ** k).sum())
        if best is None or L > best[0]:
            best = (L, float(k), b)
    return best[1], best[2]


def still_there(age, ahead, k, b):
    """The chance to be there `ahead` later, for one who has reached `age`."""
    return math.exp((age / b) ** k - ((age + ahead) / b) ** k)
