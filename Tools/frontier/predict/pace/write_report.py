"""Puts the tables of PACE.md between its marks, from pace.json, so that no number is copied by hand. Run after pace.py: python3 write_report.py"""
import json
import os
import re
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
J = json.load(open(HERE + 'pace.json', encoding='utf-8'))
R = J['groups']
NAME = dict(people='States, people', land_people='Lands, people', state='States, output per person', land='Lands, output per person', total='States, whole output', land_total='Lands, whole output', industry='Industries, share', industry_size='Industries, size',
            tech='Technologies', adopt='Things in American homes', energy='World energy by source', wealth='Wealth of the richest 1%', billionaires='Billionaires')
years = lambda x: 'no end' if x in ('inf', None) else f'{x:g}'
g = lambda q: '?' if q['gain'] is None else f"{q['gain']:+.0f}" + (f" ({q['low']:+.0f} to {q['high']:+.0f})" if q['low'] is not None else ' (no range)')
law = ['| what | fades with τ of (years, today) | better than "nothing changes" | than the last pace | than half the last pace | holds? | than the picked one, 1 to 10 years | proven? |', '|---|---|---|---|---|---|---|---|']
eng = ['| what | than the engine, 1 to 10 years | 1 to 25 years | questions with a yes | τ from pairs ended by 1989 | from pairs begun since 1990 | agree? |', '|---|---|---|---|---|---|---|']
left = ['| what | 1 year | 3 | 5 | 10 | 25 |', '|---|---|---|---|---|---|']
for k, n in NAME.items():
    r = R[k]
    a = r['five']['against']
    law.append(f"| {n} | {years(r['now'])} | {g(a['still']['far'])} | {g(a['trend']['far'])} | {g(a['half']['far'])} | {'**yes**' if r['law'] else 'no'} | {g(r['against_picked']['near'])} | {'yes' if r['proven_over_picked'] else 'no'} |")
    yes = [q[0] for q, v in r['five']['answers'].items() if v]
    t = r['halves']
    eng.append(f"| {n} | {g(r['five']['near'])} | {g(r['five']['far'])} | {', '.join(yes) or 'none'} | {years(t['until1989']) if t['until1989'] is not None else 'too few'} | {years(t['since1990']) if t['since1990'] is not None else 'too few'} | {'yes' if t['agree'] else 'no'} |")
    if not k.startswith('land'):
        s = r['shares_now']
        left.append(f"| {n} | " + ' | '.join(f"{100 * s[h][0]:.0f} ({100 * s[h][1]:.0f})" for h in ('1', '3', '5', '10', '25')) + ' |')
T = open(HERE + 'PACE.md', encoding='utf-8').read()
for name, rows in (('law', law), ('engine', eng), ('left', left)):
    T, n = re.subn(rf'(<!-- {name} -->\n).*?(<!-- end -->)', lambda m: m[1] + '\n'.join(rows) + '\n' + m[2], T, flags=re.S)
    assert n == 1, name
open(HERE + 'PACE.md', 'w', encoding='utf-8').write(T)
