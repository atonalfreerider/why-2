"""Extended Data Table 1 of Riechers and others 2022 (measured warmth of the sky at z) -> cases/data/sky-warmth.json.

One value for each cloud of gas: the last corrected reading of its CO, or of its C if there is no CO. Where that last reading is only an upper limit
the cloud is left out, also if the table gives an older value (PKS1232+0815: 10 K in 2000, "below 9.4 K" in 2020). Left out too: the range for HFLS3,
the value of today, and the second Planck stack (481 clusters chosen by their X-rays, but read from the same maps of the sky as the first)."""
import json
import pathlib
import re
import subprocess

import requests

URL = "https://arxiv.org/pdf/2202.00693"
raw = pathlib.Path.home() / ".cache/why2-laws/raw/sky-warmth/riechers.pdf"
if not raw.exists():
    raw.parent.mkdir(parents=True, exist_ok=True)
    raw.write_bytes(requests.get(URL, timeout=120).content)
txt = subprocess.run(["pdftotext", "-layout", str(raw), "-"], capture_output=True, text=True, check=True).stdout
rows = txt[txt.index("Extended Data Table 1: Summary"):].split("\n* CMB:")[0].split("\n")

group, planck, spt, clouds, name, at = None, [], [], {}, None, None
for line in rows:
    if "Planck clusters[17]" in line:
        group = "planck17"
    elif "Planck clusters[25]" in line:
        group = "planck25"
    elif "SPT clusters" in line:
        group = "spt"
    elif re.search(r"Tex\(|H2 O", line):
        group = "cloud"
    m = re.search(r"(?<![\d.+-])(\d\.\d{3,4}|0\.\d{3})(?!\d)\s+(.*)", line)
    if group == "cloud":                              # a line that begins with a ditto mark belongs to the cloud above
        if m:
            at, name = float(m[1]), re.sub(r"\[.*", "", line[:m.start()].strip()).strip()
        kind = re.search(r"Tex\((\w+)\)(corr)?", line)
        v = re.match(r"\s*(<?)(\d+(?:\.\d+)?)", line[kind.end():]) if kind else None
        if v:                                         # for each kind of line the last corrected reading; None for an upper limit
            mine = clouds.setdefault(name, {})
            if kind[1] not in mine or kind[2] or not mine[kind[1]][0]:
                mine[kind[1]] = (bool(kind[2]), None if v[1] else dict(name=f"cloud {name}", z=at, truth=float(v[2])))
    if not m or group == "cloud":
        continue
    z, rest = float(m[1]), m[2]
    if group == "planck17":
        v = re.search(r"(\d+\.\d+)±", rest)
        planck.append(dict(name=f"Planck clusters z={z}", z=z, truth=float(v[1])))
    elif group == "spt":
        v = re.search(r"(\d+\.\d+)\+", rest)
        spt.append(dict(name=f"SPT clusters z={z}", z=z, truth=float(v[1])))
gas = [min(c.items(), key=lambda kv: kv[0] != "CO")[1][1] for c in clouds.values()]
gas = [g for g in gas if g]
items = planck + spt + gas
out = dict(items=items)
(pathlib.Path(__file__).resolve().parents[1] / "data/sky-warmth.json").write_text(json.dumps(out, indent=1), encoding="utf-8")
print(len(planck), len(spt), len(gas), "of", len(clouds))
for i in items:
    print(i)
