"""Writes 2026-12.json, the first edition of the register: what we say on 22 December 2026 of questions that close between 2026 and 2036. Run once, then never again: the file is fingerprinted.
Three voices for every question. `ours`: what our rules say, untouched by hand. `simple`: the best simple guess. `hunch`: what a language model thinks after looking at today's numbers.
Where no rule of ours speaks, `ours` is judged and says so."""
import datetime
import hashlib
import json
import math
import os
import numpy as np
import lines
from engine import Data, top_ten
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
ROOT = HERE + '../../../../'
FRONT = ROOT + 'Assets/Resources/Data/frontier/'
DAY = '2026-12-22'
P = [5, 25, 50, 75, 95]
IN = .6745 / 1.6449                                       # where 25 and 75 lie between the middle and the 5 and 95 of a bell
TO = dict(log=(math.log, math.exp), odds=(lambda x: math.log(x / (100 - x)), lambda y: 100 / (1 + math.exp(-y))), plain=(lambda x: x, lambda y: y))


def five(low, mid, high, scale):
    f, b = TO[scale]
    a, m, z = f(low), f(mid), f(high)
    return [b(a), b(m + (a - m) * IN), b(m), b(m + (z - m) * IN), b(z)]


def beside(ours, middle, scale):
    """the simple guess: its own middle, our width"""
    f, b = TO[scale]
    return [b(f(middle) + f(q) - f(ours[2])) for q in ours]


Q = []


def ask(id, family, text, closes, read, settles, how, ours, simple, by, simple_by, hunch=None, scale=None, unit='', now=None, known='', second=''):
    """chance: ours, simple, hunch are numbers from 0 to 1. range: ours is five numbers, simple the middle of the rival, hunch (low, middle, high)."""
    r = 5 if scale is None else 4
    rnd = lambda x: float(f'{x:.{r}g}')
    q = dict(id=id, family=family, text=text, kind='chance' if scale is None else 'range', unit=unit, now=now, closes=closes, read=read, settles=settles, second=second, how=how, known=known, by=by, simple_by=simple_by)
    if scale is None:
        q.update(ours=rnd(ours), simple=rnd(simple), hunch=None if hunch is None else rnd(hunch))
    else:
        q.update(scale=scale, ours=[rnd(x) for x in ours], simple=[rnd(x) for x in beside(ours, simple, scale)], hunch=None if hunch is None else [rnd(x) for x in five(*hunch, scale)])
    Q.append(q)


# ------------------------------------------------------------------ the lines of the engine
A = lines.everything()
CHANGE = 'By change: the value of {y} divided by the value of {b}, both from the edition standing on the day of reading, times {n}.'
LEVEL = 'The number as first printed for {y}. If there is no list for {y}, void.'


def plain(n):
    """four digits, without the notation of computers"""
    return f'{float(f"{n:.4g}"):.10g}'


def line(id, key, year, text, family, settles, read, hunch, scale='log', unit='', by_change=True, k=1.0, closes=None, second='', known='', how=''):
    L = A[key]
    s = lines.say(L, year)
    n = L['now'] * k
    ask(id, family, text, closes or f'{year}-12-31', read, settles, (how or (CHANGE if by_change else LEVEL)).format(y=year, b=L['last'], n=plain(n)), [x * k for x in s['q']], s['simple'] * k, 'engine of round two' + (', started from 2026 (the app starts from 2025)' if L['last'] == 2026 else ''), s['rule'], hunch, scale, unit, [L['last'], float(f'{n:.4g}')], known, second)


WB = 'World Bank, World Development Indicators, '
for c, name, h in [('USA', 'the United States', (350, 353.5, 358)), ('CHN', 'China (without Hong Kong, Macao, Taiwan)', (1384, 1394, 1401)), ('IND', 'India', (1515, 1525, 1532)), ('JPN', 'Japan', (119.2, 119.9, 120.6)), ('RUS', 'Russia, within the borders the source uses,', (140, 142, 143.8))]:
    line(f'people.{c}.2030', 'people.' + c if 'people.' + c in A else 'land_people.' + c, 2030, f'How many people live in {name} in 2030?', 'people', WB + 'SP.POP.TOTL', '2031-09', h, unit='million people', second='UN World Population Prospects, the first revision that treats 2030 as past', known={'USA': 'The World Bank itself says 341.8 for 2025; hence by change.', 'CHN': 'The World Bank itself says 1406.6 for 2025; hence by change.', 'RUS': 'The World Bank itself says 143.5 for 2025; hence by change.', 'JPN': 'The World Bank itself says 123.4 for 2025; hence by change.'}.get(c, ''))
for c, name, y, h in [('USA', 'the United States', 2027, (76500, 78900, 80800)), ('USA', 'the United States', 2030, (77500, 82300, 86500)), ('CHN', 'China', 2030, (28500, 30500, 32000)), ('IND', 'India', 2030, (12000, 13050, 13900)), ('DEU', 'Germany', 2030, (62000, 65700, 69000)), ('JPN', 'Japan', 2030, (47800, 50500, 53000)), ('GBR', 'the United Kingdom', 2030, (53500, 56300, 59000))]:
    line(f'output.{c}.{y}', 'state.' + c, y, f'What does {name} make for each person in {y}, after rising prices?', 'output', WB + 'NY.GDP.PCAP.PP.KD, or its heir in newer prices', f'{y + 1}-09', h, unit='dollars a person, prices of 2021', second='IMF World Economic Outlook, growth of real output per person')
BEA = 'US Bureau of Economic Analysis, GDP by industry, value added as a share of GDP: '
for i, name, codes, h in [('manufacturing', 'making things (without fuel, metals and computers)', 'NAICS 31-33 without 324, 331 and 334', (6.5, 7.15, 8)), ('software', 'software and computer services', 'publishing (511 or its heir) plus computer systems design (5415)', (3, 3.5, 4.2)), ('internet', 'platforms and clouds', 'data processing, hosting, web publishing and other information services (518, 519, or their heirs)', (1.85, 2.35, 3.1)), ('health', 'health and care', 'health care and social assistance (62)', (7.4, 8.1, 8.7)), ('construction', 'building', 'construction (23)', (3.6, 4.2, 4.8)), ('hardware', 'computers and chips made in the United States', 'computer and electronic products (334)', (.92, 1.15, 1.7))]:
    line(f'industry.{i}.2030', 'industry.' + i, 2030, f'How many of every hundred dollars the United States makes in 2030 come from {name}?', 'industries', BEA + codes, '2031-10', h, unit='% of the economy', second='the same line through FRED', known='Today\'s number counts software publishers only; the change is read on all publishing, because no yearly line for software alone is sure.' if i == 'software' else '')
EI = 'Energy Institute, Statistical Review of World Energy, world total: '
WAR = 'The Strait of Hormuz was nearly shut from the end of February 2026; the engine ends in 2025 and does not know it.'
for i, name, y, h, known in [('sun', 'Sun', 2026, (3280, 3380, 3480), 'Ember counted 1,564 for January to June 2026.'), ('sun', 'Sun', 2027, (3650, 3950, 4250), ''), ('sun', 'Sun', 2030, (4900, 5900, 7200), ''), ('sun', 'Sun', 2035, (6500, 9500, 13500), ''), ('wind', 'Wind', 2030, (3500, 3900, 4400), ''), ('coal', 'Coal', 2030, (40500, 45500, 50000), ''), ('oil', 'Oil', 2026, (51500, 53700, 55500), WAR), ('oil', 'Oil', 2030, (52500, 56800, 60000), WAR), ('gas', 'Gas', 2030, (42000, 45000, 48000), WAR), ('nuclear', 'Nuclear', 2030, (8900, 9450, 9950), '')]:
    line(f'energy.{i}.{y}', 'energy.energy.' + i, y, f'How much energy does the world get from {dict(sun="the sun", wind="wind", coal="coal", oil="oil", gas="gas", nuclear="nuclear power")[i]} in {y}?', 'energy', EI + ('electricity from ' if i in ('sun', 'wind') else 'supply of ') + dict(sun='solar', wind='wind').get(i, i), f'{y + 1}-08', h, unit='terawatt-hours', second='Our World in Data, which carries the same review' + ('; Ember, yearly electricity data' if i in ('sun', 'wind') else ''), known=known)
line('tech.solar.2027', 'tech.tech.solar', 2027, 'What does a watt of solar panel cost in 2027?', 'tools', 'IRENA, Renewable Power Generation Costs, module price, as carried by Our World in Data (solar-pv-prices)', '2028-11', (.09, .112, .135), unit='dollars of 2025 a watt')
for y, h in [(2027, (58, 73, 88)), (2030, (38, 55, 76))]:
    line(f'tech.battery.{y}', 'tech.tech.battery', y, f'What does a kilowatt-hour of battery cell cost in {y}?', 'tools', 'Our World in Data, price of lithium-ion battery cells', f'{y + 2}-02', h, unit='dollars of 2024 a kilowatt-hour', second='BloombergNEF, yearly battery price survey, pack price of the year by change since 2024, after inflation', known='BloombergNEF, December 2026: packs rose 5% in the year to $117. The engine ends in 2024 and does not know it.')
for y, h in [(2027, (2198.5, 2500, 4300)), (2030, (2600, 5200, 14000))]:
    line(f'tech.supercomputer.{y}', 'tech.tech.supercomputer', y, f'How fast is the first machine on the TOP500 list of November {y}?', 'tools', 'TOP500, November list, Rmax of number one', f'{y}-12', h, unit='petaflops', by_change=False, k=1e-6, closes=f'{y}-11-30', known='The fastest machine cannot become slower unless it is taken off the list: the engine does not know that.')
line('tech.house.2027', 'tech.tech.house', 2027, 'What does a house in the United States cost in 2027, after rising prices?', 'tools', 'Bank for International Settlements, real house prices, FRED QUSR628BIS, mean of the four quarters', '2028-08', (145, 151.5, 158), unit='2010 = 100', known='Second quarter of 2026: 154.2.')
PEW, NHIS = 'Pew Research Center, National Public Opinion Reference Survey, fact sheet of the year: US adults who ', 'US National Center for Health Statistics, National Health Interview Survey, wireless substitution, mean of the two half-years: adults '
for i, y, text, src, h, sec in [('landline', 2027, 'How many of 100 American adults live in a home with a landline in 2027?', NHIS + 'in homes with a landline', (15, 17, 19.3), ''), ('landline', 2030, 'And in 2030?', NHIS + 'in homes with a landline', (9, 12.5, 17), ''), ('mobile_only', 2030, 'How many of 100 American adults live in a home with only mobile phones in 2030?', NHIS + 'in wireless-only homes', (82.5, 86.5, 90), ''), ('youtube', 2027, 'How many of 100 American adults say in 2027 that they use YouTube?', PEW + 'ever use YouTube', (81.5, 84.2, 87), ''), ('facebook', 2030, 'How many of 100 American adults say in 2030 that they use Facebook?', PEW + 'ever use Facebook', (59, 66, 71.5), ''), ('reddit', 2030, 'How many of 100 American adults say in 2030 that they use Reddit?', PEW + 'ever use Reddit', (24, 31, 39), ''),
                             ('chatgpt', 2027, 'How many of 100 American adults say in 2027 that they have used ChatGPT?', 'Pew Research Center, American Trends Panel: US adults who ever use ChatGPT, or its heir under another name', (46, 51.5, 57), ''), ('chatgpt', 2030, 'And in 2030?', 'Pew Research Center, American Trends Panel: US adults who ever use ChatGPT, or its heir under another name', (50, 62, 74), ''), ('pay_tv', 2027, 'How many of 100 American homes pay for cable or satellite television in November 2027?', 'NTIA Internet Use Survey, Data Explorer, home cable TV subscription, % of households', (33.5, 37.5, 41), '')]:
    line(f'homes.{i}.{y}', 'adopt.adopt.' + i, y, text if not text.startswith('And') else {'landline': 'How many of 100 American adults live in a home with a landline in 2030?', 'chatgpt': 'How many of 100 American adults say in 2030 that they have used ChatGPT?'}[i], 'homes', src, f'{y + 1}-12' if i != 'pay_tv' else '2029-06', h, 'odds', '% of adults' if i != 'pay_tv' else '% of homes', False, second=sec, how=(f'The mean of the two half-years of {y}; if only one is printed, that one.' if src.startswith(NHIS[:30]) else f'The number printed for {y}; if the year has several rounds, the last.') + f' If there is none for {y}, the round nearest to it, at most a year away, the later one if two are equally near; if there is none, void. A new name of the thing or small changes of wording do not void it, a question about something else does.')
line('wealth.top1.2030', 'wealth.money.top1.fed', 2030, 'How much of all American wealth do the richest hundredth own in 2030?', 'wealth', 'Federal Reserve, Distributional Financial Accounts, net worth of the top 1% (FRED WFRBST01134), mean of the year', '2031-04', (25.8, 29.2, 32), 'odds', '% of all wealth', how='By change: the mean of the quarters of {y} divided by the mean of the first three quarters of {b}, both from the edition standing on the day of reading, times {n}.', known='The Federal Reserve set the whole line lower on 18 December 2026 (second quarter: 29.1, not 32.5). Hence by change.', second='World Inequality Database, top 1% share, by change')
for y, h in [(2027, (3250, 3680, 4000)), (2030, (3100, 4300, 5500))]:
    line(f'wealth.billionaires.{y}', 'wealth.money.billionaires', y, f'How many people are on the Forbes list of billionaires of {y}?', 'wealth', "Forbes, World's Billionaires, the number stated when the yearly list comes out", f'{y}-05', h, unit='people', by_change=False, closes=f'{y}-04-30', second='Hurun Global Rich List, by change')

# ------------------------------------------------------------------ shares of the world's power
heg = json.load(open(FRONT + 'hegemony.json'))
names = [m['id'] for m in heg['measures']]
SEVEN = 'the seven shares of 2025 and of 2030, rebuilt from the newest editions of their sources by the rules written in Tools/frontier/research/moat/hegemony.json (`levers`, `how`), and their plain mean; a lever that cannot be rebuilt is left out in both years; with fewer than five it is void'
for land, name, m, text, src, h in [('USA', 'the United States', 'power', 'What part of the world\'s power, by our count of seven levers, does {n} hold in 2030?', SEVEN, (30.5, 33, 35.5)), ('CHN', 'China', 'power', 'What part of the world\'s power, by our count of seven levers, does {n} hold in 2030?', SEVEN, (13, 14.6, 16.2)),
                                 ('USA', 'the United States', 'make', 'What part of all the world makes in 2030 does {n} make, at market exchange rates?', 'IMF, World Economic Outlook of April 2032, NGDPD, land / world', (23.3, 25.6, 28)), ('CHN', 'China', 'make', 'What part of all the world makes in 2030 does {n} make, at market exchange rates?', 'IMF, World Economic Outlook of April 2032, NGDPD, land / world', (15.3, 17.4, 19.6))]:
    row = next(l for l in heg['lands'] if l['id'] == land)['shares'][names.index(m)]
    f = heg['measures'][names.index(m)]['field']
    s, before = row[-1], row[-2]
    w = f['c'] * (5 / 10) ** f['p'] * (s / .05) ** -f['q']
    y = math.log(s / (1 - s))
    ours = [100 / (1 + math.exp(-(y + d * w))) for d in (-f['tail'][9], -f['tail'][5], 0, f['tail'][5], f['tail'][9])]
    ask(f'power.{m}.{land}.2030', 'power', text.format(n=name), '2030-12-31', '2032-05', src, CHANGE.format(y=2030, b=2025, n=plain(100 * s)), ours, 100 * (2 * s - before), 'a share stays as it is (Tools/frontier/build_hegemony.py)', 'the last five years go on', h, 'odds', '% of the world', [2025, round(100 * s, 2)], second='' if m == 'power' else 'World Bank, NY.GDP.MKTP.CD', known='The IMF itself has 16.56 for 2025, without Hong Kong; hence by change.' if (land, m) == ('CHN', 'make') else '')

# ------------------------------------------------------------------ the ten largest
rows = {r['distance']: r for r in top_ten(Data())['rows'] if r['year'] == 2026 and r['list'] == 'world'}
CMC = 'companiesmarketcap.com, the ten largest by market value on the last trading day of the year (each firm\'s table "End of year Market Cap"), state-owned firms included'


def count(odds):
    """how many of independent chances come true: a smooth 5, 25, 50, 75, 95 of 100"""
    p = np.array([1.0])
    for o in odds:
        p = np.convolve(p, [1 - o, o])
    c = np.concatenate([[0], np.cumsum(p)])
    return [float(np.clip(np.interp(x / 100, c, np.arange(len(c)) - .5), 0, len(odds))) for x in P]


TEN = 'Apple, Alphabet, Microsoft, NVIDIA, Amazon, SpaceX, Anthropic, Broadcom, TSMC, Meta'
for d, y, h in [(1, 2027, (7, 8.4, 10)), (5, 2031, (4.3, 6.4, 8.4)), (10, 2036, (2.5, 4.5, 6.6))]:
    r = rows[d]
    ask(f'ten.stay.{y}', 'the ten largest', f'How many of today\'s ten largest firms ({TEN}) are among the ten at the end of {y}?', f'{y}-12-31', f'{y + 1}-01', CMC, 'Count. A firm that merged counts if the merged firm carries on its accounts.', count(r['odds']), r['usual'], 'place, lead and years on the list (laws/engine.py, top_ten), the ten thrown one by one', 'as many as usually stay', h, 'plain', 'of ten', [2026, 10], second='stockanalysis.com, biggest companies', known='' if d > 1 else 'Tenth place depends on the counter today: TSMC or Saudi Aramco.')
for n, name, h in [('Nvidia', 'NVIDIA', .82), ('SpaceX', 'SpaceX', .5), ('Anthropic', 'Anthropic', .5), ('TSMC', 'TSMC', .5), ('Meta (Facebook)', 'Meta', .45)]:
    r = rows[5]
    ask(f'ten.{name.lower()}.2031', 'the ten largest', f'Is {name} among the ten largest firms at the end of 2031?', '2031-12-31', '2032-01', CMC, 'Yes or no. A firm that merged counts if the merged firm carries on its accounts.', r['odds'][r['names'].index(n)], r['usual'] / 10, 'place, lead and years on the list (laws/engine.py, top_ten)', 'the usual share that stays five years', h, second='stockanalysis.com, biggest companies')
ask('ten.newcomer.2036', 'the ten largest', 'Is a firm founded after 2016, other than Anthropic, among the ten largest at the end of 2036?', '2036-12-31', '2037-01', CMC, 'Yes or no. The year in which the business began, not the year of a merger or a listing.', .4, .5, 'judged', 'yes in 2016 and 2026, no in 1996 and 2006 (firms under twenty years old, our reading)', second='stockanalysis.com, biggest companies')

# ------------------------------------------------------------------ gone or bought, kept share, sales
field = json.load(open(FRONT + 'field.json'))['odds']
bases = json.load(open(ROOT + 'Tools/frontier/research/moat/laws.json'))['bases']
nodes = {n['id']: n for n in json.load(open(FRONT + 'chain.json'))['nodes']}
hazard = lambda p: -math.log(1 - p)
five_gone = {r['size']: r['gone'] for r in bases['firms']['recent']['rows'] if r['years'] == 5}


def by_size(usd):
    return 1 - math.exp(-math.exp(np.interp(math.log(max(usd, .01)), [math.log(x) for x in (.3, 3.2, 22, 150)], [math.log(hazard(five_gone[k])) for k in ('under1', '1to10', '10to50', 'over50')])))


GONE = 'Gone or bought: another firm than on 22 December 2026 holds control, or it has merged into a firm that carries on other accounts, or it is broken up or bankrupt and no longer sells. A listing, a new name, or a sale of one part does not count.'
firms = {k: v for k, v in field['firms'].items() if k != 'xai'}     # xAI became a part of SpaceX in February 2026
for id, name, src, h in [('openai', 'OpenAI', 'OpenAI\'s own announcements, or its filings with the SEC once public', .08), ('anthropic', 'Anthropic', 'SEC filings of Anthropic, PBC (CIK 2130357)', .03), ('coreweave', 'CoreWeave', 'SEC filings of CoreWeave (CIK 1769628)', .35), ('mistral', 'Mistral', 'Mistral\'s own announcements and the French company register', .28), ('intel', 'Intel', 'SEC filings of Intel (CIK 50863)', .12)]:
    ask(f'gone.{id}.2031', 'firms that vanish', f'Is {name} gone or bought by the end of 2031?', '2031-12-31', '2032-02', src, GONE, firms[id]['gone'][2], by_size(nodes[id]['usd']), 'size, money coming in or going out, years of losses, moat (build_field.py)', 'firms of its size, nothing else known', h, second='reports of Reuters or Bloomberg')
every = [v['gone'][2] for v in firms.values()]
ask('gone.count.2031', 'firms that vanish', f'How many of the {len(firms)} firms of our Tree are gone or bought by the end of 2031?', '2031-12-31', '2032-02', 'the filings and announcements of each: ' + ', '.join(sorted(firms)), GONE + ' Units of a firm (Zeiss SMT) count when they change owner.', count(every), sum(by_size(nodes[k]['usd']) for k in firms), 'the sum of the single chances', 'firms of their size, nothing else known', (.3, 1.9, 4.6), 'plain', 'firms', [2026, 0])
change = next(r for r in bases['margins']['byStart']['rows'] if r['size'] == 'over $10bn' and r['start'] == 'over 30' and r['years'] == 5)['change']
for id, name, when, now, h in [('nvidia', 'NVIDIA', 'the year to January 2031', 60.4, (30, 50, 64)), ('microsoft', 'Microsoft', 'the year to June 2031', 46.8, (37, 44.5, 50)), ('visa', 'Visa', 'the year to September 2031', 61.2, (50, 61, 67)), ('tsmc', 'TSMC', '2030', 50.8, (40, 51, 59)), ('meta', 'Meta', '2030', 41.4, (20, 33, 43))]:
    y = {'nvidia': '2031-01-31', 'microsoft': '2031-06-30', 'visa': '2031-09-30'}.get(id, '2030-12-31')
    ask(f'kept.{id}', 'what giants keep', f'How much of each hundred dollars of sales does {name} keep after its running costs in {when}?', y, '2031-04' if y < '2031-02' else '2031-12', 'its yearly report (20-F, IFRS)' if id == 'tsmc' else 'its yearly report (10-K)', 'Operating income divided by sales.', [now + 100 * change[i] for i in (0, 2, 3, 4, 6)], now, 'how margins over 30 of firms over $10bn moved in five years, 191 cases (laws.json, bases.margins)', 'it keeps what it keeps today', h, 'plain', '% of sales', [2026 if id in ('microsoft', 'visa') else 2025, now], second='SEC data interface (XBRL)', known={'nvidia': 'The four quarters to October 2026: 66.1.', 'tsmc': 'The four quarters to September 2026: 58.', 'meta': 'The four quarters to September 2026: 32.9.'}.get(id, ''))
grow = next(r for r in bases['firms']['afterGrowth']['rows'] if r['size'] == 'over10' and r['before'] == 'very fast (over 30%)' and r['years'] == 5)['times'] if any(r.get('before') == 'very fast (over 30%)' for r in bases['firms']['afterGrowth']['rows']) else None
if grow is None:
    raise SystemExit(sorted({(r['size'], r['before']) for r in bases['firms']['afterGrowth']['rows']}))
usual = next(r for r in bases['firms']['recent']['rows'] if r['size'] == 'over50' and r['years'] == 5)['times']
ask('sales.nvidia.2032', 'what giants keep', 'How many times as large are NVIDIA\'s sales in the year to January 2032 as in the year to January 2027, after rising prices?', '2032-01-31', '2032-04', 'NVIDIA, 10-K; US consumer prices (CPI-U)', 'Sales divided by sales, divided by the rise of the mean of the consumer prices of the twelve months.', [grow[i] for i in (0, 2, 3, 4, 6)], usual[3], 'firms over $10bn that had just grown by more than 30% (laws.json, bases.firms.afterGrowth)', 'firms of its size, nothing else known', (.6, 1.5, 2.8), 'log', 'times', [2027, 1])

# ------------------------------------------------------------------ holds: do deep moats hold longer than shallow ones?
moat = {m['id']: m for m in json.load(open(FRONT + 'moats.json'))['moats']}
SC, TF = 'StatCounter Global Stats, November 2031, worldwide: ', 'TrendForce, first release for the third quarter of 2031: '
HOLD = [  # id, who, of what, today's lead and how it is counted, source, hunch
    ('asml', 'ASML', 'the machines that print chips with extreme light', 100, 0, 'nobody', 'the yearly report of ASML and the reports of any rival; counted are scanners delivered to factories that make chips for sale', .03, ''),
    ('google', 'Google', 'web searches', 91.08, 4.68, 'Bing', SC + 'search engines, all platforms', .15, ''),
    ('airbus', 'Airbus', 'the big jets that Airbus and Boeing deliver', 56.9, 43.1, 'Boeing', 'Airbus and Boeing, deliveries of the whole year 2031', .5, 'January to November 2026: 55.5 against 44.5.'),
    ('tsmc', 'TSMC', 'chips made to order', 74, 5.4, 'Samsung', TF + 'foundries, share of revenue', .07, ''),
    ('arm', 'Arm', 'the main chips of smartphones', 99, 1, 'any other kind', 'the yearly report of Arm for the year to March 2032; if it is silent, any counter of phone processors by kind', .03, "Arm's own count."),
    ('microsoft', 'Microsoft', 'desktop computers', 76, 16.1, 'Apple', SC + 'desktop operating systems, Windows against OS X and macOS added together', .12, ''),
    ('visa', 'Visa', 'card purchases on the worldwide networks', 40.76, 25.37, 'Mastercard', 'Nilson Report of June 2032, purchase transactions of 2031: Visa\'s share, and Mastercard\'s own count divided by the same total; the rival is Mastercard, UnionPay is left out then as today', .15, 'UnionPay may be second; its number is not free to read. The free page breaks off before it says of what 40.76 is the share; we take it for purchases.'),
    ('spacex', 'SpaceX', 'the mass put into orbit', 80, 9.7, "China's state rockets", 'BryceTech, orbital launches in 2031, mass by provider; SpaceX\'s yearly report', .2, '80 is a floor told by the firm; another counter has 77 for 2026 so far.'),
    ('nvidia', 'NVIDIA', 'AI computing power sold', 63, 25, 'Google', 'Epoch AI, AI chip market share by designer, third quarter of 2031 as shown on the day of reading', .5, 'An estimate, not a count.'),
    ('catl', 'CATL', "the world's electric car batteries", 38.4, 15.6, 'BYD', 'SNE Research, January to October 2031', .3, ''),
    ('samsung', 'Samsung', 'main memory', 37.8, 28.7, 'SK hynix', TF + 'DRAM, share of revenue', .6, ''),
    ('amazon', 'Amazon', 'rented computers', 26, 19, 'Microsoft', 'Synergy Research, cloud infrastructure services, third quarter of 2031', .65, 'Whole points only.'),
    ('eli-lilly', 'Eli Lilly', 'American prescriptions against obesity', 60, 40, 'Novo Nordisk', "Eli Lilly's report on the third quarter of 2031, its share of all American prescriptions of these drugs (incretins) against obesity, a share told in words taken as its number; all the rest counts as the rival, as today; Novo Nordisk's report only if it gives the same measure", .55, 'The rest is counted as Novo Nordisk\'s.'),
    ('intel', 'Intel', 'x86 server chips', 64.5, 35.5, 'AMD', 'Mercury Research, third quarter of 2031, all x86 server processors, units (the headline count, not Xeon SP and EPYC alone), as carried by the trade press', .8, ''),
    ('sk-hynix', 'SK hynix', 'stacked memory for AI chips', 44, 35, 'Samsung', 'Counterpoint Research, HBM revenue, third quarter of 2031, first release', .65, 'Another counter thinks Samsung already leads.'),
    ('openai', 'OpenAI', 'visits to AI chat sites', 55.6, 23.6, 'Google', 'the first shares of visits to AI chat sites that Similarweb gives for November 2031; if none, its visits to chatgpt.com and gemini.google.com, their difference as a part of their sum (today 40 of 100; lost if under 20)', .8, ''),
    ('anthropic', 'Anthropic', 'what firms pay for AI models', 55, 31, 'OpenAI', 'Menlo Ventures, State of Enterprise AI 2031, or its heir', .75, 'Counted by one of its investors.')]
same = {y: float(np.mean([1 - 2 ** (-y / moat[h[0]]['years']) for h in HOLD])) for y in (2, 5)}
HALF = 'Yes if, in the figures named under `settles`, the lead (its share minus that of the strongest rival, whoever that is then; where `settles` names the rival or the measure, that one) is less than half of today\'s {l:.4g} points, or gone. If the source has ended, the next best count of the same thing; if there is none, void.'
for id, who, what, share, second, rival, src, h, known in HOLD:
    tau = moat[id]['years']
    ask(f'hold.{id}.2031', 'holds', f'Has {who} lost at least half of its lead in {what} by the end of 2031? {"In 2025" if id in ("airbus", "visa", "spacex") else "Today"} {share:g} of 100 against {second:g} ({rival}).', '2031-12-31', '2032-07', src, HALF.format(l=share - second), 1 - 2 ** (-5 / tau), same[5], f'the judged years of its moat, {tau:g}, read as a time in which half of a lead is gone (rule R3)', 'the same chance for all seventeen, the mean of ours: so only their order is tested here, their height in hold.count.2028', h, now=[2025 if id in ('airbus', 'visa', 'spacex') else 2026, round(share - second, 2)], known=known)
ask('hold.count.2028', 'holds', 'How many of the seventeen leads asked about in the questions hold.*.2031 have lost at least half by the end of 2028?', '2028-12-31', '2029-07', 'the seventeen sources, for 2028', 'Count the holds of which this is true: in the same figures three years earlier than those named there the lead is less than half of today\'s, by the rule and the numbers given in each question on 2031, or gone. If fewer than twelve can be read, void; if one to five cannot, their number is filled up in proportion.', count([1 - 2 ** (-2 / moat[h[0]]['years']) for h in HOLD]), 17 / 4, 'the judged years of the moats', 'one in four (our estimate)', (2, 5, 8.5), 'plain', 'of seventeen', [2026, 0])

# ------------------------------------------------------------------ hard times, shares
said = json.load(open(FRONT + 'predict.json'))
odds = {e['id']: e['now'] for e in said['events']}
NBER = 'National Bureau of Economic Research, Business Cycle Dating Committee'
for id, m, y, h in [('recession12.new', 'December 2026 to November 2027', 2027, .24), ('recession24.new', 'December 2026 to November 2028', 2028, .4)]:
    ask(f'recession.{y}', 'hard times', f'Is any month from {m} a month of recession in the United States?', f'{y}-11-30', f'{y + 2}-06', NBER, 'Yes if the committee has dated a recession that covers one of these months; it runs from the month after the peak to the month of the trough, as in USREC. If it has said nothing by the day of reading, no.', odds[id]['odds'] / 100, odds[id]['usual'] / 100, 'long against short loans, and people without work', 'as often as in the past', h, second='FRED, USREC')
SH = 'Robert Shiller, ie_data.xls: real total return of US shares, monthly'
for id, y, h in [('fall3', 2029, .2), ('fall5', 2031, .32), ('fall10', 2036, .5)]:
    ask(f'shares.fall.{y}', 'hard times', f'Do US shares, with dividends and after rising prices, stand 30% or more below January 2026 in any month from February 2026 to January {y}?', f'{y}-01-31', f'{y}-04', SH, 'Yes if the lowest month is at or under 70% of January 2026.', odds[id]['odds'] / 100, odds[id]['usual'] / 100, 'how dear shares are, and how they rose', 'as often as in the past', h, second='S&P 500 with dividends, divided by US consumer prices')
r = said['shares']['line'][-1]
assert r[0] == 2026
w = 1.6449 / 1.2816
ask('shares.gain.2036', 'hard times', 'How much do US shares gain a year from January 2026 to January 2036, with dividends and after rising prices?', '2036-01-31', '2036-04', SH, 'The yearly gain that leads from the first to the last month.', [r[1] - (r[1] - r[2]) * w, r[1] - (r[1] - r[2]) * .5263, r[1], r[1] + (r[3] - r[1]) * .5263, r[1] + (r[3] - r[1]) * w], r[4], 'the usual gain, less when shares are dear', 'the average of the past', (-3, 3.8, 10), 'plain', '% a year', [2026, r[5]], known='Today: the gain a year of the last ten years.')

# ------------------------------------------------------------------ the pushes of our time: no rule of ours says how long a push lasts, so these are judged
J = 'judged'
STILL = 'nothing changes'


def push(id, text, closes, read, settles, how, ours, simple, simple_by, scale=None, unit='', now=None, second='', known=''):
    ask('push.' + id, 'pushes', text, closes, read, settles, how, five(*ours, scale) if scale else ours, simple, J, simple_by, None, scale, unit, now, known, second)


push('plug-cars.2030', 'How many of 100 new cars sold in the world in 2030 have a plug?', '2030-12-31', '2031-07', 'IEA, Global EV Outlook 2031: share of electric cars (battery and plug-in hybrid) in sales', 'The number as first printed for 2030.', (32, 43, 56), 40, 'the last pace goes on (22 in 2024, 25 in 2025)', 'odds', '% of new cars', [2025, 25], 'EV Volumes or Rho Motion', 'First half of 2026: 24; the IEA expects 29 for the year.')
push('slimming.2027', 'How many of 100 American adults say in 2027 that they take a slimming drug?', '2027-12-31', '2028-02', 'Gallup, National Health and Well-Being Index: currently taking it for weight loss', 'The number as first published in the last release of 2027.', (10, 13.3, 17.5), 11, STILL, 'odds', '% of adults', [2026, 11], 'if Gallup publishes none in 2027: KFF Health Tracking Poll, its last share of 2027 divided by 12, times 11', 'Gallup set its earlier numbers lower in September 2026.')
push('tariff.2027', 'How much customs duty does the United States take on each hundred dollars of imports in 2027?', '2027-12-31', '2028-03', 'US Treasury, monthly statement, gross customs receipts; Census, imports for consumption', 'Receipts of the twelve months January to December 2027 divided by imports of goods in the same months, before refunds.', (5, 7.6, 11), 7.07, STILL + ' since August 2026', 'log', '% of imports', [2026, 7.07], 'Yale Budget Lab, the same ratio')
push('oil-price.2027', 'What does a barrel of Brent oil cost on average in 2027?', '2027-12-31', '2028-01', 'US Energy Information Administration, Brent spot price, mean of the twelve months (FRED MCOILBRENTEU)', 'As printed.', (56, 80, 116), 92.01, 'the price of 21 December 2026', 'log', 'dollars', [2026, 92.01], 'World Bank Pink Sheet')
push('hormuz.2027', 'How much oil passes the Strait of Hormuz each day in November 2027?', '2027-11-30', '2028-02', 'IEA, Oil Market Report of December 2027; that of January 2028 only if the first gives no number for November', 'Crude and products, as printed. Before the war about 20.', (6, 16, 21), 11.8, STILL, 'plain', 'million barrels a day', [2026, 11.8], 'EIA, Short-Term Energy Outlook, fourth quarter of 2027')
push('arms.2026', 'How much more does the world spend on arms in 2026 than in 2025, after rising prices?', '2026-12-31', '2027-05', 'SIPRI, Trends in World Military Expenditure 2026 (April 2027)', 'The change as first printed.', (2, 6.3, 12), 2.9, 'as much more as the year before', 'plain', '%', [2025, 2.9], 'IISS Military Balance')
push('capex.2027', 'How much do Amazon, Alphabet, Meta and Microsoft together pay for buildings and machines in 2027?', '2027-12-31', '2028-02', 'their reports: purchases of property and equipment (Amazon gross; Meta with finance leases, as it prints them; Microsoft its additions to property and equipment paid in cash, the four quarters from January to December)', 'The sum.', (610, 880, 1200), 700, 'as much as planned for 2026 (about 220, 200 and 140, and 140 in cash for Microsoft: our sum)', 'log', 'billion dollars', [2025, 378.5], '', 'Amazon and Alphabet said they will pay more in 2027 than in 2026; Meta and Microsoft gave no number.')
push('nvidia-china.2028', 'Does NVIDIA report that it shipped an AI chip for data centres to customers in mainland China in any quarter that ends in 2028?', '2028-12-31', '2029-03', 'NVIDIA, 10-K and 10-Q', 'Yes if one of these filings says in words that a data-centre AI chip was shipped or sold to customers in mainland China in such a quarter. The line of sales to China alone is not enough; silence is no.', .4, .1, 'it stopped in November 2026 and asks for no licence; one in ten for a change')
push('warmest.2027', 'Is 2027 the warmest year measured?', '2027-12-31', '2028-02', 'Copernicus, Global Climate Highlights 2027 (ERA5)', 'Yes if its mean is above that of every earlier year in the same edition. In a printed tie the rank that Copernicus gives decides; if it calls them equal, no.', .82, .3, 'since 1980 about three years in ten set a record (our estimate)', known='November 2026 was the first month more than two degrees above the time before industry.')
push('truce.2027', 'Are both suspensions, China\'s of its export controls of 9 October 2025 and the American one of the rule on daughter firms, still in force at the end of 2027?', '2027-12-31', '2028-01', 'China\'s Ministry of Commerce; US Federal Register (Bureau of Industry and Security)', 'Yes if all six Chinese measures of that day and the American rule are suspended or have been given up.', .6, .5, 'after a kindness the next answer is a blow half the time (round two)', known='Both run until 10 January 2027; on 17 December China said they will be made longer.')
push('taiwan.2031', 'Do the insurers of London list the waters of Taiwan as dangerous at any time before the end of 2031?', '2031-12-31', '2032-01', "Lloyd's Market Association, Joint War Committee, listed areas (JWLA)", 'Yes or no.', .13, 1 / 6, 'never in the four spans of five years since 2006, so one in six')

ids = [q['id'] for q in Q]
assert len(set(ids)) == len(ids)
out = dict(edition='2026-12', locked=DAY, levels=P, note='What we said on the day of locking. Never edited. What came is written in outcomes.json, beside it. `ours`: the rule named in `by`, untouched by hand; where `by` is `judged`, no rule of ours speaks and `ours` is an opinion. `simple`: the best simple guess, in ranges with our width around its own middle. '
           '`hunch`: Claude Opus 5.6, a language model made by Anthropic, after looking at the numbers of the day; it is an interested party wherever Anthropic or its rivals are asked about. Questions hang together (oil and gas, the ten largest, the seventeen holds): count families, not questions. '
           'How to settle: `settles` decides alone. The day of reading is the last day of the month in `read`; a number that comes later is read on the day it comes, up to twelve months later (recessions: no waiting). Only then does `second` count, by change from its own value of the same base year where its level differs; '
           'if that is missing too, void. Where `how` says otherwise, `how` goes first.', questions=Q)
if __name__ == '__main__':
    path = HERE + '2026-12.json'
    if os.path.exists(path[:-5] + '.sha256'):
        raise SystemExit('locked: this edition has a fingerprint and is not written again')
    json.dump(out, open(path, 'w'), indent=1, ensure_ascii=False)
    print(len(Q), 'questions')
