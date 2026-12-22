#!/usr/bin/env python3
"""The lines under "matter" (DATA.md): fetch, parse, write data/matter.json."""
import csv, gzip, io, json, os, re, subprocess, time, zipfile, datetime
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.expanduser('~/.cache/why2-frontier-build/keep/predict/year/raw')
MADE = '2026-12-22'

OWID = 'https://ourworldindata.org/grapher/{}.csv?v=1&csvType=full&useColumnShortNames=true'
FILES = {
    'matter_co2.txt': ('https://gml.noaa.gov/webdata/ccgg/trends/co2/co2_mm_mlo.txt', None),
    'matter_ch4.txt': ('https://gml.noaa.gov/webdata/ccgg/trends/ch4/ch4_mm_gl.txt', None),
    'matter_gistemp.csv': ('https://data.giss.nasa.gov/gistemp/tabledata_v4/GLB.Ts+dSST.csv', None),
    'matter_sea.csv': ('https://www.star.nesdis.noaa.gov/socd/lsa/SeaLevelRise/slr/slr_sla_gbl_free_all_66.csv', None),
    'matter_ice09.csv': ('https://noaadata.apps.nsidc.org/NOAA/G02135/north/monthly/data/N_09_extent_v4.0.csv', None),
    'matter_owid_energy.csv': (OWID.format('global-energy-substitution'), None),
    'matter_owid_elec.csv': (OWID.format('electricity-prod-source-stacked'), None),
    'matter_ember_month.csv': ('https://files.ember-energy.org/public-downloads/generation/outputs/release_generation_monthly_global.csv', None),
    'matter_eia_mer_7_2a.csv': ('https://www.eia.gov/totalenergy/data/browser/csv.php?tbl=T07.02A', None),
    'matter_pink_monthly.xlsx': ('https://thedocs.worldbank.org/en/doc/74e8be41ceb20fa0da750cda2f6b9e4e-0050012026/related/CMO-Historical-Data-Monthly.xlsx', None),
    'matter_indpro.csv': ('https://fred.stlouisfed.org/graph/fredgraph.csv?id=INDPRO', None),
    'matter_owid_solar.csv': (OWID.format('solar-pv-prices'), None),
    'matter_owid_battery.csv': (OWID.format('price-of-lithium-ion-battery-cells'), None),
    'matter_owid_lcoe.csv': (OWID.format('levelized-cost-of-energy'), None),
    'matter_owid_transistors.csv': (OWID.format('transistors-per-microprocessor'), None),
    'matter_top500_perf.html': ('https://www.top500.org/statistics/perfdevel/', 'Mozilla/5.0'),
    'matter_epoch_models.csv': ('https://epoch.ai/data/notable_ai_models.csv', None),
    'matter_epoch_hardware.csv': ('https://epoch.ai/data/ml_hardware.csv', None),
}


def fetch(name):
    url, agent = FILES[name]
    path = os.path.join(RAW, name)
    if os.path.exists(path) and time.time() - os.path.getmtime(path) < 2 * 86400:
        return
    cmd = ['curl', '-sS', '-f', '-L', '--compressed', '-m', '55', '-o', path + '.part', url]
    if agent:
        cmd += ['-A', agent]
    subprocess.run(cmd, check=True)
    os.replace(path + '.part', path)


def text(name):
    with open(os.path.join(RAW, name), 'rb') as f:
        b = f.read()
    if b[:2] == b'\x1f\x8b':
        b = gzip.decompress(b)
    return b.decode('utf-8-sig', 'replace')


def rows(name):
    return list(csv.DictReader(io.StringIO(text(name))))


def num(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return None


def t(y, m=1):
    return round(y + (m - 1) / 12, 4)


series, missing = [], []


def add(id, name, unit, kind, freq, how, up, points, source, url, licence, note=''):
    points = sorted([a, float('%.7g' % b)] for a, b in points if b is not None)
    if not points:
        missing.append(id)
        return
    y = points[-1][0]
    yy = int(y + 1e-6)
    m = int(round((y - yy) * 12)) + 1
    newest = str(yy) if freq == 'year' else '%d-%02d' % (yy, m)
    series.append(dict(id=id, tier='matter', name=name, unit=unit, kind=kind, freq=freq, sum=how, up=up,
                       points=points, newest=newest, source=source, url=url, licence=licence, note=note))


def url(name):
    return FILES[name][0]


def air():
    pts = []
    for line in text('matter_co2.txt').splitlines():
        p = line.split()
        if not p or p[0].startswith('#'):
            continue
        y, m, v, days, unc = int(p[0]), int(p[1]), float(p[3]), int(p[5]), float(p[7])
        if days < 0 and unc == 0:      # filled by NOAA, not measured
            continue
        pts.append((t(y, m), v))
    add('matter.air.co2', 'Carbon dioxide in the air, Mauna Loa', 'parts per million', 'amount', 'month', 'mean',
        'more CO2', pts, 'NOAA Global Monitoring Laboratory (Scripps before May 1974)', url('matter_co2.txt'),
        'free to use with credit (NOAA GML; Scripps)',
        'Not season adjusted. From December 2022 to July 2023 measured on Maunakea. Months NOAA marks as filled are left out; '
        'before 1974 the file cannot tell filled from measured months.')
    pts = []
    for line in text('matter_ch4.txt').splitlines():
        p = line.split()
        if p and not p[0].startswith('#'):
            pts.append((t(int(p[0]), int(p[1])), float(p[3])))
    add('matter.air.methane', 'Methane in the air, world', 'parts per billion', 'amount', 'month', 'mean',
        'more methane', pts, 'NOAA Global Monitoring Laboratory', url('matter_ch4.txt'),
        'free to use with credit (NOAA GML)', 'Not season adjusted. Newest months are preliminary.')


def earth():
    pts = []
    for line in text('matter_gistemp.csv').splitlines():
        p = line.split(',')
        if p[0].isdigit():
            pts += [(t(int(p[0]), m), num(p[m])) for m in range(1, 13)]
    add('matter.warmth', 'Warmth of the globe against 1951 to 1980', 'degrees Celsius', 'plain', 'month', 'mean',
        'warmer globe', pts, 'NASA GISS, GISTEMP v4, land and ocean', url('matter_gistemp.csv'), 'public domain (NASA)')

    by = {}
    for line in text('matter_sea.csv').splitlines():
        p = line.split(',')
        if not re.match(r'\d{4}\.', p[0]):
            continue
        d = float(p[0])
        y = int(d)
        m = min(int((d - y) * 12) + 1, 12)
        by.setdefault((y, m), []).extend(float(x) for x in p[1:] if x.strip())
    add('matter.sea', 'Sea level, world, from satellites', 'millimetres, zero is arbitrary', 'plain', 'month', 'mean',
        'higher sea', [(t(*k), sum(v) / len(v)) for k, v in by.items() if v],
        'NOAA Laboratory for Satellite Altimetry, 66S to 66N, yearly cycle removed', url('matter_sea.csv'),
        'free with the acknowledgment "Altimetry data are provided by NOAA Laboratory for Satellite Altimetry"',
        'Month is the mean of all ten-day values of all missions in it. The file ends early in 2025; no newer free file was used. '
        'The first and last months may be partial.')

    pts = []
    for line in text('matter_ice09.csv').splitlines()[1:]:
        p = [x.strip() for x in line.split(',')]
        if len(p) > 4 and num(p[4]) is not None and float(p[4]) > 0:
            pts.append((float(p[0]), float(p[4])))
    add('matter.ice.arctic', 'Arctic sea ice in September', 'million square kilometres', 'amount', 'year', 'mean',
        'more sea ice', pts, 'NSIDC Sea Ice Index, G02135 version 4', url('matter_ice09.csv'),
        'free to use with citation (NOAA@NSIDC)', 'Extent of September only.')


def world():
    src = ('Energy Institute Statistical Review of World Energy and V. Smil, through Our World in Data',
           url('matter_owid_energy.csv'), 'CC BY 4.0 (Our World in Data); source data free with attribution')
    w = [r for r in rows('matter_owid_energy.csv') if r['entity'] == 'World']
    kinds = [('coal', 'coal', 'coal_twh', 1800), ('oil', 'oil', 'oil_twh', 1870), ('gas', 'gas', 'gas_twh', 1890),
             ('nuclear', 'nuclear', 'nuclear_twh', 1965), ('water', 'water', 'hydro_twh', 1890),
             ('wind', 'wind', 'wind_twh', 1989), ('sun', 'sun', 'solar_twh', 1989),
             ('biofuel', 'biofuels', 'biofuels_twh', 1965)]
    note = ('Total energy supply as the source counts it now: nuclear as the heat of the reactor (about three times its '
            'electricity), water, wind and sun as electricity made. Not the older substitution count, despite the file name. '
            'One point every ten years before 1965. '
            'Wind and sun from 1989: before that the source leaves the US out.')
    for key, word, col, first in kinds:
        add('matter.energy.' + key, 'World energy from ' + word, 'terawatt-hours a year', 'amount', 'year', 'sum',
            'more used', [(float(r['year']), num(r[col])) for r in w if int(r['year']) >= first and num(r[col])],
            *src, note)
    cols = [k[2] for k in kinds] + ['other_renewables_twh']
    add('matter.energy.all', 'World energy, all sources but traditional biomass', 'terawatt-hours a year', 'amount',
        'year', 'sum', 'more used',
        [(float(r['year']), sum(num(r[c]) or 0 for c in cols)) for r in w if int(r['year']) >= 1965], *src,
        'Our sum of the source columns. Traditional biomass left out: the source assumes it constant after 2015.')

    w = [r for r in rows('matter_owid_elec.csv') if r['entity'] == 'World']
    gen = [c for c in w[0] if c.endswith('_twh')]
    src = ('Ember and Energy Institute through Our World in Data', url('matter_owid_elec.csv'),
           'CC BY 4.0')
    for key, word, col, first in [('all', 'in all', None, 1985), ('sun', 'from sun', 'solar', 1989),
                                  ('wind', 'from wind', 'wind', 1989), ('coal', 'from coal', 'coal', 1985),
                                  ('nuclear', 'from nuclear', 'nuclear', 1965)]:
        pts = []
        for r in w:
            if int(r['year']) < first:
                continue
            if col:
                c = [c for c in gen if c.startswith(col)][0]
                v = num(r[c])
            else:
                vs = [num(r[c]) for c in gen]
                v = None if None in vs else sum(vs)
            if v:
                pts.append((float(r['year']), v))
        add('matter.electricity.' + key, 'World electricity ' + word, 'terawatt-hours a year', 'amount', 'year', 'sum',
            'more made', pts, *src, 'Break in source: Ember from 2000, Energy Institute and others before.')

    e = rows('matter_ember_month.csv')
    for key, word, label in [('all', 'in all', 'Total generation'), ('sun', 'from sun', 'Solar'),
                             ('wind', 'from wind', 'Wind'), ('coal', 'from coal', 'Coal'),
                             ('nuclear', 'from nuclear', 'Nuclear')]:
        pts = [(t(int(r['Date'][:4]), int(r['Date'][5:7])), num(r['Generation (TWh)']))
               for r in e if r['Area'] == 'World' and r['Electricity source'] == label]
        add('matter.electricity.month.' + key, 'World electricity ' + word + ', by month', 'terawatt-hours', 'amount',
            'month', 'sum', 'more made', pts, 'Ember, monthly electricity data, global', url('matter_ember_month.csv'),
            'CC BY 4.0', 'Not season adjusted. Short line: the world figure starts in 2019. Newest months are estimates in part. Twelve months add to about '
            '2 to 3 percent less than the yearly line (2025: 31096 against 31772 TWh in all): do not join them.')


def us():
    e = rows('matter_eia_mer_7_2a.csv')
    for key, word, msn in [('all', 'in all', 'ELETPUS'), ('coal', 'from coal', 'CLETPUS'), ('gas', 'from gas', 'NGETPUS'),
                           ('nuclear', 'from nuclear', 'NUETPUS'), ('water', 'from water', 'HVETPUS'),
                           ('wind', 'from wind', 'WYETPUS'), ('sun', 'from sun, large plants', 'SOETPUS')]:
        pts = []
        for r in e:
            m = int(r['YYYYMM'][4:])
            v = num(r['Value'])
            if r['MSN'] == msn and m <= 12 and v is not None and v > 0:
                pts.append((t(int(r['YYYYMM'][:4]), m), v / 1000))
        add('matter.us.electricity.' + key, 'US electricity made ' + word, 'terawatt-hours', 'amount', 'month', 'sum',
            'more made', pts, 'US Energy Information Administration, Monthly Energy Review, table 7.2a, ' + msn,
            url('matter_eia_mer_7_2a.csv'), 'public domain',
            'Net generation, all sectors, not season adjusted. Small rooftop solar is not counted. Early wind and sun months of '
            'nought or less are left out, so those early years do not add up to a full year.')
    r = [x.split(',') for x in text('matter_indpro.csv').split()[1:]]
    add('matter.us.industry', 'US industrial production', '2017 is 100', 'amount', 'month', 'mean', 'more made',
        [(t(int(d[:4]), int(d[5:7])), num(v)) for d, v in r], 'Federal Reserve Board through FRED, INDPRO',
        url('matter_indpro.csv'), 'public domain', 'Season adjusted.')


def pink():
    z = zipfile.ZipFile(os.path.join(RAW, 'matter_pink_monthly.xlsx'))
    n = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
    rn = '{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id'
    ss = [''.join(x.text or '' for x in si.iter(n + 't'))
          for si in ET.fromstring(z.read('xl/sharedStrings.xml'))]
    rels = {r.get('Id'): r.get('Target') for r in ET.fromstring(z.read('xl/_rels/workbook.xml.rels'))}
    names = {s.get('name'): rels[s.get(rn)] for s in ET.fromstring(z.read('xl/workbook.xml')).iter(n + 'sheet')}

    def sheet(name):
        out = []
        for row in ET.fromstring(z.read('xl/' + names[name].lstrip('/').replace('xl/', ''))).iter(n + 'row'):
            d = {}
            for c in row.findall(n + 'c'):
                v = c.find(n + 'v')
                if v is not None:
                    d[re.match('[A-Z]+', c.get('r')).group()] = ss[int(v.text)] if c.get('t') == 's' else v.text
            out.append(d)
        return out

    for tab, key, word, head, unit in [
            ('Monthly Prices', 'oil', 'crude oil, mean of three', 'Crude oil, average', 'dollars a barrel'),
            ('Monthly Prices', 'gas.us', 'natural gas, US', 'Natural gas, US', 'dollars a million Btu'),
            ('Monthly Prices', 'gas.europe', 'natural gas, Europe', 'Natural gas, Europe', 'dollars a million Btu'),
            ('Monthly Prices', 'coal', 'coal, Australia', 'Coal, Australian', 'dollars a tonne'),
            ('Monthly Prices', 'copper', 'copper', 'Copper', 'dollars a tonne'),
            ('Monthly Prices', 'aluminium', 'aluminium', 'Aluminum', 'dollars a tonne'),
            ('Monthly Prices', 'iron', 'iron ore', 'Iron ore, cfr spot', 'dollars a dry tonne unit'),
            ('Monthly Prices', 'gold', 'gold', 'Gold', 'dollars a troy ounce'),
            ('Monthly Prices', 'silver', 'silver', 'Silver', 'dollars a troy ounce'),
            ('Monthly Indices', 'fertiliser', 'fertilisers', 'Fertilizers', '2010 is 100')]:
        R = sheet(tab)
        col = None
        for row in R[:12]:
            for c, v in row.items():
                if col is None and v.strip().rstrip('* ').strip() == head:
                    col = c
        pts = []
        for row in R:
            m = re.match(r'(\d{4})M(\d\d)$', row.get('A', ''))
            if m and col:
                pts.append((t(int(m[1]), int(m[2])), num(row.get(col))))
        add('matter.price.' + key, 'Price of ' + word, unit, 'amount', 'month', 'mean', 'dearer', pts,
            'World Bank, Commodity Price Data (Pink Sheet), "%s"' % head, url('matter_pink_monthly.xlsx'),
            'CC BY 4.0 (World Bank)', 'Money of the day, not adjusted for prices or season.' + {
            'iron': ' Break: yearly contract prices from Brazil before 2006, then spot prices (62% Fe to China from December 2008).',
            'gas.europe': ' Breaks in what is priced: June 2000, April 2010, April 2015 (Dutch TTF from then).',
            'coal': ' Breaks in grade or contract: 2015 and February 2022.',
            'aluminium': ' Cash price before 2005, settlement price from then.',
            'gold': ' London afternoon fixing until May 2025, average of daily rates from June 2025.'}.get(key, ''))


def tech():
    def world_col(name, col, first=0):
        return [(float(r['year']), num(r[col])) for r in rows(name)
                if r['entity'] == 'World' and int(r['year']) >= first]
    add('matter.tech.solar', 'Price of solar modules', '2025 dollars a watt', 'amount', 'year', 'mean', 'dearer modules',
        world_col('matter_owid_solar.csv', 'cost'), 'IRENA and others through Our World in Data',
        url('matter_owid_solar.csv'), 'CC BY 4.0', 'Newest full year published is 2025. Break in 2010: world estimates before, European market prices from then on.')
    add('matter.tech.battery', 'Price of lithium-ion battery cells', '2024 dollars a kilowatt-hour', 'amount', 'year',
        'mean', 'dearer cells', world_col('matter_owid_battery.csv', 'price'),
        'Ziegler and Trancik, BloombergNEF, Avicenne; R. Way through Our World in Data', url('matter_owid_battery.csv'),
        'CC BY 4.0 (as passed on by Our World in Data)', 'Newest year published is 2024.')
    add('matter.tech.wind', 'Cost of electricity from new wind on land', '2025 dollars a kilowatt-hour', 'amount',
        'year', 'mean', 'dearer wind', world_col('matter_owid_lcoe.csv', 'onshore_wind'),
        'IRENA through Our World in Data', url('matter_owid_lcoe.csv'), 'CC BY 4.0 (as passed on by Our World in Data)',
        'World mean of new plants, levelised.')
    add('matter.tech.transistors', 'Transistors on a microprocessor', 'transistors', 'amount', 'year', 'last',
        'more transistors', world_col('matter_owid_transistors.csv', 'transistors'),
        'K. Rupp and others through Our World in Data', url('matter_owid_transistors.csv'), 'CC BY 4.0',
        'The source stops in 2021.')

    f = r'new Date\((\d+),\s*(\d+),\s*1\),\s*([\d.]+),\s*"[^"]*",\s*([\d.]+),'
    top = re.findall(f, text('matter_top500_perf.html'))
    for key, word, i in [('fastest', 'Speed of the fastest computer', 3), ('sum', 'Speed of the 500 fastest computers together', 2)]:
        add('matter.tech.' + key, word, 'petaflop a second (Linpack)', 'amount', 'month', 'last', 'faster machines',
            [(t(int(x[0]), int(x[1]) + 1), float(x[i]) / 1e6) for x in top], 'TOP500.org, performance development',
            url('matter_top500_perf.html'), 'figures quoted with the source named; no open licence stated',
            'Two lists a year, June and November; no points between.')

    best, by = 0, {}
    for r in sorted(rows('matter_epoch_models.csv'), key=lambda r: r['Publication date']):
        v, d = num(r['Training compute (FLOP)']), r['Publication date']
        if v and len(d) >= 4:
            best = max(best, v)
            by[int(d[:4])] = best
    add('matter.tech.training', 'Compute of the largest AI training run so far', 'calculations (FLOP)', 'amount',
        'year', 'last', 'bigger runs', [(float(y), v) for y, v in by.items()], 'Epoch AI, Notable AI Models',
        url('matter_epoch_models.csv'), 'CC BY 4.0',
        'Running maximum of estimates made with hindsight. The newest models often have none yet. 2026 is up to December.')

    best, by, col = 0, {}, 'FP32 (single precision) performance (FLOP/s)'
    for r in sorted(rows('matter_epoch_hardware.csv'), key=lambda r: r['Release date']):
        v, p, d = num(r[col]), num(r['Release price (USD)']), r['Release date']
        if v and p and len(d) >= 4:
            best = max(best, v / p / 1e9)
            by[int(d[:4])] = best
    add('matter.tech.perdollar', 'Computing speed bought with a dollar, best chip in the list so far',
        'billion calculations a second per dollar (FP32)', 'amount', 'year', 'last', 'cheaper computing',
        [(float(y), v) for y, v in by.items()], 'Epoch AI, Machine Learning Hardware', url('matter_epoch_hardware.csv'),
        'CC BY 4.0', 'Our figure: FP32 speed over release price in money of the day, running maximum. Short line, few chips early. '
        'The list holds graphics cards for buyers too; since 2022 the best is such a card (AMD RX 7900 XTX), so the line is flat.')


def main():
    os.makedirs(RAW, exist_ok=True)

    def one(name):
        try:
            fetch(name)
        except Exception as e:
            print('not fetched', name, e)
    with ThreadPoolExecutor(8) as ex:
        list(ex.map(one, FILES))
    for part in (air, earth, world, us, pink, tech):
        try:
            part()
        except Exception as e:
            print('failed', part.__name__, repr(e))
            missing.append(part.__name__)
    os.makedirs(os.path.join(HERE, 'data'), exist_ok=True)
    with open(os.path.join(HERE, 'data', 'matter.json'), 'w') as f:
        json.dump({'made': MADE, 'series': series}, f, separators=(',', ':'))
    for s in series:
        p = s['points']
        r = [b[1] / a[1] for a, b in zip(p, p[1:]) if s['kind'] == 'amount' and a[1] > 0]
        print('%-32s %5d %8.2f %-8s first %-11.5g last %-11.5g max step x%-6.3g x%.3g' %
              (s['id'], len(p), p[0][0], s['newest'], p[0][1], p[-1][1], max(r, default=0), min(r, default=0)))
    print(len(series), 'lines; missing', missing)


main()
