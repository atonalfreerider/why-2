#!/usr/bin/env python3
"""One's own hand in the river, seen from near: cut from facets here, out of nothing but numbers (Assets/Resources/Data/frontier/person-bodies.bytes).

The hand is an arm that flattens into a palm, a slab of few facets, and five fingers, each a prism of three sides in three parts. Its
three poses (open, shut like a cup, limp in sleep) have the same facets and corners, so that one pose glides into the next. Lengths and angles
are those of an ordinary grown hand; nothing was copied from a model of anybody.

  python3 Tools/frontier/person_hand.py [FILE.bytes]

Rewrites only the arrays "handCut..." of the file and leaves the bodies as they are (those come from person_bodies.py).
The right hand, palm up: x to the thumb, y up, z to the fingertips, metres; the hollow of the hand is the middle. The left one is its mirror image.
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from person_bodies import FILE, LOOSE, MIND, SOCKET, Net, across, outward, read, rims, unit, write  # noqa: E402

BOX = 0.45                                       # the box all points lie in
UP = np.array([0.0, 1.0, 0.0])
FINGERS = ('Thumb', 'Index', 'Middle', 'Ring', 'Little')

# the arm and the palm, from the elbow's side to the knuckles: z, half its breadth, its thickness toward the palm and toward the back, how far its middle lies off
TRUNK = [(-0.400, .0440, .0420, .0440, .000, -.0120), (-0.270, .0440, .0390, .0410, .000, -.0115), (-0.160, .0340, .0280, .0300, .000, -.0085),
         (-0.078, .0276, .0180, .0188, .000, -.0046), (-0.040, .0340, .0150, .0190, .002, -.0040), (-0.004, .0420, .0104, .0172, .002, -.0050),
         (0.030, .0440, .0092, .0150, -.001, -.0048)]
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


class Hand:
    """Where the joints of one pose lie, and for each bone the way it runs and the way its pad looks."""

    def __init__(self, pose):
        self.bones, self.joints = {}, {'Wrist': np.array([.0, -.0035, -.058]), 'Palm': np.array([.0, -.0035, -.010])}
        for f in FINGERS:
            at, long = np.array(BONES[f][0], float), BONES[f][1]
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
                chain.append((at, d, unit(np.cross(d, side)), long[k]))
                at = at + d * long[k]
            self.joints[f + 'Tip'] = at + d * 0.8 * BONES[f][2][3]
            self.bones[f] = chain


def figure(hand, parts, plans=None):
    """The net of one pose. parts: in how many parts a finger is."""
    net = Net(plans)

    def along(z):
        return int(round(254 * min(1.0, max(0.0, (z + 0.40) / 0.45))))

    # the arm and the palm: rings of six, flat above (the hollow) and below
    rings = []
    for z, wide, inner, outer, ox, oy in TRUNK:
        out = []
        for x, y in ((1, 0), (0.55, 1), (-0.55, 1), (-1, 0), (-0.55, -1), (0.55, -1)):
            thick = inner if y > 0 else outer
            zz = z
            if z > 0.02:
                zz = z + (0.006 if x > 0.3 else -0.002 if x > -0.7 else -0.008)      # the knuckles lie on an arc
                if x < -0.9:
                    zz = z - 0.012
            ball = 0.008 if abs(z + 0.040) < 0.01 and y > 0 and x > 0 else 0.0035 if abs(z + 0.040) < 0.01 and y > 0 else 0   # the two balls of the palm
            out.append(net.point([ox + wide * x, oy + thick * y + ball, zz]))
        rings.append(out)
    for k in range(len(rings) - 1):
        net.join(rings[k], rings[k + 1], MIND, path=along(0.5 * (TRUNK[k][0] + TRUNK[k + 1][0])), shift=k)
    for k in range(3, len(rings) - 1):
        net.ridge(rings[k][0], rings[k + 1][0], 0.35)
        net.ridge(rings[k][3], rings[k + 1][3], 0.35)
    net.cap(rings[-1], [-0.004, -0.0065, 0.036], MIND, path=along(0.04))
    net.cap(rings[0][::-1], [0, -0.012, -0.405], MIND, path=0)
    # the fingers
    for f in FINGERS:
        bones, thick = hand.bones[f], BONES[f][2]
        joints = [b[0] for b in bones] + [hand.joints[f + 'Tip']]
        keep = (0, 1, 3) if parts == 2 else (0, 1, 2, 3)
        rings = []
        for i, k in enumerate(keep[:-1]):
            d = unit((bones[k][1]) + (bones[k - 1][1] if k else bones[k][1]))
            up = across(bones[k][2], d)
            side = np.cross(d, up)
            r = thick[k] * 1.36
            at = joints[k] - d * (0.013 if k == 0 else 0)
            # one edge toward the back, a flat face toward the palm
            rings.append(net.ring([at - up * r, at + up * (0.55 * r) + side * (0.92 * r), at + up * (0.55 * r) - side * (0.92 * r)]))
        for i in range(len(rings) - 1):
            net.join(rings[i], rings[i + 1], MIND, path=along(joints[keep[i]][2] + 0.01), turn=False)
        net.cap(rings[-1], joints[3], MIND, path=along(joints[3][2]))
        net.cap(rings[0][::-1], joints[0] - bones[0][1] * 0.012, MIND, path=along(joints[0][2]))
        for i in range(len(rings) - 1):
            net.ridge(rings[i][1], rings[i + 1][1], 0.30)
    return net


def loose(tri, facet, ridge, points):
    """On one's own arm too a few facets sit loose toward what may come: copies that the shader lets stand off and breathe, and the facet
    each left lies in shadow."""
    p = points[0]
    n = np.cross(p[tri[:, 1]] - p[tri[:, 0]], p[tri[:, 2]] - p[tri[:, 0]])
    n = n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)
    middle, picked = p[tri].mean(1), []
    for i in sorted(np.flatnonzero((n[:, 1] > 0.6) & (middle[:, 2] > -0.22) & (middle[:, 2] < -0.035)), key=lambda i: -n[i, 1]):
        if all(np.linalg.norm(middle[i] - middle[j]) > 0.042 for j in picked):
            picked.append(i)
        if len(picked) == 4:
            break
    copies = facet[picked].copy()
    copies[:, 0] |= LOOSE
    facet = facet.copy()
    facet[picked, 0] |= SOCKET
    print(f'  {len(picked)} stand off')
    return np.concatenate([tri, tri[picked]]), np.concatenate([facet, copies]), np.concatenate([ridge, np.full((len(picked), 3), 0.55)])


def make():
    hands = [Hand(k) for k in POSES]
    out, words = {}, {}
    for name, parts in (('0', 3), ('1', 2)):
        first = figure(hands[0], parts)
        nets = [first] + [figure(h, parts, first.plans) for h in hands[1:]]
        points = np.array([n.points for n in nets])
        tri = outward(first, points[0])
        facet = np.array([[f[3], f[4]] for f in first.faces])
        ridge = np.zeros((len(tri), 3))
        for i, t in enumerate(tri):
            for k in range(3):
                a, b = int(t[(k + 1) % 3]), int(t[(k + 2) % 3])
                ridge[i, k] = first.ridges.get((min(a, b), max(a, b)), 0)
        print(f'hand {name}: {len(tri)} facets, {points.shape[1]} corners, {rims(tri)} open sides')
        tri, facet, ridge = loose(tri, facet, ridge, points)
        out['handCutPos' + name] = np.clip(np.round((points + BOX) / (2 * BOX) * 65535), 0, 65535)
        out['handCutTri' + name] = tri
        out['handCutFacet' + name] = facet
        out['handCutRidge' + name] = np.round(ridge * 255)
    joints = {k: {j: [round(float(x), 4) for x in v] for j, v in Hand(k).joints.items()} for k in POSES}
    return out, dict(poses=list(POSES), box=[[-BOX] * 3, [BOX] * 3], joints=joints)


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else FILE
    made, words = make()
    head, arrays = read(path)
    head['arrays'] = {n: a for n, a in head['arrays'].items() if not n.startswith('hand')}
    for name, a in made.items():
        head['arrays'][name] = dict(type='ushort' if name[:10] in ('handCutPos', 'handCutTri') else 'byte')
    head['hand'] = words
    arrays.update(made)
    write(path, head, arrays)
    print(os.path.getsize(path) // 1024, 'KB in', path)


if __name__ == '__main__':
    main()
