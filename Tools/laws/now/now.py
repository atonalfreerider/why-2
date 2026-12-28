"""The next six months: six plain laws on every trend line, tried at past clocks, then set to 30 June 2027. The rules stand in PLAN.md.

    python3 Tools/laws/now/now.py --try      made-up lines whose law is known: does the program do what it says?
    python3 Tools/laws/now/now.py            the test at past clocks, who speaks for which kind, and the forecasts
    python3 Tools/laws/now/now.py --line ID  one line: its points, what each law says, its range
"""
import bisect
import datetime
import json
import math
import pathlib
import statistics
import sys

HERE = pathlib.Path(__file__).resolve().parent
LAWS = ("stays", "goes-on", "half", "fades", "usual", "level")
SMALL = "fades"                                            # who speaks for a kind with fewer than four other lines, since N2 fell (PLAN.md, change 21)
NAMED = {"ability": "usual", "score": "goes-on", "cheaper": "usual", "money": "fades", "use": "fades", "price": "stays", "rate": "stays", "count": "level", "jobs": "fades"}
CLOCKS = [(datetime.date(y, m, d), datetime.date(y2, m2, d2)) for y, m, d, y2, m2, d2 in (
    (2023, 12, 31, 2024, 6, 30), (2024, 6, 30, 2024, 12, 31), (2024, 12, 31, 2025, 6, 30), (2025, 6, 30, 2025, 12, 31), (2025, 12, 31, 2026, 6, 30), (2026, 6, 30, 2026, 12, 28))]
TODAY, TARGET = datetime.date(2026, 12, 28), datetime.date(2027, 6, 30)
LAG = {"day": 1, "week": 10, "two weeks": 20, "month": 40, "quarter": 50, "half-year": 75, "year": 150}      # days until a value is known, where nobody noted it
EVERY = {"day": 1 / 365, "week": 1 / 52, "two weeks": 1 / 26, "month": 1 / 12, "quarter": 1 / 4, "half-year": 1 / 2, "year": 1.0}
MOST = 5.0
LEAP = 0.5                                                 # of a jump larger than the range around it, so much is taken as the middle (PLAN.md, change 31)
TAME = 0.35                                                # ranges: on scales of ratios a usual step counts the less the larger it is (PLAN.md, change 20)
OLD = 270                                                  # a line whose newest point is older than this serves the test only
STALE = 45                                                 # and a price that is older than this: it is said to stay where it is today, and nobody knows where that is
AT_HOME = pathlib.Path.home() / ".cache/why2-laws/now28/closed.json"     # whole histories that may not be copied here (collect.py); without them such a line is not worked out anew
FULL = 97.0                                                # a test with a ceiling that is as full as this gets no forecast: there is nothing left to foretell


def day(s):
    s = str(s)
    if "Q" in s:
        y, q = s.replace("-", "").split("Q")
        return datetime.date(int(y), 3 * int(q), 30 if q in "23" else 31)
    p = [int(x) for x in s.split("-")]
    if len(p) == 1:
        return datetime.date(p[0], 12, 31)
    if len(p) == 2:
        nxt = datetime.date(p[0] + (p[1] == 12), p[1] % 12 + 1, 1)
        return nxt - datetime.timedelta(days=1)
    return datetime.date(*p)


def at(d):
    return d.year + (d.timetuple().tm_yday - 0.5) / 365.25


def into(v, scale):
    if scale == "log":
        return math.log(v)
    if scale == "share":                                   # per cent of a whole; never quite 0 or 100
        p = min(max(v / 100, 0.002), 0.998)
        return math.log(p / (1 - p))
    return v


def out(z, scale):
    return math.exp(z) if scale == "log" else 100 / (1 + math.exp(-z)) if scale == "share" else z


class Line:
    """points: (time, value on its scale, when known), in order of time; best: +1 the highest so far counts, -1 the lowest, 0 each value for itself."""

    def __init__(self, id, name, kind, scale, freq, points, best=0, unit="", until=None, rests="", closed=False, total=False, least=None, looked=None):
        self.id, self.name, self.kind, self.scale, self.best, self.unit = id, name, kind, scale, best, unit
        self.until = day(until) if until else None         # the day on which this way of counting ended: no truth after it
        self.looked = day(looked) if looked else None      # a list of records: the last day on which somebody looked whether they were broken
        self.rests = rests                                 # why it serves the test at past clocks but gets no forecast from today
        self.closed = closed                               # only two single facts of it may be shown
        self.total = total                                 # a running total: it never falls
        self.least = None if least is None else into(least, scale)      # what it cannot fall below
        self.freq = next((k for k in EVERY if k in str(freq)), None)
        rows = []
        least = min((p["v"] for p in points if p["v"] > 0), default=1) / 2 if scale == "log" else None
        for p in points:
            d = day(p["d"])
            seen = day(p["known"]) if p.get("known") else d + datetime.timedelta(days=LAG.get(self.freq, 0))
            if d <= TODAY:                                 # what stands in our files today is known today, whatever the usual delay says
                seen = min(seen, TODAY)
            rows.append((d, into(p["v"] if least is None else max(p["v"], least), scale), max(seen, d)))     # nothing at all counts as half of the least there ever was
        rows.sort(key=lambda r: (r[0], r[1]))
        self.rows = rows

    def seen(self, clock):
        """What stood there on that day: (time, value) pairs; of a record only what beat all before."""
        r = [(at(d), z) for d, z, known in self.rows if known <= clock]
        if not self.best:
            return [p for i, p in enumerate(r) if i + 1 == len(r) or r[i + 1][0] > p[0]]
        top, kept = None, []
        for t, z in r:
            if top is None or self.best * (z - top) > 0:
                top = z
                kept = [p for p in kept if p[0] < t] + [(t, z)]
        return kept

    def truth(self, when):
        """What it was on that day, as known today; None if nobody has counted it."""
        r = self.seen(TODAY)
        if not r or self.until and when > self.until:
            return None
        t = at(when)
        if self.best:
            z = [z for s, z in r if s <= t]
            return z[-1] if z else None
        gap = 1.7 * EVERY.get(self.freq, 0.25)
        i = bisect.bisect_right([s for s, _ in r], t)
        if i and abs(r[i - 1][0] - t) < 1e-9:
            return r[i - 1][1]
        if 0 < i < len(r) and r[i][0] - r[i - 1][0] <= max(gap, 0.3):
            (a, y), (b, z) = r[i - 1], r[i]
            return y + (z - y) * (t - a) / (b - a)
        return r[-1][1] if i == len(r) and t - r[-1][0] <= max(gap * 0.6, 0.12) else None


def silent(x):
    """Why a line gets no forecast from today; empty if it gets one."""
    if x.until or x.rests:
        return x.rests or f"counted another way since {x.until}"
    if (TODAY - x.rows[-1][0]).days > OLD:
        return f"nobody has counted since {x.rows[-1][0]}"
    if x.kind == "price" and (TODAY - x.rows[-1][0]).days > STALE:
        return f"no price is known since {x.rows[-1][0]}"
    if step(x, TODAY) is None:
        return "too young: its usual step cannot be measured yet"
    return "the test is full" if x.best > 0 and x.scale == "share" and out(x.seen(TODAY)[-1][1], x.scale) >= FULL else ""


def when(r, t):
    """The value at a time, between its neighbours; for a time before the first point None."""
    if t < r[0][0] - 1e-9:
        return None
    i = bisect.bisect_right([s for s, _ in r], t + 1e-9)
    if i >= len(r):
        return r[-1][1]
    (a, y), (b, z) = r[i - 1], r[i]
    return y + (z - y) * (t - a) / (b - a)


def pace(r, start, best=0):
    """The pace of the last twelve months, a year; of five months at least, else None. start: from when it counts (a record stands until it is broken)."""
    t0, z0 = (start, r[-1][1]) if best else r[-1]
    span = min(1.0, t0 - r[0][0])
    if span < 0.42:
        return None
    if best:
        back = [z for t, z in r if t <= t0 - span + 1e-9]
        z1 = back[-1] if back else r[0][1]
    else:
        z1 = when(r, t0 - span)
    return (z0 - z1) / span


def usual(r):
    t0 = r[-1][0]
    p = [q for q in r if q[0] >= t0 - 3.0]
    s = [(b[1] - a[1]) / (b[0] - a[0]) for i, a in enumerate(p) for b in p[i + 1:] if b[0] - a[0] >= 0.25]
    return statistics.median(s) if len(p) >= 4 and s and p[-1][0] - p[0][0] >= 1.0 else None


def begins(line, clock):
    """From when a line is carried on: from its newest count; a record stands until it is broken, so from the day itself, or the last day somebody looked."""
    return line.seen(clock)[-1][0] if not line.best else at(min(clock, line.looked) if line.looked else clock)


def say(law, line, clock, target):
    """What a law says for the target day, on the line's scale, from what stood there on the day of the clock."""
    r = line.seen(clock)
    if len(r) < 2:
        return None
    start = begins(line, clock)
    z0, h = r[-1][1], at(target) - start
    p = pace(r, start, line.best)
    if law == "stays":
        return z0
    if law == "level":
        last = [z for t, z in r if t > r[-1][0] - 1.0]
        return statistics.median(last) if len(last) >= 4 and not line.best else z0
    if law == "usual":
        u = usual(r)
        if u is not None:
            if line.best:                                  # the line through the records, not the last step
                return max(line.best * z0, line.best * (statistics.median(z - u * t for t, z in r if t >= r[-1][0] - 3.0) + u * at(target))) * line.best
            return z0 + u * h
        law = "goes-on"
    if p is None:
        return None
    if law == "goes-on":
        return z0 + p * h
    if law == "half":
        return z0 + 0.5 * p * h
    if law == "fades":
        return z0 + p * (1 - 2 ** -h) / math.log(2)
    raise ValueError(law)


def step(line, clock):
    """The line's usual change in half a year before the clock."""
    r = line.seen(clock)
    if len(r) < 3:
        return None
    ends, t = [], r[-1][0]
    while t - 0.5 >= r[0][0] - 1e-9 and len(ends) < 8:
        a, b = when(r, t - 0.5), when(r, t)
        ends.append(abs(b - a))
        t -= 0.25
    return max(statistics.median(ends), 1e-4) if len(ends) >= 2 else None


def unit(s, scale):
    """In what the misses of other lines are measured when a range is made: the usual step, which on scales of ratios counts the less the larger it is."""
    return s if scale == "plain" else s / (1 + s / TAME)


def cases(lines):
    """One row for each line and clock: what each law said, what came, the usual step."""
    rows = []
    for x in lines:
        for clock, target in CLOCKS:
            if target == TODAY:                            # half a year ago: the newest value there is counts, if it is three months younger than the clock
                newest = max((d for d, _, k in x.rows if k <= TODAY), default=None) if not x.best else TODAY
                if newest is None or (newest - clock).days < 90:
                    continue
                target = min(target, newest)
            truth, s = x.truth(target), step(x, clock)
            root = math.sqrt((at(target) - at(clock)) / 0.5)
            s = s and s * root
            said = {law: say(law, x, clock, target) for law in LAWS}
            if truth is None or s is None or any(v is None for v in said.values()):
                continue
            old = at(CLOCKS[0][0]) - at(x.rows[0][0]) >= 1.0 and len([1 for d, _, k in x.rows if k <= CLOCKS[0][0]]) >= 4
            rows.append({"line": x.id, "kind": x.kind, "clock": clock, "truth": truth, "step": s, "unit": unit(s, x.scale), "root": root, "said": said, "old": old})
    return rows


def miss(row, law):
    return min(abs(row["said"][law] - row["truth"]) / row["step"], MOST)


def mean(v):
    v = list(v)
    return sum(v) / len(v) if v else float("nan")


def speaks(kind, rows, leave=None):
    """The law that speaks for a line of this kind, learned on the others."""
    named = NAMED[kind]
    r = [x for x in rows if x["kind"] == kind and x["line"] != leave]
    if len({x["line"] for x in r}) < 4:
        return SMALL
    base, clocks = mean(miss(x, named) for x in r), sorted({x["clock"] for x in r})
    best = named
    for law in LAWS:
        if law == named:
            continue
        m = mean(miss(x, law) for x in r)
        nearer = sum(mean(miss(x, law) for x in r if x["clock"] == c) < mean(miss(x, named) for x in r if x["clock"] == c) for c in clocks)
        if m <= 0.9 * base and nearer >= math.ceil(len(clocks) * 2 / 3) and (best == named or m < mean(miss(x, best) for x in r)):
            best = law
    return best


def width(line_id, kind, law, rows, now_, clock=None, root=1.0):
    """How far this law misses for this line, on its own scale: its own misses as they were, and three more like those of its kind, for which now_ is the
    line's unit today. A miss over a shorter time counts as less by the root of the time (root: the same for what is asked). clock: only what was known before it."""
    r = [x for x in rows if x["kind"] == kind and (clock is None or x["clock"] < clock)]
    own = [(x["said"][law] - x["truth"]) / x["root"] * root for x in r if x["line"] == line_id]
    other = [(x["said"][law] - x["truth"]) / x["unit"] for x in r if x["line"] != line_id]
    if len({x["line"] for x in r if x["line"] != line_id}) < 4:       # too few of its kind: those of all lines, as in speaks()
        other = [(x["said"][law] - x["truth"]) / x["unit"] for x in rows if x["line"] != line_id and (clock is None or x["clock"] < clock)]
    clip = lambda v: max(-MOST, min(MOST, v))
    kind_ms = mean(clip(v) ** 2 for v in other) if other else 1.0
    return math.sqrt((sum(v ** 2 for v in own) + 3 * kind_ms * now_ ** 2) / (len(own) + 3))


def quantiles(rows):
    """How many widths hold 50 and 80 of 100 truths, each line judged without itself."""
    z = []
    for x in rows:
        law = speaks(x["kind"], rows, x["line"])
        z.append(abs(x["said"][law] - x["truth"]) / width(None, x["kind"], law, [y for y in rows if y["line"] != x["line"]], x["unit"]))
    z.sort()
    pick = lambda q: z[min(len(z) - 1, max(0, math.ceil(q * len(z)) - 1))]
    return pick(0.5), pick(0.8), len(z)


def leaps(rows, q50, q80):
    """The past cases in which a law foretold a jump larger than the range around it, each line judged without itself: what share of the jump came?"""
    found = []
    for x in rows:
        law = speaks(x["kind"], rows, x["line"])
        w = q80 * width(None, x["kind"], law, [y for y in rows if y["line"] != x["line"]], x["unit"])
        jump, came = x["said"][law] - x["said"]["stays"], x["truth"] - x["said"]["stays"]
        if abs(jump) > w:
            came, jump = (came, jump) if jump > 0 else (-came, -jump)
            found.append({"line": x["line"], "kind": x["kind"], "clock": x["clock"], "share": came / jump, "short": came < jump - w, "short_now": came < -1e-9, "past": came > jump + w})
    return found


def forecast(line, rows, q50, q80, clock=TODAY, target=TARGET, law=None, whole=False, halve=False):
    """whole: the law as it stands, also where it foretells a jump larger than the range around it. halve: half the jump, also where it is smaller."""
    law = law or speaks(line.kind, rows, line.id)
    z, s, z0 = say(law, line, clock, target), step(line, clock), line.seen(clock)[-1][1]
    if s is None:                                          # too young: no range can be made (silent() says so)
        return None
    if z is None:                                          # less than five months of it: nobody can name a pace
        law, z = "stays", say("stays", line, clock, target)
    w = width(line.id, line.kind, law, rows, unit(s, line.scale))
    border = abs(say(law, line, clock, TARGET if clock == TODAY else target) - z0) / (q80 * w)      # seen for the half-year, the same for a nearer day
    leap = halve or not whole and border > 1
    if clock == TODAY and target < TARGET:                 # a nearer day is known better, by the root of the time since the newest count (a record: since today)
        start = begins(line, clock)
        w *= math.sqrt(max(at(target) - start, 1 / 365) / (at(TARGET) - start))
    below = above = q80 * w
    if leap:                                               # half of it came in the past: the middle stands there, the near edge at today's value, the far one where it was
        jump, z = z - z0, z0 + LEAP * (z - z0)
        near, far = LEAP * abs(jump), (1 - LEAP) * abs(jump) + q80 * w
        below, above = (near, far) if jump > 0 else (far, near)
    lo80, hi80, lo50, hi50 = z - below, z + above, z - q50 / q80 * below, z + q50 / q80 * above
    if line.best:                                          # a record is never taken back
        clip = lambda v: line.best * max(line.best * v, line.best * z0)
        lo80, hi80, lo50, hi50, z = clip(lo80), clip(hi80), clip(lo50), clip(hi50), clip(z)
    if line.total:
        lo80, hi80, lo50, hi50, z = (max(v, z0) for v in (lo80, hi80, lo50, hi50, z))
    if line.least is not None:
        lo80, lo50 = max(lo80, line.least), max(lo50, line.least)
    v = lambda a: out(a, line.scale)
    return {"law": law, "leap": leap, "border": border, "sides": (below, above), "now": v(z0), "middle": v(z), "half": sorted((v(lo50), v(hi50))), "eighty": sorted((v(lo80), v(hi80))), "width": w, "z": z, "q": (q50, q80), "cases": len([x for x in rows if x["kind"] == line.kind])}


def beyond(line, f, mark):
    """The chance that the line ends above a mark: from its middle and range, with tails a little fatter than a bell."""
    z, m = f["z"], into(mark, line.scale)
    s = f["sides"][m >= z] / 1.476                         # Student's t with five degrees holds 80 of 100 within 1.476; each side of the middle has its own breadth
    x = (z - m) / s
    # its distribution function, in closed form for five degrees
    t = math.atan(x / math.sqrt(5))
    p = 0.5 + (t + math.sin(t) * math.cos(t) * (1 + 2 / 3 * math.cos(t) ** 2)) / math.pi
    sure = 1 / (max(f.get("cases", 0), 8) + 2)             # never surer than the past cases of its kind allow: after fifteen, one in seventeen is left open
    return min(max(p, sure), 1 - sure)


def known(x, p):
    f = next((n for n in EVERY if n in str(x["freq"])), None)
    return day(p["known"]) if p.get("known") else day(p["d"]) + datetime.timedelta(days=LAG.get(f, 0))


def remade(how, x):
    """A monthly line without its seasons: the sum of twelve months, or per cent on a year before. China counts January and February as one."""
    pts = sorted(x["points"], key=lambda p: day(p["d"]))
    if how == "sum12-china":
        pts = [q for p in pts for q in ([{**p, "d": f"{day(p['d']).year}-01-31", "v": p["v"] / 2, "known": str(known(x, p))}, {**p, "v": p["v"] / 2}] if day(p["d"]).month == 2 else [p])]
        how = "sum12"
    out_ = []
    for i, p in enumerate(pts):
        d = day(p["d"])
        if how == "sum12":
            year = [q for q in pts[:i + 1] if 0 <= (d.year - day(q["d"]).year) * 12 + d.month - day(q["d"]).month < 12]
            if len(year) == 12:
                out_.append({"d": str(d), "known": str(max(known(x, q) for q in year)), "v": sum(q["v"] for q in year)})
        else:
            before = [q for q in pts[:i] if (d.year - day(q["d"]).year) * 12 + d.month - day(q["d"]).month == 12]
            if before:
                out_.append({"d": str(d), "known": str(known(x, p)), "v": 100 * (p["v"] / before[-1]["v"] - 1)})
    return out_


def bridged(k, points):
    """A count that was changed on a day, on its new footing: moved by the difference of whoever was counted both ways, on the line's own scale."""
    if "bridge" not in k:
        return points
    move = mean(into(new, k["scale"]) - into(old, k["scale"]) for old, new in k["bridge"]["pairs"])
    return [{**p, "v": out(into(p["v"], k["scale"]) + move, k["scale"])} if day(p["d"]) < day(k["bridge"]["before"]) else p for p in points]


def together(xs):
    """The sum of several lines on the days that all of them have."""
    by = [{day(p["d"]): (p["v"], known(x, p)) for p in x["points"]} for x in xs]
    return [{"d": str(d), "known": str(max(b[d][1] for b in by)), "v": sum(b[d][0] for b in by)} for d in sorted(set.intersection(*(set(b) for b in by)))]


def load():
    kinds = json.loads((HERE / "kinds.json").read_text(encoding="utf-8"))
    raw = {x["id"]: x for p in sorted((HERE / "data").glob("P*.json")) for x in json.loads(p.read_text(encoding="utf-8"))["lines"]}
    home = json.loads(AT_HOME.read_text(encoding="utf-8")) if AT_HOME.exists() else {}
    if not home:
        print("closed.json is not here: bitcoin and the shares of chip makers are left out, and all ranges move a little (PLAN.md, change 32)", file=sys.stderr)
    for i in home:
        raw[i] = {**raw[i], "points": home[i]}
    if missing := [i for i in raw if i not in kinds]:
        sys.exit(f"no kind given in kinds.json: {missing}")
    lines = []
    for i, k in kinds.items():
        if "left_out" in k:
            continue
        if "of" in k:
            x = {"id": i, **{n: k[n] for n in ("name", "unit", "freq")}, "points": together([raw[o] for o in k["of"]])}
        elif i in raw:
            x = {**raw[i], **({"points": remade(k["how"], raw[i])} if "how" in k else {}), **{n: k[n] for n in ("name", "unit", "freq") if n in k}}
        else:
            sys.exit(f"{i}: has a kind but no points")
        if x.get("closed") and i not in home:
            continue
        if len(x["points"]) >= 2:
            lines.append(Line(i, x["name"], k["kind"], k["scale"], x["freq"], bridged(k, x["points"]), k.get("best", 0), x["unit"], k.get("until"), k.get("rests", ""), bool(x.get("closed")), bool(k.get("total")), k.get("least"), k.get("looked")))
    return lines


def report(lines, show=True):
    rows = cases(lines)
    tell = print if show else (lambda *a: None)
    tell(f"{len(lines)} lines, {len(rows)} cases at {len({r['clock'] for r in rows})} clocks\n")
    tell("kind      lines cases " + "".join(f"{l:>9}" for l in LAWS) + "   named      speaks")
    for k in NAMED:
        r = [x for x in rows if x["kind"] == k]
        if r:
            tell(f"{k:<9} {len({x['line'] for x in r}):>5} {len(r):>5} " + "".join(f"{mean(miss(x, l) for x in r):>9.2f}" for l in LAWS) + f"   {NAMED[k]:<10} {speaks(k, rows)}")
    tell("all              " + "".join(f"{mean(miss(x, l) for x in rows):>9.2f}" for l in LAWS))
    named = mean(miss(x, NAMED[x["kind"]]) for x in rows)
    plain = min(mean(miss(x, "stays") for x in rows), mean(miss(x, "goes-on") for x in rows))
    old = [x for x in rows if x["old"]]
    tell(f"\nN1 named laws {named:.3f}, better of the two plain ones {plain:.3f}: {100 * named / plain:.0f} of 100 -> {'stands' if named <= 0.95 * plain else 'falls'}")
    if old:
        o = mean(miss(x, NAMED[x["kind"]]) for x in old) / min(mean(miss(x, "stays") for x in old), mean(miss(x, "goes-on") for x in old))
        tell(f"   on the {len({x['line'] for x in old})} lines that had a year of points at the end of 2023: {100 * o:.0f} of 100")
    a = [x for x in rows if x["kind"] == "ability"]
    if a:
        share, lean = mean(miss(x, "usual") for x in a) / mean(miss(x, "stays") for x in a), mean((x["said"]["usual"] - x["truth"]) / x["step"] for x in a)
        tell(f"N2 ability: usual {100 * share:.0f} of 100 of stays, too high by {lean:+.2f} steps on average -> {'stands' if share <= 0.75 and lean <= 0.5 else 'falls'}")
    q50, q80, n = quantiles(rows)
    last = CLOCKS[-1][0]
    early = [x for x in rows if x["clock"] < last]
    if early and len({x["clock"] for x in early}) > 1:
        e80 = quantiles(early)[1]
        held = [abs(x["said"][law] - x["truth"]) <= e80 * width(x["line"], x["kind"], law, early, x["unit"], root=x["root"]) for x in rows if x["clock"] == last for law in [speaks(x["kind"], early, x["line"])]]
        tell(f"N3 was judged by the first way of making ranges (first-run.txt): 81 of 100, stands. The ranges of today, made on 30 June 2026, held {100 * mean(held):.0f} of 100 ({len(held)} lines)")
    tell(f"ranges: {q50:.2f} and {q80:.2f} widths hold 50 and 80 of 100 ({n} cases)")
    if big := leaps(rows, q50, q80):
        part = sorted(b["share"] for b in big)
        pick = lambda q: part[min(len(part) - 1, max(0, math.ceil(q * len(part)) - 1))]
        tell(f"jumps larger than the range around them: {len(big)} cases of {len({b['line'] for b in big})} lines; of such a jump came {pick(.1):.2f} {pick(.25):.2f} {statistics.median(part):.2f} {pick(.75):.2f} {pick(.9):.2f} (10, 25, 50, 75, 90 of 100)\n"
             f"   the law as it stands ended short of its near edge in {100 * mean(b['short'] for b in big):.0f} of 100, with half the jump in {100 * mean(b['short_now'] for b in big):.0f}; beyond the far edge {100 * mean(b['past'] for b in big):.0f}\n")
    return rows, q50, q80


def main():
    lines = load()
    rows, q50, q80 = report(lines)
    short = lambda v: f"{v:,.3g}" if abs(v) < 1000 else f"{v:,.0f}"
    for x in lines:
        if why := silent(x):
            print(f"{x.id:<28} no forecast: {why}")
            continue
        f = forecast(x, rows, q50, q80)
        if f:
            print(f"{x.id:<28} {f['law']:<8} {short(f['now']):>9} -> {short(f['middle']):>9}   ({short(f['eighty'][0])} to {short(f['eighty'][1])}) {x.unit}")


def made_up():
    """Lines whose law is known: the right law must win, the ranges must hold."""
    import random
    rng = random.Random(28)
    months = [datetime.date(y, m, 28) for y in range(2021, 2027) for m in range(1, 13) if datetime.date(y, m, 28) < datetime.date(2026, 11, 30)]
    lines = []
    for i in range(12):
        a, g, s = rng.uniform(1, 5), rng.uniform(0.3, 1.2), 0.02
        lines.append(Line(f"steady-{i}", "", "cheaper", "log", "month", [{"d": str(d), "v": math.exp(a + g * (at(d) - 2021) + rng.gauss(0, s))} for d in months]))
        w, walk = rng.uniform(1, 5), []
        for d in months:
            w += rng.gauss(0, 0.05)
            walk.append({"d": str(d), "v": math.exp(w)})
        lines.append(Line(f"walk-{i}", "", "price", "log", "month", walk))
        lines.append(Line(f"noise-{i}", "", "count", "log", "month", [{"d": str(d), "v": math.exp(4 + rng.gauss(0, 0.3))} for d in months]))
        z, rec = 0.0, []
        for d in months:
            if rng.random() < 0.35:
                z = max(z, 1.4 * (at(d) - 2021) + rng.gauss(0, 0.25))
            rec.append({"d": str(d), "v": math.exp(z)})
        lines.append(Line(f"record-{i}", "", "ability", "log", "by model", rec, best=1))
    rows, q50, q80 = report(lines)
    by = lambda k, l: mean(miss(x, l) for x in rows if x["kind"] == k)
    assert by("cheaper", "usual") < 0.4 * by("cheaper", "stays"), "a steady line must be foretold by its usual pace"
    assert by("price", "stays") < by("price", "goes-on"), "a walk must be foretold by standing still"
    assert by("count", "level") < 0.85 * by("count", "stays"), "noise must be foretold by its middle"
    assert by("ability", "usual") < 0.7 * by("ability", "stays"), "records that come at a pace must be foretold by it"
    x = lines[0]
    f = forecast(x, rows, q50, q80)
    assert f["eighty"][0] <= f["half"][0] <= f["middle"] <= f["half"][1] <= f["eighty"][1]
    assert abs(beyond(x, f, f["middle"]) - 0.5) < 1e-9 and abs(beyond(x, f, f["eighty"][1]) - 0.1) < 0.002, "the chance and the range must say the same"
    for sign in (1, -1):                                   # a jump larger than its range, up and down
        j = Line("jump", "", "cheaper", "log", "month", [{"d": str(d), "v": math.exp(sign * 1.5 * (at(d) - 2021))} for d in months])
        f, g = forecast(j, rows, q50, q80), forecast(j, rows, q50, q80, whole=True)
        assert f["leap"] and not g["leap"] and abs(math.log(f["middle"] / f["now"]) - LEAP * math.log(g["middle"] / g["now"])) < 1e-9, "half of the jump"
        near, far = (0, 1) if sign > 0 else (1, 0)
        assert abs(f["eighty"][near] / f["now"] - 1) < 1e-9 and abs(f["eighty"][far] / g["eighty"][far] - 1) < 1e-9, "from today's value to the far edge as it was"
        assert abs(beyond(j, f, f["now"]) - (0.9 if sign > 0 else 0.1)) < 0.002 and abs(beyond(j, f, f["eighty"][1]) - 0.1) < 0.002
    assert day("2026-Q3") == datetime.date(2026, 9, 30) and day("2026-02") == datetime.date(2026, 2, 28) and day("2025") == datetime.date(2025, 12, 31)
    m = {"freq": "month", "points": [{"d": f"{2024 + i // 12}-{i % 12 + 1:02d}", "v": 1 + i} for i in range(24)]}
    assert len(remade("sum12", m)) == 13 and remade("sum12", m)[0]["v"] == 78 and remade("yoy", m)[0]["v"] == 1200, "twelve months, and a year before"
    assert together([m, m])[3] == {"d": "2024-04-30", "known": "2024-06-09", "v": 8}
    b = bridged({"scale": "share", "bridge": {"before": "2026-09-01", "pairs": [[31.43, 44.3]]}}, [{"d": "2026-07-24", "v": 31.43}, {"d": "2026-09-22", "v": 48.7}])
    assert abs(b[0]["v"] - 44.3) < 1e-9 and b[1]["v"] == 48.7, "what was counted both ways joins the two ways"
    ended = Line("ended", "", "score", "share", "by model", [{"d": "2025-01-31", "v": 10}, {"d": "2025-04-30", "v": 20}], best=1, until="2025-05-31")
    assert ended.truth(datetime.date(2025, 5, 1)) is not None and ended.truth(datetime.date(2025, 6, 30)) is None and silent(ended), "no truth after a count has ended"
    none = Line("none", "", "count", "log", "month", [{"d": "2025-07-31", "v": 8}, {"d": "2025-08-31", "v": 0}])
    assert abs(out(none.rows[1][1], "log") - 4) < 1e-9, "a month with nothing has no logarithm"
    late = Line("late", "", "money", "log", "quarter", [{"d": "2025-03-31", "v": 1}, {"d": "2025-06-30", "v": 2, "known": "2025-08-01"}])
    assert len(late.seen(datetime.date(2025, 7, 1))) == 1, "nothing may be seen before it was known"
    print("made-up lines: every law wins where it should, nothing is seen too early")


if __name__ == "__main__":
    if "--try" in sys.argv:
        made_up()
    elif "--line" in sys.argv:
        lines = load()
        rows, q50, q80 = report(lines, show=False)
        x = next(l for l in lines if l.id == sys.argv[sys.argv.index("--line") + 1])
        for t, z in x.seen(TODAY):
            print(f"  {t:.2f}  {out(z, x.scale):,.4g}")
        print({law: round(out(v, x.scale), 3) for law in LAWS if (v := say(law, x, TODAY, TARGET)) is not None}, forecast(x, rows, q50, q80))
    else:
        main()
