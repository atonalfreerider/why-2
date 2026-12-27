"""Makes cases/data/thinking.json: release date and 50% time horizon (minutes) of every model in METR's table, version 1.1."""
import json
import pathlib
import re

import requests

URL = "https://metr.org/assets/benchmark_results_1_1.yaml"
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/thinking/th11.yaml"
OUT = pathlib.Path(__file__).resolve().parents[1] / "data/thinking.json"

if not RAW.exists():
    RAW.parent.mkdir(parents=True, exist_ok=True)
    RAW.write_bytes(requests.get(URL, headers={"User-Agent": "research-client"}, timeout=90).content)
text = RAW.read_text(encoding="utf-8")
rows = []
for m in re.finditer(r"\n  (\S+):\n(.*?)(?=\n  \S+:\n|\Z)", text[text.index("\nresults:"):], re.S):
    body = m.group(2)
    horizon = re.search(r"p50_horizon_length:.*?estimate: ([\d.]+)", body, re.S)
    date = re.search(r"release_date: ['\"]?(\d{4}-\d\d-\d\d)", body)
    if not horizon or not date:
        raise SystemExit(f"{m.group(1)}: no date or horizon")
    rows.append([date.group(1), m.group(1), round(float(horizon.group(1)), 3)])
OUT.write_text(json.dumps(sorted(rows), separators=(",", ":")) + "\n", encoding="utf-8")
print(len(rows), "models")
