"""What of the book of laws is shown where in the app: chosen by hand, read by export.py.

VIEWS     for each view and each picture of the present, three to five laws that rule what one sees there, the strongest first
          ("The rules" shows all of them and "Old clocks" names its own: those two have none here)
TIMES     for each view the times whose laws all rule there: the column of a view shows the few of VIEWS and opens the rest from these
KIN       for each form one well-known law of matter, of life and of mind: "the same shape elsewhere" on the card of a law
SEEK      laws whose turned number is a constant of the law itself and no circumstance: what was measured stays bright on their card and
          the shade of the miss follows the turned line, for here one looks for the value that fits
FELL      for each law that fell the one line its card says first: why, shortened from its why_grade (no number that is not there)
"""

VIEWS = {
    # the clock
    "overview": ["einstein-field", "entropy", "selection-step", "people-make-ideas", "compute-growth"],
    "cosmos": ["residual-strong-force", "coulomb", "nuclear-binding", "friedmann", "structure-growth"],
    "stars": ["cloud-collapse", "hydrostatic-balance", "mass-luminosity", "chandrasekhar", "schwarzschild"],
    "earth": ["disk-spin", "kepler-newton", "radioactive-clock", "planet-temperature", "water-origin"],
    "life": ["gibbs", "proton-force", "cell-doubling", "homeostasis", "sex-cost-red-queen"],
    "complex_life": ["shared-walls", "lotka-volterra", "trophic-tenth", "short-wires", "eye-steps"],
    "permian_triassic": ["greenhouse", "metabolic-temperature", "species-area", "diversity-recovery"],
    "mammals": ["size-number", "hamilton", "runaway-choice", "harem-skew", "caste-pareto"],
    "kpg": ["impact-rate", "abundance-size", "diversity-recovery"],
    "hominins": ["brain-energy", "heritable-temper", "four-tempers", "reciprocity", "matching-market"],
    "prehistory": ["out-of-africa", "culture-size", "tribal-copying", "punishment", "circles-of-friends"],
    "civilizations": ["supply-demand", "nash", "hidden-knowledge", "chain-of-command", "moral-equilibrium"],   # malthus stands in the picture (along.py)
    "modern": ["learning-curve", "adoption-curve", "production-growth", "money-prices", "epidemic"],
    "footprint": ["human-share", "trophic-tenth", "greenhouse", "rebound"],
    "smv": ["value-by-age", "mate-reach", "matching-market", "sex-ratio"],
    "present": ["people-by-age", "growth-fade", "power-shares", "wealth-tail", "compute-growth"],
    # the present: Where, Why, What next
    "where": ["city-scaling", "gravity-trade", "firm-sizes", "wealth-tail", "comparative-advantage"],
    "why": ["choke-point", "supply-demand", "margin-fade", "learning-curve", "hidden-knowledge"],
    "next": ["growth-fade", "people-by-age", "sales-fade", "power-shares"],   # not crowd-forecast: must-not-say.md
    "next-year": ["greenhouse", "learning-curve", "people-by-age", "money-prices", "growth-fade"],
    "stays": ["leader-survival", "incumbent-vote", "wealth-tail"],
    "person": ["earnings-by-school", "career-steps", "weak-ties", "success-by-luck", "compounding-luck"],
    "machines": ["scaling-laws", "compute-growth", "price-of-thought", "task-length", "agent-bargain"],
}

PRESENT = ["actors", "markets", "machines"]
TIMES = {
    "cosmos": ["before", "first-minutes", "expansion", "galaxies"],
    "stars": ["stars"],
    "earth": ["planets", "chemistry"],
    "life": ["chemistry", "cells", "evolution"],
    "complex_life": ["many-cells", "ecology", "nerves"],
    "permian_triassic": ["evolution", "ecology"],
    "mammals": ["kin", "evolution", "nerves"],
    "kpg": ["evolution", "ecology"],
    "hominins": ["tribes", "kin", "nerves"],
    "prehistory": ["tribes"],
    "civilizations": ["civilisation"],
    "modern": ["civilisation", "markets"],
    "footprint": ["ecology", "civilisation"],
    "smv": ["kin", "tribes"],
    "present": PRESENT, "where": PRESENT, "why": ["markets", "actors"], "next": PRESENT, "next-year": PRESENT, "stays": ["actors"], "person": ["actors", "tribes", "markets"],
    "machines": ["machines"],
}

SEEK = """standard-model planck-radiation holofractal strong-coupling nuclear-binding sound-horizon halo-numbers rotation-curve galaxy-merger
mass-luminosity radioactive-clock moon-tides planet-temperature greenhouse growth-law luria-delbruck selection-step breeders-equation
drift-coalescent mutation-balance kleiber heritable-temper circles-of-friends farming-wave malthus chain-of-command empire-lifetime
inequality-frontier what-is-copied every-knob supply-demand production-growth learning-curve adoption-curve wealth-tail debt-spiral
ladder-of-income sales-fade margin-fade moore task-length price-of-thought koomey compute-growth rebound goodhart""".split()

FELL = {
    "baryon-surplus": "the known laws alone give billions of times too little.",
    "holofractal": "right for the proton, far off for other particles.",
    "lithium-seven": "old stars show only a third of what it foretells.",
    "earth-cooling": "it took the inside of the Earth as still rock, but the deep rock creeps.",
    "social-brain": "the single number it gives for people does not hold.",
    "four-tempers": "born kinds were looked for and hardly found.",
    "doomsday-growth": "growth turned in the 1960s as families grew smaller.",
    "network-value": "what people pay does not grow as the number of possible pairs.",
    "coup-risk": "the rate of coups was never steady.",
    "koomey": "the pace it was fitted to slowed after 2000.",
}

KIN = {
    "symmetry": ["mass-from-energy", "hardy-weinberg", None],
    "least": ["least-action", "patch-leaving", "firm-boundary"],
    "disorder": ["entropy", "nernst", "landauer"],
    "growth": ["inflation", "cell-doubling", "compute-growth"],
    "limit": ["gas-cooling", "logistic-yeast", "weak-link"],
    "spread": ["sound-horizon", "nerve-speed", "adoption-curve"],
    "pull": ["kepler-newton", None, "gravity-trade"],
    "scaling": ["mass-luminosity", "kleiber", "city-scaling"],
    "chase": ["deuterium-left", "lotka-volterra", "arms-race"],
    "selection": [None, "selection-step", "firm-survival"],
    "game": [None, "hawk-dove", "nash"],
    "network": [None, "epidemic", "choke-point"],
    "balance": ["hydrostatic-balance", "homeostasis", "supply-demand"],
    "information": ["uncertainty", "signal-detection", "hidden-knowledge"],
    "chance": ["radioactive-clock", "fixation", "compounding-luck"],
}
