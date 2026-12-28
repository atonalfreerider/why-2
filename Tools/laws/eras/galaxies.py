"""Galaxies gather. SI units inside; conversions are written out where a number leaves a function."""
from core import *
from functools import lru_cache

H0_P, OM, OB_H2 = 67.36, 0.3153, 0.02237    # Planck 2018: Hubble rate (km/s/Mpc), share of matter, share of atoms times h^2
NS, SIG8, TCMB = 0.9649, 0.8111, 2.7255     # Planck 2018: tilt and size of the first ripples; warmth of the oldest light
H100 = H0_P / 100
OB = OB_H2 / H100**2


def rho_crit(H0=H0_P):
    """The density that makes space flat today, kg/m^3; H0 in km/s/Mpc."""
    return 3 * (H0 * 1e3 / Mpc)**2 / (8 * pi * G)


def E2(z, Om=OM):
    return Om * (1 + z)**3 + 1 - Om


# ---- Jeans --------------------------------------------------------------------------------------------------------------

@law("jeans-mass")
def jeans_length(T, rho, mu=0.6):
    """1/k_J = c_s / sqrt(4 pi G rho), m: gas of warmth T (K) is smoothed below this where all matter has density rho."""
    cs = sqrt(5 / 3 * kB * T / (mu * mp))
    return cs / sqrt(4 * pi * G * rho)


def jeans_mass(T, rho, mu=0.6):
    """The mass in a ball half a Jeans wavelength in radius, kg."""
    lam = 2 * pi * jeans_length(T, rho, mu)
    return 4 * pi / 3 * rho * (lam / 2)**3


@check("jeans-mass")
def smoothing_at_z24():
    z, T = 2.4, 1.0e4                       # T of the thin gas between galaxies, about 10,000 K (Rorai et al. 2017)
    rho = OM * rho_crit() * (1 + z)**3
    return jeans_length(T, rho) * (1 + z) / kpc


def smallest_cloud(z, warmth=1):
    """Solar masses of the smallest cloud that falls in at stretch z, in even gas; warmth: against that of gas nothing has heated."""
    T = TCMB * (1 + z) if z > 150 else TCMB * 151 * ((1 + z) / 151)**2         # gas follows the light until z~150
    mu = 1.22                                                                 # neutral gas
    rho = OM * rho_crit() * (1 + z)**3
    return jeans_mass(T * warmth, rho, mu) / Msun


@curve("jeans-mass", turn=dict(name="warmth of the gas", unit="times the usual", values=(0.5, 1, 2, 5, 10), start=1,
                               tell=lambda warmth: ("smallest cloud to fall in, 180 million years after the start", smallest_cloud(20, warmth), "Suns")))
def mass_through_time(warmth=1):
    line = [(1 + z, smallest_cloud(z, warmth)) for z in logspace(10, 3000, 50)]
    return dict(x="1 + redshift (earlier is to the right)", xunit="", y="smallest cloud that falls in", yunit="solar masses",
                logx=True, logy=True, line=line)


# ---- free fall ----------------------------------------------------------------------------------------------------------

@law("free-fall")
def free_fall_time(rho):
    """Seconds for a ball of density rho (kg/m^3) at rest, with nothing holding it up, to fall together."""
    return sqrt(3 * pi / (32 * G * rho))


def h2_density(n_cm3):
    """Mass density (kg/m^3) of a cloud with n_cm3 hydrogen molecules per cm^3, helium included."""
    return n_cm3 * 1e6 * 2.8 * 1.6735575e-27


@check("free-fall")
def aquila_core():
    return free_fall_time(h2_density(4e4)) / Myr


@curve("free-fall")
def fall_times():
    return dict(x="hydrogen molecules in the clump", xunit="per cm^3", y="time", yunit="million years", logx=True, logy=True,
                line=[(n, free_fall_time(h2_density(n)) / Myr) for n in logspace(1e2, 1e7, 40)],
                points=[(1e4, 1.4), (4e4, 0.75), (1e6, 0.035)],
                source="Konyves et al. 2015, Herschel census of cores in Aquila (how long cores live), arXiv:1507.05926")


# ---- how many dark clumps of each size ----------------------------------------------------------------------------------

def transfer(k):
    """Eisenstein and Hu 1998, the fit without wiggles; k in 1/Mpc."""
    om, ob, fb = OM * H100**2, OB_H2, OB / OM
    s = 44.5 * log(9.83 / om) / sqrt(1 + 10 * ob**0.75)
    ag = 1 - 0.328 * log(431 * om) * fb + 0.38 * log(22.3 * om) * fb**2
    geff = OM * H100 * (ag + (1 - ag) / (1 + (0.43 * k * s)**4))
    q = k / H100 * (TCMB / 2.7)**2 / geff
    L0 = log(2 * exp(1) + 1.8 * q)
    return L0 / (L0 + (14.2 + 731 / (1 + 62.5 * q)) * q * q)


def _var(R_Mpc, n=1200):
    def f(lk):
        k = exp(lk)
        x = k * R_Mpc
        W = 3 * (sin(x) - x * cos(x)) / x**3 if x > 1e-3 else 1.0
        return k**(3 + NS) * transfer(k)**2 * W * W
    return integrate(f, log(1e-5), log(60 / R_Mpc), n)


@lru_cache(maxsize=None)
def sigma_of_mass(M_sun):
    """How uneven the early matter was on the scale that holds the mass M (solar masses), carried to today."""
    rho = OM * rho_crit() / (Msun / Mpc**3)
    R = (3 * M_sun / (4 * pi * rho))**(1 / 3)
    return SIG8 * sqrt(_var(R) / _var(8 / H100, 3000))


@law("halo-numbers")
def share_above(sigma, delta_c=1.686, a=0.707, p=0.3, A=0.3222):
    """Share of all matter in clumps at least as heavy as the mass with unevenness sigma (Sheth and Tormen 1999).

    a, p and A were fitted by Sheth and Tormen to computer runs of gravity, not to any counted cluster.
    a = 1, p = 0, A = 0.5 gives the older rule of Press and Schechter.
    """
    def f(ln_nu):
        x = a * exp(ln_nu)**2
        return A * sqrt(2 * x / pi) * (1 + x**-p) * exp(-x / 2)
    lo = log(delta_c / sigma)
    return integrate(f, lo, max(log(12), lo + 0.5), 400)


def nfw_virial_over_200(c=4.0):
    """A clump's whole (virial) mass over the mass inside the radius of 200 times the critical density, for a usual profile."""
    x = OM - 1
    dvir = 18 * pi**2 + 82 * x - 39 * x * x                 # Bryan and Norman 1998, today
    m = lambda y: log(1 + y) - y / (1 + y)
    y = solve(lambda y: 200 * (m(y) / m(c)) * (c / y)**3 - dvir, 0.5 * c, 5 * c)
    return m(y) / m(c)


def share_inside_r200(M200_sun, lumps=1):
    """Share of all matter that lies inside r200 of clumps with M200 above the given mass; lumps: how uneven the first light was, against ours."""
    ratio = nfw_virial_over_200()
    return share_above(sigma_of_mass(M200_sun * ratio) * lumps) / ratio


@check("halo-numbers")
def matter_in_clusters():
    return 100 * share_inside_r200(1e14)


@curve("halo-numbers", turn=dict(name="lumpiness of the first light", unit="times ours", values=(0.6, 0.8, 1, 1.2, 1.5), start=1,
                                 tell=lambda lumps: ("of all matter, big clusters of galaxies hold", 100 * share_inside_r200(1e14, lumps), "in 100")))
def shares(lumps=1):
    return dict(x="clump heavier than", xunit="solar masses", y="share of all matter inside such clumps", yunit="per cent",
                logx=True, logy=True, line=[(M, 100 * share_inside_r200(M, lumps)) for M in logspace(1e11, 2e15, 24)],
                points=[(1e13, 14.0), (1e14, 4.4)],
                source="Boehringer, Chon and Fukugita 2017, REFLEX II galaxy clusters, arXiv:1708.02449")


# ---- virial theorem -----------------------------------------------------------------------------------------------------

@law("virial")
def virial_mass(sigma_los, H0=70.0):
    """M200 (kg) of a settled cluster whose galaxies spread in speed by sigma_los (m/s) along our line of sight.

    2K + U = 0 for a ball whose pull gives the same speed at every radius: V^2 = 2 sigma^2, and M200 = V^3 / (10 G H).
    """
    V = sqrt(2) * sigma_los
    return V**3 / (10 * G * H0 * 1e3 / Mpc)


@check("virial")
def coma():
    return virial_mass(947e3) / Msun / 1e14


@curve("virial")
def mass_by_speed():
    return dict(x="spread of the galaxies' speeds", xunit="km/s", y="mass of the cluster", yunit="solar masses", logx=True,
                logy=True, line=[(s, virial_mass(s * 1e3) / Msun) for s in logspace(150, 1500, 30)],
                points=[(947, 8.2e14)], source="speeds: Sohn et al. 2017; mass by weak lensing: HyeongHan et al. 2026")


# ---- gas cooling --------------------------------------------------------------------------------------------------------

def cooling_rate(T, Z=0.1):
    """Lambda, W m^3: Dekel and Birnboim 2006's fit to Sutherland and Dopita 1993; Z in units of the Sun's metal share."""
    T6 = T / 1e6
    return (0.12 * (Z / 0.03)**0.7 / T6 + 0.02 * sqrt(T6)) * 1e-22 * 1e-13     # erg cm^3/s times 1e-13 gives W m^3


@law("gas-cooling")
def cool_over_fall(M, z=2.0, Z=0.1):
    """Cooling time over free-fall time for the gas of a clump of mass M (kg) at redshift z. Below 1 it can cool."""
    rho = 200 * rho_crit() * E2(z)
    R = (3 * M / (4 * pi * rho))**(1 / 3)
    mu = 0.59
    T = mu * mp * G * M / R / (2 * kB)
    gas = OB / OM * rho
    n_all, n_H, n_e = gas / (mu * mp), 0.76 * gas / mp, 0.88 * gas / mp
    t_cool = 1.5 * n_all * kB * T / (n_e * n_H * cooling_rate(T, Z))
    return t_cool / free_fall_time(rho)


def largest_cooling_mass(z=2.0, Z=0.1):
    return Msun * 10**solve(lambda lm: cool_over_fall(10**lm * Msun, z, Z) - 1, 9, 15, 60)


@check("gas-cooling")
def best_halo():
    return largest_cooling_mass() / Msun / 1e12


@curve("gas-cooling", turn=dict(name="heavy elements in the gas", unit="times the Sun's share", values=(0.03, 0.1, 0.3, 1), start=0.1,
                                tell=lambda Z: ("heaviest clump whose gas can still cool", largest_cooling_mass(Z=Z) / Msun, "Suns")))
def cool_or_not(Z=0.1):
    clumps = logspace(1e10, 1e15, 40)
    return dict(x="mass of the dark clump", xunit="solar masses", y="time the gas takes, falling in = 1", yunit="", logx=True, logy=True,
                names=("to cool", "to fall in"), line=[(m, cool_over_fall(m * Msun, Z=Z)) for m in clumps], second=[(m, 1.0) for m in clumps])


# ---- how fast a galaxy turns --------------------------------------------------------------------------------------------

@law("rotation-curve")
def flat_speed(M_baryon, A=47.0):
    """Outer circling speed (m/s) of a galaxy with M_baryon kg of stars and gas: M = A v^4 (v in km/s, M in Suns).

    A = 47 was fitted by McGaugh 2012 to galaxies rich in gas. The great galaxy in Andromeda is not one of them.
    """
    return (M_baryon / Msun / A)**0.25 * 1e3


def newton_speed(M_inside, r):
    """What Newton gives from the mass inside radius r alone, m/s."""
    return sqrt(G * M_inside / r)


ANDROMEDA = (1.25e11 + 1.36 * 4.23e9) * Msun     # stars (Tamm et al. 2012, middle of 1.0-1.5e11) plus gas with helium (Chemin 2009)


@check("rotation-curve")
def andromeda():
    return flat_speed(ANDROMEDA) / 1e3


def seen_inside(r_kpc, h=5.0):
    """Andromeda's stars and gas within r: a rough round stand-in for how the seen matter lies."""
    x = r_kpc / h
    return ANDROMEDA * (1 - (1 + x) * exp(-x))


def circling(r_kpc, unseen=0):
    """km/s by Newton; unseen: matter nobody sees within 30 kpc, against the seen. It lies so that its share grows evenly with the distance,
    as a halo must that keeps the outer speed level."""
    return newton_speed(seen_inside(r_kpc) + unseen * ANDROMEDA * r_kpc / 30, r_kpc * kpc) / 1e3


@curve("rotation-curve", turn=dict(name="unseen matter within this picture", unit="times the seen", values=(0, 0.5, 1, 1.5, 2), start=0,
                                   tell=lambda unseen: ("speed of the gas at the rim of this picture (229 is measured)", circling(30, unseen), "km a second")))
def andromeda_curve(unseen=0):
    return dict(x="distance from the middle of Andromeda", xunit="kpc",
                y="speed (line: Newton with the matter counted, roughly; points: measured)", yunit="km/s",
                line=[(r, circling(r, unseen)) for r in linspace(2, 30, 40)],
                points=[(5.71, 221.6), (7.61, 241.7), (9.90, 259.0), (11.42, 265.9), (13.70, 260.8), (15.99, 266.1),
                        (18.27, 257.1), (20.56, 245.9), (22.84, 233.1), (25.13, 226.9), (27.41, 230.1), (29.32, 228.8)],
                source="Chemin, Carignan and Foster 2009, table 5, arXiv:0909.3846")


# ---- star formation -----------------------------------------------------------------------------------------------------

@law("star-formation-law")
def stars_per_area(sigma_gas, a=2.5e-4, n=1.4):
    """Stars formed (solar masses a year per square kiloparsec) where the gas is sigma_gas solar masses per square parsec.

    a and n were fitted by Kennicutt 1998 to 97 other galaxies.
    """
    return a * sigma_gas**n


@check("star-formation-law")
def sun_neighbourhood():
    return stars_per_area(6.5) * 1e3             # 1 per year per kpc^2 = 1000 per billion years per pc^2


@curve("star-formation-law")
def kennicutt_line():
    return dict(x="gas", xunit="solar masses per square parsec", y="new stars", yunit="solar masses per pc^2 in a billion years",
                logx=True, logy=True, line=[(s, stars_per_area(s) * 1e3) for s in logspace(1, 1e4, 30)],
                points=[(6.5, 2.4)], guess=True, source="Fuchs, Jahreiss and Flynn 2008, the Sun's neighbourhood, arXiv:0810.1656")


# ---- the history of star making ------------------------------------------------------------------------------------------

@law("cosmic-star-history")
def star_rate(z):
    """Solar masses of new stars a year in each cubic megaparsec (Madau and Dickinson 2014; fitted to counts up to z ~ 8)."""
    return 0.015 * (1 + z)**2.7 / (1 + ((1 + z) / 2.9)**5.6)


@check("cosmic-star-history")
def dawn():
    return star_rate(13.5)


@curve("cosmic-star-history")
def history():
    return dict(x="redshift (earlier is to the right)", xunit="", y="new stars in each cubic megaparsec",
                yunit="solar masses a year", logy=True, line=[(z, star_rate(z)) for z in linspace(0, 16, 60)],
                points=[(13.5, 10**(24.41 - 27.939))],
                source="McLeod et al. 2026, JWST, arXiv:2604.16666 (UV light times 1.15e-28)")


# ---- black hole and bulge ------------------------------------------------------------------------------------------------

@law("black-hole-sigma")
def hole_mass(sigma_kms, a=0.309e9, b=4.38):
    """Solar masses of the central black hole from the spread of star speeds in the bulge (Kormendy and Ho 2013).

    a and b were fitted to ellipticals and classical bulges; the Milky Way was left out.
    """
    return a * (sigma_kms / 200)**b


@check("black-hole-sigma")
def our_own():
    return hole_mass(105) / 1e6


@curve("black-hole-sigma")
def holes():
    return dict(x="spread of star speeds in the bulge", xunit="km/s", y="black hole", yunit="solar masses", logx=True,
                logy=True, line=[(s, hole_mass(s)) for s in logspace(60, 400, 30)], points=[(105, 4.297e6)],
                source="the Milky Way: speed spread from Kormendy and Ho 2013 table 1; mass from GRAVITY 2022")


# ---- Andromeda -----------------------------------------------------------------------------------------------------------

def _orbit(M, r, v_r, v_t):
    """Semi-axis, eccentricity and time since the first closeness of the bound two-body orbit now at r with v_r, v_t."""
    a = -G * M / (2 * ((v_r**2 + v_t**2) / 2 - G * M / r))
    ecc = sqrt(max(0.0, 1 - (r * v_t)**2 / (G * M * a)))
    eta = acos(max(-1.0, min(1.0, (1 - r / a) / ecc)))
    if v_r < 0:
        eta = 2 * pi - eta
    return a, ecc, eta, sqrt(a**3 / (G * M)) * (eta - ecc * sin(eta))


@law("galaxy-merger")
def timing_mass(r, v_r, v_t, age):
    """Mass (kg) of two galaxies that started together, flew apart and now close again (Kahn and Woltjer 1959).

    r in m, v_r (negative: approaching) and v_t in m/s, age in s. No fitted constant.
    """
    return solve(lambda M: _orbit(M, r, v_r, v_t)[3] - age, 1.5e12 * Msun, 3e13 * Msun, 100)


ANDROMEDA_NOW = (761 * kpc, -109.3e3, 19.4e3, 13.8 * Gyr)   # Li 2021; van der Marel 2012; Wu 2026 (Gaia DR4); age


@check("galaxy-merger")
def local_group():
    return timing_mass(*ANDROMEDA_NOW) / Msun / 1e12


TOGETHER = timing_mass(*ANDROMEDA_NOW) / Msun / 1e12


def _their_orbit(mass):
    """The path of the two, from today's distance and speeds, if both together weigh mass million million Suns."""
    r, vr, vt, age = ANDROMEDA_NOW
    M = timing_mass(r, vr, vt, age) if mass == TOGETHER else mass * 1e12 * Msun
    return M, *_orbit(M, r, vr, vt)


def closest_again(mass):
    """Seconds from now to the next closest passage of two points."""
    M, a, ecc, eta0, t0 = _their_orbit(mass)
    return 2 * pi * sqrt(a**3 / (G * M)) - t0


@curve("galaxy-merger", turn=dict(name="mass of both together", unit="trillion Suns", values=(2, 2.5, 3, TOGETHER, 5, 6), start=TOGETHER,
                                  tell=lambda mass: ("without friction they come closest again in", closest_again(mass) / Gyr, "billion years")))
def the_way_in(mass=TOGETHER):
    M, a, ecc, eta0, t0 = _their_orbit(mass)
    n = sqrt(a**3 / (G * M))
    line = []
    for eta in linspace(0.25, 2 * pi + 0.0, 80):          # up to the next closest passage, without friction
        t = n * (eta - ecc * sin(eta)) - t0
        line.append((t / Gyr, a * (1 - ecc * cos(eta)) / kpc))
    return dict(x="time from now", xunit="billion years", y="distance to Andromeda (as two points, without friction)", yunit="kpc",
                line=line, points=[(0, 761)], source="Li et al. 2021, distance from Cepheid stars, arXiv:2107.08029")
