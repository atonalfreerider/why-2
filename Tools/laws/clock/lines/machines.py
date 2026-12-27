"""Use of techniques by country for each head: CHAT (Comin and Hobijn, NBER working paper 15319; what each column means stands there in table 1).

    python3 Tools/laws/clock/lines/machines.py
"""
import csv

import _mind as m

PAGE = "https://data.nber.org/data-appendix/w15319/"
FILE = PAGE + "FinalCHAT_72909.csv"
# not techniques: population and output; shares and rates (pct...)
NOT = {"country_name", "year", "xlpopulation", "xlrealgdp"}
# "All ships" is the sum of its kinds wherever these are given, so it counts only in the years in which it stands alone. "Steam and motor together" is no
# such sum: it never stands beside steam or motor, it is the only number for those years.
KINDS = ("_sail", "_steam", "_motor", "_steammotor")
# CHAT's population of Germany is nearly doubled in these years: 140 to 142 million people, beside 78 in 1988 and 81 in 1992; Maddison 2023 has 79 to 80
DOUBLED = {("Germany", "1989"), ("Germany", "1990"), ("Germany", "1991")}
CHANGES = [
    dict(what="Germany's numbers for each head of 1989, 1990 and 1991 are left out, so its lines end in 1988 or earlier.",
         why="CHAT's population of Germany is nearly doubled in these three years (Maddison 2023 shows it); it would halve and then double twenty lines at a "
             "stroke, though nothing happened to the machines.", seen_score=False),
]


def fetch():
    heads, counts, sums = {}, {}, set()
    with open(m.raw("machines", "FinalCHAT_72909.csv", FILE), newline="", encoding="latin-1") as f:
        for r in csv.DictReader(f):
            if not r["xlpopulation"].strip() or float(r["xlpopulation"]) <= 0 or (r["country_name"], r["year"]) in DOUBLED:
                continue
            people, year = float(r["xlpopulation"]), int(r["year"])
            for k, v in r.items():
                if k in NOT or k.startswith("pct") or not (v or "").strip():
                    continue
                name = f"{k}: {r['country_name']}"
                if k in ("ship_all", "shipton_all") and any(r[k.removesuffix("_all") + kind].strip() for kind in KINDS):
                    sums.add(name)
                    continue
                heads.setdefault(name, {})[year] = float(v) / people
                counts.setdefault(name, {})[year] = float(v)
    m.write("machines", heads, 30, "CHAT, Cross-country Historical Adoption of Technology (Comin and Hobijn 2009)", PAGE,
            "no licence stated; offered by NBER for research with citation; used here from the cache, not passed on",
            "Each technique in each country divided by CHAT's population of that year, longest stretch of 30 years or more; shares and rates are not used; "
            f"all ships together only in the years in which their kinds are not given (in {len(sums)} lines other years were dropped); "
            "Germany without 1989 to 1991, for which the source gives nearly twice its population; the population itself is filled in between counts in early "
            "years.", printed=counts)


if __name__ == "__main__":
    fetch()
