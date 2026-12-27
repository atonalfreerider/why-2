"""Makes cases/data/finches.json from figures 2 and 3 of Grant and Grant 2002 (Science 296: 707): lead of the survivors, foretold and seen responses.

Both figures are pictures. Figure 3: the middles of its ten marks were read off the page drawn at 600 dots per inch (in the cut of 1550 x 1100 dots
at x 3150, y 4700), and turned into standard deviations with the ticks of the two axes; good to about 0.01.
Figure 2: the ends of the bars were read by program off the picture as it lies in the file (pdfimages, page 3, 1371 x 1682 dots); good to 0.003.
Which bars belong to the marks says the caption of figure 3: those with P < 0.01, for scandens none after 1986. 1976 and 1977 are added up: there is
one mark for both, and only so is foretold over lead the same as in the other years. The strong bar of scandens for 1985 has no mark and is left out.
The signs of beak shape are turned round, as in figure 3. Raw file:
https://faculty.sites.iastate.edu/fjanzen/files/inline-files/Grant.pdf
-> ~/.cache/why2-laws/raw/finches/p11.pdf
"""
import json
import pathlib

OUT = pathlib.Path(__file__).resolve().parents[1] / "data" / "finches.json"
ZERO = (681, 659)                  # figure 3: dots where both axes are nought
PER_UNIT = (1036.5, 986.0)         # figure 3: dots for one standard deviation: seen (across), foretold (up)
PANELS = dict(B=(900.4, 474.0), C=(1436.0, -804.3), E=(853.6, 402.7))   # figure 2: row of nought, dots for one standard deviation (minus: turned round)
# name, mark in figure 3 (across, down), panel of figure 2 and the rows in which its bars end
MARKS = [("fortis beak size 1976+77", 1292, 90, "B", [837, 664]), ("fortis beak size 1982", 556, 562, "B", [847]),
         ("fortis beak size 1983", 684, 707, "B", [928]), ("fortis beak size 1985", 450, 810, "B", [968]),
         ("fortis beak shape 1980", 793, 585, "C", [1500]), ("fortis beak shape 1985", 126, 917, "C", [1227]),
         ("scandens beak size 1976+77", 1028, 245, "E", [776, 673]), ("scandens beak size 1979", 997, 560, "E", [793]),
         ("scandens beak size 1975", 1006, 572, "E", [800]), ("scandens beak size 1982", 337, 606, "E", [820])]


def main():
    items = []
    for name, x, y, panel, ends in MARKS:
        nought, per_unit = PANELS[panel]
        items.append(dict(name=name, lead=round(sum((nought - e) / per_unit for e in ends), 2), foretold=round((ZERO[1] - y) / PER_UNIT[1], 2),
                          seen=round((x - ZERO[0]) / PER_UNIT[0], 2)))
    OUT.write_text(json.dumps(dict(items=items), separators=(",", ":")))
    print(*items, sep="\n")


if __name__ == "__main__":
    main()
