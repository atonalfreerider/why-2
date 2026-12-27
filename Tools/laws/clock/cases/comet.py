"""Halley's comet, run backward: when did it come before, back to 240 BC?

t = the number of the return counted back from that of 1986 (1 = 1910, 29 = 240 BC); x = days before the return of 1986."""
import json
import math
import pathlib

import numpy as np

from clock import law

HERE = pathlib.Path(__file__).resolve().parent
AU = 1.495978707e11                                   # m
J2000 = 2451545.0

SOURCES = [
    dict(what="dates of the earlier returns (orbits SAO/-239 to SAO/1910) and the orbit of 1986 (solution 75)", source="NASA/JPL Horizons",
         url="https://ssd.jpl.nasa.gov/horizons/", licence="public domain (US government)", read="2026-12-27"),
    dict(what="the planets' ellipses, 3000 BC to 3000 AD (Tables 2a and 2b)", source="JPL, Approximate positions of the planets",
         url="https://ssd.jpl.nasa.gov/planets/approx_pos.html", licence="public domain (US government)", read="2026-12-27"),
    dict(what="GM of the Sun and the planets (DE440)", source="JPL, astrodynamic parameters", url="https://ssd.jpl.nasa.gov/astro_par.html",
         licence="public domain (US government)", read="2026-12-27"),
    dict(what="only to compare: 22 of the dates, and how far they lie from those seen in China (Table 5)",
         source="Yeomans and Kiang 1981, Mon. Not. R. astr. Soc. 197, 633", url="https://articles.adsabs.harvard.edu/pdf/1981MNRAS.197..633Y",
         licence="numbers from a paper's table (facts)", read="2026-12-27")]
CHANGES = [
    dict(what="x counts from the passage itself, 9.459 February 1986, as the plan says. A first version counted from 8.474 February: that is the day "
              "in the ellipse of January 1968 (the epoch of JPL's solution 75), before the planets had pulled for 18 years more",
         why="found in the check; the miss of 'gravity' stays the same, those of the guesses change by about 1 day of 1,200 to 1,500", seen_score=True),
    dict(what="the planets run on JPL's ellipses with slow changes and are not themselves reckoned step by step",
         why="the plan does not say where they stand; with JPL's full places (DE441) the miss is 64 days instead of 65", seen_score=False)]
NOTE = ("The dates of 1531 and before are themselves a reckoning with Newton's pull and a push by the gas (from the sightings of 1607 to 1759, set "
        "right by Chinese records of 837, 374 and 141). They lie 2 days on average, at most 9, from the days seen in China, so a miss of 65 days is "
        "the law's. Back to 837 it comes from the gas left out: tried in the check with its push and JPL's full places of the planets, the miss is at "
        "most 2.3 days. In April of 837 the comet passed close by the Earth, and one return earlier even that fuller reckoning is 35 days off. "
        "The orbit of 1986 was fitted to sightings of 1835 to 1994; the returns of 1835 and 1910 are known at the first clock.")


def data():
    d = json.loads((HERE / "data/comet.json").read_text(encoding="utf-8"))
    return {"main": [(0, 0.0)] + [(k, round(d["passage"] - r["tp"], 3)) for k, r in enumerate(d["returns"], 1)]}


# ---------------------------------------------------------------- the reckoning, once at import. It sees only the orbit and day of 1986 and the planets.

def read_start():
    d = json.loads((HERE / "data/comet.json").read_text(encoding="utf-8"))
    return d["passage"], d["start"], d["planets"], d["gm"]


def planet_places(el, days):
    """Heliocentric ecliptic J2000 places (au) of one planet at the Julian days, by JPL's ellipses with slow changes."""
    T = (days - J2000) / 36525
    a, e, inc, L, peri, node = (el["at"][i] + el["rate"][i] * T for i in range(6))
    b, c, s, f = el["extra"]
    M = np.radians((L - peri + b * T**2 + c * np.cos(np.radians(f * T)) + s * np.sin(np.radians(f * T)) + 180) % 360 - 180)
    E = M + e * np.sin(M)
    for _ in range(6):
        E -= (E - e * np.sin(E) - M) / (1 - e * np.cos(E))
    x, y = a * (np.cos(E) - e), a * np.sqrt(1 - e * e) * np.sin(E)
    w, O, I = np.radians(peri - node), np.radians(node), np.radians(inc)
    return np.stack([(np.cos(w) * np.cos(O) - np.sin(w) * np.sin(O) * np.cos(I)) * x + (-np.sin(w) * np.cos(O) - np.cos(w) * np.sin(O) * np.cos(I)) * y,
                     (np.cos(w) * np.sin(O) + np.sin(w) * np.cos(O) * np.cos(I)) * x + (-np.sin(w) * np.sin(O) + np.cos(w) * np.cos(O) * np.cos(I)) * y,
                     np.sin(w) * np.sin(I) * x + np.cos(w) * np.sin(I) * y], axis=1)


def first_state(start, mu):
    """Place and speed of the comet at the epoch of the orbit of 1986."""
    e, q = start["EC"], start["QR"]
    a = q / (1 - e)
    n = math.sqrt(mu / a**3)
    M = n * (start["EPOCH"] - start["TP"])
    M = (M + math.pi) % (2 * math.pi) - math.pi
    E = math.pi if M > 0 else -math.pi
    for _ in range(60):
        E -= (E - e * math.sin(E) - M) / (1 - e * math.cos(E))
    b = a * math.sqrt(1 - e * e)
    rate = n / (1 - e * math.cos(E))
    flat = [(a * (math.cos(E) - e), b * math.sin(E)), (-a * math.sin(E) * rate, b * math.cos(E) * rate)]
    w, O, I = (math.radians(start[k]) for k in ("W", "OM", "IN"))
    cw, sw, cO, sO, cI, sI = math.cos(w), math.sin(w), math.cos(O), math.sin(O), math.cos(I), math.sin(I)
    return [c for x, y in flat for c in ((cw * cO - sw * sO * cI) * x + (-sw * cO - cw * sO * cI) * y,
                                         (cw * sO + sw * cO * cI) * x + (-sw * sO + cw * cO * cI) * y, sw * sI * x + cw * sI * y)]


GRID_FROM, GRID_TO = 1590000.0, 2440010.0             # Julian days, one place a day for each planet


def grid():
    passage, start, planets, gm = read_start()
    days = np.arange(GRID_FROM, GRID_TO, 1.0)
    places = np.stack([planet_places(el, days) for el in planets.values()], axis=1)
    k = 86400.0**2 / AU**3 * 1e9                      # km^3/s^2 to au^3/day^2
    return passage, start, memoryview(places.ravel()), [gm[p] * k for p in planets], gm["Sun"] * k


def reckon(start, places, mass, sun, fine=1.0, returns=29):
    """Backward from the orbit of 1986 by Runge-Kutta steps of fourth order: the Julian days of the earlier passages nearest the Sun.

    A step is `fine` times the least of 4 days, the distance from the Sun to the power 1.5 (in days) and 5 days for each au to the next planet."""
    count = len(mass)
    wide = 3 * count
    near = [9.0]

    def pull(t, x, y, z):
        u = t - GRID_FROM
        i = int(u + 0.5)
        p = u - i                                     # a parabola through the three days around
        lo, mid, hi = p * (p - 1) / 2, 1 - p * p, p * (p + 1) / 2
        r2 = x * x + y * y + z * z
        f = sun / (r2 * math.sqrt(r2))
        ax, ay, az = -f * x, -f * y, -f * z
        least = 1e9
        j = i * wide
        for n in range(count):
            px = lo * places[j - wide] + mid * places[j] + hi * places[j + wide]
            py = lo * places[j - wide + 1] + mid * places[j + 1] + hi * places[j + wide + 1]
            pz = lo * places[j - wide + 2] + mid * places[j + 2] + hi * places[j + wide + 2]
            dx, dy, dz = x - px, y - py, z - pz
            d2 = dx * dx + dy * dy + dz * dz
            least = min(least, d2)
            d3 = d2 * math.sqrt(d2)
            p2 = px * px + py * py + pz * pz
            p3 = p2 * math.sqrt(p2)
            g = mass[n]
            ax -= g * (dx / d3 + px / p3)
            ay -= g * (dy / d3 + py / p3)
            az -= g * (dz / d3 + pz / p3)
            j += 3
        near[0] = math.sqrt(least)
        return ax, ay, az

    x, y, z, vx, vy, vz = first_state(start, sun)
    t = start["EPOCH"]
    out, before = [], x * vx + y * vy + z * vz
    while len(out) < returns:
        ax, ay, az = pull(t, x, y, z)
        r = math.sqrt(x * x + y * y + z * z)
        h = -fine * min(4.0, r * math.sqrt(r), 5.0 * near[0])
        half = h / 2
        bx, by, bz = pull(t + half, x + half * vx, y + half * vy, z + half * vz)
        ux, uy, uz = vx + half * ax, vy + half * ay, vz + half * az
        cx, cy, cz = pull(t + half, x + half * ux, y + half * uy, z + half * uz)
        wx, wy, wz = vx + half * bx, vy + half * by, vz + half * bz
        dx, dy, dz = pull(t + h, x + h * wx, y + h * wy, z + h * wz)
        sx, sy, sz = vx + h * cx, vy + h * cy, vz + h * cz
        x += h / 6 * (vx + 2 * ux + 2 * wx + sx)
        y += h / 6 * (vy + 2 * uy + 2 * wy + sy)
        z += h / 6 * (vz + 2 * uz + 2 * wz + sz)
        vx += h / 6 * (ax + 2 * bx + 2 * cx + dx)
        vy += h / 6 * (ay + 2 * by + 2 * cy + dy)
        vz += h / 6 * (az + 2 * bz + 2 * cz + dz)
        t += h
        now = x * vx + y * vy + z * vz
        # running backward, "away from the Sun" turns into "towards it" at the nearest point
        if before > 0 >= now and x * x + y * y + z * z < 4:
            out.append(t - h * now / (now - before))
        before = now
    return out


PASSAGE, START, PLACES, MASS, SUN = grid()
RECKONED = reckon(START, PLACES, MASS, SUN)
SAID = [0.0] + [PASSAGE - t for t in RECKONED]        # days before the passage of 1986 (known at every clock: it is t = 0), by return


@law("gravity")
def gravity(known, to):
    return SAID[int(round(to))]


@law("last-three")
def last_three(known, to):
    back = known.main[-4:]
    (t0, x0), (t1, x1) = back[0], back[-1]
    return x1 + (x1 - x0) / (t1 - t0) * (to - known.clock)
