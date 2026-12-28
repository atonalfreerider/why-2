"""Our own number for the one question that hangs on no trend line: how many of the 29 leaders of our register are still there on 30 June 2027?

    python3 Tools/laws/now/own.py      writes data/own.json

The law is the one of the register (../today/heads.py, the calendar of elections), asked for the middle of 2027 instead of the end. It needs the
raw lists of leaders in ~/.cache/why2-laws (../clock/cases/fetch), whose licence does not let us keep them here; so its answer is kept.
Where money is staked on one of the leaders (data/market.json) it counts twice, as everywhere in PLAN.md.
"""
import json
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "today"))
import heads                                               # noqa: E402
import questions                                           # noqa: E402

HALF = 2026.4959                                           # heads.py adds a year: 30 June 2027
STAKED = {"NGA": "nigeria", "RUS": "putin"}


def main():
    states = json.loads((HERE.parent / "today/states.json").read_text(encoding="utf-8"))["rows"]
    said = heads.today(states, heads.Seats(heads.World(*heads.load())), years=(HALF,))
    p, market = {k: v["p"][str(HALF)] for k, v in said.items()}, json.loads((HERE / "data/market.json").read_text(encoding="utf-8"))
    p |= {k: round(questions.together(p[k], market[m]["p"], []), 3) for k, m in STAKED.items()}
    many = [1.0]                                           # the chance that 0, 1, 2 ... are still there
    for x in p.values():
        many = [(many[i] if i < len(many) else 0) * (1 - x) + (many[i - 1] * x if i else 0) for i in range(len(many) + 1)]
    out = {"leaders": {"p": round(sum(many[27:]), 3), "asks": "at least 27 of 29", "middle": round(sum(i * v for i, v in enumerate(many)), 1), "each": p,
                       "law": "the calendar of elections, as in Tools/laws/today/heads.py, for 30 June 2027; for Nigeria and Russia with what markets say"}}
    (HERE / "data/own.json").write_text(json.dumps(out, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(out["leaders"]["p"], out["leaders"]["middle"])


if __name__ == "__main__":
    main()
