"""What every law of the book uses: the constants of nature, the sizes of the sky, and the three marks @law, @check, @curve.

    from core import *

    @law("kepler-newton")
    def period(a, M):
        '''Seconds for one round at distance a (m) round a mass M (kg).'''
        return 2 * pi * sqrt(a**3 / (G * M))

    @check("kepler-newton")                       # what the law says for the case in the book: a number, never typed by hand
    def neptune():
        return period(30.07 * AU, Msun) / year

    @curve("kepler-newton")                       # the law as a picture: a line, and measured points where there are some
    def rounds():
        a = logspace(0.3, 40, 40)
        return dict(x="distance from the Sun", xunit="AU", y="one round", yunit="years", logx=True, logy=True,
                    line=[(r, period(r * AU, Msun) / year) for r in a],
                    points=[(0.387, 0.2408), (1, 1), (30.07, 164.8)], source="NASA planetary fact sheet")

With ground=0 the upright axis begins at nought, or at any other number given. A picture may have a second line on the same axes
(names=("hunters", "prey"), second=[...]), and one number of the law a reader may turn:

    @curve("kepler-newton", turn=dict(name="mass of the star", unit="Suns", values=(0.1, 0.3, 1, 3, 10), start=1,
                                      tell=lambda M: ("one round at the Earth's distance", period(AU, M * Msun) / day, "days")))
    def rounds(M=1): ...

`values` are four to nine, in order, all inside what the law holds for; `start` is the one the book's own case has: with it the picture is
the one that measurements belong to. `tell` says in words what the law foretells for each value: what, a number, its unit.

Plain Python with math (numpy allowed). No file is read, nothing is fetched, no random numbers without a fixed seed.
"""
from math import (pi, sqrt, exp, log, log2, log10, sin, cos, tan, asin, acos, atan, atan2, sinh, cosh, tanh, erf, erfc, gamma,
                  lgamma, factorial, comb, inf, isfinite, floor, ceil, hypot, radians, degrees)

# constants of nature, SI units (CODATA 2022; the first five and e are exact by definition)
c = 299792458.0                 # speed of light, m/s
h = 6.62607015e-34              # Planck, J s
hbar = h / (2 * pi)
qe = 1.602176634e-19            # charge of the electron, C
kB = 1.380649e-23               # Boltzmann, J/K
NA = 6.02214076e23              # Avogadro, 1/mol
R = kB * NA                     # gas constant, J/(mol K)
F = qe * NA                     # Faraday, C/mol
G = 6.67430e-11                 # gravity, m^3/(kg s^2)
eps0 = 8.8541878188e-12         # vacuum permittivity, F/m
alpha = 7.2973525643e-3         # fine structure
me = 9.1093837139e-31           # electron, kg
mp = 1.67262192595e-27          # proton, kg
mn = 1.67492750056e-27          # neutron, kg
u = 1.66053906892e-27           # atomic mass unit, kg
sigmaSB = 2 * pi**5 * kB**4 / (15 * h**3 * c**2)   # Stefan-Boltzmann, W/(m^2 K^4)
arad = 4 * sigmaSB / c          # radiation constant, J/(m^3 K^4)
sigmaT = 6.6524587051e-29       # Thomson cross-section, m^2
eV = qe
keV, MeV, GeV, TeV = 1e3 * eV, 1e6 * eV, 1e9 * eV, 1e12 * eV
fm = 1e-15
lP = sqrt(hbar * G / c**3)      # Planck length, m
mP = sqrt(hbar * c / G)         # Planck mass, kg
tP = lP / c                     # Planck time, s

# the sky
AU = 1.495978707e11             # m
pc = 3.0856775814913673e16      # m
kpc, Mpc = 1e3 * pc, 1e6 * pc
year = 3.15576e7                # Julian year, s
day = 86400.0
ly = c * year                   # light-year, m
Myr, Gyr = 1e6 * year, 1e9 * year
Msun, Rsun, Lsun, Tsun = 1.98841e30, 6.957e8, 3.828e26, 5772.0
Mearth, Rearth = 5.9722e24, 6.371e6
g0 = 9.80665
kcal = 4184.0                   # J


def linspace(a, b, n):
    return [a + (b - a) * i / (n - 1) for i in range(n)]


def logspace(a, b, n):
    """n numbers from a to b (the ends themselves, not their exponents), each the same number of times the one before."""
    return [a * (b / a) ** (i / (n - 1)) for i in range(n)]


def integrate(f, a, b, n=2000):
    """Simpson's rule."""
    n += n % 2
    w = (b - a) / n
    return w / 3 * (f(a) + f(b) + sum((4 if i % 2 else 2) * f(a + i * w) for i in range(1, n)))


def solve(f, a, b, steps=200):
    """Where f crosses nought between a and b (halving)."""
    fa = f(a)
    for _ in range(steps):
        m = (a + b) / 2
        if (f(m) > 0) == (fa > 0):
            a = m
        else:
            b = m
    return (a + b) / 2


def march(rate, x0, t0, t1, n=1000):
    """Runge-Kutta: x' = rate(t, x) from t0 to t1; x a list. Gives [(t, x), ...]."""
    w = (t1 - t0) / n
    t, x, out = t0, list(x0), [(t0, tuple(x0))]
    for i in range(n):
        k1 = rate(t, x)
        k2 = rate(t + w / 2, [a + w / 2 * b for a, b in zip(x, k1)])
        k3 = rate(t + w / 2, [a + w / 2 * b for a, b in zip(x, k2)])
        k4 = rate(t + w, [a + w * b for a, b in zip(x, k3)])
        x = [a + w / 6 * (p + 2 * q + 2 * r + s) for a, p, q, r, s in zip(x, k1, k2, k3, k4)]
        t = t0 + (i + 1) * w
        out.append((t, tuple(x)))
    return out


LAWS, CHECKS, CURVES, TURNS = {}, {}, {}, {}


def _mark(table, id):
    def put(f):
        if id in table:
            raise ValueError(f"{id} twice")
        table[id] = f
        return f
    return put


def law(id):
    """The law itself, as a function anybody can call with other numbers."""
    return _mark(LAWS, id)


def check(id):
    """What the law says for the case in the book: one number in the unit the book gives."""
    return _mark(CHECKS, id)


def curve(id, turn=None):
    """The law as a picture: a dict with x, xunit, y, yunit, line, and if there are any measured points, points and source; names and second
    for a second line; turn: the one number of the law that a reader may turn (see above)."""
    if turn is not None:
        TURNS[id] = turn
    return _mark(CURVES, id)
