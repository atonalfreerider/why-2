"""Where everything stands: a force-directed layout in three dimensions, worked out once, here.

Up means "stands on": a law stands above every law it rests on, matter below, then life, then mind, then the four kinds of
players. Within its height a law is free: linked laws pull each other near, all push each other away (the larger the stronger),
and each tier has a width, so that the whole is a foot, a waist and a crown.

Under the head of every kind of player hangs a fan of ten ribs: its five fears to the left, its five wants to the right, each pair
at the same height. A cause stands on the rib of the want or fear it works through, to the right when it lifts, to the left when it
lowers, the further out the stronger. From the outside in: wants and fears, then causes, then what comes of it, then the head.

The app keeps these places as places of rest and hangs every body on a spring there (Assets/Scripts/CauseGraph), so that
the graph can be pulled, opened and closed and always finds back. Two shapes: "wide" for a lying screen, "tall" for an upright one.
"""
import math

import numpy as np

STEP = 0.34                     # height between two levels of laws, before the crowded levels get more room
FOOT = 0.0
RIBS = (4, 22, 41, 60, 79)      # degrees below the level of the eyes at which the five wants (right) and fears (left) of a player stand

SHAPE = {
    # each player's head above the topmost law (x, y, z), reach of its fan open and shut, how much broader than high, width of the laws, their depth as a
    # share of it, how far they are drawn out upwards and, when all is done, to the sides
    "wide": {"person": (0.0, 2.45, 0.0), "firm": (-6.2, 2.6, 0.0), "swarm": (6.2, 2.6, 0.0), "state": (0.0, 5.0, 0.0),
             "open": 2.35, "shut": 1.05, "flat": 1.15, "laws": 2.3, "deep": 0.55, "up": 0.84, "side": 1.35},
    "tall": {"person": (0.0, 2.45, 0.0), "firm": (-1.95, 5.1, 0.0), "swarm": (1.95, 5.1, 0.0), "state": (0.0, 7.6, 0.0),
             "open": 2.2, "shut": 0.95, "flat": 0.82, "laws": 1.0, "deep": 1.0, "up": 1.08, "side": 1.0},
}


def radius(weight):
    """A body's size on the screen goes with what rests on it: its disc, not its width."""
    return 0.034 * np.sqrt(weight) + 0.018


def envelope(share, tier):
    """How far from the middle the laws of a tier may stand, at this share of the tier's height"""
    knots = {0: ((0, 1.35), (0.45, 2.25), (0.8, 1.9), (1, 1.1)), 1: ((0, 1.0), (0.35, 2.0), (0.75, 1.9), (1, 1.5)), 2: ((0, 1.6), (0.4, 2.5), (1, 2.35))}[tier]
    return np.interp(share, [k[0] for k in knots], [k[1] for k in knots])


def relax(p, r, ends, pull, want_y, wide, fixed=None, steps=900, seed=1, push=0.10, hold_y=1.0, deep=1.0):
    """The forces. p: places (n,3); r: sizes; ends: (m,2) lower and upper; pull: strength of each link;
    want_y: the height each body is held at; wide: how far out it may go, deep: the share of that it may go to the front and back;
    fixed: (n,4) x, y, z and strength of a place to keep to."""
    n = len(p)
    p, v = p.copy(), np.zeros((n, 3))
    a, b = (ends[:, 0], ends[:, 1]) if len(ends) else (np.zeros(0, int), np.zeros(0, int))
    for s in range(steps):
        heat = (1 - s / steps) ** 1.3
        d = p[:, None] - p[None]
        q = (d ** 2).sum(-1) + 0.01
        far = np.sqrt(q)
        m = (0.12 + 2.2 * r[:, None]) * (0.12 + 2.2 * r[None])
        f = (d * (m / q / far)[..., None]).sum(1) * push
        close = ((r[:, None] + r[None]) * 1.25 + 0.05 - far).clip(0)
        np.fill_diagonal(close, 0)
        f += (d / far[..., None] * close[..., None]).sum(1) * 1.5
        if len(a):
            way = p[b] - p[a]
            long = np.sqrt((way ** 2).sum(1)) + 1e-6
            g = way / long[:, None] * ((long - 0.25 - r[a] - r[b]) * pull)[:, None]
            np.add.at(f, a, g)
            np.add.at(f, b, -g)
        out = np.sqrt(p[:, 0] ** 2 + (p[:, 2] / deep) ** 2) + 1e-6
        over = (out - wide).clip(0)
        for k in (0, 2):
            f[:, k] -= p[:, k] / out * over * 0.7
        f[:, 1] = (want_y - p[:, 1]) * hold_y + f[:, 1] * 0.06
        if fixed is not None:
            f += (fixed[:, :3] - p) * fixed[:, 3:]
        v = (v + f * 0.5) * 0.7
        speed = np.sqrt((v ** 2).sum(1))
        v *= np.minimum(1, (0.3 * heat + 0.006) / (speed + 1e-9))[:, None]
        p += v
    return p


def laws(nodes, links, seed=3, shapes=tuple(SHAPE)):
    """nodes: [(id, tier 0..2, weight)], links: [(below, above)] -> {id: (x, y, z)} for each shape, height of the topmost law"""
    ids = [n[0] for n in nodes]
    at = {x: i for i, x in enumerate(ids)}
    tier = np.array([n[1] for n in nodes])
    r = radius(np.array([n[2] for n in nodes], float))
    below = {x: [] for x in ids}
    for lo, hi in links:
        below[hi].append(lo)
    band = {}                                       # a law of life that stands on laws of mind is drawn up among them, still green

    def lift(x):
        if x not in band:
            band[x] = max([tier[at[x]]] + [lift(p) for p in below[x]])
        return band[x]

    level = {}

    def high(x):
        if x not in level:
            level[x] = 1 + max((high(p) for p in below[x] if lift(p) == lift(x)), default=-1)
        return level[x]

    for x in ids:
        high(x)
    y, top, share = np.zeros(len(ids)), FOOT, np.zeros(len(ids))
    for t in range(3):
        mine = [i for i, x in enumerate(ids) if band[x] == t]
        crowd = np.bincount([level[ids[i]] for i in mine])
        step = STEP * (0.45 + 0.75 * np.sqrt(crowd / crowd.max()))
        floor = np.concatenate([[0], np.cumsum((step[1:] + step[:-1]) / 2)])
        base = top + (0 if t == 0 else 0.95 if t == 1 else 0.62)
        for i in mine:
            y[i] = base + floor[level[ids[i]]]
            share[i] = floor[level[ids[i]]] / max(floor[-1], 1e-6)
        top = base + floor[-1]
    rng = np.random.default_rng(seed)
    small = 1 - np.clip(r / r.max(), 0, 1)
    y = y + rng.normal(0, 0.055, len(ids)) * small  # no floors as in a house
    if "open-step" in at:                           # the neck between matter and life
        y[at["open-step"]] -= 0.42
    ends = np.array([(at[a], at[b]) for a, b in links])
    degree = np.bincount(ends.ravel(), minlength=len(ids))
    pull = 0.30 / np.minimum(degree[ends[:, 0]], degree[ends[:, 1]]).clip(1)
    out = {}
    for shape in shapes:
        s, rng = SHAPE[shape], np.random.default_rng([seed, len(shape)])
        wide = np.array([envelope(share[i], band[x]) for i, x in enumerate(ids)]) * s["laws"]
        turn, far = rng.uniform(0, 2 * math.pi, len(ids)), np.sqrt(rng.uniform(0, 1, len(ids))) * wide
        p = np.stack([far * np.cos(turn), y * s["up"], far * np.sin(turn) * s["deep"]], 1)
        fixed = np.zeros((len(ids), 4))
        big = r > 0.16                              # the heavy ones keep to the middle, the neck stands in it
        fixed[big] = np.stack([np.zeros(big.sum()), y[big] * s["up"], np.zeros(big.sum()), np.full(big.sum(), 0.05)], 1)
        if "open-step" in at:
            fixed[at["open-step"]] = (0, y[at["open-step"]] * s["up"], 0, 1.0)
        p = relax(p, r, ends, pull, y * s["up"], wide, fixed, seed=seed, deep=s["deep"])
        p = upright(p)
        for i in np.argsort([level[x] + 100 * band[x] for x in ids], kind="stable"):
            under = [p[at[x], 1] for x in below[ids[i]]]     # a large neighbour can press a small law down: never below what it stands on
            p[i, 1] = max([p[i, 1]] + [u + 0.05 for u in under])
        p = face(p, r, s["deep"])
        p[:, 0] *= s["side"]
        out[shape] = {x: p[i] for i, x in enumerate(ids)}
    return out, {s: float(max(v[1] for v in out[s].values())) for s in out}, dict(zip(ids, r))


def upright(p, blur=0.55):
    """A tower that leans is set upright: at every height the middle of the bodies around that height comes over the foot."""
    near = np.exp(-((p[:, None, 1] - p[None, :, 1]) / blur) ** 2)
    near /= near.sum(1, keepdims=True)
    q = p.copy()
    for k in (0, 2):
        q[:, k] -= near @ p[:, k]
    return q


def face(p, r, deep=1.0):
    """Turns the whole about the upright so that from the front (the eye at -z) the large ones hide each other least; what is flatter than round may only be
    looked at from its front or its back."""
    big = np.argsort(-r)[:26]
    best, how = None, None
    for k in range(120) if deep == 1.0 else (0, 60):
        c, s = math.cos(k * math.pi / 60), math.sin(k * math.pi / 60)
        x = p[:, 0] * c - p[:, 2] * s
        z = p[:, 0] * s + p[:, 2] * c
        X, Y, Z, R = x[big], p[big, 1], z[big], r[big]
        dx, dy = np.abs(X[:, None] - X[None]), np.abs(Y[:, None] - Y[None])
        near = np.exp(-((dx / 1.1) ** 2 + (dy / 0.16) ** 2)) * np.minimum(R[:, None], R[None])   # names stand beside them: wide, not high
        cost = near.sum() - np.trace(near) + 0.25 * (Z * R).sum() / R.sum()
        if best is None or cost < best:
            best, how = cost, (x, z)
    return np.stack([how[0], p[:, 1], how[1]], 1)


def ray(pair, side):
    """The direction of a want or a fear as seen from its head: wants to the right, fears to the left, the first pair near the
    level of the eyes, the fifth almost straight below. Like the ribs of a fan that hangs from the head."""
    turn = math.radians(RIBS[pair])
    return (1 if side > 0 else -1) * math.cos(turn), -math.sin(turn)


def crown(shape, head, drives, outcomes, causes, seed=1):
    """One player. head: (x, y, z); drives: [(id, pair, side -1|1, size)]; outcomes: [id]; causes: [(id, size, sign, strength 0..3, {drive: share},
    outcome)] -> (open {id: place}, shut {id: place}). From the head outwards: what comes of it, the causes, the wants and fears."""
    s, rng = SHAPE[shape], np.random.default_rng(seed)
    X, Y, Z = head
    opened, shut = {}, {}
    reach, small, flat = s["open"], s["shut"], s["flat"]
    for i, pair, side, size in drives:
        x, y = ray(pair, side)
        z = 0.30 * (-1) ** pair
        shut[i] = (X + x * small, Y + y * small, Z + z * 0.6)
        opened[i] = (X + x * reach * flat, Y + y * reach, Z + z)
    for k, i in enumerate(outcomes):                # an arc under the head
        turn = math.radians(20 + 140 * k / (len(outcomes) - 1))
        opened[i] = (X - 0.98 * math.cos(turn), Y - 0.98 * math.sin(turn), Z - 0.25 * (-1) ** k)
        shut[i] = head
    if causes:
        ids = [c[0] for c in causes]
        r = np.array([c[1] for c in causes])
        place = {d[0]: d[1] for d in drives}
        aim = np.zeros((len(ids), 4))
        for k, (i, size, sign, strong, through, outcome) in enumerate(causes):
            side = 1 if sign >= 0 else -1           # which side a cause stands on is what it does; which rib, what it works through
            x = y = 0.0
            for d, part in through.items():
                a, b = ray(place[d], side)
                x, y = x + a * part, y + b * part
            far = math.hypot(x, y) or 1
            out = reach * (0.52 + 0.105 * strong + rng.uniform(-0.03, 0.03))
            aim[k] = (x / far * out * flat, y / far * out, rng.uniform(-0.75, 0.75), 0.16)
        p = aim[:, :3] + rng.normal(0, 0.10, (len(ids), 3))
        p = relax(p, r, np.zeros((0, 2), int), np.zeros(0), aim[:, 1], np.full(len(ids), 9.0), aim, steps=420, seed=seed, push=0.030, hold_y=0.0)
        for k in range(len(ids)):                   # between the outcomes and the ends of the ribs, never above the eyes
            q = math.hypot(p[k, 0] / flat, p[k, 1]) or 1
            keep = min(max(q, reach * 0.52), reach * 0.93) / q
            p[k, 0], p[k, 1] = p[k, 0] * keep, min(p[k, 1] * keep, 0.05)
        for k, i in enumerate(ids):
            opened[i] = (X + p[k, 0], Y + p[k, 1], Z + p[k, 2])
            shut[i] = head
    return opened, shut
