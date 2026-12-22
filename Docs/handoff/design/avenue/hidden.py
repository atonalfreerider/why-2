"""How much of each Tree one sees in each form of the sketch: the leaves of every crown are thrown on a screen of 1600 x 900 (or 540 x 960) with everything that stands before them.
Run after make.py: python3 hidden.py. Views and forms are those of page.html."""
import base64
import math
import os
import re
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
page = open(HERE + 'avenue.html', encoding='utf-8').read()
raw = np.frombuffer(base64.b64decode(re.search(r'atob\("([^"]+)"', page)[1]), dtype=[('p', '<i2', 4), ('c', 'u1', 4)])
steps = [float(v) for v in re.search(r'steps=\[([^\]]+)\]', page)[1].split(',')]
P = raw['p'].astype(float) / [2500, 2500, 2500, 25000]
size, kind = raw['c'][:, 1] / 100, raw['c'][:, 2]
YEARS = [1900, 1929, 1955, 1980, 2000, 2015, 2026]
VIEWS = dict(re.findall(r"^ (\w+):\{name:'[^']+',(form:.*?),say:", page, re.M))


def order(t):
    i = np.clip(np.searchsorted(steps, t) - 1, 0, 7)
    s = np.array(steps)
    return i + (t - s[i]) / (s[i + 1] - s[i])


def stand(form):
    x, y, z, t = P.T
    k = order(t) - 6
    if form == 0:
        return np.column_stack([x, y, z + (t - 1) * 46])
    if form == 1:
        return np.column_stack([x + k * 8.4, y, z])
    if form == 4:
        return np.column_stack([x + (t - 1) * 103, y, z])
    a, r, c = (k * .62, 15 - z, 15) if form == 2 else ((t - 1) * 103 / 45, 45 - z, 45)
    return np.column_stack([x * np.cos(a) + r * np.sin(a), y, x * np.sin(a) - r * np.cos(a) + c])


def seen(view, W, H):
    v = VIEWS[view]
    num = lambda n: float(re.search(n + r':(-?[\d.]+)', v)[1])
    at = np.array([float(q) for q in re.search(r'at:\[([^\]]+)\]', v)[1].split(',')])
    yaw, lift, far = num('yaw'), num('lift'), num('far') * ((float(up[1]) if (up := re.search(r'up:([\d.]+)', v)) else 1.75) if H > W else 1)
    F = np.array([math.sin(yaw) * math.cos(lift), math.sin(lift), math.cos(yaw) * math.cos(lift)])
    X = np.array([F[2], 0, -F[0]]) / math.hypot(F[0], F[2])
    Y = np.cross(F, X)
    use = ~np.isin(kind, [5, 6, 8]) & ~((kind == 4) & (P[:, 3] < 1.06) & (num('form') > 2.5)) & ~((kind == 4) & (R.random(len(kind)) > (.62 if view != 'front' else 0)))
    if 'only:1' in page.split(' ' + view + ':{')[1].split('}')[0]:
        use &= np.abs(P[:, 3] - 1) < .0008
    q = stand(num('form')) - at
    depth = far - q @ F
    f = 1 / math.tan(.42)
    px, py = (f * H / W * (q @ X) / depth + 1) / 2 * W, (1 - f * (q @ Y) / depth) / 2 * H
    use &= depth > .5
    on = use & (px > 0) & (px < W) & (py > 0) & (py < H)
    small = np.where((kind == 2) | (kind == 3), 1, 1.7)
    d = np.clip(.062 * H * size / np.maximum(depth, .1), small, 26)
    buf, who = np.full((H, W), np.inf), np.full((H, W), -1)
    for i in np.flatnonzero(on):
        r = d[i] / 2
        x0, x1, y0, y1 = int(max(0, px[i] - r)), int(min(W - 1, px[i] + r)), int(max(0, py[i] - r)), int(min(H - 1, py[i] + r))
        part = buf[y0:y1 + 1, x0:x1 + 1]
        m = depth[i] < part
        part[m] = depth[i]
        who[y0:y1 + 1, x0:x1 + 1][m] = i
    alive = np.zeros(len(P), bool)
    alive[who[who >= 0]] = True
    out = []
    for y in YEARS:
        mine = (kind == 0) & (np.abs(P[:, 3] - (y - 1900) / 126) < .0008)
        high = np.ptp(py[mine & on]) if (mine & on).any() else 0
        # clear: seen, and nothing of another Tree within 6 dots before or behind it (a thing one can tell apart)
        out.append((100 * (mine & on).sum() / mine.sum(), 100 * alive[mine].sum() / mine.sum(), high, clear(who, mine)))
    return out


def clear(who, mine):
    """share of this Tree's dots on the screen with no leaf of another Tree within six dots"""
    w = np.where(who >= 0, who, 0)
    my = (who >= 0) & mine[w]
    other = (who >= 0) & (kind[w] == 0) & ~mine[w]
    c = np.pad(other.astype(int).cumsum(0).cumsum(1), ((1, 0), (1, 0)))
    H, W = who.shape
    yy, xx = np.nonzero(my)
    if not len(yy):
        return 0
    a, b, c0, d = np.maximum(yy - 6, 0), np.minimum(yy + 7, H), np.maximum(xx - 6, 0), np.minimum(xx + 7, W)
    n = c[b, d] - c[a, d] - c[b, c0] + c[a, c0]
    return 100 * (n == 0).mean()


if __name__ == '__main__':
    for W, H in ((1600, 900), (540, 960)):
        print(f'\n{W} x {H}: of the leaves of each Tree, on the screen / not covered; of what is seen, free of other Trees; height in dots')
        for v in ('front', 'three', 'side', 'past', 'row', 'round', 'above', 'bow', 'far', 'line'):
            R = np.random.default_rng(1)
            print(f'{v:6}', '  '.join(f'{y}: {a:3.0f}/{b:3.0f} {c:3.0f} {h:3.0f}' for y, (a, b, h, c) in zip(YEARS, seen(v, W, H))))
