#!/usr/bin/env python3
"""Draws every formula of the book of laws, and the fifteen lines of the forms, white on nothing, into pictures of 4096 x 4096.

    python3 Tools/laws/plates.py           draws Assets/Resources/Data/laws/formulas-<n>.png and formulas.json
    python3 Tools/laws/plates.py --sheet   contact sheets of what was drawn, to be looked at (~/.cache/why2-forms/scratch/laws)

The drawing is done by the Chrome that is on the machine (MathML, letters of 64 px). formulas.json says where each formula lies
(pixels, from the top left of the picture) and from which TeX it was drawn; export.py copies the rectangles into laws.json and
refuses to go on when a formula has changed since it was drawn.
"""
import glob
import json
import os
import re
import shutil
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import plan  # noqa: E402
import tex  # noqa: E402

DATA = os.path.join(HERE, "..", "..", "Assets", "Resources", "Data", "laws")
TABLE = os.path.join(DATA, "formulas.json")
SCRATCH = os.path.expanduser("~/.cache/why2-forms/scratch/laws")
SIZE, LETTERS, GAP, MARGIN, WIDEST = 4096, 64, 4, 4, 2000
ROOM = 48                       # round each formula while it is drawn: integrals, roots and raised signs reach out of their box

# the fifteen lines of plan.FORMS, written as formulas
FORM_TEX = {
    "symmetry": r"\frac{dQ}{dt} = 0",
    "least": r"\delta S = 0",
    "disorder": r"p \propto e^{-E/kT}",
    "growth": r"\frac{dN}{dt} = r N",
    "limit": r"\frac{dN}{dt} = r N \left(1 - \frac{N}{K}\right)",
    "spread": r"\frac{\partial u}{\partial t} = D \nabla^2 u + f(u)",
    "pull": r"F \propto \frac{m_1 m_2}{r^2}",
    "scaling": r"Y = Y_0 M^b",
    "chase": r"\dot{x} = x (a - b y), \quad \dot{y} = y (c x - d)",
    "selection": r"\bar{w} \Delta \bar{z} = \mathrm{cov}(w, z) + E(w \Delta z)",
    "game": r"u_i(s^*) \ge u_i(s_i, s^*_{-i})",
    "network": r"x = (I - A)^{-1} d",
    "balance": r"\frac{dx}{dt} = -k (x - x^*)",
    "information": r"H = -\sum p \log p",
    "chance": r"\langle x^2 \rangle = 2 D t",
}

# formulas wider than WIDEST pixels, broken by hand at a sign: id -> the lines
BROKEN = {   # also where a bracket has to grow with the fraction inside it
    "human-share": [r"s(t) = 13 \left(\frac{25}{13}\right)^{(t - 1910)/95}"],
    "cell-packing": [r"p = p\,T, \quad i \to 5 + \mathrm{Bin}\left(i-4, \frac{1}{2}\right)"],
}

# formulas drawn otherwise than the book writes them (eras/ belongs to others): id -> TeX
OWN_TEX = {
    "eddington-limit": r"L_{Edd} = \frac{4\pi G M m_p c}{\sigma_T} \cdot \frac{2}{1 + X}",       # the factor the check is worked with
    "orbit-ice-ages": r"P = \frac{\text{1,296,000}}{p + s}",
    "matching-market": r"\text{no pair } i, j \text{ with } \; u_i(j) > u_i(\mu_i) \; \text{ and } \; u_j(i) > u_j(\mu_j)",
}


def formulas():
    """key -> TeX: the laws of every era that is in the book, then the forms as "form:<id>"."""
    out = {}
    for era, *_ in plan.ERAS:
        if era not in plan.WAITING:
            for x in json.load(open(os.path.join(HERE, "eras", era + ".json"), encoding="utf-8"))["laws"]:
                out[x["id"]] = OWN_TEX.get(x["id"], x["tex"])
    for f in plan.FORMS:
        out["form:" + f] = FORM_TEX[f]
    return out


def markup(key, text):
    def draw_(t):
        # the bar over a capital lies on the letter: rule it, as over a whole expression
        m = tex.mathml(re.sub(r"\\bar\{([A-Z])\}", r"\\overline{\1}", t), display=False).replace("ϵ", "ε")
        # the font does not draw the line over a whole expression as long as it is: rule it as a border instead
        m = re.sub(r'<mover accent="true">((?:(?!<mover).)*?)<mo stretchy="true">¯</mo></mover>',
                   r'<mrow style="border-top:3px solid;padding-top:6px">\1</mrow>', m)
        # room before a word that carries an index, or that follows a fraction or a closing bracket (tex.py leaves the other gaps)
        m = re.sub(r"(</mi>|</mn>|</msub>|</msup>|</mfrac>|\)</mo>)((?:<mrow>)*(?:<msub>|<msup>|<msubsup>)?<mrow><mi>[A-Za-z]{2,}</mi>(?:<mspace|</mrow>))",
                   r'\1<mspace width="0.17em"/>\2', m)
        # the dots over δ and the other marks stand clear of their letter
        m = re.sub(r'<mover accent="true"><mi>δ</mi>', r'<mover accent="true"><mrow><mi>δ</mi><mspace width="0" height="0.86em"/></mrow>', m)
        m = re.sub(r'<mo stretchy="false">([˙¨¯])</mo></mover>', r'<mo stretchy="false" style="padding-bottom:0.08em">\1</mo></mover>', m)
        # a comma after a fraction must not look like a mark on its lower line
        return re.sub(r"(</mfrac>)(<mo[^>]*>,</mo>)", r'\1<mspace width="0.17em"/>\2<mspace width="0.17em"/>', m)

    lines = BROKEN.get(key, [text])
    return "".join(f'<div class="line" style="margin-left:{0 if i == 0 else LETTERS}px">{draw_(t)}</div>' for i, t in enumerate(lines))


STYLE = f"""<style>
html,body{{margin:0;padding:0;background:transparent;color:#fff}}
math{{font-family:"DejaVu Math TeX Gyre",math;font-size:{LETTERS}px;math-style:normal;white-space:nowrap}}
mtext{{font-family:"DejaVu Serif",serif}} mfrac{{padding-inline:.09em}}
.f{{position:absolute;white-space:nowrap}} .line{{display:block;width:max-content;margin-bottom:8px}}
</style>"""


def chrome(page, *args):
    profile = page + ".profile"
    command = ["google-chrome", "--headless=new", "--disable-gpu", "--no-first-run", "--hide-scrollbars", "--force-device-scale-factor=1",
               "--user-data-dir=" + profile, *args, "file://" + page]
    r = subprocess.run(command, capture_output=True, text=True, timeout=90)
    shutil.rmtree(profile, ignore_errors=True)
    if r.returncode:
        sys.exit(f"chrome failed: {r.stderr[-800:]}")
    return r.stdout


def write(name, body):
    path = os.path.join(SCRATCH, name)
    with open(path, "w", encoding="utf-8") as f:
        f.write(f'<!doctype html><meta charset="utf-8">{STYLE}{body}')
    return path


def measure(all_):
    body = "".join(f'<div class="f" data-k="{k}" style="left:0;top:{i * 600}px">{markup(k, t)}</div>' for i, (k, t) in enumerate(all_.items()))
    body += """<pre id="out"></pre><script>document.fonts.ready.then(()=>{const o={};
for(const d of document.querySelectorAll('.f')){let w=0;for(const m of d.querySelectorAll('.line'))w=Math.max(w,m.getBoundingClientRect().right);
o[d.dataset.k]=[w,d.getBoundingClientRect().height]}document.getElementById('out').textContent=JSON.stringify(o)})</script>"""
    dom = chrome(write("measure.html", body), "--window-size=4096,4096", "--virtual-time-budget=5000", "--dump-dom")
    return json.loads(re.search(r'<pre id="out">(.*?)</pre>', dom, re.S).group(1))


def pack(sizes):
    """Shelves, the highest first. sizes: key -> (w, h). Gives key -> (picture, x, y)."""
    places, shelves = {}, []                       # shelf: [picture, y, height, x used]
    bottoms = [0]
    for k in sorted(sizes, key=lambda k: (-sizes[k][1], -sizes[k][0], k)):
        w, h = sizes[k]
        if w > SIZE or h > SIZE:
            sys.exit(f"{k} is {w} x {h}: larger than a picture")
        shelf = next((s for s in shelves if s[3] + w <= SIZE and h <= s[2]), None)
        if shelf is None:
            n = next((n for n, y in enumerate(bottoms) if y + h <= SIZE), len(bottoms))
            if n == len(bottoms):
                bottoms.append(0)
            shelf = [n, bottoms[n], h, 0]
            bottoms[n] += h + GAP
            shelves.append(shelf)
        places[k] = (shelf[0], shelf[3], shelf[1])
        shelf[3] += w + GAP
    return places


def draw():
    os.makedirs(SCRATCH, exist_ok=True)
    os.makedirs(DATA, exist_ok=True)
    all_ = formulas()
    measured = measure(all_)
    cells = {k: (int(np.ceil(w)) + 2 * ROOM, int(np.ceil(h)) + 2 * ROOM) for k, (w, h) in measured.items()}
    for k, (w, h) in measured.items():
        if w > WIDEST:
            print(f"wider than {WIDEST} px, break it by hand in BROKEN: {k} ({w:.0f})")
    places = pack(cells)
    pages = 1 + max(n for n, _, _ in places.values())

    def shoot(n):
        body = "".join(f'<div class="f" style="left:{x + ROOM}px;top:{y + ROOM}px">{markup(k, all_[k])}</div>'
                       for k, (m, x, y) in places.items() if m == n)
        png = os.path.join(SCRATCH, f"draw-{n}.png")
        # the new headless window keeps some rows to itself: ask for more and cut
        chrome(write(f"draw-{n}.html", body), f"--window-size={SIZE},{SIZE + 200}", "--default-background-color=00000000",
               "--virtual-time-budget=5000", "--screenshot=" + png)
        image = Image.open(png).convert("RGBA")
        if image.width != SIZE or image.height < SIZE:
            sys.exit(f"chrome drew {image.size}")
        return np.array(image)[:SIZE, :, 3].copy()

    with ThreadPoolExecutor(4) as pool:
        drawn = list(pool.map(shoot, range(pages)))
    ink = {}
    for k, (n, x, y) in places.items():
        w, h = cells[k]
        part = drawn[n][y:y + h, x:x + w]
        ys, xs = np.nonzero(part > 2)
        if not len(xs):
            sys.exit(f"{k}: nothing was drawn")
        if xs.min() == 0 or ys.min() == 0 or xs.max() == w - 1 or ys.max() == h - 1:
            sys.exit(f"{k}: the drawing reaches the edge of its room, something may be cut")
        ink[k] = np.pad(part[ys.min():ys.max() + 1, xs.min():xs.max() + 1], MARGIN)
    places = pack({k: (a.shape[1], a.shape[0]) for k, a in ink.items()})
    pictures = 1 + max(n for n, _, _ in places.values())
    atlas = [np.zeros((SIZE, SIZE), np.uint8) for _ in range(pictures)]
    items = {}
    for k in all_:
        n, x, y = places[k]
        h, w = ink[k].shape
        atlas[n][y:y + h, x:x + w] = ink[k]
        items[k] = dict(tex=all_[k], n=n, x=x, y=y, w=w, h=h)
    for old in glob.glob(os.path.join(DATA, "formulas-*.png")):
        if int(re.search(r"formulas-(\d+)\.png$", old).group(1)) >= pictures:
            os.remove(old)
    for n, a in enumerate(atlas):
        Image.merge("LA", [Image.new("L", (SIZE, SIZE), 255), Image.fromarray(a)]).save(os.path.join(DATA, f"formulas-{n}.png"), optimize=True)
    with open(TABLE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(dict(size=SIZE, pictures=pictures, letters=LETTERS, items=items), f, ensure_ascii=False, indent=1)
        f.write("\n")
    widest = max(items, key=lambda k: items[k]["w"])
    highest = max(items, key=lambda k: items[k]["h"])
    print(f"{len(items)} formulas in {pictures} pictures; widest {widest} {items[widest]['w']} px, highest {highest} {items[highest]['h']} px")


def sheet():
    """Every formula as it lies in the pictures, with its id and its 'line' under it, 42 to a page."""
    table = json.load(open(TABLE, encoding="utf-8"))
    atlas = [Image.open(os.path.join(DATA, f"formulas-{n}.png")).getchannel("A") for n in range(table["pictures"])]
    lines = {"form:" + k: v[1] for k, v in plan.FORMS.items()}
    for era, *_ in plan.ERAS:
        if era not in plan.WAITING:
            for x in json.load(open(os.path.join(HERE, "eras", era + ".json"), encoding="utf-8"))["laws"]:
                lines[x["id"]] = x["line"]
    font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 15)
    keys, columns, rows, wide, high = list(table["items"]), 3, 14, 660, 142
    for old in glob.glob(os.path.join(SCRATCH, "sheet-*.png")):
        os.remove(old)
    for page, start in enumerate(range(0, len(keys), columns * rows)):
        image = Image.new("RGB", (columns * wide, rows * high), (16, 20, 28))
        pen = ImageDraw.Draw(image)
        for i, k in enumerate(keys[start:start + columns * rows]):
            left, top = (i % columns) * wide, (i // columns) * high
            r = table["items"][k]
            mask = atlas[r["n"]].crop((r["x"], r["y"], r["x"] + r["w"], r["y"] + r["h"]))
            s = min(0.5, (wide - 20) / r["w"], 98 / r["h"])
            mask = mask.resize((max(1, round(r["w"] * s)), max(1, round(r["h"] * s))), Image.LANCZOS)
            image.paste((255, 255, 255), (left + 10, top + 4), mask)
            pen.text((left + 10, top + 104), f"{k}   ({r['w']}x{r['h']}, {s:.2f})", font=font, fill=(120, 190, 255))
            pen.text((left + 10, top + 122), lines[k], font=font, fill=(190, 190, 190))
            pen.rectangle([left, top, left + wide - 1, top + high - 1], outline=(50, 56, 70))
        image.save(os.path.join(SCRATCH, f"sheet-{page + 1}.png"))
        print(os.path.join(SCRATCH, f"sheet-{page + 1}.png"))


if __name__ == "__main__":
    sheet() if sys.argv[1:] == ["--sheet"] else draw()
