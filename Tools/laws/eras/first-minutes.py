"""The first minutes: why atoms hold."""
from core import *
from functools import lru_cache
import numpy as np

HBARC = hbar * c / MeV / fm          # MeV fm, 197.327


# ---------------------------------------------------------------- coulomb
@law("coulomb")
def coulomb_force(q1, q2, r):
    """Newtons between two charges q1, q2 (C) at distance r (m); positive is a push apart."""
    return q1 * q2 / (4 * pi * eps0 * r**2)


@check("coulomb")
def exponent_departure():
    """How far the power of the distance differs from 2, in units of 1e-16 (the law: not at all)."""
    power = -log(coulomb_force(qe, qe, 2.0) / coulomb_force(qe, qe, 1.0)) / log(2.0)
    return (power - 2) / 1e-16


@curve("coulomb", turn=dict(name="protons in each of the two nuclei", unit="", values=(1, 2, 8, 26, 92), start=1,
                            tell=lambda Z: ("their push a ten-billionth of a millimetre apart, as a weight",
                                            1000 * coulomb_force(Z * qe, Z * qe, 1e-13) / g0, "grams")))
def push_of_two_nuclei(Z=1):
    """Hydrogen, helium, oxygen, iron, uranium. A line begins where two such nuclei touch: each is 1.2 fm times the cube root of its weight wide
    from its middle, and closer than that they are no two charges any more."""
    weight = {1: 1, 2: 4, 8: 16, 26: 56, 92: 238}[Z]
    touch = 1e-15 if Z == 1 else 2 * 1.2e-15 * weight**(1 / 3)
    return dict(x="distance", xunit="m", y="push between two nuclei", yunit="N", logx=True, logy=True,
                line=[(r, coulomb_force(Z * qe, Z * qe, r)) for r in logspace(touch, 1e-9, 40)])


# ---------------------------------------------------------------- strong coupling
ZETA3 = 1.2020569031595943


def _beta(nf):
    """Four-loop coefficients for a = alpha_s/pi (van Ritbergen, Vermaseren, Larin 1997)."""
    b0 = (11 - 2 * nf / 3) / 4
    b1 = (102 - 38 * nf / 3) / 16
    b2 = (2857 / 2 - 5033 * nf / 18 + 325 * nf**2 / 54) / 64
    b3 = (149753 / 6 + 3564 * ZETA3 - (1078361 / 162 + 6508 * ZETA3 / 27) * nf
          + (50065 / 162 + 6472 * ZETA3 / 81) * nf**2 + 1093 * nf**3 / 729) / 256
    return b0, b1, b2, b3


def _run(a_s, q0, q1, nf, n=200):
    """alpha_s from energy q0 to q1 (GeV) with nf kinds of quark."""
    b = _beta(nf)

    def rate(_, x):
        a = x[0]
        return [-a * a * (b[0] + b[1] * a + b[2] * a * a + b[3] * a**3)]

    return march(rate, [a_s / pi], log(q0**2), log(q1**2), n)[-1][1][0] * pi


MC, MB = 1.27, 4.18                  # charm and bottom quark masses, GeV (PDG, MS-bar at their own scale)


@law("strong-coupling")
def alpha_s(Q, a0=0.320, Q0=1.77686, nf0=3, more=0):
    """alpha_s at energy Q (GeV), from its value a0 at Q0 (GeV; default the tau mass, Pich and Rodriguez-Sanchez 2016,
    fixed-order fit to ALEPH tau decays). nf0: for how many kinds of quark a0 is given. Tau decays give it for 3, though the
    tau is heavier than the charm quark, so the way up starts by going down to MC with 3 kinds. Valid above about 1 GeV.
    Steps at MC and MB with the two-loop 11/72; the top quark (173 GeV) is left out. more: further kinds of light quark, which
    nobody has found; with 17 or more kinds in all the force would no longer weaken."""
    want = 3 if Q < MC else 4 if Q < MB else 5
    edge = {3: MC, 4: MB}                             # where the count goes from the key to one more
    a, q, nf = a0, Q0, nf0
    while nf != want:
        up = want > nf
        e = edge[nf if up else nf - 1]
        a = _run(a, q, e, nf + more)
        a *= 1 - (11 / 72) * (a / pi)**2 if up else 1 + (11 / 72) * (a / pi)**2
        q, nf = e, nf + 1 if up else nf - 1
    return _run(a, q, Q, nf + more)


@check("strong-coupling")
def at_the_z():
    return alpha_s(91.1876)


@curve("strong-coupling", turn=dict(name="further kinds of light quark, beyond those we know", unit="", values=(0, 1, 2, 3, 4, 5, 6), start=0,
                                    tell=lambda more: ("strength at the energy of the Z particle", alpha_s(91.1876, more=more), "")))
def running(more=0):
    """Six more, eleven in all, is as far as the series goes: with eight more its later terms together are as large as the first."""
    return dict(x="energy of the collision", xunit="GeV", y="strength of the strong force", yunit="(a pure number)", logx=True,
                logy=False, line=[(q, alpha_s(q, more=more)) for q in logspace(1.4, 2000, 40)],
                points=[(1.77686, 0.320), (91.1876, 0.1183)],
                source="tau decays (counting 3 kinds of quark, the line 4): Pich and Rodriguez-Sanchez 2016 (arXiv:1605.06830); Z recoil: ATLAS (arXiv:2309.12986)")


# ---------------------------------------------------------------- confinement
@law("confinement")
def quark_potential(r, kappa=0.52, a=2.34):
    """Energy (GeV) of a quark and antiquark at distance r (in 1/GeV; 1/GeV = 0.197 fm): V = -kappa/r + r/a^2, kappa = (4/3) alpha_s.
    kappa and a were fitted to the charm-anticharm levels by Eichten and others (1978, 1980)."""
    return -kappa / r + r / a**2


def onium_levels(m1, m2, n_levels=2, rmax=14.0, n=700):
    """Binding energies (GeV) of the S states of two quarks of masses m1, m2 (GeV) in quark_potential: Schroedinger on a grid."""
    mu = m1 * m2 / (m1 + m2)
    d = rmax / (n + 1)
    r = d * np.arange(1, n + 1)
    off = -np.ones(n - 1) / (2 * mu * d * d)
    H = np.diag(1 / (mu * d * d) + quark_potential(r)) + np.diag(off, 1) + np.diag(off, -1)
    return [float(e) for e in np.linalg.eigvalsh(H)[:n_levels]]


@check("confinement")
def bottom_step():
    """First excitation of bottom-antibottom (MeV), with the potential fitted to charm. mb = 5.18 GeV as Eichten and Quigg (1995)."""
    e = onium_levels(5.18, 5.18)
    return 1000 * (e[1] - e[0])


@curve("confinement")
def pull_apart():
    return dict(x="distance between the quarks", xunit="fm", y="energy stored between them", yunit="GeV", logx=False, logy=False,
                line=[(r, quark_potential(r / (HBARC / 1000))) for r in linspace(0.08, 1.5, 40)])


# ---------------------------------------------------------------- mass from energy
@law("mass-from-energy")
def mass_of_energy(E):
    """Kilograms that E joules weigh when they are held together at rest."""
    return E / c**2


@check("mass-from-energy")
def lost_mass_over_energy():
    """Mass lost times c squared, divided by the energy of the gamma ray given off, in a neutron capture."""
    E = 8.0 * MeV
    return mass_of_energy(E) * c**2 / E


# ---------------------------------------------------------------- force between protons and neutrons
@law("residual-strong-force")
def yukawa(r, m_MeV=134.977, g=1.0):
    """Shape of the pull carried by a particle of mass m_MeV at distance r (fm): -g exp(-r/R)/r with R = hbar/(m c). g sets the scale."""
    return -g * exp(-r * m_MeV / HBARC) / r


def force_range(m_MeV):
    """R = hbar/(m c) in fm."""
    return HBARC / m_MeV


def carrier_mass(R_fm):
    """The mass (MeV) that gives the range R."""
    return HBARC / R_fm


@check("residual-strong-force")
def pion_from_range():
    return carrier_mass(force_range(134.977))


@curve("residual-strong-force", turn=dict(name="mass of the particle that carries the pull", unit="million electronvolts",
                                          values=(30, 60, 134.977, 250, 400), start=134.977,
                                          tell=lambda m: ("how far the pull reaches", force_range(m), "femtometres")))
def short_reach(m=134.977):
    """What is left of the pion-carried pull, against a force of endless reach like the electric one."""
    return dict(x="distance", xunit="fm", y="share of an unscreened pull that is left", yunit="share", logx=False, logy=True,
                line=[(r, yukawa(r, m) / (-1.0 / r)) for r in linspace(0.5, 10, 40)])


# ---------------------------------------------------------------- nuclear binding
@law("nuclear-binding")
def binding_energy(Z, A, aV=15.76, aS=17.81, aC=0.711, aA=23.702, aP=34.0):
    """MeV that hold a nucleus of Z protons and A nucleons together (liquid drop, Weizsaecker 1935, Bethe 1936).
    Coefficients as fitted to the known nuclear masses and printed by Alonso and Finn (1969); pairing term aP / A^(3/4)."""
    N = A - Z
    pair = 0 if A % 2 else (aP / A**0.75 if Z % 2 == 0 else -aP / A**0.75)
    return aV * A - aS * A**(2 / 3) - aC * Z * (Z - 1) / A**(1 / 3) - aA * (N - Z)**2 / A + pair


B_ALPHA = 28.2957                    # MeV, binding of helium-4


@check("nuclear-binding")
def oganesson_decay():
    """Energy (MeV) set free when oganesson-294 (118 protons, first made after 2000) throws out a helium nucleus."""
    return binding_energy(116, 290) + B_ALPHA - binding_energy(118, 294)


def best_held(A, push=1):
    """MeV for each of A particles in the nucleus that holds best; push: the push between protons, against the one we know."""
    return max(binding_energy(Z, A, aC=0.711 * push) / A for Z in range(1, A))


@curve("nuclear-binding", turn=dict(name="electric push between protons", unit="times ours", values=(0.7, 0.85, 1, 1.2, 1.5), start=1,
                                    tell=lambda push: ("size of the tightest nucleus (62 is measured)",
                                                       max(range(12, 251), key=lambda A: best_held(A, push)), "protons and neutrons")))
def per_nucleon(push=1):
    # measured: from atomic masses (NIST) B = Z m(H) + N m(n) - M
    mH, mn_u, uMeV = 1.00782503223, 1.00866491595, 931.49410242
    atoms = [(2, 4, 4.00260325413), (3, 7, 7.0160034366), (6, 12, 12.0), (8, 16, 15.99491461957), (26, 56, 55.93493633),
             (28, 62, 61.92834537), (36, 84, 83.9114977282), (50, 120, 119.90220163), (82, 208, 207.9766525), (92, 238, 238.0507884)]
    pts = [(A, (Z * mH + (A - Z) * mn_u - M) * uMeV / A) for Z, A, M in atoms]
    return dict(x="protons and neutrons in the nucleus", xunit="count", y="binding for each", yunit="MeV", logx=False, logy=False,
                line=[(A, best_held(A, push)) for A in range(12, 251, 6)], points=pts,
                source="atomic masses: NIST Atomic Weights and Isotopic Compositions")


# ---------------------------------------------------------------- size of atoms
@law("atom-size")
def atom_radius(Z_eff=1.0, m=1.0):
    """Metres: the distance at which the cost of being confined, hbar^2/(2 m r^2), and the pull Z e^2/(4 pi eps0 r) balance best.
    m: mass of the electron, against ours; an electron and its antiparticle round each other count as 0.5."""
    return 4 * pi * eps0 * hbar**2 / (m * me * qe**2 * Z_eff)


def energy_at(r, Z=1.0, m=1.0):
    """Joules of one electron held within r of a charge Z: the uncertainty price plus the electric gain."""
    return hbar**2 / (2 * m * me * r**2) - Z * qe**2 / (4 * pi * eps0 * r)


@check("atom-size")
def helium_both_electrons():
    """eV needed to take both electrons from helium. Each electron sees a charge Z', chosen so that the total is least:
    in units of 2 Ry the energy is Z'^2 - 4 Z' + (5/8) Z' (the last term is the push of the electrons on each other)."""
    def total(z):
        Ry = -energy_at(atom_radius(1.0)) / eV
        return 2 * Ry * (z * z - 4 * z + 0.625 * z)

    Z_eff = solve(lambda z: total(z + 1e-5) - total(z - 1e-5), 1.0, 2.0, 50)
    return -total(Z_eff)


@curve("atom-size", turn=dict(name="mass of the electron", unit="times ours", values=(0.3, 0.5, 0.7, 1, 1.3), start=1,
                              tell=lambda m: ("distance at which the electron settles", atom_radius(m=m) / 1e-12, "picometres")))
def why_no_fall(m=1):
    a0 = atom_radius()
    return dict(x="distance of the electron from the proton", xunit="pm", y="energy", yunit="eV", logx=True, logy=False,
                line=[(r, energy_at(r * 1e-12, m=m) / eV) for r in logspace(0.5 * a0 * 1e12, 20 * a0 * 1e12, 40)])


# ---------------------------------------------------------------- time and warmth
def energy_density(T_MeV, gstar):
    """J/m^3 of light and fast particles at warmth kT = T_MeV; gstar counts the kinds (photons alone: 2)."""
    return gstar / 2 * arad * (T_MeV * MeV / kB)**4


@law("time-temperature")
def seconds_after_bang(T_MeV, gstar=10.75):
    """Age in seconds when kT = T_MeV: t = 1/(2H), H^2 = 8 pi G rho/3. Holds while radiation rules and gstar is steady."""
    H = sqrt(8 * pi * G / 3 * energy_density(T_MeV, gstar) / c**2)
    return 1 / (2 * H)


@check("time-temperature")
def kinds_of_neutrino():
    """The count of neutrinos that the expansion of the young universe should feel: the 2.9963 kinds found at the LEP
    collider (Janot and Jadach 2020), times 3.044/3 for the small extra heating when electrons and positrons die."""
    return 2.9963 * 3.044 / 3


@curve("time-temperature")
def cooling():
    def g(T):
        return 10.75 if T > 0.5 else 3.36
    return dict(x="time after the start", xunit="s", y="warmth, as energy kT", yunit="MeV", logx=True, logy=True,
                line=sorted((seconds_after_bang(T, g(T)), T) for T in logspace(0.02, 20, 40)))     # above 20 MeV muons add to g


# ---------------------------------------------------------------- helium (the first three minutes, worked through)
ME_MEV = me * c**2 / MeV
DM_MEV = (mn - mp) * c**2 / MeV


def _fd(x):
    return 1 / (np.exp(np.clip(x, -600, 600)) + 1)


def _pairs(z):
    """Integrals for electrons of mass z kT: (energy, energy + pressure)."""
    E = np.linspace(0, 60, 1200)
    w = np.sqrt(E**2 + z**2)
    f = E**2 * _fd(w)
    return float(np.trapezoid(f * w, E)), float(np.trapezoid(f * (w + E**2 / (3 * np.maximum(w, 1e-12))), E))


def _weak(T, Tnu, tau_n):
    """Rates per second of n -> p and p -> n (Weinberg's integrals, no radiative corrections), fixed by the neutron's lifetime."""
    q = DM_MEV / ME_MEV
    e = np.linspace(1, 1 + 40 * max(T, Tnu) / ME_MEV + q + 1, 900)
    k = e * np.sqrt(e**2 - 1)
    z, zn = ME_MEV / T, ME_MEV / Tnu
    np_ = np.trapezoid(k * ((e - q)**2 * _fd(-e * z) * _fd((e - q) * zn) + (e + q)**2 * _fd(e * z) * _fd(-(e + q) * zn)), e)
    pn = np.trapezoid(k * ((e + q)**2 * _fd(-e * z) * _fd((e + q) * zn) + (e - q)**2 * _fd(e * z) * _fd((q - e) * zn)), e)
    x = np.linspace(1, q, 3000)
    K = 1 / (tau_n * np.trapezoid(x * np.sqrt(x**2 - 1) * (x - q)**2, x))
    return float(K * np_), float(K * pn)


def _sv_np(T9):
    """N_A <sigma v> of n + p -> d + gamma, cm^3/(mol s) (Smith, Kawano and Malaney 1993)."""
    s = sqrt(T9)
    return 4.742e4 * (1 - 0.8504 * s + 0.4895 * T9 - 0.09623 * s**3 + 8.471e-3 * T9**2 - 2.80e-4 * s**5)


def _sv_dd(T9):
    """N_A <sigma v> of d + d -> anything, cm^3/(mol s) (Caughlan and Fowler 1988, both branches)."""
    t = T9**(1 / 3)
    a = 3.95e8 * T9**(-2 / 3) * exp(-4.259 / t) * (1 + 0.098 * t + 0.765 * t**2 + 0.525 * T9 + 9.61e-3 * t**4 + 0.0167 * t**5)
    b = 4.17e8 * T9**(-2 / 3) * exp(-4.258 / t) * (1 + 0.098 * t + 0.518 * t**2 + 0.355 * T9 - 0.010 * t**4 - 0.018 * t**5)
    return a + b


@lru_cache(maxsize=None)
def nucleosynthesis(eta=6.104e-10, tau_n=878.4, n_nu=3.044, n=700):
    """Follows neutrons, protons, deuterium and helium from kT = 10 MeV to 0.01 MeV. eta: nucleons per photon (from the
    CMB), tau_n: neutron lifetime (s), n_nu: kinds of neutrino. Gives the helium mass fraction and the history
    [(t, kT, neutron fraction, share of mass in helium)]. Deuterium that burns is counted straight into helium."""
    temps = logspace(10.0, 0.01, n)
    e0 = _pairs(0)
    bg = [_pairs(ME_MEV / T) for T in temps]
    gs = [2 + 3.5 * s / e0[1] for _, s in bg]          # entropy count of light and electron pairs
    ge = [2 + 3.5 * r / e0[0] for r, _ in bg]          # energy count of light and electron pairs
    lna = [-log(T) - log(g) / 3 for T, g in zip(temps, gs)]
    Yn = Yd = locked = 0.0
    t, hist = 0.0, []
    for i, T in enumerate(temps):
        Tnu = T * (gs[i] / 5.5)**(1 / 3)
        lnp, lpn = _weak(T, Tnu, tau_n)
        if i == 0:
            Yn = lpn / (lpn + lnp)
            continue
        rho = pi**2 / 30 * (ge[i] * T**4 + 1.75 * n_nu * Tnu**4) * MeV**4 / (hbar * c)**3 / c**2   # kg/m^3
        dt = (lna[i] - lna[i - 1]) / sqrt(8 * pi * G * rho / 3)
        t += dt
        T9 = T * MeV / kB / 1e9
        n_b = eta * 2 * ZETA3 / pi**2 * (T * MeV / (hbar * c))**3 * 1e-6 * gs[i] / 2                # per cm^3
        sv = _sv_np(T9)
        make = sv * n_b / NA
        break_up = 4.71e9 * T9**1.5 * exp(-25.815 / T9) * sv                                        # d + gamma -> n + p
        burn = _sv_dd(T9) * n_b / NA
        Yp = max(1 - Yn - 2 * Yd - 2 * locked, 0)
        a = Yn + dt * lpn * Yp
        b = 1 + dt * (make * Yp + lnp)
        A = dt * burn                                                                               # implicit step: A x^2 + B x + C = 0
        B = 1 + dt * break_up - dt * make * Yp * dt * break_up / b
        C = -(Yd + dt * make * Yp * a / b)
        Yd = -2 * C / (B + sqrt(B * B - 4 * A * C))
        Yn = (a + dt * break_up * Yd) / b
        locked += dt * burn * Yd * Yd
        hist.append((t, T, Yn, 2 * locked))
    return 2 * locked + 2 * Yd, hist


@law("helium-fraction")
def helium_from_ratio(n_over_p):
    """Mass fraction of helium-4 if every neutron ends in it: 2 (n/p) / (1 + n/p)."""
    return 2 * n_over_p / (1 + n_over_p)


@check("helium-fraction")
def helium_worked_through():
    return nucleosynthesis()[0]


@curve("helium-fraction", turn=dict(name="life of a free neutron", unit="seconds", values=(300, 600, 878.4, 1500, 3000), start=878.4,
                                    tell=lambda life: ("helium in the first gas, by weight", 100 * nucleosynthesis(tau_n=life)[0], "in 100")))
def first_minutes(life=878.4):
    """A longer life means slower change both ways: more neutrons are left when the change stops, and fewer die before they are bound."""
    hist = nucleosynthesis(tau_n=life)[1]
    pts = [(t, x, bound) for t, _, x, bound in hist if 0.1 <= t <= 1000]
    pts = pts[::max(1, len(pts) // 60)]
    return dict(x="time after the start", xunit="s", y="share of all protons and neutrons", yunit="share", logx=True,
                logy=False, names=("free neutrons", "bound in helium"), line=[(t, x) for t, x, _ in pts], second=[(t, bound) for t, _, bound in pts])


# ---------------------------------------------------------------- left over: deuterium and lithium
@law("deuterium-left")
def deuterium_over_hydrogen(eta10=6.104, n_nu=3.0, tau_n=878.4):
    """D/H by number from the scaling of a full nuclear network (Fields, Olive, Yeh, Young 2020, tables II and III)."""
    return 2.559e-5 * (eta10 / 6.129)**-1.597 * (n_nu / 3)**0.396 * (tau_n / 879.4)**0.409


@check("deuterium-left")
def deuterium_from_cmb():
    return deuterium_over_hydrogen() * 1e5


@curve("deuterium-left")
def deuterium_against_matter():
    return dict(x="nucleons for every ten billion photons", xunit="count", y="deuterium per hundred thousand hydrogen", yunit="1e-5",
                logx=False, logy=True, line=[(e, deuterium_over_hydrogen(e) * 1e5) for e in linspace(3, 9, 30)],
                points=[(6.104, 2.508)], source="PDG review of Big Bang nucleosynthesis (2025), mean of 12 quasar clouds")


@law("lithium-seven")
def lithium_over_hydrogen(eta10=6.104, n_nu=3.0, tau_n=878.4):
    """Li-7/H by number from the same network (Fields and others 2020)."""
    return 4.702e-10 * (eta10 / 6.129)**2.094 * (n_nu / 3)**-0.280 * (tau_n / 879.4)**0.434


@check("lithium-seven")
def lithium_from_cmb():
    return lithium_over_hydrogen() * 1e10


@curve("lithium-seven")
def lithium_against_matter():
    return dict(x="nucleons for every ten billion photons", xunit="count", y="lithium-7 per ten billion hydrogen", yunit="1e-10",
                logx=False, logy=True, line=[(e, lithium_over_hydrogen(e) * 1e10) for e in linspace(3, 9, 30)],
                points=[(6.104, 1.45)], source="PDG review of Big Bang nucleosynthesis (2025), old halo stars")


# ---------------------------------------------------------------- matter overtakes light
def omega_radiation_h2(T0=2.7255, n_nu=3.044):
    """Share (times h^2) of light and massless neutrinos today."""
    H100 = 100e3 / Mpc
    rho = arad * T0**4 / c**2 * (1 + n_nu * 7 / 8 * (4 / 11)**(4 / 3))
    return rho / (3 * H100**2 / (8 * pi * G))


@law("matter-radiation")
def z_equality(omega_m_h2, T0=2.7255, n_nu=3.044):
    """The stretch z at which matter and radiation weighed the same: 1 + z = Omega_m / Omega_r (massless neutrinos)."""
    return omega_m_h2 / omega_radiation_h2(T0, n_nu) - 1


@check("matter-radiation")
def equality_from_galaxies():
    """From galaxies and the helium-age photon count alone (DESI DR2 + BBN: Omega_m 0.2977, H0 68.51), less the
    neutrinos of 0.06 eV, which then still moved like light."""
    return z_equality(0.2977 * 0.6851**2 - 0.06 / 93.14)


def years_to_equality(omega_m_h2):
    """Age at which matter and radiation weighed the same: the Friedmann equation with these two alone, worked out on paper."""
    a = omega_radiation_h2() / omega_m_h2
    return 2 / (3 * 100e3 / Mpc * sqrt(omega_m_h2)) * a**1.5 * (2 - sqrt(2)) / year


@curve("matter-radiation", turn=dict(name="matter in the universe", unit="times ours", values=(0.16, 0.4, 1, 3, 10), start=1,
                                     tell=lambda much: ("light outweighs matter for the first", years_to_equality(0.1424 * much), "years")))
def who_weighs_more(much=1):
    """0.16 would be a universe of atoms alone, without dark matter."""
    orad = omega_radiation_h2()
    stretches = logspace(10, 1e6, 30)
    return dict(x="stretch of space since then (1 + z)", xunit="times", y="what it weighs, light = 1", yunit="", logx=True, logy=True,
                names=("matter", "light"), line=[(s, 0.1424 * much / orad / s) for s in stretches], second=[(s, 1.0) for s in stretches])


# ---------------------------------------------------------------- recombination
H_ION = 13.598434 * eV


def _hubble(z, h=0.6736, wm=0.1430):
    wr = omega_radiation_h2()
    return 100e3 / Mpc * sqrt(wm * (1 + z)**3 + wr * (1 + z)**4 + h * h - wm - wr)


def hydrogen_density(z, wb=0.02237, Y_He=0.245):
    """Hydrogen nuclei per m^3 at stretch z."""
    H100 = 100e3 / Mpc
    return (1 - Y_He) * wb * 3 * H100**2 / (8 * pi * G) / mp * (1 + z)**3


@law("recombination")
def saha_ionised(z, T0=2.7255, wb=0.02237):
    """Share of hydrogen still ionised at stretch z if balance held: x^2/(1-x) = (2 pi me kT/h^2)^(3/2) exp(-13.6 eV/kT) / n."""
    T = T0 * (1 + z)
    S = (2 * pi * me * kB * T / h**2)**1.5 * exp(-H_ION / (kB * T)) / hydrogen_density(z, wb)
    return 2 / (1 + sqrt(1 + 4 / S))                   # the same root, written so that it does not lose digits


@lru_cache(maxsize=None)
def peebles(z0=1600, z1=200, dz=1.0, fudge=1.0, wb=0.02237):
    """Peebles (1968): hydrogen as ground state, second level and free. Lists of z and ionised share, from z0 down to z1.
    fudge = 1 is Peebles' own; RECFAST uses 1.14 to copy a many-level calculation."""
    zs, xs = [z0], [saha_ionised(z0, wb=wb)]
    x, z = xs[0], z0
    while z > z1 + 1e-9:
        z -= dz
        s = saha_ionised(z, wb=wb)
        if s > 0.99:
            x = s
        else:
            T = 2.7255 * (1 + z)
            n = hydrogen_density(z, wb)
            t4 = T / 1e4
            al = fudge * 1e-19 * 4.309 * t4**-0.6166 / (1 + 0.6703 * t4**0.5300)      # Pequignot and others 1991
            be = al * (2 * pi * me * kB * T / h**2)**1.5 * exp(-H_ION / 4 / (kB * T))
            Hz = _hubble(z)
            K = (121.567e-9)**3 / (8 * pi * Hz)
            up = exp(-0.75 * H_ION / (kB * T))
            prev = x

            def f(y):
                n1 = (1 - y) * n
                C = (1 + K * 8.22458 * n1) / (1 + K * (8.22458 + be) * n1)
                return y - (prev - dz * C / (Hz * (1 + z)) * (al * n * y * y - be * (1 - y) * up))

            x = solve(f, 1e-9, 1.0, 45)
        zs.append(z)
        xs.append(x)
    return zs, xs


@check("recombination")
def last_scattering():
    """The stretch from which on light met one electron on average until today (optical depth 1, reionisation left out).
    This is how the Planck papers define z*."""
    zs, xs = peebles()
    z = np.array(zs[::-1], float)
    x = np.array(xs[::-1])
    H = np.array([_hubble(v) for v in z])
    dtau = x * np.array([hydrogen_density(v) for v in z]) * sigmaT * c / ((1 + z) * H)
    tau = np.concatenate([[0], np.cumsum((dtau[1:] + dtau[:-1]) / 2 * np.diff(z))])
    return float(np.interp(1.0, tau, z))


def atoms_for_each_electron(much):
    """Hydrogen atoms for each electron still free at z = 200, six million years after the start; later few more of them meet."""
    x = peebles(wb=0.02237 * much)[1][-1]
    return (1 - x) / x


@curve("recombination", turn=dict(name="ordinary matter", unit="times ours", values=(0.1, 0.3, 1, 3, 6), start=1,
                                  tell=lambda much: ("hydrogen atoms for each electron still free after six million years",
                                                     atoms_for_each_electron(much), "")))
def fog_clears(much=1):
    """The line is Peebles', the second one Saha's, drawn as far down as the first goes. At 6 times nearly all the matter there is would be atoms."""
    zs, xs = peebles(wb=0.02237 * much)
    balance = [(z, saha_ionised(z, wb=0.02237 * much)) for z in zs[::25]]
    return dict(x="stretch of space since then (z)", xunit="times", y="share of hydrogen still ionised", yunit="share",
                names=("as it went", "had balance held"), second=[(z, x) for z, x in balance if x >= xs[-1]],
                logx=False, logy=True, line=[(z, x) for z, x in zip(zs[::25], xs[::25])])


# ---------------------------------------------------------------- the sound horizon
def sound_horizon(z, h=0.6736, wm=0.1430, wb=0.02237, T0=2.7255):
    """Comoving distance (Mpc) that sound had run in the hot gas by stretch z."""
    wg = arad * T0**4 / c**2 / (3 * (100e3 / Mpc)**2 / (8 * pi * G))

    def f(a):
        load = 3 * wb / (4 * wg) * a
        return c / sqrt(3 * (1 + load)) / (a * a * _hubble(1 / a - 1, h, wm))

    return integrate(f, 1e-9, 1 / (1 + z), 2000) / Mpc


def _distance(z, h=0.6736, wm=0.1430):
    """Comoving distance to stretch z, Mpc."""
    return integrate(lambda u: c * exp(u) / _hubble(exp(u) - 1, h, wm), 0, log(1 + z), 2000) / Mpc


@law("sound-horizon")
def bump_angle(z, h=0.6736, wm=0.1430, wb=0.02237, z_drag=1059.94):
    """D_M(z) / r_d: how many ripple lengths away stretch z is. z_drag: when the gas let go of the light (Planck 2018)."""
    return _distance(z, h, wm) / sound_horizon(z_drag, h, wm, wb)


@check("sound-horizon")
def galaxies_at_0934():
    return bump_angle(0.934)


def _age(z):
    """Thousand years after the start at stretch z: dt = d(ln a) / H."""
    return integrate(lambda lna: 1 / _hubble(exp(-lna) - 1), -log(1e9), -log(1 + z), 400) / year / 1000


LET_GO = _age(1059.94)


@lru_cache(maxsize=None)
def _stretch_at(age):
    return 1059.94 if age == LET_GO else exp(solve(lambda s: _age(exp(s)) - age, log(300), log(5000)))


@curve("sound-horizon", turn=dict(name="age at which the gas let go of the light", unit="thousand years", values=(100, 200, LET_GO, 700, 1200), start=LET_GO,
                                  tell=lambda age: ("galaxies sit a bit more often this far apart",
                                                    sound_horizon(_stretch_at(age)) * Mpc / ly / 1e6, "million light-years")))
def ripple_against_distance(age=LET_GO):
    rd = sound_horizon(_stretch_at(age))
    return dict(x="stretch of space since then (z)", xunit="times", y="distance in ripple lengths (D_M / r_d)", yunit="times",
                logx=False, logy=False, line=[(z, _distance(z) / rd) for z in linspace(0.1, 2.5, 25)],
                points=[(0.51, 13.588), (0.706, 17.351), (0.934, 21.576), (1.321, 27.601), (1.484, 30.512), (2.33, 38.988)],
                source="DESI DR2, table 4 (arXiv:2503.14738)")
