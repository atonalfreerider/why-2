"""Checks an edition of the register and scores what has come so far.

    python3 score.py 2026-12          check the file, then score it with outcomes.json
    python3 score.py 2026-12 due      which questions can be read by today

outcomes.json is the only file that grows: {"2026-12": {"question id": {"came": 3370 | true | false | "void", "read": "2027-07-02", "source": "https://...", "note": "..."}}}

Chances: the Brier score (the square of what was missed; 0 is perfect, saying one half always gives 0.25) and the log score. Ranges: the pinball loss at 5, 25, 50, 75 and 95 of 100, on the
scale of the question (logarithm for amounts, odds for shares, else plain), divided by the width of our own range from 5 to 95, so that every question weighs about the same (the simple guess has
that width too, so this favours neither), and how often the truth fell inside the middle 50 and the middle 90.
All totals compare the voices on the same questions: those where a rule of ours spoke and all three voices are there. Questions where `ours` is only judged stand on lines of their own. Questions
of one family hang together, so the last lines count families, chances and ranges apart."""
import datetime
import hashlib
import json
import math
import os
import sys
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
TO = dict(log=math.log, odds=lambda x: math.log(x / (100 - x)), plain=lambda x: x)
VOICES = ('ours', 'simple', 'hunch')


def load(edition):
    raw = open(HERE + edition + '.json', 'rb').read()
    mark = open(HERE + edition + '.sha256').read().split()[0] if os.path.exists(HERE + edition + '.sha256') else None
    return json.loads(raw), hashlib.sha256(raw).hexdigest(), mark


def check(d):
    """what would make a question unfair or impossible to settle"""
    bad, seen = [], set()
    for q in d['questions']:
        say = lambda w: bad.append(f"{q.get('id')}: {w}")
        if q['id'] in seen:
            say('twice')
        seen.add(q['id'])
        for k in ('text', 'settles', 'how', 'by', 'simple_by', 'family'):
            if not q.get(k):
                say(f'no {k}')
        try:
            if datetime.date.fromisoformat(q['closes']) <= datetime.date.fromisoformat(d['locked']) or q['read'] < q['closes'][:7]:
                say('days are wrong')
        except ValueError:
            say('no day')
        if not q['closes'] <= '2036-12-31':
            say('closes after 2036')
        for v in VOICES:
            x = q[v]
            if x is None:
                if v != 'hunch':
                    say(f'{v} is silent')
            elif q['kind'] == 'chance':
                if not 0 < x < 1:
                    say(f'{v} is sure')
            else:
                if len(x) != 5 or any(b < a for a, b in zip(x, x[1:])) or x[0] == x[4]:
                    say(f'{v}: range out of order')
                if q['scale'] == 'odds' and not 0 < x[0] <= x[4] < 100 or q['scale'] == 'log' and x[0] <= 0:
                    say(f'{v}: outside the scale')
        if q['hunch'] is None and q['by'] != 'judged':
            say('a rule without a hunch beside it')
    return bad


def pinball(q, x, came):
    f = TO[q['scale']]
    if q['scale'] == 'odds':
        came = min(max(came, .01), 99.99)
    y = f(came)
    return sum(max(p / 100 * (y - f(a)), (p / 100 - 1) * (y - f(a))) for p, a in zip((5, 25, 50, 75, 95), x)) / 5 / (f(q['ours'][4]) - f(q['ours'][0]))


def score(d, came):
    out = []
    for q in d['questions']:
        o = came.get(q['id'])
        if not o or o['came'] == 'void':
            continue
        c = o['came']
        if q['kind'] == 'chance' and not isinstance(c, bool) or q['kind'] == 'range' and (isinstance(c, bool) or not isinstance(c, (int, float))):
            raise SystemExit(f"{q['id']}: came is {c!r}, but the question asks for {'true or false' if q['kind'] == 'chance' else 'a number'}")
        if q['kind'] == 'range' and q['scale'] == 'odds' and 0 < c < 1 and not o.get('note'):
            raise SystemExit(f"{q['id']}: {c} of 100? A share is written as 14.6, not 0.146. If it is right, say so in a note.")
        r = dict(id=q['id'], family=q['family'], kind=q['kind'], judged=q['by'] == 'judged')
        for v in VOICES:
            x = q[v]
            if x is None:
                continue
            if q['kind'] == 'chance':
                r[v] = (x - c) ** 2
                r['log_' + v] = -math.log(x if c else 1 - x)
            else:
                r[v] = pinball(q, x, c)
                r['in50_' + v], r['in90_' + v] = x[1] <= c <= x[3], x[0] <= c <= x[4]
        out.append(r)
    return out


def table(rows):
    mean = lambda xs: sum(xs) / len(xs)
    cell = lambda R, k: f'{mean([r[k] for r in R]):10.4f}' if R and all(k in r for r in R) else f'{"-":>10s}'
    part = lambda R, k: f'{100 * mean([r[k] for r in R]):9.0f}%' if R and all(k in r for r in R) else f'{"-":>10s}'
    for kind, name in (('chance', 'Chances (Brier)'), ('range', 'Ranges (pinball)')):
        R = [r for r in rows if r['kind'] == kind]
        if not R:
            continue
        print(f'\n{name}, {len(R)} questions\n{"family":34s}{"n":>4s}' + ''.join(f'{v:>10s}' for v in VOICES))
        for fam, judged in dict.fromkeys((r['family'], r['judged']) for r in R):
            F = [r for r in R if (r['family'], r['judged']) == (fam, judged)]
            print(f'{fam + (", only judged" if judged else ""):34s}{len(F):4d}' + ''.join(cell(F, v) for v in VOICES))
        for title, S in (('a rule spoke', [r for r in R if not r['judged'] and 'hunch' in r]), ('only judged', [r for r in R if r['judged']])):
            if S:
                print(f'all, {title:29s}{len(S):4d}' + ''.join(cell(S, v) for v in VOICES))
                for k, w, form in ([('log_', 'log score', cell)] if kind == 'chance' else [('in50_', 'inside the middle 50', part), ('in90_', 'inside the middle 90', part)]):
                    print(f'  {w:36s}' + ''.join(form(S, k + v) for v in VOICES))
    print()
    for a, b in (('ours', 'simple'), ('hunch', 'ours'), ('hunch', 'simple')):
        for judged in (False, True):
            fam = {}
            for r in rows:
                if r['judged'] == judged and a in r and b in r:
                    fam.setdefault((r['family'], r['kind']), []).append(r[a] - r[b])
            w = [sum(x) < 0 for x in fam.values() if sum(x)]
            if w:
                print(f'{a}{" (only judged)" if judged else ""} closer than {b}: in {sum(w)} of {len(w)} families (chances and ranges counted apart)')


if __name__ == '__main__':
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    edition = sys.argv[1]
    if not os.path.exists(HERE + edition + '.json'):
        raise SystemExit(f'{edition}.json is not here: it is kept back (see README.md). Its fingerprint is in {edition}.sha256.')
    d, now, mark = load(edition)
    bad = check(d)
    print(f'{edition}: {len(d["questions"])} questions, locked {d["locked"]}; ' + ('no fingerprint yet' if mark is None else 'fingerprint right' if mark == now else 'FINGERPRINT WRONG: the file was changed'))
    print('\n'.join(bad) or 'every question has a closing day, a source, a rival and an ordered range')
    if bad or mark not in (None, now):
        raise SystemExit(1)
    came = json.load(open(HERE + 'outcomes.json')).get(edition, {}) if os.path.exists(HERE + 'outcomes.json') else {}
    stray = set(came) - {q['id'] for q in d['questions']}
    if stray:
        raise SystemExit(f'outcomes for unknown questions: {sorted(stray)}')
    if sys.argv[2:] == ['due']:
        today = datetime.date.today().isoformat()[:7]
        for q in sorted(d['questions'], key=lambda q: q['read']):
            if q['id'] not in came and q['read'] <= today:
                print(q['read'], q['id'], '|', q['settles'])
    else:
        rows = score(d, came)
        print(f'{len(came)} read, {sum(o["came"] == "void" for o in came.values())} void')
        if rows:
            table(rows)
