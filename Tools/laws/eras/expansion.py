"""Space grows."""
from core import *
from functools import lru_cache

H100 = 100e3 / Mpc                                   # 100 km/s/Mpc in 1/s
RHO100 = 3 * H100**2 / (8 * pi * G)                  # the closing density for h = 1, kg/m^3
T0 = 2.7255                                          # K, warmth of space today (Fixsen 2009)
V_SUN = 369.82e3                                     # m/s, our speed against the oldest light (Planck 2018)

# Planck 2018 (TT,TE,EE+lowE+lensing), used wherever a forecast "from the first light" is made
H_P, OM_P, WB_P, WM_P, NS_P, LNAS_P = 0.6736, 0.3153, 0.02237, 0.1430, 0.9649, 3.044


def omega_radiation(h=H_P, n_nu=3.044):
    return arad * T0**4 / c**2 * (1 + n_nu * 7 / 8 * (4 / 11)**(4 / 3)) / (RHO100 * h * h)


def hubble_rate(z, h=H_P, Om=OM_P, w0=-1.0, wa=0.0):
    """H(z) in 1/s, flat space. Dark energy with w = w0 + wa z/(1+z); w0 = -1, wa = 0 is the constant kind."""
    Or = omega_radiation(h)
    a = 1 / (1 + z)
    dark = (1 - Om - Or) * a**(-3 * (1 + w0 + wa)) * exp(-3 * wa * (1 - a))
    return h * H100 * sqrt(Om / a**3 + Or / a**4 + dark)


# ---------------------------------------------------------------- friedmann
@law("friedmann")
def age_at(z=0.0, h=H_P, Om=OM_P, w0=-1.0, wa=0.0):
    """Years from the start to the moment with stretch z, from H^2 = 8 pi G rho/3 for flat space."""
    top = 1 / (1 + z)
    return integrate(lambda a: 1 / (a * hubble_rate(1 / a - 1, h, Om, w0, wa)), 1e-9, top, 4000) / year


@check("friedmann")
def age_today():
    return age_at(0.0) / 1e9


@curve("friedmann", turn=dict(name="share of matter in all there is", unit="in 100", values=(5, 15, 31.53, 60, 100), start=31.53,
                              tell=lambda share: ("it all began", age_at(0.0, H_P, share / 100) / 1e9, "billion years ago")))
def size_over_time(share=31.53):
    """Space is flat and grows today as fast as ours; what is not matter is the constant push. 5 would be atoms alone, without dark matter."""
    pts = [(age_at(1 / a - 1, H_P, share / 100) / 1e9, a) for a in linspace(0.02, 1.8, 40)]
    return dict(x="time after the start", xunit="thousand million years", y="size of space, today = 1", yunit="times", logx=False,
                logy=False, line=pts)


# ---------------------------------------------------------------- redshift and temperature
@law("redshift-temperature")
def warmth_at(z, t0=T0):
    """K: warmth of space when distances were 1/(1+z) of today's."""
    return t0 * (1 + z)


@check("redshift-temperature")
def warmth_in_a_far_galaxy():
    return warmth_at(0.88582)


@curve("redshift-temperature")
def warmer_then():
    return dict(x="stretch of space since then (z)", xunit="times", y="warmth of space", yunit="K", logx=False, logy=False,
                line=[(z, warmth_at(z)) for z in linspace(0, 6.5, 30)],
                points=[(0.0, 2.7255), (0.88582, 5.13)],
                source="today: Fixsen 2009 (arXiv:0911.1955); z = 0.89: Kotani and others 2025 (arXiv:2509.20760)")


# ---------------------------------------------------------------- Hubble-Lemaitre
@law("hubble-lemaitre")
def recession_speed(d_Mpc, H0=73.5):
    """km/s at which a galaxy d_Mpc away (near ones only) moves off, for H0 in km/s/Mpc."""
    return H0 * d_Mpc


def _comoving(z, h, wm):
    """Metres of comoving distance to stretch z, for matter share wm = Om h^2."""
    return c * integrate(lambda u: exp(u) / hubble_rate(exp(u) - 1, h, wm / h**2), 0, log(1 + z), 1200)


def _sound(z, h, wm, wb=WB_P):
    """Metres (comoving) that sound had run by stretch z."""
    wg = arad * T0**4 / c**2 / RHO100

    def f(a):
        load = 3 * wb / (4 * wg) * a
        return c / sqrt(3 * (1 + load)) / (a * a * hubble_rate(1 / a - 1, h, wm / h**2))

    return integrate(f, 1e-9, 1 / (1 + z), 1200)


def h_from_first_light(theta100=1.04110, wm=WM_P, z_star=1089.92):
    """The rate today (h) that makes the ripple of the oldest light appear at the angle Planck measured."""
    return solve(lambda h: 100 * _sound(z_star, h, wm) / _comoving(z_star, h, wm) - theta100, 0.55, 0.85, 30)


@check("hubble-lemaitre")
def rate_foretold():
    return 100 * h_from_first_light()


@curve("hubble-lemaitre", turn=dict(name="how fast space grows today", unit="km a second for each Mpc", values=(50, 60, 67, 73.5, 80, 100), start=73.5,
                                    tell=lambda H0: ("age of it all, had space always grown at this pace",
                                                     Mpc / recession_speed(1, H0) / 1e3 / Gyr, "billion years")))
def farther_faster(H0=73.5):
    return dict(x="distance", xunit="Mpc (3.26 million light-years)", y="speed away from us", yunit="km/s", logx=False, logy=False,
                line=[(d, recession_speed(d, H0)) for d in linspace(1, 500, 20)])


# ---------------------------------------------------------------- acceleration
@law("acceleration")
def deceleration(z=0.0, Om=OM_P):
    """q = -(d2a/dt2) a / (da/dt)^2 for flat space with a constant dark energy: negative means speeding up."""
    m, d = Om * (1 + z)**3, 1 - Om
    return (0.5 * m - d) / (m + d)


@check("acceleration")
def braking_today():
    return deceleration(0.0)


def turning_point(Om=OM_P):
    """Years after the start at which the braking ends: the push of the constant kind counts twice against matter, as 2 (1 - Om) = Om (1 + z)^3."""
    return age_at((2 * (1 - Om) / Om)**(1 / 3) - 1, H_P, Om)


@curve("acceleration", turn=dict(name="share of matter in all there is", unit="in 100", values=(5, 20, 31.53, 50, 70), start=31.53,
                                 tell=lambda share: ("space begins to speed up", turning_point(share / 100) / 1e9, "billion years after the start")))
def from_slowing_to_speeding(share=31.53):
    stretches = logspace(9, 1, 30) if share == 31.53 else logspace(20, 0.6, 45)      # the others run on, to where our line ends
    return dict(x="time after the start", xunit="thousand million years", y="braking of space (below 0: speeding up)", yunit="q",
                logx=False, logy=False, line=[(age_at(s - 1, H_P, share / 100) / 1e9, deceleration(s - 1, share / 100)) for s in stretches])


# ---------------------------------------------------------------- how far light has come
@law("light-horizon")
def comoving_distance(z, h=H_P, Om=OM_P, size=1.0, steps=6000):
    """Metres, in today's measure, that light has covered since it left a source seen at stretch z. size: seen from the time when space
    had this size (today 1), and in the measure of that time."""
    return size * c * integrate(lambda u: exp(u) / hubble_rate(exp(u) - 1, h, Om), -log(size), log(1 + z) - log(size), steps)


@check("light-horizon")
def distance_to_lyman_alpha():
    """Distance to z = 2.33 in ripple lengths (147.09 Mpc, Planck 2018)."""
    return comoving_distance(2.33) / Mpc / 147.09


NOW = age_at() / 1e9                                 # billion years, by the same shares


@lru_cache(maxsize=None)
def size_at(age):
    """Size of space (today 1) so many billion years after the start."""
    return 1.0 if age == NOW else exp(solve(lambda s: age_at(exp(-s) - 1) / 1e9 - age, log(0.05), log(5), 40))


def edge_of_sight(age):
    """Billion light-years to the farthest thing whose light has arrived by then."""
    return comoving_distance(3e8, size=size_at(age), steps=1500) / ly / 1e9


@curve("light-horizon", turn=dict(name="when one looks", unit="billion years after the start", values=(3, 6, 10, NOW, 17, 20), start=NOW,
                                  tell=lambda age: ("the farthest thing in sight is then", edge_of_sight(age), "billion light-years away")))
def farther_than_the_age(age=NOW):
    return dict(x="stretch of space since the light left (z)", xunit="times", y="distance of its source when the light arrives",
                yunit="thousand million light-years", logx=True, logy=False,
                line=[(z, comoving_distance(z, size=size_at(age), steps=6000 if age == NOW else 1500) / ly / 1e9) for z in logspace(0.05, 3e8, 45)])


# ---------------------------------------------------------------- growth of structure
def growth(Om=OM_P, a_end=1.0, n=500):
    """Solves D'' + (2 + dlnH/dlna) D' - 1.5 Om(a) D = 0 in ln a, with D = a early on. Returns [(a, D, f = dlnD/dlna)]."""
    def rate(N, y):
        a = exp(N)
        Oa = Om / a**3 / (Om / a**3 + 1 - Om)
        return [y[1], -(2 - 1.5 * Oa) * y[1] + 1.5 * Oa * y[0]]

    return [(exp(N), y[0], y[1] / y[0]) for N, y in march(rate, [1e-3, 1e-3], log(1e-3), log(a_end), n)]


def _transfer(k, h, Om, wb):
    """Shape left by the first 50,000 years: Eisenstein and Hu 1998, the fit without wiggles. k in 1/Mpc."""
    wm = Om * h * h
    th = T0 / 2.7
    fb = wb / wm
    s = 44.5 * log(9.83 / wm) / sqrt(1 + 10 * wb**0.75)
    ag = 1 - 0.328 * log(431 * wm) * fb + 0.38 * log(22.3 * wm) * fb**2
    gam = Om * h * (ag + (1 - ag) / (1 + (0.43 * k * s)**4))
    q = k / h * th**2 / gam
    L = log(2 * exp(1) + 1.8 * q)
    C = 14.2 + 731 / (1 + 62.5 * q)
    return L / (L + C * q * q)


@law("structure-growth")
def sigma8(lnAs=LNAS_P, ns=NS_P, h=H_P, Om=OM_P, wb=WB_P, mnu=0.06):
    """Unevenness of matter today in balls of 8 Mpc/h, from the unevenness seen in the oldest light (A_s, n_s at
    k = 0.05/Mpc), grown by gravity. mnu (eV): neutrinos smooth it a little, by about 4 times their share."""
    As = exp(lnAs) * 1e-10
    D1 = growth(Om)[-1][1]
    R = 8 / h
    H0c = h * 100e3 / c                                  # 1/Mpc

    def f(lk):
        k = exp(lk)
        d2 = 4 / 25 * As * (k / H0c)**4 * _transfer(k, h, Om, wb)**2 * (D1 / Om)**2 * (k / 0.05)**(ns - 1)
        x = k * R
        W = 3 * (sin(x) - x * cos(x)) / x**3
        return d2 * W * W

    share_nu = mnu / 93.14 / (Om * h * h)
    return sqrt(integrate(f, log(1e-5), log(50), 3000)) * (1 - 4 * share_nu)


@check("structure-growth")
def lumpiness_today():
    return sigma8() * sqrt(OM_P / 0.3)


@curve("structure-growth")
def how_it_grew():
    g = growth()
    today = g[-1][1]
    return dict(x="size of space, today = 1", xunit="times", y="how uneven matter is, today = 1", yunit="times", logx=True, logy=True,
                line=[(a, D / today) for a, D, _ in g[:-1:12] + g[-1:]])


# ---------------------------------------------------------------- event horizon
@law("event-horizon")
def event_horizon(h=H_P, Om=OM_P, far=200.0):
    """Metres: how far away (today) a thing may be at most so that light it sends now can still reach us, if the dark
    energy stays constant. d = c * integral from now to for ever of dt/a."""
    total = integrate(lambda u: c * exp(-u) / hubble_rate(exp(-u) - 1, h, Om), 0, log(far), 4000)
    rate_far = hubble_rate(1 / far - 1, h, Om)           # beyond a = far the rate is steady
    return total + c / (far * rate_far)


@curve("event-horizon", turn=dict(name="how fast space grows today", unit="km a second for each Mpc", values=(50, 60, 67.36, 75, 85, 100), start=67.36,
                                  tell=lambda H0: ("light sent today never reaches what is now farther than", event_horizon(H0 / 100) / ly / 1e9, "billion light-years")))
def shrinking_reach(H0=67.36):
    def reach(a):
        return integrate(lambda u: c * exp(-u) / hubble_rate(exp(-u) / a - 1, H0 / 100, OM_P), 0, log(300), 2000) / a \
            + c / (300 * a * hubble_rate(1 / (300 * a) - 1, H0 / 100))
    return dict(x="size of space, today = 1", xunit="times", y="farthest place (today's measure) a signal sent then can reach",
                yunit="thousand million light-years", logx=True, logy=False,
                line=[(a, reach(a) / ly / 1e9) for a in logspace(0.05, 20, 40)])


# ---------------------------------------------------------------- distant clocks
@law("time-stretch")
def observed_duration(emitted, z):
    """How long an event of length `emitted` lasts for us when it is seen at stretch z."""
    return emitted * (1 + z)


@check("time-stretch")
def exponent_of_supernovae():
    """The power b in (1+z)^b that the law says supernova durations follow."""
    z = 1.0
    return log(observed_duration(1.0, z) / 1.0) / log(1 + z)


@curve("time-stretch")
def slower_far_away():
    return dict(x="stretch of space since the light left (z)", xunit="times", y="how long it takes, as seen from here",
                yunit="times its own length", logx=False, logy=False, line=[(z, observed_duration(1.0, z)) for z in linspace(0, 1.5, 16)])


# ---------------------------------------------------------------- the lopsided sky
@law("sky-dipole")
def kinematic_dipole(v=V_SUN, x=0.88, alpha_s=0.73):
    """How much more crowded the sky of radio sources should be ahead of us than on average, from our own motion alone
    (Ellis and Baldwin 1984): D = [2 + x (1 + alpha)] v/c; x: slope of the source counts, alpha: slope of their spectra;
    defaults as Boehme and others 2025 measured them for the NVSS survey (their table II)."""
    return (2 + x * (1 + alpha_s)) * v / c


@check("sky-dipole")
def dipole_foretold():
    return 100 * kinematic_dipole()


@curve("sky-dipole")
def faster_means_lopsided():
    return dict(x="our speed against the oldest light", xunit="km/s", y="extra crowding ahead", yunit="per 100", logx=False, logy=False,
                line=[(v, 100 * kinematic_dipole(v * 1e3)) for v in linspace(0, 1500, 16)],
                points=[(369.82, 1.60)], source="Boehme and others 2025 (arXiv:2509.16732): 3.67 times the expected 0.435 per 100")
