"""Sea level at the tide gauges of PSMSL (yearly RLR file). Also holds what air.py, rivers.py and ice.py share with it (order R21, part 2).

    python3 Tools/laws/clock/lines/sea.py

Raw files: ~/.cache/why2-laws/raw/lines-<group>/. Written: ~/.cache/why2-laws/lines/<group>.json.
"""
import json
import pathlib
import random
import time
import zipfile

import requests

CACHE = pathlib.Path.home() / ".cache" / "why2-laws"
AGENT = {"User-Agent": "research-client"}
SHORTEST = 50
URL = "https://psmsl.org/data/obtaining/rlr.annual.data/rlr_annual.zip"
# not measured on their own: what the archive's notes (docu/<number>.txt) or its numbers show
LEFT_OUT = {196: "Sydney Fort Denison 2 (the gauge of number 65 once more, read every hour instead of at high and low water)",
            267: "Newcastle III (by the archive's note predicted data stand where readings are missing)",
            687: "Murmansk II (the record of number 684 less a constant: 18 mm until 1985, 26 mm until 2009)"}
CHANGES = [
    dict(what="Three records that fit are left out: Sydney Fort Denison 2, Newcastle III and Murmansk II.",
         why="The order leaves out lines that are worked out from others or filled in by a model. The first is the gauge of another record read a second way, "
             "the second holds predicted data where readings are missing, the third is another record less a constant.", seen_score=False),
    dict(what="Years that PSMSL flags for caution, and yearly means that hold interpolated months, are kept.",
         why="The plan takes the yearly means as PSMSL gives them; it says nothing of flags.", seen_score=False),
]


def raw(group, name, url):
    """The file as it came, fetched once."""
    path = CACHE / "raw" / f"lines-{group}" / name
    if not path.exists():
        path.parent.mkdir(parents=True, exist_ok=True)
        for attempt in range(5):                       # the river service now and then drops a connection
            try:
                r = requests.get(url, headers=AGENT, timeout=600)
                r.raise_for_status()
                break
            except requests.RequestException:
                if attempt == 4:
                    raise
                time.sleep(20 * (attempt + 1))
        path.write_bytes(r.content)
    return path


def stretch(values, shortest):
    """values: {year: x}. The longest stretch without a gap; if that is under `shortest`, the longest one with gaps of at most two years in a row
    and at most a twentieth in all, filled with the straight line between the neighbours. Returns (points, years filled) or None. Of equals, the later."""
    years = sorted(values)
    best, start = (0, 0, 0), 0
    for i, t in enumerate(years):
        if i and t - years[i - 1] > 1:
            start = i
        if t - years[start] + 1 >= best[0]:
            best = (t - years[start] + 1, start, i)
    if best[0] < shortest:
        for i in range(len(years)):
            for j in range(i + 1, len(years)):
                if years[j] - years[j - 1] > 3:
                    break
                n = years[j] - years[i] + 1
                if 20 * (n - (j - i + 1)) <= n and (n > best[0] or (n == best[0] and years[j] > years[best[2]])):
                    best = (n, i, j)
    n, i, j = best
    if n < shortest:
        return None
    points, filled = [[years[i], values[years[i]]]], 0
    for a, b in zip(years[i:j], years[i + 1:j + 1]):
        for t in range(a + 1, b):
            points.append([t, values[a] + (values[b] - values[a]) * (t - a) / (b - a)])
            filled += 1
        points.append([b, values[b]])
    return points, filled


def mostly_still(points):
    """The same number for years on end: more than a third of all steps are nought."""
    still = sum(abs(b[1] - a[1]) < 1e-9 for a, b in zip(points, points[1:]))
    return 3 * still > len(points) - 1


def finish(group, kind, source, url, licence, drawn, lines, shortest, decimals, before=None, total=None):
    """lines: {name: {year: x}}. Cuts, fills, leaves out, draws and writes. `total` turns yearly changes into the line that is written."""
    out, filled_in, short, still = {}, {}, 0, 0
    for name in sorted(lines):
        got = stretch(lines[name], shortest)
        if got is None:
            short += 1
            continue
        points, filled = got
        if total:
            points = total(points)
        points = [[t, round(x, decimals)] for t, x in points]
        if mostly_still(points):
            still += 1
            continue
        out[name], filled_in[name] = points, filled
    fit = len(out)
    if fit >= 2000:
        out = {k: out[k] for k in sorted(random.Random(2712).sample(sorted(out), 800))}
        drawn += f" {fit} fit; 800 of them are drawn with random.Random(2712)."
    drawn += (f" Left out: {short} shorter than {shortest} years, {still} with more than a third of all steps nought."
              f" Gaps filled in {sum(filled_in[k] > 0 for k in out)} of {len(out)} lines ({sum(filled_in[k] for k in out)} years).")
    path = CACHE / "lines" / f"{group}.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(dict(group=group, kind=kind, source=source, url=url, licence=licence, read="2026-12-27", drawn=drawn, series=out)),
                    encoding="utf-8")
    n = sorted(len(v) for v in out.values())
    print(f"{group}: {len(lines)} candidates, {fit} fit, {len(out)} written, median length {n[len(n) // 2]}, {n[0]} to {n[-1]}; {before or ''}\n{drawn}")


def fetch():
    z = zipfile.ZipFile(raw("sea", "rlr_annual.zip", URL))
    names = {}
    for line in z.read("rlr_annual/filelist.txt").decode("latin1").splitlines():
        p = [s.strip() for s in line.split(";")]
        if len(p) > 3:
            names[int(p[0])] = p[3]
    lines, caution = {}, 0
    for number, name in names.items():
        values = {}
        for line in z.read(f"rlr_annual/data/{number}.rlrdata").decode("latin1").splitlines():
            year, height, _, flag = [s.strip() for s in line.split(";")]
            if int(height) != -99999:
                values[int(year)] = float(height)
                caution += flag.zfill(3)[-1] == "1"
        if values and number not in LEFT_OUT:
            lines[f"{number} {name}"] = values
    finish("sea", "level", "PSMSL, Tide Gauge Data, yearly RLR file, millimetres above the local reference", URL,
           "no licence stated; open to all without a login, PSMSL asks to be cited (Holgate et al. 2013; PSMSL 2026)",
           "All RLR stations; yearly means as PSMSL gives them (none if over two months are missing); the longest stretch of each. "
           f"Left out by name: {'; '.join(LEFT_OUT.values())}.",
           lines, SHORTEST, 1, before=f"{caution} station years carry the flag for caution and are kept")


if __name__ == "__main__":
    fetch()
