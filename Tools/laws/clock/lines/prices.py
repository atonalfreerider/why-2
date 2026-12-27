"""Yearly prices of raw stuffs after inflation: the World Bank's Pink Sheet, sheet "Annual Prices (Real)".

    python3 Tools/laws/clock/lines/prices.py
"""
import _mind as m

PAGE = "https://www.worldbank.org/en/research/commodity-markets"
FILE = "https://thedocs.worldbank.org/en/doc/74e8be41ceb20fa0da750cda2f6b9e4e-0050012026/related/CMO-Historical-Data-Annual.xlsx"
# averages and indices are worked out from other lines or from prices of many goods
WORKED_OUT = {"Crude oil, average", "Tea, avg 3 auctions", "Natural gas index", "MUV Index"}


def fetch():
    names, out, seen = {}, {}, 0
    for r in m.sheet(m.raw("prices", "CMO-Historical-Data-Annual.xlsx", FILE), "Annual Prices (Real)"):
        if not names and r.get("B", "").startswith("Crude oil"):
            names = {col: v.replace("**", "").strip() for col, v in r.items() if col != "A"}
        elif names and r.get("A", "").isdigit():
            for col, name in names.items():
                try:
                    value = float(r.get(col, ""))
                except ValueError:                                                          # the sheet writes dots where there is no price
                    continue
                if name not in WORKED_OUT:
                    out.setdefault(name, {})[int(r["A"])] = value
    m.write("prices", out, 40, "World Bank Commodity Price Data (The Pink Sheet), annual real prices in 2010 US dollars, updated 2 September 2026", FILE,
            "CC BY 4.0", "Each good's yearly real price, longest stretch of 40 years or more; deflated by the World Bank with its index of manufactures.",
            {"average or index": len(WORKED_OUT & set(names.values()))})


if __name__ == "__main__":
    fetch()
