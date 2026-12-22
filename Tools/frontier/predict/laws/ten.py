"""The ten examples with every law, whether it helps or not: middle and range, beside the first engine. No choice is made from this."""
import os
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from trials import *
from backtest import with_bands, Bundle

ASK = [('soviet-1960', 'total', 'SUN', 1960, 25), ('chips-1980', 'tech', 'tech.transistors', 1980, 25), ('japan-1990', 'state', 'JPN', 1990, 20), ('internet-1995', 'industry', 'internet', 1995, 20), ('landline-2000', 'adopt', 'adopt.landline', 2000, 20), ('mobile-2000', 'adopt', 'adopt.mobile', 2000, 20), ('sun-2015', 'energy', 'energy.sun', 2015, 10), ('sun-2010', 'energy', 'energy.sun', 2010, 15)]
HOW = dict(adopt=[['replace']], energy=[['replace'], ['learn'], ['ground'], ['replace', 'learn', 'ground']], tech=[['learn']], state=[['erode'], ['ground'], ['erode', 'ground']], industry=[['compete']], total=[['erode'], ['ground'], ['erode', 'ground']])


def answer(c, laws, gid, form='main'):
    b = 'state' if gid == 'total' else gid
    G = put(c, laws, b, form) if laws else tables(c, b)
    k0 = len(tables(c, b)[0].causes)
    kw = dict(only=list(range(k0, len(G[0].causes)))) if form == 'alone' else {}
    R = Run(G[0], guests=G[1:], keep=True, **kw)
    B = [Bundle(q, dict(causes=R.mid[i]), R.part[i], [], None) for i, q in enumerate(G)]
    with_bands(*B)
    if gid != 'total':
        return B[0]
    s, p, zs, zp = states(c.D)
    P = Run(p, guests=[zp], keep=True)
    out = []
    for i, (q, m, pp) in enumerate(((G[0], R.mid[0], p), (G[1], R.mid[1], zp))):
        t = total(['total', 'land_total'][i], '', q, pp, m, P.mid[i], R.part[i], P.part[i])
        out.append(Bundle(t, dict(causes=t.mid), t.part, [], None))
    with_bands(*out)
    return out[0]


if __name__ == '__main__':
    c = Ctx()
    out = {}
    for gid in dict.fromkeys(a[1] for a in ASK):
        for laws, form in [([], 'main')] + [(l, 'main') for l in HOW[gid]] + ([(['replace'], 'here'), (['replace'], 'backbone'), (['replace'], 'alone')] if gid in ('adopt', 'energy') else []) + ([(['learn'], 'alone')] if gid in ('energy', 'tech') else []):
            b = answer(c, laws, gid, form)
            g = b.g
            for ex, gi, line, y, h in ASK:
                if gi != gid:
                    continue
                i, t, hi = g.ids.index(line), y - g.y0, H.index(h)
                m, w = b.mids['causes'][i, t, hi], b.half[i, t, hi, 0]
                sg = g.sign[i]
                r = [float(g.real(sg * v) if not g.odds else g.real(v)) for v in (m, m - sg * w, m + sg * w)]
                x = float(g.real(sg * g.v[i, t + h]) if not g.odds else g.real(g.v[i, t + h]))
                part = {q['id']: round(float(b.part[i, t, hi, a]), 3) for a, q in enumerate(g.causes)}
                out[f"{ex} | {'+'.join(laws) or 'first engine'} {form}"] = dict(mid=r[0], lo=r[1], hi=r[2], came=x, parts=part)
                print(f"{ex:14s} {'+'.join(laws) or 'first engine':22s} {form:9s} {r[0]:12.4g} ({r[1]:.4g} to {r[2]:.4g})  came {x:.4g}  {part}")
    json.dump(out, open(HERE + 'trials/ten.json', 'w'), indent=0)
