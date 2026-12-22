"""Shows the sculpted living things as the app lights them (the same light and edges as WhyFacet.hlsl), without Unity.

    python3 Tools/life/preview.py OUT.png [size] [id ...]     a sheet of all, or of those named, `size` pixels a figure
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(os.path.dirname(os.path.dirname(HERE)), "Assets", "Resources", "Data", "life_figures3d.json")

LAMP, BACK = np.array([-0.62, 0.55, -0.56]), np.array([0.70, 0.10, 0.70])
LIFE = np.array([0.045, 0.62, 0.10])
GAIN, DIFFERS = 1.25, 0.55


def nrm(v):
    return v / max(np.linalg.norm(v), 1e-12)


def chance(g, seed):
    x = np.sin(g * 12.9898 + seed * 78.233) * 43758.5453
    return x - np.floor(x)


def render(fig, size, fill=0.86, ss=2, colour=LIFE, gain=GAIN):
    W = size * ss
    pts = np.array(fig["v"]).reshape(-1, 3)
    faces = np.array(fig["f"]).reshape(-1, 3)
    scale = W * 0.5 * fill
    screen = np.stack([W / 2 + pts[:, 0] * scale, W / 2 - pts[:, 1] * scale], 1)
    ridge = {}
    r = fig["ridge"]
    for i in range(0, len(r), 3):
        ridge[(min(r[i], r[i + 1]), max(r[i], r[i + 1]))] = r[i + 2] / 100
    normals = []
    for a, b, c in faces:
        normals.append(nrm(np.cross(pts[b] - pts[a], pts[c] - pts[a])))
    normals = np.array(normals)
    edge_faces = {}
    for k, (a, b, c) in enumerate(faces):
        for u, v in ((b, c), (c, a), (a, b)):
            edge_faces.setdefault((min(u, v), max(u, v)), []).append(k)
    img = np.zeros((W, W, 3)) + np.array([0.004, 0.005, 0.006])
    z = np.full((W, W), 1e9)
    px = ss * max(size / 1080.0, 1.0) * 1.3
    toward = np.array([0, 0, -1.0])

    def draw(tri, depth, shade):
        xs, ys = tri[:, 0], tri[:, 1]
        x0, x1 = int(max(np.floor(xs.min()), 0)), int(min(np.ceil(xs.max()) + 1, W))
        y0, y1 = int(max(np.floor(ys.min()), 0)), int(min(np.ceil(ys.max()) + 1, W))
        if x1 <= x0 or y1 <= y0:
            return
        gx, gy = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
        (ax, ay), (bx, by), (cx, cy) = tri
        area = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay)
        if abs(area) < 1e-9:
            return
        wa = ((bx - gx) * (cy - gy) - (cx - gx) * (by - gy)) / area
        wb = ((cx - gx) * (ay - gy) - (ax - gx) * (cy - gy)) / area
        wc = 1 - wa - wb
        inside = (wa >= -1e-6) & (wb >= -1e-6) & (wc >= -1e-6)
        if not inside.any():
            return
        d = wa * depth[0] + wb * depth[1] + wc * depth[2]
        win = inside & (d < z[y0:y1, x0:x1])
        if not win.any():
            return
        col = shade(np.stack([wa, wb, wc], 2)[win])
        z[y0:y1, x0:x1][win] = d[win]
        img[y0:y1, x0:x1][win] = col

    for k, (a, b, c) in enumerate(faces):
        n = normals[k]
        if np.dot(n, toward) <= 0:
            continue
        key = max(np.dot(n, nrm(LAMP)), 0)
        back = max(np.dot(n, nrm(BACK)), 0)
        rim = 1 - max(np.dot(n, toward), 0)
        own = chance(fig["g"][k], 3.0)
        tone = (0.05 + 0.80 * key ** 3 + 0.10 * back + 0.12 * rim * rim) * (1 + (0.4 + 1.2 * own - 1) * DIFFERS)
        tone = tone * 0.86 + 0.09
        t = fig["tone"][k] / 100
        tri = screen[[a, b, c]]
        turns = []
        for u, v in ((b, c), (c, a), (a, b)):
            e = (min(u, v), max(u, v))
            others = [j for j in edge_faces[e] if j != k]
            sil = 1.0 if not others or np.dot(normals[others[0]], toward) <= 0.02 else 0.0
            turns.append((sil, ridge.get(e, 0.0)))
        area = abs((tri[1, 0] - tri[0, 0]) * (tri[2, 1] - tri[0, 1]) - (tri[2, 0] - tri[0, 0]) * (tri[1, 1] - tri[0, 1]))
        alt = []
        for i in range(3):
            u, v = tri[(i + 1) % 3], tri[(i + 2) % 3]
            alt.append(area / max(np.linalg.norm(u - v), 1e-6))
        room = np.clip((min(alt) / ss - 3) / 9, 0, 1)
        room = room * room * (3 - 2 * room)

        def shade(w, alt=alt, turns=turns, tone=tone, t=t, room=room):
            edge = np.zeros(len(w))
            for i in range(3):
                dist = w[:, i] * alt[i]
                line = np.exp(-(dist / px) ** 2)
                sil, rid = turns[i]
                edge = np.maximum(edge, line * max(0.10, rid) * room)
                edge = np.maximum(edge, line * max(sil, rid * 0.55))
            tier = colour * t * gain
            return tier[None, :] * (0.62 * tone + 0.75 * edge * 0.75)[:, None] + (0.10 * edge * tone)[:, None] + 0.006

        draw(tri, pts[[a, b, c], 2], shade)

    for e in fig["eye"]:
        x, y, zz, rr = e
        cx, cy, rr = W / 2 + x * scale, W / 2 - y * scale, rr * scale
        tri = np.array([[cx - rr, cy], [cx, cy - rr], [cx + rr, cy]])
        for t in (tri, np.array([[cx - rr, cy], [cx + rr, cy], [cx, cy + rr]])):
            draw(t, [zz - e[3]] * 3, lambda w: np.zeros((len(w), 3)) + np.array([0.55, 1.0, 0.55]))
    img = np.clip(img, 0, 1)
    img = np.where(img < 0.0031308, img * 12.92, 1.055 * img ** (1 / 2.4) - 0.055)
    return Image.fromarray((img * 255).astype(np.uint8)).resize((size, size), Image.LANCZOS)


def main():
    out = sys.argv[1]
    size = int(sys.argv[2]) if len(sys.argv) > 2 else 420
    names = sys.argv[3:]
    figs = [f for f in json.load(open(DATA))["figures"] if not names or f["id"] in names]
    cols = min(6, len(figs))
    rows = (len(figs) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * size, rows * size), (0, 0, 0))
    for i, f in enumerate(figs):
        im = render(f, size)
        ImageDraw.Draw(im).text((6, 4), f"{f['id']} {len(f['f']) // 3}", fill=(255, 230, 120))
        sheet.paste(im, (i % cols * size, i // cols * size))
    sheet.save(out)


if __name__ == "__main__":
    main()
