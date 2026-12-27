"""One second after the start: how much of all ordinary stuff will be helium twenty minutes later?"""
import functools
import importlib.util
import json
import math
import pathlib
import sys

from clock import law

HERE = pathlib.Path(__file__).resolve().parent


def book(era):
    """One era of the book of laws, loaded at import. The book refuses a law twice, so it gets an empty register and the old one is put back."""
    sys.path.insert(1, str(HERE.parents[1]))
    import core
    kept = core.LAWS, core.CHECKS, core.CURVES
    core.LAWS, core.CHECKS, core.CURVES = {}, {}, {}
    try:
        spec = importlib.util.spec_from_file_location("helium_book", HERE.parents[1] / "eras" / f"{era}.py")
        mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)
    finally:
        core.LAWS, core.CHECKS, core.CURVES = kept
    return mod


FIRST = book("first-minutes")
DM = 1.293                                            # MeV, how much heavier the neutron is than the proton (as the plan gives it)

SOURCES = [dict(what="share of helium in the first gas", source="Aver and others 2026, LBT Yp Project IV", url="https://arxiv.org/abs/2601.22238",
                licence="a number from a paper (fact)", read="2026-12-27"),
           dict(what="the law's numbers: life of the neutron, neutrinos, nucleons for each particle of light", source="Particle Data Group 2025, "
                "Big Bang Nucleosynthesis", url="https://pdg.lbl.gov/2025/reviews/rpp2025-rev-bbang-nucleosynthesis.pdf",
                licence="numbers from a review (facts)", read="2026-12-27")]
CHANGES = [dict(what="the three neutrinos count as 3.044 (they get a little of the warmth when electrons and positrons vanish), as the book has it",
                why="the plan says 'three neutrinos' and 'the book's helium-fraction'; with 3.0 the miss is 0.010 instead of 0.007", seen_score=False)]
NOTE = ("One measured number, so this case can only say how far off each reckoning is, not how often. 'race' is the book's full reckoning "
        "(helium-fraction: rates of neutron and proton followed step by step), which the book says comes out 1 in 100 below the full codes. "
        "Its 700 steps flatter it a little: with 5,600 it gives 0.2434 instead of 0.2440 (an own reckoning in the check: 0.2432). "
        "The light for each particle is not from the laboratory: it is read from the first light, which set out 380,000 years after this clock.")


def data():
    return json.loads((HERE / "data/helium.json").read_text(encoding="utf-8"))


def all_into_helium(n_over_p):
    return FIRST.helium_from_ratio(n_over_p)


@functools.lru_cache(maxsize=1)
def worked_through():
    # The book's defaults, all printed by the Particle Data Group (2025). Life of the neutron 878.4 s: from the laboratory. Three neutrinos, which count
    # as 3.044: from theory. 6.104e-10 nucleons for each particle of light: from the first light (Planck 2018) with the helium left free, so nothing is
    # taken from what is asked. It is younger than the clock, but the share hangs little on it: ten times more light gives 0.214, a tenth of it 0.263
    return FIRST.nucleosynthesis(eta=6.104e-10, tau_n=878.4, n_nu=3.044)[0]


@law("race")
def race(item):
    return worked_through()


@law("balance-kept")
def balance_kept(item):
    return all_into_helium(math.exp(-DM / 0.07))


@law("as-it-stands")
def as_it_stands(item):
    return all_into_helium(math.exp(-DM / 0.86))
