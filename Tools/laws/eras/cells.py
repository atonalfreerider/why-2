"""Cells: how they copy, feed, hold steady and change."""
from core import *


# --- doubling -----------------------------------------------------------------------------------------------------------

@law("cell-doubling")
def cells_after(n0, t, T):
    """Cells after a time t, from n0 cells, when each divides once in every time T (t and T in the same unit)."""
    return n0 * 2 ** (t / T)


@check("cell-doubling")
def fly_egg():
    return cells_after(1, 13, 1)          # thirteen rounds of division of one fertilised fly egg


@curve("cell-doubling")
def doubling():
    return dict(x="rounds of division", xunit="rounds", y="nuclei or cells", yunit="count", logy=True,
                line=[(n, cells_after(1, n, 1)) for n in linspace(0, 13, 27)],
                points=[(13, 6000)], source="Zalokar and Erk 1976, as entered in BioNumbers 106463")


# --- Monod --------------------------------------------------------------------------------------------------------------

@law("monod")
def monod_rate(s, mumax, ks):
    """Growth rate (per hour) at a food level s; mumax per hour, ks in the unit of s."""
    return mumax * s / (ks + s)


# Monod's own E. coli (strain H, 37 C, batch), fitted by Monod; as listed by Kovárová-Kovar and Egli 1998, table 2
MONOD_MUMAX, MONOD_KS = 0.94, 4000.0      # per hour; micrograms of glucose per litre


@check("monod")
def half_rate_sugar():
    return solve(lambda s: monod_rate(s, MONOD_MUMAX, MONOD_KS) - MONOD_MUMAX / 2, 1e-3, 1e6)


@curve("monod")
def monod_curve():
    return dict(x="glucose", xunit="µg/L", y="growth rate", yunit="per hour", logx=True,
                line=[(s, monod_rate(s, MONOD_MUMAX, MONOD_KS)) for s in logspace(1, 1e6, 61)])


# --- logistic yeast -----------------------------------------------------------------------------------------------------

# Carlson 1913, yeast in a flask, one figure per hour from hour 0 (the units are those of the printed table), as reprinted by Pearl
CARLSON = [9.6, 18.3, 29.0, 47.2, 71.1, 119.1, 174.6, 257.3, 350.7, 441.0, 513.3, 559.7, 594.8, 629.4, 640.8, 651.1, 655.9, 659.6, 661.8]


@law("logistic-yeast")
def logistic(t, K, r, t0):
    """Amount at time t for a ceiling K, early growth rate r, and half-way time t0."""
    return K / (1 + exp(-r * (t - t0)))


def fit_logistic(hours):
    """Least squares on the first hours only, by stepping each number up and down with ever smaller steps."""
    def cost(p):
        return sum((logistic(t, *p) - CARLSON[t]) ** 2 for t in range(hours))
    p, step = [600.0, 0.55, 8.0], [100.0, 0.1, 1.0]
    best = cost(p)
    for _ in range(600):
        moved = False
        for i in range(3):
            for sign in (1, -1):
                q = list(p)
                q[i] += sign * step[i]
                v = cost(q)
                if v < best:
                    p, best, moved = q, v, True
                    break
        if not moved:
            step = [s / 2 for s in step]
            if step[1] < 1e-7:
                break
    return p


@check("logistic-yeast")
def hour_eighteen():
    return logistic(18, *fit_logistic(10))      # hours 0 to 9 only are used to set K, r and t0


@curve("logistic-yeast")
def yeast():
    K, r, t0 = fit_logistic(10)
    return dict(x="time", xunit="hours", y="yeast", yunit="units of Carlson's table",
                line=[(t, logistic(t, K, r, t0)) for t in linspace(0, 18, 73)],
                points=[(t, v) for t, v in enumerate(CARLSON)], source="Carlson 1913 as reprinted by Pearl (line fitted to hours 0 to 9 only)")


# --- Michaelis-Menten ---------------------------------------------------------------------------------------------------

@law("michaelis-menten")
def turnover(s, kcat, km):
    """Turnovers a second of one enzyme molecule at substrate level s (same unit as km)."""
    return kcat * s / (km + s)


KCAT, KM = 740.0, 380.0      # per second and micromolar: beta-galactosidase in bulk, fitted by English and others 2006


@check("michaelis-menten")
def one_molecule_flat_out():
    return turnover(1e9, KCAT, KM)


@curve("michaelis-menten")
def saturation():
    return dict(x="substrate", xunit="µM", y="turnovers a second per enzyme", yunit="per s", logx=True,
                line=[(s, turnover(s, KCAT, KM)) for s in logspace(3, 1e5, 60)])


# --- buffer -------------------------------------------------------------------------------------------------------------

@law("ph-buffer")
def buffer_ph(pka, base, acid):
    """Henderson-Hasselbalch, with amounts in place of activities (mol per kg or per litre)."""
    return pka + log10(base / acid)


PKA2 = 7.198                 # phosphoric acid, second step, 25 C, at no salt: Goldberg, Kishore and Lennen 2002


@check("ph-buffer")
def nist_phosphate():
    return buffer_ph(PKA2, 0.025, 0.025)      # 0.025 mol/kg of each of the two phosphates


@curve("ph-buffer")
def titration():
    return dict(x="share in the base form", xunit="of 1", y="pH", yunit="pH",
                line=[(f, buffer_ph(PKA2, f, 1 - f)) for f in linspace(0.01, 0.99, 99)],
                points=[(0.5, 6.864)], source="NIST certificate SRM 186g, phosphate buffer at 25 C")


# --- pH and growth ------------------------------------------------------------------------------------------------------

@law("ph-growth")
def ph_rate(ph, top, low, best, high):
    """Rosso's curve: growth rate at a pH, from the top rate and the lowest, best and highest pH."""
    if not low < ph < high:
        return 0.0
    a = (ph - low) * (ph - high)
    return top * a / (a - (ph - best) ** 2)


ECOLI_PH = (4.00, 6.49, 8.98)     # E. coli O26, fitted to growth rates by Pinon and others 2004


@check("ph-growth")
def highest_ph():
    # the highest pH at which the fitted curve still gives growth
    return solve(lambda p: 1 if ph_rate(p, 1.0, *ECOLI_PH) > 0 else -1, 7.0, 11.0, 60)


@curve("ph-growth")
def ph_curve():
    return dict(x="pH outside the cell", xunit="pH", y="growth, as a share of the best", yunit="of 1",
                line=[(p, ph_rate(p, 1.0, *ECOLI_PH)) for p in linspace(3.5, 9.5, 121)])


# --- homeostasis --------------------------------------------------------------------------------------------------------

@law("homeostasis")
def adapt(y0, stimulus, k, t_end, n=2000):
    """A cell whose output is y = u - stimulus, and where u adds up the error: du/dt = k (y0 - y).
    Starts at rest with no stimulus; gives the output at t_end after the stimulus is switched on."""
    u = march(lambda t, x: [k * (y0 - (x[0] - stimulus))], [y0], 0.0, t_end, n)[-1][1][0]
    return u - stimulus


@check("homeostasis")
def tumbling_before_over_after():
    # tumbling rate without the food, over the rate long after it is added (the way Alon and others 1999 divide)
    return adapt(1.0, 0.0, 1.0, 20.0) / adapt(1.0, 0.6, 1.0, 20.0)


@curve("homeostasis")
def step_response():
    # time in units of the adaptation time 1/k; the stimulus comes on at time 1
    line = [(t, 1.0) for t in linspace(0, 0.99, 12)]
    line += [(1 + t, adapt(1.0, 0.6, 1.0, t, 200) if t else 0.4) for t in linspace(0, 7, 71)]
    return dict(x="time", xunit="adaptation times", y="tumbling, as a share of rest", yunit="of 1", line=line)


# --- diffusion ----------------------------------------------------------------------------------------------------------

@law("diffusion-time")
def wander_time(x, D, n=3):
    """Seconds until the mean square distance of a wanderer is x squared, in n directions; x in m, D in m^2/s."""
    return x ** 2 / (2 * n * D)


def stokes_einstein(r, T, eta):
    """D (m^2/s) of a ball of radius r (m) in a liquid of viscosity eta (Pa s) at T (K)."""
    return kB * T / (6 * pi * eta * r)


@check("diffusion-time")
def dead_bacterium_drift():
    volume = 1.4e-18                          # m^3, E. coli, as used by Jepson and others 2013 (from an earlier paper)
    r = (3 * volume / (4 * pi)) ** (1 / 3)    # a ball of the same volume
    return stokes_einstein(r, 295.15, 0.955e-3) * 1e12     # water at 22 C; in square micrometres a second


@curve("diffusion-time")
def time_to_go():
    D = stokes_einstein(2.5e-9, 310.15, 0.69e-3)     # a ball of radius 2.5 nm (a small protein) in water at 37 C
    return dict(x="distance", xunit="µm", y="time", yunit="s", logx=True, logy=True,
                line=[(x, wander_time(x * 1e-6, D)) for x in logspace(0.1, 1e6, 60)])


# --- surface and volume -------------------------------------------------------------------------------------------------

@law("surface-volume")
def surface_per_volume(r):
    """Surface over volume (1/m) of a ball of radius r (m)."""
    return 3 / r


@check("surface-volume")
def power_exponent():
    # if a cell's power is set by its surface, B grows as V to this power: found from two balls, one twice as wide
    def surface(r):
        return surface_per_volume(r) * 4 / 3 * pi * r ** 3
    return log(surface(2.0) / surface(1.0)) / log(2.0 ** 3)


@curve("surface-volume")
def shrinking_share():
    return dict(x="radius of the cell", xunit="µm", y="surface per volume", yunit="per µm", logx=True, logy=True,
                line=[(r, surface_per_volume(r)) for r in logspace(0.1, 1000, 41)])


# --- Nernst -------------------------------------------------------------------------------------------------------------

@law("nernst")
def nernst(c_out, c_in, T, z=1):
    """Volts inside minus outside at which an ion of charge z is at rest; T in kelvin."""
    return R * T / (z * F) * log(c_out / c_in)


@check("nernst")
def millivolts_per_tenfold():
    T = 273.15 + 22.0        # room temperature, 21 to 23 C
    return 1000 * (nernst(10.0, 140.0, T) - nernst(1.0, 140.0, T))


@curve("nernst")
def potassium():
    return dict(x="potassium outside", xunit="mM", y="resting voltage for potassium", yunit="mV", logx=True,
                line=[(k, 1000 * nernst(k, 140.0, 310.15)) for k in logspace(1, 200, 40)])


# --- growth law ---------------------------------------------------------------------------------------------------------

KAPPA_T, R_ZERO = 4.5, 0.087     # g protein per g RNA per hour; g RNA per g protein: fitted by Scott and others 2010, table S1

# the data of that table S1 (the line was fitted to them): growth rate per hour, RNA over protein
SCOTT = [(0.40, 0.177), (0.57, 0.230), (0.71, 0.224), (1.00, 0.287), (1.31, 0.414), (1.58, 0.466), (0.38, 0.189), (0.60, 0.224),
         (1.04, 0.295), (1.46, 0.421), (1.73, 0.469), (0.42, 0.200), (0.69, 0.255), (1.04, 0.331), (1.39, 0.391), (1.73, 0.471)]


@law("growth-law")
def rna_over_protein(rate, kappa=KAPPA_T, r0=R_ZERO):
    """RNA over protein (g/g) of a bacterium growing at this rate (per hour)."""
    return r0 + rate / kappa


@check("growth-law")
def slow_chemostat():
    return rna_over_protein(0.09)


@curve("growth-law")
def ribosomes():
    return dict(x="growth rate", xunit="per hour", y="RNA over protein", yunit="g per g",
                line=[(x, rna_over_protein(x)) for x in linspace(0, 1.8, 37)],
                points=SCOTT + [(0.09, 0.16)], source="Scott and others 2010, table S1 (used for the line); at 0.09 per hour, Li and others 2018")


# --- Luria and Delbrück -------------------------------------------------------------------------------------------------

@law("luria-delbruck")
def mutants(m, nmax):
    """Chances of 0, 1, ... nmax resistant cells in a culture with m mutations on average (Lea and Coulson's form)."""
    p = [exp(-m)]
    for n in range(1, nmax + 1):
        p.append(m / n * sum(p[j] / (n - j + 1) for j in range(n)))
    return p


# experiment 23 of Luria and Delbrück 1943, table 3: 87 cultures
CULTURES, WITH_NONE = 87, 29
SINGLES = [29, 17, 4, 3, 3, 2]          # cultures with 0, 1, 2, 3, 4, 5 resistant bacteria


@check("luria-delbruck")
def cultures_with_one():
    m = -log(WITH_NONE / CULTURES)      # set from the cultures with none
    return CULTURES * mutants(m, 1)[1]


@curve("luria-delbruck")
def jackpot():
    m = -log(WITH_NONE / CULTURES)
    return dict(x="resistant bacteria in a culture", xunit="count", y="cultures of 87", yunit="count", logy=True,
                line=[(n, CULTURES * p) for n, p in enumerate(mutants(m, 20))],
                points=list(enumerate(SINGLES)), source="Luria and Delbrück 1943, table 3, experiment 23")


# --- energy per gene ----------------------------------------------------------------------------------------------------

@law("endosymbiosis-energy")
def power_per_gene(watts_per_gram, grams, genes):
    """Watts a cell has for each of its genes."""
    return watts_per_gram * grams / genes


@check("endosymbiosis-energy")
def eukaryote_over_bacterium():
    # Lane 2011, mean cells: protozoa 0.06 W/g, 40 100 pg, 20 000 genes; bacteria 0.19 W/g, 2.6 pg, 5 000 genes
    return power_per_gene(0.06, 40100e-12, 20000) / power_per_gene(0.19, 2.6e-12, 5000)
