"""Writes predict.json for the app from results.json (made by backtest.py), with the ten examples in it (examples.py). Run: python3 export.py
Everything a viewer can read is plain English. Lists of numbers follow the group's `distances`."""
import json
import math
import os
import re
from engine import Data, H, HERE
import engine

LIMIT = 1.5e6
LUCKY = 4                                                 # a cause is proven only if at most so many of 99 meaningless copies are worth as much (see backtest.py)
BEA = ('US Bureau of Economic Analysis, GDP by industry, 1947 to 2025 (as gathered in the app, Assets/Resources/Data/economy/industries.json)', 'https://www.bea.gov/data/gdp/gdp-industry', '2026-11-25')
ENDED = {'SUN': 1990, 'YUG': 1990, 'CSK': 1990}          # states that ended: no casts after this year
ORDER = ['industry', 'industry_size', 'state', 'total', 'land', 'land_total', 'land_people', 'tech', 'adopt', 'energy', 'wealth', 'billionaires']      # groups whose lines are in the file
ALSO = {'people': 'The 51 states. The app has no room for their lines, so only their score is here: people of a state are its whole output divided by its output per person. The 20 lands have lines of their own.',
        'people_register': 'The 22 states that write down every birth and death, so their yearly numbers are real counts. This is the harder and fairer test.',
        'people_census': 'The 29 other states. Between two countings of all people, their yearly numbers were filled in afterwards as a smooth curve. A smooth curve is easy to foresee, so this score is too good.',
        'industry_1950': 'The same economy in 19 lines that a person of 1950 could have listed: software and law inside other office work, the internet inside media, computers inside factories, banks and insurers inside finance.',
        'tech_all': 'All 87 records of technology that the rule learns from, not only the 25 the app shows. The others are mostly prices of plain goods, which move less.'}
NAMES = {'industry': 'Industries, share of economy', 'industry_size': 'Industries, size', 'state': 'States, output per person', 'total': 'States, whole output', 'people': 'States, people',
         'land': 'Lands, output per person', 'land_total': 'Lands, whole output', 'land_people': 'Lands, people', 'tech': 'Technologies', 'adopt': 'Things in American homes',
         'energy': 'World energy by source', 'wealth': 'Wealth of the richest 1%', 'billionaires': 'Billionaires', 'people_register': 'People, 22 states that count every year', 'people_census': 'People, 29 other states',
         'industry_1950': 'Industries as listed in 1950', 'tech_all': 'Technologies, all 87 records'}


def sig(x, d=3):
    if x is None or not math.isfinite(x):
        return None
    if x == 0:
        return 0
    y = float(f'{x:.{d}g}')
    return int(y) if y == int(y) and abs(y) < 1e15 else y


def one(x, d=1):
    if x is None:
        return None
    y = round(x, d)
    return int(y) if y == int(y) else y


def line_id(gid, id):
    return id if gid in ('tech', 'adopt', 'energy') else f'{gid}.{id}'


def cast_row(q, gid=None):
    """one forecast as the app shows it: three digits; five where the wide range is narrower than 2% (people a few years ahead); two for the edges where the upper one is more than three times the lower one"""
    a = {'from': q['start']}
    if q['known'] != q['start']:
        a['known'] = q['known']
    if q['drawn']:
        a['drawn'] = True
    fine = [5 if 0 < hi < 1.02 * lo else 3 if hi <= 3 * lo else 2 for lo, hi in zip(q['lo80'], q['hi80'])]
    a.update({n: [sig(z, max(d, 3) if n == 'mid' else d) for z, d in zip(q[n], fine)] for n in ('mid', 'lo80', 'hi80', 'lo50', 'hi50')})
    a['why'] = [one(z, 1) if abs(z) < 10 else one(z, 0) if abs(z) < 1000 else sig(z) for z in q['why']]
    return a


# ---------------------------------------------------------------- what the test says, in words made by rule
RIVAL = dict(still='nothing changes', trend='the last pace goes on', half='half the last pace goes on', usual='all grow at the usual pace of the group')
# which way each cause should push by its reason (+1 up, -1 down, 0 the reason leaves it open)
SHOULD = {'industry': dict(own=1, size=-1, price=0, wants=1), 'state': dict(own=1, gap=1, work=1, towork=1, invest=1, school=1, open=1),
          'people': dict(own=0, turn=1, births=1, young=1, old=-1, rich=0), 'tech': dict(own=0, life=1, chance=1, made=1), 'adopt': dict(own=1, full=-1, fall=-1, age=-1),
          'energy': dict(own=1, turn=1, size=-1, price=-1), 'wealth': dict(own=1, high=-1, cape=-1, gains=1)}
RULE = {'industry_size': 'industry', 'total': 'state', 'land': 'state', 'land_total': 'state', 'land_people': 'people', 'billionaires': 'wealth'}


def proven(c, gid, J, id=None):
    """Is this cause (or, id 'all', are all causes together) more than luck? The range lies above zero, at most 4 of 99 copies are as good,
    and a group that only borrows a rule needs the proof in the group that the rule was made for."""
    if c['worth'] is None or c['low'] is None or c['low'] <= 0 or (c.get('copies') or 0) > LUCKY:
        return False
    p = RULE.get(gid)
    if p and gid != 'billionaires':
        q = J[p]['together'] if id == 'all' else next((x for x in J[p]['causes'] if x['id'] == c['id']), None)
        return q is None or proven(q, p, J)               # a cause that only the borrowing group has (more people, the whole economy) stands for itself
    return True


def found(c, gid, W, J):
    """what the test says about a cause: does it help, and does it push the way its reason says"""
    if c['worth'] is None:
        return None, 'It only makes the parts fit together.'
    if c['low'] is None:
        t = 'The past is too short to tell whether it helps.'
    elif proven(c, gid, J):
        t = 'It helps.'
    elif c['high'] < 0 and c['worth'] < -0.5:
        t = 'It seems to mislead: the forecast is better without it.'
    else:
        t = 'It adds nothing that we can prove.'
    rule = RULE.get(gid, gid)
    ids = [x['id'] for x in W[1][rule]]
    if c['id'] not in ids or c['id'] == 'usual':
        return None, t
    w = W[0][rule][1][H.index(10)][ids.index(c['id'])]          # weight in 2025, ten years ahead, for one usual step
    if w is None or w != w:
        return None, t
    w = w * (25 if rule == 'adopt' else 100)
    want = SHOULD[rule].get(c['id'], 0)
    if want and abs(w) >= 0.1 and w * want < 0:
        t = t[:-1] + ', and today it pushes the other way than the reason says.'
    return sig(w, 2), t


def verdict(j, gid, J):
    """a few plain sentences, made by rule from the scores"""
    s = j['scores']
    h = '10' if '10' in s else list(s)[-1]
    q = s[h]
    u = ' points' if j['points'] else '%'
    t = f"{h} years ahead half of the misses are smaller than {one(q['miss_causes'])}{u} (if nothing changes: {one(q['miss_still'])}{u}, if the last pace goes on: {one(q['miss_trend'])}{u}). "

    def size(b):
        a = f"{abs(round(b[0]))}% {'smaller' if b[0] > 0 else 'larger'}" if round(b[0]) else 'just as large'
        return a, ' (too few years to be sure)' if b[1] is None else ' (hardly luck)' if b[1] * b[2] > 0 else ' (that may be luck)' if round(b[0]) else ''
    best = q['best_simple']
    a, luck = size(q['better_still'])
    t += f"""On average our misses are {a} {'as' if a[0] == 'j' else 'than'} with "nothing changes"{luck}{', which is the best simple guess here' if best == 'still' else ''}. """
    if best != 'still':
        a, luck = size(q['better_best'])
        t += f'Against the best simple guess, "{RIVAL[best]}", they are {a}{luck}. '
    c = q['lower'][2]
    if c is not None and abs(c - 50) >= 12:
        t += f"Since 1990 it has said too {'much' if c > 50 else 'little'}: {one(c, 0)} of 100 came lower. "
    w = j['together']
    if w['low'] is None:
        t += 'There are too few years to say what the causes are worth.'
    elif proven(w, gid, J, 'all'):
        t += f"The causes help: with its own pace alone the misses would be {one(w['worth'], 0)}% larger."
    elif w['high'] < 0:
        t += 'The causes make it worse: its own pace alone does better.'
    else:
        t += 'Beyond its own pace, the causes add nothing that we can prove.'
    return t


def bad_years(s):
    """The worst ten years for the wide range: how many of 100 fell inside, and the first of these years.
    None where the bad years hold too few forecasts to be counted: then those that can be counted look better than the average."""
    w = s['worst80']
    return w if w and w[0] <= s['inside80'] else None


def scores(j, gid, J):
    s = j['scores']
    ks = list(s)
    col = lambda k, d=1: [one(s[h].get(k), d) for h in ks]
    b = lambda k: [None if s[h][k] is None else [one(v, 0) for v in s[h][k][:3]] for h in ks]
    return dict(unit=j['unit'], missUnit='points' if j['points'] else '%', distances=[int(h) for h in ks], trials=sum(s[h]['trials'] for h in ks), trialsAt=[s[h]['trials'] for h in ks],
                since=min(s[h]['first'] for h in ks), best=[min(('causes', 'paceOnly', 'trend', 'still', 'half', 'usual'), key=lambda k: s[h]['mean_' + dict(paceOnly='pace').get(k, k)]) for h in ks],
                miss=col('miss_causes', 2), still=col('miss_still', 2), trend=col('miss_trend', 2), half=col('miss_half', 2), usual=col('miss_usual', 2), paceOnly=col('miss_pace', 2),
                inside80=col('inside80', 0), inside50=col('inside50', 0), inside80Plan=col('inside80_plan', 0), inside50Plan=col('inside50_plan', 0), worst80=[(w := bad_years(s[h])) and [one(w[0], 0), w[1]] for h in ks],
                wide80=[sig(s[h]['span80'], 3) for h in ks], cameLower=[one(s[h]['lower'][2], 0) for h in ks], direction=col('direction', 0), directionAnyway=col('usual_direction', 0), winners=col('winners', 2),
                betterThanStill=b('better_still'), betterThanTrend=b('better_trend'), bestSimple=[s[h]['best_simple'] for h in ks], betterThanBest=b('better_best'), verdict=verdict(j, gid, J))


def group(j, W, J):
    gid = j['id']
    cz = []
    for c in j['causes']:
        w, t = found(c, gid, W, J)
        cz.append(dict(id=c['id'], name=c['name'], says=c['says'], worth=one(c['worth']), low=one(c['low']), high=one(c['high']), proven=proven(c, gid, J), copiesAsGood=c.get('copies'), strength=w, found=t))
    ten = {Y: x[H.index(10)] for Y, x in j['best_then'].items() if x[H.index(10)]}
    return dict(id=gid, name=NAMES[gid], **scores(j, gid, J), bestThenTen={Y: dict(causes='causes', pace='paceOnly').get(k, k) for Y, k in ten.items()}, knowsTooMuch=KNOWS[RULE.get(gid, gid) if gid in ('industry_size', 'total') else gid],
                causes=cz, causesTogether=[one(j['together'][k]) for k in ('worth', 'low', 'high')], causesProven=proven(j['together'], gid, J, 'all'))


# ---------------------------------------------------------------- texts
KNOWS = {
 'industry': ['The list of industries is of today. In 1950 nobody would have counted software or internet firms by themselves. With 19 lines that a person of 1950 could have listed the score is about the same.',
              'Eleven lines before 1963, and software and media between a few counted years, were drawn in afterwards. Forecasts that start there are marked "drawn" and are not counted.'],
 'state': ['How rich one country looks beside another is counted in prices of 2021.', 'In 29 of the 51 states the number of people between two countings was filled in afterwards.', 'The 51 states were picked by their size in 1960.'],
 'land': ['The 20 lands are put together from the members they have today.', 'How rich one land looks beside another is counted in prices of 2021.'],
 'land_total': ['The 20 lands are put together from the members they have today.', 'How rich one land looks beside another is counted in prices of 2021.'],
 'land_people': ['The 20 lands are put together from the members they have today.', 'In most lands the number of people between two countings was filled in afterwards as a smooth curve, which is easy to foresee.'],
 'tech': ['We know these technologies because they lived. Records of failures are kept less well.'],
 'adopt': ['Most of these things sold well. Things that nobody bought are seldom counted.'],
 'energy': ['These are the ten sources on the list of today. A source that never grew would not be on it.'],
 'wealth': ['The shares of the richest were worked out decades later from old tax papers. Nobody could read these lines at the time.'],
 'billionaires': ['There are only two lines, and they began in good years.']}
KNOWS_ALL = ["All numbers are today's corrected ones. People of the time saw rougher ones, and saw them later.",
             'The causes were chosen by somebody who knows how history went. So each cause is weighed by the past alone, and may come out at nothing.']

WHY_MISS = {
 'oil-1973': 'The engine says the stores last. In truth the price rose four times, and that hit buyers who still got oil. The engine knows no prices.',
 'oil-1979': 'The engine says the stores last. In truth fear made everybody fill up, and the price more than doubled. The engine knows neither fear nor prices.',
 'kobe-1995': 'Right in size, by luck: output fell at once and was back in two months. The engine thought the stock would last two months and the fall come after.',
 'taiwan-1999': 'Right that nothing was lost: the stop was shorter than the stock.',
 'telecom-2001': 'Nearly right: the buyers had built far too much and stopped buying, and the makers lost it all.',
 'airtravel-2001': 'Too much: plane makers had years of orders in hand, so the fall reached them late and softened.',
 'housing-2008': 'Nearly right: the makers lost what the builders no longer bought.',
 'rareearths-2010': 'Right that nothing was lost: stocks, thrift and smugglers filled the gap.',
 'japan-2011': 'Too little: one missing part stops a whole car, so output fell more than the supply of parts.',
 'thaifloods-2011': 'Right that little was lost: stocks lasted nearly to the end.',
 'oilrigs-2015': 'Nearly right: the makers lost what the drillers no longer ordered.',
 'pandemic-2020': 'Far too much: people stopped flying, but plane makers went on building what had been ordered.',
 'huawei-2020': 'Nearly right: the stock ran out and nobody else could make the chips.',
 'carchips-2021': 'No fair test: the loss was worked out from the cars that were not built. Even so the engine says too little, because one missing chip stops a whole car.',
 'suez-2021': 'Right that nothing was lost: six days are shorter than the stock on the shelves.',
 'grain-2022': 'Right that nothing was lost: stores and other sellers filled the gap, at a higher price.',
 'gas-2022': 'A little too much: people and plants saved gas, and the winter was mild.',
 'graphicscards-2022': 'Far too little: shops were full of cards, so orders fell much more than sales did.',
 'redsea-2024': 'Right that nothing was lost: there was another road, only longer.',
 'fluids-2024': 'Too much: fluid saved from the flood, bags from abroad and careful use carried the hospitals.',
 'magnets-2025': 'Far too much: makers lived on what they had in store, and the licences came slowly but in time.',
 'hormuz-2026': 'Right for rich buyers, who had stores. Poorer buyers in Asia had to save, and this row does not show them.'}


MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']
PLAIN = dict(lost='supply lost', months='how long', stock='stock', others='what others replace', need='need')
WORDS = dict(miss='Half of all misses are smaller than this, half are larger. Saying twice the true number and saying half of it are both a miss of 100%.', still='The same, if we say that nothing changes.', trend='The same, if we say that the last pace goes on.',
             half='The same, if we say that half of the last pace goes on.', usual='The same, if we say that everything grows at the usual pace of its group.',
             paceOnly='The same for our rule with its own pace as the only cause.', inside80='How many of 100 true values fell into the wide range. It should be 80.', inside50='How many of 100 fell into the narrow range. It should be 50.',
             inside80Plan='The same with the rule for ranges as we first planned it. We changed that rule after the first test: 51 states that miss together in one bad year had been counted as 51 cases.', inside50Plan='The same for the narrow range.',
             worst80='The worst ten years for the wide range: how many of 100 fell inside, and the year these ten began. It shows how much a range can fail when times change. Empty where the bad years hold too few forecasts to be counted.',
             wide80='How wide the wide range usually is: its upper edge divided by its lower edge (for homes: the points between them). At 10 it says almost nothing.',
             best='Who had the smallest average miss at this distance over the whole test. Nobody could know that at the time.', bestThenTen='Who had missed least ten years ahead so far, as far as one could know in that year.',
             bestSimple='The best of the four simple guesses at this distance, picked after the test. So it is a hard rival.', betterThanBest='How many % smaller our average miss is than that of the best simple guess, then the lowest and the highest value the test allows (90 of 100). If both are on one side of zero it is hardly luck. Below 0 the simple guess is better.',
             cameLower='How many of 100 true values came lower than we said, for forecasts made since 1990. 50 is fair, more means that we say too much.',
             direction='How often up or down was right, in %.', directionAnyway='How often the more common of the two came anyway, in %.', winners='How well we put the lines in order, fastest first. 1 is perfect, 0 is chance.',
             better='How many % smaller the average miss is, then the lowest and the highest value the test allows (90 of 100). No range where fewer than three separate stretches of time can be compared.', worth='How many % larger the average miss gets when this cause is left out. Below 0 the cause does harm.',
             proven='True only if the worth of the cause is above zero over its whole range and at most 4 of 99 meaningless copies are worth as much. Groups that borrow their rule (sizes, whole output, lands) also need this proof in the group the rule was made for.', copiesAsGood='We gave every line this cause of another line, 99 times. So many of these copies, which mean nothing, were worth as much.',
             strength='How many % a year (points for homes) one usual step of this cause adds today, ten years ahead.', brier='How far the odds were from what came, squared and averaged. 0 is perfect, smaller is better.',
             toldApart='How often a case that came had higher odds than a case that did not, in %. 50 is chance.', trials='How many forecasts were tested. Those of neighbouring years overlap, and lines miss together, so they count for far fewer.',
             drawn='The number this forecast starts from was not counted in that year but filled in later. So the forecast knows a little too much and is not scored.',
             noPeeking='For every starting year in this file we threw away all later numbers and made the forecasts again. All came out the same, so no forecast has seen its future.')
SHOCKS_NOTE = ('The engine says how much is lost, not when: phone gear was worst after 20 months, not 3, and house building after 46, not 7. '
               'What the next buyers lose is worked out only where a row is about a whole industry. Our table knows all factories as one line, so it cannot follow one product. This step could not be tested.')


def verdict_event(e):
    gain, low, high = e['better'][:3]
    luck = ', but there are too few years to be sure' if low is None else ' (hardly luck)' if low > 0 or high < 0 else ' (that may be luck)'
    return f"Our odds were {abs(one(gain, 0))}% {'better' if gain > 0 else 'worse'} than the usual rate{luck}."


def verdict_top(t):
    assert t['distance'] == 10 and t['miss_trend'] < t['miss_on_trend_years'] and t['seats_miss'] >= t['seats_still'] and t['expected'] > t['seen']
    return (f"We said that {one(t['expected'])} of ten would still be there after ten years, but only {one(t['seen'])} were. The last pace was the better guide. "
            'Our guess at the trades of the next ten is no better than "the same trades as today".')


def verdict_shares(t):
    assert 0 < t['still'] - t['causes'] < 0.3
    return f"We missed by {one(t['causes'])} points a year, the plain average of the past by {one(t['still'])}. That is hardly a gain."


def verdict_moves(a, answers):
    q = [x for x in answers if x['answers'] == 'CHN' and x['to'] == 'USA'][0]
    f = lambda x: one(x, 0)
    return (f"Only a little. After a hostile move of the other side the next move was hostile {f(a['after_hostile'][1])} times in 100, after a friendly one {f(a['after_friendly'][1])} times. "
            f"But who always says \"the same as mostly so far\" is right {f(a['right_most'])} times in 100, and who says \"the same as the other side just did\" only {f(a['right_other'])} times. "
            f"The clearest answer is China's to the United States: a hostile move within 30 days {f(q['followed'])} times in 100, against {f(q['before'])} in the 30 days before.")


def main():
    R = json.load(open(HERE + 'results.json', encoding='utf-8'))
    J = {g['judge']['id']: g['judge'] for g in R['groups']} | {g['id']: g for g in R['looks']}
    D = Data()
    out = dict(asOf=R['asOf'], note='Forecasts made with numbers up to the year in `from`, and with rules fitted only on what had ended by then. Ranges are as wide as our own past misses. `why` says how many percent (points for homes) each cause adds in ten years; the parts add up to the whole change. Every list in a forecast follows `distances` of its group: 1, 2, 3, 5, 7, 10, 15, 20 and 25 years after `from`, not every year.')
    out['words'] = WORDS
    out['knowsTooMuch'] = KNOWS_ALL
    W = (R['weights'], {k: J[k]['causes'] for k in R['weights'] if k in J})
    out['groups'] = [group(J[k], W, J) for k in ORDER]
    out['alsoScored'] = [dict(id=k, name=NAMES[k], says=t, **scores(J[k], k, J)) for k, t in ALSO.items()]
    # the lines themselves
    sets = {}
    g1 = engine.industry(D)
    s, p, zs, zp = engine.states(D)
    sets['industry'] = (g1, g1.v)
    sets['industry_size'] = (g1, g1.v + g1.econ[None])
    k = -math.log(1000)
    sets['state'], sets['total'] = (s, s.v), (s, s.v + p.v + k)
    sets['land'], sets['land_people'], sets['land_total'] = (zs, zs.v), (zp, zp.v), (zs, zs.v + zp.v + k)
    for f in (engine.tech, engine.adopt, engine.energy, engine.wealth):
        g = f(D)
        sets[g.id] = (g, g.v)
    first = dict(adopt=1900)
    series = []
    for e in R['groups']:
        gid = e['judge']['id']
        if e['casts'] is None or gid not in ORDER:
            continue
        g, v = sets[gid]
        for i, c in enumerate(e['casts']):
            if gid == 'tech' and not c['id'].startswith('tech.'):
                continue
            x = g.raw[i] if gid == 'adopt' else engine.np.array([g.real(a * g.sign[i]) if a == a else a for a in v[i]])
            end = len(x) if g.point is None else g.point[i].max() + 1            # a record is drawn up to the last one that was set
            ys = [y for y in range(end) if x[y] == x[y] and y + g.y0 >= first.get(gid, 1940)]
            if not ys:
                continue
            fine = 6 if gid == 'land_people' else 4
            pts = [ys[0] + g.y0] + [sig(float(x[y]), fine) if x[y] == x[y] else None for y in range(ys[0], ys[-1] + 1)]
            og = 'billionaires' if gid == 'wealth' and c['id'].startswith('money.billion') else gid
            series.append(dict(id=line_id(gid, c['id']), group=og, name=c['name'], unit=re.sub(r'\b(\d{4}) (US dollars|British pounds)', r'\2 of \1', c['unit']), points=pts, casts=[cast_row(q, gid) for q in c['casts'] if q['start'] <= ENDED.get(c['id'], 9999)]))
    # where each line comes from, as numbers into one list
    book, names = {}, []
    for row in series:
        kind, _, key = row['id'].partition('.')
        under = {'state': [key + '.own'], 'total': [key + '.own', key + '.people'], 'land': [key + '.z.output'], 'land_total': [key + '.z.output', key + '.z.people'], 'land_people': [key + '.z.people'], 'wealth': [key]}.get(kind, [row['id']])
        q = [BEA] if kind in ('industry', 'industry_size') else [(D.S[i]['source'], D.S[i]['url'], str(D.S[i]['date'])) for i in under]
        for s_ in q:
            if s_ not in book:
                book[s_] = len(names)
                names.append(dict(name=re.sub('[\u2013\u2014]', '-', s_[0]), url=s_[1], date=s_[2]))
        row['src'] = [book[s_] for s_ in q]
    out['sources'] = names
    out['series'] = series
    # yes or no
    ev = []
    for e in R['events']:
        n = e['now']['when']
        ev.append(dict(id=e['id'], name=e['name'], says=e['says'], trials=e['trials'], came=e['came'], brier=sig(e['brier']), brierUsual=sig(e['brier_base']), better=[one(x, 0) for x in e['better']], verdict=verdict_event(e), toldApart=one(e.get('told_apart'), 0),
                       causes=[dict(id=c['id'], name=c['name'], says=c['says'], worth=one(c['worth'])) for c in e['causes']], now=dict(when=f"{MONTHS[round((n % 1) * 12)] if e['id'].startswith('rec') else 'January'} {int(n)}", odds=one(e['now']['odds'], 0), usual=one(e['now']['usual'], 0)),
                       before=e.get('before'), beforeFields=['began', 'highest odds in the year before', 'usual'] if e.get('before') else None, lineFields=['January of', 'odds', 'usual', 'came'], line=e['line']))
    out['events'] = ev
    r = R['returns']
    ten = [q for q in r['yearly'] if q['distance'] == 10][0]
    s10 = r['scores']['10']
    out['shares'] = dict(name='US shares: real gain a year over the next ten years', unit='% a year', says='The usual gain, less when shares are dear against ten years of profit.', fields=['year', 'said', 'low', 'high', 'average so far', 'last ten years again', 'happened'],
                         miss=one(ten['a_year']['causes']), missAverage=one(ten['a_year']['still']), missTrend=one(ten['a_year']['trend']), order=one(ten['order'], 2), better=[one(x, 0) for x in s10['better_still'][:3]], verdict=verdict_shares(ten['a_year']), inside80=one(s10['inside80'], 0), line=r['line'])
    # the ten largest companies
    T = R['top']
    rows = []
    for q in T['rows']:
        if q['distance'] == 10:
            rows.append({'list': q['list'], 'from': q['year'], 'names': q['names'], 'trades': [T['trades'].index(x) for x in q['trades']], 'odds': [one(100 * x, 0) for x in q['odds']], 'expect': one(q['expect']),
                         'trend': None if q['trend'] is None or q['trend'] != q['trend'] else int(q['trend']), 'stayed': None if q['stayed'] is None else [int(x) for x in q['stayed']], 'seats': [one(x) for x in q['seats']], 'seatsThen': q['seats_then'] and [int(x) for x in q['seats_then']]})
    out['top'] = dict(name='Who will still be among the ten largest companies in ten years?', verdict=verdict_top([t for t in T['scores'] if t['distance'] == 10][0]), trades=T['trades'], lists=[dict(id=a, name=b) for a, b, c in T['lists']], casts=rows,
                      causes=[dict(id=c['id'], name=c['name'], says=c['says'], worth=one([t for t in T['scores'] if t['distance'] == 10][0]['loo'][j])) for j, c in enumerate(T['causes'])],
                      scores=[dict(distance=t['distance'], trials=t['trials'], stayed=one(t['seen']), said=one(t['expected']), miss=one(t['miss'], 2), missStill=one(t['miss_still'], 2), missTrend=one(t['miss_trend'], 2), trendTrials=t['trend_trials'], missSameYears=one(t['miss_on_trend_years'], 2),
                                   seatsMiss=one(t['seats_miss'], 2), seatsStill=one(t['seats_still'], 2), toldApart=one(t['told_apart'], 0)) for t in T['scores']])
    # shocks and moves
    X = R['shocks']
    out['shocks'] = [dict(id=x['id'], year=x['year'], title=x['title'], what=x['what'], said=one(100 * x['said']), happened=one(100 * x['happened']), why=WHY_MISS[x['id']], really=x['why'], saidPlain=one(100 * x['plain']), stockLasts=one(x['dry']), guessed=[PLAIN[k] for k in x['guesses']],
                          next=[[a, one(100 * b)] for a, b in x['next']]) for x in X['rows']]
    out['shocksNote'] = SHOCKS_NOTE
    f = lambda k: dict(middleMiss=one(X['scores'][k]['middle_miss']), harmToldRight=X['scores'][k]['harm_right'], of=X['scores'][k]['of'])
    out['shockScore'] = dict(engine=f('engine'), withPlainValues=f('plain values'), needTimesLost=f('need x lost only'), nothingHappens=f('nothing happens'))
    M = R['moves'][0]
    a = M['pairs'][0]
    out['moves'] = dict(says='Does the last move of the other side tell the next one?', trials=a['moves'], hostile=one(a['hostile'], 0), rightAsMostly=one(a['right_most'], 0), rightAsOwnLast=one(a['right_own'], 0), rightAsOtherLast=one(a['right_other'], 0),
                        afterHostile=a['after_hostile'], afterFriendly=a['after_friendly'], brier=dict(nothing=sig(a['brier_none']), own=sig(a['brier_own']), other=sig(a['brier_other']), both=sig(a['brier_both'])),
                        otherAdds=[one(x, 1) for x in a['other_adds_to_own']], pairs=[dict(pair=q['pair'], moves=q['moves'], hostile=one(q['hostile'], 0), afterHostile=q['after_hostile'], afterFriendly=q['after_friendly'], rightAsMostly=one(q['right_most'], 0), rightAsOtherLast=one(q['right_other'], 0)) for q in M['pairs'][1:]],
                        within30Days=[dict(pair=q['pair'], who=q['answers'], to=q['to'], cases=q['cases'], followed=one(q['followed'], 0), usual=one(q['usual'], 0), daysBefore=one(q['before'], 0), more=[one(z, 0) for z in q['more'][:3]]) for q in M['answers']],
                        verdict=verdict_moves(a, M['answers']))
    out['peopleAgainstUN'] = [dict(made=u['made'], years=[u['start'], u['end']], countries=u['countries'], un=u['un'][0], ours=u['ours'][0], trend=u['trend'][0], oursCloser=u['closer']) for u in R['un']]
    # what people said then, and the ten examples
    out['said'] = [{k: re.sub('[\u2013\u2014]', '-', q[k]) if isinstance(q[k], str) else q[k] for k in ('id', 'year', 'who', 'what', 'until', 'number', 'unit', 'actual', 'actualYear', 'happened', 'came', 'note', 'source', 'url') if q.get(k) is not None}
                   for q in json.load(open(HERE + 'data/said.json', encoding='utf-8'))]
    from examples import make
    out['examples'] = make(out)
    json.dump(out['examples'], open(HERE + 'examples.json', 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    path = HERE + 'predict.json'
    json.dump(out, open(path, 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'), allow_nan=False)
    size = os.path.getsize(path)
    print('predict.json', size, 'bytes', len(series), 'series', sum(len(s['casts']) for s in series), 'casts')
    for k in out:
        print('  ', k, len(json.dumps(out[k], ensure_ascii=False, separators=(',', ':'))))
    assert size < LIMIT, 'too large'


if __name__ == '__main__':
    main()
