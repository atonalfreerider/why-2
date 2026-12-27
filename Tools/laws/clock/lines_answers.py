"""The answers to Q2, Q3 and Q4 of PLAN.md from thousand.json, and whether one of them hangs on a single kind.    python3 Tools/laws/clock/lines_answers.py"""
import json
import math
import pathlib

HERE = pathlib.Path(__file__).resolve().parent


def mean(v):
    """Of ratios, in logarithms, as thousand.py does it."""
    return math.exp(sum(math.log(x) for x in v) / len(v))


def answers(groups, single, near, hits):
    """groups: {kind: {chooser or law: miss, 1 = nothing changes}}"""
    need = 9 if len(groups) == 13 else 8                                                      # nine of thirteen; with one kind left out eight of twelve
    rival = {g: v[single[g]] for g, v in groups.items()}
    rule = mean([v["by-the-rule"] for v in groups.values()]) / mean(list(rival.values()))
    q2 = sum(v["by-the-rule"] < rival[g] for g, v in groups.items())
    first, close = sum(hits[g] for g in groups), sum(near[g] <= 1.05 for g in groups)
    q4 = sum(v["by-its-kind"] < v["by-its-own-past"] for v in groups.values())
    return dict(Q2=(rule <= 0.97 and q2 >= need, round(rule, 3), q2), Q3=(first >= 5 and close >= need, first, close), Q4=(q4 >= need, q4))


def main():
    t = json.loads((HERE / "thousand.json").read_text())
    groups, v = {g: x["total"] for g, x in t["groups"].items()}, t["verdict"]
    all_ = answers(groups, v["single"], v["near"], v["hits"])
    n = sum(x["lines"] for x in t["groups"].values()), sum(x["forecasts"] for x in t["groups"].values())
    print(f"{len(groups)} kinds, {n[0]:,} lines, {n[1]:,} forecasts")
    print("Q2  can one see the right law in the line itself?      ", "STANDS" if all_["Q2"][0] else "FALLS", f"  miss {all_['Q2'][1]} of the best single law's, better in {all_['Q2'][2]} kinds")
    print("Q3  can one tell it from the kind of thing?            ", "STANDS" if all_["Q3"][0] else "FALLS", f"  the law I named was the best in {all_['Q3'][1]}, near the best in {all_['Q3'][2]}")
    print("Q4  do others of its kind teach more than its own past?", "STANDS" if all_["Q4"][0] else "FALLS", f"  in {all_['Q4'][1]} kinds")
    for q in all_:
        turned = [g for g in groups if answers({k: x for k, x in groups.items() if k != g}, v["single"], v["near"], v["hits"])[q][0] != all_[q][0]]
        print(f"    {q} turns if one leaves out:", ", ".join(turned) or "none")
    tiers = {"matter": ("sea", "air", "rivers", "ice"), "life": ("animals", "harvests", "catches", "measles"), "mind": ("incomes", "business", "names", "machines", "prices")}
    for name, gs in tiers.items():
        best = {k: mean([groups[g][k] for g in gs]) for k in groups["sea"]}
        order = sorted(best, key=best.get)
        print(f"    {name:6}", "  ".join(f"{k} {best[k]:.2f}" for k in order[:6]))
    for a in ("1", "3", "10"):
        m = {k: mean([t["groups"][g]["by_distance"][a][k] for g in groups]) for k in groups["sea"]}
        print(f"    {a:>2} steps ahead ", "  ".join(f"{k} {m[k]:.2f}" for k in ("by-its-kind", "theta", "middle-of-all", "usual-pace", "last-pace", "return", "line", "usual-level")))
    (HERE / "lines_answers.json").write_text(json.dumps(all_, indent=1) + "\n")


if __name__ == "__main__":
    main()
