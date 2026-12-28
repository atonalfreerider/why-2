#!/usr/bin/env python3
"""Writes Assets/Resources/Data/laws/clocks.json: the old clocks as the app draws them (order S25, package A).

    python3 Tools/laws/clock/export.py           writes it
    python3 Tools/laws/clock/export.py --check   says whether what lies there is what would be written

From scores.json, why.py, screen.py and results.json (made by clock.py, not in the repository: without it nothing is written). The case
files are read for their data only; no law is run anew. Everything a person reads is written here as text, every place in a picture as a
number from 0 to 1, so that the app does no sums.

Choices the order left open:
  - a line: t runs from left (past) to right; at Halley's comet t counts the returns backwards, and v is the miss in days, stretched
    logarithmically to both sides of nought ("known" and "came" are nought).
  - the known line reaches back five times as far as the farthest forecast goes ahead, but no farther than two such stretches before the first
    clock; where that is more than 80 points, each point is the mean of an equal span of time (peaks lose up to 6 in 100 of the picture's
    height), and the last is the clock's own.
  - tides: hours cannot be seen on a hundred years. Left of the clock are the last 80 hours themselves, right of it the five distances in
    even steps ("steps": true, "ticks" names them).
  - every clock of the case has its run; weather has 480 clocks and gives one day for each town, the typical one.
  - the typical line is sought among those that have the farthest distance half of them reach, and among firms whose accounts are whole; and
    there among the middle half by the size of the miss. (The first rule looked at the ratio alone. Where that is near 1 it landed on lines
    every law missed by much: the first firm shown was seven times off, the middle one 1.2 times. Changed on 27 December 2026, before anyone
    had seen the picture; no score depends on it.) "among" says beside it how far the middle one of all was missed.
  - "nearest" is the law with the smallest mean miss on this way, "nearest_end" the one nearest at the last distance, where the names and
    their "miss" stand (the same law, if both misses read the same there); "near" says both in words, and which law won the whole case if it
    is not the nearest here: "why" and "more" speak of the case.
  - a path that leaves the window is held at its edge; "off" lists those points, "said" still holds the true number.
  - "own": true means that each run has its own "axis" (prices, firms, weather, homes, and wherever one window would flatten the lines).
  - where the nearest on the way, the nearest at the end and the winner of the case are three, "near" leaves out the one at the end: two names at
    most, the case's winner last. "ended" is the head over the misses (they are those at the last distance), "end" the moment at the right edge of
    the chart, "begin" (weather) the one at its left edge, "stands" what is said in place of "The clock stands at ...".
  - "log": the height is stretched so that equal steps are equal factors. "scale" then gives a few marks with their values ([height, text]) and
    "scale_note" what they step by, beside the case or, where each run has its own axis, beside the run.
  - pairs: "z" is where nought lies on a row's rail (none on a stretched rail, which has "ticks" instead); where rows are on different measures,
    "head" stands over the first row of each.
  - "unit" says what is counted. A number in words is rounded once, to at most three figures; "right on it" is a miss that rounds to
    nought between two numbers that read the same.
  - a note speaks of the laws by the names on the screen (NAMES in screen.py), not by their ids.
  - "book" is the law of the book (Tools/laws/eras) that a voice is, where the book has it (BOOK in screen.py): the app leads from one to the
    other. Tools/laws/export.py reads it back from clocks.json and writes on each law's card how it did.
"""
import collections
import datetime
import json
import math
import re
import statistics
import sys
import pathlib
from decimal import ROUND_HALF_UP, Decimal

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path[:0] = [str(HERE), str(HERE.parent)]
import clock                                                                                 # noqa: E402
import screen                                                                                # noqa: E402
from plan import CASES                                                                       # noqa: E402
from why import WHY                                                                          # noqa: E402

OUT = ROOT / "Assets/Resources/Data/laws/clocks.json"
FIRMS = ROOT / "Tools/frontier/predict/laws/data/firms-names.csv.gz"
PLAN = {p["id"]: p for p in CASES}
MONTHS = "January February March April May June July August September October November December".split()
WORDS = ((1e12, "trillion"), (1e9, "billion"), (1e6, "million"))
FIXED = {"learning": "Solar_modules", "wolves": "wolves"}          # the title says which line
ACCOUNTS = {}
MANY = {"incomes", "homes", "prices", "firms", "margins", "learning", "weather"}
OWN = {"prices", "firms", "weather", "homes"}

# ---------------------------------------------------------------- names

LANDS = dict(row.split("|") for row in """AFG|Afghanistan
AGO|Angola
ALB|Albania
ARE|United Arab Emirates
ARG|Argentina
ARM|Armenia
AUS|Australia
AUT|Austria
AZE|Azerbaijan
BDI|Burundi
BEL|Belgium
BEN|Benin
BFA|Burkina Faso
BGD|Bangladesh
BGR|Bulgaria
BHR|Bahrain
BIH|Bosnia and Herzegovina
BLR|Belarus
BOL|Bolivia
BRA|Brazil
BRB|Barbados
BWA|Botswana
CAF|Central African Republic
CAN|Canada
CHE|Switzerland
CHL|Chile
CHN|China
CIV|Côte d'Ivoire
CMR|Cameroon
COD|DR Congo
COG|Congo
COL|Colombia
COM|Comoros
CPV|Cabo Verde
CRI|Costa Rica
CSK|Czechoslovakia
CUB|Cuba
CYP|Cyprus
CZE|Czechia
DEU|Germany
DJI|Djibouti
DMA|Dominica
DNK|Denmark
DOM|Dominican Republic
DZA|Algeria
ECU|Ecuador
EGY|Egypt
ESP|Spain
EST|Estonia
ETH|Ethiopia
FIN|Finland
FRA|France
GAB|Gabon
GBR|United Kingdom
GEO|Georgia
GHA|Ghana
GIN|Guinea
GMB|Gambia
GNB|Guinea-Bissau
GNQ|Equatorial Guinea
GRC|Greece
GTM|Guatemala
HKG|Hong Kong
HND|Honduras
HRV|Croatia
HTI|Haiti
HUN|Hungary
IDN|Indonesia
IND|India
IRL|Ireland
IRN|Iran
IRQ|Iraq
ISL|Iceland
ISR|Israel
ITA|Italy
JAM|Jamaica
JOR|Jordan
JPN|Japan
KAZ|Kazakhstan
KEN|Kenya
KGZ|Kyrgyzstan
KHM|Cambodia
KOR|South Korea
KWT|Kuwait
LAO|Laos
LBN|Lebanon
LBR|Liberia
LBY|Libya
LCA|Saint Lucia
LKA|Sri Lanka
LSO|Lesotho
LTU|Lithuania
LUX|Luxembourg
LVA|Latvia
MAR|Morocco
MDA|Moldova
MDG|Madagascar
MEX|Mexico
MKD|North Macedonia
MLI|Mali
MLT|Malta
MMR|Myanmar
MNE|Montenegro
MNG|Mongolia
MOZ|Mozambique
MRT|Mauritania
MUS|Mauritius
MWI|Malawi
MYS|Malaysia
NAM|Namibia
NER|Niger
NGA|Nigeria
NIC|Nicaragua
NLD|Netherlands
NOR|Norway
NPL|Nepal
NZL|New Zealand
OMN|Oman
PAK|Pakistan
PAN|Panama
PER|Peru
PHL|Philippines
POL|Poland
PRI|Puerto Rico
PRK|North Korea
PRT|Portugal
PRY|Paraguay
PSE|Palestine
QAT|Qatar
ROU|Romania
RUS|Russia
RWA|Rwanda
SAU|Saudi Arabia
SDN|Sudan
SEN|Senegal
SGP|Singapore
SLE|Sierra Leone
SLV|El Salvador
SRB|Serbia
STP|Sao Tome and Principe
SUN|Soviet Union
SVK|Slovakia
SVN|Slovenia
SWE|Sweden
SWZ|Eswatini
SYC|Seychelles
SYR|Syria
TCD|Chad
TGO|Togo
THA|Thailand
TJK|Tajikistan
TKM|Turkmenistan
TTO|Trinidad and Tobago
TUN|Tunisia
TUR|Turkey
TWN|Taiwan
TZA|Tanzania
UGA|Uganda
UKR|Ukraine
URY|Uruguay
USA|United States
UZB|Uzbekistan
VEN|Venezuela
VNM|Vietnam
YEM|Yemen
YUG|Yugoslavia
ZAF|South Africa
ZMB|Zambia
ZWE|Zimbabwe""".split("\n"))
ELEMENTS = dict(x.split(":") for x in (
    "Li:Lithium Be:Beryllium B:Boron C:Carbon N:Nitrogen O:Oxygen F:Fluorine Ne:Neon Na:Sodium Mg:Magnesium Al:Aluminium Si:Silicon P:Phosphorus "
    "S:Sulphur Cl:Chlorine Ar:Argon K:Potassium Ca:Calcium Sc:Scandium Ti:Titanium V:Vanadium Cr:Chromium Mn:Manganese Fe:Iron Co:Cobalt "
    "Ni:Nickel Cu:Copper Zn:Zinc Ga:Gallium Ge:Germanium As:Arsenic Se:Selenium Br:Bromine Kr:Krypton Rb:Rubidium Sr:Strontium Y:Yttrium "
    "Zr:Zirconium Nb:Niobium Mo:Molybdenum Tc:Technetium Ru:Ruthenium Rh:Rhodium Pd:Palladium Ag:Silver Cd:Cadmium In:Indium Sn:Tin "
    "Sb:Antimony Te:Tellurium I:Iodine Xe:Xenon Cs:Caesium Ba:Barium La:Lanthanum Ce:Cerium Pr:Praseodymium Nd:Neodymium Pm:Promethium "
    "Sm:Samarium Eu:Europium Gd:Gadolinium Tb:Terbium Dy:Dysprosium Ho:Holmium Er:Erbium Tm:Thulium Yb:Ytterbium Lu:Lutetium Hf:Hafnium "
    "Ta:Tantalum W:Tungsten Re:Rhenium Os:Osmium Ir:Iridium Pt:Platinum Au:Gold Hg:Mercury Tl:Thallium Pb:Lead Bi:Bismuth").split())
PROPERTY = {"weight": ("weight", ""), "density": ("density", " g/cm³"), "melt": ("melting point", " K")}
HEADS = {"weight": "Weight of one atom (hydrogen is 1)", "melt": "Melting point, in kelvin: degrees above the greatest cold there is", "density": "Density"}
AMINO = {"Ala": "Alanine", "Asp": "Aspartic acid", "Glu": "Glutamic acid", "Ile": "Isoleucine", "Leu": "Leucine", "Ser": "Serine", "Val": "Valine"}
THINGS = {"Automatic transmission": "Automatic transmission, in new cars", "Power steering": "Power steering, in new cars",       # what is counted there is no home
          "Disk brakes": "Disk brakes, in new cars", "Radial tires": "Radial tires, on new cars", "Electronic ignition": "Electronic ignition, in new cars",
          "Nox pollution controls (boilers)": "Filters for nitrogen oxides, in boilers", "Shipping container port infrastructure": "Cranes for containers, in ports",
          "RTGS adoption": "Payment within the day, at central banks", "Solar_modules": "solar panels"}
GOODS = [("a barrel", ("Crude oil",)), ("a million BTU", ("Natural gas", "Liquefied")), ("an ounce", ("Gold", "Platinum", "Silver")),       # all others: a ton
         ("a cubic metre", ("Logs", "Sawnwood")), ("a sheet", ("Plywood",)), ("for ten kilos of iron", ("Iron ore",)),
         ("a kilo", ("Cocoa", "Coffee", "Tea", "Banana", "Orange", "Beef", "Chicken", "Lamb", "Shrimps", "Sugar", "Cotton", "Rubber"))]
UNITS = {      # what is counted, as a stranger needs it beside the numbers
    "helium": "", "elements": "weight of one atom (hydrogen is 1); melting point in kelvin, degrees above the greatest cold there is",
    "sky-warmth": "kelvin: degrees above the greatest cold there is", "galaxy-ring": "in steps of about 4.8 million light years",
    "amino": "for each part of glycine, the simplest of them", "finches": "in spreads: how much the birds differ among themselves",
    "sunspots": "spots, middle of a year", "comet": "days too early or too late", "tides": "above the middle height of the sea, 1983 to 2001",
    "weather": "between the warmest and the coldest of the day", "quakes": "earthquakes of size 7 or more in a year",
    "ice-ages": "heavy oxygen in the shells of the deep sea, in 1,000 parts: the more, the more ice", "warming": "above the middle of 1951 to 1980",
    "yeast": "amount of yeast", "reindeer": "reindeer on the island", "flu-school": "boys in bed, of 763", "measles": "cases reported in two weeks",
    "lynx": "skins brought in, in a year", "wolves": "wolves on the island", "bacteria": "how fast they grow, beside the first of them",
    "moths": "dark ones among the moths caught", "sea-life": "kinds (genera) of sea animals", "farming": "from the first fields; nine of ten old villages lie nearer",
    "people-long": "people on Earth", "people-now": "people on Earth", "incomes": "for each person in a year, in dollars of 2011", "firms": "sales in a year",
    "margins": "left of each dollar of sales, before interest and tax", "homes": "homes in the USA, if nothing else is said", "learning": "for a watt of solar panel",
    "chips": "switches on the largest chip so far", "thinking": "so long a person needs for a task the machine gets right every second time",
    "prices": "in dollars of 2010"}


def firm_names():
    import csv
    import gzip
    with gzip.open(FIRMS, "rt", encoding="utf-8", newline="") as f:
        return {r["firm"]: firm_name(r["name"]) for r in csv.DictReader(f)}


def firm_name(name):
    """A firm's name as one says it: without its legal form, and not shouted. Initials, numerals and words without a vowel (LNG) stay large."""
    words = re.sub(r"\b([A-Z]) (?=[A-Z]\b)", r"\1", name.replace("\xa0", " ").replace(",", " ")).split()
    while len(words) > 1 and re.fullmatch(r"(?i)(inc|corp|corporation|co|ltd|limited|plc|llc|l\.?p|n\.?v|s\.?a)\.?|[\\/]\w+[\\/]?", words[-1]):
        words.pop()
    if name.upper() == name:
        small = {"OF", "AND", "THE", "IN", "ON", "FOR", "DE", "LA"}
        stay = [w for w in words if "." in w or len(w) < 3 or not re.search("[AEIOUY]", w) or re.fullmatch("[IVX]+", w)]
        words = [w.lower() if w in small and i else w if w in stay else "-".join(part.capitalize() for part in w.split("-")) for i, w in enumerate(words)]
    return " ".join(words).replace("Fuelcell", "FuelCell").replace("MFG.", "Mfg.")


def good_name(good):
    """A good of the World Bank's list with the measure its price is for."""
    measure = next((m for m, goods in GOODS if good.startswith(goods)), "a ton")
    return {"Tobacco, US import u.v.": "Tobacco, US imports", "Tea, avg 3 auctions": "Tea, average"}.get(good, good) + f" ({measure})"


def line_name(case, line):
    if case == "firms" or case == "margins":
        return NAMES_OF_FIRMS[line]
    if case == "incomes":
        return LANDS[line]
    if case == "prices":
        return good_name(line)
    return "" if line == "main" else THINGS.get(line, line)


def item_name(case, item):
    n = item["name"]
    if case == "elements":
        symbol, prop = n.split()
        return f"{ELEMENTS[symbol]}, {PROPERTY[prop][0]}"
    if case == "amino":
        return AMINO[n]
    if case == "finches":
        kind, _, trait, when = n.split()
        return f"{ {'fortis': 'Medium ground finch', 'scandens': 'Cactus finch'}[kind]}, beak {trait}, {when.replace('1976+77', '1976–77')}"
    if case == "sky-warmth":
        what = "Gas cloud" if n.startswith("cloud") else "Galaxy clusters"
        return f"{what}, light stretched {1 + item['z']:.2f} times"
    return {"helium": "Helium in the first gas", "galaxy-ring": "The ring in the galaxies"}[case]


# ---------------------------------------------------------------- numbers as text

def cut_at(x, place):
    """x rounded once, halves up, at the given power of ten."""
    return Decimal(repr(float(x))).quantize(Decimal(1).scaleb(place), ROUND_HALF_UP)


def whole(x):
    return int(cut_at(x, 0))


def sig(x, n):
    return 0.0 if x == 0 else float(cut_at(x, Decimal(repr(float(x))).adjusted() - n + 1))


def digits(x, decimals, commas=True, most=99):
    """x to three figures, with the decimals of the format, more if fewer than two figures would be left, but no more than `most`. It is rounded
    once, from x itself. A nought at the end is shown only in the places of the format: 8 wolves, 9.0 K."""
    d = Decimal(repr(float(x)))
    for _ in range(2):                                         # a second time only where 9.96 has become 10.0
        if d == 0:
            return f"{0:.{decimals}f}"
        first = d.adjusted()                                   # 0 for 1 to 9.99, 1 for 10 to 99.9
        last = max(first - 1 if first < 1 - decimals else max(-decimals, first - 2), -most)
        d = cut_at(d, last)
    places = max(0, -last)
    while places > decimals and d == cut_at(d, 1 - places):
        places -= 1
    return f"{d:{',' if commas else ''}.{places}f}".replace("-", "−")


def one(text):
    """1 day, not 1 days."""
    return re.sub(r"^([+−]?1 (?:day|point|cent|minute|second|hour|spot|dollar))s\b", r"\1", text)


def shape(form):
    head, flags, dec, kind, tail = re.match(r"(.*?)\{:([+,]*)\.?(\d*)([f%g])\}(.*)", form).groups()
    return "+" in flags, int(dec or 0), kind, tail


def value(case, x, plus=None, form=None):
    """A value of the case as a person reads it."""
    form = form or screen.PICTURES[case][3]
    signed, dec, kind, tail = shape(form)
    signed = signed if plus is None else plus
    most = 99 if PLAN[case]["measure"] == "log" else dec + 1             # a case that counts in factors keeps two figures, any other one place more at most
    if case in ("people-long", "people-now"):
        x, tail = x * 1e6, ""
    if case == "firms":
        tail = " dollars"
    if case == "thinking":                                              # seconds and hours, where minutes would be read as neither
        if abs(x) < 1:
            x, tail = x * 60, " seconds"
        elif abs(x) >= 120:
            x, tail = x / 60, " hours"
    if kind == "%":
        x, tail, dec = x * 100, "%" + tail, 1
    if kind == "g":
        s = f"{sig(x, 3):,g}".replace("-", "−")
    else:
        word = next((w for w in WORDS if abs(sig(x, 3)) >= w[0]), None)
        if word:
            s = digits(x / word[0], 2).rstrip("0").rstrip(".") if "." in digits(x / word[0], 2) else digits(x / word[0], 2)
            s += " " + word[1]
        else:
            s = digits(x, dec, most=most)
    if signed and x > 0 and re.search("[1-9]", s):
        s = "+" + s
    return one(s + tail)


def off(case, said, true, times=False):
    """How far off, in words. "Right on it" is a miss that rounds to nought at the digits in which misses are written here, and no other: beside a
    path that is 0.02 off, one that is 0.05 off is not right on it, though what it said may read like what came. times: see by_times."""
    if said is None or not math.isfinite(said):
        return "says nothing this far"
    d = abs(said - true)
    if case == "comet":
        return one(f"{digits(d, 0, most=1)} days") + f" too {'early' if said > true else 'late'}" if whole(d) else "right on it"
    high = "too high" if said > true else "too low"
    if PLAN[case]["measure"] == "log" and said > 0 and true > 0:
        r = max(said / true, true / said)
        if r >= 1.95 or times and r >= 1.05:
            return (f"{digits(r, 1)} times {high}" if r < 1e6 else f"{value(case, r, form='{:.0f}')} times {high}")
        d = 100 * abs(said / true - 1)
        amount, tail = str(whole(d) or digits(d, 0, most=1)), " in 100"
    else:
        amount, tail = units(value(case, d, plus=False)), ""
    if not re.search("[1-9]", amount):
        return "right on it"
    return f"{amount}{tail} {high}"


def by_times(case, row, laws):
    """Misses counted by factors can read the wrong way round in hundredths, where one is too high and another too low: 39 in 100 too high (1.4
    times) is nearer than 34 in 100 too low (1.5 times). True where the nearest of a row would not read as the nearest: then all are written as
    factors."""
    if case == "comet" or PLAN[case]["measure"] != "log" or row["true"] <= 0:
        return False
    r = [row["said"][k] / row["true"] for k in laws if (row["said"].get(k) or 0) > 0 and math.isfinite(row["said"][k])]
    r = sorted((x for x in r if max(x, 1 / x) < 1.95), key=lambda x: max(x, 1 / x))
    written = [round(100 * abs(x - 1)) for x in r]
    return bool(written) and written[0] > min(written)


def units(text):
    """A difference between shares of 100 is told in points."""
    return one(text[:-7] + " points") if text.endswith(" of 100") else text


def mean_miss(case, m):
    """A mean miss in words. That of a chance is a square (chance less what came, 0 or 1); a coin, 50 in 100 for everything, always has 0.25."""
    if m is None:
        return ""
    p = PLAN[case]
    if p["kind"] == "chance":
        return f"{whole(100 * m / 0.25)} in 100 of a coin's miss"
    if p["measure"] == "log":
        f = math.exp(m)
        return f"{digits(f, 1)} times off" if f >= 1.95 else f"{digits(100 * (f - 1), 0)} in 100 off"
    if case == "comet":
        return one(f"{digits(m, 0, most=1)} days") + " off"
    return units(value(case, m, plus=False)) + " off"


# ---------------------------------------------------------------- moments as text

def year_text(y):
    """A year of the cases: below zero is before our era."""
    y = int(math.floor(y + 1e-9))
    return (f"{-y:,} BCE" if y <= -10000 else f"{-y} BCE") if y < 0 else str(y)


def date_text(d):
    return f"{d.day} {MONTHS[d.month - 1]} {d.year}"


def comet_date(k):
    if k == 0:
        return "9 February 1986", 1986
    d = json.loads((HERE / "cases/data/comet.json").read_text(encoding="utf-8"))
    y, month, day = re.match(r"(-?\d+)-(\w{3})-(\d+)", d["returns"][k - 1]["date"]).groups()
    y = int(y)                                                  # astronomical: 0 is 1 BCE
    m = next(x for x in MONTHS if x.startswith(month))
    era = f"{1 - y} BCE" if y <= 0 else f"{y} CE" if y < 1000 else str(y)
    return f"{int(day)} {m} {era}", era


def moment(case, t, mod=None):
    """A moment of the case's own clock as text."""
    if case == "comet":
        return str(comet_date(int(round(t)))[1])
    if case in ("tides", "weather"):
        return date_text(datetime.date(1900, 1, 1) + datetime.timedelta(days=math.floor(t)))
    if case == "measles":
        d = mod.FIRST + datetime.timedelta(days=14 * t + 7)
        return f"{MONTHS[d.month - 1]} {d.year}"
    if case in ("yeast", "flu-school"):
        return f"{'hour' if case == 'yeast' else 'day'} {t:g}"
    if case == "bacteria":
        return f"Generation {t:,.0f}"
    if case in ("ice-ages", "sea-life"):
        years = -t * (1000 if case == "ice-ages" else 1e6)
        if years <= 0:
            return "today" if years == 0 else f"{value(case, -years, form='{:,.0f}')} years ahead"
        return (f"{years / 1e6:,.0f} million years ago" if years >= 1e6 else f"{years:,.0f} years ago")
    if case == "thinking":
        y = int(t + 1e-9)
        m = int((t - y) * 12 + 1e-6)
        return str(y) if m == 0 else f"{MONTHS[m]} {y}"
    return year_text(t)


# ---------------------------------------------------------------- a line

STEPS = {1: "ten times", 2: "a hundred times", 3: "a thousand times", 4: "ten thousand times"}


def marks(lo, hi, told):
    """A few marks for a height stretched by factors, between ln lo and ln hi: ([[0 to 1, value]], what one mark is to the one below)."""
    def inside(x):
        return lo + 0.07 * (hi - lo) < math.log(x) < hi - 0.07 * (hi - lo)

    def among(mantissas):
        return [m * 10.0 ** k for k in range(-6, 16) for m in mantissas if inside(m * 10.0 ** k)]

    found, note = among((1,)), ""
    if len(found) >= 2:
        stride = math.ceil(len(found) / 4)
        found = found[(len(found) - 1) % stride::stride]
        note = f"Each mark is {STEPS[stride]} the one below."
    else:
        found = among((1, 2, 5))
        if len(found) < 2:
            found = among((1, 1.5, 2, 3, 5, 7))

    def short(x):
        return one(re.sub(r"\.(\d*?)0+(?= |$)", lambda m: "." + m[1] if m[1] else "", told(x)))

    return [[round((math.log(x) - lo) / (hi - lo), 4), short(x)] for x in found], note

def miss_of(plan, row, law, simple, capped=True):
    """As clock.py scores it: silence gets the miss of the worst simple guess, and the miss of a chance is squared. capped=False: past the
    greatest miss that is counted, too, for telling which of two that went far astray went less far."""
    def one(k):
        m = clock.miss(plan["measure"], row["said"].get(k), row["true"])
        return m * m if m is not None and plan["kind"] == "chance" else m

    m = one(law)
    if m is None:
        m = max((x for x in map(one, simple) if x is not None), default=None)
    return None if m is None else min(m, plan.get("cap", 1e9)) if capped else m


def total(plan, rows, law):
    """The mean miss, from results.json itself: scores.json keeps four figures, and a number is to be rounded once."""
    simple = [k for k in rows[0]["said"] if k in plan["simple"]]
    v = [miss_of(plan, r, law, simple) for r in rows]
    v = [x for x in v if x is not None]
    return sum(v) / len(v) if v else None


def whole_accounts(mod, firm, last):
    """Do our accounts hold this firm whole, up to the last year shown? Income above sales, or sales that leap more than tenfold within a year, say
    no: such figures are of a part of the firm (its case's note tells of them), and here they would stand under its name."""
    if not ACCOUNTS:
        ACCOUNTS.update((column, mod._accounts.read(column)) for column in ("sales", "op", "net"))
    sales = {y: x for y, x in ACCOUNTS["sales"][firm].items() if y <= last and x > 0}
    if any(ACCOUNTS[column].get(firm, {}).get(y, 0) > x for column in ("op", "net") for y, x in sales.items()):
        return False
    return all(max(x / sales[y - 1], sales[y - 1] / x) <= 10 for y, x in sales.items() if y - 1 in sales)


def typical(case, sc, plan, rows):
    """For one clock or town: among the middle half of the lines by how far the best law missed them, the one whose own ratio lies nearest to the
    case's; ties by name. rows: {line: [rows]}."""
    aheads = sorted({r["ahead"] for v in rows.values() for r in v}, reverse=True)
    far = next(a for a in aheads if 2 * sum(any(r["ahead"] == a for r in v) for v in rows.values()) >= len(rows))
    best = []
    for line, v in rows.items():
        if not any(r["ahead"] == far for r in v):
            continue
        a, b = total(plan, v, sc["best_law"]), total(plan, v, sc["best_simple"])
        if a is None or not b:
            continue
        best.append((abs(a / b - sc["ratio"]), line_name(case, line), line, a))
    if len(best) > 3:
        by_miss, quarter = sorted(best, key=lambda x: (x[3], x[1])), len(best) // 4
        best = by_miss[quarter:len(by_miss) - quarter]
    return min(best)[2] if best else None


def chosen_runs(case, sc, plan, rows, mod):
    """[(clock, line, rows, the rows of all lines it stands for)], every clock of the case in the order of the time bar, and the clock marked first."""
    key = screen.PICTURES[case][1]
    if case in FIXED:
        rows = [r for r in rows if r["line"] == FIXED[case]]
    by = collections.defaultdict(lambda: collections.defaultdict(list))
    for r in rows:
        by[r["clock"]][r["line"]].append(r)
    out = []
    if case == "weather":
        for town in sorted({r["line"] for r in rows}):
            days = {c: lines[town] for c, lines in by.items() if town in lines}
            c = typical(case, sc, plan, days)
            out.append((c, town, days[c], list(days.values())))
        out.sort(key=lambda r: (r[0], r[1]))
        return out, None
    for c, lines in sorted(by.items()):
        if case in ("firms", "margins"):
            lines = {f: v for f, v in lines.items() if whole_accounts(mod, f, c + max(r["ahead"] for r in v))}
        line = typical(case, sc, plan, lines) if len(lines) > 1 else next(iter(lines))
        out.append((c, line, lines[line], list(lines.values())))
    if key is not None and key not in [r[0] for r in out]:
        key = out[0][0]                                        # tides: the "1" of screen.py is the first clock
    if case == "comet":
        out.sort(key=lambda r: r[0])
    return out, key


def among(case, sc, plan, rows, group):
    """How far the middle one of all these lines was missed, beside the one that is shown: typical in the ratio is not the same as
    typical in the size of the miss."""
    what = {"incomes": "countries", "firms": "firms", "margins": "firms", "prices": "goods", "weather": "days"}[case]

    def by(m):
        return mean_miss(case, m).removesuffix(" off")

    law = sc["best_law"]
    return (f'One of {len(group)} {what}. On the whole way "{screen.name(case, law)}" missed the middle one by '
            f"{by(statistics.median(total(plan, v, law) for v in group))}, this one by {by(total(plan, rows, law))}.")


def laws_shown(sc, plan, case):
    """At most five: the best law, the best simple guess, "It stays as it is", then the next best."""
    given = {k for k, _, numbers, *_ in plan["laws"] if numbers == "given"}
    have = [k for k, v in sc["laws"].items() if v["miss"] is not None and k not in given]
    first = [sc["best_law"], sc["best_simple"], "stays"]
    out = []
    for k in first + sorted(have, key=lambda k: (sc["laws"][k]["miss"], k)):
        if k in have and k not in out:
            out.append(k)
    return out[:5]


def known_points(points, left, at, dense):
    """(t, x) from `left` to the clock `at`, at most 80: means of equal spans where there are more."""
    p = [(t, x) for t, x in points if left - 1e-9 <= t <= at + 1e-9]
    if not p:
        p = [q for q in points if q[0] <= at][-1:]
    now = [q for q in points if q[0] <= at + 1e-9][-1][1]
    if len(p) > 80 and not dense:
        a, width = p[0][0], (p[-1][0] - p[0][0]) / 79
        spans = collections.defaultdict(list)
        for t, x in p:
            spans[min(int((t - a) / width), 78)].append((t, x))
        p = [(sum(t for t, _ in v) / len(v), sum(x for _, x in v) / len(v)) for _, v in sorted(spans.items())]
    p = p[-80:]
    if at - p[-1][0] > 1e-9:
        p = p[-79:] + [(at, now)]
    else:
        p[-1] = (at, now)
    return p, now


def nearest(case, sc, plan, rows, paths):
    """Which path came nearest: over the whole way (mean miss, as the case is counted) and at the last distance (whose misses stand beside the names).
    The two are often not the same law, and neither need be the law that wins the case, of which why and more speak: "near" says which is which."""
    simple = [k for k in rows[0]["said"] if k in plan["simple"]]
    means = {law: total(plan, rows, law) for law in paths}
    way = min((k for k in means if means[k] is not None), key=lambda k: means[k])
    ends = {law: miss_of(plan, rows[-1], law, simple, capped=False) for law in paths}
    end = min((k for k in ends if ends[k] is not None), key=lambda k: (ends[k], k != way))

    times = by_times(case, rows[-1], paths)

    def told(k):
        return re.sub(" too (high|low|early|late)$", "", off(case, rows[-1]["said"].get(k), rows[-1]["true"], times))

    if told(end) == told(way):                                 # both misses read the same: no second name
        end = way

    def named(k):
        return screen.name(case, k)

    if end == way:
        text = f"Nearest: {named(way)}."
    elif way != sc["won"]:                                       # three would be said: the head over the misses carries the end
        text = f"Nearest on the whole way: {named(way)}."
    else:
        text = f"Nearest on the whole way: {named(way)}. At the end: {named(end)}."
    if way != sc["won"]:
        text += f" Over all {sc['forecasts']:,} forecasts: {named(sc['won'])}."
    return dict(nearest=way, nearest_end=end, near=text)


def line_picture(case, sc, mod, result):
    plan = PLAN[case]
    lines = mod.data()
    runs, key = chosen_runs(case, sc, plan, result["rows"], mod)
    shown = laws_shown(sc, plan, case)
    log = plan["measure"] == "log"
    comet, tides = case == "comet", case == "tides"
    far = max(r["ahead"] for _, _, rows, _ in runs for r in rows)

    def f(x):
        if comet:
            return math.copysign(math.log1p(abs(x) / 10), x)
        if log:
            return math.log(x) if x > 0 else -1e9
        return float(x)

    def back(v):
        if comet:
            return math.copysign(10 * math.expm1(abs(v)), v)
        return math.exp(v) if log else v

    built = []
    for at, line, rows, group in runs:
        rows = sorted(rows, key=lambda r: r["ahead"])
        if comet:
            known, now = [(k, 0.0) for k, _ in lines[line] if k <= at], 0.0
        else:
            points = lines[line]
            start = points[0][0]
            if case == "weather":
                left = at - 3 * far
            elif tides:
                left = at - 79 / 24
            else:
                first = min(max(lines[ln][0][0], c - 2 * far) for c, ln, _, _ in runs)
                left = max(start, first, at - 5 * far)
            known, now = known_points(points, left, at, case == "weather" or tides)
        came = [(at, now)] + [(at + r["ahead"], 0.0 if comet else r["true"]) for r in rows]
        paths = {}
        for law in shown:
            said = [(at + r["ahead"], r["said"][law] - r["true"] if comet else r["said"][law], r) for r in rows
                    if r["said"].get(law) is not None and math.isfinite(r["said"][law])]
            if said:
                paths[law] = [(at, now, None)] + said
        built.append(dict(at=at, line=line, rows=rows, group=group, known=known, now=now, came=came, paths=paths))

    def window(group):
        if comet:
            top = max(abs(f(x)) for b in group for p in b["paths"].values() for _, x, _ in p)
            return -top, top
        base = [f(x) for b in group for _, x in b["known"] + b["came"]]
        best = [f(x) for b in group for _, x, _ in b["paths"].get(sc["best_law"], [])]
        base = [v for v in base + best if v > -1e8]
        lo, hi = min(base), max(base)
        span = hi - lo or abs(hi) or 1.0
        near = [f(x) for b in group for p in b["paths"].values() for _, x, _ in p if lo - 0.6 * span <= f(x) <= hi + 0.6 * span]
        lo, hi = min([lo] + near), max([hi] + near)
        pad = 0.05 * (hi - lo or abs(hi) or 1.0)
        least = min(x for b in group for _, x in b["known"] + b["came"])
        low, high = lo - pad, hi + pad
        if not log and least >= 0 and case not in ("warming",):          # no window below nought for what cannot be below it
            low = max(low, 0.0)
        if case in ("homes", "moths"):
            high = min(high, 100.0)
        if case == "flu-school":                                                 # no window above the boys there are
            high = min(high, f(mod.BOYS))
        return low, high

    common = window(built)
    heights = []
    for b in built:
        v = [f(x) for _, x in b["known"] + b["came"] if f(x) > -1e8]
        heights.append((max(v) - min(v)) / (common[1] - common[0]))
    own = case in OWN or (not comet and len(built) > 1 and case in MANY and statistics.median(heights) < 0.15)
    ticks = sorted({r["ahead"] for b in built for r in b["rows"]})

    alone = case in ("weather", "homes")                       # every run looks at its own years
    if not comet and not tides and not alone:
        t_left = min(b["known"][0][0] for b in built)
        t_right = max(b["came"][-1][0] for b in built)

    def time_axis(b):
        """(t -> 0..1, [left text, right text])"""
        if comet:
            end = max(x["came"][-1][0] for x in built)
            return (lambda t: t / end), ["1986", moment(case, end)]
        if tides:
            def u(t):
                d = t - b["at"]
                return 0.4 * (1 + d * 24 / 79) if d <= 1e-9 else 0.4 + 0.6 * (min(range(len(ticks)), key=lambda i: abs(ticks[i] - d)) + 1) / len(ticks)
            return u, ["80 hours before", "100 years after"]
        if case == "weather":
            a, z = b["at"] - 3 * far, b["at"] + far
        elif case == "homes":
            a, z = b["known"][0][0], b["came"][-1][0]
        else:
            a, z = t_left, t_right
        return (lambda t: (t - a) / (z - a)), [moment(case, a, mod), moment(case, z, mod)]

    def told(b, x):
        """A value of this run as text. The goods get their money here: plywood stands in the Bank's table in cents, all others in dollars."""
        return one(value(case, x / 100 if b["line"] == "Plywood" else x) + " dollars") if case == "prices" else value(case, x)

    def v_axis(w, b):
        if comet:
            top = value(case, back(w[1]), form="{:,.0f} days")
            return [f"{top} too late", f"{top} too early"]
        return [told(b, back(w[0])), told(b, back(w[1]))]

    cs = [b["at"] for b in built]
    if comet:
        bar = [b["at"] / max(cs) for b in built]
    else:
        bar = [0.5 if max(cs) == min(cs) else (c - min(cs)) / (max(cs) - min(cs)) for c in cs]
    out = []
    for i, b in enumerate(built):
        u, t_text = time_axis(b)
        w = window([b]) if own else common

        def place(t, x, w=w, u=u):
            return [round(min(max(u(t), 0), 1), 4), round(min(max((f(x) - w[0]) / (w[1] - w[0]), 0), 1), 4)]

        run = dict(clock=moment(case, b["at"], mod), t=round(bar[i], 4), line=line_name(case, b["line"]))
        # the moment the misses are counted at, which is the right edge of the chart
        last = b["rows"][-1]["ahead"]
        end = "100 years on" if tides else moment(case, b["at"] + last, mod)
        run["ended"] = f"At the end, {end.replace('Generation', 'generation')}:"
        if not tides:                                                        # there the steps are named
            run["end"] = end
        if case == "weather":                                                # the window begins two reaches before the clock
            run["begin"] = [round(u(b["at"] - 2 * last), 4), moment(case, b["at"] - 2 * last, mod)]
        if comet:
            run["stands"] = f"Known: back to {run['clock']}."
        if key is not None and b["at"] == key:
            run["first"] = True
        if case == "weather":
            run["line"] = b["line"]
        run["known"] = [place(t, x) for t, x in b["known"]]
        run["came"] = [place(t, x) for t, x in b["came"]]
        farthest = b["rows"][-1]
        run["paths"] = []
        times = by_times(case, farthest, b["paths"])
        for law, p in b["paths"].items():
            at = [place(t, x) for t, x, _ in p]
            if comet:
                said = ["right on it"] + [off(case, r["said"][law], r["true"]) for _, _, r in p[1:]]
            else:
                said = [told(b, x) for _, x, _ in p]
            row = dict(law=law, name=screen.name(case, law), at=at, said=said,
                       miss=off(case, farthest["said"].get(law), farthest["true"], times))
            cut = [k for k, (_, x, _) in enumerate(p) if not w[0] - 1e-9 <= f(x) <= w[1] + 1e-9]
            if cut:
                row["off"] = cut
            run["paths"].append(row)
        if comet:
            run["truth"] = [comet_date(int(round(t)))[0] for t, _ in b["came"]]
        else:
            run["truth"] = [told(b, x) for _, x in b["came"]]
        run.update(nearest(case, sc, plan, b["rows"], b["paths"]))
        if case in MANY - {"learning", "homes"}:                                # there the title names the line, or a clock has but one to five
            run["among"] = among(case, sc, plan, b["rows"], b["group"])
        if own:
            run["axis"] = dict(t=t_text, v=v_axis(w, b))
            if log:
                run["scale"], run["scale_note"] = marks(w[0], w[1], lambda x, b=b: told(b, x))
        out.append(run)
    if not any(r.get("first") for r in out):
        out[0]["first"] = True
    first = next(i for i, r in enumerate(out) if r.get("first"))
    u, t_text = time_axis(built[first])
    picture = dict(kind="line", log=log or comet, unit=UNITS[case], axis=dict(t=t_text, v=v_axis(window([built[first]]) if own else common, built[first])), own=own, runs=out)
    if comet:                                                                # days to both sides of nought, stretched the same way
        top = common[1]
        days = [n for n in (100, 1000, 10000) if f(n) < 0.93 * top]
        picture["scale"] = [[round(0.5 + sign * f(n) / (2 * top), 4), f"{n:,}"] for sign in (-1, 1) for n in days]
        picture["scale_note"] = "Each mark is ten times as many days as the one nearer the middle."
    elif log and not own:
        picture["scale"], picture["scale_note"] = marks(common[0], common[1], lambda x: told(built[first], x))
    if tides:
        picture["steps"] = True
        picture["ticks"] = [[round(0.4 + 0.6 * (i + 1) / len(ticks), 4), text] for i, text in
                            enumerate(["30 days", "1 year", "10 years", "50 years", "100 years"])]
    return picture


# ---------------------------------------------------------------- pairs, share, miss

def pairs_picture(case, sc, mod, result):
    plan = PLAN[case]
    items = {i["name"]: i for i in mod.data()["items"]}
    law, guess = sc["best_law"], sc["best_simple"]
    rows = sorted(result["rows"], key=lambda r: (miss_of(plan, r, law, [guess]) if miss_of(plan, r, law, [guess]) is not None else 1e9, r["line"]))
    n = min(12, len(rows))
    rows = [rows[round(i * (len(rows) - 1) / (n - 1))] for i in range(n)] if n > 1 else rows
    log = case == "amino"

    def scale(r):
        """The rows that share a rail's measure: at the elements one property, else all."""
        return r["line"].split()[1] if case == "elements" else ""

    def vals(r):
        return [v for v in (r["true"], r["said"].get(law), r["said"].get(guess)) if v is not None]

    ends = {}
    for r in rows:
        ends.setdefault(scale(r), []).extend(vals(r))
    if case == "elements":                                       # each measure by itself, or three scales would stand one under another unsaid
        rows = sorted(rows, key=lambda r: list(PROPERTY).index(scale(r)))
    out, ticks, last = [], [], None
    for r in rows:
        v = ends[scale(r)]
        if log:
            lo, hi = math.log(min(v)) - 0.1, math.log(max(v)) + 0.1
        else:
            lo, hi = min(0, min(v) * 1.1), max(0, max(v) * 1.08)
        tail = PROPERTY[scale(r)][1] if case == "elements" else ""

        def place(x):
            return None if x is None else round(min(max(((math.log(x) if log else x) - lo) / (hi - lo), 0), 1), 4)

        def words(x):
            return "" if x is None else value(case, x) + tail

        s, g = r["said"].get(law), r["said"].get(guess)
        row = dict(name=item_name(case, items[r["line"]]), measured=words(r["true"]), m=place(r["true"]), said=words(s), s=place(s), guess=words(g), g=place(g))
        if log:
            ticks = [[place(x), f"{x:g}"] for x in (10.0 ** k for k in range(-6, 7)) if lo < math.log(x) < hi]
        else:
            row["z"] = place(0.0)
        if case == "elements":
            row["name"] = row["name"].removesuffix(f", {PROPERTY[scale(r)][0]}")
            if scale(r) != last:
                row["head"], last = HEADS[scale(r)], scale(r)
        out.append(row)
    picture = dict(kind="pairs", unit="" if case == "elements" else UNITS[case], log=log, said_name=screen.name(case, law),
                   guess_name=screen.name(case, guess), of=len(result["rows"]), rows=out)
    if log:
        picture["ticks"], picture["scale_note"] = ticks, "Equal steps along a rail are equal factors."
    return picture


def share_picture(case, sc, mod, result):
    plan, law = PLAN[case], sc["best_law"]
    if case == "elections":
        items = mod.data()["items"]
        said = [r["said"][law] for r in result["rows"]]
        was = {i["name"]: i["last"] for i in items}
        n = len(result["rows"])
        lost_said = sum(r["said"][law] < was[r["line"]] for r in result["rows"])
        lost = sum(r["true"] < was[r["line"]] for r in result["rows"])
        points_said = statistics.mean(was[r["line"]] - s for r, s in zip(result["rows"], said))
        points = statistics.mean(was[r["line"]] - r["true"] for r in result["rows"])
        return dict(kind="share", after="at the next election", counted="Lost votes",
                    groups=[dict(name="Governing parties that lose votes", n=n, said=whole(100 * lost_said / n), came=whole(100 * lost / n))],
                    points=dict(said=f"{digits(points_said, 2)} points lost", came=f"{digits(points, 1)} points lost"))
    ahead = {"genera": 10, "empires": 100, "democracies": 10, "leaders": 5, "chiefs": 5}[case]
    data = mod.data()
    units = {str(u["id"]): u for u in data["units"]}
    rows = [r for r in result["rows"] if r["ahead"] == ahead and r["said"].get(law) is not None]
    if case in ("genera", "empires"):                            # thirds of the age at the clock
        order = sorted(rows, key=lambda r: (r["clock"] - units[r["line"]]["start"], r["line"], r["clock"]))
        n = len(order)
        names = ["The youngest third", "The middle third", "The oldest third"]
        groups = [(names[i], order[n * i // 3:n * (i + 1) // 3]) for i in range(3)]
    else:
        of = collections.defaultdict(list)
        known = {}
        for r in rows:
            c = r["clock"]
            if case != "chiefs" and c not in known:
                known[c] = clock.Known(c, units=clock.cut_units(data["units"], c))
            u = units[r["line"]]
            if case == "democracies":
                of[mod.classes(known[c], ahead)["third"](u, c)].append(r)
            elif case == "leaders":
                of[0 if mod.rules(u, c)[0] else 1].append(r)
            else:
                of[min(mod.years_in(u, c), 2)].append(r)
        names = {"democracies": ["The poor third", "The middle third", "The rich third"], "leaders": ["Democracies", "The rest"],
                 "chiefs": ["In the job under 2 years", "2 to 5 years", "Over 5 years"]}[case]
        groups = [(names[i], of[i]) for i in range(len(names))]
    out = [dict(name=name, n=len(v), said=whole(100 * statistics.mean(r["said"][law] for r in v)), came=whole(100 * statistics.mean(r["true"] for r in v)))
           for name, v in groups]
    if any(g["n"] < 20 for g in out):
        sys.exit(f"{case}: a group of fewer than 20")
    what = {"genera": "after 10 million years", "empires": "after 100 years", "democracies": "after 10 years"}.get(case, "after 5 years")
    return dict(kind="share", after=what, counted="Still there", groups=out)


def miss_picture(case, sc, mod, result):
    plan = PLAN[case]
    shown = laws_shown(sc, plan, case)[:4]
    aheads = sorted({r["ahead"] for r in result["rows"]})
    by = {k: [total(plan, [r for r in result["rows"] if r["ahead"] == a], k) for a in aheads] for k in shown}
    top = max(m for v in by.values() for m in v)
    rows = [dict(law=k, name=screen.name(case, k),
                 at=[[f"{a:g} year{'' if a == 1 else 's'}", mean_miss(case, m), round(m / top, 4)] for a, m in zip(aheads, by[k])]) for k in shown]
    return dict(kind="miss", unit=UNITS[case], rows=rows)


# ---------------------------------------------------------------- a case

CUT = {       # in the notes: case -> what is cut out, what stands there instead
    "elections": [(" (19 of Israel, 9 of Italy, 9 of France)", ""), (" (Cyprus 1981)", "")],                    # may not be passed on: own sums only
    "sunspots": [("The numbers may not be passed on: without the fetch script this case does not run.", "The numbers may not be passed on, so only the misses stand here.")],
    "helium": [("(helium-fraction: rates", "(rates")],
    "reindeer": [("runs into the cap.", "runs into the greatest miss that is counted, 20 times.")],
    "finches": [("scandens after 1976 and 1977", "the cactus finch after 1976 and 1977"), ("For fortis in 1985", "For the medium ground finch in 1985")],
    "sea-life": [("the package's list of genera", "Sepkoski's list of genera"),
                 ("The package's own total_counts are not used", "The ready-made totals of the source are not used")],
    "empires": [("Rome from -800", "Rome from 800 BCE"), ("for the base rate", 'for "The usual share"')],
    "democracies": [("the miss of the base rate", 'the miss of "The usual share"')],
    "firms": [("gives r of about", "gives r, the part of a lead in growth that is kept a year later, of about")],
    "learning": [(", Photovoltaics_2)", ")")],
    "tides": [("The program does not peek at this case (its clocks hang on its line); nonsense", "No law looked ahead: nonsense")],
    "weather": [("The program does not peek at this case; nonsense", "No law looked ahead: nonsense")],
    "lynx": [("the grid on which fits.beat looks for the period", "the grid on which the period is looked for")],
    "thinking": [(" (see CHANGES)", "")]}
BARE = {"wolves": ["chase"], "sea-life": ["stays"], "firms": ["fade"], "margins": ["fade", "stays"], "prices": ["return"]}    # laws a note calls by a word without a hyphen


def note_text(case, sc):
    """The note as a stranger can read it: the laws by the names that stand on the screen, nothing that may not be passed on, no pointers into the program."""
    note = sc["note"]
    for cut, put in CUT.get(case, []):
        if cut not in note:
            sys.exit(f"{case}: its note has changed: see CUT")
        note = note.replace(cut, put)
    laws = sorted(sc["laws"], key=len, reverse=True)
    ids = [f"'{re.escape(k)}'" for k in laws] + [rf"(?<![\w-]){re.escape(k)}(?![\w-])" for k in laws if "-" in k or k in BARE.get(case, [])]
    note = re.sub("|".join(ids), lambda m: f'"{screen.name(case, m.group().strip(chr(39)))}"', note)
    return plain(note)


def plain(text):
    """Old years as the app writes them, a true minus, and no pointers into the repository."""
    text = re.sub(r" \((?:Tools/[^)]*|see [A-Z]+)\)|; table and page of each in fetch/\w+\.py", "", text)
    text = re.sub(r"\bBC\b", "BCE", re.sub(r"(\d) AD\b", r"\1 CE", text))
    return re.sub(r"(?<![\w)/])-(?=\d)", "−", text)


def closed(source):
    """A source of which no single year, land or person may go into the picture."""
    if "nothing of it is kept here" in source.get("what", ""):
        return False
    return "none stated" in source["licence"] or re.search(r"\bNC\b", source["licence"]) is not None


def titles(case, run_clock):
    """(title of the first run, template for the others). A date written into a title that is the clock itself gives way to it."""
    t = screen.PICTURES[case][2]
    if case in ("ice-ages", "sea-life", "farming", "bacteria"):
        t = "{clock}. " + t.split(". ", 1)[1]
    shown = run_clock or ""
    title = t.replace("{clock}", shown)
    return title[:1].upper() + title[1:], t


def case_data(case, sc, result):
    plan = PLAN[case]
    mod = clock.load(case)
    kind = screen.PICTURES[case][0]
    picture = dict(line=line_picture, pairs=pairs_picture, share=share_picture, miss=miss_picture)[kind](case, sc, mod, result)
    first = next((r for r in picture.get("runs", []) if r.get("first")), None)
    title, template = titles(case, first["clock"] if first else "")

    def named(k):
        return dict(id=k, name=screen.name(case, k))

    def against(k):
        """The mean miss of a law against that of the best simple guess, rounded once."""
        return float(cut_at(total(plan, result["rows"], k) / total(plan, result["rows"], sc["best_simple"]), -2))

    given = {k for k, _, numbers, *_ in plan["laws"] if numbers == "given"}
    laws = []
    for k, v in sorted(sc["laws"].items(), key=lambda kv: (kv[1]["miss"] is None, kv[1]["miss"] or 0, kv[0])):
        m = None if v["miss"] is None else total(plan, result["rows"], k)
        if m is not None and abs(m - v["miss"]) > 1e-3 * m:
            sys.exit(f"{case}: the mean miss of {k} is {m:.5g} here and {v['miss']:.5g} in scores.json. Nothing written.")
        row = dict(named(k), ratio=None if v["ratio"] is None else against(k), miss=mean_miss(case, m))
        if k in given:
            row["given"] = True
        if k in screen.BOOK.get(case, {}):
            row["book"] = screen.BOOK[case][k]
        laws.append(row)
    w = WHY[case]
    out = dict(id=case, tier=plan["tier"], name=sc["name"], title=title, title_for=template, moment=w["moment"], why=w["why"], more=w["more"], turned=sc["turned"],
               verdict=sc["verdict"], ratio=against(sc["best_law"]), won=named(sc["won"]), best_law=named(sc["best_law"]), best_simple=named(sc["best_simple"]),
               expected=named(sc["expected"]), sure=sc["sure"], laws=laws, forecasts=sc["forecasts"],
               sources=[dict(what=plain(s["what"]), source=plain(s["source"]), url=s.get("url", "")) for s in sc["sources"]], note=note_text(case, sc))
    out.update(picture)
    return out


def sound(cases, scores):
    """What --check holds beside the bytes: nothing closed is shown singly, every place lies in the picture, every path starts at the clock."""
    bad = []
    for c in cases:
        if any(closed(s) for s in scores[c["id"]]["sources"]):
            if c["kind"] in ("line", "pairs"):
                bad.append(f"{c['id']}: a source that may not be passed on stands behind a picture of single values")
            told = " ".join([c["note"], c["why"], c["more"], c["moment"]] + [g["name"] for g in c.get("groups", [])])
            bad += [f"{c['id']}: a land by name from a source that may not be passed on: {land}" for land in LANDS.values() if re.search(rf"\b{land}\b", told)]
        for r in c.get("runs", []):
            start = r["came"][0]
            for p in r["paths"]:
                if p["at"][0] != start or (r["known"] and r["known"][-1] != start):
                    bad.append(f"{c['id']} {r['clock']}: {p['law']} does not start at the clock")
                if len(p["at"]) != len(p["said"]):
                    bad.append(f"{c['id']} {r['clock']}: {p['law']} has not a text for each point")
            every = r["known"] + r["came"] + [q for p in r["paths"] for q in p["at"]]
            if any(not 0 <= v <= 1 for q in every for v in q) or len(r["known"]) > 80:
                bad.append(f"{c['id']} {r['clock']}: outside the picture")
    return bad


def build():
    results = HERE / "results.json"
    if not results.exists():
        sys.exit("Tools/laws/clock/results.json is missing: it is not in the repository. Run python3 Tools/laws/clock/clock.py first. Nothing written.")
    results = json.loads(results.read_text(encoding="utf-8"))
    scores = json.loads((HERE / "scores.json").read_text(encoding="utf-8"))
    for case, sc in scores.items():                                 # results.json must be the run that was scored
        r = results.get(case)
        if r is None or len(r["rows"]) != sc["forecasts"] or r["won"] != sc["won"]:
            sys.exit(f"results.json does not fit scores.json at {case}: run clock.py and scores.py. Nothing written.")
    cases = [case_data(case, sc, results[case]) for case, sc in scores.items()]
    bad = sound(cases, scores)
    if bad:
        sys.exit("\n".join(bad))
    tiers = {}
    for c in cases:
        t = tiers.setdefault(c["tier"], dict(better=0, draw=0, worse=0, of=0))
        t[c["verdict"]] += 1
        t["of"] += 1
    beat = "Bright plates beat “as before”: at least a tenth nearer, or 3 in 100 where a chance is foretold."
    return dict(beat=beat, tiers=tiers, cases=cases)


def main():
    data = build()
    text = json.dumps(data, ensure_ascii=False, separators=(",", ":"), allow_nan=False).replace('},{"id":', '},\n{"id":') + "\n"
    if sys.argv[1:] == ["--check"]:
        if not OUT.exists() or OUT.read_text(encoding="utf-8") != text:
            sys.exit("clocks.json is not what would be written: run python3 Tools/laws/clock/export.py")
        print("clocks.json is as it would be written")
        return
    OUT.parent.mkdir(parents=True, exist_ok=True)
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print(f"{len(data['cases'])} clocks, {sum(len(c.get('runs', [])) for c in data['cases'])} runs; {OUT.stat().st_size:,} bytes; {data['tiers']}")


NAMES_OF_FIRMS = firm_names()

if __name__ == "__main__":
    main()
