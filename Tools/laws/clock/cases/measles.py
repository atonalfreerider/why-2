"""Measles in England and Wales, 1948 to 1966. t = steps of two weeks from the first report of 1948."""
import datetime
import functools
import json
import pathlib

import numpy as np

import fits
from clock import law

SOURCES = [dict(what="weekly reports of measles, England and Wales, 1948 to 1966",
                source="the Registrar General's weekly reports, entered by hand by various people and kept by B. Bolker, McMaster University; "
                       "1948 to 1957 look read off drawings (see NOTE)",
                url="https://math.mcmaster.ca/~bolker/measdata.html", licence="bare counts of official reports; no licence stated on the page",
                read="2026-12-27"),
           dict(what="live births by month of occurrence, England and Wales, 1948 to 1966",
                source="Office for National Statistics, birth summary tables 2022, table 4",
                url="https://www.ons.gov.uk/peoplepopulationandcommunity/birthsdeathsandmarriages/livebirths/datasets/birthsummarytables",
                licence="Open Government Licence v3.0", read="2026-12-27"),
           dict(what="notifications of measles by year, to hold the weekly file against", source="UK Health Security Agency, gov.uk",
                url="https://www.gov.uk/government/publications/measles-historic-confirmed-cases-notifications-and-deaths",
                licence="Open Government Licence v3.0", read="2026-12-27"),
           dict(what="weekly reports of 954 towns, 1944 to 1964: only looked at to test the weekly file, nothing of it is kept here",
                source="Lau and others, Nature Ecology and Evolution, 2020, raw data", url="https://github.com/msylau/measles_competing_risks",
                licence="none stated", read="2026-12-27")]
CHANGES = [dict(what="the record is 1948 to 1966, not 1944 to 1966, so the sixth year, and the first clock, is 1953",
                why="the open national weekly table found begins in 1948", seen_score=False),
           dict(what="one-year-ago, 52 steps ahead: the newest same date that is known, which is two years before",
                why="one year before the date asked for lies after the clock", seen_score=False),
           dict(what="what the recipe leaves open: one share of reported cases for all years (the straight line of all born against all reported); births "
                     "after the last full month at the pace of the last twelve; no more can fall ill than can catch it (this never came into play)",
                why="the plan gives only the formula from one step to the next", seen_score=False),
           dict(what="1950 is put right: the week of 18 March from 1,723 to 7,165, then all 52 weeks times 0.78, so that they add up to the official count",
                why="the source has 465,795 cases in 1950, gov.uk 367,725; all other years lie within 7 of 100 of the official count. In 1950 the file stands "
                    "about 1.55 times as high as the sum over 954 towns, week for week, in the other years 1.15 to 1.37 times; on 18 March 0.37 times "
                    "(19 steps of the drawing for 79). Decided on this evidence before its effect was worked out. The effect: births-and-school misses "
                    "by 0.449 (before 0.476) and passes two-years-ago (0.458, as before)", seen_score=True)]

NOTE = ("The two best laws are a draw: leave out one clock and their order can turn. births-and-school is far ahead in 1953 to 1955 (0.28 against 0.76) and "
        "behind afterwards (0.50 against 0.37): its recipe lets the newborn catch it at once, but children catch it at school, and births rose from 1956 on. "
        "The plan's exponent 0.97 was learned in 2000 from this same record, the years after the clocks included; fitted before each clock (0.97 to 0.99) "
        "this law would miss by 0.49 and lose. On the sum over 954 towns from 1944 on, with the first clock in 1949, two-years-ago is clearly nearer "
        "(0.46 against 0.67). The numbers of 1948 to 1957 are multiples of one step a year (28 to 133 cases), as read off a drawing.")

DATA = json.loads((pathlib.Path(__file__).resolve().parent / "data/measles.json").read_text(encoding="utf-8"))
FIRST = datetime.date.fromisoformat(DATA["first_week_ending"])
YEAR = 26                                                                              # steps of two weeks


def step_of(day):
    """The step (a number with a fraction) that ends on this day; step 0 ends with the second report."""
    return ((day - FIRST).days - 7) / 14


def weekly():
    """The weekly reports with 1950 put right (see CHANGES): first the one week that is a digit short, then the whole year to its official count."""
    w = list(DATA["weekly_cases"])
    day = [FIRST + datetime.timedelta(days=7 * k) for k in range(len(w))]
    slip = day.index(datetime.date(1950, 3, 18))
    assert w[slip] == 1723                                                             # if not, the source has been mended and this has to go
    w[slip] = 7165                                                                     # 79 steps of the drawing (90.69 cases each), not 19
    year = [k for k, d in enumerate(day) if d.year == 1950]
    share = DATA["notified_by_year"]["1950"] / sum(w[k] for k in year)
    for k in year:
        w[k] = round(w[k] * share)
    return w


def data():
    w = weekly()
    cases = [(t, w[2 * t] + w[2 * t + 1]) for t in range(len(w) // 2)]                 # the odd last week is dropped
    births = []
    for y, months in sorted(DATA["monthly_births"].items()):
        for m, n in enumerate(months, 1):
            end = datetime.date(int(y) + m // 12, m % 12 + 1, 1) - datetime.timedelta(days=1)
            births.append((step_of(end), n))                                           # a month is known when it is over
    calendar = []
    for t in range(len(cases) + 2 * YEAR + 1):                                         # the middle of the step, as a share of its year: can be reckoned
        d = FIRST + datetime.timedelta(days=14 * t)
        calendar.append((t, int((d.timetuple().tm_yday - 1) / 366 * YEAR)))
    return {"main": cases, "births": births, "sure:calendar": calendar}


def runs(lines, plan):
    last = int(lines["main"][-1][0])
    return [("main", c) for c in range(5 * YEAR, last + 1, YEAR)]


def same_date(known, to, years):
    while to - years * YEAR > known.clock:
        years += 1
    return known.main[int(to) - years * YEAR][1]                                       # step t stands at place t


@law("two-years-ago")
def two_years_ago(known, to):
    return same_date(known, to, 2)


@law("one-year-ago")
def one_year_ago(known, to):
    return same_date(known, to, 1)


def born_by(births, steps):
    """All born since the start of 1948 up to the end of each step; after the last month that is over, at the pace of the last twelve."""
    ends = [step_of(datetime.date(1947, 12, 31))] + [t for t, _ in births]
    total = np.concatenate([[0.0], np.cumsum([n for _, n in births])])
    pace = sum(n for _, n in births[-12:]) / (ends[-1] - ends[-13])
    steps = np.asarray(steps, float)
    return np.where(steps <= ends[-1], np.interp(steps, ends, total), total[-1] + pace * (steps - ends[-1]))


EXPONENT = 0.97                                                                        # as the plan gives it; it knows the years after the clocks (NOTE)


@functools.lru_cache(maxsize=None)
def fitted(name, clock, cases, births, season):
    """The susceptible-infected law of Finkenstädt and Grenfell (2000), all from before the clock.
    One straight line of all born against all reported gives the share that is reported (1 / slope) and, in what is left over, how far those who can
    still catch it stand above or below their mean. The mean itself is looked for on a fixed grid, the 26 shares b for each by least squares."""
    cases = np.array(cases, float)
    born = born_by(births, np.arange(len(cases)))
    reported = np.cumsum(cases)
    a, slope = fits.straight(reported, born)
    over = born - a - slope * reported                                                 # Z
    true = cases * slope
    y = np.log(true[1:]) - EXPONENT * np.log(true[:-1])
    season = np.array(season)[:len(y)]
    one = np.eye(YEAR)[season]
    in_each = np.maximum(one.sum(0), 1)
    yearly = float(born[-1] / (len(cases) / YEAR))
    best = None
    for mean in -over.min() + yearly * np.geomspace(0.01, 30, 600):
        rest = y - np.log(mean + over[:-1])
        logb = (rest @ one) / in_each
        miss = float(((rest - logb[season]) ** 2).sum())
        if best is None or miss < best[0]:
            best = (miss, float(mean), logb)
    _, mean, logb = best
    return slope, mean + float(over[-1]), float(true[-1]), tuple(np.exp(logb))


@law("births-and-school")
def births_and_school(known, to):
    calendar = [s for _, s in known.lines["sure:calendar"]]
    births = tuple(known.lines["births"])
    now = int(known.clock)
    slope, S, I, b = fitted(known.name, known.clock, tuple(x for _, x in known.main), births, tuple(calendar[:now + 1]))
    born = born_by(births, np.arange(now, int(to) + 1))
    for k, t in enumerate(range(now, int(to))):
        I = min(b[calendar[t]] * S * I ** EXPONENT, S)                                 # no more can fall ill than can catch it
        S = max(S + born[k + 1] - born[k] - I, 1.0)
    return float(I / slope)
