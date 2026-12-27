#!/usr/bin/env python3
"""Gaps, sums and counts in lists.json (order R23, part C). What can be counted from the names is counted again here."""
import datetime, json, pathlib, re

d = json.loads((pathlib.Path(__file__).parent / 'lists.json').read_text(encoding='utf-8'))
src, bad, note = d['sources'], [], []
for k, s in src.items():
    if not (s.get('url') and s.get('read')):
        bad.append(f'source {k}: no link or day')
for part in ('ten', 'richest', 'houses'):
    for r in d[part]:
        if not r.get('sources') or any(s not in src for s in r['sources']):
            bad.append(f'{part} {r["year"]}: source missing')

ids = {}
for e in d['ten']:
    y, n = e['year'], e['names']
    above = e.get('second_source_above_tenth_not_added', [])
    if len(n) != (10 if e['complete'] else 5):
        bad.append(f'ten {y}: {len(n)} names')
    if len({x['name'] for x in n + e.get('fell_out', []) + above}) != len(n + e.get('fell_out', []) + above):
        bad.append(f'ten {y}: a firm twice, or among the ten and outside')
    if [x['rank'] for x in n] != list(range(1, len(n) + 1)):
        bad.append(f'ten {y}: ranks')
    for a, b in zip(n, n[1:]):
        if b['value_bn_usd'] > a['value_bn_usd']:
            note.append(f'ten {y}: {b["name"]} above {a["name"]} by value, order as printed')
    try:
        if datetime.date.fromisoformat(e['as_of']).year != y:
            bad.append(f'ten {y}: day {e["as_of"]}')
    except (TypeError, ValueError):
        bad.append(f'ten {y}: no day')
    for x in n:
        if ids.setdefault(x['name'], x.get('id')) != x.get('id'):
            bad.append(f'ten {y}: {x["name"]} has two ids')
    for x in n + above:
        if x.get('source', e['sources'][0]) not in e['sources']:
            bad.append(f'ten {y}: {x["name"]}: its source does not stand in the row')
    for x in above:
        if not x.get('why') or x['value_bn_usd'] <= n[-1]['value_bn_usd']:
            bad.append(f'ten {y}: {x["name"]} left out without a reason, or not above the tenth')
ends = [e['year'] for e in d['ten'] if e['year_end']]
if ends != list(range(2006, 2026)):
    bad.append(f'year ends: {ends}')

JOINED = {'Walton', 'Albrecht', 'Rausing', 'Thomson', 'Mori'}


def who(entry, family):
    """The persons behind an entry; a family joins them only where asked."""
    bare = re.sub(r' & (family|brothers)$', '', entry)
    two = re.fullmatch(r'(\S+) and (\S+) (\S+)', bare)
    out = {f'{two[1]} {two[3]}', f'{two[2]} {two[3]}'} if two else {bare}
    if entry.endswith(' & family'):
        out.add(bare.split()[-1] + ' family')
    return out | (JOINED & set(bare.split()) if family else set())


rich = {r['year']: r for r in d['richest']}
if [r['year'] for r in d['richest']] != list(range(1987, 2027)):
    bad.append('richest: a year is missing or double')
for y, r in rich.items():
    if len(r['top']) != r['entries'] or r['entries'] < 10 or len(set(r['top'])) != len(r['top']):
        bad.append(f'richest {y}: {len(r["top"])} names')
    if r['first_entry'] != r['top'][0]:
        bad.append(f'richest {y}: first is {r["top"][0]}, not {r["first_entry"]}')
    for k in (1, 5):
        for end, family in (('', False), ('_by_family', True)):
            later = set().union(*(who(x, family) for x in rich[y + k]['top'])) if y + k in rich else None
            count = None if later is None else sum(bool(who(x, family) & later) for x in r['top'])
            if count != r[f'still_after_{k}{end}']:
                bad.append(f'richest {y}: still_after_{k}{end} is {count}, not {r[f"still_after_{k}{end}"]}')

h = d['houses']
if [r['year'] for r in h] != list(range(1948, 2027, 2)):
    bad.append('houses: a year is missing')
for r, before in zip(h, [None] + h):
    seats = {'D': r['democrats'], 'R': r['republicans']}
    old = {'D': before['democrats'], 'R': before['republicans']} if before else {r['presidents_party']: r['seats_before']}
    p, w = r['presidents_party'], r.get('winner_party')
    if (r['seats_before'], r['seats_after'], r['house_change']) != (old[p], seats[p], seats[p] - old[p]):
        bad.append(f'houses {r["year"]}: does not add up')
    if not 430 <= sum(seats.values()) <= 437:
        bad.append(f'houses {r["year"]}: {sum(seats.values())} seats')
    if r['presidency'] != ((None if w is None else 'held' if w == p else 'lost') if r['kind'] == 'presidential' else None) or (r['kind'] == 'presidential') != (w is not None):
        bad.append(f'houses {r["year"]}: presidency')
    for key, party in (('app_published_change', p), ('app_published_change_winner', w)):
        if r.get(key) is not None and r[key] != seats[party] - old[party]:
            note.append(f'houses {r["year"]}: counted {seats[party] - old[party]} for {party}, APP prints {r[key]}')


def stayed(lists, k):
    """How many of the first ten are among them k years later, in the mean."""
    n = [len(set(v) & set(lists[y + k])) for y, v in lists.items() if y + k in lists]
    return f'{sum(n) / len(n):.1f} of 10 after {k} (mean of {len(n)})'


firms = {e['year']: [x['name'] for x in e['names']] for e in d['ten'] if e['year_end']}
print(len(d['ten']), 'lists of ten,', len(rich), 'rich years,', len(h), 'elections,', len(d['names']), 'names')
print('firms, year ends:', stayed(firms, 1) + ',', stayed(firms, 5))
for k in (1, 5):
    n = [r[f'still_after_{k}'] for r in d['richest'] if r[f'still_after_{k}'] is not None]
    print(f'richest: {sum(n) / len(n):.1f} after {k} (mean of {len(n)})')
print('presidency lost:', sum(r['presidency'] == 'lost' for r in h), 'of', sum(r['presidency'] is not None for r in h),
      '| seats lost in mid-terms:', sum(r['house_change'] < 0 for r in h if r['kind'] == 'midterm'), 'of', sum(r['kind'] == 'midterm' for r in h))
print('faults:', len(bad), *bad, sep='\n  ')
print('to know:', len(note), *note, sep='\n  ')
raise SystemExit(bool(bad))
