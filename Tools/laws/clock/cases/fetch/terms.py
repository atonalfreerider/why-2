"""The years left in each chief's term and the months of elections: Database of Political Institutions 2023 (Inter-American Development Bank, CC BY 4.0).

    python3 Tools/laws/clock/cases/fetch/terms.py

Fetches the table from the bank's own page and keeps, for each state (Gleditsch and Ward's number) and 1 January: years left, month of the election that
chooses the chief if one was held that year, whether no further term is allowed, and whether the chief hangs on a parliament. The spells of leaders (Archigos) stay in the cache: see leaders.py.
"""
import collections
import csv
import json
import pathlib

import requests

PAGE = "https://data.iadb.org/dataset/the-database-of-political-institutions-dpi-2023"
URL = "https://data.iadb.org/files/download/30f45628-8608-4c0c-ad55-bc4c870dd62d"
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/terms/dpi2023.csv"
OUT = pathlib.Path(__file__).resolve().parents[1] / "data/terms.json"


def whole(x):
    """A whole number, or None where the table has nothing (-999 or empty)."""
    return None if x in ("", "-999", "-999.0") else int(float(x))


if __name__ == "__main__":
    if not RAW.exists():
        RAW.parent.mkdir(parents=True, exist_ok=True)
        RAW.write_bytes(requests.get(URL, timeout=200, headers={"User-Agent": "research-client"}).content)
    states, seen = {}, collections.Counter()
    with RAW.open(encoding="utf-8-sig", newline="") as f:
        for r in csv.DictReader(f):
            code, year = whole(r["gwno"]), int(r["year"][:4])
            if code is None:
                seen["no number of a state"] += 1
                continue
            fixed = whole(r["finittrm"]) == 1
            left = whole(r["yrcurnt"]) if fixed else None
            month = whole(r["dateleg"] if r["system"] == "Parliamentary" else r["dateexec"])
            if r["system"] == "Assembly-Elected President" and month is None:
                month = whole(r["dateleg"])                                                  # the assembly that chooses him
            if month == 13:                                                                  # held, month unknown
                month = 6.5
            states.setdefault(str(code), {})[year] = [left, month, int(fixed and whole(r["multpl"]) == 0), int(r["system"] == "Parliamentary")]
            seen["rows"] += 1
            seen["with years left"] += left is not None
            seen["with an election"] += month is not None
    OUT.write_text(json.dumps(states, separators=(",", ":")) + "\n", encoding="utf-8")
    print(len(states), "states;", dict(seen), "->", OUT, OUT.stat().st_size // 1000, "kB")
