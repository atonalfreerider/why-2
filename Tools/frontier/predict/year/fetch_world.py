"""Lines under "mind, world, firms and machines that think" (DATA.md) -> data/world.json.

Python 3 standard library and curl. Raw files are kept outside the repository and fetched anew
after two days. Nothing is filled in; a line that cannot be had is left out and reported."""
import collections, csv, datetime, io, json, os, re, subprocess, sys, time, zipfile
import xml.etree.ElementTree as ET

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.expanduser("~/.cache/why2-frontier-build/keep/predict/year/raw/")
OUT = os.path.join(HERE, "data", "world.json")
TODAY = datetime.date(2026, 12, 22)
# The SEC and the BLS ask automated clients for a contact; this one is deliberately generic.
CONTACT = "research-client contact@example.com"
os.makedirs(RAW, exist_ok=True)


def get(name, url, agent=None, pause=0.0):
    path = RAW + "world_" + name
    if os.path.exists(path) and time.time() - os.path.getmtime(path) < 2 * 86400:
        return open(path, "rb").read()
    cmd = ["curl", "-sSfL", "--retry", "0" if "export.arxiv.org" in url else "2", "-m", "55", "-o", path + ".part", url]
    if agent:
        cmd[1:1] = ["-A", agent]
    time.sleep(pause)
    subprocess.run(cmd, check=True, capture_output=True)
    os.replace(path + ".part", path)
    return open(path, "rb").read()


def month(y, m):
    return round(y + (m - 1) / 12, 4)


def when(t):
    """A label for the newest point, from the decimal year and the frequency."""
    time_, freq = t
    y = int(time_ + 1e-3)
    if freq == "month":
        m = int((time_ - y) * 12 + 1e-2) + 1
        return "%d-%02d" % (y, m)
    if freq == "year":
        return str(y)
    if freq == "quarter":
        return "%d-Q%d" % (y, int((time_ - y) * 4 + 1e-2) + 1)
    raise ValueError(freq)


SERIES, MISSING = [], []


def add(id, name, unit, kind, freq, sum_, up, points, source, url, licence, note=""):
    pts = sorted([float(t), round(float(v), 6)] for t, v in points)
    if not pts:
        MISSING.append(id + ": no points")
        return
    SERIES.append(dict(id=id, tier="mind", name=name, unit=unit, kind=kind, freq=freq, sum=sum_, up=up,
                       points=pts, newest=when((pts[-1][0], freq)), source=source, url=url,
                       licence=licence, note=note))


def part(fn):
    try:
        fn()
    except Exception as e:  # one source failing must not lose the rest
        MISSING.append("%s: %s: %s" % (fn.__name__, type(e).__name__, str(e)[:200]))


# ---------------------------------------------------------------- World Bank
AREAS = [("world", "WLD", "World"), ("us", "USA", "US"), ("china", "CHN", "China"), ("india", "IND", "India"),
         ("euro", "EMU", "Euro area"), ("germany", "DEU", "Germany"), ("japan", "JPN", "Japan"),
         ("britain", "GBR", "Britain"), ("brazil", "BRA", "Brazil")]


def wb(code, iso):
    url = "https://api.worldbank.org/v2/country/%s/indicator/%s?format=json&per_page=200" % (iso, code)
    d = json.loads(get("wb_%s_%s.json" % (code, iso), url))
    return [(int(r["date"]), r["value"]) for r in d[1] if r["value"] is not None], url


def world_bank():
    lic = "CC BY 4.0"
    for key, iso, name in AREAS:
        for code, suffix, label, unit, div, up in [
                ("NY.GDP.MKTP.KD", "gdp", "Real output", "billion US$ of 2015", 1e9, "more is made"),
                ("NY.GDP.PCAP.KD", "gdp_person", "Output per person", "US$ of 2015", 1, "people make more")]:
            pts, url = wb(code, iso)
            add("mind.%s.%s" % (key, suffix), "%s, %s" % (label, name), unit, "amount", "year", "sum", up,
                [(y, v / div) for y, v in pts], "World Bank, World Development Indicators, " + code, url, lic)
    for code, id, name, unit, kind, div, sum_, up in [
            ("IT.NET.USER.ZS", "mind.world.internet", "People using the internet, World", "percent of people", "share", 1, "last", "more are online"),
            ("IT.CEL.SETS", "mind.world.mobiles", "Mobile phone subscriptions, World", "million", "amount", 1e6, "last", "more phones"),
            ("IT.CEL.SETS.P2", "mind.world.mobiles_person", "Mobile subscriptions per 100 people, World", "per 100 people", "amount", 1, "last", "more phones each")]:
        pts, url = wb(code, "WLD")
        add(id, name, unit, kind, "year", sum_, up, [(y, v / div) for y, v in pts if v > 0 or kind != "amount"],
            "World Bank, from ITU, " + code, url, lic)


# ---------------------------------------------------------------- OECD quarterly growth, Eurostat prices
def oecd():
    url = ("https://sdmx.oecd.org/public/rest/data/OECD.SDD.NAD,DSD_NAMAIN1@DF_QNA_EXPENDITURE_GROWTH_OECD,/all"
           "?startPeriod=1950-Q1&format=csvfile&detail=dataonly")
    rows = csv.DictReader(io.StringIO(get("oecd_growth.csv", url).decode("utf-8-sig")))
    areas = {"USA": ("us", "US"), "CHN": ("china", "China"), "IND": ("india", "India"), "EA": ("euro", "Euro area"),
             "DEU": ("germany", "Germany"), "JPN": ("japan", "Japan"), "GBR": ("britain", "Britain"),
             "BRA": ("brazil", "Brazil")}
    pts = collections.defaultdict(dict)
    for r in rows:
        if (r["FREQ"] == "Q" and r["TRANSACTION"] == "B1GQ" and r["TRANSFORMATION"] == "GY"
                and r["REF_AREA"] in areas and r["OBS_VALUE"]):
            y, q = r["TIME_PERIOD"].split("-Q")
            t = int(y) + (int(q) - 1) / 4
            assert t not in pts[r["REF_AREA"]] or pts[r["REF_AREA"]][t] == float(r["OBS_VALUE"]), "two values " + r["REF_AREA"]
            pts[r["REF_AREA"]][t] = float(r["OBS_VALUE"])
    for code, (key, name) in areas.items():
        add("mind.%s.gdp_growth_q" % key, "Real output against a year before, " + name, "percent", "rate", "quarter",
            "mean", "growth is faster", pts[code].items(), "OECD Quarterly National Accounts", url, "CC BY 4.0")


def eurostat():
    for unit, id, name, u, kind, up in [
            ("I25", "mind.euro.prices", "Consumer prices (HICP), Euro area", "2025 is 100", "amount", "prices are higher"),
            ("RCH_A", "mind.euro.inflation", "Inflation (HICP, against a year before), Euro area", "percent", "rate", "prices rise faster")]:
        url = ("https://ec.europa.eu/eurostat/api/dissemination/statistics/1.0/data/prc_hicp_minr?geo=EA&coicop18=TOTAL"
               "&unit=%s&format=JSON" % unit)
        d = json.loads(get("eurostat_%s.json" % unit, url))
        assert d["size"][:-1] == [1] * (len(d["size"]) - 1), d["size"]
        idx = d["dimension"]["time"]["category"]["index"]
        pts = [(month(int(k[:4]), int(k[5:7])), d["value"][str(i)]) for k, i in idx.items() if str(i) in d["value"]]
        add(id, name, u, kind, "month", "mean", up, pts, "Eurostat, prc_hicp_minr", url, "CC BY 4.0",
            "The newest month may be a flash estimate.")


# ---------------------------------------------------------------- xlsx by hand
N = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"


def book(data):
    z = zipfile.ZipFile(io.BytesIO(data))
    ss = [] if "xl/sharedStrings.xml" not in z.namelist() else [
        "".join(t.text or "" for t in si.iter(N + "t")) for si in ET.fromstring(z.read("xl/sharedStrings.xml")).iter(N + "si")]
    rel = {r.get("Id"): r.get("Target") for r in ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))}
    out = {}
    for s in ET.fromstring(z.read("xl/workbook.xml")).iter(N + "sheet"):
        t = rel[s.get("{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id")].lstrip("/")
        rows = []
        for row in ET.fromstring(z.read(t if t.startswith("xl/") else "xl/" + t)).iter(N + "row"):
            r = {}
            for c in row.iter(N + "c"):
                col = re.match("[A-Z]+", c.get("r")).group()
                v = c.find(N + "v")
                if c.get("t") == "inlineStr":
                    r[col] = "".join(x.text or "" for x in c.iter(N + "t"))
                elif v is not None:
                    r[col] = ss[int(v.text)] if c.get("t") == "s" else v.text
            rows.append(r)
        out[s.get("name")] = rows
    return out


def cpb():
    page = get("cpb_latest.html", "https://www.cpb.nl/en/worldtrademonitor/latest").decode("utf-8", "replace")
    url = "https://www.cpb.nl" + re.search(r'href="(/system/files/cpbmedia/[^"]+\.xlsx)"', page).group(1)
    b = book(get("cpb.xlsx", url))
    for sheet, code, id, name, up in [
            ("trade_out", "tgz_w1_qnmi_sn", "mind.world.trade", "World trade in goods, volume", "more is traded"),
            ("inpro_out", "ipz_w1_qnmi_sp", "mind.world.industry", "World industrial production, without building, production weighted", "more is made")]:
        rows = b[sheet]
        head = next(r for r in rows if any(re.fullmatch(r"\d{4}m\d\d", str(v)) for v in r.values()))
        row = next(r for r in rows if r.get("C") == code)
        pts = [(month(int(h[:4]), int(h[5:])), float(row[c])) for c, h in head.items()
               if re.fullmatch(r"\d{4}m\d\d", h) and c in row]
        add(id, name, "2021 is 100", "amount", "month", "mean", up, pts, "CPB World Trade Monitor", url,
            "free to reuse with source (CPB, creative commons)", "Seasonally adjusted. Old months are revised with each issue.")


# ---------------------------------------------------------------- chip sales, press figures
SIA = "https://www.semiconductors.org/"
# Year totals as the Semiconductor Industry Association announced them, billion US$, with the address of each.
# semiconductors.org and x.com refuse automated reading: figures given with those addresses were seen only in a
# search engine's extract of them. The others were read on the page named.
CHIPS_YEAR = {
    2018: (468.8, SIA + "global-semiconductor-sales-increase-13-7-percent-to-468-8-billion-in-2018/"),
    2019: (412.3, SIA + "global-semiconductor-sales-increase-6-5-to-439-billion-in-2020/"),
    2020: (440.4, "https://theedgemalaysia.com/article/global-semicon-sales-hit-record-us5559-billion-2021-says-sia"),
    2021: (555.9, "https://theedgemalaysia.com/article/global-semicon-sales-hit-record-us5559-billion-2021-says-sia"),
    2022: (574.1, SIA + "global-semiconductor-sales-increase-19-1-in-2024-double-digit-growth-projected-in-2025/"),
    2023: (526.8, SIA + "global-semiconductor-sales-increase-19-1-in-2024-double-digit-growth-projected-in-2025/"),
    2024: (630.5, "https://tedmag.com/global-annual-semiconductor-sales-increase-25-in-2025/"),
    2025: (791.7, "https://tedmag.com/global-annual-semiconductor-sales-increase-25-in-2025/")}
# Months: a three-month moving average. Each figure from the newest release that names it.
_JUL = "https://electronics-sourcing.com/2026/09/07/global-semiconductor-sales-increase-6-4-month-to-month-in-july/"
_AUG = "https://evertiq.com/design/2026-10-07-global-chip-sales-top-1-trillion-in-first-eight-months-of-2026"
_OCT = "https://www.emsnow.com/global-semiconductor-sales-increase-5-9-month-to-month-in-october/"
CHIPS_MONTH = [
    (2025, 4, 56.9, "https://x.com/SIAAmerica/status/2063010474803753160"),
    (2025, 5, 59.1, "https://x.com/SIAAmerica/status/2074244496959889781"),
    (2025, 7, 62.5, _JUL), (2025, 8, 65.4, _AUG), (2025, 10, 73.1, _OCT),
    (2025, 12, 78.9, "https://tedmag.com/global-annual-semiconductor-sales-increase-25-in-2025/"),
    (2026, 1, 82.5, SIA + "?p=30831"), (2026, 2, 88.8, SIA + "?p=30831"),
    (2026, 3, 99.5, "https://x.com/SIAAmerica/status/2063010474803753160"),
    (2026, 4, 110.5, "https://x.com/SIAAmerica/status/2074244496959889781"),
    (2026, 5, 120.6, "https://x.com/SIAAmerica/status/2074244496959889781"),
    (2026, 6, 137.9, _JUL), (2026, 7, 147.9, _AUG), (2026, 8, 159.7, _AUG),
    (2026, 9, 172.6, _OCT), (2026, 10, 182.7, _OCT)]


def chips():
    lic = "single figures from press releases; the full WSTS table is copyrighted and is not used"
    add("mind.world.chip_sales_year", "Chip sales in a year, World", "billion US$", "amount", "year", "sum",
        "more chips sold", [(y, v) for y, (v, _) in CHIPS_YEAR.items()], "SIA press releases (WSTS count)",
        SIA, lic, "Short: only years whose announced total was found. Those cited to semiconductors.org or x.com were seen only "
        "in a search engine's extract. Addresses per year: "
        + "; ".join("%d %s" % (y, u) for y, (_, u) in CHIPS_YEAR.items()))
    add("mind.world.chip_sales_month", "Chip sales a month, World", "billion US$", "amount", "month", "sum",
        "more chips sold", [(month(y, m), v) for y, m, v, _ in CHIPS_MONTH], "SIA press releases (WSTS count)",
        SIA, lic, "Three-month moving average, so the months of a year do not add up exactly to the year. Gaps stay gaps. "
        "Those cited to semiconductors.org or x.com were seen only in a search engine's extract. "
        "Addresses: " + "; ".join("%d-%02d %s" % (y, m, u) for y, m, _, u in CHIPS_MONTH))


# ---------------------------------------------------------------- company accounts (SEC companyfacts)
FIRMS = [("nvidia", "NVIDIA", [1045810], False), ("tsmc", "TSMC", [1046179], False),
         ("microsoft", "Microsoft", [789019], True), ("alphabet", "Alphabet", [1652044, 1288776], True),
         ("amazon", "Amazon", [1018724], True), ("meta", "Meta", [1326801], True), ("apple", "Apple", [320193], False),
         ("broadcom", "Broadcom", [1730168, 1649338], False), ("oracle", "Oracle", [1341439], True)]
NO_REVENUE = {"oracle"}
REVENUE = ["Revenues", "RevenueFromContractWithCustomerExcludingAssessedTax", "SalesRevenueNet", "Revenue"]
CAPEX = ["PaymentsToAcquirePropertyPlantAndEquipment", "PaymentsToAcquireProductiveAssets"]


def spans(facts, tags, unit, closes):
    """(start, end) -> value; for a span filed twice the latest filing and the first tag win."""
    best = {}
    for rank, tag in enumerate(tags):
        for tax in ("us-gaap", "ifrs-full"):
            for f in facts.get(tax, {}).get(tag, {}).get("units", {}).get(unit, []):
                if "start" not in f:
                    continue
                k = (datetime.date.fromisoformat(f["start"]), datetime.date.fromisoformat(f["end"]))
                key = (-rank, f["filed"])
                if k not in best or key > best[k][0]:
                    best[k] = (key, f["val"])
                if f["form"].startswith(("10-K", "20-F")):
                    closes.add(k)
    return {k: v for k, (_, v) in best.items()}


def periods(s, closes):
    quarters, years = {}, {}
    for (a, b), v in s.items():
        n = (b - a).days
        if 80 <= n <= 100:
            quarters[b] = (a, v, False)
        # Running twelve-month totals in quarterly reports are not years: only spans a yearly report names.
        elif 350 <= n <= 380 and (a, b) in closes:
            years[b] = (a, v)
    # A quarter that is only inside a running total (cash flows, the fourth quarter) is the difference of two totals.
    for (a, b), v in s.items():
        if (b - a).days <= 100 or any(abs((b - e).days) < 10 for e in quarters):
            continue
        before = [(e, w) for (c, e), w in s.items() if abs((c - a).days) < 5 and 80 <= (b - e).days <= 100]
        if before:
            e, w = max(before)
            quarters[b] = (e, v - w, True)
    return quarters, years


def mid(a, b):
    return a + (b - a) / 2


# Amazon's yearly report filed on this day gives the quarters of 2011 and 2012 under each other's dates
# (its quarters of "2011" are the filed quarters of 2012 and do not add up to 2011). Its quarters are not used.
MISDATED = {(1018724, "2013-01-30")}


def sec():
    for key, name, ciks, capex in FIRMS:
        facts = {}
        for cik in ciks:
            url = "https://data.sec.gov/api/xbrl/companyfacts/CIK%010d.json" % cik
            d = json.loads(get("sec_%d.json" % cik, url, CONTACT, 0.3))["facts"]
            for tax, tags in d.items():
                for tag, body in tags.items():
                    for unit, fs in body["units"].items():
                        fs = [f for f in fs if not ((cik, f["filed"]) in MISDATED and "start" in f and (
                            datetime.date.fromisoformat(f["end"]) - datetime.date.fromisoformat(f["start"])).days <= 100)]
                        facts.setdefault(tax, {}).setdefault(tag, {"units": {}})["units"].setdefault(unit, []).extend(fs)
        url = "https://data.sec.gov/api/xbrl/companyfacts/CIK%010d.json" % ciks[0]
        wanted = ([] if key in NO_REVENUE else [("revenue", "Revenue", REVENUE)]) + ([("capex", "Capital spending", CAPEX)] if capex else [])
        for what, label, tags in wanted:
            unit = "TWD" if key == "tsmc" else "USD"
            closes = set()
            found = spans(facts, tags, unit, closes)
            q, y = periods(found, closes)
            money = "billion TWD" if key == "tsmc" else "billion US$"
            lic = "public filings, US government open data"
            qp, yp, derived = {}, {}, 0
            for end, (start, v, d) in sorted(q.items()):
                m = mid(start, end)
                qp[m.year + (m.month - 1) // 3 / 4] = v / 1e9
                derived += d
            for end, (start, v) in sorted(y.items()):
                yp[mid(start, end).year] = v / 1e9
            extra = ""
            if key == "tsmc" and 2025 not in yp:
                yp[2025] = 3809.05
                extra = (" 2025 is the unaudited total of the monthly revenue reports, "
                         "https://www.sec.gov/Archives/edgar/data/1046179/000104617926000005/tsm-revenue20260109.htm")
            note = "Fiscal periods are put in the calendar quarter or year that holds their middle."
            if qp:
                add("mind.firm.%s.%s_q" % (key, what), "%s by quarter, %s" % (label, name), money, "amount", "quarter",
                    "sum", "it takes in more" if what == "revenue" else "it builds more", qp.items(), "SEC companyfacts",
                    url, lic, note + " %d quarters are the difference of two running totals as filed." % derived)
            else:
                MISSING.append("%s %s by quarter: not in the SEC's structured data" % (name, what))
            add("mind.firm.%s.%s_y" % (key, what), "%s by year, %s" % (label, name), money, "amount", "year", "sum",
                "it takes in more" if what == "revenue" else "it builds more", yp.items(), "SEC companyfacts", url, lic, note + extra)


# ---------------------------------------------------------------- use of AI
BTOS = "https://www.census.gov/hfp/btos/downloads/"


def census():
    old = book(get("btos_ai_old.xlsx", BTOS + "AI%20Core%20Questions.xlsx"))
    new = book(get("btos_national.xlsx", BTOS + "National.xlsx"))
    start = {}
    for r in old["Collection and Reference Dates"][1:]:
        if r.get("A", "").isdigit():
            start[r["A"]] = datetime.datetime.strptime(r["B"], "%m/%d/%Y").date()
    base = datetime.date(1899, 12, 30)
    for r in new["Collection and Reference Dates"][1:]:
        if r.get("D", "").isdigit() and r.get("E", "").isdigit():
            start[r["D"]] = base + datetime.timedelta(int(r["E"]))

    def line(rows, qid):
        head = rows[0]
        row = next(r for r in rows[1:] if r.get("A") == qid and r.get("D") == "Yes")
        rounds = collections.defaultdict(list)
        for c, code in head.items():
            v = row.get(c, "")
            if code.isdigit() and v.endswith("%"):
                d = start[code]
                rounds[month(d.year, d.month)].append(float(v[:-1]))
        return [(t, sum(v) / len(v)) for t, v in rounds.items()], row["B"]

    for book_, qid, id, name, url, extra in [
            (old["National Estimates"], "7", "mind.us.ai_firms_old", "Firms using AI to make goods or services, US (first wording)",
             BTOS + "AI%20Core%20Questions.xlsx", "Ended October 2025; not to be joined with the new wording."),
            (new["Response Estimates"], "7", "mind.us.ai_firms", "Firms using AI in any business function, US",
             BTOS + "National.xlsx", "From November 2025, a wider question than before. The Census now calls it Super Intelligence (SI), formerly AI."),
            (new["Response Estimates"], "28", "mind.us.ai_firms_expect", "Firms expecting to use AI within six months, US",
             BTOS + "National.xlsx", "From November 2025.")]:
        pts, question = line(book_, qid)
        add(id, name, "percent of firms", "share", "month", "mean", "more firms use it", pts,
            "US Census Bureau, Business Trends and Outlook Survey", url, "public domain",
            "A round every two weeks; a month is the mean of the rounds that began in it. %s Question: %s" % (extra, question[:200]))


PEW = "https://www.pewresearch.org/internet/2026/06/17/americans-and-ai-2026-chatbots-smart-devices-and-views-on-impact/"
GALLUP = "https://www.gallup.com/"


def surveys():
    add("mind.us.chatgpt_adults", "Adults who have ever used ChatGPT, US", "percent of adults", "share", "year", "last",
        "more have tried it", [(2023, 18), (2024, 23), (2025, 34), (2026, 44)], "Pew Research Center", PEW,
        "single published figures, with source",
        "2023 to 2025 asked only of those who had heard of it, as Pew reports it; the 2026 wording is wider.")
    add("mind.us.ai_workers", "Employees using AI at work a few times a year or more, US", "percent of employees", "share",
        "quarter", "mean", "more use it", [(2023.25, 21), (2025.25, 40), (2025.75, 46), (2026.0, 50), (2026.5, 53)],
        "Gallup", GALLUP + "699797/indicator-artificial-intelligence.aspx", "single published figures, with source",
        "2023-Q2 and 2025-Q2: " + GALLUP + "workplace/691643/work-nearly-doubled-two-years.aspx ; 2025-Q4 and 2026-Q1: "
        + GALLUP + "workplace/704225/rising-adoption-spurs-workforce-changes.aspx ; 2026-Q3: the indicator page. "
        "Gallup added a do-not-know answer in 2025-Q3.")


# ---------------------------------------------------------------- arXiv, Wikipedia
def arxiv():
    url = "https://arxiv.org/stats/get_monthly_submissions"
    rows = csv.DictReader(io.StringIO(get("arxiv_all.csv", url).decode()))
    pts = [(month(int(r["month"][:4]), int(r["month"][5:7])), int(r["submissions"])) for r in rows
           if r["month"][:7] < TODAY.strftime("%Y-%m")]
    add("mind.world.arxiv", "Papers sent to arXiv a month", "papers", "amount", "month", "sum", "more is written",
        pts, "arXiv", url, "arXiv metadata, CC0")
    cs, refused = [], 0
    for y in range(2000, 2027):
        for m in range(1, 13 if y < 2026 else 12):
            last = (datetime.date(y + m // 12, m % 12 + 1, 1) - datetime.timedelta(1)).day
            u = ("https://export.arxiv.org/api/query?search_query=cat:cs.*+AND+submittedDate:%%5B%d%02d010000+TO+%d%02d%02d2359%%5D"
                 "&max_results=1" % (y, m, y, m, last))
            if refused >= 3 and not os.path.exists(RAW + "world_arxiv_cs_%d_%02d.xml" % (y, m)):
                MISSING.append("arXiv computer science %d-%02d: not asked, the interface refused three times" % (y, m))
                continue
            try:
                x = get("arxiv_cs_%d_%02d.xml" % (y, m), u, pause=8.0).decode()
                n = int(re.search(r"<opensearch:totalResults[^>]*>(\d+)<", x).group(1))
            except Exception as e:
                refused += 1
                MISSING.append("arXiv computer science %d-%02d: %s" % (y, m, str(e)[:80]))
                continue
            refused = 0
            if n:
                cs.append((month(y, m), n))
            else:  # an empty answer is the interface failing, not a month without papers
                os.remove(RAW + "world_arxiv_cs_%d_%02d.xml" % (y, m))
                MISSING.append("arXiv computer science %d-%02d: empty answer" % (y, m))
    add("mind.world.arxiv_cs", "Papers sent to arXiv a month in computer science", "papers", "amount", "month", "sum",
        "more is written", cs, "arXiv API", "https://export.arxiv.org/api/query", "arXiv metadata, CC0",
        "Counts every paper that lists a computer science category, also as a second one. From 2000.")


def wikipedia():
    url = ("https://wikimedia.org/api/rest_v1/metrics/edited-pages/new/en.wikipedia.org/all-editor-types/content/monthly/"
           "2001010100/2026120100")
    d = json.loads(get("wiki_new.json", url, CONTACT))
    pts = [(month(int(r["timestamp"][:4]), int(r["timestamp"][5:7])), r["new_pages"]) for r in d["items"][0]["results"]]
    add("mind.world.wikipedia_new", "New pages in the English Wikipedia a month", "pages", "amount", "month", "sum",
        "more is written", [p for p in pts if p[1] > 0], "Wikimedia Analytics", url, "CC0",
        "Content pages created, as the service counts them.")
    url = "https://en.wikipedia.org/w/index.php?title=Wikipedia:Size_of_Wikipedia&action=raw"
    t = get("wiki_size.txt", url).decode()
    pts = []
    for y, v in re.findall(r"^\| (\d{4})-01-01 \|\| ([\d,]+) \|\|", t, re.M):
        pts.append((int(y) - 1, int(v.replace(",", ""))))  # counted on 1 January: the end of the year before
    pts = sorted(dict(reversed(pts)).items())  # the first table on the page is the article count
    add("mind.world.wikipedia", "Articles in the English Wikipedia at the end of the year", "articles", "amount", "year", "last",
        "it grows", pts, "Wikipedia:Size of Wikipedia", url, "CC BY-SA 4.0",
        "The count of 1 January, placed in the year that ended the day before.")


def billionaires():
    url = "https://en.wikipedia.org/w/index.php?title=The_World%27s_Billionaires&action=raw"
    t = get("wiki_bil.txt", url).decode()
    t = t[t.index("Number and combined net worth"):]
    t = t[:t.index("\n|}")]
    pts = [(int(y), int(n.replace(",", ""))) for y, n in re.findall(r"^\| (20\d\d)[^\n]*\n\| ([\d,]+)\s*$", t, re.M)]
    add("mind.world.billionaires", "Dollar billionaires", "people", "amount", "year", "last", "more are that rich", pts,
        "Forbes, The World's Billionaires, through Wikipedia's table", url, "CC BY-SA 4.0", "Counted in March of the year.")


# ---------------------------------------------------------------- machines that think
def models():
    url = "https://epoch.ai/data/notable_ai_models.csv"
    rows = csv.DictReader(io.StringIO(get("epoch_notable.csv", url).decode("utf-8-sig")))
    n = collections.Counter(r["Publication date"][:7] for r in rows if re.match(r"\d{4}-\d\d", r["Publication date"]))
    pts = [(month(y, m), n.get("%d-%02d" % (y, m), 0)) for y in range(2000, 2027) for m in range(1, 13)
           if (y, m) <= (2026, 11)]
    add("mind.world.ai_models", "Notable new AI models a month", "models", "plain", "month", "sum", "more appear", pts,
        "Epoch AI, notable AI models", url, "CC BY 4.0",
        "From 2000. A month with none is a true nought, so the kind is plain (an amount cannot be nought). "
        "The list runs behind: recent months will still grow.")


def metr():
    url = "https://metr.org/assets/benchmark_results_1_1.yaml"
    t = get("metr.yaml", url).decode()
    best = {}
    for block in re.split(r"\n  (?=\S)", t.split("\nresults:", 1)[1]):
        d = re.search(r"release_date: (\d{4})-(\d\d)-(\d\d)", block)
        v = re.search(r"p50_horizon_length:\s+(?:ci_high: \S+\s+ci_low: \S+\s+)?estimate: ([\d.]+)", block)
        if d and v and re.search(r"is_sota: true", block):
            k = month(int(d.group(1)), int(d.group(2)))
            best[k] = max(best.get(k, 0), float(v.group(1)))
    add("mind.world.ai_task_length", "Longest task a machine can do (half the time right)", "minutes of human work", "amount",
        "month", "last", "longer tasks", best.items(), "METR, time horizons 1.1", url, "CC BY 4.0",
        "Only models that set a new best, at their month of release. Long estimates are very uncertain (METR warns "
        "above 16 hours). Newest release measured in the file: April 2026.")


def price():
    url = "https://epoch.ai/data/charts/llm-inference-price-trends/lowest_price_models_data.csv"
    rows = list(csv.DictReader(io.StringIO(get("epoch_price.csv", url).decode("utf-8-sig"))))
    for thr, id, name in [("GPT-3.5", "mind.world.ai_price_gpt35", "Cheapest price for GPT-3.5's score on MMLU"),
                          ("GPT-4-0314", "mind.world.ai_price_gpt4", "Cheapest price for GPT-4's score on MMLU")]:
        best = {}
        for r in rows:
            if r["Benchmark"] == "MMLU" and r["Threshold model"] == thr:
                k = month(int(r["Release Date"][:4]), int(r["Release Date"][5:7]))
                best[k] = min(best.get(k, 1e9), float(r["USD per 1M Tokens"]))
        add(id, name, "US$ per million tokens", "amount", "month", "last", "it costs more", best.items(),
            "Epoch AI, LLM inference price trends", url, "CC BY 4.0",
            "A point only where a cheaper model appeared. The study has not been carried on since early 2025.")


# ---------------------------------------------------------------- output per hour where AI is used
def productivity():
    lines = {"IPUJN511210L000000000": ("mind.us.productivity_software", "software publishers"),
             "IPUKN52211_L000000000": ("mind.us.productivity_banks", "commercial banking"),
             "IPUMN54181_L000000000": ("mind.us.productivity_advertising", "advertising agencies")}
    url = "https://download.bls.gov/pub/time.series/ip/ip.data.1.AllData"
    pts = collections.defaultdict(dict)
    for row in csv.reader(io.StringIO(get("bls_ip_all.txt", url, CONTACT).decode()), delimiter="\t"):
        sid = row[0].strip()
        if sid in lines and row[3].strip() not in ("", "-"):
            pts[sid][int(row[1])] = float(row[3])
    for sid, (id, name) in lines.items():
        add(id, "Output per hour, US " + name, "2017 is 100", "amount", "year", "mean", "an hour makes more",
            pts[sid].items(), "US Bureau of Labor Statistics, " + sid, url, "public domain")


for f in (world_bank, oecd, eurostat, cpb, chips, sec, census, surveys, arxiv, wikipedia, billionaires, models, metr,
          price, productivity):
    part(f)
    print(f.__name__, len(SERIES), flush=True)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w") as fh:
    json.dump({"made": TODAY.isoformat(), "series": SERIES}, fh, separators=(",", ":"))
for s in SERIES:
    v = [p[1] for p in s["points"]]
    jumps = sum(1 for a, b in zip(v, v[1:]) if a > 0 and b > 0 and (b / a >= 10 or a / b >= 10))
    print("%-36s %4d %7s..%-8s last %-14g min %-10g max %-12g %s" % (
        s["id"], len(v), int(s["points"][0][0]), s["newest"], v[-1], min(v), max(v), "JUMPS %d" % jumps if jumps else ""))
print("MISSING", *MISSING, sep="\n  ")
