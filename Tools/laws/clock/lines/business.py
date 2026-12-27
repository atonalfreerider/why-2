"""The yearly lines of the M4 forecasting contest (firms, trades, finance, people), the training and the test part joined.

    python3 Tools/laws/clock/lines/business.py
"""
import csv

import _mind as m

PAGE = "https://github.com/Mcompetitions/M4-methods"
FILES = "https://raw.githubusercontent.com/Mcompetitions/M4-methods/master/Dataset/"
CHANGES = [
    dict(what="The contest's lines on whole economies (Macro) and Other are in it too, beside firms, trades, finance and people.",
         why="They are yearly lines of the contest; the words in the plan's bracket are read as what it is about, not as a choice.", seen_score=False),
]


def table(part, name):
    with open(m.raw("business", name, FILES + part + "/" + name), newline="", encoding="utf-8") as f:
        rows = csv.reader(f)
        next(rows)
        return {r[0]: [float(v) if v else None for v in r[1:]] for r in rows}


def fetch():
    known, after = table("Train", "Yearly-train.csv"), table("Test", "Yearly-test.csv")
    out = {}
    for i, v in known.items():
        whole = [x for x in v if x is not None] + [x for x in after[i] if x is not None]     # the empty cells only pad the ends of the rows
        out[i] = dict(enumerate(whole, 1))
    m.write("business", out, 25, "M4 competition (Makridakis, Spiliotis, Assimakopoulos), yearly series", PAGE,
            "no licence stated in the repository; used here from the cache, not passed on",
            "Each yearly series with its 6 test years put behind it, 25 values or more; the time is the place in the series, not a year.", dated=False)


if __name__ == "__main__":
    fetch()
