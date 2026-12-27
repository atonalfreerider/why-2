"""Looking back along the light: how warm was the sky, seen from far galaxies, when their light set out?"""
import json
import pathlib

from clock import law

HERE = pathlib.Path(__file__).resolve().parent
T_TODAY = 2.7255                                      # K, Fixsen 2009: measured today, not on the far galaxies

SOURCES = [dict(what="measured warmth of the sky at other times (Extended Data Table 1)", source="Riechers and others 2022, Nature 602, 58",
                url="https://arxiv.org/abs/2202.00693", licence="numbers from a paper's table (facts)", read="2026-12-27")]
CHANGES = [
    dict(what="one value for each cloud of gas, the last corrected reading in the table; upper limits, the range for HFLS3, the value of today and the "
              "second Planck stack (481 clusters chosen by their X-rays, but read from the same maps of the sky as the first) are left out",
         why="the plan does not say which rows; the table repeats some. With the second stack too the ratio stays 0.07", seen_score=False),
    dict(what="the cloud PKS1232+0815 fell out: a first version kept its 10 K of 2000, but the last corrected reading is only 'below 9.4 K'",
         why="found in the check: the rule above was not followed. The ratio was 0.07 before and is 0.07 after", seen_score=True)]
NOTE = ("42 values: 30 from the shadow of galaxy clusters (z below 1.1) and 12 from gas in front of quasars. The clouds lean on a correction "
        "for collisions that two groups make differently: with the other group's numbers for six of them the ratio is 0.09. Planck and SPT clusters "
        "partly overlap.")


def data():
    return json.loads((HERE / "data/sky-warmth.json").read_text(encoding="utf-8"))


@law("stretch")
def stretch(item):
    return T_TODAY * (1 + item["z"])


@law("stays")
def stays(item):
    return T_TODAY
