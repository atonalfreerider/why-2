"""380,000 years after the start: how far apart will galaxies like to stand today? In million parsecs, times h."""
import functools
import importlib.util
import json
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
        spec = importlib.util.spec_from_file_location("ring_book", HERE.parents[1] / "eras" / f"{era}.py")
        mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)
    finally:
        core.LAWS, core.CHECKS, core.CURVES = kept
    return mod


FIRST = book("first-minutes")
# Planck 2018 (first light), as in the book: rate h, all matter and ordinary matter times h^2, the moment the gas let go of the light
H, WM, WB, Z_DRAG = 0.6736, 0.1430, 0.02237, 1059.94

SOURCES = [dict(what="h times the length of the ring, from galaxies and quasars alone", source="DESI DR2 (arXiv:2503.14738), equation 17",
                url="https://arxiv.org/abs/2503.14738", licence="a number from a paper (fact)", read="2026-12-27"),
           dict(what="the laws' numbers: h, matter, ordinary matter, the moment of the ring", source="Planck 2018 results VI, Table 2",
                url="https://arxiv.org/abs/1807.06209", licence="numbers from a paper's table (facts)", read="2026-12-27")]
CHANGES = [
    dict(what="'light' and 'without-dark-matter' are reckoned to the same moment as 'sound' (z = 1059.94); without dark matter that moment is not shifted",
         why="the plan says 'by then' and 'the same'", seen_score=False),
    dict(what="'before the light broke free' is taken as the moment when the gas was let go by the light (z = 1059.94, as in the book), not as the slightly "
              "earlier one when the light itself ran free (z = 1089.92)",
         why="the ring is left in the gas. Listed in the check; to the earlier moment 'sound' would give 97.2 instead of 99.0, a miss of 0.044 instead "
             "of 0.026", seen_score=False)]
NOTE = ("One measured number. It comes from the galaxies alone (no first light in it), so the test is fair; it is read under the usual model of "
        "space (flat, dark energy constant), which DESI itself now doubts a little. 'sound' is 2.5 in 100 too short, 3.5 times DESI's own error (0.73): "
        "nearest by far, but not exact. Its h and its matter are read from the same ripple in the first light, under the same model.")


def data():
    return json.loads((HERE / "data/galaxy-ring.json").read_text(encoding="utf-8"))


@functools.lru_cache(maxsize=None)
def sound_run(wm):
    return FIRST.sound_horizon(Z_DRAG, H, wm, WB) * H


@law("sound")
def sound(item):
    return sound_run(WM)


@law("without-dark-matter")
def without_dark_matter(item):
    return sound_run(WB)


@law("light")
def light(item):
    # how far light itself could have run by then, in today's measure: c times the integral of da / (a^2 H), as for sound but at the speed of light
    far = FIRST.integrate(lambda a: FIRST.c / (a * a * FIRST._hubble(1 / a - 1, H, WM)), 1e-9, 1 / (1 + Z_DRAG), 2000) / FIRST.Mpc
    return far * H
