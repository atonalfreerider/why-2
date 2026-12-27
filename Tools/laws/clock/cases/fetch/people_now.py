"""World population 1900 to 2023 (Our World in Data) and what the United Nations said would come, revision by revision.

The forecasts are bare numbers (medium variant, millions) read off the printed tables on 2026-12-27 and typed here with their place. DL = UN Digital
Library, https://digitallibrary.un.org/record/<number>; PD = https://www.un.org/development/desa/pd/sites/www.un.org.development.desa.pd/files/
1957: The Future Growth of World Population, appendix C, tables I(A) and I(B), pages 69 and 70.
      PD files/documents/2020/Jan/un_1958_the_future_growth_of_world_population_0.pdf
1963: World Population Prospects as Assessed in 1963, table A3.2, page 134. DL 3926201.      1968: ... in 1968, table A.1.1. DL 3925935.
1973: ... in 1973, table 5, page 15. DL 3925856.      1978: World Population Trends and Prospects by Country, table 1-A. DL 5052.
1982: ... in 1982, world total by age, medium variant, page 141. DL 81541.      1994: The 1994 Revision, table A.2, pages 214 and 215. DL 207239.
1988: 1990 and 2025 from World Population Prospects 1990, table 18, page 32 (DL 109656); 2000, 2010 and 2020 from table 1 of Duncan and Wilson (ANU).
1998: The 1998 Revision, volume II, world total by age, medium variant, from page 11. PD undesa_pd_wpp_1998_revision_vol-ii_sex-and-age.pdf
2004: Highlights, table VIII.2. 2008: Highlights, tables A.2 and I.6 (2010).
The first version took 1957 to 1998 from table 1 of Duncan and Wilson. Its column 1963 repeats the 5.14 and 6.28 billion of 1957 for 1990 and 2000;
the volume of 1963 says 5,188 and 6,130 million.
Checked against the United Nations' own table of its 18 revisions (the years 2000 and 2025, in billions to two places): all agree to within one in the
last place, 6.13 for 1963 among them. Only 2010 and 2020 of the 1988 Revision rest on the later paper alone.
https://web.archive.org/web/2016id_/http://www.un.org/en/development/desa/population/events/pdf/expert/6/worldpoptotals.pdf
The year of printing is that of the UN volume (Buettner 2020, annex; the 1982 volume: UN Digital Library, record 81541).
"""
import json
import pathlib
import urllib.request

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/people-now"
OUT = pathlib.Path(pathlib.Path(__file__).resolve().parents[1] / "data/people-now.json")


def get(name, url):
    """The file as it came, fetched once."""
    RAW.mkdir(parents=True, exist_ok=True)
    if not (RAW / name).exists():
        with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "generic-client"}), timeout=120) as r:
            (RAW / name).write_bytes(r.read())
    return RAW / name


import csv

world = {int(r["Year"]): float(r["Population"]) / 1e6 for r in
         csv.DictReader(open(get("population.csv", "https://ourworldindata.org/grapher/population.csv?v=1&csvType=full"), encoding="utf-8"))
         if r["Entity"] == "World"}
# revision: (year printed, {year foretold: millions})
UN = {
    1957: (1958, {1960: 2910, 1965: 3180, 1970: 3480, 1975: 3830, 1980: 4220, 1985: 4660, 1990: 5140, 1995: 5680, 2000: 6280}),
    1963: (1966, {1970: 3591.8, 1975: 3944.1, 1980: 4330.0, 1985: 4746.4, 1990: 5187.9, 1995: 5647.9, 2000: 6129.7}),
    1968: (1973, {1975: 4021.8, 1980: 4456.7, 1985: 4933.5, 1990: 5438.2, 1995: 5961.4, 2000: 6493.6}),
    1973: (1977, {1980: 4374, 1985: 4817, 1990: 5280, 1995: 5763, 2000: 6254}),
    1978: (1979, {1980: 4414.7, 1985: 4829.8, 1990: 5275.3, 1995: 5733.1, 2000: 6198.6}),
    1982: (1985, {1985: 4842.0, 1990: 5248.5, 1995: 5679.3, 2000: 6127.1, 2005: 6567.0, 2010: 6994.7, 2015: 7409.6, 2020: 7805.7, 2025: 8177.1}),
    1988: (1989, {1990: 5292.2, 2000: 6250, 2010: 7190, 2020: 8060, 2025: 8466.5}),
    1994: (1995, {1995: 5716.4, 2000: 6158.1, 2005: 6594.4, 2010: 7032.3, 2015: 7468.9, 2020: 7887.9, 2025: 8294.3}),
    1998: (1999, {2000: 6055.0, 2005: 6429.4, 2010: 6794.8, 2015: 7154.4, 2020: 7501.5, 2025: 7823.7}),
    2004: (2005, {2005: 6465, 2015: 7219, 2025: 7905}),
    2008: (2009, {2009: 6829, 2010: 6909, 2015: 7302, 2025: 8012}),
}
main = [[y, round(world[y], 1)] for y in sorted(world) if 1900 <= y <= 2023]
OUT.parent.mkdir(exist_ok=True)
OUT.write_text(json.dumps(dict(main=main, un=[[rev, printed, sorted(v.items())] for rev, (printed, v) in UN.items()]), separators=(",", ":")), encoding="utf-8")
