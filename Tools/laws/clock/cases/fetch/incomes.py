"""Maddison Project Database 2023 (CC BY 4.0), sheet "Full data": output for each head by country and year, into cases/data/incomes.json."""
import json
import pathlib
import re
import zipfile
from xml.etree import ElementTree

import requests

URL = "https://dataverse.nl/api/access/datafile/421302"
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/incomes/mpd2023_web.xlsx"
OUT = pathlib.Path(__file__).resolve().parent.parent / "data/incomes.json"
N = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"


def rows(path, sheet):
    z = zipfile.ZipFile(path)
    strings = ["".join(t.text or "" for t in si.iter(N + "t")) for si in ElementTree.fromstring(z.read("xl/sharedStrings.xml"))]
    for _, e in ElementTree.iterparse(z.open(f"xl/worksheets/sheet{sheet}.xml")):
        if e.tag == N + "row":
            row = {}
            for c in e.findall(N + "c"):
                v = c.find(N + "v")
                if v is not None:
                    row[re.match("[A-Z]+", c.get("r")).group()] = strings[int(v.text)] if c.get("t") == "s" else v.text
            yield row
            e.clear()


if __name__ == "__main__":
    if not RAW.exists():
        RAW.parent.mkdir(parents=True, exist_ok=True)
        RAW.write_bytes(requests.get(URL, timeout=200).content)
    it = rows(RAW, 5)
    assert list(next(it).values())[:5] == ["countrycode", "country", "region", "year", "gdppc"]
    series = {}
    for r in it:
        if r.get("E"):
            series.setdefault(r["A"], []).append([int(r["D"]), round(float(r["E"]), 1)])
    for v in series.values():
        v.sort()
    OUT.write_text(json.dumps(series, separators=(",", ":")), encoding="utf-8")
    print(len(series), "countries,", sum(map(len, series.values())), "points")
