"""Takes the measured share of helium from the abstract of Aver and others 2026 and writes cases/data/helium.json."""
import json
import pathlib
import re

import requests

URL = "https://arxiv.org/abs/2601.22238"
raw = pathlib.Path.home() / ".cache/why2-laws/raw/helium/abs.html"
if not raw.exists():
    raw.parent.mkdir(parents=True, exist_ok=True)
    raw.write_text(requests.get(URL, timeout=60).text, encoding="utf-8")
m = re.search(r"determine Y\$_\\mathrm\{p\}\$ = ([\d.]+) \$\\pm\$ ([\d.]+)", raw.read_text(encoding="utf-8"))
out = dict(items=[dict(name="helium in the first gas", truth=float(m[1]), error=float(m[2].rstrip(".")))])
(pathlib.Path(__file__).resolve().parents[1] / "data/helium.json").write_text(json.dumps(out, indent=1), encoding="utf-8")
print(out)
