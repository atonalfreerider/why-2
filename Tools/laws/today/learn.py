"""Which law may speak about today? Each is tried on past clocks first (PLAN.md, part 1). Fetches nothing; reads data/ and lists.json.

    python3 Tools/laws/today/learn.py          tries all, writes learned.json (misses, who won, the numbers it learned)
    python3 Tools/laws/today/learn.py growth   only this one, writes nothing

At a clock a law knows only what was over by then. The plain guess stands first in every list; a law must miss at least 3 in 100 less, or the plain one speaks.
"""
import json
import math
import pathlib
import statistics
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
ENOUGH = 0.97


def read(name):
    return json.loads((HERE / "data" / name).read_text(encoding="utf-8"))


def choose(misses, plain):
    """The law with the least miss, if it beats the plain guess by 3 in 100; else the plain one. `misses` is {law: mean miss}."""
    best = min(misses, key=misses.get)
    won = best if misses[best] <= ENOUGH * misses[plain] else plain
    return dict(plain=plain, won=won, miss={k: round(v, 5) for k, v in misses.items()}, of_plain={k: round(v / misses[plain], 3) for k, v in misses.items()})


# ---------------------------------------------------------------- A2: output for each head, five years ahead

def pace(v, a, b):
    return math.log(v[b] / v[a]) / (b - a) if a in v and b in v and b > a else None


def of_all(table, clock, back=20, first=1950):
    a = max(first, clock - back)
    g = [pace(v, a, clock) for v in table.values()]
    g = [x for x in g if x is not None]
    return sum(g) / len(g)


GROWTH = ("stays-as-fast", "own-ten", "pace-of-all", "own-and-all", "fade")


def growth_laws(five, ten, all_, b):
    return dict(zip(GROWTH, (five, ten, all_, (ten + all_) / 2, all_ + b * (ten - all_))))


def fitted(pairs):
    """b in (next pace - pace of all) = b (own pace - pace of all)."""
    xx = sum(x * x for x, _ in pairs)
    return sum(x * y for x, y in pairs) / xx if xx else 0.0


class Growth:
    """All countries of ten million and more, clock on every year from 1960: features, what the laws said, what came."""
    def __init__(self, ahead=5, least=10.0):
        book = {c: ({y: x for y, x, _ in v}, {y: p for y, _, p in v}) for c, v in read("maddison.json").items()}
        table, self.ahead = {c: v[0] for c, v in book.items()}, ahead
        self.rows, pairs = [], []                                                            # pairs: (year it was over, x, y)
        for clock in range(1960, 2018):
            m = of_all(table, clock)
            b = fitted([(x, y) for over, x, y in pairs if over <= clock])
            for c, (v, people) in book.items():
                five, ten, true = pace(v, clock - 5, clock), pace(v, clock - 10, clock), pace(v, clock, clock + ahead)
                if None in (five, ten, true) or (people.get(clock) or 0) < least:
                    continue
                self.rows.append((clock, c, true, growth_laws(five, ten, m, b), (math.log(people[clock]), math.log(v[clock]), five)))
                pairs.append((clock + ahead, ten - m, true - m))
        self.b = fitted([(x, y) for _, x, y in pairs])
        self.at = np.array([r[4] for r in self.rows])
        self.over = np.array([r[0] + ahead for r in self.rows])

    def misses(self, law):
        return np.array([r[2] - r[3][law] for r in self.rows])

    def alike(self, law, features, before=9999, n=300):
        """The misses of the 300 most alike: people, output for each head, pace of the last five years."""
        keep = self.over <= before
        d = (((self.at[keep] - np.array(features)) / np.array([1.2, 0.8, 0.02])) ** 2).sum(1)
        return self.misses(law)[keep][np.argsort(d)[:n]]

    def held(self, law, wide=1.0, wealth=None, clocks=range(1985, 2018)):
        """The share of truths in the range that the look-alikes of before gave, widened by one factor around its middle; for all, or for one class of wealth."""
        if not hasattr(self, "tried"):
            self.tried = [(self.wealth(math.exp(r[4][1])), r[2] - r[3][law], *np.quantile(self.alike(law, r[4], before=r[0]), (0.1, 0.5, 0.9))) for r in self.rows if r[0] in clocks]
        t = [x for x in self.tried if wealth is None or x[0] == wealth]
        return sum(m - wide * (m - lo) <= e <= m + wide * (hi - m) for _, e, lo, m, hi in t) / len(t)

    @staticmethod
    def wealth(head):
        """Under 8,000, to 20,000, over it: output for each head in dollars of 2011."""
        return 0 if head < 8000 else 1 if head < 20000 else 2

    def widened(self, law, head=None):
        """The factor by which the ranges of a class of wealth must be widened to hold 80 of 100, if they held fewer than 70 (PLAN.md)."""
        w = None if head is None else self.wealth(head)
        return 1.0 if self.held(law, 1.0, w) >= 0.7 else float(next(x for x in np.arange(1.0, 3.0, 0.05) if self.held(law, x, w) >= 0.8))


def growth():
    g = Growth()
    res = choose({k: float(np.abs(g.misses(k)).mean()) for k in GROWTH}, "stays-as-fast")
    late = np.array([r[0] >= 1995 for r in g.rows])
    res.update(since_1995={k: round(float(np.abs(g.misses(k))[late].mean()), 5) for k in GROWTH}, rows=len(g.rows), countries=len({r[1] for r in g.rows}),
               b=round(g.b, 3), held=round(g.held(res["won"]), 3), 
               held_and_widened_by_wealth={n: [round(g.held(res["won"], 1.0, k), 3), round(g.widened(res["won"], h), 2)] for k, (n, h) in
                                           enumerate({"under 8,000": 5000, "8,000 to 20,000": 10000, "over 20,000": 30000}.items())}, unit="share a year")
    return res


# ---------------------------------------------------------------- A4: is it ruled by the voters five years later?

def regimes(ahead=5):
    book = {c: dict(v) for c, v in read("regimes.json").items()}

    def kinds(v, y):
        k = v[y]
        young = any((v.get(z, k) >= 2) != (k >= 2) for z in range(y - 10, y))
        return dict(share=0, **{"by-class": k, "by-class-and-age": (k, young)})
    laws, rows = ("share", "by-class", "by-class-and-age"), []

    def shares(clock):
        seen = {}
        for v in book.values():
            for y in v:
                if 1950 <= y and y + ahead <= clock and y + ahead in v:
                    for law, k in kinds(v, y).items():
                        box = seen.setdefault((law, k), [0, 0])
                        box[0] += v[y + ahead] >= 2
                        box[1] += 1
        return {k: (a + 1) / (n + 2) for k, (a, n) in seen.items()}
    for clock in range(1970, 2021, 5):
        s = shares(clock)
        for c, v in book.items():
            if clock in v and clock + ahead in v:
                rows.append((v[clock + ahead] >= 2, {law: s.get((law, k), s["share", 0]) for law, k in kinds(v, clock).items()}))
    res = choose({law: sum((t - p[law]) ** 2 for t, p in rows) / len(rows) for law in laws}, "share")
    res.update(rows=len(rows), shares={f"{law}: {k}": round(p, 3) for (law, k), p in sorted(shares(2025).items(), key=str)})
    return res


# ---------------------------------------------------------------- A5: does it enter a war between states?

LARGE = dict(USA=2, CAN=20, MEX=70, BRA=140, ARG=160, GBR=200, NLD=210, FRA=220, ESP=230, DEU=260, POL=290, ITA=325, RUS=365, SUN=365, NGA=475, IRN=630, TUR=640, EGY=651, SAU=670,
             CHN=710, KOR=732, JPN=740, IND=750, PAK=770, IDN=850, AUS=900)                  # every state that was ever near the ten largest outputs, by Gleditsch and Ward's number


def largest():
    """The ten largest outputs in each year (Maddison): {year: numbers of the states}. The book tells the Soviet Union and Russia side by side; each counts in its own time."""
    out = {}
    for c, v in read("maddison.json").items():
        number = LARGE.get(c)
        for y, x, people in v:
            if number and people and not (c == "SUN" and y > 1991) and not (c == "RUS" and y <= 1991):
                out.setdefault(y, []).append((x * people, number))
    return {y: {c for _, c in sorted(v, reverse=True)[:10]} for y, v in out.items()}


def wars(ahead=5):
    began = {int(k): v for k, v in read("wars.json").items()}
    states = [(int(c), min(v), max(v)) for c, v in read("states-by-year.json").items()]      # Germany and Yemen keep one number throughout
    top = largest()
    laws, windows, rows = ("share", "by-size", "by-past"), list(range(1946, 2022, ahead)), []

    def there(s):
        return sorted({c for c, a, b in states if a <= s <= b})

    def kinds(c, s):
        return {"share": 0, "by-size": c in top[max(min(top), min(s - 1, max(top)))], "by-past": any(s - 20 <= y < s for y in began.get(c, []))}

    def shares(until):
        seen = {}
        for s in windows:
            if s + ahead <= until:
                for c in there(s):
                    for law, k in kinds(c, s).items():
                        box = seen.setdefault((law, k), [0, 0])
                        box[0] += any(s <= y < s + ahead for y in began.get(c, []))
                        box[1] += 1
        return {k: (a + 1) / (n + 2) for k, (a, n) in seen.items()}, seen
    for s in windows:
        if s >= 1971:
            p, _ = shares(s)
            for c in there(s):
                true = any(s <= y < s + ahead for y in began.get(c, []))
                rows.append((true, {law: p[law, k] for law, k in kinds(c, s).items()}))
    res = choose({law: sum((t - p[law]) ** 2 for t, p in rows) / len(rows) for law in laws}, "share")
    now, seen = shares(2026)
    res.update(rows=len(rows), wars_seen=sum(t for t, _ in rows), shares={f"{law}: {k}": round(p, 4) for (law, k), p in now.items()},
               seen={f"{law}: {k}": v for (law, k), v in seen.items()}, largest=sorted(top[max(top)]), largest_year=max(top))
    return res


# ---------------------------------------------------------------- B3: who is among the ten most valuable firms?

def plain_name(n):
    return "".join(ch for ch in (n.get("id") or n["name"]).lower() if ch.isalnum()).replace("facebook", "meta").replace("hathaway", "")


def tens():
    lists = json.loads((HERE / "lists.json").read_text(encoding="utf-8"))["ten"]
    return {t["year"]: [(plain_name(n), n["value_bn_usd"]) for n in t["names"][:10]] for t in lists if t["year_end"] and t["complete"]}


def group(rank):
    return 0 if rank < 3 else 1 if rank < 6 else 2


def others_below(tenth, dense):
    """The field below the ten at a past clock, places 11 to 100. The lists hold ten names only, so it is taken to fall evenly (in logarithms), the 40th standing at `dense` of the tenth;
    how dense it was is learned from the lists together with the width of a step. Today's own field is known (firms.json) and is used for today."""
    return [tenth * dense ** ((k - 10) / 30) for k in range(11, 101)]


def walked(values, sigma, ahead, draws=4000, seed=7):
    """The chance of each firm to be among the ten first after `ahead` years, if every value takes random steps."""
    x = np.log(np.array(values)) + sigma * math.sqrt(ahead) * np.random.default_rng(seed).standard_normal((draws, len(values)))
    tenth = np.sort(x, axis=1)[:, -10]
    return (x >= tenth[:, None]).mean(0)


def ten(aheads=(1, 5)):
    lists = tens()
    out = {}
    for ahead in aheads:
        pairs = [(y, [(r, name in {n for n, _ in lists[y + ahead]}, v) for r, (name, v) in enumerate(lists[y])]) for y in lists if y + ahead in lists]
        sigmas = [(s, d) for s in (0.1, 0.15, 0.2, 0.25, 0.3, 0.35, 0.4, 0.45, 0.5, 0.6, 0.7) for d in (0.25, 0.35, 0.45, 0.55, 0.65)]     # the step, and how dense the field was
        walk = {}
        for y, row in pairs:
            values = [v for _, _, v in row]
            for s in sigmas:
                walk[y, s] = walked(values + others_below(values[-1], s[1]), s[0], ahead)[:10]
        sq = dict.fromkeys(("share", "by-rank", "walk"), 0.0)
        n, used, said = 0, [], []
        for y, row in pairs:
            rest = [r for z, r in pairs if abs(z - y) >= ahead]                              # the stretches overlap: whoever shares a year with this one is left out
            flat = [x for r in rest for x in r]
            p = (sum(s for _, s, _ in flat) + 1) / (len(flat) + 2)
            by = {}
            for g in range(3):
                f = [s for r, s, _ in flat if group(r) == g]
                by[g] = (sum(f) + 1) / (len(f) + 2)
            sigma = min(sigmas, key=lambda s: sum((walk[z, s][r] - st) ** 2 for z, rw in pairs if abs(z - y) >= ahead for r, st, _ in rw))
            used.append(sigma)
            for r, stayed, _ in row:
                sq["share"] += (stayed - p) ** 2
                sq["by-rank"] += (stayed - by[group(r)]) ** 2
                sq["walk"] += (stayed - walk[y, sigma][r]) ** 2
                said.append((walk[y, sigma][r], stayed))
                n += 1
        res = choose({k: v / n for k, v in sq.items()}, "share")
        flat = [x for _, r in pairs for x in r]
        res.update(rows=n, years=len(pairs), stayed_of_ten=round(10 * sum(s for _, s, _ in flat) / len(flat), 2),
                   by_rank=[round((sum(s for r, s, _ in flat if group(r) == g) + 1) / (sum(group(r) == g for r, _, _ in flat) + 2), 3) for g in range(3)],
                   **dict(zip(("sigma", "dense"), min(sigmas, key=lambda s: sum((walk[z, s][r] - st) ** 2 for z, rw in pairs for r, st, _ in rw)))), sigmas_used=sorted(set(used)),
                   walk_said_and_came={f"{a} to {b}": [len(v), round(sum(p for p, _ in v) / len(v), 2), round(sum(t for _, t in v) / len(v), 2)] for a, b in ((0, 0.4), (0.4, 0.6), (0.6, 0.8), (0.8, 1))
                                       if (v := [x for x in said if a <= x[0] < b + (b == 1)])})
        out[str(ahead)] = res
    return out


# ---------------------------------------------------------------- B4: is the chief still there?

CHIEF = ("share", "by-years", "by-age", "by-both")


def chief_kinds(t, start, born):
    k = t - start
    years = 0 if k < 2 else 1 if k <= 5 else 2 if k <= 10 else 3
    age = None if born is None else 0 if t - born < 55 else 1 if t - born <= 62 else 2
    return years, age


def chief_shares(units, clock, ahead):
    seen = {}
    for t in np.arange(1980.0, clock - ahead + 1e-9, 1.0):
        for _, start, end, born in units:
            if start <= t and (end is None or end > t):
                years, age = chief_kinds(t, start, born)
                stayed = end is None or end > t + ahead
                for key in (("share", 0), ("by-years", years), ("by-age", age)):
                    box = seen.setdefault(key, [0, 0])
                    box[0] += stayed
                    box[1] += 1
    return {k: (a + 1) / (n + 2) for k, (a, n) in seen.items()}, seen


def chief_chance(shares, t, start, born):
    years, age = chief_kinds(t, start, born)
    p = {"share": shares["share", 0], "by-years": shares.get(("by-years", years), shares["share", 0]), "by-age": shares.get(("by-age", age), shares["share", 0])}
    z = sum(math.log(p[k] / (1 - p[k])) for k in ("by-years", "by-age")) / 2
    p["by-both"] = 1 / (1 + math.exp(-z))
    return p


def chiefs(aheads=(1, 3)):
    units, out = read("chiefs.json"), {}
    for ahead in aheads:
        rows = []
        for clock in (2000, 2005, 2010, 2015, 2020):
            s, _ = chief_shares(units, clock, ahead)
            for _, start, end, born in units:
                if start <= clock and (end is None or end > clock):
                    rows.append((end is None or end > clock + ahead, chief_chance(s, clock, start, born)))
        res = choose({k: sum((t - p[k]) ** 2 for t, p in rows) / len(rows) for k in CHIEF}, "share")
        s, seen = chief_shares(units, 2026.98, ahead)
        res.update(rows=len(rows), shares={f"{law}: {k}": [round(p, 3), seen[law, k][1]] for (law, k), p in sorted(s.items(), key=str)})
        out[str(ahead)] = res
    return out


# ---------------------------------------------------------------- C1: who is among the ten richest?

ONE = {k: k for k in ("walton", "albrecht", "rausing", "thomson", "mori", "mars", "sacher", "ballmer")}     # families and names that are spelled in two ways


def person(name):
    n = "".join(ch for ch in name.lower().replace("& family", "").replace("and family", "") if ch.isalpha() or ch == " ").strip()
    for k, v in ONE.items():
        if k in n.split():
            return v
    return n


def richest(aheads=(1, 5)):
    lists = {t["year"]: [person(x) for x in t["top"][:10]] for t in json.loads((HERE / "lists.json").read_text(encoding="utf-8"))["richest"] if len(t["top"]) >= 10}
    out = {}
    for ahead in aheads:
        pairs = [(y, [(r, n in lists[y + ahead]) for r, n in enumerate(v)]) for y, v in lists.items() if y + ahead in lists]
        sq, n = {"share": 0.0, "by-rank": 0.0}, 0
        for y, row in pairs:
            flat = [x for z, r in pairs if z != y for x in r]
            p = (sum(s for _, s in flat) + 1) / (len(flat) + 2)
            for r, stayed in row:
                f = [s for q, s in flat if group(q) == group(r)]
                sq["share"] += (stayed - p) ** 2
                sq["by-rank"] += (stayed - (sum(f) + 1) / (len(f) + 2)) ** 2
                n += 1
        res = choose({k: v / n for k, v in sq.items()}, "share")
        flat = [x for _, r in pairs for x in r]
        res.update(rows=n, years=len(pairs), share=round((sum(s for _, s in flat) + 1) / (len(flat) + 2), 3),
                   by_rank=[round((sum(s for r, s in flat if group(r) == g) + 1) / (sum(group(r) == g for r, _ in flat) + 2), 3) for g in range(3)])
        out[str(ahead)] = res
    return out


# ---------------------------------------------------------------- C2: does the party in the White House keep it?

def white_house():
    rows = [t for t in json.loads((HERE / "lists.json").read_text(encoding="utf-8"))["houses"] if t.get("presidency")]
    out, by_year = {"one term": [0, 0], "two terms or more": [0, 0]}, {}
    terms = 4                                                                                # in 1948 the Democrats had held it for four terms
    for t in sorted(rows, key=lambda t: t["year"]):
        kept = {"held": True, "lost": False}[t["presidency"]]
        box = out["one term" if terms == 1 else "two terms or more"]
        box[0] += kept
        box[1] += 1
        by_year[t["year"]] = [terms, kept]
        terms = terms + 1 if kept else 1
    return dict(kept_of_seen=out, by_year=by_year)


PARTS = dict(growth=growth, regimes=regimes, wars=wars, ten=ten, chiefs=chiefs, richest=richest, white_house=white_house)

if __name__ == "__main__":
    want = sys.argv[1:] or list(PARTS)
    res = {k: PARTS[k]() for k in want}
    print(json.dumps(res, indent=1))
    if not sys.argv[1:]:
        (HERE / "learned.json").write_text(json.dumps(res, indent=1) + "\n", encoding="utf-8")
