"""People of the world, 1700 to 1950."""
import json
import pathlib

import fits
from clock import law

SOURCES = [dict(what="World population, years 0 to 2020: HYDE 3.3 to 1799, Gapminder 7 to 1949, UN World Population Prospects 2024 from 1950",
                source="Our World in Data, grapher 'population'", url="https://ourworldindata.org/grapher/population", licence="CC BY 4.0",
                read="2026-12-27")]

CHANGES = [dict(what="The line has a point every 100 years to 1700 and every 10 years after it, the steps of HYDE, though the file has every year from 1800.",
                why="Else the fits would weigh the years after 1800 ten times as much as the plan's long past.", seen_score=False)]

NOTE = ("The past of 'the year 0 on' is a reconstruction made in 2023 (HYDE, Gapminder), smoothed with knowledge no clock had. Both curves lie far "
        "behind the simple guess of the last pace.")


def data():
    rows = json.loads((pathlib.Path(__file__).resolve().parent / "data/people-long.json").read_text(encoding="utf-8"))
    return {"main": [(y, x) for y, x in rows]}


@law("limit")
def limit(known, to):
    return fits.limit(known.main)[0](to)


@law("feeds-itself")
def feeds_itself(known, to):
    return fits.feeds_itself(known.main)[0](to)
