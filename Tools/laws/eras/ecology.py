"""Eater and eaten."""
from random import Random

import numpy as np

from core import *


# --- lotka-volterra -------------------------------------------------------------------------------------------------------------
def _cycle(a, d, kick=0.1, rounds=4, per_round=500):
    """Prey u and hunter v, each in units of its resting number: du/dt = a u (1 - v), dv/dt = d v (u - 1)."""
    T = 2 * pi / sqrt(a * d)
    return march(lambda t, x: [a * x[0] * (1 - x[1]), d * x[1] * (x[0] - 1)], [1 + kick, 1.0], 0.0, rounds * T, rounds * per_round)


def _peaks(row, i):
    out = []
    for k in range(1, len(row) - 1):
        l, m, r = row[k - 1][1][i], row[k][1][i], row[k + 1][1][i]
        if m > l and m >= r:
            w = 0.5 * (l - r) / (l - 2 * m + r)                 # top of the parabola through the three
            out.append(row[k][0] + w * (row[k + 1][0] - row[k][0]))
    return out


@law("lotka-volterra")
def lag(a, d, kick=0.001):
    """Degrees of one round by which the hunters' peak comes after the prey's peak. a: growth of the prey alone, d: death of the
    hunters alone (both per unit of time); kick: how far from rest the prey start, as a share. Small swings give a quarter round;
    wide ones give less."""
    row = _cycle(a, d, kick)
    prey, hunters = _peaks(row, 0), _peaks(row, 1)
    period = prey[1] - prey[0]
    first = prey[0]
    after = next(t for t in hunters if t > first)
    return 360 * (after - first) / period


@check("lotka-volterra")
def quarter_round():
    return lag(1.0, 1.0)


def _round(a, d, kick=0.5):
    """How long one round lasts, from one peak of the prey to the next."""
    prey = _peaks(_cycle(a, d, kick), 0)
    return prey[1] - prey[0]


@curve("lotka-volterra", turn=dict(name="deaths among hunters who find nothing", unit="times the growth of the prey", values=(0.25, 0.5, 1, 2, 4), start=1,
                                   tell=lambda d: ("one round of both", _round(1.0, d) / _round(1.0, 1.0), "of the plain round")))
def two_waves(d=1):
    T = 2 * pi
    row = march(lambda t, x: [x[0] * (1 - x[1]), d * x[1] * (x[0] - 1)], [1.5, 1.0], 0.0, 3 * T, 240)
    return dict(x="time", xunit="rounds", y="how many", yunit="times their resting number", names=("hunters", "prey"),
                line=[(t / T, x[1]) for t, x in row], second=[(t / T, x[0]) for t, x in row])


# --- functional-response --------------------------------------------------------------------------------------------------------
@law("functional-response")
def intake(N, a, h):
    """Prey eaten by one hunter per unit of time: N prey around, a the area (or share) searched per unit of time, h the time one prey
    takes to handle."""
    return a * N / (1 + a * h * N)


@check("functional-response")
def handling_share_at_the_ceiling():
    # share of the time spent handling when prey are a thousand times denser than at half the ceiling; a and h cancel out
    a, h = 1.0, 1.0
    N = 1000 / (a * h)
    return 100 * h * intake(N, a, h)


@curve("functional-response")
def ceiling():
    a, h = 1.0, 0.2
    return dict(x="prey around", xunit="in the area searched per minute", y="prey eaten", yunit="per minute",
                line=[(N, intake(N, a, h)) for N in linspace(0, 60, 40)])


# --- trophic-tenth --------------------------------------------------------------------------------------------------------------
@law("trophic-tenth")
def production(P1, e, level):
    """Production at a level of the food web: P1 at the first (plants), e the share handed up at each step."""
    return P1 * e ** (level - 1)


@check("trophic-tenth")
def one_step():
    return production(100.0, 0.10, 2)                       # 0.10: the usual round figure (Lindeman 1942; Pauly and Christensen 1995)


@curve("trophic-tenth")
def pyramid():
    return dict(x="step of the food chain", xunit="1 = plants", y="production", yunit="plants = 100", logy=True,
                line=[(n, production(100.0, 0.10, n)) for n in linspace(1, 5, 30)])


# --- predator-prey-mass ---------------------------------------------------------------------------------------------------------
@law("predator-prey-mass")
def hunters_kg(prey_kg, per_10000=90.0):
    """Kilograms of one kind of flesh eater that prey_kg of prey can keep (90 per 10,000: fitted by Carbone and Gittleman 2002 to
    25 species of carnivores)."""
    return per_10000 * prey_kg / 10000


@check("predator-prey-mass")
def power_of_prey_mass():
    a, b = 1e4, 1e6
    return log(hunters_kg(b) / hunters_kg(a)) / log(b / a)


@curve("predator-prey-mass")
def hunters_and_prey():
    return dict(x="prey", xunit="kg", y="hunters kept", yunit="kg", logx=True, logy=True,
                line=[(p, hunters_kg(p)) for p in logspace(1e3, 1e7, 20)])


# --- competitive-exclusion ------------------------------------------------------------------------------------------------------
@law("competitive-exclusion")
def rstar(Ks, loss, mumax):
    """The level of the food at which a kind just holds its own: growth mumax R / (Ks + R) equals its losses."""
    return Ks * loss / (mumax - loss)


def _chemostat(kinds, supply=10.0, D=0.25, days=400, n=1600, start=(0.1, 0.1)):
    def rate(t, x):
        R_, rest = max(x[0], 0.0), x[1:]
        g = [m * R_ / (K + R_) for K, m in kinds]
        return [D * (supply - R_) - sum(gi * N for gi, N in zip(g, rest))] + [(gi - D) * N for gi, N in zip(g, rest)]
    return march(rate, [supply, *start], 0.0, float(days), n)


@check("competitive-exclusion")
def lowest_rstar_wins():
    # thirteen pairs of kinds drawn with a fixed seed (as many as the articles in the check); whichever has the lower R* ought to win
    rng, won, pairs = Random(1), 0, 0
    while pairs < 13:
        kinds = [(rng.uniform(0.5, 3.0), rng.uniform(0.6, 1.5)) for _ in range(2)]
        low = [rstar(K, 0.25, m) for K, m in kinds]
        if abs(low[0] - low[1]) < 0.3 * max(low):              # too close to be told apart within the run
            continue
        pairs += 1
        end = _chemostat(kinds)[-1][1][1:]
        won += (end[0] > end[1]) == (low[0] < low[1])
    return 100 * won / pairs


@curve("competitive-exclusion")
def loser_fades():
    row = _chemostat([(0.5, 1.0), (2.0, 1.2)], days=80, n=400)[::8]
    return dict(x="time", xunit="days", y="numbers of the kind that loses", yunit="food units held", line=[(t, x[2]) for t, x in row])


# --- epidemic -------------------------------------------------------------------------------------------------------------------
@law("epidemic")
def final_share(R0):
    """Share of a fully susceptible, evenly mixed group that falls ill in the end (Kermack and McKendrick 1927)."""
    if R0 <= 1:
        return 0.0
    return solve(lambda z: z - 1 + exp(-R0 * z), 1e-9, 1.0, 80)


def immune_needed(R0):
    return max(0.0, 1 - 1 / R0)


@check("epidemic")
def boarding_school():
    # R0 = 5, the low end of the 5 to 10 read from the first days of the outbreak (Avilov and others 2024)
    return 763 * final_share(5.0)


@curve("epidemic")
def share_against_r0():
    return dict(x="cases caused by the first case", xunit="R0", y="share that falls ill", yunit="per 100",
                line=[(r, 100 * final_share(r)) for r in linspace(1.05, 8, 60)])


# --- species-area ---------------------------------------------------------------------------------------------------------------
@law("species-area")
def species(area, c=1.0, z=0.262):
    """Kinds found on an island or plot of this area (z = 0.262: Preston 1962, from the log-normal spread of abundances)."""
    return c * area ** z


@check("species-area")
def island_plants_power():
    return log(species(1000.0) / species(10.0)) / log(100.0)


@curve("species-area")
def kinds_and_area():
    return dict(x="area", xunit="times the smallest island", y="kinds", yunit="times those on the smallest", logx=True, logy=True,
                line=[(a, species(a)) for a in logspace(1, 1e6, 30)])


# --- abundance-size -------------------------------------------------------------------------------------------------------------
@law("abundance-size")
def abundance(M, M0=1.0, D0=1.0, k=-0.75):
    """Animals per area for a body mass M, given D0 at mass M0 (k = -3/4: Damuth 1981, fitted to plant-eating mammals)."""
    return D0 * (M / M0) ** k


@check("abundance-size")
def power_across_all_cells():
    return log(abundance(1e3) / abundance(1e-3)) / log(1e6)


@curve("abundance-size")
def fewer_when_bigger():
    return dict(x="body weight", xunit="kg", y="animals on the same area", yunit="times those of 1 kg", logx=True, logy=True,
                line=[(m, abundance(m)) for m in logspace(0.01, 5000, 30)])


# --- metabolic-temperature ------------------------------------------------------------------------------------------------------
@law("metabolic-temperature")
def metabolism(M, T, b0=1.0, E=0.65):
    """Rate of living of a body of mass M (kg) at temperature T (kelvin), in units of b0 (form: Gillooly and
    others 2001; E = 0.65 eV: the usual value across species, as given by Dell and others 2011)."""
    return b0 * M ** 0.75 * exp(-E * eV / (kB * T))


@check("metabolic-temperature")
def activation_energy():
    T1, T2 = 283.15, 303.15
    return -kB * log(metabolism(1, T2) / metabolism(1, T1)) / (1 / T2 - 1 / T1) / eV


@curve("metabolic-temperature")
def warmer_faster():
    base = metabolism(1, 293.15)
    return dict(x="temperature of the body", xunit="degrees C", y="rate of living", yunit="times the rate at 20 degrees",
                line=[(t, metabolism(1, t + 273.15) / base) for t in linspace(0, 40, 41)])


# --- pace-of-life ---------------------------------------------------------------------------------------------------------------
@law("pace-of-life")
def top_growth(M, r1=1.0, k=-0.25):
    """Fastest rate at which a kind can multiply, given r1 at 1 kg (k = -1/4: the round value of
    theory; Fenchel 1974 fitted about -0.275)."""
    return r1 * M ** k


@check("pace-of-life")
def mammal_power():
    return log(top_growth(1000.0) / top_growth(0.01)) / log(1000.0 / 0.01)


@curve("pace-of-life")
def bigger_slower():
    return dict(x="body weight", xunit="kg", y="fastest multiplying", yunit="times that of 1 kg", logx=True, logy=True,
                line=[(m, top_growth(m)) for m in logspace(0.01, 5000, 30)])


# --- patch-leaving --------------------------------------------------------------------------------------------------------------
def _take(n, first=306.0, fall=19.0):
    """Juice (microlitres) from n takings at one patch in the task of Hayden and others (2011)."""
    return sum(max(first - fall * k, 0.0) for k in range(n))


@law("patch-leaving")
def best_stay(travel, per_take=1.4, first=306.0, fall=19.0):
    """How many takings to make at a patch before moving on, to get the most per second: travel (s) to the next patch, per_take (s)
    for each taking (1.4: the 0.4 s wait and the 1 s pause of the task; the glance itself comes on top)."""
    return max(range(1, int(first / fall) + 2), key=lambda n: _take(n, first, fall) / (travel + n * per_take))


@check("patch-leaving")
def share_of_best_rate():
    # the law says the animal gets the whole of the best rate there is
    travel, per_take = 5.5, 1.4                              # seconds: a middle travel time; 0.4 wait and 1.0 pause for each taking
    n = best_stay(travel, per_take)
    top = max(_take(k) / (travel + k * per_take) for k in range(1, 18))
    return 100 * _take(n) / (travel + n * per_take) / top


@curve("patch-leaving")
def longer_way_longer_stay():
    def t_best(T, per_take=1.4):
        # the tangent rule with the takings smoothed: gain of the next taking = mean rate so far
        g = lambda t: 306.0 * t / per_take - 19.0 * (t / per_take) * (t / per_take - 1) / 2
        dg = lambda t: (306.0 - 19.0 * (t / per_take - 0.5)) / per_take
        return solve(lambda t: dg(t) * (t + T) - g(t), 1e-6, 16 * per_take, 60)
    return dict(x="time to the next patch", xunit="s", y="time to stay", yunit="s",
                line=[(T, t_best(T)) for T in linspace(0.5, 10.5, 30)])


# --- stability-complexity -------------------------------------------------------------------------------------------------------
def _web(rng, S, C, sd):
    A = rng.normal(0.0, sd, (S, S)) * (rng.random((S, S)) < C)
    np.fill_diagonal(A, -1.0)
    return A


@law("stability-complexity")
def may_measure(S, C, sd):
    """May's measure for S kinds, a share C of pairs linked, links of typical strength sd (in units of each kind's own damping).
    Above 1 a random web is almost surely unstable."""
    return sd * sqrt(S * C)


@check("stability-complexity")
def variation_explained():
    # 116 webs (as many as the real ones) with links drawn at random: how much of the difference in stability does the measure explain?
    rng = np.random.default_rng(1)
    x, y = [], []
    for _ in range(116):
        S, C, sd = int(rng.integers(10, 100)), rng.uniform(0.05, 0.5), rng.uniform(0.05, 0.5)
        x.append(may_measure(S, C, sd))
        y.append(np.linalg.eigvals(_web(rng, S, C, sd)).real.max())
    return float(100 * np.corrcoef(x, y)[0, 1] ** 2)


@curve("stability-complexity")
def edge_of_stability():
    rng = np.random.default_rng(2)
    S, C = 60, 0.3
    line = []
    for m in linspace(0.2, 2.0, 25):
        sd = m / sqrt(S * C)
        line.append((m, sum(np.linalg.eigvals(_web(rng, S, C, sd)).real.max() < 0 for _ in range(20)) * 5.0))
    return dict(x="May's measure", xunit="strength times root of kinds times links", y="random webs that are stable", yunit="per 100", line=line)


# --- human-share ----------------------------------------------------------------------------------------------------------------
@law("human-share")
def our_share(year_ad, start=13.0, then=1910, later=25.0, when=2005):
    """Per cent of the plant growth of the land that people take, if it grows by the same factor each year (13 in 1910 and 25 in
    2005: Krausmann and others 2013)."""
    return start * (later / start) ** ((year_ad - then) / (when - then))


@check("human-share")
def share_about_1995():
    return our_share(1995)


@curve("human-share")
def share_over_time():
    return dict(x="year", xunit="", y="share of land's plant growth taken", yunit="per 100",
                line=[(t, our_share(t)) for t in linspace(1910, 2020, 45)],
                points=[(1910, 13.0), (2005, 25.0), (1995, 20.0), (2000, 23.8), (2020, 19.0)],
                source="Krausmann et al. 2013; Imhoff et al. 2004; Haberl et al. 2007; Matej et al. 2025 (other method)")
