"""Is the head of a state still in office? The law for today: the calendar of elections (../clock/terms.py, tested and locked), told two things more.

    python3 Tools/laws/today/heads.py          the trial against `calendar` and `by-rules` on the same past cases
    python3 Tools/laws/today/heads.py today    the chances for the 29 states

What is added, and why it was known beforehand: a president has a fixed term while a prime minister can fall any day, so the rates are learned apart; and
who may not stand again does not come back from an election. In the past that is read off the rules (one term only) or off the time in office (a president
who has been there longer than one term is mostly in the last one). Added after the first score of the calendar was seen, before any chance for today.
"""
import datetime
import json
import math
import pathlib
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "clock"))
import terms                                                                                 # noqa: E402
from terms import AHEAD, ALL, CLOCKS, HALF, LOOK, World, load, part, score                   # noqa: E402


class Seats:
    def __init__(self, world):
        self.w, self.kept = world, {}

    def hangs(self, state, y):
        """Does the chief hang on a parliament? The last coding up to the year y."""
        t = self.w.terms.get(state, {})
        z = [k for k in t if k <= y]
        return bool(t[max(z)][3]) if z else False

    def last_term(self, state, y, in_office):
        """A president who may not stand again: one term only, or longer in office than one term."""
        t = self.w.terms.get(state, {}).get(y)
        return not self.hangs(state, y) and (bool(t and t[2]) or in_office > self.w.term(state, y) + 0.3)

    def numbers(self, clock):
        """s by (democracy, hangs, last term); a by (democracy, hangs, no calendar); the delays."""
        if clock in self.kept:
            return self.kept[clock]
        w, end_of = self.w, min(clock, LOOK)
        s, delays, time, left = {}, [], {}, {}
        for y, i, dem, _ in w.rows:
            if not 1975 <= y < clock:
                continue
            state, start, end, _ = w.leaders[i]
            hangs, none = self.hangs(state, y), w.left(state, y) is None
            days = [d for d in (w.vote_in(state, y - 1), w.vote_in(state, y)) if d is not None]
            a, b = y, min(y + 1, end_of if end is None else min(end, end_of))
            inside = sum(max(0, min(b, d + HALF) - max(a, d)) for d in days)
            gone = end is not None and end <= end_of and end < y + 1
            box = dem, hangs, none
            time[box] = time.get(box, 0) + max(0, b - a - inside)
            left[box] = left.get(box, 0) + (gone and not any(d <= end <= d + HALF for d in days))
            d = w.vote_in(state, y)
            if d is not None and (end is None or end > d) and d + HALF <= end_of:
                stays = end is None or end > d + HALF
                t = s.setdefault((dem, hangs, self.last_term(state, y, d - start)), [0, 0])
                t[0] += stays
                t[1] += 1
                if not stays:
                    delays.append(end - d)
        rate = {k: (left[k] + 0.5) / (time[k] + 1) for k in time}
        self.kept[clock] = {k: (a + 1) / (n + 2) for k, (a, n) in s.items()}, rate, sorted(delays), {k: n for k, (_, n) in s.items()}
        return self.kept[clock]

    def chance(self, clock, start, until, dem, hangs, last, days):
        s, rate, delays, _ = self.numbers(clock)
        stay = s.get((dem, hangs, last), s.get((dem, hangs, False), 0.5))
        a = rate.get((dem, hangs, days is None), 0.15)
        if days is None:
            return math.exp(-a * (until - start))
        out, done, p = until - start, start, 1.0
        for d in days:
            lo, hi = max(d, done), min(until, d + HALF)
            out -= max(0, hi - lo)
            done = max(done, d + HALF)
            p *= (1 - (1 - stay) * part(delays, until - d)) / (1 - (1 - stay) * part(delays, start - d))
        return p * math.exp(-a * out)


def trial(world, seats):
    rows = []
    for row in world.rows:
        y, i, dem, _ = row
        if y in CLOCKS:
            state, start, end, _ = world.leaders[i]
            for t in AHEAD:
                if y + t <= LOOK:
                    p = world.chances(row, t)
                    days = world.votes(state, y, y + t)
                    last = seats.last_term(state, y, (days[-1] if days else y) - start)
                    q = seats.chance(y, y, y + t, dem, seats.hangs(state, y), last, days)
                    rows.append((state, y, t, dem, end is None or end > y + t, (p[0], p[1], q, p[2], terms.both(p[1], q))))
    res = score(rows)
    out = {}
    for name, b in res["over"].items():
        m = dict(zip(("everybody", "by-rules", "by-seat", "calendar", "by-seat and by-rules"), b["miss"].values()))
        out[name] = dict(rows=b["rows"], miss=m, by_seat_of_calendar=round(m["by-seat"] / m["calendar"], 3), by_seat_of_by_rules=b["of_by_rules"]["calendar"])
    return out


def when(day):
    """A day as years."""
    d = datetime.date.fromisoformat(day)
    first = datetime.date(d.year, 1, 1)
    return d.year + (d - first).days / (datetime.date(d.year + 1, 1, 1) - first).days


CODES = dict(USA=2, CAN=20, MEX=70, BRA=140, GBR=200, NLD=210, FRA=220, ESP=230, DEU=260, ITA=325, RUS=365, NGA=475, COD=490, TZA=510, ETH=530, IRN=630, TUR=640,
             EGY=651, SAU=670, CHN=710, TWN=713, KOR=732, JPN=740, IND=750, PAK=770, BGD=771, VNM=816, PHL=840, IDN=850)
TERM = dict.fromkeys(("MEX", "PHL", "RUS", "EGY"), 6) | dict.fromkeys(("USA", "BRA", "NGA", "TWN", "CAN", "JPN", "DEU", "NLD", "ESP"), 4)       # others five


def book(year=2020):
    """{id: democracy or not} in the book the law learned from (Boix, Miller and Rosato, last year 2020), not V-Dem's class of today: the yardsticks differ."""
    import csv
    import io
    sys.path.insert(0, str(HERE.parent / "clock/cases/fetch"))
    from leaders import BMR, number
    code = {(int(r["ccode"]), int(r["year"])): r["democracy"] for r in csv.DictReader(io.StringIO(BMR.read_text(encoding="utf-8", errors="replace")))}
    return {k: code.get((number(c, year), year)) == "1" for k, c in CODES.items()}


LOST = {"ESP"}                                                                               # lost the election before today and is only caretaker (states.json)
STAYS_ALL_THE_SAME = 0.05                                                                    # judged for who has lost; the share of democracies below is 4 of 79


def today(states, seats, on="2026-12-27", years=(2027, 2028, 2030)):
    """{id: {"p": {year: chance}, ...}} for the rows of states.json."""
    now, out, code = when(on), {}, book()
    stay_on = terms.stayed_on(seats.w)
    for r in states:
        dem = code[r["id"]]
        hangs = any(w in r["office"] for w in ("Prime Minister", "Chancellor")) and "Crown" not in r["office"]
        next_ = when(r["next_election"]["day"]) if r["next_election"]["day"] else None
        no_more = r["can_stand"] == "no"
        ends = when(r["ends"]) if r["ends"] else next_ + 0.15 if no_more and next_ else None
        term = TERM.get(r["id"], 5)
        marks, p = [], {}
        k = stay_on.get("democracies" if dem else "others", [0, 0])
        beyond = (k[0] + 1) / (k[1] + 2)
        for y in years:
            until = y + 1.0
            if next_ is None:
                p[y] = seats.chance(ALL, now, until, dem, hangs, False, None)
            elif no_more:
                p[y] = seats.chance(ALL, now, min(until, ends), dem, hangs, False, [])
                if until > ends:
                    p[y] *= beyond
            else:                                                                            # outside democracies `last` only means: longer in office than a term
                last = not dem and not hangs and next_ - when(r["since"]) > term + 0.3
                p[y] = seats.chance(ALL, now, until, dem, hangs, last, list(np.arange(next_, until, term)))
            if r["id"] in LOST:
                p[y] *= STAYS_ALL_THE_SAME
        if no_more:
            marks.append(f"may not stand again; of leaders with such a rule {k[0]} of {k[1]} were still there two years later ({'democracies' if dem else 'others'})")
        if r["id"] in LOST:
            marks.append("lost the last election and governs only until a successor is chosen: judged, not counted")
        out[r["id"]] = dict(p={str(y): round(min(max(v, 0.01), 0.99), 3) for y, v in p.items()}, seat="hangs on a parliament" if hangs else "fixed term",
                            counted_as="democracy" if dem else "other", marks=marks)
    return out


def learned(seats):
    s, rate, delays, seen = seats.numbers(ALL)
    def say(k):
        return ("democracy" if k[0] else "other") + (", hangs on a parliament" if k[1] else ", fixed term")
    return dict(still_there_six_months_after_an_election={say(k) + (", last term" if k[2] else ""): [round(v, 3), seen[k]] for k, v in s.items()},
                leaves_in_a_year_at_other_times={say(k) + (", no calendar known" if k[2] else ""): round(v, 3) for k, v in rate.items()})


if __name__ == "__main__":
    w = World(*load())
    g = Seats(w)
    if "today" in sys.argv:
        rows = json.loads((HERE / "states.json").read_text(encoding="utf-8"))["rows"]
        for c, v in today(rows, g).items():
            print(c, v["p"], v["seat"], v["marks"])
    else:
        print(json.dumps(dict(trial=trial(w, g), learned=learned(g)), indent=1))
