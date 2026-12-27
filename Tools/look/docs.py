"""The pictures in the pages (README.md and Docs), taken anew from a build: 1600 by 900, in Docs/images.

    python3 Tools/look/docs.py --player Builds/Look/why.x86_64             every one
    python3 Tools/look/docs.py --player ... --only stays,clocks            these alone
    python3 Tools/look/docs.py --player ... --try DIR                      into DIR, to look at them first

The lists are lists/docs.txt and lists/docs-life.txt (the scene "Your life", with the made-up person: a run that takes pictures never
opens anybody's own file). "vertical" is laid together from three upright pictures; the economy's come from its own scene, one for
each view named below.
"""
import argparse
import concurrent.futures
import pathlib
import subprocess
import sys
import tempfile

from PIL import Image

import look
from tiles import HERE, shoot

IMAGES = HERE.parents[1] / "Docs/images"
SIZE = (1600, 900)
ECONOMY = ("mobility", "you", "strategy", "money")


def economy(player, out):
    out.mkdir(parents=True)
    subprocess.run([str(player), "-logFile", str(out / "player.log"), "-screen-width", str(SIZE[0]), "-screen-height", str(SIZE[1]), "-screen-fullscreen", "0", "-smoketest",
                    "-screenshots", str(out), "-smokescene", "economy", "-smokenotour", "-smokeonly", ",".join(ECONOMY)],
                   env=look.display(), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=300, check=False)
    return {"economy-" + v: out / f"economy-view-{v}.png" for v in ECONOMY if (out / f"economy-view-{v}.png").exists()}


def main():
    ask = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ask.add_argument("--player", required=True)
    ask.add_argument("--only", default="", help="names with commas between them")
    ask.add_argument("--try", dest="there", default="", help="a folder to put them in instead")
    args = ask.parse_args()
    only = set(filter(None, args.only.split(",")))
    player = pathlib.Path(args.player).resolve()
    to = pathlib.Path(args.there) if args.there else IMAGES
    to.mkdir(parents=True, exist_ok=True)
    listed = {l.split()[0] for l in (HERE / "lists/docs.txt").read_text().splitlines() if l.strip() and l[0] not in "@#z"}
    asked = {("vertical" if n.startswith("vertical-") else n) for n in listed} | {"ways"} | {"economy-" + v for v in ECONOMY}
    with tempfile.TemporaryDirectory(prefix="docs-", dir=pathlib.Path.home() / ".cache") as tmp:
        tmp, runs = pathlib.Path(tmp), []
        look.display()  # one screen for all of them
        if not only or only - {"ways"} - {"economy-" + v for v in ECONOMY}:
            runs.append(lambda: shoot("docs.txt", player, tmp / "why"))
        if not only or "ways" in only:
            runs.append(lambda: shoot("docs-life.txt", player, tmp / "life", "--scene", "personal"))
        if not only or any(n.startswith("economy-") for n in only):
            runs.append(lambda: economy(player, tmp / "economy"))
        shots = {}
        with concurrent.futures.ThreadPoolExecutor() as pool:
            for taken in pool.map(lambda run: run(), runs):
                shots.update(taken)
        pictures = {n: Image.open(p).convert("RGB") for n, p in shots.items() if n[0] != "z"}
        three = [pictures.pop(f"vertical-{k}", None) for k in (1, 2, 3)]
        if all(three):
            wide = SIZE[1] * three[0].width // three[0].height
            joined = Image.new("RGB", (3 * wide + 2 * 12, SIZE[1]), (13, 13, 16))
            for k, one in enumerate(three):
                joined.paste(one.resize((wide, SIZE[1]), Image.LANCZOS), (k * (wide + 12), 0))
            pictures["vertical"] = joined
        made = []
        for name, picture in sorted(pictures.items()):
            if only and name not in only:
                continue
            if picture.height != SIZE[1]:
                picture = picture.resize((picture.width * SIZE[1] // picture.height, SIZE[1]), Image.LANCZOS)
            picture.save(to / (name + ".jpg"), quality=88, optimize=True)
            made.append(name)
    print(len(made), "pictures in", to, ":", ", ".join(made))
    missing = sorted((only or asked) - set(made))
    if missing:
        print("NOT TAKEN:", ", ".join(missing))
        sys.exit(1)


if __name__ == "__main__":
    main()
