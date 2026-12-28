"""Many cells, one body: shared walls, packing, size, ageing and pattern."""
from core import *


# --- shared walls -------------------------------------------------------------------------------------------------------
# A cube of n x n x n cube-shaped cells needs 3 n^2 (n+1) walls; n^3 lone cells need 6 n^3.

@law("shared-walls")
def walls_share(n):
    """Wall needed by a block of n x n x n cube cells that share walls, as a share of what the same cells need alone."""
    return 3 * n ** 2 * (n + 1) / (6 * n ** 3)


def ball_walls_share(N):
    """The same for N cube cells of side 1 packed as a smooth ball: each inner wall once, plus the ball's outside."""
    outside = (36 * pi) ** (1 / 3) * N ** (2 / 3)
    return (6 * N + outside) / 2 / (6 * N)


def ball_outside_share(N):
    """The part of that wall which faces the world: the outside of the same ball, as a share of the walls of the cells alone."""
    return (36 * pi) ** (1 / 3) * N ** (2 / 3) / (6 * N)


def bare_surface_share(N):
    """Outside surface of N equal bodies run together into one ball, as a share of N lone balls."""
    return N ** (-1 / 3)


@check("shared-walls")
def four_huddled():
    # heat leaves through the outside: four animals pressed into one round body lose less by this many in 100
    return 100 * (1 - bare_surface_share(4))


@curve("shared-walls")
def saved():
    return dict(x="cells in the body", xunit="count", y="wall, as a share of the same cells alone", yunit="of 1", logx=True,
                names=("wall needed", "wall facing outside"),
                line=[(N, ball_walls_share(N)) for N in logspace(1, 1e6, 61)], second=[(N, ball_outside_share(N)) for N in logspace(1, 1e6, 61)])


# --- packing ------------------------------------------------------------------------------------------------------------
# Gibson and others 2006: at each division a cell of i sides gives a daughter 4 + Bin(i-4, 1/2) sides, and every cell then
# gains one side from its dividing neighbours. The mix of sides settles to a fixed one.

@law("cell-packing")
def side_shares(rounds=40, most=20):
    """Share of cells with each number of sides after many rounds of division, starting from all six-sided."""
    p = {6: 1.0}
    for _ in range(rounds):
        q = {}
        for i, share in p.items():
            spare = i - 4
            for k in range(spare + 1):
                j = min(5 + k, most)
                q[j] = q.get(j, 0.0) + share * comb(spare, k) / 2 ** spare
        p = q
    return p


@check("cell-packing")
def six_sided():
    return 100 * side_shares()[6]


# raw counts of Gibson and others 2006, fly wing disc: sides -> cells
FLY = {4: 64, 5: 606, 6: 993, 7: 437, 8: 69, 9: 3}


@curve("cell-packing")
def mix():
    p = side_shares()
    total = sum(FLY.values())
    return dict(x="sides of a cell", xunit="count", y="cells of 100", yunit="of 100",
                line=[(s, 100 * p.get(s, 0.0)) for s in range(4, 12)],
                points=[(s, 100 * n / total) for s, n in sorted(FLY.items())], source="Gibson and others 2006, fly wing disc, 2,172 cells")


# --- Kleiber ------------------------------------------------------------------------------------------------------------

@law("kleiber")
def resting_power(mass, b0=70.0, b=0.75):
    """Resting heat in kcal per day of an animal of this mass in kg (Kleiber's 70 M^(3/4))."""
    return b0 * mass ** b


@check("kleiber")
def elephant():
    return resting_power(3672)


# Kleiber 1947, table 2: (kg, kcal per day). The first list made the line; the second was left out of it.
USED = [(0.021, 3.6), (0.282, 28.1), (0.410, 35.1), (2.98, 167), (1.52, 83), (2.46, 119), (3.57, 164), (4.33, 191), (5.33, 233),
        (3.0, 152), (4.2, 207), (6.6, 288), (14.1, 534), (24.8, 875), (23.6, 872), (36, 800), (38, 1090), (46.4, 1254), (46.8, 1330),
        (57.2, 1368), (54.8, 1224), (57.9, 1320), (300, 4221), (435, 8166), (482, 7754), (600, 7877)]
LEFT_OUT = [(0.0035, 2.9), (0.0105, 3.7), (0.400, 33.2), (0.391, 28.6), (150, 2678), (200, 3817), (3672, 49000), (170, 6768)]


@curve("kleiber", turn=dict(name="power to which the weight is raised", unit="", values=(0.6, 0.67, 0.75, 0.8, 0.85), start=0.75,
                            tell=lambda b: ("a cow of 600 kilograms burns at rest", resting_power(600, b=b), "kcal a day")))
def mouse_to_elephant(b=0.75):
    return dict(x="body mass", xunit="kg", y="resting heat", yunit="kcal per day", logx=True, logy=True,
                line=[(m, resting_power(m, b=b)) for m in logspace(0.003, 5000, 60)],
                points=sorted(USED + LEFT_OUT), source="Kleiber 1947, table 2")


# --- division of labour -------------------------------------------------------------------------------------------------
# A body does two jobs and needs both: its output is (job one done) x (job two done). A cell that gives a part x of itself
# to one job gets x^a of it done, and (1-x)^a of the other. a above 1 means returns that rise with focus ("convex").

@law("division-of-labour")
def specialists_over_generalists(a, share=0.5):
    """Output of a body in which this share of the cells is one specialist and the rest the other, over a body of cells that each do
    both: share (1 - share) 4^a, which is the 4^(a-1) of the book for half and half."""
    split = share * (1 - share)
    all_both = 0.5 ** a * 0.5 ** a
    return split / all_both


@check("division-of-labour")
def best_share():
    # the share of one kind of specialist that gives most output, when the two jobs cost the same
    def slope(p, h=1e-6):
        out = lambda q: q * (1 - q)
        return (out(p + h) - out(p - h)) / (2 * h)
    return solve(slope, 0.01, 0.99, 60)


# twice the effort gets 2^a times as much done, and share (1 - share) 4^a passes 1 where 2^a is 1 / root of share (1 - share)
@curve("division-of-labour", turn=dict(name="cells set to the first of the two jobs", unit="of 100", values=(5, 10, 20, 30, 50), start=50,
                                       tell=lambda part: ("specialists win where twice the effort on a job gets more done than", 1 / sqrt(part / 100 * (1 - part / 100)), "times as much")))
def when_it_pays(part=50):
    return dict(x="how much focus pays (exponent a)", xunit="exponent", y="specialists over generalists", yunit="times",
                line=[(a, specialists_over_generalists(a, part / 100)) for a in linspace(0.5, 2.0, 31)])


# --- clone --------------------------------------------------------------------------------------------------------------

@law("clone-cooperation")
def cheater_spreads(relatedness, threshold):
    """True if a cheating kind can spread: Hamilton's rule with relatedness r; it spreads only below the threshold c/b."""
    return relatedness < threshold


WILD_R, CHEAT_LIMIT = 0.975, 0.25     # Gilbert and others 2007: relatedness in wild fruiting bodies; the mutant's limit in the lab


@check("clone-cooperation")
def normal_spores():
    # the share of wild spores that should be of the normal kind
    return 0.0 if cheater_spreads(WILD_R, CHEAT_LIMIT) else 1.0


@curve("clone-cooperation")
def rule():
    # the benefit per unit of cost that helping needs, at each relatedness: help spreads above the line
    return dict(x="relatedness", xunit="of 1", y="benefit needed, per unit of cost", yunit="times", logy=True,
                line=[(r, 1 / r) for r in linspace(0.05, 1.0, 39)])


# --- multistage cancer --------------------------------------------------------------------------------------------------

@law("multistage-cancer")
def cancer_rate(age, k, scale=1.0):
    """Armitage and Doll: rate of new cancers at an age when k rare changes must pile up in one cell line."""
    return scale * age ** (k - 1)


@check("multistage-cancer")
def stages():
    # the number of changes read from the age curve: death rates rise as about the sixth power of age
    measured_power = 6.0      # death rates against age on two log scales, ages 25 to 74: Fisher and Holloman; Nordling
    return solve(lambda k: log(cancer_rate(70, k) / cancer_rate(35, k)) / log(2) - measured_power, 2.0, 20.0, 60)


@curve("multistage-cancer", turn=dict(name="changes a cell needs", unit="", values=(3, 4, 5, 6, 7, 8), start=7,
                                      tell=lambda k: ("cancer at 70 against that at 35", cancer_rate(70, k) / cancer_rate(35, k), "times as often")))
def age_curve(k=7):
    return dict(x="age", xunit="years", y="cancer deaths, as a multiple of those at 50", yunit="times", logx=True, logy=True,
                line=[(a, cancer_rate(a, k) / cancer_rate(50, k)) for a in logspace(25, 74, 30)])


# --- Gompertz -----------------------------------------------------------------------------------------------------------

@law("gompertz-ageing")
def death_rate(age, a, b):
    """Gompertz: the yearly rate of dying at an age."""
    return a * exp(b * age)


# United States, women, 2024 (NVSR 75-05, table 3): age -> chance of dying within the year
US_2024 = {30: 0.000767, 40: 0.001512, 50: 0.002909, 60: 0.006751, 70: 0.014470, 80: 0.040007, 85: 0.070216, 90: 0.127213,
           95: 0.213884, 99: 0.301068}


def fit_gompertz(x1, x2):
    m1, m2 = -log(1 - US_2024[x1]), -log(1 - US_2024[x2])
    b = log(m2 / m1) / (x2 - x1)
    return m1 / exp(b * x1), b


@check("gompertz-ageing")
def at_ninety():
    return 1 - exp(-death_rate(90, *fit_gompertz(50, 70)))


def still_alive(times, since=30, to=80):
    """Of 100 alive at `since`, those still alive at `to` when the risk is so many times that of US women at every age: e to the
    minus of the risk added up, a/b (e^(b to) - e^(b since))."""
    a, b = fit_gompertz(50, 70)
    return 100 * exp(-times * a / b * (exp(b * to) - exp(b * since)))


@curve("gompertz-ageing", turn=dict(name="risk at every age", unit="times that of US women", values=(0.5, 0.7, 1, 1.5, 2, 3), start=1,
                                    tell=lambda times: ("of 100 people of 30, alive at 80 if the risks stay as they are", still_alive(times), "")))
def life_table(times=1):
    a, b = fit_gompertz(50, 70)
    return dict(x="age", xunit="years", y="chance of dying within the year", yunit="of 1", logy=True,
                line=[(x, 1 - exp(-death_rate(x, times * a, b))) for x in linspace(30, 99, 70)],
                points=sorted(US_2024.items()), source="US life table for women, 2024 (NVSR 75-05)")


# --- square and cube ----------------------------------------------------------------------------------------------------

@law("square-cube")
def strength(mass, mass_ref=1.0, strength_ref=1.0):
    """Strength of a body of the same shape and stuff: as its cross-section, so as mass to the two thirds."""
    return strength_ref * (mass / mass_ref) ** (2 / 3)


@check("square-cube")
def lifting_power():
    return log(strength(105) / strength(56)) / log(105 / 56)


# men's world records, total of two lifts (kg), standing at the end of the 1998-2018 classes: (body class kg, total kg)
LIFTS = [(56, 307), (62, 333), (69, 359), (77, 380), (85, 396), (94, 417), (105, 437)]


@curve("square-cube")
def lifters():
    return dict(x="body mass of the lifter", xunit="kg", y="total lifted", yunit="kg", logx=True, logy=True,
                line=[(m, strength(m, 77, 380)) for m in logspace(50, 120, 30)],
                points=LIFTS, source="men's world records at the end of 2018 (Wikipedia, record progression 1998-2018)")


# --- oxygen -------------------------------------------------------------------------------------------------------------

@law("oxygen-size")
def deepest_reach(D, p0, use):
    """Radius (m) of the largest ball of cells that oxygen still reaches to the middle of: diffusion D (m^2/s), oxygen at
    the surface p0 (mmHg), steady use (mmHg per second)."""
    return sqrt(6 * D * p0 / use)


@check("oxygen-size")
def spheroid_depth():
    # HCT 116 cells, use measured one cell layer at a time in a flux analyser (Grimes and others 2016)
    return deepest_reach(2e-9, 100.0, 27.92) * 1e6


@curve("oxygen-size", turn=dict(name="oxygen at the surface (air has 160)", unit="mmHg", values=(10, 40, 100, 160, 700), start=100,
                                tell=lambda p0: ("radius of the largest ball of cancer cells alive to its middle", deepest_reach(2e-9, p0, 27.92) * 1e6, "micrometres")))
def reach(p0=100.0):
    return dict(x="oxygen used", xunit="mmHg per second", y="depth oxygen reaches", yunit="µm", logx=True, logy=True,
                line=[(q, deepest_reach(2e-9, p0, q) * 1e6) for q in logspace(1, 100, 30)])


# --- Turing -------------------------------------------------------------------------------------------------------------

@law("turing-pattern")
def growth_of_wave(k, fu=1.0, fv=-1.0, gu=2.0, gv=-1.5, Du=1.0, Dv=20.0):
    """Rate at which a small ripple of wave number k grows when two substances act on each other and spread:
    the larger root of x^2 - T x + D = 0 (the real part)."""
    a, d = fu - Du * k * k, gv - Dv * k * k
    tr, det = a + d, a * d - fv * gu
    disc = tr * tr - 4 * det
    return (tr + sqrt(disc)) / 2 if disc > 0 else tr / 2


def next_new_stripes(length_cm):
    """With stripes a fixed distance apart, new ones are due again when the body is twice as long."""
    return 2 * length_cm


@check("turing-pattern")
def angelfish():
    return next_new_stripes(4.0)


def stripe_width(Dv):
    """Width of the ripple that grows fastest, and so about the distance between stripes, when the blocker spreads Dv times as fast."""
    lo, hi = 4.0, 60.0                              # one top between these: thirds
    for _ in range(80):
        a, b = lo + (hi - lo) / 3, hi - (hi - lo) / 3
        if growth_of_wave(2 * pi / a, Dv=Dv) < growth_of_wave(2 * pi / b, Dv=Dv):
            lo = a
        else:
            hi = b
    return (lo + hi) / 2


# below about 4.5 times as fast no ripple grows at all in this example
@curve("turing-pattern", turn=dict(name="how fast the blocker spreads", unit="times as fast as the helper", values=(6, 10, 20, 40, 80), start=20,
                                   tell=lambda Dv: ("a skin 200 units long gets about", round(200 / stripe_width(Dv)), "stripes")))
def ripples(Dv=20.0):
    # an example with round numbers: only ripples near one width grow
    return dict(x="width of the ripple", xunit="units of length", y="how fast it grows", yunit="per unit of time", logx=True,
                line=[(w, growth_of_wave(2 * pi / w, Dv=Dv)) for w in logspace(4, 60, 60)])
