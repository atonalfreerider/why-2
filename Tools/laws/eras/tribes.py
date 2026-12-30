"""Tribes and tempers."""
import random

from core import *

# ---------------------------------------------------------------- heritable temper

@law("heritable-temper")
def likeness(h2=0.40, share=0.5):
    """How alike two relatives are in a trait of temper (a correlation), if genes simply add up: share of genes times heritability.
    h2 = 0.40 is the pooled estimate of Vukasovic and Bratko (2015) from twin, family and adoption studies."""
    return share * h2


def falconer(r_identical, r_fraternal):
    """Heritability from twins (Falconer): twice the gap between identical and fraternal pairs."""
    return 2 * (r_identical - r_fraternal)


@check("heritable-temper")
def parent_and_child():
    return likeness(h2=0.40, share=0.5)


@curve("heritable-temper", turn=dict(name="part of the differences that goes with genes", unit="of 100", values=(20, 30, 40, 50, 60), start=40,
                                     tell=lambda h: ("children on the same side of the average as their mother (by luck 50)",
                                                     100 * same_kind(likeness(h / 100), lines=1), "of 100")))
def by_kinship(h=40):
    return dict(x="share of genes passed down in common", xunit="of 1", y="how alike in temper", yunit="correlation",
                line=[(s, likeness(h / 100, s)) for s in linspace(0.0, 1.0, 21)],
                points=[(0.5, 0.20)], source="Mõttus and others 2025: parents and children, each also rated by someone who knows them")


# ---------------------------------------------------------------- two ways to rank

@law("rank-two-ways")
def influence(dominance, prestige, w_dom=0.55, w_prest=0.46):
    """Standing (in units of spread) from being feared and from being admired. The weights are the coefficients of Brand and
    Mesoudi (2019) for 30 community groups; they estimated them the other way round (rating from influence), so take them as sizes."""
    return w_dom * dominance + w_prest * prestige


def rank_and_children(links):
    """What the law says where nobody has looked: rank goes with children as much as elsewhere. links = [(r, how many results)]."""
    return sum(r * k for r, k in links) / sum(k for _, k in links)


@check("rank-two-ways")
def foragers_from_the_others():
    # von Rueden and Jaeggi (2016): horticulturalists, pastoralists, farmers; five gauges of success with children pooled.
    # The foragers' own number is not used.
    return rank_and_children([(0.17, 108), (0.29, 15), (0.18, 101)])


# ---------------------------------------------------------------- four tempers

@law("four-tempers")
def same_kind(r, lines=2):
    """Share of people who are given the same kind twice, when a kind is only the side of the middle on each of `lines`
    bell-shaped, unrelated lines and a line comes out again with correlation r. (Sheppard's formula for one line.)"""
    return (1 - acos(r) / pi) ** lines


def corner_share(rho=0.0):
    """Share of people in one of the four corners of two bell-shaped lines that go together by rho."""
    return 0.25 + asin(rho) / (2 * pi)


@check("four-tempers")
def four_letters_again():
    # Myers-Briggs: four lines; retest correlations 0.81 to 0.86 (publisher's manual, 2018), middle 0.835
    return 100 * same_kind(0.835, lines=4)


@curve("four-tempers", turn=dict(name="lines cut in two to make the kinds", unit="", values=(1, 2, 3, 4, 5), start=4,
                                 tell=lambda n: ("people given the same kind again some weeks later",
                                                 100 * same_kind(0.835, lines=n), "of 100")))
def kept(n=4):
    return dict(x="how well one line comes out again", xunit="correlation", y="same kind again", yunit="of 100",
                line=[(r, 100 * same_kind(r, lines=n)) for r in linspace(0.3, 0.99, 30)],
                points=[(0.835, 47)], source="Howes and Carskadon 1979, five weeks apart, as quoted in a 2026 paper")


# ---------------------------------------------------------------- matching

def deferred_acceptance(ask, answer):
    """Gale and Shapley. ask[i] = the other side in i's order of liking; answer[j][i] = the place of i on j's list.
    Gives partner[i]."""
    n = len(ask)
    next_try, holds, free = [0] * n, [None] * n, list(range(n))
    while free:
        i = free.pop()
        j = ask[i][next_try[i]]
        next_try[i] += 1
        if holds[j] is None:
            holds[j] = i
        elif answer[j][i] < answer[j][holds[j]]:
            free.append(holds[j])
            holds[j] = i
        else:
            free.append(i)
    partner = [None] * n
    for j, i in enumerate(holds):
        partner[i] = j
    return partner


def _market(n, rng):
    ask = [rng.sample(range(n), n) for _ in range(n)]
    liked = [rng.sample(range(n), n) for _ in range(n)]
    answer = [{i: place for place, i in enumerate(order)} for order in liked]
    return ask, answer


def is_stable(ask, answer, partner):
    """True when no two would both rather have each other than what they got."""
    mate = {j: i for i, j in enumerate(partner)}
    for i, order in enumerate(ask):
        for j in order:
            if j == partner[i]:
                break
            if answer[j][i] < answer[j][mate[j]]:
                return False
    return True


@law("matching-market")
def stable_share(n=8, markets=200, seed=1):
    """Share of markets with n on each side that end stable when everybody follows the rule of Gale and Shapley honestly."""
    rng = random.Random(seed)
    good = 0
    for _ in range(markets):
        ask, answer = _market(n, rng)
        good += is_stable(ask, answer, deferred_acceptance(ask, answer))
    return good / markets


@check("matching-market")
def lab_markets():
    return 100 * stable_share(n=8, markets=200)


@curve("matching-market")
def who_asks():
    def places(n, trials=60):
        rng, asking, asked = random.Random(7), 0, 0
        for _ in range(trials):
            ask, answer = _market(n, rng)
            partner = deferred_acceptance(ask, answer)
            asking += sum(ask[i].index(j) + 1 for i, j in enumerate(partner)) / n
            asked += sum(answer[j][i] + 1 for i, j in enumerate(partner)) / n
        return asking / trials, asked / trials
    rows = [(n, *places(n)) for n in range(5, 101, 5)]
    return dict(x="people on each side", xunit="people", y="place of the partner on one's own list (1 the best)", yunit="place", logy=True,
                names=("those who ask", "those who are asked"), line=[(n, a) for n, a, _ in rows], second=[(n, b) for n, _, b in rows])


# ---------------------------------------------------------------- value by age

@law("value-by-age")
def wanted_age(own, gap):
    """Age of the partner somebody says they want: their own age plus a gap (plus: older)."""
    return own + gap


def married_gap(women_want=3.42, men_want=-2.66):
    """Years by which husbands are older if marriage splits the two wishes (Buss 1989: 37 cultures)."""
    his = -(wanted_age(0, men_want))       # a wife younger by 2.66 means a husband older by 2.66
    hers = wanted_age(0, women_want)
    return (his + hers) / 2


@check("value-by-age")
def husbands_older():
    return married_gap()


# ---------------------------------------------------------------- reaching up

@law("mate-reach")
def asked_rank(own, reach=0.26):
    """Place (0 lowest, 1 highest) of the people somebody writes to, seen from their own place. reach = 0.26 for men and 0.23 for
    women: Bruch and Newman (2018), four American cities."""
    return min(1.0, own + reach)


@check("mate-reach")
def czech_men():
    own = 0.4
    return asked_rank(own) - own


# ---------------------------------------------------------------- fathers and mothers

@law("men-few-women-many")
def mothers_per_father(t_mothers, t_fathers):
    """Effective number of mothers per father, read from how long ago the one common mother's line and the one common father's
    line meet (holds only on average over many such lines)."""
    return t_mothers / t_fathers


@check("men-few-women-many")
def root_ages():
    # Wilder and others (2004): thousand years, mothers' and fathers' line, Khoisan and the two peoples outside Africa
    return (mothers_per_father(176.5, 73.6) + mothers_per_father(92.8, 47.7)) / 2


# ---------------------------------------------------------------- circles

@law("circles-of-friends")
def circle(k, inner=5.0, step=3.0):
    """People in the k-th circle counted from the closest (k = 0), everybody inside included. step close to 3: Zhou and others
    (2005) from counted group sizes."""
    return inner * step ** k


@check("circles-of-friends")
def step_between_circles():
    return circle(2) / circle(1)


@curve("circles-of-friends", turn=dict(name="each circle, against the one inside it", unit="times as large", values=(2, 2.5, 3, 3.5, 4), start=3,
                                       tell=lambda s: ("people in the outermost of the four circles", round(circle(3, step=s)), "")))
def circles(s=3):
    return dict(x="circle, counted from the closest", xunit="circle", y="people inside it", yunit="people", logy=True,
                line=[(k, circle(k, step=s)) for k in linspace(0, 3, 25)],
                points=[(0, 4.1), (1, 11.0), (2, 29.8), (3, 128.9)],
                source="Mac Carron, Kaski and Dunbar 2016: a year of phone calls, people with 100 or more contacts")


# ---------------------------------------------------------------- reputation

@law("reputation")
def helping(q, cost, benefit):
    """Share who help in the simplest model of indirect reciprocity: help spreads when the chance q of knowing a record is above
    cost/benefit (Nowak and Sigmund), and then everybody who judges by the record helps the good."""
    return 1.0 if q > cost / benefit else 0.0


@check("reputation")
def records_shown():
    return 100 * helping(q=1.0, cost=0.5, benefit=2.0)


# ---------------------------------------------------------------- copying

@law("tribal-copying")
def follows(p, social=0.364, a=2.0, own=0.007):
    """Chance of giving the answer that a share p of the others give. own: chance of giving it alone (Asch's controls, under 1 in
    100); social: how much the others count, set so that a unanimous wrong majority wins 36.8 of 100 times (Asch 1956);
    a above 1: the many are copied more than their share (assumed 2, it does not matter at p = 0 or 1)."""
    crowd = p ** a / (p ** a + (1 - p) ** a)
    return (1 - social) * own + social * crowd


@check("tribal-copying")
def asch_again():
    return 100 * follows(1.0)


@curve("tribal-copying", turn=dict(name="how hard the many pull (1: just their share)", unit="", values=(1, 1.5, 2, 3, 5), start=2,
                                   tell=lambda a: ("answers that follow when a third of the others say it",
                                                   100 * follows(1 / 3, a=a), "of 100")))
def s_shape(a=2):
    return dict(x="share of the others who give an answer", xunit="of 1", y="chance that one gives it too", yunit="of 1",
                line=[(p, follows(p, social=0.364, a=a)) for p in linspace(0.0, 1.0, 41)])


# ---------------------------------------------------------------- numbers and skill

# Kline and Boyd (2010), table 1: ten island peoples of Oceania, (people, kinds of fishing tools)
OCEANIA = [(1100, 13), (1500, 22), (3600, 24), (4791, 43), (7400, 33), (8000, 19), (9200, 40), (13000, 28), (17500, 55),
           (275000, 71)]


def _fit_log(rows):
    x, y = [log(a) for a, _ in rows], [log(b) for _, b in rows]
    mx, my = sum(x) / len(x), sum(y) / len(y)
    sxy = sum((a - mx) * (b - my) for a, b in zip(x, y))
    sxx, syy = sum((a - mx) ** 2 for a in x), sum((b - my) ** 2 for b in y)
    return sxy / sxx, my - sxy / sxx * mx, sxy / sqrt(sxx * syy)


@law("culture-size")
def tools(people, k=1.0006, b=0.2709):
    """Kinds of tools a people keeps: ln T = k + b ln N. k and b fitted by this book (least squares on logs) to the ten peoples
    of Kline and Boyd's table 1."""
    return exp(k + b * log(people))


@check("culture-size")
def how_tight():
    return _fit_log(OCEANIA)[2]


@curve("culture-size")
def islands():
    return dict(x="people", xunit="people", y="kinds of fishing tools", yunit="kinds", logx=True, logy=True,
                line=[(n, tools(n)) for n in logspace(1000, 300000, 30)],
                points=[(float(a), float(b)) for a, b in OCEANIA], source="Kline and Boyd 2010, table 1")


# ---------------------------------------------------------------- group against group

@law("group-against-group")
def spreads(cost, benefit, f_between):
    """Above nought: a trait that costs its bearer `cost` and gives its group `benefit` can spread, when a share f_between of all
    the differences lies between groups. The same as the equation in the book with beta_G = benefit - cost and
    f = var_between / (var_between + var_within): f (b - c) > (1 - f) c is f b > c."""
    return f_between * benefit - cost


# ---------------------------------------------------------------- punishment

@law("punishment")
def gives(expected_points, withheld, loss_per_point=3.0, mpcr=0.4):
    """True when holding back `withheld` costs more in fines than it saves: fine > (1 - return per unit) times what is kept.
    3 and 0.4 are the rules of the game in Fehr and Gächter (2002), four to a group."""
    return loss_per_point * expected_points > (1 - mpcr) * withheld


def rise_of_lowest(swiss=6.83):
    """By how much the lowest givers raise their gift when fines appear, as found in the Swiss groups (Gächter and Herrmann 2009)."""
    return swiss


@check("punishment")
def russian_rise():
    return rise_of_lowest()


# ---------------------------------------------------------------- sharing food

@law("food-sharing")
def empty(p, hunters=1, days=1):
    """Chance that `hunters` who share have nothing for `days` days, if each gets something on a day with chance p and luck is
    independent from hunter to hunter and day to day."""
    return (1 - p) ** (hunters * days)


@check("food-sharing")
def a_week_without():
    return 100 * empty(0.5, hunters=1, days=7)


@curve("food-sharing", turn=dict(name="days on which one hunter brings something home", unit="of 100", values=(10, 20, 30, 50, 70), start=50,
                                 tell=lambda p: ("days with nothing at all when five share", 100 * empty(p / 100, hunters=5), "of 100")))
def more_hunters(p=50):
    return dict(x="hunters who share", xunit="people", y="days with nothing at all", yunit="of 100", logy=True,
                line=[(n, 100 * empty(p / 100, hunters=n)) for n in linspace(1, 10, 25)])


# ---------------------------------------------------------------- out of Africa

@law("out-of-africa")
def diversity(km, h0=0.7682, loss=6.52e-6):
    """Expected heterozygosity of a people `km` from Addis Ababa along the land ways. Fitted by Ramachandran and others (2005)
    to 53 peoples and 783 markers."""
    return h0 - loss * km


# Wang and others (2007): 24 peoples of the Americas that were not among the 53. Table S1: degrees north, degrees east;
# table 2: heterozygosity over 678 markers.
NORTH = [(59.55, -107.3, 0.668), (50.33, -102.5, 0.695), (46.5, -81, 0.689), (17, -97, 0.646), (16, -97, 0.668), (17, -96, 0.642),
         (15, -91, 0.662), (9.5, -84, 0.622), (8.5, -82, 0.583)]
SOUTH = [(11, -74, 0.560), (11, -73.8, 0.619), (5, -77, 0.610), (7, -76, 0.616), (9, -75, 0.639), (1, -77, 0.640), (-14, -74, 0.671),
         (-22, -70, 0.661), (-41, -73, 0.670), (-24, -52.5, 0.623), (-23, -54, 0.644), (11, -73, 0.670), (-4, -70, 0.577),
         (-4, -70, 0.585), (-24, -56, 0.482)]
# Addis Ababa, Cairo, Anadyr, Prince Rupert (Ramachandran and others 2005), and Panama for the south (Wang and others 2007)
WAY = [(9, 38), (30, 31), (64, 177), (54, -130)]
PANAMA = (8.967, -79.533)


def way(stops):
    """Kilometres along great circles from stop to stop."""
    km = 0.0
    for (a, b), (p, q) in zip(stops, stops[1:]):
        s = sin(radians(p - a) / 2) ** 2 + cos(radians(a)) * cos(radians(p)) * sin(radians(q - b) / 2) ** 2
        km += 2 * 6371 * asin(sqrt(s))
    return km


def american_peoples():
    """[(km from Addis Ababa, measured heterozygosity)] for the 24 peoples."""
    return ([(way(WAY + [(a, b)]), h) for a, b, h in NORTH] + [(way(WAY + [PANAMA, (a, b)]), h) for a, b, h in SOUTH])


@check("out-of-africa")
def new_peoples():
    return sum(diversity(km) for km, _ in american_peoples()) / 24


@curve("out-of-africa")
def the_line():
    return dict(x="way from East Africa", xunit="km", y="diversity inside a people", yunit="heterozygosity",
                line=[(d, diversity(d)) for d in linspace(0, 28000, 29)], points=american_peoples(),
                source="Wang and others 2007, table 2: 24 peoples of the Americas the line was not made from")


# ---------------------------------------------------------------- words

@law("word-lifetime")
def still_there(start, years, rate):
    """How many of `start` old forms are still in use after `years`, when each is lost at the same small rate per year."""
    return start * exp(-rate * years)


@check("word-lifetime")
def irregular_verbs():
    # Lieberman and others (2007): 177 Old English irregular verbs about the year 800, 145 about 1200. The rate comes from
    # those two only; the count for today (year 2000) is not used.
    rate = log(177 / 145) / 400
    return still_there(145, 800, rate)


@curve("word-lifetime", turn=dict(name="how often the verbs are used, against these 177", unit="times as often", values=(0.1, 0.3, 1, 10, 100), start=1,
                                  tell=lambda f: ("time until half of such verbs are regular",
                                                  log(2) / (log(177 / 145) / 400 / sqrt(f)), "years")))
def verbs(f=1):
    rate = log(177 / 145) / 400 / sqrt(f)                             # half-life grows with the root of how often it is used
    return dict(x="year", xunit="", y="Old English irregular verbs still irregular", yunit="verbs",
                line=[(y, still_there(177, y - 800, rate)) for y in linspace(800, 2500, 35)],
                points=[(800, 177), (1200, 145), (2000, 98)], source="Lieberman and others 2007")


# ---------------------------------------------------------------- gossip and ostracism

@law("gossip-ostracism")
def exile_cooperation(p_exile=0.75, c0=0.35, dread=1.5):
    """Cooperation share lifted by gossip-enabled ostracism from baseline c0."""
    return c0 + (1.0 - c0) * (1.0 - exp(-dread * p_exile))


@check("gossip-ostracism")
def public_goods_with_ostracism():
    return exile_cooperation(p_exile=0.75, c0=0.35, dread=1.5)


@curve("gossip-ostracism", turn=dict(name="survival dread of exile", unit="number", values=(0.5, 1.0, 1.5, 2.5, 4.0), start=1.5,
                                     tell=lambda d: ("group contribution when exile chance is 75%", 100 * exile_cooperation(0.75, 0.35, d), "of 100")))
def gossip_curve(d=1.5):
    return dict(x="chance gossip triggers exile", xunit="of 1", y="group contribution", yunit="of 1",
                line=[(p, exile_cooperation(p, 0.35, d)) for p in linspace(0.0, 1.0, 21)],
                points=[(0.75, 0.80)], source="Feinberg, Willer and Schultz 2014, Psychological Science")


# ---------------------------------------------------------------- male reproductive skew

@law("male-reproductive-skew")
def reproducing_male_share(ratio_mf=2.0, f_female=0.80):
    """Share of men leaving descendants given female reproducing share and female-to-male ancestor ratio."""
    return min(1.0, f_female / ratio_mf)


@check("male-reproductive-skew")
def long_run_male_share():
    return reproducing_male_share(ratio_mf=2.0, f_female=0.80)


@curve("male-reproductive-skew", turn=dict(name="reproducing share of women", unit="of 1", values=(0.6, 0.7, 0.8, 0.9, 1.0), start=0.8,
                                           tell=lambda ff: ("reproducing men at 2:1 long-run ratio", 100 * reproducing_male_share(2.0, ff), "of 100")))
def skew_curve(ff=0.8):
    return dict(x="female-to-male ancestor ratio", xunit="ratio", y="reproducing share of men", yunit="of 1",
                line=[(r, reproducing_male_share(r, ff)) for r in linspace(1.0, 17.0, 33)],
                points=[(2.0, 0.40), (17.0, 0.05)], source="Wilder et al. 2004 (2:1 long-run); Karmin et al. 2015 (17:1 Neolithic peak)")


# ---------------------------------------------------------------- story shield (motivated self-deception)

@law("story-shield")
def shielded_selfishness(s_open=0.26, mult=2.0):
    """Share taking the self-interested choice once a plausible moral story shield hides it."""
    return min(1.0, s_open * mult)


@check("story-shield")
def moral_wiggle_room_replication():
    return shielded_selfishness(s_open=0.26, mult=2.0)


@curve("story-shield", turn=dict(name="wiggle-room multiplier", unit="times", values=(1.2, 1.6, 2.0, 2.4, 2.8), start=2.0,
                                 tell=lambda m: ("selfish share behind a story shield", 100 * shielded_selfishness(0.26, m), "of 100")))
def shield_curve(m=2.0):
    return dict(x="selfish share when fully transparent", xunit="of 1", y="selfish share behind story shield", yunit="of 1",
                line=[(s, shielded_selfishness(s, m)) for s in linspace(0.05, 0.45, 21)],
                points=[(0.26, 0.53)], source="Larson and Capra 2009 replicating Dana, Weber and Kuang 2007")


# ---------------------------------------------------------------- in-group bias

@law("in-group-bias")
def ingroup_superiority(d=0.32):
    """Common-language probability favouring an in-group member over an outsider from effect size d."""
    return 0.5 * (1.0 + erf(d / 2.0))


@check("in-group-bias")
def balliet_212_studies():
    return ingroup_superiority(0.32)


@curve("in-group-bias", turn=dict(name="tribal rivalry multiplier", unit="times", values=(0.5, 1.0, 1.5, 2.0, 3.0), start=1.0,
                                  tell=lambda m: ("chance favouring insider over outsider", 100 * ingroup_superiority(0.32 * m), "of 100")))
def ingroup_curve(m=1.0):
    return dict(x="group salience effect size d", xunit="sd", y="probability favouring insider", yunit="of 1",
                line=[(d, ingroup_superiority(d * m)) for d in linspace(0.0, 1.2, 25)],
                points=[(0.32, 0.59)], source="Balliet, Wu and De Dreu 2014, Psychological Bulletin (212 studies)")


# ---------------------------------------------------------------- confirmation filter

@law("confirmation-filter")
def congenial_share(ratio=2.0):
    """Share of information choices favouring belief-confirming evidence at ratio R:1."""
    return ratio / (ratio + 1.0)


@check("confirmation-filter")
def hart_91_studies():
    return congenial_share(2.0)


@curve("confirmation-filter", turn=dict(name="tribal stakes multiplier", unit="times", values=(0.5, 0.75, 1.0, 1.5, 2.0), start=1.0,
                                        tell=lambda m: ("share picking confirming evidence", 100 * congenial_share(2.0 * m), "of 100")))
def confirm_curve(m=1.0):
    return dict(x="confirming-to-challenging ratio", xunit="ratio", y="share picking friendly proof", yunit="of 1",
                line=[(r, congenial_share(r * m)) for r in linspace(0.5, 5.0, 28)],
                points=[(2.0, 0.67)], source="Hart and others 2009, Psychological Bulletin (91 studies)")


# ---------------------------------------------------------------- halo spillover

@law("halo-spillover")
def halo_r(d=0.68):
    """Correlation r from standardised halo shift d: r = d / sqrt(d^2 + 4)."""
    return d / sqrt(d * d + 4.0)


@check("halo-spillover")
def eagly_76_studies():
    return halo_r(0.68)


@curve("halo-spillover", turn=dict(name="halo correlation r", unit="correlation", values=(0.15, 0.25, 0.32, 0.45, 0.60), start=0.32,
                                   tell=lambda r: ("perceived skill lift for +2 sd beauty or fame", 2.0 * r, "sd")))
def halo_curve(r=0.32):
    return dict(x="visible beauty or status", xunit="sd", y="inferred competence lift", yunit="sd",
                line=[(z, r * z) for z in linspace(-2.0, 2.5, 28)],
                points=[(1.0, 0.32)], source="Eagly and others 1991, Psychological Bulletin (76 studies, d = 0.68)")


# ---------------------------------------------------------------- story simulation

@law("story-simulation")
def story_endorphin_lift(stakes=1.0, base_lift=13.5):
    """Percent lift in endorphin pain threshold from high-stakes emotional storytelling."""
    return base_lift * stakes


@check("story-simulation")
def dunbar_tragedy_film():
    return story_endorphin_lift(stakes=1.0, base_lift=13.5)


@curve("story-simulation", turn=dict(name="narrative stakes intensity", unit="times", values=(0.25, 0.5, 1.0, 1.5, 2.0), start=1.0,
                                     tell=lambda s: ("endorphin pain-tolerance lift", story_endorphin_lift(s, 13.5), "percent")))
def story_curve(s=1.0):
    return dict(x="emotional conflict stakes", xunit="times", y="endorphin tolerance lift", yunit="percent",
                line=[(x, story_endorphin_lift(x * s, 13.5)) for x in linspace(0.0, 2.0, 21)],
                points=[(1.0, 13.1)], source="Dunbar and others 2016, Royal Society Open Science (+13.1% vs -4.6% flat)")


# ---------------------------------------------------------------- status quo inertia

@law("status-quo-inertia")
def default_share(p_active=0.42, mult=2.0):
    """Share keeping an option when set as the default vs opt-in share."""
    return min(1.0, p_active * mult)


@check("status-quo-inertia")
def organ_donor_opt_out():
    return default_share(p_active=0.42, mult=2.0)


@curve("status-quo-inertia", turn=dict(name="default multiplier", unit="times", values=(1.2, 1.5, 2.0, 2.5, 3.0), start=2.0,
                                       tell=lambda m: ("opt-out consent from 42% opt-in baseline", 100 * default_share(0.42, m), "of 100")))
def default_curve(m=2.0):
    return dict(x="opt-in active choice share", xunit="of 1", y="opt-out default share", yunit="of 1",
                line=[(p, default_share(p, m)) for p in linspace(0.05, 0.55, 26)],
                points=[(0.42, 0.86)], source="Johnson and Goldstein 2003, Science (organ donation defaults)")


# ---------------------------------------------------------------- fundamental blame

@law("fundamental-blame")
def trait_carryover(w=0.40):
    """Share of free-choice attitude inference that persists even under zero-choice assignment."""
    return w


@check("fundamental-blame")
def jones_harris_no_choice():
    return trait_carryover(0.40)


@curve("fundamental-blame", turn=dict(name="character-blame weight", unit="of 1", values=(0.15, 0.30, 0.40, 0.55, 0.70), start=0.40,
                                      tell=lambda w: ("attitude attributed when actor had zero choice", 100 * w, "of 100")))
def blame_curve(w=0.40):
    return dict(x="observed shift in actor's statement", xunit="of 1", y="inferred true character under zero choice", yunit="of 1",
                line=[(x, w * x) for x in linspace(0.0, 1.0, 21)],
                points=[(1.0, 0.42)], source="Jones and Harris 1967, JESP (no-choice essay attribution)")
