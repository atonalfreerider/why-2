"""Puts the tables of STOPS.md between its marks, from stops.json, and writes for the app how often the Tree told whether. Run after stops.py: python3 write_report.py"""
import json
import os
import re
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
R = json.load(open(HERE + 'stops.json', encoding='utf-8'))
NAME = {'tree': 'the rule of the Tree (b)', 'money': 'the money rule (a)', 'thrift': 'with thrift (c)', 'price': 'with a price (d)', 'old': 'the small chain engine of round one', 'all of it': 'lost × need', 'nothing': 'nothing happens', 'known price (information)': '*the price that really came, known beforehand*'}
n1 = lambda x: f'{x:.1f}'
A, B, C = R['given']['marks'], R['plain']['marks'], R['a rise counts as no fall']['given']
marks = ['| rule | middle miss | mean miss | harm told right, of 21 | order | *plain values:* middle | mean | harm |', '|---|---|---|---|---|---|---|---|']
for k, n in NAME.items():
    a, b = A[k], B[k]
    marks.append(f"| {n} | {n1(a['middle'])} | {n1(a['mean'])} | {a['harm']} | {'' if a['order'] is None else format(a['order'], '.2f')} | {n1(b['middle'])} | {n1(b['mean'])} | {b['harm']} |")
rows = ['| stop | came | the Tree says | money rule | with thrift | with a price | the Tree with plain values | guessed inputs |', '|---|---|---|---|---|---|---|---|']
for i, e in enumerate(R['events']):
    s, p = R['given']['said'], R['plain']['said']
    f = lambda x: f'{-100 * x:.1f}'.replace('-0.0', '0.0')
    rows.append(f"| {e['id']}{'*' if e['id'] == 'carchips-2021' else ''} | {f(e['happened'])} | {f(s['tree'][i])} | {f(s['money'][i])} | {f(s['thrift'][i])} | {f(s['price'][i])} | {f(p['tree'][i])} | {', '.join(e['guessed']) or 'none'} |")
T = open(HERE + 'STOPS.md', encoding='utf-8').read()
for name, t in (('marks', marks), ('rows', rows)):
    T, n = re.subn(rf'(<!-- {name} -->\n).*?(<!-- end -->)', lambda m: m[1] + '\n'.join(t) + '\n' + m[2], T, flags=re.S)
    assert n == 1, name
open(HERE + 'STOPS.md', 'w', encoding='utf-8').write(T)

# what the app says beside its own numbers
with open(HERE + '../../../../Assets/Resources/Data/frontier/stops-tried.json', 'w', encoding='utf-8') as out:
    json.dump({'of': A['tree']['of'], 'whether': A['tree']['harm']}, out)
    out.write('\n')
