"""Beaks after the drought: the lead of the survivors times the share that is passed on."""
import json
import pathlib

from clock import law

DATA = pathlib.Path(__file__).resolve().parent / "data" / "finches.json"
CHANGES = [
    dict(what="beak size and beak shape of two finches (ten episodes), not beak, wing and weight", seen_score=False,
         why="Grant and Grant 1995 (Evolution 49: 241), with wing and weight, is closed (refused without a login). The authors' open table "
         "(figure 7.5 of their book, thirteen episodes) has beak size and shape too, and no leads"),
    dict(what="h2 S is taken as the authors' own foretold value, read off figure 3 of Grant and Grant 2002; not reckoned here from S and h2", seen_score=False,
         why="the paper gives the heritabilities only as 0.5 to 0.9. Figure 3 shows foretold and seen at once, so the ending was in sight"),
    dict(what="for all-of-it the lead S is read off the bars of figure 2; before, it was the foretold value divided by 0.855 for every trait", seen_score=True,
         why="found by a second helper: S is printed, and the caption of figure 3 says which bars were used. Foretold over lead is 0.65 to 0.67 for "
         "scandens and 0.8 to 1.1 for fortis, so one share for all was wrong. breeder against all-of-it goes from 0.96 to 0.88, the winner stays"),
]
SOURCES = [dict(what="lead, foretold and seen response of beak size and shape, ten episodes", source="Grant and Grant 2002, Science 296: 707, figures 2 and 3",
                url="https://faculty.sites.iastate.edu/fjanzen/files/inline-files/Grant.pdf", licence="bare numbers read from a paper's figures",
                read="2026-12-27"),
           dict(what="foretold and seen for thirteen episodes, only to check the readings", source="Grant and Grant, 40 Years of Evolution, data of figure 7.5",
                url="https://doi.org/10.5061/dryad.g6g3h", licence="CC0", read="2026-12-27")]


def data():
    return {"items": [dict(name=i["name"], truth=i["seen"], foretold=i["foretold"], lead=i["lead"]) for i in json.loads(DATA.read_text())["items"]]}


@law("breeder")
def breeder(item):
    return item["foretold"]


@law("stays")
def stays(item):
    return 0.0


@law("all-of-it")
def all_of_it(item):
    return item["lead"]


NOTE = ("The foretold values are the authors' own, published in 2002 beside the seen ones: this shows how the law did in their hands, not a forecast "
        "made here. That it beats all-of-it hangs on one episode, scandens after 1976 and 1977 (without it 1.00). For fortis in 1985 the foretold "
        "value is larger than the printed lead, so the authors may have added the small leads of 1984; then the ratio is 0.91, a draw.")
