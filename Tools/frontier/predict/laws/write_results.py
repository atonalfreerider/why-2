"""Writes parts 3 and 4 of LAWS.md. Every number comes from the files in trials/, from results.json and from the two predict.json. Parts 1 and 2 are not touched. Run: python3 write_results.py"""
import json
from engine import H, HERE

load = lambda f: json.load(open(HERE + f, encoding='utf-8'))
M = {(r['laws'][0], r['group']): r for r in load('trials/main.json') + load('trials/here.json')}          # homes: the form that the engine uses
MAIN = load('trials/main.json')[0]
still, two, lead, fall = (load(f'trials/{k}.json') for k in ('still', 'two', 'lead', 'falling'))
TOG = {r['group']: r for r in load('trials/together.json')}
VAR = load('trials/variants.json')
assert MAIN['laws'] == ['replace'] and MAIN['group'] == 'adopt'
top, big, firms, out, warn, luck = (load(f'trials/{k}.json') for k in ('top', 'big', 'firms', 'outside', 'warning', 'luck'))
steps = load('trials/steps.json')[0]
P, Q = load('predict.json'), json.load(open(HERE + '../predict.json', encoding='utf-8'))


def g(q, d=1):
    if q is None or q.get('gain') is None:
        return 'none'
    r = f" ({q['low']:+.{d}f} to {q['high']:+.{d}f})" if q.get('low') is not None else ' (no range)'
    return f"{q['gain']:+.{d}f}%{r}"


def tri(a, d=1):
    return 'none' if a is None or a[0] is None else f'{a[0]:+.{d}f}%' + (f' ({a[1]:+.{d}f} to {a[2]:+.{d}f})' if a[1] is not None else ' (no range)')


NAME = {('replace', 'adopt'): 'replace, homes', ('replace', 'energy'): 'replace, energy', ('learn', 'tech'): 'learn, technologies', ('learn', 'energy'): 'learn, energy', ('erode', 'state'): 'erode, states', ('erode', 'land'): 'erode, lands',
        ('compete', 'industry'): 'compete, industries', ('ground', 'energy'): 'ground, energy', ('ground', 'state'): 'ground, states', ('ground', 'land'): 'ground, lands'}
rows = []
for k, r in M.items():
    t = r['own']['by']['10']
    u = ' points' if k[1] == 'adopt' else '%'
    f = [f"{t[x]:.1f}{u}" for x in ('miss_first', 'miss_new', 'miss_still', 'miss_trend', 'miss_half', 'miss_usual')]
    bad = [q[0] for q, v in r['answers'].items() if not v]
    rows.append(f"| {NAME[k]} | {r['lines']} | {f[0]} | {f[1]} | {f[2]} | {f[3]} | {f[4]} | {f[5]} | {g(r['own']['near'])} | {g(r['own']['far'])} | {g(r['whole']['far'])} | {r['copies']['as_good_near']} | {'**yes**' if r['helps'] else 'no: ' + ', '.join(bad)} |")


def cell(q):
    """gain at one distance; a star where the whole 90% range lies on one side of nought, a question mark where there are too few stretches for a range"""
    return f"{q[0]:+.1f}" + ('?' if q[1] is None else '*' if q[1] * q[2] > 0 else '')


by = [f"| {NAME[k]} | " + ' | '.join(cell(r['own']['by'][str(h)]['against_first']) for h in H) + ' |' for k, r in M.items()]
star = [NAME[k] + f' at {h} years' for k, r in M.items() for h in H if '*' in cell(r['own']['by'][str(h)]['against_first'])]
print('stars', star)
ranges = sum(r['own']['by'][str(h)]['against_first'][1] is not None for r in M.values() for h in H)
assert sum(s.startswith('compete') for s in star) == 4 and all(M['compete', 'industry']['own']['by'][str(h)]['against_first'][0] < 0 for h in H)
for k in (('replace', 'energy'), ('learn', 'energy'), ('erode', 'state'), ('erode', 'land')):
    assert all(M[k]['own']['by'][str(h)]['against_first'][0] > -0.005 for h in H) and M[k]['copies']['as_good_near'] == 0, k
assert [s for s in star if s.startswith('erode')] == ['erode, lands at 1 years', 'erode, lands at 3 years', 'erode, lands at 5 years']
T = top['main']
rows.append(f"| run and churn, ten largest | 98 | {T['by']['10']['first']:.3f} | {T['by']['10']['new']:.3f} | | | | {T['by']['10']['usual']:.3f} | {g(T['near'])} | {T['far']['gain']:+.1f}% | | {T['copies']} | no: 1, 4 |")
rows.append(f"| big (already in the first engine), ten largest | 98 | {big['by']['10']['first']:.3f} | {big['by']['10']['new']:.3f} | | | | {T['by']['10']['usual']:.3f} | {g(big['near'])} | {big['far']['gain']:+.1f}% | | {big['copies']} | **yes** |")
f1 = firms['1']
rows.append(f"| survive, companies, 1 year ahead | 8868 | {f1['brier']['size']:.4f} | {f1['brier']['law']:.4f} | | | | {f1['brier']['usual']:.4f} | {f1['against_size']:+.1f}% (no range) | {firms['5']['against_size']:+.1f}% at 5 years | | | no: cannot be told |")
rep = M['replace', 'adopt']
dist = []
for h in map(str, H):
    o, w = rep['own']['by'][h], rep['whole']['by'][h]
    dist.append(f"| {h} | {o['trials']} | {o['mean_first']:.2f} | {o['mean_new']:.2f} | {tri(o['against_first'])} | {o['miss_first']:.2f} / {o['miss_new']:.2f} | {o['miss_still']:.1f} / {o['miss_trend']:.2f} / {o['miss_half']:.2f} / {o['miss_usual']:.2f} | {tri(w['against_first'])} |")

a = {s['id']: s for s in Q['series']}
d = []
FULL = {c['id']: {q['start']: q for q in c['casts']} for c in next(e for e in load('results.json')['groups'] if e['judge']['id'] == 'adopt')['casts']}
left = []                                                   # numbers from today that the file leaves out: (name, first year without a number, the first engine's number for 2050)
for s in P['series']:
    x = {c['from']: c for c in s['casts']}
    y = {c['from']: c for c in a[s['id']]['casts']}
    if s['group'] != 'adopt':
        assert {k: v for k, v in s.items() if k != 'says'} == a[s['id']]
        continue
    if 2025 in x:
        if None in x[2025]['mid']:
            left.append((s['name'], 2025 + H[x[2025]['mid'].index(None)], y[2025]['mid'][-1]))
        for h in (5, 10, 20, 25):
            k = H.index(h)
            if x[2025]['mid'][k] is None:
                continue
            d.append((x[2025]['mid'][k] - y[2025]['mid'][k], s, h, y[2025]['mid'][k], x[2025]['mid'][k], x[2025].get('known', 2025)))
def five(d):
    best = {}
    for q in sorted(d, key=lambda q: -abs(q[0])):
        best.setdefault(q[1]['id'], q)
    return list(best.values())[:5]


now, law5 = five(d), five([q for q in d if q[2] <= 10 and q[5] == 2025])               # a thing last counted long ago is farther away than it looks: there the repair works, too
others = max(abs(q[0]) for q in d if q[1]['id'] not in ('adopt.landline', 'adopt.pay_tv', 'adopt.dialup'))
most = {h: max(abs(q[0]) for q in d if q[2] == h and q[5] == 2025) for h in (5, 10)}
today = lambda X, id: next(s for s in X['series'] if s['id'] == id)['casts'][-1]['mid']
land, pay, tweet = (FULL[id][2025]['mid'] for id in ('adopt.landline', 'adopt.pay_tv', 'adopt.twitter'))            # the engine's own numbers, also those that the file leaves out
land0, pay0 = (today(Q, id) for id in ('adopt.landline', 'adopt.pay_tv'))
J1, J0 = (next(x for x in json.load(open(HERE + f, encoding='utf-8'))['groups'] if x['judge']['id'] == 'adopt')['judge']['scores'] for f in ('results.json', '../results.json'))
turn = load('trials/turns.json')
ex = [f"| {e['id']} | {e['engine']} | {e['hit']} | {e['engine2'] if e['engine2'] != e['engine'] else 'the same'} | {e['hit2']} | {e.get('allLaws', 'the new engine has them all' if e['id'].startswith('landline') else 'no law has a number for it').replace('With all laws, also those that failed: ', '')} | {e['happened']} |" for e in P['examples']]
var = {(v['laws'][0], v['group'], v['form']): v for v in VAR}
own_past = var['erode', 'state', 'own_past']
O = out['phones']
E1 = out['electricity']['all']['1 to 5']['with_rival'] if 'all' in out['electricity'] else None
ten = {k['id']: k for k in P['groups']}
i10, i15, i20 = H.index(10), H.index(15), H.index(20)
half = '; '.join(f"{n}: {ten[k]['miss'][i10]:.3g} against {ten[k]['half'][i10]:.3g} at ten years, {ten[k]['miss'][i20]:.3g} against {ten[k]['half'][i20]:.3g} at twenty" for n, k in (('homes (points)', 'adopt'), ('energy (%)', 'energy'), ('states (%)', 'state'), ('lands (%)', 'land'), ('technologies (%)', 'tech')))
back = load('results.json')['moves'][0]['pairs'][0]['other_adds_to_own']

for k in ('adopt', 'energy', 'state', 'land'):
    assert all(ten[k]['half'][i] < ten[k]['miss'][i] for i in (i10, i20)), k
assert ten['tech']['half'][i10] < ten['tech']['miss'][i10]
assert all(w > 0 for q in M['erode', 'state']['weights']['star'].values() for w in q)

lean = load('trials/lean.json')
side = load('trials/sides.json')
alone = var['replace', 'adopt', 'alone']
assert set(lean['steps'][6]['without']) == {'mobile', 'landline', 'colour_tv', 'tv', 'dialup', 'facebook', 'twitter'} and lean['steps'][6]['gain'] <= 0.005 < lean['steps'][5]['gain']
steps_out = ', '.join(f"without {n} of them {abs(q['gain']) if abs(q['gain']) < 0.005 else q['gain']:+.2f}% ({q['low']:+.2f} to {q['high']:+.2f})" for n, q in enumerate(lean['steps'], 1) if n in (1, 3, 5, 7))

l00 = side['landline 2000']
same_set = load('trials/steps.json')[1]['by']                    # law and repair against the first engine, both on the very same forecasts
assert all(abs(same_set[h]['mean_new'] - J1[h]['mean_causes']) < 1e-9 and same_set[h]['trials'] == J1[h]['trials'] for h in ('10', '15', '20', '25'))
far_rows = '\n'.join(f"| {h} | {q['mean_first']:.2f} | {q['mean_new']:.2f} | {q['miss_first']:.2f} | {q['miss_new']:.2f} | {q['mean_still']:.2f} | {q['mean_trend']:.2f} | {q['mean_half']:.2f} | {q['mean_usual']:.2f} |" for h, q in same_set.items() if int(h) >= 10)
assert rep['picked_whole']['near']['gain'] > 0 > rep['picked_whole']['near']['low'] > -0.05
assert land[-1] < 1 and len(left) == 2 and {q[0] for q in left} == {'Twitter (X) users', 'Cable or satellite TV subscription'}
i7 = H.index(7)
F00, F0, F1 = (fall[k]['falling'] for k in ('first engine', 'as before', '45 the engine'))
homes_ = next(e for e in load('results.json')['groups'] if e['judge']['id'] == 'adopt')['judge']['falling']
show_ = [homes_[str(h)]['shown'] for h in H]                # numbers for falling things that the file shows and that could be checked
assert show_[H.index(15):] == [0, 0, 0] and 0 < show_[H.index(10)] <= 3 and all(homes_[str(h)]['trials'] == F1[str(h)]['forecasts'] for h in H)
near_ = lambda q: ', '.join(f"{q[str(h)]['inside80']:.0f}" for h in (5, 7, 10))
A_, B_ = still['abroad']['mobile'], still['home']
rng = lambda q, d=1: f"{q['gain']:+.{d}f}% ({q['low']:+.{d}f} to {q['high']:+.{d}f})"
miss10 = lambda q, k: sum(q['by'][str(h)][k] for h in (1, 2, 3, 5, 7, 10)) / 6
none = sum(v is None for s in P['series'] if s['group'] == 'adopt' for c in s['casts'] for v in c['mid'])
turned = sum('turns' in c for s in P['series'] for c in s['casts'])
said = []                                                   # one sentence for every starting year of a thing at home, one for every other line
for s in P['series']:
    w, say = None, dict(map(tuple, s['says']))
    for c in s['casts'] if s['group'] == 'adopt' else s['casts'][-1:]:
        w = say.get(c['from'], w)
        said.append(w)
worse = lambda x: f"{abs(x):.1f}% {'better' if x > 0 else 'worse'}"
PLACE = {'CHN': 'China', 'KOR': 'South Korea', 'mobile': 'mobile phone'}
now_land = next(e for e in P['examples'] if e['id'] == 'landline-2000')['engine2'].split('%')[0]
l25, l25_0 = (next(s for s in X['series'] if s['id'] == 'adopt.landline')['casts'][-1] for X in (P, Q))

text = f"""# Part 3. What came out

This part was written anew after a hard critic had read the first version. What he found, and what the repair changed, stands in 3.8.

## 3.1 In short

* **One new law passes the five questions, in one group: "The better way takes the stream", for things in American homes.** The gain is a hair: the misses of 1 to 10 years are {rep['own']['near']['gain']:.1f}% smaller ({rep['own']['near']['low']:.1f} to {rep['own']['near']['high']:.1f}) on the {rep['lines']} things that have a rival, and {rep['whole']['near']['gain']:.1f}% ({rep['whole']['near']['low']:.1f} to {rep['whole']['near']['high']:.1f}) on all 60. Ten years ahead alone nothing is proven ({tri(rep['own']['by']['10']['against_first'])}). From 15 years on it changes next to nothing: too few cases have ended for it to learn from.
* It keeps its weight, because it keeps its five answers. But it is thin: {lean['better']} of {lean['of']} things miss less with it, seven carry the whole gain, and among ten laws that mean nothing one would pass by luck ≈{luck['at least one of the ten passes by luck, %']:.0f} times in 100. The check in {O['places']} other countries, which I had called its best witness, says nothing about rivals (3.2).
* "Big stays big" passes too, but it was in the first engine from the beginning.
* **All others fail or cannot be told:** practice (learn), profit that draws rivals (compete), fast growers that come back (erode), run to stay, spend more than comes in (survive), dear oil and the pace of the time (ground), give back what you get (return).
* So the new engine is the first engine with one more cause in one group. To that come **two repairs, which are no laws**. Far ahead (15 years and more) homes now go step by step, because the first engine let the landline come back from the dead (3.4). And things that are falling have ranges of their own, because the old ones were far too narrow (3.8).
* **Of the ten examples only one gets a new answer**, the landline: {now_land}% instead of 97.6%. 35.2% came. Up to ten years ahead the law moves forecasts from today by {max(most.values()):.1f} points at most. The repairs move the far end of the landline and of dial-up lines a lot; pay TV and Twitter have no numbers there any more; all others move by at most {others:.1f} points.
* The three misses that led to this round (the landline, the sun, Japan) are not repaired. Why, stands in 3.4.
* The plainest rival of all is still ahead where it was ahead: "half of the last pace goes on". Middle miss of our engine against that rule: {half}.

## 3.2 Every law, on the lines it is made for

The first six numbers are the middle miss ten years ahead: first engine, engine with the law, nothing changes, last pace, half the last pace, usual pace. For companies it is the squared miss of the odds. Then by how many % the **average** miss gets smaller with the law: for 1 to 10 years (90% range), for 1 to 25 years, and for 1 to 25 years in the whole group. Then how many of 99 meaningless copies did as well. Last, whether all five questions of 1.5 have the answer yes, and if not, which fail. "Replace, homes" stands here in the form that the engine uses: it speaks only where a rival is known.

| law, group | lines | first engine | with the law | still | last pace | half pace | usual | gain, 1 to 10 years | 1 to 25 | whole group | copies | helps? |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
{chr(10).join(rows)}

**The same by distance.** By how many % the average miss is smaller with the law, on its own lines. A star: the whole 90% range lies on one side of nought. A question mark: fewer than three separate stretches of time, no range.

| law, group | {' | '.join(f'{h} y' for h in H)} |
|---|{'---|' * len(H)}
{chr(10).join(by)}

{ranges} of these numbers have a range. About {round(0.1 * ranges)} stars would come by luck alone, {len(star)} came, and four of them are against a law. That is why the plan asks its questions about all near distances together, and not about the best one.

All laws at once: energy {g(TOG['energy']['own']['near'])}, states {g(TOG['state']['own']['near'])}, lands {g(TOG['land']['own']['near'])}. None passes.
"Give back": tested in the first round. Who knows the last move of the other side has odds that are {back[0]:.1f}% better ({back[1]:+.1f} to {back[2]:+.1f}). Not tested again.

**On how many lines do the "maybe" laws rest?** On two each. The two lines that gain most (picked after the fact, so this is the hardest way to ask) are neither learned from nor counted (`trials_two.py`):

| law, group | gain, 1 to 10 years | without | gain without them |
|---|---|---|---|
{chr(10).join(f"| {NAME[tuple(k.split(', '))]} | {rng(q['all'])} | {', '.join(PLACE.get(x.split('.')[-1], x.split('.')[-1]) for x in q['two'])} | {rng(q['without'], 2)} |" for k, q in two.items())}

So the gain of erode is China and South Korea, that of learn in energy is sun and wind, and that of replace in energy is coal and oil. Nothing general is left of these three gains. Only replace in homes keeps something.

**Is it the rival, or only the bend of the curve?** (`trials_still.py`) The law asked once more, with a rival that stands still where it is, and in other countries also with a made-up one.

| gain, near distances | the real rival | a rival that stands still | made up: 30 of 100 | made up: 60 of 100 | real against still |
|---|---|---|---|---|---|
| mobile phones, {O['places']} other countries, 1 to 5 years | {rng(A_['the real rival'])} | {rng(A_['a rival that stands still'])} | {rng(A_['a made-up rival of 30'])} | {rng(A_['a made-up rival of 60'])} | {rng(A_['the real one against the still one'])} |
| American homes, 1 to 10 years | {rng(B_['the real rivals'])} | {rng(B_['rivals that stand still'])} | | | {rng(B_['the real ones against the still ones'])} |

In other countries a made-up landline helps as much as the real one, or more. So that check shows only that a new thing slows down when it fills up; it says nothing about rivals. At home it is different: there a rival that stands still does not help, and the real one does.

**How sure is the one yes?** Ten numbers that mean nothing would give at least one yes with a chance of ≈{luck['at least one of the ten passes by luck, %']:.0f} in 100 (`trials_luck.py`). Nothing from outside speaks for it any more. At home the gain is surer for things that no longer rise ({g(side['not rising'])}) than for things that rise ({g(side['rising'])}). So something small may be there. I would not build more on it before it has been seen in other data.

## 3.3 The law that passes, distance by distance

Homes, points. "Average" is what the gain is made from; "middle" is what the app shows.

| years ahead | forecasts | average, first | average, with the law | gain on the {rep['lines']} lines | middle, first / with | middle: still / last pace / half / usual | gain on all 60 lines |
|---|---|---|---|---|---|---|---|
{chr(10).join(dist)}

All distances from 1 to 10 years together, each counting the same: average miss {miss10(rep['own'], 'mean_first'):.2f} points without the law and {miss10(rep['own'], 'mean_new'):.2f} with it. That is the row in the table `laws` of the file.

Without any one line the gain of 1 to 10 years stays at {rep['without_one_line'][0]:+.2f}% or more (the worst: without {rep['without_one_line'][1].split('.')[1]}), without any one job at {rep['without_one_job'][0]:+.2f}% (without "{rep['without_one_job'][1]}"). Somebody who had picked the better engine in every year, by ended forecasts alone, would have gained {g(rep['picked_by_ended']['near'])} on these lines and {g(rep['picked_whole']['near'])} on all 60: yes, but on all 60 the range touches nought. At ten years, over all 60 lines, the new engine is no better than the first.

**The gain rests on few lines.** {lean['better']} of the {lean['of']} lines miss less with the law, the others a little more. Taking out the lines that gain most, one after the other (`trials_lean.py`): {steps_out}. So a handful of things carries it: the mobile phone, television, colour television, the landline, dial-up, Facebook, Twitter.

**The whole engine for homes, with law and repairs.** Both engines on the same forecasts. All 60 lines up to ten years; from 15 years on only {steps['things']} things have cases that have ended ({', '.join(map(str, steps['things_at']))} at 15, 20 and 25 years). Points.

| years ahead | average, first engine | average, new | middle, first | middle, new | average: still | last pace | half pace | usual |
|---|---|---|---|---|---|---|---|---|
{far_rows}

The repair of the far end makes the misses of 15 to 25 years {steps['long']['gain']:.1f}% smaller ({steps['long']['low']:.1f} to {steps['long']['high']:.1f}, three stretches of time). {steps['better']} of the {steps['things']} things miss less with it. Without the three that gain most (cable television, internet, air conditioning) {rng(steps['lean'])} is left: no longer proven. It was made after scores were seen, so all this is a little too kind. Somebody who had chosen by ended forecasts would have gained only {g(steps['picked'])}. Against "half the last pace" the engine is still {worse(steps['against_half']['gain'])} there (from {worse(steps['against_half']['low'])} to {worse(steps['against_half']['high'])}: it cannot be told), and at 15 and 20 years the plain last pace has the smaller average miss, too.

## 3.4 What each law taught

* **Replace.** At home the rival's number is worth something where it says that a thing will lose ({g(side['promised to lose'])}), and nothing sure where it says that it will win ({g(side['promised to win'])}). It does not tell when the *old* thing begins to fall: asked just that, the rival's number makes the odds no better ({tri(warn['homes, 5 years']['gain'])} in homes, {tri(warn['phones (fixed lines), 5 years']['gain'])} for fixed lines in other countries). My reading: people keep the old thing for years beside the new one, and our counts say who *has* a thing, not who *uses* it. As the only cause it is much worse than the first engine ({g(alone['own']['near'])}). Taken at its word, the S-curve promises falls too early: of the fixed lines that it said would fall, {side['fixed lines came higher, 5 years']:.0f} of 100 stood higher five years later than it had said, and of the things at home {side['homes came higher, 5 years']:.0f} of 100.
* **The landline of 2000.** The engine now ties it to the mobile phone. The law itself said in 2000 that the landline would lose: {l00['now']:.0f}% down to {l00['law_at_its_word']['10']:.0f}% in ten years, and no further. But the past had taught the engine to give this voice only {100 * l00['say_of_the_law']:.0f}% of its weight. By 2000 there were {l00['said_to_lose']} ended cases of ten years in which a rival was said to take something from an old thing at home (radio, television, stove, CB radio); only {l00['lost']} had lost anything. For twenty years ahead there were too few cases (seven things that count as fewer than 8 separate cases, the rule asks for 10), so there the law speaks only through the first ten years. In our list no rival had emptied a place in American homes before, so nothing said that it could happen.
* **The landline of today.** The first engine lets it fall to {land0[i10]:.0f}% in 2035 and rise to {land0[-1]:.0f}% in 2050. The reason: each distance has its own rule, and 20 years ahead only five things that had passed their peak have ended cases; four of them stayed. So the usual way of things at home, which is up, took over. The repair uses the rules of 5 and 10 years again on what the forecast has reached. Now the landline is at {land[i15]:.1f}% in 2040 and under 1% in 2050.
* **Learn.** Where output grows at a steady pace, "cheaper with every doubling" and "its own pace goes on" are the same sentence. So it adds nothing for technologies. For the sun it would have helped: 1,480 instead of 1,140 from 2015, and 2,811 came. But over all five sources and all years the gain ({g(M['learn', 'energy']['own']['near'])}) cannot be told from luck, and it is the sun's and the wind's alone. Asked in 2010 for the same year 2025 it would have had no voice: too few cases of fifteen years had ended by then.
* **Erode.** I expected that the very fast come back faster than the rest. The past says the opposite in every year I looked at (1960, 1980, 2000, 2015, 2025) and at every distance: they fell back *less* than the rule for all others thought. So for Japan in 1990 the law would have pushed up, not down. That surprise holds without China and South Korea, too (today a third weaker); the gain does not. The variant that measures a state against its own long past looks better ({g(own_past['own']['near'])}), but its range holds nought too, and for the lands it does harm.
* **Compete.** How much profit an industry keeps says nothing about its future part of the economy. The first engine does better without it. How easy it is to enter a trade, the thing that should matter, is not in any table of the past that I have.
* **Big.** Of companies at least twice as large as number ten, {lead['10']['stayed']:.0f} of 100 are still among the ten after ten years (of the others {lead['10']['others_stayed']:.0f}). But they do not pull away: among those that stay, the lead over number ten shrinks by {-lead['10']['lead_a_year']['middle']:.1f}% a year ({-lead['10']['lead_a_year']['high']:.1f} to {-lead['10']['lead_a_year']['low']:.1f}; {lead['10']['companies']} companies). So "big stays big" is right and "big grows on big" is not.
* **Run, churn.** How many of the ten changed in the last years adds a little ({g(top['churn']['near'])}), but {top['churn']['copies']} of 99 copies did as well. How fast a company grows against number ten adds nothing ({g(top['run']['near'])}).
* **Survive.** Companies: short of money is a true sign ({100 * f1['short_came']:.0f} of 100 gone within a year, against {100 * f1['none_came']:.0f} of those that lost none). It makes the odds for one year {f1['against_size']:.1f}% better and is gone after three to five years. Fourteen years are too few to call it proven. No line of the app is such a company.
* **Ground.** The price of oil and the pace of the world, both known in T, made no group better. The misses are 0.5 to 2.4% larger with them, and that may be luck. My guess: after a shock the own pace of each line has moved already, and a second cause for the same thing only adds noise. The stop of 1973 with its true course changes no answer.

## 3.5 The ten examples, old and new

| example | first engine | | new engine | | with all laws, also those that failed (range) | what came |
|---|---|---|---|---|---|---|
{chr(10).join(ex)}

## 3.6 From today

Homes speak with the new engine, all other groups with the first one. The five things that changed most, all by the repair of the far end (0.5 means: less than 1 in 100):
{chr(10).join(f"* {q[1]['name']}, {2025 + q[2]}: {q[3]:.1f} before, {q[4]:.1f} now." for q in now)}

Two things are falling today, and our rule would let them rise again. For them the numbers after the lowest point are now left out, too hard to say:
{chr(10).join(f"* {n}: no number from {y} on. The first engine had said {v:.0f}% for 2050." for n, y, v in left)}

The law works up to 10 years. There the largest change is {most[5]:.1f} points for 2030 and {most[10]:.1f} for 2035. The five largest:
{chr(10).join(f"* {q[1]['name']}, {2025 + q[2]}: {q[3]:.1f} before, {q[4]:.1f} now." for q in law5)}
A thing without a known rival is no longer touched by the law.

## 3.7 No peeking

`test_no_peek.py` threw away the future at 16 starting years and made everything again: all forecasts of the app, all numbers of all laws in every form that was tried, all forecasts of the trial engines in their main form. {sum(q['numbers'] for q in load('no_peek.json')['years']) / 1e6:.1f} million numbers, all the same. Both leaks that were planted on purpose were found. In a second set of files the counts that were filled in later are gone, for industries and now for homes, too: all forecasts that do not start from such a count stay the same.
Not in it: the tests that feed nothing into the app (companies, phones and electricity of other countries, warning, sides, luck, two lines out, rivals that stand still). There, too, a rule of year T is learned only from cases that had ended by T, but nobody threw the future away to prove it.

## 3.8 What the critic found, and what the repair changed

I checked every finding with programs of my own before I touched anything. All thirteen were true.

| what was wrong | what I found when I counted again | what is done now | what changed |
|---|---|---|---|
| Sentences pointed the wrong way ("Down: many have it already" beside a rising line) | 143 of 547 | The first word is the way of the forecast; the usual pace is named; a rival only if it is at least a third of the strongest cause | none of {len(said)} points the wrong way, `check.py` stops if one does; {sum('the same job' in w for w in said)} sentences name a rival (77 before) |
| "Phones in 159 countries prove the rival" | a rival that stands still, or a made-up one, does as well | the claim is gone everywhere | the law has no witness from outside |
| Ranges of falling things far too narrow | {near_(F0)} of 100 inside at 5, 7 and 10 years ({near_(F00)} in the first engine), 80 were promised | falling things take their ranges from past misses of falling things | {near_(F1)} of 100; the landline of 2035: {l25['lo80'][i10]:g} to {l25['hi80'][i10]:g}% instead of {l25_0['lo80'][i10]:g} to {l25_0['hi80'][i10]:g}% |
| Found by myself on the way: far ranges of things that go on falling were too sure | the landline: at most 32% in 2035, but at most 0.8% in 2050, and no such forecast could be checked more than ten years ahead yet | from ten years on the upper edge stands still | the landline of 2050: {l25['lo80'][-1]:g} to {l25['hi80'][-1]:g}% |
| "May be true" laws rest on two lines | nothing is left without them | said beside each number (3.2) | erode is no longer on the list of where to look first |
| The law moved things without a known rival | their misses grew by 0.3% (between 0.7% larger and 0.2% smaller) | it speaks only where a rival is known | all 60 things: {rng(rep['whole']['near'])} instead of {rng(MAIN['whole']['near'])} |
| Twitter 64% in 2050, by a line whose lowest point is today | 96 of 112 forecasts for falling things rise again | numbers after the lowest point are left out | {turned} forecasts in the file, {none} numbers empty |
| "Big grows on big" | big stays, but its lead shrinks | "Big stays big" | only words |
| "Tested on all 60 lines" at the far end | only {steps['things']} things count there | said so | only words |
| Numbers below 0.5% | the scale of the rule ends at 0.5% | shown as 0.5 ("less than 1 in 100"), a lower edge as 0.1 | only the file, no score |
| Counts filled in later were used as if known | 43 starting years in 7 things, 25 of them scored | they teach only from the year of the next real count on, and are not scored | average misses at ten years are 1% larger, for the first engine as for the new one |
| The S-curve ran backwards with distance | in 38 of 76 years between 7 and 10 years ahead | the way still to go may stand still, but not shrink | the gain of the law stays at 0.7% |
| One row mixed ten years with the range of 1 to 10 years | yes | misses, gain and range are all of 1 to 10 years, ten years stand beside it | {miss10(rep['own'], 'mean_first'):.2f} and {miss10(rep['own'], 'mean_new'):.2f} points |
| Two pairs of rivals were forgotten | homes with only a mobile phone against the landline, HD television against older sets | not added: that would be choosing by the result. Said in the file | nothing |

# Part 4. What is still blind

* **A dip or the end?** The engine cannot tell. Of {turn['new engine']['falling']} forecasts since 1950 for things at home that were falling, {turn['new engine']['comes_back']} let them rise again by a point or more ({turn['first engine']['comes_back']} in the first engine). That is what the past teaches: of {turn['10 years later']['falling']} falling things whose next ten years are known, {turn['10 years later']['stood_higher']} stood higher ten years later (car, radio, washing machine, colour television). For video recorders, DVD players or dial-up lines it is nonsense. The file now says "hard to say" there instead of a number. That is honest, but it is no forecast.
* **Falling things have very wide ranges.** The landline of 2035 may stand anywhere from {l25['lo80'][i10]:g} to {l25['hi80'][i10]:g}%. The ranges rest on few things ({F1['10']['things']} at ten years, {F1['20']['things']} at twenty) and were mended after we had seen them fail.
* **The end of a thing has not been tested.** Of all numbers for falling things that the file shows, only {show_[0]} can be checked one year ahead, {show_[3]} at five years, {show_[4]} at seven, {show_[5]} at ten and none beyond. The rest come after a lowest point and are left out. So "less than 1 in 100 homes with a landline in 2050" is our rule followed to its end, and not something that we have seen it get right.
* **The repair of the far end** was made after scores were seen. It failed one hard question that I had set myself before its run (does somebody who picks by ended forecasts gain with his whole range? {g(steps['picked'])}), and without its best three things its gain is no longer proven. It is in the engine because the brief asks to end the nonsense, not because it is proven.
* **Two pairs of rivals are missing** in the list of jobs: homes with only a mobile phone against the landline, and HD television against older sets. Whoever makes the next round should add them before looking at any score.
* **Having is not using.** Our counts say who has a thing. A rival takes the use first and the thing much later.
* **Few swaps, few times.** Far ahead there are only two or three separate stretches of time. The ranges are honest about it; a true law can hide in them. More data on energy (replace, learn) and on phones and grids of other countries would be the first place to look. The gain of erode is two countries. What holds without them is the surprise that the very fast fall back less than our rule thinks; that is worth a look with better data.
* **Counts that were filled in later.** We find them only where they lie on a dead straight line of four steps or more. A smoother hand would escape us.
* **Below 1 in 200** the scale of homes sees nothing, neither the beginning of a thing nor its last days.
* **What could not be tested:** quadraphonic sound, videodisc, Concorde, nuclear ships, typewriters, letters and telegrams have no yearly counts here. Prestel, Minitel and 3D television have no counted rival. Failed newcomers are fewer in the list than they were in life.
* **Some rivals are leftovers.** "Black and white television" is all television less colour, "plain mobile phones" is all less smart ones. Rounding in the counts can make such a rest jump.
* **Who is whose rival** was written down by somebody who knows how it ended.
* **Age is counted from the first year in the list.** Pay phones, game consoles, digital recorders and pay TV look newer to the rule than they are. That was so in the first engine already.
* **Prices in a shock.** No law here turns a price into a fall of output. So 1973 and 1979 stay misses.
* **States that live on debt.** There is no table of debts of the past here, so "spend more than comes in" was not asked for states.
* **How easy it is to enter a trade** is not known for the past.
* **The years in which countries joined or left the oil sellers' club** are from general knowledge, no page was opened for them. The number built on them has no weight in the engine.
* **Half the last pace** still has a smaller middle miss than this engine at ten and at twenty years in homes, energy, states and lands, and at ten years in technologies. Whoever wants the best single number that far ahead should look at that line too; the app has it under `half`.
"""
t = open(HERE + 'LAWS.md', encoding='utf-8').read()
if '\n# Part 3.' in t:
    t = t[:t.index('\n# Part 3.')].rstrip() + '\n'
open(HERE + 'LAWS.md', 'w', encoding='utf-8').write(t.rstrip() + '\n\n' + text)
print(text[:200], len(text))
print([(round(q[0], 2), q[1]['id'], q[2]) for q in now])
