"""Great earthquakes: how many of size 7 or more in each year from 1918."""
import json
import pathlib

from clock import law

SOURCES = [dict(what="earthquakes of magnitude 7 or more in each year, 1918 to 2025", source="USGS, ANSS Comprehensive Earthquake Catalog",
                url="https://earthquake.usgs.gov/fdsnws/event/1/count?minmagnitude=7&eventtype=earthquake", licence="public domain (United States government)",
                read="2026-12-27")]
CHANGES = []
NOTE = ("Sizes before the 1960s are less sure and were reckoned in several ways, which the counts carry along. "
        "The last ten years and the usual level lie within 4 of 100 of each other: by the plan's own rule a draw. The usual level was nearer at the clocks up "
        "to 1985, the last ten years from 1990 on, when the yearly number in this catalogue rose from about 11 to about 15.")

HERE = pathlib.Path(__file__).resolve().parent


def data():
    return {"main": [(y, n) for y, n in json.loads((HERE / "data/quakes.json").read_text())]}


def mean(points):
    return sum(x for _, x in points) / len(points)


@law("last-decade")
def last_decade(known, to):
    return mean(known.main[-10:])


@law("owed")
def owed(known, to):
    return 2 * mean(known.main) - mean(known.main[-10:])
