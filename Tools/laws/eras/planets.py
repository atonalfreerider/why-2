"""A sun, planets, an Earth."""
from core import *

KM, KYR = 1e3, 1e3 * year


# --- disk-spin ------------------------------------------------------------------------------------------------------------------
@law("disk-spin")
def disk_radius(j, M):
    """Radius (m) of the disk that gas with spin j per kilogram (m^2/s) can reach round a mass M (kg)."""
    return j**2 / (G * M)


J_PC = 1000.0 * pc                                   # 1 km/s pc in m^2/s


@check("disk-spin")
def class0_disks():
    # j = 6e-4 km/s pc as measured in 12 young envelopes (Gaudel et al. 2020); 0.3 Sun taken as a young star's mass
    return disk_radius(6e-4 * J_PC, 0.3 * Msun) / AU


@curve("disk-spin", turn=dict(name="mass of the star", unit="Suns", values=(0.1, 0.3, 0.7, 1.5, 3), start=0.3,
                              tell=lambda M: ("at the spin usual near young stars its disk reaches out to",
                                              disk_radius(6e-4 * J_PC, M * Msun) / AU, "times the Earth-Sun distance")))
def disks(M=0.3):
    return dict(x="spin of the infalling gas", xunit="0.0001 km/s pc", y="radius of the disk", yunit="AU", logx=True, logy=True,
                line=[(s, disk_radius(s * 1e-4 * J_PC, M * Msun) / AU) for s in logspace(2, 200, 40)],
                points=[(6.0, 44.9)], source="j: Gaudel et al. 2020 (CALYPSO); radius: Tobin et al. 2020 (VANDAM Orion, class 0)")


# --- kepler-newton --------------------------------------------------------------------------------------------------------------
@law("kepler-newton")
def period(a, M):
    """Seconds for one round at distance a (m) round a mass M (kg)."""
    return 2 * pi * sqrt(a**3 / (G * M))


@check("kepler-newton")
def neptune():
    return period(30.06992276 * AU, Msun) / year     # a: JPL mean elements


@curve("kepler-newton", turn=dict(name="mass of the star", unit="Suns", values=(0.1, 0.3, 1, 3, 10), start=1,
                                  tell=lambda M: ("one round at the Earth's distance", period(AU, M * Msun) / day, "days")))
def rounds(M=1):
    return dict(x="distance from the star", xunit="AU", y="one round", yunit="years", logx=True, logy=True,
                line=[(r, period(r * AU, M * Msun) / year) for r in logspace(0.3, 40, 30)],
                points=[(0.387, 0.2408), (0.723, 0.6152), (1.0, 1.0), (1.524, 1.881), (5.204, 11.86), (9.58, 29.45), (19.2, 84.0), (30.07, 164.8)],
                source="NASA planetary fact sheet; JPL approximate positions of the planets")


# --- chaos-horizon --------------------------------------------------------------------------------------------------------------
@law("chaos-horizon")
def horizon(e_time, allowed, first):
    """How long a forecast holds: a miss that grows e-fold every e_time reaches 'allowed' from 'first'. Same unit as e_time."""
    return e_time * log(allowed / first)


@check("chaos-horizon")
def ten_times_better_start():
    # day-2 doubling times of small errors, northern hemisphere, winters and summers 2000 and 2001 (Simmons & Hollingsworth 2002)
    doubling = (1.54 + 1.42 + 1.42 + 1.33) / 4
    e_time = doubling / log(2)
    return horizon(e_time, 1.0, 0.01) - horizon(e_time, 1.0, 0.1)


@curve("chaos-horizon", turn=dict(name="time in which a small miss doubles", unit="days", values=(0.5, 1, 1.43, 2, 2.5), start=1.43,
                                  tell=lambda double: ("a ten times better start lengthens the forecast by",
                                                       horizon(double / log(2), 1.0, 0.01) - horizon(double / log(2), 1.0, 0.1), "days")))
def weather(double=1.43):
    e_time = double / log(2)
    return dict(x="first miss as a share of the allowed miss", xunit="", y="days until the forecast is no use", yunit="days", logx=True,
                line=[(f, horizon(e_time, 1.0, f)) for f in logspace(0.001, 0.5, 40)])


# --- snow-line ------------------------------------------------------------------------------------------------------------------
@law("snow-line")
def snow_line(L, T_ice=170.0):
    """Radius (m) where a black grain in the light of a star of luminosity L (W) is as cold as T_ice (K). Hayashi 1981: 170 K."""
    return sqrt(L / (16 * pi * sigmaSB * T_ice**4))


@check("snow-line")
def v883_ori():
    return snow_line(200 * Lsun) / AU                # V883 Ori in outburst, about 200 Suns (as quoted by Tobin et al. 2023)


@curve("snow-line", turn=dict(name="warmth at which the stuff freezes (water: 170)", unit="kelvin", values=(20, 47, 135, 170, 1500), start=170,
                              tell=lambda T: ("round our Sun the stuff is frozen beyond", snow_line(Lsun, T) / AU, "times the Earth-Sun distance")))
def lines(T=170):
    """In the thin gas of a disk carbon monoxide freezes at about 20 kelvin, carbon dioxide at 47, water at 120 to 150, and rock sets near 1500
    (Oeberg, Murray-Clay and Bergin 2011, ApJ 743, L16, table 1); 170 is Hayashi's rounder figure for water, by which the law is told."""
    return dict(x="brightness of the star", xunit="Suns", y="frozen beyond", yunit="AU", logx=True, logy=True,
                line=[(l, snow_line(l * Lsun, T) / AU) for l in logspace(0.1, 1000, 40)],
                points=[(200.0, 80.0)], source="Tobin et al. 2023, Nature 615, 227 (V883 Ori)")


# --- hill-radius ----------------------------------------------------------------------------------------------------------------
@law("hill-radius")
def hill(a, m, M):
    """Radius (m) within which a body of mass m, on a path of size a (m) round M, holds its own against M."""
    return a * (m / (3 * M))**(1 / 3)


M_SATURN = 5.683e26


def gap_width(a, m, M):
    """A moonlet empties about 2 root 3 Hill radii on each side of its path (two-body stability limit, Gladman 1993)."""
    return 2 * (2 * sqrt(3)) * hill(a, m, M)


@check("hill-radius")
def keeler_gap():
    return gap_width(136505.5 * KM, 6.8e13, M_SATURN) / KM       # Daphnis: mass of Thomas & Helfenstein 2020


@curve("hill-radius")
def gaps():
    return dict(x="mass of the little moon", xunit="kg", y="width of the gap it keeps", yunit="km", logx=True, logy=True,
                line=[(m, gap_width(135000 * KM, m, M_SATURN) / KM) for m in logspace(1e13, 1e16, 40)],
                points=[(6.8e13, 37.0), (4.2e15, 322.0)],
                source="Daphnis: Wikipedia (mass), Tajeddine et al. 2017 (Keeler gap). Pan: JPL (mass), Wikipedia (Encke gap)")


# --- radioactive-clock ----------------------------------------------------------------------------------------------------------
L238, L235 = log(2) / (4.463e9 * year), log(2) / (7.04e8 * year)  # decay rates, 1/s
U_RATIO = 137.818                                   # 238U / 235U today (Hiess et al. 2012)


@law("radioactive-clock")
def clock_age(daughter_per_parent, half_life):
    """Age (s) from how many atoms have changed for each one left, and the half-life (s)."""
    return half_life / log(2) * log(1 + daughter_per_parent)


def lead_age(slope):
    """Age (s) when both uranium clocks run at once: stones whose lead-207 against lead-206 lies on a line of this slope."""
    def miss(t):
        return (exp(L235 * t) - 1) / (exp(L238 * t) - 1) / U_RATIO - slope
    return solve(miss, 1e8 * year, 1e10 * year)


# Patterson 1956, table 1: (206/204, 207/204) of five meteorites
PATTERSON = [(50.28, 34.86), (19.27, 15.95), (19.48, 15.76), (9.55, 10.38), (9.46, 10.34)]


def _slope(points):
    n = len(points)
    mx, my = sum(x for x, _ in points) / n, sum(y for _, y in points) / n
    return sum((x - mx) * (y - my) for x, y in points) / sum((x - mx)**2 for x, _ in points), mx, my


@check("radioactive-clock")
def meteorites():
    return lead_age(_slope(PATTERSON)[0]) / Gyr


def slope_at(age):
    """The slope after so many years: lead-207 made against lead-206 made."""
    return (exp(L235 * age) - 1) / (exp(L238 * age) - 1) / U_RATIO


SHARED = meteorites()                               # billion years: the age of the five


@curve("radioactive-clock", turn=dict(name="age of the stones", unit="billion years", values=(1, 2, 3, 4, SHARED), start=SHARED,
                                      tell=lambda age: ("of their uranium-235 there is left", 100 * exp(-L235 * age * Gyr), "in 100")))
def isochron(age=SHARED):
    """Stones that all began with the lead still found in an iron meteorite (9.46): the older they are, the steeper their line."""
    s, mx, my = _slope(PATTERSON)
    if age != SHARED:
        s, mx, my = slope_at(age * Gyr), 9.46, my + s * (9.46 - mx)
    return dict(x="lead-206 to lead-204", xunit="", y="lead-207 to lead-204", yunit="",
                line=[(x, my + s * (x - mx)) for x in linspace(8, 52, 30)],
                points=PATTERSON, source="C. Patterson 1956, Geochim. Cosmochim. Acta 10, 230, table 1")


# --- moon-tides -----------------------------------------------------------------------------------------------------------------
A_MOON, V_MOON = 3.844e8, 0.03830 / year            # today's distance (m) and recession (m/s, lunar laser ranging)
M_MOON = 7.346e22
C_EARTH = 0.3307 * Mearth * 6378137.0**2            # Earth's moment of inertia, kg m^2
SPIN = 7.292115e-5                                  # Earth's turning today, rad/s


@law("moon-tides")
def moon_distance(ago, rate=V_MOON):
    """Distance of the Moon (m) a time 'ago' (s) back, if the tides had always rubbed as they would today (da/dt as a^-5.5)."""
    k = rate * A_MOON**5.5
    return max(A_MOON**6.5 - 6.5 * k * ago, 0.0)**(1 / 6.5)


def days_in_year(ago):
    """What the Moon took away the Earth then still had as spin (the Sun's tides left out)."""
    mu = Mearth * M_MOON / (Mearth + M_MOON)
    orbit = lambda a: mu * sqrt(G * (Mearth + M_MOON) * a)
    spin = SPIN + (orbit(A_MOON) - orbit(moon_distance(ago))) / C_EARTH
    return spin * 3.15581e7 / (2 * pi) - 1


@check("moon-tides")
def devonian_corals():
    return days_in_year(385 * Myr)


@curve("moon-tides", turn=dict(name="how fast the Moon creeps away today", unit="cm a year", values=(1, 1.3, 2, 3.83, 5), start=3.83,
                               tell=lambda cm: ("by this rule it was at the Earth itself", A_MOON / (6.5 * cm / 100) / 1e9, "billion years ago")))
def distance(cm=3.83):
    """With 1.3 the sum comes out at the true age of the two: the tides must have rubbed less for most of the time."""
    rate = V_MOON * (cm / 3.83)
    return dict(x="years ago", xunit="million years", y="distance of the Moon", yunit="thousand km",
                line=[(t, moon_distance(t * Myr, rate) / 1e6) for t in linspace(0, min(2460, 1500 * (3.83 / cm)), 60)],
                points=[(0, 384.4), (1400, 340.9), (2460, 321.8)],
                source="Meyers & Malinverno 2018 (1.4 billion); Lantink et al. 2022 (2.46 billion)")


# --- planet-temperature ---------------------------------------------------------------------------------------------------------
@law("planet-temperature")
def bare_temperature(T_star, R_star, a, albedo=0.0, share=0.25):
    """Temperature (K) of a ball without air at distance a from a star. share 1/4: heat spread all round; 2/3: none moved (dayside)."""
    return T_star * sqrt(R_star / a) * (share * (1 - albedo))**0.25


@check("planet-temperature")
def trappist_1b():
    return bare_temperature(2566.0, 0.1192 * Rsun, 0.011513 * AU, 0.0, 2 / 3)


@curve("planet-temperature", turn=dict(name="light the ground throws back", unit="in 100", values=(0, 30, 50, 65, 80), start=0,
                                       tell=lambda back: ("a bare Earth would have", bare_temperature(Tsun, Rsun, AU, back / 100) - 273.15, "°C")))
def planets(back=0):
    """Bare rock such as Mercury or the Moon throws back about 10, the Earth with its clouds 30, under ice all over it would be some 65,
    Saturn's moon Enceladus 80."""
    return dict(x="distance from the Sun", xunit="AU", y="warmth without air", yunit="K", logx=True,
                line=[(r, bare_temperature(Tsun, Rsun, r * AU, back / 100)) for r in logspace(0.3, 2.0, 40)],
                points=[(0.387, 440.0), (0.723, 737.0), (1.0, 288.0), (1.524, 208.0)],
                source="NASA planetary fact sheet: measured mean temperatures of Mercury, Venus, Earth, Mars (air included)")


# --- greenhouse -----------------------------------------------------------------------------------------------------------------
@law("greenhouse")
def warming(C, S=3.0, C0=285.5):
    """Warming (K) once all has settled, from carbon dioxide C (ppm). S: per doubling (Charney 1979). C0: the year 1850."""
    return S * log2(C / C0)


@check("greenhouse")
def since_1850():
    return warming(425.6)                            # carbon dioxide in 2025


@curve("greenhouse", turn=dict(name="warming for each doubling", unit="degrees", values=(2, 2.5, 3, 4, 5), start=3,
                               tell=lambda S: ("carbon dioxide that in the end means 2 degrees above 1850", 285.5 * 2**(2 / S), "parts in a million")))
def doubling(S=3):
    """2 is what Manabe and Wetherald found in 1967; 2.5 to 4 is what is thought likely today, and more than 5 is thought very unlikely."""
    return dict(x="carbon dioxide", xunit="ppm", y="warming above 1850", yunit="K",
                line=[(c, warming(c, S)) for c in linspace(285.5, 850, 40)],
                points=[(425.6, 1.37)], source="Forster et al. 2026, Indicators of Global Climate Change 2025 (human-induced warming)")


# --- young-sun ------------------------------------------------------------------------------------------------------------------
@law("young-sun")
def sun_brightness(age, mass=1.0):
    """Brightness, in today's Suns, of the Sun at an age (s). Gough 1981. mass: a star a little heavier or lighter, as mass^4."""
    return mass**4 / (1 + 0.4 * (1 - age / (4.57 * Gyr)))


@check("young-sun")
def kappa_ceti():
    return sun_brightness(0.6 * Gyr, 1.04)           # kappa1 Ceti: 0.6 +- 0.2 billion years, 1.04 Suns (Ribas et al. 2010)


def age_at_brightness(b):
    """Seconds after its birth at which the Sun gives b times today's light: the law the other way round."""
    return 4.57 * Gyr * (1 - (1 / b - 1) / 0.4)


@curve("young-sun", turn=dict(name="distance from the Sun", unit="times the Earth's", values=(0.85, 0.9, 0.95, 1, 1.05, 1.1, 1.2), start=1,
                              tell=lambda far: ("oceans there begin to go when the Sun is about",
                                                age_at_brightness(1.1 * far**2) / Gyr, "billion years old")))
def brightening(far=1):
    """The oceans begin to go at about 375 watts of sunlight on each square metre of the Earth (Leconte and others 2013, Nature 504, 268), 1.1 times
    today's 340."""
    return dict(x="age of the Sun", xunit="billion years", y="sunlight that arrives", yunit="times ours today",
                line=[(t, sun_brightness(t * Gyr) / far**2) for t in linspace(0.2, 6.0, 40)],
                points=[(0.6, 0.851), (4.57, 1.0)], source="Ribas et al. 2010 (kappa1 Ceti, a little heavier than the Sun); the Sun today")


# --- rock-thermostat ------------------------------------------------------------------------------------------------------------
@law("rock-thermostat")
def weathering(T, p=1.0):
    """How fast rocks take up carbon dioxide, today = 1, at mean warmth T (K) with p times today's CO2 (Walker, Hays, Kasting 1981)."""
    return p**0.3 * exp((T - 285.0) / 13.7)


@check("rock-thermostat")
def activation_energy():
    T = 285.0
    slope = (log(weathering(T + 1)) - log(weathering(T - 1))) / 2
    return R * T**2 * slope / 1000                   # kJ/mol


def balance_warmth(p):
    """The warmth (K) at which rocks take up as much as today, which is what the volcanoes give off, with p times today's CO2."""
    return 285.0 - 13.7 * 0.3 * log(p)


@curve("rock-thermostat", turn=dict(name="carbon dioxide in the air", unit="times today's", values=(0.5, 1, 2, 5, 10, 20), start=1,
                                    tell=lambda p: ("rocks keep pace with the volcanoes at", balance_warmth(p) - 273.15, "°C")))
def thermostat(p=1.0):
    warmths = linspace(-3, 32, 36)
    return dict(x="mean warmth of the ground", xunit="°C", y="carbon dioxide on its way", yunit="today = 1", logy=True,
                names=("into rocks", "out of volcanoes"), line=[(t, weathering(t + 273.15, p)) for t in warmths], second=[(t, 1.0) for t in warmths])


# --- air-escape -----------------------------------------------------------------------------------------------------------------
@law("air-escape")
def jeans_flux(n, T, m, M, r):
    """Particles per m^2 and s that fly off from the top of the air: n per m^3 of mass m (kg) at T (K), at radius r (m) round M."""
    v = sqrt(2 * kB * T / m)
    lam = G * M * m / (kB * T * r)
    return n * v / (2 * sqrt(pi)) * (1 + lam) * exp(-lam)


@check("air-escape")
def earth_hydrogen():
    # hydrogen at 500 km: 5e4 (day) and 9e4 (night) per cm^3, measured from the OSO-5 satellite; top of the air at 1000 K.
    # This is the loss by heat alone; the book sets it against the whole loss.
    flux = jeans_flux(7e4 * 1e6, 1000.0, 1.00794 * u, Mearth, Rearth + 500e3)
    return flux / 1e4 / 1e6                          # million atoms per cm^2 and s


def hydrogen_lost(T, weight=1):
    """Million atoms per cm^2 and s from a planet of the Earth's make and `weight` times its mass, with as much hydrogen at the top of its air."""
    return jeans_flux(7e10, T, 1.00794 * u, weight * Mearth, Rearth * weight**(1 / 3) + 500e3) / 1e10


@curve("air-escape", turn=dict(name="mass of the planet", unit="Earths", values=(0.6, 0.8, 1, 1.5, 2), start=1,
                               tell=lambda weight: ("at 1,000 kelvin each square centimetre of its sky loses", hydrogen_lost(1000.0, weight), "million atoms a second")))
def by_warmth(weight=1):
    return dict(x="warmth at the top of the air", xunit="K", y="hydrogen that flies off", yunit="million atoms per cm2 per s", logy=True,
                line=[(T, hydrogen_lost(T, weight)) for T in linspace(600, 1800, 40)])


# --- impact-rate ----------------------------------------------------------------------------------------------------------------
@law("impact-rate")
def impacts_per_year(E):
    """How often a year something bursts in our air with at least E kilotons of TNT (Brown et al. 2002, fitted 1994 to 2002)."""
    return 3.7 * E**-0.9


@check("impact-rate")
def since_2003():
    return impacts_per_year(1.0) * 23                # the years 2003 to 2025


@curve("impact-rate")
def bursts():
    counted = [(1, 93), (2, 44), (4, 24), (8, 12), (16, 5), (32, 3)]
    return dict(x="energy of the burst", xunit="kilotons", y="at least this strong, per year", yunit="per year", logx=True, logy=True,
                line=[(e, impacts_per_year(e)) for e in logspace(0.5, 500, 40)],
                points=[(e, n / 23) for e, n in counted], source="NASA/JPL fireball table, all events 2003 to 2025")


# --- earth-cooling --------------------------------------------------------------------------------------------------------------
@law("earth-cooling")
def kelvin_age(T0, gradient, kappa):
    """Age (s) of a ball of still rock, once T0 (K) hotter, whose heat rises by 'gradient' (K/m) just under the surface."""
    return T0**2 / (pi * kappa * gradient**2)


@check("earth-cooling")
def kelvins_earth():
    gradient = (1 / 1.8) / (50 * 0.3048)             # 1 degree Fahrenheit for every 50 feet
    return kelvin_age(7000 / 1.8, gradient, 1.2e-6) / Myr


@curve("earth-cooling", turn=dict(name="how much hotter the Earth began", unit="degrees", values=(1000, 2000, 3000, 7000 / 1.8, 6000), start=7000 / 1.8,
                                  tell=lambda T0: ("age of the Earth by this sum", kelvin_age(T0, (1 / 1.8) / (50 * 0.3048), 1.2e-6) / Myr, "million years")))
def kelvins_range(T0=7000 / 1.8):
    """Kelvin took 7,000 degrees Fahrenheit in 1862; none of these comes near the 4,540 million years it is."""
    return dict(x="rise of warmth with depth", xunit="K per km", y="age of the Earth", yunit="million years", logx=True, logy=True,
                line=[(g, kelvin_age(T0, g / 1000, 1.2e-6) / Myr) for g in logspace(5, 120, 40)])


# --- sea-floor ------------------------------------------------------------------------------------------------------------------
@law("sea-floor")
def sea_depth(age, ridge=2500.0, rate=350.0):
    """Depth (m) of sea floor of an age (s), younger than about 70 million years. Parsons & Sclater 1977."""
    return ridge + rate * sqrt(age / Myr)


@check("sea-floor")
def sinking_rate():
    return (sea_depth(49 * Myr) - sea_depth(0)) / sqrt(49)


@curve("sea-floor", turn=dict(name="how far new floor sinks in its first million years", unit="metres", values=(150, 250, 320, 350, 430), start=350,
                              tell=lambda rate: ("floor 50 million years old lies under", sea_depth(50 * Myr, rate=rate), "metres of water")))
def floor(rate=350.0):
    return dict(x="age of the sea floor", xunit="million years", y="depth of the sea", yunit="m",
                line=[(t, sea_depth(t * Myr, rate=rate)) for t in linspace(0, 70, 36)])


# --- orbit-ice-ages -------------------------------------------------------------------------------------------------------------
ARCSEC_ROUND = 1296000.0


@law("orbit-ice-ages")
def beat_period(p, frequency):
    """Years of one swing: the wobble of Earth's axis p and a slow swing of the orbit 'frequency', both in arc seconds a year."""
    return ARCSEC_ROUND / (p + frequency)


P_AXIS = 50.288                                     # precession of the axis today, arcsec/yr
G5, S3 = 4.257, -18.850                             # slow swings of the orbit (Laskar et al.), arcsec/yr


@check("orbit-ice-ages")
def tilt_cycle():
    return beat_period(P_AXIS, S3) / 1000


WOBBLE = ARCSEC_ROUND / P_AXIS / 1000               # thousand years for one round of the axis today


@curve("orbit-ice-ages", turn=dict(name="one round of the wobbling axis", unit="thousand years", values=(12, 15, 20, WOBBLE, 30), start=WOBBLE,
                                   tell=lambda round_: ("the tilt then swings once in",
                                                        beat_period(ARCSEC_ROUND / round_ / 1000, S3) / 1000, "thousand years")))
def beats(round_=WOBBLE):
    """A nearer Moon made the axis wobble faster: 85.79 arcsec a year, a round in about 15 thousand years, 1.4 billion years ago (Meyers and Malinverno
    2018, PNAS 115, 6363), 108.6, about 12 thousand, 2.46 billion years ago (Lantink and others 2022, PNAS 119, e2117146119)."""
    p = P_AXIS if round_ == WOBBLE else ARCSEC_ROUND / round_ / 1000
    return dict(x="slow swing of the orbit", xunit="arcsec per year", y="length of the climate cycle", yunit="thousand years",
                line=[(f, beat_period(p, f) / 1000) for f in linspace(-22, 20, 43)],
                points=[(S3, 42.0), (G5, 23.0)], source="Hays, Imbrie, Shackleton 1976: cycles found in two sea cores")


# --- warm-air-water -------------------------------------------------------------------------------------------------------------
@law("warm-air-water")
def vapour_gain(T, dT=1.0, latent=2.47e6, R_vapour=461.5):
    """How many times more water vapour air can hold when it is dT (K) warmer than T (K). Clausius and Clapeyron."""
    return exp(latent / R_vapour * (1 / T - 1 / (T + dT)))


@check("warm-air-water")
def heavier_rain():
    return 100 * (vapour_gain(288.15) - 1)           # per cent per degree at 15 degrees C


def gain_from(celsius, dT=1.0):
    """The same from a warmth in degrees C; the heat that turns water into vapour falls by 2,370 J per kg and degree. Below freezing: over water
    that is still liquid, as weather stations count it."""
    return vapour_gain(celsius + 273.15, dT, 2.47e6 - 2370 * (celsius - 15))


@curve("warm-air-water", turn=dict(name="warmth of the air before", unit="°C", values=(-20, -10, 0, 15, 30), start=15,
                                   tell=lambda celsius: ("each degree lets it hold more water by", 100 * (gain_from(celsius) - 1), "in 100")))
def capacity(celsius=15):
    return dict(x="warming", xunit="K", y="water the air can hold", yunit="before = 1",
                line=[(d, gain_from(celsius, d)) for d in linspace(0, 8, 33)])


# --- plate-motion ---------------------------------------------------------------------------------------------------------------
@law("plate-motion")
def plate_speed(pole_lat, pole_lon, rate, lat, lon):
    """Speed (m/s) of one plate past another at a place: they turn about a pole (degrees) at 'rate' (degrees per million years)."""
    a, b, d = radians(pole_lat), radians(lat), radians(pole_lon - lon)
    far = acos(sin(a) * sin(b) + cos(a) * cos(b) * cos(d))
    return radians(rate) / Myr * Rearth * sin(far)


@check("plate-motion")
def iceland():
    # Europe against North America as the sea floor of the last 3 million years has it (NUVEL-1A), at 65 N 18 W
    return plate_speed(62.4, 135.8, 0.21, 65.0, -18.0) * year * 1000


@curve("plate-motion")
def atlantic():
    return dict(x="latitude along the Atlantic", xunit="degrees north", y="Europe and America part", yunit="mm per year",
                line=[(la, plate_speed(62.4, 135.8, 0.21, la, -25.0) * year * 1000) for la in linspace(35, 70, 36)])


# --- light-through --------------------------------------------------------------------------------------------------------------
O3_300 = 3.616e-19 * 1e-4                            # ozone at 300 nm and 226 K, m^2 (Molina and Molina 1986, 0.5 nm mean)
DOBSON = 101325 / (kB * 273.15) * 1e-5               # molecules per m^2 in one Dobson unit: 0.01 mm of gas at 0 C and 1 atm


@law("light-through")
def light_through(sigma, N):
    """Share of a straight beam of one colour that gets through: N particles per m^2 of the beam, each shading sigma (m^2)."""
    return exp(-sigma * N)


WINTER = list(range(335, 366)) + list(range(1, 91))   # December to March


def straight_beam(layer, days, north=43.8):
    """Light of 300 nm straight from the Sun on flat ground, added up over all hours of these days (no unit: only ratios are
    used), through 'layer' Dobson units of ozone 22 km up round an Earth of 6371 km."""
    total = 0.0
    for d in days:
        tilt = radians(-23.44 * cos(2 * pi * (d + 10) / 365.0))
        for k in range(48):                           # every half hour; 'up' is the sine of the Sun's height
            up = sin(radians(north)) * sin(tilt) + cos(radians(north)) * cos(tilt) * cos(radians(7.5 * (k + 0.5) - 180))
            if up > 0.02:
                way = 1 / sqrt(1 - (6371 / 6393) ** 2 * (1 - up ** 2))
                total += up * light_through(O3_300, layer * DOBSON * way)
    return total


def stronger_at_300(lost, layer=360.0, days=WINTER):
    """How many times more 300 nm light comes straight through when the share 'lost' of a layer of 'layer' Dobson units is gone."""
    return straight_beam(layer * (1 - lost), days) / straight_beam(layer, days)


@check("light-through")
def toronto_winters():
    # winter 1992-93 had 10.9 per cent less ozone than winter 1989-90 (WMO 1994, chapter 9).
    # 360 Dobson units for 1989-90 is read off a chart of Kerr and others 1994 (before 1980) less the 8 per cent they name: about.
    return stronger_at_300(0.109)


@curve("light-through", turn=dict(name="ozone overhead, as one layer of pure gas", unit="mm", values=(1, 2, 3, 3.6, 4.5), start=3.6,
                                  tell=lambda mm: ("of ultraviolet light (300 nm) from straight above it lets through",
                                                   100 * light_through(O3_300, 100 * mm * DOBSON), "in 100")))
def thinner_ozone(mm=3.6):
    """1 is the ozone hole over the South Pole, 3 the mean of the world, 4.5 a thick layer in a northern spring."""
    return dict(x="ozone lost over Toronto in winter", xunit="per cent", y="sunlight at 300 nm", yunit="times as strong",
                line=[(p, stronger_at_300(p / 100, 100 * mm)) for p in linspace(0, 15, 31)],
                points=[(10.9, 1.9)], source="WMO Scientific Assessment of Ozone Depletion 1994, chapter 9 (winter 1992-93)")


# --- stock-and-flow -------------------------------------------------------------------------------------------------------------
@law("stock-and-flow")
def store(inflow, stay, after=inf, first=0.0):
    """What is in a store: things coming in per unit of time, mean stay in the same unit. Solves dM/dt = Z - M/tau from 'first'
    at time nought. Without 'after' it is the store at rest, inflow times stay (Little 1961)."""
    rest = inflow * stay
    return rest + (first - rest) * exp(-after / stay)


@check("stock-and-flow")
def state_prisons():
    # 551,875 admissions to state prisons in 2018 with a sentence of more than one year (BJS, Prisoners in 2018, table 8);
    # those first released in 2018 had served 2.7 years on average (BJS, Time Served in State Prison, 2018, table 1).
    return store(551875, 2.7)


@curve("stock-and-flow", turn=dict(name="people sent in each year", unit="thousand", values=(200, 350, 551.875, 700, 900), start=551.875,
                                   tell=lambda sent: ("people held, when the mean stay is 2.7 years", store(1000 * sent, 2.7), "")))
def by_stay(sent=551.875):
    return dict(x="mean stay", xunit="years", y="people in state prisons at rest", yunit="millions",
                line=[(t, store(1000 * sent, t) / 1e6) for t in linspace(0.1, 4.0, 40)],
                points=[(2.7, 1.2505)], source="BJS: Prisoners in 2018 (yearend 2018); Time Served in State Prison, 2018 (mean stay)")
