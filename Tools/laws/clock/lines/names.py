"""First names of children in the USA, each sex apart, as a share of the births of that sex (Social Security Administration).

    python3 Tools/laws/clock/lines/names.py
"""
import io
import zipfile

import _mind as m

PAGE = "https://www.ssa.gov/oact/babynames/limits.html"
# ssa.gov answers 403 to programs, so the Internet Archive's copy of the same file, taken on 19 November 2026
FILE = "https://web.archive.org/web/20261119082653id_/https://www.ssa.gov/oact/babynames/names.zip"
MARK = 100                                                                                 # the plan: above 100 a year
CHANGES = [
    dict(what="The share is taken among the listed children of the same sex, not among all births.",
         why="The office's own shares are reckoned so. Before 1937 the list holds up to twice as many girls as boys, because it rests on who later applied for "
             "a number; a share of all births would show that as a rise and fall of every name.", seen_score=False),
    dict(what="A year at or under the mark inside a line that needs it (at most two in a row, a twentieth in all) keeps its real number, not a straight line.",
         why="The number is known; only what nobody knows may be filled.", seen_score=False),
]


def fetch():
    counts, births = {}, {}
    with zipfile.ZipFile(m.raw("names", "names.zip", FILE)) as z:
        for name in sorted(z.namelist()):
            if not (name.startswith("yob") and name.endswith(".txt")):
                continue
            year = int(name[3:7])
            for row in io.TextIOWrapper(z.open(name), "ascii"):
                first, sex, n = row.strip().split(",")
                births[sex, year] = births.get((sex, year), 0) + int(n)
                counts.setdefault((first, sex), {})[year] = int(n)
    counts = {f"{first} ({sex})": v for (first, sex), v in counts.items() if max(v.values()) > MARK}
    share = {k: {y: n / births[k[-2], y] for y, n in v.items()} for k, v in counts.items()}
    above = {k: {y: x for y, x in v.items() if counts[k][y] > MARK} for k, v in share.items()}
    m.write("names", above, 60, "US Social Security Administration, national first names by year of birth (names.zip), from the Internet Archive",
            FILE, "public domain (work of the US government)",
            "Longest stretch of years with more than 100 children of the name and sex, 60 years or more; divided by all children of that sex listed that year "
            "(names given to fewer than 5 are not listed); years before 1937 rest on people who later applied for a number.", printed=counts, rest=share)


if __name__ == "__main__":
    fetch()
