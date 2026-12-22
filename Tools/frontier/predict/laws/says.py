"""Each line's causes in one short sentence, made by rule from the numbers of the forecast itself (ten years ahead). Used by export.py.
The first word is the way the forecast goes: Up, Down, or Hardly any change. Then the strongest causes that push that way, and after "though" the strongest that push the other way.
Where the usual pace of the group carries the forecast, the sentence says so ("Up, but more slowly than usual: ..."), and gives the causes that make it slower or faster than usual.
A rival is a cause like all others: it is named only where its part is at least a third of the strongest cause. (The first version named every known rival and never the usual pace, and so 143 of 547 sentences pointed the wrong way; LAWS.md, log, 02:44.)"""
from laws import *

I10 = H.index(10)
LEAST = 0.34           # a cause is named if its part is at least a third of the strongest one
ROUGHLY = 0.10         # causes that together make less than a tenth of the usual pace leave it as it is
LONGEST = 140          # signs in one sentence
ALL, NONE = 90, 5      # homes: from here on almost all have it, up to here almost nobody
# what a high and what a low number of each cause means; the own pace of every group has two more words below
MEANS = {
 'industry': dict(own=('it has been growing', 'it has been shrinking'), size=('it is large already', 'it is still small'), price=('its prices rise', 'its prices fall'), wants=('richer people want more of it', 'richer people spend a smaller part on it')),
 'state': dict(own=('it has been growing fast', 'it has been growing slowly'), gap=('much is left to copy from richer countries', 'little is left to copy from richer countries'), work=('many people are of working age', 'few people are of working age'),
               towork=('more workers are growing up', 'fewer workers are growing up'), invest=('it builds a lot', 'it builds little'), school=('its people had many years of school', 'its people had few years of school'), open=('it sells a lot abroad', 'it sells little abroad')),
 'people': dict(own=('it has been growing', 'it has been shrinking'), turn=('growth has begun to speed up', 'growth has begun to slow'), births=('women have many children', 'women have few children'), young=('many of its people are children', 'few of its people are children'),
                old=('many of its people are old', 'few of its people are old'), rich=('it is rich', 'it is poor')),
 'tech': dict(own=('it has been rising for years', 'it has been falling for years'), chance=('part of its pace may be chance', 'part of its pace may be chance'), made=('more and more of it is made', 'little more of it is made')),
 'adopt': dict(own=('it has been spreading fast', 'it has been spreading slowly'), full=('many have it already', 'few have it yet'), fall=('it is past its peak', 'it has not fallen yet'), age=('it is old', 'it is new to our list')),        # age is counted from the first year in the list
 'energy': dict(own=('it has been growing fast', 'it has been growing slowly'), turn=('its growth has begun to speed up', 'its growth has begun to slow'), size=('it is a large source already', 'it is still a small source'), price=('it became dearer', 'it became cheaper')),
 'wealth': dict(own=('it has been rising', 'it has been falling'), high=('it stands high against its own past', 'it stands low against its own past'), cape=('shares are dear', 'shares are cheap'), gains=('shares gained more than usual', 'shares gained less than usual'))}
AGAINST = dict(full=('many have it already and that draws others', 'few know it yet'), fall=('it was higher before', 'it stands at its highest'), age=('people know it well', 'it is new to our list'))      # homes: where the past of that year said the opposite of the rule of thumb
FALLS = dict(state='it has been shrinking', adopt='it has been falling', energy='it has been shrinking')              # own pace below nought, where the pace is measured against that of the others
LEFT = dict(tech=('on average such lines end above their trend', 'on average such lines end below their trend'), people=('growth mostly speeds up', 'growth mostly slows down'), wealth=('such numbers mostly rise', 'such numbers mostly fall'),
            industry=('the other trades shrink', 'the other trades grow more'))      # the last part of a forecast where it is not the usual pace: what trends miss; all shares add up to 100
PAST = ('it is past its peak', 'it was higher before', 'it has been falling')
HARD = 'Hard to say: it is falling, and our rule cannot tell a dip from the end.'
# (name as the rival, more than one?)
WHO = dict(landline=('Landline phones', 1), mobile=('Mobile phones', 1), payphone=('Pay phones', 1), cb_radio=('CB radios', 1), smartphone=('Smartphones', 1), radio=('Radio', 0), tv=('Television', 0), internet=('The internet', 0), podcast=('Podcasts', 1),
           cable_tv=('Cable television', 0), satellite_tv=('Satellite television', 0), pay_tv=('Cable and satellite television', 0), svod=('Online films', 1), colour_tv=('Colour television', 0), vcr=('Video recorders', 1), dvd=('DVD players', 1), dvr=('Digital recorders', 1),
           streaming_box=('Streaming sticks', 1), smart_tv=('Smart televisions', 1), compuserve=('CompuServe', 0), dialup=('Dial-up lines', 1), broadband=('Fast internet', 0), computer=('Computers', 1), tablet=('Tablets', 1), ereader=('E-book readers', 1), mp3=('Music players', 1),
           console=('Game consoles', 1), stove=('Stoves', 1), microwave=('Microwave ovens', 1), electric_range=('Electric cookers', 1), car=('Cars', 1), facebook=('Facebook', 0), instagram=('Instagram', 0), pinterest=('Pinterest', 0), linkedin=('LinkedIn', 0), twitter=('Twitter', 0),
           snapchat=('Snapchat', 0), whatsapp=('WhatsApp', 0), tiktok=('TikTok', 0), reddit=('Reddit', 0), youtube=('YouTube', 0), motor=('Cars', 1), horse=('Horses and mules', 1), horses=('Horses and mules', 1))
WHO |= {'mobile-smartphone': ('Plain mobile phones', 1), '100-cable_tv-satellite_tv': ('Aerials', 1), 'tv-colour_tv': ('Black and white television', 0), 'stove-electric_range': ('Other stoves', 1)}


def low(s):
    return s if s.startswith(('CB', 'DVD', 'CompuServe', 'Facebook', 'Instagram', 'Pinterest', 'LinkedIn', 'Twitter', 'Snapchat', 'WhatsApp', 'TikTok', 'Reddit', 'YouTube', 'E-book')) else s[0].lower() + s[1:]


def pushes(R, qi, q, i, t, rule, rival=None):
    """What pushes one line over the next ten years, from the parts of the forecast itself: (causes as [(size, up?, words)], strongest first; the usual pace of the group, above nought if it pushes up; the whole change).
    Up means that the number people read goes up. R: a run with its parts kept."""
    if (t, I10) not in R.rule:
        return None
    use, on, mean, sd, w, b, lead = R.rule[t, I10]
    x = q.X[i, t] if q.X.ndim == 3 else q.X[i, t, I10]
    P = R.part[qi][i, t, I10] * q.sign[i]
    m = np.full(len(use), nan)
    m[use] = mean
    out = []
    for j, c in enumerate(c['id'] for c in q.causes):
        if abs(P[j]) < 1e-9:
            continue
        up = P[j] > 0
        if c == 'rival':
            say = rival(i, t, up) if rival else None
        elif np.isnan(x[j]) and c != 'own':
            continue
        elif c == 'own' and q.home != 'usual':                         # named only where it goes the way it pushes
            pace_ = q.own[i, t] * q.sign[i]
            say = MEANS[rule][c][0 if up else 1] if abs(pace_) > 0.001 and (pace_ > 0) == up else None
        elif c == 'own':
            say = FALLS[rule] if q.own[i, t] < 0 else MEANS[rule][c][0 if x[j] > m[j] else 1]
        elif c == 'life':                                              # the whole life against lately, in the number people read
            whole, more = (x[j] + q.own[i, t]) * q.sign[i], x[j] * q.sign[i] > 0
            say = ('in the long run it ' + ('rose' if whole > 0 else 'fell') + (' more' if more == (whole > 0) else ' less') + ' than lately') if more == up else None
        else:
            high = x[j] > m[j]
            say = (AGAINST if c in AGAINST and up == high else MEANS[rule])[c][0 if high else 1]
            if c == 'full' and up != high:                             # in the words of the number people read
                now = 100 / (1 + math.exp(-x[j]))
                say = ('many have it already' if now >= 50 else 'it is no longer rare') if high else ('few have it yet' if now < 25 else 'many are still without it')
        if say:
            out.append((abs(P[j]), up, say))
    left = P[-1]
    if q.home == 'usual':
        usual = left
    else:                                                              # not the pace of the group, but what trends miss, or that all shares add up to 100: a cause like the others
        usual = 0.0
        if abs(left) > 1e-9:
            out.append((abs(left), left > 0, LEFT[rule][0 if left > 0 else 1]))
    return sorted(out, reverse=True), usual, float(P.sum())


def sentence(p, still=False, now=None):
    """p: (causes, usual pace, whole change). still: the number people read hardly changes. now: things in homes, what they stand at (% of homes)"""
    causes, usual, change = p
    if not causes and not usual:
        return ''
    top = [q for q in causes if q[0] >= LEAST * causes[0][0]][:3] if causes else []
    if now is not None and now >= ALL and (still or change > 0):       # the reason is the ceiling itself; besides it only a rival is worth a word
        against = [s for _, up, s in top if not up and 'the same job' in s]
        return write('Hardly any change' if still else 'Up a little', ['almost all have it already'], against)
    if now is not None and now <= NONE and still:
        return f"Hardly any change: {'almost nobody has it any more' if any(s in PAST for _, _, s in causes) else 'almost nobody has it yet'}."
    up = change > 0
    rest = change - usual
    side = lambda u: [s for _, v, s in top if v == u]
    carried = usual * change > 0 and (not causes or abs(usual) >= LEAST * causes[0][0])               # the usual pace is a strong push that way
    if still:
        return both('Hardly any change', side(True), side(False))
    word = 'Up' if up else 'Down'
    if carried and abs(rest) < ROUGHLY * abs(usual):
        return write(f'{word} at about the usual pace', [], [])
    if carried:
        less = rest * usual < 0
        first, other = side(up != less), side(up == less)
        first = first or [s for _, v, s in causes if v == (up != less)][:1]                           # many small ones made it so: at least the strongest of them
        return write(f"{word}, {'but more slowly' if less else 'faster'} than usual", first, other)
    first, other = side(up), side(not up)
    first = first or [s for _, v, s in causes if v == up][:1]
    return write(word, first, other)


def write(head, first, other):
    """head: this, this, though that. Too long: the weakest of the longer side goes"""
    first, other = list(first), list(other)
    while True:
        s = head + (': ' + ', '.join(first) if first else '') + (', though ' + ' and '.join(other) if other else '') + '.'
        if len(s) <= LONGEST:
            return s
        (other if len(other) >= len(first) else first).pop()


def both(head, ups, downs):
    """hardly any change: what pushes up stands beside what pulls down"""
    two = [('Up', list(ups)), ('Down', list(downs))]
    while True:
        s = head + '.' + ''.join(f" {n}: {', '.join(x)}." for n, x in two if x)
        if len(s) <= LONGEST:
            return s
        max(two, key=lambda q: len(q[1]))[1].pop()


def rival(S, tab, g, i, t, up):
    """who does the same job, and does it spread faster? Said only if the rival's number and its part in the forecast push the same way. None where that is not so"""
    best = None
    for j, x in tab[i]:
        v = x[t, I10]
        a = g.y0 + t
        if np.isnan(v) or not (j.y0 <= a < j.y0 + j.K.shape[1]):
            continue
        if best is None or abs(v) > abs(best[1]):
            best = (j, v)
    if best is None or (best[1] > 0) != up:
        return None
    j, v = best
    a = g.y0 + t - j.y0
    me = [k for k, w in enumerate(j.ways) if ('car' if (j.id, w) == ('roads', 'motor') else w) == g.ids[i].split('.')[1]][0]
    f = promise(j, S.k, S.Y0)[:, a, I10] - j.F[:, a]
    f[me] = nan
    if np.isnan(f).all():
        return None
    k = int(np.nanargmax(f) if v < 0 else np.nanargmin(f))
    if (f[k] > 0) != (v < 0):
        return None
    name, many = WHO[j.ways[k]]
    with np.errstate(all='ignore'):
        step = lambda r: pace(np.log(j.K[r][None]), 5, 2, 8)[0, a]
        mine, theirs = step(me), step(k)
    if v < 0:
        if theirs > 0:
            return f"{low(name)} {'do' if many else 'does'} the same job and {'spread' if many else 'spreads'} faster"
        return f"{low(name)} {'do' if many else 'does'} the same job and {'hold' if many else 'holds'} out better"
    return f"it does the same job as {low(name)} and {'spreads faster' if mine > 0 else 'holds out better'}"


def homes_say(D, g, R):
    """(line, year) -> what pushes it, for the things in American homes"""
    S = Swaps(D, ga=adopt(D))
    tab = S.for_homes(which=True)[1]
    return {(k, int(t) + g.y0): pushes(R, 0, g, i, t, 'adopt', lambda i, t, up: rival(S, tab, g, i, t, up)) for i, k in enumerate(g.ids) for t in np.flatnonzero(~np.isnan(g.v[i]))}
