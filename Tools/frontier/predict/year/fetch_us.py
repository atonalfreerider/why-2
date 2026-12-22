"""The near year, "mind, US and markets": fetches the lines and writes data/us.json (see DATA.md).

Python 3 standard library only. Raw files are kept outside the repository and fetched anew after two days.
"""
import csv, io, json, re, struct, time, urllib.error, urllib.request, zipfile
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

HERE = Path(__file__).resolve().parent
RAW = Path.home() / '.cache/why2-frontier-build/keep/predict/year/raw'
MADE = '2026-12-22'
FRED = 'https://fred.stlouisfed.org/graph/fredgraph.csv?id='


def raw(name, url):
    """The raw file, from the cache if it is less than two days old."""
    p = RAW / ('us_' + name)
    if p.exists() and time.time() - p.stat().st_mtime < 2 * 86400:
        return p.read_bytes()
    for attempt in (1, 2, 3):
        try:
            # FRED hangs on a browser name; census.gov refuses the library's own.
            head = {} if url.startswith(FRED) else {'User-Agent': 'Mozilla/5.0'}
            with urllib.request.urlopen(urllib.request.Request(url, headers=head), timeout=40) as r:
                data = r.read()
            if b'<title>Request Rejected</title>' in data[:200]:     # census.gov's guard against bursts; not kept
                raise OSError('request rejected: ' + url)
            break
        except urllib.error.HTTPError as e:
            if e.code == 404 or attempt == 3:
                raise
        except OSError:
            if attempt == 3:
                raise
        time.sleep(2)
    RAW.mkdir(parents=True, exist_ok=True)
    tmp = p.with_suffix(p.suffix + '.part')
    tmp.write_bytes(data)
    tmp.replace(p)
    return data


def t(year, month=1):
    return round(year + (month - 1) / 12, 4)


def fred(sid):
    """{(year, month): value} of a FRED series; gaps stay gaps."""
    rows = list(csv.reader(io.StringIO(raw(sid + '.csv', FRED + sid).decode())))[1:]
    return {(int(d[:4]), int(d[5:7])): float(v) for d, v in rows if v not in ('', '.')}


# ---- xlsx (a zip of XML) -------------------------------------------------------------------------------
NS = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'


def xlsx_rows(data):
    z = zipfile.ZipFile(io.BytesIO(data))
    shared = []
    if 'xl/sharedStrings.xml' in z.namelist():
        shared = [''.join(x.text or '' for x in si.iter(NS + 't'))
                  for si in ET.fromstring(z.read('xl/sharedStrings.xml'))]
    for row in ET.fromstring(z.read('xl/worksheets/sheet1.xml')).iter(NS + 'row'):
        out = {}
        for c in row.findall(NS + 'c'):
            v, kind = c.find(NS + 'v'), c.get('t')
            col = re.match('[A-Z]+', c.get('r')).group()
            if kind == 'inlineStr':
                out[col] = ''.join(x.text or '' for x in c.iter(NS + 't'))
            elif v is not None:
                out[col] = shared[int(v.text)] if kind == 's' else v.text
        yield out


# ---- xls (BIFF8 in an OLE2 file), only the numbers of one sheet: Shiller's table is still in this form ----
def xls_numbers(b, sheet):
    size = 1 << struct.unpack_from('<H', b, 30)[0]
    sec = lambda i: b[(i + 1) * size:(i + 2) * size]
    words = lambda i: struct.unpack('<%dI' % (size // 4), sec(i))
    nfat, dirstart = struct.unpack_from('<II', b, 44)
    difat, nxt = list(struct.unpack_from('<109I', b, 76)), struct.unpack_from('<I', b, 68)[0]
    while nxt < 0xFFFFFFF0:
        e = words(nxt)
        difat += e[:-1]
        nxt = e[-1]
    fat = [x for i in difat[:nfat] for x in words(i)]

    def chain(s):
        out = []
        while s < 0xFFFFFFF0:
            out.append(sec(s))
            s = fat[s]
        return b''.join(out)

    d, book = chain(dirstart), None
    for o in range(0, len(d), 128):
        name = d[o:o + max(struct.unpack_from('<H', d, o + 64)[0] - 2, 0)].decode('utf-16le', 'ignore')
        if name in ('Workbook', 'Book'):
            start, length = struct.unpack_from('<II', d, o + 116)
            book = chain(start)[:length]

    def records(o):
        while o + 4 <= len(book):
            kind, n = struct.unpack_from('<HH', book, o)
            yield kind, book[o + 4:o + 4 + n]
            if kind == 0x0A:
                return
            o += 4 + n

    def rk(v):
        if v & 2:
            x = float((v >> 2) - ((1 << 30) if v & 0x80000000 else 0))
        else:
            x = struct.unpack('<d', struct.pack('<Q', (v & 0xFFFFFFFC) << 32))[0]
        return x / 100 if v & 1 else x

    start = None
    for kind, r in records(0):
        if kind == 0x85 and r[8:8 + r[6] * (2 if r[7] & 1 else 1)].decode('utf-16le' if r[7] & 1 else 'latin1') == sheet:
            start = struct.unpack_from('<I', r)[0]
    cells = {}
    for kind, r in records(start):
        if kind in (0x203, 0x27E, 0xBD, 0x06):
            row, col = struct.unpack_from('<HH', r)
            if kind == 0x203:
                cells[row, col] = struct.unpack_from('<d', r, 6)[0]
            elif kind == 0x27E:
                cells[row, col] = rk(struct.unpack_from('<I', r, 6)[0])
            elif kind == 0xBD:
                for i in range((len(r) - 6) // 6):
                    cells[row, col + i] = rk(struct.unpack_from('<I', r, 6 + i * 6)[0])
            elif r[12:14] != b'\xff\xff':       # a formula whose result is a number
                cells[row, col] = struct.unpack_from('<d', r, 6)[0]
    return cells


# ---- the lines -----------------------------------------------------------------------------------------
series = []
missing = []


def line(id, name, unit, kind, freq, sum_, up, values, source, url, note='', licence='public domain'):
    """values: {(year, month): number}."""
    keys = sorted(values)
    y, m = keys[-1]
    newest = {'year': str(y), 'quarter': f'{y}-Q{(m - 1) // 3 + 1}', 'month': f'{y}-{m:02d}'}[freq]
    pts = [[float(a) if freq == 'year' else t(a, b), round(values[a, b], 4)] for a, b in keys]
    series.append({'id': 'mind.us.' + id, 'tier': 'mind', 'name': name, 'unit': unit, 'kind': kind, 'freq': freq,
                   'sum': sum_, 'up': up, 'points': pts, 'newest': newest, 'source': source, 'url': url,
                   'licence': licence, 'note': note})


BEA = 'US Bureau of Economic Analysis'
BLS = 'US Bureau of Labor Statistics'
CEN = 'US Census Bureau'
FED = 'US Federal Reserve Board'
Q, M, A = 'quarter', 'month', 'year'
SAAR = 'Season adjusted annual rate.'

# id, FRED id, name, unit, kind, freq, sum, up, office, note
FRED_LINES = [
    ('output', 'GDPC1', 'Real output, US', 'billions of chained 2017 dollars', 'amount', Q, 'mean', 'more is made', BEA, SAAR),
    ('output_per_person', 'A939RX0Q048SBEA', 'Real output per person, US', 'chained 2017 dollars', 'amount', Q, 'mean', 'more per head', BEA, SAAR),
    ('productivity', 'OPHNFB', 'Work per hour, US', '2017 is 100', 'amount', Q, 'mean', 'an hour yields more', BLS, 'Nonfarm business. Season adjusted.'),
    ('hours', 'HOANBS', 'Hours worked, US', '2017 is 100', 'amount', Q, 'mean', 'more hours worked', BLS, 'Nonfarm business. Season adjusted.'),
    ('jobs', 'PAYEMS', 'Jobs, US', 'thousands of jobs', 'amount', M, 'mean', 'more people employed', BLS, 'Nonfarm payrolls, season adjusted.'),
    ('jobs_information', 'USINFO', 'Jobs in information, US', 'thousands of jobs', 'amount', M, 'mean', 'more information jobs', BLS, 'Season adjusted.'),
    ('jobs_computer_design', 'CES6054150001', 'Jobs in computer systems design, US', 'thousands of jobs', 'amount', M, 'mean', 'more computing jobs', BLS, 'Season adjusted. The office series starts in 1990.'),
    ('jobs_professional', 'USPBS', 'Jobs in professional and business services, US', 'thousands of jobs', 'amount', M, 'mean', 'more office jobs', BLS, 'Season adjusted.'),
    ('jobs_health', 'CES6562000101', 'Jobs in health care, US', 'thousands of jobs', 'amount', M, 'mean', 'more care jobs', BLS, 'Health care without social assistance, season adjusted. Starts in 1990.'),
    ('jobs_building', 'USCONS', 'Jobs in building, US', 'thousands of jobs', 'amount', M, 'mean', 'more building jobs', BLS, 'Season adjusted.'),
    ('jobs_factories', 'MANEMP', 'Jobs in factories, US', 'thousands of jobs', 'amount', M, 'mean', 'more factory jobs', BLS, 'Season adjusted.'),
    ('jobs_government', 'USGOVT', 'Jobs in government, US', 'thousands of jobs', 'amount', M, 'mean', 'more public jobs', BLS, 'Season adjusted.'),
    ('jobs_temporary', 'TEMPHELPS', 'Temporary help jobs, US', 'thousands of jobs', 'amount', M, 'mean', 'more temporary jobs', BLS, 'Season adjusted.'),
    ('unemployment', 'UNRATE', 'Unemployment, US', 'percent of the labour force', 'rate', M, 'mean', 'more without work', BLS, 'Season adjusted.'),
    ('employed_share', 'EMRATIO', 'Share of people at work, US', 'percent of people 16 and over', 'share', M, 'mean', 'more are working', BLS, 'Season adjusted.'),
    ('openings', 'JTSJOL', 'Job openings, US', 'thousands', 'amount', M, 'mean', 'more jobs open', BLS, 'JOLTS, season adjusted. The survey starts in December 2000.'),
    ('pay_real', 'COMPRNFB', 'Pay per hour after prices, US', '2017 is 100', 'amount', Q, 'mean', 'an hour buys more', BLS, 'Real hourly compensation, nonfarm business, benefits included.'),
    ('prices', 'CPIAUCSL', 'Consumer prices, US', '1982-84 is 100', 'amount', M, 'mean', 'things cost more', BLS, 'All urban consumers, season adjusted.'),
    ('prices_core', 'CPILFESL', 'Consumer prices without food and energy, US', '1982-84 is 100', 'amount', M, 'mean', 'things cost more', BLS, 'Season adjusted.'),
    ('fed_rate', 'FEDFUNDS', "The Fed's rate", 'percent a year', 'rate', M, 'mean', 'money costs more', FED, 'Effective federal funds rate.'),
    ('rate_10y', 'GS10', 'Ten-year interest, US', 'percent a year', 'rate', M, 'mean', 'long loans dearer', FED, 'Treasury constant maturity.'),
    ('rate_3m', 'TB3MS', 'Three-month interest, US', 'percent a year', 'rate', M, 'mean', 'short loans dearer', FED, 'Treasury bill, secondary market, discount basis.'),
    ('house_prices', 'USSTHPI', 'House prices, US', '1980 Q1 is 100', 'amount', Q, 'mean', 'homes cost more', 'US Federal Housing Finance Agency', 'All-transactions index, not season adjusted, not after prices.'),
    ('new_homes', 'HOUST', 'New homes started, US', 'thousands, annual rate', 'amount', M, 'mean', 'more homes started', CEN, SAAR),
    ('retail', 'RSAFS', 'Retail and food service sales, US', 'millions of dollars a month', 'amount', M, 'sum', 'more is bought', CEN, 'Season adjusted, not after prices. The series starts in 1992.'),
    ('online_share', 'ECOMPCTSA', 'Share of retail bought online, US', 'percent of retail sales', 'share', Q, 'mean', 'more bought online', CEN, 'E-commerce, season adjusted. Starts in late 1999.'),
    ('firm_applications', 'BABATOTALSAUS', 'New firms applied for, US', 'applications a month', 'amount', M, 'sum', 'more firms begun', CEN, 'Business Formation Statistics, season adjusted. Starts mid 2004.'),
    ('firm_applications_employer', 'BAHBATOTALSAUS', 'Applications for likely employers, US', 'applications a month', 'amount', M, 'sum', 'more employers begun', CEN, 'High-propensity applications, season adjusted. Starts mid 2004.'),
    ('profits', 'CP', 'Corporate profits after tax, US', 'billions of dollars, annual rate', 'amount', Q, 'mean', 'firms earn more', BEA, 'Without inventory and capital consumption adjustments. ' + SAAR),
    ('wealth_households', 'TNWBSHNO', 'Wealth of households, US', 'millions of dollars', 'amount', Q, 'last', 'households own more', FED, 'Net worth of households and nonprofit bodies, not after prices (Z.1). Yearly only before 1952.'),
    ('wealth_top1', 'WFRBST01134', 'Share of wealth of the richest 1%, US', 'percent of net worth', 'share', Q, 'last', 'the top owns more', FED, 'Distributional Financial Accounts, from 1989.'),
    ('wealth_bottom50', 'WFRBSB50215', 'Share of wealth of the lower half, US', 'percent of net worth', 'share', Q, 'last', 'the lower half gains', FED, 'Distributional Financial Accounts, from 1989.'),
    ('income_median', 'MEHOINUSA672N', 'Median household income, US', 'dollars of the newest year', 'amount', A, 'last', 'the middle earns more', CEN, 'After prices. Starts in 1984. Breaks of the survey in 2013 and 2017 are not smoothed.'),
    ('research', 'Y694RC1Q027SBEA', 'Research and development spending, US', 'billions of dollars, annual rate', 'amount', Q, 'mean', 'more spent on research', BEA, 'Research and development as counted in output, not after prices.'),
    ('invest_software', 'B985RC1Q027SBEA', 'Investment in software, US', 'billions of dollars, annual rate', 'amount', Q, 'mean', 'more spent on software', BEA, 'Private fixed investment, not after prices.'),
    ('invest_computers', 'B935RC1Q027SBEA', 'Investment in computers, US', 'billions of dollars, annual rate', 'amount', Q, 'mean', 'more spent on computers', BEA, 'Computers and peripheral equipment, private fixed investment, not after prices.'),
    ('building_factories', 'PRMFGCONS', 'Building of factories, US', 'millions of dollars, annual rate', 'amount', M, 'mean', 'more factories built', CEN, 'Private manufacturing construction put in place, season adjusted, not after prices.'),
    ('money_m2', 'M2SL', 'Money M2, US', 'billions of dollars', 'amount', M, 'mean', 'more money about', FED, 'Season adjusted.'),
    ('debt', 'GFDEGDQ188S', 'Federal debt to output, US', 'percent of a year of output', 'amount', Q, 'last', 'the state owes more', 'US Office of Management and Budget and Federal Reserve Bank of St. Louis', 'Can exceed 100, so an amount and not a share.'),
    ('dollar', 'TWEXBGSMTH', 'Dollar against other money', 'January 2006 is 100', 'amount', M, 'mean', 'the dollar is stronger', FED, 'Nominal broad dollar index. The current index starts in 2006 (under 25 years); older indexes are not joined.'),
    ('exports', 'EXPGSC1', 'Real exports, US', 'billions of chained 2017 dollars', 'amount', Q, 'mean', 'more is sold abroad', BEA, SAAR),
    ('imports', 'IMPGSC1', 'Real imports, US', 'billions of chained 2017 dollars', 'amount', Q, 'mean', 'more is bought abroad', BEA, SAAR),
    ('patents', 'PATENTUSALLTOTAL', 'Patents granted to US inventors', 'patents a year', 'amount', A, 'sum', 'more patents granted', 'US Patent and Trademark Office', 'Patents of all types originating in the US. FRED holds 1992 to 2020 only; no newer open file of the office was found.'),
]


def from_fred():
    def one(row):
        try:
            return row, fred(row[1])
        except Exception as e:
            return row, e
    with ThreadPoolExecutor(8) as pool:
        for (id, sid, name, unit, kind, freq, sm, up, office, note), v in pool.map(one, FRED_LINES):
            if isinstance(v, Exception):
                missing.append(f'{id} ({sid}): {v}')
                continue
            line(id, name, unit, kind, freq, sm, up, v, f'{office} through FRED, {sid}',
                 'https://fred.stlouisfed.org/series/' + sid, note)


def computed():
    """Two lines the offices publish as parts: the gap of the interest rates and the share of work in income."""
    long, short = fred('GS10'), fred('TB3MS')
    line('rate_gap', 'Gap between ten-year and three-month interest, US', 'points', 'plain', M, 'mean',
         'long above short', {k: long[k] - short[k] for k in long.keys() & short.keys()},
         f'{FED} through FRED, GS10 minus TB3MS', 'https://fred.stlouisfed.org/series/GS10',
         'Computed: ten-year yield minus the three-month bill (discount basis), month by month.')
    pay, income = fred('COE'), fred('GDI')
    line('work_share', 'Share of work in income, US', 'percent of gross domestic income', 'share', Q, 'mean',
         'more goes to work', {k: 100 * pay[k] / income[k] for k in pay.keys() & income.keys()},
         f'{BEA} through FRED, COE divided by GDI', 'https://fred.stlouisfed.org/series/COE',
         'Computed: compensation of employees over gross domestic income.')


def data_centres():
    url = 'https://www.census.gov/construction/c30/xlsx/privsatime.xlsx'
    col, out = None, {}
    for r in xlsx_rows(raw('privsatime.xlsx', url)):
        if col is None:
            col = next((c for c, v in r.items() if v.strip() == 'Data center'), None)
            continue
        m = re.match(r'([A-Z][a-z]{2})-(\d\d)', r.get('A', ''))
        if m and r.get(col):
            month = time.strptime(m[1], '%b').tm_mon
            year = 2000 + int(m[2]) if int(m[2]) < 60 else 1900 + int(m[2])
            out[year, month] = float(r[col])
    line('building_data_centres', 'Building of data centres, US', 'millions of dollars, annual rate', 'amount', M,
         'mean', 'more data centres built', out, f'{CEN}, Value of Construction Put in Place', url,
         'Private, season adjusted, the shell and fittings, not the computers inside. The office line starts in 2014.')


def census_years(data):
    """(year, row) of a Census historical table, newest first; the first row of a year is the newest method."""
    for r in data:
        m = re.match(r'((?:19|20)\d\d)\b', r.get('A', ''))
        if m:
            yield int(m[1]), r


def income_fifths():
    url = 'https://www2.census.gov/programs-surveys/cps/tables/time-series/historical-income-households/h02ar.xlsx'
    out = {}
    for y, r in census_years(xlsx_rows(raw('h02ar.xlsx', url))):
        out.setdefault((y, 1), sum(float(r[c]) for c in 'DEF'))
    line('income_middle_fifths', 'Share of income of the three middle fifths, US', 'percent of household income',
         'share', A, 'last', 'the middle gets more', out, f'{CEN}, Table H-2', url,
         'Second, third and fourth fifth of households added. Money income before tax. Where a year has two methods, the newer.')


def poverty():
    url = 'https://www2.census.gov/programs-surveys/cps/tables/time-series/historical-poverty-people/hstpov2.xlsx'
    out, last = {}, 9999
    for y, r in census_years(xlsx_rows(raw('hstpov2.xlsx', url))):
        if y > last:            # the next group of people begins
            break
        last = y
        try:
            out.setdefault((y, 1), float(r['D']))
        except (KeyError, ValueError):
            pass                # not counted that year
    line('poverty', 'People below the poverty line, US', 'percent of people', 'share', A, 'last', 'more are poor', out,
         f'{CEN}, Table 2', url, 'Official measure, all people. Where a year has two methods, the newer.')


def nonemployers():
    base = 'https://www2.census.gov/programs-surveys/nonemployer-statistics/datasets'

    def one(y):
        stem = f'nonemp{y % 100:02d}us'
        for ext in (('txt', 'zip') if y <= 2015 else ('zip', 'txt')):     # plain text up to 2015
            try:
                data = raw(f'{stem}.{ext}', f'{base}/{y}/historical-datasets/{stem}.{ext}')
            except urllib.error.HTTPError:
                continue
            if ext == 'zip':
                z = zipfile.ZipFile(io.BytesIO(data))
                data = z.read(z.namelist()[0])
            for r in csv.DictReader(io.StringIO(data.decode('latin1'))):
                r = {k.upper(): v for k, v in r.items()}
                if (r['ST'] in ('00', '0') and r['NAICS'] == '00' and r.get('LFO', '-') == '-'
                        and r.get('RCPTOT_SIZE', '001') == '001'):
                    return y, float(r['ESTAB'])
        return y, None

    with ThreadPoolExecutor(2) as pool:
        got = dict(pool.map(one, range(1997, 2026)))
    line('one_person_firms', 'Businesses with no paid staff, US', 'businesses', 'amount', A, 'last',
         'more work alone', {(y, 1): v for y, v in got.items() if v}, f'{CEN}, Nonemployer Statistics', base + '/',
         'Nonemployer establishments: mostly one person, but not only. Counted from tax returns.')


def shares():
    page = raw('shillerdata.html', 'https://shillerdata.com/').decode('utf-8', 'ignore')
    url = 'https:' + re.search(r'//img1\.wsimg\.com/[^"\\ ]*?/ie_data\.xls[^"\\ ]*', page)[0]
    cells = xls_numbers(raw('ie_data.xls', url), 'Data')
    price, total = {}, {}
    for (row, col), v in cells.items():
        if col == 0 and 1870 < v < 2100 and (row, 1) in cells and (row, 9) in cells:
            k = (int(v), round((v - int(v)) * 100))
            price[k], total[k] = cells[row, 1], cells[row, 9]
    who = 'Robert Shiller, ie_data.xls (shillerdata.com)'
    lic = 'published openly by the author; no licence is stated, cite Robert Shiller'
    part = 'Monthly averages of daily closes; December 2026 is only the part of the month up to the file date.'
    line('share_prices', 'US share prices', 'index points', 'amount', M, 'mean', 'shares cost more', price, who,
         'https://shillerdata.com/', part, lic)
    line('share_total_real', 'US shares with dividends, after prices', 'index, the scale of the table', 'amount', M,
         'mean', 'holders grow richer', total, who, 'https://shillerdata.com/',
         'Real total return price. Dividends and consumer prices of the last months are estimates of the table. ' + part, lic)
    gain = {(y, m): 100 * (v / total[y - 1, m] - 1) for (y, m), v in total.items() if (y - 1, m) in total}
    line('share_gain', 'Gain of US shares over a year, with dividends, after prices', 'percent', 'plain', M, 'last',
         'a better year', gain, who + ', computed', 'https://shillerdata.com/',
         'Computed: the total return price against the same month a year before; December gives the calendar year. ' + part, lic)


def main():
    from_fred()
    for job in (computed, data_centres, income_fifths, poverty, nonemployers, shares):
        try:
            job()
        except Exception as e:
            missing.append(f'{job.__name__}: {e!r}')
    (HERE / 'data').mkdir(exist_ok=True)
    out = HERE / 'data/us.json'
    out.write_text(json.dumps({'made': MADE, 'series': series}, separators=(',', ':')) + '\n')
    for s in series:
        p = [v for _, v in s['points']]
        jump = max((max(a / b, b / a) for a, b in zip(p, p[1:]) if s['kind'] != 'plain' and a > 0 and b > 0), default=0)
        print(f"{s['id']:36} {len(p):5} {s['points'][0][0]:8.1f} {s['newest']:8} {p[-1]:14.4f}  jump {jump:.2f}")
    print(len(series), 'lines,', out.stat().st_size, 'bytes')
    print('missing:', missing or 'none')


if __name__ == '__main__':
    main()
