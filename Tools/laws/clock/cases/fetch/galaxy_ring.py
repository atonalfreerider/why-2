"""Takes h r_d, measured from galaxies and quasars alone, from the text of DESI DR2 and writes cases/data/galaxy-ring.json."""
import html
import json
import pathlib
import re

import requests

URL = "https://arxiv.org/html/2503.14738"
raw = pathlib.Path.home() / ".cache/why2-laws/raw/galaxy-ring/desi-full.html"
if not raw.exists():
    raw.parent.mkdir(parents=True, exist_ok=True)
    raw.write_text(requests.get(URL, timeout=90).text, encoding="utf-8")
text = re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", "", raw.read_text(encoding="utf-8"))))
m = re.search(r"sound horizon at the drag epoch.{0,80}?\(([\d.]+)±([\d.]+)\)", text)
out = dict(items=[dict(name="the ring in the galaxies, DESI DR2", truth=float(m[1]), error=float(m[2]))])
(pathlib.Path(__file__).resolve().parents[1] / "data/galaxy-ring.json").write_text(json.dumps(out, indent=1), encoding="utf-8")
print(out)
