"""Boys in bed in an English boarding school, 1978: the table in the R package outbreaks (read from the BMJ figure of 4 March 1978) -> ../data/flu-school.json"""
import datetime
import gzip
import json
import pathlib
import struct

import requests

URL = "https://raw.githubusercontent.com/reconhub/outbreaks/master/data/influenza_england_1978_school.RData"
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/flu-school/influenza_england_1978_school.RData"
OUT = pathlib.Path(__file__).resolve().parent.parent / "data/flu-school.json"

if not RAW.exists():
    r = requests.get(URL, timeout=60, headers={"User-Agent": "research-client"})
    r.raise_for_status()
    RAW.parent.mkdir(parents=True, exist_ok=True)
    RAW.write_bytes(r.content)
b = gzip.decompress(RAW.read_bytes())

# R's own format: a vector is its kind (14 = dates as numbers, with attributes; 13 = whole numbers), its length 14 and then the values, high byte first.
# The columns stand in the order date, in_bed, convalescent.
dates_at = next(i for i in range(len(b) - 8) if b[i + 3] == 14 and b[i + 4:i + 8] == struct.pack(">i", 14))
days = struct.unpack(">14d", b[dates_at + 8:dates_at + 8 + 112])
ints = [struct.unpack(">14i", b[i + 8:i + 64]) for i in range(dates_at, len(b) - 63) if b[i:i + 8] == struct.pack(">ii", 13, 14)]
dates = [datetime.date(1970, 1, 1) + datetime.timedelta(days=int(d)) for d in days]
assert len(ints) == 2 and (dates[-1] - dates[0]).days == 13
OUT.write_text(json.dumps({"first_day": str(dates[0]), "in_bed": list(ints[0])}) + "\n", encoding="utf-8")
print(dates[0], dates[-1], ints[0])
