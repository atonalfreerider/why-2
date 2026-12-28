"""Genes, sex and selection."""
from math import expm1

from core import *


# ---- Hardy and Weinberg --------------------------------------------------------------------------------------------------
@law("hardy-weinberg")
def hardy_weinberg(p):
    """Shares of the three kinds of pair (AA, Aa, aa) when one form of a gene has the share p and mating is blind."""
    q = 1 - p
    return p * p, 2 * p * q, q * q


@check("hardy-weinberg")
def hfe_carriers():
    """UK Biobank, 451,243 people: from the 2,890 with two copies of C282Y alone, how many should carry one?"""
    people, double = 451243, 2890
    q = sqrt(double / people)
    return hardy_weinberg(1 - q)[1] * people


@curve("hardy-weinberg")
def carriers_curve():
    return dict(x="share of one form of the gene", xunit="", y="share of people", yunit="", names=("with one copy", "with two copies"),
                line=[(q, hardy_weinberg(1 - q)[1]) for q in linspace(0, 1, 41)], second=[(q, hardy_weinberg(1 - q)[2]) for q in linspace(0, 1, 41)],
                points=[((2 * 2890 + 64444) / (2 * 451243), 64444 / 451243)],
                source="Pilling and others 2019, BMJ, table 1 (HFE C282Y in UK Biobank)")


# ---- one step of selection -------------------------------------------------------------------------------------------------
@law("selection-step")
def selected_share(p0, s, generations):
    """Share of a type that leaves 1+s young for each 1 of the rest, after so many generations (no mixing of genes)."""
    odds = p0 / (1 - p0) * (1 + s) ** generations
    return odds / (1 + odds)


@check("selection-step")
def alpha_half():
    """Days from late December 2020 until the Alpha variant was half of all US infections.
    Start 0.2 per 100 (two weeks to 2 January 2021, CDC). Volz and others (England, posted on 30 December 2020) give 0.49 to
    0.53 per generation of 6.5 days as the slope of the log odds, so the odds grow by exp(0.51) each generation: 1 + s = 1.67."""
    s = expm1(0.51)
    n = solve(lambda g: selected_share(0.002, s, g) - 0.5, 0, 100)
    return n * 6.5


# Black (carbonaria) and all other peppered moths caught at Caldy Common, England: Grant and Clarke 1999, table 1.
CALDY = [(1959, 264, 19), (1960, 212, 13), (1961, 401, 30), (1962, 747, 55), (1963, 910, 85), (1964, 573, 62), (1965, 431, 47),
         (1966, 273, 26), (1967, 366, 31), (1968, 425, 52), (1969, 565, 45), (1970, 770, 78), (1971, 188, 19), (1972, 247, 29),
         (1973, 283, 35), (1974, 277, 36), (1975, 233, 36), (1976, 371, 75), (1977, 428, 62), (1978, 296, 59), (1979, 498, 134),
         (1980, 482, 155), (1981, 296, 111), (1982, 88, 34), (1983, 445, 244), (1984, 215, 137), (1985, 460, 400),
         (1986, 382, 423), (1987, 182, 262), (1988, 73, 106),
         (1989, 65, 154), (1990, 51, 103), (1991, 241, 692), (1992, 259, 861), (1993, 63, 211), (1994, 65, 283),
         (1995, 46, 215), (1996, 17, 184), (1997, 17, 221), (1998, 26, 200)]


def black_moths(f0, s, years):
    """Share of black moths after so many yearly generations when the black form (dominant) leaves 1-s young for each 1."""
    q = 1 - sqrt(1 - f0)                       # share of the black gene
    for _ in range(years):
        f = 1 - (1 - q) ** 2
        q = q * (1 - s) / (1 - s * f)
    return 1 - (1 - q) ** 2


BLACK_1959 = CALDY[0][1] / (CALDY[0][1] + CALDY[0][2])
SEEN = [(y, b / (b + o)) for y, b, o in CALDY]
# s is fitted here to these very points by least squares: 0.148
LOST = min((k / 1000 for k in range(50, 300)), key=lambda s: sum((black_moths(BLACK_1959, s, y - 1959) - v) ** 2 for y, v in SEEN))


def years_until_half(s):
    """Years from 1959 until fewer than half of the moths are black."""
    return next(n for n in range(1000) if black_moths(BLACK_1959, s, n) < 0.5)


@curve("selection-step", turn=dict(name="share of their young that black moths lose", unit="", values=(0.05, 0.1, LOST, 0.2, 0.3), start=LOST,
                                   tell=lambda s: ("from 1959 until fewer than half of the moths are black", years_until_half(s), "years")))
def moths(s=LOST):
    return dict(x="year", xunit="", y="black among peppered moths near Liverpool", yunit="share",
                line=[(y, black_moths(BLACK_1959, s, y - 1959)) for y in range(1959, 1999)], points=SEEN,
                source="Grant and Clarke 1999, J. Lepidopterists' Society 53, table 1; line: selection fitted to these points")


# ---- the breeder's equation --------------------------------------------------------------------------------------------------
@law("breeders-equation")
def response(h2, S):
    """Change of the next generation = heritability times the lead of those that bred (or lived)."""
    return h2 * S


@check("breeders-equation")
def finches_2005():
    """Daphne Major: shrinking of beak size in G. fortis, in standard deviations.
    S: mean of males 1.02 and females 0.92 (PC1 beak, 2004). h2 = 0.855: middle of the range the Grants used (their forecast
    0.66 to 1.00 is this S times the 95% limits of heritability, measured in earlier years on parents and young)."""
    S = (1.02 + 0.92) / 2
    return response((0.66 + 1.00) / 2 / S, S)


def breed_from(h2, gain):
    """Of 100 in a bell-shaped crowd, how many of the best one may breed from if the young are to gain so much at once, all in standard
    deviations. Those above z lead by (height of the bell at z) / (share above z), and that lead must be gain / h2."""
    above = lambda z: 0.5 * erfc(z / sqrt(2))
    lead = lambda z: exp(-z * z / 2) / sqrt(2 * pi) / above(z)
    return 100 * above(solve(lambda z: lead(z) - gain / h2, -8, 8, 60))


@curve("breeders-equation", turn=dict(name="share of the difference that is inherited", unit="", values=(0.1, 0.3, 0.5, 0.7, 0.855), start=0.855,
                                      tell=lambda h2: ("to gain a quarter of a standard deviation, breed only from the best", breed_from(h2, 0.25), "in 100")))
def finch_line(h2=0.855):
    return dict(x="lead of the survivors", xunit="standard deviations", y="change in the young", yunit="standard deviations",
                line=[(S, response(h2, S)) for S in linspace(0, 1.2, 25)],
                points=[(0.97, 0.70)], source="Grant and Grant 2006, Science 313: 224 (size of the two numbers, both downward)")


# ---- Price ----------------------------------------------------------------------------------------------------------------------
@law("price-equation")
def price(selection, carrying_over):
    """Change of a mean = what comes from who leaves how many (cov(w,z)/mean w) + what changes on the way from parent to young
    (mean of w times change, over mean w). Each may be given as one number or as a list of its parts."""
    total = lambda x: sum(x) if isinstance(x, (list, tuple)) else x
    return total(selection) + total(carrying_over)


@check("price-equation")
def soay_sheep():
    """Yearly change in August weight of female Soay sheep, grams (Ozgul and others 2009). Selection: viability +153,
    fertility +32. The other parts: growth +1056, survival mix +251, birth mix +659, young minus mothers -2220. A seventh small
    term is not printed. All from the same sheep, so this checks the bookkeeping only."""
    return price([153, 32], [1056, 251, 659, -2220])


# ---- Kimura ---------------------------------------------------------------------------------------------------------------------
@law("fixation")
def fixation(p, s, N):
    """Chance that a form with share p and advantage s per copy takes over a population of N breeding diploids (Kimura 1962)."""
    if abs(N * s) < 1e-9:
        return p
    return expm1(-4 * N * s * p) / expm1(-4 * N * s)


@check("fixation")
def buri_share():
    """Buri's second series: of the fly cultures that ended with one eye-colour gene only, the share that kept bw75, if the two
    genes are alike (s = 0) and both start at one half."""
    return fixation(0.5, 0.0, 11.5)


@curve("fixation", turn=dict(name="copies of the new form there are now", unit="of 2,000", values=(1, 3, 10, 30, 100), start=1,
                             tell=lambda copies: ("chance to take over with an advantage of 1 in 100", 100 * fixation(copies / 2000, 0.01, 1000), "in 100")))
def one_new_copy(copies=1):
    N = 1000
    return dict(x="advantage of the new form", xunit="", y="chance that it takes over", yunit="", logx=True, logy=True,
                line=[(s, fixation(copies / (2 * N), s, N)) for s in logspace(1e-5, 0.1, 40)])


# ---- the molecular clock ----------------------------------------------------------------------------------------------------
@law("molecular-clock")
def neutral_rate(mu_per_generation, generation_years):
    """Neutral changes per site per year = new mutations per site per generation / years per generation (Kimura 1968)."""
    return mu_per_generation / generation_years


@check("molecular-clock")
def from_families():
    """Billionths of a change per site per year, from families alone: 1.20e-8 per generation at a father's age of 29.7 years
    (Kong and others 2012, Iceland)."""
    return neutral_rate(1.20e-8, 29.7) * 1e9


# two lines part and both gather changes, so a difference of 1 in 1,000 took half of 1/1,000 divided by the rate. The years from parent
# to child are not turned: older fathers hand on more new changes (Kong and others 2012), so the two do not move one without the other
@curve("molecular-clock", turn=dict(name="new changes from parent to child", unit="in 100 million letters", values=(0.8, 1, 1.2, 1.5, 2, 2.5), start=1.2,
                                    tell=lambda new: ("two copies of a piece of DNA that differ at one letter in 1,000 parted", 0.001 / 2 / neutral_rate(new / 1e8, 29.7), "years ago")))
def missing(new=1.2):
    r = neutral_rate(new / 1e8, 29.7)
    return dict(x="age of a genome", xunit="years", y="changes it lacks against ours", yunit="per million sites",
                line=[(t, r * t * 1e6) for t in linspace(0, 100000, 30)])


# ---- drift -----------------------------------------------------------------------------------------------------------------------
@law("drift-coalescent")
def heterozygosity(H0, N, t):
    """Chance that two gene copies still differ after t generations in N breeding diploids, without new mutation."""
    return H0 * (1 - 1 / (2 * N)) ** t


def years_to_common_ancestor(N, n, generation):
    """Coalescent: mean time back to the one ancestor of n gene copies, 4N(1 - 1/n) generations (Kingman 1982)."""
    return 4 * N * (1 - 1 / n) * generation


@check("drift-coalescent")
def buri_mixed():
    """Buri: 16 flies in each culture, start at one half of each gene (mixture 0.5), 19 generations."""
    return heterozygosity(0.5, 16, 19)


@curve("drift-coalescent", turn=dict(name="animals that breed", unit="", values=(5, 11, 16, 30, 100), start=16,
                                     tell=lambda N: ("chance that two genes still differ after 20 generations", 100 * heterozygosity(0.5, N, 20), "in 100")))
def decay(N=16):
    return dict(x="generations", xunit="", y="chance that two genes differ", yunit="", ground=0,
                line=[(t, heterozygosity(0.5, N, t)) for t in range(0, 31)],
                points=[(0, 0.5), (19, 0.204)],
                source="Buri 1956, series II, bars drawn by Birkner 2013; 0.204 worked out from the row of generation 19")


# ---- mutation against selection ----------------------------------------------------------------------------------------------
@law("mutation-balance")
def balance(u, h, s=1.0):
    """Share of a harmful gene form that stays: new mutations u per generation against the loss h*s in those with one copy."""
    return u / (h * s)


@check("mutation-balance")
def lethal_chromosomes():
    """Per 100 second chromosomes of wild fruit flies, how many carry a lethal? New lethals: 0.0060 per chromosome per generation
    (Mukai and others, laboratory). Loss in one copy: h = 0.025 (laboratory viability, Hiraizumi and Crow 1960: 2 to 3 per 100).
    Lethals per chromosome then number u/h on average; by chance alone 1 - exp(-u/h) of chromosomes carry at least one."""
    return 100 * (1 - exp(-balance(0.0060, 0.025)))


@curve("mutation-balance", turn=dict(name="new lethal changes in 1,000 chromosomes", unit="each generation", values=(2, 4, 6, 10, 20), start=6,
                                     tell=lambda new: ("chromosomes with a lethal change, if one copy costs 2.5 of 100 young", 100 * (1 - exp(-balance(new / 1000, 0.025))), "of 100")))
def lethals_by_loss(new=6):
    return dict(x="loss of a carrier with one copy", xunit="", y="chromosomes with a lethal", yunit="per 100",
                line=[(h, 100 * (1 - exp(-balance(new / 1000, h)))) for h in linspace(0.01, 0.08, 36)],
                points=[(0.025, 25)], source="median of published surveys, as given by Marion and others 2026, PLOS Biology")


# ---- sex and its cost ----------------------------------------------------------------------------------------------------------
@law("sex-cost-red-queen")
def asexual_share(q, c=2.0, generations=1):
    """Share of females that clone themselves, when each leaves c times as many daughters as a sexual female."""
    for _ in range(generations):
        q = c * q / (1 + q * (c - 1))
    return q


@check("sex-cost-red-queen")
def snails():
    """Potamopyrgus snails in outdoor tanks: 29 per 100 clones among the mothers; share among the young if clones pay no males."""
    return 100 * asexual_share(0.29, 2.0)


def lead_of_cloner(sons):
    """c of the law: she makes daughters only, the sexual mother so many sons among 100 young."""
    return 100 / (100 - sons)


def nine_of_ten(sons):
    """The first generation in which nine of ten females clone, begun with 29 of 100."""
    return next(n for n in range(1000) if asexual_share(0.29, lead_of_cloner(sons), n) >= 0.9)


@curve("sex-cost-red-queen", turn=dict(name="sons among the young of a sexual mother", unit="of 100", values=(10, 20, 35, 50, 60), start=50,
                                       tell=lambda sons: ("females that clone grow from 29 to 90 in 100 within", nine_of_ten(sons), "generations")))
def takeover(sons=50):
    c = lead_of_cloner(sons)
    return dict(x="generations", xunit="", y="females that clone", yunit="share",
                line=[(n, asexual_share(0.29, c, n)) for n in range(0, 13)],
                points=[(0, 0.29), (1, 0.464)], source="Gibson, Delph and Lively 2017, Evolution Letters (29 per 100, then 1.60 times)")


# ---- sons and daughters ----------------------------------------------------------------------------------------------------
@law("sex-ratio")
def share_of_sons(cost_son=1.0, cost_daughter=1.0):
    """Fisher: at rest, as much is spent on all sons as on all daughters, so sons / all = cost of a daughter / both costs."""
    return cost_daughter / (cost_son + cost_daughter)


def local_mates(n, cost_son=1):
    """Hamilton 1967: share of sons when only n mothers' young mate among themselves (simple two-sex-chromosome case).
    What the argument fixes is the spending, (n-1)/(2n) of it on sons: where a son costs more than a daughter, that makes fewer sons."""
    return (n - 1) / ((n - 1) + (n + 1) * cost_son)


@check("sex-ratio")
def boys():
    return 100 * share_of_sons(1.0, 1.0)


@curve("sex-ratio", turn=dict(name="cost of a son", unit="times that of a daughter", values=(0.5, 0.75, 1, 1.5, 2), start=1,
                              tell=lambda cost: ("sons among 100 young, where anyone may mate with anyone", 100 * share_of_sons(cost, 1.0), "")))
def few_mothers(cost=1):
    return dict(x="mothers whose young mate among themselves", xunit="", y="sons among all young", yunit="share",
                line=[(n, local_mates(n, cost)) for n in range(1, 21)])


# ---- runaway ----------------------------------------------------------------------------------------------------------------------
@law("runaway-choice")
def preference_follows(dz, G_tp, G_t):
    """Lande 1981: when the male trait shifts by dz, the female preference shifts by (G_tp / G_t) * dz, because the genes for
    both travel together. G_tp: shared heritable variation of trait and preference; G_t: heritable variation of the trait."""
    return G_tp / G_t * dz


# ---- costly signals ----------------------------------------------------------------------------------------------------------
@law("costly-signal")
def honest_share(gain, cost_strong, cost_weak):
    """Share of signals that tell the truth, two types in equal numbers, one signal that may be sent or not.
    If sending pays for the strong and not for the weak (cost_strong < gain < cost_weak), the signal tells them apart: 1.
    Otherwise both do the same or choose blindly, and a guess is right half the time: 0.5."""
    return 1.0 if cost_strong < gain < cost_weak else 0.5


@check("costly-signal")
def game_gap():
    """Points of honesty gained when only the weak pay dearly for faking (payoffs in units of the gain)."""
    return 100 * (honest_share(1.0, 0.0, 2.0) - honest_share(1.0, 0.0, 0.0))


@curve("costly-signal")
def signal_by_quality():
    """Grafen's case with cost s/q and gain b times the quality others read: the honest signal is s = b (q^2 - q0^2) / 2."""
    b, q0 = 1.0, 0.2
    return dict(x="quality of the sender", xunit="", y="size of the honest signal", yunit="",
                line=[(q, b * (q * q - q0 * q0) / 2) for q in linspace(q0, 2, 30)])


# ---- Bateman -------------------------------------------------------------------------------------------------------------------
@law("bateman")
def gradient(mates, young):
    """Bateman gradient: the slope of number of young on number of mates."""
    mx, my = sum(mates) / len(mates), sum(young) / len(young)
    return sum((x - mx) * (y - my) for x, y in zip(mates, young)) / sum((x - mx) ** 2 for x in mates)


@check("bateman")
def females():
    """Bateman's picture: a female's first mate fills all her eggs (say 100), further mates add nothing."""
    mates = [1, 2, 3, 4, 5]
    return gradient(mates, [100 for m in mates])


@curve("bateman", turn=dict(name="males who share each clutch", unit="", values=(1, 2, 3, 4, 5), start=2,
                            tell=lambda sharing: ("a male with ten mates against a female with ten", 10 / sharing, "times as many young")))
def two_sexes(sharing=2):
    """Illustration: every female lays 100 eggs and one mate is enough; a male shares each clutch with one rival (or none, or more)."""
    return dict(x="mates", xunit="", y="young of one animal", yunit="", names=("males", "females"),
                line=[(m, 100 / sharing * m) for m in range(0, 11)], second=[(m, 100.0 if m else 0.0) for m in range(0, 11)])


# ---- the slowing climb -------------------------------------------------------------------------------------------------------
@law("fitness-power-law")
def fitness(t, a=0.0950, b=0.00515):
    """Growth speed against the ancestor after t generations: (b t + 1)^a.
    a and b fitted by Lenski and others to the mean of 12 E. coli lines up to 50,000 generations (Wiser and others 2013)."""
    return (b * t + 1) ** a


@check("fitness-power-law")
def next_ten_thousand():
    """Gain from 50,000 to 60,000 generations, in per cent: later than all data used for a and b."""
    return 100 * (fitness(60000) / fitness(50000) - 1)


@curve("fitness-power-law")
def climb():
    return dict(x="generations of bacteria", xunit="", y="growth speed against the ancestor", yunit="times",
                line=[(t, fitness(t)) for t in linspace(0, 80000, 41)])


# ---- after a mass death --------------------------------------------------------------------------------------------------------
@law("diversity-recovery")
def largest_mass(t, M0=6.92, K=13182.57, a=0.08):
    """Largest land mammal (kg) t million years after the dinosaurs: a Gompertz climb to a ceiling K.
    M0, K and a fitted by Smith and others 2010 to the largest mammal of each sub-epoch, all continents together. They do not say
    where t begins; their printed turning point (42.9 million years ago) fits a start some 3 million years before the event."""
    return K * exp(-log(K / M0) * exp(-a * t))


@check("diversity-recovery")
def seven_hundred_thousand():
    return largest_mass(0.7)


@curve("diversity-recovery", turn=dict(name="weight of the largest survivor", unit="kilograms", values=(1, 3, 6.92, 20, 50), start=6.92,
                                       tell=lambda M0: ("largest land mammal after 10 million years", largest_mass(10, M0), "kilograms")))
def mammals(M0=6.92):
    return dict(x="time since the dinosaurs died", xunit="million years", y="largest land mammal", yunit="kg", logy=True,
                line=[(t, largest_mass(t, M0)) for t in linspace(0, 40, 41)],
                points=[(0.1, 6), (0.3, 20), (0.7, 47)],
                source="Lyson and others 2019, Denver Basin, as given by Science in the Classroom")


# ---- the print of a world --------------------------------------------------------------------------------------------------
@law("fossil-mirror")
def warmth_from_leaves(percent_entire, a=1.14, b=0.306):
    """Mean yearly warmth (C) from the share of tree species with smooth-edged leaves.
    a, b: Wolfe 1979, fitted to living forests of East Asia (as used by Fricke and Wing 2004)."""
    return a + b * percent_entire


@check("fossil-mirror")
def green_river():
    """Latham flora, Green River basin, Wyoming: half of 17 species have smooth edges."""
    return warmth_from_leaves(50)


@curve("fossil-mirror")
def leaf_line():
    return dict(x="species with smooth-edged leaves", xunit="per 100", y="mean warmth of the year", yunit="degrees C",
                line=[(p, warmth_from_leaves(p)) for p in linspace(10, 95, 30)],
                points=[(50, 18.3)], source="Fricke and Wing 2004: oxygen in teeth and fish scales, Bighorn basin, 53 million years")


# ---- forms foretold ------------------------------------------------------------------------------------------------------------
@law("predicted-forms")
def tongue_for_flower(spur, nectar):
    """A moth that pollinates must reach the nectar: tongue at least the spur minus the height to which nectar stands."""
    return spur - nectar


@check("predicted-forms")
def darwins_moth():
    """Darwin 1862: spurs of 11.5 inches, nectar in the lowest inch and a half; in cm."""
    return tongue_for_flower(11.5, 1.5) * 2.54


@curve("predicted-forms", turn=dict(name="height of the nectar in the spur", unit="centimetres", values=(0, 2, 1.5 * 2.54, 6, 8), start=1.5 * 2.54,
                                    tell=lambda nectar: ("tongue needed for Darwin's orchid", tongue_for_flower(11.5 * 2.54, nectar), "centimetres")))
def spur_and_tongue(nectar=1.5 * 2.54):
    return dict(x="depth of the flower's spur", xunit="cm", y="tongue needed to reach the nectar", yunit="cm",
                line=[(d, tongue_for_flower(d, nectar)) for d in linspace(10, 45, 30)],
                points=[(11.5 * 2.54, 20.8)], source="mean tongue of 77 Xanthopan praedicta, Minet and others 2021")
