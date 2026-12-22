"""Collects the numbers that only the laws need into data/laws-data.json. Reads files that were gathered and checked before; opens nothing on the web.
Run: python3 -I build_data.py     (the folder names below are the only places it reads)"""
import csv, json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
W = HERE + 'raw/'                          # tables downloaded for the laws. They are not in the project, so this program cannot run there; it shows how data/laws-data.json was made
sys.path[:0] = [HERE + 'work', W + 'moat/_stays/py']
import biff, xl

out = {}
# ------------------------------------------------------------------ what each trade keeps
OLD = dict(agriculture=['Agriculture, forestry, and fishing'], oil_gas=['Oil and gas extraction', 'Petroleum and coal products'],
           mining_metals=['Metal mining', 'Coal mining', 'Nonmetallic minerals, except fuels', 'Primary metal industries'], utilities=['Electric, gas, and sanitary services'],
           construction=['Construction'], manufacturing=['Manufacturing', '-Primary metal industries', '-Petroleum and coal products', '-Electronic equipment and instruments /4/'],
           transport=['Transportation'], trade=['Wholesale trade', 'Retail trade'], banking=['Depository and nondepository institutions /5/'],
           finance=['Security and commodity brokers', 'Holding and other investment offices'], insurance=['Insurance carriers', 'Insurance agents, brokers, and service'],
           real_estate=['Real estate /2/'], health=['Health services', 'Social services'], legal=['Legal services'],
           professional=['Business, miscellaneous professional,& other services /6/'], education=['Educational services'], entertainment=['Amusement and recreation services'],
           hospitality=['Hotels and other lodging places'], other_services=['Personal services', 'Auto repair, services, and parking', 'Miscellaneous repair services', 'Membership organizations', 'Private households'],
           hardware=['Electronic equipment and instruments /4/'], media_telecom=['Communications', 'Printing and publishing', 'Motion pictures'])
NEW = dict(agriculture=['Agriculture, forestry, fishing, and hunting'], oil_gas=['Oil and gas extraction', 'Support activities for mining', 'Petroleum and coal products'],
           mining_metals=['Mining, except oil and gas', 'Primary metals'], utilities=['Utilities'], construction=['Construction'],
           manufacturing=['Manufacturing', '-Primary metals', '-Petroleum and coal products', '-Computer and electronic products'], transport=['Transportation and warehousing'],
           trade=['Wholesale trade', 'Retail trade'], banking=['Federal Reserve banks, credit intermediation, and related activities'],
           finance=['Securities, commodity contracts, and investments', 'Funds, trusts, and other financial vehicles'], insurance=['Insurance carriers and related activities'],
           real_estate=['Real estate and rental and leasing'], health=['Health care and social assistance'], legal=['Legal services'],
           professional=['Miscellaneous professional, scientific, and technical services', 'Management of companies and enterprises', 'Administrative and support services'],
           education=['Educational services'], entertainment=['Arts, entertainment, and recreation'], hospitality=['Accommodation and food services'],
           other_services=['Other services, except government', 'Waste management and remediation services'], hardware=['Computer and electronic products'],
           software=['Computer systems design and related services'], internet=['Data processing, internet publishing, and other information services'],
           media_telecom=['Publishing industries, except internet (includes software)', 'Motion picture and sound recording industries', 'Broadcasting and telecommunications'])
B = biff.read(W + 'moat/_stays/raw/GDPbyInd_VA_SIC.xls', ['72SIC_Components of VA', '87SIC_Components of VA'])


def old(sheet, y0, y1):
    c = B[sheet]
    col = {int(c[0, q]): q for q in range(2, 60) if isinstance(c.get((0, q)), float)}
    T = {}
    for (r, q), v in list(c.items()):
        if q == 0 and v in ('COMP', 'TXPIXS', 'GOS'):
            nm = c[r, 1].strip().replace('Real Estate /2/', 'Real estate /2/')
            T[v, nm] = {y: c.get((r, k)) for y, k in col.items() if y0 <= y <= y1}
    return T


def new():
    Y = xl.read(W + 'moat/_stays/raw/ValueAdded.xlsx', '^TVA113-A$')['TVA113-A']
    yrs = [int(y) for y in Y[6][3:]]
    T, nm = {}, None
    for r in Y[7:]:
        if len(r) < 5 or not r[1]:
            continue
        t = r[1].strip()
        k = dict([('Compensation of employees', 'COMP'), ('Taxes on production and imports less subsidies', 'TXPIXS'), ('Gross operating surplus', 'GOS')]).get(t)
        if k is None:
            nm = t
        elif (k, nm) not in T:
            T[k, nm] = {y: v if isinstance(v, float) else None for y, v in zip(yrs, r[3:])}
    # a trade without sub-lines of its own keeps the three parts under its name
    return T


def share(T, names, y):
    s = dict(COMP=0.0, TXPIXS=0.0, GOS=0.0)
    for n in names:
        sg, n = (-1, n[1:]) if n[0] == '-' else (1, n)
        for k in s:
            v = T[k, n].get(y)
            if not isinstance(v, float) and not (k == 'TXPIXS' and v in (None, 'na')):
                return None
            s[k] += sg * (v if isinstance(v, float) else 0)
    va = sum(s.values())
    return s['GOS'] / va if va > 0 else None


K = {}
for T, m, y0, y1 in ((old('72SIC_Components of VA', 1947, 1986), OLD, 1947, 1986), (old('87SIC_Components of VA', 1987, 1996), OLD, 1987, 1996), (new(), NEW, 1997, 2025)):
    for i, names in list(m.items()) + [('all', ['Private industries'])]:
        for y in range(y0, y1 + 1):
            v = share(T, names, y)
            if v is not None:
                K.setdefault(i, []).append([y, round(v, 5)])
out['keeps'] = dict(what='Part of what a trade adds that is neither pay nor tax (gross operating surplus / value added). "all": all private trades.',
                    source='US Bureau of Economic Analysis, GDP by industry: old lists of trades 1947 to 1987 (SIC 1972) and 1987 to 1997 (SIC 1987), new list 1997 to 2025 (table TVA113)',
                    url=['https://apps.bea.gov/industry/xls/GDPbyInd_VA_SIC.xls', 'https://apps.bea.gov/industry/Release/XLS/GDPxInd/ValueAdded.xlsx'], old=OLD, new=NEW, points=K)

# ------------------------------------------------------------------ other jobs, to learn how long the pace of a swap lasts
src = open(W + 'moat-laws-work/parts/swaps_text.py', encoding='utf-8').read()
g = {}
for ln in src.splitlines():
    t = ln.strip()
    if t.split('=')[0] in ('motor', 'horse', 'loco', 'cam', 'dig', 'ecom') and t[t.index('=') + 1] in '{d':
        exec(t.split('; ecom=[')[0], dict(__builtins__=dict(dict=dict, zip=zip, range=range)), g)       # these six lines hold plain tables of numbers
J = {}
J['roads'] = dict(slow=True, ways=dict(motor=sorted(g['motor'].items()), horse=sorted(g['horse'].items())), unit='thousand', source='Historical Statistics of the United States to 1970, tables Q 152 and K 570 to 573: motor vehicles; horses and mules on farms')
J['rails'] = dict(slow=True, ways=dict(diesel=[[y, a] for y, (a, b) in sorted(g['loco'].items())], steam=[[y, b - a] for y, (a, b) in sorted(g['loco'].items())]), unit='engines', source='Historical Statistics of the United States to 1970, tables Q 295 to 299: diesel units, and all others (steam, a few electric)')
J['cameras'] = dict(slow=False, ways=dict(digital=[[y, a] for y, (a, b) in sorted(g['cam'].items())], film=[[y, b] for y, (a, b) in sorted(g['cam'].items())]), unit='thousand shipped', source='Camera and Imaging Products Association (Japan), total shipments of cameras')
J['shops'] = dict(slow=False, ways=dict(online=[[y, v] for y, v in sorted(g['ecom'].items())], shop=[[y, round(100 - v, 1)] for y, v in sorted(g['ecom'].items())]), unit='% of retail sales in the last quarter', source='US Census Bureau, quarterly retail e-commerce sales')
ev = {}
for r in csv.DictReader(open(W + 'moat-laws-work/owid/electric-car-sales-share.csv')):
    ev.setdefault(r['entity'], []).append([int(r['year']), float(r['ev_sales_share'])])
ev = {k: sorted(v) for k, v in ev.items()}
J['newcars'] = dict(slow=False, ways=dict(electric=ev['World'], other=[[y, round(100 - v, 4)] for y, v in ev['World']]), unit='% of new cars, world', source='International Energy Agency, Global EV Outlook, through Our World in Data')
KIND = ['coal', 'gas', 'hydro', 'solar', 'wind', 'oil', 'nuclear', 'other_renewables', 'bioenergy']
P = {}
rows = list(csv.DictReader(open(W + 'moat-laws-work/owid/share-elec-by-source.csv')))
cols = [c for c in rows[0] if 'share' in c]
for r in rows:
    d = P.setdefault((r['entity'], r['code']), {})
    for c in cols:
        if r[c] not in ('', None):
            d.setdefault(c.split('_share')[0], []).append([int(r['year']), round(float(r[c]), 4)])
wk = [k for k in P if k[0] == 'World'][0]
J['power'] = dict(slow=True, ways={w: sorted(v for v in p if v[0] >= 1985) for w, p in P[wk].items()}, unit='% of electricity, world', source='Ember and Energy Institute, through Our World in Data')
out['jobs'] = J

# ------------------------------------------------------------------ kept aside as a check from outside
F = {}
for r in csv.DictReader(open(W + 'moat-laws-work/owid/mobile-landline-subscriptions.csv')):
    if r['code'] and not r['code'].startswith('OWID') and r['code'] != 'USA':
        d = F.setdefault(r['code'], dict(name=r['entity'], mobile=[], fixed=[]))
        for k, c in (('mobile', 'it_cel_sets_p2'), ('fixed', 'it_mlt_main_p2')):
            if r[c] not in ('', None):
                d[k].append([int(r['year']), round(float(r[c]), 5)])
out['phones'] = dict(source='International Telecommunication Union through the World Bank and Our World in Data: contracts per 100 people', lands={k: v for k, v in F.items() if v['fixed'] and v['mobile']})
out['electricity'] = dict(source=J['power']['source'], lands={k[1]: dict(name=k[0], ways={w: sorted(v) for w, v in p.items()}) for k, p in P.items() if k[1] and not k[1].startswith('OWID') and k[0] != 'World'})
out['ev'] = dict(source=J['newcars']['source'], lands={k: v for k, v in ev.items() if k not in ('World', 'Europe', 'European Union (27)', 'Rest of World')})
# members of the club of oil sellers, by year; from general knowledge, not looked up again
out['opec'] = dict(source='Years of membership in OPEC, from general knowledge (no page opened for it)', years=dict(IRN=[[1960, 9999]], IRQ=[[1960, 9999]], KWT=[[1960, 9999]], SAU=[[1960, 9999]], VEN=[[1960, 9999]], QAT=[[1961, 2018]],
                   IDN=[[1962, 2008]], LBY=[[1962, 9999]], ARE=[[1967, 9999]], DZA=[[1969, 9999]], NGA=[[1971, 9999]], ECU=[[1973, 1992], [2007, 2019]], GAB=[[1975, 1994], [2016, 9999]], AGO=[[2007, 2023]]))
os.makedirs(HERE + 'data', exist_ok=True)
json.dump(out, open(HERE + 'data/laws-data.json', 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
if __name__ == '__main__':
    print({i: (len(p), p[0], p[-1]) for i, p in K.items()})
    print({k: {w: (len(p), p[0], p[-1]) for w, p in j['ways'].items()} for k, j in J.items()})
    print(len(out['phones']['lands']), len(out['electricity']['lands']), len(out['ev']['lands']), os.path.getsize(HERE + 'data/laws-data.json'))
