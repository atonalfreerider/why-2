"""How such a business fares: a hundred tries of each idea, in a throat that others also see (simulated, "≈").

Nobody has yet counted what small sellers to swarms earn. What is counted is what small products of one or a few people earn, by their
age (BASE, below). So every try starts from that count, and only what is known to matter moves it:

    price     what one customer pays a month (income grows with the root of the price: fewer pay more)
    stream    whether anybody is paid there at all. Where nobody was found who earns (flows.py), one try in three finds a market (judged),
              unless others are paid for the same thing already (wet = 1). It lifts no income by itself: in the shop of small tools the
              maker in the middle reaches 30 to 62 users in every stream, the narrow ones no better than the wide
    giant     the chance that a large platform gives it away within two years; whoever is hit keeps 15 in 100 of the income
    rivals    they come faster the easier the thing is to copy, and press the price as makers of the same medicine do
    record    where the thing grows by use, the throat narrows with every month that somebody pays
    hands     hours of the owner for each customer: nobody serves more than the week allows
    pond      how many such customers there are at all: no more than a third of them ever come (judged)
    word      what readers and critics think of the idea: it moves income by at most a factor of two, because experts cannot tell
              good software ideas from bad ones when they read them (Scott, Shu and Lubynsky 2020)

    python3 Tools/graph/market.py            checks the count against itself, prints the streams with one plain product each,
                                             and what it brings to test several ideas before one is built
    python3 Tools/graph/market.py FILE       the ideas of FILE: [{id, stream, a, hours, cost, grows, word, pond?, few?, giant?, wet?}]
"""
import json
import math
import pathlib
import random
import statistics
import sys

HERE = pathlib.Path(__file__).resolve().parent
N = statistics.NormalDist()

# Products of TrustMRR, whose income is read from the payment provider. (age in years, share that earned in the last 30 days, middle of the
# earners in dollars a month, share with 5,000 or more). Shares: Mifanr's count of 10,150 products in September 2026; the middles: a count
# of 5,079 in March 2026. The list is made by those who want to be seen, so the truth for all is worse.
BASE = {"young": (.5, .42, 148, .027), "older": (1.5, .561, 334, .067)}
BASE_FROM = [("Tech Startups, 28 September 2026, on Mifanr's count of 10,150 products", "https://techstartups.com/2026/09/28/what-percentage-of-indie-hacker-products-make-100k-in-arr/"),
             ("Indie Hackers, 12 March 2026, count of 5,079 products", "https://www.indiehackers.com/post/i-analyzed-5-079-stripe-verified-startups-f0f6bd053f")]
DRY = 1 / 3                              # chance that a stream where nobody is yet seen to earn has a market within the time (judged)
MANY = {1: (.505, .129, .050), 4: (.779, .313, .141)}      # founders with one product, with four or more: earn, 1,000 or more, 5,000 or more
COPIES = {0: 1, 1: .61, 2: .46, 3: .33, 4: .21, 6: .05}    # price left with so many equal rivals (generic medicines, FDA 2019)
KEPT, HALF = .15, .5                     # left after a giant came; half of the growth with age counts, because the dead leave the list
SAME = .3                                # share of the luck that belongs to the person and not to the idea (judged). Four products of one person then end a little below what is counted for founders with four or more: 73, 29 and 12 in 100 against 78, 31 and 14
WEEK = 25 * 4.3                          # hours a month for customers
START, END = 12, 36


def fitted(row):
    """middle and breadth (in logs) of the income of all tries, with those below one customer counted as nothing; the third number is that customer"""
    age, earn, mid, top = row
    z1, z2 = N.inv_cdf(1 - earn / 2), N.inv_cdf(1 - top)
    s = (math.log(5000) - math.log(mid)) / (z2 - z1)
    m = math.log(mid) - z1 * s
    return m, s, math.exp(m + s * N.inv_cdf(1 - earn))


Y, O = fitted(BASE["young"]), fitted(BASE["older"])
PACE = O[0] - Y[0]                       # by how much the middle rises from half a year to one and a half
SPREAD = (Y[1] + O[1]) / 2
ONE = 22                                 # dollars a month of one customer of a plain small product: what the first row gives by itself


def middle(month):
    """log of the income of the middle try at that age"""
    if month <= 18:
        return Y[0] + PACE * (month - 6) / 12
    return O[0] + PACE * HALF * (1 - 2 ** -((month - 18) / 12)) / math.log(2)


def left(rivals):
    ks = sorted(COPIES)
    for a, b in zip(ks, ks[1:]):
        if a <= rivals <= b:
            return COPIES[a] + (COPIES[b] - COPIES[a]) * (rivals - a) / (b - a)
    return COPIES[ks[-1]]


def poisson(r, lam):
    k, p, stop = 0, 1.0, math.exp(-lam)
    while True:
        p *= r.random()
        if p <= stop:
            return k
        k += 1


def streams():
    sys.path.insert(0, str(HERE))
    import streams as s
    return s.STREAMS


def runs(stream):
    """whether small sellers are seen to be paid there"""
    import flows
    d = flows.all_()
    return d["streams"][stream]["earn"] > 0 or d["shop"]["streams"][stream]["makers"] >= 10


def tries(idea, S, n=20000, seed=7, z=None):
    """[(income a month at START, at END, hit by a giant)] for n tries of one idea.
    Default (no `channel`): Claude's TrustMRR small-product benchmark (ONE = $22/mo).
    With `channel` (`high_ticket`, `brokerage`, `swarm_studio`, `dtc_hardware`, `equity_ip`): models
    swarm-amplified commercial unit economics (ticket size `a`, realistic deal velocity `deals` / `deals3`,
    swarm-compressed owner `hours`, COGS `cost`, and honest failure/zero probability `wet`)."""
    r, s = random.Random(seed), S[idea["stream"]]
    few, giant = (idea.get(k) if idea.get(k) is not None else s[k] for k in ("few", "giant"))
    a, hours, cost = idea["a"], idea.get("hours", 0), idea.get("cost", 0)
    channel = idea.get("channel")
    if channel:
        wet = idea["wet"] if idea.get("wet") is not None else 0.65
        d1 = max(0.25, float(idea.get("deals", 2.0)))
        d3 = max(d1, float(idea.get("deals3", d1 * 2.2)))
        spread = float(idea.get("spread", 1.05))
        word_shift = (idea.get("word", 6) - 5) / 5 * math.log(1.6)
        hazard = -math.log(1 - min(giant, .98)) / 24
        out = []
        for k in range(n):
            luck = (z[k] if z else r.gauss(0, 1)) * spread
            hit = r.expovariate(hazard) if hazard > 0 else 1e9
            rivals = [poisson(r, 4 * (1 - few) * m / 12) for m in (START, END)]
            if r.random() >= wet:
                out.append((0, 0, hit < END))
                continue
            row = []
            for m, q, dm in zip((START, END), rivals, (d1, d3)):
                narrow = few + (1 - few) * .5 * idea.get("grows", 0) * m / END
                qty = math.exp(math.log(dm) + luck + word_shift)
                gross = qty * a * (narrow + (1 - narrow) * left(q)) * (KEPT if hit < m else 1)
                cap_hours = (WEEK / hours * a) if hours else gross
                cap_pond = idea.get("pond", 1e9) / 3 * a
                v = min(gross, cap_hours, cap_pond)
                row.append(0 if v < a * 0.5 else v * (1 - cost))
            out.append((row[0], row[1], hit < END))
        return out

    wet = idea["wet"] if idea.get("wet") is not None else 1 if runs(idea["stream"]) else DRY
    base = .5 * math.log(a / ONE) + (idea.get("word", 5) - 5) / 5 * math.log(2) / 2
    hazard = -math.log(1 - min(giant, .98)) / 24
    out = []
    for k in range(n):
        luck = (z[k] if z else r.gauss(0, 1)) * SPREAD
        hit = r.expovariate(hazard) if hazard > 0 else 1e9
        rivals = [poisson(r, 6 * (1 - few) * m / 12) for m in (START, END)]
        if r.random() >= wet:
            out.append((0, 0, hit < END))
            continue
        row = []
        for m, q in zip((START, END), rivals):
            narrow = few + (1 - few) * .5 * idea.get("grows", 0) * m / END
            v = math.exp(middle(m) + luck + base) * (narrow + (1 - narrow) * left(q)) * (KEPT if hit < m else 1)
            v = min(v, WEEK / hours * a if hours else v, idea.get("pond", 1e9) / 3 * a)
            row.append(0 if v < a else v * (1 - cost))
        out.append((row[0], row[1], hit < END))
    return out


def told(rows, at=0):
    v = sorted(x[at] for x in rows)
    n = len(v)
    share = lambda lo, hi=1e18: sum(lo <= x < hi for x in v) / n
    return {"nothing": share(-1, 1), "some": share(1, 1000), "good": share(1000, 5000), "living": share(5000), "over3000": share(3000), "p10": v[n // 10], "p50": v[n // 2], "p75": v[int(n * .75)], "p90": v[int(n * .9)], "mean95": statistics.mean(v[:int(n * .95)])}


def several(S, how, keep, near, idea=None, n=20000, seed=11):
    """how ideas are tried in a small test each, whose outcome agrees with their true luck by near (0 to 1); the best keep are built. The best income at START and END."""
    r = random.Random(seed)
    idea = idea or {"stream": "checking", "a": 100, "word": 5}
    luck = []
    for _ in range(n):
        own = r.gauss(0, 1) * math.sqrt(SAME)
        luck.append([own + math.sqrt(1 - SAME) * r.gauss(0, 1) for _ in range(how)])
    seen = [[near * z + math.sqrt(1 - near * near) * r.gauss(0, 1) for z in zs] for zs in luck]
    kept = [sorted(range(how), key=lambda i: -seen[k][i])[:keep] for k in range(n)]
    runs = [tries(idea, S, n, seed + j, [luck[k][kept[k][j]] for k in range(n)]) for j in range(keep)]
    return [(max(x[k][0] for x in runs), max(x[k][1] for x in runs), False) for k in range(n)]


def dots(t):
    """a hundred tries: nothing, under 1,000 dollars a month, up to 5,000, more"""
    c = [round(100 * t[k]) for k in ("nothing", "some", "good", "living")]
    c[0] += 100 - sum(c)
    return c


if __name__ == "__main__":
    S = streams()
    if len(sys.argv) > 1:
        for i in json.loads(pathlib.Path(sys.argv[1]).read_text(encoding="utf-8")):
            rows = tries(i, S)
            a, b = told(rows), told(rows, 1)
            print(f"{i['id'][:34]:34} {i['stream']:11} month 12 {dots(a)} p75 {a['p75']:6.0f} p90 {a['p90']:6.0f} | month 36 {dots(b)} p75 {b['p75']:6.0f} p90 {b['p90']:6.0f} over 3000 {b['over3000']:.0%}")
        sys.exit()
    print("fitted: under a year middle %.0f breadth %.2f one customer %.0f | one to two years middle %.0f breadth %.2f one customer %.0f" % (math.exp(Y[0]), Y[1], Y[2], math.exp(O[0]), O[1], O[2]))
    r = random.Random(1)
    for name, month, row in (("half a year", 6, BASE["young"]), ("a year and a half", 18, BASE["older"])):
        v = [math.exp(middle(month) + SPREAD * r.gauss(0, 1)) for _ in range(40000)]
        e = [x for x in v if x >= ONE]
        print(f"{name}: earn {len(e) / len(v):.0%} (counted {row[1]:.0%}), middle of the earners {statistics.median(e):.0f} ({row[2]}), 5,000 or more {sum(x >= 5000 for x in v) / len(v):.1%} ({row[3]:.1%})")
    for i, s in sorted(S.items(), key=lambda x: -x[1]["few"] * x[1]["open"] * (1 - x[1]["giant"])):
        rows = tries({"id": i, "stream": i, "a": 100}, S)
        a, b = told(rows), told(rows, 1)
        print(f"{s['name'][:28]:28} month 12 {dots(a)} month 36 {dots(b)} over 3000 {b['over3000']:.0%}")
    plain = {"stream": "checking", "a": 60, "word": 5}
    for how in (1, 4):
        v = [x[0] for x in several(S, how, how, 0, plain)]
        print(f"{how} built, month 12: earn {sum(x > 0 for x in v) / len(v):.0%}, 1,000 or more {sum(x >= 1000 for x in v) / len(v):.0%}, 5,000 or more {sum(x >= 5000 for x in v) / len(v):.1%} | founders counted: {MANY[how]}")
    for how, keep, near in ((1, 1, 0), (4, 4, 0), (4, 1, .5), (8, 2, .3), (8, 2, .5), (8, 2, .7), (12, 2, .5)):
        rows = several(S, how, keep, near)
        a, b = told(rows), told(rows, 1)
        print(f"{how} tested (test agrees {near}), {keep} built: month 12 {dots(a)}, month 36 {dots(b)}, 5,000 or more {b['living']:.0%}")
