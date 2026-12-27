"""Yearly mean flow of the little disturbed rivers of the USGS network HCDN-2009. Order R21, part 2; the rules of a stretch stand in sea.py.

    python3 Tools/laws/clock/lines/rivers.py
"""
import re
import zipfile
import xml.etree.ElementTree as ET

from sea import finish, raw

SHORTEST = 50
LIST = "https://water.usgs.gov/osw/hcdn-2009/HCDN-2009_Station_Info.xlsx"
STATS = ("https://waterservices.usgs.gov/nwis/stat/?format=rdb&statReportType=annual&statTypeCd=mean&parameterCd=00060&statYearType=water&sites=")
NS = {"s": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
CHANGES = [
    dict(what="The years are water years, from October to September.",
         why="The USGS reckons its yearly means of these gauges so; the plan does not say which year is meant.", seen_score=False),
]


def gauges():
    """The first column of the station list: the site number, which the sheet holds as a number (a leading nought is lost). Site numbers have eight
    digits, the longer ones here ten."""
    z = zipfile.ZipFile(raw("rivers", "HCDN-2009_Station_Info.xlsx", LIST))
    shared = ["".join(t.text or "" for t in si.iter(f"{{{NS['s']}}}t")) for si in ET.fromstring(z.read("xl/sharedStrings.xml")).findall("s:si", NS)]
    out = []
    for row in ET.fromstring(z.read("xl/worksheets/sheet1.xml")).findall(".//s:row", NS)[1:]:
        cell = row.find("s:c", NS)
        v = cell.find("s:v", NS) if cell is not None and cell.get("r", "").startswith("A") else None
        if v is None:
            continue
        text = shared[int(v.text)] if cell.get("t") == "s" else str(int(float(v.text)))
        if re.fullmatch(r"\d{7,15}", text.strip()):
            out.append(text.strip().zfill(8 if len(text.strip()) <= 8 else 10))
    return out


def fetch():
    sites = gauges()
    series, names = {}, {}
    for i in range(0, len(sites), 10):                                                   # the service takes ten sites at a time
        text = raw("rivers", f"stat-{i // 10:03d}.rdb", STATS + ",".join(sites[i:i + 10])).read_text(encoding="utf-8")
        head = None
        for line in text.splitlines():
            m = re.match(r"# USGS\s+(\d+)\s+00060\s+(.*)", line)
            if m:
                names[m[1]] = m[2].strip()
            if line.startswith("#"):
                continue
            p = line.split("\t")
            if p[0] == "agency_cd":
                head = p
            elif p[0] == "USGS":
                r = dict(zip(head, p))
                if r["mean_va"]:
                    series.setdefault(r["site_no"], {}).setdefault(r["ts_id"], {})[int(r["year_nu"])] = float(r["mean_va"])
    # a gauge may have more than one series of daily values: take the longest, never join them
    lines = {f"{k} {names.get(k, '')}".strip(): max(v.values(), key=len) for k, v in series.items()}
    twice = sum(len(v) > 1 for v in series.values())
    finish("rivers", "amount",
           "USGS National Water Information System, yearly statistics of daily flow (water years), gauges of HCDN-2009, cubic feet per second",
           STATS, "public domain (United States Geological Survey)",
           "All gauges of HCDN-2009; the mean of each water year as the service gives it (approved daily values only); the longest stretch of each.",
           lines, SHORTEST, 3, before=f"{len(sites)} gauges listed, {len(series)} with values, {twice} with more than one series (longest taken)")


if __name__ == "__main__":
    fetch()
