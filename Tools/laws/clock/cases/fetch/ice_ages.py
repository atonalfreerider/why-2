"""The LR04 stack of oxygen-18 (Lisiecki and Raymo 2005) from 1.6 million years ago, and July insolation at 65 north (Berger and Loutre 1991)."""
import json
import pathlib

import requests

HERE = pathlib.Path(__file__).resolve().parent
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/ice-ages"
ICE = "https://lorraine-lisiecki.com/LR04stack.txt"
SUN = "https://www.ncei.noaa.gov/pub/data/paleo/climate_forcing/orbital_variations/insolation/orbit91"


def get(url, name):
    f = RAW / name
    if not f.exists():
        r = requests.get(url, timeout=120)
        r.raise_for_status()
        f.write_bytes(r.content)
    return f.read_text(encoding="latin-1").splitlines()


def numbers(line, n):
    try:
        v = [float(x) for x in line.split()]
    except ValueError:
        return None
    return v if len(v) == n else None


RAW.mkdir(parents=True, exist_ok=True)
ice = sorted([-v[0] if v[0] % 1 else -int(v[0]), v[1]] for v in (numbers(line, 3) for line in get(ICE, "LR04stack.txt")) if v and v[0] <= 1600)
sun = sorted([int(v[0]), v[5]] for v in (numbers(line, 9) for line in get(SUN, "orbit91")) if v and -2000 <= v[0] <= 0)
(HERE.parent / "data/ice-ages.json").write_text(json.dumps(dict(ice=ice, sun=sun), separators=(",", ":")))
print(len(ice), "ice points", ice[0], ice[-1], "|", len(sun), "of the Sun", sun[0], sun[-1])
