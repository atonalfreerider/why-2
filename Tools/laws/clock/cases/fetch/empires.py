"""The 168 empires of Gokmen, Vermeulen and Vezina (Imperial Roots of Global Trade): name, first and last year. CC BY-SA 4.0.

One empire ends before it begins in the file: the Qin Dynasty, 221 to 206. Its minus signs were lost; the rows of the same file for its countries say
-221 to -206. Such an empire gets the first and last year of its country rows.
"""
import csv
import io
import zipfile
import json
import pathlib
import urllib.request

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/empires"
OUT = pathlib.Path(pathlib.Path(__file__).resolve().parents[1] / "data/empires.json")


def get(name, url):
    """The file as it came, fetched once."""
    RAW.mkdir(parents=True, exist_ok=True)
    if not (RAW / name).exists():
        with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "generic-client"}), timeout=120) as r:
            (RAW / name).write_bytes(r.read())
    return RAW / name


z = zipfile.ZipFile(get("empires.zip", "https://www.wnvermeulen.com/empires/download.php?file=dwn-data"))
spans = {}
for r in csv.DictReader(io.StringIO(z.read("emp_cntry_20200107.csv").decode("utf-8"))):
    spans.setdefault((int(r["empire_start"]), int(r["empire_end"]), r["empire"]), []).append((int(r["begin"]), int(r["end"])))
empires = sorted((a, b, n) if a < b else (min(p for p, _ in v), max(q for _, q in v), n) for (a, b, n), v in spans.items())
print(len(empires), "empires, mended:", [n.strip() for a, b, n in spans if a >= b])
assert all(a < b for a, b, _ in empires)
OUT.parent.mkdir(exist_ok=True)
OUT.write_text(json.dumps([[n, a, b] for a, b, n in empires], ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
