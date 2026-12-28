"""Before time: the space of equations. Functions work in SI (or say which natural unit); conversions are written out."""
import numpy as np

from core import *

MU0_OLD = 4 * pi * 1e-7                      # N/A^2, the magnetic constant as it was defined until 2019


# ---------------------------------------------------------------- light-cone
@law("light-cone")
def interval_squared(dt, dx):
    """ds^2 = -c^2 dt^2 + dx^2 in m^2, between two events dt seconds and dx metres apart. Negative: one can cause the other."""
    return -(c * dt) ** 2 + dx ** 2


def moving_lifetime(rest_lifetime, gamma_):
    """What a clock moving with Lorentz factor gamma_ is seen to take: the interval along its path is the same for all."""
    speed = c * sqrt(1 - 1 / gamma_ ** 2)
    own = sqrt(-interval_squared(1.0, speed)) / c        # own seconds per second of the laboratory
    return rest_lifetime / own


@check("light-cone")
def muon_in_the_ring():
    # rest mean life of the muon 2.1969811 microseconds (PDG 2026); gamma = 29.33 in the CERN ring (Bailey 1977)
    return moving_lifetime(2.1969811e-6, 29.33) / 1e-6


@curve("light-cone")
def muon_clock():
    speeds = [0.02 * i for i in range(50)] + [0.99, 0.995, 0.998, 0.999, 0.9995]
    speeds = sorted(set(speeds))
    return dict(x="speed of the muon", xunit="share of light speed", y="how long it lives", yunit="millionths of a second", logy=True,
                line=[(b, moving_lifetime(2.1969811e-6, 1 / sqrt(1 - b * b)) / 1e-6) for b in speeds],
                points=[(0.0, 2.1969811), (sqrt(1 - 1 / 29.33 ** 2), 64.419)],
                source="PDG 2026 (at rest); Bailey et al. 1977 (CERN muon ring)")


# ---------------------------------------------------------------- noether
@law("noether")
def daughter_momentum(parent, one, other):
    """A body at rest falls into two. Energy and momentum are kept, so both fly off with this momentum (masses in MeV/c^2,
    result in MeV/c)."""
    return sqrt((parent ** 2 - (one + other) ** 2) * (parent ** 2 - (one - other) ** 2)) / (2 * parent)


@check("noether")
def muon_from_pion():
    # pion mass from X rays of pionic nitrogen, 139.57077 MeV (Trassinelli 2016): weighed without this decay
    # muon mass 105.6583755 MeV (CODATA 2022); the neutrino's mass is too small to matter
    return daughter_momentum(139.57077, 105.6583755, 0.0)


@curve("noether")
def momentum_by_parent():
    return dict(x="mass of the body that decays", xunit="MeV", y="momentum of the muon", yunit="MeV/c",
                line=[(m, daughter_momentum(m, 105.6583755, 0.0)) for m in linspace(106, 520, 60)],
                points=[(139.57077, 29.792)], source="Assamagan et al. 1996")


# ---------------------------------------------------------------- least-action
@law("least-action")
def quickest_crossing(v1, v2, height1=1.0, height2=1.0, across=1.0):
    """Light goes from height1 above a surface to height2 below it, `across` metres further on, at speed v1 above and v2
    below. Gives the place x (m) where it crosses the surface: the one with the least time (Fermat)."""
    def slope(x):
        return x / (v1 * hypot(x, height1)) - (across - x) / (v2 * hypot(across - x, height2))
    return solve(slope, 0.0, across, 100)


@check("least-action")
def speed_ratio_from_bending():
    # measured by bending alone: water has a refractive index of 1.334, so a ray at 45 degrees goes on at asin(sin45/1.334).
    # Which ratio of speeds makes exactly that bent path the quickest one?
    i = radians(45)
    r = asin(sin(i) / 1.334)
    x_seen, across = tan(i), tan(i) + tan(r)             # heights 1 m and 1 m
    return solve(lambda n: quickest_crossing(n, 1.0, 1.0, 1.0, across) - x_seen, 1.0001, 3.0, 60)


@curve("least-action", turn=dict(name="how many times slower light is below", unit="", values=(1.1, 1.2, 1.334, 1.5, 1.8, 2.4), start=1.334,
                                 tell=lambda n: ("widest angle at which light from below gets out", degrees(asin(1 / n)), "degrees from straight up")))
def bending_in_water(slower=1.334):
    """1.33 is water, 1.5 glass, 2.4 diamond."""
    def refracted(deg):
        i = radians(deg)
        v_air, v_water = slower, 1.0
        def out_angle(across):
            x = quickest_crossing(v_air, v_water, 1.0, 1.0, across)
            return atan(x) - i
        across = solve(out_angle, 1e-9, 500.0, 80)
        x = quickest_crossing(v_air, v_water, 1.0, 1.0, across)
        return degrees(atan(across - x))
    return dict(x="angle in air", xunit="degrees", y="angle below the surface", yunit="degrees",
                line=[(d, refracted(d)) for d in linspace(0.5, 85, 40)])


# ---------------------------------------------------------------- einstein-field
GMSUN = 1.3271244e20                        # m^3/s^2, gravity of the Sun (IAU nominal)


@law("einstein-field")
def period_change(P, e, m1, m2):
    """Seconds per second by which the round of two stars (masses in Suns) with period P (s) and eccentricity e shrinks,
    because they send out gravitational waves (the leading term of Einstein's equations; Peters 1964)."""
    G1, G2 = m1 * GMSUN, m2 * GMSUN
    shape = (1 + 73 / 24 * e ** 2 + 37 / 96 * e ** 4) * (1 - e * e) ** -3.5
    return -192 * pi / (5 * c ** 5) * (P / (2 * pi)) ** (-5 / 3) * shape * G1 * G2 * (G1 + G2) ** (-1 / 3)


def perihelion_advance(a, e, M_gm=GMSUN):
    """Radians per round by which the near point of an orbit (a in m) moves forward."""
    return 6 * pi * M_gm / (c ** 2 * a * (1 - e * e))


def time_to_meet(P, e, m1, m2):
    """Seconds until two such stars run into each other: the waves make their path smaller and rounder (Peters 1964, eq. 5.14)."""
    G1, G2 = m1 * GMSUN, m2 * GMSUN
    a = ((G1 + G2) * (P / (2 * pi)) ** 2) ** (1 / 3)
    c0 = a * (1 - e * e) / e ** (12 / 19) * (1 + 121 / 304 * e * e) ** (-870 / 2299)
    rounder = integrate(lambda x: x ** (29 / 19) * (1 + 121 / 304 * x * x) ** (1181 / 2299) / (1 - x * x) ** 1.5, 0.0, e, 400)
    return 12 / 19 * c0 ** 4 * rounder / (64 / 5 * G1 * G2 * (G1 + G2) / c ** 5)


@check("einstein-field")
def double_pulsar():
    # Pb, e and the masses from Kramer et al. 2021; the masses come from two other effects, not from the shrinking
    return period_change(0.1022515592973 * day, 0.087777023, 1.338185, 1.248868) / 1e-12


PULSAR_HOURS = 0.1022515592973 * 24


@curve("einstein-field", turn=dict(name="time for one round", unit="hours", values=(1.5, 2, PULSAR_HOURS, 3, 4, 5), start=PULSAR_HOURS,
                                   tell=lambda P: ("time until the two stars meet",
                                                   time_to_meet(P * 3600, 0.087777023, 1.338185, 1.248868) / Myr, "million years")))
def falling_behind(hours=PULSAR_HOURS):
    P, e = hours * 3600, 0.087777023
    rate = period_change(P, e, 1.338185, 1.248868)
    return dict(x="years of watching", xunit="years", y="the near point comes early by", yunit="seconds",
                line=[(t, -0.5 * rate / P * (t * year) ** 2) for t in linspace(0, 20, 41)])


# ---------------------------------------------------------------- quantum-wave
def _hylleraas(Z, order, k):
    """Lowest energy (hartree) of two electrons round a nucleus of charge Z with infinite mass: Schroedinger's equation
    solved with trial waves s^n t^m u^p exp(-k s), s = r1+r2, t = r1-r2, u = r12, n+m+p <= order, m even."""
    basis = [(n, m, p) for n in range(order + 1) for m in range(0, order + 1, 2) for p in range(order + 1) if n + m + p <= order]

    def integral(terms):
        total = 0.0
        for coef, a, b, cc in terms:
            total += coef * factorial(a + b + cc + 2) / (2 * k) ** (a + b + cc + 3) / ((b + 1) * (b + cc + 2))
        return total

    def times(*polys):
        out = [(1.0, 0, 0, 0)]
        for poly in polys:
            out = [(x * y, a + d, b + e_, f + g) for x, a, b, f in out for y, d, e_, g in poly if x * y != 0]
        return out

    def ds(n, m, p):
        return [(float(n), n - 1, m, p), (-k, n, m, p)]

    def dt(n, m, p):
        return [(float(m), n, m - 1, p)]

    def du(n, m, p):
        return [(float(p), n, m, p - 1)]

    weight = [(1.0, 2, 0, 1), (-1.0, 0, 2, 1)]            # u (s^2 - t^2)
    cross_su = [(2.0, 1, 0, 2), (-2.0, 1, 2, 0)]           # 2 s (u^2 - t^2)
    cross_tu = [(2.0, 2, 1, 0), (-2.0, 0, 1, 2)]           # 2 t (s^2 - u^2)
    potential = [(-4.0 * Z, 1, 0, 1), (1.0, 2, 0, 0), (-1.0, 0, 2, 0)]
    N = len(basis)
    H, S = np.zeros((N, N)), np.zeros((N, N))
    for i, a in enumerate(basis):
        for j, b in enumerate(basis):
            if j < i:
                continue
            fa, fb = [(1.0,) + a], [(1.0,) + b]
            kinetic = (integral(times(weight, ds(*a), ds(*b))) + integral(times(weight, dt(*a), dt(*b)))
                       + integral(times(weight, du(*a), du(*b)))
                       + 0.5 * (integral(times(cross_su, ds(*a), du(*b))) + integral(times(cross_su, du(*a), ds(*b))))
                       + 0.5 * (integral(times(cross_tu, dt(*a), du(*b))) + integral(times(cross_tu, du(*a), dt(*b)))))
            H[i, j] = H[j, i] = kinetic + integral(times(potential, fa, fb))
            S[i, j] = S[j, i] = integral(times(weight, fa, fb))
    scale = 1 / np.sqrt(np.diag(S))
    H, S = H * np.outer(scale, scale), S * np.outer(scale, scale)
    inv = np.linalg.inv(np.linalg.cholesky(S))
    return float(np.linalg.eigvalsh(inv @ H @ inv.T)[0])


@law("quantum-wave")
def two_electron_energy(Z=2, order=5):
    """The lowest energy a two-electron atom can have, in hartree (27.2 eV): the best of Schroedinger's waves of the
    given order. The one free number k, how fast the wave fades, is set where the energy is lowest."""
    lo, hi = 0.7 * Z, 1.3 * Z
    for _ in range(24):
        a, b = lo + (hi - lo) / 3, hi - (hi - lo) / 3
        if _hylleraas(Z, order, a) < _hylleraas(Z, order, b):
            hi = b
        else:
            lo = a
    return _hylleraas(Z, order, (lo + hi) / 2)


def hydrogen_level(n, Z=1, M=mp):
    """Energy (J) of level n of one electron round a nucleus of charge Z and mass M."""
    mu = me * M / (me + M)
    return -mu * (Z * alpha * c) ** 2 / (2 * n * n)


@check("quantum-wave")
def helium_ionisation():
    # energy to pull one electron off helium: what is left (one electron, -Z^2/2 = -2 hartree) minus what was there.
    hartree = me * (alpha * c) ** 2 / eV
    M_alpha = 6.644657345e-27                            # kg, nucleus of helium-4 (CODATA 2022)
    return (-2.0 - two_electron_energy(2, 5)) * hartree * M_alpha / (M_alpha + me)


@curve("quantum-wave")
def balmer():
    def wavelength(n):
        return h * c / (hydrogen_level(n) - hydrogen_level(2)) / 1e-9 / 1.000277       # nm in air
    return dict(x="level the electron falls from (to level 2)", xunit="number", y="wavelength of the light", yunit="nanometres in air",
                line=[(n, wavelength(n)) for n in linspace(3, 12, 40)],
                points=[(3, 656.285), (4, 486.136), (5, 434.046), (6, 410.174)], source="NIST Handbook of Basic Atomic Spectroscopic Data")


# ---------------------------------------------------------------- uncertainty
@law("uncertainty")
def least_spring_energy(mass, omega):
    """Least energy (J) of a mass on a spring of angular frequency omega: a spread dx costs at least hbar^2/(8 m dx^2) of
    motion and m omega^2 dx^2 / 2 of stretch. The sum is smallest, never nought, at hbar omega / 2."""
    def energy(dx):
        return hbar ** 2 / (8 * mass * dx ** 2) + mass * omega ** 2 * dx ** 2 / 2
    best = sqrt(hbar / (2 * mass * omega))
    lo, hi = 0.2 * best, 5 * best
    for _ in range(100):
        a, b = lo + (hi - lo) / 3, hi - (hi - lo) / 3
        lo, hi = (lo, b) if energy(a) < energy(b) else (a, hi)
    return energy((lo + hi) / 2)


@check("uncertainty")
def heavy_hydrogen():
    # only light hydrogen's vibration (NIST: 4401.213 and 121.336 cm^-1) and the two nuclear masses go in
    md = 3.3435837768e-27                                 # kg, deuteron (CODATA 2022)
    we, wexe = 4401.213, 121.336
    wn = h * c * 100                                      # J per cm^-1
    mu_h, mu_d = mp / 2, md / 2
    omega_h = 2 * pi * c * we * 100
    omega_d = omega_h * sqrt(mu_h / mu_d)                 # same spring, heavier mass
    zero_h = least_spring_energy(mu_h, omega_h) - wexe / 4 * wn
    zero_d = least_spring_energy(mu_d, omega_d) - wexe / 4 * wn * mu_h / mu_d
    return (zero_h - zero_d) / wn


@curve("uncertainty", turn=dict(name="weight of each atom, on the same spring", unit="times hydrogen's", values=(1, 2, 3, 5, 10), start=1,
                                tell=lambda m: ("energy the two keep even at absolute zero",
                                                least_spring_energy(m * mp / 2, 2 * pi * c * 4401.213 * 100 / sqrt(m)) / eV, "electronvolts")))
def cannot_lie_still(weight=1):
    """The spring, made by the electrons, is the same for light (1), heavy (2) and superheavy (3) hydrogen."""
    mu, omega = mp / 2, 2 * pi * c * 4401.213 * 100
    best = sqrt(hbar / (2 * mu * omega))
    return dict(x="how sharply the place is fixed (spread)", xunit="picometres", y="energy of the two atoms", yunit="eV",
                line=[(x * best / 1e-12, (hbar ** 2 / (8 * weight * mu * (x * best) ** 2) + mu * omega ** 2 * (x * best) ** 2 / 2) / eV)
                      for x in linspace(0.4, 2.5, 40)])


# ---------------------------------------------------------------- dirac-qed
# QED coefficients of (alpha/pi)^n for the electron, mass effects of muon and tau included (CODATA 2022, table XVIII).
# The fifth: -0.93042 from diagrams with loops (Aoyama 2018) + 6.800 without (Aoyama et al. 2025) - 0.0038 (muon).
QED = (0.5, -0.328478444, 1.181234017, -1.91132213891, -0.93042 + 6.800 - 0.0038)
HADRONS, WEAK = 1.693e-12, 0.03053e-12


@law("dirac-qed")
def electron_anomaly(inverse_alpha=137.035999206):
    """a = (g - 2)/2 of the electron from the fine-structure constant measured elsewhere (default: recoil of rubidium
    atoms, Morel et al. 2020), with hadron and weak parts from CODATA 2022."""
    x = 1 / (inverse_alpha * pi)
    return sum(coef * x ** (n + 1) for n, coef in enumerate(QED)) + HADRONS + WEAK


@check("dirac-qed")
def electron_magnet():
    return electron_anomaly() / 1e-3


@curve("dirac-qed")
def two_alphas():
    return dict(x="1/alpha measured with atoms, above 137.035999", xunit="billionths", y="magnetism of the electron (g-2)/2, above 0.001159652",
                yunit="trillionths",
                line=[(d, electron_anomaly(137.035999 + d * 1e-9) * 1e12 - 1159652000) for d in linspace(0, 260, 27)],
                points=[(46, 180.59), (206, 180.59)], source="caesium (Parker 2018) and rubidium (Morel 2020) recoil; electron: Fan et al. 2023")


# ---------------------------------------------------------------- standard-model
@law("standard-model")
def w_mass(mt=172.60, mH=125.1, mZ=91.1879, dalpha_had=0.02758, alpha_s=0.1177):
    """Mass of the W boson in GeV foretold from the top quark, the Higgs boson, the Z boson (GeV), the hadrons' part of
    the running charge and the strong coupling: the full two-loop result as fitted by Awramik et al. 2004 (eq. 6 to 8).
    Fermi's constant and alpha are inside the numbers."""
    dH = log(mH / 100)
    dh = (mH / 100) ** 2
    dt = (mt / 174.3) ** 2 - 1
    dZ = mZ / 91.1875 - 1
    da = (0.0314977 + dalpha_had) / 0.05907 - 1
    ds = alpha_s / 0.119 - 1
    return (80.3779 - 0.05427 * dH - 0.008931 * dH ** 2 + 0.0000882 * dH ** 4 + 0.000161 * (dh - 1) - 1.070 * da
            + 0.5237 * dt - 0.0679 * dt ** 2 - 0.00179 * dH * dt + 0.0000664 * dh * dt - 0.0795 * ds + 114.9 * dZ)


@check("standard-model")
def w_boson():
    return w_mass() * 1000


@curve("standard-model", turn=dict(name="mass of the Higgs boson", unit="billion electronvolts", values=(30, 60, 125.1, 250, 500, 1000), start=125.1,
                                   tell=lambda mH: ("the W boson's mass then misses the measured one by",
                                                    abs(w_mass(mH=mH) * 1000 - 80362.5) / 7.7, "times the error of measuring")))
def w_against_top(mH=125.1):
    """The fit is good for a Higgs boson of 10 to 1,000 GeV (Awramik et al. 2004); the W boson of the check: 80,362.5 +- 7.7 MeV."""
    return dict(x="mass of the top quark", xunit="GeV", y="mass of the W boson", yunit="MeV",
                line=[(m, w_mass(mt=m, mH=mH) * 1000) for m in linspace(155, 190, 36)],
                points=[(172.60, 80362.5), (172.60, 80433.5)], source="PDG 2026: world average, and CDF 2022 which is left out of it")


# ---------------------------------------------------------------- entropy
@law("entropy")
def gas_entropy(mass_u, T, p=101325.0):
    """S = k ln W for a mole of a gas of single atoms (Sackur and Tetrode), J/(mol K). mass_u in atomic mass units."""
    m = mass_u * u
    cells = (2 * pi * m * kB * T / h ** 2) ** 1.5 * kB * T / p      # quantum boxes per atom
    return R * (log(cells) + 2.5)


@check("entropy")
def neon_at_boiling():
    # the law counts an ideal gas. Real neon at 27.2 K and 1 atm has 0.79 J/(mol K) less, because its atoms pull on each other:
    # NIST WebBook, entropy 103.15 at 0.001 MPa and 63.976 at 0.1012 MPa, less R ln(101.2) for the pressure
    pull = 103.15 - 63.976 - R * log(101.2)
    return gas_entropy(20.180, 27.2) - pull


@curve("entropy", turn=dict(name="room for the gas", unit="times the room at 1 atmosphere", values=(1, 2, 5, 10, 30), start=1,
                            tell=lambda room: ("looks needed to find ten of its atoms all in the old room", room ** 10, "")))
def neon_gas(room=1):
    return dict(x="temperature", xunit="K", y="entropy of one mole of neon", yunit="J/(mol K)",
                line=[(T, gas_entropy(20.180, T, 101325.0 / room)) for T in linspace(25, 320, 40)],
                points=[(27.2, 96.40)], source="calorimetry, as summed in M. S. Suzuki's lecture notes (from Kittel)")


# ---------------------------------------------------------------- planck-radiation
@law("planck-radiation")
def black_body(nu, T):
    """Brightness of a black body in W/(m^2 Hz sr) at frequency nu (Hz) and temperature T (K)."""
    return 2 * h * nu ** 3 / c ** 2 / (exp(h * nu / (kB * T)) - 1)


@check("planck-radiation")
def brightest_colour():
    # the warmth of the oldest light read from cyanogen molecules in gas clouds: 2.729 K (Roth, Meyer, Hawkins 1993)
    T = 2.729

    def slope(nu):
        return black_body(nu * 1.00001, T) - black_body(nu * 0.99999, T)
    return solve(slope, 50e9, 400e9, 80) / 1e9


FIRAS = [(2.27, 200.723), (2.72, 249.508), (3.18, 293.024), (3.63, 327.770), (4.08, 354.081), (4.54, 372.079), (4.99, 381.493),
         (5.45, 383.478), (5.90, 378.901), (6.35, 368.833), (6.81, 354.063), (7.26, 336.278), (7.71, 316.076), (8.17, 293.924),
         (8.62, 271.432), (9.08, 248.239), (9.53, 225.940), (9.98, 204.327), (10.44, 183.262), (10.89, 163.830), (11.34, 145.750),
         (11.80, 128.835), (12.25, 113.568), (12.71, 99.451), (13.16, 87.036), (13.61, 75.876), (14.07, 65.766), (14.52, 57.008),
         (14.97, 49.223), (15.43, 42.267), (15.88, 36.352), (16.34, 31.062), (16.79, 26.580), (17.24, 22.644), (17.70, 19.255),
         (18.15, 16.391), (18.61, 13.811), (19.06, 11.716), (19.51, 9.921), (19.97, 8.364), (20.42, 7.087), (20.87, 5.801),
         (21.33, 4.523)]                      # waves per cm, MJy/sr: COBE/FIRAS monopole spectrum (Fixsen et al. 1996)


def particles_of_light(T):
    """Particles of light per m^3 in a space filled with the glow of temperature T: 4 pi B / c, each of energy h nu, over all colours."""
    warm = kB * T / h
    return integrate(lambda nu: 4 * pi * black_body(nu, T) / (c * h * nu), 1e-6 * warm, 40 * warm)


@curve("planck-radiation", turn=dict(name="warmth of the oldest light", unit="kelvin", values=(2, 2.4, 2.725, 3, 3.3), start=2.725,
                                     tell=lambda T: ("particles of light in each cubic centimetre", particles_of_light(T) / 1e6, "")))
def oldest_light(T=2.725):
    return dict(x="frequency of the oldest light", xunit="GHz", y="brightness", yunit="MJy/sr",
                line=[(f / 1e9, black_body(f, T) / 1e-20) for f in linspace(30e9, 660e9, 60)],
                points=[(k * 100 * c / 1e9, v) for k, v in FIRAS], source="COBE/FIRAS monopole spectrum, NASA LAMBDA")


# ---------------------------------------------------------------- horizon-entropy
@law("horizon-entropy")
def horizon_entropy(area):
    """Entropy (J/K) of a horizon of the given area (m^2): k A / (4 l_P^2)."""
    return kB * area / (4 * lP ** 2)


def horizon_area(mass, spin=0.0):
    """Area (m^2) of a black hole of the given mass (kg) and spin (0 to 1)."""
    return 8 * pi * (G * mass / c ** 2) ** 2 * (1 + sqrt(1 - spin ** 2))


@check("horizon-entropy")
def did_it_shrink():
    # the law: the entropy after a merger is not smaller than the two before. 1 = the new horizon is at least as large.
    before = 240000e6                                  # m^2, the two holes of GW250114 together (LIGO)
    least_after = solve(lambda a: horizon_entropy(a) - horizon_entropy(before), 0.0, 10 * before, 100)
    return 1.0 if least_after >= before * (1 - 1e-9) else 0.0


@curve("horizon-entropy")
def bits_by_mass():
    return dict(x="mass of the black hole", xunit="Suns", y="information its horizon can hold", yunit="bits", logx=True, logy=True,
                line=[(m, horizon_entropy(horizon_area(m * Msun)) / (kB * log(2))) for m in logspace(1, 1e10, 40)])


# ---------------------------------------------------------------- inflation
@law("inflation")
def ripple_tilt(N=55.0):
    """n_s = 1 - 2/N for a field rolling on a long flat slope (Starobinsky's kind), N = how many times space still grew
    e-fold after the ripple left. N lies between 50 and 60 and is not known."""
    return 1 - 2 / N


@check("inflation")
def tilt_of_ripples():
    return ripple_tilt(55.0)


@curve("inflation")
def tilt_by_folds():
    return dict(x="e-folds of growth still to come", xunit="number", y="tilt of the ripples n_s", yunit="pure number",
                line=[(n, ripple_tilt(n)) for n in linspace(40, 70, 31)])


# ---------------------------------------------------------------- baryon-surplus
@law("baryon-surplus")
def standard_model_surplus(T_GeV=100.0, J=3.16e-5):
    """Rough size of the matter surplus the Standard Model's own broken mirror symmetry can make: Jarlskog's invariant
    over T^12 (quark masses in GeV, PDG 2026). The real yield is smaller still."""
    mu_, md, ms, mc, mb, mt = 0.00216, 0.0047, 0.0929, 1.2729, 4.186, 172.6
    masses = ((mt ** 2 - mc ** 2) * (mt ** 2 - mu_ ** 2) * (mc ** 2 - mu_ ** 2)
              * (mb ** 2 - ms ** 2) * (mb ** 2 - md ** 2) * (ms ** 2 - md ** 2))
    return J * masses / T_GeV ** 12


@check("baryon-surplus")
def matter_left():
    return standard_model_surplus() / 1e-10


@curve("baryon-surplus")
def surplus_by_heat():
    return dict(x="temperature when the surplus was made", xunit="GeV", y="surplus the known laws could leave", yunit="per light particle",
                logx=True, logy=True, line=[(T, standard_model_surplus(T)) for T in logspace(10, 300, 30)])


# ---------------------------------------------------------------- universe-models
@law("universe-models")
def no_boundary_log_weight(Lambda):
    """Hartle and Hawking's weight of a universe that starts with no edge, as the logarithm: 3 pi / (Lambda l_P^2) for a
    cosmological constant Lambda (1/m^2). Others (Vilenkin) give it the opposite sign; nobody can tell."""
    return 3 * pi / (Lambda * lP ** 2)


@curve("universe-models")
def no_edge():
    def size(t):                                        # time in units of 1/H; before 0 the time is imaginary
        return cos(t) if t < 0 else cosh(t)
    return dict(x="time (before 0: time behaves like a direction of space)", xunit="1/H", y="size of the universe", yunit="1/H",
                line=[(t, size(t)) for t in linspace(-pi / 2, 2.0, 60)])


# ---------------------------------------------------------------- e8-symmetry
@law("e8-symmetry")
def e8_masses():
    """The eight masses of Zamolodchikov's theory, in units of the lightest: the one all-positive eigenvector of the
    diagram of E8 (which of its eight knots are joined)."""
    A = np.zeros((8, 8))
    for i, j in [(0, 1), (1, 2), (2, 3), (3, 4), (4, 5), (5, 6), (4, 7)]:
        A[i, j] = A[j, i] = 1
    values, vectors = np.linalg.eigh(A)
    v = np.abs(vectors[:, -1])
    return sorted(float(x) for x in v / v.min())


@check("e8-symmetry")
def sixth_note():
    return e8_masses()[5]


@curve("e8-symmetry")
def eight_notes():
    m = e8_masses()
    return dict(x="note", xunit="number", y="energy", yunit="times the lowest note",
                line=[(i + 1, x) for i, x in enumerate(m)],
                points=[(1, 1.0), (2, 0.26 / 0.16), (3, 0.32 / 0.16), (4, 0.40 / 0.16), (5, 0.47 / 0.16), (6, 0.51 / 0.16)],
                source="Amelin et al. 2020, CoNb2O6 at 4.75 T and 0.25 K")


# ---------------------------------------------------------------- holofractal
@law("holofractal")
def haramein_radius(mass_MeV):
    """Haramein's rule r = 4 hbar / (m c), in femtometres, for a particle of the given mass."""
    return 4 * hbar / (mass_MeV * MeV / c ** 2 * c) / fm


@check("holofractal")
def pion_radius():
    return haramein_radius(139.57039)


@curve("holofractal", turn=dict(name="radius counted in quantum lengths", unit="", values=(0.5, 1, 2, 4, 8), start=4,
                                tell=lambda n: ("radius of the pion (0.66 is measured)", haramein_radius(139.57039) * n / 4, "femtometres")))
def radius_by_mass(lengths=4):
    """The rule says 4; no one number fits all three: the pion asks for 0.47, the kaon for 1.4, the proton for 4."""
    return dict(x="mass of the particle", xunit="MeV", y="charge radius", yunit="femtometres", logx=True, logy=True,
                line=[(m, haramein_radius(m) * lengths / 4) for m in logspace(100, 1500, 40)],
                points=[(139.57, 0.659), (493.677, 0.560), (938.272, 0.84075)], source="PDG 2026 (pion, kaon); CODATA 2022 (proton)")


# ---------------------------------------------------------------- maxwell-light
@law("maxwell-light")
def wave_speed(eps, mu=MU0_OLD):
    """Speed (m/s) of an electric and magnetic wave in a stuff with permittivity eps (F/m) and permeability mu (N/A^2)."""
    return 1 / sqrt(eps * mu)


@check("maxwell-light")
def light_from_condensers():
    # Rosa and Dorsey 1907: ratio of the electrostatic to the electromagnetic unit 2.9971e10 cm/s, in the ohm of their day;
    # that ohm is 1.000495 true ohms (NBS Circular 475), and the ratio goes with the square root of the ohm.
    v = 2.9971e10 / 100 * sqrt(1.000495)                  # m/s
    eps_measured = 1 / (MU0_OLD * v ** 2)                 # what the condensers measured
    return wave_speed(eps_measured)


@curve("maxwell-light")
def wavelengths():
    return dict(x="frequency", xunit="Hz", y="wavelength", yunit="m", logx=True, logy=True,
                line=[(f, wave_speed(eps0) / f) for f in logspace(1e3, 1e20, 40)])


# ---------------------------------------------------------------- bell-test
def chsh(angle):
    """S for two entangled particles measured along directions 0, 2*angle (one side) and angle, -angle (other side)."""
    def E(a, b):
        return -cos(a - b)                                # quantum mechanics, singlet pair
    a, a2, b, b2 = 0.0, 2 * angle, angle, -angle
    return abs(E(a, b) - E(a2, b2) + E(a, b2) + E(a2, b))


@law("bell-test")
def best_chsh():
    """The largest S quantum mechanics allows (2 root 2). Whatever carries its answers with it cannot pass 2."""
    lo, hi = 0.0, pi / 2
    for _ in range(100):
        a, b = lo + (hi - lo) / 3, hi - (hi - lo) / 3
        lo, hi = (a, hi) if chsh(a) < chsh(b) else (lo, b)
    return chsh((lo + hi) / 2)


@check("bell-test")
def photon_pairs():
    return best_chsh()


@curve("bell-test", turn=dict(name="pairs that arrive undisturbed", unit="in 100", values=(50, 60, 71, 80, 90, 100), start=100,
                              tell=lambda kept: ("largest S (hidden answers reach 2)", kept / 100 * best_chsh(), "")))
def chsh_by_angle(kept=100):
    """The pairs that were disturbed answer at random and add nothing to S."""
    angles = linspace(0, 90, 46)
    return dict(x="angle between the settings", xunit="degrees", y="S (no hidden answers can pass 2)", yunit="pure number",
                names=("linked pairs", "hidden answers at most"), second=[(d, 2.0) for d in angles],
                line=[(d, kept / 100 * chsh(radians(d))) for d in angles])
