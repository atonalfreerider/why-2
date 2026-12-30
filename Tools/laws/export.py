#!/usr/bin/env python3
"""Writes Assets/Resources/Data/laws/laws.json: the book of laws as the app reads it (order S24, package A).

    python3 Tools/laws/export.py           writes it
    python3 Tools/laws/export.py --check   says whether what lies there is what would be written

Every check is worked out anew (check.py). The numbers for the screen are written here, once, as text. The formula pictures are
drawn by plates.py, which has to run first when a formula has changed. What the font of the app cannot draw as one sign (most
raised and lowered ones) is written as TextMeshPro's <sup> and <sub>. How a law did when the clock was set back is read from clocks.json:
run clock/export.py first when that has changed.
"""
import importlib.util
import json
import math
import os
import re
import sys
import unicodedata
from decimal import ROUND_HALF_UP, Decimal

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import check  # noqa: E402
import core  # noqa: E402
import along  # noqa: E402
import links  # noqa: E402
import plan  # noqa: E402
import plates  # noqa: E402
import shapes  # noqa: E402
import shown  # noqa: E402
import tex  # noqa: E402

OUT = os.path.join(plates.DATA, "laws.json")
CLOCKS = os.path.join(plates.DATA, "clocks.json")
FONT = os.path.join(HERE, "..", "..", "Assets", "TextMesh Pro", "Fonts", "LiberationSans.ttf")
TIERS = ("matter", "life", "mind")

LINKED = "on a scale from 0, no link, to 1, in step"

# The unit as the book writes it -> (what the number is multiplied by, the unit in plain words). Units not named here stand as they are.
UNITS = {
    "microseconds": (1, "millionths of a second"), "1e-12 seconds per second": (1, "trillionths of a second each second"),
    "eV": (1, "electronvolts"), "cm^-1": (1.239842e-4, "electronvolts"), "MeV": (1, "million electronvolts"), "J/(mol K)": (1, "joules per mole and kelvin"),
    "GHz": (1, "gigahertz"), "1 = not smaller": (1, ""), "pure number": (1, ""), "(a pure number)": (1, ""), "1e-10 per photon": (1e-10, "per particle of light"),
    "fm": (1, "femtometres"), "m/s": (1, "metres a second"), "1e-16": (1, "parts in 10<sup>16</sup>"), "ratio": (1, ""),
    "share of mass": (1, "of the mass"), "per 100,000": (1, "per 100,000 hydrogen nuclei"), "per 1e10": (1, "per ten billion hydrogen nuclei"),
    "z": (1, ""), "D_M / r_d": (1, "ripple lengths"), "thousand million years": (1, "billion years"), "K": (1, "kelvin"),
    "km/s/Mpc": (1, "km a second per Mpc"), "q0": (1, ""), "S8": (1, ""), "power": (1, ""), "10^14 solar masses": (1e14, "times the Sun's mass"),
    "10^12 solar masses": (1e12, "times the Sun's mass"), "km/s": (1, "km a second"),
    "solar masses per pc² per billion years": (1, "Suns' mass per square parsec in a billion years"),
    "solar masses per year per Mpc³": (1, "Suns' mass a year in each cubic megaparsec"), "million solar masses": (1e6, "times the Sun's mass"),
    "solar masses": (1, "times the Sun's mass"), "milliarcseconds": (1, "thousandths of a second of arc"),
    "10^10 per cm² per second": (1e10, "neutrinos per cm² each second"), "solar luminosities": (1, "times the Sun's light"), "exponent": (1, ""),
    "10^31 watts": (1e31, "watts"), "solar radii": (1, "times the Sun's radius"), "10^46 joules": (1e46, "joules"),
    "microarcseconds": (1, "millionths of a second of arc"), "AU": (1, "times the Earth-Sun distance"), "Suns": (1, "times the Sun's brightness"),
    "kJ/mol": (1, "kilojoules per mole"), "million atoms per cm2 and s": (1e6, "atoms per cm² each second"), "million years": (1e6, "years"),
    "m per root Myr": (1, "metres per root of a million years"), "per cent per K": (1, "per cent per degree"), "mm per year": (1, "mm a year"),
    "µg/L": (1, "micrograms a litre"), "per second": (1, "times a second"), "µm²/s": (1, "square micrometres a second"),
    "mV": (1, "millivolts"), "g RNA per g protein": (1, "grams of RNA per gram of protein"), "per billion sites per year": (1, "changes per billion sites a year"),
    "µm": (1, "micrometres"), "g": (1, "grams"), "billion": (1e9, ""), "10⁻⁹ µmol": (1, "billionths of a micromole"),
    "haldanes": (1, "spreads of the trait per generation"), "ms": (1, "milliseconds"), "none": (1, ""), "shared / joint": (1, "of the shared space"),
    "correlation": (1, LINKED), "correlation (Fisher z)": (1, LINKED), "correlation of logs": (1, LINKED), "of 1": (100, "in 100"), "share": (100, "in 100"),
    "thousand parsecs": (3261.56, "light-years"), "heterozygosity": (1, "chance that two copies of a gene differ"),
    "Gini, 0 to 100": (1, "on the Gini scale (0 all have the same, 100 one has all)"), "units of the table": (1, "units of Carlson's table"), "% a year": (1, "per cent a year"),
    "billion US$": (1, "billion US dollars"), "% of variance": (1, "per cent of the differences"), "% rise of the price": (1, "per cent dearer"),
    "% of offers": (1, "per cent of offers"), "% more output": (1, "per cent more output"), "thousand firms": (1, "thousand firms"),
    "% of all net worth": (1, "per cent of all net worth"), "% in the year": (1, "per cent in the year"), "billion dollars": (1, "billion US dollars"),
    "% per %": (1, "per cent for each per cent"), "% rise": (1, "per cent rise"), "% of those funds": (1, "per cent of those funds"),
    "% of output": (1, "per cent of a year's output"), "share of career": (1, "of the way through a career"), "percent": (1, "per cent"), "before / after": (1, "times as often"), "kcal per day": (1, "kcal a day"),
    "elasticity": (1, ""), "slope": (1, ""), "billions of transistors": (1, "billion transistors"), "kT per erased bit": (1, "times kT per erased bit"),
    "GFlop/s per watt": (1, "billion operations a second per watt"), "10^26 operations": (1e26, "operations"),
    "ng/g": (1, "billionths of a gram per gram"), "mmol/l": (1, "millimoles a litre"), "flasks": (1, "flasks"),
    "protons": (1, "protons"), "of a million": (1, "of a million"), "in 10,000": (1, "in 10,000"),
    "per 100 glycine": (1, "per 100 glycine"), "millionths a minute": (1, "millionths a minute"),
    "reactions for each molecule": (1, "reactions for each molecule"), "for each star": (1, "for each star"),
    "million years (the oldest yet)": (1, "million years (the oldest yet)"),
}
UNIT_OF = {  # where one unit of the book stands for two things
    "greenhouse": (1, "degrees"), "neuron-count": (1e9, "nerve cells"), "doomsday-growth": (1e9, "people"),
    "ph-buffer": (1, "pH"), "ph-growth": (1, ""), "core-collapse": (1e46, "joules"), "career-steps": (1, "spread of the change in log pay"),
}

# A law that foretold nothing where something was found, or the other sign: said in words. {m} is the measured number.
NOTHING = {
    "coulomb": "right on it, within what could be measured",
    "bateman": "said there is no link, but there is one",
    "reward-learning": "said it would never fail to appear, it failed in all {m}",
    "moral-equilibrium": "said none would, yet {m} of 100 did",
    "hidden-knowledge": "said none would be taken, yet {m} in 100 were",
    "firm-boundary": "said none would, yet {m} of 100 do",
}
COUNTED = {"bursts", "verbs", "attempts", "boys", "studies", "nuclei", "cultures", "starts"}
OTHER_SIGN = {"task-automation": "said a fall, but hardly any change was seen"}
# numbers below zero: the words for "larger in size" and "smaller in size" than measured
BELOW_ZERO = {
    "einstein-field": ("too fast", "too slow"), "acceleration": ("too much speeding up", "too little speeding up"), "price-equation": ("too great a loss", "too small a loss"),
    "pace-of-life": ("too steep", "too flat"), "abundance-size": ("too steep", "too flat"), "size-number": ("too steep", "too flat"),
    "predator-prey-mass": ("too steep", "too flat"), "compounding-luck": ("too great a loss", "too small a loss"),
}
DIFFERENCE = {"ph-buffer": "pH units", "ph-growth": "pH units", "fossil-mirror": "degrees"}   # a share of such a scale means nothing

AXIS_UNITS = {"1e-10": "per ten billion", "1e-5": "per 100,000", "percent": "per cent", "%": "per cent", "percent a year": "per cent a year", "% a year": "per cent a year",
              "kcal per day": "kcal a day", "MeV": "million electronvolts", "GeV": "billion electronvolts", "AU": "times the Earth-Sun distance",
              "km/s": "km a second", "kpc": "thousand light-years", "fm": "femtometres", "mV": "millivolts", "mM": "millimoles a litre", "µM": "micromoles a litre",
              "ms": "milliseconds", "s": "seconds", "per s": "times a second", "pm": "picometres", "million K": "million kelvin",
              "GFlop/s per W": "billion operations a second per watt", "1/H": "growth times (1/H)", "Suns": "Suns", "0.0001 km/s pc": "ten-thousandths of a km a second times a parsec",
              "solar masses per pc^2 in a billion years": "solar masses per square parsec in a billion years"}
AXIS_UNITS.update(dict.fromkeys(("(a pure number)", "pure number", "MJy/sr", "of 1", "R0", "r", "b/c", "sd", "count", "number", "exponent", "q", "C/B",
                                 "investment", "share", "ratio"), ""))
FACTORS = {"kpc": 3.26}                                               # the ends of an axis, counted in the unit its words name
# the name of an axis, where the book's own says it wrongly: (law, x or y) -> (name, unit; None keeps the unit)
AXIS_NAMES = {(i, "x"): ("stretch of space since then, less one (z)", "") for i in ("recombination", "redshift-temperature", "sound-horizon")}
AXIS_NAMES.update({(i, "x"): ("stretch of space since the light left, less one (z)", "") for i in ("light-horizon", "time-stretch")})
AXIS_NAMES.update({("coup-risk", "x"): ("middle of the decade", ""), ("sound-horizon", "y"): ("distance in ripple lengths (D_M / r_d)", "")})
AXIS_ENDS = {("weak-ties", "x"): ("often", "rarely")}
AXIS_TIMES = {("gompertz-ageing", "y"): (100, "in 100")}
# a share is counted on the axis as the sentence below the picture counts it
AXIS_TIMES.update({(i, "y"): (100, "in 100") for i in ("helium-fraction", "ph-growth", "fixation", "drift-coalescent", "sex-cost-red-queen", "reciprocity")})
AXIS_TIMES.update({(i, "y"): (100, "of 100") for i in ("sex-ratio", "signal-detection", "tribal-copying", "empire-lifetime", "war-sizes", "moral-equilibrium")})
AXIS_TIMES.update({("signal-detection", "x"): (100, "in 100"), ("agent-bargain", "y"): (100, "per cent")})

# in this order: the longer words first
TIDY = [("ten thousand million million", "ten million billion"), ("tens of thousands of millions", "tens of billions"), ("thousands of millions", "billions"),
        ("million million", "trillion"), ("thousand million", "billion"), ("degrees C", "°C"), ("cm2", "cm²"), ("pc^2", "pc²"), ("cm^3", "cm³"), ("m^3", "m³"),
        (" (1 = yes)", ""), ("FLOP", "operations"), ("is e times higher", "is 2.7 times higher"), (", unit_size)", ")")]
SIGN_WORDS = [("⊙", "_sun"), ("☉", "_sun"), ("ℏ", "ħ"), ("∝", "in proportion to"), ("⅓", "1/3"), ("⅔", "2/3"), ("∇²", "Δ"), ("∇", "grad "), ("⟨", "‹"), ("⟩", "›"),
              ("ϵ", "ε")]

# ------------------------------------------------------------------------------------------------ words written by hand, where the book's own do not do on a card

QUESTIONS = {   # law -> (what is cut out of the question of the check, what stands there instead)
    "baryon-surplus": (", in ten-billionths", ""), "fusion-energy": (", in tens of billions", ""), "hamilton": ("rb - c", "rb − c"),
    "people-by-age": ("in 2020?", "in 2020 (newcomers left out)?"),
}
TEXTS = {       # law -> (field, what is cut out, what stands there instead)
    "fusion-energy": ("why_grade", "6.7 against 6.5 forecast from sunlight alone", "66.8 against 65.0 billion per cm² each second, forecast from sunlight alone"),
}
LINES = {
    "einstein-field": "G_{μν} + Λ g_{μν} = (8πG/c⁴) T_{μν}",
    "dirac-qed": "(i γ^μ D_μ − m) ψ = 0",
    "noether": "symmetry → ∂_μ j^μ = 0: something is kept",
    "strong-coupling": "α_s(Q²) ≈ 12π / ((33 − 2n_f) ln(Q²/Λ²))",
    "confinement": "V(r) = −(4/3) α_s ħc / r + σ r",
    "nuclear-binding": "B = a_V A − a_S A^⅔ − a_C Z(Z−1)/A^⅓ − a_A (N−Z)²/A + δ",
    "helium-fraction": "Y_p = 2 (n/p) / (1 + n/p)",
    "matter-radiation": "1 + z_eq = Ω_m / Ω_r",
    "sound-horizon": "r_s = ∫ c_s dz / H(z), from the drag epoch back",
    "structure-growth": "δ̈ + 2H δ̇ = 4πG ρ_m δ",
    "halo-numbers": "share grows as ν e^(−aν²/2) (1+(aν²)^−p), ν = 1.686/σ(M)",
    "jeans-mass": "λ_J = c_s √(π/Gρ); smaller clouds do not fall in",
    "cloud-collapse": "M = 1.18 c_s⁴ / √(G³ P)",
    "gamow-tunnel": "chance ≈ exp(−2/ħ ∫ √(2m(V−E)) dr)",
    "eddington-limit": "L = (4π G M m_p c / σ_T) × 2/(1+X)",
    "orbit-ice-ages": "P = 1,296,000 arc seconds / (p + s), in years",
    "warm-air-water": "e₂/e₁ = exp( L/R_v (1/T₁ − 1/T₂) )",
    "monod": "μ = μ_max S / (K_s + S)",
    "michaelis-menten": "v = k_cat S / (K_M + S)",
    "ph-buffer": "pH = pK_a + log₁₀([A⁻]/[HA])",
    "ph-growth": "μ = μ_opt (pH−a)(pH−b) / [(pH−a)(pH−b) − (pH−o)²]",
    "nernst": "E = (RT / zF) ln(c_out / c_in)",
    "endosymbiosis-energy": "ε = P_g M / N",
    "growth-law": "R/P = r₀ + λ / κ_t",
    "bateman": "β = cov(mates, young) / var(mates); usually steeper for males",
    "turing-pattern": "∂u/∂t = f + D_u Δu,  ∂v/∂t = g + D_v Δv",
    "competitive-exclusion": "R* = K m / (μ − m); lowest R* wins",
    "trophic-tenth": "production at step n = plants × 0.1^(n−1)",
    "epidemic": "ill in the end: z = 1 − exp(−R_0 z)",
    "species-area": "species = c × area^z",
    "abundance-size": "animals per area = c × weight^(-3/4)",
    "pace-of-life": "top growth rate = c × weight^(-1/4)",
    "metabolic-temperature": "B = b_0 M^(3/4) exp(−E / kT)",
    "diversity-recovery": "M = K exp(−ln(K/M_0) exp(−a t))",
    "human-share": "share(t) = 13 × (25/13)^((t-1910)/95) per 100",
    "life-history-pace": "years to grow up × death rate = a constant",
    "stability-complexity": "stable if σ √(S C) < d",
    "fixation": "u = (1 − e^(−4Nsp)) / (1 − e^(−4Ns)); s = 0: u = p",
    "speed-diameter": "wrapped: v ≈ 5.7 d ; bare: v grows as √d",
    "word-lifetime": "N = N₀ e^(−rt); half-life grows as √(how often used)",
    "firm-sizes": "N(≥ s) falls as s^(−1.06)",
    "network-value": "V grows as n²",
    "supply-demand": "p'/p = (1 − s)^(−1/(ε_s + ε_d))",
    "people-by-age": "those aged a, h years on = now × share surviving + newcomers",
}

# the five signs shown, where the first five of the book leave out what the law is made of; a pair or more is an entry written here
SHOWN_SIGNS = {
    "einstein-field": ["G_{μν}", "T_{μν}", "g_{μν}", "Λ", "G"],
    "planck-radiation": ["B_ν", "ν", "T", "h", "k"],
    "light-horizon": ["D", "a", "c", "t", "t'"],
    "gas-cooling": ["t_{cool}", "t_{ff}", "T", "n", "\\Lambda"],
    "nerve-speed": ["V", "a", "R_i", "g_k", "E_k"],
    "scaling-laws": ["L", "N", "D", "α", "β"],
    "time-temperature": ["t", "T", "k", "MeV", "g"],
    "gamow-tunnel": ["P", "V(r)", "E", "m", "\\hbar"],
    "nernst": ["E", "T", "z", "c", "F"],
    "quantum-wave": ["ψ", "H", "ħ", "i", "t"],
    "residual-strong-force": ["V", "g", "r", "R", "m_π"],
    "signal-detection": ["s", "n", "p", "c_f", "c_m"],
    "universe-models": ["Ψ", "h", "\\mathcal{D}g", "S_E", "ħ"],
    "sound-horizon": ["r_s", "c_s", "H", "z", "z_d"],
    "rotation-curve": ["v", "M(<r)", "r", "M_b", "v_f"],
    "arms-race": ["x", "y", "k", "a", "g"],
    "word-lifetime": ["N(t)", "N_0", "r", "T_{1/2}", "f"],
    "galaxy-merger": ["t", "a", "M", "e", "r"],
    "eddington-limit": [("L_{Edd}", "greatest steady light", "W"), "M", "m_p", "\\sigma_T", "X"],
    "nuclear-binding": ["B", "A", "Z", ("a_V, a_S, a_C, a_A", "weights for the bulk, the surface, the push of the protons and unequal numbers", "MeV"), "δ"],
    "hidden-knowledge": ["p", "Q", "β", ("γ, δ", "what a buyer gets from even the worst one, and more for each unit of quality", ""),
                         ("Pr( ), E[ ]", "the chance that, and the mean of", "")],
    "every-knob": ["\\mathrm{AIC}", "k", "L", "n", ("m_1, m_0", "typical miss on new cases, and on those that set the knobs", "")],
}
SIGN_KEYS = {("michaelis-menten", "kcat"): "k_cat", ("michaelis-menten", "KM"): "K_M", ("endosymbiosis-energy", "Pg"): "P_g", ("monod", "μmax"): "μ_max",
             ("monod", "Ks"): "K_s", ("ph-buffer", "pKa"): "pK_a", ("growth-law", "κt"): "κ_t", ("supply-demand", "εs"): "ε_s", ("supply-demand", "εd"): "ε_d",
             ("ph-growth", "μopt"): "μ_opt"}
MEANINGS = {("earnings-by-school", "b"): "gain in log pay per year of work (0.081)",
            ("earnings-by-school", "r"): "gain in log pay per year of school (0.107)"}
NOT_IN_FORMULA = {("adoption-curve", "m")}
NO_UNIT = {"1", "none", "of 1", "any", "any scale", "count", "number", "index", "exponent", "ratio", "share", "pure number", "name", "same", "several"}
CONSTANTS = ("speed of light", "strength of gravity", "Planck's constant", "Boltzmann's constant", "quantum of action")


def signs_of(i, symbols):
    """At most five signs, with what they mean and their unit, as the card shows them."""
    rows = [s for s in symbols if s[0] not in ("π", "\\pi") and (i, s[0]) not in NOT_IN_FORMULA
            and not (s[0] in ("e", "d") and re.search(r"2\.718|a small step", s[1]))]
    if i in SHOWN_SIGNS:
        have = {s[0]: s for s in symbols}
        rows = [list(k) if isinstance(k, tuple) else have[k] for k in SHOWN_SIGNS[i]]
    elif len(rows) > 5:
        rows = sorted(rows, key=lambda s: any(c in s[1] for c in CONSTANTS))     # constants of nature last
    units = {s[0]: s[2] for s in symbols}
    out = []
    for s, m, u in rows[:5]:
        if i == "logistic-yeast" and u == "same":
            u = units["N"]
        u = {"units of the table": "units of Carlson's table", "percent": "per cent"}.get(u, u)
        m = MEANINGS.get((i, s)) or re.sub(r"; the forecast function uses[^)]*", "", m)
        s = SIGN_KEYS.get((i, s), s)
        sign = screen(re.sub(r"_\{?\\odot\}?", "_{sun}", s).replace(" - ", " − "))
        out.append(dict(sign=re.sub(r"^([ΔΣδ]) ", r"\1", sign), means=screen(m.replace(" - ", " − ")), unit="" if u in NO_UNIT else screen(u)))
    return out


def line_of(i, line):
    """The line under the formula: ours where the book's does not do, with a true minus sign."""
    if i in LINES:
        line = LINES[i]
    line = re.sub(r"(?<![A-Za-z])-|-(?![A-Za-z])", "−", line)
    return screen(re.sub(r" +([,;])", r"\1", line))


SUPER = dict(zip("⁰¹²³⁴⁵⁶⁷⁸⁹⁻⁺⁽⁾ⁿⁱ", "0123456789−+()ni"))
SUB = dict(zip("₀₁₂₃₄₅₆₇₈₉₋₊₍₎ₐₑₒₓₕₖₗₘₙₚₛₜᵢᵣᵤᵥⱼ", "0123456789−+()aeoxhklmnpstiruvj"))
RAISED_IN_FONT = set("¹²³⁴⁵⁷⁸")


def font_signs():
    """The code points the app's font has (its cmap, format 4)."""
    d = open(FONT, "rb").read()
    u = lambda at, n=2: int.from_bytes(d[at:at + n], "big")
    cmap = next(u(20 + 16 * i, 4) for i in range(u(4)) if d[12 + 16 * i:16 + 16 * i] == b"cmap")
    out = set()
    for i in range(u(cmap + 2)):
        s = cmap + u(cmap + 8 + 8 * i, 4)
        if u(s) == 4:
            n = u(s + 6) // 2
            for k in range(n):
                out.update(range(u(s + 16 + 2 * n + 2 * k), u(s + 14 + 2 * k) + 1))
    return out


def screen(text, lowered=True):
    """A text of the book as the app can draw it: TeX signs to letters, raised and lowered ones to <sup> and <sub>.
    lowered=False for the names of sources, where an underscore belongs to a file's name."""
    text = re.sub(r"\b(\d+(?:\.\d+)?)e([+-]?\d+)\b", lambda m: ("" if m.group(1) == "1" else m.group(1) + " × ") + f"10^({int(m.group(2))})".replace("-", "−"), text)
    for a, b in TIDY:
        text = text.replace(a, b)
    text = re.sub(r"\b(\d{1,3}),(\d{3}) million\b", lambda m: f"{int(m.group(1) + m.group(2)) / 1000:g} billion", text)
    text = re.sub(r"(\d) C\b", r"\1 °C", text)
    text = re.sub(r"(?<![\w)])-(?=\d)", "−", text) if lowered else text
    if lowered:
        text = text.replace("√Myr", "√(million years)").replace("Myr", "million years").replace("CO2", "CO_2")
    text = re.sub(r"_?(?:\\star|[★⋆])", "_{*}", text)
    text = re.sub(r"\\(?:text|mathrm|mathcal)\s*\{([^{}]*)\}", r"\1", text)
    text = re.sub(r"\\([A-Za-z]+)", lambda m: tex.GREEK.get(m.group(1)) or tex.SIGNS.get(m.group(1)) or tex.LETTERS.get(m.group(1)) or m.group(0), text)
    for mark, over in (("dot", "\u0307"), ("bar", "\u0304"), ("hat", "\u0302")):
        text = re.sub(r"\\" + mark + r"\s*\{([^{}]*)\}", lambda m: unicodedata.normalize("NFC", m.group(1) + over), text)
    text = text.replace("^⅓", "<sup>1/3</sup>").replace("^⅔", "<sup>2/3</sup>")
    text = re.sub(r"\^(log[₀-₉]*\([^()]*\))", r"<sup>\1</sup>", text)          # x^log₂(1 − r): the whole of it is the power
    for a, b in SIGN_WORDS:
        text = text.replace(a, b)
    for mark, tag in (("_", "sub"), ("^", "sup")):
        if mark == "_" and not lowered:
            continue
        pattern = re.escape(mark) + r"(?:\{([^{}]*)\}|\(((?:[^()]|\([^()]*\))*)\)|([−-]?(?:\d+(?:\.\d+)?|[^\W\d_²³¹⁰⁴-⁹₀-₉]+)|\*))"
        for _ in range(2):                                             # e^(−S_E/ħ): one inside the other
            text = re.sub(pattern, lambda m: f"<{tag}>{next(g for g in m.groups() if g is not None)}</{tag}>", text)
    text = re.sub("[" + "".join(SUPER) + "]+", lambda m: m.group(0) if set(m.group(0)) <= RAISED_IN_FONT else "<sup>" + "".join(SUPER[c] for c in m.group(0)) + "</sup>", text)
    return re.sub("[" + "".join(SUB) + "]+", lambda m: "<sub>" + "".join(SUB[c] for c in m.group(0)) + "</sub>", text)


# ------------------------------------------------------------------------------------------------ numbers

WORDS = ((1e12, "trillion"), (1e9, "billion"), (1e6, "million"))


def rounded(x, digits):
    """x to so many figures, a half going up, as a Decimal that keeps its noughts."""
    d = Decimal(str(x))
    if not d:
        return d
    r = d.quantize(Decimal(1).scaleb(d.adjusted() - digits + 1), ROUND_HALF_UP)
    return d.quantize(Decimal(1).scaleb(r.adjusted() - digits + 1), ROUND_HALF_UP)


def plain(x, digits):
    """x to so many figures, thousands with commas."""
    r = rounded(x, digits)
    return f"{r:,.{max(0, -r.as_tuple().exponent)}f}".replace("-", "−")


def power(x, digits, e=None):
    """x as figures times a power of ten; e: the power, else its own."""
    e = rounded(x, digits).adjusted() if e is None else e
    return f"{plain(float(Decimal(str(x)).scaleb(-e)), digits)} × 10<sup>{e}</sup>".replace("-", "−")


def number(x, word=None, digits=3, powers=False):
    """A number for the screen. word: (size, name) of the word it is counted in, else chosen by its own size."""
    if x == 0:
        return "0"
    a = abs(x)
    if powers or a < 0.001 or a >= 1e15:
        return power(x, digits)
    word = word or next(((s, n) for s, n in WORDS if a >= s * 0.9995), None)
    return f"{plain(x / word[0], digits)} {word[1]}" if word else plain(x, digits)


def error_text(error, measured, word, e, digits=3):
    """The ± in the word or the power of ten of the measured number: two figures at most, no noughts at its end, and left out where it
    is below half of the last figure of the measured number."""
    size = 10.0 ** e if e is not None else word[0] if word else 1
    shown = rounded(measured / size, digits) if measured else None
    last = 10.0 ** shown.as_tuple().exponent if shown is not None else 0
    if not error or error / size < last / 2:
        return ""
    out = plain(error / size, 2)
    if "." in out:
        out = out.rstrip("0").rstrip(".")
    if e is not None:
        return f"{out} × 10<sup>{e}</sup>".replace("-", "−")
    return f"{out} {word[1]}" if word else out


def together(said, measured, error):
    """said, measured and error as text with the same figures, the same word and the same power of ten."""
    sizes = [abs(v) for v in (said, measured) if v]
    if all(v == round(v) and abs(v) < 10000 for v in (said, measured)):           # whole counts stay whole
        out = [f"{int(v):,}".replace("-", "−") for v in (said, measured)]
        last = error_text(error, 0, None, None) if error else ""
        return out[0], out[1], last
    if any(v < 0.001 or v >= 1e15 for v in sizes):
        e = rounded(min(sizes), 3).adjusted() if max(sizes) / min(sizes) < 1000 else None
        out = [power(v, 3, e) if v else "0" for v in (said, measured)]
        return out[0], out[1], error_text(error, measured, None, rounded(measured, 3).adjusted() if e is None else e)
    word = next(((s, n) for s, n in WORDS if sizes and min(sizes) >= s * 0.9995), None)
    size, digits = word[0] if word else 1, 3
    out = [number(v, word) for v in (said, measured)]
    while out[0] == out[1] and digits < 6 and (error or abs(said - measured) > 1e-9 * abs(measured)):     # alike to three figures: as many as show the gap, six at most
        finer = 10.0 ** (rounded(measured / size, digits + 1).as_tuple().exponent) * size
        if error and error > 10 * finer:                                                         # but none finer than the measuring
            break
        digits += 1
        out = [number(v, word, digits) for v in (said, measured)]
    return out[0], out[1], error_text(error, measured, word, None, digits)


def in_hundred(p, m):
    return max(1, round(100 * abs(abs(p) - abs(m)) / abs(m)))


def times(r):
    """A ratio, to two figures below a thousand: "2.4", "47", "410"."""
    if r < 1000:
        return f"{float(f'{r:.2g}'):g}"
    return number(r, digits=2 if r >= 1e6 else 3).replace(".0 ", " ")


def miss(i, p, m, scale=1, unit=""):
    """How far off, in words. p, m: the numbers as the book has them; scale, unit: as the card shows them."""
    if i == "horizon-entropy":
        return "right on it" if p == m else "it came out wrong"
    if p == 0 and m != 0:
        if i not in NOTHING:
            sys.exit(f"{i} foretold nothing: say it in words in NOTHING")
        return NOTHING[i].format(m=f"{m:g}")
    if m == 0:
        sys.exit(f"{i}: nothing was measured: say it in words")
    if p * m < 0:
        if i not in OTHER_SIGN:
            sys.exit(f"{i}: foretold the other sign: say it in words in OTHER_SIGN")
        return OTHER_SIGN[i]
    if abs(p - m) / abs(m) < 0.005:
        return "right on it"
    if i in DIFFERENCE:
        return f"{plain(abs(p - m), 2)} {DIFFERENCE[i]} too {'high' if p > m else 'low'}"
    more = abs(p) > abs(m)
    if m < 0 and i not in BELOW_ZERO:
        sys.exit(f"{i} is below zero: say in BELOW_ZERO what too much and too little are")
    high, low = BELOW_ZERO[i] if m < 0 else ("too high", "too low")
    ratio = abs(p / m) if more else abs(m / p)
    if i == "inflation":                                    # what is foretold is the small step away from 1
        return f"{in_hundred(1 - p, 1 - m)} in 100 too much tilt"
    if ratio < 1.95 and re.match(r"per cent|per 100$|per 100 |of 100|in 100|points of 100|on the Gini", unit):     # a share of a share says nothing
        apart = plain(abs(p - m) * scale, 2)
        if i == "compounding-luck":
            return f"the loss {apart} points {'too great' if more else 'too small'}"
        return f"{apart} points {high if more else low}"
    if ratio >= 1.95:
        return f"{times(ratio)} times {high if more else low}"
    return f"{in_hundred(p, m)} in 100 {high if more else low}"


def check_of(i, entry):
    c = entry.get("check")
    if c is None:
        return None
    p, m, e = core.CHECKS[i](), c["measured"], c.get("error") or 0
    scale, unit = UNIT_OF.get(i) or UNITS.get(c["unit"], (1, c["unit"]))
    if i == "horizon-entropy":
        said, measured, error = ("yes" if p else "no"), ("yes" if m else "no"), ""
    else:
        a, b = p * scale, m * scale
        if unit in COUNTED:                                  # there is no tenth of a burst
            a, b = float(Decimal(str(a)).quantize(Decimal(1), ROUND_HALF_UP)), float(Decimal(str(b)).quantize(Decimal(1), ROUND_HALF_UP))
        said, measured, error = together(a, b, e * scale)
    cut, put = QUESTIONS.get(i, ("", ""))
    if cut and cut not in c["question"]:
        sys.exit(f"{i}: its question has changed: see QUESTIONS")
    words = miss(i, p, m, scale, unit)
    # right on it, or within a tenth of what was measured: told from the two numbers, as the words may count in points
    near = words.startswith("right on it") or bool(p and m and p * m > 0 and abs(p - m) <= 0.1 * abs(m))
    return dict(question=screen(c["question"].replace(cut, put) if cut else c["question"]), said=said, measured=measured, error=error, unit=screen(unit), basis=c["basis"], fitted=bool(c["fitted"]),
                miss=words, near=near, source=screen(c["source"], lowered=False), url=c.get("url", ""))


# ------------------------------------------------------------------------------------------------ curves

def thin(rows, most):
    return rows if len(rows) <= most else [rows[round(k * (len(rows) - 1) / (most - 1))] for k in range(most)]


def bare_number(v):
    """A number a reader turns to, or that the law then says: three figures, no idle noughts."""
    if v == 0:
        return "0"
    if v == round(v) and abs(v) < 10000:
        return f"{int(v):,}".replace("-", "−")
    t = number(v) if abs(v) >= 1e6 or abs(v) < 0.001 else plain(v, 3)
    return re.sub(r"(\.\d*?)0+(?=\D|$)", lambda m: m.group(1).rstrip("."), t)


def one_of(unit):
    """The unit behind a single one: "1 Sun", not "1 Suns"."""
    return re.sub(r"^(Sun|Earth|deal|day|hour|year|month|round|trial|generation|gram|kilogram|metre|stripe|case|cent)s\b", r"\1", unit)


def said_of(v, unit):
    """What a law says for one value, as the card's sentence ends: "1,160 days", and for a single one "just as much" or "the same as ours"."""
    t = bare_number(v)
    if t != "1":
        return f"{t} {unit}".rstrip()
    if unit == "times":
        return "once"
    return re.sub(r"^1 times (?=as )", "just ", re.sub(r"^1 times (?!as )", "the same as ", f"1 {one_of(unit)}".rstrip()))


def ends_of(i, low, high, log, counted):
    """The two ends of an axis as text, both written the same way."""
    def bare(t):
        return re.sub(r"(\.\d*?)0+(?=\D|$)", lambda m: m.group(1).rstrip("."), t)

    def end(v):
        if counted:
            return str(math.floor(v + 1e-6))                  # 2026.87 is still in 2026
        if v == 0 or not log and abs(v) < min(1, (high - low) / 500):         # nought, or nought but for a remainder
            return "0"
        if v == round(v) and 1000 <= abs(v) < 10000:          # a whole count stays whole, as in the check: 8,192
            return f"{int(v):,}".replace("-", "−")
        if log or max(abs(low), abs(high)) >= 1e6:
            return bare(plain(v, 3) if 0.0001 <= abs(v) < 0.001 else number(v))
        if max(abs(low), abs(high)) < 0.001:
            return bare(number(v))
        if i == "light-cone" and v == high:                   # nothing goes at the speed of light: not rounded up to 1
            return bare(plain(v, 4))
        if abs(float(rounded(v, 3)) - v) <= (high - low) / 200:     # three figures, where they are fine enough for this axis
            return bare(plain(v, 3))
        step = Decimal(1).scaleb(math.floor(math.log10(high - low)) - 2)      # else to about a hundredth of the axis
        return bare(plain(float(Decimal(str(v)).quantize(step, ROUND_HALF_UP)), 12))

    out = [end(low), end(high)]
    if not counted and any("10<sup>" in t for t in out):
        # the other end too, unless it is an everyday number that is read at a glance
        out = [t if "10<sup>" not in t and 0.01 <= abs(v) < 1000 or t == "0" else re.sub(r"^1 × ", "", bare(power(v, 3))) for t, v in zip(out, (low, high))]
    return out


def wider(low, high, all_low, all_high, log):
    """The axis of a picture that can be turned: room for the other values, but the plain line keeps nearly half of it."""
    if log:
        low, high, all_low, all_high = (math.log10(v) for v in (low, high, all_low, all_high))
    span = high - low or abs(high) or 1
    a, b = max(all_low, low - 0.35 * span), min(all_high, high + 0.8 * span)
    return (10 ** a, 10 ** b) if log else (a, b)


def cut(i, rows):
    """The part of a line that lies in the picture (0..1 both ways); a line that leaves it ends at the edge."""
    pieces, piece = [], []
    inside = lambda p: -1e-9 <= p[0] <= 1 + 1e-9 and -1e-9 <= p[1] <= 1 + 1e-9
    for p, q in zip(rows, rows[1:]):
        t0, t1 = 0.0, 1.0
        for a, b in ((p[0], q[0]), (p[1], q[1])):
            d = b - a
            for edge, sign in ((0.0, 1), (1.0, -1)):
                gap = sign * (a - edge)                    # nought or more: inside this edge
                move = sign * d
                if abs(move) < 1e-15:
                    if gap < -1e-9:
                        t0, t1 = 1.0, 0.0
                elif move > 0:
                    t0 = max(t0, -gap / move)
                else:
                    t1 = min(t1, -gap / move)
        if t0 >= t1:
            continue
        at = lambda t: (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t)
        if piece and t0 <= 1e-9:
            piece.append(at(t1))
        else:
            piece = [at(t0), at(t1)]
            pieces.append(piece)
        if t1 < 1 - 1e-9:
            piece = []
    pieces = [p for p in pieces if len(p) > 1]
    if not pieces:
        sys.exit(f"{i}: with one of its values the line lies outside the picture: choose tamer values")
    if len(pieces) > 1:
        pieces.sort(key=lambda p: -sum(math.dist(a, b) for a, b in zip(p, p[1:])))
        rest = sum(math.dist(a, b) for q in pieces[1:] for a, b in zip(q, q[1:]))
        if rest > 0.1:
            sys.exit(f"{i}: with one of its values the line leaves the picture and comes back: choose tamer values")
    ups = [b[1] - a[1] for a, b in zip(rows, rows[1:]) if abs(b[1] - a[1]) > 1e-9]
    waves = sum(a * b < 0 for a, b in zip(ups, ups[1:]))
    return [[round(min(1, max(0, v)), 3) for v in p] for p in thin(pieces[0], 36 if waves < 3 else 110)]


def curve_of(i):
    if i not in core.CURVES:
        return None
    k, turn = core.CURVES[i](), core.TURNS.get(i)
    others = [core.CURVES[i](v) for v in turn["values"]] if turn else []
    line, points = thin(list(k["line"]), 48 if not k.get("second") else 110), thin(sorted(k.get("points") or []), 24)
    out, placed, scale = {}, [], []
    for axis, name in enumerate("xy"):
        log = bool(k.get("log" + name))
        every = [r[axis] for r in list(k["line"]) + list(k.get("second") or []) + list(k.get("points") or [])]
        low, high = min(every), max(every)
        if turn and axis == 1:
            turned = [r[1] for o in others for r in list(o["line"]) + list(o.get("second") or [])]
            low, high = wider(low, high, min(turned + every), max(turned + every), log)
        if axis == 1 and "ground" in k:
            low = k["ground"]
        scale.append((low, high, log))
        a, b = (math.log10(low), math.log10(high)) if log else (low, high)
        placed.append([[round(((math.log10(r[axis]) if log else r[axis]) - a) / (b - a or 1), 4) for r in rows] for rows in (line, points)])
        counted = k[name] in ("year", "decade from") or k[name + "unit"] == "year"
        title, unit = AXIS_NAMES.get((i, name), (k[name], None))
        unit = k[name + "unit"] if unit is None else unit
        times, unit = AXIS_TIMES.get((i, name), (FACTORS.get(unit, 1), unit))
        words = UNITS.get(unit)
        unit = AXIS_UNITS[unit] if unit in AXIS_UNITS else words[1] if words and words[0] == 1 else unit
        title, unit = screen(title), screen(unit)
        if unit and re.search(r"(?<!\w)" + re.escape(unit) + r"(?!\w)", title):     # the name says it already
            unit = ""
        ends = ends_of(i, low * times, high * times, log, counted)
        ends = AXIS_ENDS.get((i, name), ends)
        if (i, name) in AXIS_ENDS:
            unit = ""
        out[name], out[name + "unit"] = title, unit
        out[name + "from"], out[name + "to"], out["log" + name] = ends[0], ends[1], log
    out["line"] = [list(v) for v in zip(placed[0][0], placed[1][0])]
    out["points"] = [list(v) for v in zip(placed[0][1], placed[1][1])]

    def lay(rows):
        def at(v, axis):
            low, high, log = scale[axis]
            a, b = (math.log10(low), math.log10(high)) if log else (low, high)
            return ((math.log10(v) if log else v) - a) / (b - a or 1)
        return cut(i, [(at(x, 0), at(y, 1)) for x, y in rows if not (scale[0][2] and x <= 0 or scale[1][2] and y <= 0)])

    if k.get("second"):
        out["second"], out["names"] = lay(k["second"]), [screen(n) for n in k["names"]]
    if turn:
        tells = [turn["tell"](v) for v in turn["values"]]
        out["turn"] = dict(name=screen(turn["name"]), unit=screen(turn["unit"]), values=[bare_number(v) for v in turn["values"]], start=list(turn["values"]).index(turn["start"]),
                           what=screen(tells[0][0]), says=[said_of(n, screen(u)) for _, n, u in tells], lines=[lay(o["line"]) for o in others])
        if "1" in out["turn"]["values"] and one_of(out["turn"]["unit"]) != out["turn"]["unit"]:
            out["turn"]["one"] = one_of(out["turn"]["unit"])
        if any(o.get("second") for o in others):
            out["turn"]["seconds"] = [lay(o["second"]) for o in others]
        if i in shown.SEEK and points:
            out["turn"]["seek"] = True
    if i in shown.SEEK and not (turn and points):
        sys.exit(f"shown.SEEK: {i} has no number to turn, or nothing measured to look for")
    out["source"] = screen(k.get("source") or "", lowered=False)
    if k.get("guess"):          # the stones are estimates, not measured: the card says so
        out["guess"] = True
    return out


# ------------------------------------------------------------------------------------------------ the old clocks

def old_clocks():
    """How each law did when the clock was set back (Tools/laws/clock; "book" in clocks.json says which law of the book a voice was): the mean
    size of its misses, where that of the best simple guess is 100. "Nearer" and "farther" are as in clock/scores.py: by a tenth, or by three in
    a hundred where the question was a chance."""
    with open(CLOCKS, encoding="utf-8") as f:
        cases = json.load(f)["cases"]
    kinds = {c["id"]: c["kind"] for c in clock_plan().CASES}
    rows, itself = {}, set()
    for c in cases:
        near, far = (0.97, 1.03) if kinds[c["id"]] == "chance" else (0.90, 1.10)
        for v in c["laws"]:
            if "book" not in v or v["ratio"] is None:
                continue
            r = v["ratio"]
            if v["id"] == c["best_simple"]["id"]:
                itself.add(v["book"])
            rows.setdefault(v["book"], []).append(dict(clock=c["id"], name=c["name"], miss=max(1, round(100 * r)), how=-1 if r <= near else 0 if r <= far else 1))
    out = {}
    for i, found in rows.items():
        found.sort(key=lambda r: (r["miss"], r["clock"]))
        n, near, level = len(found), sum(r["how"] < 0 for r in found), sum(r["how"] == 0 for r in found)
        if i in itself:
            if n > 1:
                sys.exit(f"{i} is the simple guess in one clock and a law in another: say it in words")
            says = "Here this law is the simple guess itself. No other came nearer."
        elif n == 1:
            says = "It came nearer than the simple guess." if near else "It came about as near as the simple guess." if level else "The simple guess came nearer."
        elif not near:
            says = f"In none of {n} old clocks did it come clearly nearer than the simple guess."
        else:
            says = f"It came nearer than the simple guess in {f'{near} of' if near < n else 'both' if n == 2 else 'all'}{'' if n == 2 and near == n else f' {n}'} old clocks."
        out[i] = dict(says=says, rows=found)
    return out


def clock_plan():
    """clock/plan.py; there is a plan.py here too."""
    spec = importlib.util.spec_from_file_location("clock_plan", os.path.join(HERE, "clock", "plan.py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


# ------------------------------------------------------------------------------------------------ the whole

def build():
    eras = [(e, n, t) for e, n, t, _ in plan.ERAS if e not in plan.WAITING]
    entries, _, problems = check.run([e for e, _, _ in eras], quiet=True)
    if problems:
        sys.exit("check.py finds problems:\n  " + "\n  ".join(problems[:20]))
    if not os.path.exists(plates.TABLE):
        sys.exit("no formula pictures: run python3 Tools/laws/plates.py")
    table = json.load(open(plates.TABLE, encoding="utf-8"))
    for key, t in plates.formulas().items():
        if table["items"].get(key, {}).get("tex") != t:
            sys.exit(f"the picture of {key} is not of its formula any more: run python3 Tools/laws/plates.py")

    def rect(key):
        r = table["items"][key]
        return dict(picture=r["n"], x=r["x"], y=r["y"], w=r["w"], h=r["h"])

    tier_of = {x["id"]: t for e, _, t in eras for x in entries[e]}
    asked = {f: q for q, _, forms in shapes.QUESTIONS for f in forms}
    laws, clocks = [], old_clocks()
    for era, _, tier in eras:
        for x in entries[era]:
            i = x["id"]
            kin = []
            for f in x["forms"][:1]:  # only the shape the card names
                for t, other in zip(TIERS, shown.KIN[f]):
                    if t != tier and other in tier_of and other != i and other not in kin:
                        kin.append(other)
            starts = x["starts"]
            if i in TEXTS:
                field, cut, put = TEXTS[i]
                if cut not in x[field]:
                    sys.exit(f"{i}: its {field} has changed: see TEXTS")
                x = dict(x, **{field: x[field].replace(cut, put)})
            law = dict(id=i, name=screen(x["name"]), title=screen(x["title"]), who=screen(x["who"]), era=era, tier=tier, forms=x["forms"], grade=x["grade"],
                       why=screen(x["why_grade"]), says=screen(x["says"]), line=line_of(i, x["line"]), foretells=screen(x["foretells"]), holds=screen(x["holds"]),
                       breaks=screen(x["breaks"]), sees=screen(x["sees"]["how_far"]), ends=screen(x["sees"]["what_ends_it"]),
                       signs=signs_of(i, x["symbols"]))
            if "after_bang_years" in starts:
                law["from"] = starts["after_bang_years"]
            else:
                law["ago"] = starts["years_ago"]
            law.update(still=bool(x["still"]), check=check_of(i, x), curve=curve_of(i), kin=kin, formula=rect(i))
            if x.get("words"):
                law["words"] = " · ".join(x["words"])
            if i in clocks:
                law["clocks"] = clocks.pop(i)
            if x["grade"] == "fell":
                if i not in shown.FELL:
                    sys.exit(f"{i} fell: say why in one line in shown.FELL")
                law["fell"] = shown.FELL[i]
            laws.append(law)

    if clocks:
        sys.exit(f"clocks.json names laws that are not in the book: {sorted(clocks)}")
    steps = {s: i for s, i in links.standing().items() if i in tier_of}
    for view, times in shown.TIMES.items():
        if view not in shown.VIEWS or any(t not in {e for e, _, _ in eras} for t in times):
            sys.exit(f"shown.TIMES['{view}']: no such view, or no such time")
    for view, ids in shown.VIEWS.items():
        unknown = [i for i in ids if i not in tier_of]
        if unknown:
            sys.exit(f"shown.VIEWS['{view}']: there is no law {unknown}")
    return dict(
        note="Written by Tools/laws/export.py; do not edit. Formula rectangles are in pixels from the top left of the picture, drawn with letters of "
             f"{table['letters']} px. Curve places are 0..1 from the left and from the bottom.",
        pictures=[f"Data/laws/formulas-{n}" for n in range(table["pictures"])],
        picture_size=table["size"],
        forms=[dict(id=f, name=v[0], line=screen(v[1]), says=screen(v[2]), question=asked[f], formula=rect("form:" + f)) for f, v in plan.FORMS.items()],
        questions=[dict(id=q, text=text) for q, text, _ in shapes.QUESTIONS],
        eras=[dict(id=e, name=n, tier=t) for e, n, t in eras],
        laws=laws,
        views=shown.VIEWS,
        times=shown.TIMES,
        steps=steps,
        causes=[s for s in steps if s in links.OF_THE_CAUSE],
        # along the story: the law at work at each stop of the guided tour, at each of the first moments, and over the ages of people
        # (view -> [turning point, law], the most telling first, no law twice in one view)
        **{k: {a: b for a, b in v.items()} for k, v in along.standing().items() if k != "over"},
        over={view: [r for n, r in enumerate(rows) if r[1] not in {x[1] for x in rows[:n]}] for view, rows in along.standing()["over"].items()})


def main():
    data = build()
    text = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace('},{"id":', '},\n{"id":') + "\n"
    if sys.argv[1:] == ["--check"]:
        if not os.path.exists(OUT) or open(OUT, encoding="utf-8").read() != text:
            sys.exit("laws.json is not what would be written: run python3 Tools/laws/export.py")
        print("laws.json is as it would be written")
        return
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    checked = [x for x in data["laws"] if x["check"]]
    print(f"{len(data['laws'])} laws, {len(checked)} checks, {sum(1 for x in data['laws'] if x['curve'])} curves, {len(data['steps'])} steps, "
          f"{len(data['views'])} views; {os.path.getsize(OUT):,} bytes")
    if not os.path.exists(FONT):                              # Unity's own folder, not in the repository: a second working copy has none
        print("the app's font is not in this folder: its signs were not looked at")
        return
    has = font_signs()
    missing = {}
    for where in re.finditer(r'[^\x00-\x7f]', re.sub(r'"url":"[^"]*"', "", text)):
        if ord(where.group(0)) not in has:
            missing[where.group(0)] = missing.get(where.group(0), 0) + 1
    if missing:
        print("signs the app's font does not have:", " ".join(f"{c} (U+{ord(c):04X}, {n})" for c, n in missing.items()))


if __name__ == "__main__":
    main()
