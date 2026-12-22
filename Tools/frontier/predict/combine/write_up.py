"""Writes parts 3 to 5 of COMBINE.md, and PREDICTION.md. Every number comes from the result files; where a sentence says more than a number, an assert stands behind it: if a rerun makes a sentence false, this stops.
Run after test_no_peek.py, second.py, recount.py and more.py: python3 write_up.py"""
import json
import math
from place import HERE, LAWS


def load(f, at=HERE):
    with open(at + f, encoding='utf-8') as x:
        return json.load(x)


A, P, T, W, X, N, S2, S3, M = (load(f) for f in ('average.json', 'predict.json', 'turning.json', 'why.json', 'examples.json', 'no_peek.json', 'second.json', 'recount.json', 'more.json'))
R, FIRST = load('results.json', LAWS), load('../predict.json')                      # the engine as it is now; and what the first engine said
Q, DEC = A['questions'], A['decision']
H = [1, 2, 3, 5, 7, 10, 15, 20, 25]
TEN = H.index(10)
NAME = {'people': 'States, people', 'land_people': 'Lands, people', 'state': 'States, output per person', 'land': 'Lands, output per person', 'total': 'States, whole output', 'land_total': 'Lands, whole output', 'industry': 'Industries, share of the economy',
        'industry_size': 'Industries, size', 'tech': 'Technologies', 'adopt': 'Things in American homes', 'energy': 'World energy by source', 'wealth': 'Wealth of the richest 1%', 'billionaires': 'Billionaires'}
ORDER = list(NAME)
RULE = {'still': 'nothing changes', 'trend': 'last pace', 'half': 'half the last pace', 'usual': 'usual pace', 'engine': 'engine', 'average': 'average'}
G = {g['id']: g for g in P['groups'] + P['alsoScored']}
assert sorted(ORDER) == sorted(DEC['who'])


# ---------------------------------------------------------------- how numbers are written
def f(x, d=0):
    s = f'{x:.{d}f}'
    return s[1:] if s.startswith('-') and not s.strip('-0.') else s


def sg(x, d=1):
    s = f'{x:+.{d}f}'
    return '0' if not s.strip('+-0.') else s


def g1(x, d=1):
    """a gain with its range; a star where the whole range lies on one side of nought"""
    if x is None or x['gain'] is None:
        return 'none'
    if x['low'] is None:
        return sg(x['gain'], d) + ' (no range)'
    a, b, side = x['low'], x['high'], x['low'] * x['high'] > 0
    k = next(k for k in range(d, 6) if not side or '0' not in (sg(a, k), sg(b, k)))          # an edge that is not nought must not look like nought where a star says that it is not
    return f"{sg(x['gain'], d)} ({sg(a, k)} to {sg(b, k)})" + ('*' if side else '')


def three(x):
    if x is None:
        return 'left out'
    if x == 0:
        return '0'
    x = float(f'{x:.3g}')
    a = abs(x)
    if a >= 1e15:
        return f'{x:.2e}'
    for b, n in ((1e12, ' trillion'), (1e9, ' billion'), (1e6, ' million')):
        if a >= b:
            return f'{x / b:.3g}' + n
    return f'{x:,.0f}' if a >= 1000 else f'{x:.3g}'


def table(head, rows):
    return '\n'.join(['| ' + ' | '.join(head) + ' |', '|' + '---|' * len(head)] + ['| ' + ' | '.join(str(c) for c in r) + ' |' for r in rows])


def names(ks):
    return '; '.join(NAME[k] for k in ks)


unit = lambda k: ' points' if k == 'adopt' else '%'
above = lambda x: x['low'] is not None and x['low'] > 0
below = lambda x: x['high'] is not None and x['high'] < 0

# ---------------------------------------------------------------- what the sentences below take for granted
assert not DEC['passed'] and set(DEC['who'].values()) == {'engine'} and DEC['needed'] == 9 and len(ORDER) == 13
assert not any(Q[k]['answers']['1 smaller for 1 to 10 years, whole range above nought'] for k in ORDER)
no = {k: [a[0] for a, v in Q[k]['answers'].items() if not v] for k in ORDER}
only1 = [k for k in ORDER if no[k] == ['1']]
assert only1 == ['state', 'land', 'wealth', 'billionaires'] and no['adopt'] == no['energy'] == ['1', '3'] and Q['adopt']['without']['near'][1] == 'adopt.landline' and Q['energy']['without']['near'][1] == 'energy.nuclear'
worse = [k for k in ORDER if Q[k]['near']['gain'] < 0]
assert len(worse) == 7 and [k for k in ORDER if below(Q[k]['near'])] == ['people', 'land_people'] and [k for k in ORDER if below(Q[k]['far'])] == ['people', 'land_people', 'total', 'land_total']
assert [k for k in ORDER if above(Q[k]['near'])] == [] and [k for k in ORDER if above(Q[k]['far'])] == ['land'] and [k for k in ORDER if above(Q[k]['last'])] == ['adopt']
places = [W[k]['order']['near'].index('average') + 1 for k in ORDER]
best = {w: [k for k in ORDER if W[k]['order']['near'][0] == w] for w in ('average', 'engine', 'trend', 'half', 'still')}
assert max(places) == 3 and best['average'] == ['state', 'adopt', 'energy', 'wealth'] and len(best['engine']) == 6
READ = {w: [k for k in ORDER if M[k]['readings'][w]['low'] is not None and M[k]['readings'][w]['low'] > 0] for w in M['state']['readings']}
most = max(map(len, READ.values()))
assert len(READ) == 9 and most == 1 and all(M[k]['readings']['starts since 1990']['gain'] < 0 for k in ('state', 'land')) and all(abs(M[k]['readings']['as fixed'][x] - Q[k]['near'][x]) < 1e-9 for k in ('state', 'land', 'adopt') for x in ('gain', 'low', 'high'))
short = {k: M[k]['far']['1 to 25 years, stretches of 15 years'] for k in ORDER}
assert not above(short['land']) and not below(short['total']) and not below(short['land_total']) and below(short['people']) and below(short['land_people'])

# ---------------------------------------------------------------- tables of 3.1 and 3.2
gains = [[NAME[k], g1(Q[k]['near']), g1(Q[k]['far']), g1(Q[k]['last']), f"{sg(Q[k]['without']['near'][0])}; {sg(Q[k]['without']['far'][0])}", f"{sg(Q[k]['picked']['near']['gain'])}; {sg(Q[k]['picked']['far']['gain'])}", 'no: ' + ', '.join(no[k])] for k in ORDER]
t10 = []
for k in ORDER:
    x = Q[k]['by']['10']
    m, a = x['middle'], x['mean']
    w = lambda v: '-' if not v else f'{v[0]:.0f}'
    t10.append([NAME[k], f"{f(m['average'], 1)} / {f(m['engine'], 1)}", f"{f(m['still'], 1)} / {f(m['trend'], 1)} / {f(m['half'], 1)} / {f(m['usual'], 1)}", f"{a['average']:.3g} / {a['engine']:.3g}",
                f"{f(x['inside80'])} / {f(x['inside80_engine'])}", f"{w(x['worst80'])} / {w(x['worst80_engine'])}", f"{x['wide80']:.2f} / {x['wide80_engine']:.2f}"])
kind = [k for k in ORDER if Q[k]['by']['10']['middle']['average'] < Q[k]['by']['10']['middle']['engine']]
star = lambda x: '*' if x[1] is not None and x[1] * x[2] > 0 else ''
bydist = [[NAME[k]] + [f(Q[k]['by'][str(h)]['better']['engine'][0]) + star(Q[k]['by'][str(h)]['better']['engine']) for h in H] for k in ORDER]
mids = [[NAME[k]] + [f"{f(Q[k]['by'][str(h)]['middle']['average'], 1)} / {f(Q[k]['by'][str(h)]['middle']['engine'], 1)}" for h in H] for k in ORDER]
ins = [[NAME[k]] + [f"{f(Q[k]['by'][str(h)]['inside80'])} ({f(Q[k]['by'][str(h)]['inside80_engine'])})" for h in H] for k in ORDER]
against = [[NAME[k], g1(Q[k]['near'], 0)] + [g1(Q[k]['against'][x]['near'], 0) for x in ('still', 'trend', 'half', 'usual')] for k in ORDER]
V = list(Q['state']['variants'])
var = [[NAME[k], g1(Q[k]['near'])] + [g1(Q[k]['variants'][v]['near']) for v in V] for k in ORDER]
assert [[k for k in ORDER if above(Q[k]['variants'][v]['near'])] for v in V] == [['land'], [], ['land_total'], []] and all(below(Q[k]['variants'][v]['near']) for k in ('people', 'land_people') for v in (V[0], V[2]))
e10, t_10 = Q['energy']['by']['10']['better']['engine'], Q['tech']['by']['10']['better']['engine']
assert e10[0] > 0 > e10[1] and t_10[0] < 0
none = {k: (max(M[k]['noRange'].values()), M[k]['noRangeYears']) for k in ORDER if M[k]['noRange']}
assert {k: v[1] for k, v in none.items()} == {'people': [1956, 1956], 'total': [1956, 1956], 'land_people': [1956, 1956], 'land_total': [1956, 1956], 'industry': [1953, 1953], 'industry_size': [1953, 1953], 'energy': [1968, 1970]}

# ---------------------------------------------------------------- 3.5: the ten examples
WHAT = {'soviet-1960': 'billion dollars', 'chinese-people-1970': 'million people', 'chips-1980': 'switches', 'richest-1980': '% of all wealth', 'japan-1990': 'dollars a person', 'internet-1995': '% of the economy', 'landline-2000': '% of homes', 'sun-2015': 'billion kilowatt-hours'}
one = {s['id']: s for s in FIRST['series']}
ex = []
for e in X:
    s, title = e['sideBySide'], f"{e['title']} ({e['year']} to {e['until']}"
    if s is None:
        oil = e['id'] == 'oil-stop-1973'
        assert ('fallen 11.9%' if oil else 'lost 34%') in e['happened'] and ('0%' if oil else '37.7%') in e['engine2']
        ex.append([title + ')', 'fell 11.9%' if oil else 'fell 34%', '0%' if oil else 'down 37.7%', 'as before', 'not touched', f"{e['hit']} / {e['hit2']} / -"])
        continue
    c = next(c for c in one[e['series'][0]]['casts'] if c['from'] == e['year'])
    ex.append([f"{title}, {WHAT[e['id']]})", three(s['truth']), three(c['mid'][H.index(e['until'] - e['year'])]), f"{three(s['engine'])} ({three(s['engineRange'][0])} to {three(s['engineRange'][1])})",
               f"{three(s['average'])} ({three(s['averageRange'][0])} to {three(s['averageRange'][1])})", f"{e['hit']} / {e['hit2']} / {e['hitAverage']}"])
hits = lambda key: {v: sum(e[key] == v for e in X if e['sideBySide']) for v in ('inside', 'near', 'miss')}
h2, ha = hits('hit2'), hits('hitAverage')
closer = {w: [e['id'] for e in X if e['closer'] == w] for w in ('average', 'engine')}
assert ha == dict(inside=4, near=1, miss=3) and h2 == dict(inside=3, near=2, miss=3) and closer['average'] == ['chinese-people-1970', 'japan-1990', 'landline-2000', 'sun-2015'] and 'chips-1980' in closer['engine']
side = {e['id']: e['sideBySide'] for e in X}
assert side['landline-2000']['engine'] - side['landline-2000']['average'] < 1
of = lambda C, i: next(q for c in C if c['id'] == i for q in c['casts'] if q['start'] == 1960)['mid'][8]
SER = {s['id']: s for s in P['series']}
at = lambda i, y: SER[i]['points'][1 + y - SER[i]['points'][0]]
total = next(g['casts'] for g in R['groups'] if g['judge']['id'] == 'total')
ussr = dict(average=100 * of(A['casts']['total'], 'SUN') / of(A['casts']['total'], 'USA'), engine=100 * of(total, 'SUN') / of(total, 'USA'), truth=100 * at('total.SUN', 1985) / at('total.USA', 1985))
assert f"{f(ussr['average'])}% of the American one" in X[0]['average']

# ---------------------------------------------------------------- 3.6: past the peak, and turns
sid = lambda g, i: i if g in ('tech', 'adopt', 'energy') else f'{g}.{i}'
old = {i: {c['from']: c for c in s['casts']} for i, s in one.items()}
past, far = {}, []
for q in T['pastPeak']:
    past.setdefault((q['group'], q['id']), {})[q['who']] = q


def shape(now, mid, homes):
    """what the middle line does, in words"""
    p = [now, *mid]
    low = min(range(len(p)), key=p.__getitem__)
    up = max(p[low:]) - p[low] if homes else 100 * (max(p[low:]) / p[low] - 1)
    down = now - p[low] if homes else 100 * (1 - p[low] / now)
    return 'down, then up' if up >= 1 and down >= 1 else 'up' if up >= 1 else 'down' if down >= 1 else 'flat'


for (g, i), q in past.items():
    if sid(g, i) not in SER:
        continue
    e, a = q['engine'], q['average']
    o = old[sid(g, i)].get(2025)
    c = next(c for c in SER[sid(g, i)]['casts'] if c['from'] == 2025)
    pick = lambda m: ' / '.join(three(m[H.index(h)]) for h in (10, 15, 25)) if any(m[H.index(h)] is not None for h in (10, 15, 25)) else 'left out'
    far.append((ORDER.index(g), [e['name'] + {'industry_size': ', size', 'total': ', whole output', 'land_total': ', whole output', 'land_people': ', people'}.get(g, ''),
                f"{three(e['peak'])} ({e['peakYear']})", three(e['now']), pick(o['mid']) if o else '-', pick(c['mid']), pick(a['mid']), shape(e['now'], e['mid'], g == 'adopt') + '; ' + shape(a['now'], a['mid'], g == 'adopt'), ('falling' if e['falling'] else 'no') + (', marked' if c.get('turns') else '')]))
far = [r for _, r in sorted(far, key=lambda z: z[0])]
land, tv = past['adopt', 'adopt.landline'], past['adopt', 'adopt.pay_tv']
file25 = lambda i: next(c for c in SER[i]['casts'] if c['from'] == 2025)
assert land['engine']['mid'][8] < 1 and land['average']['mid'][8] < 2 and shape(tv['average']['now'], tv['average']['mid'], True) == 'down' and file25('adopt.pay_tv')['mid'][TEN] is None and 4.3 < old['adopt.landline'][2025]['mid'][TEN] < 4.5 and 67 < old['adopt.landline'][2025]['mid'][8] < 69

TURN = [g for g in ORDER if g in T['groups']]
grp = lambda g, w='engine': T['groups'][g][w]
rec = lambda g, w='engine': grp(g, w)['past']
rows = {g: M[g]['record']['engine']['lines'] for g in TURN}
marks = {}
for s in P['series']:
    for c in s['casts']:
        if c.get('turns'):
            marks.setdefault('wealth' if s['group'] == 'billionaires' else s['group'], []).append((s['id'], c['from']))
shown = {(s['id'], c['from']) for s in P['series'] for c in s['casts']}
turning = {g: [m for m in T['turns'] if m['who'] == 'engine' and m['group'] == g and (sid(g, m['id']), m['start']) in shown] for g in TURN}
nm = sum(map(len, marks.values()))
assert nm == sum(m['mark'] for v in turning.values() for m in v)


def main_line(g):
    """the line that has most of the ended turns"""
    v = list(rows[g].values())
    return '-' if not v else f'{v[0][0]}: {v[0][1]}, true {v[0][2]}'


trec = [[NAME[g], f"{grp(g)['turns']:,} of {grp(g)['falling']:,}", rec(g)['forecasts'], rec(g)['lines'], main_line(g), f(rec(g)['rose']) if rec(g)['forecasts'] >= 10 else 'too few', f"{sum(m['mark'] for m in turning[g])} of {len(turning[g])}"] for g in TURN]
assert all(grp(g)['turns'] == grp(g)['falling'] == n for g, n in (('state', 422),))
coin = {g: rec(g)['rose'] for g in ('adopt', 'industry')}
fine = [g for g in TURN if g not in T['markedToday']]
lo_, hi_ = min(rec(g)['rose'] for g in fine), max(rec(g)['rose'] for g in fine)
L_, P_ = rows['adopt']['adopt.landline'], rows['adopt']['adopt.payphone']
assert L_[2] == P_[2] == 0 and list(rows['adopt'])[:2] == ['adopt.landline', 'adopt.payphone']
rest = (sum(v[2] for i, v in rows['adopt'].items() if i not in ('adopt.landline', 'adopt.payphone')), sum(v[1] for i, v in rows['adopt'].items() if i not in ('adopt.landline', 'adopt.payphone')))
VE, CD = rows['state']['VEN'], rows['state']['COD']
fails = sum(v[1] - v[2] for v in rows['state'].values())
two = VE[1] - VE[2] + CD[1] - CD[2]
later = {g: M[g]['record']['engine']['later'] for g in ('adopt', 'industry')}
assert 0.75 * fails < two and later['adopt']['rose'] < 30 and later['industry']['rose'] < 30
aft = [[NAME[g], f(M[g]['after']['turning']['inside']), f(M[g]['after']['others']['inside']), f"{f(M[g]['after']['turning']['middle10'], 1)}{unit(g)}", f"{f(M[g]['after']['others']['middle10'], 1)}{unit(g)}", M[g]['after']['turning']['cases']] for g in TURN if M[g]['after']['turning']['cases10'] >= 10]
A_ = {g: M[g]['after'] for g in TURN}
assert A_['adopt']['turning']['middle10'] > 3 * A_['adopt']['others']['middle10'] and A_['industry']['turning']['inside'] > 75 and A_['industry_size']['turning']['inside'] > 80
y1990 = [m for m in turning['state'] if m['start'] == 1990 and m['mark']]
then = lambda g, y: grp(g)['then'][str(y)]
assert y1990 and not [m for m in turning['state'] if m['start'] == 2020 and m['mark']]
today_rule = lambda g: g in T['markedToday']                                          # the rule until 04:12: the record of today for every year
many_ = sum(today_rule(g) and not m['mark'] for g, v in turning.items() for m in v)
few_ = sum(not today_rule(g) and m['mark'] for g, v in turning.items() for m in v)
homes_then = [m for m in turning['adopt'] if m['ended'] >= 10 and m['rose'] >= 200 / 3]
leaky_years = sum(q['leakedMarks'] > 0 for q in N['years'])
turnsnow = [s['name'] for s in P['series'] for c in s['casts'] if c['from'] == 2025 and c.get('turns')]
eng_t, avg_t = (sum(grp(g, w)['turns'] for g in ('adopt', 'industry')) for w in ('engine', 'average'))

# ---------------------------------------------------------------- the causes of forecasts that start from an older number
LP = load('predict.json', LAWS)
older = [(s, c) for s in LP['series'] for c in s['casts'] if 'known' in c]
fail_old = 57                                                                         # counted in the file handed over at 02:28 (part 2, 03:58)
inet = next(c for c in SER['tech.broadband']['casts'] if c['from'] == 2025)
speed = 100 * (inet['mid'][TEN] / at('tech.broadband', inet['known']) - 1)              # what the forecast says; its causes made 1,577 in the old file
assert abs(sum(inet['why']) - speed) < 0.01 * speed and speed > 1577 * 1.5

n_ = {g: len(v) for g, v in marks.items()}
other = nm - n_['adopt'] - n_['industry']
often = [m for g, v in turning.items() if g not in ('adopt', 'industry') for m in v if m['mark'] and m['ended'] >= 10]      # marked because too few had come true, not because too few had ended
seldom, seldom_years = len(often), sorted({m['start'] for m in often})
assert 0 < seldom < other
homes_before = {'near': (0.3, -6.8, 7.4), 'far': (3.1, -7.4, 13.5), 'last': (8.6, 6.5, 10.7)}      # part 2, 02:09
ha_ = M['adopt']['far']
st, en, ld = M['state']['far'], M['energy']['far'], M['adopt']['far']

part3 = f"""# Part 3. What came out

Parts 3 to 5 were written anew after a hard critic had read this round. What he found, and what the repair changed, stands in part 5.

## 3.1 In short

* **The average does not take the engine's place. It passes in none of the 13 groups; 9 were needed.** Question 1 (1 to 10 years ahead, the whole range above nought) is answered with no in every group.
* In {len(only1)} groups that is the only no: {names(only1)}. There the average misses a little less, but the gain is **not proven**. The same holds for things in homes and for energy, where the gain for 1 to 10 years also hangs on one single line (the landline; nuclear power).
* In {len(worse)} groups its average miss is larger than the engine's. For 1 to 10 years that is proven only for the number of people, and there it is large: ≈{1 - Q['people']['near']['gain'] / 100:.1f} times the engine's miss for states, ≈{1 - Q['land_people']['near']['gain'] / 100:.1f} times for lands. For 1 to 25 years the whole range lies below nought for whole output, too ({g1(Q['total']['far'])[:-1]} for states, {g1(Q['land_total']['far'])[:-1]} for lands).
* So the engine speaks everywhere, and the file handed over is that of the second round, with more marks on forecasts that turn round (3.6).
* The old finding of the contests holds here in its modest form. Of five forecasters (engine, nothing changes, last pace, half of it, average) the average was never worse than third for 1 to 10 years, and first in {len(best['average'])} of 13 groups. But the engine was first in {len(best['engine'])}.

**The gains, with every range.** By how many % the average miss of the average is smaller than the engine's (minus: larger), and what the test allows (90 of 100). A star: the whole range lies on one side of nought. "No range": fewer than three separate stretches of time. Then the smallest gain when any one line is left out, and the gain of somebody who had always picked the one with fewer misses in ended forecasts, each for 1 to 10 and for 1 to 25 years.

{table(['group', '1 to 10 years', '1 to 25 years', '15 to 25 years', 'without one line', 'picked', 'five questions'], gains)}

**A star from three stretches is thin.** The ranges for 1 to 25 years rest on three stretches of 20 years. With stretches of 15 years (four or five of them) three of the five stars go out: whole output of states {g1(short['total'])}, whole output of lands {g1(short['land_total'])}, output per person of lands {g1(short['land'])}. Those for people stay.

## 3.2 Ten years ahead, group by group

Average / engine. Middle miss in % (homes: points). "Inside": how many of 100 true values fell into the wide range, 80 are promised; "worst": the same in the worst ten years. "Wide": upper edge divided by lower edge (homes: points between them).

{table(['group', 'middle miss', 'nothing changes / last pace / half of it / usual pace', 'average miss', 'inside', 'worst', 'wide'], t10)}

**The middle miss tells a kinder story.** By it the average is ahead in {len(kind)} of 13 groups ten years ahead, most for energy ({f(Q['energy']['by']['10']['middle']['average'], 1)}% against {f(Q['energy']['by']['10']['middle']['engine'], 1)}%). But the middle miss does not feel the large misses. The plan goes by the average miss, which does, and there the lead shrinks (energy: {f(e10[0])}% smaller, {f(e10[1])} to {f(e10[2])}, not proven) or turns round (technologies: {f(-t_10[0])}% larger).

Middle miss at every distance, average / engine:

{table(['group'] + [f'{h}' for h in H], mids)}

How many of 100 true values fell into the wide range of the average, at every distance (engine):

{table(['group'] + [f'{h}' for h in H], ins)}

Not counted as inside or outside: forecasts of the first years that had no range yet, because too few forecasts had ended. At each distance these are {none['people'][0]} for people and as many for whole output of states, {none['land_people'][0]} and {none['land_total'][0]} for lands (all made in 1956), {none['industry'][0]} of industries up to 5 years ahead (1953) and 15 or {none['energy'][0]} of energy (1968 to 1970).

By how many % the average misses less than each of the others, 1 to 10 years ahead (star: the whole range on one side of nought):

{table(['group', 'engine', 'nothing changes', 'last pace', 'half the last pace', 'usual pace'], against)}

By how many % the average miss of the average is smaller than the engine's, at every distance (minus: larger; star: the whole range on one side of nought; beyond 10 years there are too few stretches of time for a range):

{table(['group'] + [f'{h}' for h in H], bydist)}

The ranges of the average keep their promise about as well as the engine's. For people they are too wide: {f(Q['people']['by']['10']['inside80'])} of 100 inside, though 80 would do.

## 3.3 The variants, for information

Gain over the engine for 1 to 10 years.

{table(['group', 'the average'] + V, var)}

* Without "nothing changes", and with engine and last pace only, output looks better still. In each of the two, one gain has its whole range above nought (lands, output per person; lands, whole output). For people both are proven worse than the engine.
* In no variant is the whole range above nought in more than one group. So none could have passed. To pick one of them now for output would be picking after the scores: it needs a new plan, and years that nobody has seen yet.

## 3.4 Why the average gained so little

* **It is two opinions, not four.** "Nothing changes", "the last pace" and "half of it" are the same number taken 0 times, once and half a time. Together they are exactly "half the last pace". So the average is three quarters "half the last pace" and one quarter engine.
* **The two miss alike.** An average beats both only where the truth lies between them. Ten years ahead that was so in {f(min(W[k]['between'] for k in ORDER))} to {f(max(W[k]['between'] for k in ORDER))} of 100 cases, for instance {f(W['tech']['between'])} for technologies and {f(W['adopt']['between'])} for homes. They all lean on the same last years.
* **Where the last pace is right, halving it hurts.** People go on as they did. "Nothing changes" is a bad adviser there and has a quarter of the voice.

## 3.5 The ten examples, side by side

First engine, engine of the second round (range), average (range). Verdicts: first engine / second / average.

{table(['question', 'what happened', 'first engine', 'engine now', 'average', 'verdicts'], ex)}

Of the eight lines the average has the truth in its range in {ha['inside']} (engine: {h2['inside']}), near it in {ha['near']} ({h2['near']}), and misses {ha['miss']} ({h2['miss']}). It came closer to the truth in {len(closer['average'])}, the engine in {len(closer['engine'])}. It came closer for China and Japan, because "nothing changes" pulled it down, for the sun, because the last pace pulled it up, and for the landline by a hair. It was farther off for the chips, because "nothing changes" and "half the last pace" hold it back. Neither saw the web or the end of the landline. For 1985 the average put the Soviet economy at {f(ussr['average'])}% of the American one, the engine at {f(ussr['engine'])}%; it was {f(ussr['truth'])}%.

## 3.6 Everything that has passed its peak

{len(far)} lines of the file stand below their highest value today (homes by at least one point, all others by at least 2%). Forecasts from today for 2035 / 2040 / 2050. "Left out": the file shows no number there. Then in words what the middle line does up to 2050: the engine; the average (changes below 1% or one point count as flat). Last: is its own last pace below nought, and does the file mark the forecast?
Units: people in millions; output in dollars a person, whole output in billion dollars (prices of 2021); industries in % of the economy, size in billion dollars of 2025; things in homes in %; the richest 1% in % of all wealth. Technologies are left out: a record cannot fall, and a falling price is the progress itself.

{table(['what', 'highest so far', 'today', 'first engine', 'engine now', 'average', 'engine; average', 'falling?'], far)}

* **The landline no longer comes back**, neither in the engine since its repair ({three(land['engine']['mid'][TEN])}% in 2035, {three(land['engine']['mid'][6])}% in 2040, less than 1% in 2050) nor in the average ({three(land['average']['mid'][TEN])}%, {three(land['average']['mid'][6])}% and {three(land['average']['mid'][8])}%). In the first engine it rose from {three(old['adopt.landline'][2025]['mid'][TEN])}% to {f(old['adopt.landline'][2025]['mid'][8])}%.
* **Cable and satellite TV still turns round in the engine**, after {three(tv['engine']['mid'][3])}% in 2030, for no reason we know. So the file leaves its later numbers out. The average lets it go on falling, to {three(tv['average']['mid'][8])}% in 2050.
* **The average turns round much less often**: in homes and shares of industries {avg_t} times since 1950, the engine {eng_t} times. Three of its four voices go straight on. That is its one clear merit, and it is not among the five questions.
* **In countries the average is the gloomier one.** Venezuela falls on to {three(past['state', 'VEN']['average']['mid'][8])} dollars a person in the average and rises to {three(past['state', 'VEN']['engine']['mid'][8])} in the engine. Falling countries did come back later in {f(rec('state')['rose'])} of 100 cases. But for Venezuela itself that was so in only {VE[2]} of {VE[1]}, and for DR Congo in {CD[2]} of {CD[1]}. These two make {two} of the {fails} failures. So for them such a rise is a coin toss at best.

**Is a turn worth anything?** We asked the past: was the thing really higher later on than in the year the forecast called its lowest? By however little: a turn that came true may still be a small one.

{table(['group', 'forecasts that turn, of those that were falling', 'ended', 'lines', 'the line with most of them', 'came true, of 100', 'marked in the file'], trec)}

States, lands, whole industries, technologies and sources of energy that fall do come back most of the time: the usual growth goes on. For things in homes and shares of industries the forecast comeback came no more often than a coin falls heads. What stands behind these numbers:
* **Homes:** {rec('adopt')['forecasts']} ended turns, but {L_[1] + P_[1]} of them are the landline ({L_[1]}) and the pay phone ({P_[1]}), and none of these came true. Without the two it was {rest[0]} of {rest[1]} ({f(100 * rest[0] / rest[1])} of 100).
* **Energy:** {rows['energy']['energy.nuclear'][1]} of the {rec('energy')['forecasts']} are nuclear power. Technologies: {rec('tech')['forecasts']} turns of {rec('tech')['lines']} lines. Whole output of lands: {rec('land_total')['forecasts']} of {rec('land_total')['lines']}.
* **Countries:** the engine lets every falling country rise again ({grp('state')['turns']} of {grp('state')['falling']} forecasts of states). So the {f(rec('state')['rose'])} of 100 do not say that it sees which ones will. They only say how often falling countries came back.
* Where the forecast first falls and only then rises, it was right about the rise in {f(later['adopt']['rose'])} of 100 cases ({later['adopt']['forecasts']} cases, homes) and {f(later['industry']['rose'])} of 100 ({later['industry']['forecasts']}, shares of industries).

**What are the numbers worth after the lowest point?** The engine's forecasts that turn round, beyond their lowest point, beside all other forecasts of the group:

{table(['group', 'inside the wide range, of 100', 'all others', 'middle miss at ten years', 'all others', 'cases'], aft)}

For homes the numbers after the lowest point are three times as far off as elsewhere. That is why the file leaves them out. (Before falling things had ranges of their own, the range held only 58 of 100 there.) For shares of industries the range holds nearly as well as elsewhere; only the turn is a coin toss. Whole industries miss more on such turns, too, but they do come back often enough to go without a mark.

**The mark `turns: true`.** Homes: every forecast that turns has it, as in the second round, which also leaves the numbers out. All other groups: the mark goes by what was known in the starting year. It is given if by then fewer than two in three of the ended turns of the group had come true, or fewer than ten had ended. For instance {len(y1990)} states have it in 1990, when only {f(then('state', 1990)['rose'])} of 100 had come true, and none in 2020 ({f(then('state', 2020)['rose'])} of 100).

**How the app should show it.** Homes: the line and the range end where the numbers end, and in place of the next number stands "Too hard to say. It was falling, and our rule cannot tell a dip from the end." All other lines with a mark: the wide range stays, for it held. The middle line stops at its lowest point (the smallest of today's number and the list `mid`). In place of the number stands: "It was falling. That it comes back is far from sure." For shares of industries today that means: about one time in two. "Too few such cases have ended to tell" would be wrong for {seldom} of the {other} marks on other lines, those of {seldom_years[0]} to {seldom_years[-1]}: there enough had ended, but too few had come true. The sentence of `says` stays away there, too, for it often begins with "Up". Marked forecasts stay out of headlines, sums and lists of what will grow most. All others are shown as before.

Marked today: {', '.join(turnsnow)}.

## 3.7 The file for the app

`predict.json` is that of the second round (`../laws/predict.json`) with three additions:
* The mark `turns: true` stands on {nm} forecasts: the {n_['adopt']} on homes as before, {n_['industry']} on shares of industries, and {other} on others (states, lands, whole industries, technologies, energy, wealth), all of them made in years when too few such turns had ended or had come true.
* The sentence `words.turns`, which explains the mark. It had begun with "Homes only", and that would be wrong now. The app's own script (`../app/finish.py`) reads two numbers out of it, so the words "of 100 for things in homes" and "of 100 for shares of industries" must stay.
* The sentence `words.known`, which was missing: what the field `known` means, and from where `why` counts then.

Nothing else differs. Without these three the file is the old one to the last byte; `hand_over.py` checks it each time, and `check.py` again.

**If an average ever speaks**, not only numbers must change. Its cause "its own pace" would then carry three quarters of the forecast. The app's words for that cause ("It grew faster than most, and that lasts a while") would be wrong; it would have to say "It has been growing" or "It has been shrinking". The parts are ready in `average.py` and add up.

## 3.8 The checks

* **No peeking:** {sum(q['numbers'] for q in N['years']):,} numbers are the same when the files end in the year of the forecast, {sum(q['average'] for q in N['years']):,} of them of the average, its ranges, its parts and the variants. All {N['castsProven']:,} forecasts of the handed-over file are among them, all {N['marksShown']} marks, and the counts behind the marks of every year. Three leaks were planted and found: weights learned from the whole file, ranges from the misses of the whole file, and marks given by the record of the whole file. The third is how the marks were first made; it shows in {leaky_years} of the 16 years.
* **A second program** (`second.py`), written from the words of the plan and of `../METHOD.md` without sharing code, gives the same {S2['averages']:,} averages (five groups), {S2['ranges']:,} ranges of some years, and all numbers of the five questions for four groups. It does not count ranges that are borrowed from nearer distances.
* **A third** (`recount.py`), written by the critic from the raw files, gives the same {S3['averages']:,} averages, the same {S3['trials']:,} scored forecasts, and all numbers of the five questions for all 13 groups.
* **The engine beside the average is the one of the second round:** its programs are used from its own folder, no copy is left, and all its scores in `average.json` equal those of its `results.json`.

# Part 4. What is still blind

* **"Not proven" is not "worse".** For output per person of states and lands the average may well be better. With four or five separate stretches of time since 1950 the test can only see large gains.
* **But its small lead there is old.** It comes from forecasts made before 1990, most likely because growth slowed down in those years and caution paid. Among those made since 1990 the average missed more than the engine: by {-M['state']['readings']['starts since 1990']['gain']:.1f}% for states and {-M['land']['readings']['starts since 1990']['gain']:.1f}% for lands, 1 to 10 years ahead (not proven either).
* **Does the "no" hang on how the plan was read?** Asked afterwards in eight other ways (stretches of 10 or 20 years, all distances in one pot, misses in %, only starts since 1970 or 1990, only 5 to 10 years, only 10 years; `more.py`): question 1 gets a yes in at most {most} of 13 groups, never the 9 that were needed.
* **Far ahead the average may be the better guide.** For 15 to 25 years it misses less in {sum(Q[k]['last']['gain'] > 0 for k in ORDER)} of 13 groups. Only for homes is the whole range above nought there: {g1(Q['adopt']['last'])}. But that is thin. Without the washing machine it is {g1(ha_['without the line that helps most'])}, and with stretches of 15 years {g1(ha_['stretches of 15 years'])}. And the far lead is mostly old: for forecasts that began before 1970, from 1970 to 1989 and since 1990 it is {sg(st['before 1970']['gain'])}, {sg(st['1970 to 1989']['gain'])} and {sg(st['since 1990']['gain'])} for states, and {sg(en['before 1970']['gain'])}, {sg(en['1970 to 1989']['gain'])} and {sg(en['since 1990']['gain'])} for energy. The plan asked for proof at 1 to 10 years, so this decides nothing.
* **The groups are not 13 separate witnesses.** Lands are mostly states, whole output is people times output, billionaires are two lines.
* **The test was not blind.** The first round had tried an average of three on the same data, and it looked good for output per person. The plan was written with that in mind. If that helped anybody, it helped the average; it failed all the same.
* **Shares do not add up.** The average of all shares of industries makes up to {100 * (max(A['sharesOfToday'][str(h)][1] for h in H) - 1):.0f}% more than the whole at 25 years ({100 * (A['sharesOfToday']['25'][2] - 1):.1f}% from today). The plan did not say what to do about it. Stretched back to the whole, it does a little worse ({sg(M['industry']['whole']['near']['gain'])} in place of {sg(Q['industry']['near']['gain'])} for 1 to 10 years, `more.py`), so no answer changes.
* **The mark has two pieces of hindsight left.** Its limits (two in three, at least ten) were chosen after the numbers were seen. And for homes the rule "every turn is marked, and the numbers are left out" was made after the landline had fooled the engine. Going by what was known at the time, {len(homes_then)} of the {n_['adopt']} marks on homes would not be there: by 2000, for instance, {f(then('adopt', 2000)['rose'])} of 100 turns in homes had come true. The mark changes no forecast and no score.
* **A mark says nothing about the others.** Some things in homes that stand a little below their peak are forecast to grow a lot: Snapchat from {three(past['adopt', 'adopt.snapchat']['engine']['now'])}% to {three(past['adopt', 'adopt.snapchat']['engine']['mid'][8])}%, smart speakers from {three(past['adopt', 'adopt.smart_speaker']['engine']['now'])}% to {three(past['adopt', 'adopt.smart_speaker']['engine']['mid'][8])}% in 2050. Their pace over the last five years is still up, so there is no mark. That may be just as wrong.
* **What an average cannot give:** it knows no rival, no price and no turn. All four voices look at the same past.

# Part 5. What the critic found, and what the repair changed

The critic could not break the test itself. His own programs, written from the raw files, gave the same averages, misses and answers for all 13 groups, and he found no peeking in any number, also with files that end in eight years I had not tried. He wrote the engine's own rule anew, too, from the words of `METHOD.md`, for all groups but homes, and reports the same forecasts. But he found 14 faults around the test. I checked each of them with my own programs. All 14 were true.

| | what was wrong | what was mended, and what changed |
|---|---|---|
| 1 | The engine for homes changed while this round was running: the second round had a critic, too, and mended what he found (counts that were filled in later had been scored; ranges for falling things were far too narrow). | Its finished folder was taken over at 04:12 and everything was run again. No copy is kept any more. Only homes moved: the gain for 1 to 10 years is {g1(Q['adopt']['near'])} instead of +0.3 (-6.8 to +7.4), for 15 to 25 years {g1(Q['adopt']['last'])} instead of +8.6 (+6.5 to +10.7)*. No answer changed. |
| 2 | "The parts add up to the whole change" was not true for forecasts that start from an older number: in {fail_old} of {len(older)} the causes did not add up. The worst was the speed of home internet from 2025: the forecast says +{speed:,.0f}%, the causes made +1,577%. The fault was already in the first engine: the causes were read at ten years after the older number, the forecast is shown at ten years after the starting year. | One line in `cast_list`, in the programs of both rounds. No forecast, no range and no score moved; only the causes of these forecasts did. The checks had known of the gap and skipped it. Now they skip nothing. `words.known` says from where the causes count. |
| 3 | The marks on old forecasts were given by today's record. So a mark of 1980 knew what came later, though the file says that no forecast has seen its future. | The mark goes by the record of the starting year, and `test_no_peek.py` proves it year by year. Outside homes {many_} old marks went and {few_} new ones came. The old way is now planted in that test as a leak, and found. |
| 4 | `PREDICTION.md` had lost a confession of the first round: the rule for the ranges was changed after the first scores. | It is back, with the numbers of the rule as first planned. |
| 5 | The log shows the range for 1 to 25 years only where the average is ahead, and the text said "proven only for people". | 3.1 has every range. For 1 to 25 years the average is worse for whole output, too, and the text now says how thin a range from three stretches is. |
| 6 | "The whole range above nought" for homes at 15 to 25 years stood there without a warning. | Part 4 says that it falls without the washing machine and with shorter stretches, and that the far lead of states and energy is mostly from before 1990. |
| 7 | "39 of 100 came true" hid that the landline and the pay phone alone make {L_[1] + P_[1]} of the {rec('adopt')['forecasts']} cases. | 3.6 gives the lines behind every count. |
| 8 | For Venezuela I had written that the engine was right about such turns 9 times in 10. For Venezuela itself it was {VE[2]} of {VE[1]}. | Said in 3.6, and also that the engine lets every falling country rise. |
| 9 | "Too far to say" was right for homes and too strong for shares of industries, whose range holds after the lowest point. | The advice for the app now keeps the range there and leaves out only the line. |
| 10 | `words.turns` said that countries and lands carry no mark. Japan's people from 2020 did. And it did not say that "came true" means higher by however little. | Written again. |
| 11 | The headline of `PREDICTION.md` left out the two groups on fortunes, one of them with the largest misses of all. | They are in it. |
| 12 | "74 forecasts of this kind" were not all on homes and shares, and "proven in 10 of 13 groups" did not say how far ahead. | Both say it now. |
| 13 | Forecasts without a range were left out of "inside" without a word. | One sentence in 3.2. |
| 14 | The text did not say what the second program does not count. | 3.8 says it, and the critic's own count was taken over as a third program. |

**For whoever copied `predict.json` before 04:12: take the new file as a whole.** The second round's repair came in with it. Forecasts and ranges moved in homes only (289 forecasts; in {n_['adopt']} of them numbers are empty now, null). But also different are the causes of 74 forecasts with `known`, 57 marks, the sentences `says` of 304 of the {len(P['series'])} lines, the scores of homes, the numbers and words of the nine laws, six of the ten examples, and ten texts in `words`, five of them new.
"""

with open(HERE + 'COMBINE.md', encoding='utf-8') as x:
    c = x.read()
cut = c.index('\n# Part 3.') if '\n# Part 3.' in c else len(c)
with open(HERE + 'COMBINE.md', 'w', encoding='utf-8') as x:
    x.write(c[:cut].rstrip('\n') + '\n\n' + part3)

# ---------------------------------------------------------------- PREDICTION.md, two pages for a stranger
trials = sum(x['trials'] for g in R['groups'] for x in g['judge']['scores'].values() if g['judge']['id'] != 'tech_all')
sgn = lambda v: '0' if abs(v) < 0.5 else f'{v:+.0f}'
rng = lambda x: 'none' if x is None or x[0] is None else sgn(x[0]) if x[1] is None else f"{sgn(x[0])} ({sgn(x[1])} to {sgn(x[2])}){star(x)}"
rows_, still_ok, best_ok = [], [], []
for k in ORDER:
    g = G[k]
    b, s = g['betterThanBest'][TEN], g['betterThanStill'][TEN]
    still_ok += [k] if s[1] is not None and s[1] > 0 else []
    best_ok += [k] if b[1] is not None and b[1] > 0 else []
    m = Q[k]['by']['10']['middle']
    rows_.append([NAME[k], f"{f(m['engine'], 1)}{unit(k)} ({f(m['still'], 1)})", f"{RULE[g['bestSimple'][TEN]]}: {rng(b)}", g1(Q[k]['near'], 0).replace(' (no range)', ''), f"{f(g['inside80'][TEN])}" + (f" ({g['worst80'][TEN][0]:.0f})" if g['worst80'][TEN] else '')])
assert best_ok == ['people', 'land_people'] and len(still_ok) == 10
in10, plan10 = [G[k]['inside80'][TEN] for k in ORDER], [G[k]['inside80Plan'][TEN] for k in ORDER]
assert min(plan10) < min(in10) and G['state']['inside80Plan'][TEN] == min(plan10)
mid = lambda k, d=0: f(Q[k]['by']['10']['middle']['engine'], d)
assert mid('people') == mid('land_people') == '2' and sorted(ORDER, key=lambda k: -Q[k]['by']['10']['middle']['engine'])[0] == 'billionaires' and float(mid('industry')) == min(float(mid(k)) for k in ('industry', 'industry_size', 'state', 'land', 'total', 'land_total')) and float(mid('state')) == max(float(mid(k)) for k in ('industry', 'industry_size', 'state', 'land', 'total', 'land_total'))
law = {q['id']: q for q in P['laws']}
assert [k for k, q in law.items() if q['helps']] == ['replace', 'big'] and len(law) == 9
hit = {v: sum(e['hit2'] == v for e in X) for v in ('inside', 'near', 'miss')}
assert [e['id'] for e in X if e['hit2'] == 'miss'] == ['oil-stop-1973', 'chips-1980', 'internet-1995', 'landline-2000'] and all(e['hitAverage'] == 'miss' for e in X if e['hit2'] == 'miss' and e['sideBySide'])
last = lambda i: at(i, 2025)
a_year = lambda i, a, b: 100 * ((file25(i)['mid'][H.index(b)] / (file25(i)['mid'][H.index(a)] if a else last(i))) ** (1 / (b - a)) - 1)
assert a_year('state.USA', 10, 25) > a_year('state.USA', 0, 10) + 0.5 and file25('energy.coal')['mid'][8] > 2 * last('energy.coal') and a_year('energy.sun', 10, 25) < 2 < 11 < a_year('energy.sun', 0, 10)
assert 1.8 < side['internet-1995']['truth'] / side['internet-1995']['engine'] < 2.2
short_name = lambda n: n.split(' subscription')[0].split(' (X)')[0]

pred = f"""# Prediction: turn the year back, predict, then look at what happened

*22 December 2026, after three rounds and their repairs.*

**In two sentences.** Our engine says how countries, industries, technologies, things at home, energy and fortunes will go on: ten years ahead half of its misses were below ≈{mid('people')}% for people, {mid('adopt')} points for things at home, {mid('wealth')}% for the share of the richest 1%, {mid('industry')} to {mid('state')}% for industries and output, {mid('energy')}% for energy, {mid('tech')}% for technologies and {mid('billionaires')}% for billionaires, and {f(min(in10))} to {f(max(in10))} of 100 true values lay inside its wide range (80 are promised). It cannot see a turn, a shock or a new thing coming, and except for the number of people it is not proven better than the best simple guess, such as "the last pace goes on".

## Three rounds

We stand in a past year, use only what was known then, forecast 1 to 25 years ahead, and compare with what came: {trials:,} times since 1950. In rounds two and three the rule for "better" was fixed before the scores.

| round | question | answer |
|---|---|---|
| 1 | Can weighed causes beat simple guesses? | "Nothing changes" is beaten: ten years ahead that is proven in {len(still_ok)} of 13 groups. The best simple guess is beaten only for people. |
| 2 | Do nine laws of competition see further? | Hardly. One new law helps, for things at home, by a hair (misses ≈{law['replace']['gain']:.1f}% smaller for the {law['replace']['lines']} things that have a rival). One was in from the start. Seven fail or cannot be told. Two repairs, made after we saw it fail: the landline no longer comes back from the dead, falling things have wider ranges. |
| 3 | Is the plain average of the engine and three simple guesses better? | **No.** It had to pass five questions in 9 of 13 groups and passed in none. It misses a little less in {13 - len(worse)}, proven in none, and more in {len(worse)}. For people it is proven worse, with misses ≈{1 - Q['people']['near']['gain'] / 100:.1f} to {1 - Q['land_people']['near']['gain'] / 100:.1f} times as large. The engine stays. |

## How good it is, ten years ahead

Middle miss: half of our misses are smaller. "Better": by how many % our average miss is smaller, in brackets what the test allows (90 of 100). **Without a star it is not proven.**

{table(['what', 'our middle miss ("nothing changes")', 'engine better than the best simple guess', 'average of four better than the engine, 1 to 10 years', 'of 100 inside the wide range (worst ten years)'], rows_)}

The best simple guess was picked after the test, so it is a hard rival. No brackets: too few separate stretches of time.

## Ten questions from the past

Ten questions, written down before any line was looked up; two were swapped later. The engine's range held the truth in {hit['inside']}, came close in {hit['near']} and missed in {hit['miss']}: the oil stop of 1973, the chips, the web, the landline. The average has no word on the two shocks; of the other eight it held {ha['inside']}, the engine {h2['inside']}. Both missed chips, web and landline.

## What it cannot do

* **See a turn.** Every way of guessing we tried looks at the years just gone; that is why averaging them helped so little.
* **Say what comes after a fall.** Things at home and shares of industries that fall are sometimes forecast to rise again. Of 100 such comebacks {f(coin['adopt'])} came true at home (for the landline and the pay phone not one) and {f(coin['industry'])} for shares. So they carry a mark ({n_['adopt']} and {n_['industry']} forecasts). So do {other} others, from years when too few comebacks had ended or come true. At home the numbers after the lowest point are left out. Marked today: {', '.join(short_name(n) for n in turnsnow[:-1])} and {short_name(turnsnow[-1])}.
* **Be trusted to 2050.** Nothing beyond ten years is proven: the time since 1950 is too short. The engine says that America grows faster after 2035 than before, that coal doubles, and that the sun nearly stalls. We do not believe it.
* **Promise its range in bad times.** In the worst ten years it held as few as {f(min(G[k]['worst80'][TEN][0] for k in ORDER if G[k]['worst80'][TEN]))} of 100, not 80. We also changed the rule for the ranges after the first scores; as first planned, {f(min(plan10))} to {f(max(plan10))} of 100 would have been inside.
* **Know rivals and prices.** It was ≈{f(side['chips-1980']['truth'] / side['chips-1980']['engine'])} times too low for the chips of 2005 and gave the web half of what came.

**No peeking.** The engine was built by a language model that knows how history went. So the past alone weighs each cause, and {sum(q['numbers'] for q in N['years']) / 1e6:.0f} million numbers were made again from files that end in the year of the forecast: all the same.

**How to read it.** Use the range, not the line. Trust ten years more than twenty-five. Take the reasons as reasons, not as proof. The whole story, with every mistake: `METHOD.md`, `laws/LAWS.md`, `combine/COMBINE.md`.
"""
with open(HERE + 'PREDICTION.md', 'w', encoding='utf-8') as x:
    x.write(pred)
print('COMBINE.md, parts 3 to 5, written;', 'PREDICTION.md:', len(pred.split()), 'words')
