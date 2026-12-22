#!/usr/bin/env python3
"""The human family and how it spread: writes Assets/Resources/Data/peoples.json (read by Assets/Scripts/Peoples).

  species   Every hominin the views draw: the span of its fossils, its mean brain size, its height, and where it stands in the two
            views (lane: its distance from our line, outward; aside: the same in prehistory, east of Africa's line). `part` is when it left
            its parent; for a species on our line (`on`), when our brain outgrew its own: from there it stays behind at its level. `label`
            moves a name from its usual place (above the end of a line, above a head). `small`: named from close only; a body, left out
            where a tall screen has no room. `meets`: the people it had children with, and when.
  trunk     Our own line's brain size through time, through the species closest to it.
  peoples   Homo sapiens leaving Africa, from west to east (the order of Data/civilizations.json): when each people left the one before
            it, when it had settled, how many millions it was, and the share of Neanderthal and Denisovan ancestry it carries on.
  tries     Early steps out of Africa that left no line to anyone alive.
  marks     Things people could do, each an object standing where and when it was first found.
  shapes    The marks' outlines and points, drawn by hand here.

Measured: the spans, brain sizes, heights and arrival dates, each with its source in `refs` (a key of `sources`). Where scientists
disagree the entry says so in `debated`. Judged here, never measured: which species stands on our line, the joins between species, when a
people left the one before it (unless `refs` names a source), the lanes, and the bodies' proportions other than height, arm length and brain
size. Everything is offline and deterministic.

    python3 Tools/peoples/build.py
"""
import json
import math
import os
import random

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets/Resources/Data/peoples.json")

SI = "https://humanorigins.si.edu/evidence/human-fossils/species/"
SOURCES = {
    "si_sahelanthropus": SI + "sahelanthropus-tchadensis",
    "si_orrorin": SI + "orrorin-tugenensis",
    "si_kadabba": SI + "ardipithecus-kadabba",
    "si_ramidus": SI + "ardipithecus-ramidus",
    "si_anamensis": SI + "australopithecus-anamensis",
    "si_afarensis": SI + "australopithecus-afarensis",
    "si_africanus": SI + "australopithecus-africanus",
    "si_garhi": SI + "australopithecus-garhi",
    "si_sediba": SI + "australopithecus-sediba",
    "si_aethiopicus": SI + "paranthropus-aethiopicus",
    "si_boisei": SI + "paranthropus-boisei",
    "si_robustus": SI + "paranthropus-robustus",
    "si_habilis": SI + "homo-habilis",
    "si_rudolfensis": SI + "homo-rudolfensis",
    "si_erectus": SI + "homo-erectus",
    "si_heidelbergensis": SI + "homo-heidelbergensis",
    "si_neanderthal": SI + "homo-neanderthalensis",
    "si_naledi": SI + "homo-naledi",
    "si_floresiensis": SI + "homo-floresiensis",
    "si_sapiens": SI + "homo-sapiens",
    # mean brain sizes: one table for all it covers (Monson, Weitz and Brasil 2026, mostly after Holloway et al. 2004) ...
    "monson2026": "https://www.mdpi.com/2673-9461/6/2/12",
    # ... and Robson and Wood 2008, table 7, for the three it does not (Sahelanthropus, H. rudolfensis, H. ergaster)
    "robson2008": "https://pmc.ncbi.nlm.nih.gov/articles/PMC2409099/",
    "chimp_height": "https://animaldiversity.org/accounts/Pan_troglodytes",
    "human_height": "https://ourworldindata.org/human-height",
    "sahel_walk": "https://www.smithsonianmag.com/smart-news/new-fossil-analysis-suggests-this-seven-million-year-old-primate-walked-on-two-legs-potentially-making-it-the-oldest-known-human-ancestor-180987947/",
    "luzon2010": "https://hal.archives-ouvertes.fr/hal-03227101",
    "luzon_nhm": "https://nhm.ac.uk/discover/homo-luzonensis-small-ancient-human-species-philippines.html",
    "harbin": "https://www.nationalgeographic.com/history/article/controversial-dragon-man-skull-confirmed-to-be-a-denisovan",
    "denisova25": "https://www.sci.news/genetics/denisova-25-genome-14459.html",
    "baishiya": "https://pmc.ncbi.nlm.nih.gov/articles/pmid/38961285",
    "prufer2014": "https://pmc.ncbi.nlm.nih.gov/articles/PMC4031459",
    "iasi2024": "https://www.eurekalert.org/news-releases/1067555",
    "fu2014": "https://pmc.ncbi.nlm.nih.gov/articles/PMC4753769",
    "denisova_papua": "https://www.nationalgeographic.com/science/article/enigmatic-human-relative-outlived-neanderthals",
    "one_exit": "https://www.sciencenews.org/article/single-exodus-africa-gave-rise-todays-non-africans",
    "misliya": "https://pubmed.ncbi.nlm.nih.gov/29371468/",
    "levant120": "https://www.nationalgeographic.com/science/article/childs-grave-is-the-oldest-human-burial-found-in-africa",
    "ranis": "https://www.nature.com/articles/s41586-023-06923-7",
    "fahien": "https://www.shh.mpg.de/1725622/bow-and-arrrow-roberts",
    "sulawesi": "https://pubmed.ncbi.nlm.nih.gov/38961284/",
    "timpuseng": "https://press-files.anu.edu.au/downloads/press/n4569/html/ch04.xhtml",
    "muna2026": "https://www.aljazeera.com/news/2026/1/22/worlds-oldest-cave-art-discovered-in-indonesias-muna-island",
    "tampaling": "https://pmc.ncbi.nlm.nih.gov/articles/PMC10264382/",
    "sahul": "https://uuac.utah.edu/publications/oconnell_8-2018.php",
    "schina": "https://pmc.ncbi.nlm.nih.gov/articles/PMC7923607",
    "siberia": "https://www.journals.uchicago.edu/doi/10.1086/694420",
    "owid_regions": "https://ourworldindata.org/grapher/population-regions-with-projections",
    "owid_countries": "https://ourworldindata.org/grapher/population",
    "beringia": "https://researchonline.ljmu.ac.uk/id/eprint/7887/",
    "whitesands": "https://news.arizona.edu/news/earliest-evidence-humans-americas-confirmed-new-u-study",
    "batanes": "https://www.journals.uchicago.edu/doi/10.1086/658181",
    "kokiselei": "https://www.doi.org/10.1038/NATURE10372",
    "gesher": "https://www.wikipedia.org/wiki/Control_of_fire",
    "mtoto": "https://www.nature.com/articles/s41586-021-03457-8",
    "sibudu": "https://www.cambridge.org/core/journals/antiquity/article/abs/indications-of-bow-and-stonetipped-arrow-use-64-000-years-ago-in-kwazulunatal-south-africa/89AF638BE5E64CEAC63363EFDD4D5E8F",
    "ohalo": "https://pmc.ncbi.nlm.nih.gov/articles/PMC4511808",
    "pinarbasi": "https://www.ox.ac.uk/news/2026-03-25-oldest-genetic-evidence-domestic-dogs-identified-europe-and-t-rkiye",
}

M, K = 1e6, 1e3

# Head in side view, metres from the ear canal: vertex height; occiput, forehead, brow, bridge, nose, mouth, chin, jaw (x ahead, y up);
# half width. Drawn after the skulls' published side views: judged.
HEADS = {
    "sahelanthropus": [.073, -.066, .018, .044, .052, .079, .034, .074, .014, .090, -.012, .110, -.047, .103, -.092, .056, -.106, .056],
    "ardipithecus": [.070, -.062, .018, .044, .050, .068, .031, .068, .012, .094, -.014, .119, -.048, .108, -.092, .056, -.104, .053],
    "afarensis": [.080, -.070, .018, .052, .055, .074, .034, .071, .014, .096, -.014, .117, -.050, .106, -.096, .054, -.108, .058],
    "boisei": [.090, -.074, .018, .050, .056, .082, .036, .078, .014, .098, -.026, .112, -.056, .098, -.106, .044, -.112, .072],
    "habilis": [.092, -.078, .022, .060, .062, .082, .036, .077, .016, .101, -.018, .110, -.049, .098, -.092, .050, -.102, .062],
    "erectus": [.104, -.100, .014, .074, .066, .103, .040, .094, .018, .121, -.018, .113, -.048, .096, -.092, .048, -.102, .070],
    "heidelbergensis": [.119, -.102, .022, .086, .076, .111, .044, .100, .020, .130, -.018, .116, -.047, .092, -.090, .044, -.097, .075],
    "neanderthal": [.117, -.110, .026, .088, .074, .108, .043, .101, .020, .138, -.018, .121, -.047, .091, -.089, .044, -.096, .078],
    "sapiens": [.125, -.096, .034, .097, .070, .100, .042, .094, .022, .120, -.018, .103, -.046, .095, -.086, .046, -.097, .073],
    "floresiensis": [.081, -.072, .018, .056, .055, .074, .034, .070, .015, .091, -.015, .101, -.046, .088, -.088, .046, -.099, .057],
}


def body(head, hip, arms, girth, lean, crouch, belly, funnel, neck, hand, foot, grip=0):
    """Proportions of a walking body: hip height and hand and foot length over height, arm over leg (the intermembral index / 100:
    ours 0.72 and a chimpanzee's 1.06, Fleagle 2017), girth against ours, degrees of lean and bent knees, belly, a chest wide below
    (0..1), the neck's forward carriage (0..1), a big toe that still grips."""
    return dict(head=HEADS[head], hip=hip, arms=arms, girth=girth, lean=lean, crouch=crouch, belly=belly, funnel=funnel, neck=neck,
                hand=hand, foot=foot, grip=grip)


# id, label, Latin name, fossils from .. to (years ago), brain (cm3), height (cm; 0 unknown), parent ("" = our line), when it parts,
# lane beside our line (hominins view), place west to east in prehistory (rank; None: not there), body and when it stands, more
SPECIES = [
    dict(id="sahelanthropus", name="Sahelanthropus", latin="Sahelanthropus tchadensis", start=7.0 * M, end=6.0 * M, brain=365, height=120,
         lane=0, part=6.9 * M, stands=6.45 * M, on=1, body=body("sahelanthropus", .455, .95, .98, 13, 15, .55, .75, .75, .150, .180, 1),
         blurb="An ape from Chad, near the time our line and the chimpanzees' parted. Its brain was a quarter of ours.",
         debated="Whether it walked upright is argued over; its height is taken from chimpanzees, which it resembled in size.",
         refs=dict(span="si_sahelanthropus", brain="robson2008", height="chimp_height", walk="sahel_walk")),
    dict(id="orrorin", name="Orrorin", latin="Orrorin tugenensis", start=6.2 * M, end=5.8 * M, brain=365, height=0, lane=0.5, label="above", part=6.7 * M,
         blurb="Thigh bones from Kenya hint at an upright walk. No skull has been found, so its brain is drawn at an ape's size.",
         debated="Brain size unknown.", refs=dict(span="si_orrorin")),
    dict(id="ardipithecus", name="Ardipithecus", latin="Ardipithecus kadabba and ramidus", start=5.8 * M, end=4.4 * M, brain=300, height=120,
         lane=0, part=5.7 * M, stands=4.42 * M, on=1, small=1, body=body("ardipithecus", .465, .90, 1.0, 9, 11, .55, .70, .60, .150, .180, 1),
         blurb="It walked upright on the ground and still gripped branches with its big toe.",
         refs=dict(span="si_kadabba", spanEnd="si_ramidus", brain="monson2026", height="si_ramidus")),
    dict(id="anamensis", name="Australopithecus anamensis", latin="Australopithecus anamensis", start=4.2 * M, end=3.8 * M, brain=367.5,
         height=0, lane=0.5, part=4.45 * M, small=1, blurb="The likely forerunner of Lucy's species, from the shores of Lake Turkana.",
         refs=dict(span="si_anamensis", brain="monson2026")),
    dict(id="afarensis", name="Lucy", latin="Australopithecus afarensis", start=3.85 * M, end=2.95 * M, brain=457, height=105, lane=0, part=3.3 * M,
         stands=3.18 * M, on=1, body=body("afarensis", .500, .88, .86, 4, 5, .60, .65, .42, .128, .160),
         blurb="Lucy's species walked much as we do, with a brain a third of ours. Women stood about 1.05 metres tall, men 1.5.",
         refs=dict(span="si_afarensis", brain="monson2026", height="si_afarensis")),
    dict(id="africanus", name="Australopithecus", latin="Australopithecus africanus", start=3.3 * M, end=2.1 * M, brain=465,
         height=127, lane=3.2, label="right", part=3.6 * M, blurb="From the caves of South Africa.",
         refs=dict(span="si_africanus", brain="monson2026", height="si_africanus")),
    dict(id="garhi", name="Australopithecus garhi", latin="Australopithecus garhi", start=2.56 * M, end=2.44 * M, brain=450, height=0,
         lane=2.6, part=2.95 * M, small=1, blurb="One skull from Ethiopia, found near bones cut by stone tools.",
         refs=dict(span="si_garhi", brain="monson2026")),
    dict(id="aethiopicus", name="Paranthropus aethiopicus", latin="Paranthropus aethiopicus", start=2.7 * M, end=2.3 * M, brain=410, height=0,
         lane=4.2, part=3.1 * M, small=1, blurb="The first of the big-jawed branch, built to chew tough plants.",
         refs=dict(span="si_aethiopicus", brain="monson2026")),
    dict(id="boisei", name="Paranthropus", latin="Paranthropus boisei", start=2.3 * M, end=1.2 * M, brain=506, height=130, lane=4.7,
         parent="aethiopicus", part=2.42 * M, blurb="Huge jaws and cheek teeth for tough plants. It lived beside early humans for a million years.",
         refs=dict(span="si_boisei", brain="monson2026", height="si_boisei")),
    dict(id="robustus", name="Paranthropus robustus", latin="Paranthropus robustus", start=1.8 * M, end=1.2 * M, brain=530, height=110, lane=4.1,
         parent="aethiopicus", part=2.36 * M, small=1, blurb="The southern cousin of the big-jawed branch.",
         refs=dict(span="si_robustus", brain="monson2026", height="si_robustus")),
    dict(id="sediba", name="Australopithecus sediba", latin="Australopithecus sediba", start=2.0 * M, end=1.95 * M, brain=420, height=130,
         lane=3, parent="africanus", part=2.25 * M, small=1, blurb="Two skeletons from one South African cave. How long the species lived is unknown.",
         refs=dict(span="si_sediba", brain="monson2026", height="si_sediba")),
    dict(id="habilis", name="Homo habilis", latin="Homo habilis", start=2.4 * M, end=1.4 * M, brain=609, height=118, lane=0, part=2.1 * M,
         stands=2.12 * M, on=1, body=body("habilis", .505, .84, .86, 3, 3, .35, .45, .32, .120, .158),
         blurb="The handy one: a small body, a slightly larger brain, and stone tools nearby.",
         refs=dict(span="si_habilis", brain="monson2026", height="si_habilis")),
    dict(id="rudolfensis", name="Homo rudolfensis", latin="Homo rudolfensis", start=1.9 * M, end=1.8 * M, brain=726, height=0, lane=1.5, small=1,
         part=2.25 * M, blurb="A flat-faced early human from Lake Turkana, known mostly from one skull.",
         refs=dict(span="si_rudolfensis", brain="robson2008")),
    dict(id="erectus", name="Homo erectus", latin="Homo erectus", start=1.89 * M, end=110 * K, brain=949, height=165, lane=0, part=1.0 * M, aside=1.05,
         stands=1.0 * M, on=1, body=body("erectus", .532, .73, .95, 2, 0, 0, .05, .16, .110, .155),
         blurb="The first with our build, and the first to leave Africa. It lasted nearly 1.8 million years, six times as long as we have so far.",
         refs=dict(span="si_erectus", brain="monson2026", height="si_erectus")),
    dict(id="heidelbergensis", name="Homo heidelbergensis", latin="Homo heidelbergensis", start=700 * K, end=200 * K, brain=1282, height=166,
         lane=0, part=500 * K, stands=500 * K, on=1, small=1, body=body("heidelbergensis", .528, .72, 1.05, 2, 0, .05, 0, .14, .110, .155),
         blurb="Tall hunters of Africa and Europe, close to the line that led to Neanderthals and to us.",
         debated="The fossils may hold more than one species.",
         refs=dict(span="si_heidelbergensis", brain="monson2026", height="si_heidelbergensis")),
    dict(id="naledi", name="Homo naledi", latin="Homo naledi", start=335 * K, end=236 * K, brain=545, height=144, lane=0.5, parent="erectus", part=900 * K, blurb="Found deep in a South African cave: a brain little bigger than Lucy's, alive when our species began.",
         debated="When its line parted from ours is unknown.", refs=dict(span="si_naledi", brain="monson2026", height="si_naledi")),
    dict(id="neanderthal", name="Neanderthal", latin="Homo neanderthalensis", start=400 * K, end=40 * K, brain=1410, height=160, lane=1.1,
         part=600 * K, aside=0.42, meets="near_east", meetsAt=55 * K, stands=232 * K, body=body("neanderthal", .505, .71, 1.08, 2, 0, .08, 0, .18, .110, .155),
         blurb="Our closest relatives, with brains as large as ours. They met our ancestors, had children with them, and vanished.",
         refs=dict(span="si_neanderthal", brain="monson2026", height="si_neanderthal", part="prufer2014", meets="fu2014", meetsLatest="iasi2024")),
    dict(id="denisovan", name="Denisovans", latin="Denisovans (perhaps Homo longi)", start=200 * K, end=40 * K, brain=1420, height=0, lane=2.2,
         parent="neanderthal", part=430 * K, aside=1.75, meets="australia", meetsAt=46 * K, blurb="Known from a few bones and their genes, which live on in Asia and Oceania.",
         debated="The brain size is that of one skull from Harbin, now assigned to them; the last ones lived 48,000 to 32,000 years ago.",
         refs=dict(span="denisova25", spanEnd="baishiya", brain="harbin", part="prufer2014", meets="denisova_papua")),
    dict(id="luzonensis", name="Homo luzonensis", latin="Homo luzonensis", start=134 * K, end=50 * K, brain=417, height=0, lane=0.5, small=1,
         parent="erectus", part=750 * K, aside=2.2, blurb="Teeth and small bones from a cave in the Philippines.",
         debated="No skull is known: its brain is drawn at the size of its neighbour on Flores. Dates run from 50,000 to about 134,000 years.",
         refs=dict(span="luzon_nhm", spanEnd="luzon2010")),
    dict(id="floresiensis", name="Homo floresiensis", latin="Homo floresiensis", start=100 * K, end=50 * K, brain=417, height=106, lane=0.2, label="left",
         parent="erectus", part=1.02 * M, aside=2.5, stands=52 * K,
         body=body("floresiensis", .480, .86, .84, 4, 4, .35, .45, .34, .130, .185),
         blurb="A metre tall, on the island of Flores until 50,000 years ago. Its brain was a third of ours, yet it made tools.",
         debated="Its ancestors are unknown; a dwarfed Homo erectus is one idea.",
         refs=dict(span="si_floresiensis", brain="monson2026", height="si_floresiensis")),
    dict(id="sapiens", name="Homo sapiens", latin="Homo sapiens", start=300 * K, end=0, brain=1469, height=165, lane=0, stands=62 * K, on=1,
         body=body("sapiens", .530, .72, .93, 1.5, 0, 0, 0, 0, .108, .152),
         blurb="Us: of some twenty kinds of upright ape, the one that is left.",
         refs=dict(span="si_sapiens", brain="monson2026", height="human_height")),
]

# Our line's brain size (years ago, cm3): each species near it at the middle of its span, joined by a curve. The joins are judged.
TRUNK = [(7.4 * M, 365), (6.4 * M, 365), (4.2 * M, 367.5), (3.3 * M, 457), (2.1 * M, 609), (1.6 * M, 764), (1.0 * M, 949), (.5 * M, 1282),
         (.3 * M, 1469)]

# millions of people by region in POP_YEARS (calendar): HYDE 3.3 as published by Our World in Data, for the continents as given there, for
# parts of Asia summed over today's countries. Thousands of years before writing these are reconstructions with wide margins.
POP_YEARS = [-10000, -8000, -5000, -4000, -3000, -2000]
HYDE = {
    "africa": [.228973, .465827, 1.453426, 2.264223, 4.026815, 6.093084],
    "europe": [.481591, .730273, 1.609853, 2.362475, 3.673248, 7.190463],
    # North and South America
    "americas": [1.184755 + 1.097849, 1.731102 + 1.645189, 3.122403 + 3.129050, 3.820490 + 3.910061, 4.686073 + 4.904763, 5.761597 + 6.174712],
    # Turkey, Syria, Lebanon, Israel, Jordan, Iraq, Iran, Saudi Arabia, Yemen
    "near_east": [.202670, .389168, 1.820062, 3.113763, 4.557746, 7.481659],
    # India, Pakistan, Bangladesh, Afghanistan
    "south_asia": [.117647, .461048, 3.075529, 6.074343, 11.663061, 22.291456],
    # Kazakhstan and Mongolia (HYDE counts Russia with Europe)
    "siberia": [.123424, .174302, .298412, .359533, .435240, .530032],
    # Indonesia, Vietnam, Thailand, Myanmar, Cambodia, Laos, Philippines, Malaysia
    "southeast_asia": [.114337, .176575, .359119, .503809, .683502, 1.520389],
    # China and Japan
    "east_asia": [.222513, .615347, 2.834148, 4.716995, 7.851782, 13.071490],
    # with New Guinea, one land with it until the sea rose
    "australia": [.324194, .336313, .388120, .424929, .480144, .562965],
    # the rest of Oceania
    "islands": [.00001, .00001, .0001, .0003, .0006, .000898],
}

# from west to east (the order of Data/civilizations.json). id, name, parent, leaves and has settled (years ago), Histomap place it hands over
# to (0 west .. 1699 east: the middle of the stream or streams that begin there in 1976 BCE; judged beyond them), Neanderthal and Denisovan
# share (percent)
PEOPLES = [
    dict(id="americas", name="The Americas", parent="siberia", leaves=36 * K, settled=22 * K, units=-40, neander=2, denisova=0.1,
         blurb="From Siberia over land now under the sea. Footprints at White Sands are 23,000 to 21,000 years old.",
         debated="Few other sites are as old; most evidence begins about 16,000 years ago.", refs=dict(leaves="beringia", settled="whitesands")),
    dict(id="europe", name="Europe", parent="near_east", leaves=50.5 * K, settled=47 * K, units=111, neander=2, denisova=0,
         blurb="Into the Neanderthals' cold home. The two lived side by side for some thousands of years.", refs=dict(settled="ranis")),
    dict(id="africa", name="Africa", parent="", leaves=300 * K, settled=230 * K, units=624, neander=0, denisova=0,
         blurb="Where everyone comes from. For most of our species' time, everyone lived here.", refs=dict(settled="si_sapiens")),
    dict(id="near_east", name="Near East", parent="africa", leaves=63 * K, settled=56 * K, units=1120, neander=2, denisova=0,
         blurb="The door out of Africa. The people who left here became everyone outside Africa, and met Neanderthals on the way.",
         debated="Estimates for the one great exit run from 72,000 to 50,000 years ago.", refs=dict(leaves="one_exit")),
    dict(id="south_asia", name="South Asia", parent="near_east", leaves=54.8 * K, settled=50.5 * K, units=1402, neander=2, denisova=0,
         blurb="Along the coast to India. Bone arrow points in Sri Lanka are up to 48,000 years old.", refs=dict(settled="fahien")),
    dict(id="siberia", name="Siberia", parent="near_east", leaves=49 * K, settled=45 * K, units=1514, neander=2, denisova=0.1,
         blurb="Mammoth hunters of the northern plains, by 45,000 years ago.", refs=dict(settled="siberia")),
    dict(id="southeast_asia", name="Southeast Asia", parent="south_asia", leaves=54 * K, settled=51.2 * K, units=1580, neander=2, denisova=0.1,
         blurb="By 51,200 years ago people on Sulawesi were painting a pig hunt.",
         debated="Older bones in Laos, up to 86,000 years, may be from people who left no line to us.", refs=dict(settled="sulawesi", older="tampaling")),
    dict(id="east_asia", name="China", parent="southeast_asia", leaves=48.5 * K, settled=45.5 * K, units=1628, neander=2, denisova=0.1,
         blurb="Settled between 50,000 and 45,000 years ago.", refs=dict(settled="schina", mixing="iasi2024")),
    dict(id="australia", name="Australia", parent="southeast_asia", leaves=52.5 * K, settled=50 * K, units=1770, neander=2, denisova=4,
         blurb="Across open sea to a new continent. Its first peoples carry the most Denisovan ancestry.",
         debated="One site is claimed to be 65,000 years old; most evidence begins 54,000 to 43,000 years ago.",
         refs=dict(settled="sahul", mixing="denisova_papua")),
    dict(id="islands", name="Pacific islands", parent="east_asia", leaves=5.6 * K, settled=4.4 * K, units=1840, neander=2, denisova=2,
         blurb="Farmers and sailors from Taiwan reach the Philippines by 4,000 years ago, then island after island.",
         refs=dict(settled="batanes")),
]
for _p in PEOPLES:
    _p["millions"] = HYDE[_p["id"]]
    _p["refs"]["millions"] = "owid_regions" if _p["id"] in ("africa", "europe", "americas") else "owid_countries"

TRIES = [
    dict(id="misliya", name="First steps out", parent="africa", leaves=196 * K, end=177 * K, aside=0.17,
         blurb="A jaw from Misliya Cave in Israel, 194,000 to 177,000 years old. These people left no line to anyone alive.",
         refs=dict(span="misliya")),
    dict(id="skhul", name="", parent="africa", leaves=122 * K, end=92 * K, aside=0.21,
         blurb="People buried their dead in caves of the Levant from about 120,000 years ago, then disappear from there.",
         refs=dict(span="levant120")),
]

# id, name, years ago, view, the line it stands on, blurb
MARKS = [
    dict(id="hand_axe", name="Hand axe", at=1.76 * M, on="trunk", blurb="The first tool made to a plan: both sides chipped to one shape. Kokiselei, Kenya.",
         refs=dict(at="kokiselei")),
    dict(id="hearth", name="Hearth", at=780 * K, on="trunk", blurb="Burnt fish and seeds by a lake in Israel: the oldest likely cooking.",
         debated="Older burnt bone in South Africa may be a campfire a million years old.", refs=dict(at="gesher")),
    dict(id="burial", name="Burial", at=78.3 * K, on="africa", blurb="A child of about three, laid on its side in a small pit. Panga ya Saidi, Kenya.",
         refs=dict(at="mtoto")),
    dict(id="bow", name="Bow", at=64 * K, on="africa", blurb="Small stone points from Sibudu Cave, South Africa, that were probably shot from a bow.",
         debated="No bow survives this long; it is read from the points.", refs=dict(at="sibudu")),
    dict(id="painted_hand", name="Painted caves", at=39.9 * K, on="southeast_asia", blurb="A hand stencilled on a cave wall at Maros, Sulawesi, at least 39,900 years ago.",
         debated="A hand on the island of Muna nearby may be 67,800 years old.", refs=dict(at="timpuseng", older="muna2026")),
    dict(id="seeds", name="Wild grain", at=23 * K, on="near_east", blurb="Wild wheat and barley ground on a stone by the Sea of Galilee, 11,000 years before farming.",
         refs=dict(at="ohalo")),
    dict(id="dog", name="Dog", at=15.8 * K, on="near_east", blurb="Puppies buried with people at Pinarbasi, Turkey: the oldest dogs known from their genes.",
         refs=dict(at="pinarbasi")),
]


# ---------------------------------------------------------------- the marks' shapes (unit: the mark's height; y up, foot at 0)

def smooth(points, closed=True, step=6):
    """A Catmull-Rom curve through the points."""
    n, out = len(points), []
    for i in range(n if closed else n - 1):
        p = [points[(i + k) % n] if closed else points[min(max(i + k, 0), n - 1)] for k in (-1, 0, 1, 2)]
        for j in range(step):
            t = j / step
            out.append(tuple(.5 * (2 * p[1][d] + (p[2][d] - p[0][d]) * t + (2 * p[0][d] - 5 * p[1][d] + 4 * p[2][d] - p[3][d]) * t * t
                                   + (3 * p[1][d] - p[0][d] - 3 * p[2][d] + p[3][d]) * t ** 3) for d in (0, 1)))
    if not closed:
        out.append(tuple(points[-1]))
    return out


def inside(poly, x, y):
    hit = False
    for (x0, y0), (x1, y1) in zip(poly, poly[1:] + poly[:1]):
        if (y0 > y) != (y1 > y) and x < (x1 - x0) * (y - y0) / (y1 - y0) + x0:
            hit = not hit
    return hit


def distance(poly, x, y):
    best = 9
    for (x0, y0), (x1, y1) in zip(poly, poly[1:] + poly[:1]):
        dx, dy = x1 - x0, y1 - y0
        t = max(0, min(1, ((x - x0) * dx + (y - y0) * dy) / max(dx * dx + dy * dy, 1e-9)))
        best = min(best, math.hypot(x - x0 - dx * t, y - y0 - dy * t))
    return best


def fill(keep, box, gap, rnd, tries=9000):
    """Points at least `gap` apart where `keep` holds."""
    pts = []
    for _ in range(tries):
        x, y = rnd.uniform(box[0], box[2]), rnd.uniform(box[1], box[3])
        if keep(x, y) and all((x - a) ** 2 + (y - b) ** 2 > gap * gap for a, b in pts):
            pts.append((x, y))
    return pts


def shapes():
    rnd = random.Random(7)
    out = []

    def put(name, closed, opened, points):
        flat = [dict(closed=int(c in closed), xy=[round(v, 3) for p in c for v in p]) for c in closed + opened]
        out.append(dict(id=name, lines=flat, dots=[round(v, 3) for p in points for v in p]))

    axe = smooth([(0, 1.0), (.115, .84), (.235, .58), (.30, .32), (.25, .10), (.10, .0), (-.10, .0), (-.25, .10), (-.30, .32), (-.235, .58), (-.115, .84)])
    put("hand_axe", [axe], [[(-.02, .90), (.05, .66), (-.05, .44), (.03, .20), (-.02, .06)], [(.05, .66), (.20, .60)], [(-.05, .44), (-.25, .42)],
                            [(.03, .20), (.26, .22)], [(.05, .66), (-.15, .70)]],
        fill(lambda x, y: inside(axe, x, y) and distance(axe, x, y) > .035, (-.32, 0, .32, 1), .062, rnd))

    flame = smooth([(.02, 1.0), (.10, .80), (.24, .62), (.31, .40), (.27, .18), (.12, .06), (-.12, .06), (-.27, .18), (-.30, .36), (-.22, .52),
                    (-.16, .46), (-.10, .62), (-.04, .82)])
    core = smooth([(.02, .56), (.12, .40), (.13, .22), (.0, .12), (-.12, .22), (-.10, .36)])
    stones = [smooth([(x - .10, .0), (x - .085, .075), (x, .095), (x + .085, .07), (x + .10, .0)], step=3) for x in (-.33, -.11, .11, .33)]
    put("hearth", [flame, core] + stones, [], fill(lambda x, y: inside(flame, x, y) and distance(flame, x, y) > .03, (-.34, .05, .34, 1), .058, rnd))

    pit = smooth([(-.74, .34), (-.60, .60), (-.20, .74), (.28, .72), (.66, .56), (.76, .32), (.58, .08), (.12, -.02), (-.36, .0), (-.66, .12)])
    head = smooth([(-.52, .40), (-.46, .52), (-.33, .55), (-.24, .46), (-.24, .34), (-.34, .26), (-.47, .28)])
    child = smooth([(-.25, .47), (-.05, .60), (.22, .60), (.43, .48), (.47, .30), (.36, .17), (.10, .13), (-.14, .13), (-.17, .20), (.08, .24),
                    (.20, .29), (.0, .32), (-.20, .28), (-.23, .35)])
    put("burial", [pit, head, child], [], fill(lambda x, y: (inside(head, x, y) and distance(head, x, y) > .02) or (inside(child, x, y) and distance(child, x, y) > .02), (-.6, 0, .6, .8), .048, rnd)
        + fill(lambda x, y: inside(pit, x, y) and not inside(child, x, y) and not inside(head, x, y) and min(distance(pit, x, y), distance(child, x, y), distance(head, x, y)) > .04, (-.8, -.1, .8, .8), .12, rnd, 1500))

    bow = smooth([(-.02, 1.0), (.13, .86), (.24, .68), (.27, .50), (.24, .32), (.13, .14), (-.02, 0)], closed=False)
    back = smooth([(-.02, 1.0), (.17, .88), (.285, .69), (.315, .50), (.285, .31), (.17, .12), (-.02, 0)], closed=False)
    put("bow", [], [bow, back, [(-.02, 1.0), (-.20, .50), (-.02, 0)], [(-.20, .50), (.56, .50)], [(.47, .555), (.58, .50), (.47, .445)],
                    [(-.20, .50), (-.27, .56)], [(-.13, .50), (-.20, .56)], [(-.20, .50), (-.27, .44)], [(-.13, .50), (-.20, .44)]],
        fill(lambda x, y: inside(bow + back[::-1], x, y), (-.05, 0, .33, 1), .034, rnd))

    hand = smooth([(-.13, .0), (-.17, .18), (-.23, .34), (-.36, .47), (-.44, .58), (-.38, .63), (-.27, .56), (-.18, .50), (-.19, .68), (-.205, .86), (-.155, .90),
                   (-.115, .84), (-.09, .56), (-.05, .60), (-.045, .95), (.0, 1.0), (.045, .95), (.05, .60), (.085, .57), (.125, .87), (.175, .90), (.205, .84),
                   (.165, .54), (.195, .50), (.265, .69), (.315, .70), (.325, .63), (.25, .36), (.19, .18), (.14, .0)], step=5)
    put("painted_hand", [], [hand], fill(lambda x, y: not inside(hand, x, y) and .025 < distance(hand, x, y) < .17 + .05 * math.sin(9 * x + 5 * y)
                                         and y > .0 and (distance(hand, x, y) < .10 or rnd.random() < .55), (-.66, 0, .56, 1.2), .050, rnd, 14000))

    grains, points = [], []
    for i in range(6):
        y = .44 + .085 * i
        for s in (-1, 1):
            g = smooth([(s * .012, y), (s * .085, y + .035), (s * .115, y + .105), (s * .055, y + .115), (s * .015, y + .06)], step=3)
            grains.append(g)
            points += fill(lambda x, yy: inside(g, x, yy) and distance(g, x, yy) > .012, (-.13, y, .13, y + .13), .034, rnd, 500)
    grains.append(smooth([(0, .93), (.045, .98), (.0, 1.08), (-.045, .98)], step=3))
    awns = [[(s * (.10 - .012 * i), .55 + .085 * i), (s * (.24 - .02 * i), .80 + .075 * i)] for i in range(5) for s in (-1, 1)]
    put("seeds", grains, [smooth([(.05, 0), (.02, .22), (0, .44)], closed=False), smooth([(0, .44), (0, .93)], closed=False),
                          smooth([(.03, .13), (.13, .28), (.25, .33)], closed=False)] + awns, points)

    dog = smooth([(.62, .74), (.60, .80), (.50, .84), (.46, .93), (.42, .985), (.385, .90), (.36, .82), (.28, .70), (.16, .64), (-.10, .62), (-.32, .63), (-.42, .66),
                  (-.50, .76), (-.53, .90), (-.60, .93), (-.62, .80), (-.56, .66), (-.47, .56), (-.44, .42), (-.47, .30), (-.42, .18), (-.43, .04), (-.35, .0), (-.33, .04),
                  (-.33, .20), (-.29, .32), (-.21, .40), (-.02, .38), (.13, .37), (.19, .30), (.20, .14), (.19, .04), (.24, .0), (.285, .02), (.28, .16), (.29, .34), (.33, .48),
                  (.40, .60), (.47, .66), (.58, .67)], step=4)
    put("dog", [dog], [], fill(lambda x, y: inside(dog, x, y) and distance(dog, x, y) > .022, (-.66, 0, .66, 1), .046, rnd))
    return out


def compact(v):
    if isinstance(v, float):
        return int(v) if v == int(v) else round(v, 4)
    if isinstance(v, dict):
        return {k: compact(x) for k, x in v.items() if x is not None}
    if isinstance(v, (list, tuple)):
        return [compact(x) for x in v]
    return v


def main():
    used = {r for g in (SPECIES, PEOPLES, TRIES, MARKS) for e in g for r in e["refs"].values()}
    missing, idle = used - set(SOURCES), set(SOURCES) - used
    assert not missing, f"unknown source {missing}"
    assert not idle - {"si_kadabba"}, f"sources no value uses: {idle}"
    ids = {s["id"] for s in SPECIES}
    for s in SPECIES:
        assert s.get("parent", "") in ids | {""}, s["id"]
        assert s["start"] > s["end"] >= 0 and s.get("part", s["start"]) >= (s["end"] if s.get("on") else s["start"]), s["id"]
    order = {p["id"]: p for p in PEOPLES}
    for p in PEOPLES:
        assert not p["parent"] or order[p["parent"]]["leaves"] > p["leaves"] > p["settled"], p["id"]
    assert [p["units"] for p in PEOPLES] == sorted(p["units"] for p in PEOPLES), "west to east differs from the Histomap's order"
    for s in SPECIES:
        assert not s.get("meets") or order[s["meets"]]["leaves"] > s["meetsAt"] > s["end"], s["id"]
    data = dict(note="The human family and how it spread. Spans, brain sizes, heights and dates are measured (refs name the source); which species "
                     "stands on our line, the joins, the lanes and the bodies' shapes are judged.",
                generated="Tools/peoples/build.py", brainLow=365, brainHigh=1469, trunk=[v for t in TRUNK for v in t], popYears=POP_YEARS,
                species=SPECIES, peoples=PEOPLES, tries=TRIES, marks=MARKS, shapes=shapes(), sources=SOURCES)
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump(compact(data), f, ensure_ascii=False, separators=(",", ":"))
        f.write("\n")
    print(f"{len(SPECIES)} species, {len(PEOPLES)} peoples, {len(MARKS)} marks, {len(SOURCES)} sources: {os.path.getsize(OUT) / 1024:.0f} KB")


if __name__ == "__main__":
    main()
