#!/usr/bin/env python3
"""The people in the river, cut from facets (Assets/Resources/Data/frontier/person-bodies.bytes).

The file holds one smooth grown body in eleven poses and a smooth child, as the sketch baked them ("pos0", "tri0", "part0", "childPos",
"childTri"). This tool does not draw them: it reads from them where the joints of every pose lie, and builds over that skeleton a plain,
dressed figure out of few broad facets, the same facets and corners in every pose, so that one pose glides into the next. The three tiers of a
body are not garments: round the hips and round neck and shoulders each facet takes one of the two colours by lot. Toward what may come (brow,
chest, forearms, hands) some facets stand a little off the closed body. The sleeper is not taken from the file: they are the standing one laid
on their back, one knee up. What it writes,
for the nets 0 (the one in front), 1 (farther off), 2 (far away) and 3 (the child):

  cutPos    poses x corners x 3   places in the box of the header
                                  (net 4, the small one that walks a road ahead: standing, then four moments of a stride)
  cutTri    facets x 3            corners, turned so that the facet looks outward
  cutFacet  facets x 2            what it is (0 matter: legs and feet, 1 life: trunk, 2 mind: head, arms, hands; 4 added: glass; 8 added:
                                  stands off and breathes; 16 added: a plate has left it and it lies in shadow), how far down the way from the head into the fingers it lies (255: not on that way)
  cutRidge  facets x 3            how bright the side opposite each corner is as a ridge (jaw, shoulders, spine, shin)

  python3 Tools/frontier/person_bodies.py [FILE.bytes] [--look PICTURE.png]

One's own hands, seen from close by, come from person_hand.py into the same file.
"""
import json
import os
import struct
import sys

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FILE = os.path.join(ROOT, 'Assets', 'Resources', 'Data', 'frontier', 'person-bodies.bytes')
TYPES = {'ushort': '<u2', 'sbyte': 'i1', 'byte': 'u1'}
SOURCE = ('tri0', 'pos0', 'part0', 'childTri', 'childPos')  # the smooth bodies the cut ones are built over

MATTER, LIFE, MIND, GLASS, LOOSE, SOCKET = 0, 1, 2, 4, 8, 16


def read(path):
    raw = open(path, 'rb').read()
    n = struct.unpack('<i', raw[:4])[0]
    head = json.loads(raw[4:4 + n])
    out = {}
    for name, a in head['arrays'].items():
        count = int(np.prod(a['shape']))
        out[name] = np.frombuffer(raw, dtype=np.dtype(TYPES[a['type']]), count=count, offset=4 + n + a['at']).reshape(a['shape']).copy()
    return head, out


def write(path, head, arrays):
    at, blob = 0, []
    for name, a in head['arrays'].items():
        b = arrays[name].astype(np.dtype(TYPES[a['type']])).tobytes()
        b += b'\0' * (-len(b) % 4)
        a['shape'], a['at'] = list(arrays[name].shape), at
        at += len(b)
        blob.append(b)
    text = json.dumps(head, separators=(',', ':')).encode()
    text += b' ' * (-len(text) % 4)
    open(path, 'wb').write(struct.pack('<i', len(text)) + text + b''.join(blob))


def unit(v):
    v = np.asarray(v, float)
    return v / max(float(np.linalg.norm(v)), 1e-12)


def across(v, d):
    """v without what of it runs along d."""
    return unit(v - d * float(np.dot(v, d)))


def rigid(rest, now):
    """The turn and shift that carries the points of one pose best onto the other (Kabsch): for what does not bend, the head and the feet."""
    a, b = rest.mean(0), now.mean(0)
    u, _, v = np.linalg.svd((rest - a).T @ (now - b))
    if np.linalg.det(u @ v) < 0:
        u[:, 2] = -u[:, 2]
    turn = u @ v
    return lambda p: (np.asarray(p, float) - a) @ turn + b


# ---------------------------------------------------------------------------------------------------------------- the skeleton of a pose

# Which way the forearm points, elbow to wrist, where the sketch had it point straight away from whoever looks from behind: there the rows of
# scales on it (PersonMoat) lay one behind the other and could not be counted. Right arm and left arm.
FOREARM = {'open': ((0.70, 0.02, 0.71), (-0.80, 0.50, -0.33))}


def turned_arm(at, h, to):
    """The joints of one forearm and its hand, turned about the elbow so that the forearm points that way. Done twice it changes nothing."""
    elbow = np.array(at[f'elbow{h}'], float)
    u, v = unit(np.array(at[f'wrist{h}'], float) - elbow), unit(to)
    axis, c = np.cross(u, v), float(np.dot(u, v))
    k = np.array([[0, -axis[2], axis[1]], [axis[2], 0, -axis[0]], [-axis[1], axis[0], 0]])
    turn = np.eye(3) + k + k @ k / (1 + c)
    out = dict(at)
    for name in [f'wrist{h}', f'palm{h}'] + [f'tip{h}{f}' for f in range(5)] + [f'knuckle{h}{f}' for f in range(4)]:
        out[name] = [round(float(x), 4) for x in elbow + turn @ (np.array(at[name], float) - elbow)]
    out[f'normal{h}'] = [round(float(x), 4) for x in turn @ np.array(at[f'normal{h}'], float)]
    return out

class Grown:
    """Where the joints of each pose of the grown body lie. Those the file does not name are the middles of bands of the smooth skin."""

    def __init__(self, head, arrays):
        low, high = np.array(head['box'][0]), np.array(head['box'][1])
        self.pos = low + arrays['pos0'] * (high - low) / 65535.0
        self.places = head['places']
        self.poses = head['poses']
        part = arrays['part0']
        rest = self.rest = self.pos[self.poses.index('stand')]
        x, y = rest[:, 0], rest[:, 1]
        trunk, legs = np.isin(part, [2, 3]), part == 5
        band = lambda where, at, wide=0.025: np.flatnonzero(where & (np.abs(y - at) < wide))
        self.bands = {
            'pelvis': band(trunk | legs, 0.92), 'waist': band(trunk, 1.08), 'chest': band(trunk, 1.25), 'upper': band(trunk, 1.39), 'collar': band(np.isin(part, [2, 8]), 1.46),
            'hipL': band(legs & (x < -0.01), 0.87), 'hipR': band(legs & (x > 0.01), 0.87), 'kneeL': band(legs & (x < 0), 0.50), 'kneeR': band(legs & (x > 0), 0.50),
            'ankleL': band(np.isin(part, [5, 7]) & (x < 0), 0.11, 0.02), 'ankleR': band(np.isin(part, [5, 7]) & (x > 0), 0.11, 0.02),
        }
        self.head = np.flatnonzero(np.isin(part, [8, 10]) & (y > 1.55))
        self.foot = [np.flatnonzero((part == 7) & (x < 0)), np.flatnonzero((part == 7) & (x > 0))]

    def skeleton(self, pose):
        name = self.poses[pose]
        if name == 'asleep':
            return self.lying()[0]
        if name in FOREARM:
            right, left = FOREARM[name]
            self.places[name] = turned_arm(turned_arm(self.places[name], 1, right), 0, left)
        p, at = self.pos[pose], {k: np.array(v, float) for k, v in self.places[name].items()}
        s = {k: p[v].mean(0) for k, v in self.bands.items()}
        s['head'] = rigid(self.rest[self.head], p[self.head])
        s['feet'] = [rigid(self.rest[f], p[f]) for f in self.foot]
        for h, side in ((0, 'L'), (1, 'R')):
            for k in ('shoulder', 'elbow', 'wrist', 'palm', 'normal'):
                s[k + side] = at[f'{k}{h}']
            s['tips' + side] = [at[f'tip{h}{f}'] for f in range(5)]
            s['knuckles' + side] = [at[f'knuckle{h}{f}'] for f in range(4)]
        return s

    def lying(self):
        """Somebody asleep: the standing one laid on their back, the head to the left, the far knee up. The skeleton and the places of its joints."""
        if hasattr(self, '_lying'):
            return self._lying
        stand = self.skeleton(self.poses.index('stand'))
        was = {k: np.array(v, float) for k, v in self.places['stand'].items()}
        head = np.array(self.places['asleep']['head'])
        # up (to the head) goes to the left, forward (the face) goes up, their right side comes toward the viewer
        turn = np.array([[0.0, -1, 0], [0, 0, 1], [-1, 0, 0]])
        # the head lies where the file's sleeper has it, so that the river and the camera find it there
        over = np.array([head[0] + was['head'][1] - stand['pelvis'][1], 0.098, head[2]]) - turn @ np.array([0, stand['pelvis'][1], stand['pelvis'][2]])
        lay = lambda q: np.asarray(q, float) @ turn.T + over
        flat = {k: (lay(v) if isinstance(v, np.ndarray) else v) for k, v in stand.items() if k != 'head' and k != 'feet'}
        flat['head'] = lambda q: lay(stand['head'](q))
        places = {k: lay(v) for k, v in was.items() if not k.startswith('normal') and k != 'up'}
        places['up'] = turn @ was['up']
        places.update({f'normal{h}': turn @ was[f'normal{h}'] for h in (0, 1)})
        z = lay(stand['pelvis'])[2]
        x = lay(stand['pelvis'])[0]
        feet = []
        for h, side, way in ((0, 'L', 1), (1, 'R', -1)):
            # their left leg lies farther from the viewer (+z): it is the one with the knee up
            hip = np.array([x + 0.045, 0.095, z + way * 0.105])
            if side == 'L':
                knee, ankle = hip + [0.225, 0.305, 0.012], hip + [0.475, 0.012, 0.020]
                sole = np.array([[0.0, 0, 1], [0, 1, 0], [-1, 0, 0]])     # flat on the ground, the toes toward where the legs go
            else:
                knee, ankle = hip + [0.370, -0.022, -0.020], hip + [0.750, -0.030, -0.042]
                sole = turn @ np.array([[1.0, 0, 0], [0, 1, 0], [0, 0, 1]])
            flat['hip' + side], flat['knee' + side], flat['ankle' + side] = hip, knee, ankle
            rest = stand['ankle' + side]
            feet.append(lambda q, a=ankle, r=rest, m=sole, f=stand['feet'][h]: (f(q) - r) @ m.T + a)
            places[f'foot{h}'] = ankle + sole @ (was[f'foot{h}'] - rest)
            # the arms lie beside the body, a little out, the hands turned up
            out = -way                                                       # +1 is away from the viewer for the left arm
            shoulder = flat['shoulder' + side]
            shoulder[1] = 0.092
            elbow = shoulder + [0.288, -0.040, way * 0.105]
            wrist = elbow + [0.250, -0.014, way * 0.032]
            hand_was = [was[f'knuckle{h}{f}'] for f in range(4)] + [was[f'tip{h}{f}'] for f in range(5)] + [was[f'palm{h}']]
            ahead = unit(sum(hand_was[:4]) / 4 - was[f'wrist{h}'])
            normal = across(was[f'normal{h}'], ahead)
            frame = np.stack([ahead, normal, np.cross(ahead, normal)], 1)
            to = unit(wrist - elbow)
            face = across(np.array([0.0, 1, -way * 0.25]), to)
            target = np.stack([to, face, np.cross(to, face)], 1)
            carry = lambda q, f=frame, t=target, w=wrist, o=was[f'wrist{h}']: w + t @ (f.T @ (np.asarray(q, float) - o))
            flat['elbow' + side], flat['wrist' + side] = elbow, wrist
            flat['shoulder' + side] = shoulder
            places[f'shoulder{h}'], places[f'elbow{h}'], places[f'wrist{h}'] = shoulder, elbow, wrist
            for f in range(4):
                places[f'knuckle{h}{f}'] = carry(was[f'knuckle{h}{f}'])
            for f in range(5):
                places[f'tip{h}{f}'] = carry(was[f'tip{h}{f}'])
            places[f'palm{h}'] = carry(was[f'palm{h}'])
            places[f'normal{h}'] = face
            flat['palm' + side], flat['normal' + side] = places[f'palm{h}'], face
            flat['tips' + side] = [places[f'tip{h}{f}'] for f in range(5)]
            flat['knuckles' + side] = [places[f'knuckle{h}{f}'] for f in range(4)]
        flat['feet'] = feet
        self._lying = flat, places
        return self._lying


class Small:
    """The child has one pose: its joints are named in the file or follow from its height."""

    def __init__(self, head, arrays):
        low, high = np.array(head['box'][0]), np.array(head['box'][1])
        self.pos = low + arrays['childPos'] * (high - low) / 65535.0
        self.places = head['places']['child']

    def skeleton(self, pose):
        at = {k: np.array(v, float) for k, v in self.places.items()}
        p = self.pos
        f = float(p[:, 1].max()) / 1.722

        def middle(y, wide=0.015, reach=0.11):
            q = p[(np.abs(p[:, 1] - y) < wide) & (np.abs(p[:, 0]) < reach)]
            return (q.min(0) + q.max(0)) / 2

        # the arms hang close to the child's body: the line of its back is taken from the joints that are named
        hip, nape, shoulder = at['hip'], at['nape'], 0.5 * (at['shoulder0'] + at['shoulder1'])
        collar = np.array([0, nape[1], shoulder[2]])
        upper = np.array([0, shoulder[1] + 0.025 * f, shoulder[2]])
        s = {'pelvis': np.array([0, hip[1] + 0.012 * f, hip[2] - 0.008]), 'waist': hip + (upper - hip) * 0.34, 'chest': hip + (upper - hip) * 0.70, 'upper': upper, 'collar': collar}
        for h, side, sign in ((0, 'L', -1), (1, 'R', 1)):
            s['hip' + side] = np.array([sign * 0.095 * f, 0.87 * f, s['pelvis'][2]])
            foot = at[f'foot{h}']
            s['ankle' + side] = np.array([foot[0], 0.115 * f, foot[2] - 0.035 * f])
            s['knee' + side] = 0.5 * (s['hip' + side] + s['ankle' + side]) + np.array([0, 0, 0.008])
            for k in ('shoulder', 'elbow', 'wrist', 'palm', 'normal'):
                s[k + side] = at[f'{k}{h}']
            s['tips' + side] = [at[f'tip{h}{i}'] for i in range(5)]
            s['knuckles' + side] = [at[f'knuckle{h}{i}'] for i in range(4)]
        top = at['head']
        # a child's head is large for its body; the skull lies round the joint, where the mind is
        s['head'] = lambda q, c=top + np.array([0, 0.022 * f, 0]): (np.asarray(q, float) - np.array([0, 1.634, 0.054])) * (f * 1.38) + c
        s['feet'] = [(lambda q, a=s['ankle' + side], sign=sign: (np.asarray(q, float) - np.array([sign * 0.122, 0.115, 0.01])) * f + a) for side, sign in (('L', -1), ('R', 1))]
        return s


# ---------------------------------------------------------------------------------------------------------------- the net

class Net:
    def __init__(self, plans=None):
        self.points, self.faces, self.ridges = [], [], {}
        # how two rings of unlike number are laced together is settled once, in the standing pose, so that all poses have the same facets
        self.plans, self.first, self.laced = plans if plans is not None else [], plans is None, 0

    def point(self, p):
        self.points.append(np.asarray(p, float))
        return len(self.points) - 1

    def ring(self, ps):
        return [self.point(p) for p in ps]

    def face(self, a, b, c, what, path=255):
        if len({a, b, c}) == 3:
            self.faces.append((a, b, c, what, path))

    def ridge(self, a, b, much=1.0):
        k = (min(a, b), max(a, b))
        self.ridges[k] = max(much, self.ridges.get(k, 0))

    def join(self, one, two, what, path=255, shift=0, turn=True):
        """The band between two rings of as many points each. turn: the diagonals turn about, so that it looks cut and not ruled."""
        n = len(one)
        for i in range(n):
            a, b, c, d = one[i], one[(i + 1) % n], two[(i + 1) % n], two[i]
            if turn and (i + shift) % 2:
                self.face(a, b, c, what, path)
                self.face(a, c, d, what, path)
            else:
                self.face(a, b, d, what, path)
                self.face(b, c, d, what, path)

    def lace(self, one, two, what, path=255):
        """Joins two closed rings that need not have as many points each, by the shortest sides."""
        if self.first:
            a, b = np.array([self.points[i] for i in one]), np.array([self.points[i] for i in two])
            # both as seen from where the second one lies from the first, or along it: they must run the same way round
            turn = lambda r: sum(np.cross(r[i] - r.mean(0), r[(i + 1) % len(r)] - r.mean(0)) for i in range(len(r)))
            back = float(np.dot(turn(a), turn(b))) < 0
            if back:
                b = b[::-1]
            a0, b0 = a - a.mean(0), b - b.mean(0)
            size = (np.linalg.norm(a0, axis=1).mean(), np.linalg.norm(b0, axis=1).mean())
            a0, b0 = a0 / size[0], b0 / size[1]
            n, m = len(a), len(b)
            start = min(range(m), key=lambda j: sum(np.linalg.norm(a0[i] - b0[(j + int(round(i * m / n))) % m]) for i in range(n)))
            steps, k, q = [], 0, 0
            while k < n or q < m:
                first = np.linalg.norm(a0[(k + 1) % n] - b0[(start + q) % m]) if k < n else 1e9
                second = np.linalg.norm(a0[k % n] - b0[(start + q + 1) % m]) if q < m else 1e9
                if first <= second:
                    steps.append(0)
                    k += 1
                else:
                    steps.append(1)
                    q += 1
            self.plans.append((back, start, steps))
        back, start, steps = self.plans[self.laced]
        self.laced += 1
        if back:
            two = two[::-1]
        n, m, k, q = len(one), len(two), 0, 0
        for step in steps:
            if step == 0:
                self.face(one[k % n], one[(k + 1) % n], two[(start + q) % m], what, path)
                k += 1
            else:
                self.face(two[(start + q + 1) % m], two[(start + q) % m], one[k % n], what, path)
                q += 1

    def cap(self, ring, tip, what, path=255):
        """Closes a ring over a point."""
        t = self.point(tip)
        for i in range(len(ring)):
            self.face(ring[i], ring[(i + 1) % len(ring)], t, what, path)
        return t


def circle(centre, side, ahead, wide, front, back, angles, square=1.0):
    """Points round a middle: angle 0 is ahead, 90 to the side; square below 1 gives broader planes."""
    out = []
    for a in angles:
        s, c = np.sin(np.radians(a)), np.cos(np.radians(a))
        s, c = np.sign(s) * abs(s) ** square, np.sign(c) * abs(c) ** square
        out.append(centre + side * (wide * s) + ahead * ((front if c > 0 else back) * c))
    return out


def around(n, turn=0.0):
    return [turn + 360.0 * i / n for i in range(n)]


# ---------------------------------------------------------------------------------------------------------------- the figure

# rows between those of the trunk, round the hips, so that the one colour can give way to the other facet by facet
BETWEEN = {0: (0.918, 1.018), 1: (0.918, 1.018), 2: (0.962,)}

# the trunk: height, half breadth, to the front, to the back, how far its middle lies ahead. A plain jacket: square at the shoulders, in at the waist
TRUNK = [(0.875, 0.162, 0.084, 0.080, -0.004),
         (0.962, 0.162, 0.092, 0.084, 0.000),
         (1.075, 0.138, 0.092, 0.078, 0.012),
         (1.190, 0.146, 0.108, 0.086, 0.016),
         (1.295, 0.176, 0.126, 0.100, 0.016),
         (1.392, 0.182, 0.098, 0.090, 0.006),
         (1.452, 0.094, 0.064, 0.064, 0.002)]
# the head, its right half by name (the left one mirrors it): x out, height, ahead. A brow, one ridge for the nose, a narrow chin, no eyes, no mouth
SKULL = dict(
    crown=(0, 1.752, 0.040), fore=(0, 1.714, 0.126), foreS=(0.054, 1.712, 0.108), brow=(0, 1.668, 0.156), browS=(0.064, 1.670, 0.136),
    nose=(0, 1.598, 0.190), wing=(0.017, 1.596, 0.140), cheek=(0.063, 1.612, 0.112), chin=(0, 1.522, 0.138), chinS=(0.018, 1.527, 0.130),
    jaw=(0.058, 1.566, 0.052), temple=(0.084, 1.660, 0.052), top=(0.064, 1.722, 0.030), back=(0, 1.734, -0.028), backS=(0.058, 1.692, -0.030),
    occ=(0, 1.648, -0.056), occS=(0.062, 1.628, -0.032), nape=(0, 1.576, -0.030), napeS=(0.044, 1.574, -0.012), throat=(0, 1.534, 0.062))
# the facets of the right half for each size of net
FACES = [
    'crown fore foreS, crown foreS top, fore brow foreS, foreS brow browS, brow nose wing, brow wing browS, nose wing chinS, nose chinS chin,'
    'wing cheek chinS, browS wing cheek, browS cheek temple, foreS browS temple, foreS temple top, cheek jaw temple, chinS jaw cheek,'
    'chin chinS throat, chinS jaw throat, crown top back, top backS back, top temple backS, back backS occ, backS occS occ, temple occS backS,'
    'temple jaw occS, occ occS napeS, occ napeS nape, occS jaw napeS, napeS jaw throat, nape napeS throat',
    'crown brow browS, crown browS top, brow nose browS, browS nose cheek, nose chin cheek, cheek chin jaw, browS cheek temple, browS temple top,'
    'cheek jaw temple, chin jaw throat, crown top back, top temple back, back temple occS, back occS occ, temple jaw occS, occ occS nape,'
    'occS jaw nape, nape jaw throat',
    'crown brow browS, crown browS temple, brow nose browS, browS nose chin, browS chin jaw, browS jaw temple, chin jaw throat,'
    'crown temple occ, temple jaw occ, occ jaw throat']
# lit: the brow, the ridge of the nose, the line of the jaw
RIDGES = [('brow', 'browS', 0.9), ('brow', 'nose', 1.0), ('chin', 'chinS', 0.7), ('chinS', 'jaw', 0.9), ('chin', 'jaw', 0.9), ('nose', 'wing', 0.8), ('nose', 'chinS', 0.5)]


def skull(net, move, level):
    """The head as a vessel of glass, few panes, with a front."""
    at = {}

    def corner(name, side):
        x, y, z = SKULL[name]
        key = (name, side if x else 0)
        if key not in at:
            at[key] = net.point(move(np.array([x * side, y, z])))
        return at[key]

    used = set()
    for face in FACES[level].split(','):
        for side in (1, -1):
            names = face.split()
            net.face(*[corner(n, side) for n in (names if side > 0 else names[::-1])], MIND + GLASS, 0)
            used.update(names)
    for a, b, much in RIDGES:
        if a in used and b in used:
            for side in (1, -1):
                net.ridge(corner(a, side), corner(b, side), much)


def figure(skel, level, bulk=1.0, plans=None):
    """level 0: the one in front; 1 farther off; 2 far away. bulk: how thick beside the grown one (the child)."""
    net = Net(plans)
    s = skel
    fine, mid = level == 0, level == 1
    stations = {'pelvis': 0.92, 'waist': 1.08, 'chest': 1.25, 'upper': 1.39, 'collar': 1.46}
    ys, ps = list(stations.values()), [s[k] for k in stations]

    def spine(y):
        k = int(np.clip(np.searchsorted(ys, y) - 1, 0, len(ys) - 2))
        t = (y - ys[k]) / (ys[k + 1] - ys[k])
        return ps[k] + (ps[k + 1] - ps[k]) * t, unit(ps[k + 1] - ps[k])

    hips, shoulders = unit(s['hipR'] - s['hipL']), unit(s['shoulderR'] - s['shoulderL'])
    grown = lambda v: v * bulk
    # where a shoulder is lifted or drawn forward beyond what the back does, the corners of the jacket go with it
    c, up = spine(1.39)
    side = across(shoulders, up)
    reach = float(np.linalg.norm(s['shoulderR'] - s['shoulderL'])) / 2
    pulls = [s['shoulder' + sd] - (c + side * (k * reach) - up * grown(0.026)) for k, sd in ((-1, 'L'), (1, 'R'))]
    # ------------------------------------------------------------------------------------------ the trunk
    levels = TRUNK if fine else [TRUNK[i] for i in ((0, 1, 2, 4, 5, 6) if mid else (0, 2, 4, 5, 6))]
    levels = sorted(levels + [tuple(float(np.interp(y, [t[0] for t in TRUNK], [t[k] for t in TRUNK])) for k in range(5)) for y in BETWEEN[level]])
    angles = [0, 34, 80, 124, 154, 180, 206, 236, 280, 326] if fine else around(8) if mid else around(6)
    rings, frames = [], []
    for y, wide, front, back_, ahead in levels:
        c, up = spine(y)
        side = across(hips + (shoulders - hips) * float(np.clip((y - 0.95) / 0.42, 0, 1)), up)
        fwd = unit(np.cross(side, up))
        # the middle of the smooth skin is not quite where the plain figure wants its middle
        c = c + fwd * (grown(ahead) - float(np.dot(c - spine(y)[0], fwd)))
        places = circle(c, side, fwd, grown(wide), grown(front), grown(back_), angles, 0.82)
        high = float(np.clip((y - 1.19) / 0.20, 0, 1)) * (1.0 if y < 1.42 else 0.35)
        for i, a in enumerate(angles):
            out = np.sin(np.radians(a))
            places[i] = places[i] + pulls[1 if out > 0 else 0] * (high * abs(out) ** 1.5 * 0.85)
        rings.append(net.ring(places))
        frames.append((c, up, side, fwd))
    # the sides between the chest and the top are left open: the arms grow out of them
    front, back = 0, (5 if fine else 4 if mid else 3)
    columns = (1, 2, 3) if fine else (1, 2, 3) if mid else (1, 2)
    chest = len(levels) - 3
    count = len(angles)
    holes = [[count - i for i in columns][::-1], list(columns)]
    open_ = {(k, i) for hole in holes for i in hole[:-1] for k in range(chest, len(rings) - 1)}
    for k in range(len(rings) - 1):
        for i in range(count):
            if (k, i) in open_:
                continue
            a, b, c_, d = rings[k][i], rings[k][(i + 1) % count], rings[k + 1][(i + 1) % count], rings[k + 1][i]
            if fine and (i + k) % 2:
                net.face(a, b, c_, LIFE)
                net.face(a, c_, d, LIFE)
            else:
                net.face(a, b, d, LIFE)
                net.face(b, c_, d, LIFE)
    c, up, side, fwd = frames[0]
    crotch = net.point(c - up * grown(0.088) + fwd * grown(0.006))
    # where each leg comes out of the hips: half of the hem, and the crotch
    thighs = [[rings[0][i % count] for i in range(back, count + 1)] + [crotch], [rings[0][i] for i in range(0, back + 1)] + [crotch]]
    c, up, side, fwd = frames[-1]
    shell = list(rings)
    net.cap(rings[-1], c + up * grown(0.012), LIFE)
    # the spine, and the line of the shoulders from the neck to the arm
    for k in range(1, len(rings) - 1):
        net.ridge(rings[k][back], rings[k + 1][back], 0.5)
    for hole in holes:
        for a, b in zip(hole[:-1], hole[1:]):
            net.ridge(rings[-1][a], rings[-1][b], 0.9)
    # ------------------------------------------------------------------------------------------ the neck and the head
    c, up, side, fwd = frames[-1]
    move = s['head']
    skull(net, move, level)
    neck_n = 8 if fine else 6 if mid else 4
    low = net.ring(circle(c - up * grown(0.012), side, fwd, grown(0.064), grown(0.056), grown(0.058), around(neck_n)))
    high = net.ring([move(p) for p in circle(np.array([0, 1.556, 0.036]), np.array([1.0, 0, 0]), np.array([0, 0, 1.0]), 0.042, 0.044, 0.044, around(neck_n))])
    net.join(low, high, MIND, path=8)
    # ------------------------------------------------------------------------------------------ legs and feet
    leg_n = 6 if fine else 5 if mid else 4
    for h, sd in ((0, 'L'), (1, 'R')):
        hip, knee, ankle = s['hip' + sd].copy(), s['knee' + sd], s['ankle' + sd]
        out = -1 if h == 0 else 1
        hip = hip + frames[0][2] * (out * 0.002)
        one, two = unit(knee - hip), unit(ankle - knee)
        #        middle, way along, half breadth, ahead, behind
        cuts = [(hip + (knee - hip) * 0.20, one, 0.080, 0.080, 0.084), (hip + (knee - hip) * 0.64, one, 0.062, 0.066, 0.058),
                (knee, unit(one + two), 0.053, 0.062, 0.050), (knee + (ankle - knee) * 0.28, two, 0.053, 0.046, 0.066), (knee + (ankle - knee) * 0.68, two, 0.042, 0.040, 0.044),
                (ankle + two * 0.040 * bulk, two, 0.043, 0.044, 0.043)]
        if not fine:
            cuts = [cuts[i] for i in (0, 2, 3, 5)]
        rings = []
        for m, way, wide, front, back_ in cuts:
            x = across(frames[0][2], way)
            rings.append(net.ring(circle(m, x, unit(np.cross(x, way)), grown(wide), grown(front), grown(back_), around(leg_n))))
        net.lace(thighs[h], rings[0], MATTER)
        for k in range(len(rings) - 1):
            net.join(rings[k], rings[k + 1], MATTER, shift=k + h)
        # the shin
        knee_at = 2 if fine else 1
        for k in range(knee_at - 1, len(rings) - 1):
            net.ridge(rings[k][0], rings[k + 1][0], 0.8)
        # the shoe, a wedge
        move = s['feet'][h]
        x0 = out * 0.124
        foot = lambda dx, y, z: move([x0 + out * dx, y, z])
        heel = net.ring([foot(-0.033, 0.008, -0.038), foot(0.033, 0.008, -0.038), foot(0.038, 0.092, -0.018), foot(-0.038, 0.092, -0.018)])
        arch = net.ring([foot(-0.040, 0.006, 0.085), foot(0.054, 0.006, 0.080), foot(0.038, 0.068, 0.060), foot(-0.030, 0.076, 0.062)])
        toe = net.ring([foot(-0.026, 0.004, 0.178), foot(0.050, 0.004, 0.160), foot(0.038, 0.028, 0.162), foot(-0.022, 0.038, 0.176)])
        net.join(heel, arch, MATTER)
        net.join(arch, toe, MATTER)
        for ring in (heel[::-1], toe):
            net.face(ring[0], ring[1], ring[2], MATTER)
            net.face(ring[0], ring[2], ring[3], MATTER)
    # ------------------------------------------------------------------------------------------ arms and hands
    arm_n = 6 if fine else 5 if mid else 4
    ahead_ = frames[-2][3]
    for h, sd in ((0, 'L'), (1, 'R')):
        out = -1 if h == 0 else 1
        sh, el, wr = s['shoulder' + sd], s['elbow' + sd], s['wrist' + sd]
        sh = sh + frames[-2][2] * (out * grown(0.012)) + frames[-2][1] * grown(0.002)
        one, two = unit(el - sh), unit(wr - el)
        normal = unit(s['normal' + sd])
        knuckles, tips = s['knuckles' + sd], s['tips' + sd]
        ahead = unit(sum(knuckles) / 4 - wr)
        normal = across(normal, ahead)
        broad = across(knuckles[0] - knuckles[3], ahead)      # toward the thumb
        #        middle, way along, half breadth, half thickness
        cuts = [(sh + one * grown(0.036), one, 0.056, 0.058), (sh + (el - sh) * 0.34, one, 0.053, 0.055), (sh + (el - sh) * 0.64, one, 0.047, 0.049), (el, unit(one + two), 0.041, 0.044),
                (el + (wr - el) * 0.30, two, 0.047, 0.043), (el + (wr - el) * 0.70, two, 0.037, 0.031), (wr, two, 0.031, 0.022)]
        if not fine:
            cuts = [cuts[i] for i in (0, 1, 3, 4, 6)]
        # round the wrist the ring lies as the hand does (its breadth across the palm), and on the way there it turns into that by and by
        ref = across(ahead_, one)
        rings = []
        x = ref
        for m, way, wide, thick in cuts:
            x = across(x, way)
            rings.append(x)
        x = rings[-1]
        flat = across(np.cross(normal, two), two)
        twist = np.arctan2(float(np.dot(np.cross(x, flat), two)), float(np.dot(x, flat)))
        twist = (twist + np.pi / 2) % np.pi - np.pi / 2
        for k, (m, way, wide, thick) in enumerate(cuts):
            share = max(0.0, (k - (len(cuts) - 4)) / 3.0)
            a = twist * share
            x = rings[k] * np.cos(a) + np.cross(way, rings[k]) * np.sin(a)
            z = np.cross(way, x)
            rings[k] = net.ring([m + x * (grown(wide) * np.cos(np.radians(t))) + z * (grown(thick) * np.sin(np.radians(t))) for t in around(arm_n)])
        hole = holes[h]
        mouth = [shell[chest][i] for i in hole] + [shell[chest + 1][hole[-1]]] + [shell[chest + 2][i] for i in hole[::-1]] + [shell[chest + 1][hole[0]]]
        net.lace(mouth, rings[0], MIND, path=30)
        for k in range(len(rings) - 1):
            path = 40 + int(round(140 * k / (len(rings) - 2)))
            net.join(rings[k], rings[k + 1], MIND, path=path, shift=k + h)
        # the hand
        thick = grown(0.015)
        k0, k3 = knuckles[0], knuckles[3]
        edge = lambda p, t: [p + normal * t, p - normal * t]
        root = wr - ahead * grown(0.012)

        def block(a, b, path):
            ring_a, ring_b = [a[i] for i in (0, 1, 3, 2)], [b[i] for i in (0, 1, 3, 2)]
            net.join(ring_a, ring_b, MIND, path=path, turn=False)

        def lid(ring, path, first):
            r = [ring[i] for i in (0, 1, 3, 2)]
            if first:
                r = r[::-1]
            net.face(r[0], r[1], r[2], MIND, path)
            net.face(r[0], r[2], r[3], MIND, path)

        base = net.ring(edge(root + broad * grown(0.030), thick) + edge(root - broad * grown(0.029), thick * 0.9))
        far = net.ring(edge(k0 + broad * grown(0.012), grown(0.0115)) + edge(k3 - broad * grown(0.011), grown(0.010)))
        block(base, far, 205)
        lid(base, 200, True)
        if fine:
            lid(far, 215, False)
            for f in range(4):
                stick(net, knuckles[f] - ahead * grown(0.010), tips[f], normal, grown(0.0132 if f < 3 else 0.0116), 3, grown(0.005), 215)
            thumb = wr + ahead * grown(0.020) + broad * grown(0.020) + normal * grown(0.004)
            stick(net, thumb, tips[4], normal, grown(0.0185), 2, grown(0.003), 215)
        else:
            end = sum(tips[:4]) / 4
            last = net.ring(edge(end + broad * grown(0.022), grown(0.006)) + edge(end - broad * grown(0.022), grown(0.005)))
            block(far, last, 225)
            lid(last, 230, False)
            thumb = wr + ahead * grown(0.025) + broad * grown(0.022)
            stick(net, thumb, tips[4], normal, grown(0.0155), 1, 0, 215)
    return net


def stick(net, start, end, normal, thick, parts, bend, path):
    """A finger: a prism of three sides in so many parts, its flat side toward the back of the hand, ending in a point."""
    d = unit(end - start)
    up = across(normal, d)
    side = np.cross(d, up)
    long = float(np.linalg.norm(end - start))
    rings = []
    for k in range(parts):
        t = k / parts
        r = thick * (1.0 - 0.34 * t)
        at = start + d * (long * t) - up * (bend * np.sin(np.pi * t))
        rings.append(net.ring([at + up * r, at - up * (0.55 * r) + side * (0.9 * r), at - up * (0.55 * r) - side * (0.9 * r)]))
    for k in range(parts - 1):
        net.join(rings[k], rings[k + 1], MIND, path=path + 8 * k)
    net.cap(rings[-1], end, MIND, path=path + 8 * parts)
    net.cap(rings[0][::-1], start - d * (0.3 * thick), MIND, path=path)


# ---------------------------------------------------------------------------------------------------------------- the small one that walks

def turned(q, pivot, angle):
    """q turned about an axis to the side through pivot: what hangs below swings forward (+z) for a positive angle."""
    v = np.asarray(q, float) - pivot
    c, s = np.cos(angle), np.sin(angle)
    return pivot + np.array([v[0], v[1] * c + v[2] * s, v[2] * c - v[1] * s]) if v.ndim == 1 else pivot + np.stack([v[:, 0], v[:, 1] * c + v[:, 2] * s, v[:, 2] * c - v[:, 1] * s], 1)


def striding(stand, phase):
    """The standing skeleton at one moment of a step: the legs swing about the hips and bend at the knees, the arms swing against them. The left
    leg comes through at phase 0 and lies ahead at a quarter turn; the right one half a turn later. The lower foot is put on the ground."""
    s = dict(stand)
    feet = []
    soles = []
    for h, sd in ((0, 'L'), (1, 'R')):
        at = phase + h * np.pi
        thigh = 0.40 * np.sin(at)
        shin = thigh - 0.06 - 0.85 * max(0.0, np.cos(at)) ** 1.5
        sole = thigh - (thigh - shin) * 0.6
        hip, knee, ankle = stand['hip' + sd], stand['knee' + sd], stand['ankle' + sd]
        k = turned(knee, hip, thigh)
        a = k + turned(ankle - knee, 0.0, shin)
        s['knee' + sd], s['ankle' + sd] = k, a
        foot = lambda q, f=stand['feet'][h], a=a, was=ankle, sole=sole: a + turned(np.asarray(f(q), float) - was, 0.0, sole)
        feet.append(foot)
        x = -0.124 if h == 0 else 0.124
        soles += [foot([x, 0.006, -0.038]), foot([x, 0.006, 0.172])]
        # the arm swings against the leg of its side, the elbow a little bent
        swing = -0.34 * np.sin(at)
        bent = 0.28 + 0.22 * max(0.0, -np.sin(at))
        sh, el, wr = stand['shoulder' + sd], stand['elbow' + sd], stand['wrist' + sd]
        e = turned(el, sh, swing)
        w = e + turned(wr - el, 0.0, swing + bent)
        hand = lambda q, w=w, wr=wr, a=swing + bent: w + turned(np.asarray(q, float) - wr, 0.0, a)
        s['elbow' + sd], s['wrist' + sd], s['palm' + sd] = e, w, hand(stand['palm' + sd])
        s['normal' + sd] = turned(np.asarray(stand['normal' + sd], float), 0.0, swing + bent)
        s['tips' + sd] = [hand(t) for t in stand['tips' + sd]]
        s['knuckles' + sd] = [hand(t) for t in stand['knuckles' + sd]]
    # the whole of it goes down until the lower sole is on the ground: it rises and sinks with the step
    down = np.array([0.0, min(p[1] for p in soles) - 0.006, 0.0])
    for name, v in list(s.items()):
        if name in ('head', 'feet'):
            continue
        s[name] = [np.asarray(q, float) - down for q in v] if isinstance(v, list) else (v if name.startswith('normal') else np.asarray(v, float) - down)
    s['head'] = lambda q, f=stand['head']: f(q) - down
    s['feet'] = [lambda q, f=f: f(q) - down for f in feet]
    return s


def walker(stand):
    """The figure that walks the roads ahead: the same cut as everybody (the head with its brow, the three colours by lot), in the facets of the
    one that stands farther off, standing and at four moments of a stride. PersonRoads glides from one to the next."""
    skeletons = [stand] + [striding(stand, np.pi / 2 * k) for k in range(4)]
    first = figure(skeletons[0], 1, 1.08)
    nets = [first] + [figure(s, 1, 1.08, first.plans) for s in skeletons[1:]]
    points = np.array([n.points for n in nets])
    tri = outward(first, points[0])
    for other in nets:
        assert [f[:3] for f in other.faces] == [f[:3] for f in first.faces], 'the facets of two steps differ'
    facet = np.array([[f[3], f[4]] for f in first.faces])
    ridge = np.zeros((len(tri), 3))
    for i, t in enumerate(tri):
        for k in range(3):
            a, b = int(t[(k + 1) % 3]), int(t[(k + 2) % 3])
            ridge[i, k] = first.ridges.get((min(a, b), max(a, b)), 0)
    facet = lot(tri, facet, points[0], 1.0)
    used = np.unique(tri)
    number = np.full(points.shape[1], -1)
    number[used] = np.arange(len(used))
    return points[:, used], number[tri], facet, ridge


# ---------------------------------------------------------------------------------------------------------------- orientation and writing

def outward(net, place):
    """Turns every facet of each closed piece as its neighbours are turned, and the piece so that it looks outward."""
    tri = [f[:3] for f in net.faces]
    edges = {}
    for i, t in enumerate(tri):
        for k in range(3):
            a, b = t[k], t[(k + 1) % 3]
            edges.setdefault((min(a, b), max(a, b)), []).append((i, a < b))
    turned = [None] * len(tri)
    for start in range(len(tri)):
        if turned[start] is not None:
            continue
        turned[start], piece, stack = False, [start], [start]
        while stack:
            i = stack.pop()
            t = tri[i]
            for k in range(3):
                a, b = t[k], t[(k + 1) % 3]
                for j, way in edges[(min(a, b), max(a, b))]:
                    if j != i and turned[j] is None:
                        # two neighbours run along their side in opposite ways
                        turned[j] = turned[i] ^ (way == (a < b))
                        piece.append(j)
                        stack.append(j)
        middle = place[[v for i in piece for v in tri[i]]].mean(0)
        volume = 0.0
        for i in piece:
            a, b, c = (place[v] - middle for v in tri[i])
            volume += float(np.dot(a, np.cross(b, c))) * (-1 if turned[i] else 1)
        if volume < 0:
            for i in piece:
                turned[i] = not turned[i]
    return np.array([(t[0], t[2], t[1]) if f else t for t, f in zip(tri, turned)])


def rims(tri):
    """How many sides of facets do not have exactly one neighbour: a closed net has none."""
    e = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]])
    _, count = np.unique(np.sort(e, 1), axis=0, return_counts=True)
    return int((count != 2).sum())


GOLDEN = 0.6180339887


def lot(tri, facet, rest, size):
    """The three tiers of a body are not garments: round the hips (25 cm) and round neck and shoulders (12 cm) each facet takes one of the two
    colours by lot, the chance changing with height or with how far the other colour is. Each facet keeps one pure colour."""
    middle = rest[tri].mean(1)
    tier = facet[:, 0] & 3
    new = tier.copy()

    def draw(which, chance, seed):
        # in the order of the heights, each the golden step on from the last: neighbours never draw alike
        order = which[np.lexsort((middle[which, 0], np.round(middle[which, 1] / (0.02 * size))))]
        u = (seed + GOLDEN * np.arange(len(order))) % 1.0
        return order, u < chance[order]

    hips = np.flatnonzero((tier != MIND) & (np.abs(middle[:, 1] - 0.905 * size) < 0.125 * size))
    chance = np.clip((middle[:, 1] - 0.780 * size) / (0.250 * size), 0, 1)
    order, up = draw(hips, chance, 0.37)
    new[order] = np.where(up, LIFE, MATTER)
    # how far from the other colour: mind above and outward, life within
    high = (middle[:, 1] > 1.20 * size) & (np.abs(middle[:, 0]) < 0.34 * size) & ((facet[:, 0] & GLASS) == 0)
    signed = np.full(len(tri), 9.0)
    for one, other, sign in ((MIND, LIFE, 1), (LIFE, MIND, -1)):
        corners = rest[np.unique(tri[tier == other])]
        for i in np.flatnonzero(high & (tier == one)):
            signed[i] = sign * np.linalg.norm(corners - middle[i], axis=1).min()
    band = np.flatnonzero(high & (np.abs(signed) < 0.066 * size))
    order, mind = draw(band, np.clip(0.5 + signed / (0.12 * size), 0, 1), 0.11)
    new[order] = np.where(mind, MIND, LIFE)
    facet[:, 0] = (facet[:, 0] & ~3) | new
    return facet


def loose(tri, facet, ridge, points, names, size):
    """Toward what may come some facets sit a little loose: brow, chest, forearms, hands. Each is a copy that the shader lets stand off and
    breathe; the body under it stays closed."""
    rest = points[names.index('stand')]
    open_ = points[names.index('open')]

    def facing(p):
        n = np.cross(p[tri[:, 1]] - p[tri[:, 0]], p[tri[:, 2]] - p[tri[:, 0]])
        return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)

    middle, out = rest[tri].mean(1), facing(rest)
    there, ahead = open_[tri].mean(1), facing(open_) @ unit((0, 0.55, 0.83))
    path, what = facet[:, 1], facet[:, 0]
    chosen = []

    def take(which, many, want, clear=0.052):
        """So many of them, those that face most that way, no two close together."""
        picked = []
        for i in sorted(np.flatnonzero(which), key=lambda i: -want[i]):
            if all(np.linalg.norm(middle[i] - middle[j]) > clear * size for j in picked):
                picked.append(i)
            if len(picked) == many:
                break
        chosen.extend(picked)

    brow = (what & GLASS > 0) & (out[:, 2] > 0.35) & (middle[:, 1] > 1.645 * size) & (middle[:, 1] < 1.70 * size) & (middle[:, 2] > 0.10 * size)
    take(brow, 4, out[:, 2], 0.028)
    chest = (what & GLASS == 0) & (path == 255) & (out[:, 2] > 0.45) & (middle[:, 1] > 1.12 * size) & (middle[:, 1] < 1.44 * size)
    # spread over the breast, not one bib
    take(chest, 6, out[:, 2] + 0.6 * np.sin(61 * middle[:, 0] + 47 * middle[:, 1]), 0.10)
    for side in (-1, 1):
        arm = (middle[:, 0] * side > 0.14) & (path != 255)
        take(arm & (path >= 112) & (path < 182), 5, ahead)
        take(arm & (path >= 200), 3, ahead)
    copies = facet[chosen].copy()
    # the facet it left lies in shadow, so that one sees that the plate is off the body; glass has nothing to shade
    facet = facet.copy()
    facet[chosen, 0] |= np.where(facet[chosen, 0] & GLASS, 0, SOCKET).astype(facet.dtype)
    copies[:, 0] = (copies[:, 0] & ~GLASS) | LOOSE
    print(f'  {len(chosen)} stand off')
    return np.concatenate([tri, tri[chosen]]), np.concatenate([facet, copies]), np.concatenate([ridge, np.full((len(chosen), 3), 0.55)])


def cut(skeletons, level, bulk=1.0):
    stand = min(3, len(skeletons) - 1)
    first = figure(skeletons[stand], level, bulk)
    nets = [first if k == stand else figure(s, level, bulk, first.plans) for k, s in enumerate(skeletons)]
    points = np.array([n.points for n in nets])
    tri = outward(first, points[stand])
    for other in nets:
        assert [f[:3] for f in other.faces] == [f[:3] for f in first.faces], 'the facets of two poses differ'
    facet = np.array([[f[3], f[4]] for f in first.faces])
    ridge = np.zeros((len(tri), 3))
    for i, t in enumerate(tri):
        for k in range(3):
            a, b = int(t[(k + 1) % 3]), int(t[(k + 2) % 3])
            ridge[i, k] = first.ridges.get((min(a, b), max(a, b)), 0)
    facet = lot(tri, facet, points[stand], bulk if bulk < 0.9 else 1.0)
    used = np.unique(tri)
    number = np.full(points.shape[1], -1)
    number[used] = np.arange(len(used))
    return points[:, used], number[tri], facet, ridge


def look(out, head, path):
    """Every pose from before, behind and two sides, drawn about as the app lights it, to find facets that fold over."""
    from PIL import Image, ImageDraw
    poses = head['poses']
    low, high = np.array(head['box'][0]), np.array(head['box'][1])
    colour = np.array([[255, 40, 30], [50, 235, 75], [65, 120, 255]])
    lamp = unit((-0.62, 0.55, -0.56))
    wide, tall = 300, 560
    pic = Image.new('RGB', (wide * 12, tall * 4), (5, 6, 10))
    pen = ImageDraw.Draw(pic)
    for k in range(len(poses) + 1):
        for row, yaw in enumerate((180, 0, 115, -60)):
            net = '0' if k < len(poses) else '3'
            t, f = out['cutTri' + net].astype(int), out['cutFacet' + net]
            p = out['cutPos' + net]
            p = low + p[min(k, len(p) - 1)] * (high - low) / 65535
            a = np.radians(yaw)
            turn = np.array([[np.cos(a), 0, -np.sin(a)], [0, 1, 0], [np.sin(a), 0, np.cos(a)]])
            centre = (p.max(0) + p.min(0)) / 2
            v = (p - [centre[0], 0, centre[2]]) @ turn.T
            n = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
            n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
            scale = 290
            at = np.stack([k * wide + wide / 2 + v[:, 0] * scale, row * tall + tall - 30 - v[:, 1] * scale], 1)
            for i in np.argsort(-v[t].mean(1)[:, 2]):
                if n[i, 2] > 0:
                    continue
                tone = 0.07 + 0.8 * max(0.0, float(n[i] @ lamp)) ** 3 + 0.1 * (1 + n[i, 2]) ** 2
                base = colour[f[i, 0] & 3]
                pen.polygon([tuple(x) for x in at[t[i]]], fill=tuple(int(min(255, x * tone)) for x in base), outline=tuple(int(min(255, x * (tone + 0.12))) for x in base))
        pen.text((k * wide + 8, 8), poses[k] if k < len(poses) else 'child', fill=(230, 230, 230))
    pic.save(path)


def make(head, arrays):
    grown, small = Grown(head, arrays), Small(head, arrays)
    adults = [grown.skeleton(p) for p in range(len(head['poses']))]
    child = [small.skeleton(0)]
    tall = float(small.pos[:, 1].max()) / float(grown.rest[:, 1].max())
    low, high = np.array(head['box'][0]), np.array(head['box'][1])
    out = {}
    for name, skeletons, level, bulk in (('0', adults, 0, 1.0), ('1', adults, 1, 1.0), ('2', adults, 2, 1.04), ('3', child, 1, tall * 1.04)):
        points, tri, facet, ridge = cut(skeletons, level, bulk)
        print(f'net {name}: {len(tri)} facets, {points.shape[1]} corners, {rims(tri)} open sides')
        if name in ('0', '1'):
            tri, facet, ridge = loose(tri, facet, ridge, points, head['poses'], 1.0)
        out['cutPos' + name] = np.clip(np.round((points - low) / (high - low) * 65535), 0, 65535)
        out['cutTri' + name] = tri
        out['cutFacet' + name] = facet
        out['cutRidge' + name] = np.round(ridge * 255)
    points, tri, facet, ridge = walker(adults[head['poses'].index('stand')])
    print(f'net 4 (walks): {len(tri)} facets, {points.shape[1]} corners')
    out['cutPos4'] = np.clip(np.round((points - low) / (high - low) * 65535), 0, 65535)
    out['cutTri4'] = tri
    out['cutFacet4'] = facet
    out['cutRidge4'] = np.round(ridge * 255)
    return out


def main():
    args = sys.argv[1:]
    picture = args.pop(args.index('--look') + 1) if '--look' in args else None
    args = [a for a in args if a != '--look']
    path = args[0] if args else FILE
    head, arrays = read(path)
    made = make(head, arrays)
    # where the sleeper's joints lie now: the app reads them there
    at = Grown(head, arrays).lying()[1]
    for name in head['places']['asleep']:
        if name in at:
            head['places']['asleep'][name] = [round(float(v), 4) for v in at[name]]
    keep = [n for n in head['arrays'] if n in SOURCE or n.startswith('handCut')]
    head['arrays'] = {n: head['arrays'][n] for n in keep}
    for name, a in made.items():
        head['arrays'][name] = dict(type='ushort' if name[:6] in ('cutPos', 'cutTri') else 'byte')
    head.pop('levels', None)
    arrays.update(made)
    write(path, head, arrays)
    print(os.path.getsize(path) // 1024, 'KB in', path)
    if picture:
        look(made, head, picture)


if __name__ == '__main__':
    main()
