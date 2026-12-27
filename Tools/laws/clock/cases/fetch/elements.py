"""The elements: weight, density and melting point from PubChem; for gases the density of the liquid at its boiling point from Wikipedia."""
import json
import pathlib
import re

import requests

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/elements"
RAW.mkdir(parents=True, exist_ok=True)


def get(name, url):
    f = RAW / name
    if not f.exists():
        f.write_text(requests.get(url, timeout=60, headers={"User-Agent": "research-client"}).text, encoding="utf-8")
    return f.read_text(encoding="utf-8")


table = json.loads(get("pubchem.json", "https://pubchem.ncbi.nlm.nih.gov/rest/pug/periodictable/JSON"))["Table"]
rows = [dict(zip(table["Columns"]["Column"], r["Cell"])) for r in table["Row"]]
# what PubChem prints for these was never measured: astatine (too little of it), francium (the same), and predictions beyond einsteinium
UNMEASURED = {("density", 85), ("melt", 85), ("melt", 87)} | {(p, z) for p in ("density", "melt") for z in range(100, 119)}
out = []
for r in rows:
    z = int(r["AtomicNumber"])
    density = float(r["Density"]) if r["Density"] else None
    if r["StandardState"] == "Gas":
        name = r["Name"].lower()
        box = get(f"ib_{name}.txt", f"https://en.wikipedia.org/w/index.php?title=Template:Infobox_{name}&action=raw")
        density = float(re.search(r"^\|density gpcm3bp\s*=\s*([\d.]+)", box, re.M)[1])
    value = dict(weight=float(r["AtomicWeight"]), density=density, melt=float(r["MeltingPoint"]) if r["MeltingPoint"] else None)
    out.append(dict(z=z, symbol=r["Symbol"], **{p: None if (p, z) in UNMEASURED else (round(v, 5) if v else v) for p, v in value.items()}))
(pathlib.Path(__file__).resolve().parents[1] / "data/elements.json").write_text(json.dumps(dict(elements=out), separators=(",", ":")), encoding="utf-8")
print(len(out), {p: sum(e[p] is not None for e in out) for p in ("weight", "density", "melt")})
