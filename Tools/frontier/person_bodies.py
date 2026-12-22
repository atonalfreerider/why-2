#!/usr/bin/env python3
"""The nets of the bodies in the river (Assets/Resources/Data/frontier/person-bodies.bytes).

The sketch baked one grown body in eleven poses, a child and a hand. Its fine net is made of four pieces (trunk, head, two hands) that only
touch, and its two coarse ones were thinned piece by piece, so that from afar one saw through a gap at the neck and at the wrists. This takes
the fine net, sews the pieces together, smooths the folds at the hips of the one who lies asleep, and thins it anew for the two coarse ones.
Every point of a coarse net is a point of the fine one, so all poses follow by themselves.

  python3 Tools/frontier/person_bodies.py FROM.bytes [TO.bytes]
"""
import heapq, json, struct, sys
import numpy as np

TYPES = {'ushort': '<u2', 'sbyte': 'i1', 'byte': 'u1'}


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


def rims(tri):
    """The open edges of a net as closed rings of points, each in its order."""
    e = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]])
    _, inverse, count = np.unique(np.sort(e, 1), axis=0, return_inverse=True, return_counts=True)
    near = {}
    for a, b in e[count[inverse.ravel()] == 1]:
        near.setdefault(int(a), []).append(int(b))
        near.setdefault(int(b), []).append(int(a))
    out, seen = [], set()
    for start in near:
        if start in seen:
            continue
        ring, now = [start], start
        seen.add(start)
        while True:
            step = [k for k in near[now] if k not in seen]
            if not step:
                break
            now = step[0]
            ring.append(now)
            seen.add(now)
        out.append(ring)
    return out


def sew(tri, place):
    """Closes the gap between every two rims that lie at one another with a band of triangles."""
    rings = rims(tri)
    middle = [place[r].mean(0) for r in rings]
    more, left = [], set(range(len(rings)))
    while len(left) > 1:
        i, j = min(((a, b) for a in left for b in left if a < b), key=lambda q: np.linalg.norm(middle[q[0]] - middle[q[1]]))
        if np.linalg.norm(middle[i] - middle[j]) > 0.08:
            break
        left -= {i, j}
        a, best = rings[i], None
        for other in (rings[j], rings[j][::-1]):
            for turn in range(len(other)):
                b = other[turn:] + other[:turn]
                n, m, k, q, long, band = len(a), len(b), 0, 0, 0.0, []
                if np.linalg.norm(place[a[0]] - place[b[0]]) > 0.06:
                    continue
                while k < n or q < m:
                    one = np.linalg.norm(place[a[(k + 1) % n]] - place[b[q % m]]) if k < n else 9
                    two = np.linalg.norm(place[a[k % n]] - place[b[(q + 1) % m]]) if q < m else 9
                    if one <= two:
                        band.append((a[k % n], a[(k + 1) % n], b[q % m]))
                        long += one
                        k += 1
                    else:
                        band.append((b[q % m], b[(q + 1) % m], a[k % n]))
                        long += two
                        q += 1
                if best is None or long < best[0]:
                    best = (long, band)
        more += best[1]
    return np.concatenate([tri, np.array(more, int)]) if more else tri, len(more)


def normals(place, tri):
    n = np.zeros_like(place)
    across = np.cross(place[tri[:, 1]] - place[tri[:, 0]], place[tri[:, 2]] - place[tri[:, 0]])
    for c in range(3):
        np.add.at(n, tri[:, c], across)
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


def unfold(rest, bent, tri, where, times=40):
    """Where a limb is bent far the skin folds: both poses are smoothed, and the bent one gets back the detail the other lost (delta mush)."""
    e = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]])
    e = np.unique(np.concatenate([e, e[:, ::-1]]), axis=0)
    a, b = e[:, 0], e[:, 1]
    count = np.maximum(np.bincount(a, minlength=len(rest)), 1).astype(float)[:, None]

    def mean(v):
        s = np.zeros_like(rest)
        np.add.at(s, a, v)
        return s / count

    def soft(x):
        for _ in range(times):
            x = x + 0.5 * where[:, None] * (mean(x[b]) - x)
        return x

    def frames(x):
        n, d = normals(x, tri)[a], x[b] - x[a]
        t = d - n * (n * d).sum(1, keepdims=True)
        t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9)
        return np.stack([t, np.cross(n, t), n], 2)

    r, s = soft(rest), soft(bent)
    lost = rest - r
    back = mean(np.einsum('kij,klj,kl->ki', frames(s), frames(r), lost[a]))
    long = np.linalg.norm(lost, axis=1) / np.maximum(np.linalg.norm(back, axis=1), 1e-9)
    return s + back * np.clip(long, 0, 1.6)[:, None]


def thin(tri, places, want, slack=0.2):
    """Takes points away one at a time, always the one that is missed least in all the poses given, until `want` are left (Garland, Heckbert)."""
    tri = [tuple(map(int, t)) for t in tri]
    count = places.shape[1]
    alive = [True] * len(tri)
    of = [set() for _ in range(count)]
    for i, t in enumerate(tri):
        for p in t:
            of[p].add(i)
    Q = np.zeros((count, len(places), 4, 4))
    for q, place in enumerate(places):
        t = np.array(tri)
        n = np.cross(place[t[:, 1]] - place[t[:, 0]], place[t[:, 2]] - place[t[:, 0]])
        area = np.linalg.norm(n, axis=1) + 1e-15
        n /= area[:, None]
        plane = np.concatenate([n, -(n * place[t[:, 0]]).sum(1, keepdims=True)], 1)
        k = plane[:, :, None] * plane[:, None, :] * (area / 2)[:, None, None]
        for c in range(3):
            np.add.at(Q[:, q], t[:, c], k)
    H = np.concatenate([places, np.ones((len(places), count, 1))], 2).transpose(1, 0, 2)  # point, pose, 4

    def near(p):
        return {k for i in of[p] for k in tri[i]} - {p}

    def cost(a, b):  # a goes, b stays
        s = Q[a] + Q[b]
        return float(np.einsum('qi,qij,qj->', H[b], s, H[b])) + 1e-7 * float(((places[:, a] - places[:, b]) ** 2).sum())

    heap, stamp = [], [0] * count
    there = [bool(of[p]) for p in range(count)]
    for a in range(count):
        for b in near(a):
            heap.append((cost(a, b), a, b, 0, 0))
    heapq.heapify(heap)
    left = sum(there)
    while left > want and heap:
        c, a, b, sa, sb = heapq.heappop(heap)
        if not there[a] or not there[b] or stamp[a] != sa or stamp[b] != sb:
            continue
        ring = near(a)
        if len(ring & near(b)) != 2:
            continue
        ok = True
        moved = [i for i in of[a] if b not in tri[i]]
        for i in moved:
            t = tri[i]
            old, new = places[:, list(t)], places[:, [b if p == a else p for p in t]]
            n0, n1 = np.cross(old[:, 1] - old[:, 0], old[:, 2] - old[:, 0]), np.cross(new[:, 1] - new[:, 0], new[:, 2] - new[:, 0])
            l0, l1 = np.linalg.norm(n0, axis=1), np.linalg.norm(n1, axis=1)
            if (l1 < 1e-9).any() or ((n0 * n1).sum(1) < slack * l0 * l1).any():
                ok = False
                break
        if not ok:
            continue
        for i in list(of[a]):
            t = tri[i]
            for p in t:
                of[p].discard(i)
            if b in t:
                alive[i] = False
                continue
            tri[i] = tuple(b if p == a else p for p in t)
            for p in tri[i]:
                of[p].add(i)
        there[a] = False
        Q[b] += Q[a]
        left -= 1
        stamp[b] += 1
        for k in near(b):
            heapq.heappush(heap, (cost(b, k), b, k, stamp[b], stamp[k]))
            heapq.heappush(heap, (cost(k, b), k, b, stamp[k], stamp[b]))
    keep = np.array([p for p in range(count) if there[p]])
    number = np.full(count, -1)
    number[keep] = np.arange(len(keep))
    return number[np.array([t for i, t in enumerate(tri) if alive[i]])], keep


def main():
    source = sys.argv[1]
    to = sys.argv[2] if len(sys.argv) > 2 else source
    head, a = read(source)
    low, high = np.array(head['box'][0]), np.array(head['box'][1])
    pos = low + a['pos0'] * (high - low) / 65535.0
    poses = {n: i for i, n in enumerate(head['poses'])}
    fine, bands = sew(a['tri0'].astype(int), pos[poses['open']])
    print(f'fine: {len(a["tri0"])} triangles, {bands} more close it, {len(rims(fine))} rims left')
    a['tri0'] = fine
    lies, rest = poses['asleep'], pos[poses['stand']]
    where = np.isin(a['part0'], [2, 5]) * np.clip((1.16 - rest[:, 1]) / 0.16, 0, 1) * np.clip((rest[:, 1] - 0.12) / 0.12, 0, 1)
    pos[lies] = unfold(rest, pos[lies], fine, where)
    a['pos0'][lies] = np.round((pos[lies] - low) / (high - low) * 65535)
    a['nrm0'][lies] = np.where(where[:, None] > 0, np.round(normals(pos[lies], fine) * 127), a['nrm0'][lies])
    look = pos[[poses['open'], poses['stand'], poses['work0'], poses['asleep']]]
    for level, want in ((1, 2700), (2, 1300)):
        tri, keep = thin(fine, look, want)
        print(f'net {level}: {len(tri)} triangles, {len(keep)} points, {len(rims(tri))} rims')
        a[f'tri{level}'] = tri
        for name in ('pos', 'nrm'):
            a[f'{name}{level}'] = a[f'{name}0'][:, keep]
        for name in ('tier', 'part'):
            a[f'{name}{level}'] = a[f'{name}0'][keep]
    child, bands = sew(a['childTri'].astype(int), low + a['childPos'] * (high - low) / 65535.0)
    print(f'child: {bands} more close it, {len(rims(child))} rims left')
    a['childTri'] = child
    write(to, head, a)


if __name__ == '__main__':
    main()
