"""Lynx skins of the Mackenzie River, 1821 to 1934 (Elton and Nicholson 1942), as the data set `lynx` of R, in the copy of Rdatasets.

Compared year by year with the paper itself (Journal of Animal Ecology 11, table 4, pages 228 and 229, leaves 70 and 71 of
https://archive.org/details/journal-of-animal-ecology_1942-11_11_2): 113 of 114 years agree. For 1867 the R copy has two figures turned round (4254);
the paper prints 4,245, and the total of its row (49,508) agrees with that.
"""
import csv
import io
import json
import pathlib

import requests

URL = "https://vincentarelbundock.github.io/Rdatasets/csv/datasets/lynx.csv"
PRINTED = {1867: 4245}                                # as in the paper

raw = pathlib.Path.home() / ".cache/why2-laws/raw/lynx"
raw.mkdir(parents=True, exist_ok=True)
if not (raw / "lynx.csv").exists():
    (raw / "lynx.csv").write_bytes(requests.get(URL, timeout=60).content)
rows = csv.DictReader(io.StringIO((raw / "lynx.csv").read_text()))
out = pathlib.Path(__file__).resolve().parent.parent / "data" / "lynx.json"
main = [[int(float(r["time"])), int(r["value"])] for r in rows]
out.write_text(json.dumps(dict(main=[[t, PRINTED.get(t, x)] for t, x in main])) + "\n")
