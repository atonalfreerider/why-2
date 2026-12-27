"""Carlson's yeast as printed by Pearl, The biology of population growth (1925), Appendix table 4 (page 217, leaf 235 of the scan).

The scan's text layer garbles some figures, so they were copied by eye from the page image. Pearl heads the column "days"; Carlson counted hours.
Compared with Carlson's own table VIII (Biochemische Zeitschrift 57, 1913, page 326, leaf 337 of the scan named in yeast.py): the same 19 figures. He
read them off a curve evened out over three like runs (pages 322 and 325).
"""
import json
import pathlib

import requests

URL = "https://archive.org/download/biologyofpopulat0000raym/biologyofpopulat0000raym.pdf"
YEAST = [9.6, 18.3, 29.0, 47.2, 71.1, 119.1, 174.6, 257.3, 350.7, 441.0, 513.3, 559.7, 594.8, 629.4, 640.8, 651.1, 655.9, 659.6, 661.8]

raw = pathlib.Path.home() / ".cache/why2-laws/raw/yeast"
raw.mkdir(parents=True, exist_ok=True)
if not (raw / "pearl.pdf").exists():
    (raw / "pearl.pdf").write_bytes(requests.get(URL, timeout=600).content)
out = pathlib.Path(__file__).resolve().parent.parent / "data" / "yeast.json"
out.write_text(json.dumps(dict(main=list(enumerate(YEAST)))) + "\n")
