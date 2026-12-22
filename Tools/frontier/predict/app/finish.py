"""The last step of the data for "What next" (called at the end of dress.py): what the critics asked of the words and of the order.
It changes no number of a forecast. It adds: "price" (a strand that is a price), "trades" (which strand a company or a thing of the
chain belongs to), for each test the tool's own number in few words ("told", "came", "unforeseen"), and the order in which the tests
and the stops are offered. JUDGED: the trades, the order, the short words."""
import json, os, re

REPO = os.environ.get('REPO', os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../..'))

# the group's words where the builder's were wrong or unclear
TITLES = {'adopt': 'What Americans have and use'}

# two lines of other countries among America's own things
FOREIGN = {'adopt.videotex_uk', 'adopt.videotex_fr'}

PRICES = {'tech.' + k for k in ('memory', 'disk', 'solar', 'wind', 'wind_sea', 'battery', 'nuclear', 'coal', 'electricity', 'light', 'genome', 'rocket', 'aluminium', 'steel', 'house')}

# what a firm does, as companies.json says it, and the trade its work is counted in (first that fits)
TRADES = [
    (r'space launch|property and electric|infrastructure and trading|refining, telecoms', None),
    (r'insurance', 'insurance'),
    (r'investment banking|investment|asset', 'finance'),
    (r'bank|payment', 'banking'),
    (r'oil|gas', 'oil_gas'),
    (r'chip design|semiconductor|memory|chip|networking|consumer electronics|electronics contract|telecom equipment', 'hardware'),
    (r'internet|social media|cloud$|e-commerce|online retail', 'internet'),
    (r'artificial intelligence|software|it services|cybersecurity|data', 'software'),
    (r'telecom|streaming', 'media_telecom'),
    (r'mining|lithium', 'mining_metals'),
    (r'retail|warehouse clubs', 'trade'),
    (r'.', 'manufacturing')]
CHAIN = {'quartz': 'mining_metals', 'copper': 'mining_metals', 'rare-earths': 'mining_metals', 'gallium': 'mining_metals', 'uranium': 'mining_metals', 'lithium': 'mining_metals',
         'iron-ore': 'mining_metals', 'steel': 'mining_metals', 'coal': 'mining_metals', 'electricity': 'utilities', 'natural-gas': 'oil_gas', 'oil': 'oil_gas', 'hospitals': 'health',
         'ingredients': 'manufacturing', 'supermarkets': 'trade', 'food-makers': 'manufacturing', 'grain': 'agriculture', 'farmland': 'agriculture', 'fertiliser': 'manufacturing',
         'cement': 'manufacturing', 'builders': 'construction', 'homes': 'real_estate', 'data-centres': 'internet', 'shipping': 'transport', 'engineers': 'software', 'writing': 'internet'}
CHAIN_FIRMS = {'openai': 'software', 'anthropic': 'software', 'google': 'internet', 'meta': 'internet', 'amazon': 'internet', 'microsoft': 'software', 'oracle': 'software', 'zeiss': 'manufacturing',
               'ge-vernova': 'manufacturing', 'blackrock': 'finance', 'john-deere': 'manufacturing', 'spacex': None}

ORDER = ['landline-2000', 'soviet-1960', 'chips-1980', 'internet-1995', 'sun-2015', 'work-1980', 'japan-1990', 'chinese-people-1970', 'richest-1980', 'hunger-1970']

# stops by how plainly a river loses something, those that foretold nothing and lost nothing last
STOPS = ['housing-2008', 'japan-2011', 'pandemic-2020', 'airtravel-2001', 'oilrigs-2015', 'telecom-2001', 'huawei-2020', 'carchips-2021', 'graphicscards-2022', 'oil-1973', 'fluids-2024',
         'magnets-2025', 'oil-1979', 'gas-2022', 'kobe-1995', 'thaifloods-2011', 'taiwan-1999', 'rareearths-2010', 'suez-2021', 'grain-2022', 'redsea-2024', 'hormuz-2026']


def trades(d):
    folder = os.path.join(REPO, 'Assets/Resources/Data/frontier')
    known, out = {s['id'] for s in d['series']}, {}

    def put(id, trade):
        if trade and 'industry.' + trade in known: out[id] = 'industry.' + trade
    try: firms = json.load(open(os.path.join(folder, 'companies.json')))['companies']
    except Exception as e: firms = []; print('   no companies:', e)
    for c in firms: put(c['id'], next(t for rule, t in TRADES if re.search(rule, (c.get('industry') or '').lower())))
    for id, trade in CHAIN.items(): put(id, trade)
    for id, t in CHAIN_FIRMS.items():
        if t is None: out.pop(id, None)
        else: put(id, t)
    return out


def tests(d):
    group, series = {g['id']: g for g in d['groups']}, {s['id']: s for s in d['series']}

    def real(i, y):
        p = series[i]['points']; k = int(y - p[0]) + 1
        return p[k] if 1 <= k < len(p) else None

    def mid(i, y, ahead):
        c = next((c for c in series[i]['casts'] if c['from'] == y), None); at = group[series[i]['group']]['distances']
        return c['mid'][at.index(ahead)] if c and ahead in at else None

    def n(v): return f'{round(v, -max(0, len(str(int(abs(v)))) - 2)):,.0f}' if abs(v) >= 100 else f'{v:.0f}' if abs(v) >= 9.95 else f'{v:.2g}'

    def fine(v): return f'{round(v, -max(0, len(str(int(abs(v)))) - 3)):,.0f}'

    def pair(e, form, by=1.0, show=n):
        """The tool's number and what came, both in the same words."""
        a, h = e['series'][0], e['until'] - e['year']
        return form.format(show(mid(a, e['year'], h) / by)), show(real(a, e['until']) / by)

    for e in d['examples']:
        id = e['id']
        try:
            if id == 'landline-2000':
                e['told'], e['came'] = pair(e, '{}% of homes')
                e['came'] += '%'; e['unforeseen'] = 'mobile phones would end it'
                e['lesson'] = 'No past shows what will end it.'
            elif id == 'soviet-1960':
                a, b = e['series'][:2]; h = e['until'] - e['year']
                e['told'] = f'{100 * mid(a, e["year"], h) / mid(b, e["year"], h):.0f} for America\'s 100'; e['came'] = f'{100 * real(a, e["until"]) / real(b, e["until"]):.0f}'
                e['beside'] = ['100', '100']                      # what it is compared with
            elif id == 'chips-1980':
                e['told'], e['came'] = pair(e, '{} million switches', 1e6, lambda v: f'{v:.0f}' if v >= 9.95 else f'{v:.2g}'); e['came'] += ' million'
                e['title'] = 'How long will chips double?'
                s, c = e.get('said') or {}, next(c for c in series[e['series'][0]]['casts'] if c['from'] == e['year']); k = group[series[e['series'][0]]['group']]['distances'].index(e['until'] - e['year'])
                rule = f"Moore\'s rule gives {s['number'] * 2 ** ((e['until'] - s['until']) / 2) / 1e6:.0f} million. " if s.get('number') else ''
                e['why'] = f"{rule}The range went from {c['lo80'][k] / 1e6:.2g} to {c['hi80'][k] / 1e6:.0f} million."
            elif id == 'internet-1995':
                e['told'], e['came'] = pair(e, '{}% of the economy'); e['came'] += '%'
            elif id == 'sun-2015':
                e['told'], e['came'] = pair(e, '{} terawatt-hours', 1, fine); e['unforeseen'] = 'each panel makes the next one cheaper'
            elif id == 'work-1980':
                e['told'], e['came'] = pair(e, 'software {}% of the economy'); e['came'] += '%'; e['unforeseen'] = 'what the chip would do'
                e['title'] = 'How big will software become?'
                b, h = e['series'][1], e['until'] - e['year']
                e['beside'] = [n(mid(b, e['year'], h)) + '%', n(real(b, e['until'])) + '%']
            elif id == 'japan-1990':
                e['told'], e['came'] = pair(e, '${} a person', 1, fine); e['came'] = '$' + e['came']; e['unforeseen'] = 'the crash of land and shares'
            elif id == 'chinese-people-1970':
                e['told'], e['came'] = pair(e, '{} billion people', 1000, lambda v: f'{v:.3g}'); e['came'] += ' billion'
                e['said'] = None                                  # the UN spoke of the whole world, and its words gave the end away
            elif id == 'richest-1980':
                e['told'], e['came'] = pair(e, '{}% of all wealth'); e['came'] += '%'
            elif id == 'hunger-1970':
                e['told'], e['came'] = pair(e, '{} million people', 1, fine); e['came'] += ' million'
            else: print('   no short number for the test', id)
        except Exception as x: print('   test', id, 'has no number:', x)
        s = e.get('said')
        if s and s['id'] == 'iea-solar-2015' and s.get('number'): s['told'] = f"\u2248 {fine(s['number'])} terawatt-hours"   # gigawatts beside terawatt-hours would compare nothing
        if s: s['short'] = {'samuelson-soviet-1961': 'as much as America', 'moore-1975': 'double every two years', 'stoll-internet-1995': 'the internet is oversold', 'iea-solar-2015': f"560 gigawatts of panels, {s.get('told')}",
                            'ehrlich-hunger-1968': 'hundreds of millions will starve'}.get(s['id'], s.get('told') or '')
    rank = {id: i for i, id in enumerate(ORDER)}
    d['examples'].sort(key=lambda e: rank.get(e['id'], 99))


def comebacks(d):
    """Of a hundred things that were falling and that the rule let rise again so many did: the engine counts them for homes and for shares of industries, and says so in its words."""
    text = ((d.get('words') or {}).get('turns') or '')
    for g in d['groups']:
        g.pop('comebacks', None)
        found = re.search(r'(\d+) of 100 for ' + {'adopt': 'things in homes', 'industry': 'shares of industries'}.get(g['id'], '-'), text)
        if found: g['comebacks'] = int(found.group(1))
        elif g['id'] in ('adopt', 'industry') and any(c.get('turns') for s in d['series'] if s['group'] == g['id'] for c in s['casts']): print('   no count of comebacks for', g['id'])


def main(d):
    for g in d['groups']:
        if g['id'] in TITLES: g['title'] = TITLES[g['id']]
    comebacks(d)
    before = len(d['series'])
    d['series'] = [s for s in d['series'] if s['id'] not in FOREIGN]
    for s in d['series']:
        s.pop('price', None)
        if s['id'] in PRICES: s['price'] = True
    d['trades'] = trades(d)
    d['wealthiest'] = next((s['id'] for s in d['series'] if s['id'] == 'wealth.money.top1'), None)
    tests(d)
    rank = {id: i for i, id in enumerate(STOPS)}
    for s in d.get('shocks') or []:
        if s['id'] not in rank: print('   a stop without a place:', s['id'])
    if d.get('shocks'): d['shocks'].sort(key=lambda s: rank.get(s['id'], 90))
    print(before - len(d['series']), 'series left out,', len(d['trades']), 'trades of firms and things,', sum('price' in s for s in d['series']), 'prices')
    return d


if __name__ == '__main__':
    import sys
    src, out = sys.argv[1:3]
    d = main(json.load(open(src)))
    json.dump(d, open(out, 'w'), ensure_ascii=False, separators=(',', ':'))
