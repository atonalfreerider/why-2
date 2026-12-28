#!/usr/bin/env python3
"""Heads: people as actors, cut from as few planes as a sculptor lays down first (Assets/Resources/Data/frontier/heads.json).

Since 27 December 2026 people have no bodies here: a face, and a mind that is seen through a vault of glass. One half of one head is written down
below as named points; the other half is its mirror; everybody else is the same net with its points moved: a woman, a child, somebody old, and the
row of our forebears, whose vaults have the volume that Data/peoples.json gives. Nobody's portrait: no head is made after a living person.

  python3 Tools/frontier/heads.py            writes the file and says what it checked
  python3 Tools/frontier/heads.py --check    only checks that the file is what this program would write

The file, metres, x to their left (a face looks along +z, y is up; Unity's axes), the origin on the axis of the neck under the chin:

  heads[]: id, litres (of the brain), points [[x, y, z]...], mind {at, half} (the ellipsoid the stone of the mind fills),
           (a little less than the brain's volume where the vault is too tight for it: LAID),
           marks {brow, nape, chin, crown, neck, eyeL, eyeR} (places other things hold on to)
  facets [[a, b, c]...]  the same for every head, turned so that Unity's front face looks outward
  kinds  [..]            for each facet: 0 face, 1 glass (the vault over the mind), 2 eye, 3 neck, 4 ear
  hard   [[a, b]...]     sides that are always drawn, for they make the face: brow, nose, cheek, jaw, lids, mouth, hairline
"""
import json
import math
import os
import sys

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FILE = os.path.join(ROOT, 'Assets', 'Resources', 'Data', 'frontier', 'heads.json')
PEOPLES = os.path.join(ROOT, 'Assets', 'Resources', 'Data', 'peoples.json')

FACE, GLASS, EYE, NECK, EAR = 0, 1, 2, 3, 4
KIND = {'f': FACE, 'v': GLASS, 'e': EYE, 'n': NECK, 'a': EAR}
LITRES = 1.35  # of the head that is written down

# centimetres: x to the side, y up from under the chin, z ahead of the ear. m, b: on the middle line (m in front, b behind).
POINTS = {
    'm0': (0, 22.4, -.5), 'm1': (0, 21.3, 4.2), 'm2': (0, 18.7, 7.6), 'm3': (0, 15.9, 9.0), 'm4': (0, 13.1, 9.6), 'm5': (0, 11.7, 8.8), 'm6': (0, 9.9, 10.2),
    'm7': (0, 8.35, 11.45), 'm8': (0, 7.45, 10.95), 'm9': (0, 6.9, 10.0), 'm10': (0, 5.75, 10.45), 'm11': (0, 4.95, 9.8), 'm12': (0, 4.1, 10.15), 'm13': (0, 3.1, 9.15),
    'm14': (0, 1.6, 9.7), 'm15': (0, .2, 8.7), 'm16': (0, .2, 5.0), 'm17': (0, -1.3, 3.0), 'm18': (0, -7.0, 3.4),
    'b1': (0, 21.2, -5.2), 'b2': (0, 17.7, -8.9), 'b3': (0, 13.4, -10.0), 'b4': (0, 9.4, -9.2), 'b5': (0, 6.0, -7.1), 'b6': (0, 2.0, -6.1), 'b7': (0, -7.0, -6.6),
    'f1': (2.7, 18.4, 7.1), 'f2': (5.1, 17.5, 4.9), 'f3': (3.1, 15.6, 8.4), 'f4': (5.7, 14.6, 5.8), 'br1': (1.5, 12.8, 9.3), 'br2': (3.4, 13.3, 8.9), 'br3': (5.5, 12.5, 6.6),
    'e1': (1.5, 10.95, 7.75), 'e2': (3.05, 12.0, 8.3), 'e3': (4.85, 11.1, 6.6), 'e4': (3.2, 10.4, 7.95), 'e0': (3.05, 11.2, 8.75),
    'n1': (.75, 11.5, 8.35), 'n2': (.85, 9.9, 9.55), 'n3': (1.45, 8.5, 9.7), 'n4': (1.85, 7.6, 9.2), 'n5': (1.0, 7.25, 10.15), 'n6': (1.0, 8.35, 10.75),
    'c1': (2.05, 9.4, 8.3), 'c2': (3.8, 9.0, 8.0), 'c3': (6.0, 9.6, 5.3), 'c4': (6.9, 9.9, 2.2), 'c5': (4.7, 6.4, 6.1), 'c6': (2.6, 6.6, 8.7),
    'l1': (.7, 5.95, 10.25), 'l2': (1.7, 5.4, 9.5), 'l3': (2.5, 4.95, 8.45), 'l4': (1.35, 4.1, 9.65), 'l5': (2.45, 3.6, 8.35),
    'ch1': (1.4, 2.95, 8.95), 'ch2': (1.75, 1.5, 9.1), 'ch3': (1.6, .25, 7.9), 'j1': (3.7, 1.9, 7.2), 'j2': (5.0, 2.8, 3.8), 'j3': (5.7, 4.4, .3), 'j4': (6.7, 8.0, .4), 'u1': (2.8, .7, 4.6),
    's1': (6.7, 13.2, 3.4), 's2': (7.3, 14.1, -.6), 's3': (7.4, 17.2, -2.0), 's4': (5.6, 20.1, -1.6), 's5': (3.4, 21.0, 2.6), 's6': (6.3, 17.6, 2.0), 's7': (6.9, 10.4, -3.8),
    's8': (6.2, 14.3, -6.5), 's9': (5.2, 18.0, -6.4), 's10': (3.2, 20.9, -4.2), 's11': (4.4, 10.2, -8.0), 's12': (5.2, 6.0, -4.6),
    'k1': (3.4, -1.0, 1.9), 'k2': (5.2, .6, -1.8), 'k3': (4.1, 1.6, -5.0), 'k4': (3.5, -7.0, 2.2), 'k5': (5.9, -7.0, -1.6), 'k6': (3.9, -7.0, -5.5),
    'a1': (7.0, 11.6, .1), 'a2': (8.5, 12.3, -2.2), 'a3': (8.2, 9.6, -2.3), 'a4': (6.8, 7.6, -.3), 'a5': (7.3, 10.0, -.6)}

# planes: what they are, then their corners
PLANES = """
v m0 m1 s5|v m0 s5 s4|v m0 s4 s10|v m0 s10 b1|v m1 m2 f1 s5|v s5 f1 f2 s6|v s5 s6 s4|v s6 s3 s4|v s4 s3 s9|v s4 s9 s10|v b1 s10 s9 b2|v b2 s9 s8 b3|v s3 s8 s9|v s3 s2 s8|v s6 s1 s2 s3|v f2 f4 s1 s6
v s2 s7 s8|v b3 s8 s11 b4|v s8 s7 s11|v m2 m3 f3 f1|v f1 f3 f4 f2
f m3 m4 br1 f3|f f3 br1 br2|f f3 br2 br3 f4|f f4 br3 s1
f m4 m5 n1 br1|f br1 n1 e1|f br1 e1 e2 br2|f br2 e2 e3 br3|e e1 e0 e2|e e2 e0 e3|e e3 e0 e4|e e4 e0 e1
f m5 m6 n2 n1|f m6 m7 n6 n2|f m7 m8 n5 n6|f m8 m9 n5|f n1 n2 e1|f e1 n2 n3 c1|f n2 n6 n3|f n6 n5 n4 n3|f n5 m9 n4
f e1 c1 e4|f e4 c1 c2|f e4 c2 e3|f e3 c2 c3|f br3 e3 c3|f br3 c3 s1|f s1 c3 c4|f s1 c4 s2|f c1 n3 n4 c6|f c1 c6 c2|f c2 c6 c5|f c2 c5 c3|f c3 c5 c4
f m9 m10 l1|f m9 l1 l2 n4|f n4 l2 l3 c6|f m10 m11 l1|f l1 m11 l2|f l2 m11 l3|f m11 m12 l4|f m11 l4 l3|f m12 m13 ch1 l4|f l4 ch1 l5 l3
f m13 m14 ch2 ch1|f ch1 ch2 j1 l5|f m14 m15 ch3 ch2|f ch2 ch3 j1|f c6 l3 c5|f l3 l5 c5|f l5 j1 c5|f c5 j1 j2|f c5 j2 j3|f c5 j3 j4|f c4 c5 j4
f m15 m16 u1 ch3|f ch3 u1 j1|f j1 u1 j2|n m16 m17 k1 u1|n u1 k1 j2|n j2 k1 j3|n j3 k1 k2
n m17 m18 k4 k1|n k1 k4 k5 k2|n k2 k5 k6 k3|n k3 k6 b7 b6|f c4 j4 s7 s2|n s7 s12 s11|n s11 s12 b5 b4|n s12 k3 b6 b5|n j4 j3 s12 s7|n j3 k2 s12|n s12 k2 k3
a a1 a2 a5|a a5 a2 a3|a a5 a3 a4
"""
HARD = 'm4 br1|br1 br2|br2 br3|m5 m6|m6 m7|c2 c3|c3 c4|j1 j2|j2 j3|m14 ch2|ch2 j1|e1 e2|e2 e3|m11 l3|br3 s1|m2 f1|f1 f2|f2 s6'

# the forebears, by the id of Data/peoples.json: how far the mouth stands out, the ridge over the eyes, how flat the forehead lies back, how
# much of a nose there is (0 to 1; 1.25: more than ours). Read off the skulls as they are usually drawn, by eye: a sculptor's judgment, not a measurement.
SKULLS = {
    'sahelanthropus': (.90, .85, .95, .05), 'orrorin': (.90, .55, .95, .05), 'ardipithecus': (.85, .40, .95, .06), 'afarensis': (.80, .40, .95, .08), 'africanus': (.72, .35, .90, .10),
    'habilis': (.58, .42, .80, .30), 'erectus': (.42, .90, .55, .65), 'heidelbergensis': (.36, .90, .42, 1.0), 'neanderthal': (.30, .80, .35, 1.25), 'floresiensis': (.45, .55, .70, .55),
    'sapiens': (0, 0, 0, 1)}


def woman(P):
    """Narrower jaw and neck, a smoother and rounder brow, a smaller nose, fuller lips, larger eyes, the whole a little smaller."""
    out = {}
    for k, p in P.items():
        q = p.copy()
        if p[1] < 6.5:
            q[0] *= .90 - .02 * max(0, 3 - p[1]) / 3
        if k[0] == 'k' or k in ('m17', 'm18', 'b6', 'b7'):
            q[0], q[2] = q[0] * .84, q[2] * .90
        if k in ('br1', 'br2', 'br3', 'm4'):
            q += [0, .25, -.10 if k == 'br3' else -.35]
        if k in ('m2', 'm3', 'f1', 'f3'):
            q[2] += .25
        if k in ('m6', 'm7', 'n6', 'n5', 'm8'):
            q[2] -= .55 if k in ('m7', 'm8') else .3
        if k in ('n3', 'n4'):
            q[0] *= .86
        if k in ('l1', 'l2', 'l4', 'm10', 'm12'):
            q[2] += .18
        if k in ('m10', 'l1', 'l2'):
            q[1] += .12
        if k in ('m12', 'l4'):
            q[1] -= .12
        if k in ('e2', 'e0'):
            q[1] += .16
        if k in ('m14', 'm15', 'ch2', 'ch3'):
            q[2] -= .35
        if k in ('ch2', 'ch3'):
            q[0] *= .82
        if k in ('j3', 'j2'):
            q[1] += .4
        out[k] = q * .965
    return out


def child(P):
    """A small round face under a large vault: the eyes large and below the middle, full cheeks, hardly a brow, a short nose, a small chin."""
    # what is not a matter of proportion alone: added to a point once the face has been made small
    own = {
        # the forehead stands over the face in one round, without a ridge
        'm2': (0, 0, .55), 'f1': (0, 0, .5), 'm3': (0, 0, .35), 'f3': (.1, 0, .45), 'f2': (.1, 0, .35), 'f4': (.2, 0, .5),
        'm4': (0, .35, 0), 'br1': (0, .55, 0), 'br2': (.05, .7, 0), 'br3': (.15, .55, .35),
        # large eyes, level
        'e1': (-.05, .1, 0), 'e2': (0, .4, .45), 'e3': (.3, 0, .1), 'e4': (0, -.4, .1), 'e0': (0, 0, .25),
        # a short nose with hardly a bridge, its tip up
        'm5': (0, 0, -.25), 'm6': (0, -.1, -.55), 'm7': (0, .25, -.8), 'm8': (0, .2, -.6), 'm9': (0, 0, -.2),
        'n1': (0, 0, -.1), 'n2': (0, 0, -.35), 'n3': (-.15, 0, -.25), 'n4': (-.3, .1, -.15), 'n5': (-.1, .2, -.5), 'n6': (-.1, .2, -.7),
        # a small mouth with full lips
        'm10': (0, .12, .05), 'l1': (0, .12, .05), 'l2': (-.2, .05, .05), 'l3': (-.4, .2, .1), 'l4': (-.1, -.12, .05), 'm12': (0, -.12, .05), 'l5': (-.3, 0, .15),
        # full cheeks, low; no bone shows
        'c1': (0, 0, .1), 'c2': (.1, -.2, .3), 'c3': (.1, -.2, .5), 'c4': (0, -.2, .3), 'c5': (.8, -.2, 1.0), 'c6': (.3, 0, .45),
        'j1': (.45, .25, .6), 'j2': (.4, .1, .55), 'j3': (.2, .1, .2),
        # a small chin that stands back
        'm14': (0, .1, -.4), 'm15': (0, .25, -.5), 'ch2': (.05, .1, -.3), 'ch3': (0, .2, -.35),
    }
    out = {}
    for k, p in P.items():
        q = p.copy()
        if p[1] < 13:
            q[1], q[0] = 13 - (13 - p[1]) * .77, q[0] * .95
        if p[2] > 4:
            q[2] = 4 + (p[2] - 4) * (1 - .12 * min(max((15 - p[1]) / 4, 0), 1))
        if k[0] == 'k' or k in ('m17', 'm18', 'b6', 'b7'):
            q[0], q[2] = q[0] * .72, q[2] * .78
        out[k] = (q + own.get(k, (0, 0, 0))) * .90
    return out


def old(P):
    """Hollow cheeks, thin lips, a nose that hangs a little."""
    out = {}
    for k, p in P.items():
        q = p.copy()
        if k in ('c5', 'c6', 'c2'):
            q[0], q[2] = q[0] * .93, q[2] - .55
        if k in ('l1', 'l2', 'l4', 'l5', 'm10', 'm11', 'm12', 'm13'):
            q[2] -= .35
        if k in ('m7', 'm8', 'n5'):
            q += [0, -.3, .15]
        if k in ('j1', 'j2'):
            q[1] -= .3
        if k == 'e2':
            q[1] -= .15
        out[k] = q
    return out


def forebear(P, s, jaw, brow, slope, nose):
    """s: how large the vault is, in length, against ours; the rest as in SKULLS."""
    out = {}
    for k, p in P.items():
        q = p.copy()
        x, y, z = p
        if y > 12.6:
            # the vault shrinks toward a place behind the brow; the forehead runs from the ridge to the crown
            c = np.array([0, 12.0, -1.6])
            q = c + (p - c) * np.array([.30 + .70 * s, s, .22 + .78 * s])
            if z > 1:
                top = c[1] + (P['m0'][1] - c[1]) * s
                h = min(max((y - 12.6) / (P['m0'][1] - 12.6), 0), 1)
                line = (1 - h) * (P['br2'][2] if x > 2 else P['m4'][2]) + h * .5
                keep, side = 1 - slope * .85, 1 - .42 * (abs(x) / 6)**2
                q[2] = keep * q[2] + (1 - keep) * (line * side * (.45 + .55 * s) + .55 * (1 - s) * line * (1 - h) * side)
                q[1] = keep * q[1] + (1 - keep) * (12.6 + (top - 12.6) * h)
        elif z < 0 and y > 5:
            q[2], q[0] = -1 + (z + 1) * (1 - (1 - s) * .8), q[0] * (1 - (1 - s) * .25)
        if k in ('br1', 'br2', 'br3', 'm4'):
            q += [q[0] * .06 * brow, brow * .35, brow * (1.1 if k == 'br3' else 1.5)]
        if k in ('m3', 'f3', 'f4'):
            q[2] -= brow * .3
        if y < 8.2 and z > 5:
            # the mouth comes out, the chin stays behind
            w = min(max((8.6 - y) / 3.2, 0), 1) * min(max((z - 4) / 5, 0), 1)
            q[2] += jaw * 4.4 * w
            if k in ('m14', 'm15', 'ch2', 'ch3'):
                q[2] -= jaw * 2.6
            elif k in ('m13', 'ch1'):
                q[2] -= jaw
            if y > 3.4:
                q[0] *= 1 + .22 * jaw
        back = {'m6': 1.3, 'm7': 2.6, 'm8': 1.6, 'n6': 1.7, 'n5': .8, 'n2': .9}.get(k)
        if back:
            q[2] -= (1 - nose) * back
        if k in ('n3', 'n4'):
            q[0] *= 1 + .18 * (1 - nose)
        if k in ('c3', 'c4', 'c2'):
            q += [q[0] * .07 * jaw, 0, .5 * jaw]
        out[k] = q
    return out


def net():
    """The names of the points (a mirrored one with ' after it) and the facets, not yet turned."""
    names, at = [], {}
    for k, p in POINTS.items():
        for side in (1, -1):
            middle = p[0] == 0
            if side < 0 and middle:
                at[k, -1] = at[k, 1]
                continue
            at[k, side] = len(names)
            names.append(k if side > 0 else k + "'")
    facets, kinds = [], []
    for plane in PLANES.strip().replace('\n', '|').split('|'):
        w = plane.split()
        for side in (1, -1):
            q = [at[k, side] for k in w[1:]]
            for i in range(1, len(q) - 1):
                t = [q[0], q[i], q[i + 1]]
                if len(set(t)) == 3 and not (side < 0 and all(POINTS[names[j].strip("'")][0] == 0 for j in t)):
                    facets.append(t)
                    kinds.append(KIND[w[0]])
    hard = []
    for r in HARD.split('|'):
        a, b = r.split()
        for side in (1, -1):
            e = [at[a, side], at[b, side]]
            if e not in hard:
                hard.append(e)
    return names, facets, kinds, hard


def places(names, P):
    return np.array([P[n.strip("'")] * ([-1, 1, 1] if n.endswith("'") else [1, 1, 1]) for n in names]) / 100


def hits(o, d, A, B, C):
    """How many facets a ray from o along d goes through (Moeller and Trumbore)."""
    e1, e2 = B - A, C - A
    h = np.cross(d, e2)
    a = (e1 * h).sum(1)
    ok = np.abs(a) > 1e-14
    f = np.where(ok, 1 / np.where(ok, a, 1), 0)
    s = o - A
    u = f * (s * h).sum(1)
    q = np.cross(s, e1)
    v = f * (q * d).sum(1)
    t = f * (e2 * q).sum(1)
    return int((ok & (u > 0) & (v > 0) & (u + v < 1) & (t > 1e-7)).sum())


def turned(V, facets, kinds):
    """The facets so that their front looks outward for Unity (clockwise seen from outside); ears are open and look away from the skull."""
    F = np.array(facets)
    # the neck is open below: a lid closes it for this question alone
    G = np.array(closed(V, facets, kinds))
    A, B, C = V[G[:, 0]], V[G[:, 1]], V[G[:, 2]]
    rng = np.random.default_rng(1)
    out = []
    for f, k in zip(F, kinds):
        a, b, c = V[f]
        n = np.cross(b - a, c - a)
        n /= np.linalg.norm(n)
        m = (a * .37 + b * .33 + c * .30)
        if k == EAR:
            inward = n[0] * np.sign(m[0]) < 0
        else:
            votes = [hits(m + n * 1e-5, (n + .05 * rng.normal(size=3)), A, B, C) % 2 for _ in range(7)]
            inward = sum(votes) > 3
        # Unity's front face is the clockwise one as one sees it, and in its own left-handed axes cross(b - a, c - a) then points outward
        out.append([int(i) for i in (f[::-1] if inward else f)])
    return out


# how the stone of the mind lies in a vault it would stand out of, at the back: millimetres up and on, and how many times as broad, high and
# long. The smallest change that keeps every corner behind the glass, found by trying; make() says so when a corner stands out.
LAID = {'man': (-2.3, 1.9, .98, .991, .969), 'woman': (-1.1, 0, .98, 1.009, .951), 'child': (-6, 2.6, .909, 1.029, .92), 'old': (-2.3, 2.6, 1, 1, 1),
        'erectus': (-.4, 3.8, 1, 1, 1), 'heidelbergensis': (0, 0, 1.02, 1.02, .933), 'neanderthal': (0, 0, 1.02, 1.02, .933), 'sapiens': (-1.5, .8, .976, 1.021, .944)}


def chance(i, k):
    """As PersonLaw.Chance in the app: the same number for the same shard."""
    m = 0xffffffff
    h = ((i * 0x9E3779B1) & m) ^ ((k * 0x85EBCA77) & m) ^ 0x5bd1e995
    h = ((h ^ h >> 15) * 0x2C1B3C6D) & m
    h = ((h ^ h >> 12) * 0x297A2D39) & m
    return ((h ^ h >> 15) >> 8) / 16777216


def stone(n=7):
    """The outer corners of the stone of the mind, as HeadShapes.Stone cuts it, in half breadths of the ellipsoid it fills."""
    def cut(along, around, which):
        a, broad = 2 * math.pi * around / n, math.sqrt(1 - along * along) * (.93 + .14 * chance(which, 61))
        return np.array([broad * math.sin(a), broad * math.cos(a), along + .10 * (chance(which, 62) - .5)])
    behind, point = np.array([0, -.05, -1.06]), np.array([0, .08, 1.08])
    back, front = [cut(-.48, i, i) for i in range(n)], [cut(.42, i + .5, n + i) for i in range(n)]
    out = []
    for i in range(n):
        j = (i + 1) % n
        for f in ((behind, back[j], back[i]), (back[i], back[j], front[i]), (front[i], back[j], front[j]), (front[i], front[j], point)):
            middle = sum(f) / 3
            out += [p + (middle - p) * .11 for p in f]
    return np.array(out)


def outside(points, V, facets):
    """How far each point stands out of the closed head, in metres; below nothing: how deep it lies inside."""
    p = points[:, None]
    a, b, c = (V[[f[i] for f in facets]][None] for i in range(3))
    dot = lambda x, y: (x * y).sum(-1)
    side = lambda o, e: np.linalg.norm(p - o - np.clip(dot(p - o, e) / dot(e, e), 0, 1)[..., None] * e, axis=-1)
    n = np.cross(b - a, c - a)
    over = np.abs(dot(p - a, n)) / np.sqrt(dot(n, n))
    within = np.all([dot(np.cross(e, p - o), n) >= 0 for o, e in ((a, b - a), (b, c - b), (c, a - c))], axis=0)
    near = np.where(within, over, np.minimum(np.minimum(side(a, b - a), side(b, c - b)), side(c, a - c))).min(1)
    A, B, C = a - p, b - p, c - p
    la, lb, lc = (np.linalg.norm(x, axis=-1) for x in (A, B, C))
    turns = np.arctan2(dot(A, np.cross(B, C)), la * lb * lc + dot(A, B) * lc + dot(B, C) * la + dot(C, A) * lb).sum(1) / (2 * math.pi)
    return np.where(np.abs(turns) < .5, near, -near)


def closed(V, facets, kinds):
    """The head without its ears and with a lid on the open neck."""
    low = [i for i, p in enumerate(V) if p[1] < -.0699]
    order = sorted(low, key=lambda i: math.atan2(V[i][2] + .02, V[i][0]))
    return [f for f, k in zip(facets, kinds) if k != EAR] + [[order[0], order[i], order[i + 1]] for i in range(1, len(order) - 1)]


def volume(V, facets):
    a, b, c = (V[[f[i] for f in facets]] for i in range(3))
    return abs(float(np.einsum('ij,ij->i', a, np.cross(b, c)).sum()) / 6)


def make():
    names, facets, kinds, hard = net()
    P0 = {k: np.array(p, float) for k, p in POINTS.items()}
    V0 = places(names, P0)
    facets = turned(V0, facets, kinds)
    index = {n: i for i, n in enumerate(names)}
    said = []

    # no holes: every side belongs to two facets, but for the neck's foot and the ears
    sides = {}
    for f, k in zip(facets, kinds):
        if k != EAR:
            for i in range(3):
                sides.setdefault(tuple(sorted((f[i], f[(i + 1) % 3]))), []).append(f)
    odd = [e for e, w in sides.items() if len(w) != 2 and not all(V0[i][1] < -.0699 for i in e)]
    ways = {}
    for f, k in zip(facets, kinds):
        if k != EAR:
            for i in range(3):
                ways[f[i], f[(i + 1) % 3]] = ways.get((f[i], f[(i + 1) % 3]), 0) + 1
    if any(n > 1 for n in ways.values()):
        said.append('two facets turned against each other at ' + ', '.join(names[a] + '-' + names[b] for (a, b), n in ways.items() if n > 1))
    if odd:
        said.append('open sides: ' + ', '.join(names[a] + '-' + names[b] for a, b in odd))

    corners = stone()

    def head(id, P, litres, small=1.0):
        V = places(names, P)
        # the mind fills the vault: an ellipsoid with the volume of the brain, as long as the vault allows
        g = sorted({i for f, k in zip(facets, kinds) if k == GLASS for i in f})
        low, high = V[g].min(0), V[g].max(0)
        room = np.array([(high[0] - low[0]) / 2, (high[1] - low[1]) / 2 * .92, (high[2] - low[2]) / 2])
        at = np.array([0, low[1] + (high[1] - low[1]) * .47, (high[2] + low[2]) / 2 - .002])
        half = room * (litres * 1e-3 / (4 / 3 * math.pi * room.prod()))**(1 / 3)
        up, on, *times = LAID.get(id, (0, 0, 1, 1, 1))
        at, half = at + [0, up / 1000, on / 1000], half * times
        out = outside(at + corners * half, V, closed(V, facets, kinds)).max()
        if out > -.0005:
            said.append(f"the mind of '{id}' reaches to {-1000 * out:.1f} mm behind its glass")
        P = {k: p / 100 for k, p in P.items()}
        marks = {'brow': P['m4'], 'nape': P['b4'], 'chin': P['m15'], 'crown': P['m0'], 'neck': [0, -.07, -.016], 'eyeL': P['e0'], 'eyeR': P['e0'] * [-1, 1, 1]}
        r = lambda v, n=4: [round(float(x), n) for x in v]
        return {'id': id, 'litres': round(litres, 3), 'points': [r(p) for p in V], 'mind': {'at': r(at), 'half': r(half), 'fits': round(float((half / room).max()), 3)}, 'marks': {k: r(v) for k, v in marks.items()}}

    heads = [head('man', P0, 1.42), head('woman', woman(P0), 1.27), head('child', child(P0), 1.2), head('old', old(P0), 1.32)]
    for s in json.load(open(PEOPLES))['species']:
        if s['id'] not in SKULLS:
            continue
        litres = s['brain'] / 1000
        heads.append(head(s['id'], forebear(P0, (litres / LITRES)**(1 / 3 * 1.15), *SKULLS[s['id']]) if s['id'] != 'sapiens' else P0, litres))
    missing = [s for s in SKULLS if s not in {h['id'] for h in heads}]
    if missing:
        said.append('no such species: ' + ', '.join(missing))
    return {'about': 'Tools/frontier/heads.py', 'names': names, 'facets': facets, 'kinds': kinds, 'hard': hard, 'heads': heads}, said


def main():
    data, said = make()
    text = json.dumps(data, separators=(',', ':'))
    for s in said:
        print('PROBLEM', s)
    if '--check' in sys.argv:
        same = os.path.exists(FILE) and open(FILE).read() == text
        print('the file is as this program writes it' if same else 'PROBLEM the file differs')
        return 0 if same and not said else 1
    open(FILE, 'w').write(text)
    print(f"{len(data['names'])} points, {len(data['facets'])} facets, {len(text) // 1024} KB")
    for h in data['heads']:
        print(f"{h['id']:18} brain {h['litres']:.2f} l, fills {100 * h['mind']['fits']:.0f} of 100 of the vault's breadth")
    return 1 if said else 0


if __name__ == '__main__':
    sys.exit(main())
