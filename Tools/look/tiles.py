"""The small pictures on the sheet of all ways to see (key C), taken anew from a build: 512 by 288, in Assets/Resources/UI/views.

    python3 Tools/look/tiles.py --player Builds/Look/why.x86_64             every one
    python3 Tools/look/tiles.py --player ... --only stays,clocks            these alone
    python3 Tools/look/tiles.py --player ... --try DIR                      into DIR, to look at them first

The lists are lists/tiles.txt, lists/tiles-economy.txt for the first drawing and lists/tiles-life.txt for the scene "Your life": that
one shows the made-up person, since a run that takes pictures never opens anybody's own file. A new picture needs a new build before
it is seen.
"""
import argparse
import concurrent.futures
import pathlib
import subprocess
import sys
import tempfile

from PIL import Image

HERE = pathlib.Path(__file__).resolve().parent
VIEWS = HERE.parents[1] / "Assets/Resources/UI/views"
SIZE = (512, 288)


def shoot(name, player, out, *more):
    # one picture that fails must not cost the others: what is missing is said at the end
    subprocess.run([sys.executable, str(HERE / "look.py"), "shots", str(HERE / "lists" / name), "--out", str(out), "--player", str(player), *more], check=False)
    return {p.stem[3:]: p for p in out.glob("fr-*.png")}


def main():
    ask = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ask.add_argument("--player", required=True)
    ask.add_argument("--only", default="", help="names with commas between them")
    ask.add_argument("--try", dest="there", default="", help="a folder to put them in instead")
    args = ask.parse_args()
    only = set(filter(None, args.only.split(",")))
    to = pathlib.Path(args.there) if args.there else VIEWS
    to.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="tiles-", dir=pathlib.Path.home() / ".cache") as tmp:
        tmp = pathlib.Path(tmp)
        shots, runs = {}, []
        if not only or only - {"life-story", "economy"}:
            runs.append(("tiles.txt", args.player, tmp / "why"))
        if not only or "economy" in only:
            runs.append(("tiles-economy.txt", args.player, tmp / "economy", "--scene", "economy"))
        if not only or "life-story" in only:
            runs.append(("tiles-life.txt", args.player, tmp / "life", "--scene", "personal"))
        with concurrent.futures.ThreadPoolExecutor() as pool:  # both lists at the same time
            for taken in pool.map(lambda r: shoot(*r), runs):
                shots.update(taken)
        pictures = {n: Image.open(p).convert("RGB") for n, p in shots.items() if n[0] != "z"}
        made = []
        for name, picture in sorted(pictures.items()):
            if only and name not in only:
                continue
            picture.resize(SIZE, Image.LANCZOS).save(to / (name + ".jpg"), quality=90, optimize=True)
            made.append(name)
    print(len(made), "pictures in", to, ":", ", ".join(made))
    asked = {l.split()[0] for f in ("tiles.txt", "tiles-economy.txt", "tiles-life.txt") for l in (HERE / "lists" / f).read_text().splitlines() if l.strip() and l[0] not in "@#z"}
    missing = sorted((only or asked) - set(made))
    if missing:
        print("NOT TAKEN:", ", ".join(missing))
        sys.exit(1)


if __name__ == "__main__":
    main()
