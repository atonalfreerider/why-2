"""What of the book of laws is shown where in the app: chosen by hand, read by export.py.

VIEWS     for each view and each picture of the present, three to five laws that rule what one sees there, the strongest first
          ("The rules" shows all of them and "Old clocks" names its own: those two have none here)
KIN       for each form one well-known law of matter, of life and of mind: "the same shape elsewhere" on the card of a law
"""

VIEWS = {
    # the clock
    "overview": ["einstein-field", "entropy", "selection-step", "people-make-ideas", "compute-growth"],
    "cosmos": ["residual-strong-force", "coulomb", "friedmann", "structure-growth", "virial"],
    "stars": ["cloud-collapse", "hydrostatic-balance", "mass-luminosity", "chandrasekhar", "schwarzschild"],
    "earth": ["disk-spin", "kepler-newton", "radioactive-clock", "planet-temperature", "rock-thermostat"],
    "life": ["cell-doubling", "logistic-yeast", "diffusion-time", "selection-step", "homeostasis"],
    "complex_life": ["shared-walls", "clone-cooperation", "lotka-volterra", "trophic-tenth", "eye-steps"],
    "permian_triassic": ["greenhouse", "metabolic-temperature", "species-area", "diversity-recovery"],
    "mammals": ["kleiber", "size-number", "hamilton", "harem-skew", "brain-allometry"],
    "kpg": ["impact-rate", "abundance-size", "diversity-recovery"],
    "hominins": ["brain-energy", "neuron-count", "heritable-temper", "reciprocity", "matching-market"],
    "prehistory": ["out-of-africa", "culture-size", "tribal-copying", "punishment", "circles-of-friends"],
    "civilizations": ["farming-wave", "malthus", "city-ranks", "chain-of-command", "war-sizes"],
    "modern": ["learning-curve", "adoption-curve", "production-growth", "money-prices", "epidemic"],
    "footprint": ["human-share", "trophic-tenth", "greenhouse", "rebound"],
    "smv": ["value-by-age", "mate-reach", "matching-market", "sex-ratio"],
    "present": ["people-by-age", "growth-fade", "power-shares", "wealth-tail", "compute-growth"],
    # the present: Where, Why, What next
    "where": ["city-scaling", "gravity-trade", "firm-sizes", "wealth-tail", "comparative-advantage"],
    "why": ["choke-point", "supply-demand", "margin-fade", "learning-curve", "hidden-knowledge"],
    "next": ["growth-fade", "people-by-age", "sales-fade", "power-shares", "crowd-forecast"],
    "next-year": ["greenhouse", "learning-curve", "people-by-age", "money-prices", "growth-fade"],
    "stays": ["leader-survival", "incumbent-vote", "wealth-tail"],
    "person": ["earnings-by-school", "career-steps", "weak-ties", "success-by-luck", "compounding-luck"],
    "machines": ["scaling-laws", "compute-growth", "price-of-thought", "task-length", "agent-bargain"],
}

KIN = {
    "symmetry": ["mass-from-energy", "hardy-weinberg", None],
    "least": ["least-action", "patch-leaving", "firm-boundary"],
    "disorder": ["entropy", "nernst", "landauer"],
    "growth": ["inflation", "cell-doubling", "compute-growth"],
    "limit": ["gas-cooling", "logistic-yeast", "malthus"],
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
