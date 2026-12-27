"""The public short form of results.json: no single value of a source, only misses.    python3 Tools/laws/clock/scores.py        writes scores.json and SCORES.md"""
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]
import clock                                                                                 # noqa: E402
from plan import CASES                                                                       # noqa: E402
from why import WHY                                                                          # noqa: E402

TIERS = {"matter": "Matter", "life": "Life", "mind": "People, states, firms, machines"}
TURNED = {"known": "a number known from elsewhere", "form": "the right form", "drift": "the newest number", "chance": "next to nothing"}
SIMPLE = {"stays", "last-pace", "usual-pace", "usual-level", "base-rate"}
GUESSES = {"stays": "it stays as it is", "last-pace": "on at the last pace", "usual-pace": "on at the usual pace", "usual-level": "back to the usual level", "base-rate": "the usual share"}


def verdict(plan, r):
    """(best law that is no simple guess, its ratio, better / draw / worse)"""
    out = {law[0] for law in plan["laws"] if law[2] in ("simple", "given")} | SIMPLE
    laws = {k: v["ratio"] for k, v in r["laws"].items() if k not in out and v.get("ratio") is not None}
    best = min(laws, key=laws.get)
    lo, hi = (0.97, 1.03) if plan["kind"] == "chance" else (0.90, 1.10)
    return best, laws[best], "better" if laws[best] <= lo else "draw" if laws[best] <= hi else "worse"


def main():
    results = json.loads((HERE / "results.json").read_text(encoding="utf-8"))
    out, page = {}, ["# Set the clock: the scores", "", "*Made by [scores.py](scores.py) from the locked programs. A number is the mean miss against the best simple guess, which is picked after the fact: "
                     "1.00 is level, 0.50 is half the miss. At most 0.90 counts as better (0.97 where chances are asked), up to 1.10 is a draw.*", ""]
    for tier, name in TIERS.items():
        page += [f"## {name}", "", "| Clock | How the best law did | The best simple guess | I had named | Why |", "| --- | --- | --- | --- | --- |"]
        for p in CASES:
            if p["tier"] != tier or p["id"] not in results:
                continue
            r, w = results[p["id"]], WHY[p["id"]]
            law, ratio, said = verdict(p, r)
            mod = clock.load(p["id"])
            out[p["id"]] = dict(name=p["name"], tier=tier, asks=p["question"], kind=p["kind"], unit=p.get("unit"), forecasts=len(r["rows"]), expected=p["expect"][0], sure=p["expect"][1], won=r["won"],
                                best_simple=r["best_simple"], best_law=law, ratio=round(ratio, 3), verdict=said, **w,
                                laws={k: dict(ratio=None if v.get("ratio") is None else round(v["ratio"], 3), miss=None if v["miss"] is None else float(f"{v['miss']:.4g}"),
                                              by={a: float(f"{x:.4g}") for a, x in v["by"].items()} if len(v["by"]) > 1 else {}) for k, v in r["laws"].items()},
                                note=getattr(mod, "NOTE", ""), sources=[{k: s[k] for k in ("what", "source", "url", "licence", "read") if k in s} for s in mod.SOURCES])
            say = {"better": f"**{law} {ratio:.2f}**", "draw": f"{law} {ratio:.2f}, a draw", "worse": f"{law} {ratio:.2f}, lost"}[said]
            guess = r["best_simple"]
            page.append(f"| **{p['name']}** ({len(r['rows']):,}) | {say} | {GUESSES.get(guess, guess)} | {p['expect'][0]}, {p['expect'][1]}: {'yes' if p['expect'][0] == r['won'] else 'no, ' + r['won']} | {w['why']} {w['more']} |")
        n = [v["verdict"] for v in out.values() if v["tier"] == tier]
        page += ["", f"Better in {n.count('better')} of {len(n)}, a draw in {n.count('draw')}, lost in {n.count('worse')}.", ""]
    page += ["## What decided", "", "| | Clocks |", "| --- | --- |"]
    for t, name in TURNED.items():
        ids = [v["name"] for v in out.values() if v["turned"] == t]
        page.append(f"| {name} | {len(ids)}: {', '.join(ids)} |")
    page += ["", "Judged by me after the scores (≈), from what the second readers found in each case.", ""]
    (HERE / "scores.json").write_text(json.dumps(out, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    (HERE / "SCORES.md").write_text("\n".join(page), encoding="utf-8")
    print(len(out), "clocks -> scores.json, SCORES.md")


if __name__ == "__main__":
    main()
