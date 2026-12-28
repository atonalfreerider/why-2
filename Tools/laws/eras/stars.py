"""Stars live and die. SI units inside; conversions are written out where a number leaves a function."""
from core import *

MH = 1.6735575e-27                 # hydrogen atom, kg
MALPHA = 4.001506 * u              # helium nucleus, kg
MAS = pi / 180 / 3600 / 1000       # one thousandth of a second of arc, radians
UAS = MAS / 1000


# ---- how heavy a cold cloud must be --------------------------------------------------------------------------------------

@law("cloud-collapse")
def bonnor_ebert_mass(T, P_over_k, mu=2.33):
    """Largest mass (kg) a ball of gas at T (K) can hold up when pressed from outside by P/k (K per m^3)."""
    c2 = kB * T / (mu * MH)
    return 1.18 * c2**2 / (G**1.5 * sqrt(P_over_k * kB))


@check("cloud-collapse")
def pipe_cores():
    return bonnor_ebert_mass(10, 1e5 * 1e6) / Msun          # 10 K; P/k = 1e5 per cm^3 from the cloud's own weight


@curve("cloud-collapse", turn=dict(name="warmth of the cloud", unit="kelvin", values=(7, 10, 15, 20, 30, 50), start=10,
                                   tell=lambda T: ("at the Pipe Nebula's pressure a clump falls in once heavier than",
                                                   bonnor_ebert_mass(T, 1e5 * 1e6) / Msun, "Suns")))
def mass_by_pressure(T=10):
    return dict(x="pressure on the cloud, P/k", xunit="K per cm^3", y="heaviest clump that holds itself up", yunit="solar masses",
                logx=True, logy=True, line=[(P, bonnor_ebert_mass(T, P * 1e6) / Msun) for P in logspace(1e3, 1e7, 30)],
                points=[(1e5, 2.0)], source="Lada et al. 2008, cores of the Pipe Nebula, arXiv:0709.1164")


# ---- the inside of a star -------------------------------------------------------------------------------------------------

def lane_emden(n=3.0):
    """Hydrostatic balance with pressure going as density^(1+1/n): returns [(xi, theta, theta')] out to the surface."""
    def rate(x, y):
        th, dth = y
        return [dth, -max(th, 0.0)**n - 2 * dth / x]
    x0 = 1e-4
    path = march(rate, [1 - x0**2 / 6, -x0 / 3], x0, 7.0, 2000)
    out = []
    for x, (th, dth) in path:
        out.append((x, th, dth))
        if th <= 0:
            break
    return out


@law("hydrostatic-balance")
def central_warmth(M, R, mu=0.61, n=3.0):
    """Warmth (K) in the middle of a gas star of mass M and radius R whose inside follows the polytrope n.

    dP/dr = -G M(r) rho / r^2 solved; mu is the mean mass of a particle in hydrogen masses (0.61 for the Sun's surface mix).
    """
    xi1, _, dth1 = lane_emden(n)[-1]
    rho_mean = M / (4 * pi / 3 * R**3)
    rho_c = rho_mean * xi1 / (3 * -dth1)
    P_c = G * M**2 / R**4 / (4 * pi * (n + 1) * dth1**2)
    return P_c * mu * u / (rho_c * kB)


@check("hydrostatic-balance")
def sun_middle():
    return central_warmth(Msun, Rsun) / 1e6


@curve("hydrostatic-balance", turn=dict(name="width of the star, at the Sun's weight", unit="times the Sun's", values=(0.6, 0.8, 1, 1.5, 2, 3), start=1,
                                        tell=lambda wide: ("warmth in its middle (the Sun has 15.7)",
                                                           central_warmth(Msun, wide * Rsun) / 1e6, "million kelvin")))
def sun_inside(wide=1):
    path = lane_emden(3.0)
    xi1 = path[-1][0]
    Tc = central_warmth(Msun, wide * Rsun) / 1e6
    return dict(x="way from the middle (0) to the surface (1)", xunit="", y="warmth (simple model)", yunit="million K",
                line=[(x / xi1, Tc * max(th, 0.0)) for x, th, _ in path[::20]])


# ---- glow -----------------------------------------------------------------------------------------------------------------

def luminosity(R, T):
    return 4 * pi * R**2 * sigmaSB * T**4


@law("stefan-boltzmann")
def angular_width(flux, T):
    """Width on the sky (radians) of a glowing ball that sends flux (W/m^2) here and has surface warmth T (K).

    From L = 4 pi R^2 sigma T^4: the flux here is sigma T^4 times (R/d)^2.
    """
    return 2 * sqrt(flux / (sigmaSB * T**4))


@check("stefan-boltzmann")
def betelgeuse():
    return angular_width(111.67e-13 * 1e4, 3650) / MAS        # flux W/cm^2 to W/m^2 (Perrin 2004); T from spectra (Levesque 2005)


@curve("stefan-boltzmann", turn=dict(name="width of the star", unit="times the Sun's", values=(0.1, 1, 10, 100, 1000), start=1,
                                     tell=lambda wide: ("as warm as the Sun it gives out", luminosity(wide * Rsun, Tsun) / Lsun, "times the Sun's light")))
def sun_glow(wide=1):
    """The smallest red dwarfs are 0.1 of the Sun wide, red giants 10 to 100, the great ones such as Betelgeuse near 1,000."""
    return dict(x="surface warmth of the star", xunit="K", y="light given out", yunit="Suns", logx=True,
                logy=True, line=[(T, luminosity(wide * Rsun, T) / Lsun) for T in logspace(2000, 40000, 30)], points=[(5772, 1.0)],
                source="IAU 2015 nominal values of the Sun")


# ---- burning hydrogen -----------------------------------------------------------------------------------------------------

Q_HHE = 26.73 * MeV          # set free when four hydrogen atoms become one helium atom
Q_NU = 0.59 * MeV            # of which the two neutrinos carry off about this much


@law("fusion-energy")
def energy_from_mass(dm):
    """Joules for dm kg of mass that is gone."""
    return dm * c**2


def life_on_hydrogen(M, L, share=0.1, kept=0.007):
    """Seconds a star can shine by turning a share of its mass into helium; 0.7 of 100 of that mass becomes light."""
    return energy_from_mass(kept * share * M) / L


def neutrino_flux(sunlight):
    """Solar neutrinos per m^2 per second, from the sunlight (W/m^2): two for each helium made."""
    return 2 * sunlight / (Q_HHE - Q_NU)


@check("fusion-energy")
def neutrinos_from_sunlight():
    return neutrino_flux(1360.8) / 1e4 / 1e10                # per cm^2 per second, in units of 1e10


@curve("fusion-energy", turn=dict(name="mass that becomes light when it burns", unit="in 1,000", values=(1, 3, 5, 7, 9), start=7,
                                  tell=lambda kept: ("on a tenth of its mass the Sun can shine for",
                                                     life_on_hydrogen(Msun, Lsun, 0.1, kept / 1000) / Gyr, "billion years")))
def sun_lifetime(kept=7):
    """1 is about what splitting uranium gives, 7 hydrogen into helium, 9 hydrogen all the way to iron."""
    return dict(x="share of the Sun's mass that gets burnt", xunit="per cent", y="how long the Sun can shine",
                yunit="billion years",
                line=[(f, life_on_hydrogen(Msun, Lsun, f / 100, kept / 1000) / Gyr) for f in linspace(1, 70, 30)])


# ---- tunnelling -----------------------------------------------------------------------------------------------------------

@law("gamow-tunnel")
def alpha_half_life(Q_MeV, Z, A, r0=1.2):
    """Half-life (s) of a nucleus (Z protons, A in all) that throws out a helium nucleus with energy Q_MeV.

    Gamow's barrier; the helium nucleus is taken as ready formed and knocking at the wall v/2R times a second.
    r0 (fm) is the usual nuclear radius 1.2 A^(1/3) fm, not adjusted to any half-life here.
    """
    Ad = A - 4
    R = r0 * (Ad**(1 / 3) + 4**(1 / 3)) * fm
    m = MALPHA * Ad * u / (MALPHA + Ad * u)
    E = Q_MeV * MeV
    b = 2 * (Z - 2) * qe**2 / (4 * pi * eps0) / E          # where the push equals the energy
    x = R / b
    gamow = 2 * sqrt(2 * m * E) / hbar * b * (acos(sqrt(x)) - sqrt(x * (1 - x)))
    knocks = sqrt(2 * E / m) / (2 * R)
    return log(2) / (knocks * exp(-gamow))


@check("gamow-tunnel")
def oganesson():
    return alpha_half_life(11.65 * 294 / 290, 118, 294) * 1e3         # ms; Q from the measured helium energy 11.65 MeV


def usual_weight(Z):
    """Protons and neutrons in a heavy nucleus with Z protons, by uranium's share of them."""
    return round(238 * Z / 92)


@curve("gamow-tunnel", turn=dict(name="protons in the nucleus", unit="", values=(88, 92, 96, 100), start=92,
                                 tell=lambda Z: ("half-life, roughly, where 5 million electronvolts are set free",
                                                 alpha_half_life(5, Z, usual_weight(Z)) / year, "years")))
def by_energy(Z=92):
    """Radium, uranium, curium, fermium: the more protons, the higher the wall. Not polonium (84): a closed shell in its nucleus makes it live
    some 40 times longer than this law says."""
    return dict(x="energy set free", xunit="MeV", y="half-life of the nucleus", yunit="seconds", logy=True,
                line=[(Q, alpha_half_life(Q, Z, usual_weight(Z))) for Q in linspace(4, 9.5, 30)])


# ---- mass and light -------------------------------------------------------------------------------------------------------

@law("mass-luminosity")
def light_of_mass(M_sun, k=3.5):
    """Light in Suns of a hydrogen-burning star of M_sun solar masses."""
    return M_sun**k


def life_of_star(M_sun, k=3.5):
    """Years a star burns hydrogen: fuel goes as M, spending as M^3.5; 10 billion years for the Sun."""
    return 1e10 * M_sun / light_of_mass(M_sun, k)


@check("mass-luminosity")
def sirius():
    return light_of_mass(2.063)


@curve("mass-luminosity", turn=dict(name="the power: how steeply light grows with mass", unit="", values=(3, 3.5, 4, 4.5, 5), start=3.5,
                                    tell=lambda k: ("a star of two Suns burns for", life_of_star(2, k), "years")))
def lights(k=3.5):
    return dict(x="mass of the star", xunit="Suns", y="light", yunit="Suns", logx=True, logy=True,
                line=[(m, light_of_mass(m, k)) for m in logspace(0.4, 20, 30)], points=[(1.0, 1.0), (2.063, 24.74)],
                source="the Sun; Sirius A from Bond et al. 2017, arXiv:1703.10625")


# ---- how many stars of each mass ------------------------------------------------------------------------------------------

@law("star-numbers")
def stars_per_mass(M_sun, alpha_imf=2.35):
    """Number of newborn stars per unit of mass at M_sun, up to a constant (Salpeter 1955, fitted near the Sun, 0.4-10 Suns)."""
    return M_sun**-alpha_imf


@check("star-numbers")
def thirty_doradus():
    m1, m2 = 15, 200                                       # the range counted in 30 Doradus
    return -log(stars_per_mass(m2) / stars_per_mass(m1)) / log(m2 / m1)


def heavy_ones(alpha_imf, light=0.5, heavy=8, most=100):
    """Of 1,000 stars born between `light` and `most` Suns, those heavier than `heavy`, whose cores fall in at the end."""
    def born(a, b):
        return (stars_per_mass(a, alpha_imf) * a - stars_per_mass(b, alpha_imf) * b) / (alpha_imf - 1)
    return 1000 * born(heavy, most) / born(light, most)


@curve("star-numbers", turn=dict(name="the power: how steeply numbers fall with mass", unit="", values=(1.7, 1.9, 2.1, 2.35, 2.6, 3), start=2.35,
                                 tell=lambda k: ("supernovae from every 1,000 stars born above half a Sun", round(heavy_ones(k)), "")))
def births(k=2.35):
    return dict(x="mass of a newborn star", xunit="Suns", y="how many, compared with one Sun's mass", yunit="", logx=True,
                logy=True, line=[(m, stars_per_mass(m, k)) for m in logspace(0.4, 100, 30)])


# ---- the brightest a thing can be -----------------------------------------------------------------------------------------

@law("eddington-limit")
def eddington_luminosity(M, X=0.7):
    """Watts at which light pushes electrons out as hard as gravity pulls; X is the share of hydrogen in the gas."""
    kappa = sigmaT / mp * (1 + X) / 2
    return 4 * pi * G * M * c / kappa


@check("eddington-limit")
def bursts():
    return eddington_luminosity(1.4 * Msun, X=0) / 1e31          # a neutron star of 1.4 Suns, gas without hydrogen


@curve("eddington-limit")
def limit_by_mass():
    return dict(x="mass", xunit="Suns", y="greatest steady light (no hydrogen)", yunit="watts", logx=True, logy=True,
                line=[(m, eddington_luminosity(m * Msun, 0)) for m in logspace(0.5, 1e9, 30)], points=[(1.4, 3.79e31)],
                source="Kuulkers et al. 2003, X-ray bursts in globular clusters, arXiv:astro-ph/0212028")


# ---- white dwarfs ----------------------------------------------------------------------------------------------------------

def white_dwarf(x_c, mu_e=2.0):
    """Mass (kg) and radius (m) of a cold star held up by its electrons, with central Fermi momentum x_c (in m_e c)."""
    A = pi * me**4 * c**5 / (3 * h**3)                      # pressure = A f(x), dP/dx = 8 A x^4 / sqrt(1 + x^2)
    B = 8 * pi * me**3 * c**3 * mu_e * u / (3 * h**3)       # density = B x^3
    dr = sqrt(2 * A / (pi * G)) / B / 250

    def rhs(r, x, m):
        x = max(x, 1e-4)
        return -G * m * B * x**3 / r**2 / (8 * A * x**4 / sqrt(1 + x * x)), 4 * pi * r * r * B * x**3

    r, x = 1.0, x_c
    m = 4 * pi / 3 * B * x_c**3
    while x > 0.01 and r < 3e8:
        k1 = rhs(r, x, m)
        k2 = rhs(r + dr / 2, x + dr / 2 * k1[0], m + dr / 2 * k1[1])
        k3 = rhs(r + dr / 2, x + dr / 2 * k2[0], m + dr / 2 * k2[1])
        k4 = rhs(r + dr, x + dr * k3[0], m + dr * k3[1])
        x += dr / 6 * (k1[0] + 2 * k2[0] + 2 * k3[0] + k4[0])
        m += dr / 6 * (k1[1] + 2 * k2[1] + 2 * k3[1] + k4[1])
        r += dr
    return m, r


@law("chandrasekhar")
def white_dwarf_radius(M, mu_e=2.0):
    """Radius (m) of a cold white dwarf of mass M (kg), below the limit of about 1.46 Suns."""
    x = solve(lambda x: white_dwarf(x, mu_e)[0] - M, 0.3, 30, 30)
    return white_dwarf(x, mu_e)[1]


@check("chandrasekhar")
def sirius_b():
    return white_dwarf_radius(1.018 * Msun) / Rsun


def heaviest_white_dwarf(mu_e=2.0):
    """Chandrasekhar's limit in kg: 5.83 / mu^2 Suns. 2.01824 is a number of the sum itself (the polytrope 3)."""
    return 2.01824 * sqrt(3 * pi) / 2 * (hbar * c / G)**1.5 / (mu_e * u)**2


@curve("chandrasekhar", turn=dict(name="protons and neutrons for each electron", unit="", values=(1.2, 1.5, 1.8, 2, 2.15), start=2,
                                  tell=lambda mu: ("the heaviest that can hold itself up", heaviest_white_dwarf(mu) / Msun, "Suns")))
def smaller_when_heavier(mu=2):
    """Pure hydrogen has 1, helium, carbon and oxygen 2, iron 2.15; the numbers below 2 stand for mixtures with hydrogen."""
    line = []
    for x in logspace(0.4, 40, 30):
        m, r = white_dwarf(x, mu)
        line.append((m / Msun, r / Rsun))
    return dict(x="mass of the white dwarf", xunit="Suns", y="radius", yunit="Sun radii", line=line, points=[(1.018, 0.008098)],
                source="Bond et al. 2017, Sirius B, arXiv:1703.10625")


# ---- the fall of a core ----------------------------------------------------------------------------------------------------

@law("core-collapse")
def energy_of_collapse(M, R):
    """Joules set free when a core shrinks to a ball of mass M and radius R: 3 G M^2 / (5 R), nearly all as neutrinos."""
    return 3 * G * M**2 / (5 * R)


@check("core-collapse")
def supernova_1987a():
    return energy_of_collapse(1.4 * Msun, 12e3) / 1e46


@curve("core-collapse", turn=dict(name="radius of the new neutron star", unit="km", values=(8, 10, 12, 14, 16), start=12,
                                  tell=lambda km: ("a core of 1.4 Suns gives off what the Sun gives in",
                                                   energy_of_collapse(1.4 * Msun, km * 1e3) / Lsun / year, "years")))
def energy_by_mass(km=12):
    return dict(x="mass of the neutron star left behind", xunit="Suns", y="energy set free", yunit="joules",
                line=[(m, energy_of_collapse(m * Msun, km * 1e3)) for m in linspace(1.1, 2.0, 20)])


# ---- the heaviest neutron star ---------------------------------------------------------------------------------------------

def free_neutrons(x):
    """Pressure and energy per volume (both Pa) of a cold gas of neutrons that do not touch, Fermi momentum x (in m_n c)."""
    K = mn**4 * c**5 / (24 * pi**2 * hbar**3)
    s = sqrt(1 + x * x)
    P = K * (x * (2 * x * x - 3) * s + 3 * log(x + s))
    e = 3 * K * (x * (2 * x * x + 1) * s - log(x + s))
    dP = K * 8 * x**4 / s
    return P, e, dP


@law("neutron-star-limit")
def tov_star(x_c, matter=free_neutrons, dr=50.0):
    """Mass (kg) and radius (m) of a star in Einstein's balance (Tolman, Oppenheimer and Volkoff) with the given matter."""
    def rhs(r, x, m):
        x = max(x, 1e-3)
        P, e, dP = matter(x)
        dPdr = -G * (e + P) / c**2 * (m + 4 * pi * r**3 * P / c**2) / (r * (r - 2 * G * m / c**2))
        return dPdr / dP, 4 * pi * r * r * e / c**2

    r, x = 1.0, x_c
    m = 4 * pi / 3 * matter(x_c)[1] / c**2
    while x > 0.02 and r < 1e5:
        k1 = rhs(r, x, m)
        k2 = rhs(r + dr / 2, x + dr / 2 * k1[0], m + dr / 2 * k1[1])
        k3 = rhs(r + dr / 2, x + dr / 2 * k2[0], m + dr / 2 * k2[1])
        k4 = rhs(r + dr, x + dr * k3[0], m + dr * k3[1])
        x += dr / 6 * (k1[0] + 2 * k2[0] + 2 * k3[0] + k4[0])
        m += dr / 6 * (k1[1] + 2 * k2[1] + 2 * k3[1] + k4[1])
        r += dr
    return m, r


@check("neutron-star-limit")
def heaviest_free_neutron_star():
    return max(tov_star(x)[0] for x in linspace(0.7, 1.0, 13)) / Msun


@curve("neutron-star-limit")
def mass_by_squeeze():
    line = []
    for x in logspace(0.25, 3, 30):
        P, e, _ = free_neutrons(x)
        line.append((e / c**2, tov_star(x)[0] / Msun))
    return dict(x="density in the middle", xunit="kg per m^3", y="mass of the star (neutrons that do not touch)", yunit="Suns",
                logx=True, line=line)


# ---- black holes -----------------------------------------------------------------------------------------------------------

@law("schwarzschild")
def horizon_radius(M):
    """Radius (m) from inside which not even light gets out, for a black hole that does not spin."""
    return 2 * G * M / c**2


def shadow_width(M, D):
    """Width on the sky (radians) of the dark disc: diameter sqrt(27) times the horizon radius, at distance D."""
    return sqrt(27) * horizon_radius(M) / D


@check("schwarzschild")
def sgr_a():
    return shadow_width(4.297e6 * Msun, 8277 * pc) / UAS


@curve("schwarzschild")
def radius_by_mass():
    return dict(x="mass", xunit="Suns", y="radius of the horizon", yunit="km", logx=True, logy=True,
                line=[(m, horizon_radius(m * Msun) / 1e3) for m in logspace(3, 1e10, 30)])


# ---- the carbon level -------------------------------------------------------------------------------------------------------

GAMMA_HOYLE = 3.7e-3 * eV          # how fast the level sends out light or a pair; measured later, enters only in a logarithm


@law("hoyle-state")
def resonance_needed(T, rho, years, gamma=GAMMA_HOYLE, Y=1.0):
    """How far (J) above three helium nuclei the carbon level must lie, for a star's helium (share Y, rho kg/m^3, T K)
    to turn into carbon in the given number of years through that level."""
    n = Y * rho / MALPHA
    lam3 = (2 * pi * hbar**2 / (MALPHA * kB * T))**3
    rate_without_boltzmann = 3 * 3**1.5 * n * n * lam3 * gamma / hbar      # 1/s per helium nucleus
    return kB * T * log(rate_without_boltzmann * years * year)


@check("hoyle-state")
def red_giant():
    return resonance_needed(1.2e8, 1e7, 1e8) / MeV          # 120 million K, 10,000 g/cm^3, 100 million years


def years_to_carbon(T, rho, level):
    """The same sum the other way round: the years helium needs when the level lies `level` J above three helium nuclei."""
    return exp((level - resonance_needed(T, rho, 1)) / (kB * T))


@curve("hoyle-state", turn=dict(name="helium in each cubic centimetre", unit="kg", values=(1, 3, 10, 30, 100), start=10,
                                tell=lambda kg: ("at 120 million kelvin it becomes carbon in about", years_to_carbon(1.2e8, kg * 1e6, 0.379 * MeV), "years")))
def by_warmth(kg=10):
    return dict(x="warmth of the helium core", xunit="million K", y="level needed above three helium nuclei", yunit="MeV",
                line=[(T, resonance_needed(T * 1e6, kg * 1e6, 1e8) / MeV) for T in linspace(90, 160, 30)],
                points=[(120, 0.379)], source="level 7.654 MeV from the NNDC tables, less 7.275 MeV for three helium nuclei")
