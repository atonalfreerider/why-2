"""The cases for the reading test. Plan: PLAN.md (locked); order: Docs/handoff/orders/R22-cases-to-read.md. No Jev is asked here and nothing is scored.

    python3 -I Tools/laws/reads/cases.py [firms|states|leaders]      without a word: all three

Raw files lie in ~/.cache/why2-laws/raw/reads, the cases in ~/.cache/why2-laws/reads. No text goes into the repository.

Known fault, found on 27 December 2026 after the test had been scored, and left as it was so that the cases stay the ones that were
asked: leaders() looks the kind of government up by the bare number of the state. The book of leaders gives Germany 260 for all
years and the Soviet Union 365; the book of democracies gives Germany 255 after 1990 and the Soviet Union 364. So no leader of
united Germany or of the Soviet Union is among the cases or in the shares they are compared with. Clock/terms.py and
today/heads.py join the two by state and year (number() in clock/cases/fetch/leaders.py) and are not touched by this.
"""
import collections
import csv
import datetime as dt
import gzip
import json
import math
import pathlib
import random
import re
import shutil
import struct
import sys
import unicodedata
import urllib.request
import xml.etree.ElementTree as ET
import zipfile

HERE = pathlib.Path(__file__).resolve().parent
CACHE = pathlib.Path.home() / ".cache" / "why2-laws"
RAW, OUT = CACHE / "raw" / "reads", CACHE / "reads"
ACCOUNTS = HERE.parents[1] / "frontier" / "predict" / "laws" / "data"
SEED = 2712

# name in raw/reads, address, where another helper may already have it
FILES = {
    "2014.zip": ("https://zenodo.org/api/records/5528490/files/2014.zip/content", None),
    "pg3672.txt": ("https://www.gutenberg.org/cache/epub/3672/pg3672.txt", None),
    "pg27560.txt": ("https://www.gutenberg.org/cache/epub/27560/pg27560.txt", None),
    "pg35830.txt": ("https://www.gutenberg.org/cache/epub/35830/pg35830.txt", None),
    "mpd2023_web.xlsx": ("https://dataverse.nl/api/access/datafile/421302", "incomes"),
    "bmr4.csv": ("https://drive.google.com/uc?export=download&id=1P9fBqJejGktGLlRMSDgTkjyKMnVFcXac", "democracies"),
    "Archigos_4.1_stata14.dta": ("https://www.rochester.edu/college/faculty/hgoemans/Archigos_4.1_stata14.dta", "leaders"),
}


def raw(name):
    f = RAW / name
    if not f.exists():
        RAW.mkdir(parents=True, exist_ok=True)
        url, other = FILES[name]
        if other and (CACHE / "raw" / other / name).exists():
            shutil.copy(CACHE / "raw" / other / name, f)
        else:
            part = f.with_suffix(f.suffix + ".part")
            with urllib.request.urlopen(url, timeout=900) as r, part.open("wb") as w:
                shutil.copyfileobj(r, w)
            part.rename(f)
    return f


def write(test, cases, notes):
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / f"{test}.json").write_text(json.dumps(cases, ensure_ascii=False), encoding="utf-8")
    print(f"{test}: {len(cases)} cases")
    for k in cases[0]["came"]:
        known = [c["came"][k] for c in cases if c["came"][k] is not None]
        print(f"    {k}: {sum(known)} of {len(known)} yes ({sum(known) / len(known):.1%}), {len(cases) - len(known)} not known")
    lengths = sorted(len(c["text"]) for c in cases)
    print(f"    text length: least {lengths[0]}, middle {lengths[len(lengths) // 2]}, most {lengths[-1]}")
    for k, v in notes.items():
        print(f"    {k}: {v}")


def clip(x):
    return max(-1.0, min(1.0, x))


def median(xs):
    s = sorted(xs)
    n = len(s)
    return (s[(n - 1) // 2] + s[n // 2]) / 2


def no_years(t):
    return re.sub(r"(?<!\d[.,])(?<![\d$])(?:19|20)\d\d(?!\d|[.,]\d)", "[year]", t)


# ---------------------------------------------------------------- firms

LEGAL = {"inc", "incorporated", "corp", "corporation", "company", "companies", "cos", "holdings", "holding", "group", "international", "intl", "ltd", "limited", "plc",
         "llc", "llp", "trust", "the", "and", "for", "com", "formerly", "known"}
GENERIC = {"we", "us", "our", "the", "company", "companies", "registrant", "corporation", "partnership", "trust", "bank", "fund", "firm", "group", "parent", "issuer", "a",
           "an", "and", "or", "its", "subsidiaries", "consolidated", "predecessor", "successor", "management", "business", "operating", "holdings", "holding"}
HEADWORDS = {"item", "business", "overview", "general", "the", "our", "description", "background", "introduction", "about", "part", "company", "summary", "profile", "history",
             "inc", "incorporated", "corp", "corporation", "ltd", "llc", "plc", "of", "and", "in", "for", "a", "an", "organization", "development", "strategy", "we", "unless"}
ASIDE = r"\b(?:we|us|our|company|registrant|corporation)\b"
LEGAL_NAME = (r"\b((?:[A-Z][\w&'’\-]*\.?,? (?:(?:and|of|&) )?){1,5}?)"
              r"(?:Inc\b|INC\b|Incorporated|Corporation|CORPORATION|Corp\b|CORP\b|Holdings|HOLDINGS|Company\b|COMPANY\b|Ltd\b|LTD\b)")
QUOTED = r"[“\"‘]\s*([^“”\"‘]{2,40}?)\s*[,.]?\s*[”\"’](?![A-Za-z])"


def name_words(name):
    name = re.sub(r"\s*[/\\][A-Za-z]{2,5}[/\\]?\s*$", "", name)                       # the register's state marks, "/DE/"
    words = [w[:-2] if w.lower().endswith(("'s", "’s")) else w for w in re.findall(r"[A-Za-z0-9]+(?:['’][A-Za-z]+)?", name)]
    words += re.findall(r"[A-Za-z0-9]+(?:[\-&][A-Za-z0-9]+)+", name)                          # "WD-40" as one word: its halves are too short to count
    return {w.lower() for w in words if len(w) >= 3 and w.lower() not in LEGAL}


def times(words, text):
    return sum(len(re.findall(r"(?<![A-Za-z0-9])" + re.escape(w) + r"(?![A-Za-z0-9])", text, re.I)) for w in words)


def filing_name(words, item, whole):
    """The register gives a firm its name of today. Where a report of 2014 hardly holds it (the firm has been renamed since), the name
    is the one the whole report writes most often before "Inc", "Corporation" and the like."""
    if times(words, item) >= 3:
        return set()
    count = collections.Counter()
    for m in re.finditer(LEGAL_NAME, whole.replace("\xa0", " ")):
        k = tuple(w.lower() for w in re.findall(r"[A-Za-z0-9\-&]+", m.group(1)) if len(w) >= 3 and w.lower() not in HEADWORDS | GENERIC | LEGAL | {"public"})
        if k:
            count[k] += 1
    best = count.most_common(1)
    return set(best[0][0]) if best and best[0][1] >= 15 else set()


def introduced(text):
    """The short names that the text itself gives the firm, and the long name it stands beside (it may be an older one than the register's)."""
    short, long = set(), set()
    head = text[:20000]

    def keep(term):
        term = re.sub(r"^(?:the)\s+", "", term.strip(), flags=re.I)
        words = [w for w in re.findall(r"[A-Za-z0-9]+", term.lower())]
        plainly = [w for w in re.findall(r"[A-Za-z]+", term) if w.islower() and w not in ("and", "of")]          # "2012 acquired restaurants" is no name
        if len(term) >= 2 and words and len(words) <= 4 and not plainly and term[0].isupper() | term[0].isdigit() and not all(w in GENERIC for w in words):
            short.add(term)

    for m in re.finditer(r"\(([^()]{0,250})\)", head):
        clause = m.group(1)
        if not re.search(r"[“\"‘]", clause) or not re.search(ASIDE, clause, re.I):
            continue
        for q in re.findall(QUOTED, clause):
            keep(q)
        before = head[max(0, m.start() - 90):m.start()]
        n = re.search(r"((?:(?:[A-Z0-9][\w&'’.\-]*|&|and),?\s+){1,6}?(?:Inc|INC|Corporation|CORPORATION|Company|COMPANY|Corp|CORP|Ltd|LTD|LLC|N\.V\.|plc|PLC))\.?,?\s*$", before)
        if n:
            long |= {w for w in name_words(n.group(1)) if w not in HEADWORDS}
    for m in re.finditer(r"(?:referred to (?:herein |in this [\w ]{0,30}?)?as|refer(?:s|ences)? to)\s+(?=[^.]{0,120}" + ASIDE + r")([^.()]{0,120})", head, re.I):
        for q in re.findall(QUOTED, m.group(1)):
            keep(q)
    return short, long


def clean_firm(text, name, whole):
    text = text.replace("\xa0", " ")
    short, long = introduced(text)
    words = name_words(name)
    renamed = filing_name(words, text, whole)
    words |= renamed
    text = re.sub(r"\b(?:https?://|www\.)\S+?(?=[.,;:)\]]?(?:\s|$))|\b[\w.\-]+\.(?:com|net|org)\b(?:/\S*?(?=[.,;:)\]]?(?:\s|$)))?|\b\S+@\S+\b", "[website]", text, flags=re.I)
    # stock symbols
    text = re.sub(r"\b(?:NYSE(?:\s?(?:MKT|Amex|Arca))?|NASDAQ(?:\s?(?:GS|GM|CM))?|Nasdaq|AMEX|OTCBB|OTCQB|OTCQX|OTC|TSX)\s*:\s*[\"“]?[A-Z]{1,6}(?:\.[A-Z])?\b[\"”]?", "", text)
    text = re.sub(r"((?i:(?:ticker|trading|stock)?\s*symbols?)(?:\s+(?i:of|is|are))?\s*[:,]?\s*)[\"“‘'(]{0,2}[A-Z]{1,6}(?:\.[A-Z]{1,2})?\b[\"”’')]{0,2}", r"\1", text)
    for _ in range(3):                                                                        # "under the symbols X and X.A"
        text = re.sub(r"((?i:symbols)\s*(?:,\s*)*(?:and\s+)?)[\"“‘']?\b[A-Z]{1,6}(?:\.[A-Z]{1,2})?\b[\"”’']?", r"\1", text)
    text = re.sub(r"\s*\(\s*\)", "", text)
    for term in sorted(short, key=len, reverse=True):
        text = re.sub(r"(?<![A-Za-z0-9])" + re.escape(term) + r"(?![A-Za-z0-9])", "the firm", text, flags=re.I if len(term) > 3 else 0)
    for w in sorted(words | long, key=len, reverse=True):
        text = re.sub(r"(?<![A-Za-z0-9])" + re.escape(w) + r"(?![A-Za-z0-9])", "the firm", text, flags=re.I)
    text = re.sub(r"\s+", " ", no_years(text)).strip()
    text = re.sub(r"\bthe firm(?:(?:\s*[,&\-]\s*|\s+and\s+|\s+)the firm\b)+", "the firm", text)
    text = re.sub(r"\b(?:the|The) the firm\b", "the firm", text)
    return text[:6000]


def firms():
    names = {r["firm"]: r for r in csv.DictReader(gzip.open(ACCOUNTS / "firms-names.csv.gz", "rt", encoding="utf-8"))}
    years = collections.defaultdict(dict)
    for r in csv.DictReader(gzip.open(ACCOUNTS / "firms-accounts.csv.gz", "rt", encoding="utf-8")):
        years[r["firm"]][int(r["year"])] = r

    def sales(f, y):
        v = years[f].get(y, {}).get("sales")
        return float(v) if v else None

    z = zipfile.ZipFile(raw("2014.zip"))
    reports = {m.group(1): n for n in z.namelist() if (m := re.search(r"/(\d+)_2014\.json$", n))}
    inside = [f for f in years if (sales(f, 2013) or 0) >= 20_000 and sales(f, 2013) <= 5_000_000 and (sales(f, 2011) or 0) > 0]
    pool = sorted((f for f in inside if f in reports and f in names), key=int)
    random.Random(SEED).shuffle(pool)
    drawn, short, looked, renamed = [], 0, 0, 0
    for f in pool:
        if len(drawn) == 400:
            break
        looked += 1
        item = json.loads(z.read(reports[f])).get("section_1") or ""
        if len(item.strip()) < 1500:
            short += 1
            continue
        whole = " ".join(v for k, v in json.loads(z.read(reports[f])).items() if k.startswith("section_") and v)
        renamed += bool(filing_name(name_words(names[f]["name"]), item, whole))
        drawn.append((f, item, whole))
    ratios = {f: sales(f, 2018) / sales(f, 2013) for f, *_ in drawn if sales(f, 2018) is not None}
    middle = median(ratios.values())
    cases = []
    for f, item, whole in drawn:
        s13, s11, op = sales(f, 2013), sales(f, 2011), years[f][2013]["op"]
        cases.append(dict(id=int(f), text=clean_firm(item, names[f]["name"], whole),
                          came=dict(grew=int(ratios[f] > middle) if f in ratios else None, there=int(int(names[f]["last"]) >= 2023)),
                          numbers=dict(size=math.log(s13 * 1000), growth=clip(math.log(s13 / s11)), kept=clip(float(op) / s13) if op else 0.0, kept_missing=int(not op))))
    write("firms", cases, {"firms with the sales asked for": len(inside), "of these with a report filed in 2014": len(pool), "looked at": looked,
                           "fell out, Item 1 under 1,500 characters": short,
                           "name of 2014 taken from the report as well": renamed, "middle of sales 2018 / 2013": round(middle, 4)})


# ---------------------------------------------------------------- Maddison

def maddison():
    ns = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
    z = zipfile.ZipFile(raw("mpd2023_web.xlsx"))
    book, rels = ET.fromstring(z.read("xl/workbook.xml")), ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))
    where = {r.get("Id"): r.get("Target") for r in rels}
    sheet = next(where[s.get("{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id")] for s in book.find(ns + "sheets") if s.get("name") == "Full data")
    shared = ["".join(t.text or "" for t in si.iter(ns + "t")) for si in ET.fromstring(z.read("xl/sharedStrings.xml"))]
    inc, land = {}, {}
    for row in ET.fromstring(z.read("xl/" + sheet.lstrip("/").removeprefix("xl/"))).iter(ns + "row"):
        cell = {}
        for c in row.findall(ns + "c"):
            v = c.find(ns + "v")
            if v is not None:
                cell[re.match("[A-Z]+", c.get("r")).group()] = shared[int(v.text)] if c.get("t") == "s" else v.text
        if cell.get("D", "year") != "year":
            land[cell["A"]] = cell["B"]
            if cell.get("E"):
                inc[cell["A"], int(cell["D"])] = float(cell["E"])
    return inc, land


# ---------------------------------------------------------------- states

EDITIONS = {2000: "pg3672.txt", 2005: "pg27560.txt", 2010: "pg35830.txt"}

# Factbook's name -> Maddison's code, only where the two names differ
CODES = {
    "Bolivia": "BOL", "Burma": "MMR", "Cape Verde": "CPV", "Congo, Democratic Republic of the": "COD", "Congo, Republic of the": "COG", "Cote d'Ivoire": "CIV",
    "Gambia, The": "GMB", "Hong Kong": "HKG", "Iran": "IRN", "Korea, North": "PRK", "Korea, South": "KOR", "Laos": "LAO", "Macedonia": "MKD",
    "Macedonia, The Former Yugoslav Republic of": "MKD", "Moldova": "MDA", "Russia": "RUS", "Sudan": "SDN", "Syria": "SYR", "Tanzania": "TZA", "Taiwan": "TWN", "Venezuela": "VEN",
    "Vietnam": "VNM", "North Korea": "PRK", "South Korea": "KOR",
}

# My own small table of further names, typed by hand: forms of the country's name and of the people's (after "=", "~") and large cities (after "+").
# It only takes words out of texts; no figure comes from it.
EXTRA = """
AFG + Kandahar, Herat, Mazar-e Sharif
AGO + Huambo, Lobito, Benguela
ALB + Durres, Vlore
ARE = UAE, U.A.E., Emirates ~ Emirati, Emiratis, Emirian + Dubai, Sharjah
ARG ~ Argentine, Argentines, Argentinian, Argentinians + Cordoba, Rosario
ARM + Gyumri
AUS + Sydney, Melbourne, Brisbane, Perth
AUT + Graz, Linz, Salzburg
AZE ~ Azeri, Azeris, Azerbaijani, Azerbaijanis + Ganja, Sumqayit
BDI = Urundi
BEL + Antwerp, Ghent, Charleroi, Flanders, Wallonia ~ Flemish, Walloon, Walloons
BEN + Cotonou
BFA ~ Burkinabe + Bobo-Dioulasso
BGD ~ Bangladeshi, Bangladeshis + Chittagong, Khulna
BGR + Plovdiv, Varna
BHR + Manama
BIH = Bosnia, Herzegovina ~ Bosnian, Bosnians, Herzegovinian, Bosniak, Bosniaks + Banja Luka, Mostar, Republika Srpska
BLR ~ Belarusian, Belarusians, Byelorussian + Gomel
BOL + Santa Cruz, Cochabamba, La Paz, Sucre
BRA + Sao Paulo, Rio de Janeiro, Salvador, Belo Horizonte
BRB ~ Barbadian, Barbadians, Bajan
BWA ~ Motswana, Batswana + Francistown
CAF = CAR
CAN + Toronto, Montreal, Vancouver, Quebec ~ Quebecers, Quebecois
CHE ~ Swiss + Zurich, Geneva, Basel
CHL + Santiago, Valparaiso, Concepcion
CHN = PRC, Mainland China ~ Chinese + Shanghai, Beijing, Guangzhou, Shenzhen, Tianjin, Hong Kong
CIV = Ivory Coast, Cote d'Ivoire ~ Ivorian, Ivorians, Ivoirian, Ivoirians + Abidjan, Yamoussoukro
CMR + Douala
COD = Democratic Republic of the Congo, DRC, Congo, Zaire ~ Congolese, Zairian + Lubumbashi, Mbuji-Mayi, Katanga
COG = Republic of the Congo, Congo ~ Congolese + Pointe-Noire
COL + Medellin, Cali, Barranquilla
COM + Moroni, Anjouan, Moheli
CPV = Cabo Verde, Cape Verde
CRI ~ Costa Rican, Costa Ricans
CUB + Santiago de Cuba
CYP ~ Cypriot, Cypriots, Cypriot-occupied + Limassol
CZE = Czechoslovakia, Czech lands ~ Czech, Czechs, Czechoslovak + Brno, Ostrava
DEU = FRG, West Germany, East Germany + Hamburg, Munich, Cologne, Frankfurt, Berlin
DNK ~ Dane, Danes, Danish + Aarhus
DOM ~ Dominican, Dominicans + Santiago
DZA ~ Algerian, Algerians + Oran, Constantine
ECU + Guayaquil, Cuenca
EGY + Alexandria, Giza
ESP ~ Spaniard, Spaniards, Spanish + Barcelona, Valencia, Seville
EST + Tartu
ETH + Dire Dawa
FIN ~ Finn, Finns, Finnish + Tampere
FRA ~ French, Frenchman, Frenchmen + Marseille, Lyon
GAB + Port-Gentil
GBR = UK, U.K., Britain, Great Britain, England, Scotland, Wales ~ British, Briton, Britons, English, Scottish + Birmingham, Glasgow, Manchester, Edinburgh
GEO + Batumi, Kutaisi
GHA + Kumasi
GMB = The Gambia, Gambia
GNB ~ Guinea-Bissauan, Bissau-Guinean + Bissau
GNQ ~ Equatorial Guinean, Equatoguinean + Bata, Bioko
GRC ~ Greek, Greeks + Thessaloniki
GTM + Quetzaltenango
HKG + Kowloon
HND + San Pedro Sula
HRV ~ Croat, Croats, Croatian + Split, Rijeka
HTI + Cap-Haitien
HUN + Debrecen
IDN + Surabaya, Bandung, Medan, Java, Sumatra
IND + Mumbai, Bombay, Delhi, Calcutta, Kolkata, Bangalore, Chennai, Madras, Hyderabad
IRL ~ Irish, Irishman, Irishmen + Cork
IRN + Mashhad, Isfahan, Tabriz
IRQ + Basra, Mosul, Kirkuk
ISL ~ Icelander, Icelanders, Icelandic
ISR ~ Israeli, Israelis + Tel Aviv, Haifa, Jerusalem
ITA + Milan, Naples, Turin
JAM + Montego Bay
JOR + Zarqa, Irbid, Aqaba
JPN + Osaka, Yokohama, Nagoya
KAZ ~ Kazakh, Kazakhs, Kazakhstani + Almaty, Astana
KEN + Mombasa, Kisumu
KGZ ~ Kyrgyz, Kyrgyzstani + Osh
KHM = Kampuchea ~ Khmer, Cambodian, Cambodians + Siem Reap
KOR = South Korea, Republic of Korea, Korea ~ South Korean, South Koreans, Korean, Koreans + Pusan, Busan, Inchon, Taegu
KWT ~ Kuwaiti, Kuwaitis
LAO = Laos ~ Lao, Laos, Laotian, Laotians + Savannakhet
LBN ~ Lebanese + Tripoli, Sidon
LBY + Benghazi
LCA ~ Saint Lucian, St. Lucian + St. Lucia
LKA ~ Sri Lankan, Sri Lankans + Kandy, Ceylon
LSO ~ Basotho, Mosotho
LTU + Kaunas
LUX ~ Luxembourger, Luxembourgers, Luxembourg
LVA + Daugavpils
MAR + Casablanca, Fez, Marrakech, Tangier
MDA + Chisinau, Transnistria, Transdniester ~ Moldovan, Moldovans
MDG ~ Malagasy + Toamasina
MEX + Guadalajara, Monterrey
MKD = Macedonia, FYROM, F.Y.R.O.M.
MLI + Timbuktu
MMR = Burma, Myanmar ~ Burmese + Rangoon, Yangon, Mandalay
MNG + Ulaanbaatar, Ulan Bator
MOZ + Beira, Nampula
MRT + Nouadhibou
MUS ~ Mauritian, Mauritians
MWI + Blantyre, Lilongwe
MYS + Penang, Johor, Sabah, Sarawak
NAM + Walvis Bay
NER ~ Nigerien, Nigeriens + Zinder
NGA + Lagos, Kano, Ibadan
NIC + Leon
NLD = Holland ~ Dutch, Dutchman, Dutchmen + Amsterdam, Rotterdam, The Hague
NOR ~ Norwegian, Norwegians + Bergen
NPL ~ Nepalese, Nepali, Nepalis + Pokhara
NZL ~ New Zealander, New Zealanders + Auckland, Christchurch
OMN ~ Omani, Omanis + Salalah
PAK + Karachi, Lahore, Faisalabad
PAN + Colon
PER ~ Peruvian, Peruvians + Arequipa, Trujillo
PHL ~ Filipino, Filipinos, Philippine + Cebu, Davao, Mindanao, Luzon
POL ~ Pole, Poles, Polish + Krakow, Lodz, Gdansk
PRI + San Juan
PRK = North Korea, DPRK, Korea ~ North Korean, North Koreans, Korean, Koreans + Hamhung
PRT ~ Portuguese + Porto, Oporto
PRY + Ciudad del Este
QAT ~ Qatari, Qataris
ROU = Rumania ~ Romanian, Romanians + Timisoara, Constanta
RUS = Russian Federation, Russia ~ Russian, Russians + St. Petersburg, Novosibirsk, Siberia, Chechnya ~ Chechen, Chechens
RWA ~ Rwandan, Rwandans, Rwandese
SAU ~ Saudi, Saudis, Saudi Arabian + Jeddah, Mecca, Medina
SEN ~ Senegalese + Thies, Casamance
SGP ~ Singaporean, Singaporeans
SLE + Bo, Kenema
SLV ~ Salvadoran, Salvadorans, Salvadorian + Santa Ana
STP ~ Sao Tomean + Principe, Sao Tome
SVK ~ Slovak, Slovaks, Slovakian + Kosice
SVN ~ Slovene, Slovenes, Slovenian + Maribor
SWE ~ Swede, Swedes, Swedish + Gothenburg, Malmo
SWZ ~ Swazi, Swazis + Manzini
SYC ~ Seychellois
SYR + Aleppo, Homs
TCD ~ Chadian, Chadians
TGO ~ Togolese
THA ~ Thai, Thais + Chiang Mai
TJK ~ Tajik, Tajiks, Tajikistani
TKM ~ Turkmen, Turkmens
TTO = Trinidad, Tobago ~ Trinidadian, Tobagonian + Port-of-Spain
TUN + Sfax
TUR ~ Turk, Turks, Turkish + Istanbul, Izmir, Ankara, Anatolia
TWN ~ Taiwanese, Taiwan + Taipei, Kaohsiung
TZA = Tanganyika, Zanzibar + Dar es Salaam, Dodoma
UGA + Entebbe
UKR + Kharkiv, Odesa, Odessa, Donetsk, Crimea
URY ~ Uruguayan, Uruguayans
USA = United States, United States of America, US, U.S., USA, U.S.A., America ~ American, Americans + New York, Los Angeles, Chicago, Washington
UZB ~ Uzbek, Uzbeks, Uzbekistani + Samarkand, Tashkent
VEN + Maracaibo
VNM = Viet Nam ~ Vietnamese + Ho Chi Minh City, Saigon, Haiphong
YEM + Aden
ZAF ~ South African, South Africans + Johannesburg, Cape Town, Durban, Pretoria
ZMB + Ndola, Kitwe
ZWE = Rhodesia + Bulawayo
"""


def extra():
    out = {}
    for line in EXTRA.strip().split("\n"):
        code, rest = line.split(" ", 1)
        parts = re.split(r"\s*([=~+])\s*", " " + rest)
        names = collections.defaultdict(list)
        for mark, body in zip(parts[1::2], parts[2::2]):
            names[mark] += [x.strip() for x in body.split(", ") if x.strip()]
        out[code] = names
    return out


def plain(s):
    return "".join(c for c in unicodedata.normalize("NFKD", s) if not unicodedata.combining(c))


def factbook(year):
    """country -> the lines of its entry. Three editions, three ways of writing the heads; the "@" line before each country is common to them."""
    text = raw(EDITIONS[year]).read_text(encoding="utf-8-sig").replace("\r", "")
    heads = list(re.finditer(r"^@([A-Za-z][^\n]*)$", text, re.M))
    out = collections.defaultdict(str)
    for i, m in enumerate(heads):
        name = re.sub(r":[\w ]+$|\s+\([^)]*\)\s*$", "", m.group(1)).strip()
        if not name.startswith("Appendix"):
            out[name] += text[m.end():heads[i + 1].start() if i + 1 < len(heads) else len(text)]
    return out


def field(entry, label):
    """The text under "label:", up to the next label."""
    m = re.search(rf"^[ \t]*{re.escape(label)}:[ \t]*", entry, re.M)
    if not m:
        return ""
    out = []
    for i, line in enumerate(entry[m.end():].split("\n")):
        s = line.strip()
        stop = (re.match(r"(?:Economy|Government|Transnational Issues|Communications|Military|Geography|People|Introduction|Transportation)\b.{0,3}(?:::|[A-Z])", line)
                or line.startswith(("____", "====")) or s.startswith(("country comparison", "page last updated"))
                or (i and re.match(r"[A-Z][A-Za-z0-9 ,'()/\-\.]{2,75}:(?:\s|$)", line) and not line.startswith(("note", "Note"))))
        if stop:
            break
        out.append(s)
    return re.sub(r"\s+", " ", " ".join(out)).strip()


def country_names(entry):
    """The names a country's own entry gives: of the country, of its people, of its capital."""
    land, people, capital = set(), set(), set()
    for label in ("conventional long form", "conventional short form", "local long form", "local short form", "former", "abbreviation"):
        for m in re.finditer(rf"^[ \t]*{label}:[ \t]*(.+)$", entry, re.M):
            for n in re.split(r"[;,]| or ", re.sub(r"\([^)]*\)", "", m.group(1))):
                if n.strip().lower() not in ("none", "", "na") and len(n.strip()) > 1:
                    land.add(n.strip())
    block = re.search(r"^[ \t]*Nationality:[ \t]*\n((?:.*\n){1,7})", entry, re.M)
    if block:
        for m in re.finditer(r"(?:noun|adjective):\s*(.+)", block.group(1)):
            line = re.sub(r"\([^)]*\)", "", m.group(1))
            for n in re.split(r"[;,]| or | and ", line):
                n = n.strip()
                if n[:1].isupper() and len(n.split()) <= 3:
                    people.add(n)
    m = re.search(r"^[ \t]*Capital:[ \t]*\n?\s*(?:name:\s*)?(.+)$", entry, re.M)
    if m:
        cap = re.split(r"[;(]| note|, note", m.group(1))[0].strip()
        capital |= {c.strip() for c in re.split(r", | and ", cap) if len(c.strip()) > 2 and c.strip()[0].isupper()}
    people |= {n + "s" for n in people if not n.endswith(("s", "ese", "ish", "ch"))}             # the book gives "Haitian(s)"
    return land, people, capital


def swap(text, words, by):
    for w in sorted(words, key=len, reverse=True):
        pattern = r"(?<![A-Za-z])" + re.escape(w) + (r"(?![A-Za-z$])")
        text = re.sub(pattern, by, text, flags=re.I if len(w) > 4 else 0)          # short ones ("US", "Lao") only as written
    return text


def clean_state(text, land, people, capital, cities):
    text = plain(text.replace("\xa0", " "))
    words = {**{plain(w): "a large city" for w in cities}, **{plain(w): "the capital" for w in capital},
             **{plain(w): "its people" for w in people}, **{plain(w): "the country" for w in land}}
    for w in sorted(words, key=len, reverse=True):
        text = swap(text, [w], "\x00" + str(["the country", "its people", "the capital", "a large city"].index(words[w])) + "\x00")
    text = re.sub("\x00(\\d)\x00", lambda m: ["the country", "its people", "the capital", "a large city"][int(m.group(1))], text)
    text = re.sub(r"\s+", " ", no_years(text)).strip()
    text = re.sub(r"\b(the|The) (?=(?:the country|its people|the capital)\b)", "", text)
    return text


def states():
    inc, land = maddison()
    by_name = {plain(n): c for c, n in land.items() if c not in ("SUN", "CSK", "YUG")}
    by_name.update(CODES)
    more = extra()
    books = {y: factbook(y) for y in EDITIONS}
    # every edition's names serve every other: one leaves out what the next one says
    names = collections.defaultdict(lambda: [set(), set(), set()])
    for y, book in books.items():
        for name, entry in book.items():
            code = by_name.get(plain(name))
            if code:
                got = country_names(entry)
                flipped = " ".join(reversed(name.split(", ", 1))) if ", " in name else name
                for have, new in zip(names[code], (got[0] | {name, flipped, land[code].split(" (")[0]}, got[1], got[2])):
                    have |= new
    cases, notes = [], {}
    for y, book in books.items():
        after = y + 10
        rows, out = [], collections.defaultdict(list)
        for name, entry in sorted(book.items()):
            over = field(entry, "Economy - overview")
            if not over:
                continue                                                     # not a country's entry (oceans, rocks)
            short = re.search(r"^[ \t]*conventional short form:[ \t]*(.+)$", entry, re.M)      # the 2000 book heads North Korea only "Korea"
            code = by_name.get(plain(name)) or short and by_name.get(plain(short.group(1).strip()))
            if not code:
                out["no income series in Maddison (mostly dependencies and very small states)"].append(name)
                continue
            if any((code, t) not in inc for t in (y - 10, y, after)):
                out["income missing for one of the three years"].append(name)
                continue
            rows.append((code, name, entry, over))
        middle = median([math.log(inc[c, after] / inc[c, y]) for c, *_ in rows])
        got = {c for c, *_ in rows}
        gaps = sorted(land[c] for c in land if c not in got | {"SUN", "CSK", "YUG"} and all((c, t) in inc for t in (y - 10, y, after)))
        notes[f"{y}: in Maddison, but the book has no entry or no economy text under a name that fits"] = f"{len(gaps)}: {', '.join(gaps)}"
        for code, name, entry, over in rows:
            mine = more.get(code, {})
            land_n, people_n, capital_n = names[code]
            land_n = land_n | set(mine.get("=", []))
            people_n = (people_n | set(mine.get("~", [])))
            parts = [f"Economy - overview: {over}"]
            for label in ("Government type", "Disputes - international"):
                v = field(entry, label)
                if v:
                    parts.append(f"{label}: {v}")
            text = clean_state(" ".join(parts), land_n, people_n - land_n, capital_n - land_n, set(mine.get("+", [])) - capital_n - land_n)[:5000]
            cases.append(dict(id=f"{code}-{y}", text=text, came=dict(faster=int(math.log(inc[code, after] / inc[code, y]) > middle)),
                              numbers=dict(income=math.log(inc[code, y]), pace=math.log(inc[code, y] / inc[code, y - 10]))))
        notes[f"{y}: countries drawn"] = len(rows)
        notes[f"{y}: middle growth of the next ten years"] = round(middle, 4)
        for why, who in out.items():
            notes[f"{y}: fell out, {why}"] = f"{len(who)}: {', '.join(who)}"
    write("states", cases, notes)


# ---------------------------------------------------------------- leaders

def stata(path):
    """A Stata file of release 118, as far as Archigos needs it."""
    b = path.read_bytes()

    def part(tag):
        a = b.index(b"<%s>" % tag) + len(tag) + 2
        return b[a:b.index(b"</%s>" % tag, a)]

    k, n = struct.unpack("<H", part(b"K"))[0], struct.unpack("<Q", part(b"N"))[0]
    kinds = struct.unpack(f"<{k}H", part(b"variable_types"))
    heads = part(b"varnames")
    names = [heads[i * 129:(i + 1) * 129].split(b"\0")[0].decode() for i in range(k)]
    number = {65526: "<d", 65527: "<f", 65528: "<i", 65529: "<h", 65530: "<b"}
    data, at, rows = part(b"data"), 0, []
    for _ in range(n):
        row = {}
        for name, kind in zip(names, kinds):
            if kind in number:
                row[name] = struct.unpack_from(number[kind], data, at)[0]
                at += struct.calcsize(number[kind])
            else:
                assert kind <= 2045
                row[name] = data[at:at + kind].split(b"\0")[0].decode("utf-8", "replace")
                at += kind
        rows.append(row)
    assert at == len(data)
    return rows


def years_on(day, n):
    try:
        return day.replace(year=day.year + n)
    except ValueError:
        return day.replace(year=day.year + n, day=28)


def months_between(a, b):
    return (b.year - a.year) * 12 + b.month - a.month - (b.day < a.day)


def span(n, one):
    return f"{n} {one}{'' if n == 1 else 's'}"


ORDINAL = ["first", "second", "third", "fourth", "fifth", "sixth", "seventh"]
ENTRY = {"Regular": "The leader came to office by the usual rules.", "Irregular": "The leader came to power against the usual rules.",
         "Foreign Imposition": "The leader was put in by a foreign power."}


def leaders():
    inc, _ = maddison()
    bmr, abbr = {}, {}
    for r in csv.DictReader(raw("bmr4.csv").open(encoding="utf-8", errors="replace")):
        if r["democracy"] in ("0", "1"):
            bmr[int(r["ccode"]), int(r["year"])] = int(r["democracy"])
        abbr[int(r["ccode"])] = r["abbreviation"]

    def land(ccode, year):
        if ccode == 365 and year < 1992:
            return "SUN"
        if ccode == 315:
            return "CSK"
        if ccode == 345:
            return "YUG" if year < 1992 else "SRB"
        if ccode in (265, 817, 678, 680):                                    # states of which Maddison has no series of their own
            return None
        return {360: "ROU", 380: "SWE", 490: "COD", 260: "DEU", 816: "VNM"}.get(ccode, abbr.get(ccode))

    year_incomes = collections.defaultdict(dict)
    for (c, y), v in inc.items():
        if not (c == "SUN" and y > 1991 or c == "CSK" and y > 1992 or c == "YUG" and y > 1991):
            year_incomes[y][c] = v

    spells = collections.defaultdict(list)
    for r in stata(raw("Archigos_4.1_stata14.dta")):
        r["from"], r["to"] = dt.date.fromisoformat(r["startdate"]), dt.date.fromisoformat(r["enddate"])
        r["unknown_end"] = r["exit"] in ("Still in Office", "Unknown")
        spells[r["leadid"]].append(r)
    last = dt.date(2010, 12, 31)

    def moment(person, first, rng):
        """One day, evenly from all days this person was in office between first and the end of 2010."""
        days = []
        for r in sorted(spells[person], key=lambda r: r["from"]):
            a, b = max(r["from"], first), min(r["to"], last + dt.timedelta(1))      # the day of leaving is the next one's
            if a == b == r["from"] and a <= last:
                b = a + dt.timedelta(1)                                             # in and out on one day
            if b > a:
                days.append((a, (b - a).days, r))
        if not days:
            return None
        k = rng.randrange(sum(n for _, n, _ in days))
        for a, n, r in days:
            if k < n:
                return a + dt.timedelta(k), r
            k -= n

    def tenure_class(day, r):
        return 0 if day < years_on(r["from"], 2) else 1 if day < years_on(r["from"], 5) else 2

    def stays(day, r):
        return int(r["to"] >= years_on(day, 2))

    # the others, for the share that stayed: every leader since 1945, one moment each, drawn the same way
    rng = random.Random(SEED)
    others = {}
    for person in sorted(spells):
        got = moment(person, dt.date(1945, 1, 1), rng)
        if got is None or got[1]["unknown_end"]:
            continue
        day, r = got
        kind = bmr.get((r["ccode"], day.year - 1))
        if kind is not None:
            others[person] = (kind, tenure_class(day, r), stays(day, r))
    total, stayed = collections.Counter(), collections.Counter()
    for kind, t, s in others.values():
        total[kind, t] += 1
        stayed[kind, t] += s

    rng = random.Random(SEED)
    first = dt.date(1950, 1, 1)
    pool = sorted(p for p in spells if any(r["from"] <= last and r["to"] >= first for r in spells[p]))
    rng.shuffle(pool)
    cases, out, looked, lacking = [], collections.Counter(), 0, collections.Counter()
    for person in pool:
        if len(cases) == 400:
            break
        got = moment(person, first, rng)
        if got is None:
            out["no day in office inside 1950 to 2010"] += 1
            continue
        looked += 1
        day, r = got
        if r["unknown_end"]:
            out["end not known (still in office at the end of 2015)"] += 1
            continue
        kind = bmr.get((r["ccode"], day.year - 1))
        if kind is None:
            out["kind of rule not known"] += 1
            continue
        if r["yrborn"] <= 0:
            out["year of birth not known"] += 1
            continue
        age = day.year - int(r["yrborn"])
        t = tenure_class(day, r)
        mine = others.get(person)
        n, s = total[kind, t], stayed[kind, t]
        if mine and mine[:2] == (kind, t):
            n, s = n - 1, s - mine[2]

        months = months_between(r["from"], day)
        y_, m_ = divmod(months, 12)
        time = " and ".join(x for x in (span(y_, "year") if y_ else "", span(m_, "month") if m_ else "") if x) or "less than a month"
        who = "The leader of a democracy" if kind else "The leader of a state without free elections"
        said = [f"{who}, aged {age}, has been in office for {time}."]
        if r["entry"] in ENTRY:
            said.append(ENTRY[r["entry"]])
        else:
            lacking["how the leader came in"] += 1
        said.append(f"It is the {ORDINAL[int(r['prevtimesinoffice'])]} time in office.")
        # income: the year before the moment, so that nothing after it slips in
        code, y = land(r["ccode"], day.year), day.year - 1
        now = inc.get((code, y))
        if now is not None:
            all_ = sorted(year_incomes[y].values())
            place = sum(v < now for v in all_) / len(all_)
            said.append(f"Among all countries of the time this one is {'poor' if place < 1 / 3 else 'middling' if place < 2 / 3 else 'rich'}.")
        else:
            lacking["rich, middling or poor"] += 1
        before = inc.get((code, y - 3))
        if now is not None and before is not None:
            pace = round(100 * ((now / before) ** (1 / 3) - 1))
            change = "hardly changed" if pace == 0 else f"{'risen' if pace > 0 else 'fallen'} by {abs(pace)} percent a year"
            said.append(f"Income for each head has {change} over the last three years.")
        else:
            lacking["pace of income"] += 1
        cases.append(dict(id=f"{r['obsid']}@{day.isoformat()}", text=" ".join(said), came=dict(stays=stays(day, r)), numbers=dict(share=s / n, age=age)))
    classes = {f"{'democracy' if k else 'no free elections'}, {['under 2', '2 to 5', 'over 5'][t]} years": f"{stayed[k, t]} of {total[k, t]}" for k, t in sorted(total)}
    write("leaders", cases, {"leaders with days in office 1950 to 2010": len(pool), "looked at": looked, "fell out": dict(out), "sentences left out for lack": dict(lacking),
                             "the others, stayed two years": classes})


if __name__ == "__main__":
    for what in sys.argv[1:] or ("firms", "states", "leaders"):
        {"firms": firms, "states": states, "leaders": leaders}[what]()
