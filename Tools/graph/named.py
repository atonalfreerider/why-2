"""The players by name: 44 large firms and 29 states, each between getting smaller (left) and getting bigger (right).

Nothing is new here: sizes and growth come from the locked forecasts of December 2026 (Assets/Resources/Data/laws/today.json,
Tools/laws/today) and from what the firms sold in their last four quarters and the four before (Tools/laws/today/data). Three moments:
    firms   last year; to autumn 2027; to autumn 2029 (growth of sales a year, in dollars of the day, middle of the forecast)
    states  the last five years; the way to 2031, shown at both later moments (growth of output a year, in steady prices)
Size on the screen is what a firm sells and what a state makes; its tone runs from grey to gold with its share of the largest.
"""
import json
import math
import pathlib

ROOT = pathlib.Path(__file__).resolve().parents[2]
DATA = ROOT / "Assets/Resources/Data"
WHEN = ("Now", "2027", "2029")
REACH = {"firm": (0.03, 12.0), "state": (0.02, 0.10)}       # growth a year up to which the line runs evenly, and at which it ends


def firms():
    today = json.loads((DATA / "laws/today.json").read_text(encoding="utf-8"))
    past = {}
    for f in ("quarters.json", "quarters-by-hand.json"):
        past.update(json.loads((ROOT / "Tools/laws/today/data" / f).read_text(encoding="utf-8"))["rows"])
    out = []
    for f in today["firms"]:
        a, b = f["sales"][0], f["sales"][1]
        span = max(0.5, a["at"] - 2026.75)
        q = past.get(f["id"])
        last = q["sales"] / q["sales_before"] - 1 if q and q.get("sales_before") else None
        growth = [last, (a["middle"] / a["now"]) ** (1 / span) - 1, (b["middle"] / a["middle"]) ** (1 / (b["at"] - a["at"])) - 1]
        out.append({"id": f["id"], "level": "firm", "name": f["name"], "growth": growth, "size": [a["now"], a["middle"], b["middle"]],
                    "low": [None, a["low"], b["low"]], "high": [None, a["high"], b["high"]], "said": [f["salesNow"], a["text"], b["text"]]})
    return out


def states():
    today = json.loads((DATA / "laws/today.json").read_text(encoding="utf-8"))
    out = []
    for s in today["states"]:
        g, now, then = s["growth"], *s["makes"]
        step = (then / now) ** (1 / 4)
        out.append({"id": s["id"], "level": "state", "name": s["name"], "growth": [g["now"] / 100, g["middle"] / 100, g["middle"] / 100],
                    "size": [now, now * step, now * step ** 3], "low": [None, None, None], "high": [None, None, None],
                    "said": [f"Grew {g['now']} in 100 a year over the last five years.", "To 2031: " + g["brief"], "To 2031: " + g["brief"]]})
    return out


def along(level, growth):
    """-1 the left end of the line (shrinking), 0 as large as before, +1 the right end. Slow growth has most of the room, for most grow slowly."""
    even, end = REACH[level]
    return max(-1.0, min(1.0, math.asinh(growth / even) / math.asinh(end / even)))


def tone(size, largest):
    """0 grey .. 1 gold: only the few largest are gold"""
    return round((size / largest) ** 1.0, 3)


if __name__ == "__main__":
    for rows in (firms(), states()):
        print(len(rows), "no growth of last year:", [r["name"] for r in rows if r["growth"][0] is None or r["growth"][0] == 0])
        for r in sorted(rows, key=lambda r: -(r["growth"][0] or 0))[:50]:
            print(f"  {r['name'][:22]:22}", *(f"{100 * g:+6.1f}" if g is not None else "   none" for g in r["growth"]), *(f"{x:8.0f}" for x in r["size"]))
