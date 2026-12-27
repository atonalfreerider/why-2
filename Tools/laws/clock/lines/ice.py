"""The mass of single glaciers, the yearly balances added up (WGMS, Fluctuations of Glaciers). Order R21, part 2; the rules of a stretch stand in sea.py.

    python3 Tools/laws/clock/lines/ice.py
"""
import csv
import io
import re
import zipfile

from sea import finish, raw

SHORTEST = 30
URL = "https://wgms.ch/downloads/DOI-WGMS-FoG-2026-02-10.zip"
# the remarks of WGMS that say the yearly balance of the whole glacier was not measured but rebuilt or worked out from something else
# (read for every glacier with thirty years or more)
MADE = re.compile(r"annual balance(?: and winter balance)? = reconstructed|by (?:the )?means of correlation|estimated using correlations|"
                  r"modelled balance based on|summer balance modeled|statistical relationship between the mass balance|"
                  r"annual balance was calculated using linear regression|estimate based on regression|relation was used to calculate bn|"
                  r"positive-degree-day sums|preliminary value from (?:in-situ .*air temperature|850mb)|year without ablation data|"
                  r"no mass-balance measurements for|estimated from geodetic mass balance|inferred average balance|"
                  r"average value inferred from measurements over two years|evenly distributed to corresponding years", re.I)
# years that were not measured though the file does not say so:
# Blue Glacier: from the height of the snow line, or guessed; the keepers' own table gives these years twice the error,
#     https://earthweb.ess.washington.edu/Glaciology/projects/blue_glac/b_timeseries.htm
# South Cascade: before the measuring began in 1957/58, from the share of snow on aerial photographs (Meier and Tangborn 1965, J. Glaciol. 5, 547)
# Kesselwandferner: up to 1964 years share their row of the keepers' table with other years (1953 is 1958, 1957 is 1960, all eight columns),
#     https://epic.awi.de/id/eprint/36621/1/MB_KWF_2013.pdf, table 7
# Manshuk Mametova, Molodezhniy, Igli Tuyuksu: from 1982 to 1990 a straight line of the balance of the Tuyuksu glacier (817), to the rounding
UNSAID = {"210": {1957, 1976, 1977, 1978, *range(1987, 2000)}, "205": {1953, 1955, 1956, 1957}, "507": set(range(1953, 1965)),
          **dict.fromkeys(("811", "812", "816"), set(range(1982, 1991)))}
# Urumqi Glacier No. 1 split in two in the early 1990s: its balance is since worked out from the east and west branch, which have lines of their own
COMBINED = {"853"}
CHANGES = [
    dict(what="Years whose balance was not measured count as missing, also where only the keepers of the glacier say so and not the file.",
         why="The order leaves out lines that are filled in by a model or worked out from others; a few such years need not cost the whole line.",
         seen_score=False),
    dict(what="Urumqi No. 1 is left out.",
         why="It split in two; since then its balance is worked out from its two branches, and the western one is among the lines.", seen_score=False),
]


def added_up(points):
    """Metres of water gained or lost since the start of the first year of the stretch."""
    total, out = 0.0, []
    for t, x in points:
        total += x
        out.append([t, total])
    return out


def fetch():
    lines, made = {}, 0
    with zipfile.ZipFile(raw("ice", "DOI-WGMS-FoG-2026-02-10.zip", URL)) as z:
        for r in csv.DictReader(io.TextIOWrapper(z.open("data/mass_balance.csv"), "utf-8")):
            if not r["annual_balance"] or r["glacier_id"] in COMBINED:
                continue
            if MADE.search(r["remarks"]) or int(r["year"]) in UNSAID.get(r["glacier_id"], ()):
                made += 1
                continue
            lines.setdefault(f"{r['glacier_id']} {r['glacier_name']}", {})[int(r["year"])] = float(r["annual_balance"])
    finish("ice", "level", "WGMS (2026): Fluctuations of Glaciers Database, yearly mass balance, added up, metres of water equivalent", URL,
           "open access on the condition of correct citation, https://doi.org/10.5904/wgms-fog-2026-02-10",
           "All glaciers but one that is worked out from two others (Urumqi No. 1); years whose balance was not measured (rebuilt, a mean over "
           f"several years, or taken from a correlation, a model, the weather or another glacier: {made} in all) count as missing; "
           "the longest stretch of each, the balances added up from its first year on "
           "(a filled year has the balance on the straight line between its neighbours).",
           lines, SHORTEST, 3, before=f"{made} glacier years dropped as not measured", total=added_up)


if __name__ == "__main__":
    fetch()
