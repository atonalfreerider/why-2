#!/usr/bin/env python3
"""What professionals said beforehand (DATA.md, "voices"): fetch, parse, write data/voices.json.

Needs Python 3 and, for the World Bank's table that exists only as PDF, the program pdftotext (poppler)."""
import json, os, re, subprocess, time, zipfile
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.expanduser('~/.cache/why2-frontier-build/keep/predict/year/raw')
MADE = '2026-12-22'

SPF = 'https://www.philadelphiafed.org/-/media/frbp/assets/surveys-and-data/survey-of-professional-forecasters/data-files/files/'
WEO_OLD = 'https://www.imf.org/external/pubs/ft/weo/data/WEOhistorical.xlsx'
SDMX = 'https://api.imf.org/external/sdmx/2.1/data/{}/.NGDP_RPCH+PCPIPCH.A?startPeriod=2025&endPeriod=2028'
FED = 'https://www.federalreserve.gov/monetarypolicy/fomcprojtabl{}.htm'
CMO = 'https://thedocs.worldbank.org/en/doc/2ac43f46629cf90c2ea5b8929a343593-0050012026/related/CMO-October-2026-Forecasts.pdf'
EIA = 'https://www.eia.gov/outlooks/steo/archives/dec{:02d}_base.xlsx'

# variable of the survey -> (line, how a year is compared, unit of a level)
SPF_VARS = {
    'rgdp': ('mind.us.output', 'growth', 'real output'),
    'unemp': ('mind.us.unemployment', 'level', 'percent of the labour force'),
    'cpi': ('mind.us.prices', 'rate', 'consumer prices'),
    'tbill': ('mind.us.rate_3m', 'level', 'percent a year'),
    'tbond': ('mind.us.rate_10y', 'level', 'percent a year'),
    'housing': ('mind.us.new_homes', 'level', 'million homes started, yearly rate'),     # the line is in thousands
    'indprod': ('matter.us.industry', 'growth', 'industrial production'),
    'cprof': ('mind.us.profits', 'growth', 'nominal corporate profits after tax'),
}
FED_DAYS = ['20151216', '20161214', '20171213', '20181219', '20191211', '20201216', '20211215', '20221214',
            '20231213', '20241218', '20251210', '20261209']
EIA_YEARS = range(13, 27)

FILES = {}
for v in SPF_VARS:
    for s in ('mean', 'median'):
        FILES[f'voices_spf_{s}_{v}.xlsx'] = SPF + f'{s}_{v}_level.xlsx'
FILES['voices_weo_old.xlsx'] = WEO_OLD
FILES['voices_weo_2025oct.xml'] = SDMX.format('WEO_2025_OCT_VINTAGE')
FILES['voices_weo_now.xml'] = SDMX.format('WEO')
for d in FED_DAYS:
    FILES[f'voices_fed_{d}.htm'] = FED.format(d)
FILES['voices_cmo.pdf'] = CMO
for y in EIA_YEARS:
    FILES[f'voices_steo_{y}.xlsx'] = EIA.format(y)

LOST = []


def fetch(name):
    path = os.path.join(RAW, name)
    if os.path.exists(path) and time.time() - os.path.getmtime(path) < 2 * 86400:
        return
    try:
        subprocess.run(['curl', '-sS', '-f', '-L', '--compressed', '-m', '55', '-o', path + '.part', FILES[name]],
                       check=True)
        os.replace(path + '.part', path)
    except subprocess.CalledProcessError:
        LOST.append(name)


def raw(name):
    return os.path.join(RAW, name)


NS = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
RID = '{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id'


def xlsx(path):
    """{sheet name: [ {column letter: text} ]}"""
    z = zipfile.ZipFile(path)
    shared = []
    if 'xl/sharedStrings.xml' in z.namelist():
        shared = [''.join(t.text or '' for t in si.iter(NS + 't'))
                  for si in ET.fromstring(z.read('xl/sharedStrings.xml'))]
    rels = {r.get('Id'): r.get('Target') for r in ET.fromstring(z.read('xl/_rels/workbook.xml.rels'))}
    out = {}
    for s in ET.fromstring(z.read('xl/workbook.xml')).iter(NS + 'sheet'):
        target = rels[s.get(RID)].lstrip('/')
        if not target.startswith('xl/'):
            target = 'xl/' + target
        rows = []
        for row in ET.fromstring(z.read(target)).iter(NS + 'row'):
            d = {}
            for c in row.findall(NS + 'c'):
                v = c.find(NS + 'v')
                col = re.match('[A-Z]+', c.get('r')).group()
                if c.get('t') == 'inlineStr':
                    d[col] = ''.join(x.text or '' for x in c.iter(NS + 't'))
                elif v is not None:
                    d[col] = shared[int(v.text)] if c.get('t') == 's' else v.text
            rows.append(d)
        out[s.get('name')] = rows
    return out


def num(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return None


VOICES = []


def add(who, about, span, said, unit, source, url, licence, note):
    said = sorted([round(a, 4), round(b, 4), round(c, 4)] for a, b, c in said if c is not None)
    if said:
        VOICES.append({'who': who, 'about': about, 'span': span, 'said': said, 'unit': unit, 'source': source,
                       'url': url, 'licence': licence, 'note': note})


def growth(new, old, power=1):
    return None if new is None or not old or new / old <= 0 else 100 * ((new / old) ** power - 1)


def spf():
    licence = ('Federal Reserve Bank of Philadelphia, published for free use; cite the Bank '
               '(the site carries "All rights reserved" and no open licence was found)')
    for var, (about, how, thing) in SPF_VARS.items():
        for stat in ('mean', 'median'):
            name = f'voices_spf_{stat}_{var}.xlsx'
            if name in LOST:
                continue
            rows = next(iter(xlsx(raw(name)).values()))
            col = {v.upper(): k for k, v in rows[0].items()}
            u = var.upper()
            year, quarter = [], []
            for r in rows[1:]:
                y, q = num(r.get('YEAR')  or r.get(col['YEAR'])), num(r.get(col['QUARTER']))
                if y is None:
                    continue
                # the survey is out in the middle month of the quarter
                made = y + (3 * (q - 1) + 1) / 12

                def val(key):
                    return num(r.get(col.get(u + str(key), '')))

                A = [val(k) for k in 'ABCD']
                if how == 'growth':
                    year += [(made, y + i, growth(A[i], A[i - 1])) for i in (1, 2, 3)]
                elif how == 'level':
                    year += [(made, y + i, A[i]) for i in range(4)]
                else:
                    year += [(made, y + i, A[i]) for i in range(3)]
                for h in (1, 2, 3, 4):          # quarters ahead; column 2 is the quarter of the survey
                    at = y + (q - 1 + h) / 4
                    if how == 'growth':
                        quarter.append((made, at, growth(val(h + 2), val(h + 1), 4)))
                    else:
                        quarter.append((made, at, val(h + 2)))
            who = f'Survey of Professional Forecasters, {stat}'
            url = SPF + f'{stat}_{var}_level.xlsx'
            source = 'Federal Reserve Bank of Philadelphia, Survey of Professional Forecasters'
            extra = ''
            if var == 'cprof':
                extra = (' Profits without the adjustments for stocks and depreciation (IVA, CCAdj) until 2005, '
                         'with them from the first survey of 2006.')
            if var == 'rgdp':
                extra = ' Real GNP before 1992.'
            if how == 'growth':
                add(who, about, 'year', year, f'percent growth of {thing}', source, url, licence,
                    'Growth of the yearly average over the yearly average before, from the forecast levels of the '
                    'same survey (B/A, C/B, D/C). The year of the survey itself is not given.' + extra)
                add(who + ', by quarter', about, 'quarter', quarter, f'percent a year, growth of {thing}', source, url,
                    licence, 'Growth over the quarter before at a yearly rate, one to four quarters ahead.' + extra)
            elif how == 'rate':
                add(who, about, 'q4', year, 'percent', source, url, licence,
                    'Consumer price index, fourth quarter on the fourth quarter before (CPIA, B, C); '
                    'not the change of yearly averages.')
                add(who + ', by quarter', about, 'quarter', quarter, 'percent a year', source, url, licence,
                    'Change of the consumer price index over the quarter before at a yearly rate.')
            else:
                add(who, about, 'year', year, thing, source, url, licence,
                    'Average of the year, for the year of the survey (part of it already known) and the years after.')
                add(who + ', by quarter', about, 'quarter', quarter, thing, source, url, licence,
                    'Average of the quarter, one to four quarters ahead.')


def weo():
    licence = ('IMF Data terms (imf.org/en/about/copyright-and-terms): reuse and passing on allowed with the IMF named '
               'as source; commercial reuse needs permission')
    said = {}

    def put(line, code, made, year, v):
        if v is not None:
            said.setdefault((line, code), []).append((made, year, v))

    lines = {'ngdp_rpch': 'mind.output.', 'pcpi_pch': 'mind.prices.'}
    if 'voices_weo_old.xlsx' not in LOST:
        book = xlsx(raw('voices_weo_old.xlsx'))
        for tab, line in lines.items():
            rows = book[tab]
            head = rows[0]
            col = {v: k for k, v in head.items()}
            vintages = [(int(m[1]), col[h]) for h in col for m in [re.match(r'F(\d{4})' + tab, h)] if m]
            for r in rows[1:]:
                code = r.get(col['ISOAlpha_3Code'], '').strip()
                if not code:
                    code = {'World': 'WLD', 'Euro area': 'EMU', 'Euro Area': 'EMU'}.get(r.get(col['country'], '').strip(), '')
                y = num(r.get(col['year']))
                if not code or y is None:
                    continue
                for v, c in vintages:
                    if y - v in (0, 1):
                        put(line, code, v + 9 / 12, y, num(r.get(c)))
    ind = {'NGDP_RPCH': 'mind.output.', 'PCPIPCH': 'mind.prices.'}
    for name, v in (('voices_weo_2025oct.xml', 2025), ('voices_weo_now.xml', 2026)):
        if name in LOST:
            continue
        root = ET.parse(raw(name)).getroot()
        if name == 'voices_weo_now.xml':
            pub = next(e.get('PUBLICATION_DATE') for e in root.iter() if e.get('PUBLICATION_DATE'))
            assert pub.startswith('2026-10'), 'the newest IMF outlook is no longer October 2026: ' + pub
        for s in root.iter():
            if not s.tag.endswith('Series'):
                continue
            code = {'G001': 'WLD', 'G163': 'EMU'}.get(s.get('COUNTRY'), s.get('COUNTRY'))
            if len(code) != 3 or (code.startswith('G') and code[1:].isdigit()):
                continue
            for o in s:
                y = int(o.get('TIME_PERIOD'))
                if y - v in (0, 1):
                    put(ind[s.get('INDICATOR')], code, v + 9 / 12, y, num(o.get('OBS_VALUE')))
    for (line, code), rows in sorted(said.items()):
        what = 'Growth of real GDP' if line == 'mind.output.' else 'Change of consumer prices'
        add('IMF World Economic Outlook, autumn', line + code, 'year', rows, 'percent',
            'IMF, World Economic Outlook: historical forecasts (to autumn 2022), October 2025 and October 2026',
            WEO_OLD, licence,
            'October 2025 and 2026 come from ' + SDMX.format('WEO_2025_OCT_VINTAGE') + ' and ' + SDMX.format('WEO') + '. ' +
            what + ', yearly average over the yearly average before, forecast for the same year and the next. '
            'Autumn 2023 and 2024 are missing: not in the old file and no open address found. Some countries count '
            'fiscal years.')


def fed():
    rows_wanted = {'Change in real GDP': ('mind.us.output', 'q4', 'percent, fourth quarter on fourth quarter'),
                   'Unemployment rate': ('mind.us.unemployment', 'q4', 'percent, mean of the fourth quarter'),
                   'PCE inflation': ('mind.us.prices.pce', 'q4', 'percent, fourth quarter on fourth quarter'),
                   'Core PCE inflation': ('mind.us.prices.pcecore', 'q4', 'percent, fourth quarter on fourth quarter'),
                   'Federal funds rate': ('mind.us.fed_rate', 'end', 'percent at the end of the year')}
    said = {k: [] for k in rows_wanted}
    for d in FED_DAYS:
        if f'voices_fed_{d}.htm' in LOST:
            continue
        with open(raw(f'voices_fed_{d}.htm'), encoding='utf-8', errors='replace') as f:
            table = re.findall(r'<table.*?</table>', f.read(), re.S)[0]
        made = int(d[:4]) + 11 / 12
        years = None
        for tr in re.findall(r'<tr.*?</tr>', table, re.S):
            cells = [re.sub(r'<[^>]*>|&nbsp;|\s+', ' ', c).strip()
                     for c in re.findall(r'<t[hd].*?</t[hd]>', tr, re.S)]
            if years is None:
                ys = []
                for c in cells[1 if cells and not cells[0].isdigit() else 0:]:
                    if not re.fullmatch(r'20\d\d', c):
                        break
                    ys.append(int(c))
                if ys:
                    years = ys
                continue
            key = re.sub(r'\s+\d$', '', cells[0]) if cells else ''
            if key in rows_wanted:
                assert years[0] == int(d[:4]), (d, years)
                said[key] += [(made, y, num(v)) for y, v in zip(years, cells[1:])]
    for key, (about, span, unit) in rows_wanted.items():
        add("Federal Reserve policy makers (FOMC), December, median", about, span, said[key], unit,
            'Board of Governors of the Federal Reserve System, Summary of Economic Projections', FED.format(FED_DAYS[-1]),
            'public domain (work of the US government)',
            'Median of the participants at the December meeting. PCE prices are not the consumer price index: '
            'score them against their own line or not at all.' if 'PCE' in key else
            'Median of the participants at the December meeting.')


def worldbank():
    if 'voices_cmo.pdf' in LOST:
        return
    text = subprocess.run(['pdftotext', '-layout', raw('voices_cmo.pdf'), '-'], check=True, capture_output=True,
                          text=True).stdout
    lines = [('matter.price.oil', r'Crude oil, Brent(?: \d)?', 'dollars a barrel', 'Brent; the line of the Pink Sheet is the mean of Brent, Dubai and WTI.'),
             ('matter.price.gas.us', r'Natural gas, United States', 'dollars a million Btu', ''),
             ('matter.price.gas.europe', r'Natural gas, Europe', 'dollars a million Btu', ''),
             ('matter.price.coal', r'Coal, Australia', 'dollars a tonne', ''),
             ('matter.price.copper', r'Copper', 'dollars a tonne', ''),
             ('matter.price.aluminium', r'Aluminum', 'dollars a tonne', ''),
             ('matter.price.iron', r'Iron ore', 'dollars a dry tonne unit', ''),
             ('matter.price.gold', r'Gold', 'dollars a troy ounce', ''),
             ('matter.price.silver', r'Silver', 'dollars a troy ounce', ''),
             ('matter.price.fertiliser', r'Fertilizers', '2010 is 100', ''),
             ('life.price.wheat', r'Wheat, United States, HRW', 'dollars a tonne', ''),
             ('life.price.maize', r'Maize', 'dollars a tonne', ''),
             ('life.price.rice', r'Rice, Thailand, 5%', 'dollars a tonne', ''),
             ('life.price.soybeans', r'Soybeans', 'dollars a tonne', ''),
             ('life.price.beef', r'Beef', 'dollars a kilogram', ''),
             ('life.price.coffee', r'Coffee, Arabica', 'dollars a kilogram', ''),
             ('life.price.cocoa', r'Cocoa', 'dollars a kilogram', '')]
    n = r'([\d,]*\d(?:\.\d+)?)'
    for about, label, unit, note in lines:
        # columns: unit, 2024, 2025, 2026f, 2027f, 2028f
        m = re.search(r'^\s*' + label + r'(?:\s+\$/\w+)?\s+' + r'\s+'.join([n] * 5) + r'(?=\s)', text, re.M)
        if not m:
            LOST.append('World Bank row ' + label)
            continue
        v = [float(x.replace(',', '')) for x in m.groups()]
        add('World Bank, Commodity Markets Outlook, October', about, 'year',
            [(2026 + 9 / 12, y, v[i]) for y, i in ((2026, 2), (2027, 3), (2028, 4))], unit,
            'World Bank, Commodity Markets Outlook, October 2026, table 1', CMO, 'CC BY 3.0 IGO (World Bank)',
            ('Average of the year in money of the day. ' + note).strip())


def steo():
    codes = [('BREPUUS', 'matter.price.oil', 'Brent', 'level', 'dollars a barrel'),
             ('WTIPUUS', 'matter.price.oil', 'WTI', 'level', 'dollars a barrel'),
             ('NGHHUUS', 'matter.price.gas.us', 'Henry Hub', 'level', 'dollars a million Btu'),
             ('GDPQXUS', 'mind.us.output', '', 'growth', 'percent growth of real output'),
             ('XRUNR', 'mind.us.unemployment', '', 'level', 'percent of the labour force'),
             ('CICPIUS', 'mind.us.prices', '', 'growth', 'percent change of consumer prices'),
             ('HSTCXUS', 'mind.us.new_homes', '', 'level', 'million homes started, yearly rate'),
             ('ZOTOIUS', 'matter.us.industry', '', 'growth', 'percent growth of industrial production')]
    said = {c[0]: [] for c in codes}
    for y2 in EIA_YEARS:
        name = f'voices_steo_{y2}.xlsx'
        if name in LOST:
            continue
        book = xlsx(raw(name))
        year = 2000 + y2
        found = {}
        for tab in ('2tab', '9atab'):
            rows = book[tab]
            starts = next({int(float(v)): c for c, v in r.items() if re.fullmatch(r'20\d\d(\.0)?', v.strip())}
                          for r in rows[:8] if sum(bool(re.fullmatch(r'20\d\d(\.0)?', v.strip())) for v in r.values()) >= 4)

            def index(c):
                i = 0
                for ch in c:
                    i = i * 26 + ord(ch) - 64
                return i

            def letters(i):
                s = ''
                while i:
                    i, k = divmod(i - 1, 26)
                    s = chr(65 + k) + s
                return s

            for r in rows:
                code = r.get('A', '').strip().upper()
                if code in said and code not in found:
                    means = {}
                    for yy, c in starts.items():
                        months = [num(r.get(letters(index(c) + k))) for k in range(12)]
                        if None not in months:
                            means[yy] = sum(months) / 12
                    found[code] = means
        for code, about, mark, how, unit in codes:
            m = found.get(code, {})
            for target in (year, year + 1):
                v = m.get(target) if how == 'level' else growth(m.get(target), m.get(target - 1))
                if v is not None:
                    said[code].append((year + 11 / 12, target, v))
    for code, about, mark, how, unit in codes:
        add('US Energy Information Administration, Short-Term Energy Outlook, December' + (', ' + mark if mark else ''),
            about, 'year', said[code], unit, 'EIA, Short-Term Energy Outlook, December editions, code ' + code,
            EIA.format(EIA_YEARS[-1]), 'public domain (work of the US government)',
            ('Yearly average over the yearly average before, from the monthly path of one edition. '
             if how == 'growth' else 'Mean of the monthly path of one edition. ')
            + ('2026 itself is left out: a month is missing in EIA\'s table. ' if code == 'CICPIUS' else '')
            + 'The year of the edition is mostly already known. By EIA\'s own note the US economic forecasts are based on the S&P Global '
              'model of the US economy.' * (about.startswith('mind') or about.startswith('matter.us'))
            )


def main():
    os.makedirs(RAW, exist_ok=True)
    os.makedirs(os.path.join(HERE, 'data'), exist_ok=True)
    with ThreadPoolExecutor(8) as pool:
        list(pool.map(fetch, FILES))
    for part in (spf, weo, fed, worldbank, steo):
        part()
    with open(os.path.join(HERE, 'data', 'voices.json'), 'w') as f:
        json.dump({'made': MADE, 'voices': VOICES}, f, separators=(',', ':'))
    print(len(VOICES), 'voices,', sum(len(v['said']) for v in VOICES), 'sayings')
    print('lost:', LOST or 'nothing')


if __name__ == '__main__':
    main()
