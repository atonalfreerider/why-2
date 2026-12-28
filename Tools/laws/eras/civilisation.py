"""Farms, cities, states.

Numbers that somebody fitted stand as defaults, each with a word on who fitted it to what. Every number a curve shows as
measured comes from a page named in civilisation.json or in the curve itself, read on 27 December 2026.
"""
import numpy as np

from core import *


# ---------------------------------------------------------------------------------------------- farming-wave
# Forest people who still farmed by hand (Majangir, Ethiopia): how far from their parents people settle, and how often.
# Taken by Isern and Fort (2019) as the mobility of the first Bantu farmers.
MOVES = (0.40, 0.17, 0.17, 0.26)
KM = (2.4, 14.5, 36.2, 60.4)


@law("farming-wave")
def front_speed(a=0.028, T=29.0, share=MOVES, km=KM):
    """Speed (km a year) of a wave of settlers (Fort's form of Fisher and Skellam, with the generation gap).

    a  growth of a farming people on empty land, a year. 0.023 to 0.033, fitted by Isern and others (2008) to farming
       colonists of the last centuries, not to any Neolithic date.
    T  years between one generation and the next (23 to 35).
    share, km  how many settle how far from where they were born (Majangir).
    """
    best = inf
    for l in logspace(1e-3, 1.0, 250):
        s = sum(p * float(np.i0(l * r)) for p, r in zip(share, km))
        best = min(best, (a * T + log(s)) / (l * T))
    return best


@check("farming-wave")
def bantu():
    return front_speed()


FRONT = {}                     # speeds worked out already, so that turning a number does not search for the same ones again


def _speed(a, far=1):
    """The front when everybody settles `far` times as far as counted: a front `far` times as fast, for time stays as it is."""
    if a not in FRONT:
        FRONT[a] = front_speed(a)
    return far * FRONT[a]


@curve("farming-wave", turn=dict(name="how far off children settle", unit="times as far as counted",
                                 values=(0.6, 0.8, 1, 1.25, 1.5), start=1,
                                 tell=lambda far: ("time for farming to cross 3,000 km", 3000 / _speed(0.028, far), "years")))
def farming_speeds(far=1):
    return dict(x="growth of the farming people", xunit="% a year", y="speed of the front", yunit="km a year",
                line=[(100 * a, _speed(a, far)) for a in linspace(0.005, 0.05, 20)],
                points=[(2.8, 1.885), (2.8, 0.93)],
                source="Isern and Fort 2019, PLOS ONE: southern and eastern Bantu routes, midpoints of their ranges")


# ---------------------------------------------------------------------------------------------- malthus
@law("malthus")
def wage_ratio(people_before, people_after, not_labour=0.451):
    """By how many times the wage changes when the people change and land and tools stay.

    not_labour  the share of income that does not go to work. 0.451 is Clark's (2009) own figure for England in the
                1340s (wages took 0.549), worked out from rents and returns.
    """
    return (people_before / people_after) ** not_labour


@check("malthus")
def after_the_plague():
    # England, millions, 1348 and 1450, counted from manors (Broadberry and others 2010, table 16). Not Clark's own count: he
    # worked it out partly from wages, which are the thing to be foretold.
    return wage_ratio(4.81, 1.90)


@curve("malthus", turn=dict(name="part of all income that is not pay for work", unit="of 100", values=(20, 30, 45.1, 60, 70), start=45.1,
                            tell=lambda s: ("the wage once half of the people have died", wage_ratio(2, 1, s / 100), "times the old")))
def wages_and_people(s=45.1):
    # (people, real wage) of England by decade from Clark's tables, both divided by the values of the 1340s
    seen = [(5.32, 41.9), (5.61, 36.6), (4.39, 47.1), (3.54, 61.8), (2.81, 82.3), (2.64, 81.6), (2.28, 96.6), (2.56, 84.3),
            (3.24, 59.1), (4.40, 49.5)]
    return dict(x="people, 1340s = 1", xunit="times", y="real wage, 1340s = 1", yunit="times",
                line=[(n, wage_ratio(1.0, n, s / 100)) for n in linspace(0.45, 1.4, 40)],
                points=[(round(n / 4.39, 3), round(w / 47.1, 3)) for n, w in seen],
                guess=True, source="Clark 2009, macroeconomic aggregates for England, tables 7, 28 (1300-1600; his people before 1540 lean on wages)")


# ---------------------------------------------------------------------------------------------- people-make-ideas
@law("people-make-ideas")
def growth_percent(billions, g=0.524, c0=-0.00226):
    """Growth of the world's people, % a year, from their number in billions.

    g, c0  fitted by Kremer (1993), table II column 1, to 37 estimates from one million BC to 1990.
    """
    return c0 + g * billions


@check("people-make-ideas")
def growth_2024():
    return growth_percent(8.142)                    # World Bank: 8,142 million people in 2024


@curve("people-make-ideas")
def growth_against_people():
    seen = [(0.17, 0.056), (0.265, 0.189), (0.425, 0.249), (0.9, 0.575), (1.625, 0.831), (2.516, 1.82), (3.693, 1.86),
            (8.142, 0.962)]
    return dict(x="people in the world", xunit="billion", y="growth", yunit="% a year",
                line=[(n, growth_percent(n)) for n in linspace(0.1, 8.5, 40)],
                points=seen, guess=True, source="Kremer 1993, table I (1 AD to 1970); World Bank (2024)")


# ---------------------------------------------------------------------------------------------- doomsday-growth
@law("doomsday-growth")
def people(t, K=1.79e11, t0=2026.87, k=0.99):
    """Number of people in year t by von Foerster, Mora and Amiot.

    K = (1.79 +- 0.14)e11, t0 = 2026.87 +- 5.50, k = 0.990 +- 0.009: fitted by them (1960) to 24 estimates of the world's
    people from the year 0 to 1958.
    """
    return K / (t0 - t) ** k if t < t0 else inf


@check("doomsday-growth")
def people_2025():
    return people(2025.5) / 1e9


@curve("doomsday-growth")
def toward_the_wall():
    seen = [(1000, 0.265), (1500, 0.425), (1800, 0.9), (1900, 1.625), (1950, 2.516), (1975, 4.062), (1990, 5.333),
            (2025, 8.216)]
    years = linspace(1000, 1900, 20) + linspace(1920, 2020, 20) + [2022, 2024, 2025, 2026, 2026.5]
    return dict(x="year", xunit="", y="people", yunit="billion", logy=True,
                line=[(t, people(t) / 1e9) for t in years], points=seen,
                guess=True, source="Kremer 1993, table I (to 1950 and 1990); World Bank (1975, 2025)")


# ---------------------------------------------------------------------------------------------- city-scaling
@law("city-scaling")
def output(N, beta=1 + 1 / 6, Y0=1.0):
    """What a settlement of N people makes. beta = 7/6 is Bettencourt's (2013) value from a theory of streets and meetings,
    not a fit; infrastructure and ground go with the power 5/6."""
    return Y0 * N ** beta


@check("city-scaling")
def mexico_houses():
    return log(output(2000) / output(1000)) / log(2)


@curve("city-scaling", turn=dict(name="how steeply it grows with people (the power)", unit="", values=(3 / 4, 5 / 6, 1, 7 / 6, 4 / 3), start=7 / 6,
                                 tell=lambda b: ("made or built for each head, in a town ten times as large", output(10, b) / 10, "times as much")))
def output_by_size(b=7 / 6):
    return dict(x="people", xunit="", y="made or built, against a town of 1,000", yunit="times", logx=True, logy=True,
                line=[(n, output(n, b) / output(1000, b)) for n in logspace(100, 1e7, 30)])


# ---------------------------------------------------------------------------------------------- city-ranks
@law("city-ranks")
def city_size(rank, largest, alpha=1.0):
    """People in the city of a given rank. alpha = 1 is Zipf's rule."""
    return largest / rank ** (1 / alpha)


@check("city-ranks")
def zipf_exponent():
    return log(10) / log(city_size(1, 1e7) / city_size(10, 1e7))


@curve("city-ranks", turn=dict(name="how even the cities are (1: Zipf's rule)", unit="", values=(0.8, 0.9, 1, 1.1, 1.25), start=1,
                               tell=lambda a: ("the tenth city, if the largest has ten million", city_size(10, 1e7, a), "people")))
def rank_and_size(a=1):
    return dict(x="rank of the city", xunit="", y="size, largest = 1", yunit="share", logx=True, logy=True,
                line=[(r, city_size(r, 1.0, a)) for r in logspace(1, 1000, 30)])


# ---------------------------------------------------------------------------------------------- chain-of-command
@law("chain-of-command")
def levels(N, span=3.77):
    """Levels above one person when each level holds `span` units of the level below.

    span  3.77 (3.68 to 3.86) is the ratio between the sizes of nested groups that Hamilton and others (2007) fitted to
          339 societies of hunters and gatherers. No army went into it.
    """
    return log(N) / log(span)


@check("chain-of-command")
def field_army():
    return levels(1e5)


@curve("chain-of-command", turn=dict(name="how many units each boss leads", unit="", values=(2, 3, 3.77, 5, 10), start=3.77,
                                     tell=lambda s: ("levels above one person in a body of a million", levels(1e6, s), "")))
def ranks_and_heads(span=3.77):
    seen = [(10, 1), (40, 2), (175, 3), (700, 4), (1500, 5), (4500, 6), (15000, 7), (30000, 8), (100000, 9)]
    return dict(x="people in the unit", xunit="", y="levels above one of them", yunit="levels", logx=True,
                line=[(n, levels(n, span)) for n in logspace(5, 1e6, 30)], points=seen,
                source="US Army unit sizes, late 20th century (VA table, unit_size)")


# ---------------------------------------------------------------------------------------------- empire-lifetime
@law("empire-lifetime")
def still_standing(t, mean=220.0):
    """Chance that an empire lasts more than t years, if the risk of falling is the same at every age.

    mean  220 years, fitted by Arbesman (2011) to 41 empires from 3000 BC to 600 AD (Taagepera's list).
    """
    return exp(-t / mean)


@check("empire-lifetime")
def mean_life():
    return integrate(still_standing, 0, 6000, 4000)


@curve("empire-lifetime", turn=dict(name="mean lifetime of an empire", unit="years", values=(150, 180, 220, 300, 400), start=220,
                                    tell=lambda mean: ("still standing after 500 years",
                                                       100 * still_standing(500, mean), "of 100 empires")))
def survivors(mean=220):
    return dict(x="age of the empire", xunit="years", y="still standing", yunit="share",
                line=[(t, still_standing(t, mean)) for t in linspace(0, 1000, 41)],
                points=[(210, 0.5)], source="Ciliberti 2025, Cliodynamics: median of 168 empires")


# ---------------------------------------------------------------------------------------------- empire-cycles
@law("empire-cycles")
def stress(M, E, S):
    """Turchin's and Goldstone's political stress: need of the many, times crowding of the elites, times weakness of the
    state. Each is an index made from records; the product has no unit and no threshold."""
    return M * E * S


def next_peak(last_peak, beat=50.0):
    """The next burst of political violence, if the beat of two generations goes on. beat = 50 years, fitted by Turchin
    (2012) to the peaks of about 1870, 1920 and 1970 in the United States."""
    return last_peak + beat


@check("empire-cycles")
def american_beat():
    return next_peak(1970) - 1970


# ---------------------------------------------------------------------------------------------- lanchester
@law("lanchester")
def left_over(x0, y0, r_over_b=1.0, power=2.0):
    """How many of the larger side are left when the smaller side is gone.

    power 2 is Lanchester's square law (all can reach all), power 1 his linear law (duels). r_over_b is how much deadlier
    one y is than one x.
    """
    rest = x0 ** power - r_over_b * y0 ** power
    return max(rest, 0.0) ** (1 / power)


def strength(n, power=2.0):
    return n ** power


@check("lanchester")
def ant_power():
    return log(strength(200) / strength(100)) / log(2)


@curve("lanchester", turn=dict(name="each enemy, against each of one's own", unit="times as deadly", values=(0.25, 0.5, 1, 2, 4), start=1,
                               tell=lambda r: ("an even match for 1,000 of one's own", 1000 / sqrt(r), "enemies")))
def square_against_linear(r=1):
    return dict(x="enemy at the start (own side 1000)", xunit="", y="own side left", yunit="",
                line=[(n, left_over(1000, n, r)) for n in linspace(0, min(1000, 1000 / sqrt(r)), 51)])


# ---------------------------------------------------------------------------------------------- war-sizes
@law("war-sizes")
def share_at_least(deaths, alpha=1.53, smallest=7061):
    """Share of wars (of those with at least `smallest` battle deaths) that kill at least `deaths`.

    alpha 1.53 +- 0.07 and smallest 7,061: fitted by Clauset (2018) to wars between states, 1823 to 2003. Richardson
    proposed the form from his own list.
    """
    return min(1.0, (deaths / smallest) ** (1 - alpha))


@check("war-sizes")
def density_power():
    return 1 - log(share_at_least(1e7) / share_at_least(1e6)) / log(10)


# said as what it means: with the power 1.53 a war of ten times the dead is 10^0.53 = 3.39 times as rare
RARER = {round(10 ** (a - 1), 2): a for a in (1.4, 1.46, 1.53, 1.6, 1.67)}


@curve("war-sizes", turn=dict(name="how much rarer wars of ten times the dead are", unit="times", values=tuple(RARER), start=3.39,
                              tell=lambda rarer: ("wars of 7,000 dead or more that reach ten million", 100 * share_at_least(1e7, RARER[rarer]), "of 100")))
def war_tail(rarer=3.39):
    return dict(x="battle deaths", xunit="", y="share of wars at least so large", yunit="share", logx=True, logy=True,
                line=[(d, share_at_least(d, RARER[rarer])) for d in logspace(7061, 1e8, 30)])


# ---------------------------------------------------------------------------------------------- arms-race
# World Bank / SIPRI military spending, billion US$ of each year, 1995 to 2025 (India, Pakistan)
INDIA = (9.75, 9.90, 11.46, 11.92, 13.90, 14.29, 14.60, 14.75, 16.33, 20.24, 23.07, 23.95, 28.25, 33.00, 38.72, 46.09, 49.63,
         47.22, 47.40, 50.91, 51.30, 56.64, 64.64, 66.23, 71.43, 72.82, 76.25, 79.89, 82.26, 85.60, 92.06)
PAKISTAN = (3.67, 3.55, 3.32, 3.22, 3.08, 2.97, 2.84, 3.27, 3.72, 4.13, 4.59, 4.97, 5.34, 5.23, 5.27, 5.97, 6.95,
            7.48, 7.66, 8.68, 9.51, 10.01, 11.34, 11.54, 10.23, 10.24, 11.62, 10.34, 8.63, 10.30, 11.87)


@law("arms-race")
def arms(x, y, years, mine=(3.0893, 1.10677, -0.79583), theirs=(0.015413, 0.030484, 0.89069)):
    """Richardson's two sides, one year at a time: next = constant + a * own + b * other.

    mine (India) and theirs (Pakistan): (constant, weight of India, weight of Pakistan), fitted for this book by least
    squares to the World Bank / SIPRI figures of 1995 to 2015. Pakistan's weight on India came out below nought, and India's
    own weight above one, which is not what Richardson's story says.
    """
    for _ in range(int(years)):
        x, y = mine[0] + mine[1] * x + mine[2] * y, theirs[0] + theirs[1] * x + theirs[2] * y
    return x, y


@check("arms-race")
def india_2025():
    return arms(INDIA[20], PAKISTAN[20], 10)[0]      # from the state of 2015, ten years ahead


@curve("arms-race")
def forecast_and_spending():
    both = [(2015 + n, *arms(INDIA[20], PAKISTAN[20], n)) for n in range(0, 11)]
    return dict(x="year", xunit="", y="arms spending (counted: India's)", yunit="billion US$", logy=True, names=("India", "Pakistan"),
                line=[(t, x) for t, x, _ in both], second=[(t, y) for t, _, y in both],
                points=[(1995 + i, v) for i, v in enumerate(INDIA)], source="World Bank (SIPRI), MS.MIL.XPND.CD")


# ---------------------------------------------------------------------------------------------- moral-equilibrium
@law("moral-equilibrium")
def patience_needed(T, R, P):
    """The least chance of meeting again at which keeping one's word can pay (against 'once cheated, never again').

    T  gain from cheating a partner who trusts, R gain when both keep their word, P gain when both cheat.
    """
    return (T - R) / (T - P)


@check("moral-equilibrium")
def when_it_cannot_pay():
    delta = 0.5                                      # Dal Bo and Frechette: T 50, R 32, P 25, chance of going on 1/2
    return 0.0 if delta < patience_needed(50, 32, 25) else 100.0


@curve("moral-equilibrium", turn=dict(name="gain from cheating one who trusts", unit="points", values=(50, 55, 60, 70, 80), start=50,
                                      tell=lambda T: ("chance of meeting again that is needed where both gain 40",
                                                      100 * patience_needed(T, 40, 25), "of 100")))
def threshold_by_reward(T=50):
    return dict(x="gain when both keep their word (25 when both cheat)", xunit="points",
                y="chance of meeting again that is needed", yunit="share",
                line=[(r, patience_needed(T, r, 25)) for r in linspace(26, 49, 24)])


# ---------------------------------------------------------------------------------------------- inequality-frontier
@law("inequality-frontier")
def gini(mean_over_need, taken=0.768):
    """Gini (0 to 100) of a society whose mean income is `mean_over_need` times what one needs to live, when its rulers take
    the share `taken` of the most that could be taken. taken = 1 is the frontier itself.

    taken  0.768, the average of 28 old societies in Milanovic, Lindert and Williamson (2011); the Aztecs are not among them.
    """
    return 100 * taken * (mean_over_need - 1) / mean_over_need


@check("inequality-frontier")
def aztec():
    return gini(690 / 300)                           # mean income 690 against need 300 (1990 dollars), Alfani and Carballo


@curve("inequality-frontier", turn=dict(name="part the rulers take of all that can be taken", unit="of 100", values=(20, 40, 60, 80, 100), start=100,
                                        tell=lambda part: ("Gini of the Aztecs (50 was found)", gini(690 / 300, part / 100), "")))
def frontier(part=100):
    # all 28 old societies of table 2 in its order (Gini2, or Gini1 where there is only that), then the Aztecs
    seen = [(2.1, 39.4), (1.8, 41.1), (2.1, 36.7), (3.3, 46.1), (3.8, 56.0), (4.7, 45.0), (6.8, 61.1), (1.8, 48.9), (2.5, 52.5),
            (5.9, 45.9), (3.8, 55.9), (2.5, 63.5), (6.7, 51.5), (1.8, 33.5), (6.0, 57.0), (2.2, 28.4), (4.3, 63.7), (2.4, 43.3),
            (2.2, 42.2), (2.2, 39.7), (1.8, 24.5), (2.3, 57.1), (3.1, 39.5), (1.5, 33.2), (3.0, 32.1), (1.9, 46.2), (2.6, 48.5),
            (2.1, 49.7), (2.3, 50.4)]
    return dict(x="mean income, in times what one needs to live", xunit="times", y="Gini (0 all alike, 100 one has all)", yunit="of 100",
                line=[(a, gini(a, part / 100)) for a in linspace(1.05, 7.0, 40)], points=seen,
                guess=True, source="Milanovic, Lindert, Williamson 2011, table 2 (measured Ginis); Aztecs: Alfani and Carballo 2023")


# ---------------------------------------------------------------------------------------------- one-complexity
TURCHIN = 77.2      # % of variance in the first component: Turchin and others (2018), 414 societies of the Seshat databank


@law("one-complexity")
def first_share(eigenvalues):
    """Share (%) of all differences that one combined number holds: the largest eigenvalue over their sum."""
    return 100 * max(eigenvalues) / sum(eigenvalues)


@check("one-complexity")
def seshat_share():
    return first_share([TURCHIN, 100 - TURCHIN])


# ---------------------------------------------------------------------------------------------- one-for-all
@law("one-for-all")
def pairwise_against_common(n, join=1.0, deal=1.0):
    """How many times dearer it is to arrange every pair than to have each party join one common rule. Above 1 the common
    rule pays, which is the same as n > 1 + 2 join / deal.

    n     parties (peoples, currencies, tongues)
    join  cost to one party of joining the common rule, once
    deal  cost of arranging one pair, once
    Nothing is fitted: n (n - 1) / 2 pairs, each at `deal`, against n parties, each at `join`.
    """
    return deal * n * (n - 1) / 2 / (join * n)


@check("one-for-all")
def trades_through_one_money():
    # Currencies: a market against the common money costs about as much to run as a market between any other two, so
    # join = deal and the common money pays from four currencies on. n = 193 (one for each member state of the United
    # Nations) only says "far more than four"; the answer is the same for any n above 3. If it pays, every trade goes over
    # the common money (100 of 100); if not, the common money is in 2 of every n pairs.
    n = 193
    return 100.0 if pairwise_against_common(n) > 1 else 100.0 * 2 / n


@curve("one-for-all", turn=dict(name="what it costs a party to join the one rule", unit="deals", values=(0.5, 1, 2, 5, 20), start=1,
                                tell=lambda j: ("parties from which the one rule saves work", floor(1 + 2 * j) + 1, "")))
def pairs_and_treaties(j=1):
    n_from_to = logspace(3, 1000, 30)
    return dict(x="parties", xunit="", y="work to arrange it all", yunit="deals", logx=True, logy=True,
                names=("a deal for each pair", "one rule for all"),
                line=[(n, n * (n - 1) / 2) for n in n_from_to], second=[(n, j * n) for n in n_from_to],
                points=[(193, 2500)],
                source="Investment treaties between two states in force about 2008, more than 2,500 (Dolzer and Schreuer 2008, "
                       "as given by Wikipedia, Bilateral investment treaty); 193 states of the United Nations")


# ---------------------------------------------------------------------------------------------- what-is-copied
# Chivalry and hero tales written by hand in six languages of medieval Europe (Kestemont and others 2022, table 1):
# tales known today, manuscripts that hold them, estimated share of all tales that still exist.
SIX = {"Dutch": (75, 167, 0.492), "English": (69, 176, 0.386), "French": (222, 1473, 0.535), "German": (128, 1088, 0.790),
       "Icelandic": (117, 295, 0.773), "Irish": (188, 449, 0.810)}


@law("what-is-copied")
def text_survives(s, n):
    """Chance that a text with n copies is still there, if each copy lasts with chance s, each on its own."""
    return 1 - (1 - s) ** n


def tales_left(s, per_tale, shape="geometric"):
    """Share of all tales still there, from the chance s that one copy lasts and the copies per tale that still exists.

    shape  how the copies were shared out at the start:
           "equal"      every tale had the same number
           "geometric"  many had few, some many: what plain copying and loss gives for the copies alive at one moment
           "logseries"  more uneven still: the same with new texts being written all the while
    The number of copies at the start follows from s and per_tale; nothing is fitted to the answer.
    """
    if shape == "equal":
        n = solve(lambda n: s * n / text_survives(s, n) - per_tale, 1e-6, per_tale / s)
        return text_survives(s, n)
    if shape == "geometric":
        return 1 - (1 - s) / per_tale
    y = solve(lambda y: -y / ((1 - y) * log(1 - y)) - per_tale, 1e-9, 1 - 1e-12)     # copies that are left
    x = y / (y * (1 - s) + s)                                                        # copies at the start
    return 1 - log(1 - x * (1 - s)) / log(1 - x)


@check("what-is-copied")
def tales_still_there():
    # 3,648 manuscripts hold 799 tales (counted). 7 of 100 manuscripts last: the figure book history had from medieval
    # library catalogues, not from these tales. The share of copies that comes nearest to the 326 tales known from one manuscript.
    return 100 * tales_left(0.07, 3648 / 799, "logseries")


@curve("what-is-copied", turn=dict(name="manuscripts that last", unit="of 100", values=(2, 4, 7, 12, 20), start=7,
                                   tell=lambda s: ("tales of the six languages still there",
                                                   100 * tales_left(s / 100, 3648 / 799, "logseries"), "of 100")))
def tales_by_copies(s=7):
    return dict(x="manuscripts left for each tale that is left", xunit="manuscripts", y="tales still there", yunit="of 100",
                line=[(c, 100 * tales_left(s / 100, c, "logseries")) for c in linspace(1.2, 10, 30)],
                points=[(round(docs / works, 3), round(100 * left, 1)) for works, docs, left in SIX.values()], guess=True,
                source="Kestemont and others 2022, Science, table 1: Dutch, English, French, German, Icelandic, Irish")


# ---------------------------------------------------------------------------------------------- every-knob
def akaike(k, ln_likelihood):
    """Akaike's score of a rule with k knobs; of two rules tried on the same cases the lower one is expected to foretell better."""
    return 2 * k - 2 * ln_likelihood


@law("every-knob")
def new_miss_over_old(k, n):
    """Typical (root mean square) miss on new cases, divided by the typical miss on the n cases the k knobs were fitted to.

    Root of Akaike's final prediction error over the fitted squared miss, sqrt((n + k) / (n - k)). Least squares, a rule of
    the right shape, new cases drawn like the old ones; k counts every fitted number, the constant too. Nothing in it is
    fitted. With as many knobs as cases the sum says nothing any more (inf here).
    """
    if k >= n:
        return inf
    return sqrt((n + k) / (n - k))


@check("every-knob")
def rivers_between():
    # Tools/laws/clock/knobs.py: six numbers set by 20 of 40 years of a river, tried on the 20 years between
    return new_miss_over_old(6, 20)


@curve("every-knob", turn=dict(name="years that set the knobs", unit="", values=(20, 25, 30, 50, 100), start=20,
                               tell=lambda n: ("extra miss of a rule with five knobs on new years",
                                               100 * (new_miss_over_old(5, n) - 1), "per cent")))
def knobs_and_misses(n=20):
    # squared miss on the 20 years kept away over that on the 20 years used, 576 rivers, 1 to 8 numbers (clock/knobs.json)
    seen = [1.084, 1.163, 1.276, 1.403, 1.537, 1.702, 1.949, 2.308]
    return dict(x="knobs (numbers set by those years)", xunit="", y="miss on years kept away, against years used", yunit="times",
                line=[(k, new_miss_over_old(k, n)) for k in linspace(1, 10, 37)],
                points=[(k + 1, sqrt(v)) for k, v in enumerate(seen)],
                source="US Geological Survey, yearly mean flow of 576 undisturbed rivers; our sums")


# ---------------------------------------------------------------------------------------------- watch-enough
# Alpha particles from americium-241 (Berkson 1966): in how many spells of ten seconds were 0, 1, 2, ... 19 counted.
SPELLS = (1, 4, 13, 28, 56, 105, 126, 146, 164, 161, 123, 101, 74, 53, 23, 15, 9, 3, 1, 1)


@law("watch-enough")
def doubt(sigma, n):
    """Typical miss, by luck alone, of the average of n cases that do not sway one another, where one case typically lies
    sigma from the true average (de Moivre's square root). Nothing in it is fitted."""
    return sigma / sqrt(n)


def needed_each_side(rate=50 / 1e5, cut=0.5, sure=1.96, seen=0.8416):
    """Cases to watch on each side of a trial: the gap between the two shares must be (sure + seen) times its own doubt.

    rate  share who fall ill untreated (50 in 100,000: Meier's example, about the American average of the 1950s).
    cut   share of the illness that the treatment prevents.
    sure  1.96: luck alone gives so large a gap one time in twenty. seen 0.8416: a real effect is found four times in five
          (1.2816 for nine in ten). Both are choices made for this book, not the planners' own.
    """
    p, q = rate, rate * (1 - cut)
    one_case = sqrt(p * (1 - p) + q * (1 - q))
    return ((sure + seen) * one_case / (p - q)) ** 2


# Weldon's dice (1894): in how many of 26,306 throws of twelve dice were 0, 1, 2, ... 10 or more fives and sixes.
THROWS = (185, 1149, 3265, 5475, 6114, 5194, 3067, 1331, 403, 105, 18)


@check("watch-enough")
def share_in_twelve_dice():
    # a fair die shows a five or a six in one of three throws: one case lies sqrt(1/3 * 2/3) from the average
    return 100 * doubt(sqrt(1 / 3 * 2 / 3), 12)


@curve("watch-enough", turn=dict(name="a hit comes once in so many", unit="cases", values=(3, 5, 10, 20, 50), start=3,
                                 tell=lambda few: ("cases to watch until the typical miss is a tenth of the true share",
                                                   (few - 1) / 0.1 ** 2, "")))
def more_dice_less_doubt(few=3):
    seen = 100 * sqrt(sum(f * (k / 12 - 1 / 3) ** 2 for k, f in enumerate(THROWS)) / sum(THROWS))
    return dict(x="cases watched (dice in one throw)", xunit="", y="how far their share of hits typically lies from the true one", yunit="of 100",
                line=[(n, 100 * doubt(sqrt(few - 1) / few, n)) for n in range(1, 41)],
                points=[(12, round(seen, 2))], source="Weldon 1894, printed by Pearson 1900, 26,306 throws; table in M. Friendly's tutorial")
