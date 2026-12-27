"""Bennu and older meteorites: D half of each amino acid (nmol/g, total) and glycine, from Glavin and others 2025, Extended Data Table 3.

The table is a picture, so it cannot be read by a program: the numbers below were copied by eye from the page image (the script fetches that image
beside the extract, so that anybody can compare). None: below the limit, not determined or not reported.
"""
import json
import pathlib

import requests

URL = "https://cdn.ncbi.nlm.nih.gov/pmc/blobs/b784/11842271/271db2fb0a7f/41550_2024_2472_Tab3_ESM.webp"
STONES = ["Bennu", "Murchison", "Tarda", "Orgueil"]
GLY = [44.0, 80.0, 11.2, 11.5]
D = {"Ala": [4.0, 8.5, 0.93, 0.90], "Asp": [1.35, 2.4, 0.42, 0.41], "Glu": [0.79, 3.5, 0.79, 0.32], "Ser": [0.18, 0.54, 0.21, None],
     "Val": [0.16, 1.64, 0.05, 0.19], "Leu": [0.09, 0.9, None, None], "Ile": [0.069, 0.4, None, None]}

raw = pathlib.Path.home() / ".cache/why2-laws/raw/amino"
raw.mkdir(parents=True, exist_ok=True)
if not (raw / "tab3.webp").exists():
    (raw / "tab3.webp").write_bytes(requests.get(URL, timeout=60).content)
out = pathlib.Path(__file__).resolve().parent.parent / "data" / "amino.json"
out.write_text(json.dumps(dict(unit="nmol per gram, total extract", stones=STONES, glycine=GLY, d_half=D)) + "\n")
