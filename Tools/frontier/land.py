#!/usr/bin/env python3
"""The ground of the frontier: twenty lands cut from NASA's night picture, each drawn as large as its share of the world's power (hegemony.json,
made by build_hegemony.py: run that first), with the high ground where the lights are brightest. Writes Assets/Resources/Data/frontier/ground.bytes
(two 16-bit fields per tile) and land.json (tiles, and where they lie for every measure and year).

Where the lands lie is taken from the land.json that is there: a layout is not found twice alike, and every file with places in it hangs on this one.
Only --layout looks for new places; after it, make those files again (build.py, build_rivers.py, build_companies.py, build_sky.py, build_future.py,
build_power.py). After new shares of power it is needed: a run whose lands would grow into each other in their old places stops and says so.

What the ground stores is not a height but a rank: t = -log10(share of the land's people who own more). t = 1: one in ten owns more; t = 2: one in a
hundred. The app turns the rank into money with the land's own wealth curve for the year shown, so the same ground rises and sinks with time.

    python3 Tools/frontier/land.py [--fields | --layout] [preview.png]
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
from shapes import STRAITS, TILES  # noqa: E402

PICTURE = os.path.join(ROOT, "Assets/Resources/Data/pictures/earth-at-night-2012.jpg")
OUT = os.path.join(ROOT, "Assets/Resources/Data/frontier")
N = 512                    # texels a side of a tile
WEST = .25             # world units: the map as large as its people reaches further east than the others. So far west it is laid, to lie in the same picture
LAND_PER_MILLION = np.pi * .030 ** 2   # square world units for a million people where the map is as large as its people, and all lands together: the people of 2025
MARGIN = .16               # world units of sea kept round a land in its tile (the shore's glow, the water's depth)
TOUCH = .01                # so deep two coasts may reach into each other in the places of land.json: a new layout leaves no more
LATER = [2030, 2040, 2050]             # years after the last measured one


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


class Power:
    """What every tile holds of the world, by measure ("power", its seven levers, "people") and by step of the years (hegemony.json)."""

    def __init__(self):
        d = json.load(open(os.path.join(OUT, "hegemony.json"), encoding="utf-8"))
        self.years, self.least, self.union = d["years"], d["least"], d["union"]
        self.now = len(self.years) - 1
        self.lands = [z["id"] for z in d["lands"]]
        self.measures = [m["id"] for m in d["measures"]] + ["people"]
        self.shares = np.array([z["shares"] for z in d["lands"]]).transpose(1, 0, 2)
        self.people = {t["id"]: t["people"] for t in d["tiles"]}
        self.parts = {t["id"]: np.array(t["parts"]) for t in d["tiles"] if "parts" in t}      # of what its land holds, by measure and step
        self.zone = {t[0]: t[1] for t in TILES}
        self.broke = self.years.index(self.union["until"])           # the last step at which the Soviet Union stands
        pop = json.load(open(os.path.join(HERE, "population.json"), encoding="utf-8"))["thousands"]
        self.total = sum(pop[z]["2025"] for z in pop) / 1000 * LAND_PER_MILLION
        self.later = {t: [sum(pop[z][str(y)] for z in [self.zone[t]]) / pop[self.zone[t]]["2025"] * self.people[t][-1] for y in LATER] for t in self.people}

    def zone_at(self, tile, step):
        return self.union["land"] if step <= self.broke and tile in self.union["tiles"] else self.zone[tile]

    def areas(self, measure, step):
        """Square world units of every tile. How a land's area lies on its parts says hegemony.json."""
        if measure == "people":
            of = {t: (p + self.later[t])[step] for t, p in self.people.items()}
            return {t: v / 1000 * LAND_PER_MILLION for t, v in of.items()}
        step = min(step, self.now)
        share = np.maximum(self.shares[self.measures.index(measure), :, step], self.least)
        share = dict(zip(self.lands, share / share.sum()))
        return {t: self.total * share[self.zone_at(t, step)] * (self.parts[t][self.measures.index(measure), step] if t in self.parts else 1) for t in self.people}


def strait(tile, U, V, at):
    """Where a tile's land has to leave the water of a strait open."""
    water = np.zeros(U.shape, bool)
    for t, line in STRAITS.values():
        if t != tile: continue
        lon, lat, wide = np.array(line, float).T
        p = np.c_[at(lon, lat), wide]
        for a, b in zip(p[:-1], p[1:]):
            d = b - a
            f = np.clip(((U - a[0]) * d[0] + (V - a[1]) * d[1]) / (d[0] ** 2 + d[1] ** 2), 0, 1)
            water |= np.hypot(U - a[0] - f * d[0], V - a[1] - f * d[1]) < a[2] + f * d[2]
    return water


def build(power):
    """The shapes, at the size of the last measured year."""
    land, light = picture()
    S = 6                              # borders are drawn this much finer than the picture
    owner = np.full((540 * S, 960 * S), 255, np.uint8)
    for k in range(len(TILES) - 1, -1, -1):
        m = Image.new("L", (960 * S, 540 * S))
        ImageDraw.Draw(m).polygon([((x + 160) * 3 * S, (90 - y) * 3 * S) for x, y in TILES[k][3]], fill=255)
        owner[np.asarray(m) > 0] = k
    tiles = []
    size = power.areas("power", power.now)
    for k, (tid, zone, part, poly) in enumerate(TILES):
        ys, xs = np.nonzero(owner[::S, ::S] == k)
        on = land[ys, xs] > .5
        lon, lat = (xs[on] + .5) / 3 - 160, 90 - (ys[on] + .5) / 3
        w = np.cos(np.radians(lat))
        c = (float((lon * w).sum() / w.sum()), float((lat * w).sum() / w.sum()))
        x, y = forward(lon, lat, c)
        area = size[tid]
        true = w.sum() * np.radians(1 / 3) ** 2                      # steradians of land
        scale = np.sqrt(area / true)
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
        # the land's area is its power, to the last texel: move the coast until it is
        want = area / cell ** 2
        water = strait(tid, U, V, lambda lon, lat: (np.array(forward(lon, lat, c)) * scale - [[cx], [cy]]).T)
        ds = distance(m & ~water, cell)
        lo, hi = -.12, .12
        for _ in range(24):
            mid = (lo + hi) / 2
            if ((ds > mid) & ~water).sum() > want: lo = mid
            else: hi = mid
        ds = distance((ds > lo) & ~water, cell)
        li = np.where(inside, sample(light, glon, glat), 0)
        # nearby light of other lands must not raise this one's border
        li = np.where(mine, li, 0)
        tiles.append(dict(id=tid, zone=zone, people=power.people[tid][power.now], area=float((ds > 0).sum() * cell ** 2), c=c, scale=float(scale), cx=float(cx), cy=float(cy), half=float(half), cell=cell, sdf=ds, light=li, U=U, V=V, seed=k + 3))
    fields(tiles)
    return tiles


def carve(up, land, sdf, cell, seed, steps=80, dt=.35):
    """Mountains the way water makes them: the ground rises by <up> while rivers cut back into it from the coast (the stream-power law, solved
    implicitly down the drainage tree). What stands between the rivers are ranges with crests and spurs, never cones."""
    n = up.shape[0]
    rng = np.random.default_rng(seed)
    sea = ~land.ravel()
    u = np.where(land, up, 0).ravel()
    soft = (.65 + .7 * vnoise(*np.meshgrid(np.arange(n) / n * 14, np.arange(n) / n * 14), seed + 91, 3)).ravel()     # some rock gives way sooner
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
        l, s, t = max(.042 * np.sqrt(np.sqrt(q["area"] / (q["people"] / 1000 * LAND_PER_MILLION))), 7 * q["cell"]), q["seed"], q["t"]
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
        # tiles of one zone differ in the size of a texel and in the room of a person: rank by people, not by count
        v = np.concatenate([raw[q["id"]][q["sdf"] > 0] for q in part])
        w = np.concatenate([np.full((q["sdf"] > 0).sum(), q["cell"] ** 2 * q["people"] / q["area"]) for q in part])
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
    side = np.sqrt(q["area"])                                     # side of the land if it were a square
    # Against the size its people would give it a land is wider or narrower. Its ranges go half of that way: a wide land has more of them, not wide
    # dough, a small one fewer, not needles.
    q["ease"] = ease = float(np.sqrt(side / np.sqrt(q["people"] / 1000 * LAND_PER_MILLION)))
    size = side / ease
    near = blur(q["light"], max(1.0, .012 * side / cell))
    wide = blur(q["light"], max(1.0, .055 * side / cell))
    unit = lambda a: np.clip((a - np.percentile(a[land], 5)) / max(np.percentile(a[land], 97) - np.percentile(a[land], 5), 1e-6), 0, 1.3)
    X, Y = U / ease + 17.3 * s, V / ease + 9.1 * s
    dx = vnoise(X * 2.2, Y * 2.2, s + 2, 5) - .5
    dy = vnoise(X * 2.2 + 9, Y * 2.2 + 4, s + 3, 5) - .5
    ridge = vnoise(X * 3.1 + .9 * dx, Y * 3.1 + .9 * dy, s + 1, 5, ridged=True)
    big = vnoise(X * 1.6 + 2, Y * 1.6 + 8, s + 4, 3)
    # distances bend with the ground, so a city's high ground has shoulders and spurs instead of being round
    bu = U + ease * (.11 * dx + .035 * (vnoise(X * 9, Y * 9, s + 8, 3) - .5))
    bv = V + ease * (.11 * dy + .035 * (vnoise(X * 9 + 5, Y * 9 + 3, s + 9, 3) - .5))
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
# Neighbours: two tiles, a true place on the border or shore of each (longitude, latitude), the water between them (world units), how strongly they hold.
SPRINGS = [
    ("USA", "CAN", (-96, 49), (-96, 49), .05, 1), ("USA", "CAN", (-80, 43), (-80, 43), .05, .5), ("USA", "MEX", (-104, 30), (-104, 30), .05, 1), ("MEX", "LAC.north", (-91, 16), (-91, 15), .05, 1),
    ("LAC.north", "LAC.south", (-79, 9), (-77, 8), .05, 1), ("LAC.south", "BRA", (-60, -12), (-60, -12), .04, 1), ("LAC.south", "BRA", (-56, -28), (-56, -28), .04, 1.2),
    ("GBR", "EU27", (.5, 50.8), (0, 49.4), .07, 1), ("GBR", "EU27.ireland", (-5, 53), (-6.3, 53), .05, 1), ("EU27", "REU.east", (23.5, 50), (23.5, 50), .05, 1), ("EU27", "REU.turkey", (24, 35.4), (28, 41), .06, 1),
    ("EU27", "AFR", (-5.5, 36.2), (-5.5, 35.5), .12, .6), ("EU27", "AFR", (14, 37), (11, 36.5), .14, .6), ("REU.east", "RUS", (35, 51), (35, 51), .05, 1), ("EU27", "RUS", (28, 60), (30, 60), .07, .35),
    ("RUS", "REU.asia", (62, 54), (62, 54), .05, 1), ("REU.turkey", "MEA", (42, 37), (42, 37), .04, 1), ("REU.turkey", "RUS", (43, 43), (43, 43), .10, .05), ("REU.turkey", "REU.east", (33, 42), (33, 46), .12, .1),
    ("MEA", "SAU", (45, 29.5), (45, 29.5), .035, 1), ("MEA", "SAU", (48, 17), (48, 17), .035, .6), ("AFR", "SAU", (37.5, 20), (39.5, 20), .09, .8), ("AFR", "MEA", (32.5, 30), (34.5, 31), .08, .6),
    ("MEA", "SAS.west", (61, 28), (62, 28), .05, 1), ("MEA", "REU.asia", (58, 38), (58, 38), .07, .7), ("SAS.west", "IND", (72, 28), (72, 28), .045, 1), ("SAS.nepal", "IND", (84, 27), (84, 27), .04, 1),
    ("SAS.nepal", "CHN", (85, 28.5), (85, 28.5), .05, .6), ("SAS.east", "IND", (89, 24), (89, 24), .04, 1), ("SAS.lanka", "IND", (80, 9), (79.5, 9.5), .04, 1), ("IND", "CHN", (92, 28), (92, 28), .08, .8),
    ("SAS.west", "CHN", (75, 37), (75, 37), .08, .4), ("REU.asia", "CHN", (81, 45), (81, 45), .06, 1), ("RUS", "CHN", (115, 50), (115, 49.5), .08, .6), ("CHN", "SEA", (104, 22), (104, 22), .07, 1),
    ("SAS.east", "SEA", (92, 21), (94, 20), .10, .4), ("CHN", "KOR", (122, 38), (126, 37), .08, 1), ("KOR", "JPN", (129, 35.5), (131, 34), .07, 1), ("CHN", "TWN", (119, 25.5), (120.5, 24.5), .07, 1),
    ("SEA", "OCE", (140, -6), (124, -16), .10, 1), ("TWN", "SEA", (121, 22), (121, 18), .12, .4), ("JPN", "TWN", (130, 31), (122, 25), .22, .25), ("RUS", "JPN", (143, 47), (143, 45), .20, .8),
    # the oceans: wide, but no wider than they must be
    ("USA", "EU27", (-70, 42), (-9, 40), .62, .35), ("USA", "GBR", (-68, 45), (-6, 55), .55, .25), ("BRA", "AFR", (-35, -7), (-12, 7), .55, .35), ("USA", "AFR", (-76, 36), (-17, 20), .80, .15),
    ("AFR", "IND", (50, 8), (75, 12), .45, .25), ("SAU", "IND", (56, 20), (70, 20), .30, .2), ("AFR", "OCE", (45, -20), (115, -28), 1.3, .08), ("IND", "SEA", (80, 14), (97, 8), .28, .3), ("LAC.north", "AFR", (-60, 14), (-17, 14), 1.1, .08),
    ("USA", "BRA", (-80, 25), (-50, 0), .50, 0),                       # Brazil does not come to lie before Florida
]
FREE = .12                             # the least water between lands that are no neighbours
SQUEEZE = np.array([.005, .022])       # how the whole is held together, east-west and north-south
MIDDLE = np.array([.35, .0])           # where the middle of the world lies


class Shore:
    """The coasts of all tiles as points and as fields, for the layout."""

    def __init__(self, tiles, count=110):
        self.tiles, self.points, self.inland = tiles, [], []
        for q in tiles:
            edge = (q["sdf"] > 0) & (np.abs(q["sdf"]) < 1.5 * q["cell"])
            ys, xs = np.nonzero(edge)
            o = np.argsort(np.arctan2(ys - ys.mean(), xs - xs.mean()))
            k = o[np.linspace(0, len(o) - 1, min(len(o), count)).astype(int)]
            self.points.append(np.c_[q["U"][ys[k], xs[k]], q["V"][ys[k], xs[k]]])
            gy, gx = np.gradient(q["sdf"], q["cell"])
            self.inland.append(np.stack([gx, gy], -1))
        self.reach = np.array([np.hypot(*p.T).max() for p in self.points])
        idx = {q["id"]: i for i, q in enumerate(tiles)}
        self.springs, self.near = [], {}
        for a, b, pa, pb, gap, hold in SPRINGS:
            i, j = idx[a], idx[b]
            self.springs.append((i, j, local(tiles[i], *pa), local(tiles[j], *pb), gap, hold))
            self.near[i, j] = self.near[j, i] = min(gap, self.near.get((i, j), 9))

    def inside(self, i, j, P, g):
        """How deep the coast points of i lie inside j's coast (negative outside), and the way inland there."""
        q, m = self.tiles[j], (P[i] + self.points[i] * g[i] - P[j]) / g[j]
        c = np.clip(m, -q["half"] * .999, q["half"] * .999)
        k = ((c + q["half"]) / (2 * q["half"]) * N).astype(int)
        return (q["sdf"][k[:, 1], k[:, 0]] - np.hypot(*(m - c).T)) * g[j], self.inland[j][k[:, 1], k[:, 0]]

    def part(self, P, g, mass, ease, share, slack=1.):
        """Lands that touch move apart, the lighter one further. Returns the worst overlap of the waters that should lie between them."""
        M, worst = np.zeros_like(P), 0
        for i in range(len(P)):
            for j in range(len(P)):
                if i == j or np.hypot(*(P[i] - P[j])) > self.reach[i] * g[i] + self.reach[j] * g[j] + FREE: continue
                d, w = self.inside(i, j, P, g)
                d = d + slack * self.near.get((i, j), FREE)
                hit = d > 0
                if not hit.any(): continue
                away = P[i] - P[j]
                away = away / (np.hypot(*away) + 1e-9)
                out = -(w[hit] * d[hit][:, None]).sum(0)
                out = out / np.hypot(*out) if np.hypot(*out) > 1e-9 else away
                out = out + ease * away
                push = out / np.hypot(*out) * d[hit].max() * share
                q = mass[j] / (mass[i] + mass[j])
                M[i] += push * q
                M[j] -= push * (1 - q)
                worst = max(worst, float(d[hit].max()))
        return P + M, worst

    def settle(self, P, g, steps, keep=0., home=None, springs=1.):
        """Springs between neighbours pull, coasts push, until the lands lie still; then only the coasts, until none touches another."""
        P = P.copy()
        mass = np.array([q["area"] for q in self.tiles]) * g ** 2
        mass = mass ** .8
        for it in range(steps):
            cool = springs * (1 if it < .6 * steps else 1 - .7 * (it / steps - .6) / .4)
            F = -SQUEEZE * springs * (P - MIDDLE)
            for i, j, a, b, gap, hold in self.springs:
                v = P[j] + b * g[j] - P[i] - a * g[i]
                far = np.hypot(*v) + 1e-9
                f = v / far * np.clip((far - gap) * hold * .22 * cool, -.5, .5)
                q = mass[j] / (mass[i] + mass[j])
                F[i] += f * q
                F[j] -= f * (1 - q)
            if home is not None: F += keep * (home - P)
            P = P + F
            for _ in range(2): P, _w = self.part(P, g, mass, .5, .4)
        for it in range(200):
            P, worst = self.part(P, g, mass, .35 + .05 * max(0, it - 30), .35, .9)        # hooked into each other: straight apart
            if worst < .010: break
        X = np.concatenate([P[i] + self.points[i] * g[i] for i in range(len(P))])
        return P + MIDDLE - (X.min(0) + X.max(0)) / 2, X.max(0) - X.min(0), worst


def local(q, lon, lat):
    """A place on Earth in a tile's own frame (world units from its centre)."""
    x, y = forward(np.array([float(lon)]), np.array([float(lat)]), q["c"])
    return np.array([x[0] * q["scale"] - q["cx"], y[0] * q["scale"] - q["cy"]])


def chain(job):
    """The layouts of one measure for every step, each found from its neighbour in time, so no land jumps."""
    tiles, power, measure, start = job
    shore = Shore(tiles)
    area = np.array([q["area"] for q in tiles])
    steps = len(power.years) + len(LATER)
    g = [np.sqrt(np.array([power.areas(measure, k)[q["id"]] for q in tiles]) / area) for k in range(steps)]
    out, said = [None] * steps, []
    now = power.now
    if start is None:
        geo = np.array([q["c"] for q in tiles])
        P = shore.settle(np.c_[(geo[:, 0] - 20) / 124 * 5.05, (geo[:, 1] - 22) / 36 * 1.5], g[now], 320)[0]
        P = shore.settle(P, g[now], 200)
    else: P = shore.settle(start, g[now], 0 if measure == "people" else 260, springs=0 if measure == "people" else 1)
    out[now] = P
    for k in list(range(now - 1, -1, -1)) + list(range(now + 1, steps)):
        last = out[k + 1 if k < now else k - 1][0]
        if k > now and measure != "people": out[k] = out[now]
        else: out[k] = shore.settle(last, g[k], 6 if measure == "people" else 120, .01, last, .15 if measure == "people" else 1)
    if measure != "people":            # then all years together: a land is drawn to the middle between where it lies before and after, so none wanders there and back
        for turn in range(3):
            for k in range(now - 1, -1, -1) if turn % 2 == 0 else range(now):
                home = out[k + 1][0] if k == 0 else (out[k - 1][0] + out[k + 1][0]) / 2
                out[k] = shore.settle(.5 * (out[k][0] + home), g[k], 40, .15 if turn else .05, home)
    for k in range(steps):
        far = np.hypot(*(out[k][0] - out[k - 1][0]).T) if k else np.zeros(len(tiles))
        said.append(f"  {(power.years + LATER)[k]:<8} {out[k][1][0]:5.2f} x {out[k][1][1]:4.2f}  touching {max(0, out[k][2] - .0):.3f}  farthest moved {far.max():.2f} {tiles[int(far.argmax())]['id']}")
    return measure, np.array([o[0] for o in out]), said


def starts(tiles, now, old):
    """Where each land begins on the map of people: where it lay; a new one goes with the three lands that lie nearest to it on the map of power."""
    P, known = np.array(now, float), [i for i, q in enumerate(tiles) if q["id"] in old]
    for i in known: P[i] = old[tiles[i]["id"]]
    for i, q in enumerate(tiles):
        if q["id"] in old: continue
        near = sorted(known, key=lambda j: np.hypot(*(now[j] - now[i])))[:3]
        P[i] = now[i] + np.mean([P[j] - now[j] for j in near], axis=0)
    return P


def layout(tiles, power, old=None):
    """Where the lands lie, for every measure and step: neighbours stay neighbours at their true borders, none overlaps, the whole stays as wide as it was."""
    from multiprocessing import Pool
    first = chain((tiles, power, "power", None))
    now = first[1][power.now]
    people = now if old is None else starts(tiles, now, old)
    with Pool() as pool: rest = pool.map(chain, [(tiles, power, m, people if m == "people" else now) for m in power.measures[1:]])
    for m, _, said in [first] + rest: print(m, *said, sep="\n")
    return {m: P for m, P, _ in [first] + rest}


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
    return tiles, {m: np.array(p) for m, p in json.loads(str(z["pos"])).items()}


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


def write(tiles, pos, power):
    """land.json: the tiles, and their centres for every measure and step."""
    order = [q["id"] for q in tiles]
    meta = {"note": "The frontier's lands: outlines cut from NASA's Earth at night (2012, public domain); area = the land's share of the world's power in " + str(power.years[-1]) + " (hegemony.json), all lands together as large as 2025's people at landPerMillion; "
                    "t = -log10 of the share who own more, high where the night lights are bright (assumed), with ranges between the cities (assumed). 'maps': where each tile's centre lies, by measure and year; its size there is the square root of what it holds.",
            "size": N, "landPerMillion": LAND_PER_MILLION, "total": round(power.total, 5), "years": power.years + LATER,
            "tiles": [dict(id=q["id"], zone=q["zone"], people=q["people"], area=round(q["area"], 6), half=round(q["half"], 5), top=round(q["top"], 3), lon=round(q["c"][0], 3), lat=round(q["c"][1], 3), scale=round(q["scale"], 6),
                           cx=round(q["cx"], 5), cy=round(q["cy"], 5)) for q in tiles],
            "maps": [{"id": m, "at": [[[round(float(v), 4) for v in P[k][order.index(t)] - (WEST if m == "people" else 0, 0)] for k in range(len(P))] for t in order]} for m, P in pos.items()]}
    json.dump(meta, open(os.path.join(OUT, "land.json"), "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))


def reached(tiles, pos, power):
    """The two lands that reach deepest into each other in any measure and step: (how deep in world units, measure, step, tile, tile)."""
    shore = Shore(tiles)
    area = np.array([q["area"] for q in tiles])
    deepest = (0., None, None, None, None)
    for m, P in pos.items():
        for k in range(len(P)):
            g = np.sqrt(np.array([power.areas(m, k)[q["id"]] for q in tiles]) / area)
            for i in range(len(tiles)):
                for j in range(len(tiles)):
                    if i == j or np.hypot(*(P[k][i] - P[k][j])) > shore.reach[i] * g[i] + shore.reach[j] * g[j]: continue
                    d = float(shore.inside(i, j, P[k], g)[0].max())
                    if d > deepest[0]: deepest = (d, m, k, tiles[i]["id"], tiles[j]["id"])
    return deepest


def same(order, power):
    """land.json, if it has these tiles and the years and measures of the data; else the run ends."""
    d = json.load(open(os.path.join(OUT, "land.json"), encoding="utf-8"))
    if sorted(t["id"] for t in d["tiles"]) != sorted(order) or d["years"] != power.years + LATER or sorted(m["id"] for m in d["maps"]) != sorted(power.measures):
        sys.exit("land.json has other tiles, years or measures than the data now: run land.py --layout for new places")
    return d


def placed(tiles, power):
    """Where the lands lie, as land.json has it, for every measure and step. Stops where they no longer fit there."""
    order = [q["id"] for q in tiles]
    d = same(order, power)
    ids = [t["id"] for t in d["tiles"]]
    of = [ids.index(t) for t in order]
    pos = {m["id"]: np.array(m["at"])[of].transpose(1, 0, 2) + (WEST if m["id"] == "people" else 0, 0) for m in d["maps"]}
    deep, measure, k, a, b = reached(tiles, pos, power)
    if deep > TOUCH:
        sys.exit(f"the lands have other sizes than the places of land.json were found for: {a} reaches {deep:.3f} into {b} "
                 f"({measure}, {int(d['years'][k])}): run land.py --layout for new places")
    return pos


def keep(tiles, pos, path):
    np.savez_compressed(path, pos=json.dumps({m: P.tolist() for m, P in pos.items()}), meta=json.dumps([{k: v for k, v in q.items() if k not in ("U", "V", "sdf", "light", "t")} for q in tiles], default=float),
                        **{f"{q['id']}|{k}": q[k] for q in tiles for k in ("sdf", "light")})


if __name__ == "__main__":
    import time
    t0 = time.time()
    CACHE = os.path.join(HERE, "land-cache.npz")
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    power = Power()
    # where the lands lay when the map was as large as its people: that map stays, as "people"
    was = json.load(open(os.path.join(HERE, "layout-people.json"), encoding="utf-8"))["at"]
    if "--fields" in sys.argv:         # same shapes and places, new ranks
        tiles = cached(CACHE)[0]
        fields(tiles)
        pos = placed(tiles, power)
    else:                              # new shapes and ranks, never the cached ones: they may be of other tiles or sizes; new places with --layout
        anew = "--layout" in sys.argv
        if not anew: same([t[0] for t in TILES], power)                # before the minutes that the shapes take
        tiles = build(power)
        pos = layout(tiles, power, was) if anew else placed(tiles, power)
        keep(tiles, pos, CACHE)
    np.savez_compressed(os.path.join(HERE, "land-ranks.npz"), **{q["id"]: q["t"] for q in tiles})
    os.makedirs(OUT, exist_ok=True)
    enc = b""
    for q in tiles:                    # t in 1/6000 (0 .. 10.9), the coast distance in 1/20,000 world units about 32768
        a = np.clip(q["t"] * 6000, 0, 65535).astype("<u2")
        b = np.clip(q["sdf"] * 20000 + 32768, 0, 65535).astype("<u2")
        # stored as differences along a row, which deflate packs well
        for c in (a, b):
            enc += np.diff(c.astype(np.int32), axis=1, prepend=0).astype("<i4").astype("<u2").tobytes()
    z = zlib.compressobj(9, zlib.DEFLATED, -15)
    packed = z.compress(enc) + z.flush()
    open(os.path.join(OUT, "ground.bytes"), "wb").write(packed)
    write(tiles, pos, power)
    P = pos["power"][power.now]
    print("bytes", len(packed), "sdf", min(q["sdf"].min() for q in tiles).round(2), max(q["sdf"].max() for q in tiles).round(2), round(time.time() - t0, 1), "s")
    if args:
        relief(tiles, P, args[0])
