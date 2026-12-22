"""The file for the app. The average earned its place in no group (average.json, decision), so by the brief the file of the second round is handed over: LAWS/predict.json (place.py says where that is).
Added, and nothing else:
  1 the mark `turns: true` on forecasts of falling things that rise again, now also outside homes, given by what was known in the starting year (turning.py)
  2 `words.turns`, which explains the mark; it had said "Homes only"
  3 `words.known`, which was missing: what the field `known` means, and from where `why` counts then
With these three taken away again the file is the old one to the last byte. This program checks that every time.
If the decision ever came out otherwise, it stops: an average that speaks needs its own numbers, ranges, causes and words.

Run after turning.py: python3 hand_over.py        writes predict.json"""
import hashlib
import json
from place import HERE, LAWS

GROUP = dict(billionaires='wealth')                       # two lines of the group `wealth` stand under their own name in the file
KNOWN = ('Only where the newest number, or the newest record, is older than the starting year: the year it is from. The forecast starts from that number, and `why` counts the change from it to ten years after `from`.')


def text_of(P):
    return json.dumps(P, ensure_ascii=False, separators=(',', ':'), allow_nan=False)


def key_of(s):
    """group and line as the test calls them"""
    g = GROUP.get(s['group'], s['group'])
    return g, s['id'] if g in ('tech', 'adopt', 'energy') else s['id'].split('.', 1)[1]


def sentence(T):
    """The app's own program (../app/finish.py) looks for "so many of 100 for things in homes" and "for shares of industries" in this text: these words must stay."""
    rec = lambda g: T['groups'][g]['engine']['past']
    free, few = [k for k in T['groups'] if k not in T['markedToday']], [k for k in T['markedToday'] if rec(k)['forecasts'] < 10]
    assert set(free) == {'state', 'land', 'total', 'land_total', 'tech', 'industry_size', 'energy'} and set(few) == {'people', 'land_people', 'wealth'} and set(T['markedToday']) == {'industry', 'adopt', *few}, 'the words below name the groups'
    lo, hi = min(rec(k)['rose'] for k in free), max(rec(k)['rose'] for k in free)
    return ('The thing is falling in the starting year, but the forecast lets it rise again. Do not lean on that rise. '
            f'How many such turns came true so far: {rec("adopt")["rose"]:.0f} of 100 for things in homes, {rec("industry")["rose"]:.0f} of 100 for shares of industries, {lo:.0f} to {hi:.0f} of 100 for all that countries make, whole industries, technologies and energy. '
            '"Came true" means that the thing later stood higher than at its lowest point, by however little. '
            'Homes: every such forecast has the mark, and its numbers after the lowest point are left out. We chose that later, because our rule had let the landline phone come back again and again. The scores still count those numbers. '
            'All other lines: the numbers stay, and the mark goes by what was known in the starting year. It is given if fewer than two in three of such turns had come true by then, or if fewer than ten had ended, which is too few to tell. '
            'Today shares of industries, numbers of people and fortunes have it.')


def make():
    with open(LAWS + 'predict.json', encoding='utf-8') as f:
        old = f.read()
    P, T, A = json.loads(old), json.load(open(HERE + 'turning.json', encoding='utf-8')), json.load(open(HERE + 'average.json', encoding='utf-8'))
    assert text_of(P) == old, 'this file cannot be written again byte for byte'
    assert set(A['decision']['who'].values()) == {'engine'}, 'the average speaks somewhere: this program is not enough'
    marks = {(m['group'], m['id'], m['start']) for m in T['turns'] if m['who'] == 'engine' and m['mark']}
    had, new = 0, {}
    for s in P['series']:
        g, line = key_of(s)
        for i, c in enumerate(s['casts']):
            m = (g, line, c['from']) in marks
            marks.discard((g, line, c['from']))
            if g == 'adopt':
                assert bool(c.get('turns')) == m, (s['id'], c['from'], 'the second round and this one do not mark the same forecasts of homes')
                had += m
            elif m:
                assert 'turns' not in c
                k = list(c)                                    # the mark stands where it stands for homes: in front of the numbers
                at = k.index('mid')
                s['casts'][i] = {**{x: c[x] for x in k[:at]}, 'turns': True, **{x: c[x] for x in k[at:]}}
                new.setdefault(s['group'], []).append((s['id'], c['from']))
    P['words']['turns'] = sentence(T)
    assert 'known' not in P['words']
    P['words']['known'] = KNOWN
    return old, P, had, new, sorted(marks)


def back(P, old):
    """the new file without what was added: must be the old one, byte for byte"""
    Q, O = json.loads(text_of(P)), json.loads(old)
    for s in Q['series']:
        if s['group'] != 'adopt':
            for c in s['casts']:
                c.pop('turns', None)
    Q['words']['turns'] = O['words']['turns']
    Q['words'].pop('known')
    return text_of(Q)


if __name__ == '__main__':
    old, P, had, new, rest = make()
    assert back(P, old) == old
    with open(HERE + 'predict.json', 'w', encoding='utf-8') as f:
        f.write(text_of(P))
    sha = lambda x: hashlib.sha256(x.encode()).hexdigest()
    print(f'marks: {had} on homes as before, {sum(map(len, new.values()))} new ({", ".join(f"{g} {len(v)}" for g, v in new.items())}); {len(rest)} more belong to forecasts that are not in the file')
    print(f'without the new marks and the two texts the file is that of the second round to the last byte ({sha(old)[:16]}); new file {len(text_of(P).encode()):,} bytes, {sha(text_of(P))[:16]}')
    print(P['words']['turns'])
    print(P['words']['known'])
