"""Makes cases/data/prices.json from the World Bank's yearly Pink Sheet, sheet "Annual Prices (Real)" (2010 US dollars)."""
import json
import pathlib
import re
import xml.etree.ElementTree as ET
import zipfile

import requests

URL = "https://thedocs.worldbank.org/en/doc/74e8be41ceb20fa0da750cda2f6b9e4e-0050012026/related/CMO-Historical-Data-Annual.xlsx"
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/prices/CMO-Historical-Data-Annual.xlsx"
OUT = pathlib.Path(__file__).resolve().parents[1] / "data/prices.json"
NS = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"

if not RAW.exists():
    RAW.parent.mkdir(parents=True, exist_ok=True)
    RAW.write_bytes(requests.get(URL, headers={"User-Agent": "research-client"}, timeout=90).content)
z = zipfile.ZipFile(RAW)
strings = ["".join(t.text or "" for t in si.iter(NS + "t")) for si in ET.fromstring(z.read("xl/sharedStrings.xml"))]
rows = []
for r in ET.fromstring(z.read("xl/worksheets/sheet4.xml")).iter(NS + "row"):
    cells = {}
    for c in r:
        v = c.find(NS + "v")
        if v is not None:
            cells[re.match(r"[A-Z]+", c.get("r")).group()] = strings[int(v.text)] if c.get("t") == "s" else v.text
    rows.append(cells)
head = next(i for i, c in enumerate(rows) if c.get("B", "").startswith("Crude oil"))
goods = {}
for col, name in rows[head].items():
    name = name.replace("**", "").strip()
    if name in ("MUV Index", "Natural gas index"):           # the deflator and a sum of other lines: no goods
        continue
    line = []
    for c in rows[head + 2:]:
        if c.get("A", "").isdigit():
            try:
                line.append([int(c["A"]), float(f"{float(c[col]):.5g}")])
            except (KeyError, ValueError):                   # "…": no price that year
                pass
    goods[name] = [p for p in line if p[1] > 0]
OUT.write_text(json.dumps(goods, separators=(",", ":"), ensure_ascii=False) + "\n", encoding="utf-8")
print(len(goods), "goods")
