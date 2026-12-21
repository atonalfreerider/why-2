#!/usr/bin/env python3
"""The ground of the frontier: twenty lands cut from NASA's night picture, each drawn as large as its population, with the high ground
where the lights are brightest. Writes Assets/Resources/Data/frontier/ground.bytes (two 16-bit fields per tile) and land.json (tiles, places).

What the ground stores is not a height but a rank: t = -log10(share of the land's people who own more). t = 1: one in ten owns more; t = 2: one in a
hundred. The app turns the rank into money with the land's own wealth curve for the year shown, so the same ground rises and sinks with time.

    python3 Tools/frontier/land.py [--fields] [preview.png]
"""
import json
import os
import sys
import zlib

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
from cities import CITIES  # noqa: E402
from shapes import TILES  # noqa: E402

PICTURE = os.path.join(ROOT, "Assets/Resources/Data/pictures/earth-at-night-2012.jpg")
OUT = os.path.join(ROOT, "Assets/Resources/Data/frontier")
N = 320                    # texels a side of a tile
LAND_PER_MILLION = np.pi * .030 ** 2   # square world units of land for a million people, the same everywhere
MARGIN = .16               # world units of sea kept round a land in its tile (the shore's glow, the water's depth)
YEARS = list(range(1980, 2051, 10))


# ---------------------------------------------------------------- the picture
def picture():
    a = np.asarray(Image.open(PICTURE).convert("RGB")).astype(np.float32)
    land = np.maximum((a[..., 2] - 27.5) / 7.5, (a[..., 1] - 2.6) / 4.5)      # sea is (0, 2, 27); the darkest land about (2, 5, 35)
    light = np.log1p(np.clip(a[..., 0] - .20 * a[..., 2] - 2, 0, None))
    return np.clip(land, 0, 1.6), light


def sample(f, lon, lat):
    x, y = (lon + 160) * 3 - .5, (90 - lat) * 3 - .5
    x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - x0, y - y0
    # cubic weights keep the coast round between the picture's coarse pixels
    w = lambda t: [((-.5 * t + 1) * t - .5) * t, (1.5 * t - 2.5) * t * t + 1, ((-1.5 * t + 2) * t + .5) * t, (.5 * t - .5) * t * t]
    wx, wy = w(fx), w(fy)
    out = np.zeros_like(x, dtype=np.float32)
    h, wd = f.shape
    for j in range(4):
        for i in range(4):
            out += wy[j] * wx[i] * f[np.clip(y0 + j - 1, 0, h - 1), np.clip(x0 + i - 1, 0, wd - 1)]
    return out


# ---------------------------------------------------------------- projection: Lambert azimuthal equal-area about the land's centre
def forward(lon, lat, c):
    l, p, l0, p0 = np.radians(lon), np.radians(lat), np.radians(c[0]), np.radians(c[1])
    k = np.sqrt(2 / np.maximum(1 + np.sin(p0) * np.sin(p) + np.cos(p0) * np.cos(p) * np.cos(l - l0), 1e-9))
    return k * np.cos(p) * np.sin(l - l0), k * (np.cos(p0) * np.sin(p) - np.sin(p0) * np.cos(p) * np.cos(l - l0))


def inverse(x, y, c):
    l0, p0 = np.radians(c[0]), np.radians(c[1])
    r = np.maximum(np.hypot(x, y), 1e-12)
    a = 2 * np.arcsin(np.clip(r / 2, 0, 1))
    p = np.arcsin(np.clip(np.cos(a) * np.sin(p0) + y * np.sin(a) * np.cos(p0) / r, -1, 1))
    l = l0 + np.arctan2(x * np.sin(a), r * np.cos(p0) * np.cos(a) - y * np.sin(p0) * np.sin(a))
    return np.degrees(l), np.degrees(p)


# ---------------------------------------------------------------- fields
def vnoise(X, Y, seed, octaves=5, freq=1.0, ridged=False):
    tot, amp, norm = np.zeros_like(X, dtype=np.float32), 1.0, 0.0
    prev = 1.0
    for o in range(octaves):
        g = np.random.default_rng(seed * 131 + o).random((256, 256)).astype(np.float32)
        a = .7 + 1.9 * o                       # every octave turned: value noise shows its grid otherwise
        x, y = (X * np.cos(a) - Y * np.sin(a)) * freq, (X * np.sin(a) + Y * np.cos(a)) * freq
        xi, yi = np.floor(x).astype(int), np.floor(y).astype(int)
        fx, fy = x - xi, y - yi
        fx, fy = fx * fx * fx * (fx * (fx * 6 - 15) + 10), fy * fy * fy * (fy * (fy * 6 - 15) + 10)
        v = lambda a, b: g[(yi + b) & 255, (xi + a) & 255]
        n = (v(0, 0) * (1 - fx) + v(1, 0) * fx) * (1 - fy) + (v(0, 1) * (1 - fx) + v(1, 1) * fx) * fy
        if ridged:
            n = (1 - np.abs(2 * n - 1)) ** 2 * prev
            prev = np.clip(n * 1.6, 0, 1)
        tot += amp * n
        norm += amp
        amp *= .5
        freq *= 2.03
    return tot / norm


def blur(a, s):
    r = max(1, int(np.ceil(3 * s)))
    k = np.exp(-.5 * (np.arange(-r, r + 1) / s) ** 2)
    k /= k.sum()
    p = np.pad(a, ((r, r), (0, 0)), mode="edge")
    a = sum(k[i] * p[i:i + a.shape[0]] for i in range(2 * r + 1))
    p = np.pad(a, ((0, 0), (r, r)), mode="edge")
    return sum(k[i] * p[:, i:i + a.shape[1]] for i in range(2 * r + 1))


def distance(mask, cell):
    """Distance to the coast in world units, positive on land (exact squared distance, one axis after the other)."""
    def edt(m):
        inf = 1e6
        f = np.where(m, 0.0, inf)
        n = f.shape[0]
        i = np.arange(n)
        up = np.full(f.shape, inf)
        last = np.full(f.shape[1], -inf)
        for y in range(n):
            last = np.where(m[y], y, last)
            up[y] = np.minimum(up[y], y - last)
        last = np.full(f.shape[1], inf)
        for y in range(n - 1, -1, -1):
            last = np.where(m[y], y, last)
            up[y] = np.minimum(up[y], last - y)
        g = np.minimum(up, 1e4) ** 2
        out = np.empty_like(g)
        dx = (i[:, None] - i[None]) ** 2
        for y in range(n):
            out[y] = (g[y][None] + dx).min(1)
        return np.sqrt(out)
    return (edt(~mask) - edt(mask)) * cell


def largest_parts(m, keep=.004):
    """Drops specks (islands under a share of the land) that would only read as noise."""
    lab = np.zeros(m.shape, int)
    cur = 0
    sizes = [0]
    for y, x in zip(*np.nonzero(m)):
        if lab[y, x]:
            continue
        cur += 1
        stack, n = [(y, x)], 0
        lab[y, x] = cur
        while stack:
            a, b = stack.pop()
            n += 1
            for c, d in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
                if 0 <= c < m.shape[0] and 0 <= d < m.shape[1] and m[c, d] and not lab[c, d]:
                    lab[c, d] = cur
                    stack.append((c, d))
        sizes.append(n)
    ok = np.array(sizes) >= keep * m.sum()
    ok[0] = False
    return ok[lab]


def build(pop):
    """pop: zone -> {year: thousand people}."""
    land, light = picture()
    S = 6                              # borders are drawn this much finer than the picture
    owner = np.full((540 * S, 960 * S), 255, np.uint8)
    for k in range(len(TILES) - 1, -1, -1):
        m = Image.new("L", (960 * S, 540 * S))
        ImageDraw.Draw(m).polygon([((x + 160) * 3 * S, (90 - y) * 3 * S) for x, y in TILES[k][3]], fill=255)
        owner[np.asarray(m) > 0] = k
    tiles = []
    for k, (tid, zone, part, poly) in enumerate(TILES):
        ys, xs = np.nonzero(owner[::S, ::S] == k)
        on = land[ys, xs] > .5
        lon, lat = (xs[on] + .5) / 3 - 160, 90 - (ys[on] + .5) / 3
        w = np.cos(np.radians(lat))
        c = (float((lon * w).sum() / w.sum()), float((lat * w).sum() / w.sum()))
        x, y = forward(lon, lat, c)
        people = part if part else pop[zone][2025]
        true = w.sum() * np.radians(1 / 3) ** 2                      # steradians of land
        scale = np.sqrt(people / 1000 * LAND_PER_MILLION / true)
        cx, cy = (x.max() + x.min()) / 2 * scale, (y.max() + y.min()) / 2 * scale
        half = max(x.max() - x.min(), y.max() - y.min()) / 2 * scale + MARGIN + .02
        a = (np.arange(N) + .5) / N * 2 * half - half
        U, V = np.meshgrid(a, a)                                     # V grows to the north
        glon, glat = inverse((U + cx) / scale, (V + cy) / scale, c)
        inside = (glon > -159.6) & (glon < 159.6)
        # the border lines are ruler-straight: bend them a little, the same way for both neighbours
        bx = .75 * (vnoise(glon * .8 + 400, glat * .8 + 400, 71, 4) - .5) + .9 * (vnoise(glon * .28 + 400, glat * .28 + 400, 73, 2) - .5)
        by = .75 * (vnoise(glon * .8 + 500, glat * .8 + 300, 72, 4) - .5) + .9 * (vnoise(glon * .28 + 500, glat * .28 + 300, 74, 2) - .5)
        px = np.clip(((glon + bx + 160) * 3 * S).astype(int), 0, 960 * S - 1)
        py = np.clip(((90 - glat - by) * 3 * S).astype(int), 0, 540 * S - 1)
        mine = (owner[py, px] == k) & inside
        f = np.where(inside, sample(land, glon, glat), 0)
        cell = 2 * half / N
        soft = blur(np.where(mine, np.clip(f, 0, 1), 0), max(1.0, .008 / cell))
        m = largest_parts(soft > .5)
        m = ~largest_parts(~m, .012)                 # pinholes (dark halos of bright cities) are land, a great lake is not
        # the land's area is its people, to the last texel: move the coast until it is
        want = people / 1000 * LAND_PER_MILLION / cell ** 2
        ds = distance(m, cell)
        lo, hi = -.12, .12
        for _ in range(24):
            mid = (lo + hi) / 2
            if (ds > mid).sum() > want: lo = mid
            else: hi = mid
        ds = distance(ds > lo, cell)
        li = np.where(inside, sample(light, glon, glat), 0)
        # nearby light of other lands must not raise this one's border
        li = np.where(mine, li, 0)
        tiles.append(dict(id=tid, zone=zone, people=people, c=c, scale=float(scale), cx=float(cx), cy=float(cy), half=float(half), cell=cell, sdf=ds, light=li, U=U, V=V, seed=k + 3))
    fields(tiles)
    return tiles


def carve(up, land, sdf, cell, seed, steps=80, dt=.35):
    """Mountains the way water makes them: the ground rises by <up> while rivers cut back into it from the coast (the stream-power law, solved
    implicitly down the drainage tree). What stands between the rivers are ranges with crests and spurs, never cones."""
    n = up.shape[0]
    rng = np.random.default_rng(seed)
    sea = ~land.ravel()
    u = np.where(land, up, 0).ravel()
    soft = (.65 + .7 * vnoise(*np.meshgrid(np.arange(n) / 23., np.arange(n) / 23.), seed + 91, 3)).ravel()     # some rock gives way sooner
    h = np.where(land, .4 * np.clip(sdf, 0, None) + .004 * rng.random((n, n)), 0).ravel()   # at first all of it leans to the nearest coast, so no water is caught inland
    me = np.arange(n * n)
    ring = [(0, 1, 1.), (1, 0, 1.), (0, -1, 1.), (-1, 0, 1.), (1, 1, 2 ** .5), (1, -1, 2 ** .5), (-1, 1, 2 ** .5), (-1, -1, 2 ** .5)]
    bias = [(.82 + .36 * rng.random(n * n)) / d for _, _, d in ring]        # an uneven ground: rivers do not follow the grid
    row, col = me // n, me % n
    to = []
    for dy, dx, _ in ring:
        y, x = np.clip(row + dy, 0, n - 1), np.clip(col + dx, 0, n - 1)
        to.append(y * n + x)
    for it in range(steps):
        best, down = np.zeros(n * n), me.copy()
        for k in range(8):
            s = (h - h[to[k]]) * bias[k]
            m = s > best
            best[m] = s[m]
            down[m] = to[k][m]
        down[sea] = me[sea]
        deep, p = (down != me).astype(int), down.copy()
        while True:                                   # how many steps to the sea (or to a pit): pointer doubling
            add = deep[p]
            if not add.any():
                break
            deep += add
            p = p[p]
        order = np.argsort(deep, kind="stable")
        ends = np.cumsum(np.bincount(deep))
        flow = np.where(sea, 0., 1.)
        for L in range(len(ends) - 1, 0, -1):
            i = order[ends[L - 1]:ends[L]]
            np.add.at(flow, down[i], flow[i])
        cut = dt * soft * np.sqrt(flow * cell * cell) / cell
        h += dt * u
        h[sea] = 0
        for L in range(1, len(ends)):
            i = order[ends[L - 1]:ends[L]]
            h[i] = (h[i] + cut[i] * h[down[i]]) / (1 + cut[i])
    h = h.reshape(n, n)
    return np.where(land, .45 * h + .55 * blur(h, .9), 0), flow.reshape(n, n)


def fields(tiles):
    """The rank field t of every zone, over all its tiles together."""
    from multiprocessing import Pool
    with Pool() as pool:
        raw = dict(pool.map(form, tiles))
    ranks(tiles, raw)
    # the richest hundredth stand along ridgelines, not on one horn: the high ground is levelled, broken once more and ranked again
    for q in tiles:
        l, s, t = max(.042, 7 * q["cell"]), q["seed"], q["t"]
        X, Y = q["U"] + 31.7 * s, q["V"] + 12.9 * s
        bend = .5 * (vnoise(X / l * .8, Y / l * .8, s + 24, 2) - .5)
        rough = vnoise(X / l + bend, Y / l - bend, s + 21, 3, ridged=True)
        flat = np.where(t > 1.7, 1.7 + .28 * (t - 1.7), t)
        raw[q["id"]] = flat + (rough - rough.mean()) * (.12 + 1.9 * np.clip((t - .8) / 1.2, 0, 1))
    ranks(tiles, raw)


def ranks(tiles, raw):
    """Heights of any scale to t, the same share of a zone's people at every height whatever the form."""
    for zone in sorted({q["zone"] for q in tiles}):
        part = [q for q in tiles if q["zone"] == zone]
        # tiles of one zone differ in texel size: rank by area, not by count
        v = np.concatenate([raw[q["id"]][q["sdf"] > 0] for q in part])
        w = np.concatenate([np.full((q["sdf"] > 0).sum(), q["cell"] ** 2) for q in part])
        o = np.argsort(v)
        above = 1 - (np.cumsum(w[o]) - .5 * w[o]) / w.sum()
        xs, ts = v[o], -np.log10(above)
        for q in part:
            q["t"] = np.where(q["sdf"] > 0, np.interp(raw[q["id"]], xs, ts), 0).astype(np.float32)
            q["top"] = float(q["t"].max())


def form(q):
    """The form of one tile, before its heights become ranks."""
    U, V, cell, land = q["U"], q["V"], q["cell"], q["sdf"] > 0
    s = q["seed"]
    size = np.sqrt(q["people"] / 1000 * LAND_PER_MILLION)         # side of the land if it were a square
    near = blur(q["light"], max(1.0, .012 / cell))
    wide = blur(q["light"], max(1.0, .055 / cell))
    unit = lambda a: np.clip((a - np.percentile(a[land], 5)) / max(np.percentile(a[land], 97) - np.percentile(a[land], 5), 1e-6), 0, 1.3)
    X, Y = U + 17.3 * s, V + 9.1 * s
    dx = vnoise(X * 2.2, Y * 2.2, s + 2, 5) - .5
    dy = vnoise(X * 2.2 + 9, Y * 2.2 + 4, s + 3, 5) - .5
    ridge = vnoise(X * 3.1 + .9 * dx, Y * 3.1 + .9 * dy, s + 1, 5, ridged=True)
    big = vnoise(X * 1.6 + 2, Y * 1.6 + 8, s + 4, 3)
    # distances bend with the ground, so a city's high ground has shoulders and spurs instead of being round
    bu = U + .11 * dx + .035 * (vnoise(X * 9, Y * 9, s + 8, 3) - .5)
    bv = V + .11 * dy + .035 * (vnoise(X * 9 + 5, Y * 9 + 3, s + 9, 3) - .5)
    at = []
    for zone, _, lon, lat, w in CITIES:
        if zone != q["zone"]:
            continue
        x, y = forward(np.array([lon]), np.array([lat]), q["c"])
        u, v = x[0] * q["scale"] - q["cx"], y[0] * q["scale"] - q["cy"]
        if max(abs(u), abs(v)) <= q["half"]:
            at.append((u, v, w))
    high = np.zeros_like(U)
    for i, (u, v, w) in enumerate(at):
        r = np.hypot(bu - u, bv - v) / size
        high = np.maximum(high, w * (.45 * np.exp(-(r / .085) ** 2.6) + .55 * np.exp(-(r / .17) ** 1.6)))
        # a range to the two nearest cities, lower in the middle
        for j in sorted((k for k in range(len(at)) if k != i), key=lambda k: np.hypot(at[k][0] - u, at[k][1] - v))[:2]:
            a, b, w2 = at[j]
            l2 = (a - u) ** 2 + (b - v) ** 2
            f = np.clip(((bu - u) * (a - u) + (bv - v) * (b - v)) / l2, 0, 1)
            d = np.hypot(bu - u - f * (a - u), bv - v - f * (b - v)) / size
            l = np.sqrt(l2) / size
            pas = (w + (w2 - w) * f) * (1 - .55 * np.sin(np.pi * f) * min(1, l / .45)) * np.exp(-max(0, l - .25) * 2.2)
            high = np.maximum(high, .80 * pas * (.45 * np.exp(-(d / .045) ** 1.6) + .55 * np.exp(-(d / .10) ** 1.5)))
    up = (.30 + .30 * big + .45 * unit(wide) + .30 * unit(near) + 2.6 * high) * (.35 + 1.25 * ridge)
    raw, _ = carve(up, land, q["sdf"], cell, s)
    return q["id"], raw + 1e-4 * np.clip(q["sdf"], 0, 1)


# ---------------------------------------------------------------- layout
def layout(tiles, pop):
    """Where the lands lie: as on the map, pushed apart until none overlaps, for every decade (they grow and drift)."""
    n = len(tiles)
    geo = np.array([[q["c"][0], q["c"][1]] for q in tiles])
    home = np.c_[(geo[:, 0] - 20) / 124 * 5.05, (geo[:, 1] - 22) / 36 * 1.50]
    shift = {"SEA": (.35, -.45), "OCE": (.1, -.1), "SAS.west": (-.55, .25), "MEA": (-.35, 0), "SAU": (-.35, 0), "RUS": (-.1, -.15), "IND": (-.1, -.15), "JPN": (.1, .1)}
    home += np.array([shift.get(q["id"], (0, 0)) for q in tiles])
    bound = []
    for q in tiles:
        m = q["sdf"] > 0
        edge = m & (np.abs(q["sdf"]) < 1.5 * q["cell"])
        ys, xs = np.nonzero(edge)
        pick = np.linspace(0, len(ys) - 1, min(len(ys), 260)).astype(int)
        bound.append(np.c_[q["U"][ys[pick], xs[pick]], q["V"][ys[pick], xs[pick]]])
    grad = [np.stack(np.gradient(q["sdf"], q["cell"])[::-1], -1) for q in tiles]
    grow = lambda year: np.array([np.sqrt(pop[q["zone"]][year] / pop[q["zone"]][2025]) for q in tiles])
    links = [("USA", "CAN", .055), ("USA", "MEX", .055), ("MEX", "LAC.north", .05), ("LAC.north", "LAC.south", .05), ("LAC.south", "BRA", .05), ("GBR", "EU27", .06), ("EU27", "REU.east", .05), ("EU27", "AFR", .10), ("REU.turkey", "EU27", .06),
             ("SAS.west", "IND", .05), ("SAS.nepal", "IND", .045), ("SAS.east", "IND", .045), ("SAS.lanka", "IND", .045), ("MEA", "SAS.west", .06), ("CHN", "SEA", .07), ("CHN", "KOR", .07), ("KOR", "JPN", .06), ("CHN", "TWN", .06), ("SEA", "OCE", .10),
             ("REU.turkey", "MEA", .05), ("REU.asia", "CHN", .07), ("RUS", "REU.asia", .06), ("MEA", "SAU", .035), ("AFR", "MEA", .08), ("SAS.nepal", "CHN", .06), ("REU.east", "RUS", .06)]
    idx = {q["id"]: i for i, q in enumerate(tiles)}
    gaps = {}
    for a, b, g in links:
        gaps[idx[a], idx[b]] = gaps[idx[b], idx[a]] = g
    area = np.array([(q["sdf"] > 0).sum() * q["cell"] ** 2 for q in tiles])

    def relax(P, s, steps, pull):
        for _ in range(steps):
            move = np.zeros_like(P)
            for i in range(n):
                for j in range(n):
                    if i == j or np.hypot(*(P[i] - P[j])) > (tiles[i]["half"] * s[i] + tiles[j]["half"] * s[j]) * 1.45:
                        continue
                    gap = gaps.get((i, j), .13)
                    # i's coast points seen from j: how deep they lie inside j's coast, grown by the gap
                    p = (P[i] + bound[i] * s[i] - P[j]) / s[j]
                    h = tiles[j]["half"]
                    gx = (p[:, 0] + h) / (2 * h) * N - .5
                    gy = (p[:, 1] + h) / (2 * h) * N - .5
                    ok = (gx > 0) & (gx < N - 1) & (gy > 0) & (gy < N - 1)
                    if not ok.any():
                        continue
                    ix, iy = gx[ok].astype(int), gy[ok].astype(int)
                    d = tiles[j]["sdf"][iy, ix] * s[j] + gap
                    hit = d > 0
                    if not hit.any():
                        continue
                    push = -(grad[j][iy[hit], ix[hit]] * d[hit][:, None]).mean(0) * min(1, .25 + hit.mean() * 3)
                    away = P[i] - P[j]
                    push += .25 * away / (np.hypot(*away) + 1e-6) * d[hit].max()
                    share = area[j] / (area[i] + area[j])
                    move[i] += push * share
                    move[j] -= push * (1 - share)
            for a, b, g in links:                      # neighbours stay neighbours
                i, j = idx[a], idx[b]
                p = (P[i] + bound[i] * s[i] - P[j]) / s[j]
                h = tiles[j]["half"]
                near = -np.hypot(np.maximum(np.abs(p[:, 0]) - h, 0), np.maximum(np.abs(p[:, 1]) - h, 0))
                q = np.clip(((p + h) / (2 * h) * N - .5).astype(int), 0, N - 1)
                d = tiles[j]["sdf"][q[:, 1], q[:, 0]] + near
                k = int(np.argmax(d))
                open_ = -d[k] * s[j] - g * 1.25
                if open_ > 0:
                    v = P[j] - P[i]
                    v = v / (np.hypot(*v) + 1e-6) * min(open_, .5) * .10
                    share = area[j] / (area[i] + area[j])
                    P[i] = P[i] + v * share
                    P[j] = P[j] - v * (1 - share)
            P = P + .55 * move + pull * (home - P)
        return P

    base = relax(relax(home.copy(), grow(2025), 420, .010), grow(2025), 160, .0008)
    out = {2025: base}
    P = base
    for y in [2030, 2040, 2050]:
        P = out[y] = relax(P.copy(), grow(y), 60, .001)
    P = base
    for y in [2020, 2010, 2000, 1990, 1980]:
        P = out[y] = relax(P.copy(), grow(y), 60, .001)
    return out, grow


def place(tiles, lon, lat, zone=None):
    """The tile and the position in it (world units from its centre, at 2025's size) of a place on Earth: the nearest land of its zone."""
    best = None
    for i, q in enumerate(tiles):
        if zone and q["zone"] != zone:
            continue
        x, y = forward(np.array([lon]), np.array([lat]), q["c"])
        u, v = x[0] * q["scale"] - q["cx"], y[0] * q["scale"] - q["cy"]
        d = np.hypot(q["U"] - u, q["V"] - v) + np.where(q["sdf"] > .5 * q["cell"], 0, 1e3)
        k = np.unravel_index(np.argmin(d), d.shape)
        if best is None or d[k] < best[0]:
            best = (float(d[k]), i, float(q["U"][k]), float(q["V"][k]))
    return best


def cached(tiles_file):
    """The shapes and places of an earlier run (land-cache.npz), so only the ranks are made again."""
    z = np.load(tiles_file, allow_pickle=False)
    tiles = []
    for m in json.loads(str(z["meta"])):
        a = (np.arange(N) + .5) / N * 2 * m["half"] - m["half"]
        U, V = np.meshgrid(a, a)
        tiles.append(dict(m, c=tuple(m["c"]), U=U, V=V, sdf=z[m["id"] + "|sdf"], light=z[m["id"] + "|light"]))
    return tiles, {int(y): np.array(p) for y, p in json.loads(str(z["pos"])).items()}


def relief(tiles, P, path, width=1800, step=.15, cap=3.2):
    """A shaded map from above, with the heights the app shows in 2025: to judge the form of the ground."""
    curves = json.load(open(os.path.join(HERE, "wealth-curves.json"), encoding="utf-8"))["zones"]
    lo = (P - np.array([[q["half"]] * 2 for q in tiles])).min(0)
    hi = (P + np.array([[q["half"]] * 2 for q in tiles])).max(0)
    k = width / (hi[0] - lo[0])
    H = int((hi[1] - lo[1]) * k)
    img = np.full((H, width, 3), (.008, .012, .03))
    for i, q in enumerate(tiles):
        c = np.array(curves[q["zone"]]["2025"]["w"], float)
        s = np.sign(c) * np.log10(1 + np.abs(c) / 1000)
        t = np.where(q["t"] > cap - .6, cap - .6 * np.exp(-(q["t"] - cap + .6) / .6), q["t"])
        h = np.interp(t, np.arange(len(s)) * .1, s)
        gy, gx = np.gradient(h * step, q["cell"])
        n = np.stack([-gx, np.ones_like(gx), -gy], -1)
        n /= np.linalg.norm(n, axis=-1, keepdims=True)
        lam = np.clip(n @ (np.array([-.62, .52, .38]) / np.linalg.norm([.62, .52, .38])), 0, 1)
        col = np.stack([np.interp(h, [0, 1, 2, 2.8, 3.2, 5], v) for v in ([.02, .05, .15, .45, .8, 1], [.05, .12, .28, .42, .55, .75], [.12, .35, .65, .45, .2, .25])], -1) * (.25 + 1.5 * lam[..., None])
        gx, gy = (np.arange(width) + .5) / k + lo[0], hi[1] - (np.arange(H) + .5) / k
        ix = ((gx - P[i][0] + q["half"]) / (2 * q["half"]) * N).astype(int)
        iy = ((gy - P[i][1] + q["half"]) / (2 * q["half"]) * N).astype(int)
        ox, oy = (ix >= 0) & (ix < N), (iy >= 0) & (iy < N)
        sub = np.ix_(np.nonzero(oy)[0], np.nonzero(ox)[0])
        m = q["sdf"][np.ix_(iy[oy], ix[ox])] > 0
        img[sub] = np.where(m[..., None], col[np.ix_(iy[oy], ix[ox])], img[sub])
    Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).save(path)


if __name__ == "__main__":
    import time
    t0 = time.time()
    CACHE = os.path.join(HERE, "land-cache.npz")
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    data = json.load(open(os.path.join(HERE, "population.json"), encoding="utf-8"))
    pop = {z: {int(y): v for y, v in s.items()} for z, s in data["thousands"].items()}
    if "--fields" in sys.argv:         # same shapes and places, new ranks
        tiles, pos = cached(CACHE)
        fields(tiles)
    else:
        tiles = build(pop)
        pos, _ = layout(tiles, pop)
        np.savez_compressed(CACHE, pos=json.dumps({y: p.tolist() for y, p in pos.items()}), meta=json.dumps([{k: v for k, v in q.items() if k not in ("U", "V", "sdf", "light", "t")} for q in tiles], default=float),
                            **{f"{q['id']}|{k}": q[k] for q in tiles for k in ("sdf", "light")})
    np.savez_compressed(os.path.join(HERE, "land-ranks.npz"), **{q["id"]: q["t"] for q in tiles})
    os.makedirs(OUT, exist_ok=True)
    enc = b""
    for q in tiles:                    # t in 1/6000 (0 .. 10.9), the coast distance in 1/50,000 world units about 32768
        a = np.clip(q["t"] * 6000, 0, 65535).astype("<u2")
        b = np.clip(q["sdf"] * 50000 + 32768, 0, 65535).astype("<u2")
        # stored as differences along a row, which deflate packs well
        for c in (a, b):
            enc += np.diff(c.astype(np.int32), axis=1, prepend=0).astype("<i4").astype("<u2").tobytes()
    z = zlib.compressobj(9, zlib.DEFLATED, -15)
    packed = z.compress(enc) + z.flush()
    open(os.path.join(OUT, "ground.bytes"), "wb").write(packed)
    meta = {"note": "The frontier's lands: outlines cut from NASA's Earth at night (2012, public domain); area = people, the same for everyone; t = -log10 of the share who own more, high where the night lights are bright (assumed), with ranges between the cities added.",
            "size": N, "landPerMillion": LAND_PER_MILLION, "years": sorted(pos),
            "tiles": [dict(id=q["id"], zone=q["zone"], people=q["people"], half=round(q["half"], 5), top=round(q["top"], 3), lon=round(q["c"][0], 3), lat=round(q["c"][1], 3), scale=round(q["scale"], 6), cx=round(q["cx"], 5), cy=round(q["cy"], 5),
                           at=[[round(float(v), 4) for v in pos[y][i]] for y in sorted(pos)]) for i, q in enumerate(tiles)]}
    json.dump(meta, open(os.path.join(OUT, "land.json"), "w", encoding="utf-8"), indent=0)
    P = pos[2025]
    lo = (P - np.array([[q["half"]] * 2 for q in tiles])).min(0)
    hi = (P + np.array([[q["half"]] * 2 for q in tiles])).max(0)
    print("bytes", len(packed), "extent", lo.round(2), hi.round(2), round(time.time() - t0, 1), "s")
    if args:
        relief(tiles, P, args[0])
