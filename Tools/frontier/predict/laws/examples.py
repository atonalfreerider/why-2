"""The ten examples of the first engine, asked again of the new one (laws/predict.json). export.py calls both() and puts them into the file.
`engine`, `hit`: what the first engine said (from ../examples.json). `engine2`, `hit2`: what the new engine says. `changed`: one sentence on what the laws did.
`allLaws`: what the engine would have said with every law in it, also those that failed the test (trials/ten.json); only to look at.
The words are written by a person; behind each stand conditions ("holds"). If a rerun turns a verdict round or a sentence no longer fits its numbers, this stops.
How the ten were chosen is told in PREDICTION.md. Verdicts: inside = in the wide range (80 of 100); near = outside, but by no more than half the way from the middle to that edge;
miss = farther out. Shocks have no range: inside = no farther off than the usual miss of all 22 shocks, near = up to twice that.
Run: python3 examples.py        prints them"""
import json
import math
from engine import DATA, HERE

H = [1, 2, 3, 5, 7, 10, 15, 20, 25]


def ruler(x, m, lo, hi, even):
    f = float if even else math.log
    x, m, lo, hi = map(f, (x, m, lo, hi))
    if lo <= x <= hi:
        return 'inside'
    over = (x - hi) / (hi - m) if x > hi else (lo - x) / (m - lo)
    return 'near' if over <= 0.5 else 'miss'


def n(v, dec=None):
    if v >= 1e9:
        return f'{v / 1e9:.3g} billion'
    if v >= 1e6:
        return f'{v / 1e6:.3g} million'
    if dec is not None:
        return f'{v:.{dec}f}'
    return f'{v:,.0f}' if v >= 100 else f'{v:.3g}'


def fall(lost, months, stock, share, within, need, longest=24, step=0.01):
    """the shock formula of engine.py, written again: need x the largest hole that the stock no longer covers"""
    k = math.log(1 - share) / within
    big = used = 0.0
    for j in range(int(round(min(months, longest) / step)) + 1):
        gap = lost * math.exp(k * j * step)
        if used >= stock:
            big = max(big, gap)
        used += gap * step
    return 100 * need * big


def middle(v):
    v = sorted(v)
    m = len(v) // 2
    return v[m] if len(v) % 2 else (v[m - 1] + v[m]) / 2


def make(d):
    load = lambda f: json.load(open((HERE + 'data/' if f == 'shocks.json' else DATA) + f, encoding='utf-8'))
    said = {r['id'] for r in d['said']}
    births = dict(next(r for r in load('engine-extra.json')['series'] if r['id'] == 'CHN.z.births')['points'])
    row = {r['id']: r for r in load('shocks.json')}
    S, G, X = ({s['id']: s for s in d[k]} for k in ('series', 'groups', 'shocks'))
    MISS = d['shockScore']['engine']['middleMiss']
    out, bad = [], []

    def val(i, y):
        p = S[i]['points']
        return p[1 + y - p[0]]

    def cast(i, y, until):
        c = [c for c in S[i]['casts'] if c['from'] == y][0]
        k = H.index(until - y)
        return c['mid'][k], c['lo80'][k], c['hi80'][k]

    def why(i, y):
        """what each cause adds in ten years, in %"""
        c = [c for c in S[i]['casts'] if c['from'] == y][0]
        return dict(zip([c_['id'] for c_ in G[S[i]['group']]['causes']], c['why']))

    def top_causes(i, y, k):
        w = why(i, y)
        return set(sorted(w, key=w.get)[-k:])

    def add(id, year, until, title, said_, engine, happened, why, series, lesson, hit, dec=None, holds=()):
        if series[0] in X:
            s = X[series[0]]
            m, x = s['said'], s['happened']
            got = 'inside' if abs(m - x) <= MISS else 'near' if abs(m - x) <= 2 * MISS else 'miss'
            w = dict(m=f'{abs(m):g}', x=f'{abs(x):g}', r=f'{MISS:.0f}')
        else:
            m, lo, hi = cast(series[0], year, until)
            x = val(series[0], until)
            got = ruler(x, m, lo, hi, G[S[series[0]]['group']]['missUnit'] == 'points')
            w = dict(m=n(m, dec), lo=n(lo, dec), hi=n(hi, dec), x=n(x, dec))
        if got != hit:
            bad.append((id, 'the verdict is now', got, w))
        if not all(holds):
            bad.append((id, 'a sentence no longer holds', holds, w))
        assert said_ is None or said_ in said, said_
        out.append(dict(id=id, year=year, until=until, title=title, said=said_, engine=engine.format(**w), happened=happened.format(**w), hit=hit, why=why, series=series, lesson=lesson))

    ussr, usa = 'total.SUN', 'total.USA'
    add('soviet-1960', 1960, 1985, 'Will the Soviet Union pass America?', 'samuelson-soviet-1961',
        'The Soviet economy will make goods and services worth {m} billion dollars in 1985, in prices of 2021 (range {lo} to {hi}), well below America.',
        'It made {x} billion dollars, far less than America.',
        'The engine used the usual pace of all states, not the fast Soviet one; but luck helped, as fewer people each made more than it said, and so wide a range is hard to miss.',
        [ussr, usa], 'A fast pace rarely lasts for decades, so do not simply draw it on.', 'inside',
        holds=(cast(ussr, 1960, 1985)[0] < 0.75 * cast(usa, 1960, 1985)[0], val(ussr, 1985) < 0.7 * val(usa, 1985), val('state.SUN', 1985) > 1.1 * cast('state.SUN', 1960, 1985)[0],
               1000 * val(ussr, 1985) / val('state.SUN', 1985) < 0.9 * 1000 * cast(ussr, 1960, 1985)[0] / cast('state.SUN', 1960, 1985)[0], (val(ussr, 1960) / val(ussr, 1950)) ** 0.1 > 1.045, cast(ussr, 1960, 1985)[2] > 20 * cast(ussr, 1960, 1985)[1]))
    add('chinese-people-1970', 1970, 1995, 'How many people will China have?', 'un-people-1968',
        'China will have {m} million people in 1995 (range {lo} to {hi}).', 'It had {x} million.',
        "China's own pace carried it; missing was the sudden fall in births, from six children per woman in 1970 to fewer than three in 1980.",
        ['land_people.CHN'], 'People are the easiest thing to foresee, until births change fast.', 'inside',
        holds=(5.5 < births[1970] < 6.5 and births[1980] < 3, min((g['miss'][5], g['id']) for g in d['groups'] if g['missUnit'] == '%')[1] == 'land_people', why('land_people.CHN', 1970)['own'] == max(why('land_people.CHN', 1970).values())))
    add('oil-stop-1973', 1973, 1975, 'Arab states stop selling oil to America', None,
        'The oil in store will last, so American output will not fall: {m}%, give or take {r} points.', 'By May 1975 the output of American factories, mines and power plants had fallen {x}%.',
        'The engine counts missing oil but knows no prices: oil soon cost four times as much and loans grew costly, which hurt even those who still got oil.',
        ['oil-1973'], 'A small gap can hurt more through its price than through what is missing.', 'miss')
    chip = 'tech.transistors'
    low = val(chip, 2005) / cast(chip, 1980, 2005)[0]
    moore = val(chip, 1980) * 2 ** (25 / 2)
    add('chips-1980', 1980, 2005, 'How many tiny switches fit on a chip?', 'moore-1975',
        'The biggest chip of 2005 will hold {m} tiny switches, called transistors (range {lo} to {hi}).', 'It held {x}.',
        f'The engine trusted so fast a pace only in part and landed {low:.0f} times too low; Moore\'s plain doubling every two years gives {moore / 1e6:.0f} million.',
        [chip], 'Steady doubling soon runs past every careful range.', 'miss', holds=(low > 20, moore > cast(chip, 1980, 2005)[2]))
    top = 'wealth.money.top1'
    add('richest-1980', 1980, 2005, 'How much will the richest own?', None,
        'The richest 1% of Americans will own {m}% of all wealth in 2005 (range {lo} to {hi}).', 'They owned {x}% by the long count.',
        'Their part had fallen for forty years, and the engine drew that on a little; most likely missing was the long rise of share prices after 1982.',
        [top], 'A long slide can turn, and the line so far does not warn you.', 'inside', 1, holds=(val(top, 1940) > val(top, 1960) > val(top, 1980) > cast(top, 1980, 2005)[0],))
    add('japan-1990', 1990, 2010, 'How rich will Japan become?', None,
        'Japan will make goods and services worth {m} dollars a person in 2010, in prices of 2021 (range {lo} to {hi}).', 'It made {x} dollars a person.',
        'The usual pace of all states, many people of working age and good schools carried it; missing was the crash of land and share prices after 1990, which left great debts.',
        ['state.JPN'], 'A rule that learned in good years expects good years.', 'near',
        holds=(min(v for v in G['state']['cameLower'][5:] if v is not None) >= 60, top_causes('state.JPN', 1990, 3) == {'usual', 'work', 'school'}))
    web = 'industry.internet'
    add('internet-1995', 1995, 2015, 'Is the internet only hype?', 'stoll-internet-1995',
        'Internet and data firms will make {m}% of the American economy in 2015 (range {lo} to {hi}).', 'They made {x}%.',
        'Small size and the wishes of richer people pushed it up by more than a third; but in 1995 the line held mostly older firms that handled data for others, so it could not show the web.',
        [web], 'A new thing has almost no past to learn from.', 'miss', 2, holds=(4 / 3 < cast(web, 1995, 2015)[0] / val(web, 1995) < 1.45, top_causes(web, 1995, 2) == {'size', 'wants'}))
    add('landline-2000', 2000, 2020, 'Will every home keep its phone line?', None,
        '{m}% of American homes will still have a landline phone in 2020 (range {lo} to {hi}).', 'Only {x}% had one.',
        f'The usual path of things at home, which is up, carried it; missing was the rival: the engine expected {cast("adopt.mobile", 2000, 2020)[0]:.0f}% of adults to have a mobile phone by then, but never ties the two lines together.',
        ['adopt.landline', 'adopt.mobile'], 'What ends a thing is seldom seen in its own past.', 'miss', 1, holds=(cast('adopt.mobile', 2000, 2020)[0] > 75, why('adopt.landline', 2000)['usual'] == max(why('adopt.landline', 2000).values())))
    plain = {k: middle([f(r['inputs'][k]['value']) for r in row.values() if r['inputs'][k]['basis'] != 'estimate']) for k, f in
             (('need', float), ('others', lambda o: 1 - (1 - min(o['share'], 0.99)) ** (12 / o['months']) if o['months'] else 0.0))}
    h = row['housing-2008']
    o = h['others']
    q = lambda share, within, need: fall(h['lost'], h['months'], h['stock'], share, within, need)
    tries = [q(plain['others'], 12, h['need']), q(o['share'], o['months'], plain['need']), q(plain['others'], 12, plain['need'])]
    assert abs(q(o['share'], o['months'], h['need']) + X['housing-2008']['said']) < 0.1, 'the formula here is no longer the one of the engine'
    add('homes-2006', 2006, 2009, 'America stops building homes', 'imf-2008',
        'With home building down by four fifths, makers of building supplies will lose {m}%, give or take {r} points.', 'By December 2009 they had lost {x}% against January 2006.',
        f'The size of the stop and the share of supplies used in homes carried it; but two inputs are our own guesses, made long after, and plain values in their place give anything from {min(tries):.0f} to {max(tries):.0f}% down.',
        ['housing-2008'], 'A hit that rests on guesses made afterwards is not yet proof.', 'inside', holds=(X['housing-2008']['saidPlain'] == 0, len(X['housing-2008']['guessed']) == 2, 0.75 <= h['lost'] <= 0.85))
    sun = 'energy.sun'
    late = val(sun, 2025) / cast(sun, 2010, 2025)[0]
    add('sun-2015', 2015, 2025, 'How much power from the sun?', 'iea-solar-2015',
        'The sun will give {m} billion kilowatt-hours of power in 2025 (range {lo} to {hi}).', 'It gave {x} billion kilowatt-hours.',
        f'Its own pace carried it, but the engine slows whatever rises fast and does not know that each new panel makes the next one cheaper; its answer from 2010 was {late:.0f} times too low.',
        [sun], 'What gets cheaper as it grows outruns experts and engine alike.', 'near', holds=(S[sun]['unit'] == 'terawatt-hours a year', late > 5, why(sun, 2015)['own'] == max(why(sun, 2015).values())))
    for e in out:                                             # the form the app expects
        assert len(e['title'].split()) <= 8 and len(e['lesson'].split()) <= 14, e['id']
        assert all(ord(c) < 128 for k in ('title', 'engine', 'happened', 'why', 'lesson') for c in e[k]) and ' - ' not in e['why'], e['id']
        assert all(s in S or s in X for s in e['series']), e['id']
    assert not bad, '\n'.join(map(str, bad))
    return out


# which run of trials/ten.json had every law of that group in it, and what the laws did in the new engine
ALL = {'soviet-1960': 'soviet-1960 | erode+ground main', 'chips-1980': 'chips-1980 | learn main', 'japan-1990': 'japan-1990 | erode+ground main', 'internet-1995': 'internet-1995 | compete main',
       'sun-2015': 'sun-2015 | replace+learn+ground main'}
UNIT = {'soviet-1960': ' billion dollars', 'chips-1980': ' switches', 'japan-1990': ' dollars a person', 'internet-1995': '%', 'sun-2015': ' billion kilowatt-hours'}
CHANGED = {
 'soviet-1960': 'Nothing changed: no law passed the test for states, so none has a voice here.',
 'chinese-people-1970': 'Nothing changed: no law has a number for people.',
 'oil-stop-1973': 'Nothing changed, though 7.5% of the oil was missing only in November 1973 and about {oil:.0f}% on average: the stores last either way, and no law here turns a price into lost work.',
 'chips-1980': 'Nothing changed: "every doubling makes it cheaper" did not pass the test for technologies. And in 1980 too few cases of 25 years had ended for it to speak.',
 'richest-1980': 'Nothing changed: no law has a number for wealth.',
 'japan-1990': 'Nothing changed: "who grows too fast comes back" did not pass the test, and up to 1990 the past even said the opposite.',
 'internet-1995': 'Nothing changed: what a trade keeps did not pass the test for industries.',
 'landline-2000': 'Hardly anything: the landline now knows its rival, the mobile phone. But up to 2000 a rival at home had almost never driven out the old thing, so the engine gave it little weight.',
 'homes-2006': 'Nothing changed: no law touches this shock.',
 'sun-2015': 'Nothing changed: "every doubling makes it cheaper" did not pass the test for energy. With it the answer would have been {sun}, nearer to the truth.'}


def both(d):
    """the first engine's ten, and beside them the new answers"""
    old = json.load(open(HERE + '../examples.json', encoding='utf-8'))
    new = {e['id']: e for e in make(d)}
    T = json.load(open(HERE + 'trials/ten.json', encoding='utf-8'))
    oil = next(r for r in json.load(open(HERE + 'data/shocks.json', encoding='utf-8')) if r['id'] == 'oil-1973')['lost']
    out = []
    for e in old:
        q = new[e['id']]
        same = e['engine'] == q['engine'] and e['hit'] == q['hit']
        assert same == CHANGED[e['id']].startswith('Nothing changed'), (e['id'], e['engine'], q['engine'])        # the sentence must stay true
        o = dict(e, engine2=q['engine'], hit2=q['hit'], changed=CHANGED[e['id']].format(oil=100 * oil, sun=n(float(f"{T['sun-2015 | learn main']['mid']:.3g}"))))
        if e['id'] in ALL:
            r = T[ALL[e['id']]]
            dec = {'internet-1995': 2, 'landline-2000': 1}.get(e['id'])
            m, lo, hi = (float(f'{r[k]:.3g}') for k in ('mid', 'lo', 'hi'))
            o['allLaws'] = f"With all laws, also those that failed: {n(m, dec)}{UNIT[e['id']]} (range {n(lo, dec)} to {n(hi, dec)})."
        out.append(o)
    a, b = T['sun-2015 | learn main']['mid'], T['sun-2015 | first engine main']
    assert b['mid'] < a < b['came']
    return out


if __name__ == '__main__':
    for e in json.load(open(HERE + 'predict.json', encoding='utf-8'))['examples']:
        print(e['year'], e['until'], e['hit'], e['hit2'], '|', e['title'], '\n   first    ', e['engine'], '\n   new      ', e['engine2'], '\n   all laws ', e.get('allLaws'), '\n   happened ', e['happened'], '\n   changed  ', e['changed'])
