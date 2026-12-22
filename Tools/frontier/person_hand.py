#!/usr/bin/env python3
"""One's own hand in the river, seen from near: made here, out of nothing but numbers (Assets/Resources/Data/frontier/person-bodies.bytes).

A hand is described as a distance field: an arm that flattens into a palm, two balls beside it, and five chains of three bones with flesh round
them, all melted together where they meet. Its skin becomes one net of points and triangles in the open pose; the other two poses (shut like a cup,
limp in sleep) carry the same points along with the bones and lay them on the skin again, so that one pose can glide into another. Lengths and
angles are those of an ordinary grown hand; nothing was copied from a model of anybody.

  python3 Tools/frontier/person_hand.py [FILE.bytes] [--look PICTURE.png]

Rewrites only the arrays "hand..." of the file and leaves the bodies as they are (those come from person_bodies.py). Half a minute.
The right hand, palm up: x to the thumb, y up, z to the fingertips, metres; the hollow of the hand is the middle. The left one is its mirror image.
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from person_bodies import normals, read, unfold, write  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FILE = os.path.join(ROOT, 'Assets', 'Resources', 'Data', 'frontier', 'person-bodies.bytes')
BOX, ARM = 0.45, (-0.40, 0.20)                   # the box all points lie in; from where to where "along" runs, on z
UP = np.array([0.0, 1.0, 0.0])
FINGERS = ('Thumb', 'Index', 'Middle', 'Ring', 'Little')

# the arm and the palm, from the elbow's side to the knuckles: z, half its breadth, its thickness toward the palm and toward the back, how far its middle lies off
TRUNK = np.array([
    (-0.400, .0450, .0410, .0430, .000, -.0120), (-0.330, .0455, .0410, .0425, .000, -.0120), (-0.250, .0425, .0370, .0385, .000, -.0110),
    (-0.170, .0355, .0290, .0310, .000, -.0090), (-0.110, .0298, .0215, .0232, .000, -.0062), (-0.078, .0276, .0180, .0188, .000, -.0046),
    (-0.058, .0278, .0168, .0178, .000, -.0040), (-0.040, .0305, .0152, .0182, .000, -.0040), (-0.015, .0372, .0118, .0176, .001, -.0046),
    (0.010, .0408, .0098, .0162, .001, -.0048), (0.028, .0402, .0096, .0146, .000, -.0044), (0.041, .0368, .0090, .0126, -.001, -.0040)])
# flesh on it: middle, half its size, how far it is turned in the plane of the palm (degrees toward the thumb)
FLESH = (((.0215, .0030, -.0300), (.0158, .0142, .0300), 24), ((-.0245, .0020, -.0200), (.0125, .0118, .0310), -5),
         ((.0230, .0000, .0310), (.0115, .0082, .0105), 0), ((.0025, .0002, .0345), (.0115, .0082, .0105), 0), ((-.0185, .0002, .0300), (.0112, .0080, .0105), 0))
# fingers: the knuckle, the length of the three bones, the thickness at the knuckle, the two joints and the tip
BONES = {'Index': ((.0262, -.0045, .0360), (.0430, .0255, .0205), (.0103, .0091, .0081, .0066)),
         'Middle': ((.0032, -.0050, .0390), (.0475, .0295, .0215), (.0105, .0093, .0083, .0068)),
         'Ring': ((-.0186, -.0045, .0350), (.0445, .0280, .0215), (.0100, .0088, .0079, .0064)),
         'Little': ((-.0370, -.0032, .0250), (.0345, .0205, .0190), (.0088, .0077, .0070, .0057)),
         'Thumb': ((.0230, .0002, -.0330), (.0410, .0330, .0245), (.0148, .0121, .0106, .0078))}
# the poses. A finger: how far it is bent at its three joints and spread toward the thumb, degrees; the thumb: where its three bones point
POSES = {
    'open': {'Index': (-4, 13, 7, 11), 'Middle': (-4, 12, 7, 1), 'Ring': (0, 14, 8, -9), 'Little': (6, 16, 9, -21),
             'Thumb': ((.68, .24, .69), (.55, .28, .78), (.42, .30, .86))},
    'shut': {'Index': (24, 28, 15, -2), 'Middle': (28, 28, 14, -1), 'Ring': (32, 28, 13, 3), 'Little': (38, 26, 12, 9),
             'Thumb': ((.42, .46, .78), (.10, .62, .78), (-.06, .66, .75))},
    'limp': {'Index': (36, 44, 22, 2), 'Middle': (43, 46, 22, 0), 'Ring': (47, 48, 22, -1), 'Little': (49, 46, 22, -4),
             'Thumb': ((.52, .40, .75), (.26, .52, .81), (.05, .62, .78))}}
# the lines of the palm, places (x, z) along each
LINES = (((.037, .010), (.024, .007), (.011, -.006), (.004, -.026), (.005, -.046)), ((.037, .014), (.018, .011), (-.002, .003), (-.025, -.011)),
         ((-.041, .007), (-.022, .013), (-.002, .019), (.012, .031)), ((-.023, -.060), (0, -.0585), (.023, -.060)))


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def melt(a, b, k):
    """Of two distances the nearer one, rounded where they meet within k."""
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * h * k / 6


def egg(p, r):
    """About how far p is from an egg with the half axes r."""
    a, b = np.sqrt(((p / r) ** 2).sum(-1)), np.sqrt(((p / (r * r)) ** 2).sum(-1))
    return a * (a - 1) / np.maximum(b, 1e-9)


class Hand:
    def __init__(self, pose):
        self.bones, self.joints = {}, {'Wrist': np.array([.0, -.0035, -.058]), 'Palm': np.array([.0, -.0035, -.010])}
        for f in FINGERS:
            at, long, thick = np.array(BONES[f][0], float), BONES[f][1], BONES[f][2]
            names, chain, bent = (('Metacarpal', 'Proximal', 'Distal') if f == 'Thumb' else ('Proximal', 'Intermediate', 'Distal')), [], 0.0
            if f != 'Thumb':
                self.joints[f + 'Metacarpal'] = self.joints['Wrist'] + 0.38 * (at - self.joints['Wrist'])
            for k in range(3):
                if f == 'Thumb':
                    d = unit(POSES[pose][f][k])
                    side = unit(np.cross(unit((-.55, .80, -.10)), d))       # its pad looks across the palm
                else:
                    bent, spread = bent + np.radians(POSES[pose][f][k]), np.radians(POSES[pose][f][3])
                    ahead = np.array([np.sin(spread), 0, np.cos(spread)])
                    d, side = ahead * np.cos(bent) + UP * np.sin(bent), np.array([np.cos(spread), 0, -np.sin(spread)])
                self.joints[f + names[k]] = at
                chain.append((at, np.stack([side, np.cross(d, side), d]), long[k], thick[k], thick[k + 1]))
                at = at + d * long[k]
            self.joints[f + 'Tip'] = at + d * 0.8 * thick[3]
            self.bones[f] = chain

    def bone(self, p, b):
        at, frame, long, one, two = b
        q = (p - at) @ frame.T
        t = np.clip(q[:, 2], 0, long)
        s = t / long
        r = one + (two - one) * s - 0.045 * 0.5 * (one + two) * np.sin(np.pi * s)              # slimmer between the joints
        pad = 1 + np.where(q[:, 1] > 0, 0.07, -0.05) * np.sin(np.pi * np.clip(s * 1.05, 0, 1))  # and fuller on the inside
        return egg(np.stack([q[:, 0], q[:, 1], q[:, 2] - t], 1), np.stack([r, r * pad, np.where(q[:, 2] > 0, two, one)], 1))

    def finger(self, p, f):
        a, b, c = (self.bone(p, x) for x in self.bones[f])
        return melt(melt(a, b, .0035), c, .0035)

    def palm(self, p):
        z = np.clip(p[:, 2], TRUNK[0, 0], TRUNK[-1, 0])
        w, inner, outer, ox, oy = (np.interp(z, TRUNK[:, 0], TRUNK[:, k]) for k in range(1, 6))
        x, y = p[:, 0] - ox, p[:, 1] - oy
        d = egg(np.stack([x, y, p[:, 2] - z], 1), np.stack([w, np.where(y > 0, inner, outer), np.where(p[:, 2] > 0, .012, .020)], 1))
        for middle, half, turn in FLESH:
            c, s = np.cos(np.radians(turn)), np.sin(np.radians(turn))
            q = p - np.array(middle)
            d = melt(d, egg(np.stack([q[:, 0] * c - q[:, 2] * s, q[:, 1], q[:, 0] * s + q[:, 2] * c], 1), np.array(half)), .012)
        return d

    def field(self, p, own=None):
        """How far p is from the skin, less than nothing inside. own: for every point the finger it belongs to; then the others are not there."""
        palm, out = self.palm(p), np.full(len(p), 9.0)
        for k, f in enumerate(FINGERS):
            on = np.ones(len(p), bool) if own is None else own == k
            if on.any():
                out[on] = np.minimum(out[on], melt(palm[on], self.finger(p[on], f), .016 if f == 'Thumb' else .011))
        return out

    def slope(self, p, own=None, e=.0004):
        return unit(np.stack([self.field(p + e * a, own) - self.field(p - e * a, own) for a in np.eye(3)], 1))

    def onto(self, p, own=None, times=5):
        for _ in range(times):
            p = p - np.clip(self.field(p, own), -.002, .002)[:, None] * self.slope(p, own)
        return p


def net(hand, ax):
    """The skin as a net: every cell of the grid that it runs through gets a point, every edge that it cuts a square (surface nets)."""
    n = [len(a) for a in ax]
    d = hand.field(np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)).reshape(n)
    total, count, cuts = np.zeros([k - 1 for k in n] + [3]), np.zeros([k - 1 for k in n]), []
    for a in range(3):
        o = [(a + 1) % 3, (a + 2) % 3]
        lo, hi = d[tuple(slice(None, -1) if i == a else slice(None) for i in range(3))], d[tuple(slice(1, None) if i == a else slice(None) for i in range(3))]
        at = np.argwhere((lo < 0) != (hi < 0))
        low, high = lo[tuple(at.T)], hi[tuple(at.T)]
        p = np.stack([ax[i][at[:, i]] for i in range(3)], 1)
        p[:, a] += low / (low - high) * (ax[a][at[:, a] + 1] - ax[a][at[:, a]])
        cuts.append((a, o, at, low < 0))
        for u in (0, 1):
            for v in (0, 1):
                c = at.copy()
                c[:, o[0]] -= u
                c[:, o[1]] -= v
                ok = np.all((c >= 0) & (c < np.array(n) - 1), 1)
                np.add.at(total, tuple(c[ok].T), p[ok])
                np.add.at(count, tuple(c[ok].T), 1)
    index = np.full(count.shape, -1)
    index[count > 0] = np.arange((count > 0).sum())
    places, tri = total[count > 0] / count[count > 0][:, None], []
    for a, o, at, inside in cuts:
        ring = []
        for u, v in ((1, 1), (0, 1), (0, 0), (1, 0)):
            c = at.copy()
            c[:, o[0]] -= u
            c[:, o[1]] -= v
            ring.append(np.where(np.all((c >= 0) & (c < np.array(n) - 1), 1), index[tuple(np.clip(c, 0, np.array(n) - 2).T)], -1))
        ring = np.stack(ring, 1)
        ok = np.all(ring >= 0, 1)
        ring = np.where(inside[ok][:, None], ring[ok], ring[ok][:, ::-1])
        tri += [ring[:, [0, 1, 2]], ring[:, [0, 2, 3]]]
    return places, np.concatenate(tri)


def neighbours(tri, n):
    e = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]])
    e = np.unique(np.concatenate([e, e[:, ::-1]]), axis=0)
    many = np.maximum(np.bincount(e[:, 0], minlength=n), 1)

    def mean(v):
        s = np.zeros_like(v, dtype=float)
        np.add.at(s, e[:, 0], v[e[:, 1]])
        return s / (many[:, None] if v.ndim > 1 else many)

    return mean


def carry(one, two, p):
    """Takes points of the skin of one pose along with the bones to the other pose. Also: whose finger each belongs to, and which are to be smoothed."""
    fingers = np.stack([one.finger(p, f) for f in FINGERS], 1)
    own = fingers.argmin(1)
    far, moved = [one.palm(p)], [p]
    for k, f in enumerate(FINGERS):
        for a, b in zip(one.bones[f], two.bones[f]):
            far.append(np.where(own == k, one.bone(p, a), 9))
            moved.append((p - a[0]) @ a[1].T @ b[1] + b[0])
    far = np.stack(far, 1)
    w = np.exp(-np.clip((far - far.min(1, keepdims=True)) / .0030, 0, 60))
    w /= w.sum(1, keepdims=True)
    return np.einsum('pk,pki->pi', w, np.stack(moved, 1)), own, np.clip(1.4 - w[:, 0] * w[:, 0] * 1.4, 0, 1)


def folds(hand, p, n):
    """1 where the skin of an open hand folds: the lines of the palm, the joints of the fingers."""
    out = np.zeros(len(p))
    for line in LINES:
        q = np.array(line, float)
        t = np.linspace(0, len(q) - 1, 60)
        i = np.clip(t.astype(int), 0, len(q) - 2)
        u = (t - i)[:, None]
        g = lambda k: q[np.clip(k, 0, len(q) - 1)]
        a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2)
        q = .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3)
        off = np.sqrt(((p[:, None, [0, 2]] - q[None]) ** 2).sum(2)).min(1)
        out = np.maximum(out, np.exp(-(off / .0015) ** 2) * (n[:, 1] > .25))
    for f in FINGERS:
        for k, (at, frame, long, one, two) in enumerate(hand.bones[f]):
            if k == 0 and f == 'Thumb':
                continue
            q = (p - at) @ frame.T
            along = q[:, 2] - (0 if k else .34 * long)
            out = np.maximum(out, (1 if k else .7) * np.exp(-(along / .0013) ** 2) * (np.hypot(q[:, 0], q[:, 1]) < 1.35 * one) * (n @ frame[1] > .1))
    return out


def sky(hand, p, n, own, mean, dirs=48):
    """How much of what lies before it every place sees, 0 to 1."""
    i = np.arange(dirs) + .5
    r, turn = np.sqrt(i / dirs), 2.3999632 * i
    a = unit(np.cross(n, np.where(np.abs(n[:, [2]]) < .9, [[0, 0, 1.]], [[1., 0, 0]])))
    b = np.cross(n, a)
    seen = np.zeros(len(p))
    for k in range(dirs):
        d = a * (r[k] * np.cos(turn[k])) + b * (r[k] * np.sin(turn[k])) + n * np.sqrt(1 - i[k] / dirs)
        free = np.ones(len(p))
        for t in (.004, .008, .015, .027, .045):
            free = np.minimum(free, np.clip(hand.field(p + n * .0008 + d * t) / (.18 * t) + .5, 0, 1))
        seen += free
    seen /= dirs
    for _ in range(2):
        seen = .5 * seen + .5 * mean(seen)
    return np.clip(seen * 1.06, 0, 1)


def grid(h, slow):
    z = [0.166]
    while z[-1] > -0.425:
        z.append(z[-1] - (h if z[-1] > -.075 else min(slow * h, z[-2] - z[-1] + .12 * h)))
    return [np.arange(-.112, .112 + h, h) + .11 * h, np.arange(-.066, .058 + h, h) + .23 * h, np.array(z[::-1])]


def make():
    hands, out, levels = {k: Hand(k) for k in POSES}, {}, []
    first = hands['open']
    for level, (h, slow) in enumerate(((.0032, 4.2), (.0055, 3.6))):
        p, tri = net(first, grid(h, slow))
        mean = neighbours(tri, len(p))
        for _ in range(6):                                   # evened out along the skin, never off it
            p = first.onto(p + .5 * (mean(p) - p), times=2)
        p = first.onto(p)
        places, turned, light = [], [], []
        for name, hand in hands.items():
            q, own, where = carry(first, hand, p)
            if hand is not first:
                q = unfold(p, q, tri, where, times=12)
                q = hand.onto(q, own)
            n = hand.slope(q, own)
            for _ in range(1):
                n = unit(n + mean(n))
            places.append(q)
            turned.append(n)
            light.append(sky(hand, q, n, own, mean))
        whole = lambda v, most: np.clip(np.round(v), 0, most)
        out[f'handTri{level}'] = tri
        out[f'handPos{level}'] = whole((np.stack(places) + BOX) / (2 * BOX) * 65535, 65535)
        out[f'handNrm{level}'] = np.clip(np.round(np.stack(turned) * 127), -127, 127)
        out[f'handFold{level}'] = whole(folds(first, places[0], turned[0]) * 255, 255)
        out[f'handSky{level}'] = whole(np.stack(light) * 255, 255)
        out[f'handAlong{level}'] = whole((places[0][:, 2] - ARM[0]) / (ARM[1] - ARM[0]) * 255, 255)
        levels.append(dict(points=len(p), triangles=len(tri)))
    joints = {k: {j: [round(float(x), 4) for x in v] for j, v in h.joints.items()} for k, h in hands.items()}
    return out, dict(poses=list(POSES), box=[[-BOX] * 3, [BOX] * 3], levels=levels, joints=joints, arm=list(ARM))


def look(out, path):
    """The three poses from above, from the side and from below, drawn from back to front."""
    from PIL import Image, ImageDraw
    big = 1500
    pic = Image.new('RGB', (3 * 620, 3 * 560), (6, 8, 14))
    pen = ImageDraw.Draw(pic)
    tri, fold = out['handTri0'].astype(int), out['handFold0'] / 255
    for k in range(3):
        p, n, s = out['handPos0'][k] / 65535 * 2 * BOX - BOX, out['handNrm0'][k] / 127, out['handSky0'][k] / 255
        for row, (right, up) in enumerate((((1, 0, 0), (0, .35, .94)), ((0, 0, 1), (0, 1, 0)), ((-1, 0, 0), (0, -.35, .94)))):
            right, up = np.array(right, float), unit(up)
            to = np.cross(right, up)
            at = np.stack([310 + 620 * k + big * (p - [0, 0, .02]) @ right, 300 + 560 * row - big * (p - [0, 0, .02]) @ up], 1) if row != 1 else np.stack(
                [250 + 620 * k + big * p @ right, 380 + 560 * row - big * p @ up], 1)
            shine = np.clip(n @ unit(to + .5 * up - .3 * right), 0, 1) * .75 + .12 + .35 * (1 - np.clip(np.abs(n @ to), 0, 1)) ** 2.5
            shine = shine * (.35 + .65 * s) * (1 - .55 * fold)
            a, b = at[tri[:, 1]] - at[tri[:, 0]], at[tri[:, 2]] - at[tri[:, 0]]
            depth, face = (p[tri] @ to).mean(1), a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]
            for t in np.argsort(depth):
                if face[t] < 0 and (620 * k < at[tri[t]][:, 0].min()) and at[tri[t]][:, 0].max() < 620 * (k + 1) and at[tri[t]][:, 1].max() < 560 * (row + 1) and at[tri[t]][:, 1].min() > 560 * row:
                    c = min(1.0, float(shine[tri[t]].mean()))
                    pen.polygon([tuple(x) for x in at[tri[t]]], fill=(int(90 * c), int(140 * c), int(255 * c)))
    pic.save(path)


if __name__ == '__main__':
    args = [a for a in sys.argv[1:]]
    picture = args.pop(args.index('--look') + 1) if '--look' in args else None
    args = [a for a in args if a != '--look']
    file = args[0] if args else FILE
    made, words = make()
    head, arrays = read(file)
    arrays.update(made)
    head['hand'] = words
    for name in made:
        head['arrays'][name]['type'] = {'Tri': 'ushort', 'Pos': 'ushort', 'Nrm': 'sbyte'}.get(name[4:7], 'byte')
    write(file, head, arrays)
    print('hand', words['levels'], os.path.getsize(file) // 1024, 'KB in', file)
    if picture:
        look(made, picture)
