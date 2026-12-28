"""Look at the pictures of the laws as the card draws them, in one sheet: the plain line thick, the other values thin, the second line dashed.

    python3 Tools/laws/see.py OUT.png kepler-newton lotka-volterra ...     laws by name
    python3 Tools/laws/see.py OUT.png --era planets                        a whole era
    python3 Tools/laws/see.py OUT.png --turn --era planets                 only those with a number one can turn

Needs cairo. Everything drawn comes from export.py's own numbers, so what is wrong here is wrong in the app.
"""
import re
import sys

import cairo

import check
import core
import export

WIDE, HIGH, COLUMNS = 470, 330, 4


def words(c, x, y, text, size=13, tone=0.75, right=False):
    text = re.sub(r"<su[pb]>(.*?)</su[pb]>", r"^\1", text)
    c.set_font_size(size)
    c.set_source_rgb(tone, tone, tone)
    if right:
        x -= c.text_extents(text).x_advance
    c.move_to(x, y)
    c.show_text(text)


def line(c, box, rows, tone, width, dash=()):
    x, y, w, h = box
    c.set_source_rgba(tone, tone, tone, 1)
    c.set_line_width(width)
    c.set_dash(dash)
    for n, (a, b) in enumerate(rows):
        (c.line_to if n else c.move_to)(x + a * w, y + h - b * h)
    c.stroke()
    c.set_dash(())


def draw(c, i, name, k, x, y):
    c.rectangle(x + 4, y + 4, WIDE - 8, HIGH - 8)
    c.set_source_rgb(0.07, 0.08, 0.1)
    c.fill()
    words(c, x + 16, y + 26, f"{name}  ({i})", 14, 0.95)
    box = (x + 70, y + 44, WIDE - 100, HIGH - 150)
    t = k.get("turn")
    if t:
        for n, rows in enumerate(t["lines"]):
            line(c, box, rows, 0.35 + 0.05 * n, 1)
        for n, rows in enumerate(t.get("seconds", [])):
            line(c, box, rows, 0.35, 1, (3, 3))
    if k.get("second"):
        line(c, box, k["second"], 0.7, 2, (6, 4))
    line(c, box, k["line"], 1, 2.5)
    for a, b in k["points"]:
        c.arc(box[0] + a * box[2], box[1] + box[3] - b * box[3], 3.2, 0, 7)
        c.set_source_rgb(1, 0.8, 0.3)
        c.fill()
    words(c, x + 12, box[1] + 10, k["yto"], 11)
    words(c, x + 12, box[1] + box[3], k["yfrom"], 11)
    words(c, box[0], box[1] + box[3] + 15, k["xfrom"], 11)
    words(c, box[0] + box[2], box[1] + box[3] + 15, k["xto"], 11, right=True)
    words(c, box[0] + 60, box[1] + box[3] + 15, f"{k['x']} [{k['xunit']}]{' log' if k['logx'] else ''}", 11, 0.6)
    words(c, box[0] + 8, box[1] + 10, f"{k['y']} [{k['yunit']}]{' log' if k['logy'] else ''}" + (f"   {k['names'][0]} / - - {k['names'][1]}" if k.get("names") else ""), 11, 0.6)
    if t:
        words(c, x + 14, y + HIGH - 70, f"{t['name']} [{t['unit']}]: " + "  ".join(f"({v})" if n == t["start"] else v for n, v in enumerate(t["values"])), 12, 0.9)
        words(c, x + 14, y + HIGH - 50, t["what"] + ":", 12, 0.75)
        words(c, x + 14, y + HIGH - 32, "  |  ".join(t["says"]), 11, 0.75)


def main():
    out, args = sys.argv[1], sys.argv[2:]
    only = "--turn" in args
    eras = [a for p, a in zip(args, args[1:]) if p == "--era"]
    ids = [a for a in args if not a.startswith("--") and a not in eras]
    entries, _, problems = check.run([e for e, *_ in check.plan.ERAS if e not in check.plan.WAITING], quiet=True)
    for p in problems:
        print(p)
    laws = [(x["id"], x["name"]) for e, rows in entries.items() for x in rows if (e in eras or x["id"] in ids) and x["id"] in core.CURVES and (not only or x["id"] in core.TURNS)]
    if not laws:
        sys.exit("no such law with a picture")
    rows = -(-len(laws) // COLUMNS)
    s = cairo.ImageSurface(cairo.FORMAT_RGB24, WIDE * min(COLUMNS, len(laws)), HIGH * rows)
    c = cairo.Context(s)
    c.select_font_face("DejaVu Sans")
    for n, (i, name) in enumerate(laws):
        draw(c, i, name, export.curve_of(i), WIDE * (n % COLUMNS), HIGH * (n // COLUMNS))
    s.write_to_png(out)
    print(f"{len(laws)} pictures in {out}, {s.get_width()} x {s.get_height()}")


if __name__ == "__main__":
    main()
