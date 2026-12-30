"""Chemistry that keeps a memory: from gas, sparks and stones to molecules that copy themselves."""
import random

from core import *

try:
    import numpy as np
except ImportError:                                  # the book must also open without numpy
    np = None


# ---- what a reaction wants, and how fast it gets there

@law("gibbs")
def work(dH, dS, T):
    """J per mole: below nought the reaction can run by itself. dH heat taken up (J/mol), dS disorder won (J/(mol K)), T in K."""
    return dH - T * dS


def turning_point(dH, dS):
    """The warmth (K) at which a reaction that costs heat and wins disorder begins to run by itself."""
    return dH / dS


LIME = (178.5e3, 161.0)                              # limestone to quicklime and gas: heats -1207, -635, -393.5 kJ; disorders 93, 40, 214 J/K


@check("gibbs")
def limekiln():
    return turning_point(*LIME) - 273.15


@curve("gibbs")
def limestone():
    seen = [(550, .055), (587, .13), (605, .31), (680, 1.80), (727, 5.9), (748, 9.3), (777, 14), (800, 24), (830, 34), (852, 51), (871, 72),
            (881, 80), (891, 91), (898, 101), (937, 179), (1082, 901), (1241, 3961)]
    return dict(x="warmth", xunit="°C", y="pressure of the gas over limestone", yunit="kPa", logy=True,
                line=[(t, 100 * exp(-work(*LIME, t + 273.15) / (R * (t + 273.15)))) for t in linspace(550, 1240, 40)],
                points=seen, source="CRC Handbook, by way of Wikipedia, Calcium carbonate")


@law("arrhenius")
def rate(k1, T1, Ea, T):
    """The speed at T (K) of a reaction that has the speed k1 at T1, with a hill of Ea (J/mol) to climb."""
    return k1 * exp(-Ea / R * (1 / T - 1 / T1))


def hill(k1, T1, k2, T2):
    """The height of the hill (J/mol) from the speeds at two temperatures."""
    return R * log(k2 / k1) / (1 / T1 - 1 / T2)


N2O5 = [(0, 4.72e-5), (25, 2.03e-3), (35, 8.08e-3), (45, 2.99e-2), (55, 9.00e-2), (65, 0.292)]      # °C, share per minute


@check("arrhenius")
def nitrogen_pentoxide_at_freezing():
    """From 25 and 65 °C alone, how fast it falls apart at 0 °C (millionths a minute)."""
    Ea = hill(2.03e-3, 298.15, 0.292, 338.15)
    return 1e6 * rate(2.03e-3, 298.15, Ea, 273.15)


@curve("arrhenius")
def pentoxide():
    Ea = hill(2.03e-3, 298.15, 0.292, 338.15)
    return dict(x="warmth", xunit="°C", y="falls apart each minute", yunit="share", logy=True,
                line=[(t, rate(2.03e-3, 298.15, Ea, t + 273.15)) for t in linspace(0, 65, 27)],
                points=N2O5, source="Daniels and Johnston 1921, table VII")


@law("proton-force")
def proton_push(dpsi_mV, dpH, T=298.15):
    """Millivolts that push a proton through a wall: the charge across it, and 59 mV for each step of pH (at 25 °C)."""
    return dpsi_mV + 1000 * R * T * log(10) / F * dpH


@check("proton-force")
def protons_for_one_atp():
    """The fewest protons that pay for one ATP in a mammal: 40.2 kJ/mol against a push of 173.5 mV."""
    return 40.2e3 / (F * 173.5e-3)


@curve("proton-force")
def across_the_wall():
    return dict(x="difference in pH", xunit="steps", y="push on a proton", yunit="mV",
                line=[(d, proton_push(0, d)) for d in linspace(0, 6, 25)])


# ---- where the building blocks come from

COST = dict(G=80.49, A=113.66, D=146.74, E=172.13, S=173.73, V=178.00, L=205.03, I=213.93)          # kJ/mol, Amend and Shock 1998
BENNU = dict(G=44.0, A=2 * 4.0, D=2 * 1.35, E=2 * 0.79, S=2 * 0.18, V=2 * 0.16, L=2 * 0.09, I=2 * 0.069)      # nmol/g, twice the right-handed half


@law("strecker-miller")
def amount(cost, fall=31.3, top=15.8):
    """How much of an amino acid there is beside glycine, from what it costs to make (kJ/mol).
    Fall and top were fitted by Higgs and Pudritz in 2009 to meteorites and flask experiments."""
    return top * exp(-cost / fall)


@check("strecker-miller")
def alanine_in_bennu():
    return 100 * amount(COST["A"]) / amount(COST["G"])


@curve("strecker-miller")
def cheap_ones_first():
    g = amount(COST["G"])
    return dict(x="work to make one mole", xunit="kJ", y="amount beside glycine", yunit="glycine = 1", logy=True,
                line=[(x, amount(x) / g) for x in linspace(80, 220, 30)],
                points=[(COST[a], BENNU[a] / BENNU["G"]) for a in COST], source="Glavin and others 2025, extended data table 3")


MANTLE = 4.0e24                                       # kg
FOUND = dict(Re=(0.35, 37.3), Os=(3.9, 450), Ir=(3.5, 424), Ru=(7.0, 631), Pt=(7.6, 864), Rh=(1.2, 130), Au=(1.7, 149), Pd=(7.1, 563))    # ng/g: rock, stones


@law("space-delivery")
def fell(found, in_stones, layer=MANTLE):
    """Kilograms of stones that fell into a layer (kg), from a metal that only they can have brought: found in the rock and in the stones."""
    return layer * found / in_stones


@check("space-delivery")
def platinum_from_osmium_and_iridium():
    share = (fell(*FOUND["Os"]) + fell(*FOUND["Ir"])) / 2 / MANTLE
    return share * FOUND["Pt"][1]


@curve("space-delivery")
def eight_metals():
    share = (fell(*FOUND["Os"]) + fell(*FOUND["Ir"])) / 2 / MANTLE
    return dict(x="metal in the stones", xunit="ng/g", y="metal in the Earth's rock", yunit="ng/g", logx=True, logy=True,
                line=[(x, share * x) for x in logspace(30, 1000, 25)],
                points=[(b, a) for a, b in FOUND.values()], source="Walker 2014, table 1")


SEA, STONES, COMETS = 1.558, 1.40, 2.9                # heavy hydrogen in ten thousand


@law("water-origin")
def comet_share(sea=SEA, stones=STONES, comets=COMETS):
    """The share of the sea that comets can have brought, if the rest came from stones: from the heavy hydrogen in each."""
    return (sea - stones) / (comets - stones)


def mixture(share, stones=STONES, comets=COMETS):
    return stones + share * (comets - stones)


@check("water-origin")
def sea_from_stones_alone():
    return mixture(0)


@curve("water-origin")
def heavy_water():
    return dict(x="water from comets", xunit="of 100", y="heavy hydrogen", yunit="in 10,000",
                line=[(100 * f, mixture(f)) for f in linspace(0, 1, 21)], points=[(100 * comet_share(), SEA)],
                source="Hartogh and others 2011 (sea, stones); Cordiner and others 2025 (mean of eleven comets)")


# ---- chains, and how long they last

IN_WATER = 14.9e3                                     # J/mol for the first link between two glycines in water at 25 °C (3.55 kcal)
DRY = (66.9e3, 162.1)                                 # crystals, the water leaving as steam: J/mol and J/(mol K), from the NIST tables


@law("peptide-uphill")
def pairs(per_litre, work_=IN_WATER, T=298.15):
    """Moles a litre of glycine that stand as pairs when all is at rest, from the moles a litre that stand alone."""
    return per_litre**2 * exp(-work_ / (R * T))


@check("peptide-uphill")
def dry_enough():
    """The warmth (°C) from which dry glycine links up by itself, the steam leaving at the pressure of the air."""
    return turning_point(*DRY) - 273.15


@curve("peptide-uphill")
def drying_turns_it():
    return dict(x="warmth", xunit="°C", y="work to link two, dry", yunit="kJ/mol",
                line=[(t, work(*DRY, t + 273.15) / 1000) for t in linspace(20, 180, 25)])


@law("molecule-lifetime")
def breaks_a_year(T, A=exp(41.2), Ea=127e3):
    """Breaks for each letter of DNA in bone in a year at T (K): fitted by Allentoft and others 2012 to 158 moa bones."""
    return A * exp(-Ea / (R * T))


def mean_length(years, T):
    return 1 / (breaks_a_year(T) * years)


@check("molecule-lifetime")
def oldest_dna():
    """Millions of years until the pieces are, on average, shorter than 35 letters at -17 °C, the shortest that can still be placed."""
    return 1 / (35 * breaks_a_year(273.15 - 17)) / 1e6


@curve("molecule-lifetime")
def cold_keeps():
    return dict(x="warmth of the ground", xunit="°C", y="years until pieces are shorter than 35 letters", yunit="years", logy=True,
                line=[(t, 1 / (35 * breaks_a_year(t + 273.15))) for t in linspace(-20, 25, 30)],
                points=[(-17, 2.0e6)], source="Kjær and others 2022: DNA two million years old in North Greenland")


# ---- copying

@law("replicator-growth")
def free_copies(total, Kd):
    """Copies that stand alone, and so can be copied, when two copies stick together with the constant Kd (same unit)."""
    return (-Kd + sqrt(Kd * Kd + 8 * Kd * total)) / 4


def order(total, Kd):
    """By which power of their number the copies grow: 1 all get more in step, 1/2 they block each other."""
    d = 1e-4
    return (log(free_copies(total * (1 + d), Kd)) - log(free_copies(total * (1 - d), Kd))) / (log(1 + d) - log(1 - d))


def share(speeds, p):
    """Who is left when copiers of different speeds share one food: for p < 1 all stay, by speed^(1/(1-p)); for p = 1 only the fastest."""
    if p >= 1:
        return [1.0 if s == max(speeds) else 0.0 for s in speeds]
    w = [s ** (1 / (1 - p)) for s in speeds]
    return [x / sum(w) for x in w]


@check("replicator-growth")
def order_when_copies_stick():
    return order(1e-3, 1e-6)                          # a thousand times more copies than the sticking constant


@curve("replicator-growth")
def full_or_root():
    return dict(x="copies against how loosely they stick", xunit="times", y="power of growth", yunit="1 = full", logx=True,
                line=[(x, order(x, 1.0)) for x in logspace(1e-3, 1e5, 40)])


def _world(n):
    """All strings of two letters up to length n, and every way to join two into one (Kauffman's model)."""
    first = [0, 0]
    for L in range(1, n + 1):
        first.append(first[-1] + 2**L)
    joins = [(first[k] + (b >> (L - k)), first[L - k] + (b & (2 ** (L - k) - 1)), first[L] + b)
             for L in range(2, n + 1) for b in range(2**L) for k in range(1, L)]
    return first[n + 1], joins, first[3]


def _self_supporting(X, joins, food, f, rng):
    helpers = {}
    for _ in range(max(0, int(rng.gauss(f * X, sqrt(f * X)) + 0.5))):
        helpers.setdefault(rng.randrange(len(joins)), []).append(rng.randrange(X))
    live = list(helpers)
    while live:
        have = bytearray(X)
        have[:food] = b"\1" * food
        todo, moved = [joins[r] for r in live], True
        while moved:
            moved, rest = False, []
            for a, b, c in todo:
                if have[a] and have[b]:
                    moved = moved or not have[c]
                    have[c] = 1
                elif have[c]:
                    have[a] = have[b] = 1
                    moved = True
                else:
                    rest.append((a, b, c))
            todo = rest
        keep = [r for r in live if ((have[joins[r][0]] and have[joins[r][1]]) or have[joins[r][2]]) and any(have[x] for x in helpers[r])]
        if len(keep) == len(live):
            return True
        live = keep
    return False


@law("autocatalytic-sets")
def half_level(n):
    """How many reactions each molecule must speed up, on average, before half of all random chemistries keep themselves going.
    Line fitted by Hordijk, Kauffman and Steel 2011 to their own simulations; n is the length of the longest chain."""
    return 1.0970 + 0.0189 * n


@check("autocatalytic-sets")
def our_own_worlds():
    """Our own count: random chemistries with chains up to 8, the level at which half of them hold (found between levels by a straight line)."""
    X, joins, food = _world(8)
    rng, levels, got = random.Random(2011), [1.10, 1.20, 1.30, 1.40], []
    for f in levels:
        got.append(sum(_self_supporting(X, joins, food, f, rng) for _ in range(300)) / 300)
    for (a, p), (b, q) in zip(zip(levels, got), list(zip(levels, got))[1:]):
        if p <= 0.5 <= q:
            return a + (b - a) * (0.5 - p) / (q - p)
    return nan_free(levels, got)


def nan_free(levels, got):
    return levels[min(range(len(got)), key=lambda i: abs(got[i] - 0.5))]


@curve("autocatalytic-sets")
def sudden():
    X, joins, food = _world(7)
    rng = random.Random(7)
    return dict(x="reactions each molecule helps", xunit="on average", y="chemistries that keep going", yunit="of 100",
                line=[(f, sum(_self_supporting(X, joins, food, f, rng) for _ in range(120)) / 1.2) for f in linspace(0.8, 1.7, 13)])


@law("error-threshold")
def longest(errors_a_letter, advantage):
    """The longest message (letters) that copying can keep: the logarithm of its advantage over its spoilt copies, by the errors for each letter."""
    return log(advantage) / errors_a_letter


def still_works(changes, usual=1.5, deadly=0.396):
    """Share of copies that still work with so many changes in each, against the usual number; deadly is the share of changes that kill."""
    return exp(-deadly * (changes - usual))


@check("error-threshold")
def pushed_over_the_edge():
    return 100 * still_works(15.5)


@curve("error-threshold")
def edge():
    return dict(x="changes in each copy", xunit="letters", y="copies that still work", yunit="of 100", logy=True,
                line=[(m, 100 * still_works(m)) for m in linspace(1.5, 16, 30)],
                points=[(1.5, 100), (1.9, 100 / 3.3), (6.9, 100 / 18), (15.5, 100 / 140)], source="Crotty, Cameron and Andino 2001, table 2")


_CODE = "FFLLSSSSYY**CC*WLLLLPPPPHHQQRRRRIIIMTTTTNNKKSSRRVVVVAAAADDEEGGGG"
_POLAR = dict(A=7.0, R=9.1, D=13.0, N=10.0, C=4.8, E=12.5, Q=8.6, G=7.9, H=8.4, I=4.9, L=4.9, K=10.1, M=5.3, F=5.0, P=6.6, S=7.5, T=6.6, W=5.2,
              Y=5.4, V=5.6)                           # how much each amino acid likes water, Woese 1966


def _neighbours():
    at = lambda i, j, k: _CODE[16 * i + 4 * j + k]
    for i in range(4):
        for j in range(4):
            for k in range(4):
                for d in range(1, 4):
                    for other in (at((i + d) % 4, j, k), at(i, (j + d) % 4, k), at(i, j, (k + d) % 4)):
                        if at(i, j, k) != "*" and other != "*":
                            yield at(i, j, k), other


@law("genetic-code")
def harm(polar=None):
    """Mean harm of one wrong letter: the square of the jump in how much the amino acid likes water. The living code gives 5.19."""
    p = polar or _POLAR
    jumps = [(p[a] - p[b]) ** 2 for a, b in _neighbours()]
    return sum(jumps) / len(jumps)


@check("genetic-code")
def better_codes(tries=1_000_000):
    """How many of a million shuffled codes do less harm than the living one."""
    names = sorted(_POLAR)
    at = {a: i for i, a in enumerate(names)}
    W = np.zeros((20, 20))
    n = 0
    for a, b in _neighbours():
        W[at[a], at[b]] += 1
        n += 1
    v = np.array([_POLAR[a] for a in names])
    side = W.sum(0) + W.sum(1)
    own = side @ (v * v) - 2 * v @ W @ v
    rng, better = np.random.default_rng(1998), 0
    for _ in range(tries // 50_000):
        V = v[np.argsort(rng.random((50_000, 20)), axis=1)]
        better += int(((V * V) @ side - 2 * np.einsum("ki,ij,kj->k", V, W, V) < own - 1e-6).sum())
    return better * 1e6 / tries


@law("membrane-assembly")
def crowding(n, n1=8, c1=130.0, n2=10, c2=33.0):
    """Millimoles a litre from which soap-like molecules gather by themselves, for a tail of n carbons; set by two shorter tails."""
    return c1 * (c2 / c1) ** ((n - n1) / (n2 - n1))


@check("membrane-assembly")
def fourteen_carbons():
    return crowding(14)


@curve("membrane-assembly")
def tails():
    return dict(x="length of the tail", xunit="carbons", y="needed before they gather", yunit="mmol/l", logy=True,
                line=[(n, crowding(n)) for n in linspace(7, 16, 19)],
                points=[(7, 240), (8, 130), (9, 65), (10, 33), (11, 16), (12, 8), (13, 4), (14, 2.1)], source="Abbott, table of sodium alkyl sulfates; Mukerjee and Mysels 1971")


@law("mirror-hand")
def lead(start, rounds, gain):
    """The lead of one hand over the other (0 to 1) after a number of doublings by gain, in Frank's model: small leads grow, full ones stay."""
    z = atanh_(start) * gain**rounds
    return tanh(min(z, 300))


def atanh_(x):
    return 0.5 * log((1 + x) / (1 - x))


@check("mirror-hand")
def left_by_luck(flasks=37):
    """With no push from outside the first small lead is luck: half the flasks should turn left."""
    return flasks / 2


@curve("mirror-hand")
def three_rounds():
    gain = (atanh_(0.995) / atanh_(5e-7)) ** (1 / 3)
    return dict(x="rounds", xunit="", y="lead of one hand", yunit="of 100", logy=True,
                line=[(r, 100 * lead(5e-7, r, gain)) for r in linspace(0, 3.6, 25)],
                points=[(0, 0.00005), (3, 99.5)], source="Sato and others 2003, by way of Soai 2019")


@law("how-many-others")
def others(stars_a_year, with_planets, fit, life, mind, signal, years):
    """How many others could be heard in our galaxy now (Drake 1961): seven numbers multiplied, the last four unknown."""
    return stars_a_year * with_planets * fit * life * mind * signal * years


@check("how-many-others")
def fit_planets_a_star():
    """The part that could be tested: the guess of 1961 for planets of the right warmth for each star (middle of 0.2 to 0.5 times 1 to 5)."""
    return sqrt(0.2 * 0.5) * sqrt(1 * 5)
