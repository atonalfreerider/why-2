#!/usr/bin/env python3
"""Films the app silently: a list like those of look.py, with cues that happen while the film runs and captions beside it.

    python3 Tools/look/film.py Tools/look/films/mind-river.txt [--out DIR]      one film (or several, at the same time) into DIR/NAME.mp4

A film is one group of lines (see look.py and Docs/FRONTIER.md, "Testing"). Only its lines with "film=" are seen, one after the other;
the lines before them set the stage. "cue=2.5:mode=next" does a thing at that second of its line. A line "#| 0 4.5 One person's day"
is a caption: from, to (seconds of the whole film), words; "\\N" breaks the line. No voice, no music: nothing is recorded that the owner has not asked for.
"""
import argparse
import glob
import os
import re
import shutil
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
RATE = 30
STRIP = 0.11          # captions stand in a strip of their own under the picture, so they never lie on the app's words


def captions(rows, wide, high, path):
    stamp = lambda s: f"{int(s // 3600)}:{int(s // 60 % 60):02d}:{s % 60:05.2f}"
    size = round(min(wide, high) * 0.034)
    head = f"""[Script Info]
ScriptType: v4.00+
PlayResX: {wide}
PlayResY: {high}
WrapStyle: 0

[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: words,Liberation Sans,{size},&H00F2F2F2,&H00F2F2F2,&HA0000000,&H00000000,0,0,0,0,100,100,0.3,0,1,{max(2, size // 11)},0,2,{wide // 10},{wide // 10},{round(high * 0.012)},1

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
"""
    with open(path, "w", encoding="utf-8") as out:
        out.write(head + "".join(f"Dialogue: 0,{stamp(a)},{stamp(b)},words,,0,0,0,,{{\\fad(350,350)}}{w}\n" for a, b, w in rows))


def main():
    p = argparse.ArgumentParser()
    p.add_argument("lists", nargs="+")
    p.add_argument("--out", default=os.path.join(ROOT, "Captures", "films"))
    p.add_argument("--player", help="another build than Builds/Look")
    p.add_argument("--scene", default="why", help="scene to film: why (default) or economy")
    p.add_argument("--keep", action="store_true", help="keep the single frames")
    a = p.parse_args()
    out = os.path.abspath(a.out)
    os.makedirs(out, exist_ok=True)
    films, groups = [], []
    for path in a.lists:
        name = os.path.splitext(os.path.basename(path))[0]
        lines = [l.rstrip() for l in open(path, encoding="utf-8") if l.strip()]
        said = [re.match(r"#\|\s*([\d.]+)\s+([\d.]+)\s+(.*)", l) for l in lines]
        said = [(float(m[1]), float(m[2]), m[3]) for m in said if m]
        lines = [l for l in lines if not l.startswith("#")]
        size = lines[0][1:] if lines[0].startswith("@") else "1600x900"
        shown, k = [], 0
        for i, l in enumerate(lines):
            m = re.search(r"film=([\d.]+)\b", l)
            if m:                                                                      # here film=SECONDS
                own = f"{name}-{k}"
                k += 1
                n = round(float(m[1]) * RATE)
                rest = l.split(maxsplit=1)[1].replace(m[0], f"film={n},{1 / RATE:.6f},{2 * RATE}")
                lines[i] = f"{own} {rest} cost=0"
                shown.append((own, n))
        films.append((name, tuple(int(x) for x in size.split("x")), shown, said))
        groups.append("\n".join(lines if lines[0].startswith("@") else ["@" + size] + lines))
    frames = os.path.join(out, "frames")
    listed = os.path.join(out, "films.list")
    open(listed, "w", encoding="utf-8").write("\n\n".join(groups) + "\n")
    command = [sys.executable, os.path.join(HERE, "look.py"), "shots", listed, "--scene", a.scene, "--out", frames, "--limit", "900", "--wide", "0"]
    subprocess.call(command + (["--player", a.player] if a.player else []))
    for name, (wide, high), shown, said in films:
        order = [f for own, n in shown for f in sorted(glob.glob(os.path.join(frames, f"fr-{own}-*.png")), key=lambda f: int(f[:-4].rsplit("-", 1)[1]))]
        if len(order) != sum(n for _, n in shown):
            print(f"{name}: {len(order)} frames of {sum(n for _, n in shown)}")
        if not order:
            continue
        row = os.path.join(out, name + ".frames")
        open(row, "w").write("".join(f"file '{f}'\nduration {1 / RATE:.6f}\n" for f in order))
        words = os.path.join(out, name + ".ass")
        strip = round(high * STRIP / 2) * 2 if said else 0
        captions(said, wide, high + strip, words)
        end = len(order) / RATE
        subprocess.check_call(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", row, "-vf", f"pad={wide}:{high + strip}:0:0:black,ass={words},fade=in:0:12,fade=out:st={end - 0.6:.2f}:d=0.6,format=yuv420p",
                               "-r", str(RATE), "-c:v", "libx264", "-preset", "medium", "-crf", "19", "-movflags", "+faststart", "-an", os.path.join(out, name + ".mp4")])
        os.remove(row)
        print(f"{name}.mp4: {end:.1f} s, {os.path.getsize(os.path.join(out, name + '.mp4')) / 1e6:.1f} MB")
    os.remove(listed)
    if not a.keep:
        shutil.rmtree(frames, ignore_errors=True)


if __name__ == "__main__":
    main()
