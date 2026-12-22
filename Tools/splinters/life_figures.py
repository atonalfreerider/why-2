#!/usr/bin/env python3
"""Writes Assets/Resources/Data/life_figures.json: the shapes of living things that stand on the tree of life.

Drawn by hand here as points on a 200 x 200 sheet (y up, heads to the right, the way time runs), joined by smooth curves, then
brought to unit size. A shape is one or more closed outlines (filled with points on screen), lines inside or beside them, and an
eye. They say what kind of thing a branch became, not what one species looked like.

Offline and deterministic: python3 Tools/splinters/life_figures.py [preview.png]
"""
import json
import math
import pathlib
import sys


def curve(points, closed, step=3.0, corner=()):
    """A Catmull-Rom curve through the points, about `step` apart; the points listed in `corner` stay sharp."""
    n = len(points)
    out = []
    for i in range(n if closed else n - 1):
        p1, p2 = points[i], points[(i + 1) % n]
        p0 = points[i - 1] if (closed or i > 0) else p1
        p3 = points[(i + 2) % n] if (closed or i + 2 < n) else p2
        if i in corner:
            p0 = p1
        if (i + 1) % n in corner:
            p3 = p2
        k = max(1, round(math.dist(p1, p2) / step))
        for j in range(k):
            t = j / k
            out.append(tuple(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
                             for a, b, c, d in zip(p0, p1, p2, p3)))
    if not closed:
        out.append(points[-1])
    return out


def mirror_y(half, axis=100):
    """A shape that is the same above and below the line y = axis, from its upper half (right to left)."""
    return half + [(x, 2 * axis - y) for x, y in reversed(half) if abs(y - axis) > 0.5]


def mirror_x(half, axis=100):
    return half + [(2 * axis - x, y) for x, y in reversed(half) if abs(x - axis) > 0.5]


def both_y(line, axis=100):
    return [line, [(x, 2 * axis - y) for x, y in line]]


def both_x(line, axis=100):
    return [line, [(2 * axis - x, y) for x, y in line]]


def wave(x0, y0, x1, y1, height, turns, n=14):
    dx, dy = x1 - x0, y1 - y0
    l = math.hypot(dx, dy)
    return [(x0 + dx * i / n - dy / l * height * math.sin(2 * math.pi * turns * i / n) * i / n,
             y0 + dy * i / n + dx / l * height * math.sin(2 * math.pi * turns * i / n) * i / n) for i in range(n + 1)]


def bacterium():
    body = mirror_y([(172, 100), (168, 116), (152, 124), (128, 124), (112, 121), (103, 116), (94, 121), (78, 124), (54, 124), (38, 116), (34, 100)])
    return dict(shapes=[body], lines=[wave(36, 104, -34, 118, 10, 2.5), wave(35, 98, -40, 94, 10, 2.5), wave(37, 92, -30, 70, 10, 2.5),
                                      [(103, 112), (103, 88)], [(128, 108), (140, 102), (134, 94), (150, 96)], [(56, 106), (66, 98), (76, 106), (84, 98)]])


def cell():
    ring = [(100 + (62 + 3 * math.sin(3 * a)) * math.cos(a), 100 + (62 + 3 * math.sin(3 * a)) * math.sin(a)) for a in (2 * math.pi * i / 24 for i in range(24))]
    nucleus = [(112 + 21 * math.cos(a), 108 + 21 * math.sin(a)) for a in (2 * math.pi * i / 14 for i in range(15))]
    bean = lambda x, y, t: [(x + 12 * math.cos(a) * math.cos(t) - 6 * math.sin(a) * math.sin(t), y + 12 * math.cos(a) * math.sin(t) + 6 * math.sin(a) * math.cos(t))
                            for a in (2 * math.pi * i / 12 for i in range(13))]
    return dict(shapes=[ring], lines=[nucleus, bean(72, 78, 0.6), bean(66, 124, -0.7), bean(118, 66, 0.1)], eye=(112, 108))


def jellyfish():
    dome = mirror_x([(100, 184), (128, 176), (150, 152), (158, 118), (146, 112), (134, 119), (122, 111), (111, 118), (100, 111)])
    lines = [wave(x, 112, x + s, 8 + abs(x - 100) * 0.9, 7, 1.6) for x, s in ((60, -8), (80, -4), (100, 0), (120, 4), (140, 8))]
    return dict(shapes=[dome], lines=lines + [[(68, 150), (82, 164), (100, 168), (118, 164), (132, 150)]])


def frond():
    leaf = mirror_x([(100, 196), (113, 176), (125, 146), (129, 114), (122, 80), (110, 54), (103, 36), (103, 20), (117, 12), (112, 4), (100, 3)])
    ribs = []
    for i in range(9):
        y = 58 + i * 14
        w = 24 * math.sin(math.pi * (0.18 + 0.72 * (i + 0.5) / 9)) + 4
        ribs += both_x([(100, y), (100 + w * 0.6, y + 9), (100 + w, y + 15)])
    return dict(shapes=[leaf], lines=[[(100, 24), (100, 186)]] + ribs)


def trilobite():
    edge = [(192, 100), (188, 124), (174, 144), (152, 154), (126, 162), (100, 164), (126, 151), (138, 145)]
    for i in range(9):
        x, w = 134 - i * 10, 42 - i * 2.2
        edge += [(x, 100 + w), (x - 7, 100 + w + 2), (x - 8, 100 + w - 4)]
    edge += [(40, 119), (24, 112), (16, 100)]
    ribs = []
    for i in range(10):
        x, w = 138 - i * 10, 41 - i * 2.2
        ribs += both_y([(x, 114 - i * 0.7), (x - 2, 100 + w * 0.7), (x - 7, 100 + w)]) + [[(x, 113 - i * 0.7), (x + 2, 100), (x, 87 + i * 0.7)]]
    head = both_y([(146, 114), (160, 116), (172, 108), (176, 100)])
    eyes = both_y([(150, 124), (156, 131), (165, 128), (166, 121)])
    return dict(shapes=[mirror_y(edge)], lines=ribs + head + eyes + both_y([(146, 114), (90, 110), (34, 105)]))


def sea_scorpion():
    body = [(170, 100), (170, 114), (158, 124), (142, 126), (128, 123), (106, 120), (84, 114), (64, 108), (46, 105), (34, 107), (6, 100)]
    paddle = [(148, 122), (138, 142), (118, 158), (100, 162), (104, 150), (122, 138), (134, 122)]
    claw = [(168, 112), (180, 122), (196, 124), (206, 116), (194, 117), (204, 109), (190, 111), (176, 106)]
    down = lambda s: [(x, 200 - y) for x, y in s]
    bands = [[(x, 100 + w), (x + 3, 100), (x, 100 - w)] for x, w in ((142, 25), (128, 22), (114, 20), (100, 18), (87, 14), (74, 11), (61, 8), (48, 5))]
    legs = both_y([(150, 124), (158, 140), (172, 146)]) + both_y([(156, 122), (168, 134), (184, 136)])
    return dict(shapes=[mirror_y(body), paddle, down(paddle), claw, down(claw)], lines=bands + legs, eye=(160, 110))


def armoured_fish():
    body = [(190, 104), (184, 124), (164, 142), (134, 150), (108, 148), (92, 160), (76, 150), (62, 134), (40, 122), (22, 134), (2, 158), (8, 126), (14, 108),
            (2, 86), (24, 92), (44, 98), (70, 84), (96, 70), (112, 52), (120, 68), (142, 70), (160, 78), (176, 84), (164, 92), (174, 100), (182, 96)]
    return dict(shapes=[body], corners=[(0, 25)], lines=[[(112, 148), (118, 122), (112, 96), (116, 72)], [(118, 122), (146, 118), (178, 122)], [(112, 98), (140, 96), (164, 92)]],
                eye=(164, 118))


def fish():
    body = [(194, 100), (176, 118), (148, 131), (116, 135), (106, 152), (84, 150), (78, 127), (52, 111), (32, 132), (8, 146), (17, 118), (19, 100), (17, 82), (8, 54),
            (32, 68), (52, 89), (80, 74), (92, 58), (106, 68), (136, 67), (164, 78), (182, 90)]
    return dict(shapes=[body], lines=[[(152, 124), (145, 102), (152, 80)], [(132, 100), (118, 92), (108, 80), (128, 86)]], eye=(172, 106))


def ammonite():
    r = lambda a: 84 * math.exp(-0.0026 * a)
    at = lambda a, k=1.0: (92 + k * r(a) * math.cos(math.radians(20 + a)), 104 + k * r(a) * math.sin(math.radians(20 + a)))
    shell = [at(a) for a in range(0, 361, 15)]
    spiral = [at(a) for a in range(360, 1000, 20)]
    ribs = [[at(a), at(a + 5, 0.72), at(a + 360 - 4, 1.02)] for a in range(12, 356, 20)]
    arms = [wave(158 + i, 124 - 9 * i, 206 - 3 * abs(i - 2), 128 - 19 * i, 5, 1.2) for i in range(5)]
    return dict(shapes=[shell], corners=[(0, len(shell) - 1)], lines=[spiral] + ribs + arms)


def conifer():
    half = [(100, 196), (112, 172), (124, 158), (112, 158), (126, 134), (142, 116), (124, 118), (140, 90), (158, 70), (134, 74), (150, 52), (172, 34), (140, 36), (108, 38), (108, 8)]
    tree = half + [(200 - x, y) for x, y in reversed(half[1:])]
    n = len(tree)
    return dict(shapes=[tree], corners=[tuple(range(n))], lines=[[(100, 186), (100, 40)]] + both_x([(100, 150), (116, 138)]) + both_x([(100, 112), (124, 94)]) + both_x([(100, 72), (136, 50)]))


def tree():
    crown = [(100 + (56 + 7 * math.cos(7 * a + 1)) * math.cos(a) * 1.12, 128 + (52 + 7 * math.cos(7 * a + 1)) * math.sin(a)) for a in (2 * math.pi * i / 42 for i in range(42))]
    trunk = [(88, 82), (94, 50), (90, 24), (78, 6), (122, 6), (110, 24), (107, 50), (114, 82)]
    return dict(shapes=[trunk, crown], lines=[[(100, 60), (100, 100), (84, 128)], [(100, 96), (120, 124)], [(100, 84), (128, 100)], [(97, 104), (72, 110)]])


def flower():
    head = [(100 + r * math.cos(a), 138 + r * math.sin(a)) for a, r in ((2 * math.pi * i / 64, 24 + 34 * abs(math.cos(4 * math.pi * i / 64 * 2)) ** 0.55) for i in range(64))]
    stem = [(97, 90), (96, 60), (95, 30), (96, 6), (103, 6), (103, 30), (103, 60), (103, 90)]
    leaf = [(103, 40), (116, 60), (140, 74), (160, 76), (148, 56), (126, 42)]
    left = [(96, 24), (84, 44), (60, 58), (42, 60), (54, 40), (76, 26)]
    core = [(100 + 15 * math.cos(a), 138 + 15 * math.sin(a)) for a in (2 * math.pi * i / 14 for i in range(15))]
    return dict(shapes=[stem, leaf, left, head], lines=[core, [(104, 42), (150, 72)], [(95, 26), (50, 56)]], eye=(100, 138))


def butterfly():
    wings = [(100, 118), (108, 136), (126, 160), (154, 180), (184, 182), (194, 166), (182, 138), (160, 116), (142, 106), (164, 102), (180, 84), (172, 58), (150, 40), (134, 44), (120, 62), (108, 84), (100, 92)]
    body = [(100, 142), (105, 134), (105, 100), (103, 72), (100, 56), (97, 72), (95, 100), (95, 134)]
    return dict(shapes=[mirror_x(wings), body], lines=both_x([(101, 140), (110, 160), (124, 172)]) + both_x([(110, 120), (142, 146), (178, 166)]) + both_x([(110, 100), (140, 88), (160, 66)]) +
                both_x([(112, 126), (150, 128), (176, 146)]))


def dragonfly():
    body = [(190, 100), (184, 110), (172, 112), (160, 109), (146, 111), (134, 107), (90, 106), (40, 106), (10, 104), (4, 100)]
    fore = [(158, 106), (166, 132), (164, 170), (152, 194), (144, 184), (144, 146), (150, 108)]
    hind = [(146, 106), (140, 132), (126, 166), (108, 184), (102, 172), (112, 140), (134, 106)]
    down = lambda s: [(x, 200 - y) for x, y in s]
    return dict(shapes=[fore, hind, down(fore), down(hind), mirror_y(body)], lines=both_y([(154, 110), (156, 150), (153, 186)]) + both_y([(140, 110), (124, 146), (108, 176)]) +
                [[(x, 104), (x, 96)] for x in (130, 110, 90, 70, 50)], eye=(178, 104))


def tyrannosaur():
    body = [(-6, 104), (20, 104), (46, 107), (74, 113), (98, 120), (116, 128), (128, 141), (138, 155), (154, 163), (170, 161), (186, 152), (192, 142), (180, 138), (164, 137),
            (174, 130), (184, 125), (176, 119), (158, 118), (146, 120), (138, 112), (133, 100), (138, 92), (146, 90), (145, 85), (134, 85), (126, 88), (120, 76), (117, 62), (110, 48), (104, 36),
            (101, 24), (114, 17), (118, 10), (94, 10), (90, 22), (92, 36), (90, 48), (80, 58), (70, 76), (54, 90), (30, 97)]
    far = [(88, 72), (76, 56), (66, 44), (58, 32), (55, 20), (68, 14), (70, 9), (48, 9), (45, 22), (50, 38), (58, 54), (66, 76)]
    return dict(shapes=[far, body], corners=[(), (0, 11, 13, 15)], lines=[[(102, 112), (112, 94), (108, 72)], [(140, 146), (134, 128), (124, 112)]], eye=(158, 151))


def sauropod():
    body = [(-8, 58), (16, 65), (42, 75), (68, 90), (94, 99), (114, 97), (128, 100), (140, 118), (150, 142), (160, 162), (170, 172), (184, 171), (194, 163), (184, 158), (172, 157),
            (165, 144), (158, 118), (150, 96), (146, 78), (146, 60), (147, 36), (148, 10), (132, 10), (132, 32), (129, 50), (116, 56), (100, 55), (92, 48), (92, 28), (93, 10), (77, 10), (76, 30), (70, 50),
            (56, 62), (34, 62), (12, 57)]
    back = [(118, 60), (120, 34), (120, 14), (108, 14), (107, 36), (106, 60)]
    back2 = [(72, 60), (66, 36), (66, 14), (54, 14), (54, 34), (56, 62)]
    return dict(shapes=[back, back2, body], corners=[(), (), (0,)], lines=[[(80, 90), (86, 70), (82, 52)], [(128, 92), (138, 74), (138, 52)]], eye=(182, 167))


def pterosaur():
    half = [(100, 198), (104, 178), (107, 160), (106, 142), (110, 132), (128, 138), (148, 150), (160, 152), (180, 136), (204, 96), (180, 112), (154, 114), (130, 104), (114, 90), (108, 74), (112, 52), (104, 62), (100, 58)]
    return dict(shapes=[mirror_x(half)], corners=[(0,)], lines=both_x([(108, 128), (130, 132), (156, 144)]) + both_x([(156, 146), (168, 126), (192, 106)]) + both_x([(112, 120), (134, 118), (152, 120)]) + [[(100, 150), (100, 74)]])


def plesiosaur():
    body = [(4, 78), (28, 82), (50, 92), (74, 102), (98, 104), (120, 101), (138, 106), (152, 122), (162, 142), (172, 154), (186, 156), (198, 148), (186, 142), (175, 141), (168, 126), (158, 106), (144, 90),
            (128, 78), (108, 70), (84, 68), (60, 70), (30, 74)]
    fin = [(124, 82), (138, 62), (144, 40), (138, 32), (124, 46), (110, 74)]
    hind = [(70, 76), (62, 56), (48, 40), (38, 38), (42, 54), (54, 78)]
    far = [(116, 98), (124, 114), (120, 128), (112, 116), (104, 102)]
    return dict(shapes=[far, body, fin, hind], corners=[(), (0,), (), ()], lines=[[(120, 98), (100, 98), (74, 94)], [(152, 118), (146, 104), (132, 92)]], eye=(184, 150))


def gorgonopsian():
    body = [(0, 78), (22, 88), (44, 100), (72, 106), (102, 106), (126, 111), (142, 122), (160, 126), (178, 118), (192, 104), (191, 95), (184, 94), (181, 76), (177, 92), (166, 88), (164, 82), (150, 85), (142, 80), (142, 56), (138, 32), (148, 16),
            (149, 8), (127, 8), (124, 30), (120, 54), (100, 64), (80, 64), (78, 48), (66, 34), (64, 20), (74, 14), (74, 8), (50, 8), (48, 26), (50, 46), (46, 68), (24, 78)]
    far = [(126, 62), (118, 40), (110, 24), (116, 12), (100, 12), (98, 28), (104, 48), (108, 66)]
    far2 = [(60, 68), (44, 48), (36, 30), (30, 18), (40, 12), (22, 12), (22, 26), (30, 46), (40, 72)]
    return dict(shapes=[far, far2, body], corners=[(), (), (0, 11, 12, 13)], lines=[[(126, 104), (134, 84), (130, 62)], [(60, 98), (70, 80), (66, 60)]], eye=(166, 114))


def shrew():
    body = [(24, 62), (30, 84), (54, 100), (86, 104), (114, 98), (130, 104), (134, 120), (146, 124), (152, 110), (166, 100), (184, 86), (194, 76), (182, 71), (160, 70), (144, 62), (142, 50), (154, 44), (152, 40), (130, 40), (124, 54),
            (100, 52), (80, 50), (76, 44), (88, 38), (50, 38), (34, 46)]
    return dict(shapes=[body], lines=[[(28, 56), (8, 48), (-14, 54), (-34, 70), (-50, 72)], [(60, 88), (74, 72), (66, 52)], [(186, 80), (200, 90)], [(188, 77), (204, 78)]], eye=(166, 90))


def whale():
    body = [(196, 92), (188, 110), (164, 124), (128, 130), (94, 126), (74, 128), (66, 118), (44, 106), (30, 110), (14, 126), (-4, 134), (4, 114), (16, 100), (2, 90), (-8, 74), (16, 80), (34, 90), (58, 82), (86, 70), (108, 64),
            (112, 46), (102, 26), (120, 34), (134, 58), (160, 62), (184, 74)]
    return dict(shapes=[body], lines=[[(196, 92), (176, 90), (158, 96)], [(180, 82), (150, 76), (118, 74)], [(172, 74), (144, 68), (118, 68)]], eye=(156, 100))


def swallow():
    half = [(194, 100), (182, 105), (168, 109), (152, 111), (146, 126), (128, 152), (98, 180), (62, 200), (86, 168), (102, 140), (110, 114), (84, 108), (56, 112), (12, 128), (40, 108), (46, 100)]
    return dict(shapes=[mirror_y(half)], corners=[(0, 7, 13)], lines=both_y([(142, 118), (118, 148), (80, 184)]) + both_y([(128, 116), (108, 146)]), eye=(180, 102))


FIGURES = [bacterium, cell, jellyfish, frond, trilobite, sea_scorpion, armoured_fish, fish, ammonite, conifer, tree, flower, butterfly, dragonfly, tyrannosaur, sauropod, pterosaur, plesiosaur, gorgonopsian,
           shrew, whale, swallow]


def build():
    figures = []
    for make in FIGURES:
        f = make()
        corners = f.get("corners") or [()] * len(f["shapes"])
        shapes = [curve(s, True, corner=c) for s, c in zip(f["shapes"], corners + [()] * len(f["shapes"]))]
        lines = [curve(l, False) for l in f["lines"]]
        xs = [x for s in shapes for x, _ in s]
        ys = [y for s in shapes for _, y in s]
        cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
        size = max(max(xs) - min(xs), max(ys) - min(ys)) / 2
        flat = lambda pts: [round(v, 3) for x, y in pts for v in ((x - cx) / size, (y - cy) / size)]
        figure = dict(id=make.__name__, shapes=[flat(s) for s in shapes], lines=[flat(l) for l in lines])
        if "eye" in f:
            figure["eye"] = flat([f["eye"]])
        figures.append(figure)
    return figures


def preview(figures, path):
    import cairo
    w, cols = 300, 6
    rows = -(-len(figures) // cols)
    im = cairo.ImageSurface(cairo.FORMAT_RGB24, w * cols, w * rows)
    c = cairo.Context(im)
    c.set_source_rgb(0.05, 0.02, 0.02)
    c.paint()
    for i, f in enumerate(figures):
        ox, oy, s = (i % cols + 0.5) * w, (i // cols + 0.5) * w, w * 0.4
        at = lambda a: [(ox + a[k] * s, oy - a[k + 1] * s) for k in range(0, len(a), 2)]
        for shape in f["shapes"]:
            p = at(shape)
            c.move_to(*p[0])
            [c.line_to(*q) for q in p[1:]]
            c.close_path()
            c.set_source_rgb(0.02, 0.06, 0.03)
            c.fill_preserve()
            c.set_source_rgb(0.3, 0.9, 0.4)
            c.set_line_width(1.6)
            c.stroke()
        c.set_source_rgba(0.3, 0.9, 0.4, 0.6)
        c.set_line_width(1.1)
        for line in f["lines"]:
            p = at(line)
            c.move_to(*p[0])
            [c.line_to(*q) for q in p[1:]]
            c.stroke()
        if "eye" in f:
            c.arc(*at(f["eye"])[0], 2.6, 0, 7)
            c.fill()
        c.set_font_size(14)
        c.move_to(ox - w * 0.46, oy + w * 0.47)
        c.show_text(f["id"])
    im.write_to_png(path)


def main():
    figures = build()
    root = pathlib.Path(__file__).resolve().parents[2]
    path = root / "Assets/Resources/Data/life_figures.json"
    path.write_text(json.dumps({"about": "Shapes of living things, unit size (Tools/splinters/life_figures.py)", "figures": figures}, separators=(",", ":")) + "\n", encoding="utf-8")
    print(path, len(figures), "figures", path.stat().st_size, "bytes")
    if len(sys.argv) > 1:
        preview(figures, sys.argv[1])


if __name__ == "__main__":
    main()
