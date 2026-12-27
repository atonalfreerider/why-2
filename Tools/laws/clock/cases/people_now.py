"""People of the world since 1950: the United Nations by age against two curves."""
import json
import math
import pathlib

import fits
from clock import law

SOURCES = [dict(what="World population 1900 to 2023", source="Our World in Data (HYDE 3.3, Gapminder 7, UN World Population Prospects 2024)",
                url="https://ourworldindata.org/grapher/population", licence="CC BY 4.0", read="2026-12-27"),
           dict(what="Medium forecasts of the United Nations, revisions 1957 to 1982, 1994 and 1998 (bare numbers from the volumes themselves; "
                     "table and page of each in fetch/people_now.py)",
                source="United Nations: The Future Growth of World Population (1958); World Population Prospects as Assessed in 1963, 1968, 1973 and "
                       "1982; World Population Trends and Prospects by Country (1979); World Population Prospects, the 1994 and 1998 Revisions",
                url="https://digitallibrary.un.org/record/3926201", licence="bare facts", read="2026-12-27"),
           dict(what="The 1988 Revision: 1990 and 2025 (table 18 of the volume of 1990); 2000, 2010 and 2020 (table 1 of a later paper)",
                source="United Nations, World Population Prospects 1990; Duncan and Wilson, Global Population Projections: Is the UN Getting it Wrong?",
                url="https://digitallibrary.un.org/record/109656", licence="bare facts", read="2026-12-27"),
           dict(what="World Population Prospects, the 2004 Revision, Highlights, table VIII.2 (bare numbers)", source="United Nations (2005)",
                url="https://web.archive.org/web/2006id_/http://www.un.org/esa/population/publications/WPP2004/2004Highlights_finalrevised.pdf",
                licence="bare facts", read="2026-12-27"),
           dict(what="World Population Prospects, the 2008 Revision, Highlights, tables A.2 and I.6 (bare numbers)", source="United Nations (2009)",
                url="https://digitallibrary.un.org/record/3924414/files/wpp2008_highlights.pdf", licence="bare facts", read="2026-12-27"),
           dict(what="Years in which the revisions were printed", source="Buettner (2020), World Population Prospects: a long view, annex",
                url="https://www.insee.fr/en/statistiques/fichier/4997857/ES-520-521_Buettner_Online_Appendices.pdf", licence="bare facts",
                read="2026-12-27")]

CHANGES = [dict(what="'Printed' is the year of the UN volume (the 1968 Revision counts from 1973, the 1982 one from 1985). Between two years that "
                     "a forecast prints, the straight line through the logarithms; past its last year it says nothing.",
                why="The revisions print single years only, and those of 1968 to 1978 stop at 2000.", seen_score=False),
           dict(what="Mended by the second reader: the forecasts of 1957 to 1982, 1994 and 1998 now come from the UN volumes, every five years. The first "
                     "version took them from a table in a later paper, whose column 1963 repeats the 5.14 and 6.28 billion of 1957 for 1990 and 2000; "
                     "the volume itself says 5,188 and 6,130 million.",
                why="Two wrong numbers, and the volumes can be had (UN Digital Library). by-age goes from 1.83 to 1.81 of the best simple guess; the "
                    "winner stays.", seen_score=True)]

NOTE = ("The forecasts printed in 1973 and 1979 stop at 2000, so by-age is silent for 1975 and 1980 thirty years ahead and is given the miss of the "
        "worst simple guess; those two rows of 34 decide the case, for where by-age speaks it misses by half as much as the last pace (0.021 against "
        "0.043). Past and truth are today's revised counts: the simple guesses and the curves start from a number nobody had at the clock, when the "
        "United Nations counted up to 3.6 of 100 fewer people than are counted today for the same year.")


def data():
    d = json.loads((pathlib.Path(__file__).resolve().parent / "data/people-now.json").read_text(encoding="utf-8"))
    out = {"main": [(y, x) for y, x in d["main"]]}
    # one line for each year foretold, its points at the year of printing: so the clock cuts away what was not yet printed
    for _, printed, said in d["un"]:
        for year, x in said:
            out.setdefault(f"un {year}", []).append((printed, x))
    return out


def runs(lines, plan):
    printed = min(t for k, v in lines.items() if k != "main" for t, _ in v)
    return [("main", c) for c in plan["clocks"] if c >= printed]


@law("by-age")
def by_age(known, to):
    there = {int(k[3:]): v for k, v in known.lines.items() if k.startswith("un ") and v}
    if not there:
        return None
    newest = max(t for v in there.values() for t, _ in v)
    said = sorted((year, x) for year, v in there.items() for t, x in v if t == newest)
    for (a, x), (b, y) in zip(said, said[1:]):
        if a <= to <= b:
            return math.exp(math.log(x) + (math.log(y) - math.log(x)) * (to - a) / (b - a))
    return next((x for year, x in said if year == to), None)


@law("limit")
def limit(known, to):
    return fits.limit([p for p in known.main if p[0] >= 1900])[0](to)


@law("feeds-itself")
def feeds_itself(known, to):
    return fits.feeds_itself([p for p in known.main if p[0] >= 1900])[0](to)
