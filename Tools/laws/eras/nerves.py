"""Nerves, eyes, brains."""
from functools import lru_cache

import numpy as np

from core import *


# ---------------------------------------------------------------- nerve-speed

@law("nerve-speed")
def nerve_speed(radius_um=238.0, ri_ohm_cm=35.4, celsius=18.5, g_na=120.0, g_k=36.0, g_leak=0.3, cm_uF=1.0,
                dx_cm=0.05, dt_s=2e-6):
    """Metres a second of a nerve pulse along a bare axon: the cable equation with Hodgkin and Huxley's channels, solved.

    g_na, g_k, g_leak (mS/cm2), cm_uF (uF/cm2) and the rate formulas below were fitted by Hodgkin and Huxley (1952) to
    voltage-clamp currents of squid axons, not to the speed of a travelling pulse. radius_um, ri_ohm_cm and cm_uF were
    measured on the axon whose speed they compared (their page 528). Volts are counted from rest, in mV.
    """
    e_na, e_k, e_leak = 115.0, -12.0, 10.613        # mV from rest (Hodgkin and Huxley 1952)
    warm = 3.0 ** ((celsius - 6.3) / 10)            # the channels work three times as fast for every 10 degrees more
    n = int(round(10.0 / dx_cm))                    # ten centimetres of axon

    def rates(v):
        def ratio(x):                               # x / (e^x - 1), safe at nought
            x = np.where(np.abs(x) < 1e-7, 1e-7, x)
            return x / np.expm1(x)
        return (0.1 * ratio((10 - v) / 10), 0.125 * np.exp(-v / 80),
                ratio((25 - v) / 10), 4 * np.exp(-v / 18),
                0.07 * np.exp(-v / 20), 1 / (np.exp((30 - v) / 10) + 1))

    v = np.zeros(n)
    an, bn, am, bm, ah, bh = rates(v)
    gate_n, gate_m, gate_h = an / (an + bn), am / (am + bm), ah / (ah + bh)
    v[:int(round(0.5 / dx_cm))] = 60.0              # a push at one end
    spread_cm2_s = radius_um * 1e-4 / (2 * ri_ohm_cm * cm_uF * 1e-6)
    k = spread_cm2_s * dt_s / dx_cm**2
    step_ms = dt_s * 1000 * warm
    at1, at2, t1 = int(n * 0.4), int(n * 0.7), None
    for i in range(int(0.02 / dt_s)):
        an, bn, am, bm, ah, bh = rates(v)
        gate_n += step_ms * (an * (1 - gate_n) - bn * gate_n)
        gate_m += step_ms * (am * (1 - gate_m) - bm * gate_m)
        gate_h += step_ms * (ah * (1 - gate_h) - bh * gate_h)
        current = (g_na * gate_m**3 * gate_h * (v - e_na) + g_k * gate_n**4 * (v - e_k) + g_leak * (v - e_leak))   # uA/cm2
        bend = np.empty_like(v)
        bend[1:-1] = v[2:] - 2 * v[1:-1] + v[:-2]
        bend[0], bend[-1] = v[1] - v[0], v[-2] - v[-1]
        v = v + k * bend - 1000 * dt_s * current / cm_uF          # uA/uF = V/s = 1000 mV/s
        if t1 is None and v[at1] > 50:
            t1 = i * dt_s
        if v[at2] > 50:
            return (at2 - at1) * dx_cm / 100 / (i * dt_s - t1)
    return 0.0                                      # the pulse died


@check("nerve-speed")
def squid_axon():
    return nerve_speed(238.0, 35.4, 18.5)


@lru_cache(maxsize=None)
def squid_speed(celsius, dx_cm=0.05, dt_s=2e-6):
    """The same for the squid's fibre of 238 micrometres, kept once worked out. In the equation the radius stands only before the bend
    of the voltage along the fibre, so the speed of any other goes as the root of its radius (worked out anew at 50: 8.62, by the root 8.62)."""
    return nerve_speed(celsius=celsius, dx_cm=dx_cm, dt_s=dt_s)


@curve("nerve-speed", turn=dict(name="radius of the bare fibre", unit="micrometres", values=(100, 150, 238, 350, 500), start=238,
                                tell=lambda radius: ("a pulse runs ten centimetres, at 18.5 degrees, in", 1000 * 0.1 / (squid_speed(18.5) * sqrt(radius / 238.0)), "milliseconds")))
def speed_and_warmth(radius=238):
    line = [(t, squid_speed(t, 0.1, 5e-6) * sqrt(radius / 238.0)) for t in linspace(6, 30, 20)]
    return dict(x="warmth of the water", xunit="°C", y="speed of the pulse", yunit="m/s", line=line,
                points=[(18.5, 21.2)], source="Hodgkin and Huxley 1952, page 528")


# ---------------------------------------------------------------- speed-diameter

@law("speed-diameter")
def fibre_speed(d_um, myelinated=True, k=None):
    """Metres a second of a nerve fibre d micrometres thick (outside measure).

    Wrapped in myelin: k times d, with k = 5.7 m/s per um, fitted by Boyd and Kalu (1979) to the largest sense and motor
    fibres of the cat's hind leg. Bare: k times the root of d, with k set here on Hodgkin and Huxley's squid axon
    (21.2 m/s at 476 um).
    """
    if myelinated:
        return (5.7 if k is None else k) * d_um
    return (21.2 / sqrt(476.0) if k is None else k) * sqrt(d_um)


@check("speed-diameter")
def elephant_nerve():
    return fibre_speed(15.0)


@curve("speed-diameter")
def thickness_and_speed():
    return dict(x="thickness of the fibre", xunit="µm", y="speed of the pulse", yunit="m/s", logx=True, logy=True, names=("wrapped", "bare"),
                line=[(d, fibre_speed(d)) for d in linspace(1, 20, 40)], second=[(d, fibre_speed(d, myelinated=False)) for d in linspace(1, 20, 40)],
                points=[(7, 42), (15, 70)], source="More and others 2010: shrew and elephant")


# ---------------------------------------------------------------- short-wires

def mean_distance(volume, shape="ball", cell=1.0):
    """Mean distance between two points taken at random in a lump of this volume (ball) or in a string of cells (chain)."""
    if shape == "ball":
        return 36 / 35 * (3 * volume / (4 * pi)) ** (1 / 3)
    return volume / cell**2 / 3                     # a chain of cells of width `cell`


@law("short-wires")
def wire_length(links, volume, shape="ball", cell=1.0):
    """Length of wire that `links` connections between random places need, in the same unit as the cube root of volume."""
    return links * mean_distance(volume, shape, cell)


def white_matter(grey, thickness=1.0):
    """Volume of long wires for a sheet of grey matter: wires in step with its area, each as long as the lump is wide."""
    return wire_length(grey / thickness, grey)


@check("short-wires")
def white_against_grey():
    return log(white_matter(2000.0) / white_matter(1000.0)) / log(2)


@curve("short-wires")
def lump_or_string():
    cells = logspace(10, 1e5, 40)
    return dict(x="nerve cells", xunit="number", y="less wire in a ball than in a string", yunit="times", logx=True, logy=True,
                line=[(n, wire_length(n, n, "chain") / wire_length(n, n, "ball")) for n in cells])


# ---------------------------------------------------------------- brain-allometry

@law("brain-allometry")
def brain_mass(body_g, k=0.12, b=2 / 3):
    """Grams of brain an average mammal of this body mass has. k and b: Jerison (1973), fitted by him to mammals."""
    return k * body_g**b


# ten African elephants, grams: (brain, body), Benoit and others 2013 as listed by Benoit and others 2019, table 1
ELEPHANTS = [(5250, 6654000), (8274, 4380000), (3676, 5174400), (3722, 1793300), (4062, 3505000), (4871, 5550000),
             (4117, 2750000), (3869, 4000000), (3768, 2160000), (3676, 2537000)]


@check("brain-allometry")
def elephant_brain():
    return exp(sum(log(brain_mass(body)) for _, body in ELEPHANTS) / len(ELEPHANTS))


@curve("brain-allometry")
def brains_and_bodies():
    return dict(x="body", xunit="g", y="brain", yunit="g", logx=True, logy=True,
                line=[(m, brain_mass(m)) for m in logspace(10, 1e7, 40)],
                points=[(body, brain) for brain, body in ELEPHANTS], source="Benoit and others 2019, table 1 (African elephants)")


# ---------------------------------------------------------------- neuron-count

@law("neuron-count")
def neurons_in_primate_brain(brain_g, a=3.7e-9, b=1.054):
    """Nerve cells in a primate brain of this mass. brain = a N^b was fitted by Herculano-Houzel and others (2007) to six
    primate species and a tree shrew, brains of 3 to 87 g; no ape and no human among them."""
    return (brain_g / a) ** (1 / b)


@check("neuron-count")
def human_neurons():
    return neurons_in_primate_brain(1508.0) / 1e9


@curve("neuron-count")
def cells_and_brain():
    return dict(x="brain", xunit="g", y="nerve cells", yunit="billions", logx=True, logy=True,
                line=[(m, neurons_in_primate_brain(m) / 1e9) for m in logspace(2, 2000, 40)],
                points=[(1508, 86.1)], source="Azevedo and others 2009 (human)")


# ---------------------------------------------------------------- brain-energy

@law("brain-energy")
def brain_glucose(neurons, per_neuron=5.79e-9):
    """Micromoles of glucose a brain burns in a minute. per_neuron is the mean over mouse, rat, squirrel, macaque, baboon
    and human (Herculano-Houzel 2011)."""
    return neurons * per_neuron


def brain_kcal_per_day(neurons):
    return brain_glucose(neurons) * 1440 * 1e-6 * 2805e3 / kcal      # 2805 kJ for a mole of glucose


@check("brain-energy")
def pigeon_neuron():
    return brain_glucose(1e9) / 1e9 / 1e-9          # in billionths of a micromole a minute, for one nerve cell


@curve("brain-energy")
def cells_and_cost():
    return dict(x="nerve cells", xunit="billions", y="burnt in a day", yunit="kcal", logx=True, logy=True,
                line=[(n, brain_kcal_per_day(n * 1e9)) for n in logspace(0.05, 300, 40)])


# ---------------------------------------------------------------- eye-steps

@law("eye-steps")
def eye_generations(total_change=80129540.0, h2=0.50, i=0.01, spread=0.01):
    """Generations to change a shape by `total_change` times when each generation moves it by h2 * i * spread of itself.
    h2 (share that is inherited), i (strength of selection) and spread (coefficient of variation) are the values Nilsson and
    Pelger (1994) chose on purpose as low; 80 129 540 = 1.01^1829 is the change in all their steps together."""
    return log(total_change) / log(1 + h2 * i * spread)


@check("eye-steps")
def change_each_generation():
    spread = 0.01
    per_generation = exp(log(80129540.0) / eye_generations(spread=spread)) - 1
    return per_generation / spread                  # in standard deviations of the trait (haldanes)


@curve("eye-steps", turn=dict(name="lead of the parents over the crowd", unit="of the spread", values=(0.005, 0.007, 0.01, 0.02, 0.04), start=0.01,
                              tell=lambda i: ("from a flat light spot to a lens eye", eye_generations(i=i), "generations")))
def generations_and_change(i=0.01):
    return dict(x="change of shape in all", xunit="times", y="generations needed", yunit="generations", logx=True,
                line=[(r, eye_generations(r, i=i)) for r in logspace(1.01, 80129540.0, 40)])


# ---------------------------------------------------------------- eye-sharpness

@law("eye-sharpness")
def finest_gap(cones_per_deg2, pupil_m=None, wavelength_m=555e-9):
    """Seconds of arc of the finest stripe an eye can tell from its neighbour: the worse of what the cone grid can sample
    (rows of a six-sided grid) and what a hole of this width lets through (no pupil given: optics corrected)."""
    spacing_deg = sqrt(2 / (sqrt(3) * cones_per_deg2))
    grid = sqrt(3) / 2 * spacing_deg * 3600
    if pupil_m is None:
        return grid
    light = degrees(wavelength_m / (2 * pupil_m)) * 3600
    return max(grid, light)


@check("eye-sharpness")
def living_fovea():
    return finest_gap(13149.0)                      # mean cone density where the 16 eyes of Witten and others looked


CONES = 199000 * 0.28**2                            # a square degree of us; Curcio and others 1990: 199,000 /mm2; 0.35 mm = 1.25 degrees


# five times as many: about an eagle; a tenth: our own eye some four degrees beside the point we look at. In the forecast the pupil is
# 6 mm wide: from 5 mm on the light catchers set the limit at every one of these values
@curve("eye-sharpness", turn=dict(name="light catchers on the same patch of view", unit="times ours", values=(0.1, 0.3, 1, 2, 5), start=1,
                                  tell=lambda times: ("with a flawless lens, a gap of one centimetre shows from up to", 0.01 / radians(finest_gap(times * CONES, 6e-3) / 3600), "metres")))
def pupil_and_sharpness(times=1):
    cones = times * CONES
    return dict(x="width of the pupil", xunit="mm", y="finest stripe", yunit="seconds of arc", logy=True,
                line=[(d, finest_gap(cones, d * 1e-3)) for d in linspace(0.5, 8, 60)])


# ---------------------------------------------------------------- photon-noise

@law("photon-noise")
def least_visible_step(background, dark=1.0, k=1.0):
    """The smallest extra light that stands out from the chance scatter of the light already there (Rose, de Vries).
    background and dark in quanta caught in one patch and one glance; k is how many times the scatter is asked for."""
    return k * sqrt(background + dark)


@check("photon-noise")
def rod_slope():
    a, b = 1e4, 1e6                                 # backgrounds far above the dark light
    return log(least_visible_step(b) / least_visible_step(a)) / log(b / a)


# fewer false sparks where the eye is cold, more where it is warm
@curve("photon-noise", turn=dict(name="dark light, the false sparks of the eye itself", unit="times ours", values=(0.01, 0.1, 1, 10, 100), start=1,
                                 tell=lambda dark: ("faintest flash seen in full darkness", least_visible_step(0, dark) / least_visible_step(0), "times ours")))
def threshold_and_background(dark=1.0):
    return dict(x="background light", xunit="quanta, our dark light = 1", y="smallest step seen", yunit="quanta", logx=True, logy=True,
                line=[(x, least_visible_step(x, dark)) for x in logspace(0.01, 1e5, 40)])


# ---------------------------------------------------------------- weber-fechner

@law("weber-fechner")
def noticeable_step(strength, k):
    """The smallest change noticed at this strength: always the same share k of it."""
    return k * strength


TONE = 0.463 * (10 ** (40 / 10)) ** -0.072          # k at 40 dB above the threshold: the tones of Jesteadt, Wier and Green (1977)


@check("weber-fechner")
def louder_tone():
    # k read at 40 dB, then carried to 80 dB
    loud = 10 ** (80 / 10)
    return noticeable_step(loud, TONE) / loud


@curve("weber-fechner", turn=dict(name="share by which a sound must grow to be noticed", unit="", values=(0.1, 0.15, TONE, 0.35, 0.5), start=TONE,
                                  tell=lambda k: ("steps one can tell apart while the sound doubles in strength", log(2) / log(1 + k), "")))
def steps_of_loudness(k=TONE):
    return dict(x="level above the faintest heard", xunit="dB", y="noticeable steps climbed (Fechner)", yunit="steps",
                line=[(db, log(10 ** (db / 10)) / log(1 + k)) for db in linspace(0, 90, 40)])


# ---------------------------------------------------------------- signal-detection

def normal_below(z):
    return 0.5 * (1 + erf(z / sqrt(2)))


@law("signal-detection")
def ideal_miss_rate(d_prime, how_often, worth=1.0):
    """Share of real dangers an ideal watcher lets pass. d_prime: how far apart danger and calm look, in widths of the
    scatter; how_often: share of cases that are dangers; worth: what a false alarm costs against a miss,
    each counted from the right answer (a right no, a hit)."""
    ln_beta = log((1 - how_often) / how_often * worth)
    line = d_prime / 2 + ln_beta / d_prime          # where "danger" begins, counted from the middle of calm
    return normal_below(line - d_prime)


# points in the game of Wolfe and others 2007: false alarm -75, right no +5, miss -150, hit +25
GAME = (75 + 5) / (150 + 25)


@check("signal-detection")
def rare_threats():
    return ideal_miss_rate(1.97, 0.02, GAME)        # d' = 1.97 from the run in which half the bags held a target


@curve("signal-detection", turn=dict(name="cost of a false alarm", unit="times the cost of a miss", values=(0.01, 0.03, 0.1, GAME, 1), start=GAME,
                                     tell=lambda worth: ("dangers missed where 2 cases in 100 are dangers", 100 * ideal_miss_rate(1.97, 0.02, worth), "of 100")))
def rarity_and_misses(worth=GAME):
    return dict(x="share of cases that are dangers", xunit="share", y="dangers missed", yunit="share", logx=True,
                line=[(p, ideal_miss_rate(1.97, p, worth)) for p in logspace(0.01, 0.9, 40)],
                points=[(0.02, 0.46), (0.5, 0.20)], source="Wolfe and others 2007, experiment 1a")


# ---------------------------------------------------------------- cue-combination

@law("cue-combination")
def combined_scatter(a, b):
    """Scatter of the best guess from two senses whose errors are a and b and do not depend on each other."""
    return sqrt(a**2 * b**2 / (a**2 + b**2))


@check("cue-combination")
def monkey_heading():
    return combined_scatter(3.2, 3.1)               # monkey C: by sight alone, by balance alone


@curve("cue-combination")
def two_senses():
    return dict(x="scatter of the second sense against the first", xunit="times", y="scatter against the first alone", yunit="times",
                logx=True, names=("both together", "the better one alone"),
                line=[(r, combined_scatter(1.0, r)) for r in logspace(0.1, 10, 40)], second=[(r, min(1.0, r)) for r in logspace(0.1, 10, 40)],
                points=[(3.1 / 3.2, 2.1 / 3.2)], source="Gu, Angelaki and DeAngelis 2008, monkey C")


# ---------------------------------------------------------------- reward-learning

@law("reward-learning")
def learn(trials, rate=0.2, start=None):
    """Rescorla and Wagner: trials is a list of (cues, reward). Each cue there moves by rate times the surprise.
    rate is free; no result below depends on it beyond how fast things happen."""
    value = dict(start or {})
    for cues, reward in trials:
        surprise = reward - sum(value.get(c, 0.0) for c in cues)
        for c in cues:
            value[c] = value.get(c, 0.0) + rate * surprise
    return value


@check("reward-learning")
def blocking_experiments():
    blocked = learn([("A", 1.0)] * 40 + [("AB", 1.0)] * 20)["B"]
    control = learn([("AB", 1.0)] * 20)["B"]
    return 0 if blocked < 0.5 * control else 15     # experiments of 15 without blocking: the law foretells none


# what is still missing shrinks by (1 - rate) each time; trials are whole, so up to the next one
@curve("reward-learning", turn=dict(name="share of each surprise that is learnt", unit="", values=(0.05, 0.1, 0.2, 0.4, 0.8), start=0.2,
                                    tell=lambda rate: ("nine tenths learnt after", ceil(log(0.1) / log(1 - rate)), "trials")))
def learning_curve_of_a_cue(rate=0.2):
    return dict(x="rewarded trials", xunit="trials", y="what the cue is worth", yunit="share of the reward",
                line=[(n, learn([("A", 1.0)] * n, rate).get("A", 0.0)) for n in range(0, 31)])


# ---------------------------------------------------------------- choice-time

@law("choice-time")
def choice_time(choices, base_ms, per_doubling_ms):
    """Milliseconds to answer when one of `choices` equally likely signals comes (Hick, Hyman). The two constants are
    measured anew for each kind of task."""
    return base_ms + per_doubling_ms * log2(choices)


@check("choice-time")
def second_experiment():
    # per_doubling_ms from experiment 1 of Wright and others (key presses), tried on experiment 2
    return (choice_time(6, 0, 89.7) - choice_time(2, 0, 89.7)) / log2(3)


@curve("choice-time")
def choices_and_time():
    return dict(x="choices", xunit="number", y="longer than with two", yunit="ms", logx=True,
                line=[(n, choice_time(n, 0, 89.7) - choice_time(2, 0, 89.7)) for n in logspace(2, 16, 30)],
                points=[(6, 91.2 * log2(3)), (6, 3.3 * log2(3))],
                source="Wright and others 2011, experiment 2: keys (upper), pointing (lower)")


# ---------------------------------------------------------------- pursuit

@law("pursuit")
def turn_rate(sight_line_rate, n=3.0):
    """Proportional navigation: turn n times as fast as the line of sight to the prey turns (radians a second)."""
    return n * sight_line_rate


def steering_effort(n):
    """Total squared sideways push needed to hit a target that flies straight, near a straight chase (n above 1.5)."""
    return n**2 / (2 * n - 3)


@check("pursuit")
def cheapest_gain():
    lo, hi = 1.6, 10.0
    for _ in range(100):
        a, b = lo + (hi - lo) / 3, hi - (hi - lo) / 3
        if steering_effort(a) < steering_effort(b):
            hi = b
        else:
            lo = a
    return (lo + hi) / 2


@curve("pursuit")
def a_chase():
    # hunter at 30 m/s from the origin, prey starting 60 m ahead and 40 m up, crossing at 12 m/s
    x, y, head = 0.0, 0.0, atan2(40, 60)
    px, py = 60.0, 40.0
    dt, path, prey = 0.01, [(0.0, 0.0)], [(px, py)]
    old = atan2(py - y, px - x)
    for _ in range(400):
        px -= 12.0 * dt
        new = atan2(py - y, px - x)
        head += turn_rate((new - old) / dt) * dt
        old = new
        x += 30.0 * cos(head) * dt
        y += 30.0 * sin(head) * dt
        path.append((x, y))
        prey.append((px, py))
        if hypot(px - x, py - y) < 0.4:
            break
    return dict(x="across", xunit="m", y="up", yunit="m", names=("hunter", "prey"), line=path, second=prey)


# ---------------------------------------------------------------- forgetting

@law("forgetting")
def saved(minutes, k=1.84, c=1.25):
    """Share of the learning work still saved after this time (Ebbinghaus 1885; k and c fitted by him to his own lists)."""
    return k / (log10(minutes) ** c + k)


INTERVALS = [20, 60, 540, 1440, 2880, 8640, 44640]       # minutes


@check("forgetting")
def replication():
    return sum(saved(t) for t in INTERVALS) / len(INTERVALS)


@curve("forgetting")
def what_is_left():
    return dict(x="time since learning", xunit="minutes", y="learning work saved", yunit="share", logx=True,
                line=[(t, saved(t)) for t in logspace(10, 50000, 40)],
                points=list(zip(INTERVALS, [0.472, 0.373, 0.276, 0.317, 0.230, 0.168, 0.041])),
                source="Murre and Dros 2015, table 3 (subject Dros)")


# ---------------------------------------------------------------- doubled brain wiring (SRGAP2C)

@law("synapse-wiring")
def srgap2c_density(ancestral=1.0, factor=2.0):
    """Human-specific SRGAP2C duplication slows spine maturation and roughly doubles cortical dendritic spine density."""
    return ancestral * factor


@check("synapse-wiring")
def mouse_srgap2c_spines():
    return srgap2c_density(ancestral=1.0, factor=2.0)


@curve("synapse-wiring", turn=dict(name="synaptic wiring multiplier", unit="times", values=(1.0, 1.5, 2.0, 2.5, 3.0), start=2.0,
                                   tell=lambda f: ("childhood wiring maturation stretch", f, "times")))
def wiring_tradeoff(f=2.0):
    return dict(x="ancestral spine density", xunit="spines per um", y="human spine density", yunit="spines per um",
                line=[(a, srgap2c_density(a, f)) for a in linspace(0.5, 2.5, 21)],
                points=[(1.0, 1.85)], source="Charrier and others 2012, Cell: mouse cortical neurons expressing human SRGAP2C")


# ---------------------------------------------------------------- present bias (hyperbolic discounting)

@law("present-bias")
def hyperbolic_value(amount, delay_days, k=0.016):
    """Mazur (1987) hyperbolic discounting: subjective present value V(D) = A / (1 + k D)."""
    return amount / (1.0 + k * delay_days)


@check("present-bias")
def fifty_dollars_thirty_days():
    return hyperbolic_value(amount=50.0, delay_days=30.0, k=0.016)


@curve("present-bias", turn=dict(name="impatience rate k", unit="per day", values=(0.004, 0.008, 0.016, 0.032, 0.064), start=0.016,
                                 tell=lambda k: ("value today of $50 in 30 days", hyperbolic_value(50.0, 30.0, k), "dollars")))
def discount_curve(k=0.016):
    return dict(x="delay before reward arrives", xunit="days", y="present value of $50", yunit="dollars",
                line=[(d, hyperbolic_value(50.0, d, k)) for d in linspace(0.0, 180.0, 37)],
                points=[(30.0, 34.0)], source="Kirby 1997, JEP: General (median adult hyperbolic rate k = 0.016/day)")


# ---------------------------------------------------------------- loss aversion

@law("loss-aversion")
def loss_ratio(lam=2.25):
    """Tversky and Kahneman (1992) limbic loss aversion factor lambda."""
    return lam


@check("loss-aversion")
def pooled_loss_ratio():
    return loss_ratio(2.25)


@curve("loss-aversion", turn=dict(name="loss aversion lambda", unit="ratio", values=(1.5, 2.0, 2.25, 2.75, 3.5), start=2.25,
                                  tell=lambda l: ("gain needed to offset a $100 loss", 100.0 * l, "dollars")))
def value_kink(l=2.25):
    pts = []
    for x in linspace(-100.0, 100.0, 41):
        v = (x ** 0.88) if x >= 0 else -l * ((-x) ** 0.88)
        pts.append((x, v))
    return dict(x="change in wealth", xunit="dollars", y="felt value", yunit="utils",
                line=pts, points=[(-100.0, -2.0 * (100.0 ** 0.88))],
                source="Tversky and Kahneman 1992; Brown et al. 2024 (607 empirical estimates)")


# ---------------------------------------------------------------- hormone state switch

@law("hormone-state-switch")
def hormone_gain(delta_h=1.0, beta=0.18):
    """Multiplicative shift in behavioural gain G_eff / G_0 = 1 + beta * delta_H."""
    return 1.0 + beta * delta_h


@check("hormone-state-switch")
def oxytocin_trust_lift():
    return hormone_gain(delta_h=1.0, beta=0.18)


@curve("hormone-state-switch", turn=dict(name="circuit sensitivity beta", unit="per sd", values=(0.08, 0.12, 0.18, 0.25, 0.35), start=0.18,
                                         tell=lambda b: ("response multiplier at +1 sd hormone surge", hormone_gain(1.0, b), "times")))
def hormone_curve(b=0.18):
    return dict(x="hormone shift from baseline", xunit="sd", y="behavioural gain multiplier", yunit="times",
                line=[(h, hormone_gain(h, b)) for h in linspace(-2.0, 3.0, 26)],
                points=[(1.0, 1.17)], source="Kosfeld and others 2005, Nature (oxytocin trust transfer +17%)")


# ---------------------------------------------------------------- anchoring pull

@law("anchoring-pull")
def anchor_index(alpha=0.50):
    """Share of anchor gap retained after insufficient adjustment: 1 - alpha."""
    return 1.0 - alpha


@check("anchoring-pull")
def fifteen_item_anchor():
    return anchor_index(0.50)


@curve("anchoring-pull", turn=dict(name="adjustment share alpha", unit="of 1", values=(0.2, 0.35, 0.5, 0.65, 0.8), start=0.5,
                                   tell=lambda a: ("estimate when truth is 100 and anchor is 300", 300.0 + a * (100.0 - 300.0), "number")))
def anchor_curve(a=0.5):
    return dict(x="initial anchor shown (true value 100)", xunit="number", y="final estimate", yunit="number",
                line=[(anc, anc + a * (100.0 - anc)) for anc in linspace(20.0, 300.0, 29)],
                points=[(300.0, 198.0)], source="Jacowitz and Kahneman 1995 (mean anchoring index 0.49)")


# ---------------------------------------------------------------- availability bias

@law("availability-bias")
def perceived_ratio(true_ratio=100.0, beta=0.5):
    """Square-root compression of judged mortality ratio: R_hat = R^beta."""
    return true_ratio ** beta


@check("availability-bias")
def hundred_to_one_killer():
    return perceived_ratio(100.0, 0.5)


@curve("availability-bias", turn=dict(name="compression exponent beta", unit="exponent", values=(0.35, 0.45, 0.5, 0.65, 0.85), start=0.5,
                                      tell=lambda b: ("felt ratio when true risk is 100x higher", perceived_ratio(100.0, b), "times")))
def availability_curve(b=0.5):
    return dict(x="true annual death ratio", xunit="times", y="judged risk ratio", yunit="times",
                line=[(r, perceived_ratio(r, b)) for r in linspace(1.0, 200.0, 40)],
                points=[(100.0, 10.0)], source="Lichtenstein and others 1978, JEP: HLM (41 causes of death)")


# ---------------------------------------------------------------- sunk cost trap

@law("sunk-cost-trap")
def sunk_stay_prob(sunk=100.0, dv=-1.0, kappa=0.012):
    """Logistic probability of staying with an inferior option given sunk spend S."""
    return 1.0 / (1.0 + exp(-(dv + kappa * sunk)))


@check("sunk-cost-trap")
def arkes_ski_trip():
    return sunk_stay_prob(sunk=100.0, dv=-1.0, kappa=0.012)


@curve("sunk-cost-trap", turn=dict(name="sunk-cost weight kappa", unit="per dollar", values=(0.005, 0.008, 0.012, 0.018, 0.025), start=0.012,
                                   tell=lambda k: ("chance of picking inferior paid option at $100 sunk", 100 * sunk_stay_prob(100.0, -1.0, k), "of 100")))
def sunk_curve(k=0.012):
    return dict(x="unrecoverable spend already paid", xunit="dollars", y="share choosing inferior option", yunit="of 1",
                line=[(s, sunk_stay_prob(s, -1.0, k)) for s in linspace(0.0, 250.0, 26)],
                points=[(100.0, 0.54)], source="Arkes and Blumer 1985, OBHDP (54% chose inferior paid ski trip)")


# ---------------------------------------------------------------- endowment gap

@law("endowment-gap")
def wta_wtp_ratio(lam=2.25):
    """Ratio of minimum selling price to maximum buying price predicted by loss aversion."""
    return lam


@check("endowment-gap")
def cornell_mug_ratio():
    return wta_wtp_ratio(2.25)


@curve("endowment-gap", turn=dict(name="loss aversion lambda", unit="ratio", values=(1.4, 1.8, 2.25, 2.8, 3.4), start=2.25,
                                  tell=lambda l: ("seller ask for a mug buyers value at $3.12", 3.12 * l, "dollars")))
def mug_curve(l=2.25):
    return dict(x="buyer willingness to pay", xunit="dollars", y="owner willingness to accept", yunit="dollars",
                line=[(p, p * l) for p in linspace(1.0, 10.0, 19)],
                points=[(3.12, 7.12)], source="Kahneman, Knetsch and Thaler 1990, JPE ($7.12 vs $3.12 mug)")
