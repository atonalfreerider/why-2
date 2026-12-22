"""Sculpts the living things of the tree of life as small closed bodies of few facets.

    python3 Tools/life/figures3d.py            writes Assets/Resources/Data/life_figures3d.json
    python3 Tools/life/preview.py OUT.png      shows them as the app lights them (no Unity needed)

Each is built by hand here, from its proportions in life and in the old outlines, with what makes it that animal made larger
than it is: the head and the short arms of the tyrannosaur, the neck of the sauropod, the shears of the sea scorpion. Nothing
is taken from a model made elsewhere. (Docs/handoff/forms.md decides the look; app: Life/LifeFigures.cs.)
"""
import json
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import V, Figure, Part, icosphere, loft, plate, prism, rot_x, rot_y, rot_z, shard, stone, unit  # noqa: E402

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "Assets", "Resources", "Data", "life_figures3d.json")


def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


# ------------------------------------------------------------------ how parts move

def sway_tail(x0, x1, z=0.1, y=0.0, lag=1.8):
    """A tail that swings, more the farther from where it starts (x0) toward its end (x1)."""
    def f(p):
        k = clamp((x0 - p[0]) / (x0 - x1)) ** 1.6
        return (0, y * k, z * k, -lag * k)
    return f


def flap(axis, amp, way=(0, 1, 0), start=0.0, span=1.0, lag=0.6):
    """A wing that beats: the farther out along `axis` (0 x, 1 y, 2 z) from the body, the farther it goes."""
    def f(p):
        k = clamp((abs(p[axis]) - start) / span)
        return (way[0] * amp * k, way[1] * amp * k, way[2] * amp * k, -lag * k)
    return f


def hang(y0, y1, x=0.08, z=0.05, lag=4.0):
    """What hangs or trails and lets the water carry it."""
    def f(p):
        k = clamp((y0 - p[1]) / (y0 - y1))
        return (x * k, 0, z * k, -lag * k)
    return f


def lean(y0, y1, x=0.04, lag=0.8):
    """What is rooted and leans in the wind."""
    def f(p):
        k = clamp((p[1] - y0) / (y1 - y0)) ** 2
        return (x * k, 0, 0, -lag * k)
    return f


def wave(x0, x1, y=0.05, z=0.0, lag=3.5):
    """A wave that runs back along what swims."""
    def f(p):
        k = clamp((x0 - p[0]) / (x0 - x1))
        return (0, y * k, z * k, -lag * k)
    return f


def teeth(fig, pts, down, size=0.045, side=0.0, tone=1.8):
    for p in pts:
        fig.add(loft([V(*p), V(p[0] + side, p[1] - down, p[2])], [size * 0.55, 0], 3, up=(1, 0, 0)), tone=tone)


def lit_edges(part, pairs, w):
    for a, b in pairs:
        part.ridge(a, b, w)


# ------------------------------------------------------------------ the dinosaurs and their kind

def tyrannosaur():
    f = Figure("tyrannosaur", yaw=24, pitch=6, beats=0.22)
    tail = sway_tail(-0.25, -1.15, z=0.16, y=0.05)
    body = [(-1.18, 0.22), (-0.84, 0.13), (-0.52, 0.07), (-0.20, 0.07), (0.08, 0.10), (0.30, 0.22), (0.44, 0.40), (0.54, 0.54)]
    rad = [0, (0.048, 0.034), (0.11, 0.08), (0.21, 0.17), (0.23, 0.19), (0.19, 0.16), (0.14, 0.11), (0.125, 0.10)]
    f.add(loft([V(x, y, 0) for x, y in body], rad, 6, ridge=[0], ridge_w=1.0), bend=tail)
    # the head: deep and short in the snout, its jaws apart
    skull = [(0.44, 0.62), (0.60, 0.68), (0.78, 0.66), (0.98, 0.62), (1.10, 0.56)]
    f.add(loft([V(x, y, 0) for x, y in skull], [(0.10, 0.09), (0.18, 0.145), (0.145, 0.105), (0.11, 0.08), (0.045, 0.045)], 6, ridge=[0], ridge_w=1.0,
               profile=[1.0, 1.0, 1.0, 0.75, 1.0, 1.0]))
    jaw = [(0.50, 0.50), (0.68, 0.39), (0.86, 0.33), (1.03, 0.32)]
    f.add(loft([V(x, y, 0) for x, y in jaw], [(0.09, 0.10), (0.06, 0.085), (0.045, 0.055), (0.022, 0.03)], 4, up=(0, 1, 0), phase=0.5, ridge=[0, 3], ridge_w=0.5))
    for z in (-0.06, 0.06):
        teeth(f, [(x, y, z) for x, y in [(0.75, 0.55), (0.89, 0.53), (1.02, 0.52)]], 0.11, 0.068, tone=2.4)
        teeth(f, [(x, y, z * 0.85) for x, y in [(0.83, 0.37), (0.97, 0.35)]], -0.085, 0.056, tone=2.2)
    for z in (-0.115, 0.115):
        f.add(shard([V(0.54, 0.76, z * 0.9), V(0.66, 0.80, z), V(0.76, 0.74, z * 0.9)], [V(0.64, 0.74, z * 1.15)], [V(0.64, 0.74, z * 0.5)], (0, 1, 0),
                    rise=0.035, spine=1.0))
        f.eye((0.69, 0.685, z * 1.28), 0.034)
    # the arms: small, two claws
    for z, s in ((-0.17, 1.0), (0.17, 0.0)):
        ox = 0.0 if s else 0.04
        f.add(prism([V(0.30 + ox, 0.12, z * 0.8), V(0.39 + ox, -0.04, z), V(0.53 + ox, -0.02, z)], [0.055, 0.034, 0.02], 4), tone=1.0 if s else 0.7)
        for dy in (0.035, -0.035):
            f.add(prism([V(0.52 + ox, -0.02, z), V(0.60 + ox, -0.05 + dy, z), V(0.62 + ox, -0.10 + dy, z)], [0.018, 0.014, 0], 3), tone=1.4 if s else 0.9)
    # the legs: a great haunch, a bird's ankle, three toes
    for z, step, tone in ((-0.17, 0.10, 1.0), (0.17, -0.20, 0.62)):
        hip, knee = V(-0.14 + step * 0.3, 0.02, z * 0.75), V(0.04 + step, -0.33, z)
        ankle, ball = V(-0.13 + step * 1.3, -0.58, z), V(-0.04 + step * 1.3, -0.76, z)
        f.add(loft([hip + V(-0.03, 0.10, 0), hip + V(0.02, -0.06, 0), knee], [(0.09, 0.05), (0.17, 0.09), (0.066, 0.06)], 5, up=(1, 0, 0), ridge=[0], ridge_w=0.55), tone=tone)
        f.add(prism([knee + V(0.01, 0.03, 0), (knee + ankle) / 2 + V(-0.02, 0, 0), ankle], [0.078, 0.055, 0.04], 4, up=(1, 0, 0), ridge=[0], ridge_w=0.4), tone=tone)
        f.add(prism([ankle + V(0, 0.02, 0), ball], [0.043, 0.04], 4, up=(1, 0, 0)), tone=tone)
        for dz in (-0.055, 0.0, 0.055):
            f.add(prism([ball + V(-0.02, 0.01, 0), ball + V(0.10, -0.015, dz), ball + V(0.21 - abs(dz), -0.045, dz * 1.5)], [0.044, 0.03, 0], 3), tone=tone)
    return f


def sauropod():
    f = Figure("sauropod", yaw=24, pitch=7, beats=0.16)
    tail = sway_tail(-0.40, -1.3, z=0.16, y=0.04)
    body = [(-1.32, -0.36), (-0.98, -0.31), (-0.68, -0.17), (-0.40, 0.00), (-0.12, 0.05), (0.16, 0.00), (0.36, 0.05)]
    rad = [0, (0.035, 0.028), (0.09, 0.07), (0.19, 0.19), (0.27, 0.24), (0.245, 0.21), (0.15, 0.13)]
    f.add(loft([V(x, y, 0) for x, y in body], rad, 7, ridge=[0], ridge_w=1.0), bend=tail)

    def nod(p):
        k = clamp((p[1] - 0.05) / 0.8) ** 1.5
        return (0.035 * k, 0.02 * k, 0, -0.5 * k)

    neck = [(0.22, 0.00), (0.43, 0.20), (0.56, 0.44), (0.64, 0.68), (0.74, 0.88), (0.86, 0.95)]
    f.add(loft([V(x, y, 0) for x, y in neck], [(0.16, 0.13), (0.115, 0.095), (0.078, 0.066), (0.058, 0.05), (0.047, 0.042), (0.040, 0.038)], 6, up=(-1, 0.3, 0),
               ridge=[0, 3], ridge_w=0.8), bend=nod)
    head = [(0.83, 0.975), (0.93, 0.975), (1.03, 0.925), (1.11, 0.875)]
    f.add(loft([V(x, y, 0) for x, y in head], [(0.04, 0.045), (0.082, 0.065), (0.052, 0.05), (0.028, 0.03)], 6, ridge=[0], ridge_w=1.0), bend=nod)
    for z in (-0.06, 0.06):
        f.eye((0.94, 0.985, z), 0.02)
    for x, z, tone, knee in ((0.21, -0.17, 1.0, 0.035), (-0.36, -0.18, 1.0, -0.06), (0.36, 0.16, 0.6, 0.02), (-0.16, 0.17, 0.6, -0.03)):
        near = z < 0
        foot = -0.82 if near else -0.78
        f.add(loft([V(x - 0.02, -0.02, z * 0.7), V(x + knee * 0.4, -0.30, z), V(x + knee, -0.52, z), V(x + knee * 0.3, -0.73, z), V(x + knee * 0.3, foot, z)],
                   [(0.14, 0.09), (0.10, 0.08), (0.07, 0.065), (0.062, 0.06), (0.09, 0.085)], 6, up=(1, 0, 0), ridge=[0], ridge_w=0.4), tone=tone)
    return f


def gorgonopsian():
    f = Figure("gorgonopsian", yaw=26, pitch=8, beats=0.22)
    tail = sway_tail(-0.45, -1.05, z=0.12, y=0.02)
    body = [(-1.08, -0.02), (-0.80, 0.00), (-0.52, 0.03), (-0.26, 0.06), (0.06, 0.08), (0.30, 0.12), (0.46, 0.20)]
    rad = [0, (0.045, 0.04), (0.13, 0.11), (0.18, 0.17), (0.22, 0.20), (0.20, 0.17), (0.14, 0.13)]
    f.add(loft([V(x, y, 0) for x, y in body], rad, 7, ridge=[0], ridge_w=0.9), bend=tail)
    skull = [(0.42, 0.24), (0.56, 0.32), (0.74, 0.30), (0.95, 0.24), (1.08, 0.17)]
    f.add(loft([V(x, y, 0) for x, y in skull], [(0.13, 0.12), (0.17, 0.14), (0.13, 0.095), (0.11, 0.085), (0.06, 0.055)], 6, ridge=[0], ridge_w=1.0))
    jaw = [(0.52, 0.13), (0.70, 0.02), (0.86, -0.01), (0.97, 0.01)]
    f.add(loft([V(x, y, 0) for x, y in jaw], [(0.075, 0.09), (0.05, 0.07), (0.045, 0.05), (0.02, 0.03)], 5, ridge=[2, 3], ridge_w=0.5))
    for z in (-0.092, 0.092):
        # the two sabres
        f.add(loft([V(0.92, 0.20, z), V(0.97, 0.03, z * 1.12), V(0.93, -0.14, z * 1.05)], [0.04, 0.027, 0], 4, up=(1, 0, 0), ridge=[0, 2], ridge_w=1.0), tone=2.6)
        f.add(plate((0.52, 0.34, z * 0.9), (0.40, 0.52, z * 1.45), 0.10, (1, 0.3, 0), rise=0.02, spine=0.6))
        f.eye((0.66, 0.36, z * 1.36), 0.03)
    for x, z, tone, fwd in ((0.24, -0.19, 1.0, 0.09), (-0.36, -0.18, 1.0, -0.04), (0.33, 0.17, 0.6, -0.08), (-0.26, 0.16, 0.6, 0.10)):
        hind = x < 0
        hip = V(x, 0.03, z * 0.7)
        knee = V(x + (0.10 if hind else -0.08) + fwd * 0.4, -0.24, z * 1.18)
        ankle = V(x + (-0.04 if hind else 0.02) + fwd, -0.46, z * 1.12)
        f.add(loft([hip, knee], [(0.12, 0.08), (0.066, 0.06)], 5, up=(1, 0, 0), ridge=[0], ridge_w=0.4), tone=tone)
        f.add(prism([knee + V(0, 0.03, 0), ankle], [0.066, 0.042], 5, up=(1, 0, 0)), tone=tone)
        f.add(loft([ankle + V(-0.03, 0, 0), ankle + V(0.07, -0.07, 0), ankle + V(0.17, -0.09, 0)], [0.042, (0.033, 0.06), (0.01, 0.045)], 4, up=(0, 1, 0), phase=0.5), tone=tone)
    return f


def shrew():
    f = Figure("shrew", yaw=30, pitch=10, beats=0.35)
    body = [(-0.66, -0.10), (-0.55, 0.01), (-0.28, 0.10), (0.02, 0.07), (0.26, 0.02), (0.42, 0.05)]
    rad = [0.04, (0.19, 0.17), (0.31, 0.25), (0.27, 0.22), (0.18, 0.16), (0.14, 0.13)]
    f.add(loft([V(x, y, 0) for x, y in body], rad, 7, ridge=[0], ridge_w=0.9))
    head = [(0.34, 0.09), (0.55, 0.13), (0.76, 0.05), (0.98, -0.05), (1.20, -0.07)]
    f.add(loft([V(x, y, 0) for x, y in head], [(0.14, 0.14), (0.19, 0.17), (0.10, 0.10), (0.045, 0.045), 0.015], 6, ridge=[0, 3], ridge_w=0.8))
    f.add(stone((1.21, -0.07, 0), 0.045, 0), tone=2.2)
    for z in (-0.11, 0.11):
        # round ears, large
        c, out = V(0.45 if z < 0 else 0.37, 0.31 if z < 0 else 0.36, z * 1.35), unit(V(0.45, 0.1, -1.0))
        f.add(prism([V(0.50, 0.14, z * 0.8), c], [0.085, 0.06], 4), tone=0.8)
        a = unit(np.cross(V(0, 1, 0), out))
        b = np.cross(out, a)
        f.add(loft([c - out * 0.07, c, c + out * 0.012], [0, 0.155, 0.135], 8, up=tuple(b), rings_lit=[(2, 1.0)]), tone=1.35 if z < 0 else 0.9)
        f.eye((0.66, 0.15, z * 1.30), 0.048)
        for dy, dx in ((0.10, 0.02), (0.02, 0.06), (-0.07, 0.03)):
            f.add(prism([V(1.02, -0.06, z * 0.3), V(1.24 + dx, -0.06 + dy, z * 1.9)], [0.010, 0.002], 3), tone=1.6)

    def curl(p):
        k = clamp((-0.6 - p[0]) / 1.2)
        return (0, 0.06 * k, 0.14 * k, -3.0 * k)

    tail = [(-0.62, -0.10), (-0.86, -0.25), (-1.12, -0.33), (-1.38, -0.28), (-1.58, -0.12), (-1.64, 0.06)]
    f.add(prism([V(x, y, 0) for x, y in tail], [0.045, 0.034, 0.027, 0.022, 0.015, 0], 4, ridge=[0], ridge_w=0.8), bend=curl)
    for x, z, tone, hind in ((0.32, -0.15, 1.0, False), (-0.36, -0.20, 1.0, True), (0.38, 0.13, 0.6, False), (-0.20, 0.18, 0.6, True)):
        if hind:
            f.add(loft([V(x, 0.02, z * 0.7), V(x + 0.14, -0.20, z * 1.1)], [(0.17, 0.07), (0.05, 0.04)], 5, up=(1, 0, 0), ridge=[0], ridge_w=0.5), tone=tone)
            f.add(prism([V(x + 0.14, -0.20, z * 1.1), V(x - 0.02, -0.33, z), V(x + 0.24, -0.37, z * 1.2)], [0.045, 0.035, 0.01], 4), tone=tone)
        else:
            f.add(prism([V(x, -0.02, z * 0.8), V(x + 0.01, -0.22, z), V(x + 0.09, -0.34, z), V(x + 0.21, -0.36, z * 1.1)], [0.065, 0.04, 0.028, 0.008], 4), tone=tone)
    return f


# ------------------------------------------------------------------ in the water

def fin(f, root, tip, width, up=(0, 0, -1), spine=0.6, rim=0.0, bend=None, tone=1.0, at=0.45, lean_=0.0, rise=0.02):
    return f.add(plate(root, tip, width, up, rise=rise, at=at, spine=spine, rim=rim, lean=lean_), tone=tone, bend=bend)


def fish():
    f = Figure("fish", yaw=24, pitch=8, beats=0.45)
    swim = wave(0.35, -1.1, y=0, z=0.14)
    body = [(1.02, -0.01), (0.80, 0.03), (0.50, 0.05), (0.14, 0.03), (-0.22, 0.00), (-0.52, 0.00), (-0.72, 0.00)]
    rad = [0, (0.16, 0.085), (0.30, 0.14), (0.33, 0.15), (0.22, 0.10), (0.10, 0.05), (0.065, 0.032)]
    f.add(loft([V(x, y, 0) for x, y in body], rad, 8, ridge=[0], ridge_w=1.0, rings_lit=[(2, 0.8)]), bend=swim)
    for s in (1, -1):
        f.add(shard([V(-0.66, 0.0, 0), V(-0.88, s * 0.20, 0), V(-1.14, s * 0.44, 0)], [V(-0.78, s * 0.24, 0)], [V(-0.86, s * 0.04, 0)], (0, 0, -1),
                    rise=0.025, spine=0.9), bend=swim)
    # the ribbed back fin, the small ones below, the breast fin
    f.add(shard([V(0.28, 0.30, 0), V(0.02, 0.42, 0), V(-0.34, 0.50, 0)], [V(0.10, 0.54, 0)], [V(-0.24, 0.22, 0)], (0, 0, -1), rise=0.02, spine=0.9), bend=swim, tone=1.25)
    fin(f, (-0.14, -0.26, 0), (-0.44, -0.45, 0), 0.20, spine=0.8, bend=swim)
    fin(f, (0.26, -0.27, -0.06), (0.02, -0.46, -0.16), 0.15, spine=0.8)
    for z, t in ((-0.14, 1.5), (0.14, 0.7)):
        fin(f, (0.48, -0.09, z), (0.14, -0.22, z * 2.1), 0.17, up=(0, 0.2, -1 if z < 0 else 1), spine=1.0, rim=0.5, tone=t, bend=flap(2, 0.10, (0, 1, 0), 0.14, 0.2))
        f.eye((0.74, 0.085, z * 0.88), 0.05)
    f.add(prism([V(1.01, -0.035, 0), V(0.88, -0.07, -0.082)], [0.012, 0.012], 3), tone=1.8)
    return f


def armoured_fish():
    f = Figure("armoured_fish", yaw=22, pitch=8, beats=0.32)
    swim = wave(0.15, -1.1, y=0, z=0.12)
    # the helmet of bone: blunt and deep, its plates parted by lit seams
    head = [(0.10, 0.02), (0.30, 0.07), (0.55, 0.11), (0.78, 0.09), (0.95, -0.00), (1.00, -0.07)]
    rad = [(0.30, 0.18), (0.40, 0.23), (0.38, 0.23), (0.29, 0.19), (0.15, 0.12), (0.05, 0.07)]
    f.add(loft([V(x, y, 0) for x, y in head], rad, 7, ridge=[0], ridge_w=1.0, rings_lit=[(0, 0.9), (2, 0.9)],
               profile=[1.0, 1.0, 0.95, 0.85, 0.85, 0.95, 1.0]))
    jaw = [(0.34, -0.30), (0.56, -0.40), (0.80, -0.44), (0.97, -0.37)]
    f.add(loft([V(x, y, 0) for x, y in jaw], [(0.10, 0.15), (0.075, 0.14), (0.055, 0.10), (0.02, 0.05)], 6, ridge=[0, 2, 4], ridge_w=0.8))
    for z in (-0.085, 0.085):
        # the blades of bone it had for teeth
        f.add(loft([V(0.90, -0.03, z), V(0.95, -0.27, z)], [(0.075, 0.025), 0], 4, up=(1, 0, 0), ridge=[0, 2], ridge_w=1.0), tone=2.5)
        f.add(loft([V(0.90, -0.39, z), V(0.90, -0.19, z)], [(0.06, 0.022), 0], 4, up=(1, 0, 0), ridge=[0, 2], ridge_w=1.0), tone=2.3)
        f.add(loft([V(0.70, -0.11, z * 1.8), V(0.70, -0.20, z * 1.8)], [(0.05, 0.02), 0], 3, up=(1, 0, 0)), tone=2.0)
        f.add(loft([V(0.58, -0.13, z * 2.1), V(0.57, -0.22, z * 2.1)], [(0.05, 0.02), 0], 3, up=(1, 0, 0)), tone=2.0)
    for z in (-0.205, 0.205):
        f.add(loft([V(0.74, 0.18, z * 0.9), V(0.74, 0.18, z * 1.08)], [0.10, 0.075], 7, up=(0, 1, 0), rings_lit=[(1, 1.0)]), tone=0.55)
        f.eye((0.74, 0.18, z * 1.14), 0.045)
    body = [(0.16, 0.01), (-0.18, 0.02), (-0.50, 0.01), (-0.76, 0.02), (-0.90, 0.06)]
    f.add(loft([V(x, y, 0) for x, y in body], [(0.30, 0.17), (0.215, 0.11), (0.11, 0.06), (0.055, 0.032), (0.04, 0.025)], 6, ridge=[0], ridge_w=0.9), bend=swim)
    f.add(shard([V(0.02, 0.27, 0), V(-0.20, 0.36, 0), V(-0.46, 0.46, 0)], [V(-0.12, 0.50, 0)], [V(-0.32, 0.17, 0)], (0, 0, -1), rise=0.025, spine=0.8), bend=swim)
    f.add(shard([V(-0.82, 0.05, 0), V(-1.02, 0.27, 0), V(-1.20, 0.56, 0)], [V(-0.90, 0.29, 0)], [V(-1.04, 0.08, 0)], (0, 0, -1), rise=0.03, spine=0.9), bend=swim)
    f.add(shard([V(-0.82, 0.02, 0), V(-0.96, -0.08, 0), V(-1.10, -0.20, 0)], [V(-0.86, -0.14, 0)], [V(-1.00, 0.02, 0)], (0, 0, -1), rise=0.02, spine=0.8), bend=swim)
    for z, t in ((-0.17, 1.2), (0.17, 0.65)):
        fin(f, (0.24, -0.22, z), (-0.14, -0.50, z * 2.0), 0.24, up=(0, 0.3, -1 if z < 0 else 1), spine=0.9, tone=t)
    fin(f, (-0.40, -0.09, 0), (-0.62, -0.25, 0), 0.13)
    return f


def whale():
    f = Figure("whale", yaw=26, pitch=12, beats=0.22)

    def stroke(p):
        k = clamp((0.0 - p[0]) / 1.1) ** 1.5
        return (0, 0.14 * k, 0, -1.6 * k)

    body = [(1.12, -0.03), (1.00, 0.03), (0.66, 0.10), (0.24, 0.08), (-0.18, 0.03), (-0.52, 0.04), (-0.76, 0.15), (-0.90, 0.29)]
    rad = [(0.04, 0.10), (0.13, 0.22), (0.27, 0.32), (0.32, 0.31), (0.24, 0.21), (0.115, 0.095), (0.058, 0.045), (0.044, 0.034)]
    part = loft([V(x, y, 0) for x, y in body], rad, 8, ridge=[0], ridge_w=1.0, profile=[0.95, 1, 1, 0.95, 0.9, 0.95, 1, 1])
    for i in range(0, 3):
        for k in (2, 6):
            part.ridge(part.rings[i][k], part.rings[i + 1][k], 1.0)      # the long line of the mouth
    f.add(part, bend=stroke)
    # the great jaw and throat below, furrowed from chin to belly
    throat = loft([V(1.09, -0.07, 0), V(0.90, -0.15, 0), V(0.56, -0.19, 0), V(0.18, -0.18, 0), V(-0.20, -0.09, 0)], [(0.04, 0.10), (0.13, 0.23), (0.17, 0.29), (0.13, 0.24), 0], 10,
                  ridge=[3, 4, 5, 6, 7], ridge_w=0.85)
    f.add(throat, tone=1.2, bend=stroke)
    # the flukes: the tail raised out of the water, broad and notched, as every whale watcher knows it
    root = V(-0.88, 0.27, 0)
    for tip, lead, trail, z in ((V(-1.40, 0.36, -0.16), V(-1.04, 0.19, -0.07), V(-1.14, 0.45, -0.07), -1), (V(-0.86, 0.80, 0.22), V(-0.76, 0.52, 0.11), V(-1.02, 0.55, 0.11), 1)):
        f.add(shard([root, (root + tip) / 2, tip], [lead], [trail], (0.1, 0.1, -1), rise=0.04, spine=0.7, rim=0.6), tone=1.15, bend=stroke)
    # the long flippers of the humpback
    for z, t in ((-0.25, 1.15), (0.25, 0.6)):
        root, tip = V(0.36, -0.15, z * 0.9), V(-0.16, -0.66 if z < 0 else -0.60, z * 1.9)
        f.add(shard([root, V(0.18, -0.36, z * 1.35), V(0.00, -0.53, z * 1.65), tip], [V(0.30, -0.38, z * 1.45), V(0.10, -0.57, z * 1.75)],
                    [V(0.08, -0.29, z * 1.25), V(-0.08, -0.45, z * 1.55)], (0, 0.3, -1 if z < 0 else 1), rise=0.03, spine=0.5, rim=0.9), tone=t,
              bend=flap(1, 0.07, (0, 1, 0), 0.15, 0.5))
    f.add(plate((-0.20, 0.24, 0), (-0.50, 0.40, 0), 0.20, (0, 0, -1), rise=0.02, at=0.35, spine=0.9))
    # knobs on the head
    for x, y, z in ((1.01, 0.17, -0.05), (0.86, 0.27, -0.12), (0.71, 0.36, -0.02)):
        f.add(stone((x, y, z), 0.035, 0), tone=1.5)
    for z in (-0.315, 0.315):
        f.eye((0.60, -0.01, z * 1.04), 0.038)
    # the blow: a fountain of loose drops above the head
    for x0, x1, y1, w in ((0.56, 0.36, 0.90, 0.11), (0.58, 0.60, 1.02, 0.13), (0.60, 0.84, 0.88, 0.11)):
        a, b = V((x0 * 2 + x1) / 3, 0.52, 0), V(x1, y1, 0)

        def spray(p, x1=x1):
            return (0.02 * (x1 - 0.58), 0.05, 0, -4 * (p[1] - 0.5))

        f.add(plate(a, b, w, (0, 0, -1), rise=0.035, at=0.7, spine=0.0, rim=0.8), tone=1.5, bend=spray)
        f.add(stone(b + V((x1 - 0.58) * 0.45, 0.09, 0), 0.030, 0), tone=1.9, bend=spray)
    return f


def plesiosaur():
    f = Figure("plesiosaur", yaw=24, pitch=14, beats=0.24)
    body = [(-0.98, -0.16), (-0.72, -0.14), (-0.45, -0.10), (-0.14, -0.08), (0.14, -0.08), (0.34, -0.05)]
    rad = [0, (0.07, 0.06), (0.19, 0.21), (0.25, 0.28), (0.21, 0.24), (0.12, 0.12)]
    f.add(loft([V(x, y, 0) for x, y in body], rad, 8, ridge=[0], ridge_w=1.0), bend=sway_tail(-0.4, -1.0, z=0.1))

    def nod(p):
        k = clamp((p[0] - 0.3) / 0.8) ** 1.3
        return (0.02 * k, 0.04 * k, 0.05 * k, -1.2 * k)

    neck = [(0.22, -0.06), (0.46, 0.02), (0.60, 0.20), (0.67, 0.42), (0.78, 0.58), (0.92, 0.63)]
    f.add(loft([V(x, y, 0) for x, y in neck], [(0.13, 0.12), (0.082, 0.078), (0.056, 0.054), (0.047, 0.046), (0.042, 0.042), (0.038, 0.04)], 6, up=(-0.6, 1, 0),
               ridge=[0], ridge_w=1.0), bend=nod)
    head = [(0.89, 0.63), (0.99, 0.66), (1.10, 0.61), (1.20, 0.56)]
    f.add(loft([V(x, y, 0) for x, y in head], [(0.04, 0.045), (0.085, 0.07), (0.05, 0.048), (0.015, 0.02)], 6, ridge=[0], ridge_w=1.0), bend=nod)
    teeth(f, [(x, y, -0.035) for x, y in [(1.06, 0.57), (1.12, 0.555)]], 0.05, 0.028, tone=2.0)
    for z in (-0.065, 0.065):
        f.eye((0.99, 0.685, z), 0.022)
    # four long paddles
    for x, z, t, lag in ((0.06, -0.22, 1.15, 0.0), (-0.42, -0.19, 1.0, 1.7), (0.10, 0.22, 0.6, 0.6), (-0.38, 0.19, 0.55, 2.3)):
        out = 1 if z < 0 else -1
        root = V(x, -0.14, z * 0.8)
        tip = V(x - 0.30, -0.62 if z < 0 else -0.50, z * 2.4)
        part = shard([root, root * 0.62 + tip * 0.38 + V(0.04, 0, 0), root * 0.22 + tip * 0.78, tip],
                     [root * 0.62 + tip * 0.38 + V(0.14, -0.02, 0), root * 0.22 + tip * 0.78 + V(0.12, -0.01, 0)],
                     [root * 0.62 + tip * 0.38 + V(-0.08, 0.02, 0), root * 0.22 + tip * 0.78 + V(-0.09, 0, 0)], (0, 0.4, -out), rise=0.04, spine=0.6, rim=0.5)

        def row(p, lag=lag, z=z):
            k = clamp((abs(p[2]) - abs(z) * 0.8) / 0.3)
            return (0.07 * k, 0.07 * k, 0, lag)

        f.add(part, tone=t, bend=row)
    return f


def ammonite():
    f = Figure("ammonite", yaw=22, pitch=8, beats=0.2)
    turns, per = 2.0, 11
    n = int(turns * per)
    path, rad = [], []
    for i in range(n + 1):
        t = i / per                                                  # turns along the shell
        grow = 2.55 ** (t - turns)
        a = -math.pi / 2 - 2 * math.pi * (turns - t)                 # opens at the bottom, its mouth toward +x
        r = 0.68 * grow
        path.append(V(r * math.cos(a) - 0.05, r * math.sin(a) + 0.02, 0))
        tube = 0.66 * r * (1.12 if i == n else 1.0)
        rad.append((tube * 0.62, tube * 0.55 * 1.0) if i else 0)
    # corners: 4 is the outer keel; every chamber wall is a lit rib
    part = loft(path, rad, 6, up=(0, 0, -1), phase=0.5, ridge=[4], ridge_w=1.0, rings_lit=[(i, 0.75) for i in range(3, n)] + [(n, 1.0)])

    def spiral(p):
        return clamp(math.hypot(p[0], p[1]) / 0.95)

    f.add(part, order=spiral)
    mouth = path[-1]
    f.add(stone((mouth[0] + 0.10, mouth[1] - 0.04, 0), (0.17, 0.15, 0.14), 0, 0.05, 3), tone=1.2)
    f.eye((mouth[0] + 0.14, mouth[1] + 0.03, -0.15), 0.052)
    for k, (dy, dz) in enumerate(((0.12, -0.06), (0.04, -0.12), (-0.05, -0.09), (-0.13, -0.03), (0.08, 0.08), (-0.09, 0.08))):
        a = V(mouth[0] + 0.20, mouth[1] - 0.04 + dy * 0.6, dz)
        b = a + V(0.24, dy * 0.9 - 0.02, dz * 0.6)
        c = b + V(0.20, dy * 0.5 - 0.09, dz * 0.4)
        d = c + V(0.14, 0.05 if k % 2 else -0.07, 0)

        def drift(p, k=k, x0=a[0]):
            s = clamp((p[0] - x0) / 0.6)
            return (0, 0.09 * s, 0, k * 1.3 - 3 * s)

        f.add(prism([a, b, c, d], [0.042, 0.03, 0.019, 0], 3), bend=drift, tone=1.15)
    return f


def jellyfish():
    f = Figure("jellyfish", yaw=20, pitch=14, beats=0.3, order="-y")
    sides = 10
    profile = [(0.0, 0.36), (0.46, 0.28), (0.80, 0.02), (0.96, -0.02), (0.90, 0.34), (0.64, 0.64), (0.34, 0.80), (0.0, 0.85)]
    verts, rings = [], []
    for i, (r, y) in enumerate(profile):
        if r == 0:
            rings.append([len(verts)])
            verts.append(V(0, y, 0))
            continue
        ring = []
        for k in range(sides):
            a = 2 * math.pi * (k + 0.5 * (i % 2 if i > 3 else 0)) / sides
            dip = -0.12 if i == 3 and k % 2 else 0.05 if i == 3 else 0      # a scalloped rim
            q = 1.04 if i == 3 and k % 2 == 0 else 1.0
            ring.append(len(verts))
            verts.append(V(r * q * math.cos(a), y + dip, r * q * math.sin(a)))
        rings.append(ring)
    faces = []
    for a_, b_ in zip(rings, rings[1:]):
        for k in range(sides):
            k2 = (k + 1) % sides
            if len(a_) == 1:
                faces.append((a_[0], b_[k2], b_[k]))
            elif len(b_) == 1:
                faces.append((a_[k], a_[k2], b_[0]))
            else:
                faces += [(a_[k], a_[k2], b_[k2]), (a_[k], b_[k2], b_[k])]
    bell = Part(verts, faces)
    for k in range(sides):
        bell.ridge(rings[3][k], rings[3][(k + 1) % sides], 1.0)
        if k % 5 == 0 or k % 5 == 2:
            for i in (3, 4, 5):
                bell.ridge(rings[i][k], rings[i + 1][k % len(rings[i + 1])], 0.55)

    def pulse(p):
        out = clamp(math.hypot(p[0], p[2]) / 0.96) ** 2
        return (-0.07 * out * p[0], 0.03 * out, -0.07 * out * p[2], 0.6)

    f.add(bell, bend=pulse)
    for k in range(6):
        a = 2 * math.pi * k / 6 + 0.4
        x, z = 0.72 * math.cos(a), 0.72 * math.sin(a)
        ph = k * 2.2
        pts = [V(x, 0.02, z)]
        for j in range(1, 5):
            pts.append(V(x * (1 + 0.04 * j) + 0.12 * math.sin(j * 1.9 + ph), -0.36 * j - 0.05 * (k % 3) * j, z + 0.05 * math.cos(j * 1.6 + ph)))

        def drift(p, ph=ph):
            s = clamp((0.0 - p[1]) / 1.6)
            return (0.12 * s, 0, 0.06 * s, ph - 4 * s)

        f.add(prism(pts, [0.046, 0.038, 0.030, 0.020, 0], 3), bend=drift, tone=1.25)
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.9
        x, z = 0.20 * math.cos(a), 0.20 * math.sin(a)
        pts = [V(x, 0.25, z), V(x * 1.6 + 0.07, -0.12, z * 1.4), V(x * 1.2 - 0.06, -0.48, z * 1.3), V(x * 1.5 + 0.02, -0.82, z)]
        f.add(loft(pts, [(0.07, 0.05), (0.11, 0.05), (0.07, 0.035), 0], 4, up=(1, 0, 0), ridge=[0, 2], ridge_w=0.7), bend=hang(0.2, -0.9, x=0.1, z=0.05, lag=3))
    return f


# ------------------------------------------------------------------ with jointed legs, seen from above and before

def dorsal(tilt):
    """A body built with its back up, turned so that the viewer looks down on it (tilt 90: straight)."""
    return rot_x(math.radians(-tilt))


def trilobite():
    f = Figure("trilobite", yaw=0, pitch=0, roll=16, beats=0.25, pre=rot_y(math.radians(22)) @ dorsal(58))
    # the head shield: a broad half moon, domed, its cheeks drawn out into long spines
    rim = [(0.42, -0.60), (0.66, -0.57), (0.86, -0.42), (0.99, -0.21), (1.03, 0.0), (0.99, 0.21), (0.86, 0.42), (0.66, 0.57), (0.42, 0.60)]
    mid = [(0.49, -0.40), (0.66, -0.37), (0.80, -0.27), (0.88, -0.13), (0.90, 0.0), (0.88, 0.13), (0.80, 0.27), (0.66, 0.37), (0.49, 0.40)]
    verts = [V(x, 0.0, z) for x, z in rim] + [V(x, 0.15, z) for x, z in mid] + [V(0.55, 0.19, 0), V(0.55, -0.06, 0)]
    top, under = 18, 19
    faces = []
    for i in range(8):
        faces += [(i, i + 1, 10 + i), (i, 10 + i, 9 + i), (9 + i, 10 + i, top), (i + 1, i, under)]
    faces += [(0, 9, top), (17, 8, top), (0, top, under), (top, 8, under)]
    head = Part(verts, faces)
    for i in range(8):
        head.ridge(i, i + 1, 1.0)
        head.ridge(9 + i, 10 + i, 0.55)
    f.add(head, tone=1.1)
    f.add(loft([V(0.44, 0.13, 0), V(0.60, 0.20, 0), V(0.78, 0.18, 0), V(0.89, 0.10, 0)], [(0.06, 0.11), (0.12, 0.16), (0.11, 0.14), 0], 5, ridge=[0], ridge_w=1.0), tone=1.35)
    for s in (-1, 1):
        f.add(prism([V(0.62, 0.05, 0.54 * s), V(0.30, 0.03, 0.68 * s), V(-0.10, 0.01, 0.74 * s), V(-0.52, 0.0, 0.68 * s)], [0.07, 0.048, 0.028, 0], 4, ridge=[0], ridge_w=0.8))
        f.add(loft([V(0.59, 0.17, 0.33 * s), V(0.68, 0.22, 0.30 * s), V(0.79, 0.16, 0.27 * s)], [0, (0.08, 0.075), 0], 5), tone=1.7)
        f.eye((0.70, 0.265, 0.31 * s), 0.035)
    # the body: rows of three lobes, the middle one raised
    f.add(loft([V(x, -0.005, 0) for x in (0.46, 0.10, -0.26, -0.60)], [(0.035, 0.52), (0.035, 0.50), (0.03, 0.40), (0.02, 0.26)], 6, up=(0, 1, 0)), tone=0.7)
    n = 7
    for i in range(n):
        x = 0.40 - i * 0.142
        w = 0.57 - 0.036 * i - 0.004 * i * i
        back = 0.02 + 0.020 * i
        axis = 0.20 - 0.012 * i
        high = 0.15 - 0.006 * i
        band = loft([V(x - back - 0.05, 0.0, -w), V(x - 0.01, 0.07, -axis - 0.06), V(x + 0.01, high, 0), V(x - 0.01, 0.07, axis + 0.06), V(x - back - 0.05, 0.0, w)],
                    [(0.010, 0.062), (0.045, 0.084), (0.060, 0.084), (0.045, 0.084), (0.010, 0.062)], 3, up=(0, 1, 0), ridge=[0], ridge_w=0.25)
        for k in (1, 3):
            f_ = band.rings[k]
            band.ridge(band.rings[k - 1][0], f_[0], 0.25)
        f.add(band, tone=1.15 if i % 2 else 0.85)
        for s in (-1, 1):
            # the furrow beside the middle lobe
            f.add(loft([V(x + 0.035, high - 0.01, axis * 0.55 * s), V(x + 0.015, high + 0.015, axis * 0.2 * s)], [0.016, 0.016], 3), tone=1.5)
    # the tail shield
    end = [(-0.56, -0.24), (-0.72, -0.20), (-0.86, -0.11), (-0.92, 0.0), (-0.86, 0.11), (-0.72, 0.20), (-0.56, 0.24)]
    verts = [V(x, 0.0, z) for x, z in end] + [V(-0.60, 0.11, 0), V(-0.62, -0.05, 0)]
    faces = []
    for i in range(6):
        faces += [(i, i + 1, 7), (i + 1, i, 8)]
    faces += [(0, 7, 8), (7, 6, 8)]
    tail = Part(verts, faces)
    for i in range(6):
        tail.ridge(i, i + 1, 1.0)
    tail.ridge(7, 3, 0.8)
    f.add(tail)
    for s in (-1, 1):
        def feel(p, s=s):
            k = clamp((p[0] - 1.0) / 0.4)
            return (0, 0, 0.10 * k * s, -2 * k)

        f.add(prism([V(0.94, 0.02, 0.14 * s), V(1.18, 0.04, 0.26 * s), V(1.36, 0.04, 0.44 * s)], [0.022, 0.015, 0], 3), bend=feel, tone=1.4)
    return f


def sea_scorpion():
    f = Figure("sea_scorpion", yaw=0, pitch=0, roll=14, beats=0.32, pre=rot_y(math.radians(20)) @ dorsal(56))
    # head shield, then a long back of plates that narrows to the sting of its tail
    f.add(loft([V(0.30, 0.02, 0), V(0.44, 0.04, 0), V(0.60, 0.03, 0), V(0.70, 0.0, 0)], [(0.09, 0.24), (0.13, 0.28), (0.09, 0.22), (0.03, 0.09)], 8, ridge=[0, 2, 6],
               ridge_w=0.7, rings_lit=[(0, 1.0)]), tone=1.15)
    xs = [0.30, 0.16, 0.02, -0.12, -0.25, -0.37, -0.48, -0.59, -0.69]
    wid = [0.24, 0.28, 0.27, 0.23, 0.18, 0.135, 0.105, 0.08, 0.06]
    swim = wave(0.1, -1.1, y=0.10)
    for i in range(len(xs) - 1):
        a, b = xs[i], xs[i + 1]
        w0, w1 = wid[i + 1], wid[i + 1]
        f.add(loft([V(a + 0.015, 0.0, 0), V(b - 0.005, 0.0, 0)], [(0.07 * wid[i] / 0.28 + 0.02, wid[i] * 0.86), (0.08 * w0 / 0.28 + 0.025, w1 * 1.04)], 6, up=(0, 1, 0),
                   rings_lit=[(1, 0.85)], ridge=[0], ridge_w=0.4), bend=swim, tone=1.0 if i % 2 else 0.85)
    f.add(shard([V(-0.66, 0.02, 0), V(-0.86, 0.05, 0), V(-1.14, 0.03, 0)], [V(-0.86, 0.02, 0.13)], [V(-0.86, 0.02, -0.13)], (0, 1, 0), rise=0.03, spine=0.9), bend=swim,
          tone=1.3)
    for s in (-1, 1):
        f.eye((0.52, 0.16, 0.14 * s), 0.040)
        # the shears, great and open
        f.add(prism([V(0.62, 0.02, 0.10 * s), V(0.78, 0.04, 0.27 * s), V(0.94, 0.04, 0.27 * s)], [0.042, 0.040, 0.042], 4, ridge=[0], ridge_w=0.6), tone=1.15)
        for dz, tone in ((0.11, 1.7), (-0.11, 1.5)):
            f.add(prism([V(0.90, 0.04, 0.27 * s), V(1.08, 0.04, (0.27 + dz) * s), V(1.30, 0.04, (0.27 + dz * 0.25) * s)], [0.068, 0.046, 0], 4, ridge=[0], ridge_w=1.0),
                  tone=tone, bend=lambda p, s=s, dz=dz: (0, 0, 0.04 * clamp((p[0] - 0.95) / 0.35) * (1 if dz * s > 0 else -1), 0))
        # walking legs
        for k, x in enumerate((0.54, 0.40)):
            def step(p, s=s, k=k):
                r = clamp((abs(p[2]) - 0.2) / 0.3)
                return (0.06 * r, 0, 0, k * 2.0 + (s > 0) * 3.14)

            f.add(prism([V(x, -0.02, 0.16 * s), V(x + 0.06, 0.04, 0.42 * s), V(x + 0.18, -0.10, 0.56 * s)], [0.034, 0.025, 0], 3), bend=step)
        # the two paddles it swam with
        def row(p, s=s):
            r = clamp((abs(p[2]) - 0.25) / 0.6)
            return (0.12 * r, 0.04 * r, 0, -0.6 * r + (s > 0) * 0.3)

        f.add(prism([V(0.34, -0.02, 0.18 * s), V(0.30, 0.02, 0.46 * s), V(0.17, 0.01, 0.60 * s)], [0.055, 0.042, 0.038], 4, ridge=[0], ridge_w=0.6), bend=row)
        f.add(shard([V(0.20, 0.01, 0.58 * s), V(0.04, 0.03, 0.73 * s), V(-0.16, 0.0, 0.86 * s)], [V(0.13, 0.01, 0.86 * s)], [V(-0.10, 0.01, 0.63 * s)], (0, 1, 0),
                    rise=0.035, spine=0.7, rim=0.9), bend=row, tone=1.3)
    return f


def dragonfly():
    f = Figure("dragonfly", yaw=0, pitch=0, roll=18, beats=0.9, pre=rot_y(math.radians(24)) @ dorsal(56))
    xs = [0.14, -0.02, -0.18, -0.34, -0.50, -0.66, -0.82, -0.96, -1.08]
    r = [0.062, 0.042, 0.052, 0.037, 0.046, 0.033, 0.040, 0.030, 0.012]

    def bow(p):
        k = clamp((0.1 - p[0]) / 1.2) ** 2
        return (0, 0.05 * k, 0, -k)

    f.add(loft([V(x, 0.01, 0) for x in xs], r, 6, ridge=[0], ridge_w=0.8, rings_lit=[(i, 0.7) for i in range(1, 8)]), bend=bow, tone=1.1)
    f.add(prism([V(-1.06, 0.01, 0), V(-1.18, 0.0, 0.05)], [0.02, 0], 3), bend=bow)
    f.add(prism([V(-1.06, 0.01, 0), V(-1.18, 0.0, -0.05)], [0.02, 0], 3), bend=bow)
    f.add(loft([V(0.10, 0, 0), V(0.22, 0.05, 0), V(0.40, 0.05, 0), V(0.50, 0.01, 0)], [(0.05, 0.05), (0.13, 0.12), (0.12, 0.11), (0.05, 0.06)], 7, ridge=[0], ridge_w=1.0))
    f.add(stone((0.57, 0.01, 0), (0.08, 0.07, 0.10), 0), tone=0.8)
    for s in (-1, 1):
        f.add(stone((0.62, 0.03, 0.105 * s), 0.115, 0, turn=rot_y(0.4 * s) @ rot_x(0.3)), tone=1.7)
        f.eye((0.67, 0.12, 0.13 * s), 0.028)

        def beat(p, s=s):
            k = clamp((abs(p[2]) - 0.1) / 0.9)
            return (0, 0.16 * k, 0, -0.5 * k)

        def beat2(p, s=s):
            k = clamp((abs(p[2]) - 0.1) / 0.9)
            return (0, 0.16 * k, 0, -0.5 * k + 2.0)

        for root, tip, b, w in (((0.38, 0.09, 0.08 * s), (0.52, 0.16, 1.14 * s), beat, 0.27), ((0.20, 0.08, 0.08 * s), (-0.20, 0.14, 1.08 * s), beat2, 0.32)):
            root, tip = V(*root), V(*tip)
            d = tip - root
            side = unit(np.cross(V(0, 1, 0), d))
            a, c = root + d * 0.34, root + d * 0.78
            wing = shard([root, a, c, tip], [a + side * w * 0.34, c + side * w * 0.52], [a - side * w * 0.38, c - side * w * 0.50], (0, 1, 0), rise=0.012, spine=0.75, rim=0.55)
            f.add(wing, bend=b, tone=0.62)
        for x, out, fwd in ((0.44, 0.24, 0.20), (0.32, 0.30, 0.02), (0.20, 0.28, -0.20)):
            f.add(prism([V(x, -0.03, 0.08 * s), V(x + fwd * 0.4, -0.02, out * s), V(x + fwd, -0.14, (out + 0.06) * s)], [0.022, 0.015, 0], 3), tone=0.9)
    return f


def butterfly():
    f = Figure("butterfly", yaw=-4, pitch=10, roll=-14, beats=0.55, order="r")

    def z_of(x, y):
        return -0.42 * abs(x) + 0.0

    def beat(p):
        k = clamp((abs(p[0]) - 0.05) / 0.9)
        return (-0.10 * k * np.sign(p[0]), 0, -0.34 * k, -0.4 * k)

    f.add(loft([V(0, -0.62, 0.02), V(0, -0.36, 0), V(0, -0.06, -0.02), V(0, 0.10, -0.02), V(0, 0.26, -0.02)], [0, (0.075, 0.07), (0.06, 0.06), (0.10, 0.09), (0.06, 0.06)],
               6, up=(0, 0, -1), ridge=[0], ridge_w=1.0, rings_lit=[(1, 0.6), (2, 0.6)]), tone=1.3)
    f.add(stone((0, 0.34, -0.03), 0.085, 0), tone=1.4)
    for s in (-1, 1):
        f.add(prism([V(0.03 * s, 0.38, -0.05), V(0.20 * s, 0.68, -0.12), V(0.34 * s, 0.86, -0.18)], [0.016, 0.012, 0.012], 3), tone=1.6)
        f.add(stone((0.36 * s, 0.89, -0.19), 0.042, 0), tone=2.0)
        f.eye((0.072 * s, 0.37, -0.095), 0.03)

        def P(x, y, dz=0.0):
            return V(x * s, y, z_of(x, y) + dz)

        up = unit(V(0.42 * s, 0, 1) * -1)
        for mid, le, ri, tone, spot, radius in (
                # fore wing: a long corner reaching up and out
                ([(0.05, 0.12), (0.26, 0.33), (0.52, 0.52), (0.80, 0.68), (1.04, 0.80)], [(0.17, 0.52), (0.48, 0.80), (0.86, 0.93)], [(0.42, 0.06), (0.76, 0.13), (0.96, 0.42)],
                 1.0, (0.70, 0.55), 0.105),
                # hind wing: round, with a tail
                ([(0.05, -0.03), (0.22, -0.20), (0.40, -0.40), (0.52, -0.62), (0.62, -1.02)], [(0.44, 0.06), (0.76, -0.12), (0.83, -0.46)], [(0.06, -0.36), (0.16, -0.68), (0.44, -0.74)],
                 0.80, (0.47, -0.40), 0.092)):
            w = shard([P(*p) for p in mid], [P(*p) for p in le], [P(*p) for p in ri], up, rise=0.035, spine=0.85, rim=0.7)
            f.add(w, tone=tone, bend=beat, order=lambda p: clamp(math.hypot(p[0], p[1]) / 1.1))
            cx, cy = spot
            rim = [P(cx + radius * math.cos(a), cy + radius * math.sin(a), -0.05) for a in (2 * math.pi * k / 7 for k in range(7))]
            eye_ = Part(rim + [P(cx, cy, -0.09), P(cx, cy, -0.03)], [t for k in range(7) for t in ((k, (k + 1) % 7, 7), ((k + 1) % 7, k, 8))])
            for k in range(7):
                eye_.ridge(k, (k + 1) % 7, 1.0)
            f.add(eye_, tone=2.1, bend=beat)
    return f


# ------------------------------------------------------------------ in the air

def swallow():
    f = Figure("swallow", yaw=0, pitch=0, roll=32, beats=0.6, order="x", pre=rot_y(math.radians(8)) @ dorsal(72))
    body = [(-0.42, 0.0), (-0.20, 0.0), (0.08, 0.02), (0.34, 0.03), (0.54, 0.04), (0.71, 0.05), (0.84, 0.02)]
    rad = [(0.02, 0.05), (0.07, 0.11), (0.13, 0.17), (0.12, 0.14), (0.095, 0.10), (0.10, 0.105), (0.04, 0.04)]
    f.add(loft([V(x, y, 0) for x, y in body], rad, 7, ridge=[0], ridge_w=1.0, rings_lit=[(4, 0.4)]), tone=1.1)
    f.add(loft([V(0.82, 0.02, 0), V(1.02, 0.0, 0)], [0.042, 0], 4, ridge=[0], ridge_w=1.0), tone=2.0)
    for s in (-1, 1):
        f.eye((0.72, 0.14, 0.07 * s), 0.032)

        def beat(p, s=s):
            k = clamp((abs(p[2]) - 0.1) / 1.1) ** 1.2
            return (-0.06 * k, 0.26 * k, 0, -0.8 * k)

        # the wings: two sickles, the front edge bowed, the back edge hollow
        def P(x, z, y=0.05, s=s):
            return V(x, y, z * s)

        f.add(shard([P(0.14, 0.11), P(0.19, 0.42, 0.08), P(0.04, 0.74, 0.08), P(-0.24, 1.02, 0.07), P(-0.82, 1.28, 0.05)],
                    [P(0.36, 0.38), P(0.24, 0.74), P(-0.08, 1.05)], [P(-0.06, 0.24), P(-0.08, 0.60), P(-0.36, 0.95)], (0, 1, 0), rise=0.035, spine=0.9, rim=0.5), bend=beat)
        # the fork: two long streamers
        f.add(shard([P(-0.36, 0.035, 0.02), P(-0.72, 0.16, 0.02), P(-1.46, 0.44, 0.0)], [P(-0.66, 0.235, 0.0)], [P(-0.66, 0.045, 0.0)], (0, 1, 0), rise=0.022, spine=0.8),
              bend=sway_tail(-0.5, -1.4, z=0.0, y=0.08))
    return f


def pterosaur():
    f = Figure("pterosaur", yaw=20, pitch=14, roll=6, beats=0.3)
    f.add(loft([V(-0.46, -0.04, 0), V(-0.26, -0.01, 0), V(0.02, 0.0, 0), V(0.20, 0.05, 0), V(0.36, 0.13, 0)], [(0.025, 0.03), (0.09, 0.09), (0.135, 0.13), (0.07, 0.07), (0.055, 0.055)], 6,
               ridge=[0], ridge_w=1.0))
    # the long head: a spear of a beak, a tall crest swept back
    f.add(loft([V(0.30, 0.12, 0), V(0.46, 0.20, 0), V(0.64, 0.16, 0), V(0.92, 0.06, 0), V(1.26, -0.08, 0)], [(0.05, 0.05), (0.12, 0.085), (0.082, 0.06), (0.036, 0.03), 0], 5,
               ridge=[0, 2, 3], ridge_w=0.9), tone=1.15)
    f.add(shard([V(0.54, 0.24, 0), V(0.30, 0.38, 0), V(-0.06, 0.55, 0)], [V(0.32, 0.50, 0)], [V(0.34, 0.24, 0)], (0, 0, -1), rise=0.03, spine=1.0, rim=0.7), tone=1.7)
    for s in (-1, 1):
        f.eye((0.52, 0.23, 0.09 * s), 0.034)

        def beat(p, s=s):
            k = clamp((abs(p[2]) - 0.06) / 0.8) ** 1.2
            return (-0.03 * k, -0.30 * k, 0.05 * k * s, -0.7 * k)

        # the near wing sweeps back and down before us, the far one stands raised behind
        if s < 0:
            shoulder, elbow, wrist, tip = V(0.08, 0.07, -0.10), V(0.10, -0.24, -0.44), V(0.28, -0.46, -0.62), V(-0.70, -0.94, -0.96)
            back = [V(-0.40, -0.08, -0.20), V(-0.42, -0.50, -0.62)]
        else:
            shoulder, elbow, wrist, tip = V(0.08, 0.08, 0.10), V(-0.06, 0.50, 0.32), V(0.06, 0.82, 0.46), V(-0.78, 1.06, 0.78)
            back = [V(-0.22, 0.18, 0.20), V(-0.22, 0.62, 0.42)]
        front = [elbow + V(0.13, 0.02 * s, 0), wrist + V(0.05, 0.02 * s, 0)]
        # skin stretched from the arm and one huge finger to the flank
        f.add(shard([shoulder, elbow, wrist, tip], front, back, (0, 0.25 * s, -1), rise=0.03, spine=1.0, rim=0.35), bend=beat, tone=0.85 if s < 0 else 0.6)
        for a, b, r in ((shoulder, elbow, 0.05), (elbow, wrist, 0.04), (wrist, tip, 0.028)):
            f.add(prism([a, b], [r, r * 0.7], 4, ridge=[0], ridge_w=0.8), bend=beat, tone=1.45 if s < 0 else 0.9)
        for d in (-0.05, 0.03, 0.10):
            f.add(prism([wrist, wrist + V(0.15, d * -s, 0)], [0.018, 0], 3), bend=beat, tone=1.6)
        f.add(prism([V(-0.26, -0.06, 0.06 * s), V(-0.54, -0.13, 0.10 * s), V(-0.74, -0.12, 0.10 * s)], [0.038, 0.025, 0.012], 3))
    return f


# ------------------------------------------------------------------ rooted

def cone_tier(fig, y0, y1, radius, spikes, phase, tone, bend):
    """A tier of a conifer: a ragged skirt of boughs with its point above."""
    verts = []
    for k in range(spikes * 2):
        a = 2 * math.pi * (k / (spikes * 2)) + phase
        r = radius if k % 2 == 0 else radius * 0.60
        y = y0 - 0.07 if k % 2 == 0 else y0 + 0.07
        verts.append(V(r * math.cos(a), y, r * math.sin(a)))
    top, under = len(verts), len(verts) + 1
    verts += [V(0, y1, 0), V(0, y0 + 0.16, 0)]
    n = spikes * 2
    faces = []
    for k in range(n):
        faces += [(k, top, (k + 1) % n), ((k + 1) % n, under, k)]
    part = Part(verts, faces)
    for k in range(0, n, 2):
        part.ridge(k, top, 0.45)
        part.ridge(k, (k + 1) % n, 0.8)
        part.ridge(k, (k - 1) % n, 0.8)
    fig.add(part, tone=tone, bend=bend)


def conifer():
    f = Figure("conifer", yaw=12, pitch=12, beats=0.13, order="y")
    sway = lean(-1, 1.1, x=0.07)
    f.add(prism([V(0, -1.05, 0), V(0, -0.90, 0), V(0, -0.45, 0)], [(0.17, 0.17), 0.10, 0.085], 6, up=(1, 0, 0), ridge=[0, 2, 4], ridge_w=0.4), tone=0.75)
    for i, (y0, y1, r) in enumerate(((-0.62, -0.02, 0.76), (-0.26, 0.34, 0.62), (0.10, 0.68, 0.48), (0.44, 1.10, 0.33))):
        cone_tier(f, y0, y1, r, 7, 0.45 * i + 0.2, 1.0 + 0.07 * i, sway)
    return f


def tree():
    f = Figure("tree", yaw=16, pitch=8, beats=0.12, order="y")
    sway = lean(-0.6, 1.0, x=0.06)
    f.add(loft([V(0, -1.05, 0), V(0.0, -0.90, 0), V(-0.02, -0.55, 0), V(0.02, -0.15, 0), V(0.0, 0.10, 0)], [(0.27, 0.27), (0.13, 0.13), (0.085, 0.085), (0.075, 0.075), (0.05, 0.05)], 6,
               up=(1, 0, 0), ridge=[0, 2, 4], ridge_w=0.45), tone=0.8)
    for a, b, r in (((-0.01, -0.34, 0), (-0.36, 0.10, -0.08), 0.052), ((0.01, -0.22, 0), (0.40, 0.14, 0.06), 0.048), ((0.0, -0.05, 0), (-0.12, 0.34, 0.18), 0.04)):
        f.add(prism([V(*a), (V(*a) + V(*b)) / 2 + V(0, -0.03, 0), V(*b)], [r, r * 0.75, r * 0.4], 4), bend=sway, tone=0.85)
    crown = (((0.02, 0.50, 0.04), (0.50, 0.46, 0.45), 1, 1.0, 4), ((-0.50, 0.16, -0.08), (0.30, 0.25, 0.28), 0, 0.9, 7), ((0.52, 0.22, 0.02), (0.31, 0.26, 0.28), 0, 0.95, 11),
             ((-0.28, 0.62, -0.20), (0.30, 0.27, 0.28), 0, 1.15, 5), ((0.34, 0.66, -0.16), (0.28, 0.25, 0.26), 0, 1.1, 9), ((0.04, 0.13, -0.26), (0.26, 0.21, 0.24), 0, 0.85, 2))
    for c, r, level, tone, seed in crown:
        part = stone(c, r, level, 0.16, seed)
        f.add(part, tone=tone, bend=sway)
    return f


def flower():
    f = Figure("flower", yaw=20, pitch=4, beats=0.14, order="y")
    sway = lean(-1.0, 0.8, x=0.09)
    f.add(prism([V(0.02, -1.05, 0), V(-0.02, -0.70, 0.02), V(0.03, -0.30, 0.04), V(0.0, 0.10, 0.08), V(0.0, 0.34, 0.08)], [0.052, 0.044, 0.038, 0.035, 0.045], 5,
                up=(1, 0, 0), ridge=[0], ridge_w=0.5), bend=sway, tone=0.9)
    for s, y in ((-1, -0.74), (1, -0.55)):
        root, tip = V(0.0, y, 0.02), V(0.68 * s, y + 0.30, -0.14)
        d = tip - root
        side = unit(np.cross(V(0, 0.5, -1), d))
        a, b = root + d * 0.34 + V(0, 0.04, 0), root + d * 0.68 + V(0, 0.02, 0)
        f.add(shard([root, a, b, tip], [a + side * 0.17, b + side * 0.14], [a - side * 0.17, b - side * 0.14], (0, 0.5, -1), rise=0.055, spine=0.9), bend=sway, tone=0.85)
    # the cup: eight petals round a domed heart, leaning back so that the eye looks into it
    head = rot_x(math.radians(24))
    centre = V(0.0, 0.48, 0.0)

    def H(x, y, z):
        return centre + head @ V(x, y, z)

    for k in range(8):
        a = 2 * math.pi * (k + 0.5) / 8
        u, w = V(math.cos(a), math.sin(a), 0), V(-math.sin(a), math.cos(a), 0)

        def at(r, side, z, u=u, w=w):
            p = u * r + w * side
            return H(p[0], p[1], z)

        petal = shard([at(0.12, 0, 0), at(0.34, 0, -0.05), at(0.52, 0, -0.11), at(0.66, 0, -0.20)], [at(0.34, 0.135, -0.07), at(0.55, 0.12, -0.16)],
                      [at(0.34, -0.135, -0.07), at(0.55, -0.12, -0.16)], head @ V(0, 0, -1), rise=0.02, spine=0.55, rim=0.8)
        f.add(petal, tone=1.2 if k % 2 == 0 else 0.95, bend=sway)
    f.add(loft([H(0, 0, 0.04), H(0, 0, -0.07), H(0, 0, -0.14)], [(0.19, 0.19), (0.17, 0.17), 0], 9, up=tuple(head @ V(0, 1, 0)), rings_lit=[(1, 0.9)]), tone=1.6, bend=sway)
    return f


def frond():
    """Charnia, one of the first large living things: a quilted leaf on a stalk, its branches set in turn."""
    f = Figure("frond", yaw=20, pitch=6, roll=-7, beats=0.12, order="y")
    sway = lean(-0.9, 1.0, x=0.11)
    f.add(stone((0, -1.02, 0), (0.30, 0.085, 0.24), 0), tone=0.8)
    f.add(prism([V(0, -1.0, 0), V(-0.01, -0.76, 0), V(0.0, -0.55, 0)], [0.07, 0.05, 0.045], 5, up=(1, 0, 0), ridge=[0, 2], ridge_w=0.5), bend=sway)
    n = 8
    for i in range(n):
        for s in (-1, 1):
            y = -0.66 + i * 0.19 + (0.095 if s > 0 else 0)
            wide = 0.50 * math.sin(math.pi * clamp((i + 0.9 + (0.5 if s > 0 else 0)) / (n + 1.6))) + 0.02
            root = V(0, y, 0)
            tip = V(wide * s, y + 0.21, 0.06 * wide)
            d = tip - root
            side = unit(np.cross(V(0, 0, -1), d))
            m = root + d * 0.5
            f.add(shard([root, m, tip], [m + side * 0.087], [m - side * 0.087], (0, 0, -1), rise=0.055, spine=0.45, rim=0.6), bend=sway, tone=1.0 if i % 2 else 0.82)
    f.add(prism([V(0, -0.58, -0.02), V(0, 0.0, -0.05), V(0, 0.55, -0.04), V(0, 1.03, -0.02)], [0.038, 0.032, 0.022, 0], 4, up=(0, 0, -1), ridge=[0], ridge_w=1.0), bend=sway, tone=1.3)
    return f


# ------------------------------------------------------------------ the small

def bacterium():
    f = Figure("bacterium", yaw=26, pitch=12, beats=0.5)
    xs = [-0.90, -0.80, -0.55, -0.24, -0.02, 0.20, 0.52, 0.78, 0.90]
    rs = [0.06, 0.27, 0.37, 0.34, 0.19, 0.34, 0.37, 0.27, 0.06]
    f.add(loft([V(x, 0, 0) for x in xs], rs, 8, ridge=[0], ridge_w=0.7, rings_lit=[(4, 1.0), (1, 0.45), (7, 0.45)]))
    # short hairs all round, as many bacteria wear them
    rnd = np.random.default_rng(5)
    for i, x in enumerate((-0.66, -0.40, 0.38, 0.64)):
        for k in range(5):
            a = 2 * math.pi * (k + 0.5 * (i % 2)) / 5 + 0.3
            u = V(0, math.cos(a), math.sin(a))
            base = V(x, 0, 0) + u * 0.33
            f.add(prism([base, base + u * 0.20 + V(rnd.random() * 0.06 - 0.03, 0, 0)], [0.020, 0.0], 3), tone=1.6)
    for k, (y, z, ph) in enumerate(((0.16, -0.05, 0.0), (-0.02, -0.14, 2.1), (-0.17, 0.02, 4.2))):
        pts = [V(-0.86, y * 0.7, z)]
        for j in range(1, 9):
            pts.append(V(-0.86 - 0.17 * j, y * (1 + 0.20 * j) + 0.11 * math.sin(j * 1.55 + ph), z))

        def whip(p, ph=ph):
            s = clamp((-0.86 - p[0]) / 1.3)
            return (0, 0.13 * s, 0.05 * s, ph - 5 * s)

        f.add(prism(pts, [0.033, 0.028, 0.025, 0.022, 0.02, 0.017, 0.014, 0.011, 0], 3), bend=whip, tone=1.35)
    return f


def cell():
    """A cell cut open toward the viewer: its wall, the nucleus with the genes, and the little bodies that feed it."""
    f = Figure("cell", yaw=0, pitch=0, beats=0.18, order="r")
    v, faces = icosphere(1)
    look = unit(V(0.30, 0.22, -1.0))
    keep = [t for t in faces if np.dot(unit(v[t[0]] + v[t[1]] + v[t[2]]), look) < 0.56]
    turn = rot_z(0.15)
    squash = np.array([1.0, 0.94, 0.90])
    outer = [turn @ (p * squash) for p in v]
    inner = [turn @ (p * squash * 0.86) for p in v]
    n = len(v)
    edges = {}
    for t in keep:
        for i in range(3):
            a, b = t[i], t[(i + 1) % 3]
            edges[(a, b)] = True
    rim = [(a, b) for (a, b) in edges if (b, a) not in edges]
    tris = list(keep) + [(a + n, c + n, b + n) for a, b, c in keep]
    for a, b in rim:
        tris += [(b, a, a + n), (b, a + n, b + n)]
    shell = Part(outer + inner, tris)
    for a, b in rim:
        shell.ridge(a, b, 1.0)
        shell.ridge(a + n, b + n, 0.85)
    f.add(shell, tone=1.0)
    f.add(stone((-0.10, -0.06, 0.02), 0.37, 0, 0.05, 2, turn=rot_x(0.5) @ rot_y(0.3)), tone=1.3)
    f.add(stone((-0.06, -0.02, -0.34), 0.11, 0, 0.0, 3), tone=2.0)
    for c, a, t in (((0.46, 0.20, -0.20), 0.7, 1.5), ((0.30, -0.45, -0.22), -0.4, 1.35), ((-0.42, 0.42, -0.16), -0.9, 1.4)):
        c = V(*c)
        d = V(math.cos(a), math.sin(a), 0) * 0.19
        f.add(loft([c - d, c - d * 0.6, c + d * 0.6, c + d], [0, 0.085, 0.085, 0], 5, up=(0, 0, -1), rings_lit=[(1, 0.6), (2, 0.6)]), tone=t,
              bend=lambda p, a=a: (0.03 * math.cos(a + 1.6), 0.03 * math.sin(a + 1.6), 0, a * 3))
    return f


ALL = [bacterium, cell, jellyfish, frond, trilobite, sea_scorpion, armoured_fish, fish, ammonite, conifer, tree, flower, butterfly, dragonfly, tyrannosaur, sauropod,
       pterosaur, plesiosaur, gorgonopsian, shrew, whale, swallow]


def main():
    figures = [make().bake() for make in ALL]
    for f in figures:
        print(f"{f['id']:14s} {len(set(f['g'])):4d} facets {len(f['f']) // 3:4d} triangles")
    with open(OUT, "w") as out:
        json.dump({"about": "Living things as small closed bodies of facets, unit size, x right, y up, z away (Tools/life/figures3d.py)", "figures": figures}, out,
                  separators=(",", ":"))
    print(f"wrote {OUT} ({os.path.getsize(OUT) // 1024} KB)")


if __name__ == "__main__":
    main()
