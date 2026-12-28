"""When the 240 famous were at their height: puts the years of research/orders/R7.json into Assets/Resources/Data/figures.json.

    python3 Tools/frontier/heights.py           writes the years beside each life
    python3 Tools/frontier/heights.py --check   says whether every life has its years, in order, and whether the file is up to date
"""
import json
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parents[2]
ROWS = ROOT / "Tools/frontier/research/orders/R7.json"
FILE = ROOT / "Assets/Resources/Data/figures.json"
ON = ("reign", "office", "campaigns", "teaching", "works", "voyages", "top of a list")
NOW = 2026


def main():
    rows = {r["id"]: r for r in json.loads(ROWS.read_text(encoding="utf-8"))["rows"]}
    was = FILE.read_text(encoding="utf-8")
    people = json.loads(was)["figures"]
    bad = [p["id"] for p in people if p["id"] not in rows] + [i for i in rows if i not in {p["id"] for p in people}]
    out = []
    for p in people:
        r = rows.get(p["id"])
        if r:
            end = NOW if p.get("died") is None else p["died"]
            if not p["born"] <= r["rise"] <= r["from"] <= r["to"] <= end or r["from"] - p["born"] < 5 or r["on"] not in ON or r["basis"] not in ("reported", "study", "estimate") or not r["url"].startswith("https://"):
                bad.append(p["id"])
            p = {k: v for k, v in p.items() if k != "height"}
            height = {"rise": r["rise"], "from": r["from"], "to": r["to"], "on": r["on"], "basis": r["basis"], "disputed": bool(r["disputed"])}
            keys = list(p)
            at = keys.index("died") + 1
            p = {**{k: p[k] for k in keys[:at]}, "height": height, **{k: p[k] for k in keys[at:]}}
        out.append("    { " + json.dumps(p, ensure_ascii=False)[1:-1] + " }")
    text = '{\n  "figures": [\n' + ",\n".join(out) + "\n  ]\n}\n"
    if bad:
        sys.exit("not right: " + ", ".join(bad))
    if "--check" in sys.argv:
        sys.exit(0 if text == was else "figures.json is older than R7.json: run heights.py")
    FILE.write_text(text, encoding="utf-8")
    print(f"{len(out)} lives; {sum(r['basis'] == 'estimate' for r in rows.values())} estimates, {sum(bool(r['disputed']) for r in rows.values())} disputed")


if __name__ == "__main__":
    main()
