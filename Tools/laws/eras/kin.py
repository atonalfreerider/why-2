"""Kin, queens and drones."""
from random import Random

from core import *


# --- hamilton -------------------------------------------------------------------------------------------------------------------
@law("hamilton")
def spreads(r, b, c):
    """Positive if a gene for helping spreads: r kinship, b young gained by the one helped, c young lost by the helper."""
    return r * b - c


@check("hamilton")
def cases_that_fit():
    # the rule: helping that costs young for life can only have spread where rb - c > 0. Cases drawn with a fixed seed, the gene
    # for helping followed for 2,000 generations from 1 in 10; of the first ten in which it took over, count those with rb - c > 0
    rng, taken, fit = Random(1), 0, 0
    while taken < 10:
        r, b, c_ = rng.uniform(0, 1), rng.uniform(0, 5), rng.uniform(0.05, 1)
        p = 0.1
        for _ in range(2000):
            w = 1 + 0.1 * spreads(r, b, c_)                   # one helper's gain to the gene, weak selection
            p = p * w / (p * w + 1 - p)
        if p > 0.9:
            taken += 1
            fit += spreads(r, b, c_) > 0
    return float(fit)


@curve("hamilton", turn=dict(name="young the helper gives up", unit="", values=(0.5, 1, 2, 3, 5), start=1,
                             tell=lambda lost: ("a cousin who is helped must gain more than", lost / 0.125, "young")))
def how_much_good(lost=1):
    return dict(x="kinship between helper and helped", xunit="r", y="extra young the helped must have", yunit="", logy=True,
                line=[(r, lost / r) for r in linspace(0.03, 1.0, 40)])   # no points: nothing of it was measured


# --- haplodiploid ---------------------------------------------------------------------------------------------------------------
@law("haplodiploid")
def workers_wish(r_sister=0.75, r_brother=0.25):
    """Investment in young queens for each unit in males that workers ought to want in a colony with one once-mated queen."""
    return r_sister / r_brother


@check("haplodiploid")
def three_to_one():
    return workers_wish()


@curve("haplodiploid")
def more_fathers():
    # with a queen mated to n males in equal shares, sisters are related by 1/4 + 1/(2n); brothers stay at 1/4
    return dict(x="males the queen mated with", xunit="males", y="females per male the workers want", yunit="investment",
                line=[(n, workers_wish(0.25 + 0.5 / n)) for n in linspace(1, 10, 37)])


# --- caste-pareto ---------------------------------------------------------------------------------------------------------------
@law("caste-pareto")
def best_mix(corners, shares):
    """A best design between tasks: the corners (the best body for each single task) mixed in the shares the tasks matter."""
    total = sum(shares)
    return tuple(sum(s * c[i] for s, c in zip(shares, corners)) / total for i in range(len(corners[0])))


# corners of the triangle of ammonoid shells (D: how open the coil, W: how fast it widens), read from Tendler and others (2015)
SHELLS = [(0.0, 1.0), (0.7, 1.35), (0.0, 4.6)]


def _inside(p, tri):
    sides = [(b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0]) for a, b in zip(tri, tri[1:] + tri[:1])]
    return all(s >= 0 for s in sides) or all(s <= 0 for s in sides)


def overlap(a, b, n=120):
    """Area shared by two triangles divided by the area they cover together."""
    both = either = 0
    for x in linspace(min(p[0] for p in a + b), max(p[0] for p in a + b), n):
        for y in linspace(min(p[1] for p in a + b), max(p[1] for p in a + b), n):
            i, j = _inside((x, y), a), _inside((x, y), b)
            both += i and j
            either += i or j
    return both / either


@check("caste-pareto")
def refilled_after_mass_death():
    # the law: the tasks stay the same, so the corners stay, so the triangle filled afresh after a mass death is the same one
    rng = Random(1)
    before = [best_mix(SHELLS, [rng.random() for _ in range(3)]) for _ in range(3)]
    assert all(_inside(p, SHELLS) for p in before)
    return overlap(SHELLS, SHELLS)


@curve("caste-pareto")
def shell_triangle():
    loop = SHELLS + SHELLS[:1]
    line = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(loop, loop[1:]) for t in linspace(0, 1, 12)]
    return dict(x="how open the coil is (D)", xunit="", y="how fast the shell widens (W)", yunit="times per turn", line=line)


# --- size-number ----------------------------------------------------------------------------------------------------------------
@law("size-number")
def number_of_young(budget, size):
    """How many young of one size a given store makes."""
    return budget / size


def best_size(least, rise=1.0, c=1.0):
    """Smith and Fretwell: the size of young that gives most survivors, if survival is 1 - (least/size)^c above a least size."""
    worth = lambda m: rise * (1 - (least / m) ** c) / m
    slope = lambda m: worth(m * 1.0001) - worth(m * 0.9999)
    return solve(slope, least * 1.0001, least * 50, 100)


@check("size-number")
def power_of_size():
    return log(number_of_young(100.0, 10.0) / number_of_young(100.0, 1.0)) / log(10.0)


@curve("size-number", turn=dict(name="least size that can live", unit="units of store", values=(1, 1.25, 1.5, 2, 3), start=1,
                                tell=lambda least: ("for the most survivors a mother makes out of 100 units", round(number_of_young(100.0, best_size(least, c=2))), "young")))
def survivors(least=1.0):
    return dict(x="size of each young", xunit="units of store", y="young that survive", yunit="per 100 units of store",
                line=[(m, number_of_young(100.0, m) * (1 - (least / m) ** 2)) for m in linspace(least, 8.0, 50)])


# --- parent-offspring -----------------------------------------------------------------------------------------------------------
@law("parent-offspring")
def stops_at(r=0.5):
    """Cost to later young, per unit of gain to this one, at which the parent wants care to stop (first number) and at which the
    young does (second), r being the kinship between this young and the later ones."""
    return 1.0, 1.0 / r


def queens_wish(r_daughter=0.5, r_son=0.5):
    """Investment in daughters for each unit in sons that suits an ant queen (her kinship to each, the same)."""
    return r_daughter / r_son


@check("parent-offspring")
def queen_gets_her_way():
    return queens_wish()


@curve("parent-offspring")
def conflict():
    return dict(x="kinship with later brothers and sisters", xunit="r", y="cost per gain at which the young would stop", yunit="C/B", logy=True,
                line=[(r, stops_at(r)[1]) for r in linspace(0.05, 1.0, 40)])


# --- harem-skew -----------------------------------------------------------------------------------------------------------------
# number of females in season at the same time at each of 33 conceptions at Gombe (Wroblewski and others 2009, table 1)
IN_SEASON = [6, 8, 6, 5, 11, 1, 3, 4, 4, 2, 1, 5, 5, 5, 5, 4, 3, 2, 2, 3, 3, 3, 1, 2, 7, 7, 6, 2, 3, 3, 4, 1.5, 2]


@law("harem-skew")
def sired_by(rank, fertile):
    """Chance that the male of this rank fathers a conception when so many females are fertile at once: each of the top males
    holds one (Altmann 1962)."""
    return 1.0 / fertile if rank <= fertile else 0.0


@check("harem-skew")
def alpha_share():
    return 100 * sum(sired_by(1, n) for n in IN_SEASON) / len(IN_SEASON)


@curve("harem-skew")
def share_by_rank():
    return dict(x="rank of the male", xunit="1 = top", y="share of young fathered", yunit="per 100",
                line=[(k, 100 * sum(sired_by(k, n) for n in IN_SEASON) / len(IN_SEASON)) for k in range(1, 12)],
                points=[(1, 30.3)], source="Wroblewski et al. 2009, Gombe chimpanzees")


# --- hawk-dove ------------------------------------------------------------------------------------------------------------------
@law("hawk-dove")
def share_of_hawks(V, C):
    """Share of fighters at which neither way of behaving pays better: V the value of the prize, C the cost of a wound."""
    return min(1.0, V / C)


@check("hawk-dove")
def lab_players():
    return 100 * share_of_hawks(12.0, 18.0)


# two who meet both fight in p x p of all meetings
@curve("hawk-dove", turn=dict(name="worth of the prize", unit="times the plain one", values=(0.5, 1, 1.5, 2, 3), start=1,
                              tell=lambda prize: ("meetings that end in a real fight, where losing costs four plain prizes", 100 * share_of_hawks(prize, 4.0) ** 2, "in 100")))
def hawks_against_cost(prize=1.0):
    return dict(x="cost of a lost fight", xunit="times the plain prize", y="share that fights", yunit="per 100",
                line=[(k, 100 * share_of_hawks(prize, k)) for k in linspace(0.5, 8, 60)],
                points=[(1.5, 69.06)], source="Oprea, Henwood and Friedman 2011")


# --- rank-order -----------------------------------------------------------------------------------------------------------------
def straight_by_chance(n):
    """Chance that n animals stand in a straight order if every pair is settled by a coin."""
    return factorial(n) / 2 ** (n * (n - 1) // 2)


@law("rank-order")
def straight(wins):
    """True if a table of who beats whom (wins[i][j]) is a straight order: the numbers of wins are all different."""
    return sorted(sum(row) for row in wins) == list(range(len(wins)))


@check("rank-order")
def groups_of_four():
    # the law as it was long held: each animal has a strength of its own and the stronger of a pair wins; 22 groups, fixed seed
    rng, hit = Random(1), 0
    for _ in range(22):
        s = [rng.gauss(0, 1) for _ in range(4)]
        hit += straight([[int(a > b) for b in s] for a in s])
    return 100 * hit / 22


@curve("rank-order")
def chance_of_straight():
    return dict(x="animals in the group", xunit="", y="chance of a straight order if coins decide", yunit="per 100", logy=True,
                line=[(n, 100 * straight_by_chance(n)) for n in range(3, 13)],
                points=[(4, 93.2)], source="Chase et al. 2002, groups of four cichlid fish (measured, not by chance)")


# --- reciprocity ----------------------------------------------------------------------------------------------------------------
@law("reciprocity")
def patience_needed(T, R_, P):
    """Least chance of another round at which keeping faith can pay against the strictest answer (never helping again)."""
    return (T - R_) / (T - P)


@check("reciprocity")
def refusals_when_it_cannot_pay():
    # Dal Bo and Frechette's game: 50 for cheating, 32 each for helping, 25 each for neither; chance of another round one half
    return 100.0 if 0.5 < patience_needed(50, 32, 25) else 0.0


@curve("reciprocity", turn=dict(name="pay for cheating a helper", unit="points", values=(50, 52, 55, 60, 65), start=50,
                                tell=lambda cheat: ("chance of another round needed, if both get 45 for helping", 100 * patience_needed(cheat, 45, 25), "in 100")))
def reward_and_patience(cheat=50):
    return dict(x="pay when both help", xunit="points (25 when neither does)", y="least chance of another round", yunit="",
                line=[(x, patience_needed(cheat, x, 25)) for x in linspace(27, 49, 40)])


# --- safety-in-numbers ----------------------------------------------------------------------------------------------------------
@law("safety-in-numbers")
def risk_each(N, risk_alone):
    """Chance for one of N to be the one taken, if an attack that would get a lone animal with risk_alone takes one of the group."""
    return risk_alone / N


@check("safety-in-numbers")
def alive_in_the_band():
    # alone, 50 to 60 of 100 crickets died in two days; a marching band has many thousands (10,000 taken here)
    return 100 * (1 - risk_each(1e4, 0.55))


@curve("safety-in-numbers")
def thinner_risk():
    return dict(x="animals together", xunit="", y="risk for each", yunit="per 100 of a lone one's", logx=True, logy=True,
                line=[(n, 100 * risk_each(n, 1.0)) for n in logspace(1, 10000, 30)])


# --- social-brain ---------------------------------------------------------------------------------------------------------------
@law("social-brain")
def group_size(neocortex_ratio):
    """Dunbar's line for primates: log10 N = 0.093 + 3.389 log10 (new cortex / rest of the brain)."""
    return 10 ** (0.093 + 3.389 * log10(neocortex_ratio))


@check("social-brain")
def people_known():
    return group_size(4.1)


@curve("social-brain")
def cortex_and_group():
    return dict(x="new cortex for each part of the rest of the brain", xunit="ratio", y="group size", yunit="animals", logx=True, logy=True,
                line=[(c_, group_size(c_)) for c_ in logspace(1.2, 4.1, 30)],
                points=[(4.1, 291)], source="McCarty et al. 2001: people an American knows (another way of counting)")


# --- life-history-pace ----------------------------------------------------------------------------------------------------------
@law("life-history-pace")
def years_to_grown(adult_life, k):
    """Years from weaning to the first young, as the share k of the average adult lifespan (k = alpha times M)."""
    return k * adult_life


# orang-utan, gorilla, chimpanzee: average adult years left and years from weaning to maturity (Hawkes and others 1998, table 1)
APES = [(17.9, 8.3), (13.9, 6.3), (17.9, 8.2)]


@check("life-history-pace")
def human_from_apes():
    k = sum(a / life for life, a in APES) / len(APES)
    return years_to_grown(32.9, k)


@curve("life-history-pace")
def longer_life_later_young():
    k = sum(a / life for life, a in APES) / len(APES)
    return dict(x="average adult lifespan", xunit="years", y="weaning to maturity", yunit="years",
                line=[(x, years_to_grown(x, k)) for x in linspace(5, 40, 36)],
                points=APES + [(32.9, 14.5)], source="Hawkes et al. 1998, table 1 (great apes and foragers)")
