"""The reindeer of St Paul, Scheffer, The rise and fall of a reindeer herd, Scientific Monthly 73 (1951), table 1, page 357 (leaf 23 of the scan).

The column "Total" (killed for food and spared), which the paper's figure 1 draws; copied by eye from the page image. Nothing is printed for 1942 to
1945 but a kill of 56 in 1945, which is no count of the herd and is left out.
"""
import json
import pathlib

import requests

URL = "https://archive.org/download/sim_scientific-monthly_1951-12_73_6/sim_scientific-monthly_1951-12_73_6.pdf"
TO_1941 = [25, 40, 52, 75, 92, 111, 144, 157, 178, 214, 284, 228, 164, 213, 250, 260, 259, 337, 349, 421, 472, 532, 684, 834, 1185, 1425, 1753,
           2046, 1905, 1227, 1176]
FROM_1946 = [240, 250, 120, 60, 8]

raw = pathlib.Path.home() / ".cache/why2-laws/raw/reindeer"
raw.mkdir(parents=True, exist_ok=True)
if not (raw / "sm.pdf").exists():
    (raw / "sm.pdf").write_bytes(requests.get(URL, timeout=600).content)
out = pathlib.Path(__file__).resolve().parent.parent / "data" / "reindeer.json"
out.write_text(json.dumps(dict(main=list(enumerate(TO_1941, 1911)) + list(enumerate(FROM_1946, 1946)))) + "\n")
