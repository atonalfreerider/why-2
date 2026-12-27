"""Kinds of animals in the sea: three curves fitted to the count of genera."""
import functools
import json
import pathlib

import fits
from clock import law

DATA = pathlib.Path(__file__).resolve().parent / "data" / "sea-life.json"
CHANGES = [
    dict(what="seven old ages that stand upside down in the package's table are turned round: 2,426 genera get their whole range, 999 of them are counted "
         "for the first time (thirteen stages change; Stage 3 of the Cambrian has 953 genera, not 249)", seen_score=True,
         why="found by a second helper, and reported to the package by others (issue 4 of its repository): oldest and youngest stage were exchanged, so "
         "these ranges had no length. stays won before and after; "
         "last-pace went from 1.50 to 1.42, limit 1.57 to 1.59, doubling 2.10 to 1.98, feeds-itself 2.11 to 2.66"),
]
SOURCES = [dict(what="marine genera alive in each of 102 stages", source="Sepkoski 2002, compendium of marine animal genera, "
                "as the R package sepkoski 0.0.1 (L. A. Jones)",
                url="https://cran.r-project.org/package=sepkoski", licence="package GPL-3 or later; here only counts made from it", read="2026-12-27")]


def data():
    return {"main": [tuple(p) for p in json.loads(DATA.read_text())["main"]]}


@functools.lru_cache(maxsize=None)
def fitted(name, clock, kind, points):
    p = list(points)
    return fits.doubling(p)[0] if kind == "doubling" else fits.limit(p)[0] if kind == "limit" else fits.feeds_itself(p)[0]


@law("doubling")
def doubling(known, to):
    return fitted(known.name, known.clock, "doubling", tuple(known.main))(to)


@law("limit")
def limit(known, to):
    return fitted(known.name, known.clock, "limit", tuple(known.main))(to)


@law("feeds-itself")
def feeds_itself(known, to):
    return fitted(known.name, known.clock, "feeds-itself", tuple(known.main))(to)


NOTE = ("Counted by range from the package's list of genera, so a gap in the finds is filled with the help of later ones. The package's own total_counts "
        "are not used: they count a genus also in the stage after its end; with them stays wins as well. Old ages that are broader than today's stages are "
        "spread over both, which lifts the early points.")
