#!/usr/bin/env python3
"""Adds to the prediction engine's predict.json what the picture of "What next" needs and the engine does not know: which rivers
stand in the row and what they are called, what every thing works on (matter, life, mind, wealth: the colours of its grains), a
short name, how each cause is told in few words when it lifts a thing and when it holds it down, and the tests of the past.

    python3 dress.py IN OUT

IN is the engine's own predict.json in the engine's folder: examples.json, data/said.json and the engine's weights are read from
beside it, or, where IN is a copy, from the folder named by PREDICT. REPO is the project (its industries.json gives the size of
the economy).

It changes no number of a forecast (one unit is rewritten so that its numbers fit: see RESCALE), leaves alone what the file
already says itself, and can be run again on its own output. Everything written here is JUDGED, not measured."""
import json, os, re, sys

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.environ.get('REPO', os.path.join(HERE, '../../../..'))
PREDICT = os.environ.get('PREDICT', os.path.join(HERE, '../laws'))      # the engine that made the forecasts

# ------------------------------------------------------------------ the rivers
# id: the word in the row, title over the river, how it is counted (where the same things are counted in more ways than one),
# whether its things add up to a whole, what is looked up, and flags
RIVERS = [
    ('industry', dict(short='Work', title='Work in the United States', way='share of the economy', adds=True, of='share of the economy')),
    ('industry_size', dict(short='Work', title='Work in the United States', way='in dollars', adds=True, of='output')),
    ('land_total', dict(short='States', title='What each land makes', way='in all', adds=True, of='output')),
    ('land', dict(short='States', title='What each land makes', way='for each person', adds=False, of='output per person')),
    ('land_people', dict(short='People', title='People in each land', adds=True, of='people')),
    ('tech', dict(short='Technology', title='What technology costs, and what it can do', adds=False, of='technology')),
    ('energy', dict(short='Energy', title='World energy by source', adds=True, of='energy')),
    ('adopt', dict(short='Homes', title='What American homes have', adds=False, level=True, of='homes')),
    ('wealth', dict(short='Wealth', title='Wealth at the very top', way='the richest 1%', adds=False, level=True, of='wealth')),
    ('billionaires', dict(short='Wealth', title='Wealth at the very top', way='billionaires', adds=False, of='wealth')),
    # one land at a time, the lost ones among them: found by name, and by the tests of the past
    ('total', dict(short='States', title='What each country makes', way='in all', adds=True, aside=True, of='output')),
    ('state', dict(short='States', title='What each country makes', way='for each person', adds=False, aside=True, of='output per person')),
]

# ------------------------------------------------------------------ the colours: matter, life, mind, wealth
INDUSTRY = {'federal': (.3, .1, 1), 'state_local': (.2, .3, 1), 'agriculture': (.3, 1, .05), 'oil_gas': (1, .02, .05), 'mining_metals': (1, 0, .05), 'utilities': (1, .05, .1), 'construction': (1, .1, .1),
            'manufacturing': (1, .1, .3), 'transport': (1, .05, .1), 'trade': (.5, .4, .3), 'banking': (0, 0, 1), 'finance': (0, 0, 1), 'insurance': (0, .2, 1), 'real_estate': (.7, .6, .2), 'health': (.05, 1, .4),
            'legal': (0, 0, 1), 'professional': (.05, .05, 1), 'education': (0, .3, 1), 'entertainment': (.1, .4, .8), 'hospitality': (.2, 1, .1), 'other_services': (.4, .8, .2), 'hardware': (.5, 0, 1),
            'software': (0, 0, 1), 'internet': (.05, 0, 1), 'media_telecom': (.1, .05, 1)}

# Where the people of a land work: fields, factories, services, percent, about 2022. ROUNDED AND RECALLED, not looked up: it only colours the light, no number is shown.
WORK = {'USA': (2, 19, 79), 'CAN': (1, 19, 80), 'MEX': (12, 25, 63), 'BRA': (9, 20, 71), 'ARG': (8, 21, 71), 'COL': (15, 20, 65), 'CHL': (7, 23, 70), 'PER': (27, 16, 57), 'VEN': (8, 20, 72), 'LAC': (14, 21, 65),
        'GBR': (1, 18, 81), 'DEU': (1, 27, 72), 'FRA': (3, 19, 78), 'ITA': (4, 27, 69), 'ESP': (4, 20, 76), 'NLD': (2, 15, 83), 'BEL': (1, 21, 78), 'CHE': (2, 20, 78), 'AUT': (3, 25, 72), 'SWE': (2, 18, 80),
        'NOR': (2, 19, 79), 'DNK': (2, 19, 79), 'FIN': (4, 21, 75), 'POL': (8, 31, 61), 'CZE': (3, 37, 60), 'ROU': (20, 33, 47), 'GRC': (11, 15, 74), 'PRT': (5, 25, 70), 'HUN': (4, 32, 64), 'IRL': (4, 19, 77), 'EU27': (4, 25, 71),
        'SUN': (18, 38, 44), 'CSK': (12, 46, 42), 'YUG': (25, 35, 40), 'RUS': (6, 27, 67), 'UKR': (14, 25, 61), 'KAZ': (13, 21, 66), 'TUR': (16, 28, 56), 'REU': (17, 27, 56), 'IRN': (15, 34, 51), 'SAU': (3, 25, 72), 'ARE': (2, 34, 64), 'IRQ': (19, 23, 58), 'ISR': (1, 16, 83),
        'EGY': (19, 28, 53), 'MEA': (15, 27, 58), 'DZA': (10, 31, 59), 'MAR': (31, 23, 46), 'NGA': (35, 12, 53), 'ETH': (63, 8, 29), 'KEN': (33, 15, 52), 'ZAF': (20, 18, 62), 'COD': (55, 10, 35), 'TZA': (65, 7, 28), 'GHA': (40, 19, 41), 'AFR': (50, 13, 37),
        'IND': (43, 25, 32), 'PAK': (37, 25, 38), 'BGD': (37, 22, 41), 'LKA': (26, 27, 47), 'SAS': (39, 24, 37), 'CHN': (23, 32, 45), 'JPN': (3, 24, 73), 'KOR': (5, 24, 71), 'TWN': (5, 35, 60), 'HKG': (0, 13, 87),
        'IDN': (29, 22, 49), 'VNM': (34, 31, 35), 'THA': (30, 22, 48), 'PHL': (23, 18, 59), 'MYS': (10, 28, 62), 'SGP': (0, 15, 85), 'MMR': (46, 17, 37), 'SEA': (29, 22, 49), 'AUS': (2, 19, 79), 'NZL': (6, 20, 74), 'OCE': (5, 19, 76), 'WLD': (26, 24, 50)}

# Everything else by what it is: the first rule whose words are in the id or the name.
RULES = [
    (r'coal|\boil\b|gas\b|petrol|gasoline', (1, 0, 0)), (r'nuclear', (.6, 0, 1)), (r'wood|biomass|biofuel|grain|wheat|\brice\b|maize|farm', (.05, 1, .05)), (r'other renewables', (.3, .8, .2)),
    (r'water power|hydro|energy\.water', (1, .1, .5)), (r'solar|energy\.sun', (.05, 0, 1)), (r'wind', (.35, 0, 1)),
    (r'genome|medicine|hospital|toilet|running.water', (.05, 1, .15)),
    (r'transistor|comput|software|internet|chip|memory|disk|\bai\b|ai_|chess|broadband|phone|mobile|tv\b|televis|radio|social|youtube|podcast|stream|vcr|dvd|dvr|video|speaker|tablet|online|minitel|prestel|cable|satellite|screen', (.05, 0, 1)),
    (r'battery|electric|light|iron|steel|alumin|\bcars?\b|plane|air|rocket|orbit|fridge|washer|washing|dryer|dish|vacuum|freezer|heating|conditio|microwave|stove|oven|cooker|heater|house', (1, .05, .25)),
]

# ------------------------------------------------------------------ names of a word or three
SHORT = {'federal': 'Federal government', 'state_local': 'States & cities', 'agriculture': 'Farms', 'oil_gas': 'Oil & gas', 'mining_metals': 'Mining', 'utilities': 'Power & water', 'construction': 'Building', 'manufacturing': 'Factories',
         'transport': 'Transport', 'trade': 'Shops & trade', 'banking': 'Banks', 'finance': 'Investing', 'insurance': 'Insurance', 'real_estate': 'Real estate', 'health': 'Health care', 'legal': 'Lawyers', 'professional': 'Advice & offices',
         'education': 'Private schools', 'entertainment': 'Arts & sport', 'hospitality': 'Restaurants', 'other_services': 'Other services', 'hardware': 'Computers & chips', 'software': 'Software', 'internet': 'Internet', 'media_telecom': 'Media & phones'}
BRIEF = {
    'tech': {'transistors': 'Switches on a chip', 'supercomputer': 'Supercomputers', 'compute_per_dollar': 'Computing per dollar', 'ai_training': 'AI training', 'memory': 'Memory price', 'disk': 'Disk price', 'solar': 'Solar panel price',
             'wind': 'Wind power cost', 'wind_sea': 'Wind at sea, cost', 'battery': 'Battery price', 'nuclear': 'Nuclear plant cost', 'coal': 'Coal price', 'electricity': 'Electricity price', 'light': 'Price of light', 'genome': 'Reading a genome',
             'grain': 'Grain per hectare', 'chess': 'Chess computers', 'rocket': 'Cost to orbit', 'airfuel': 'Plane energy use', 'airspeed': 'Air speed record', 'cars': 'Car mileage', 'broadband': 'Internet speed', 'aluminium': 'Aluminium price',
             'steel': 'Steel price', 'house': 'House prices'},
    'adopt': {'electricity': 'Electric power', 'landline': 'Landline phone', 'car': 'Car', 'radio': 'Radio', 'tv': 'Television', 'colour_tv': 'Colour TV', 'cable_tv': 'Cable TV', 'satellite_tv': 'Satellite TV', 'pay_tv': 'Cable or satellite', 'vcr': 'Video recorder',
              'dvd': 'DVD player', 'fridge': 'Fridge', 'freezer': 'Freezer', 'washer': 'Washing machine', 'dryer': 'Clothes dryer', 'dishwasher': 'Dishwasher', 'aircon': 'Air conditioning', 'microwave': 'Microwave', 'vacuum': 'Vacuum cleaner',
              'stove': 'Modern stove', 'electric_range': 'Electric cooker', 'water_heater': 'Water heater', 'iron': 'Electric iron', 'computer': 'Computer', 'prime': 'Amazon Prime', 'podcast': 'Podcasts', 'mobile': 'Mobile phone', 'smartphone': 'Smartphone',
              'internet': 'Internet', 'broadband': 'Fast internet', 'dialup': 'Dial-up internet', 'mobile_only': 'Only a mobile phone', 'social': 'Social media', 'youtube': 'YouTube', 'facebook': 'Facebook', 'instagram': 'Instagram', 'pinterest': 'Pinterest',
              'tiktok': 'TikTok', 'linkedin': 'LinkedIn', 'whatsapp': 'WhatsApp', 'snapchat': 'Snapchat', 'twitter': 'Twitter (X)', 'reddit': 'Reddit', 'tablet': 'Tablet', 'ereader': 'E-book reader', 'mp3': 'Music player', 'dvr': 'Digital recorder',
              'smart_tv': 'Smart TV', 'streaming_box': 'Streaming stick', 'svod': 'Paid streaming', 'hdtv': 'HD television', 'console': 'Game console', 'wearable': 'Smart watch', 'smart_home': 'Smart home', 'smart_speaker': 'Smart speaker', 'chatgpt': 'ChatGPT',
              'cb_radio': 'CB radio', 'payphone': 'Pay phones', 'videotex_uk': 'Prestel, Britain', 'videotex_fr': 'Minitel, France', 'compuserve': 'CompuServe'},
    'wealth': {'money.top1': 'United States', 'money.top1.fed': 'US, count of the Fed'},
    'billionaires': {'money.billionwealth': 'All their wealth', 'money.billionaires': 'How many there are'},
}

# ------------------------------------------------------------------ how a cause is told
# The engine compares each thing with the others: more of a cause than most, or less. What it learned from the years before says
# whether more of it lifted or held down. So a cause has up to four ways to be told, each a short name and a sentence:
#   more of it lifts, less of it drags (its weight is above 0); less of it lifts, more of it drags (below 0).
# One text for all means that it is true whichever way the cause pushes.
def same(name, says): return dict(any=(name, says))


def ways(more_lifts=None, less_drags=None, less_lifts=None, more_drags=None): return dict(ml=more_lifts, ld=less_drags, ll=less_lifts, md=more_drags)


LANDS = {
    'people': dict(up=('More people', 'It will have more people, who make more things.'), down=('Fewer people', 'It will have fewer people, who make fewer things.')),
    'usual': same('The usual pace', 'As a rule all of them grow.'),
    'own': ways(('Its own pace', 'It grew faster than most, and that lasts a while.'), ('Its own pace', 'It grew more slowly than most, and that lasts.'),
                ('Its own pace', 'It grew more slowly than most, and such lands caught up.'), ('Its own pace', 'It grew faster than most, and fast growers slow down.')),
    'gap': ways(('Far behind', 'It is far behind the richest and can copy them.'), ('Near the top', 'It is near the richest, with little left to copy.')),
    'work': ways(('Many workers', 'Many of its people are of working age.'), ('Few workers', 'Few of its people are of working age.')),
    'towork': ways(('Workers to come', 'A larger part of its people will soon be of working age.'), ('Fewer workers', 'A smaller part of its people will soon be of working age.')),
    'invest': ways(('It invests much', 'It invests more than most, and machines last.'), ('It invests little', 'It invests less than most.'),
                   ('It invests little', 'It invests less than most; so far that went with more growth.'), ('It invests much', 'It invests more than most; so far that went with less growth.')),
    'school': ways(('Years of school', 'Its people went to school longer than most.'), ('Years of school', 'Its people went to school for fewer years than most.')),
    'open': ways(('It trades much', 'It trades more than most, and that brings ideas.'), ('It trades little', 'It trades less than most, and hears of fewer ideas.'),
                 ('It trades little', 'It trades less than most; so far that went with more growth.'), ('It trades much', 'It trades more than most; so far that went with less growth.')),
}
WORKS = {
    'economy': dict(up=('The whole economy', 'The whole economy grows, and its parts with it.'), down=('The whole economy', 'The whole economy shrinks, and its parts with it.')),
    'own': ways(('Its own pace', 'It has done better than most, and that lasts a while.'), ('Its own pace', 'It has done worse than most, and that lasts a while.')),
    'buyers': ways(('Strong buyers', 'Those who buy from it grow, so it sells more.'), ('Weak buyers', 'Those who buy from it grow less than most.'),
                   ('Weak buyers', 'Its buyers grow less than most; so far that went with more.'), ('Strong buyers', 'Its buyers grow more than most; so far that went with less.')),
    'suppliers': ways(('Strong suppliers', 'Fast suppliers bring it new or cheaper things.'), ('Weak suppliers', 'Slow suppliers bring it little that is new or cheaper.')),
    'size': ways(None, None, ('Still small', 'It is small, so it has room to grow.'), ('Already large', 'It is large, so it has less room to grow.')),
    'price': ways(('It got dearer', 'Its price rose more than most, so each piece earns more.'), ('It got cheaper', 'Its price rose less than most, so each piece earns less.'),
                  ('It got cheaper', 'Its price rose less than most, so people buy more.'), ('It got dearer', 'Its price rose more than most, so people buy less.')),
    'wants': ways(('Richer buyers', 'Richer people spend a larger part on it.'), ('Richer buyers', 'Richer people spend a smaller part on it.')),
    'sum': dict(up=('Others give way', 'Others lose, and all shares must make 100%.'), down=('Others grow', 'Others gain, and all shares must make 100%.')),
}
FOLK = {
    'own': same('Its own pace', 'The number of people changes slowly, so its pace lasts.'),
    'turn': ways(('Slowing less', 'Its growth slows less than most, and that goes on.'), ('Slowing more', 'Its growth slows more than most, and that goes on.')),
    'births': ways(('Many births', 'More children than most: they are tomorrow\'s parents.'), ('Few births', 'Fewer children than most, so fewer parents later.')),
    'young': ways(('Many children', 'Many children now mean many parents soon.'), ('Few children', 'Few children now mean few parents soon.'),
                  ('Few children', 'It has few children; so far that went with more growth.'), ('Many children', 'It has many children; so far that went with less growth.')),
    'old': ways(('Many old people', 'It has many old people; so far that went with more growth.'), ('Few old people', 'It has few old people; so far that went with less growth.'),
                ('Few old people', 'It has few old people, so fewer die.'), ('Many old people', 'It has many old people, so more die.')),
    'rich': ways(('Richer', 'It is richer than most, so people move in.'), ('Poorer', 'It is poorer than most, so people move away.'),
                 ('Poorer', 'It is poorer than most, and the poor have more children.'), ('Richer', 'It is richer than most, and the rich have fewer children.')),
    'usual': dict(up=('All speed up', 'Growth mostly sped up so far.'), down=('All slow down', 'Growth mostly slows down with time.')),
}
WEALTH = {
    'own': ways(('Its own pace', 'It has been growing, and that goes on for a while.'), ('Its own pace', 'It has been shrinking, and that goes on for a while.')),
    'high': ways(('High for its past', 'It is above its own past; so far that went with a rise.'), ('Low for its past', 'It is below its own past; so far that went with a fall.'),
                 ('Low for its past', 'It is below its own past, with room to rise.'), ('High for its past', 'It is above its own past, with room to fall.')),
    'cape': ways(('Dear shares', 'Shares are dear; so far that went with a rise.'), ('Cheap shares', 'Shares are cheap; so far that went with a fall.'),
                 ('Cheap shares', 'Shares are cheap, and that seldom lasts.'), ('Dear shares', 'Shares are dear, and that seldom lasts.')),
    'gains': ways(('Shares did well', 'Shares did well lately, and the rich own most.'), ('Shares did badly', 'Shares did badly lately, and the rich own most.'),
                  ('Shares did badly', 'Shares did badly lately; so far that turned.'), ('Shares did well', 'Shares did well lately; so far that turned.')),
}
TOLD = {
    'industry': WORKS, 'industry_size': WORKS, 'state': LANDS, 'land': LANDS, 'total': LANDS, 'land_total': LANDS, 'people': FOLK, 'land_people': FOLK, 'wealth': WEALTH, 'billionaires': WEALTH,
    'tech': {
        'own': same('Its own pace', 'A pace of ten years mostly lasts.'),
        'life': same('Its pace since birth', 'A long past tells more than the last ten years.'),
        'chance': same('Part that is luck', 'Where the past is short or unsteady, its pace may be luck.'),
        'made': same('How much is made', 'Practice makes cheap: the more is made, the better.'),
        'usual': same('Progress slows', 'Progress mostly slows down with time.'),
    },
    'adopt': {
        'usual': same('The usual pace', 'As a rule such things spread.'),
        'own': ways(('Its own pace', 'It spreads faster than most, and that lasts a while.'), ('Its own pace', 'It spreads more slowly than most, and that lasts.')),
        'full': ways(('Many have it', 'Many have it already; so far that went with more.'), ('Few have it yet', 'Few have it yet; so far that went with less.'),
                     ('Few have it yet', 'Few have it yet, so many can still join.'), ('Many have it', 'Many have it already, so fewer are left to join.')),
        'rival': ways(('Weak rivals', 'What does the same job spreads more slowly.'), ('A strong rival', 'What does the same job better takes its buyers.'),
                      ('A strong rival', 'Its rival spreads faster; so far that went with more.'), ('Weak rivals', 'Its rivals spread more slowly; so far that went with less.')),
        'fall': ways(('Past its peak', 'It is past its peak; so far such things came back a little.'), ('At its peak', 'It is not past its peak; so far that helped little.'),
                     ('At its peak', 'It is not past its peak.'), ('Past its peak', 'It is past its peak, and that seldom turns.')),
        'age': ways(('Already old', 'It is older than most; so far that went with more.'), ('Still new', 'It is newer than most; so far that went with less.'),
                    ('Still new', 'It is newer than most: its buyers are still to come.'), ('Already old', 'It is older than most and has found its buyers.')),
    },
    'energy': {
        'usual': same('The usual pace', 'As a rule all sources grow.'),
        'own': ways(('Its own pace', 'It grew faster than most, and that lasts a while.'), ('Its own pace', 'It grew more slowly than most, and that lasts.')),
        'turn': ways(('Picking up', 'Its growth picks up more than most, and that goes on.'), ('Calming down', 'Its growth calms down more than most, and that goes on.'),
                     ('Calming down', 'Its growth calms down; so far that turned.'), ('Picking up', 'Its growth picks up; so far that turned.')),
        'size': ways(('Already large', 'It is a large source; so far that went with more.'), ('Still small', 'It is a small source; so far that went with less.'),
                     ('Still small', 'It is a small source, so it has room to grow.'), ('Already large', 'It is a large source, so it has less room to grow.')),
        'price': ways(('It got dearer', 'Its price fell less than most; so far that went with more.'), ('It got cheaper', 'Its price fell more than most; so far that went with less.'),
                      ('It got cheaper', 'Its price fell more than most, and that wins users.'), ('It got dearer', 'Its price fell less than most, and that loses users.')),
    },
}
# which of the engine's tables holds the weights of a group
TABLE = {'industry': 'industry', 'industry_size': 'industry', 'state': 'state', 'land': 'state', 'total': 'state', 'land_total': 'state', 'people': 'people', 'land_people': 'people',
         'tech': 'tech', 'adopt': 'adopt', 'energy': 'energy', 'wealth': 'wealth', 'billionaires': 'wealth'}

# Numbers past what a graphics card can hold: told in a larger unit.
RESCALE = {'tech.ai_training': (1e24, 'trillion trillion calculations used to train the largest model so far')}


def signs(folder):
    """The engine's own weights for ten years ahead (or the farthest it had learned), for every year a forecast was made in."""
    path = os.path.join(folder, 'engine.py')
    if not os.path.exists(path): return None
    sys.path.insert(0, folder)
    import engine as E
    D, out, ten = E.Data(), {}, E.H.index(10)

    def keep(g, r):
        rows = {}
        for t in range(r.weights.shape[0]):
            h = ten
            while h >= 0 and not r.fitted[t, h]: h -= 1
            if h >= 0: rows[g.y0 + t] = {c['id']: float(w) for c, w in zip(g.causes, r.weights[t, h])}
        out[g.id] = rows

    g = E.industry(D)
    keep(g, E.Run(g))
    s, p, zs, zp = E.states(D)
    keep(s, E.Run(s, guests=[zs]))
    keep(p, E.Run(p, guests=[zp]))
    for f in (E.tech, E.adopt, E.energy, E.wealth):
        g = f(D)
        keep(g, E.Run(g))
    return out


def tell(cause, texts, rows, years):
    """The words of one cause, for the years in which the engine had learned it one way, and for those in which the other."""
    pair = lambda t: dict(name=t[0], says=t[1]) if t else None
    if 'any' in texts:
        cause['up'] = cause['down'] = pair(texts['any'])
        return []
    if 'up' in texts:
        cause['up'], cause['down'] = pair(texts['up']), pair(texts['down'])
        return []
    plus, minus = [], []
    for y in years:
        w = (rows.get(y) or {}).get(cause['id'], 0)
        if w > 0: plus.append(y)
        elif w < 0: minus.append(y)
    way = {True: (pair(texts['ml']), pair(texts['ld'])), False: (pair(texts['ll']), pair(texts['md']))}
    main = len(plus) >= len(minus)
    cause['up'], cause['down'] = way[main]
    other = minus if main else plus
    if other: cause['turned'] = dict(years=other, up=way[not main][0], down=way[not main][1])
    missing = [y for y in (plus + minus) if way[y in plus][0] is None]
    return missing


# reasons at the stops that took three lines, said in two; by the engine's own words, so that a new reason is never talked over
WHY = {
    'The engine says the stores last. In truth the price rose four times, and that hit buyers who still got oil. The engine knows no prices.':
        'The engine thought the stores would last. But the price rose fourfold, which hit those who still got oil. It knows no prices.',
    'The engine says the stores last. In truth fear made everybody fill up, and the price more than doubled. The engine knows neither fear nor prices.':
        'The engine thought the stores would last. But fear made all fill up, and the price more than doubled. It knows neither.',
    'Right in size, by luck: output fell at once and was back in two months. The engine thought the stock would last two months and the fall come after.':
        'Right in size, by luck: output fell at once and was back in two months. The engine put the fall after those two months.',
    'No fair test: the loss was worked out from the cars that were not built. Even so the engine says too little, because one missing chip stops a whole car.':
        'No fair test: what was missing was reckoned from the cars not built. Still it said too little: one missing chip stops a whole car.',
}


def works(s, key):
    if s['group'].startswith('industry'): return INDUSTRY.get(key, (0, 0, 1))
    if s['group'] in ('wealth', 'billionaires'): return (0, 0, 0, 1)
    if s['group'] in ('land_people', 'people'): return (.05, 1, .15)
    if s['group'] in ('land', 'land_total', 'state', 'total'):
        if key not in WORK: print('   no work known:', s['id'])
        field, factory, service = WORK.get(key, WORK['WLD'])
        # of the services about a fifth carry and sell, a quarter care and feed, the rest know and decide
        return (round((factory + .20 * service) / 100, 3), round((field + .25 * service) / 100, 3), round(.55 * service / 100, 3))
    text = (s['id'].replace('_', ' ') + ' ' + s['name'] + ' ' + s['id']).lower()
    for rule, w in RULES:
        if re.search(rule, text): return w
    return (0, 0, 1)


def main(src, out):
    d = json.load(open(src))
    learned = None
    folders = [f for f in (os.path.dirname(os.path.abspath(src)), PREDICT) if os.path.isdir(f)]
    for folder in folders:
        try: learned = learned or signs(folder)
        except Exception as e: print('   the engine in', folder, 'tells no weights:', e)
    industries = json.load(open(os.path.join(REPO, 'Assets/Resources/Data/economy/industries.json')))
    gdp, deflator = {int(a): b for a, b in industries['gdp']}, {int(a): b for a, b in industries['deflator']}
    order = {id: i for i, (id, _) in enumerate(RIVERS)}
    known = dict(RIVERS)
    d['groups'].sort(key=lambda g: order.get(g['id'], len(order)))
    for g in d['groups']:
        g.update(known.get(g['id'], {}))
        mine = [s for s in d['series'] if s['group'] == g['id']]
        years = sorted({c['from'] for s in mine for c in s.get('casts') or []})
        rows = (learned or {}).get(TABLE.get(g['id'], ''), {})
        for c in g.get('causes') or []:
            texts = TOLD.get(g['id'], {}).get(c['id'])
            if texts is None:
                print('   no words for', g['id'], c['id'])
                continue
            for k in ('up', 'down', 'turned'): c.pop(k, None)
            gone = tell(c, texts, rows, years)
            if gone: print('   no words for', g['id'], c['id'], 'the way it was learned in', gone)
        # shares of the economy lie in a river as thick as the economy: billions of 2017 dollars
        if g['id'] == 'industry' and mine:
            all_years = sorted(y for y in gdp if y in deflator and y >= min(s['points'][0] for s in mine))
            g['total'] = [all_years[0]] + [round(100 * gdp[y] / deflator[y], 1) for y in all_years]
        for s in mine:
            key = s['id'][len(g['id']) + 1:] if s['id'].startswith(g['id'] + '.') else s['id'].split('.', 1)[1]
            s['works'] = list(works(s, key))
            short = SHORT.get(key) if g['id'].startswith('industry') else BRIEF.get(g['id'], {}).get(key)
            if short is None and g['id'] == 'wealth': short = s['name'].split(',')[0]
            if short: s['short'] = short
            if s['id'] in RESCALE and not s['unit'].startswith('trillion trillion'):
                by, s['unit'] = RESCALE[s['id']]
                less = lambda v: None if v is None else float(f'{v / by:.4g}')
                s['points'] = s['points'][:1] + [less(v) for v in s['points'][1:]]
                for c in s['casts']:
                    for k in ('mid', 'lo80', 'hi80', 'lo50', 'hi50'):
                        if k in c: c[k] = [less(v) for v in c[k]]
    # a stop of the past flows in the colours of what was measured before and after it: knowledge, living things, else matter
    for s in d.get('shocks') or []:
        text = (s.get('what') or s['id'] + ' ' + s.get('title', '')).lower()
        if s.get('why') in WHY: s['why'] = WHY[s['why']]
        s['works'] = [.12, 0, 1] if re.search(r'chip|phone|network|huawei|nvidia|disk|graphic|comput|cloud|internet', text) else [0, 1, .1] if re.search(r'grain|wheat|food|hospital|fluid|medic|farm|fish', text) else [1, 0, .08]
    given = d.get('examples') or next((json.load(open(f)) for f in [os.path.join(k, 'examples.json') for k in folders] if os.path.exists(f)), [])
    if not any(isinstance(e.get('said'), dict) for e in given):
        import tests
        d['examples'] = tests.make(d, given, folders)
        print(len(d['examples']), 'tests of the past written')
    import finish                                             # what the critics asked of the words and of the order
    finish.main(d)
    json.dump(d, open(out, 'w'), ensure_ascii=False, separators=(',', ':'))
    print(len(d['groups']), 'groups,', len(d['series']), 'series dressed')


if __name__ == '__main__': main(*sys.argv[1:3])
