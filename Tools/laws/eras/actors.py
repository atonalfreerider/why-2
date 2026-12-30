"""People, firms and states today.

The functions under @law are meant to be used for forecasts: they take the state now and the years ahead and give a number
or a chance between 0 and 1. Every fitted constant is a default, with a comment that says who fitted it to what. Almost
nothing here is a law of nature: these are averages over many people, firms or states, and one case can do anything.
"""
from core import *


def _phi(z):
    """Density of the bell curve."""
    return exp(-z * z / 2) / sqrt(2 * pi)


def _upper(z):
    """Chance that a bell-curve number lies above z."""
    return 0.5 * erfc(z / sqrt(2))


# ---------------------------------------------------------------------------------------------- people by age

# Survivors out of 100,000 born, United States, both sexes, life table for 2000 (NCHS, National Vital Statistics Reports 51-3).
US2000_LX = {0: 100000, 1: 99307, 5: 99177, 10: 99095, 15: 98992, 20: 98654, 25: 98181, 30: 97696, 35: 97132, 40: 96349,
             45: 95210, 50: 93522, 55: 91113, 60: 87498, 65: 82131, 70: 74561, 75: 64244, 80: 51037, 85: 34959, 90: 18839,
             95: 7252, 100: 1781}
US2000_T65, US2000_T85 = 1467498, 221293    # years still to be lived by all who reach 65 and 85 (thousands)


def survivors(age, lx=US2000_LX):
    """The life table between its printed ages (straight line in the logarithm). Past the last age the number falls
    e-fold every 2.6 years, the table's life expectancy at 100."""
    ages = sorted(lx)
    if age <= ages[0]:
        return lx[ages[0]]
    for a, b in zip(ages, ages[1:]):
        if age <= b:
            f = (age - a) / (b - a)
            return lx[a] * (lx[b] / lx[a]) ** f
    return lx[ages[-1]] * exp(-(age - ages[-1]) / 2.6)


@law("people-by-age")
def people_later(count_now, age_from, years, width=5, lx=US2000_LX, newcomers=0.0):
    """How many of the count_now people aged age_from to age_from+width are alive after `years`, plus newcomers.

    lx: a life table {age: survivors}. The default is that of the United States in 2000, frozen.
    """
    now = survivors(age_from, lx) + survivors(age_from + width, lx)
    then = survivors(age_from + years, lx) + survivors(age_from + width + years, lx)
    return count_now * then / now + newcomers


@check("people-by-age")
def americans_65_in_2020():
    """Millions aged 65 and over in the United States in 2020, from the count of 2000 by age."""
    census2000 = {45: 20092404, 50: 17585548, 55: 13469237, 60: 10805447}
    n = sum(people_later(v, a, 20) for a, v in census2000.items())
    n += 34991753 * US2000_T85 / US2000_T65          # those already 65 or more in 2000 who are then 85 or more
    return n / 1e6


@curve("people-by-age", turn=dict(name="age of the group now (45 means 45 to 49)", unit="years", values=(25, 35, 45, 55, 65), start=45,
                                  tell=lambda age: ("still alive 20 years later", people_later(100, age, 20), "of 100")))
def cohort(age=45):
    years = linspace(0, 35, 36)
    return dict(x="years later", xunit="years", y="still alive of 100", yunit="people",
                line=[(t, people_later(100, age, t)) for t in years])


# ---------------------------------------------------------------------------------------------- earnings by school

# Mincer (1974), 1960 US census, white men (as given by Polachek, IZA 3181, eq. 26a): ln(yearly pay) = 6.20 + .107 S + .081 t - .0012 t^2
MINCER = dict(a=6.20, school=0.107, x1=0.081, x2=0.0012)


@law("earnings-by-school")
def pay_later(pay_now, experience_now, years, x1=MINCER["x1"], x2=MINCER["x2"]):
    """The usual pay after `years` more years of work, for somebody who now has experience_now years (prices and the
    general rise of pay held still)."""
    t0, t1 = experience_now, experience_now + years
    return pay_now * exp(x1 * (t1 - t0) - x2 * (t1**2 - t0**2))


def school_premium(extra_years, b=MINCER["school"]):
    """How many times the pay, for extra_years more of school and the same experience."""
    return exp(b * extra_years)


@check("earnings-by-school")
def bachelor_over_high_school():
    return school_premium(4)


def usual_pay(school, worked):
    """Yearly pay in dollars of 1959, by years of school and years of work since."""
    m = MINCER
    return exp(m["a"] + m["school"] * school + m["x1"] * worked - m["x2"] * worked * worked)


@curve("earnings-by-school", turn=dict(name="years of school", unit="", values=(8, 10, 12, 14, 16), start=12,
                                       tell=lambda school: ("usual pay after 20 years of work", usual_pay(school, 20), "dollars of 1959 a year")))
def path(school=12):
    return dict(x="years of work", xunit="years", y="yearly pay (1959 dollars)", yunit="dollars",
                line=[(t, usual_pay(school, t)) for t in linspace(0, 45, 46)])


# ---------------------------------------------------------------------------------------------- career steps

# The two variances are fitted by us to two numbers for US men aged 25 to 60 in 1997 (Guvenen, Karahan, Ozkan, Song,
# NY Fed Staff Report 710): the standard deviation of the change in log earnings over 1 year 0.51 and over 5 years 0.78.
CAREER = dict(lasting=(0.78**2 - 0.51**2) / 4, passing=(0.51**2 - (0.78**2 - 0.51**2) / 4) / 2)


def pay_spread(years, lasting=CAREER["lasting"], passing=CAREER["passing"]):
    """Standard deviation of the change in the logarithm of one person's yearly earnings over `years`."""
    return sqrt(years * lasting + 2 * passing) if years > 0 else 0.0


@law("career-steps")
def chance_pay_up_by(share, years, drift=0.0, lasting=CAREER["lasting"], passing=CAREER["passing"]):
    """Chance that yearly pay is more than `share` higher (0.2 = a fifth) after `years`, drift = usual rise per year in logs.

    A bell curve is assumed. Real pay changes have far more very small and very large ones: use it only roughly.
    """
    s = pay_spread(years, lasting, passing)
    if s == 0:
        return 0.0
    return _upper((log(1 + share) - drift * years) / s)


@check("career-steps")
def norway_five_years():
    return pay_spread(5)


@curve("career-steps")
def spread():
    return dict(x="years between", xunit="years", y="spread of the change in log pay", yunit="standard deviation",
                line=[(t, pay_spread(t)) for t in linspace(1, 20, 40)],
                points=[(1, 0.51), (5, 0.78)], source="Guvenen et al., NY Fed Staff Report 710, US men 1997 (the two numbers used to fit it)")


# ---------------------------------------------------------------------------------------------- ladder of income

# Rank-rank slopes: how many ranks a child gains for one rank of the parents (Chetty, Hendren, Kline, Saez 2014).
RANK_SLOPE = {"United States": 0.341, "Denmark": 0.180, "Canada": 0.174}


@law("ladder-of-income")
def chance_bottom_to_top(slope=RANK_SLOPE["United States"], generations=1):
    """Chance that a descendant of a family in the lowest fifth is in the highest fifth, `generations` later.

    Each generation keeps the share `slope` of the family's distance from the middle (in ranks), so after n it is slope**n.
    The joint distribution is taken as a Gaussian copula.
    """
    if generations <= 0:
        return 0.0
    r = min(2 * sin(pi * slope**generations / 6), 0.999999)   # correlation of the bell-curve numbers behind the ranks
    cut = 0.8416212335729143                          # one fifth lies beyond this
    return integrate(lambda z: _phi(z) * _upper((cut - r * z) / sqrt(1 - r * r)), -8.0, -cut, 400) / 0.2


@check("ladder-of-income")
def three_generations():
    """Grandfather to grandson in Malmo: the product of the two one-step elasticities."""
    return 0.356 * 0.303


@curve("ladder-of-income", turn=dict(name="part of the parents' lead that a child keeps", unit="of 100", values=(18, 25, 34.1, 42, 50), start=34.1,
                                     tell=lambda kept: ("children of the lowest fifth who reach the highest",
                                                        100 * chance_bottom_to_top(kept / 100), "of 100")))
def generations(kept=34.1):
    return dict(x="generations", xunit="generations", y="chance: lowest fifth to highest fifth (counted: United States)", yunit="percent",
                line=[(n, 100 * chance_bottom_to_top(kept / 100, n)) for n in linspace(1, 5, 33)],
                points=[(1, 7.5)], source="Chetty, Hendren, Kline, Saez, QJE 2014")


# ---------------------------------------------------------------------------------------------- success by luck

@law("success-by-luck")
def chance_best_still_ahead(works_done, more_to_come):
    """Chance that the most successful work of a career is one of those still to come (random impact rule)."""
    total = works_done + more_to_come
    return more_to_come / total if total > 0 else 0.0


# The mean place under an exact lot over the true career lengths, worked out by Ibrahim and Zaki (0.562). They do not print the
# lengths; the law's (N+1)/(2N) equals this average for the harmonic mean of the lengths, N = 1/(2 * 0.562 - 1) = 8.06 works.
HARMONIC_WORKS = 1 / (2 * 0.562 - 1)


def mean_place_of_best(works):
    """(place of the best work) / (number of works), averaged over all places, each equally likely."""
    return (works + 1) / (2 * works)


@check("success-by-luck")
def software_careers():
    return mean_place_of_best(HARMONIC_WORKS)


@curve("success-by-luck", turn=dict(name="works in the whole career", unit="", values=(15, 25, 40, 60, 80), start=40,
                                    tell=lambda works: ("after ten works, chance that the best is still to come",
                                                        100 * chance_best_still_ahead(10, works - 10), "of 100")))
def ahead(works=40):
    return dict(x="works done", xunit="works", y="chance the best is still to come", yunit="percent",
                line=[(n, 100 * chance_best_still_ahead(n, works - n)) for n in range(0, min(works, 40) + 1)])


# ---------------------------------------------------------------------------------------------- weak ties

@law("weak-ties")
def chance_help_came_by_weak_tie(often=16.7, sometimes=55.6, rarely=27.8):
    """Chance that the contact who led to a job was not somebody seen often (Granovetter 1973, shares of 54 people)."""
    return (sometimes + rarely) / (often + sometimes + rarely)


@check("weak-ties")
def facebook():
    return 100 * chance_help_came_by_weak_tie()


@curve("weak-ties")
def shares():
    return dict(x="how often the contact was seen (1 often, 2 sometimes, 3 rarely)", xunit="class", y="share of jobs found", yunit="percent",
                line=[(x, y) for x, y in [(0.6, 16.7), (0.8, 16.7), (1.0, 16.7), (1.4, 16.7), (1.6, 55.6), (2.0, 55.6), (2.4, 55.6),
                                          (2.6, 27.8), (3.0, 27.8), (3.4, 27.8)]],
                points=[(1, 16.7), (2, 55.6), (3, 27.8)], source="Granovetter 1973, 54 job changers near Boston")


# ---------------------------------------------------------------------------------------------- brokers

def constraint(weights, i):
    """Burt's network constraint of person i; weights[a][b] >= 0 is the strength of the tie (square, symmetric)."""
    n = len(weights)

    def p(a, b):
        total = sum(weights[a][k] for k in range(n) if k != a)
        return weights[a][b] / total if total and a != b else 0.0

    return sum((p(i, j) + sum(p(i, q) * p(q, j) for q in range(n) if q not in (i, j)))**2
               for j in range(n) if j != i and weights[i][j] > 0)


# Burt (2004): correlation between constraint and pay relative to peers, managers of one American electronics firm.
BURT_R = -0.41


@law("brokers")
def chance_paid_above_peers(constraint_z, r=BURT_R):
    """Chance of pay above the middle of one's peers, for a constraint that lies constraint_z standard deviations from the
    mean (negative: more of a broker). r: the correlation Burt (2004) found in one American electronics firm.
    A link seen in the data, not a proof that brokering causes it.
    """
    return _upper(-r * constraint_z / sqrt(1 - r * r))


@check("brokers")
def firms_and_innovation():
    """Size of the correlation the law expects between brokerage and success."""
    return abs(BURT_R)


@curve("brokers")
def by_constraint():
    return dict(x="constraint, in standard deviations from the mean", xunit="sd", y="chance of pay above the peers' middle", yunit="percent",
                line=[(z, 100 * chance_paid_above_peers(z)) for z in linspace(-2.5, 2.5, 41)])


# ---------------------------------------------------------------------------------------------- follower growth

@law("follower-growth")
def followers_later(now, gained_last_year, years, alpha=1.0):
    """Followers (or links) after `years`, if new ones arrive in proportion to now**alpha.

    alpha = 1 is Barabasi and Albert's rule; measured values are mostly a little below 1. The speed is taken from the
    account's own last year. With alpha = 1 this is steady compound growth, which no account keeps up for long.
    """
    if now <= 0:
        return 0.0
    speed = gained_last_year / now**alpha
    if alpha == 1:
        return now * exp(speed * years)
    return max(now**(1 - alpha) + (1 - alpha) * speed * years, 0.0) ** (1 / (1 - alpha))


@check("follower-growth")
def attachment_exponent():
    """By how many times does the rate of new links grow when the links double? As a power of two."""
    rate = lambda k: followers_later(k, k**1.0, 1e-9) - k
    return log(rate(2000.0) / rate(1000.0)) / log(2)


@curve("follower-growth", turn=dict(name="pull of size (1: twice as many, twice as fast)", unit="", values=(0.6, 0.7, 0.8, 0.9, 1), start=0.8,
                                    tell=lambda power: ("followers after ten years, if the pull goes on", followers_later(1000, 200, 10, power), "")))
def two_exponents(power=0.8):
    return dict(x="years", xunit="years", y="followers, starting at 1000 and gaining 200 a year at the start", yunit="followers",
                line=[(t, followers_later(1000, 200, t, power)) for t in linspace(0, 10, 41)])


# ---------------------------------------------------------------------------------------------- firm survival

# Fitted by us to US private-sector establishments opened in the year to March 1994: 79.6 % alive after 1 year, 49.6 % after 5,
# 33.6 % after 10 (BLS Business Employment Dynamics, table 7).
_PTS = [(log(t), log(-log(s))) for t, s in ((1, 0.796), (5, 0.496), (10, 0.336))]
_MX, _MY = sum(x for x, _ in _PTS) / 3, sum(y for _, y in _PTS) / 3
FIRM_K = sum((x - _MX) * (y - _MY) for x, y in _PTS) / sum((x - _MX)**2 for x, _ in _PTS)
FIRM_TAU = exp(_MX - _MY / FIRM_K)


def alive(age, k=FIRM_K, tau=FIRM_TAU):
    return exp(-(age / tau)**k) if age > 0 else 1.0


@law("firm-survival")
def chance_firm_survives(age_now, years, k=FIRM_K, tau=FIRM_TAU):
    """Chance that a US establishment of age_now years is still open after `years` more."""
    return alive(age_now + years, k, tau) / alive(age_now, k, tau)


@check("firm-survival")
def cohort_2021():
    return 100 * chance_firm_survives(0, 5)


@curve("firm-survival", turn=dict(name="age of the firm now, in years", unit="", values=(0, 1, 3, 10, 20), start=0,
                                  tell=lambda age: ("still open five years from now", 100 * chance_firm_survives(age, 5), "of 100")))
def survival(age=0):
    return dict(x="years from now", xunit="years", y="still open", yunit="percent",
                line=[(t, 100 * chance_firm_survives(age, t)) for t in linspace(0, 30, 61)],
                points=[(1, 79.6), (5, 49.6), (10, 33.6)], source="BLS Business Employment Dynamics, establishments of March 1994 (used to fit)")


# ---------------------------------------------------------------------------------------------- sales fade

# q fitted to one number of Chan, Karceski, Lakonishok (2003), US listed firms 1951-1998: 6.3 % of firms grew faster than the
# middle five years running (chance would give 3.1 %).
SALES_Q = (0.063 / 0.5) ** 0.25
# Kept share of a firm's distance from the usual growth after 1 year and later: fitted by us to SEC accounts 2011-2025.
SALES_KEEP = (0.23, 0.07)


@law("sales-fade")
def chance_above_middle_every_year(years, q=SALES_Q):
    """Chance that a firm grows its sales faster than the middle firm in each of the next `years` years."""
    return 0.5 * q ** (years - 1) if years >= 1 else 1.0


def sales_growth_in_year(growth_now, years, usual=0.055, keep=SALES_KEEP):
    """Expected sales growth of a firm in the year `years` ahead, from this year's growth."""
    if years <= 0:
        return growth_now
    return usual + (keep[0] if years <= 1 else keep[1]) * (growth_now - usual)


@check("sales-fade")
def five_years_running():
    return 100 * chance_above_middle_every_year(5)


@curve("sales-fade", turn=dict(name="firms above the middle still there a year on", unit="of 100",
                               values=(50, 100 * SALES_Q, 65, 70, 75), start=100 * SALES_Q,
                               tell=lambda stay: ("above the middle five years running",
                                                  100 * chance_above_middle_every_year(5, stay / 100), "of 100 firms")))
def runs(stay=100 * SALES_Q):
    return dict(x="years running", xunit="years", y="firms still above the middle every year", yunit="percent", logy=True,
                line=[(t, 100 * chance_above_middle_every_year(t, stay / 100)) for t in linspace(1, 10, 37)],
                points=[(1, 50.0), (2, 31.8), (3, 20.6), (5, 10.1), (8, 4.1), (10, 2.3)],
                source="our count in SEC accounts (XBRL frames), firms with sales over 10 million dollars, 2011-2025")


# ---------------------------------------------------------------------------------------------- margin fade

def gap_left(years, speed=0.38):
    """Share of a firm's gap to the usual profitability that is left after `years` (Fama and French 2000: 38 % a year)."""
    return (1 - speed) ** years


@law("margin-fade")
def profit_later(profit_now, usual, years, head=0.86, per_year=0.953):
    """Expected operating profit over assets after `years`. head and per_year are fitted by us to SEC accounts 2011-2025
    (the share of the gap left after h years is about head * per_year**h)."""
    if years <= 0:
        return profit_now
    return usual + (profit_now - usual) * head * per_year**years


@check("margin-fade")
def closed_after_one_year():
    return 100 * (1 - gap_left(1))


@curve("margin-fade", turn=dict(name="part of the gap that closes in a year", unit="per cent", values=(10, 18, 25, 38, 55), start=38,
                                tell=lambda speed: ("time until half of a lead in profit is gone",
                                                    log(0.5) / log(gap_left(1, speed / 100)), "years")))
def fade(speed=38):
    return dict(x="years later", xunit="years", y="share of the gap still open", yunit="percent",
                line=[(t, 100 * gap_left(t, speed / 100)) for t in linspace(0, 10, 41)],
                points=[(1, 81.9), (3, 70.8), (5, 65.2), (10, 52.5)], source="our count in SEC accounts (XBRL frames), 2011-2025")


# ---------------------------------------------------------------------------------------------- leader survival

# Weibull curve fitted by us to the median (729 days) and mean (1523.24 days) time in office of the leaders in Archigos
# (Goemans, Gleditsch, Chiozza 2009; leaders 1875-2004).
_MEDIAN, _MEAN = 729.0, 1523.24
LEADER_K = solve(lambda k: gamma(1 + 1 / k) / log(2) ** (1 / k) - _MEAN / _MEDIAN, 0.3, 3.0)
LEADER_TAU = _MEDIAN / 365.25 / log(2) ** (1 / LEADER_K)


@law("leader-survival")
def chance_leader_stays(years_served, years, k=LEADER_K, tau=LEADER_TAU):
    """Chance that a leader who has held office for years_served still holds it `years` later.

    It knows nothing of election dates, term limits or age: where those are known, they beat this curve.
    """
    return exp((max(years_served, 0) / tau)**k - (max(years_served + years, 0) / tau)**k)


@check("leader-survival")
def g20_of_2019():
    """Of the 19 national leaders at the G20 summit of June 2019, the share expected still to hold office, without a break,
    on 27 December 2026. Years already served on 28 June 2019 from the day each took office.
    Order: Argentina, Australia, Brazil, Canada, China, France, Germany, India, Indonesia, Italy, Japan, Mexico, Russia,
    Saudi Arabia (King Salman, since 23 January 2015), South Africa, South Korea, Turkey, United Kingdom, United States."""
    served = [3.55, 0.84, 0.49, 3.65, 6.29, 2.12, 13.60, 5.09, 4.69, 1.07, 6.50, 0.57, 7.14, 4.43, 1.37, 2.13, 16.29, 2.96, 2.44]
    ahead_years = 7.5
    return sum(chance_leader_stays(a, ahead_years) for a in served) / len(served)


@curve("leader-survival", turn=dict(name="years in office already", unit="", values=(0, 2, 5, 10, 20), start=0,
                                    tell=lambda served: ("still in office five years from now",
                                                         100 * chance_leader_stays(served, 5), "of 100 leaders")))
def staying(served=0):
    return dict(x="years from now", xunit="years", y="still in office", yunit="percent",
                line=[(t, 100 * chance_leader_stays(served, t)) for t in linspace(0, 20, 81)],
                points=[(1.996, 50.0)], source="Archigos, median time in office (used to fit)")


# ---------------------------------------------------------------------------------------------- incumbent vote

# Nannestad and Paldam (1999), 282 elections in 19 democracies 1948-1997: change of the government's share of the vote.
COST_OF_RULING, SWING_SD = 2.54, 5.97      # mean loss and standard deviation, points (table 3)


@law("incumbent-vote")
def chance_government_keeps(share_now, share_needed, terms=1, loss=COST_OF_RULING, sd=SWING_SD):
    """Chance that the governing side still gets at least share_needed per cent of the vote after `terms` more elections."""
    if terms <= 0:
        return 1.0 if share_now >= share_needed else 0.0
    mean = share_now - loss * terms
    return _upper((share_needed - mean) / (sd * sqrt(terms)))


def vote_next(share_now, loss=2.25):
    """The share to expect at the next election (the paper's round figure of 2 1/4 points per term)."""
    return share_now - loss


@check("incumbent-vote")
def us_house_2026():
    return vote_next(50.15)


@curve("incumbent-vote", turn=dict(name="what a term in power costs, on average", unit="points", values=(0, 1.25, COST_OF_RULING, 4, 6), start=COST_OF_RULING,
                                   tell=lambda cost: ("chance that a government with 55% now gets half or more next time",
                                                      100 * chance_government_keeps(55, 50, loss=cost), "of 100")))
def loss_odds(cost=COST_OF_RULING):
    return dict(x="share of the vote now", xunit="percent", y="chance of 50 % or more next time", yunit="percent",
                line=[(s, 100 * chance_government_keeps(s, 50, loss=cost)) for s in linspace(35, 65, 41)])


# ---------------------------------------------------------------------------------------------- democracy survival

# Przeworski and Limongi, democracies 1950-1990: yearly chance of death by income per head (1985 PPP dollars):
# under 1000: .0845; 1001-3000: .0362; 3001-6055: .0166; above 6055: none. A smooth curve is fitted by us to the first
# three, taking the geometric middle of each band (700 for the open lowest one).
_D = [(log(700), log(0.0845)), (log(1732), log(0.0362)), (log(4262), log(0.0166))]
_DX, _DY = sum(x for x, _ in _D) / 3, sum(y for _, y in _D) / 3
DEM_B = -sum((x - _DX) * (y - _DY) for x, y in _D) / sum((x - _DX)**2 for x, _ in _D)
DEM_A = exp(_DY + DEM_B * _DX)


def death_rate(income_1985):
    return min(DEM_A * income_1985 ** -DEM_B, 1.0)


@law("democracy-survival")
def chance_democracy_dies(income_2011, years, growth=0.0, price=1.8):
    """Chance that a democracy with this income per head (2011 PPP dollars) breaks down within `years`.

    price: rise of US prices from 1985 to 2011 (BEA GDP deflator 50.8 to 91.5), to bring the income into the dollars of the fit. Age of the democracy
    is left out, so the chance for an old rich one comes out too high.
    """
    stay = 1.0
    for i in range(int(years * 4 + 0.5)):
        y = income_2011 / price * (1 + growth) ** (i / 4)
        stay *= (1 - death_rate(y)) ** 0.25
    return 1 - stay


@check("democracy-survival")
def ratio_per_log_of_income():
    """By what factor the yearly risk changes when income per head is e times as large."""
    return death_rate(5000 * exp(1)) / death_rate(5000)


def _dies_within(income_1985, years):
    """Chance of a breakdown within so many years, if the income and with it the yearly chance stay as they are."""
    rate = death_rate(income_1985)
    return rate if years == 1 else 1 - (1 - rate) ** years


@curve("democracy-survival", turn=dict(name="years ahead", unit="", values=(1, 3, 5, 10, 20), start=1,
                                       tell=lambda years: ("chance of breakdown by then, at 2,000 dollars of 1985 a head",
                                                           100 * _dies_within(2000, years), "of 100")))
def risk(years=1):
    return dict(x="income per head, 1985 PPP dollars", xunit="dollars", y="chance of breakdown in the years ahead (counted: in one)", yunit="percent",
                logx=True, logy=True, line=[(y, 100 * _dies_within(y, years)) for y in logspace(600, 20000, 40)],
                points=[(700, 8.45), (1732, 3.62), (4262, 1.66)], source="Przeworski and Limongi, 1950-1990 (used to fit)")


# ---------------------------------------------------------------------------------------------- war onset

# Fearon and Laitin, preprint of August 2002 of their paper of 2003, table 1, model 1: logit for the start of a civil war in a country-year, 1945-1999.
FL = dict(prior=-0.898, gdp=-0.377, pop=0.247, mountain=0.222, apart=0.411, oil=0.957, new=1.740, unstable=0.643,
          polity=0.028, ethnic=0.044, religion=0.315, constant=-6.527)


def onset_in_a_year(gdp_thousands, people, mountain_share=10.0, prior=0, apart=0, oil=0, new=0, unstable=0, polity=0,
                    ethnic=0.4, religion=0.37, b=FL):
    """Chance that a civil war starts in this country in one year. gdp_thousands: income per head in thousands of 1985
    dollars; people: number of people (the model takes thousands, our reading); mountain_share: percent of the land (logarithm
    of share+1, our reading)."""
    z = (b["constant"] + b["prior"] * prior + b["gdp"] * gdp_thousands + b["pop"] * log(people / 1000)
         + b["mountain"] * log(mountain_share + 1) + b["apart"] * apart + b["oil"] * oil + b["new"] * new
         + b["unstable"] * unstable + b["polity"] * polity + b["ethnic"] * ethnic + b["religion"] * religion)
    return 1 / (1 + exp(-z))


@law("war-onset")
def chance_civil_war_starts(gdp_thousands, people, years, **traits):
    """Chance that at least one civil war starts within `years`, the traits of the country held as they are now."""
    return 1 - (1 - onset_in_a_year(gdp_thousands, people, **traits)) ** years


@check("war-onset")
def onsets_2000_to_2009():
    """The average rate of 1945-99 (122 onsets in 6,610 country-years) for 161 countries over ten years."""
    return 122 / 6610 * 161 * 10


@curve("war-onset", turn=dict(name="people in the country", unit="million", values=(1, 3, 10, 30, 100, 300), start=10,
                              tell=lambda people: ("chance of a civil war within ten years, at 1,000 dollars of 1985 a head",
                                                   100 * chance_civil_war_starts(1, people * 1e6, 10), "of 100")))
def by_income(people=10):
    return dict(x="income per head, thousands of 1985 dollars", xunit="thousand dollars", y="chance of a start within 10 years", yunit="percent",
                line=[(y, 100 * chance_civil_war_starts(y, people * 1e6, 10)) for y in linspace(0.3, 20, 50)])


# ---------------------------------------------------------------------------------------------- coup risk

# Powell and Thyne, Global Instances of Coups (version of 29 August 2026).
COUPS_1950_2009 = 60 + 123 + 102 + 78 + 61 + 30      # attempts, by decade
COUPS_SINCE_2010 = 22 + 21                            # attempts January 2010 to August 2026
YEARS_SINCE_2010 = 16 + 8 / 12


@law("coup-risk")
def chance_of_coup_attempt(years, rate=COUPS_SINCE_2010 / YEARS_SINCE_2010, states=195, times_usual=1.0):
    """Chance of at least one coup attempt in one state within `years`. rate: attempts a year in the whole world, default
    the average of January 2010 to August 2026. times_usual: how many times more exposed this state is than the average
    one (poor states, and those with a recent coup, are far more exposed); left to the user, 1 if nothing is known.
    """
    return 1 - exp(-rate / states * times_usual * years)


@check("coup-risk")
def attempts_2020s():
    """Attempts from January 2020 to August 2026, if the yearly rate of 1950-2009 had held."""
    return COUPS_1950_2009 / 60 * (6 + 8 / 12)


@curve("coup-risk")
def per_decade():
    return dict(x="decade from", xunit="year", y="coup attempts in the world, per year", yunit="attempts",
                line=[(x, COUPS_1950_2009 / 60) for x in linspace(1955, 2025, 15)],
                points=[(1955, 6.0), (1965, 12.3), (1975, 10.2), (1985, 7.8), (1995, 6.1), (2005, 3.0), (2015, 2.2), (2023, 3.15)],
                source="Powell and Thyne, through DataHub core/coups")


# ---------------------------------------------------------------------------------------------- growth fade

def lead_kept(years, keep):
    """Part of a lead in growth that is there on average over the next `years`: keep in the first ten, keep squared in the
    second ten, and so on, each decade counted for as many years as fall into it."""
    if years <= 10:
        return keep
    whole = int(years // 10)
    return (10 * sum(keep ** n for n in range(1, whole + 1)) + (years - 10 * whole) * keep ** (whole + 1)) / years


@law("growth-fade")
def growth_next(growth_last_decade, years, world=0.02, keep=0.3):
    """Expected yearly growth of output per head over the next `years`, from that of the last ten.

    keep: share of the distance from the world's growth that is kept per decade. 0.3 is our choice, between Pritchett and
    Summers' newest pair of decades (0.205) and their older ones (0.29 to 0.38). Our count for 2005-15 to 2015-25 gave 0.42.
    """
    if years <= 0:
        return growth_last_decade
    return world + lead_kept(years, keep) * (growth_last_decade - world)


@check("growth-fade")
def slope_of_last_two_decades():
    """Pritchett and Summers' slope of one decade's growth on the decade before (2000-10 on 1990-2000)."""
    w = 0.02
    return (growth_next(0.05, 10, w, 0.205) - growth_next(0.03, 10, w, 0.205)) / 0.02


@curve("growth-fade", turn=dict(name="part of a lead in growth that lasts ten years", unit="of 100", values=(10, 20, 30, 40, 50), start=30,
                                tell=lambda keep: ("next ten years of a country that grew by 8% a year",
                                                   100 * growth_next(0.08, 10, keep=keep / 100), "per cent a year")))
def back_to_the_middle(keep=30):
    return dict(x="growth over the last ten years", xunit="percent a year", y="expected over the next ten", yunit="percent a year",
                line=[(g, 100 * growth_next(g / 100, 10, keep=keep / 100)) for g in linspace(-3, 10, 27)])


# ---------------------------------------------------------------------------------------------- power shares

@law("power-shares")
def shares_later(shares, growth, years, world=None, keep=0.3):
    """Shares of world output after `years`. shares and growth: lists over all the actors (growth: of total output, per year,
    over the last ten years). Each growth rate fades toward the world's; keep is the share of the gap that lasts a decade:
    0.3 is our choice, as in growth-fade (the check uses Pritchett and Summers' 0.205, known before 2015). Returns a list
    of shares that sums to 1.
    """
    if world is None:
        world = sum(s * g for s, g in zip(shares, growth)) / sum(shares)
    k = lead_kept(years, keep)
    grown = [s * (1 + world + k * (g - world)) ** years for s, g in zip(shares, growth)]
    total = sum(grown)
    return [x / total for x in grown]


@check("power-shares")
def china_2025():
    """China's share of world output in 2025, percent, from the state of 2015 (market prices, constant 2015 dollars, 151
    countries): China .1508 growing 9.58 % a year 2005-15, the rest 2.13 %, the world 2.94 %."""
    return 100 * shares_later([0.1508, 0.8492], [0.0958, 0.0213], 10, world=0.0294, keep=0.205)[0]


@curve("power-shares")
def china_path():
    return dict(x="year", xunit="year", y="China's share of world output, from the state of 2015", yunit="percent",
                line=[(2015 + t, 100 * shares_later([0.1508, 0.8492], [0.0958, 0.0213], t, world=0.0294)[0]) for t in range(0, 26)],
                points=[(2005, 8.05), (2015, 15.08), (2025, 19.70)], source="World Bank GDP per person and population, our sum")


# ---------------------------------------------------------------------------------------------- crowd forecast

# How strongly the errors of two forecasters go together. 0.801 (growth) and 0.580 (inflation), one step ahead, US Survey of
# Professional Forecasters, as fitted in arXiv 2503.09287.
RHO = (0.801 + 0.580) / 2


def error_left(k, rho=RHO):
    """Root mean square error of the average of k forecasts, as a share of that of one typical forecaster."""
    return sqrt(rho + (1 - rho) / k)


@law("crowd-forecast")
def pooled_chance(chances):
    """The plain average of several people's chances for the same event."""
    return sum(chances) / len(chances)


@check("crowd-forecast")
def gain_of_four():
    return 100 * (1 - error_left(4))


@curve("crowd-forecast", turn=dict(name="how alike two forecasters err (1: the same)", unit="", values=(0.3, 0.5, RHO, 0.8, 0.9), start=RHO,
                                   tell=lambda rho: ("error left when four are averaged", 100 * error_left(4, rho), "per cent")))
def floor(rho=RHO):
    return dict(x="forecasts averaged", xunit="number", y="error left, against one forecaster", yunit="percent", logx=True,
                line=[(k, 100 * error_left(k, rho)) for k in logspace(1, 100, 40)], ground=50)


# ---------------------------------------------------------------- tail overweighting (prospect theory)

@law("tail-overweight")
def prospect_weight(p, gamma=0.61):
    """Tversky and Kahneman (1992) cumulative prospect theory probability weighting w(p)."""
    if p <= 0.0:
        return 0.0
    if p >= 1.0:
        return 1.0
    pg = p ** gamma
    qg = (1.0 - p) ** gamma
    return pg / ((pg + qg) ** (1.0 / gamma))


@check("tail-overweight")
def one_percent_long_shot():
    return prospect_weight(p=0.01, gamma=0.61)


@curve("tail-overweight", turn=dict(name="weighting curvature gamma", unit="number", values=(0.50, 0.56, 0.61, 0.70, 0.85), start=0.61,
                                    tell=lambda g: ("felt chance of a 1-in-100 jackpot", 100 * prospect_weight(0.01, g), "of 100")))
def weight_curve(g=0.61):
    return dict(x="true objective probability", xunit="of 1", y="felt decision weight", yunit="of 1",
                line=[(p, prospect_weight(p, g)) for p in linspace(0.01, 0.99, 50)],
                points=[(0.01, 0.055)], source="Gonzalez and Wu 1999 (Cognitive Psychology); Tversky and Kahneman 1992")


# ---------------------------------------------------------------- framing flip

@law("framing-flip")
def frame_reversal(p_gain=0.72, p_loss=0.22):
    """Percentage-point reversal in sure-option choice between gain and loss frames."""
    return 100.0 * (p_gain - p_loss)


@check("framing-flip")
def asian_disease_flip():
    return frame_reversal(0.72, 0.22)


@curve("framing-flip", turn=dict(name="gain-frame sure share", unit="of 100", values=(55, 65, 72, 80, 90), start=72,
                                 tell=lambda g: ("point swing from gain to loss frame", g - 22, "of 100")))
def framing_curve(g=72):
    return dict(x="loss-frame sure share", xunit="of 100", y="preference reversal swing", yunit="of 100",
                line=[(l, g - l) for l in linspace(10.0, 60.0, 26)],
                points=[(22.0, 50.0)], source="Tversky and Kahneman 1981, Science (72% saved vs 22% die)")


# ---------------------------------------------------------------- overconfidence gap

@law("overconfidence-gap")
def above_median_share(shift_sd=0.84):
    """Share rating themselves above the 50th percentile given upward self-shift in SDs."""
    return 0.5 * (1.0 + erf(shift_sd / sqrt(2.0)))


@check("overconfidence-gap")
def svenson_drivers():
    return above_median_share(0.84)


@curve("overconfidence-gap", turn=dict(name="self-rating shift", unit="sd", values=(0.0, 0.4, 0.84, 1.2, 1.6), start=0.84,
                                       tell=lambda s: ("people rating themselves in the top half", 100 * above_median_share(s), "of 100")))
def overconf_curve(s=0.84):
    return dict(x="upward self-rating bias", xunit="sd", y="share claiming top half", yunit="of 1",
                line=[(x, above_median_share(x)) for x in linspace(0.0, 2.0, 26)],
                points=[(0.84, 0.88)], source="Svenson 1981, Acta Psychologica (88% US drivers top half)")


# ---------------------------------------------------------------- survivorship blind

@law("survivorship-blind")
def truncation_lift(sigma=3.5, z_cut=-0.6745):
    """Inverse Mills phantom return boost when bottom tail below z_cut is dropped from view."""
    phi = exp(-0.5 * z_cut * z_cut) / sqrt(2.0 * pi)
    surv = 0.5 * (1.0 - erf(z_cut / sqrt(2.0)))
    return sigma * (phi / surv)


@check("survivorship-blind")
def malkiel_mutual_funds():
    return truncation_lift(sigma=3.5, z_cut=-0.6745)


@curve("survivorship-blind", turn=dict(name="fund return spread sigma", unit="percent a year", values=(2.0, 3.0, 3.5, 5.0, 8.0), start=3.5,
                                       tell=lambda s: ("phantom annual return lift when bottom 25% vanish", truncation_lift(s, -0.6745), "percent a year")))
def survivor_curve(s=3.5):
    return dict(x="hidden failure cutoff (z-score)", xunit="sd", y="phantom annual return lift", yunit="percent a year",
                line=[(z, truncation_lift(s, z)) for z in linspace(-1.5, 0.5, 21)],
                points=[(-0.6745, 1.4)], source="Malkiel 1995, Journal of Finance (+1.4%/yr US mutual funds)")
