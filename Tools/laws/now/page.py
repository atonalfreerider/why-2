"""RESULT.md: what we say for 30 June 2027, from forecasts-2027-06.json, so that no number is typed twice.

    python3 Tools/laws/now/page.py            writes the page
    python3 Tools/laws/now/page.py --check    says whether it is up to date
"""
import datetime
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import now                                                 # noqa: E402
import words                                               # noqa: E402

BEFORE = datetime.date(2025, 12, 28)
TEXT = """# The next six months: what we say, and how sure

*28 December 2026. Written by [page.py](page.py) from [forecasts-2027-06.json](forecasts-2027-06.json). How it was made and tried: [PLAN.md](PLAN.md). In July 2027 [settle.py](settle.py) counts. Nothing here is advice what to buy.*

## Misses first

- **"What machines can do goes on at its usual pace" fell.** I had given it 65 of 100. In the eight past cases there are it missed more than "it stays as it is" (174 of 100). Six of the eight are one line, so this says little either way; but I may not lean on it.
- **My ranges were too sure where a line runs fast.** Second readers found it, before the lock. Where a law foretold a jump larger than the range around it, the truth ended short of the near edge 29 times in 100 instead of 10. Of such jumps **about half came**. That is now the rule, and it took the boldest numbers down: the longest task from 146 to 77 hours, the income of Anthropic from 292 to 154 billion dollars a year.
- **The middles are probably still too high.** Lines are picked because people speak of them, and people speak of what has grown.
- What held: the laws I had named for each kind of line missed 91 of 100 of the better of the two plainest guesses (it had to be 95 or less), over 565 past cases of 173 lines; and the ranges made half a year ago held {held} of 100 of what came.

## Where the lines stand, and where they may be

"In the middle" means: it ends above as often as below. The range holds 80 of 100. "Half" marks the lines where the law foretold more than its own range, so that half the jump is said.
"""


def short(v):
    a = abs(v)
    if a >= 1e15:
        m, e = f"{v:.1e}".split("e")
        return f"{m}·10^{int(e)}"
    return f"{v:,.0f}" if a >= 100 else f"{v:.3g}"


def table(ids, book, lines):
    out = ["| | A year ago | Now | 30 June 2027, in the middle | 80 of 100 | |", "|---|---:|---:|---:|---|---|"]
    for i in ids:
        x, f = lines[i], book["lines"][i]
        r = [p for p in x.seen(now.TODAY) if p[0] <= now.at(BEFORE) + 1e-6]
        was = None if x.closed else now.when(x.seen(now.TODAY), now.at(BEFORE)) if not x.best else (r[-1][1] if r else None)
        name, _, _, unit, _ = words.W[i]
        out.append(f"| {name}, {unit} | {short(now.out(was, x.scale)) if was is not None else ''} | {short(f['now'])} | **{short(f['middle'])}** | {short(f['eighty'][0])} to {short(f['eighty'][1])} | {'half' if 'whole' in f else ''} |")
    return out


def page():
    book = json.loads((HERE / "forecasts-2027-06.json").read_text(encoding="utf-8"))
    lines = {x.id: x for x in now.load()}
    rows, _, _ = now.report(list(lines.values()), show=False)
    last = now.CLOCKS[-1][0]
    early = [x for x in rows if x["clock"] < last]
    e80 = now.quantiles(early)[1]
    held = [abs(x["said"][w] - x["truth"]) <= e80 * now.width(x["line"], x["kind"], w, early, x["unit"], root=x["root"]) for x in rows if x["clock"] == last for w in [now.speaks(x["kind"], early, x["line"])]]
    out = TEXT.replace("{held}", f"{100 * now.mean(held):.0f}").splitlines()
    first = [i for i in words.GLANCE if i in book["lines"]]
    out += ["", f"### The {len(first)} that say most", ""] + table(first, book, lines)
    for g, _ in words.GROUPS if isinstance(words.GROUPS[0], (list, tuple)) else [(g, 0) for g in words.GROUPS]:
        some = [i for i in words.W if i in book["lines"] and words.W[i][1] == g and i not in first]
        if some:
            out += ["", f"### {g}", ""] + table(some, book, lines)
    out += ["", "## Yes or no by the middle of 2027", "",
            "Said together: money on markets counts twice, forecasters with a good counted record once, our own number once. Jev, a reading model, stands beside it and is not mixed in.", ""]
    for g in dict.fromkeys(q["group"] for q in book["questions"]):
        out += [f"### {g}", "", "| | We say | Our own number | Markets | Jev |", "|---|---:|---:|---:|---:|"]
        for q in (q for q in book["questions"] if q["group"] == g):
            f = lambda v: "" if v is None else f"{100 * v:.0f}"
            out.append(f"| {q['text']} | **{f(q['said'])}** | {f(q['ours'])} | {f(q['market'])} | {f(q['reader'])} |")
        out.append("")
    said = [q["said"] for q in book["questions"]]
    out += [f"If the chances are honest, about {sum(said):.0f} of the {len(said)} come true. They lean on each other, so {len(said)} questions are fewer than {len(said)} trials."]
    return "\n".join(out) + "\n"


def main():
    text = page()
    if "--check" in sys.argv:
        sys.exit(0 if (HERE / "RESULT.md").read_text(encoding="utf-8") == text else "RESULT.md is older than the forecasts: run page.py")
    (HERE / "RESULT.md").write_text(text, encoding="utf-8")
    print(len(text.splitlines()), "rows")


if __name__ == "__main__":
    main()
