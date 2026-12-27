"""Makes cases/data/wolves.json: wolves and moose on Isle Royale, one count each winter 
(bare numbers from the Wolf-Moose Project, Michigan Technological University).

Raw files in ~/.cache/why2-laws/raw/wolves/:
    numbers.xlsx   the project's table 1959-2019, from the Internet Archive (address in SOURCES of cases/wolves.py)
    the years after 2019 are read by eye from the project's yearly reports (LATER below); there was no count in 2021 and 2025.
"""
import json
import pathlib
import re
import zipfile

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/wolves"
OUT = pathlib.Path(__file__).resolve().parents[1] / "data" / "wolves.json"
LATER = [(2020, 12, 1876),   # reports 2019-20 (12 wolves, perhaps 14) and 2021-22
         (2022, 28, 1346),   # report 2021-22
         (2023, 31, 967),    # report 2022-23
         (2024, 30, 840),    # report 2023-24
         (2026, 37, 524)]    # report 2025-26


def main():
    z = zipfile.ZipFile(RAW / "numbers.xlsx")
    words = [re.sub("<[^>]+>", "", m) for m in re.findall(r"<si>(.*?)</si>", z.read("xl/sharedStrings.xml").decode(), re.S)]
    rows = []
    for row in re.findall(r"<row[^>]*>(.*?)</row>", z.read("xl/worksheets/sheet2.xml").decode(), re.S):
        cells = {}
        for col, _, attrs, body in re.findall(r'<c r="([A-Z]+)(\d+)"([^>]*?)(?:/>|>(.*?)</c>)', row, re.S):
            v = re.search(r"<v>(.*?)</v>", body or "")
            if v:
                cells[col] = words[int(v[1])] if 't="s"' in attrs else v[1]
        if re.fullmatch(r"(19|20)\d\d", cells.get("A", "")):
            rows.append((int(cells["A"]), int(float(cells["B"])), round(float(cells["C"]))))
    rows += LATER
    OUT.write_text(json.dumps(dict(wolves=[(y, w) for y, w, _ in rows], moose=[(y, m) for y, _, m in rows]), separators=(",", ":")))
    print(len(rows), "winters", rows[0], rows[-1])


if __name__ == "__main__":
    main()
