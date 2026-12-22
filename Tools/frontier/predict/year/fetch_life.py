#!/usr/bin/env python3
"""The lines under "life" (see DATA.md) -> data/life.json. Standard library only; fetches with curl."""
import csv, io, json, re, subprocess, time, zipfile
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

HERE = Path(__file__).resolve().parent
RAW = Path.home() / ".cache/why2-frontier-build/keep/predict/year/raw"
MADE = "2026-12-22"
BY = "CC BY 4.0"
PD = "public domain"

WB_API = "https://api.worldbank.org/v2/country/WLD;USA/indicator/%s?format=json&per_page=500"
CDC = "https://data.cdc.gov/resource/"
OWID = "https://ourworldindata.org/grapher/%s.csv?v=1&csvType=full&useColumnShortNames=true"
PINK = ("https://thedocs.worldbank.org/en/doc/74e8be41ceb20fa0da750cda2f6b9e4e-0050012026/related/"
        "CMO-Historical-Data-Monthly.xlsx")
FFPI = ("https://www.fao.org/media/docs/worldfoodsituationlibraries/wfs-library/"
        "food_price_indices_data.csv?sfvrsn=523ebd2a_86&download=true")
FS = "https://bulks-faostat.fao.org/production/Food_Security_Data_E_All_Data_(Normalized).zip"
ERS = ("https://www.ers.usda.gov/media/20820/table-1-indices-of-farm-outputs-inputs-and-total-factor-"
       "productivity-for-the-united-states-1948-2023.csv")
POPTHM = "https://fred.stlouisfed.org/graph/fredgraph.csv?id=POPTHM"

WB_CODES = ["SP.POP.TOTL", "SP.DYN.TFRT.IN", "SP.DYN.LE00.IN", "SP.POP.65UP.TO.ZS", "SH.DYN.MORT",
            "AG.YLD.CREL.KG", "ER.FSH.CAPT.MT", "ER.FSH.AQUA.MT", "AG.LND.FRST.ZS", "SI.POV.DDAY",
            "SH.IMM.MEAS", "SH.IMM.IDPT"]
FILES = {f"wb_{c}.json": WB_API % c for c in WB_CODES}
FILES.update({
    "un_births.csv": OWID % "number-of-births-per-year",
    "un_deaths.csv": OWID % "annual-number-of-deaths-by-world-region",
    "cdc_quarterly.json": CDC + "76vv-a7x8.json?$limit=50000",
    "cdc_monthly_deaths.json": CDC + "r8kw-7aab.json?$where=state=%27United%20States%27&$limit=5000",
    "pink_monthly.xlsx": PINK, "ffpi.csv": FFPI, "faostat_fs.zip": FS, "ers_table1.csv": ERS,
    "fred_POPTHM.csv": POPTHM,
})


def fetch(item):
    name, url = item
    p = RAW / ("life_" + name)
    if p.exists() and p.stat().st_size > 100 and time.time() - p.stat().st_mtime < 2 * 86400:
        return name, p
    tmp = p.with_name(p.name + ".part")
    r = subprocess.run(["curl", "-sfLg", "-m", "55", "--retry", "2", "-o", str(tmp), url])
    if r.returncode or not tmp.exists() or tmp.stat().st_size <= 100:
        print("NOT FETCHED", name, "curl", r.returncode)
        return name, None
    tmp.replace(p)
    return name, p


series, lost = [], []


def add(id, name, unit, kind, freq, how, up, points, source, url, licence, note=""):
    points = sorted([round(t, 4), v] for t, v in points)
    if not points:
        lost.append(id)
        return
    t = points[-1][0]
    y, m = int(t), int(round((t - int(t)) * 12)) + 1
    newest = str(y) if freq == "year" else f"{y}-Q{(m - 1) // 3 + 1}" if freq == "quarter" else f"{y}-{m:02d}"
    series.append(dict(id=id, tier="life", name=name, unit=unit, kind=kind, freq=freq, sum=how, up=up,
                       points=points, newest=newest, source=source, url=url, licence=licence, note=note))


def sig(v, n=6):
    return float(f"{v:.{n}g}")


def wb(code, country, scale=1.0):
    d = json.loads(P[f"wb_{code}.json"].read_text())[1]
    return [(float(r["date"]), sig(r["value"] * scale, 7)) for r in d
            if r["value"] is not None and r["countryiso3code"] == country]


def wbline(id, code, country, name, unit, kind, how, up, source, note="", scale=1.0):
    add(id, name, unit, kind, "year", how, up, wb(code, country, scale),
        f"World Bank, {code} ({source})", f"https://data.worldbank.org/indicator/{code}", BY, note)


def both(id, code, name, unit, kind, how, up, source, note="", scale=1.0):
    for c, tag, place in (("WLD", "world", "world"), ("USA", "us", "US")):
        wbline(f"life.{tag}.{id}", code, c, f"{name}, {place}", unit, kind, how, up, source, note, scale)


def xlsx_sheet(path, sheet):
    ns = {"m": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
    rid = "{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id"
    with zipfile.ZipFile(path) as z:
        shared = ["".join(t.text or "" for t in si.iter("{%s}t" % ns["m"]))
                  for si in ET.fromstring(z.read("xl/sharedStrings.xml")).findall("m:si", ns)]
        rels = {r.get("Id"): r.get("Target") for r in ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))}
        target = next(rels[s.get(rid)] for s in ET.fromstring(z.read("xl/workbook.xml")).find("m:sheets", ns)
                      if s.get("name") == sheet)
        rows = []
        for row in ET.fromstring(z.read("xl/" + target.lstrip("/").removeprefix("xl/"))).iter("{%s}row" % ns["m"]):
            cells = {}
            for c in row.findall("m:c", ns):
                v = c.find("m:v", ns)
                if v is not None:
                    col = re.match("[A-Z]+", c.get("r")).group()
                    cells[col] = shared[int(v.text)] if c.get("t") == "s" else v.text
            rows.append(cells)
    return rows


def pink():
    rows = xlsx_sheet(P["pink_monthly.xlsx"], "Monthly Prices")
    wanted = [("wheat", "Wheat, US HRW", "Wheat, US hard red winter", "$ per tonne"),
              ("maize", "Maize", "Maize", "$ per tonne"),
              ("rice", "Rice, Thai 5%", "Rice, Thai 5% broken", "$ per tonne"),
              ("soybeans", "Soybeans", "Soybeans", "$ per tonne"),
              ("beef", "Beef **", "Beef", "$ per kg"),
              ("coffee", "Coffee, Arabica", "Coffee, arabica", "$ per kg"),
              ("cocoa", "Cocoa", "Cocoa", "$ per kg")]
    head = next(r for r in rows if "Cocoa" in [str(v).strip() for v in r.values()])
    cols = {str(v).strip(): k for k, v in head.items()}
    for key, col, name, unit in wanted:
        k = cols[col]
        pts = []
        for r in rows:
            m = re.fullmatch(r"(\d{4})M(\d\d)", str(r.get("A", "")))
            if m and re.fullmatch(r"-?[\d.]+(E-?\d+)?", str(r.get(k, ""))):
                pts.append((int(m[1]) + (int(m[2]) - 1) / 12, sig(float(r[k]))))
        add(f"life.price.{key}", f"Price of {name.lower() if key != 'rice' else name}", unit, "amount", "month",
            "mean", "dearer", pts, "World Bank Commodity Price Data (Pink Sheet)", PINK, BY,
            "nominal US dollars" + {"beef": "; breaks in the meat priced: 1995, September 2021, January 2024"}.get(key, ""))


def ffpi():
    rows = list(csv.reader(io.StringIO(P["ffpi.csv"].read_text(encoding="utf-8-sig"))))
    head = next(r for r in rows if r and r[0] == "Date")
    for key, col, name in (("food", "Food Price Index", "FAO food price index"),
                           ("cereals", "Cereals", "FAO cereal price index"),
                           ("meat", "Meat", "FAO meat price index")):
        i = head.index(col)
        pts = [(int(r[0][:4]) + (int(r[0][5:7]) - 1) / 12, float(r[i]))
               for r in rows if r and re.fullmatch(r"\d{4}-\d\d", r[0]) and r[i]]
        add(f"life.food.{key}", name, "2014-2016 is 100", "amount", "month", "mean", "food dearer", pts,
            "FAO Food Price Index", "https://www.fao.org/worldfoodsituation/foodpricesindex/en/", BY, "nominal")


def hungry():
    want = {"210040": ("life.world.hungry.share", "People undernourished, share, world", "percent", "share", "mean"),
            "210010": ("life.world.hungry", "People undernourished, world", "million", "amount", "mean")}
    pts = {k: [] for k in want}
    with zipfile.ZipFile(P["faostat_fs.zip"]) as z:
        name = next(n for n in z.namelist() if n.endswith("(Normalized).csv"))
        with z.open(name) as f:
            for r in csv.DictReader(io.TextIOWrapper(f, encoding="utf-8", errors="replace")):
                if r["Area"] == "World" and r["Item Code"] in want and r["Element"] == "Value":
                    if re.fullmatch(r"\d{4}", r["Year"]) and re.fullmatch(r"[\d.]+", r["Value"]):
                        pts[r["Item Code"]].append((float(r["Year"]), float(r["Value"])))
    for k, (id, nm, unit, kind, how) in want.items():
        add(id, nm, unit, kind, "year", how, "more go hungry", pts[k], "FAOSTAT, Suite of Food Security Indicators "
            "(SOFI 2026)", "https://www.fao.org/faostat/en/#data/FS", BY, "annual values; estimates of FAO")


def un():
    for what, file, col, up in (("births", "un_births.csv", "births__sex_all__age_all__variant_estimates", "more are born"),
                                ("deaths", "un_deaths.csv", "deaths__sex_all__age_all__variant_estimates", "more die")):
        rows = list(csv.DictReader(io.StringIO(P[file].read_text())))
        for code, tag, place in (("OWID_WRL", "world", "world"), ("USA", "us", "US")):
            add(f"life.{tag}.{what}", f"{what.title()} a year, {place}", "people", "amount", "year", "sum", up,
                [(float(r["year"]), int(float(r[col]))) for r in rows if r["code"] == code and r[col]],
                "UN World Population Prospects 2024, through Our World in Data",
                OWID % ("number-of-births-per-year" if what == "births" else "annual-number-of-deaths-by-world-region"),
                "CC BY 3.0 IGO (UN), CC BY 4.0 (OWID)", "estimates to 2023 only; the UN's projections are left out. For the US the CDC counts differ: in 2023 about "
                "3.10 million deaths (UN 2.98) and 3.60 million births (UN 3.66)")


def cdc():
    d = json.loads(P["cdc_quarterly.json"].read_text())
    pts = {}
    for r in d:
        if (r.get("topic") == "Birth Rates" and r.get("topic_subgroup") == "General Fertility Rates"
                and r.get("race_ethnicity") == "All races and origins" and r.get("rate")):
            y, q = r["year_and_quarter"].split(" Q")
            pts[int(y) + (int(q) - 1) / 4] = float(r["rate"])
    add("life.us.fertilityrate.quarter", "Births per 1,000 women aged 15-44, US", "per 1,000 women", "amount",
        "quarter", "mean", "more are born", pts.items(), "CDC, NCHS VSRR quarterly provisional estimates (76vv-a7x8)",
        "https://data.cdc.gov/d/76vv-a7x8", PD, "provisional; CDC keeps only a short window here")
    d = json.loads(P["cdc_monthly_deaths.json"].read_text())
    pts, asof = {}, ""
    for r in d:
        if r.get("group") == "By Month" and r.get("total_deaths"):
            y, m = int(r["start_date"][:4]), int(r["start_date"][5:7])
            pts[y + (m - 1) / 12] = int(float(r["total_deaths"]))
            asof = max(asof, r["data_as_of"][:10])
    # the last months are still being registered: keep no month from the last three before the count was made, nor the running one
    cut = int(asof[:4]) + (int(asof[5:7]) - 1) / 12 - 3 / 12
    add("life.us.deaths.month", "Deaths a month, US (provisional)", "people", "amount", "month", "sum", "more die",
        [(t, v) for t, v in pts.items() if t < cut - 1e-6], "CDC, NCHS provisional death counts (r8kw-7aab)",
        "https://data.cdc.gov/d/r8kw-7aab", PD,
        f"all causes; counted as of {asof}; the running month and the three before it are left out as still incomplete")


def ers():
    rows = list(csv.DictReader(io.StringIO(P["ers_table1.csv"].read_text(encoding="utf-8-sig", errors="replace"))))
    for id, attr, name in (("life.us.farmoutput", "Total agricultural output", "Farm output, US"),
                           ("life.us.farmtfp", "Total factor productivity (TFP)", "Farm output per unit of all inputs, US")):
        hit = [r for r in rows if r["Attribute"].strip().lower().startswith(attr.lower()[:20])]
        base = {int(r["Year"]): float(r["Value"]) for r in hit}
        one = [y for y, v in base.items() if abs(v - 1) < 1e-6]
        add(id, name, f"index, {one[0]} is 1" if one else "index", "amount", "year", "mean",
            "farms make more" if id.endswith("output") else "farms gain skill", [(float(y), v) for y, v in base.items()],
            "USDA Economic Research Service, Agricultural Productivity in the US, table 1", ERS, PD)


RAW.mkdir(parents=True, exist_ok=True)
with ThreadPoolExecutor(8) as ex:
    P = dict(ex.map(fetch, FILES.items()))


def run(f, *a):
    try:
        f(*a)
    except Exception as e:  # a source that fails costs only its own lines
        lost.append(f"{getattr(f, '__name__', f)}{a[:2]}: {type(e).__name__} {e}")


run(both, "people", "SP.POP.TOTL", "People", "million", "amount", "last", "more people", "UN, Census offices",
    "mid-year", 1e-6)
run(add, "life.us.people.month", "People, US, by month", "million", "amount", "month", "last", "more people",
    [(int(r[0][:4]) + (int(r[0][5:7]) - 1) / 12, sig(float(r[1]) / 1000, 7))
     for r in list(csv.reader(P["fred_POPTHM.csv"].open()))[1:] if r[1] not in ("", ".")] if P["fred_POPTHM.csv"] else [],
    "US Census Bureau / BEA through FRED, POPTHM", "https://fred.stlouisfed.org/series/POPTHM", PD)
run(un)
run(cdc)
run(both, "children", "SP.DYN.TFRT.IN", "Children per woman", "children", "amount", "mean", "more children", "UN and others")
run(both, "lifelength", "SP.DYN.LE00.IN", "Length of life at birth", "years", "amount", "mean", "lives get longer", "UN and others")
run(both, "over65", "SP.POP.65UP.TO.ZS", "Share aged 65 and over", "percent", "share", "mean", "people grow older", "UN")
run(both, "childdeaths", "SH.DYN.MORT", "Children who die before five", "per 1,000 born", "amount", "mean",
    "more children die", "UN IGME")
run(both, "cerealyield", "AG.YLD.CREL.KG", "Cereal yield", "kg per hectare", "amount", "mean", "fields give more", "FAO")
for code, key, name in (("ER.FSH.CAPT.MT", "fishcaught", "Fish and other water life caught, world"),
                        ("ER.FSH.AQUA.MT", "fishfarmed", "Fish, shellfish and water plants farmed, world")):
    run(wbline, f"life.world.{key}", code, "WLD", name, "million tonnes", "amount", "sum", "more fish", "FAO",
        "farmed includes water plants (seaweed)" if key == "fishfarmed" else "", 1e-6)
run(wbline, "life.world.forest", "AG.LND.FRST.ZS", "WLD", "Forest, share of land, world", "percent", "share", "last",
    "more forest", "FAO",
    "FAO's own assessment of 2025, as Our World in Data passes it on, reads about 0.9 points higher for 2023")
run(wbline, "life.world.poor", "SI.POV.DDAY", "WLD", "People below $3.00 a day (2021 PPP), share, world", "percent",
    "share", "mean", "more are poor", "Poverty and Inequality Platform",
    "the World Bank's own estimate; between and after surveys it is modelled")
run(wbline, "life.world.measles", "SH.IMM.MEAS", "WLD", "Children vaccinated against measles, world", "percent",
    "share", "mean", "more are vaccinated", "WHO and UNICEF")
run(wbline, "life.world.dtp3", "SH.IMM.IDPT", "WLD", "Children with three doses of DTP, world", "percent", "share",
    "mean", "more are vaccinated", "WHO and UNICEF")
run(hungry)
run(pink)
run(ffpi)
run(ers)

(HERE / "data").mkdir(exist_ok=True)
(HERE / "data/life.json").write_text(json.dumps({"made": MADE, "series": series}, separators=(",", ":")) + "\n")
for s in series:
    v = [p[1] for p in s["points"]]
    jump = max((max(a / b, b / a) for a, b in zip(v, v[1:]) if a > 0 and b > 0), default=1)
    print(f"{s['id']:32} {s['points'][0][0]:8.2f} {s['newest']:8} n={len(v):4} last={v[-1]:<12g} "
          f"min={min(v):g} max={max(v):g} jump={jump:.2f} {s['unit']}")
print(len(series), "lines;", "lost:", lost)
