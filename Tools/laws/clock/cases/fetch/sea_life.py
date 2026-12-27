"""Reads Sepkoski's genera from the R package `sepkoski` (CRAN, no R needed) and writes cases/data/sea-life.json: genera alive in each stage.

Raw file: ~/.cache/why2-laws/raw/sea-life/s.tar.gz from https://cran.r-project.org/src/contrib/sepkoski_0.0.1.tar.gz (GPL-3 or later).
Counted here: for each stage of the package's stage table, the genera whose range (max_ma to min_ma) reaches into the stage, set at the stage's middle.
Seven old ages stand upside down in the package's interval_table (the stage called oldest is the younger one: Wolfcampian, Stephanian, Ludlow, Wenlock,
Llanvirn, Toyonian, Botomian). A genus known from one of them alone has a range without length there and would be counted nowhere. They are turned round.
The fault has been reported to the package (https://github.com/palaeoverse/sepkoski/issues/4, open on 27 December 2026) and is still in version 0.0.1.
The package's own column total_counts also counts a genus in the stage that begins where it ended, and takes those ages as they stand: not used.
"""
import bz2
import gzip
import json
import lzma
import pathlib
import struct
import tarfile

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/sea-life/s.tar.gz"
OUT = pathlib.Path(__file__).resolve().parents[1] / "data" / "sea-life.json"


def read_rda(blob):
    """A small reader of R's saved objects (XDR, version 2 or 3): lists, vectors, strings and attributes, enough for data frames."""
    blob = {b"\x1f\x8b": gzip.decompress, b"BZ": bz2.decompress, b"\xfd7": lzma.decompress}.get(blob[:2], bytes)(blob)
    at, refs = 7, []                                   # after "RDX3\nX\n"

    def take(n):
        nonlocal at
        at += n
        return blob[at - n:at]

    def num():
        return struct.unpack(">i", take(4))[0]
    version = num()
    num(), num()
    if version >= 3:
        take(num())

    def item():
        flags = num()
        kind, has_attr, has_tag = flags & 255, flags & 0x200, flags & 0x400
        if kind in (254, 242, 253, 251, 252):
            return None
        if kind == 255:
            return refs[(flags >> 8 or num()) - 1]
        if kind == 1:
            name = item()
            refs.append(name)
            return name
        if kind == 9:
            n = num()
            return None if n < 0 else take(n).decode("utf-8", "replace")
        if kind == 238:                                # compact forms (ALTREP)
            info, state, attr = item(), item(), item()
            name = info[0][1]
            if name.startswith("compact"):
                n, start, step = (int(v) for v in state)
                return [start + i * step for i in range(n)]
            if name.startswith("wrap"):
                return state[0]
            raise SystemExit("unknown compact form " + name)
        if kind == 2:
            pairs = []
            while True:
                attr = item() if has_attr else None
                tag = item() if has_tag else None
                pairs.append((tag, item()))
                flags = num()
                kind, has_attr, has_tag = flags & 255, flags & 0x200, flags & 0x400
                if kind != 2:
                    return pairs
        n = num()
        if kind in (10, 13):
            out = [None if v == -2**31 else v for v in struct.unpack(f">{n}i", take(4 * n))]
        elif kind == 14:
            out = list(struct.unpack(f">{n}d", take(8 * n)))
        elif kind in (16, 19):
            out = [item() for _ in range(n)]
        else:
            raise SystemExit(f"unknown kind {kind}")
        if has_attr:
            a = dict(item())
            if "names" in a and kind == 19:
                out = dict(zip(a["names"], out))
            elif "levels" in a:
                out = [None if v is None else a["levels"][v - 1] for v in out]
        return out
    return dict(item())


def main():
    with tarfile.open(RAW) as tar:
        part = {n: read_rda(tar.extractfile(f"sepkoski/{n}.rda").read()) for n in ("R/sysdata", "data/sepkoski", "data/sepkoski_raw", "data/interval_table")}
    stages, table = part["R/sysdata"]["stages"], part["data/interval_table"]["interval_table"]
    genera, raw = part["data/sepkoski"]["sepkoski"], part["data/sepkoski_raw"]["sepkoski_raw"]              # the same genera, row by row
    old, young = dict(zip(stages["name"], stages["max_ma"])), dict(zip(stages["name"], stages["min_ma"]))
    turned = {c: (old[b], young[a]) for c, a, b in zip(table["code"], table["interval_max"], table["interval_min"]) if old.get(a, 0) < old.get(b, 0)}
    ranges = [(turned[f][0] if f in turned else a, turned[g][1] if g in turned else b)
              for f, g, a, b in zip(raw["FOS"], raw["LOS"], genera["max_ma"], genera["min_ma"])]
    print(len(ranges), "genera; upside down:", sorted(turned), "in", sum(f in turned or g in turned for f, g in zip(raw["FOS"], raw["LOS"])), "genera;",
          sum(a == b for a, b in zip(genera["max_ma"], genera["min_ma"])), "had no length;", sum(a <= b for a, b in ranges), "have none now")
    rows = sorted((-round(mid, 4), sum(a > lo and b < hi for a, b in ranges)) for hi, mid, lo in zip(stages["max_ma"], stages["mid_ma"], stages["min_ma"]))
    OUT.write_text(json.dumps(dict(main=rows), separators=(",", ":")))
    print(len(rows), "stages", rows[:5], rows[-5:])


if __name__ == "__main__":
    main()
