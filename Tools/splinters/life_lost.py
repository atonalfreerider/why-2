#!/usr/bin/env python3
"""Writes Assets/Resources/Data/life_lost.json: the great branches of life that ended.

The tree of life (TimetreeOfLife2009.txt) holds only families that live today. These are the best known of the others, each with
the time it lived, how many species (or genera, where only those are counted) are known from it, and the clade of
life_clades.json it stands beside in the tree. Every value has its source; `beside` is a judgement where the comment says so.

Offline and deterministic: python3 Tools/splinters/life_lost.py
"""
import json
import pathlib

WIKI = "https://en.wikipedia.org/wiki/"

GROUPS = [
    # the first and last assemblages date to about 575 and 539 million years ago; 70 genera are known from the White Sea one.
    # what they were is open: they stand beside the cnidarians, the simplest animals of the tree with a body of layers
    dict(id="ediacarans", name="First large bodies", beside="cnidarians", start=575, end=538.8, known=70, known_as="genera",
         blurb="Soft quilted bodies up to a metre long, before there were shells, eyes or teeth. They vanished as the first hunters appeared.",
         sources=["https://pmc.ncbi.nlm.nih.gov/articles/PMC9674242/", WIKI + "End-Ediacaran_extinction"]),
    dict(id="trilobites", name="Trilobites", beside="crustaceans", start=521, end=251.9, known=22000, known_as="species",
         blurb="Armoured sea animals, among the first to see with eyes. They lived for 270 million years, longer than the dinosaurs, "
               "and ended in the Great Dying.",
         sources=["https://www.amnh.org/research/paleontology/invertebrate-paleontology/trilobites"]),
    dict(id="sea_scorpions", name="Sea scorpions", beside="spiders", start=467.3, end=251.9, known=250, known_as="species",
         blurb="Hunters with claws, relatives of the spiders; the largest grew longer than a person. They ended in the Great Dying or shortly before it.",
         sources=[WIKI + "Eurypterid"]),
    # the split from the other jawed fish lies before the oldest fossils: beside the sharks, the outermost jawed fish of the tree
    dict(id="armoured_fish", name="Armoured fish", beside="sharks_rays", start=439, end=358.9, known=335, known_as="genera",
         blurb="The first fish with jaws ruled the Devonian seas under plates of bone. They ended with the Devonian.",
         sources=["https://ui.adsabs.harvard.edu/abs/2010AREPS..38..523Y", WIKI + "Placoderm"]),
    dict(id="ammonites", name="Ammonites", beside="cephalopods", start=409, end=66, known=10000, known_as="species",
         blurb="Relatives of the squids in coiled shells. They came through three mass extinctions by a hair, and not through the asteroid's.",
         sources=[WIKI + "Ammonoidea"]),
    # 14 genera in one revision, without the Russian ones: a lower bound
    dict(id="gorgonopsians", name="Mammals' early kin", beside="mammals", start=270, end=251.9, known=14, known_as="genera",
         blurb="Sabre-toothed hunters on our own side of the tree, the top of the food chain on land until the Great Dying. "
               "Small burrowing relatives of theirs came through; the mammals descend from those.",
         sources=[WIKI + "Gorgonopsia"]),
    dict(id="dinosaurs", name="Dinosaurs", beside="birds", start=233.23, end=66, known=1000, known_as="species",
         blurb="They rose in the room the Great Dying had left and held the land for over 130 million years. One small feathered branch came "
               "through the asteroid: the birds.",
         sources=[WIKI + "Dinosaur", WIKI + "List_of_dinosaur_genera"]),
    dict(id="pterosaurs", name="Flying reptiles", beside="birds", start=228, end=66, known=130, known_as="genera",
         blurb="The first animals with a backbone to fly under their own power, some as wide as a small aeroplane.",
         sources=["https://www.nhm.ac.uk/discover/the-truth-about-pterosaurs.html", WIKI + "Pterosaur"]),
    dict(id="plesiosaurs", name="Sea reptiles", beside="crocodilians", start=203, end=66, known=100, known_as="species",
         blurb="Long-necked swimmers with four paddles, hunters of the Jurassic and Cretaceous seas.",
         sources=[WIKI + "Plesiosaur"]),
]


def main():
    root = pathlib.Path(__file__).resolve().parents[2]
    clades = {c["id"] for c in json.loads((root / "Assets/Resources/Data/life_clades.json").read_text(encoding="utf-8"))["clades"]}
    for g in GROUPS:
        assert g["beside"] in clades, g["id"]
        assert g["start"] > g["end"] > 0 and g["known"] > 0 and g["sources"], g["id"]
    out = {
        "about": "Branches of life that ended (Tools/splinters/life_lost.py). start, end: million years ago. known: species or genera known.",
        "groups": [dict(id=g["id"], name=g["name"], beside=g["beside"], start=g["start"], end=g["end"], known=g["known"],
                        knownAs=g["known_as"], blurb=g["blurb"], sources=g["sources"]) for g in GROUPS],
    }
    path = root / "Assets/Resources/Data/life_lost.json"
    path.write_text(json.dumps(out, ensure_ascii=False, separators=(",", ":")) + "\n", encoding="utf-8")
    print(path, len(GROUPS), "groups", path.stat().st_size, "bytes")


if __name__ == "__main__":
    main()
