"""The warmth of the Earth and the gas that holds it in."""
import json
import math
import pathlib

import numpy as np

import fits
from clock import law

SOURCES = [dict(what="yearly warmth of land and sea above 1951 to 1980", source="NASA GISS, GISTEMP v4",
                url="https://data.giss.nasa.gov/gistemp/tabledata_v4/GLB.Ts+dSST.csv", licence="public domain (United States government)", read="2026-12-27"),
           dict(what="carbon dioxide in the air 1850 to 1958, from ice (smoothed)", source="Law Dome, MacFarling Meure et al. 2006, NOAA Paleoclimatology",
                url="https://www.ncei.noaa.gov/pub/data/paleo/icecore/antarctica/law/law2006.txt", licence="open data of NOAA, to be cited", read="2026-12-27"),
           dict(what="carbon dioxide at Mauna Loa, yearly means from 1959", source="NOAA Global Monitoring Laboratory",
                url="https://gml.noaa.gov/webdata/ccgg/trends/co2/co2_annmean_mlo.txt", licence="public domain (United States government)", read="2026-12-27")]
CHANGES = [dict(what="S is 2.0 at clocks before 1967, 2.3 from 1967, 3.0 from 1979; the middle of the last ten years is clock - 4.5",
                why="the sum as the plan words it, written out", seen_score=False)]
NOTE = ("The early clocks see carbon dioxide from ice that was measured only decades later, and temperatures as NASA has adjusted them today; "
        "a forecaster of 1940 had neither. The gas from ice is a smoothed line and knows a little of the years after the clock; with the single ice points "
        "up to the clock alone the forecast from the gas in the air would miss by 0.14 °C instead of 0.13 °C. What it had wrong was the pace of the gas, not the warmth for each doubling.")

HERE = pathlib.Path(__file__).resolve().parent


def data():
    d = json.loads((HERE / "data/warming.json").read_text())
    return {"main": [(y, x) for y, x in d["warm"]], "co2": [(y, c) for y, c in d["co2"]], "given:co2": [(y, c) for y, c in d["co2"]]}


def warmed(known, to, gas_then):
    gas = dict(known.lines["co2"])
    recent = [x for t, x in known.main if t > known.clock - 10]
    middle = known.clock - 4.5
    then = float(np.interp(middle, list(gas), list(gas.values())))
    S = 3.0 if known.clock >= 1979 else 2.3 if known.clock >= 1967 else 2.0
    return sum(recent) / len(recent) + S * math.log2(gas_then / then)


@law("blanket")
def blanket(known, to):
    gas = dict(known.lines["co2"])
    now = gas[known.clock]
    return warmed(known, to, now + (now - gas[known.clock - 10]) / 10 * (to - known.clock))


@law("blanket-given-gas")
def blanket_given_gas(known, to):
    return warmed(known, to, dict(known.lines["given:co2"])[to])


@law("thirty-year-line")
def thirty_year_line(known, to):
    p = [(t, x) for t, x in known.main if t > known.clock - 30]
    a, b = fits.straight([t for t, _ in p], [x for _, x in p])
    return a + b * to
