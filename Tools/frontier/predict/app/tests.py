"""Tests of the past for the picture. The engine's builder wrote them (examples.json, or "examples" in predict.json): each is told
here in few words, for a line of thirty letters. Every number is read from the forecasts of the file, so the words stay true when the
engine is run again; where a lesson no longer fits its numbers the engine's own words stay. Two more are made here, where a river
had none that fits it. What people said comes from predict/data/said.json (sourced there). Questions and lessons are JUDGED."""
import json, os


def make(d, given=None, folders=()):
    group = {g['id']: g for g in d['groups']}
    series = {s['id']: s for s in d['series']}
    # the engine's folder has them, or the one above it (its second and third round), or the file itself
    path = next((p for p in [os.path.join(k, up, 'data/said.json') for up in ('', '..') for k in folders] if os.path.exists(p)), None)
    said = {s['id']: s for s in (json.load(open(path)) if path else d.get('said') or [])}

    def real(i, y):
        p = series[i]['points']
        k = int(y - p[0]) + 1
        return p[k] if 1 <= k < len(p) else None

    def cast(i, y, ahead):
        c = next((c for c in series[i]['casts'] if c['from'] == y), None)
        at = group[series[i]['group']]['distances']
        if c is None or ahead not in at: return None, None, None
        k = at.index(ahead)
        return c['mid'][k], c['lo80'][k], c['hi80'][k]

    def inside(i, y, ahead):
        mid, lo, hi = cast(i, y, ahead)
        return lo <= real(i, y + ahead) <= hi

    n = lambda v: f'{round(v, -max(0, len(str(int(abs(v)))) - 3)):,.0f}' if abs(v) >= 100 else f'{v:.0f}' if abs(v) >= 9.95 else f'{v:.2g}'
    out = []

    def add(old, id, year, until, title, ids, engine, happened, why, lesson, words=None, mark=None):
        """old: the engine's own example; words: (id of a saying, what it said in few words, who); mark: (series, year, number, how it was worked out, what the star says)"""
        e = dict(old or {})
        e.update(id=id, year=year, until=until, title=title, series=ids, engine=engine, happened=happened, why=why, lesson=lesson, said=None, hit='inside' if inside(ids[0], year, until - year) else (old or {}).get('hit', 'miss'))
        if words and words[0] in said:
            s = said[words[0]]
            e['said'] = dict(id=s['id'], who=words[2] if len(words) > 2 else s['who'].split(',')[0], what=words[1], about=ids[0], year=s['year'], until=mark[1] if mark else until, number=mark[2] if mark else None, how=mark[3] if mark else None, told=mark[4] if mark else None)
        out.append(e)

    # ------------------------------------------------ the engine's own, in few words
    def soviet(e):
        a, b = 'total.SUN', 'total.USA'
        told, came = 100 * cast(a, 1960, 25)[0] / cast(b, 1960, 25)[0], 100 * real(a, 1985) / real(b, 1985)
        if told > 90 or came > 90 or not inside(a, 1960, 25): return False
        add(e, e['id'], 1960, 1985, 'Will the Soviets pass America?', [a, b], f'they would make {told:.0f} for America\'s 100 in 1985.', f'In 1985 they made {came:.0f} for America\'s 100.',
            f'In 25 years their output grew {real(a, 1985) / real(a, 1960):.1f} times, America\'s {real(b, 1985) / real(b, 1960):.1f} times.', 'Fast growers slow down.',
            ('samuelson-soviet-1961', 'The Soviet economy will be the larger one, perhaps by 1984.', 'Paul Samuelson'), (a, 1984, real(b, 1984), 'as much as America really made in 1984', 'as much as America'))

    def chinese(e):
        a = 'land_people.CHN'
        if not inside(a, 1970, 25) or cast(a, 1970, 25)[0] < 1.1 * real(a, 1995): return False
        add(e, e['id'], 1970, 1995, 'How many people in China?', [a], f'{n(cast(a, 1970, 25)[0])} million people in 1995.', f'It had {n(real(a, 1995))} million in 1995, not {n(cast(a, 1970, 25)[0])}.',
            'Births fell from six children a woman in 1970 to fewer than three in 1980.', 'Births can change fast.',
            ('un-people-1968', 'The world will have 6.5 billion people in 2000. It had 6.2.', 'the United Nations'))

    def chips(e):
        a = 'tech.transistors'
        if cast(a, 1980, 25)[0] > 0.2 * real(a, 2005): return False
        add(e, e['id'], 1980, 2005, 'How long will chips double?', [a], f'{n(cast(a, 1980, 25)[0] / 1e6)} million parts on a chip in 2005.', f'A chip had {n(real(a, 2005) / 1e6)} million parts in 2005, not {n(cast(a, 1980, 25)[0] / 1e6)}.',
            f'Moore\'s rule gives {n(real(a, 1980) * 2 ** 12.5 / 1e6)}. The range went from {n(cast(a, 1980, 25)[1] / 1e6)} to {n(cast(a, 1980, 25)[2] / 1e6)} million.', 'So wide a range tells you little.' if inside(a, 1980, 25) else 'Steady doubling outruns caution.',
            ('moore-1975', 'The parts on a chip will double every two years.', 'Gordon Moore'), (a, 2000, real(a, 1980) * 2 ** 10, 'ten doublings in the twenty years after 1980', 'double every two years'))

    def china(e):
        a = 'state.CHN'
        if inside(a, 1980, 25) or cast(a, 1980, 25)[2] > real(a, 2005): return False
        add(e, e['id'], 1980, 2005, 'How rich will China become?', [a], f'{n(cast(a, 1980, 25)[0])} dollars a person in 2005.', f'It made {n(real(a, 2005))} dollars a person in 2005, not {n(cast(a, 1980, 25)[0])}.',
            'After 1978 its farmers and firms were allowed to sell freely.', 'True until the rules change.')

    def japan(e):
        a = 'state.JPN'
        if inside(a, 1990, 20) or cast(a, 1990, 20)[1] < real(a, 2010): return False
        add(e, e['id'], 1990, 2010, 'How rich will Japan become?', [a], f'{n(cast(a, 1990, 20)[0])} dollars a person in 2010.', f'It made {n(real(a, 2010))} dollars a person in 2010, not {n(cast(a, 1990, 20)[0])}.',
            'After 1990 the prices of land and shares crashed and left great debts.', 'Good years make a rule hopeful.')

    def richest(e):
        a = 'wealth.money.top1'
        if cast(a, 1980, 25)[0] > 0.8 * real(a, 2005): return False
        add(e, e['id'], 1980, 2005, 'How much will the richest own?', [a], f'the richest 1% of Americans would own {n(cast(a, 1980, 25)[0])}% of all wealth in 2005.', f'The richest 1% of Americans owned {n(real(a, 2005))}% in 2005, not {n(cast(a, 1980, 25)[0])}%.',
            f'Their part had fallen for forty years, from {n(real(a, 1940))}% to {n(real(a, 1980))}%.', 'No trend sees its own turn.')

    def internet(e):
        a = 'industry.internet'
        if inside(a, 1995, 20) or cast(a, 1995, 20)[2] > real(a, 2015): return False
        add(e, e['id'], 1995, 2015, 'Is the internet only hype?', [a], f'internet firms would make {cast(a, 1995, 20)[0]:.2g}% of the economy in 2015.', f'Internet firms made {real(a, 2015):.2g}% of the economy in 2015, not {cast(a, 1995, 20)[0]:.2g}%.',
            'In 1995 they were mostly older firms that handled data for others.', 'The new has no past to learn from.', ('stoll-internet-1995', 'The internet is oversold.', 'Clifford Stoll'))

    def landline(e):
        a, b = 'adopt.landline', 'adopt.mobile'
        if inside(a, 2000, 20) or cast(a, 2000, 20)[1] < real(a, 2020): return False
        add(e, e['id'], 2000, 2020, 'Will homes keep the landline?', [a, b], f'{n(cast(a, 2000, 20)[0])}% of homes would have one in 2020.', f'{n(real(a, 2020))}% of homes had one in 2020, not {n(cast(a, 2000, 20)[0])}%.',
            f'It foresaw mobile phones for {n(cast(b, 2000, 20)[0])}% of people, but not that they would end the landline.', 'No past shows what will end it.')

    def sun(e):
        a = 'energy.sun'
        if cast(a, 2015, 10)[0] > 0.6 * real(a, 2025): return False
        per = real(a, 2025) / 2397                                # what a gigawatt of panels gave in 2025
        add(e, e['id'], 2015, 2025, 'How much power from the sun?', [a], f'{n(cast(a, 2015, 10)[0])} terawatt-hours in 2025.', f'It gave {n(real(a, 2025))} terawatt-hours in 2025, not {n(cast(a, 2015, 10)[0])}.',
            'There were 2,397 gigawatts of panels, not 560: each one makes the next cheaper.', 'What gets cheaper outruns experts.' if inside(a, 2015, 10) else 'What gets cheaper outruns us all.',
            ('iea-solar-2015', '560 gigawatts of solar panels in 2025.', 'the International Energy Agency'), (a, 2025, round(560 * per, 1), '560 gigawatts, each giving what one gave in 2025', '560 gigawatts'))

    short = {'soviet-1960': soviet, 'chinese-people-1970': chinese, 'chips-1980': chips, 'china-1980': china, 'japan-1990': japan, 'richest-1980': richest, 'internet-1995': internet, 'landline-2000': landline, 'sun-2015': sun}
    stops = {s['id'] for s in d.get('shocks') or []}
    for e in given or []:
        if any(i in stops for i in e.get('series') or []): continue   # these stand among the stops
        if e['id'] not in short or not all(i in series for i in e['series']) or short[e['id']](e) is False:
            print('   an example in the engine\'s own words:', e['id'])
            out.append(e)

    # ------------------------------------------------ two more: would hunger stop the growth of people? (Ehrlich)
    a = 'land_people.IND'
    if a in series and abs(cast(a, 1970, 25)[0] / real(a, 1995) - 1) < 0.03:
        g = real('tech.grain', 1995) / real('tech.grain', 1970) - 1
        add(None, 'hunger-1970', 1970, 1995, 'Too many people to feed?', [a], f'India would have {n(cast(a, 1970, 25)[0])} million people in 1995.', f'India had {n(real(a, 1995))} million people in 1995. The forecast was {n(cast(a, 1970, 25)[0])}.',
            f'Fields gave {100 * g:.0f}% more grain by then.', 'People are easiest to foretell.',
            ('ehrlich-hunger-1968', 'In the 1970s hundreds of millions will starve to death.', 'Paul Ehrlich'))
    # ------------------------------------------------ which work would grow?
    a, b = 'industry.software', 'industry.manufacturing'
    if a in series and not inside(a, 1980, 25):
        add(None, 'work-1980', 1980, 2005, 'Which work will grow?', [a, b], f'software would come to {cast(a, 1980, 25)[0]:.1f}% of the economy in 2005, factories to {n(cast(b, 1980, 25)[0])}%.',
            f'Software came to {real(a, 2005):.1f}%, not {cast(a, 1980, 25)[0]:.1f}%, factories to {n(real(b, 2005))}%.', 'In 1980 no number told what the chip would do.', 'What comes next starts small.')
    out.sort(key=lambda e: e['year'])
    for e in out:
        for k, most in (('title', 32), ('lesson', 34)):
            if len(e[k]) > most: print('   long:', e['id'], k, len(e[k]), e[k])
    return out
