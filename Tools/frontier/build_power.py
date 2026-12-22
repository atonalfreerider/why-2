#!/usr/bin/env python3
"""The power lens' data: Assets/Resources/Data/frontier/power.json. What each state spends, what its soldiers cost, the sea roads its goods take,
the straits they squeeze through, and the moves between states, given or withheld.

Measured values come from research/states.json and Assets/Resources/Data/economy/global.json with their sources (see "sources" in the output); what
Jev judged comes from moves-judged.json. Assumed here, and said in the output: where fleets cruise, which way goods take where several ways are open.

    python3 Tools/frontier/build_power.py
"""
import heapq
import json
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
import build  # noqa: E402
import land  # noqa: E402
from shapes import STRAITS as OPEN  # noqa: E402
from zones import IDS, NAMES  # noqa: E402

OUT = os.path.join(ROOT, "Assets/Resources/Data/frontier/power.json")
ECONOMY = os.path.join(ROOT, "Assets/Resources/Data/economy/global.json")


X0, Z0, NX, NZ, CELL = -7.6, -3.4, 1270, 560, .012            # the water's grid: a little more than the lands span


# ---------------------------------------------------------------- the water between the lands, 2025
class Water:
    """How far a point of the frontier is from the nearest coast (negative at sea), and which way the open water lies."""

    def __init__(self, tiles):
        self.tiles = tiles
        self.baked = {}
        self.id = {q["id"]: i for i, q in enumerate(tiles)}

    def centre(self, i):
        return np.array(self.tiles[i]["at"][build.YEARS.index(2025)])

    def place(self, tile, lon, lat):
        """A place on Earth, where its tile draws it."""
        i = self.id[tile]
        return self.centre(i) + land.local(self.tiles[i], lon, lat)

    def afloat(self, p, free):
        """The nearest place with so much water round it."""
        x, z = X0 + np.arange(NX) * CELL, Z0 + np.arange(NZ) * CELL
        far = np.hypot(x[None] - p[0], z[:, None] - p[1]) + np.where(self.field() > -free, 99, 0)
        j, i = np.unravel_index(np.argmin(far), far.shape)
        return np.array([x[i], z[j]])

    def field(self, only=None):
        """The distance over the whole frontier, once: a grid finer than the lands' own."""
        if only in self.baked:
            return self.baked[only]
        xs, zs = np.meshgrid(X0 + np.arange(NX) * CELL, Z0 + np.arange(NZ) * CELL)
        best = np.full(xs.shape, -9.)
        for i, q in enumerate(self.tiles):
            if only is not None and q["zone"] != only:
                continue
            c, h, n, s = self.centre(i), q["half"], q["sdf"].shape[0], q["sdf"]
            mx, mz = xs - c[0], zs - c[1]
            out = np.hypot(np.maximum(np.abs(mx) - h, 0), np.maximum(np.abs(mz) - h, 0))
            gx, gy = (np.clip((m + h) / (2 * h) * n - .5, 0, n - 1.001) for m in (mx, mz))
            ix, iy = gx.astype(int), gy.astype(int)
            fx, fy = gx - ix, gy - iy
            d = (s[iy, ix] * (1 - fx) + s[iy, ix + 1] * fx) * (1 - fy) + (s[iy + 1, ix] * (1 - fx) + s[iy + 1, ix + 1] * fx) * fy
            best = np.maximum(best, np.where(out > 0, np.minimum(d, 0) - out, d))
        self.baked[only] = best
        return best

    def coast(self, p, only=None):
        p, f = np.asarray(p, float), self.field(only)
        gx, gy = np.clip((p[..., 0] - X0) / CELL, 0, NX - 1.001), np.clip((p[..., 1] - Z0) / CELL, 0, NZ - 1.001)
        ix, iy = gx.astype(int), gy.astype(int)
        fx, fy = gx - ix, gy - iy
        return (f[iy, ix] * (1 - fx) + f[iy, ix + 1] * fx) * (1 - fy) + (f[iy + 1, ix] * (1 - fx) + f[iy + 1, ix + 1] * fx) * fy

    def slope(self, p, e=.012):
        dx, dz = np.array([e, 0]), np.array([0, e])
        return np.stack([self.coast(p + dx) - self.coast(p - dx), self.coast(p + dz) - self.coast(p - dz)], -1) / (2 * e)


def spline(points, step):
    """A smooth line through points (centripetal enough for even way-points), sampled about every <step>."""
    p = np.asarray(points, float)
    q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for i in range(1, len(q) - 2):
        n = max(1, int(round(np.hypot(*(q[i + 1] - q[i])) / step)))
        t = np.arange(n)[:, None] / n
        a, b, c, d = q[i - 1], q[i], q[i + 1], q[i + 2]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.vstack(out + [p[-1:]])


# ---------------------------------------------------------------- sea roads
# places ships meet or load: the land they lie off, longitude, latitude; the Pacific's ends lie at the picture's edges
NODES = {
    "LA": ("USA", -120.5, 33.0), "HOU": ("USA", -93.5, 27.8), "NYC": ("USA", -72.0, 39.6), "CTG": ("LAC.south", -76.5, 12.6), "PAN": ("LAC.north", -78.6, 6.6), "COL": ("LAC.north", -75.4, 12.4), "CAL": ("LAC.south", -80.0, -11.0), "BUE": ("LAC.south", -54.0, -37.5),
    "SAN": ("BRA", -43.0, -27.0), "MNR": ("MEX", -100.4, 25.6), "MNS": ("USA", -99.4, 28.0), "OTN": ("CAN", -80.5, 44.6), "OTS": ("USA", -84.0, 41.6),
    "ATL": ("EU27", -11.8, 41.6), "CHL": ("GBR", -7.5, 48.8), "ROT": ("EU27", 2.9, 53.6), "DVW": ("GBR", .6, 51.5), "DVE": ("EU27", 3.2, 50.7), "GIB": ("EU27", -7.4, 35.2), "MRS": ("EU27", 4.8, 43.6), "ALG": ("AFR", 3.0, 36.2),
    "MED": ("EU27", 17.5, 34.6), "HAI": ("MEA", 33.0, 32.6), "TUR": ("REU.turkey", 29.0, 35.4), "BSW": ("EU27", 21.5, 38.6), "BSE": ("REU.turkey", 39.0, 39.9), "BLW": ("EU27", 23.6, 53.8), "BLE": ("REU.east", 26.6, 53.8),
    "SUZ": ("AFR", 33.6, 28.8), "BAB": ("SAU", 40.5, 14.0), "HRN": ("MEA", 60.5, 21.0), "ARB": ("MEA", 63.0, 18.5), "HOR": ("MEA", 49.6, 27.1), "GLF": ("MEA", 50.6, 28.0),
    "LAG": ("AFR", 3.4, 3.0), "WAF": ("AFR", -22.0, 12.0), "CAP": ("AFR", 18.0, -39.0), "DUR": ("AFR", 35.0, -31.0), "MOM": ("AFR", 43.5, -5.0), "EAF": ("AFR", 55.0, 1.0),
    "BOM": ("IND", 70.6, 17.6), "LAK": ("IND", 68.8, .4), "COM": ("IND", 73.4, -4.6), "DON": ("IND", 81.4, -4.4), "CMB": ("SAS.lanka", 83.0, 4.6), "DAC": ("SAS.east", 90.4, 20.6), "BEN": ("IND", 87.0, 14.5), "AND": ("SEA", 94.0, 7.0), "SIN": ("SEA", 105.0, 1.6), "SGN": ("SEA", 108.6, 8.6),
    "SCS": ("TWN", 118.5, 23.4), "TWS": ("TWN", 119.3, 25.4), "FUJ": ("TWN", 121.4, 27.0), "SHA": ("CHN", 123.4, 31.4), "FUK": ("JPN", 129.2, 33.4), "BUS": ("KOR", 129.6, 34.9), "QIN": ("CHN", 119.6, 36.2), "INC": ("KOR", 126.8, 37.3),
    "KHH": ("TWN", 120.5, 24.7), "XIA": ("CHN", 116.6, 22.9), "PHN": ("TWN", 121.6, 20.8), "OCN": ("OCE", 156.0, -25.0), "PER": ("OCE", 112.6, -31.0), "JAV": ("SEA", 105.0, -9.6),
    "E1": (7.45, 1.18), "W1": (-7.25, 1.18), "E2": (7.45, -1.30), "W2": (-7.25, -1.30),
    "KZW": ("REU.asia", 78.0, 45.0), "KZE": ("CHN", 84.0, 44.6), "RUS": ("RUS", 113.0, 53.0), "RCN": ("CHN", 117.6, 48.6),
}
INLAND = {"MNR", "MNS", "OTN", "OTS", "DVW", "DVE", "MRS", "ALG", "BSW", "BSE", "BLW", "BLE", "QIN", "INC", "KHH", "XIA", "KZW", "KZE", "RUS", "RCN"}      # the ends of a crossing stand on the ground

# stretches between them; each finds its own way over the water. A stretch in CUT goes straight: over a border, or through a strait finer than the picture
EDGES = [
    ("E1", "SHA"), ("W1", "LA"), ("E2", "PHN"), ("W2", "LA"), ("W2", "PAN"), ("W2", "CAL"), ("PAN", "CAL"), ("PAN", "COL"), ("COL", "HOU"), ("CTG", "HOU"), ("CTG", "ATL"), ("CTG", "NYC"), ("HOU", "NYC"), ("HOU", "ATL"),
    ("NYC", "ATL"), ("ATL", "CHL"), ("ATL", "GIB"), ("CHL", "GIB"), ("CHL", "ROT"), ("DVW", "DVE"), ("GIB", "MED"), ("MRS", "ALG"), ("MED", "SUZ"), ("MED", "HAI"), ("HAI", "TUR"), ("BSW", "BSE"), ("BLW", "BLE"), ("SUZ", "BAB"),
    ("BAB", "HRN"), ("HRN", "ARB"), ("HRN", "HOR"), ("HOR", "GLF"), ("ARB", "BOM"), ("ARB", "EAF"), ("BOM", "LAK"), ("ARB", "LAK"), ("LAK", "COM"), ("EAF", "MOM"), ("EAF", "COM"), ("COM", "DON"), ("DON", "CMB"), ("DON", "AND"), ("CMB", "AND"), ("AND", "SIN"),
    ("AND", "BEN"), ("BEN", "DAC"), ("SIN", "SGN"), ("SGN", "SCS"), ("SCS", "TWS"), ("TWS", "FUJ"), ("FUJ", "FUK"), ("FUK", "SHA"), ("FUJ", "SHA"), ("SHA", "BUS"), ("SHA", "QIN"), ("QIN", "INC"), ("XIA", "KHH"), ("FUJ", "PHN"),
    ("PHN", "SCS"), ("PHN", "OCN"), ("E2", "OCN"), ("JAV", "PER"), ("DON", "JAV"), ("CAP", "COM"), ("CAP", "JAV"), ("CAP", "DUR"), ("DUR", "EAF"), ("CAP", "LAG"), ("CAP", "WAF"), ("LAG", "WAF"), ("WAF", "CHL"), ("WAF", "GIB"),
    ("LAG", "ATL"), ("SAN", "WAF"), ("SAN", "ATL"), ("SAN", "CAP"), ("SAN", "BUE"), ("MNR", "MNS"), ("OTN", "OTS"), ("KZW", "KZE"), ("RUS", "RCN"), ("COL", "CTG"), ("E1", "BUS"), ("BUS", "FUK"),
]
CUT = {("HRN", "HOR"), ("HOR", "GLF"), ("AND", "SIN"), ("PAN", "COL"), ("MNR", "MNS"), ("OTN", "OTS"), ("DVW", "DVE"), ("BSW", "BSE"), ("BLW", "BLE"), ("XIA", "KHH"), ("QIN", "INC"), ("KZW", "KZE"), ("RUS", "RCN"), ("MRS", "ALG")}

# through the two straits the lands keep open for them the ships go along the middle
THROUGH = {("AND", "SIN"): OPEN["malacca"], ("HRN", "HOR"): OPEN["hormuz"]}

# where a land's goods go to sea, by partner: (port, share); the shares are assumed
RED_SEA = 2023.88      # the first ship seized, 19 November 2023 (event red_sea)
RED = .27          # container routes back in the Red Sea by September 2026 (UNCTAD): the others still sail round the Cape
PORTS = {
    ("USA", "CHN"): [("LA", .72), ("HOU", .28)], ("USA", "SEA"): [("LA", 1)], ("USA", "JPN"): [("LA", 1)], ("USA", "KOR"): [("LA", 1)], ("USA", "TWN"): [("LA", 1)], ("USA", "OCE"): [("LA", 1)], ("USA", "LAC"): [("HOU", 1)], ("USA", "MEX"): [("MNS", 1)], ("USA", "CAN"): [("OTS", 1)],
    ("USA", "*"): [("NYC", 1)], ("CAN", "USA"): [("OTN", 1)], ("CAN", "*"): [("LA", 1)], ("MEX", "USA"): [("MNR", 1)], ("MEX", "*"): [("LA", 1)],
    ("LAC", "USA"): [("CTG", .6), ("CAL", .4)], ("LAC", "EU27"): [("CTG", .5), ("BUE", .5)], ("LAC", "CHN"): [("CAL", .65), ("CTG", .35)], ("BRA", "*"): [("SAN", 1)],
    ("GBR", "EU27"): [("DVW", 1)], ("GBR", "*"): [("CHL", 1)], ("EU27", "GBR"): [("DVE", 1)], ("EU27", "REU"): [("BSW", .7), ("BLW", .3)], ("EU27", "AFR"): [("MRS", .5), ("ROT", .5)], ("EU27", "*"): [("ROT", 1)],
    ("REU", "EU27"): [("BSE", .7), ("BLE", .3)], ("REU", "CHN"): [("TUR", .5), ("KZW", .5)], ("REU", "*"): [("TUR", 1)],
    ("AFR", "EU27"): [("ALG", .5), ("LAG", .5)], ("AFR", "USA"): [("LAG", 1)], ("AFR", "CHN"): [("MOM", .35), ("DUR", .35), ("LAG", .3)],
    ("MEA", "CHN"): [("GLF", 1)], ("MEA", "*"): [("GLF", .7), ("HAI", .3)], ("SAU", "*"): [("GLF", 1)], ("IND", "*"): [("BOM", 1)], ("SAS", "*"): [("CMB", .4), ("DAC", .6)],
    ("SEA", "CHN"): [("SGN", .55), ("SIN", .45)], ("SEA", "USA"): [("SGN", 1)], ("SEA", "*"): [("SIN", 1)], ("OCE", "EU27"): [("PER", 1)], ("OCE", "*"): [("OCN", 1)],
    ("CHN", "REU"): [("SHA", .5), ("KZE", .5)], ("CHN", "RUS"): [("RCN", 1)], ("CHN", "KOR"): [("QIN", 1)], ("CHN", "TWN"): [("XIA", 1)], ("CHN", "*"): [("SHA", 1)],
    ("RUS", "CHN"): [("RUS", 1)], ("TWN", "CHN"): [("KHH", 1)], ("TWN", "*"): [("PHN", 1)], ("KOR", "CHN"): [("INC", 1)], ("KOR", "*"): [("BUS", 1)], ("JPN", "*"): [("FUK", 1)],
}
PACIFIC = {"E1": (180, 47), "W1": (180, 47), "E2": (180, 24), "W2": (180, 24)}      # where the map's edges cut the ocean: longitude, latitude
PAIRS_FROM = 95        # two-way trade between two of the thirteen economies that gets ships of its own, US$ bn


def nodes(water):
    """Where the places ships meet lie in the picture of 2025: off their coast, with water round them."""
    out = {}
    for k, at in NODES.items():
        p = np.array(at, float) if len(at) == 2 else water.place(*at)
        out[k] = p if k in INLAND or len(at) == 2 else water.afloat(p, .03 if k == "HOR" else .055)      # the Gulf has no more room
    return out


class Chart:
    """The shortest way over open water from one place to another: it keeps off the coasts, and no gap that is only the picture's is a strait."""
    EVERY = 3                     # cells of the water's grid to a step

    def __init__(self, water):
        self.x, self.z = X0 + np.arange(NX)[::self.EVERY] * CELL, Z0 + np.arange(NZ)[::self.EVERY] * CELL
        free = -water.field()[::self.EVERY, ::self.EVERY]
        self.cost = np.where(free < .012, 60, 1 + 2.5 * np.exp(-np.maximum(free, 0) / .05)).tolist()

    def way(self, a, b):
        near = lambda p: (int(np.argmin(np.abs(self.z - p[1]))), int(np.argmin(np.abs(self.x - p[0]))))
        start, end = near(a), near(b)
        rows, cols, cost = len(self.z), len(self.x), self.cost
        done, best, back, heap = set(), {start: 0.}, {}, [(0., 0., start)]
        steps = [(i, j, math.hypot(i, j)) for i in (-2, -1, 0, 1, 2) for j in (-2, -1, 0, 1, 2) if math.gcd(i, j) == 1]
        while heap:
            _, c, n = heapq.heappop(heap)
            if n == end: break
            if n in done: continue
            done.add(n)
            for i, j, l in steps:
                m = n[0] + i, n[1] + j
                if not (0 <= m[0] < rows and 0 <= m[1] < cols) or m in done: continue
                d = c + l * .5 * (cost[n[0]][n[1]] + cost[m[0]][m[1]])
                if d < best.get(m, 1e9):
                    best[m], back[m] = d, n
                    heapq.heappush(heap, (d + math.hypot(m[0] - end[0], m[1] - end[1]), d, m))
        line = [end]
        while line[-1] != start: line.append(back[line[-1]])
        return np.vstack([a] + [(self.x[j], self.z[i]) for i, j in line[::-1][1:-1]] + [b])


def even(p, step):
    """A line's points again, about <step> apart."""
    along = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))])
    s = np.linspace(0, along[-1], max(2, int(round(along[-1] / step)) + 1))
    return np.stack([np.interp(s, along, p[:, k]) for k in (0, 1)], -1)


def smooth(water, p, clear=.085, keep=.012, rounds=160):
    """A line drawn straight by its own tension and pushed off the coasts."""
    home = p.copy()
    for _ in range(rounds if len(p) > 3 else 0):
        push = -water.slope(p) * np.clip(water.coast(p) + clear, 0, .1)[:, None]
        mid = p.copy()
        mid[1:-1] = (p[:-2] + p[2:]) / 2
        q = p + .45 * (mid - p) + .35 * push + keep * (home - p)
        p[1:-1] = q[1:-1]
    return p


def roads(water):
    """The stretches in the water: smooth, clear of the coasts, narrow where the passage is."""
    out, at, chart = {}, nodes(water), Chart(water)
    for a, b in EDGES:
        cut = (a, b) in CUT
        via = [water.place(THROUGH[a, b][0], *q[:2]) for q in THROUGH[a, b][1]] if (a, b) in THROUGH else []
        if via and np.hypot(*(via[0] - at[a])) > np.hypot(*(via[-1] - at[a])): via = via[::-1]
        p = even(spline([at[a], *via, at[b]], .01) if via else np.vstack([at[a], at[b]]) if cut else chart.way(at[a], at[b]), .045)
        if not cut: p = smooth(water, p)
        d = water.coast(p)
        width = np.clip(-.42 * d, .008, .045)
        if cut:
            width = np.minimum(width, .012)
        for _ in range(4):
            width[1:-1] = .25 * width[:-2] + .5 * width[1:-1] + .25 * width[2:]
        out[a, b] = np.c_[p, width]
        worst = float(d[1:-1].max()) if len(d) > 2 else -1
        if worst > -.003 and not cut:
            print(f"  road {a}-{b} touches land: {worst:+.3f} at {p[1:-1][int(np.argmax(d[1:-1]))].round(2)}")
    return out


def miles(a, b):
    """How far two places ships meet are from each other on Earth, km."""
    (x, y), (u, v) = (map(math.radians, PACIFIC[n] if n in PACIFIC else NODES[n][1:]) for n in (a, b))
    return 6371 * math.acos(min(1., math.sin(y) * math.sin(v) + math.cos(y) * math.cos(v) * math.cos(x - u)))


def way(edges, a, b, shut=()):
    """The shortest way from a to b over the roads, as (edge, forward) steps: the shortest on Earth. On a map where Africa is small the Cape is no detour."""
    graph = {}
    for k, (u, v) in enumerate(edges):
        if u in shut or v in shut:
            continue
        graph.setdefault(u, []).append((v, miles(u, v), k, True))
        graph.setdefault(v, []).append((u, miles(u, v), k, False))
    for u, v in (("E1", "W1"), ("E2", "W2")):              # the Pacific, cut by the map's edges
        graph.setdefault(u, []).append((v, 0., -1, True))
        graph.setdefault(v, []).append((u, 0., -1, True))
    seen, heap = {}, [(0., a, None, None)]
    while heap:
        c, n, back, step = heapq.heappop(heap)
        if n in seen:
            continue
        seen[n] = (back, step, c)
        for m, l, k, f in graph.get(n, []):
            if m not in seen:
                heapq.heappush(heap, (c + l, m, n, (k, f)))
    if b not in seen:
        return None
    steps, n = [], b
    while n != a:
        back, step, _ = seen[n]
        steps.append(step)
        n = back
    return steps[::-1], seen[b][2]


def port(a, b):
    return PORTS.get((a, b)) or PORTS.get((a, "*"))


def routes(edges, states, economy):
    """Every flow of goods on its way: from, to, billions of dollars a year each way, the stretches it takes."""
    flows = {}
    for f in states["trade"]["flows"]:
        a, b = f["from"], f["to"]
        k = (a, b) if a in ("USA", "EU27", "CHN") else (b, a)
        flows.setdefault(k, [0, 0])[0 if k == (a, b) else 1] = f["value"]
    order, matrix = economy["trade"]["order"], economy["trade"]["matrix"]
    for i, a in enumerate(order):
        for j in range(i + 1, len(order)):
            b = order[j]
            if (matrix[i][j] or 0) + (matrix[j][i] or 0) >= PAIRS_FROM:
                flows[a, b] = [matrix[i][j], matrix[j][i]]
    atlantic = {"ROT", "NYC", "HOU", "CHL", "TUR", "HAI", "LAG"}
    out = []
    for (a, b), (go, come) in flows.items():
        for pa, sa in port(a, b):
            for pb, sb in port(b, a):
                if a == "EU27" and b in ("AFR", "REU") and (pa, pb) not in (("MRS", "ALG"), ("ROT", "LAG"), ("BSW", "BSE"), ("BLW", "BLE")):
                    continue
                if (a, b) == ("CHN", "REU") and (pa, pb) not in (("SHA", "TUR"), ("KZE", "KZW")):
                    continue
                part = sa * sb if a not in ("EU27", "CHN") or b not in ("AFR", "REU") or len(port(a, b)) == 1 else sa
                if part <= 0:
                    continue
                red, _ = way(edges, pa, pb)
                names = list(edges)
                through = any(k >= 0 and names[k] == ("SUZ", "BAB") for k, _ in red)
                ways = [(red, 1., None)]
                if through:                                    # which share of its ships a way shows before the attacks in the Red Sea, and after
                    cape = way(edges, pa, pb, shut=("SUZ",))
                    ways = [(red, 1., [RED_SEA, 1, RED]), (cape[0], 1 - RED, [RED_SEA, 0, 1])]
                for w, s, then in ways:
                    out.append({"from": a, "to": b, "bn": [round(go * part * s, 1), round(come * part * s, 1)], "way": w, **({"then": then} if then else {})})
    return out


# ---------------------------------------------------------------- the paths between two states
# where the stones of a pair lie, from the first state to the second: over free water, clear of lands and roads
PATHS = {
    ("USA", "CHN"): [("USA", -104, 51.6), ("USA", -97, 55.8), ("USA", -82, 60), ("GBR", -11.3, 59.8), ("GBR", -1.8, 62.2), ("EU27", 32.5, 73.6),
                     ("RUS", 55, 76, 0, .38), ("RUS", 105, 81, 0, .32), ("RUS", 140, 77, .1, .28), ("RUS", 168, 62, .24, .05), ("RUS", 150, 49, .22, .1), ("CHN", 134, 49, .2, .12)],
    ("USA", "EU27"): [("USA", -73.2, 30.4), ("USA", -70.8, 34), ("EU27", -15, 42), ("EU27.ireland", -12.4, 53)],
    ("RUS", "EU27"): [("RUS", 26, 52), ("REU.east", 36, 55.6), ("REU.east", 27, 57.6), ("EU27", 30, 59.6)],
    ("IND", "CHN"): [("IND", 81.4, 29.2), ("CHN", 90, 26.4), ("CHN", 96, 26)],
}


def trail(water, pair):
    """The line of a pair's stones in the picture of 2025, off the coasts."""
    return smooth(water, even(spline([water.place(*p[:3]) + np.array(p[3:] or (0, 0)) for p in PATHS[pair]], .05), .05), clear=.12, keep=.03)


# ---------------------------------------------------------------- fleets
def on_the_wall(guard):
    """The more a state guards, the more of its soldiers stand on the wall: a fifth of them to four fifths (assumed)."""
    return float(np.clip(.2 + .65 * ((guard - .3) / .6) ** 3, .2, .85))


# water kept free for the names at the ends of the first path, beside the straits and before two south coasts, as they stand in the world's view, and for the
# ships that wait at Hormuz: x and z from and to, reckoned from the place itself
NAMED = {"start": (-1.12, .18, -.05, .82), "end": (.31, .54, 1.56, .97), "taiwanStrait": (1.47, .13, 2.68, .51), "malacca": (-1.01, -.90, -.21, -.63), "hormuz": (-.19, -.69, .26, -.04), "panama": (-1.05, -.41, -.24, -.09), "india": (-.36, -.56, .36, 0), "africa": (-.34, -.5, .34, 0)}

# American ships cruise off their own coast and where the numbered fleets do: the north Atlantic, the Indian Ocean, the western Pacific (how many of them where is assumed)
CRUISE = {"USA": [("USA", -132, 46), ("USA", -127, 29), ("GBR", -14, 58), ("IND", 57, -8), ("JPN", 146, 32)]}


def fleets(water, edges, states, tempers):
    """Where each state's ships cruise: in groups on slow rounds off its own coasts, clear of other lands, of the roads, the stones and the names, and not behind a land (assumed)."""
    lines = np.vstack([e[:, :2] for e in edges.values()])
    trails = {p: trail(water, p) for p in PATHS}
    stones = np.vstack(list(trails.values()))
    seat = {"start": trails["USA", "CHN"][0], "end": trails["USA", "CHN"][-1], **{k: narrows(water, edges[e]) for k, _, _, e in STRAITS}, "india": water.place("IND", 77.5, 8), "africa": water.place("AFR", 22, -34.5)}
    kept = [(*(seat[k] + b[:2]), *(seat[k] + b[2:])) for k, b in NAMED.items()]
    xs, zs = np.meshgrid(np.arange(-6.6, 6.9, .05), np.arange(-2.95, 3.0, .05))
    grid = np.stack([xs.ravel(), zs.ravel()], -1)
    coast = water.coast(grid)
    road = np.min([np.hypot(*(grid - lines[k:k + 1]).T) for k in range(0, len(lines), 2)], axis=0)
    path = np.min([np.hypot(*(grid - stones[k:k + 1]).T) for k in range(0, len(stones))], axis=0)
    named = np.min([np.hypot(np.maximum(0, np.maximum(a - grid[:, 0], grid[:, 0] - c)), np.maximum(0, np.maximum(b - grid[:, 1], grid[:, 1] - d))) for a, b, c, d in kept], axis=0)
    behind = np.mean([water.coast(grid - (0, s)) > 0 for s in (.15, .3, .45, .6)], axis=0)       # the viewer looks from the south, over the mountains
    room = np.where(coast < -.14, 1., 0) * np.clip(road / .24, .06, 1) * np.clip(-coast / .30, 0, 1) * (1 - .8 * behind)
    out, taken = [], []
    order = sorted(IDS, key=lambda z: -states["zones"][z]["militarySpending"]["value"])
    for z in order:
        bn = states["zones"][z]["militarySpending"]["value"]
        ships = int(round(bn * (1 - on_the_wall(tempers["state:" + z]["guard"]))))
        groups = max(1, int(round(ships / (122 if ships > 500 else 60 if ships > 120 else 50))))
        own = water.coast(grid, only=z)
        far = .20 + .34 * min(1, ships / 500)
        near = .32 + .12 * min(1, ships / 500)
        home = room * np.exp(-(np.minimum(0, own + near) / far) ** 2 - (np.maximum(0, own + near) / .16) ** 2)
        for g in range(groups):
            n = ships // groups + (1 if g < ships % groups else 0)
            size = .17 + .0018 * n
            s = home.copy()
            for at in CRUISE.get(z, [])[g:g + 1]:
                s = room * np.exp(-np.sum((grid - water.place(*at)) ** 2, -1) / .3 ** 2)
            s *= np.clip((path - .10 - .62 * size) / .12, 0, 1) * np.clip((named - .7 * size) / .12, 0, 1)
            for t, apart in taken:
                s *= np.clip((np.hypot(*(grid - t).T) - .6 * (apart + size)) / .3, 0, 1)
            k = int(np.argmax(s))
            if s[k] < .01:
                break
            c = grid[k]
            taken.append((c, size))
            slope = water.slope(c[None])[0]
            turn = math.degrees(math.atan2(slope[0], -slope[1]))            # along the coast
            free = float(min(-coast[k], path[k] - .10, named[k]))
            i = max((j for j, q in enumerate(water.tiles)), key=lambda j: water_tile(water, j, c))
            m = c - water.centre(i)
            out.append({"zone": z, "tile": i, "u": round(float(m[0]), 3), "v": round(float(m[1]), 3), "turn": round(turn), "a": round(min(.24, .55 * free), 3), "b": round(min(.09, .24 * free), 3), "ships": n})
        got = sum(f["ships"] for f in out if f["zone"] == z)
        if got < ships:
            print(f"  {z}: only {got} of {ships} ships found water")
    return out


def water_tile(water, i, p):
    q = water.tiles[i]
    m = np.abs(p - water.centre(i))
    return -float(np.hypot(*np.maximum(m - .8 * q["half"], 0))) - .1 * float(np.hypot(*m))


# ---------------------------------------------------------------- states
def spending(states, economy, people):
    """What a state spends per person a year, US$ at market prices, 2024.

    For the thirteen economies: government spending as a share of GDP times GDP per person, both IMF. The files hold no market GDP for the seven lands that are
    regions, only what all of them have together; it is shared out by their income at purchasing power and how prices rise with income among the thirteen."""
    E = economy["economies"]
    P = {z["id"]: z for z in people["zones"]}

    def line(z):
        r = P[z]["gdpPerPerson"]["line2021"]
        return float(np.interp(2024, [a["year"] for a in r], [a["value"] for a in r]))

    def heads(z):
        r = P[z]["population"]
        return float(np.interp(2024, [a["year"] for a in r], [a["value"] for a in r])) * 1e3

    gdp = {z: E[z]["gdp"]["value"] * 1e3 / E[z]["population"]["value"] for z in IDS if z in E}
    b, a = np.polyfit([math.log(line(z)) for z in gdp], [math.log(gdp[z] / line(z)) for z in gdp], 1)
    seven = [z for z in IDS if z not in E]
    guess = {z: line(z) * math.exp(a + b * math.log(line(z))) for z in seven}
    k = E["ROW"]["gdp"]["value"] * 1e9 / sum(guess[z] * heads(z) for z in seven)
    out = {}
    for z in IDS:
        share = E[z]["govSpending"]["value"] if z in E else states["zones"][z]["governmentSpending"]["previous"]["value"]
        per = gdp.get(z, guess.get(z, 0) * k)
        out[z] = (per * share / 100, share, z not in E)
    return out


# ---------------------------------------------------------------- straits
# name, the land it moves with, the road through it: it lies where that road is narrowest
STRAITS = [
    ("taiwanStrait", "Taiwan Strait", "TWN", ("TWS", "FUJ")),
    ("malacca", "Strait of Malacca", "SEA", ("AND", "SIN")),
    ("hormuz", "Strait of Hormuz", "MEA", ("HRN", "HOR")),
    ("suezBab", "Suez and the Red Sea", "SAU", ("SUZ", "BAB")),
    ("panama", "Panama Canal", "LAC.north", ("PAN", "COL")),
]


def narrows(water, line):
    """The place of a road with the least water beside it, or in the middle of the land it cuts."""
    d = water.coast(line[1:-1, :2])
    return line[1 + int(np.argmax(d)), :2]


def straits(water, edges, states, economy):
    """The narrow places: one number each on the picture, two or three in the card, all with their source."""
    C = {c["id"]: c for c in states["chokepoints"]}
    events = {e["id"]: e for e in economy["events"]}
    names = list(edges)

    def of(v):
        return {"value": v["value"], "unit": v["unit"], "when": str(v.get("date") or v.get("year")), "basis": v["basis"], "source": v["source"], "url": v["url"]}

    since, unknown = when(C["hormuz"]["since"]["value"]), [int(states["asOf"][:4]) + 1, ""]          # nobody knows these numbers for years to come
    chips, strait, mal, hor, suez, pan = C["advancedChips"], C["taiwanStrait"], C["malacca"], C["hormuz"], C["suezBab"], C["panama"]
    fewer = -hor["ships"]["value"]
    text = {
        "taiwanStrait": ([[1980, ""], [2020, f"{chips['share']['value']}% of advanced chips"], unknown],
                         "Ships between East Asia and the west pass here, beside the factories that make most of the best chips.",
                         [("Best chips made beside it", chips["share"], ""), ("Sea trade that passes", strait["share"], "≈")]),
        "malacca": ([[1980, ""], [2010, f"≈{mal['trade']['value']:.0f}% of sea trade"], unknown],
                    "The short way between the Indian Ocean and East Asia.",
                    [("Sea trade that passes", mal["trade"], "≈"), ("Oil shipped by sea", mal["share"], "")]),
        "hormuz": ([[1980, ""], [2010, f"{hor['share']['value']}% of the world's oil"], [since, f"{fewer}% fewer ships"], unknown],
                   "The only way out of the Gulf by sea. Since the war of February 2026 few ships dare to pass; the others wait.",
                   [("World's oil that passed in 2025", hor["share"], ""), ("Ships lost since", {**hor["ships"], "value": fewer}, "")]),
        "suezBab": ([[1980, ""], [2010, f"≈{suez['share']['value']:.0f}% of sea trade"], [RED_SEA, f"{suez['state']['value']}% of usual traffic"], unknown],
                    "The short way between Europe and Asia. Since the attacks of 2023 most ships sail round Africa instead.",
                    [("Sea trade that passed in 2022", suez["share"], "≈"), ("Container routes back by 2026", suez["state"], "")]),
        "panama": ([[1980, ""], [2010, f"≈{pan['share']['value']:.0f}% of sea trade"], unknown],
                   "The short way between the two coasts of America.",
                   [("Sea trade that passes", pan["share"], "≈"), ("Oil shipped by sea", pan["oil"], "")]),
    }
    out = []
    for k, name, tile, edge in STRAITS:
        says, words, rows = text[k]
        i = water.id[tile]
        m = narrows(water, edges[edge]) - water.centre(i)
        out.append({"id": k, "name": name, "tile": i, "u": round(float(m[0]), 3), "v": round(float(m[1]), 3), "road": names.index(edge) + 1, "says": says, "text": words,
                    "rows": [{"label": l, "value": f"{sign}{v['value']:.0f}%", "share": round(v["value"] / 100, 3), **{"of": of(v)}} for l, v, sign in rows]})
    # how much of each strait's traffic passes, from when on
    out[2]["shut"] = [since, round(1 - fewer / 100, 2)]
    out[3]["shut"] = [RED_SEA, suez["state"]["value"] / 100]
    assert events["red_sea"]["start"].startswith("2023-11"), events["red_sea"]["start"]
    return out


# ---------------------------------------------------------------- moves between two states
def when(date):
    """A date as a year with its fraction."""
    y, m, d = (int(v) for v in date.split("-"))
    return round(y + (30.44 * (m - 1) + d - 1) / 365.25, 3)


SAME = 14 / 365.25          # an answer comes within two weeks
FIRST, REPLY = .5, .3       # points of average tariff that count as a move, and as an answer

# what happened and who did it, in few words, by the day it took effect
ROUNDS = {
    "2018-03-23": "US taxes steel", "2018-07-01": "China cuts tariffs", "2018-07-06": "US tariffs, first round", "2018-08-23": "US tariffs, second round", "2018-09-24": "US tariffs, third round", "2019-01-01": "China spares American cars",
    "2019-06-01": "US raises third round", "2019-09-01": "US tariffs, fourth round", "2020-02-14": "Phase One deal", "2024-09-27": "US taxes electric cars", "2025-01-01": "US taxes silicon", "2025-02-04": "US 10% on everything",
    "2025-03-04": "US 10% more", "2025-03-12": "US taxes steel again", "2025-04-05": "US taxes nearly everyone", "2025-04-09": "US singles out China", "2025-04-10": "US raises once more", "2025-04-11": "US spares electronics",
    "2025-05-03": "US taxes car parts", "2025-05-14": "truce in Geneva", "2025-06-04": "US doubles steel tariffs", "2025-08-18": "US widens steel tariffs", "2025-11-10": "November deal", "2026-02-20": "US court ends tariffs",
    "2026-02-24": "US 10% on everyone", "2026-04-06": "US eases steel tariffs", "2026-07-24": "US taxes 60 economies",
}


ANNOUNCED = {"2025-04-05": "2025-04-02"}        # announced before it took effect, and answered before (series, row of 2025-09-08)


def tariff_moves(economy):
    """Each side's moves out of the series of average tariffs: up is withheld, down is given."""
    moves, last, day = [], None, {}
    for r in economy["tariffs"]["series"]:                     # two rows of one day are one move
        day[r["date"]] = r
    for d, r in day.items():
        if last:
            for by, key in enumerate(("usOnChina", "chinaOnUs")):
                step = round(r[key] - last[key], 2)
                if abs(step) >= REPLY:
                    moves.append({"date": d, "by": by, "given": 1. if step < 0 else 0., "size": abs(step), "text": ROUNDS.get(d)})
        last = r
    return moves


def rounds(moves):
    """Moves paired: the opener, and the other side's answer in kind if it came within two weeks."""
    first = {id(m): when(ANNOUNCED.get(m["date"], m["date"])) for m in moves}
    moves = sorted(moves, key=lambda m: (first[id(m)], m["by"]))
    used, out = set(), []
    for i, m in enumerate(moves):
        if i in used or m.get("size", 1) < FIRST:
            continue
        used.add(i)
        t = first[id(m)]
        reply = next((j for j, n in enumerate(moves) if j not in used and n["by"] != m["by"] and n["given"] == m["given"] and 0 <= when(n["date"]) - t <= SAME), None)
        r = {"t": when(m["date"]), "date": m["date"], "by": m["by"], "given": m["given"], "text": m["text"]}
        assert m["text"], f"no words for the move of {m['date']}"
        if reply is not None:
            used.add(reply)
            r["answer"] = round((when(moves[reply]["date"]) - t) * 365.25)
        out.append(r)
    left = [moves[j]["date"] for j in range(len(moves)) if j not in used]
    if left:
        print("  smaller moves left out:", ", ".join(left))
    return out


def paths(water, economy, states, judged):
    """The four pairs. Tariffs are counted, events were judged (given or withheld) by Jev; dates come from the events."""
    E = {e["id"]: e for e in economy["events"]}
    sources = {}

    def event(k, by, text=None, date=None, given=None):
        e, j = E[k], judged[k]
        if e["status"] != "verified":
            print(f"  left out until its source is checked: {k}")
            return None
        sources[k] = e["url"]
        kind = {"given": 1., "withheld": 0., "mixed": .5}[j["move"]] if given is None else given
        return {"date": date or e["start"], "by": by, "given": kind, "text": text or TOLD[k]}

    # the state before: both sides trade as they did
    def before(date, text):
        return {"t": when(date), "date": date, "by": 0, "given": 1., "text": text, "answer": 0}

    truce = next(t for t in states["truce"]["timeline"] if t["value"].startswith("Extended by two months"))
    sources["truce"] = truce["url"]
    china = tariff_moves(economy) + [
        event("us_chip_controls", 0, "US limits chips"), event("china_minerals", 1, "China limits gallium"), event("china_graphite", 1, "China limits graphite"), event("us_dec2024_chips", 0, "US limits more chips"), event("china_ban_us", 1, "China bans gallium for US"),
        event("china_rare_earths", 1, "China limits rare earths"), event("us_china_30for30", 0, "$30B eased each way"), event("us_china_30for30", 1, "$30B eased each way"),
        {"date": truce["date"], "by": 0, "given": 1., "text": "truce extended"}, {"date": truce["date"], "by": 1, "given": 1., "text": "truce extended"}]
    europe = [
        event("us_232_2018", 0), event("airbus_boeing", 0, "US taxes aircraft"), event("airbus_boeing", 0, "aircraft tariffs lifted", E["airbus_boeing"]["end"], 1.), event("airbus_boeing", 1, "aircraft tariffs lifted", E["airbus_boeing"]["end"], 1.),
        event("us_232_2025", 0, "US taxes steel again"), event("us_eu_pledges", 1), event("us_eu_turnberry", 0), event("greenland", 0), event("greenland", 0, "US withdraws threat", E["greenland"]["end"], 1.), event("us_301_forced_labour", 0)]
    russia = [
        event("ukraine_war", 0), event("russia_reserves", 1), event("russia_sanctions", 1), event("russia_gas", 0), event("eu_crude_embargo", 1), event("graham_act", 1)]
    india = [
        event("galwan", 1), event("brics", 1), event("galwan", 0, "border patrols agreed", E["galwan"]["end"], 1.), event("galwan", 1, "border patrols agreed", E["galwan"]["end"], 1.)]
    series = {}
    for r in economy["tariffs"]["series"]:
        series[r["date"]] = [when(r["date"]), r["usOnChina"], r["chinaOnUs"]]
    out = []
    for (a, b), name, sides, moves, start in (
            (("USA", "CHN"), "United States and China", ["United States", "China"], china, before("2018-01-01", "trade as before")),
            (("USA", "EU27"), "United States and Europe", ["United States", "Europe"], europe, before("2018-01-01", "trade as before")),
            (("RUS", "EU27"), "Russia and the West", ["Russia", "The West"], russia, before("2021-01-01", "Europe buys Russia's gas")),
            (("IND", "CHN"), "India and China", ["India", "China"], india, before("2018-01-01", "trade as before"))):
        line = trail(water, (a, b))
        near = water.coast(line)
        if near[2:-2].max() > -.05:
            print(f"  path {a}-{b} comes near land: {near[2:-2].max():+.3f}")
        r = [start] + rounds([m for m in moves if m])
        hard, kind = [m for m in r[1:] if m["given"] == 0], [m for m in r[1:] if m["given"] == 1]
        out.append({"from": a, "to": b, "name": name, "sides": sides, "line": [round(float(v), 3) for p in line for v in (*p, .10)], "rounds": r,
                    "withheld": len(hard), "struckBack": sum("answer" in m for m in hard), "given": len(kind), "returned": sum("answer" in m for m in kind)})
        print(f"{name}: {len(r)} rounds; withheld {len(hard)}, struck back {out[-1]['struckBack']}; given {len(kind)}, returned {out[-1]['returned']}")
        for m in r:
            print("    ", m["date"], sides[m["by"]], {1.: "gives", 0.: "withholds", .5: "gives a little"}[m["given"]], "-", m["text"], f"(answered in {m['answer']} days)" if "answer" in m else "")
    out[0]["rates"] = [v for i, v in enumerate(series.values()) if i == 0 or v[1:] != list(series.values())[i - 1][1:]]
    return out, sources


# judged events in the words of a card, with who did it where one side did
TOLD = {
    "usmca": "North American trade pact", "saudi_russia_price_war": "oil price war", "us_232_2018": "US taxes steel", "japan_korea_controls": "Japan limits chip materials", "us_china_phase_one": "Phase One deal", "galwan": "soldiers clash at Galwan",
    "ukraine_war": "Russia invades Ukraine", "russia_reserves": "West freezes Russia's reserves", "russia_gas": "Russia cuts gas", "russia_sanctions": "US bans Russian oil", "eu_crude_embargo": "Europe stops buying oil", "china_russia": "partnership without limits", "china_japan_seafood": "China bans Japanese fish", "eu_china_ev": "Europe taxes Chinese cars",
    "brics": "BRICS widened", "us_mexico_2025": "US taxes Mexican goods", "us_canada_2025": "US taxes Canadian goods", "us_brazil": "US taxes Brazil 40%", "us_uk_epd": "US and Britain trade deal", "us_eu_turnberry": "US caps tariffs at 15%", "us_eu_pledges": "Europe pledges purchases", "us_japan_deal": "US caps tariffs at 15%",
    "us_japan_investment": "Japan pledges $550B", "us_korea_taiwan_deals": "US caps tariffs at 15%", "us_korea_investment": "Korea pledges $350B", "us_india_penalty": "US tariff over Russian oil", "china_japan_dual_use": "China limits exports to Japan", "canada_china_canola": "canola and car tariffs eased",
    "mexico_nonfta": "Mexico taxes Chinese goods", "greenland": "US threat over Greenland", "us_india_deal": "US cuts tariff to 18%", "iran_war": "war with Iran", "hormuz_disruption": "Hormuz shut", "us_brazil_301": "US taxes Brazil 25%", "us_301_forced_labour": "US taxes 60 economies", "us_canada_338": "US taxes Canada 50%",
    "graham_act": "US 500% tariff, with waivers", "taiwan_pressure": "China drills round Taiwan", "iran_sanctions": "US sanctions on Iran", "red_sea": "ships attacked in the Red Sea", "quad": "the Quad's leaders meet", "uae_leaves_opec": "Emirates leave OPEC", "nato_pledge": "NATO pledges 5% for defence",
}
BY_ZONE = {"MEA": ["iran_war", "hormuz_disruption", "iran_sanctions"], "TWN": ["taiwan_pressure"], "OCE": ["quad"], "SAU": ["saudi_russia_price_war"]}
ONLY = {"graham_act": ("USA", "RUS"), "hormuz_disruption": ("MEA", "SAU", "IND", "JPN", "KOR")}
WORDS = {"given": 1., "withheld": 0., "mixed": .5}


def last_moves(economy, judged, pairs):
    """The last three moves each land took part in: when, what, given or withheld, by whom; not answered 0, answered in kind 1, made by both together 2, not clear -1."""
    names = dict(zip(IDS, NAMES)) if not isinstance(NAMES, dict) else NAMES
    out = {}
    for z in IDS:
        found = []
        for e in economy["events"]:
            j = judged.get(e["id"])
            if e["id"] not in TOLD or e["status"] != "verified" or not j or j["move"] not in WORDS or z not in ONLY.get(e["id"], e["parties"] + [k for k, v in BY_ZONE.items() if e["id"] in v]):
                continue
            found.append([e["start"], TOLD[e["id"]], WORDS[j["move"]], j["first"], 1 if j["inKind"] == "answered" else 2 if j["together"] > .8 else {"not answered": 0}.get(j["inKind"], -1)])
        for p in pairs:
            if z not in (p["from"], p["to"]) or p["from"] == "RUS" or (p["from"], p["to"]) != ("USA", "CHN") and z in ("USA", "CHN"):
                continue                                          # the West is more than the Union: those moves come from the events
            seen = {f[1] for f in found}
            for r in p["rounds"][1:]:
                if r["text"] not in seen:
                    found.append([r["date"], r["text"], r["given"], p["from"] if r["by"] == 0 else p["to"], 1 if "answer" in r else 0])
        if z in ("USA", "CHN"):                                  # these two have moves enough with each other
            found = [f for f in found if f[0] >= "2026-02"]
        found.sort(key=lambda f: f[0], reverse=True)
        out[z] = found[:3]
    return out


# alliances in words a reader has met
# an alliance as the map calls it, and shorter, as a card does
PACTS = {"NATO": ("NATO", "NATO"), "EU": ("European Union", "European Union"), "USMCA": ("North American trade pact", "North American pact"), "BRICS": ("BRICS", "BRICS"), "SCO": ("Shanghai pact", "Shanghai pact"),
         "RCEP": ("Asian trade pact", "Asian pact"), "CPTPP": ("Pacific trade pact", "Pacific pact"), "AUKUS": ("AUKUS", "AUKUS"), "Quad": ("The Quad", "Quad"), "OPEC+": ("OPEC+", "OPEC+"), "G7": ("Group of Seven", "Group of Seven")}


def pacts(states):
    """The alliances, in the order of world.json, with the years in which the countries of each land joined."""
    out = []
    for b in states["blocs"]:
        joined = {}
        for m in b["members"]:
            year, month = (m["since"].split("-") + ["1"])[:2]
            joined.setdefault(m["zone"], []).append(round(int(year) + (int(month) - 1) / 12, 2))
        assert {z: len(v) for z, v in joined.items()} == {z: len(v["members"]) for z, v in b["byZone"].items()}, b["id"]
        out.append({"id": b["id"], "name": PACTS[b["id"]][0], "brief": PACTS[b["id"]][1], "joined": {z: sorted(v) for z, v in joined.items()}})
    return out


def sources(states, economy, used):
    """Where the numbers come from, for the cards."""
    U = states["zones"]["USA"]
    return {
        "asOf": states["asOf"],
        "spending": {"source": U["governmentSpending"]["source"] + "; GDP per person: IMF World Economic Outlook, 2024", "url": U["governmentSpending"]["url"],
                     "note": "Government spending as a share of GDP times GDP per person at market prices, 2024. For lands that are regions GDP per person is estimated from income at purchasing power."},
        "military": {"source": U["militarySpending"]["source"], "url": U["militarySpending"]["url"]}, "democracy": {"source": U["electoralDemocracyIndex"]["source"], "url": U["electoralDemocracyIndex"]["url"]},
        "warheads": {"source": U["nuclearWarheads"]["source"], "url": U["nuclearWarheads"]["url"]},
        "pacts": {"source": "; ".join(sorted({b["memberCount"]["source"] for b in states["blocs"]})), "url": "; ".join(sorted({b["memberCount"]["url"] for b in states["blocs"]}))},
        "trade": {"source": states["trade"]["flows"][0]["source"], "url": states["trade"]["flows"][0]["url"].split("/USA+")[0], "note": "Goods, 2025, between the United States, the European Union or China and every other land; between other economies 2024. The way goods take where several are open, the ports they use, and trade in years other than 2025 are assumed."},
        "tariffs": {"source": economy["tariffs"]["source"], "url": economy["tariffs"]["url"], "note": economy["tariffs"]["caveat"]},
        "moves": {"source": "events in economy/global.json; given or withheld judged by Jev (moves-judged.json)", "url": used},
        "fleets": {"note": "Where a fleet cruises is assumed; how many soldiers stand on the wall follows how much a state guards, judged by Jev."},
    }


def main():
    states = build.load("research/states.json")
    people = build.load("research/people.json")
    tempers = build.load("tempers-judged.json")
    economy = json.load(open(ECONOMY, encoding="utf-8"))
    water = Water(build.tiles())
    spend = spending(states, economy, people)
    ranked = sorted(IDS, key=lambda z: -states["zones"][z]["militarySpending"]["value"])
    zones = []
    for z in IDS:
        s = states["zones"][z]
        per, share, rough = spend[z]
        zones.append({"id": z, "spend": build.sig(per), "share": round(share, 1), "rough": rough, "military": s["militarySpending"]["value"], "rank": ranked.index(z) + 1, "democracy": round(s["electoralDemocracyIndex"]["value"], 3),
                      "warheads": s["nuclearWarheads"]["value"], "countries": s["countries"]})
        print(f"{z:5s} spends {per:8,.0f} a person{' (estimated)' if rough else ''}, {share:.1f}% of income; soldiers {s['militarySpending']['value']:.1f}bn, democracy {zones[-1]['democracy']}")
    edges = roads(water)
    flows = routes(edges, states, economy)
    fleet = fleets(water, edges, states, tempers)
    print(f"{len(edges)} stretches, {len(flows)} ways, {sum(sum(f['bn']) for f in flows):,.0f}bn of goods; {len(fleet)} groups of {sum(f['ships'] for f in fleet)} ships")
    judged = build.load("moves-judged.json")
    pairs, used = paths(water, economy, states, judged)
    recent = last_moves(economy, judged, pairs)
    for z in zones:
        z["moves"] = recent[z["id"]]
        print(z["id"], "|", "; ".join(f"{m[0]} {m[1]} ({ {1.: 'given', 0.: 'withheld', .5: 'part given'}[m[2]] } by {m[3]}{ {0: '', 1: ', answered', 2: ', together', -1: ', unclear'}[m[4]] })" for m in z["moves"]))
    power = {"note": "Made by Tools/frontier/build_power.py.", "sources": sources(states, economy, used), "zones": zones, "fleets": fleet, "straits": straits(water, edges, states, economy), "pacts": pacts(states), "paths": pairs,
             "roads": [[round(float(v), 3) for p in e for v in p] for e in edges.values()],
             "ways": [{"from": f["from"], "to": f["to"], "bn": f["bn"], "way": [0 if k < 0 else (k + 1) * (1 if fwd else -1) for k, fwd in f["way"]], **({"then": f["then"]} if "then" in f else {})} for f in flows]}
    json.dump(power, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    print(f"{os.path.getsize(OUT) / 1024:.0f} KB")


if __name__ == "__main__":
    main()
