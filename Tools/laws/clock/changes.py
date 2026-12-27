"""Collects what was done differently from the locked plan: the general decisions below and the CHANGES of every case and of every loader of lines.

    python3 Tools/laws/clock/changes.py        writes CHANGES.md
"""
import importlib
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]
import clock                                                                                 # noqa: E402
from plan import CASES                                                                       # noqa: E402

GENERAL = [
    ("27 December 2026, 11:42, before the full run", "Two of the 41 clocks do not run: `wars` and `powers`.",
     "Their data (Correlates of War) may be used by nobody who has not agreed to its terms: no commercial use, no passing on, permission to be asked for any other use. Downloading counts as agreeing. "
     "A helper downloaded them before anybody had asked the owner. Until the owner has decided, nothing from them is used or printed here."),
    ("27 December 2026, 11:42, before the full run", "Q5 is counted on 39 clocks and stands if I named the winner in at least 26.",
     "The plan says 27 of 41, the sum of my sureness. Without the two the sum is 26.3. Both missing clocks belong to those in which the makers' first runs had shown the winner I had named, so leaving them out does not help me."),
    ("27 December 2026, 11:42, before the full run", "No case is touched any more after its second reader, whatever the full run shows.",
     "The makers and the second readers had seen the score of their own case while they mended data. What was mended after a score had been seen is marked below. Three offers to change a case were turned down for that reason: "
     "six more price curves in `learning` (the law I named would win less clearly), the records alone instead of the monthly stair in `thinking` (the law I named would win), another reading of the two halves in `amino` (the law I named would win)."),
]


def text(x):
    return " ".join(str(x).split())


def main():
    out = ["# What was done differently from the plan", "", "*Made by [changes.py](changes.py) from the cases themselves; the plan, the programs and the questions are locked and unchanged.*", "", "## For all", ""]
    for when, what, why in GENERAL:
        out += [f"- **{what}** {why} *({when})*"]
    seen, unseen = [], []
    for c in CASES:
        mod = clock.load(c["id"])
        for x in getattr(mod, "CHANGES", []) if mod else []:
            (seen if x.get("seen_score") else unseen).append((c, x))
    for title, rows in (("After the score of the case had been seen", seen), ("Before it had been seen", unseen)):
        out += ["", f"## {title}", ""]
        last = None
        for c, x in rows:
            if c["id"] != last:
                out += [f"**{c['name']}** (`{c['id']}`)", ""] if last is None else ["", f"**{c['name']}** (`{c['id']}`)", ""]
                last = c["id"]
            out.append(f"- {text(x['what'])} *Why:* {text(x['why'])}")
    lines = []
    sys.path.insert(0, str(HERE / "lines"))
    for f in sorted((HERE / "lines").glob("[a-z]*.py")):
        for x in getattr(importlib.import_module(f.stem), "CHANGES", []):
            lines.append((f.stem, x))
    if lines:
        out += ["", "## The thousands of lines (all before their score)", ""]
        last = None
        for name, x in lines:
            if name != last:
                out += [f"**{name}**", ""] if last is None else ["", f"**{name}**", ""]
                last = name
            what, why = (x["what"], x.get("why", "")) if isinstance(x, dict) else (x, "")
            out.append(f"- {text(what)}" + (f" *Why:* {text(why)}" if why else ""))
    (HERE / "CHANGES.md").write_text("\n".join(out) + "\n", encoding="utf-8")
    print(len(seen), "after a score,", len(unseen), "before,", len(lines), "for the lines -> CHANGES.md")


if __name__ == "__main__":
    main()
