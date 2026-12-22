"""Why the average gained so little. Thought of after the scores were seen; it explains and decides nothing.
An average of two forecasts beats both only where the truth lies between them. So: how often did the truth lie between the engine and "half the last pace" (which is what the three simple rules come to together)?
And who of the five had the smallest average miss in each group.   Run after average.py: python3 why.py        writes why.json"""
from average import *

if __name__ == '__main__':
    Q, out = json.load(open(HERE + 'average.json'))['questions'], {}
    D = Data()
    for kind in ('state', 'tech', 'industry', 'adopt', 'wealth', 'energy'):
        for P in bundles(kind, D):
            for e in P:
                if getattr(e, 'look', None):
                    continue
                g, m = e.g, e.mids
                ok, t, k = counted_trials(g, list(m.values())), truth(g), H.index(10)
                for id, mask in masks(g.id, g).items():
                    if id not in VOTE:
                        continue
                    o = ok[:, :, k] & mask[:, None]
                    a, b = (m[x][:, :, k] - t[:, :, k] for x in ('causes', 'half'))
                    a, b = a[o], b[o]
                    q = Q[id]
                    rank = {}
                    for z in ('near', 'far'):
                        miss = {'average': 1.0, 'engine': 1 / (1 - q[z]['gain'] / 100), **{x: 1 / (1 - q['against'][x][z]['gain'] / 100) for x in ('still', 'trend', 'half')}}          # relative average misses, the average as 1
                        rank[z] = sorted(miss, key=miss.get)
                    out[id] = dict(trials=int(o.sum()), between=100 * float((a * b < 0).mean()), alike=float(np.corrcoef(a, b)[0, 1]), order=rank)
    json.dump(out, open(HERE + 'why.json', 'w'), indent=0)
    for k in VOTE:
        x = out[k]
        print(f"{k:<14} truth between engine and half the last pace, ten years ahead: {x['between']:.0f} of 100; misses alike {x['alike']:.2f}; 1 to 10: {' < '.join(x['order']['near'])}; 1 to 25: {' < '.join(x['order']['far'])}")
