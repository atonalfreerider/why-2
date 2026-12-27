"""Mendeleev's table: what does a hidden element weigh, how dense is it, at what warmth does it melt, if only its neighbours are known?"""
import json
import math
import pathlib

from clock import law

HERE = pathlib.Path(__file__).resolve().parent
PROPERTIES = ("weight", "density", "melt")

SOURCES = [
    dict(what="atomic weight, density, melting point", source="PubChem periodic table (NIH)", url="https://pubchem.ncbi.nlm.nih.gov/periodic-table/",
         licence="public domain", read="2026-12-27"),
    dict(what="density of the liquid at its boiling point, for the elements that are gases", source="Wikipedia element infoboxes",
         url="https://en.wikipedia.org/wiki/Template:Infobox_nitrogen", licence="bare facts (the pages are CC BY-SA 4.0)", read="2026-12-27")]
CHANGES = [
    dict(what="the table is the long one: La under Y, Ce to Lu a stretch of period 6 with thorium to lawrencium below them; left and right are "
              "the proton numbers one less and one more within the period, also across the gap of the printed table",
         why="the plan does not say which shape of table", seen_score=False),
    dict(what="densities of astatine, melting points of astatine and francium and all densities and melting points from fermium on are left out",
         why="never measured: estimates and predictions", seen_score=False)]
NOTE = ("A table case, so no clock: 1871 is only the name. Elements that do not last carry the weight of one long-lived kind of atom, and those beyond "
        "lead stand as neighbours below. 'table' wins at the melting point (0.27 against 0.38), not at density or weight; without the weights it "
        "would win over all (0.88). For weights the mean of the four lies too high, because the rows grow longer downward: 11 for lithium, which "
        "weighs 7. 'by-weight' uses the hidden weight to find the element's place in the order, but that does not decide the case: tried in the "
        "check with the order of proton numbers, which gives nothing away, it does even better (0.148 instead of 0.170).")

LAST = {1: 2, 2: 10, 3: 18, 4: 36, 5: 54, 6: 86, 7: 118}


def cell(z):
    """(period, column) in the long table. Columns are the groups 1 to 18, and 'f1' to 'f14' for cerium to lutetium and those below."""
    period = next(p for p, last in LAST.items() if z <= last)
    first = 1 if period == 1 else LAST[period - 1] + 1
    k = z - first + 1
    if period == 1:
        return period, 1 if z == 1 else 18
    if period in (2, 3):
        return period, k if k <= 2 else k + 10
    if period in (4, 5):
        return period, k
    if k <= 3:
        return period, k
    return period, f"f{k - 3}" if k <= 17 else k - 14


def data():
    els = {e["z"]: e for e in json.loads((HERE / "data/elements.json").read_text(encoding="utf-8"))["elements"]}
    at = {cell(z): z for z in els}
    items = []
    for p in PROPERTIES:
        have = {z: e[p] for z, e in els.items() if e[p] is not None}
        order = sorted(have, key=lambda z: (els[z]["weight"], z))
        for z in range(3, 84):
            if z not in have:
                continue
            period, column = cell(z)
            beside = [n for n in (z - 1, z + 1) if n in els and cell(n)[0] == period]
            near = [n for n in beside + [at.get((period - 1, column)), at.get((period + 1, column))] if n in have]
            if len(near) < 3:
                continue
            i = order.index(z)
            two = [have[n] for n in order[max(i - 1, 0):i] + order[i + 1:i + 2]]
            items.append(dict(name=f"{els[z]['symbol']} {p}", truth=have[z], neighbours=[have[n] for n in near], by_weight=two,
                              others=[v for n, v in have.items() if n != z]))
    return dict(items=items)


@law("table")
def table(item):
    return sum(item["neighbours"]) / len(item["neighbours"])


@law("by-weight")
def by_weight(item):
    return sum(item["by_weight"]) / len(item["by_weight"])


@law("usual")
def usual(item):
    return math.exp(sum(math.log(v) for v in item["others"]) / len(item["others"]))
