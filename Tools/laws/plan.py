#!/usr/bin/env python3
"""The plan of the book of laws: the fifteen forms, the eighteen eras, and the laws asked for in each.

This is the list the book was ordered from (27 December 2026, Docs/handoff/orders/R20-the-book-of-laws.md). The finished
entries lie in Tools/laws/eras/<era>.json, their functions in Tools/laws/eras/<era>.py. Ids never change.
"""

# id: (plain name, the equation in one line, what it says)
FORMS = {
    "symmetry":    ("Nothing is lost",        "dQ/dt = 0",                         "Whatever stays the same when the view changes is kept for ever."),
    "least":       ("The cheapest way",       "\u03b4S = 0",                            "Of all ways that are possible, the one with the least cost is taken."),
    "disorder":    ("Many ways win",          "p \u221d e^(\u2212E/kT)",                     "What can be had in many ways and at little cost is seen most often."),
    "growth":      ("More makes more",        "dN/dt = r N",                       "What copies itself grows by its own size."),
    "limit":       ("Growth meets a wall",    "dN/dt = r N (1 \u2212 N/K)",             "Growth slows as room, food or buyers run out."),
    "spread":      ("It seeps outward",       "\u2202u/\u2202t = D \u2207\u00b2u + f(u)",             "What is dense in one place wanders to where it is thin."),
    "pull":        ("Large and near pull",    "F \u221d m\u2081 m\u2082 / r\u00b2",                   "Two bodies pull by their sizes, and less the further apart."),
    "scaling":     ("Size changes the price", "Y = Y\u2080 M^b",                        "Ten times as big is not ten times as costly."),
    "chase":       ("Two chase each other",   "x\u0307 = x(a \u2212 b y),  y\u0307 = y(c x \u2212 d)",  "Each feeds on or answers the other, so both go up and down."),
    "selection":   ("The fitter are more",    "w\u0304 \u0394z\u0304 = cov(w, z) + E(w \u0394z)",    "What copies itself better becomes the usual."),
    "game":        ("No one gains by moving alone", "u\u1d62(s*) \u2265 u\u1d62(s\u1d62, s*\u208b\u1d62)",     "Everybody's best answer to everybody else's best answer."),
    "network":     ("Links decide",           "x = (I \u2212 A)\u207b\u00b9 d",                  "Who stands between others carries, and can stop, what flows."),
    "balance":     ("Pulled back to the middle", "dx/dt = \u2212k (x \u2212 x*)",               "A push away calls up a push back."),
    "information": ("Telling apart",          "H = \u2212\u03a3 p log p",                    "Knowing is being able to tell one case from another."),
    "chance":      ("Luck adds up",           "\u27e8x\u00b2\u27e9 = 2 D t",                      "Small blind steps carry far, but slowly, and nobody knows where."),
}

# id: (name, tier, from, until, the laws asked for)
ERAS = [
    ("before", "Before time: the space of equations", "matter", [
        "light-cone", "noether", "least-action", "einstein-field", "quantum-wave", "uncertainty", "dirac-qed", "standard-model",
        "entropy", "planck-radiation", "horizon-entropy", "inflation", "baryon-surplus", "universe-models", "e8-symmetry", "holofractal"]),
    ("first-minutes", "The first minutes: why atoms hold", "matter", [
        "coulomb", "strong-coupling", "confinement", "mass-from-energy", "residual-strong-force", "nuclear-binding", "atom-size",
        "time-temperature", "helium-fraction", "matter-radiation", "recombination", "sound-horizon"]),
    ("expansion", "Space grows", "matter", [
        "friedmann", "redshift-temperature", "hubble-lemaitre", "acceleration", "light-horizon", "structure-growth", "event-horizon"]),
    ("galaxies", "Galaxies gather", "matter", [
        "jeans-mass", "free-fall", "halo-numbers", "virial", "gas-cooling", "rotation-curve", "star-formation-law", "cosmic-star-history",
        "black-hole-sigma", "galaxy-merger"]),
    ("stars", "Stars live and die", "matter", [
        "cloud-collapse", "hydrostatic-balance", "stefan-boltzmann", "fusion-energy", "gamow-tunnel", "mass-luminosity", "star-numbers",
        "eddington-limit", "chandrasekhar", "core-collapse", "neutron-star-limit", "schwarzschild", "hoyle-state"]),
    ("planets", "A sun, planets, an Earth", "matter", [
        "disk-spin", "kepler-newton", "chaos-horizon", "snow-line", "hill-radius", "radioactive-clock", "moon-tides", "planet-temperature",
        "greenhouse", "young-sun", "rock-thermostat", "air-escape", "impact-rate", "earth-cooling", "sea-floor", "orbit-ice-ages",
        "light-through", "stock-and-flow"]),
    ("chemistry", "Chemistry that keeps a memory", "life", [
        "gibbs", "arrhenius", "proton-force", "strecker-miller", "space-delivery", "water-origin", "peptide-uphill", "molecule-lifetime",
        "replicator-growth", "autocatalytic-sets", "error-threshold", "genetic-code", "membrane-assembly", "mirror-hand", "how-many-others"]),
    ("cells", "Cells", "life", [
        "cell-doubling", "monod", "logistic-yeast", "michaelis-menten", "ph-buffer", "ph-growth", "homeostasis", "diffusion-time",
        "surface-volume", "nernst", "growth-law", "luria-delbruck", "endosymbiosis-energy"]),
    ("evolution", "Genes, sex and selection", "life", [
        "hardy-weinberg", "selection-step", "breeders-equation", "price-equation", "fixation", "molecular-clock", "drift-coalescent",
        "mutation-balance", "sex-cost-red-queen", "sex-ratio", "runaway-choice", "costly-signal", "bateman", "fitness-power-law",
        "diversity-recovery", "fossil-mirror", "predicted-forms"]),
    ("many-cells", "Many cells, one body", "life", [
        "shared-walls", "cell-packing", "kleiber", "division-of-labour", "clone-cooperation", "multistage-cancer", "gompertz-ageing",
        "square-cube", "oxygen-size", "turing-pattern"]),
    ("ecology", "Eater and eaten", "life", [
        "lotka-volterra", "functional-response", "trophic-tenth", "predator-prey-mass", "competitive-exclusion", "epidemic", "species-area",
        "abundance-size", "metabolic-temperature", "pace-of-life", "patch-leaving", "stability-complexity", "human-share"]),
    ("nerves", "Nerves, eyes, brains", "life", [
        "nerve-speed", "speed-diameter", "short-wires", "brain-allometry", "neuron-count", "brain-energy", "eye-steps", "eye-sharpness",
        "photon-noise", "weber-fechner", "signal-detection", "cue-combination", "reward-learning", "choice-time", "pursuit", "synapse-wiring", "present-bias", "loss-aversion", "hormone-state-switch", "anchoring-pull", "availability-bias", "sunk-cost-trap", "endowment-gap"]),
    ("kin", "Kin, queens and drones", "life", [
        "hamilton", "haplodiploid", "caste-pareto", "size-number", "parent-offspring", "harem-skew", "hawk-dove", "rank-order",
        "reciprocity", "safety-in-numbers", "social-brain", "life-history-pace"]),
    ("tribes", "Tribes and tempers", "mind", [
        "heritable-temper", "rank-two-ways", "four-tempers", "matching-market", "value-by-age", "mate-reach", "men-few-women-many",
        "circles-of-friends", "reputation", "tribal-copying", "culture-size", "group-against-group", "punishment", "food-sharing",
        "out-of-africa", "word-lifetime", "gossip-ostracism", "male-reproductive-skew", "story-shield", "in-group-bias", "confirmation-filter", "halo-spillover", "story-simulation", "status-quo-inertia", "fundamental-blame"]),
    ("civilisation", "Farms, cities, states", "mind", [
        "farming-wave", "malthus", "people-make-ideas", "doomsday-growth", "city-scaling", "city-ranks", "chain-of-command",
        "empire-lifetime", "empire-cycles", "lanchester", "war-sizes", "arms-race", "moral-equilibrium", "inequality-frontier",
        "one-complexity",
        "one-for-all", "what-is-copied", "every-knob", "watch-enough"]),
    ("markets", "Trade and markets", "mind", [
        "supply-demand", "nash", "hidden-knowledge", "signalling", "agent-owner", "firm-boundary", "few-sellers", "production-growth",
        "ideas-harder", "learning-curve", "adoption-curve", "gravity-trade", "money-prices", "cost-disease", "firm-sizes",
        "wealth-tail", "compounding-luck", "network-value", "choke-point", "stars-and-luck", "random-walk-prices", "debt-spiral"]),
    ("actors", "People, firms and states today", "mind", [
        "people-by-age", "earnings-by-school", "career-steps", "ladder-of-income", "success-by-luck", "weak-ties", "brokers",
        "follower-growth", "firm-survival", "sales-fade", "margin-fade", "leader-survival", "incumbent-vote", "democracy-survival",
        "war-onset", "coup-risk", "growth-fade", "power-shares", "crowd-forecast", "tail-overweight", "framing-flip", "overconfidence-gap", "survivorship-blind"]),
    ("machines", "Machines that think", "mind", [
        "moore", "scaling-laws", "task-length", "price-of-thought", "landauer", "rebound", "weak-link", "task-automation",
        "agent-bargain", "power-queue", "goodhart"]),
]

# Eras that are not in the book yet, and why. check.py names them and goes on without them.
WAITING = {}


def ids():
    return [i for _, _, _, laws in ERAS for i in laws]


if __name__ == "__main__":
    seen = ids()
    assert len(seen) == len(set(seen)), "an id twice"
    for era, name, tier, laws in ERAS:
        print(f"{era:14} {tier:7} {len(laws):3}  {name}")
    print(len(seen), "laws,", len(ERAS), "eras,", len(FORMS), "forms")
