"""Does the calendar of elections help to foretell leaders? The open way (Docs/handoff/orders/R24-does-the-calendar-help.md, Addition). Fetches nothing.

    python3 Tools/laws/clock/terms.py             the score, writes terms-result.json
    python3 Tools/laws/clock/terms.py --try       made-up lands whose law is known, to see that this program does what it says
    python3 Tools/laws/clock/terms.py --peek      spoils what came after a clock and looks whether a chance changes: must say clean

Leaders: Archigos 4.1 with the democracy code of Boix, Miller and Rosato (no licence stated, stays in the cache; made by cases/fetch/leaders.py).
Years left in the term: Database of Political Institutions 2023, CC BY 4.0 (cases/data/terms.json). A time is in years: 1980.0 is the first day of 1980.
"""
import csv
import io
import json
import math
import pathlib
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
RAW = pathlib.Path.home() / ".cache/why2-laws/raw"
TERMS = HERE / "cases/data/terms.json"
RESULT = HERE / "terms-result.json"
CLOCKS = range(1980, 2015)
AHEAD = (1, 2, 4)
LOOK = 2015.99                                                                               # Archigos ends on the last day of 2015
ALL = 2016                                                                                   # the clock that has all data
HALF = 0.5
LAWS = ("everybody", "by-rules", "calendar", "both", "by-term")

CHANGES = [
    dict(what="A fall of the years left by more than one from one 1 January to the next is not believed: last year's figure less one counts.",
         why="In 148 cases the table says 0 in the year of an early election. On 1 January nobody knew of it.", seen_score=False),
    dict(what="A year without a noted month of election has it in the month of the last one that chose the chief; without any, in the middle of the year.",
         why="The expected day has to be known at the clock.", seen_score=False),
    dict(what="A vote held in the last six months before the clock counts too: who lost it may still be there. The formula of the order forgot it.",
         why="Found on made-up lands, where the calendar lost although the votes decided.", seen_score=False),
    dict(what="Every share is (stayed + 1) / (seen + 2).", why="As in the other cases; no class is then 0 or 1.", seen_score=False),
    dict(what="In 'both' the two chances are first held between 0.01 and 0.99.", why="The logarithm of the odds.", seen_score=False),
]


def load():
    """[(state, start, end or None, {year: democracy at its 1 January})], {state: {year: (years left, month of election, no further term)}}"""
    sys.path.insert(0, str(HERE / "cases/fetch"))
    from leaders import BMR, RAW as BOOK, number, read_dta, year
    dem = {}
    for r in csv.DictReader(io.StringIO(BMR.read_text(encoding="utf-8", errors="replace"))):
        if r["democracy"] in ("0", "1"):
            dem[int(r["ccode"]), int(r["year"])] = int(r["democracy"])
    leaders = []
    for r in read_dta(BOOK):
        start, end = year(r["startdate"]), year(r["enddate"])
        if end >= 1946:
            c = int(r["ccode"])
            code = {y + 1: dem.get((number(c, y), y)) for y in range(max(int(start), 1946) - 2, int(end) + 1)}
            leaders.append((c, start, None if r["exit"] == "Still in Office" else max(end, start + 1 / 365), {y: v for y, v in code.items() if v is not None}))
    terms = {int(c): {int(y): tuple(x) for y, x in v.items()} for c, v in json.loads(TERMS.read_text()).items()}
    return leaders, terms


class World:
    def __init__(self, leaders, terms):
        self.leaders, self.terms = leaders, terms
        self.rows = []                                                                       # (1 January, leader, democracy, class of years in office)
        for i, (_, start, end, code) in enumerate(leaders):
            d = 0
            for y in range(int(math.ceil(start)), ALL):
                if end is not None and end <= y:
                    break
                d = code.get(y, d)
                if y >= 1946:
                    k = y - start
                    self.rows.append((y, i, d == 1, 0 if k < 2 else 1 if k <= 5 else 2))
        self.by_state = {}
        for i, u in enumerate(leaders):
            self.by_state.setdefault(u[0], []).append(i)
        self.kept = {}

    def left(self, state, y):
        """The years left in the term as they could be known on 1 January of the year y, or None."""
        t = self.terms.get(state, {})
        b, a = t.get(y, (None,))[0], t.get(y - 1, (None,))[0]
        return a - 1 if a is not None and b is not None and b < a - 1 else b

    def month(self, state, y):
        """The month of the last election before the year y that chose the chief."""
        m = [x[1] for z, x in sorted(self.terms.get(state, {}).items()) if z < y and x[1] is not None]
        return m[-1] if m else 6.5

    def term(self, state, y):
        v = [x[0] for z, x in self.terms.get(state, {}).items() if y - 10 <= z <= y and x[0] is not None]
        n = 1 + max(v) if v else 4
        return n if n >= 2 else 4

    def votes(self, state, y, until):
        """The days of the elections expected on 1 January of the year y, up to `until`; None if no calendar is known."""
        k = self.left(state, y)
        if k is None:
            return None
        d, n, out = y + k + (self.month(state, y) - 0.5) / 12, self.term(state, y), []
        last = self.vote_in(state, y - 1)
        if last is not None and last > y - HALF:                                             # who lost it may still be there
            out.append(last)
        while d < until:
            out.append(d)
            d += n
        return out

    def numbers(self, clock):
        """s for democracies and others, the delays F, the yearly rate a with a calendar and without one: all from what was over by the clock."""
        if clock in self.kept:
            return self.kept[clock]
        end_of = min(clock, LOOK)
        tests, delays, left, time = {True: [], False: []}, [], {}, {}
        for y, i, dem, _ in self.rows:
            if not 1975 <= y < clock:
                continue
            state, start, end, _ = self.leaders[i]
            days = [d for d in (self.vote_in(state, y - 1), self.vote_in(state, y)) if d is not None]
            none = self.left(state, y) is None
            a, b = y, min(y + 1, end_of if end is None else min(end, end_of))
            gone = end is not None and end <= end_of and end < y + 1
            inside = sum(max(0, min(b, d + HALF) - max(a, d)) for d in days)
            box = (dem, none)
            time[box] = time.get(box, 0) + max(0, b - a - inside)
            left[box] = left.get(box, 0) + (gone and not any(d <= end <= d + HALF for d in days))
            d = self.vote_in(state, y)
            if d is not None and (end is None or end > d) and d + HALF <= end_of:
                stays = end is None or end > d + HALF
                tests[dem].append(stays)
                if not stays:
                    delays.append(end - d)
        s = {k: (sum(v) + 1) / (len(v) + 2) for k, v in tests.items()}
        a = {k: (left.get(k, 0) + 0.5) / (time.get(k, 0) + 1) for k in ((True, False), (False, False), (True, True), (False, True))}
        self.kept[clock] = s, sorted(delays), a, {k: len(v) for k, v in tests.items()}
        return self.kept[clock]

    def vote_in(self, state, y):
        """The day of the regular election in the year y (its term ran out then), or None."""
        if self.left(state, y) != 0:
            return None
        m = self.terms[state][y][1]
        return y + ((self.month(state, y) if m is None else m) - 0.5) / 12

    def shares(self, clock, ahead, kind):
        """The share of each class of leader-years that was still there `ahead` later, from what was over by the clock."""
        key = clock, ahead, kind
        if key not in self.kept:
            seen, stay = {}, {}
            for row in self.rows:
                y, i = row[:2]
                if y + ahead <= min(clock, LOOK) and (kind != "term" or y >= 1975):
                    c = self.kind(kind, row)
                    end = self.leaders[i][2]
                    seen[c] = seen.get(c, 0) + 1
                    stay[c] = stay.get(c, 0) + (end is None or end > y + ahead)
            self.kept[key] = {c: (stay[c] + 1) / (seen[c] + 2) for c in seen}
        return self.kept[key]

    def kind(self, kind, row):
        y, i, dem, k = row
        if kind == "all":
            return 0
        if kind == "rules":
            return dem, k
        left = self.left(self.leaders[i][0], y)
        return dem, None if left is None else min(left, 3)

    def chances(self, row, ahead, clock=None):
        """The chance of each law that the leader of this row is still there `ahead` years later."""
        y, i, dem, _ = row
        clock = y if clock is None else clock
        everybody = self.shares(clock, ahead, "all")[0]
        rules = self.shares(clock, ahead, "rules").get(self.kind("rules", row), everybody)
        term = self.shares(clock, ahead, "term").get(self.kind("term", row), everybody)
        cal = survive(self.numbers(clock), dem, y, y + ahead, self.votes(self.leaders[i][0], y, y + ahead))
        return everybody, rules, cal, both(rules, cal), term


def survive(numbers, dem, start, until, days):
    """e^(-a t') x the product over the elections of (1 - (1 - s) F(until - day)); t' is the time outside the six months after them.

    A vote held in the six months before the start counts too, given that the leader is still there: (1 - (1 - s) F(until - day)) / (1 - (1 - s) F(start - day)).
    """
    s, delays, a, _ = numbers
    if days is None:
        return math.exp(-a[dem, True] * (until - start))
    out, done, p = until - start, start, 1.0
    for d in days:
        lo, hi = max(d, done), min(until, d + HALF)
        out -= max(0, hi - lo)
        done = max(done, d + HALF)
        p *= (1 - (1 - s[dem]) * part(delays, until - d)) / (1 - (1 - s[dem]) * part(delays, start - d))
    return p * math.exp(-a[dem, False] * out)


def part(delays, x):
    """F: the share of those who left within six months of a vote that had left after x years."""
    return 0.0 if x <= 0 else float(np.searchsorted(delays, x, side="right") / len(delays)) if delays else 1.0


def both(p, q):
    z = [math.log(x / (1 - x)) for x in (min(max(v, 0.01), 0.99) for v in (p, q))]
    return 1 / (1 + math.exp(-sum(z) / 2))


def forecasts(world, clocks=CLOCKS):
    out = []
    for row in world.rows:
        y, i, dem, _ = row
        if y in clocks:
            for t in AHEAD:
                if y + t <= LOOK:
                    end = world.leaders[i][2]
                    out.append((world.leaders[i][0], y, t, dem, end is None or end > y + t, world.chances(row, t)))
    return out


def score(rows, draws=2000):
    states = sorted({r[0] for r in rows})
    place = {c: n for n, c in enumerate(states)}
    pick = np.random.default_rng(2712).integers(0, len(states), (draws, len(states)))

    def box(keep):
        sq, n = np.zeros((len(states), len(LAWS))), 0
        for c, y, t, dem, stayed, p in rows:
            if keep(y, t, dem):
                sq[place[c]] += (np.array(p) - stayed) ** 2
                n += 1
        if not n:
            return None
        sums = np.stack([sq[:, k][pick].sum(1) for k in range(len(LAWS))], 1)
        whole = sq.sum(0)
        return dict(rows=n, miss={law: round(float(whole[k] / n), 4) for k, law in enumerate(LAWS)},
                    of_everybody={law: round(float(whole[k] / whole[0]), 3) for k, law in enumerate(LAWS)},
                    of_by_rules={law: [round(float(whole[k] / whole[1]), 3)] + [round(float(q), 3) for q in np.quantile(sums[:, k] / sums[:, 1], (0.1, 0.9))]
                                 + [round(float((sums[:, k] < sums[:, 1]).mean()), 3)] for k, law in enumerate(LAWS) if k > 1})
    over = {"1 and 2 years": box(lambda y, t, d: t < 4), "1 year": box(lambda y, t, d: t == 1), "2 years": box(lambda y, t, d: t == 2),
            "4 years": box(lambda y, t, d: t == 4), "democracies, 1 and 2 years": box(lambda y, t, d: t < 4 and d),
            "others, 1 and 2 years": box(lambda y, t, d: t < 4 and not d), "clocks to 1997, 1 and 2 years": box(lambda y, t, d: t < 4 and y <= 1997),
            "clocks from 1998, 1 and 2 years": box(lambda y, t, d: t < 4 and y > 1997)}
    head = over["1 and 2 years"]["of_by_rules"]
    stand = [law for law in ("calendar", "both") if head[law][0] <= 0.97 and head[law][3] >= 0.9]
    return dict(question="Q11", states=len(states), rows=len(rows), note="of_by_rules: ratio of misses, its 80 range over states drawn anew, share of draws better",
                over=over, stands=bool(stand), use=min(stand, key=lambda law: head[law][0]) if stand else "by-rules")


def stayed_on(world):
    """Leaders who may not have a further term, on 1 January of the last year of their term: the share still there two years later, democracies and others."""
    out = {}
    for y, i, dem, _ in world.rows:
        c, _, end, _ = world.leaders[i]
        if y >= 1975 and y + 2 <= LOOK and world.left(c, y) == 0 and world.terms[c][y][2]:
            seen = out.setdefault("democracies" if dem else "others", [0, 0])
            seen[0] += end is None or end > y + 2
            seen[1] += 1
    return out


def peek(world, clock=1996):
    """Spoils everything after the clock; no chance given at the clock may change."""
    rows = [r for r in world.rows if r[0] == clock]
    before = [world.chances(r, t) for r in rows for t in AHEAD]
    leaders = [(c, s, None if e is None or e > clock else e, {y: v for y, v in d.items() if y <= clock}) for c, s, e, d in world.leaders]
    terms = {c: {y: (x if y < clock else (x[0], None, x[2])) for y, x in v.items() if y <= clock} for c, v in world.terms.items()}
    other = World(leaders, terms)
    again = {r[1]: r for r in other.rows if r[0] == clock}
    after = [other.chances(again[r[1]], t, clock) for r in rows for t in AHEAD]
    worst = max(abs(a - b) for p, q in zip(before, after) for a, b in zip(p, q))
    return "clean" if worst < 1e-12 else f"NOT clean: a chance moved by {worst:.4f}"


def made_up(votes_matter=True):
    """Sixty lands: in forty a vote every four years in November that the leader survives half the time, in twenty no calendar."""
    rng, leaders, terms = np.random.default_rng(1), [], {}
    for c in range(1, 61):
        day = [1946 + (c % 4) + 10.5 / 12 + 4 * k for k in range(18)] if c <= 40 else []
        if c <= 40:
            terms[c] = {y: ((c % 4 - (y - 1946)) % 4, 11 if (y - 1946) % 4 == c % 4 else None, 0) for y in range(1975, 2017)}
        t = 1940.0
        while t < LOOK:
            end = t + float(rng.exponential(30 if c <= 40 else 9))
            for d in day:
                if votes_matter and t < d < end and rng.random() < 0.5:
                    end = d + float(rng.uniform(0.1, 0.3))
                    break
            leaders.append((c, t, None if end > LOOK else end, dict.fromkeys(range(1940, 2017), int(c <= 40))))
            t = end
    return World(leaders, terms)


def try_it():
    w = made_up()
    s, delays, a, seen = w.numbers(ALL)
    print("s", s, "a", {k: round(v, 3) for k, v in a.items()}, "tests", seen, "delays", round(delays[0], 2), round(delays[-1], 2))
    assert 0.42 < s[True] < 0.58, "made with 0.5"
    assert abs(a[True, False] - 1 / 30) < 0.012 and abs(a[False, True] - 1 / 9) < 0.03, "made with 1/30 and 1/9"
    r = score(forecasts(w), 200)
    print("votes that decide:", r["over"]["1 and 2 years"]["of_by_rules"], "->", r["use"])
    assert r["use"] == "calendar"
    r = score(forecasts(made_up(False)), 200)
    print("votes that do not :", r["over"]["1 and 2 years"]["of_by_rules"], "->", r["use"])
    assert r["over"]["1 and 2 years"]["of_by_rules"]["calendar"][0] > 0.95
    n = (dict([(True, 0.5), (False, 0.5)]), [0.1, 0.2], {(True, False): 0.1, (True, True): 0.2}, None)
    assert abs(survive(n, True, 0, 2, [1.0]) - 0.5 * math.exp(-0.15)) < 1e-12 and abs(survive(n, True, 0, 1.15, [1.0]) - 0.75 * math.exp(-0.1)) < 1e-12
    print("foresight on made-up lands:", peek(w))
    print("all as it should be")


if __name__ == "__main__":
    if "--try" in sys.argv:
        try_it()
    elif "--peek" in sys.argv:
        print(peek(World(*load())))
    else:
        world = World(*load())
        res = score(forecasts(world))
        s, delays, a, seen = world.numbers(ALL)
        res["numbers"] = dict(what="learned from all years to 2015", stays_after_an_election={"democracies": round(s[True], 3), "others": round(s[False], 3)},
                              elections_seen={"democracies": seen[True], "others": seen[False]},
                              yearly_rate_at_other_times={"democracies": round(a[True, False], 3), "others": round(a[False, False], 3),
                                                          "democracies without a calendar": round(a[True, True], 3), "others without a calendar": round(a[False, True], 3)},
                              delay_in_years=[round(float(q), 3) for q in np.quantile(delays, (0.1, 0.5, 0.9))], no_further_term_and_still_there_two_years_on=stayed_on(world))
        res["changes"] = CHANGES
        RESULT.write_text(json.dumps(res, indent=1) + "\n", encoding="utf-8")
        for name, b in res["over"].items():
            print(f"{name:34}{b['rows']:7}  of everybody {b['of_everybody']}\n{'':43}of by-rules {b['of_by_rules']}")
        print(json.dumps(res["numbers"]))
        print("stands" if res["stands"] else "does not stand", "-> use", res["use"])
