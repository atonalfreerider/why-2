"""Makes cases/data/moths.json: black and other peppered moths at Caldy Common, June and July apart.

Table 1 of Grant and Clarke 1999, J. Lepid. Soc. 53: 99-103, read by eye from the page (the text layer of the scan has errors). Raw file:
https://images.peabody.yale.edu/lepsoc/jls/1990s/1999/1999-53(3)99-Grant.pdf -> ~/.cache/why2-laws/raw/moths/m1.pdf
"""
import json
import pathlib

OUT = pathlib.Path(__file__).resolve().parents[1] / "data" / "moths.json"
# year: June black, June other, July black, July other
TABLE = """
59 174 15 90 4;60 178 11 34 2;61 161 18 240 12;62 159 17 588 38;63 725 67 185 18;64 238 25 335 37;65 361 40 70 7;66 163 18 110 8
67 123 10 243 21;68 209 26 216 26;69 349 25 216 20;70 658 68 112 10;71 109 8 79 11;72 45 3 202 26;73 102 14 181 21;74 99 14 178 22
75 78 16 155 20;76 129 29 242 46;77 68 12 360 50;78 91 28 205 31;79 387 111 111 23;80 379 115 103 40;81 118 46 178 65;82 43 15 45 19
83 219 111 226 133;84 172 105 43 32;85 189 144 271 256;86 213 198 169 225;87 141 201 41 61;88 44 66 29 40;89 52 114 13 40;90 36 68 15 35
91 102 337 139 355;92 227 750 32 111;93 41 146 22 65;94 39 196 26 87;95 33 149 13 66;96 5 78 12 106;97 12 165 5 56;98 14 113 12 87
"""


def main():
    rows = [[int(v) for v in part.split()] for part in TABLE.replace("\n", ";").split(";") if part.strip()]
    out = [(1900 + y, a + c, b + d) for y, a, b, c, d in rows]
    OUT.write_text(json.dumps({"Caldy Common": out}, separators=(",", ":")))
    print(len(out), "years", out[0], out[-1])


if __name__ == "__main__":
    main()
