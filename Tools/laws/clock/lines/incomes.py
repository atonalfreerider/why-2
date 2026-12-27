"""Output for each head by country, Maddison Project Database 2023.

    python3 Tools/laws/clock/lines/incomes.py
"""
import _mind as m

PAGE = "https://www.rug.nl/ggdc/historicaldevelopment/maddison/releases/maddison-project-database-2023"
FILE = "https://dataverse.nl/api/access/datafile/421302"                                   # mpd2023_web.xlsx, doi:10.34894/INZBF2
FORMER = {"CSK", "SUN", "YUG"}                                                             # after the break-up these are sums of their successors


def fetch():
    countries = {}
    for r in m.sheet(m.raw("incomes", "mpd2023_web.xlsx", FILE), "Full data"):
        if r.get("E") and r.get("D", "").isdigit():
            countries.setdefault(r["A"], {})[int(r["D"])] = float(r["E"])
    out = {c: v for c, v in countries.items() if c not in FORMER}
    m.write("incomes", out, 60, "Maddison Project Database 2023 (Bolt and van Zanden), real GDP per head in 2011 dollars", PAGE, "CC BY 4.0",
            "For each country the longest stretch of yearly values of GDP per head, 60 years or more; early benchmark years drop out of themselves.",
            {"former state (Czechoslovakia, USSR, Yugoslavia)": len(countries) - len(out)})


if __name__ == "__main__":
    fetch()
