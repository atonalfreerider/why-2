#!/usr/bin/env python3
"""The rules as one white drawing: E8, and what branches off it. Writes Assets/Resources/Data/laws/shapes.json.

    python3 Tools/laws/shapes.py                 works out the drawing and writes it
    python3 Tools/laws/shapes.py --check         only checks what is written: E8 itself, and that nothing in a layout touches anything else
    python3 Tools/laws/shapes.py --draw DIR      draws every layout as a picture, with the equations as they are typeset

**E8**: its 240 roots seen along the Coxeter plane, eight rings of thirty, and the 6,720 lines between nearest neighbours. Because the
picture is the same after a thirtieth of a turn, eight rings (radius, turn) and 224 lines say all of it.

**The layouts** are drawings on one flat sheet. A place on it is counted in canvas units of the screen it was made for (1920 x 1080 wide,
500 x 889 tall), from the Big Bang: x to the right, y up. Every equation stands where its measured size (formulas.json) fits:

- `rules`: E8 with the Big Bang at its topmost point; five main branches, one for each question; on each its kinds of law with what they say in
  plain words, and on their stems the laws, the best proven first. How many more there are than there is room for stands at the end of the stem.
- `near`: for each question a sheet of its own, on which every one of its laws has its equation and room for its name.
- `round`: the small E8 of "Everything" with the equations of the kinds round it.

A list of an equation is [x, y, scale, how white]: its middle, canvas units for each pixel of its picture, 0 to 1.
"""
import argparse
import json
import math
import os
import re
import sys

import numpy as np
from PIL import ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import plan  # noqa: E402

DATA = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data", "laws")
OUT = os.path.join(DATA, "shapes.json")

# Five questions that every law answers; the fifteen kinds of law hang on them.
QUESTIONS = [
    ("stays", "What stays the same?", ["symmetry", "balance"]),
    ("cheapest", "What is the best way?", ["least", "game"]),
    ("likely", "What is likely?", ["disorder", "chance", "information"]),
    ("grows", "What grows?", ["growth", "limit", "selection", "chase"]),
    ("reaches", "What reaches what?", ["pull", "spread", "network", "scaling"]),
]

# how white an equation is: how well its law is proven
WHITE = dict(law=.98, rule=.74, model=.52, conjecture=.36, fell=.27)
ORDER = list(WHITE)


# ------------------------------------------------------------------------------------------------ the book and the typeset equations

def laws():
    """Every law under the first of its kinds: kind -> [(id, grade, name)], the best proven first, then in the order of the book."""
    out = {f: [] for f in plan.FORMS}
    for era, *_ in plan.ERAS:
        if era in plan.WAITING:
            continue
        for x in json.load(open(os.path.join(HERE, "eras", era + ".json"), encoding="utf-8"))["laws"]:
            out[x["forms"][0]].append((x["id"], x["grade"], x["name"]))
    for k in out:
        out[k].sort(key=lambda x: ORDER.index(x[1]))
    return out


TYPESET = json.load(open(os.path.join(DATA, "formulas.json"), encoding="utf-8"))
SIZE = {k: (v["w"], v["h"]) for k, v in TYPESET["items"].items()}
LETTER = TYPESET["letters"]


# ------------------------------------------------------------------------------------------------ E8

def e8():
    """Eight rings (radius, turn in degrees of the point nearest the top) and 224 lines (ring, place, ring, place)."""
    R = []
    for i in range(8):
        for j in range(i + 1, 8):
            for a in (1, -1):
                for b in (1, -1):
                    r = np.zeros(8)
                    r[i], r[j] = a, b
                    R.append(r)
    for k in range(256):
        s = np.array([1 if k >> i & 1 else -1 for i in range(8)]) / 2
        if (s < 0).sum() % 2 == 0:
            R.append(s)
    R = np.array(R)
    S = np.array([[1, -1, 0, 0, 0, 0, 0, 0], [0, 1, -1, 0, 0, 0, 0, 0], [0, 0, 1, -1, 0, 0, 0, 0], [0, 0, 0, 1, -1, 0, 0, 0], [0, 0, 0, 0, 1, -1, 0, 0], [0, 0, 0, 0, 0, 1, 1, 0],
                  [-.5] * 8, [0, 0, 0, 0, 0, 1, -1, 0]], float)
    C = np.eye(8)
    for s in S:
        C = C @ (np.eye(8) - 2 * np.outer(s, s) / (s @ s))
    w, U = np.linalg.eig(C)
    k = int(np.argmin(np.abs(w - np.exp(2j * math.pi / 30))))
    p, q = U[:, k].real, U[:, k].imag
    p = p / np.linalg.norm(p)
    q = q - p * (p @ q)
    q = q / np.linalg.norm(q)
    P = np.stack([R @ p, R @ q], -1)
    P /= np.hypot(*P.T).max()
    radius, angle = np.hypot(*P.T), np.degrees(np.arctan2(P[:, 0], P[:, 1]))          # from the top, clockwise
    rings = sorted(set(np.round(radius, 6)))
    ring = np.array([rings.index(x) for x in np.round(radius, 6)])
    angle -= angle[ring == 7][0]                                                      # one of the outermost points is the topmost
    first = [min(a % 12 if a % 12 < 11.9999 else 0 for a in angle[ring == k]) for k in range(8)]
    place = np.array([round((a - first[r]) / 12) % 30 for a, r in zip(angle, ring)])
    joined = {(ring[i], place[i], ring[j], place[j]) for i, j in np.argwhere(np.abs(R @ R.T - 1) < 1e-9)}
    lines, seen = [], set()
    for a, i, b, j in sorted(tuple(map(int, x)) for x in joined):
        if (a, i, b, j) in seen:
            continue
        for t in range(30):
            seen |= {(a, (i + t) % 30, b, (j + t) % 30), (b, (j + t) % 30, a, (i + t) % 30)}
        lines.append((a, i, b, j))
    return dict(rings=[[round(float(r), 5), round(float(t), 4)] for r, t in zip(rings, first)], lines=[x for line in lines for x in line])


def spread_out(star):
    """The 240 points (ring by ring) and the 6,720 lines between them, as the app makes them from the short form."""
    P = np.array([[r * math.sin(math.radians(t + 12 * k)), r * math.cos(math.radians(t + 12 * k))] for r, t in star["rings"] for k in range(30)])
    L = np.array(star["lines"]).reshape(-1, 4)
    E = np.array([(a * 30 + (i + t) % 30, b * 30 + (j + t) % 30) for a, i, b, j in L for t in range(30)])
    return P, E


# ------------------------------------------------------------------------------------------------ words

FONT = ImageFont.truetype("/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf", 100)      # the app's own letters


def length(text, size):
    return FONT.getlength(re.sub("<[^>]*>", "", text)) * size / 100


def broken(text, size, wide):
    """How a name stands in so much room: (how many words are on the first of two lines, or 0 for one line; its width)."""
    if length(text, size) <= wide:
        return 0, length(text, size)
    words = text.split(" ")
    ways = [(max(length(" ".join(words[:i]), size), length(" ".join(words[i:]), size)), i) for i in range(1, len(words))]
    w, i = min(ways)
    return i, w


# ------------------------------------------------------------------------------------------------ a sheet

class Sheet:
    """One layout while it is worked out: places in canvas units from the top left of its screen, y down."""

    def __init__(self, wide, high, bang, star):
        self.wide, self.high, self.bang, self.star = wide, high, bang, star
        self.unit, self.letter = 1.0, 14.0
        self.eqs, self.names, self.twigs, self.lines, self.words, self.ways, self.of, self.far, self.more = {}, {}, {}, [], {}, [], {}, {}, {}

    def eq(self, key, x, y, k, white, side=0):
        """An equation, its middle at y; x is its middle (side 0), its left (1) or its right end (-1)."""
        self.eqs[key] = (x + side * SIZE[key][0] * k / 2, y, k, white)

    def box(self, key):
        x, y, k, _ = self.eqs[key]
        w, h = SIZE[key]
        return x - w * k / 2, y - h * k / 2, x + w * k / 2, y + h * k / 2

    def line(self, points, thick, white, far):
        """A line through the points; its thickness and light at both ends, and how far from E8 it begins along the root."""
        points = np.asarray(points, float)
        self.lines.append((points, thick, white, (far, far + run(points)[-1])))
        return self.lines[-1]


def run(points):
    """How far along a line each of its points lies."""
    return np.concatenate([[0], np.cumsum(np.hypot(*np.diff(points, axis=0).T))])


def curve(a, b, c, d, n=24):
    t = np.linspace(0, 1, n + 1)[:, None]
    a, b, c, d = (np.asarray(p, float) for p in (a, b, c, d))
    return (1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t * t * c + t ** 3 * d


def bent(a, b, c, d, over=None):
    """The same, first over other places: over is (two places that draw the line, the place it comes to) of the first piece."""
    return curve(a, b, c, d) if over is None else np.concatenate([curve(a, *over)[:-1], curve(over[2], b, c, d)])


TWIG = 4                                                                    # pieces of a twig


def twig(x, y, tip, foot):
    """From the stem at (x, y) out and down to the tip, as a side root leaves a root."""
    return curve((x, y), (x + (tip - x) * .35, y + (foot - y) * .55), (x + (tip - x) * .6, foot), (tip, foot), TWIG)


def more(n):
    """What stands at the end of a stem for the laws there is no room for; the app writes the same."""
    return f"+{n} more \u203a"


class Look:
    """How a stem is set: letters are heights in canvas units, at least and at most for each grade."""
    letters = ((14.5, 17), (13.5, 14.5), (13.5, 14), (13.5, 13.5), (13.5, 13.5))
    head, thick, gap, reach, after = 27, (3.0, 1.1), 7, 18, 14
    under, over = 6, 5  # how far a stem keeps from what stands across it, above and below
    none = False        # no law is written, only how many there are, beside the stem
    own = 1             # laws of this many grades may take a row of their own
    more, thin = 14, .9 # the size of the words for those there is no room for, and how thick the twig to them is
    said = 15           # the size of what a kind says in plain words, under its equation
    asks = 21           # the size of the questions
    named = 0           # the size of the names under all equations; 0: the laws have none

    def __init__(self, **k):
        self.__dict__.update(k)


def stem(s, look, kinds, book, xs, way, bottom, room):
    """A stem down from the end of `way` (the root's line from E8 to here) through its kinds: at each its equation, under it the laws left and
    right on twigs, the best proven first, each where the root has come least far. With two places in xs the root forks under the equation. A law
    too long for a side has a row of its own, on the stem, if its grade is one of the first `own`. How many found no room stands on the last twig.
    Returns where the stem ends."""
    top, far, mid = way[-1][1], run(np.asarray(way))[-1], sum(xs) / len(xs)
    lay = {k: 0 if look.none else len(book[k]) for k in kinds}
    s.letter = look.named or look.said
    off = .25 * s.letter                                                     # how far a name keeps from its equation

    def large(law, grade, wide):
        """The scale at which a law fits so wide a room, or 0."""
        g = ORDER.index(grade)
        k = min(look.letters[g][1] / LETTER, wide / SIZE[law][0])
        return k if k >= look.letters[g][0] / LETTER else 0

    def named(key):
        return look.named or key.startswith("form:")

    def block(key, name, k, wide):
        """How high an equation and the name under it are, and how the name is broken."""
        cut = broken(name, s.letter, wide)[0] if named(key) else 0
        return SIZE[key][1] * k + ((1 if cut == 0 else 2) * 1.1 * s.letter + off if named(key) else 0), cut

    def write(key, x, y, k, white, side, cut):
        s.eq(key, x, y + SIZE[key][1] * k / 2, k, white, side)
        if named(key):
            s.names[key] = (x, y + SIZE[key][1] * k + off, side, cut)

    def go(draw):
        y, pieces = top + look.over, []
        for kind in kinds:
            key = "form:" + kind
            k = min(look.head / LETTER, (room[0] + room[1] - 8) / SIZE[key][0])
            tall, cut = block(key, plan.FORMS[kind][0], k, room[0] + room[1] - 8)
            if draw:
                write(key, mid, y, k, 1.0, 0, cut)
                s.of[key] = len(s.ways)
                s.far[key] = far + y - top
            under = y + tall + look.under
            begin, ways = under, [list(way) + [(mid, under)]]
            on = kind != kinds[-1]                                           # it goes on into the next kind, or ends here
            if len(xs) > 1:                                                  # the root forks under the equation
                begin = under + 34
                forks = [curve((mid, under), (mid, under + 24), (x, under + 4), (x, begin), 16) for x in xs]
                ways = [list(way) + [(mid, y)] + list(f) for f in forks]
                if draw:
                    for f in forks:
                        s.line(f, (look.thick[0] * .9, look.thick[0] * .75), (.92, .9), far + under - top)
            mine = [len(s.ways) + i for i in range(len(xs))]
            if draw:
                s.ways += ways
            if look.none:
                foot = begin + (look.more * 1.4 if look.more else 8 if on else 0)
                if draw and look.more:
                    s.more[kind] = (mid + .7 * look.reach, begin + look.more * .7, look.more, 1, len(book[kind]), far + begin - top, mine[0])
                pieces.append((0, begin, foot, on))
                y = foot + look.over
                continue
            side = {(i, d): begin + look.gap * (2 if d < 0 else 2.8) for i in range(len(xs)) for d in (-1, 1)}
            last, left, bare = [begin] * len(xs), lay[kind], 0
            for law, grade, name in book[kind]:
                ks = {q: large(law, grade, room[(q[1] + 1) // 2] - look.reach) for q in side}
                whole = large(law, grade, room[0] + room[1] - 8) if ORDER.index(grade) < look.own else 0
                if left <= 0 or not (any(ks.values()) or whole):
                    bare += 1
                    continue
                left -= 1
                if not any(ks.values()):                                     # a row of its own: the stem stops above it and goes on under it
                    i = min(range(len(xs)), key=lambda i: max(side[i, -1], side[i, 1]))
                    y0 = max(side[i, -1], side[i, 1]) + 3
                    tall, cut = block(law, name, whole, room[0] + room[1] - 8)
                    if draw:
                        write(law, xs[i], y0, whole, WHITE[grade], 0, cut)
                        s.of[law], s.far[law] = mine[i], far + y0 - top
                    pieces.append((i, last[i], y0 - 4, True))
                    last[i] = y0 + tall + 4
                    side[i, -1], side[i, 1] = last[i] + 9, last[i] + 14
                    continue
                i, d = min((q for q in side if ks[q]), key=lambda q: (side[q], q[0]))
                k = ks[i, d]
                tall, cut = block(law, name, k, room[(d + 1) // 2] - look.reach)
                y0, ym = side[i, d], side[i, d] + SIZE[law][1] * k / 2
                if draw:
                    write(law, xs[i] + d * look.reach, y0, k, WHITE[grade], d, cut)
                    p = twig(xs[i], max(ym - 10, last[i]), xs[i] + d * (look.reach - 4), ym)
                    s.twigs[law] = (p, (.75, .25 + .6 * WHITE[grade]))
                    s.of[law], s.far[law] = mine[i], far + ym - top + look.reach
                side[i, d] += tall + look.gap
            tips = list(last)                                                # where the last twig leaves the stem
            if bare and look.more:
                i, d = min(side, key=lambda q: (side[q], -q[1]))
                ym = side[i, d] + look.more * .55
                if draw:
                    s.line(twig(xs[i], max(ym - 10, last[i]), xs[i] + d * (look.reach - 4), ym), (look.thin, look.thin), (.6, .4), far + ym - top)
                    s.more[kind] = (xs[i] + d * look.reach, ym, look.more, d, bare, far + ym - top + look.reach, mine[i])
                side[i, d] += look.more * 1.1 + look.gap
            ends = [max(side[i, -1], side[i, 1]) - look.gap if left < lay[kind] or bare and look.more else begin for i in range(len(xs))]
            foot = max(ends)
            y = foot + look.after
            for i in range(len(xs)):
                pieces.append((i, last[i], y - look.over if on else max(last[i], ends[i] - 12), on))
        if draw:
            for i, a, b, on in pieces:
                w = [look.thick[0] + (look.thick[1] - look.thick[0]) * (q - top) / max(foot - top, 1) for q in (a, b)]
                s.line([(xs[i], a), (xs[i], (a + b) / 2), (xs[i], b)], w, (.92, .92 if on else .3), far + a - top)
        return foot

    while go(False) > bottom:
        most = max(kinds, key=lambda k: lay[k] / (len(book[k]) + 6) ** .5)
        if lay[most] <= 0:
            break
        can = sum(max(large(l, g, max(room) - look.reach), large(l, g, sum(room) - 8) * (ORDER.index(g) < look.own)) > 0 for l, g, _ in book[most])
        lay[most] = min(lay[most], can) - 1
    return go(True)


def outer(s, degrees):
    """The point of E8's outermost ring nearest an angle, counted from the top, clockwise."""
    x, y, r = s.star
    a = math.radians(round(degrees / 12) * 12)
    return np.array([x + r * math.sin(a), y - r * math.cos(a)])


def touches(a, b, air=0.0):
    return a[0] - air < b[2] and b[0] - air < a[2] and a[1] - air < b[3] and b[1] - air < a[3]


# ------------------------------------------------------------------------------------------------ the layouts

TEXT = {i: text for i, text, _ in QUESTIONS}
KINDS = {i: kinds for i, _, kinds in QUESTIONS}
WIDE, TALL = (1920, 1080), (500, 889)
STAR = dict(wide=((812, 160), (812, 350, 190)), tall=((250, 136), (250, 218, 82)))      # the Big Bang, and E8 right under it


def root(s, look, book, question, degrees, at, ways, columns, bottom, room, over=None):
    """One question: a main branch from a point of E8 (degrees from the top) to the question itself, which stands across it as the heading of what hangs there,
    its middle at x, its upper edge at y. ways: the two places that draw the branch. columns: [(x, top, kinds)]; with more than one the branch forks under
    the question. over: another piece of the way comes first (two places that draw it, the place it comes to)."""
    x, y = at
    main = bent(outer(s, degrees), *ways, (x, y - 3), over)
    s.line(main, look.main, (1.0, .92), 0)
    s.words[question] = (TEXT[question], x, y + look.asks * .5, look.asks, 1, .97, 0)
    under = y + look.asks * 1.1
    for cx, top, kinds in columns:
        way = np.concatenate([main, [(x, under)]])
        if len(columns) > 1:
            fork = curve((x, under + 2), (x, under + 2 + (top - under) * .7), (cx, under + (top - under) * .1), (cx, top))
            s.line(fork, (look.main[1], look.main[1] * .9), (.92, .92), run(way)[-1])
            way = np.concatenate([way, fork])
        stem(s, look, kinds, book, (cx,), way, bottom.get(cx, bottom[0]), room.get(cx, room[0]))


def rules_wide(book):
    s = Sheet(*WIDE, *STAR["wide"])
    look = Look(main=(4.4, 3.0))
    B, R = {0: 978, 172: 936, 470: 936}, {0: (150, 150), 172: (146, 142), 470: (142, 138), 812: (150, 150)}
    root(s, look, book, "stays", 312, (172, 182), ((500, 112), (172, 112)), [(172, 0, KINDS["stays"])], B, R)
    root(s, look, book, "likely", 288, (470, 296), ((545, 262), (470, 236)), [(470, 0, ["chance", "disorder", "information"])], B, R)
    root(s, look, book, "cheapest", 180, (812, 566), ((812, 548), (812, 555)), [(812, 0, KINDS["cheapest"])], B, R)
    root(s, look, book, "grows", 84, (1146, 350), ((1075, 328), (1146, 296)), [(1146, 0, KINDS["grows"])], B, R)
    root(s, look, book, "reaches", 60, (1602, 240), ((1120, 186), (1602, 180)), [(1456, 304, ["pull", "network"]), (1748, 304, ["spread", "scaling"])], B, R)
    s.words["bang"] = ("Big Bang", 786, 146, 18, 2, .95, 0)
    return s


def rules_tall(book):
    s = Sheet(*TALL, *STAR["tall"])
    look = Look(head=16, thick=(1.6, 1.1), under=3, over=3, reach=9, main=(2.3, 1.7), none=True, more=9.6, said=10.4, asks=14.6)
    B, R = {0: 716}, {0: (76, 76)}
    root(s, look, book, "stays", 300, (84, 172), ((130, 150), (84, 138)), [(84, 0, KINDS["stays"])], B, R)
    root(s, look, book, "likely", 216, (84, 440), ((167, 412), (84, 396)), [(84, 0, ["chance", "disorder", "information"])], B, R, ((186, 300), (167, 306), (167, 336)))
    root(s, look, book, "cheapest", 180, (250, 322), ((250, 306), (250, 312)), [(250, 0, KINDS["cheapest"])], B, R)
    root(s, look, book, "grows", 72, (416, 196), ((370, 182), (416, 162)), [(416, 0, KINDS["grows"])], B, R)
    root(s, look, book, "reaches", 144, (333, 520), ((333, 380), (333, 480)), [(416, 566, ["spread", "scaling"]), (250, 566, ["pull", "network"])], B, R, ((314, 300), (333, 306), (333, 336)))
    s.words["bang"] = ("Big Bang", 238, 127, 11.5, 2, .95, 0)
    return s


def tour_wide(book):
    """The tour speaks from a card at the left: the drawing beside it, with fewer laws, as large as ever."""
    s = Sheet(*WIDE, (1180, 142), (1180, 312, 170))
    look = Look(main=(4.2, 2.8), head=25, letters=((13.5, 16), (13.5, 14), (13.5, 14), (13.5, 13.5), (13.5, 13.5)))
    B, R = {0: 958}, {0: (118, 118), 700: (112, 116), 1735: (138, 150), 1450: (134, 132)}
    root(s, look, book, "stays", 300, (700, 214), ((880, 128), (700, 146)), [(700, 0, KINDS["stays"])], B, R)
    root(s, look, book, "likely", 240, (934, 446), ((985, 412), (934, 404)), [(934, 0, ["chance", "disorder", "information"])], B, R)
    root(s, look, book, "cheapest", 180, (1180, 508), ((1180, 490), (1180, 498)), [(1180, 0, KINDS["cheapest"])], B, R)
    root(s, look, book, "grows", 96, (1450, 350), ((1400, 336), (1450, 304)), [(1450, 0, KINDS["grows"])], B, R)
    root(s, look, book, "reaches", 60, (1735, 246), ((1440, 166), (1735, 172)), [(1735, 0, KINDS["reaches"])], B, R)
    s.words["bang"] = ("Big Bang", 1156, 128, 18, 2, .95, 0)
    return s


def tour_tall(book):
    """The tour's card stands at the foot of a tall screen: the drawing above it, the kinds alone."""
    s = Sheet(*TALL, (250, 112), (250, 164, 52))
    look = Look(head=14, thick=(1.5, 1.1), under=2.5, over=2.5, main=(2.1, 1.6), none=True, more=0, said=9.6, asks=12.6)
    B, R = {0: 486}, {0: (76, 76)}
    root(s, look, book, "stays", 300, (84, 140), ((150, 118), (84, 108)), [(84, 0, KINDS["stays"])], B, R)
    root(s, look, book, "likely", 216, (84, 288), ((168, 280), (84, 254)), [(84, 0, ["chance", "disorder", "information"])], B, R, ((204, 216), (168, 214), (168, 236)))
    root(s, look, book, "cheapest", 180, (250, 226), ((250, 219), (250, 221)), [(250, 0, KINDS["cheapest"])], B, R)
    root(s, look, book, "grows", 72, (416, 140), ((350, 122), (416, 112)), [(416, 0, KINDS["grows"])], B, R)
    root(s, look, book, "reaches", 144, (333, 352), ((333, 260), (333, 330)), [(416, 388, ["spread", "scaling"]), (250, 388, ["pull", "network"])], B, R, ((296, 216), (333, 214), (333, 236)))
    s.words["bang"] = ("Big Bang", 238, 104, 11.5, 2, .95, 0)
    return s


# the near looks: the middle of the sheet in the drawing of the rules, how much nearer the eye is, where the main branch leaves E8, the columns
# (the places of its stems, the kinds, the room to either side of a stem), the largest letters and the air between two laws
NEAR = dict(
    wide=dict(stays=((70, 600), .55, 312, [((345,), ["symmetry"], 312), ((960, 1576), ["balance"], 304)], 18.5, 11),
              cheapest=((812, 880), .55, 180, [((360,), ["least"], 280), ((1040, 1580), ["game"], 260)], 18, 10),
              likely=((640, 870), .55, 204, [((258, 726), ["chance"], 234), ((1194,), ["disorder"], 234), ((1662,), ["information"], 234)], 14.5, 6),
              grows=((1010, 870), .55, 156, [((258, 726), ["growth"], 234), ((1194,), ["limit"], 234), ((1662,), ["selection", "chase"], 234)], 15.0, 7),
              reaches=((1570, 660), .55, 84, [((252,), ["pull"], 236), ((658,), ["spread"], 169), ((974,), ["network"], 146), ((1316, 1707), ["scaling"], 194)], 14.5, 6)),
    tall=dict(stays=((120, 580), .6, 240), cheapest=((250, 580), .6, 180), likely=((170, 580), .6, 204), grows=((380, 580), .6, 120), reaches=((330, 580), .6, 156)))


def near(book, shape, question):
    """One question by itself: all its laws written, with room for a name under each."""
    W, H = WIDE if shape == "wide" else TALL
    (cx, cy), unit, degrees, *more = NEAR[shape][question]
    (bx, by), (x, y, r) = STAR[shape]
    at = lambda a, b: (W / 2 + (a - cx) / unit, H / 2 + (b - cy) / unit)
    s = Sheet(W, H, at(bx, by), (*at(x, y), r / unit))
    s.unit = unit
    start = outer(s, degrees)
    if shape == "tall":
        look = Look(letters=((8.8, 11.5),) * 5, head=18, thick=(1.8, 1.0), gap=8, reach=11, after=12, own=5, named=12, main=(2.4, 1.8))
        side = -1 if start[0] < W / 2 else 1
        way = curve(start, start + ((start[0] - s.star[0]) * .5, (start[1] - s.star[1]) * .5), (W / 2 + side * 4, 40), (W / 2, 128))
        s.line(way, look.main, (1.0, .92), 0)
        s.high = stem(s, look, KINDS[question], book, (W / 2,), way, 1e9, (242, 242)) + 30
        return s
    columns, large, gap = more
    look = Look(letters=((13.5, large),) * 5, head=min(1.8 * large, 30), thick=(3.0, 1.6), gap=gap, reach=17, after=18, own=5, named=14, main=(4.4, 3.4))
    trunk = np.array([min(max(start[0], 700), 1500), 88.0])
    way = curve(start, start + ((start[0] - s.star[0]) * .4, (start[1] - s.star[1]) * .4), trunk - (0, 90), trunk)
    s.line(way, look.main, (1.0, .95), 0)
    for xs, kinds, room in columns:
        x = sum(xs) / len(xs)
        fork = curve(trunk, trunk + (0, 30), (x, trunk[1] + 4), (x, 146))
        s.line(fork, (3.8, 3.0), (.95, .92), run(way)[-1])
        stem(s, look, kinds, book, xs, np.concatenate([way, fork[1:]]), 1e9, (room, room))
    return s


def round_(shape):
    """The small E8 of "Everything", its place counted from the lower left of the screen: the equations of the kinds round it. A squarish screen has the button and
    the land nearer at its right, so that only four short ones stand there; a tall one has seven, all beside it."""
    many = ["least", "symmetry", "growth", "scaling", "chance", "disorder", "pull"]
    if shape == "wide":
        x, y, r, letter, W, H, high = 262, 752, 108, 14.5, *WIDE, 152
        sides = (-1, many, -high, high), (1, ["information", "network", "balance", "limit", "spread", "game", "selection", "chase"], -high, high)
    elif shape == "square":
        x, y, r, letter, W, H, high = 236, 764, 88, 14.5, 1440, 1080, 150
        sides = (-1, many, -high, high), (1, ["network", "balance", "limit", "information"], -92, 128)
    else:
        x, y, r, letter, W, H, high = 60, 581, 44, 9.2, *TALL, 58
        sides = (1, ["least", "symmetry", "scaling", "pull", "chance", "disorder", "information"], -high, high),
    s = Sheet(W, H, None, (x, y, r))
    k = letter / LETTER
    for d, kinds, top, foot in sides:
        tall = [SIZE["form:" + kind][1] * k for kind in kinds]
        air, at = (foot - top - sum(tall)) / max(len(kinds) - 1, 1), y + top
        for i, kind in enumerate(kinds):
            to = at + tall[i] / 2
            at += tall[i] + air
            t = (to - y) / high
            p = outer(s, 90 + t * 66 if d > 0 else 270 - t * 66)
            end = x + d * r * (1.28 + .2 * (1 - t * t))
            s.line(curve(p, p + ((p[0] - x) * .22, (p[1] - y) * .22), (end - d * r * .2, to), (end, to), 12), (.7, .6) if shape == "tall" else (1.3, 1.0), (.75, .6), 0)
            s.eq("form:" + kind, end + d * r * .05, to, k, .80, d)
    return s


def layouts():
    book = laws()
    out = {"rules-wide": rules_wide(book), "rules-tall": rules_tall(book), "tour-wide": tour_wide(book), "tour-tall": tour_tall(book), "round-wide": round_("wide"), "round-square": round_("square"),
           "round-tall": round_("tall"),
           # "Cosmos": E8 alone, small under the Big Bang; an upright screen has no room for it there
           "round-cosmos": Sheet(*WIDE, None, (167, 800, 102))}
    for shape in NEAR:
        for q in NEAR[shape]:
            out[f"near-{shape}-{q}"] = near(book, shape, q)
    return out


# ------------------------------------------------------------------------------------------------ checking

# what the screen itself keeps: the title, the buttons, the key, the line of time; and our own line, which runs out of the Big Bang to the right
KEPT = {"rules-wide": [(0, 0, 600, 104), (1560, 0, 1920, 62), (0, 942, 400, 1080), (0, 988, 1920, 1080), (812, 140, 1920, 182)], "rules-tall": [(0, 0, 500, 98), (0, 726, 500, 889), (250, 112, 500, 132)],
        "tour-wide": [(0, 0, 600, 104), (0, 380, 572, 700), (1560, 0, 1920, 62), (0, 942, 400, 1080), (0, 988, 1920, 1080), (1180, 124, 1920, 160)], "tour-tall": [(0, 0, 500, 92), (0, 492, 500, 889), (250, 104, 500, 120)],
        "near-wide": [(0, 0, 600, 104), (1560, 0, 1920, 62), (0, 942, 400, 1080), (0, 988, 1920, 1080)], "near-tall": [(0, 0, 500, 98)],
        # (the key; the button "Why are you here?" left of the present; the land: as they stand on 16:10 and on 4:3, where they come nearest)
        "round-wide": [(0, 930, 400, 1080), (539, 602, 1920, 640), (640, 640, 1920, 1080)], "round-square": [(0, 930, 400, 1080), (443, 596, 1440, 634), (560, 640, 1440, 1080)],
        "round-cosmos": [], "round-tall": [(0, 660, 500, 889), (256, 440, 500, 660)]}


def check(name, s):
    """Every fault of a layout in words: nothing written touches anything else written, a line, E8, what the screen keeps, or the edge."""
    bad, wide = [], "tall" not in name
    air, least, rand = (1.5, 13.4, 15) if wide else (.8, 8.7, 6)
    boxes = {}
    for key, (x, y, k, _) in s.eqs.items():
        a, b, c, d = s.box(key)
        rim = 4 * k                                                          # the empty edge of its picture
        boxes[key] = (a + rim, b + rim, c - rim, d - rim)
        if k * LETTER < least:
            bad.append(f"{key} has letters of {k * LETTER:.1f}")
    names = {i: n for kind in laws().values() for i, _, n in kind} | {"form:" + k: v[0] for k, v in plan.FORMS.items()}
    for key, (x, y, side, cut) in s.names.items():
        text = names[key].split(" ")
        w = max(length(" ".join(p), s.letter) for p in ((text[:cut], text[cut:]) if cut else (text,)))
        a = x - w / 2 if side == 0 else x - w if side < 0 else x
        boxes["name:" + key] = (a, y, a + w, y + s.letter * 1.1 * (2 if cut else 1))
    for key, (x, y, size, side, n, _, _) in s.more.items():
        a = x - length(more(n), size) if side < 0 else x
        boxes["more:" + key] = (a, y - size * .5, a + length(more(n), size), y + size * .5)
    for key, (text, x, y, size, side, _, cut) in s.words.items():
        text = text.split(" ")
        w = max(length(" ".join(p), size) for p in ((text[:cut], text[cut:]) if cut else (text,)))
        a = x - (0, w / 2, w)[side]
        boxes["word:" + key] = (a, y - size * .5, a + w, y + size * (1.6 if cut else .5))
    keys, kept = list(boxes), next(v for k, v in KEPT.items() if name.startswith(k))
    for i, a in enumerate(keys):
        A = boxes[a]
        if A[0] < rand or A[2] > s.wide - rand or A[1] < 4 or A[3] > s.high - 4:
            bad.append(f"{a} leaves the sheet")
        bad += [f"{a} lies on what the screen keeps ({r})" for r in kept if touches(A, r)]
        bad += [f"{a} touches {b}" for b in keys[i + 1:] if touches(A, boxes[b], air / 2)]
        x, y, r = s.star
        if math.hypot(max(A[0] - x, x - A[2], 0), max(A[1] - y, y - A[3], 0)) < r + 2:
            bad.append(f"{a} touches E8")
    if name.startswith("near"):
        bad += [f"{n} laws of {key} have no equation" for key, (_, _, _, _, n, _, _) in s.more.items()]
    lines = [(f"line {i}", p, max(w) / 2) for i, (p, w, _, _) in enumerate(s.lines)] + [("twig of " + k, p, .5) for k, (p, _) in s.twigs.items()]
    for key, p, half in lines:
        q = np.concatenate([p[:-1] + (p[1:] - p[:-1]) * i / 24 for i in range(24)] + [p[-1:]])
        for b, B in boxes.items():
            if ((q[:, 0] > B[0] - half) & (q[:, 0] < B[2] + half) & (q[:, 1] > B[1] - half) & (q[:, 1] < B[3] + half)).any():
                bad.append(f"{key} crosses {b}")
    return bad


# ------------------------------------------------------------------------------------------------ drawing (to look at, not used by the app)

def draw(s, star, path, scale=1.0):
    import cairo
    from PIL import Image
    pages = [Image.open(os.path.join(DATA, f"formulas-{i}.png")).getchannel("A") for i in range(TYPESET["pictures"])]
    im = cairo.ImageSurface(cairo.FORMAT_RGB24, round(s.wide * scale), round(s.high * scale))
    c = cairo.Context(im)
    c.scale(scale, scale)
    c.select_font_face("Liberation Sans")

    def trace(points, thick, white):
        n = len(points) - 1
        for i in range(n):
            t = (i + .5) / n
            c.move_to(*points[i])
            c.line_to(*points[i + 1])
            c.set_source_rgba(1, 1, 1, white[0] + (white[1] - white[0]) * t)
            c.set_line_width(max(1 / scale, thick[0] + (thick[1] - thick[0]) * t))
            c.stroke()

    def say(text, x, y, size, side, white):
        text = re.sub("<[^>]*>", "", text)
        c.set_font_size(size)
        c.move_to(x - (0, length(text, size) / 2, length(text, size))[side], y)
        c.set_source_rgba(1, 1, 1, white)
        c.show_text(text)

    x, y, r = s.star
    P, E = spread_out(star)
    q = np.stack([x + P[:, 0] * r, y - P[:, 1] * r], -1)
    for i, j in E:
        g = (.55, .78, 1.0)[min(2, (i // 30 + j // 30) // 5)]
        c.move_to(*q[i])
        c.line_to(*q[j])
        c.set_source_rgba(g, g, g, min(.35, .0005 * r * scale))
        c.set_line_width(1 / scale)
        c.stroke()
    for p in q:
        c.arc(*p, max(.8 / scale, r / 120), 0, 7)
        c.set_source_rgba(1, 1, 1, .9)
        c.fill()
    for points, thick, white, _ in s.lines:
        trace(points, thick, white)
    for points, white in s.twigs.values():
        trace(points, (1, 1) if s.wide > 1000 else (.5, .5), white)
    for key, (x, y, k, white) in s.eqs.items():
        v = TYPESET["items"][key]
        g = pages[v["n"]].crop((v["x"], v["y"], v["x"] + v["w"], v["y"] + v["h"]))
        w, h = max(1, round(v["w"] * k * scale)), max(1, round(v["h"] * k * scale))
        four = np.repeat((np.asarray(g.resize((w, h), Image.LANCZOS)).astype(float) * white)[..., None], 4, -1).clip(0, 255).astype(np.uint8)
        pic = cairo.ImageSurface.create_for_data(bytearray(four.tobytes()), cairo.FORMAT_ARGB32, w, h, w * 4)
        c.save()
        c.identity_matrix()
        c.set_source_surface(pic, round(x * scale - w / 2), round(y * scale - h / 2))
        c.paint()
        c.restore()
    names = {i: n for kind in laws().values() for i, _, n in kind} | {"form:" + k: v[0] for k, v in plan.FORMS.items()}
    for key, (x, y, side, cut) in s.names.items():
        text = names[key].split(" ")
        for i, part in enumerate((text[:cut], text[cut:]) if cut else (text,)):
            say(" ".join(part), x, y + s.letter * (.9 + 1.1 * i), s.letter, {-1: 2, 0: 1, 1: 0}[side], .85 if key.startswith("form:") else .6)
    for x, y, size, side, n, _, _ in s.more.values():
        say(more(n), x, y + size * .35, size, 2 if side < 0 else 0, .6)
    for text, x, y, size, side, white, cut in s.words.values():
        text = text.split(" ")
        for i, part in enumerate((text[:cut], text[cut:]) if cut else (text,)):
            say(" ".join(part), x, y + size * (.35 + 1.1 * i), size, side, white)
    im.write_to_png(path)


# ------------------------------------------------------------------------------------------------ the file

def written(name, s, book):
    """A layout as the app reads it. Places count from the Big Bang (round E8 in "Everything": from the middle of E8), x right, y up, in the
    canvas units of the drawing of the rules; a near look is that drawing, seen so much closer."""
    u = s.unit
    ox, oy = s.bang if s.bang is not None else s.star[:2]
    at = lambda p: [round((float(p[0]) - ox) * u, 2), round((oy - float(p[1])) * u, 2)]
    flat = lambda points: [c for p in points for c in at(p)]
    r = lambda v, n=2: round(float(v), n)
    eqs = {key: at((x, y)) + [r(k * u, 4), r(white), r(s.far.get(key, 0) * u, 1), s.of.get(key, -1)] for key, (x, y, k, white) in s.eqs.items()}
    out = dict(name=name, size=[r(s.wide * u), r(s.high * u)], corner=at((0, 0)), zoom=u, star=at(s.star[:2]) + [r(s.star[2] * u)])
    if name.startswith("round"):
        out["star"] = [r(s.star[0]), r(s.high - s.star[1]), r(s.star[2])]            # its place, from the lower left of the screen
    out["lines"] = [[r(f[0] * u, 1), r(f[1] * u, 1), r(th[0] * u), r(th[1] * u), r(w[0]), r(w[1])] + flat(p) for p, th, w, f in s.lines]
    out["ways"] = [flat(w) for w in s.ways]
    out["eqs"] = eqs
    out["twigs"] = {law: [r(w[0]), r(w[1]), r(s.far[law] * u, 1), s.of[law]] + [round(c, 1) for c in flat(p)] for law, (p, w) in s.twigs.items()}
    out["names"] = {key: at((x, y)) + [r(s.letter * u), side, cut] for key, (x, y, side, cut) in s.names.items()}
    # a law that is not written has its place all the same: where the words say how many more there are of its kind
    out["more"] = {kind: at((x, y)) + [r(size * u), side, 0, n, r(f * u, 1), w] for kind, (x, y, size, side, n, f, w) in s.more.items()}
    out["words"] = {key: at((x, y)) + [r(size * u), 1 - side, cut, white] for key, (_, x, y, size, side, white, cut) in s.words.items()}
    return out


def file():
    book = laws()
    star = e8()
    order = dict(kinds=list(plan.FORMS), laws=[i for k in plan.FORMS for i, _, _ in book[k]])
    head = dict(note="Made by Tools/laws/shapes.py from the book of laws; do not edit.", e8=star, questions=[dict(id=i, text=t, kinds=k) for i, t, k in QUESTIONS], **order)
    text = lambda v: json.dumps(v, ensure_ascii=False, separators=(",", ":"))
    return text(head)[:-1] + ',"layouts":[\n' + ",\n".join(text(written(n, s, book)) for n, s in layouts().items()) + "\n]}\n"


if __name__ == "__main__":
    ask = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ask.add_argument("--check", action="store_true", help="write nothing; say every fault, and whether the file is what this script makes")
    ask.add_argument("--draw", metavar="DIR", help="also draw every layout, to look at")
    ask.add_argument("--only", default="", help="only layouts with this in their name")
    ask = ask.parse_args()
    bad = 0
    for name, s in layouts().items():
        if ask.only not in name:
            continue
        faults = check(name, s)
        bad += len(faults)
        print(f"{name}: {sum(not k.startswith('form:') for k in s.eqs)} laws written, {len(s.twigs)} twigs, {round(s.high)} high", *(f"   {x}" for x in faults), sep="\n")
        if ask.draw:
            draw(s, e8(), os.path.join(ask.draw, name + ".png"), 1 if s.wide > 1000 else 2.16)
    new = file()
    if ask.check:
        old = os.path.exists(OUT) and open(OUT, encoding="utf-8").read() == new
        print("the file is up to date" if old else "the file is not what this script makes")
        sys.exit(bool(bad) or not old)
    if not bad:
        open(OUT, "w", encoding="utf-8").write(new)
        print(f"{round(len(new) / 1000)} kB")
    sys.exit(bool(bad))
