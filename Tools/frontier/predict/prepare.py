"""Builds data/engine-extra.json: the series the engine needs and series.json does not hold.
Reads only answers of public data services that are already on this disk. Run: python3 -I prepare.py

  states   output per person by each country's own accounts, joined into one line from 1900 (group own),
           share of young and old people, children per woman (group ages)
  zones    the same for the twenty lands of the app (group zone)
  prices   how the price of each of the 25 US industries moved against all prices (group price)
  made     how much of a technology was made, where a public record tells it (group made)
  rich     share of the richest 1% in the countries with a long yearly record (group rich)
  months   unemployment and share prices by month (group month)
"""
import csv, json, math, os, re, statistics as st
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
RAW = HERE + 'gather-series/raw/'        # the downloaded pages and tables. They are not in the project, so this program cannot run there; it shows how data/engine-extra.json was made
NEW = HERE + 'gather-engine/raw/'
REPO = os.environ.get('REPO', HERE + '../../..').rstrip('/') + '/'
OW = 'https://ourworldindata.org/grapher/'
READ = '2026-12-21'
OUT = []


def table(path):
    with open(path, encoding='utf-8') as f:
        r = list(csv.reader(f))
    return r[0], r[1:]


def owid(slug, col=None):
    h, b = table(RAW + 'owid/' + slug + '.csv')
    c = h.index('code') if 'code' in h else 1
    y = h.index('year')
    k = h.index(col) if col else len(h) - 1
    out = {}
    for r in b:
        if r[k] != '':
            out.setdefault(r[c] or r[0], {})[int(r[y])] = float(r[k])
    return out


def bank(code):
    d = json.load(open(RAW + 'wb/' + code + '.json'))
    out = {}
    for r in d[1]:
        if r['value'] is not None:
            out.setdefault(r['countryiso3code'] or r['country']['id'], {})[int(r['date'])] = float(r['value'])
    if 'XKX' in out:
        out['OWID_KOS'] = out['XKX']
    return out


def add(id, group, name, unit, pts, source, url, date, notes, digits=6):
    p = [[y, float(f'{v:.{digits}g}')] for y, v in sorted(pts.items()) if v is not None]
    if p:
        OUT.append(dict(id=id, group=group, name=name, unit=unit, points=p, source=source, url=url, date=date, notes=notes))


# ------------------------------------------------------------------ countries
series = json.load(open(HERE + 'data/series.json'))['series']
S = {s['id']: dict((a, b) for a, b in s['points']) for s in series}
STATES = [s['id'][:3] for s in series if s['group'] == 'state' and s['id'].endswith('.output')]
NAMES = {s['id'][:3]: s['name'].split(':')[0] for s in series if s['group'] == 'state' and s['id'].endswith('.output')}
MAD = owid('gdp-per-capita-maddison-project-database')
POP = owid('population')
POPUN = {}
h, b = table(RAW + 'owid/population-with-un-projections.csv')
for r in b:
    v = r[3] or r[4]
    if v:
        POPUN.setdefault(r[1] or r[0], {})[int(r[2])] = float(v)
WPOP = bank('SP.POP.TOTL')
WG = bank('NY.GDP.PCAP.KD.ZG')
WP = bank('NY.GDP.PCAP.PP.KD')
WINV = bank('NE.GDI.TOTL.ZS')
WEXP = bank('NE.EXP.GNFS.ZS')
TFR = owid('children-born-per-woman')
AGE = {}
h, b = table(RAW + 'owid/population-by-age-group.csv')
for r in b:
    if '' not in r[3:8]:
        AGE.setdefault(r[1] or r[0], {})[int(r[2])] = [float(x) for x in r[3:8]]   # 65+, 25-64, 15-24, 5-14, 0-4
LL = owid('mean-years-of-schooling-long-run')
UNDP = owid('years-of-schooling')
PRADOS = owid('years-of-schooling-prados-de-la-escosura', 'years_of_schooling')
CEPII = owid('merchandise-exports-gdp-cepii')
SOVIET = 'RUS UKR BLR MDA EST LVA LTU GEO ARM AZE KAZ UZB TKM KGZ TJK'.split()
YUGO = 'SRB HRV SVN BIH MKD MNE OWID_KOS'.split()
UNION = {'SUN': ('OWID_USS', SOVIET), 'YUG': ('OWID_YGS', YUGO), 'CSK': ('OWID_CZS', ['CZE', 'SVK'])}
PARENT = {**{k: 'OWID_USS' for k in SOVIET}, **{k: 'OWID_YGS' for k in YUGO}, 'CZE': 'OWID_CZS', 'SVK': 'OWID_CZS'}
FIRST = 1900
RATIO = st.median(WP[k][2022] / MAD[k][2022] for k in STATES if k in WP and 2022 in WP[k] and k in MAD and 2022 in MAD[k])
# Taiwan is not in the World Bank's tables: growth of its whole output after 2022 from its own statistics office
# (DGBAS news release of 27 November 2026, table 1-1, https://eng.stat.gov.tw/News.aspx?n=2317&sys=10854), less the growth of its people
for y, g in ((2023, 1.08), (2024, 5.29), (2025, 8.94)):
    a, b = (POP['TWN'].get(q) or POPUN['TWN'][q] for q in (y, y - 1))
    if y > 2023:
        a, b = POPUN['TWN'][y], POPUN['TWN'][y - 1] if y - 1 > 2023 else POPUN['TWN'].get(y - 1, POP['TWN'][y - 1])
    WG.setdefault('TWN', {})[y] = 100 * ((1 + g / 100) * b / a - 1)
LATE = {'HUN': 1965, 'JPN': 1970}        # up to this year the bank's growth is not believable (see README-series.md)
DROP = {'HUN': 1964}


def own_line(k):
    """Output per person of one country: its own accounts, older years joined on by growth alone."""
    lv = dict(WP.get(k, {}))
    g = WG.get(k, {})
    m = MAD.get(k, {})
    pa = MAD.get(PARENT.get(k), {})
    if not lv:
        if m:
            y0 = max(m)
            lv = {y0: m[y0] * RATIO}
        else:
            return {}

    def grow(y):
        """log growth from y-1 to y: the bank first, then Maddison, then the union the country belonged to"""
        if y in g and y > LATE.get(k, 0):
            return math.log(1 + g[y] / 100) if g[y] > -99 else None
        if y in m and y - 1 in m:
            return math.log(m[y] / m[y - 1])
        if y in pa and y - 1 in pa:
            return math.log(pa[y] / pa[y - 1])
        return None
    out = dict(lv)
    y = min(lv)
    while y > FIRST:
        q = grow(y)
        if q is None:
            break
        out[y - 1] = out[y] / math.exp(q)
        y -= 1
    y = max(lv)
    while y < 2025:
        q = grow(y + 1)
        if q is None:
            break
        out[y + 1] = out[y] * math.exp(q)
        y += 1
    return {y: v for y, v in out.items() if y <= 2025}


def people(k):
    p = {y: v for y, v in POP.get(k, {}).items() if 1950 <= y <= 2023}
    for y in (2024, 2025):
        if y - 1 not in p:
            continue
        if y in WPOP.get(k, {}):
            p[y] = p[y - 1] * WPOP[k][y] / WPOP[k][y - 1]
        elif y in POPUN.get(k, {}):
            p[y] = p[y - 1] * POPUN[k][y] / POPUN[k][y - 1]
    return p


def together(members, anchor=2015, start=1950):
    """Output per person of many countries. Level in the anchor year from all that have a figure;
    the path from the members that have a figure in both years, so nobody's late start makes a leap."""
    O = {k: own_line(k) for k in members}
    P = {k: people(k) for k in members}
    have = [k for k in members if anchor in O[k] and anchor in P[k]]
    out = {anchor: sum(O[k][anchor] * P[k][anchor] for k in have) / sum(P[k][anchor] for k in have)}

    def step(y):
        c = [k for k in members if y in O[k] and y - 1 in O[k] and y in P[k] and y - 1 in P[k]]
        if not c:
            return None
        a = sum(O[k][y] * P[k][y] for k in c) / sum(P[k][y] for k in c)
        b = sum(O[k][y - 1] * P[k][y - 1] for k in c) / sum(P[k][y - 1] for k in c)
        return a / b
    for y in range(anchor + 1, 2026):
        q = step(y)
        if q is None:
            break
        out[y] = out[y - 1] * q
    for y in range(anchor, start, -1):
        q = step(y)
        if q is None:
            break
        out[y - 1] = out[y] / q
    return out, O, P


def ages(members):
    w, yg, od = {}, {}, {}
    parts = {}
    for y in range(1950, 2024):
        c = [k for k in members if y in AGE.get(k, {})]
        if not c:
            continue
        t = [sum(AGE[k][y][j] for k in c) for j in range(5)]
        n = sum(t)
        parts[y] = [x / n for x in t]
        od[y], w[y], yg[y] = 100 * t[0] / n, 100 * (t[1] + t[2]) / n, 100 * (t[3] + t[4]) / n
    return w, yg, od, parts


def fertility(members, P):
    out = {}
    for y in range(1950, 2024):
        c = [k for k in members if y in TFR.get(k, {}) and y in P[k]]
        if c:
            out[y] = sum(TFR[k][y] * P[k][y] for k in c) / sum(P[k][y] for k in c)
    return out


def school_of(k):
    base = LL if k in LL and 1950 in LL[k] else PRADOS
    if k not in base:
        return {}
    s = {y: v for y, v in base[k].items() if FIRST - 5 <= y <= 2010}
    if 2010 in s and 2010 in UNDP.get(k, {}):
        for y in (2015, 2020, 2025):
            if y in UNDP[k]:
                s[y] = s[2010] + UNDP[k][y] - UNDP[k][2010]
    return s


SRC = 'World Bank (output per person by own accounts, 2021 international dollars) from 1960; older years carried back with the growth in the Maddison Project Database 2023'
long_line = {}
for k in STATES:
    if k in UNION:
        code, mem = UNION[k]
        line, _, _ = together(mem, start=1990)
        y = min(line)
        m = MAD[code]
        while y > FIRST and y in m and y - 1 in m:
            line[y - 1] = line[y] * m[y - 1] / m[y]
            y -= 1
        note = 'The parts of the old state added up from 1990; before that the state itself.'
    else:
        line = own_line(k)
        note = 'Older years follow the growth in the other source, so there is no leap at the join.'
    long_line[k] = line
    add(f'{k}.own', 'own', f'{NAMES[k]}: output per person', '2021 international dollars', line, SRC,
        'https://data.worldbank.org/indicator/NY.GDP.PCAP.PP.KD', '2026-12-16', note + ' Prices are compared as of 2021, so the level (not the growth) knows a later year.')
# years before 1950 of school and exports, for the states with a long line
for k in STATES:
    lead = {'SUN': 'RUS', 'YUG': 'SRB', 'CSK': 'CZE'}.get(k, k)
    old = {y: v for y, v in LL.get(lead, {}).items() if 1890 <= y < 1950}
    now = S.get(f'{k}.school', {})
    if old and 1950 in now and 1950 in LL.get(lead, {}):
        sh = now[1950] - LL[lead][1950]
        add(f'{k}.school.old', 'own', f'{NAMES[k]}: years of school before 1950', 'years per person', {y: max(0.01, v + sh) for y, v in old.items()},
            'Lee and Lee 2016, read at Our World in Data', OW + 'mean-years-of-schooling-long-run', '2024', 'One point every five years.')
    old = {y: v for y, v in CEPII.get(k, {}).items() if 1895 <= y < 1950 and 0.5 <= v <= 130}
    if old:
        add(f'{k}.exports.old', 'own', f'{NAMES[k]}: exports before 1950', '% of output, goods only', old,
            'CEPII, read at Our World in Data', OW + 'merchandise-exports-gdp-cepii', '2024', 'Goods only.')
    mem = UNION[k][1] if k in UNION else [k]
    P = {m: people(m) for m in mem}
    w, yg, od, parts = ages(mem)
    a = 'UN World Population Prospects 2024, read at Our World in Data'
    add(f'{k}.young', 'ages', f'{NAMES[k]}: share under 15', '% of people', yg, a, OW + 'population-by-age-group', '2024-07', '')
    add(f'{k}.old', 'ages', f'{NAMES[k]}: share over 64', '% of people', od, a, OW + 'population-by-age-group', '2024-07', '')
    for j, nm in enumerate(('a65', 'a25', 'a15', 'a5', 'a0')):
        add(f'{k}.{nm}', 'ages', f'{NAMES[k]}: share of one age group', 'part of all people', {y: v[j] for y, v in parts.items()}, a, OW + 'population-by-age-group', '2024-07',
            'a65 is 65 and over, a25 is 25 to 64, a15 is 15 to 24, a5 is 5 to 14, a0 is 0 to 4.', 5)
    add(f'{k}.births', 'ages', f'{NAMES[k]}: children per woman', 'children', fertility(mem, P), 'Human Fertility Database and UN 2024, read at Our World in Data', OW + 'children-born-per-woman', '2024-07', '', 4)

# ------------------------------------------------------------------ zones
Z = json.load(open(REPO + 'Tools/frontier/zone-members.json'))
zones_src = open(REPO + 'Tools/frontier/zones.py').read()
ZN = dict(re.findall(r'\("(\w+)", "([^"]+)", "', zones_src))
ISO = {c['iso2Code']: c['id'] for c in json.load(open(RAW + 'wb/countries.json'))[1]}
ISO.update({'TW': 'TWN', 'KS': 'OWID_KOS', 'AI': 'AIA', 'BQ': 'BES', 'GG': 'GGY', 'JE': 'JEY', 'MS': 'MSR'})
for z, two in Z.items():
    mem = [ISO.get(x, x) for x in two]
    line, O, P = together(mem)
    allp = {y: sum(P[k].get(y, 0) for k in mem) for y in range(1950, 2026)}
    covered = sum(P[k][2015] for k in mem if 2015 in O[k] and 2015 in P[k]) / allp[2015]
    n = f'Members: {" ".join(two)}. Countries without an output figure count as the average of the others; {100*covered:.1f}% of the people live in countries that have one.'
    add(f'{z}.z.output', 'zone', f'{ZN[z]}: output per person', '2021 international dollars', line, SRC, 'https://data.worldbank.org/indicator/NY.GDP.PCAP.PP.KD', '2026-12-16', n)
    add(f'{z}.z.people', 'zone', f'{ZN[z]}: people', 'million', {y: v / 1e6 for y, v in allp.items()}, 'UN World Population Prospects 2024 to 2023, then World Bank growth (the UN for Taiwan)', OW + 'population', '2024-07', n)
    w, yg, od, parts = ages(mem)
    a = 'UN World Population Prospects 2024, read at Our World in Data'
    add(f'{z}.z.working', 'zone', f'{ZN[z]}: share aged 15 to 64', '% of people', w, a, OW + 'population-by-age-group', '2024-07', '')
    add(f'{z}.z.young', 'zone', f'{ZN[z]}: share under 15', '% of people', yg, a, OW + 'population-by-age-group', '2024-07', '')
    add(f'{z}.z.old', 'zone', f'{ZN[z]}: share over 64', '% of people', od, a, OW + 'population-by-age-group', '2024-07', '')
    for j, nm in enumerate(('a65', 'a25', 'a15', 'a5', 'a0')):
        add(f'{z}.z.{nm}', 'zone', f'{ZN[z]}: share of one age group', 'part of all people', {y: v[j] for y, v in parts.items()}, a, OW + 'population-by-age-group', '2024-07', 'See the states.', 5)
    add(f'{z}.z.births', 'zone', f'{ZN[z]}: children per woman', 'children', fertility(mem, P), 'Human Fertility Database and UN 2024, read at Our World in Data', OW + 'children-born-per-woman', '2024-07', '', 4)
    for nm, D, lo, hi, state in (('invest', WINV, 1, 60, 'invest'), ('exports', WEXP, 0.5, 200, 'exports')):
        if len(mem) == 1 and f'{mem[0]}.{state}' in S:
            pts = S[f'{mem[0]}.{state}']
        else:
            pts = {}
            for y in range(1960, 2026):
                Y = {k: O[k][y] * P[k][y] for k in mem if y in O[k] and y in P[k]}
                c = [k for k in Y if lo <= D.get(k, {}).get(y, -1) <= hi]
                if Y and sum(Y[k] for k in c) >= 0.5 * sum(Y.values()):
                    pts[y] = sum(D[k][y] * Y[k] for k in c) / sum(Y[k] for k in c)
        add(f'{z}.z.{nm}', 'zone', f'{ZN[z]}: ' + ('share invested' if nm == 'invest' else 'exports share'), '% of output', pts, 'World Bank, members weighted by output', 'https://data.worldbank.org/indicator/' + ('NE.GDI.TOTL.ZS' if nm == 'invest' else 'NE.EXP.GNFS.ZS'), '2026-12-16', 'Only years in which members with at least half of the output have a figure.', 5)
    if len(mem) == 1 and f'{mem[0]}.school' in S:
        sc = S[f'{mem[0]}.school']
    else:
        sc = {}
        for y in range(1950, 2026, 5):
            c = [k for k in mem if y in school_of(k) and y in P[k]]
            if c and sum(P[k][y] for k in c) >= 0.5 * allp[y]:
                sc[y] = sum(school_of(k)[y] * P[k][y] for k in c) / sum(P[k][y] for k in c)
    add(f'{z}.z.school', 'zone', f'{ZN[z]}: years of school', 'years per person', sc, 'Lee and Lee 2016 to 2010, then the change the UNDP reports; read at Our World in Data', OW + 'mean-years-of-schooling-long-run', '2026-12-07', 'Members weighted by people.', 4)

# ------------------------------------------------------------------ prices of the 25 industries
def bea(name):
    r = list(csv.reader(open(NEW + name)))
    i = [j for j, x in enumerate(r) if x and x[0] == 'Line'][0]
    yrs = [int(x) for x in r[i][2:]]
    out = {}
    for x in r[i + 1:]:
        if len(x) > 2 and x[0].strip().isdigit():
            out[x[1].strip()] = {y: float(v) for y, v in zip(yrs, x[2:]) if v not in ('', '...', '.')}
    return out


V1, Q1 = bea('bea_gdp-industry-1947-1997.csv'), bea('bea_gdp-industry-quantity-index-1947-1997.csv')
V2, Q2 = bea('bea_gdp-industry-1997-2023.csv'), bea('bea_gdp-industry-quantity-index-1997-2023.csv')
L = {
 'agriculture': (['Agriculture, forestry, fishing, and hunting'], None),
 'oil_gas': (['Oil and gas extraction', 'Support activities for mining', 'Petroleum and coal products'], None),
 'mining_metals': (['Mining, except oil and gas', 'Primary metals'], None),
 'utilities': (['Utilities'], None), 'construction': (['Construction'], None),
 'manufacturing': (['Wood products', 'Nonmetallic mineral products', 'Fabricated metal products', 'Machinery', 'Electrical equipment, appliances, and components',
                    'Motor vehicles, bodies and trailers, and parts', 'Other transportation equipment', 'Furniture and related products', 'Miscellaneous manufacturing',
                    'Food and beverage and tobacco products', 'Textile mills and textile product mills', 'Apparel and leather and allied products', 'Paper products',
                    'Printing and related support activities', 'Chemical products', 'Plastics and rubber products'], None),
 'transport': (['Transportation and warehousing'], None), 'trade': (['Wholesale trade', 'Retail trade'], None),
 'banking': (['Federal Reserve banks, credit intermediation, and related activities'], 'Finance and insurance'),
 'finance': (['Securities, commodity contracts, and investments', 'Funds, trusts, and other financial vehicles'], 'Finance and insurance'),
 'insurance': (['Insurance carriers and related activities'], 'Finance and insurance'),
 'real_estate': (['Real estate and rental and leasing'], None), 'health': (['Health care and social assistance'], None),
 'legal': (['Legal services'], 'Professional, scientific, and technical services'),
 'professional': (['Miscellaneous professional, scientific, and technical services', 'Management of companies and enterprises', 'Administrative and support services'], 'Professional, scientific, and technical services'),
 'education': (['Educational services'], None), 'entertainment': (['Arts, entertainment, and recreation'], None), 'hospitality': (['Accommodation and food services'], None),
 'other_services': (['Other services, except government', 'Waste management and remediation services'], 'Other services, except government'),
 'hardware': (['Computer and electronic products'], None),
 'software': (['Computer systems design and related services', 'Publishing industries, except internet (includes software)'], 'Professional, scientific, and technical services'),
 'internet': (['Data processing, internet publishing, and other information services'], 'Information'),
 'media_telecom': (['Motion picture and sound recording industries', 'Broadcasting and telecommunications'], 'Information')}


def price_step(lines, parent, y):
    """log change of the price of some lines together from y-1 to y (each weighted by its share in both years)"""
    V, Q = (V1, Q1) if y <= 1997 else (V2, Q2)

    def one(n):
        v, q = V.get(n, {}), Q.get(n, {})
        if all(t in v and t in q and v[t] > 0 and q[t] > 0 for t in (y - 1, y)):
            return (v[y - 1], v[y], math.log(v[y] / v[y - 1]) - math.log(q[y] / q[y - 1]))
    got = [one(n) for n in lines]
    if any(g is None for g in got):
        got = [one(parent)] if parent else [g for g in got if g]
    got = [g for g in got if g]
    if not got:
        return None
    a, b2 = sum(g[0] for g in got), sum(g[1] for g in got)
    return sum(0.5 * (g[0] / a + g[1] / b2) * g[2] for g in got)


def all_step(y):
    return price_step(['Gross domestic product'], None, y)


def gov_step(y):
    """government is not in the table: it is what is left of the whole after all private work"""
    V, Q = (V1, Q1) if y <= 1997 else (V2, Q2)
    G, P_ = 'Gross domestic product', 'Private industries'
    w = 1 - 0.5 * (V[P_][y - 1] / V[G][y - 1] + V[P_][y] / V[G][y])
    qg = (math.log(Q[G][y] / Q[G][y - 1]) - (1 - w) * math.log(Q[P_][y] / Q[P_][y - 1])) / w
    vg = math.log((V[G][y] - V[P_][y]) / (V[G][y - 1] - V[P_][y - 1]))
    return vg - qg


ind = json.load(open(REPO + 'Assets/Resources/Data/economy/industries.json'))
for i in ind['industries']:
    k = i['id']
    pts, lv = {1947: 100.0}, 0.0
    for y in range(1948, 2024):
        s = gov_step(y) if k in ('federal', 'state_local') else price_step(L[k][0], L[k][1], y)
        if s is None:
            raise SystemExit(f'no price step {k} {y}')
        lv += s - all_step(y)
        pts[y] = 100 * math.exp(lv)
    add(f'ind.{k}.price', 'price', f'{i["name"]}: price against all prices', '1947 = 100', pts, 'US Bureau of Economic Analysis, value added by industry in dollars and in quantity, releases of 16 November 2021 (1947 to 1997) and 19 December 2024 (1997 to 2023); text copy at github.com/rcberg/macroeconomics',
        'https://github.com/rcberg/macroeconomics/tree/main/data/raw', '2024-12-19',
        'Dollars divided by quantity, against the same for the whole economy. ' + ('Government is worked out as what is left of the whole; federal and state share one price.' if k in ('federal', 'state_local') else '') + (f' Before 1963 the price of the wider trade "{L[k][1]}" stands in.' if L.get(k, (0, None))[1] else ''))

# ------------------------------------------------------------------ how much was made
def pcdb(i):
    r = list(csv.reader(open(RAW + f'pcdb/c{i}.csv', encoding='latin-1')))
    out = {}
    for x in r[1:]:
        try:
            y, before = int(float(x[1])), float(x[3])
            if before > 0:
                out[y] = before
        except (ValueError, IndexError):
            pass
    return r[0], out


REC = {'tech_more.ethanol': 7, 'tech_more.wind_dk': 15, 'tech_more.transistor_price': 23, 'tech_more.disk_old': 24, 'tech_more.memory_old': 25, 'tech_more.cows': 26, 'tech_more.wheat_land': 28,
       'tech_more.corn_land': 29, 'tech_more.tv_old': 95, 'tech_more.gas_range': 96, 'tech_more.gasoline': 98, 'tech_more.pentaerythritol': 130, 'tech_more.polystyrene': 147, 'tech_more.pvc': 148,
       'tech_more.magnesium': 150, 'tech_more.electric_range': 152, 'tech_more.power_old': 154, 'tech_more.sugar': 155, 'tech_more.wind_old': 174, 'tech_more.geothermal': 176, 'tech_more.solar_heat': 181,
       'tech.memory': 25, 'tech.disk': 24, 'tech.nuclear': 161}
for t, i in REC.items():
    hd, d = pcdb(i)
    if len(d) >= 5:
        add('made.' + t, 'made', 'Made so far', hd[3], d, f'Performance Curve Database, record {i}', f'https://pcdb.santafe.edu/graph.php?curve={i}', '2010', 'All that was made before that year.')
h, b = table(RAW + 'owid/solar-pv-prices-vs-cumulative-capacity.csv')
add('made.tech.solar', 'made', 'Solar panels made so far', 'megawatts', {int(r[2]): float(r[4]) for r in b if r[4]}, 'Nemet (2009), Farmer and Lafond (2016) and IRENA, read at Our World in Data', OW + 'solar-pv-prices-vs-cumulative-capacity', '2026-10-23', '')
h, b = table(RAW + 'owid/battery-price-vs-cumulative-production.csv')
add('made.tech.battery', 'made', 'Batteries made so far', 'as the source', {int(r[2]): float(r[4]) for r in b if r[4]}, 'Way (2026), read at Our World in Data', OW + 'battery-price-vs-cumulative-production', '2025-11-19', '')
w = S['energy.wind']
tot, pts = w[1989] / 0.25, {}
for y in range(1989, 2026):
    tot += w[y]
    pts[y] = tot
add('made.tech.wind', 'made', 'Wind power made so far', 'terawatt-hours', pts, 'Energy Institute, read at Our World in Data', OW + 'global-primary-energy-by-source', '2026-06-30', 'Added up from 1989; what came before is taken as four times the year 1989.')

# ------------------------------------------------------------------ the richest 1% in other countries
W = owid('wealth-share-richest')
NM = {'USA': 'United States', 'FRA': 'France', 'GBR': 'Britain', 'NLD': 'Netherlands', 'SWE': 'Sweden', 'DEU': 'Germany', 'CAN': 'Canada', 'ITA': 'Italy'}
picked = [k for k in W if len(k) == 3 and len(W[k]) >= 70]
for k in sorted(picked):
    d = {y: v for y, v in W[k].items() if y >= 1890}
    ys = sorted(d)
    while len(ys) > 1 and abs(d[ys[-1]] - d[ys[-2]]) < 0.011:
        d.pop(ys.pop())
    if k != 'USA':
        add(f'{k}.top1', 'rich', f'{NM[k]}: wealth of the top 1%', '% of all wealth', d, 'World Inequality Database, read at Our World in Data', OW + 'wealth-share-richest', '2026', 'Rule: every country with at least 70 yearly figures. Last years that only repeat the year before are left out.', 5)

add('world.usd', 'rich', 'World output in dollars of the day', 'billion US dollars', {y: v / 1e9 for y, v in bank('NY.GDP.MKTP.CD')['WLD'].items()}, 'World Bank', 'https://data.worldbank.org/indicator/NY.GDP.MKTP.CD', '2026-12-16', 'Used to turn the wealth of billionaires into a share.')

# ------------------------------------------------------------------ months
u = {}
for r in list(csv.reader(open(NEW + 'UNRATE.csv')))[1:]:
    if r[1] not in ('', '.'):
        u[round(int(r[0][:4]) + (int(r[0][5:7]) - 1) / 12, 3)] = float(r[1])
add('month.unemployment', 'month', 'US people without work', '% of the workforce', u, 'US Bureau of Labor Statistics, read at FRED', 'https://fred.stlouisfed.org/series/UNRATE', '2026-11', 'Month by month, today\'s version. October 2025 was never counted.')
v, pts, pr = 1.0, {}, {}
rows = [x for x in csv.DictReader(open(RAW + 'probe/e005d60e.out'))]
prev = None
for x in rows:
    y, m = int(x['Date'][:4]), int(x['Date'][5:7])
    p = float(x['Real Price'])
    if prev is not None:
        v *= (p + prev[1] / 12) / prev[0]
    dv = float(x['Real Dividend']) if x['Real Dividend'] else prev[1]
    pts[round(y + (m - 1) / 12, 3)] = v
    prev = (p, dv)
add('month.shares', 'month', 'US shares with dividends, after inflation', '1871 = 1', pts, 'Robert Shiller, monthly averages, copy at github.com/datasets/s-and-p-500', 'https://github.com/datasets/s-and-p-500', '2026-12', 'Averages of a month, so the lowest day of a crash is not seen. The dividend of the last months is held flat because it is not published yet.')

json.dump({'made': READ, 'note': 'Extra series for the engine. Built by prepare.py from public answers already on disk.', 'series': OUT}, open(HERE + 'data/engine-extra.json', 'w'), ensure_ascii=False, separators=(',', ':'))
if __name__ == '__main__':
    import collections
    print(collections.Counter(s['group'] for s in OUT), os.path.getsize(HERE + 'data/engine-extra.json'))
    print('rich countries', picked, 'level ratio', round(RATIO, 3))
