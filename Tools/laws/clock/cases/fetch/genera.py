"""Makes cases/data/genera.json from the Paleobiology Database (CC BY 4.0).

Raw files in ~/.cache/why2-laws/raw/genera/, for G in Brachiopoda, Bivalvia, Ammonoidea, Trilobita:
    https://paleobiodb.org/data1.2/occs/list.csv?base_name=G&show=class          -> occs_G.csv
    https://paleobiodb.org/data1.2/taxa/list.csv?base_name=G&rank=genus&show=app -> taxa_G.csv    (only is_extant is used)
A find is dated to the middle of its interval; finds dated no closer than 20 million years are left out. A genus begins with the older end of its
oldest find and ends with the younger end of its youngest one; a genus that lives today has no end. 1,500 are drawn from those begun by -30.
The database marks some genera as living that died out long ago (Baculites, Ludwigia, Rostricellula, Hercotrema and others). The mark is believed only for
brachiopods and bivalves, no ammonoid or trilobite being alive, and only if the genus was found within the last 150 million years.
"""
import collections
import csv
import json
import pathlib
import random

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/genera"
OUT = pathlib.Path(__file__).resolve().parents[1] / "data" / "genera.json"
GROUPS = ["Brachiopoda", "Bivalvia", "Ammonoidea", "Trilobita"]
LIVING = {"Brachiopoda", "Bivalvia"}


def main():
    seen, extant, left = {}, set(), 0
    for g in GROUPS:
        for r in csv.DictReader(open(RAW / f"taxa_{g}.csv")):
            if r["is_extant"] == "extant":
                extant.add((g, r["taxon_name"]))
        for r in csv.DictReader(open(RAW / f"occs_{g}.csv")):
            name = r["genus"].split(" (")[0]
            if not name or name.startswith("NO_"):
                continue
            old, young = float(r["max_ma"]), float(r["min_ma"])
            if old - young > 20:
                left += 1
                continue
            u = seen.setdefault((g, name), [old, young, collections.Counter()])
            u[0], u[1] = max(u[0], old), min(u[1], young)
            u[2][round(-(old + young) / 2, 1)] += 1
    extant = {k for k in extant if k in seen and k[0] in LIVING and seen[k][1] <= 150}
    pool = sorted(k for k, u in seen.items() if -u[0] <= -30)
    drawn = sorted(random.Random(2712).sample(pool, min(1500, len(pool))))
    units = [dict(id=f"{g}:{n}", start=round(-seen[g, n][0], 2), end=None if (g, n) in extant else round(-seen[g, n][1], 2),
                  finds=sorted(seen[g, n][2].items())) for g, n in drawn]
    OUT.write_text(json.dumps(dict(last_look=0, units=units), separators=(",", ":")))
    print(len(seen), "genera;", len(pool), "begun by -30;", len(units), "drawn;", left, "finds too coarsely dated;",
          collections.Counter(u["id"].split(":")[0] for u in units), sum(u["end"] is None for u in units), "live today")


if __name__ == "__main__":
    main()
