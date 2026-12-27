"""What is made in great numbers gets cheaper: price and all that was ever made, Performance Curve Database and Our World in Data."""
import json
import math
import pathlib

import fits
from clock import law

SOURCES = [dict(what="price and amount made of 38 technologies, 1930 to 2009", licence="CC BY 3.0", read="2026-12-27",
                source="Performance Curve Database, Santa Fe Institute (Nagy and others 2013); public copy of 29 August 2020, "
                       "all 831 points the same as in the files the site itself gives out",
                url="https://github.com/noanabeshima/performance-curve-database (from http://pcdb.santafe.edu)"),
           dict(what="price of a watt of solar module and all capacity installed, 1975 to 2025", source="Our World in Data from IRENA, Nemet and others",
                url="https://ourworldindata.org/grapher/solar-pv-prices-vs-cumulative-capacity", licence="CC BY 4.0", read="2026-12-27")]
CHANGES = [dict(what="things: all money prices of the Performance Curve Database with 15 years of price and amount, one series for each measure (solar and "
                "wind stand in it more than once, counted in different things), and solar modules from Our World in Data; prices in the source's money, "
                "mostly deflated dollars (the Danish turbine in kroner)",
                why="Way and others 2022 could not be found as a file to fetch; fuel, acres and cows for an amount are no price", seen_score=False),
           dict(what="not every free curve is in it: the cost of a kWh and the capacity of onshore wind, offshore wind, concentrated solar power, "
                "geothermal, hydropower and bioenergy (world, 16 to 26 years up to 2025, Our World in Data from IRENA) were overlooked and are not added",
                why="found by the check, after the score was known; choosing things then would be picking. With all six by-doublings still wins, with 0.94 "
                "instead of 0.88", seen_score=True)]
CLOCKS = [1990, 1995, 2000, 2005, 2010, 2015, 2020]


def data():
    things = json.loads((pathlib.Path(__file__).resolve().parent / "data/learning.json").read_text(encoding="utf-8"))
    lines = {k: [(t, price) for t, price, _ in v] for k, v in things.items()}
    lines.update({"made:" + k: [(t, made) for t, _, made in v] for k, v in things.items()})
    return lines


def runs(lines, plan):
    return [(k, c) for k in lines if not k.startswith("made:") for c in CLOCKS]


@law("by-years")
def by_years(known, to):
    t, price = known.main[-1]
    slope = fits.straight(*zip(*[(s, math.log(p)) for s, p in known.main if s > t - 15]))[1]
    return price * math.exp(slope * (to - t))


@law("by-doublings")
def by_doublings(known, to):
    t, price = known.main[-1]
    made = known.lines["made:" + known.name]
    share = fits.straight([math.log(q) for _, q in made], [math.log(p) for _, p in known.main])[1]
    before = [p for p in made[:-1] if p[0] <= t - (to - known.clock)]
    t0, q0 = before[-1] if before else made[0]
    pace = (math.log(made[-1][1]) - math.log(q0)) / (t - t0)          # of ln(all ever made), over a stretch as long as the way ahead
    return price * math.exp(share * pace * (to - t))


NOTE = ("Most curves of the database end before 1990 or soon after: only 12 things meet a clock, and from 2010 on solar modules stand alone. 29 of the 84 "
        "forecasts are solar (20 for a watt of module, 9 for a kWh, Photovoltaics_2), and the lead of by-doublings comes from them: without both lines it "
        "has 0.98. Batteries are missing: the series behind a study of 2021 lie in an open archive under terms of their own (doi 10.7910/DVN/9FEJ7C), which "
        "could not be opened from here.")
