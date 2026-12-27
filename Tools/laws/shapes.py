#!/usr/bin/env python3
"""The fifteen forms as figures, and the roots they hang from. Writes Assets/Resources/Data/laws/shapes.json.

    python3 Tools/laws/shapes.py

**Every plate of a figure is one law of the book**, in the order of time: red for matter, green for life, blue for mind. So a figure that
is all red (the pull) ruled before there was life, and one without red (the game) came with it. How a plate sits says how well the law was
tested: a law or a rule sits in its place; a model hangs a little loose; a conjecture hovers outside; what fell lies dark on the ground.

What is not a law (a ball, a ceiling, the star of E8) is `body`: a mesh with one hue. Everything is in the figure's own space: about one
unit from the middle, y up. The app only builds meshes from this file; the look comes from its own shader.
"""
import json
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import plan  # noqa: E402

OUT = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data", "laws", "shapes.json")
GOLDEN = math.pi * (3 - math.sqrt(5))
TIERS = ("matter", "life", "mind")

# Five questions that every law answers; the fifteen forms hang on them as side roots.
QUESTIONS = [
    ("stays", "What stays the same?", ["symmetry", "balance"]),
    ("cheapest", "What is the best way?", ["least", "game"]),
    ("likely", "What is likely?", ["disorder", "chance", "information"]),
    ("grows", "What grows?", ["growth", "limit", "selection", "chase"]),
    ("reaches", "What reaches what?", ["pull", "spread", "network", "scaling"]),
]


def laws():
    """For each form the laws that are of it, in the order of time: (id, tier, grade)."""
    out = {f: [] for f in plan.FORMS}
    for era, _, tier, _ in plan.ERAS:
        if era in plan.WAITING:
            continue
        for x in json.load(open(os.path.join(HERE, "eras", era + ".json"), encoding="utf-8"))["laws"]:
            for f in x["forms"]:
                out[f].append((x["id"], tier, x["grade"], x.get("needs") or []))
    return out


def unit(v):
    v = np.asarray(v, float)
    return v / max(np.linalg.norm(v), 1e-12)


def frame(n, along=None):
    """Two directions across n; the first as near to `along` as can be."""
    n = unit(n)
    a = np.array(along if along is not None else (0, 1, 0) if abs(n[1]) < .9 else (1, 0, 0), float)
    u = unit(a - n * (a @ n))
    return u, np.cross(n, u), n


def turn(v, axis, angle):
    a = unit(axis)
    return v * math.cos(angle) + np.cross(a, v) * math.sin(angle) + a * (a @ v) * (1 - math.cos(angle))


class Figure:
    def __init__(self, form, members):
        self.form, self.members, self.plates, self.bodies = form, members, [], []
        self.rng = np.random.default_rng(sum(map(ord, form)))
        self.fallen = 0

    def plate(self, i, at, n, along, half, thick=.32, corners=4):
        """Law number i as a cut stone: a flat outline, raised in the middle on both sides. half = (along, across)."""
        law, tier, grade, _ = self.members[i]
        at, (u, v, n) = np.asarray(at, float), frame(n, along)
        a, b = half
        if grade == "fell":
            # on the ground under the figure, dark, in the order they came
            k = self.fallen
            self.fallen += 1
            at = np.array([-.55 + .42 * k, -1.18, .55])
            u, v, n = frame((.12, 1, .1), (1, 0, .4))
        elif grade == "conjecture":                                                 # a gap one can see between it and its place
            at = at + n * .44 + u * .10
            ax = self.rng.normal(size=3)
            u, v, n = (turn(x, ax, .6) for x in (u, v, n))
        elif grade == "model":
            ax = self.rng.normal(size=3)
            at = at + n * .07
            u, v, n = (turn(x, ax, .36) for x in (u, v, n))
        t = thick * min(a, b)
        if corners == 4:
            rim = [at + u * a, at + v * b, at - u * a, at - v * b] if half[0] != half[1] else [at + u * a + v * b, at - u * a + v * b, at - u * a - v * b, at + u * a - v * b]
        elif corners == 6:                                                          # a plank with cut ends
            rim = [at + u * a, at + u * a * .72 + v * b, at - u * a * .72 + v * b, at - u * a, at - u * a * .72 - v * b, at + u * a * .72 - v * b]
        else:
            rim = [at + u * a * math.cos(2 * math.pi * k / corners) + v * b * math.sin(2 * math.pi * k / corners) for k in range(corners)]
        m = len(rim)
        V = rim + [at + n * t, at - n * t]
        T = [[k, (k + 1) % m, m] for k in range(m)] + [[(k + 1) % m, k, m + 1] for k in range(m)]
        self.plates.append(dict(law=law, tier=TIERS.index(tier), grade=grade, at=at, v=V, t=T))

    def head(self, i, at, n, along, half):
        """The same as an arrow's head: broad behind, pointed in front."""
        self.plate(i, at, n, along, half, .55)
        p = self.plates[-1]
        if p["grade"] != "fell":
            V, c = p["v"], (p["v"][4] + p["v"][5]) / 2
            back = V[2] - c
            V[1], V[3], V[2] = V[1] + back * .55, V[3] + back * .55, V[2] - back * .45

    def body(self, name, hue, V, T, light=1.0, moves=None):
        self.bodies.append(dict(name=name, hue=hue, light=light, moves=moves, v=V, t=T))


def ball(at, r, fine=1):
    """An icosahedron, cut finer."""
    g = (1 + 5 ** .5) / 2
    V = [unit(p) for p in [(-1, g, 0), (1, g, 0), (-1, -g, 0), (1, -g, 0), (0, -1, g), (0, 1, g), (0, -1, -g), (0, 1, -g), (g, 0, -1), (g, 0, 1), (-g, 0, -1), (-g, 0, 1)]]
    T = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
         (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    for _ in range(fine):
        new, seen = [], {}
        for a, b, c in T:
            m = []
            for p, q in ((a, b), (b, c), (c, a)):
                k = (min(p, q), max(p, q))
                if k not in seen:
                    seen[k] = len(V)
                    V.append(unit(V[p] + V[q]))
                m.append(seen[k])
            new += [(a, m[0], m[2]), (b, m[1], m[0]), (c, m[2], m[1]), tuple(m)]
        T = new
    return [np.asarray(at, float) + r * p for p in V], [list(t) for t in T]


def bar(a, b, w):
    """A thin three-sided bar from a to b."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    u, v, _ = frame(b - a)
    ring = [u * math.cos(2 * math.pi * k / 3) * w + v * math.sin(2 * math.pi * k / 3) * w for k in range(3)]
    V = [a + r for r in ring] + [b + r for r in ring]
    return V, [[k, (k + 1) % 3, 3 + (k + 1) % 3] for k in range(3)] + [[k, 3 + (k + 1) % 3, 3 + k] for k in range(3)]


def disc(at, r, m, thick=.06):
    at = np.asarray(at, float)
    ring = [at + (r * math.cos(2 * math.pi * t / m), 0, r * math.sin(2 * math.pi * t / m)) for t in range(m)]
    return ring + [at + (0, thick * .4, 0), at - (0, thick, 0)], [[t, (t + 1) % m, m] for t in range(m)] + [[(t + 1) % m, t, m + 1] for t in range(m)]


def cone(foot, top, r, m):
    foot = np.asarray(foot, float)
    ring = [foot + (r * math.cos(2 * math.pi * t / m), 0, r * math.sin(2 * math.pi * t / m)) for t in range(m)]
    return ring + [np.asarray(top, float), foot], [[t, (t + 1) % m, m] for t in range(m)] + [[(t + 1) % m, t, m + 1] for t in range(m)]


def join(parts):
    V, T = [], []
    for v, t in parts:
        T += [[i + len(V) for i in x] for x in t]
        V += list(v)
    return V, T


def slab(height, half, m, thick):
    """A closed piece of ground: height(x, z) over a square, so thick."""
    g = [-half + 2 * half * k / m for k in range(m + 1)]
    V = [np.array([x, height(x, z) - d, z]) for d in (0, thick) for z in g for x in g]
    at = lambda i, j, low: low * (m + 1) ** 2 + j * (m + 1) + i
    T = []
    for j in range(m):
        for i in range(m):
            for low in (0, 1):
                a, b, c, d = at(i, j, low), at(i + 1, j, low), at(i + 1, j + 1, low), at(i, j + 1, low)
                T += [[a, b, c], [a, c, d]] if low == 0 else [[a, c, b], [a, d, c]]
    for k in range(m):
        for a, b in ((at(k, 0, 0), at(k + 1, 0, 0)), (at(m, k, 0), at(m, k + 1, 0)), (at(k + 1, m, 0), at(k, m, 0)), (at(0, k + 1, 0), at(0, k, 0))):
            T += [[a, b, b + (m + 1) ** 2], [a, b + (m + 1) ** 2, a + (m + 1) ** 2]]
    return V, T


def band(r, wide, thick, m, z=0.0, flat=True):
    """A closed flat ring: lying in the ground plane (flat) or standing before the eye."""
    V, T = [], []
    for k in range(m):
        a = 2 * math.pi * k / m
        for rr, h in ((r - wide / 2, 0), (r + wide / 2, 0), (r, thick)):
            c, s = rr * math.cos(a), rr * math.sin(a)
            V.append(np.array([c, h + z, s]) if flat else np.array([c, s, h + z]))
    for k in range(m):
        i, j = 3 * k, 3 * ((k + 1) % m)
        for p, q in ((0, 1), (1, 2), (2, 0)):
            T += [[i + p, j + p, j + q], [i + p, j + q, i + q]]
    return V, T


def e8_star():
    """The 240 roots of E8, seen along the plane in which they show 30-fold: eight rings of thirty (Coxeter plane)."""
    R = []
    for i in range(8):
        for j in range(i + 1, 8):
            for a in (1, -1):
                for b in (1, -1):
                    r = np.zeros(8)
                    r[i], r[j] = a, b
                    R.append(r)
    for k in range(256):
        s = np.array([1 if k >> i & 1 else -1 for i in range(8)]) / 2
        if (s < 0).sum() % 2 == 0:
            R.append(s)
    R = np.array(R)
    S = np.array([[1, -1, 0, 0, 0, 0, 0, 0], [0, 1, -1, 0, 0, 0, 0, 0], [0, 0, 1, -1, 0, 0, 0, 0], [0, 0, 0, 1, -1, 0, 0, 0], [0, 0, 0, 0, 1, -1, 0, 0], [0, 0, 0, 0, 0, 1, 1, 0],
                  [-.5] * 8, [0, 0, 0, 0, 0, 1, -1, 0]], float)
    C = np.eye(8)
    for s in S:
        C = C @ (np.eye(8) - 2 * np.outer(s, s) / (s @ s))
    w, U = np.linalg.eig(C)
    k = int(np.argmin(np.abs(w - np.exp(2j * math.pi / 30))))
    p, q = U[:, k].real, U[:, k].imag
    p = p / np.linalg.norm(p)
    q = q - p * (p @ q)
    q = q / np.linalg.norm(q)
    P = np.stack([R @ p, R @ q], -1)
    radii = np.hypot(P[:, 0], P[:, 1])
    assert len(R) == 240 and len(set(np.round(radii, 6))) == 8, "the star is wrong"
    return P / radii.max()


# ------------------------------------------------------------------------------------------------ the fifteen figures

def symmetry(f, n):
    star, V, T = e8_star(), [], []
    rings = sorted(set(np.round(np.hypot(*star.T), 5)))
    for x, y in star:
        r = math.hypot(x, y)
        d, s = np.array([x, y]) / r, np.array([-y, x]) / r
        long, wide, k = .030 + .040 * r, .012 + .024 * r, rings.index(round(r, 5))
        z = .10 * (1 - r) - .012 * (k % 2)
        c = np.array([x, y]) * .66
        quad = [c + d * long, c + s * wide, c - d * long * .7, c - s * wide]
        b = len(V)
        V += [np.array([*q, z]) for q in quad] + [np.array([*c, z + .030]), np.array([*c, z - .030])]
        T += [[b, b + 1, b + 4], [b + 1, b + 2, b + 4], [b + 2, b + 3, b + 4], [b + 3, b, b + 4], [b + 1, b, b + 5], [b + 2, b + 1, b + 5], [b + 3, b + 2, b + 5], [b, b + 3, b + 5]]
    f.body("star", "matter", V, T, light=1.1, moves="turn30")
    for i in range(n):
        a = math.pi / 2 - 2 * math.pi * i / n
        d = np.array([math.cos(a), math.sin(a), 0])
        f.plate(i, d * .90, (0, 0, 1), d, (.105, min(.95 * math.pi / n * .9, .10)), .5)


def balance(f, n):
    for i in range(n):
        r, a = math.sqrt((i + .6) / n) * .98, i * GOLDEN
        p = np.array([r * math.cos(a), .95 * r * r - .55, r * math.sin(a)])
        h = .82 / math.sqrt(n)
        f.plate(i, p, (-1.9 * r * math.cos(a), 1, -1.9 * r * math.sin(a)), (math.cos(a), 1.9 * r, math.sin(a)), (h, h), .22)
    f.body("ball", "steel", *ball((0, -.32, 0), .15), light=1.3, moves="swing")


def least(f, n):
    def way(depth, m):
        a = np.linspace(-1, 1, m + 1)
        c = 1.0 / max(depth, .05)
        y = np.cosh(a * 1.35) / math.cosh(1.35)
        return np.stack([a * .95, .55 - (1 - y) / (1 - 1 / math.cosh(1.35)) * depth, np.zeros(m + 1)], -1), c
    w, _ = way(.80, n)
    for i in range(n):
        p, q = w[i], w[i + 1]
        f.plate(i, (p + q) / 2, (0, .25, 1), q - p, (np.linalg.norm(q - p) * .47, .115), .45, corners=6)
    for k, (depth, z) in enumerate(((.12, -.10), (1.45, -.10))):
        w, _ = way(depth, 11)
        parts = []
        for p, q in zip(w[:-1], w[1:]):
            c, d = (p + q) / 2 + (0, 0, z), (q - p) * .30
            s = np.array([0, .035, 0])
            parts.append(([c + d, c + s, c - d, c - s, c + (0, 0, .02), c - (0, 0, .02)], [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [1, 0, 5], [2, 1, 5], [3, 2, 5], [0, 3, 5]]))
        f.body("other way", "dark", *join(parts), light=.8)
    f.body("posts", "steel", *join([ball((x * .98, .57, 0), .085, 0) for x in (-1, 1)]), light=1.1)


def game(f, n):
    k = math.ceil(math.sqrt(n))
    cells = sorted(((i - (k - 1) / 2, j - (k - 1) / 2) for i in range(k) for j in range(k)), key=lambda c: (max(abs(c[0]), abs(c[1])), math.atan2(c[1], c[0])))[:n]
    s = 1.52 / k
    for i, (a, b) in enumerate(cells):
        x, z = a * s, b * s
        f.plate(i, (x, .85 * (x * x - z * z) + .06, z), (-1.7 * x, 1, 1.7 * z), (1, 1.7 * x, 0), (s * .45 * math.sqrt(1 + (1.2 * x) ** 2), s * .45 * math.sqrt(1 + (1.2 * z) ** 2)), .22)
    f.body("ground", "dark", *slab(lambda x, z: .85 * (x * x - z * z), .76, 6, .05), light=.75)
    f.body("both", "steel", *join([ball((-.085, .23, 0), .085, 0), ball((.085, .23, 0), .085, 0)]), light=1.4)


def disorder(f, n):
    floors, left = [], n
    while left > 0:
        c = max(1, math.ceil(left / 2)) if left > 1 else 1
        floors.append(c)
        left -= c
    H = 1.55 / max(len(floors), 1)
    i = 0
    for k, c in enumerate(floors):
        y, r = -.80 + k * H, 0 if c == 1 else .88 * math.sqrt(c / floors[0])
        for j in range(c):
            a = 2 * math.pi * j / c + .4 * k
            p = np.array([r * math.cos(a), y, r * math.sin(a)])
            f.plate(i, p, (.25 * math.cos(a), 1, .25 * math.sin(a)), (-math.sin(a), 0, math.cos(a)), (.17, .17), .50)
            i += 1
        f.body("floor", "dark", *disc((0, y - .11, 0), (r + .22) * 1.02, 18), light=.7)


def chance(f, n):
    rows = 1
    while rows * (rows + 1) // 2 < n:
        rows += 1
    h, i = 1.80 / rows, 0
    for r in range(rows):
        for j in range(r + 1):
            if i >= n:
                break
            loose = r / rows
            wob = f.rng.normal(size=3) * .04 * loose
            f.plate(i, np.array([(j - r / 2) * h * 1.12, .88 - r * h, 0]) + wob, (f.rng.normal() * .5 * loose, f.rng.normal() * .5 * loose, 1), (0, 1, 0), (h * .50, h * .50), .55, corners=3)
            i += 1
    p, way = 0, []
    for r in range(rows + 1):
        way.append(np.array([(p - r / 2) * h * 1.12, .88 + h * .52 - r * h, .15]))
        p += (1, 1, 0, 1, 1, 1, 0, 0, 1, 1, 0, 1, 0, 1)[r % 14]
    f.body("one way down", "steel", *join([bar(a, b, .020) for a, b in zip(way[:-1], way[1:])] + [ball(way[-1], .075, 0)]), light=1.4)


def information(f, n):
    f.body("inside", "dark", *ball((0, 0, 0), .66, 1), light=.6)
    for i in range(n):
        y = 1 - 2 * (i + .5) / n
        a, r = i * GOLDEN, math.sqrt(1 - y * y)
        d = np.array([r * math.cos(a), y, r * math.sin(a)])
        out = sum(map(ord, f.members[i][0])) % 2                       # a yes stands far out, a no lies close to the ball
        h = .66 * math.sqrt(4 * math.pi / n) * (.42 if out else .36)
        f.plate(i, d * (.96 if out else .70), d, None, (h, h), .42 if out else .14)


def growth(f, n):
    def go(i, p, d, length, side, wide):
        if i >= n:
            return
        q = p + d * length
        f.plate(i, (p + q) / 2, side, d, (length * .49, wide), .75, corners=6)
        for k in (0, 1):
            e = unit(turn(d, side, wide_of[min(gen(i), 5)] * (1 if k else -1)))
            go(2 * i + 1 + k, q, e, length * .80, unit(turn(side, d, .62)), wide * .84)
    gen = lambda i: int(math.log2(i + 1))
    wide_of = [.62, .48, .42, .36, .32, .30]
    go(0, np.array([0, -1.02, 0]), np.array([0, 1.0, 0]), .60, np.array([0, 0, 1.0]), .075)
    order = [m[0] for m in f.members]
    f.plates.sort(key=lambda x: order.index(x["law"]))                 # breadth first: the oldest laws are the trunk


def limit(f, n):
    t = np.linspace(-1, 1, n + 1)
    P = np.stack([t * .98, 1.30 / (1 + np.exp(-4.6 * t)) - .78, np.zeros(n + 1)], -1)
    for i in range(n):
        p, q = P[i], P[i + 1]
        d = q - p
        f.plate(i, (p + q) / 2, (-d[1], d[0], .55 * np.linalg.norm(d)), (0, 0, 1), (.30, np.linalg.norm(d) * .46), .30)
    V = [np.array(p, float) for p in ((-1.02, .66, -.36), (1.02, .66, -.36), (1.02, .66, .36), (-1.02, .66, .36), (-.98, .76, -.30), (.98, .76, -.30), (.98, .76, .30), (-.98, .76, .30))]
    f.body("ceiling", "steel", V, [[0, 1, 2], [0, 2, 3], [4, 6, 5], [4, 7, 6], [0, 5, 1], [0, 4, 5], [1, 6, 2], [1, 5, 6], [2, 7, 3], [2, 6, 7], [3, 4, 0], [3, 7, 4]], light=.8)


def selection(f, n):
    for i in range(n):                                                  # a stair that winds up a hill, one small step at a time
        s = i / max(n - 1, 1)
        r, a = .86 * (1 - s) ** .8 + .07, -.4 + 2 * math.pi * 2.35 * s ** .92
        at = (r * math.cos(a), -.86 + 1.62 * s, r * math.sin(a))
        f.plate(i, at, (0, 1, 0), (math.cos(a), 0, math.sin(a)), (.085 + .16 * r, .10 + .16 * r), .55)
    f.body("hill", "dark", *cone((0, -1.0, 0), (0, .74, 0), .80, 9), light=.7)
    f.body("top", "steel", *ball((0, 1.0, 0), .09, 0), light=1.5)


def chase(f, n):
    """Two packs on one ring of ground: large heads that run after small ones, clockwise."""
    packs = [[i for i in range(n) if i % 2 == k] for k in (0, 1)]                      # hunters, hunted
    for k, pack in enumerate(packs):
        for j, i in enumerate(pack):                                                    # in two files, the second half a length behind
            deg = (215, 62)[k] - j * (21, 17)[k]
            a, r = math.radians(deg), .78 + (.13, .10)[k] * (1 if j % 2 else -1)
            out, ahead = np.array([math.cos(a), math.sin(a), 0]), np.array([math.sin(a), -math.cos(a), 0])
            f.head(i, out * r + (0, 0, .10), (0, 0, 1), ahead, ((.27, .17), (.16, .095))[k])
    f.body("ground", "dark", *band(.78, .09, .04, 36, -.12, flat=False), light=1.2)


def pull(f, n):
    rings, i = [round(n * .41), round(n * .32)], 0
    rings.append(n - sum(rings))
    for (r, c) in zip((.90, .54, .285), rings):
        for j in range(c):
            a = 2 * math.pi * (j + r) / c
            y, g = .66 - .30 / r, .30 / (r * r)
            along, h = r * math.pi / c * .86, .165 * math.sqrt(1 + min(g, 1.6) ** 2) * (.55 + .5 * r)
            f.plate(i, (r * math.cos(a), y, r * math.sin(a)), (-g * math.cos(a), 1, -g * math.sin(a)), (-math.sin(a), 0, math.cos(a)), (along, h), .30)
            i += 1
    f.body("weight", "matter", *ball((0, -.84, 0), .22), light=1.2)


def spread(f, n):
    """Thick in the middle, thin outside: heads that point outward, ring upon ring from one drop, as ripples do."""
    rings, i = [max(1, round(n * .24)), round(n * .33)], 0
    rings.append(n - sum(rings))
    radii = (.34, .66, 1.0)
    for k, (c, r) in enumerate(zip(rings, radii)):
        y = (.04, -.02, -.08)[k]
        for j in range(c):
            a = 2 * math.pi * (j + .35 * k) / c + .2
            d = np.array([math.cos(a), 0, math.sin(a)])
            f.head(i, d * r + (0, y + .07, 0), (d[0] * .2, 1, d[2] * .2), d, ((.155, .125, .11)[k], (.115, .095, .085)[k]))
            i += 1
        f.body("ripple", "dark", *band(r, .11, (.09, .065, .045)[k], 30, y - .05), light=1.25 - .2 * k)
    f.body("drop", "steel", *ball((0, .08, 0), .15, 1), light=1.5)


def network(f, n):
    ids = [m[0] for m in f.members]
    links = {tuple(sorted((i, ids.index(o)))) for i, m in enumerate(f.members) for o in m[3] if o in ids}
    P = []
    for i in range(n):
        y, a = 1 - 2 * (i + .5) / n, i * GOLDEN
        r = math.sqrt(1 - y * y)
        P.append(np.array([r * math.cos(a), y, r * math.sin(a)]) * (.86 if i % 3 else .55))
    mid = ids.index("choke-point") if "choke-point" in ids else 0        # who stands between the others
    P[mid] = np.zeros(3)
    for i in range(n):
        near = sorted((j for j in range(n) if j != i), key=lambda j: np.linalg.norm(P[i] - P[j]))
        links |= {tuple(sorted((i, j))) for j in near[:2]}
        if i != mid and i % 2 == 0:
            links.add(tuple(sorted((i, mid))))
    f.body("links", "steel", *join([bar(P[a], P[b], .013) for a, b in sorted(links)]), light=.9)
    for i in range(n):
        h = .20 if i == mid else .125
        f.plate(i, P[i], (.2, .3, 1), None, (h, h), .9)


def scaling(f, n):
    top, turns = .80, 2.6
    for i in range(n):
        s = i / max(n - 1, 1)
        a = 2 * math.pi * turns * s + .6
        r = top * math.exp(-2.55 * (1 - s))
        h = r * .245 * (1.0 if n > 30 else 1.3)
        f.plate(i, (r * math.cos(a), r * math.sin(a), .55 * (1 - s) ** 1.4 - .15), (.15 * math.cos(a), .15 * math.sin(a), 1), (math.cos(a), math.sin(a), 0), (h, h), 1.0)


# ------------------------------------------------------------------------------------------------ the roots

# The fifteen figures hang in a fan under the Big Bang (0, 0, 0), x to the right, y up, z to the viewer: outside, inside, outside, inside, so that the limb of an
# outer one passes between two inner ones and never through a figure.
FAN = ["symmetry", "balance", "least", "game", "disorder", "information", "chance", "limit", "growth", "chase", "selection", "spread", "pull", "network", "scaling"]


def place(form):
    """(x, y, z, size)"""
    k = FAN.index(form)
    a = math.radians(-84 + 12.0 * k)
    if k % 2 == 0:
        return 6.35 * math.sin(a), -4.95 * math.cos(a) - .55, .0, .82
    return 3.72 * math.sin(a), -2.75 * math.cos(a) - .52, .75, .60 * (1.3 if form == "chase" else 1)   # the chase is small for what it shows


def roots(have):
    """Five main roots, each forking into its side roots. A limb is a line of points with a thickness; its shares are the laws that hang on it."""
    out = []

    def line(a, b, m, sag, seed):
        pts = []
        for k in range(m + 1):
            s = k / m
            w = math.sin(math.pi * s)
            pts.append(a + (b - a) * s + np.array([.07 * math.sin(7 * s + seed), -sag, .10 * math.cos(5 * s + seed)]) * w)
        return pts

    for q, (qid, text, forms) in enumerate(QUESTIONS):
        spots = np.array([place(f)[:2] for f in forms], float)
        a = np.mean([math.atan2(x, -y) for x, y in spots])
        fork = np.array([1.70 * math.sin(a), -1.32 * math.cos(a) - .22, -.25])
        out.append(dict(id=qid, text=text, share=[sum(have[f][t] for f in forms) for t in range(3)], points=line(np.zeros(3), fork, 4, -.05, q), thick=[.17, .105]))
        for n, f in enumerate(forms):
            x, y, z, size = place(f)
            tip = np.array([x, y, z])
            tip = tip - unit(tip - fork) * size * (1.02 if f in ("symmetry", "scaling", "information") else .86)
            out.append(dict(id=f, of=qid, text="", share=have[f], points=line(fork, tip, 5, .04, q + 2 * n), thick=[.085, .034]))
    return out


def others():
    """Universes that could have been: how their size would have gone (a over a today), each a line that leaves the Big Bang on the far side of ours.
    da/dt = H0 sqrt(m/a + k + L a^(-1 - 3w)), worked out in steps; the one that falls back runs home the way it came. In the last one the dark energy grows
    as space does (w = -1.5): it pulls everything apart in a finite time, the "big rip" (Caldwell, Kamionkowski and Weinberg 2003)."""
    out = []
    for name, m, L, w in (("falls back together", 3.2, 0.0, -1), ("only just escapes", 1.0, 0.0, -1), ("empty, runs on for ever", .02, 0.0, -1), ("torn apart by its own space", .3, .7, -1.5)):
        k = 1 - m - L
        a, t, pts, way = 1e-3, 0.0, [], 1
        while t < 3.2 and 0 < a < 3.2 and len(pts) < 4000:
            v = m / a + k + L * a ** (-1 - 3 * w)
            if v <= 1e-4 and way > 0:
                way = -1
            a += way * math.sqrt(max(v, 1e-4)) * .002
            t += .002
            pts.append((t, a))
        flat = np.array([(1.55 * t, .62 * a) for t, a in pts])
        run = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(flat, axis=0).T))])  # 26 points at the same distance from each other along the line
        pick = [pts[int(np.searchsorted(run, d))] for d in np.linspace(0, run[-1], 26)]
        out.append(dict(name=name, points=[[round(.25 + 1.55 * t, 3), round(.05 + .62 * a, 3), round(-.35 - .30 * len(out), 3)] for t, a in pick]))
    return out


FIGURES = dict(symmetry=symmetry, least=least, disorder=disorder, growth=growth, limit=limit, spread=spread, pull=pull, scaling=scaling, chase=chase, selection=selection, game=game,
               network=network, balance=balance, information=information, chance=chance)


def build():
    book, forms = laws(), []
    have = {f: [sum(t == k for _, t, _, _ in book[f]) for k in TIERS] for f in plan.FORMS}
    for f, (name, line, says) in plan.FORMS.items():
        fig = Figure(f, book[f])
        FIGURES[f](fig, len(book[f]))
        if f == "game":                                                 # turned so that both its ways show, the one that rises and the one that falls
            c, s = math.cos(math.radians(24)), math.sin(math.radians(24))
            spin = lambda V: [np.array([p[0] * c - p[2] * s, p[1], p[0] * s + p[2] * c]) for p in V]
            for p in fig.plates:
                p["at"], p["v"] = spin([p["at"]])[0], spin(p["v"])
            for b in fig.bodies:
                b["v"] = spin(b["v"])
        assert len(fig.plates) == len(book[f]), f"{f}: {len(fig.plates)} plates for {len(book[f])} laws"
        r = lambda V: [[round(float(c), 4) for c in p] for p in V]
        q = next(i for i, x in enumerate(QUESTIONS) if f in x[2])
        forms.append(dict(id=f, name=name, line=line, says=says, question=q, at=[round(c, 3) for c in place(f)[:3]], size=place(f)[3], share=have[f],
                          plates=[dict(law=p["law"], tier=p["tier"], grade=p["grade"], at=r([p["at"]])[0], v=r(p["v"]), t=p["t"]) for p in fig.plates],
                          bodies=[dict(name=b["name"], hue=b["hue"], light=b["light"], moves=b["moves"] or "", v=r(b["v"]), t=b["t"]) for b in fig.bodies]))
    limbs = [dict(id=x["id"], of=x.get("of", ""), text=x.get("text", ""), share=x["share"], thick=x["thick"], points=[[round(float(c), 3) for c in p] for p in x["points"]]) for x in roots(have)]
    return dict(note="Made by Tools/laws/shapes.py from the book of laws; do not edit. One plate is one law.", questions=[dict(id=i, text=t, forms=f) for i, t, f in QUESTIONS], forms=forms, roots=limbs, others=others(),
                cone=dict(heights=[.66, .92, 1.19, 1.46], counts=[9, 11, 12, 13]))


if __name__ == "__main__":
    d = build()
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    json.dump(d, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    print(sum(len(f["plates"]) for f in d["forms"]), "plates,", sum(len(p["t"]) for f in d["forms"] for p in f["plates"]) + sum(len(b["t"]) for f in d["forms"] for b in f["bodies"]), "triangles,",
          round(os.path.getsize(OUT) / 1e6, 2), "MB")
