"""Weekly measles reports of England and Wales 1948 to 1966 (McMaster, B. Bolker), live births by month (ONS) and the official yearly notifications (gov.uk)
-> ../data/measles.json. The weekly numbers are kept as they came; the case puts right what the yearly ones show to be wrong."""
import datetime
import json
import pathlib
import re
import zipfile
from xml.etree import ElementTree as ET

import requests

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/measles"
OUT = pathlib.Path(__file__).resolve().parent.parent / "data/measles.json"
FILES = {
    "ewmeas.dat": "https://math.mcmaster.ca/~bolker/measdata/ewmeas.dat",
    "ons_birthsummary_2022.xlsx": "https://www.ons.gov.uk/file?uri=/peoplepopulationandcommunity/birthsdeathsandmarriages/livebirths/datasets/"
                                  "birthsummarytables/2022/birthssummary2022refreshedpopulations.xlsx",
}
RAW.mkdir(parents=True, exist_ok=True)
for name, url in FILES.items():
    if not (RAW / name).exists():
        r = requests.get(url, timeout=120, headers={"User-Agent": "research-client"})
        r.raise_for_status()
        (RAW / name).write_bytes(r.content)

weeks = [line.split() for line in (RAW / "ewmeas.dat").read_text().split("\n") if line.strip()]


def date(stamp):
    """YYYY.FFFF, the share of the year gone by at the end of that day."""
    s = float(stamp)
    y = int(s)
    long = (datetime.date(y + 1, 1, 1) - datetime.date(y, 1, 1)).days
    return datetime.date(y, 1, 1) + datetime.timedelta(days=round((s - y) * long) - 1)


dates = [date(s) for s, _ in weeks]
gaps = {(b - a).days for a, b in zip(dates, dates[1:])}
assert gaps <= {6, 7, 8}, gaps

NS = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
z = zipfile.ZipFile(RAW / "ons_birthsummary_2022.xlsx")
shared = ["".join(t.text or "" for t in s.iter(NS + "t")) for s in ET.fromstring(z.read("xl/sharedStrings.xml")).findall(NS + "si")]
months = {}
for row in ET.fromstring(z.read("xl/worksheets/sheet7.xml")).iter(NS + "row"):          # Table 4: live births by month of occurrence
    v = []
    for c in row.findall(NS + "c"):
        x = c.find(NS + "v")
        x = None if x is None else x.text
        v.append(shared[int(x)] if c.get("t") == "s" and x is not None else x)
    if v and str(v[0]).isdigit() and 1948 <= int(v[0]) <= 1966:
        assert sum(int(x) for x in v[2:14]) == int(v[1])
        months[int(v[0])] = [int(x) for x in v[2:14]]
assert sorted(months) == list(range(1948, 1967))

# the official count of each year, to hold the weekly file against (the page is only read, not kept)
YEARLY = ("https://www.gov.uk/government/publications/measles-historic-confirmed-cases-notifications-and-deaths/"
          "measles-historic-confirmed-cases-notifications-and-deaths")
page = requests.get(YEARLY, timeout=60, headers={"User-Agent": "research-client"})
page.raise_for_status()
notified = {}
for row in re.findall(r"<tr[^>]*>(.*?)</tr>", page.text, flags=re.S):
    cell = [re.sub(r"<[^>]+>|\s", "", c) for c in re.findall(r"<t[dh][^>]*>(.*?)</t[dh]>", row, flags=re.S)]
    if len(cell) > 1 and re.fullmatch(r"19\d\d", cell[0]) and 1948 <= int(cell[0]) <= 1966 and re.fullmatch(r"[\d,]+", cell[1]):
        assert cell[0] not in notified
        notified[cell[0]] = int(cell[1].replace(",", ""))
assert sorted(notified) == [str(y) for y in range(1948, 1967)]

OUT.write_text(json.dumps({"first_week_ending": str(dates[0]), "weekly_cases": [int(n) for _, n in weeks],
                           "monthly_births": {str(y): m for y, m in sorted(months.items())}, "notified_by_year": dict(sorted(notified.items()))},
                          separators=(",", ":")) + "\n", encoding="utf-8")
print(len(weeks), dates[0], dates[-1], gaps)
for y in range(1948, 1967):
    n = [int(n) for k, (_, n) in enumerate(weeks) if (dates[0] + datetime.timedelta(days=7 * k)).year == y]
    print(y, len(n), "weeks", sum(n), "official", notified[str(y)], f"ratio {sum(n) / notified[str(y)]:.3f}", "births", sum(months[y]))
