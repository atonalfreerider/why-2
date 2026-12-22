"""The sculptor's kit for figures3d.py: closed bodies of few flat facets.

A body is built in its own space: x the way it looks (forward), y up, z away from the viewer. Every part is a closed solid
of its own (rings round a spine, a bent shard, a cut stone); parts run into each other. The last step turns the whole body
to its stance, three-quarter to the viewer, and fits it into unit size. Nothing here is taken from a model made elsewhere.
"""
import math

import numpy as np


def V(*p):
    return np.array(p, dtype=float)


def unit(v):
    n = np.linalg.norm(v)
    return v / n if n > 1e-12 else v


def rot_x(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])


def rot_y(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def rot_z(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def stance(yaw=0, pitch=0, roll=0):
    """Turns a body to the viewer: yaw brings its front toward the viewer, pitch its top, roll leans it (degrees)."""
    y, p, r = (math.radians(a) for a in (yaw, pitch, roll))
    # rot_y(y) takes +x to (cos, 0, -sin): toward the viewer. rot_x(-p) takes +y to (0, cos, -sin): toward the viewer.
    return rot_z(r) @ rot_x(-p) @ rot_y(y)


class Part:
    def __init__(self, verts, faces, groups=None, ridges=None):
        self.v = [np.array(p, dtype=float) for p in verts]
        self.f = [tuple(t) for t in faces]
        self.g = list(groups) if groups is not None else list(range(len(self.f)))
        self.r = dict(ridges or {})

    def ridge(self, a, b, w=1.0):
        k = (min(a, b), max(a, b))
        self.r[k] = max(self.r.get(k, 0), w)

    def outward(self):
        """All faces turned so that cross(b - a, c - a) points out of the body."""
        vol = sum(np.dot(self.v[a], np.cross(self.v[b], self.v[c])) for a, b, c in self.f)
        if vol < 0:
            self.f = [(a, c, b) for a, b, c in self.f]
        return self


class Figure:
    def __init__(self, name, yaw=28, pitch=12, roll=0, beats=0.2, order="x", pre=None):
        self.id = name
        self.turn = stance(yaw, pitch, roll) @ (pre if pre is not None else np.eye(3))
        self.beats = beats
        self.order = order
        self.parts = []
        self.eyes = []

    def add(self, part, tone=1.0, bend=None, order=None):
        """bend(p) -> (dx, dy, dz, phase): how far a point swings, and how late in the beat. order(p) -> where on the body's
        circuit of light a facet at p stands (0..1); by default along the figure's own axis."""
        part.outward()
        part.tone = tone
        part.bend = bend
        part.ord = order
        self.parts.append(part)
        return part

    def eye(self, p, r):
        self.eyes.append((V(*p), r))

    def bake(self):
        verts, faces, groups, ridges, tones, orders, bends = [], [], [], [], [], [], []
        axis = {"x": (0, 1), "y": (1, 1), "-y": (1, -1), "r": None}[self.order]
        allp = np.array([p for part in self.parts for p in part.v])
        lo, hi = allp.min(0), allp.max(0)
        g0 = 0
        for part in self.parts:
            base = len(verts)
            verts.extend(part.v)
            for p in part.v:
                bends.append(part.bend(p) if part.bend else (0, 0, 0, 0))
            for (a, b, c), g in zip(part.f, part.g):
                faces.append((a + base, b + base, c + base))
                groups.append(g0 + g)
                tones.append(part.tone)
                mid = (part.v[a] + part.v[b] + part.v[c]) / 3
                if part.ord:
                    o = part.ord(mid)
                elif axis is None:
                    o = np.linalg.norm(mid[:2]) / max(np.linalg.norm((hi - lo)[:2]) * 0.5, 1e-6)
                else:
                    k, s = axis
                    o = (mid[k] - lo[k]) / max(hi[k] - lo[k], 1e-6)
                    o = o if s > 0 else 1 - o
                orders.append(min(max(o, 0), 1))
            for (a, b), w in part.r.items():
                ridges.append((a + base, b + base, w))
            g0 += max(part.g) + 1

        R = self.turn
        pts = np.array(verts) @ R.T
        bnd = np.array([b[:3] for b in bends], dtype=float) @ R.T
        eyes = [(R @ p, r) for p, r in self.eyes]
        lo, hi = pts.min(0), pts.max(0)
        mid = (lo + hi) / 2
        s = 2.0 / max(hi[0] - lo[0], hi[1] - lo[1])
        pts = (pts - mid) * s
        bnd = bnd * s
        eyes = [((p - mid) * s, r * s) for p, r in eyes]

        def n(x):
            return float(round(float(x), 4))

        return {
            "id": self.id,
            "beats": self.beats,
            "v": [n(x) for p in pts for x in p],
            "f": [int(i) for t in faces for i in t],
            "g": [int(g) for g in groups],
            "tone": [int(round(t * 100)) for t in tones],
            "order": [int(round(o * 100)) for o in orders],
            "ridge": [int(x) for a, b, w in ridges for x in (a, b, round(w * 100))],
            "bend": [n(x) for d, b in zip(bnd, bends) for x in (d[0], d[1], d[2], b[3])],
            "eye": [[n(p[0]), n(p[1]), n(p[2]), n(r)] for p, r in eyes],
        }


# ------------------------------------------------------------------ primitives

def loft(path, radii, sides, up=(0, 1, 0), phase=0.0, ridge=(), ridge_w=1.0, rings_lit=(), profile=None, cap0=True, cap1=True):
    """Rings of `sides` corners round a spine. radii: one number or (up, across) for each point of the path; an end of radius 0
    is a point. Corner 0 lies toward `up` (the back of a body), corner sides/2 opposite. ridge: corners whose lines along the
    body are lit; rings_lit: (ring, weight) whose circle is lit."""
    path = [np.array(p, dtype=float) for p in path]
    n = len(path)
    radii = [(r, r) if np.isscalar(r) else tuple(r) for r in radii]
    verts, rings = [], []
    for i, (c, (ry, rz)) in enumerate(zip(path, radii)):
        t = unit(path[min(i + 1, n - 1)] - path[max(i - 1, 0)])
        u = np.array(up, dtype=float)
        u = u - t * np.dot(u, t)
        if np.linalg.norm(u) < 1e-6:
            u = V(1, 0, 0) - t * t[0]
        u = unit(u)
        s = np.cross(t, u)
        if ry == 0 and rz == 0:
            rings.append([len(verts)])
            verts.append(c)
            continue
        ring = []
        for k in range(sides):
            a = 2 * math.pi * (k + phase) / sides
            q = profile[k] if profile else 1.0
            ring.append(len(verts))
            verts.append(c + u * (ry * q * math.cos(a)) + s * (rz * q * math.sin(a)))
        rings.append(ring)

    faces, groups = [], []
    g = 0

    def tri(a, b, c, group):
        faces.append((a, b, c))
        groups.append(group)

    for i in range(n - 1):
        a_, b_ = rings[i], rings[i + 1]
        for k in range(sides):
            k2 = (k + 1) % sides
            if len(a_) == 1:
                tri(a_[0], b_[k2], b_[k], g)
                g += 1
            elif len(b_) == 1:
                tri(a_[k], a_[k2], b_[0], g)
                g += 1
            else:
                a, b, c, d = a_[k], a_[k2], b_[k2], b_[k]
                # the shorter diagonal cuts the four corners as a cutter would
                flat = abs(np.dot(unit(np.cross(verts[b] - verts[a], verts[c] - verts[a])), unit(np.cross(verts[c] - verts[a], verts[d] - verts[a]))))
                if np.linalg.norm(verts[a] - verts[c]) <= np.linalg.norm(verts[b] - verts[d]):
                    tri(a, b, c, g)
                    if flat < 0.94:
                        g += 1
                    tri(a, c, d, g)
                else:
                    tri(a, b, d, g)
                    if flat < 0.94:
                        g += 1
                    tri(b, c, d, g)
                g += 1

    # an end is one flat facet, cut into as few triangles as it takes
    for ring, fwd, shut in ((rings[0], False, cap0), (rings[-1], True, cap1)):
        if len(ring) == 1 or not shut:
            continue
        for k in range(1, sides - 1):
            tri(ring[0], ring[k], ring[k + 1], g) if fwd else tri(ring[0], ring[k + 1], ring[k], g)
        g += 1

    part = Part(verts, faces, groups)
    for i in range(n - 1):
        for k in ridge:
            a = rings[i][0] if len(rings[i]) == 1 else rings[i][k % sides]
            b = rings[i + 1][0] if len(rings[i + 1]) == 1 else rings[i + 1][k % sides]
            part.ridge(a, b, ridge_w)
    for i, w in rings_lit:
        ring = rings[i % n]
        for k in range(len(ring)):
            part.ridge(ring[k], ring[(k + 1) % len(ring)], w)
    part.rings = rings
    return part


def shard(mid, left, right, up, rise=0.05, under=0.3, spine=0.6, rim=0.0):
    """A bent shard (a leaf, a fin, a wing): a midrib from root to tip that stands `rise` above its two edges, and a shallower
    one under it. mid: points from root to tip, ends included; left and right: the edge points beside the inner ones."""
    up = unit(np.array(up, dtype=float))
    mid = [np.array(p, dtype=float) for p in mid]
    n = len(mid)
    assert len(left) == n - 2 and len(right) == n - 2
    rises = [rise] * (n - 2) if np.isscalar(rise) else list(rise)
    verts = [mid[0], mid[-1]]                                   # 0 root, 1 tip
    top, bot, le, ri = [], [], [], []
    for i in range(1, n - 1):
        top.append(len(verts))
        verts.append(mid[i] + up * rises[i - 1])
        bot.append(len(verts))
        verts.append(mid[i] - up * rises[i - 1] * under)
        le.append(len(verts))
        verts.append(np.array(left[i - 1], dtype=float))
        ri.append(len(verts))
        verts.append(np.array(right[i - 1], dtype=float))

    faces, groups = [], []
    g = [0]

    def tri(a, b, c):
        faces.append((a, b, c))
        groups.append(g[0])
        g[0] += 1

    for rib, flip in ((top, False), (bot, True)):
        for side, mirror in ((le, False), (ri, True)):
            f = flip != mirror

            def t(a, b, c):
                tri(a, c, b) if f else tri(a, b, c)

            t(0, side[0], rib[0])
            for i in range(n - 3):
                t(side[i], side[i + 1], rib[i + 1])
                t(side[i], rib[i + 1], rib[i])
            t(side[-1], 1, rib[-1])

    part = Part(verts, faces, groups)
    if spine:
        chain = [0] + top + [1]
        for a, b in zip(chain, chain[1:]):
            part.ridge(a, b, spine)
    if rim:
        for side in (le, ri):
            chain = [0] + side + [1]
            for a, b in zip(chain, chain[1:]):
                part.ridge(a, b, rim)
    return part


def plate(root, tip, width, up, rise=0.04, at=0.45, spine=0.5, under=0.3, bow=0.0, rim=0.0, lean=0.0):
    """The simplest shard: from root to tip, `width` broad at the share `at` of its way."""
    root, tip, up = np.array(root, float), np.array(tip, float), unit(np.array(up, float))
    d = tip - root
    side = unit(np.cross(up, d))
    m = root + d * at + up * bow
    return shard([root, m, tip], [m + side * width * 0.5 + d * lean], [m - side * width * 0.5 + d * lean], up, rise, under, spine, rim)


_PHI = (1 + 5 ** 0.5) / 2


def icosphere(level):
    v = [unit(V(*p)) for p in [(-1, _PHI, 0), (1, _PHI, 0), (-1, -_PHI, 0), (1, -_PHI, 0), (0, -1, _PHI), (0, 1, _PHI), (0, -1, -_PHI), (0, 1, -_PHI),
                               (_PHI, 0, -1), (_PHI, 0, 1), (-_PHI, 0, -1), (-_PHI, 0, 1)]]
    f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2),
         (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    for _ in range(level):
        cache, nf = {}, []

        def mid(a, b):
            k = (min(a, b), max(a, b))
            if k not in cache:
                cache[k] = len(v)
                v.append(unit((v[a] + v[b]) / 2))
            return cache[k]

        for a, b, c in f:
            ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
            nf += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        f = nf
    return v, f


def stone(centre, radii, level=0, jitter=0.0, seed=1, turn=None):
    """A cut stone: a subdivided icosahedron drawn out to three radii, its corners a little in or out."""
    v, f = icosphere(level)
    rnd = np.random.default_rng(seed)
    R = turn if turn is not None else rot_x(0.35) @ rot_y(0.2)
    r = np.array(radii if not np.isscalar(radii) else (radii,) * 3, float)
    out = [np.array(centre, float) + (R @ p) * r * (1 + jitter * (rnd.random() * 2 - 1)) for p in v]
    return Part(out, f)


def prism(points, radii, sides=4, up=(0, 1, 0), phase=0.5, **kw):
    """A tapered limb, horn or feeler along joints."""
    return loft(points, radii, sides, up=up, phase=phase, **kw)
