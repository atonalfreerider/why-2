"""The data of the page "39 old clocks" (Docs/theory/clocks), taken from what the app shows and from knobs.json: nothing is reckoned here.

    python3 Tools/laws/clock/page.py            writes Docs/theory/clocks/data.js
    python3 Tools/laws/clock/page.py --check    says whether it is as it would be written
"""
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parents[3]
DATA = HERE / "Assets/Resources/Data/laws"
OUT = HERE / "Docs/theory/clocks/data.js"
PLAIN = ("id tier name title title_for moment why more note verdict ratio laws forecasts sources kind unit said_name guess_name of rows axis after groups counted").split()


def run(r):
    out = {k: r[k] for k in ("clock", "line", "known", "came", "truth", "nearest", "near", "axis") if k in r}
    out["paths"] = [{k: p[k] for k in ("law", "name", "at", "said", "miss") if k in p} for p in r["paths"]]
    return out


def clock(c):
    out = {k: c[k] for k in PLAIN if k in c and c[k] not in (None, "")}
    out["best"], out["simple"] = c["best_law"]["name"], c["best_simple"]["name"]
    if "runs" in c:
        out["runs"] = [run(r) for r in c["runs"]]
    if c["id"] == "sky-warmth":
        out["rows"] = sorted(c["rows"], key=lambda r: r["m"])  # one stair: the further back, the warmer
    return out


def text():
    clocks = json.loads((DATA / "clocks.json").read_text(encoding="utf-8"))
    today = json.loads((DATA / "today.json").read_text(encoding="utf-8"))
    row = lambda x: json.dumps(x, ensure_ascii=False, separators=(",", ":"))
    lines = ["// written by Tools/laws/clock/page.py", "window.TIERS = %s;" % row(clocks["tiers"]), "window.CLOCKS = ["]
    lines += [row(clock(c)) + "," for c in clocks["cases"]]
    knobs = json.loads((pathlib.Path(__file__).resolve().parent / "knobs.json").read_text(encoding="utf-8"))
    lines += ["];", "window.KNOBS = %s;" % row(knobs["middle"]), "window.TODAY = {"]
    lines += ["%s: %s," % (k, row(v)) for k, v in today.items() if not isinstance(v, list)]
    for k, v in today.items():
        if isinstance(v, list):
            lines += ["%s: [" % k] + [row(x) + "," for x in v] + ["],"]
    return "\n".join(lines + ["};", ""])


if __name__ == "__main__":
    new = text()
    if "--check" in sys.argv:
        same = OUT.exists() and OUT.read_text(encoding="utf-8") == new
        print("data.js is as it would be written" if same else "data.js is older than the app's data: run page.py")
        sys.exit(0 if same else 1)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(new, encoding="utf-8")
    print("%s: %d KB" % (OUT.relative_to(HERE), len(new.encode()) // 1024))
