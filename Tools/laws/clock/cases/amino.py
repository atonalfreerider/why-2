"""What was in the dust of Bennu: each amino acid beside glycine."""
import json
import math
import pathlib

from clock import law

SOURCES = [dict(what="amino acids in Bennu, Murchison, Tarda and Orgueil", source="Glavin and others 2025, Nature Astronomy, Extended Data Table 3",
                url="https://pmc.ncbi.nlm.nih.gov/articles/PMC11842271/", licence="CC BY 4.0", read="2026-12-27"),
           dict(what="free energy of making each amino acid, and the fall of 31.3 kJ", source="Higgs and Pudritz 2009, table 2 (after Amend and Shock 1998)",
                url="https://arxiv.org/abs/0904.0402", licence="bare facts", read="2026-12-27")]
CHANGES = [
    dict(what="Each amount is twice the right-handed (D) half, for Bennu and for the older meteorites alike; glycine is the total.",
         why="The plan does not say. The left-handed halves hold what life on Earth may have added, and several are only upper limits. The book of laws "
             "does the same.", seen_score=False),
    dict(what="The older meteorites are Murchison, Tarda and Orgueil; the asteroid Ryugu in the same table is left out. A value below the limit or not "
              "measured is left out of the mean.", why="The plan says meteorites; Ryugu is not one.", seen_score=False),
    dict(what="Seven amino acids: Ala, Asp, Glu, Ser, Val, Leu, Ile. Glycine itself, threonine (below the limit in Bennu) and proline (not in the table) "
              "are not asked.", why="No truth to compare with, or 1 by definition.", seen_score=False)]

NOTE = ("Seven items only, and the older stones are three meteorites (for leucine and isoleucine only Murchison). The cost law gets the order of all "
        "seven right but stands too high for every one. The winner hangs on how the amounts are read: with both halves added up, the limits taken as "
        "values, the cost law is the nearer one (mean miss 0.73 against 1.11). Twice the D half is kept because four of Bennu's seven L halves are only "
        "limits.")

COST = dict(Gly=80.49, Ala=113.66, Asp=146.74, Glu=172.13, Ser=173.73, Val=178.00, Leu=205.03, Ile=213.93)          # kJ/mol, printed 2009


def data():
    d = json.loads((pathlib.Path(__file__).parent / "data" / "amino.json").read_text())
    items = []
    for name, v in d["d_half"].items():
        ratio = [None if x is None else 2 * x / g for x, g in zip(v, d["glycine"])]
        items.append(dict(name=name, truth=ratio[0], cost=COST[name], older=[r for r in ratio[1:] if r is not None]))
    return dict(items=items)


@law("cost")
def cost(item):
    return math.exp(-(item["cost"] - COST["Gly"]) / 31.3)


@law("older-stones")
def older_stones(item):
    return math.exp(sum(math.log(r) for r in item["older"]) / len(item["older"]))


@law("equal")
def equal(item):
    return 1.0
