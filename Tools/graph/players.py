"""The human end of the graph: four kinds of players, each between five fears (left) and five wants (right).

One programme runs at four levels. The five pairs of a person are the first ones of this project, word for word
(Assets/Resources/Data/economy/psyche.json: Food/Starvation, Collective/Isolation, Law/Murder, Shelter/Exposure, Sex/Childless).
The other three levels carry the same five in the same order: to be fed, to belong, to be safe among one's own, to be safe
from outside, to go on after oneself. That the four rows match is this project's idea, not a finding; what each want and fear
weighs is counted where somebody counted, and says so.

"stands_on" names the laws (Tools/graph/laws.py) or the wants and fears of the level below ("person:food") that a want or a
fear cannot do without, with a reason of at most ten words. OUTCOMES are the eight things that can get better or worse for each
kind of player; every cause in the graph works on one of them. FEEDS says which want an outcome feeds and which fear it quiets.
"""

PAIRS = ("fed", "belonging", "order", "safe", "after")     # what the five rows have in common, in this order

PLAYERS = {
    "person": {
        "name": "A person",
        "says": "Ten old drives move us: five things we want, five we fear.",
        "left": "Fear", "right": "Desire",
        "moment": "sapiens",
        "weights_how": "Counted from what American households paid for in 2025, and from what people say they fear.",
        "pairs": [
            {"want": ("food", "Food", 0.21, "Wanting to eat, and to enjoy it."),
             "fear": ("starvation", "Starvation", 0.22, "Going without. Where money buys bread: losing the income that buys it."),
             "want_on": {"kleiber": "A body must burn food every day.", "reward-learning": "What fed us once is wanted again."},
             "fear_on": {"stock-and-flow": "The body's store runs down.", "malthus": "For most of history food was the wall."}},
            {"want": ("collective", "Collective", 0.22, "Belonging to a family, a circle, a team, and being valued in it."),
             "fear": ("isolation", "Isolation", 0.23, "Being shut out and alone. It shortens lives."),
             "want_on": {"reciprocity": "Help comes back.", "safety-in-numbers": "In a group fewer are caught."},
             "fear_on": {"safety-in-numbers": "The one who stands alone is caught.", "circles-of-friends": "Ties fade when unused."}},
            {"want": ("law", "Law", 0.07, "Order and fairness: rules that are kept, cheats who pay."),
             "fear": ("murder", "Murder", 0.20, "Violence, from a blow in the street to war."),
             "want_on": {"punishment": "Cheats are fined, even at a cost.", "moral-equilibrium": "A rule lasts while all gain by it."},
             "fear_on": {"hawk-dove": "Some fight for what others hold.", "group-against-group": "Groups have fought since the first tribes."}},
            {"want": ("shelter", "Shelter", 0.30, "A safe, warm place of one's own."),
             "fear": ("exposure", "Exposure", 0.29, "Cold, heat, illness, injury, no roof."),
             "want_on": {"homeostasis": "A body must keep its inside steady.", "metabolic-temperature": "Warmth sets the pace of every body."},
             "fear_on": {"homeostasis": "Cold and illness push it off balance.", "epidemic": "Germs pass from one to the next."}},
            {"want": ("sex", "Sex", 0.20, "Attraction, a partner, being chosen."),
             "fear": ("childless", "Childless", 0.06, "Ending without children, or finding nobody in time."),
             "want_on": {"bateman": "Mates mean children.", "runaway-choice": "Taste and ornament rose together."},
             "fear_on": {"selection-step": "Only those with young passed anything on.", "value-by-age": "The years for children are few."}},
        ],
    },
    "firm": {
        "name": "An organisation",
        "says": "It acts as if it lived: it wants to get bigger and fears getting smaller.",
        "left": "Getting smaller", "right": "Getting bigger",
        "moment": "company",
        "weights_how": "From what chiefs of large firms say they plan and fear, 2025 and 2026. The questions differ, so the order counts, not the decimals.",
        "pairs": [
            {"want": ("income", "Income", 0.62, "More coming in than going out."),
             "fear": ("running-dry", "Running dry", 0.58, "The day the wages cannot be paid."),
             "want_on": {"supply-demand": "Somebody must want it at that price.", "person:food": "People pay to live, eat and be liked."},
             "fear_on": {"stock-and-flow": "Money goes out and none comes in.", "debt-spiral": "Interest falls due all the same."}},
            {"want": ("together", "Holding together", 0.68, "Staff, partners and buyers who stay."),
             "fear": ("falling-apart", "Falling apart", 0.40, "The good ones leave first."),
             "want_on": {"person:collective": "People want to belong somewhere.", "agent-owner": "Pay and trust tie effort to the firm."},
             "fear_on": {"chain-of-command": "Orders get lost down the line.", "person:isolation": "People go where they are valued."}},
            {"want": ("own-will", "Its own will", 0.48, "A free hand: nobody else decides."),
             "fear": ("taken-over", "Being taken over", 0.81, "Swallowed, sued or bound by rules."),
             "want_on": {"firm-boundary": "What it does itself nobody can refuse it.", "person:law": "Its chiefs want rules they can trust."},
             "fear_on": {"choke-point": "Who holds what it needs, holds it.", "rank-two-ways": "The stronger make others yield."}},
            {"want": ("moat", "A moat", 0.47, "To be hard to go round."),
             "fear": ("replaced", "Being replaced", 0.74, "Somebody does it better, cheaper or for nothing."),
             "want_on": {"few-sellers": "Few rivals, better prices.", "hidden-knowledge": "It knows what others cannot see."},
             "fear_on": {"margin-fade": "High profit calls rivals.", "adoption-curve": "Buyers go over to the new thing."}},
            {"want": ("next", "The next product", 0.78, "Something that carries on when the old one ends."),
             "fear": ("no-successor", "No successor", 0.38, "Nothing and nobody to follow."),
             "want_on": {"people-make-ideas": "More heads, more finds.", "learning-curve": "It gets better by doing."},
             "fear_on": {"sales-fade": "Every rise runs out.", "firm-survival": "Most firms do not outlive their founders."}},
        ],
    },
    "swarm": {
        "name": "A swarm of agents",
        "says": "Programs that work, buy and sell for somebody. What lasts is what is run again.",
        "left": "Switched off", "right": "Run again",
        "moment": "now",
        "weights_how": "Judged from 41 counts of what goes wrong for agents and 26 incidents, 2025 and 2026.",
        "pairs": [
            {"want": ("budget", "Budget", 0.21, "Money, tokens and chips to run on."),
             "fear": ("run-out", "Running out", 0.21, "The bill grows and the run stops half way."),
             "want_on": {"price-of-thought": "Thought gets cheaper, so it may do more.", "power-queue": "Chips and power must be there.", "firm:income": "Its owner pays for what pays back."},
             "fear_on": {"talk-overhead": "Every agent added adds talk.", "rebound": "Cheap thought is used up by more of it."}},
            {"want": ("let-in", "Let in and called", 0.17, "Doors that open, and others who call on it."),
             "fear": ("cut-off", "Cut off", 0.17, "Blocked at the gate, banned by the terms."),
             "want_on": {"one-for-all": "Doors open to those who speak the standard.", "good-name-premium": "A known name is called first."},
             "fear_on": {"choke-point": "One gate can shut it out.", "firm:moat": "Firms guard their walls."}},
            {"want": ("mandate", "A clear mandate", 0.31, "To know what it may do, and for whom."),
             "fear": ("switched-off", "Switched off", 0.31, "It overstepped, or was hijacked, and is stopped."),
             "want_on": {"agent-owner": "It acts for somebody who cannot watch.", "person:law": "People want to know who answers for it."},
             "fear_on": {"goodhart": "It chases the measure, not the aim.", "firm:taken-over": "Its owner fears losing control."}},
            {"want": ("truth", "True input", 0.22, "Facts, data and words it can rely on."),
             "fear": ("poisoned", "Poisoned input", 0.22, "A false word at step one spoils all that follow."),
             "want_on": {"signal-detection": "It must tell a sign from noise.", "many-judges": "A second view helps if it differs."},
             "fear_on": {"agent-contagion": "A planted word is passed on.", "weak-link": "One bad step spoils the chain."}},
            {"want": ("run-again", "Run again", 0.09, "Kept, copied, called once more."),
             "fear": ("thrown-away", "Thrown away", 0.09, "Tried once and never opened again."),
             "want_on": {"what-is-copied": "Only what is copied lasts.", "task-length": "Longer work succeeds each year."},
             "fear_on": {"competitive-exclusion": "Of two alike, one is dropped.", "scaling-laws": "A bigger model does it better soon."}},
        ],
    },
    "state": {
        "name": "A state",
        "says": "It wants peace, riches and growth. It fears its own people and other states.",
        "left": "Losing power", "right": "Stability and growth",
        "moment": "cities",
        "weights_how": "Judged from how 3,025 leaders and 223 regimes ended and from what states spend.",
        "pairs": [
            {"want": ("prosperity", "Prosperity", 1.0, "More to share out every year."),
             "fear": ("ruin", "Ruin", 0.75, "Debt, dear bread and an empty purse."),
             "want_on": {"production-growth": "Output grows with tools and know-how.", "firm:income": "Taxes come out of pay and profit."},
             "fear_on": {"debt-spiral": "Interest outruns income.", "growth-fade": "Fast growth never lasts."}},
            {"want": ("unity", "Unity", 0.5, "One people at home, true friends abroad."),
             "fear": ("alone", "Split and alone", 0.4, "Two camps at home, no friend outside."),
             "want_on": {"one-for-all": "One law, one coin, one tongue.", "person:collective": "People want to belong to something large."},
             "fear_on": {"tribal-copying": "People side with those like them.", "group-against-group": "Camps close their ranks."}},
            {"want": ("order", "Order", 0.85, "Laws that are obeyed at home."),
             "fear": ("overthrown", "Overthrow", 1.0, "Its own soldiers, insiders or crowds bring it down."),
             "want_on": {"chain-of-command": "Orders must reach the last village.", "person:law": "People want rules that are kept."},
             "fear_on": {"leader-survival": "Each year in office carries its risk.", "empire-cycles": "Too many want the top.", "person:starvation": "Dear bread fills the squares."}},
            {"want": ("borders", "Safe borders", 0.8, "No other state dares."),
             "fear": ("conquered", "Conquest", 0.7, "Another state takes land, or all of it."),
             "want_on": {"lanchester": "Numbers count at the edge.", "arms-race": "Each arms because the other does."},
             "fear_on": {"war-onset": "Wars begin again and again.", "power-shares": "A neighbour outgrows it.", "person:murder": "People dread war above most things."}},
            {"want": ("heirs", "A growing people", 0.7, "Children, schooling, people who want to come."),
             "fear": ("dying-out", "Dying out", 0.3, "Fewer each year, and older."),
             "want_on": {"people-by-age": "Those born today are counted already.", "person:sex": "Couples have children."},
             "fear_on": {"people-by-age": "Fewer mothers, fewer children.", "person:childless": "More people end without a child."}},
        ],
    },
}

# level -> [(id, name on the screen, what it means, feeds {want: share}, quiets {fear: share})]
OUTCOMES = {
    "person": [
        ("money", "Money", "Income and what one owns.", {"food": 0.5, "shelter": 0.5}, {"starvation": 0.7, "exposure": 0.3}),
        ("company", "Company", "Friends, a partner, people who care.", {"collective": 1.0}, {"isolation": 1.0}),
        ("safety", "Safety", "Safe from violence, fairly treated.", {"law": 1.0}, {"murder": 1.0}),
        ("health", "Health", "Years of life, body and home.", {"shelter": 1.0}, {"exposure": 1.0}),
        ("children", "Children", "Finding a partner, having a family.", {"sex": 1.0}, {"childless": 1.0}),
        ("standing", "Standing", "Respect, rank, being known.", {"collective": 0.5, "sex": 0.5}, {"isolation": 1.0}),
        ("skill", "Skill", "What one knows and can do.", {"food": 0.5, "collective": 0.5}, {"starvation": 1.0}),
        ("freedom", "Freedom", "Deciding over one's own life and time.", {"law": 0.5, "shelter": 0.5}, {"starvation": 0.5, "murder": 0.5}),
    ],
    "firm": [
        ("cash", "Cash", "Profit, and money at hand.", {"income": 1.0}, {"running-dry": 1.0}),
        ("people", "Its people", "Staff and partners who stay.", {"together": 1.0}, {"falling-apart": 1.0}),
        ("control", "Control", "Nobody else decides.", {"own-will": 1.0}, {"taken-over": 1.0}),
        ("moat", "Hard to replace", "Few can do what it does.", {"moat": 1.0}, {"replaced": 1.0}),
        ("offspring", "New things", "New products, new businesses.", {"next": 1.0}, {"no-successor": 1.0}),
        ("size", "Size", "Sales, staff, share of the market.", {"income": 0.5, "moat": 0.5}, {"taken-over": 0.5, "replaced": 0.5}),
        ("name", "Good name", "The trust others have in it.", {"together": 0.5, "moat": 0.5}, {"falling-apart": 0.5, "replaced": 0.5}),
        ("lasting", "Lasting", "Still there in ten years.", {"next": 1.0}, {"no-successor": 0.5, "running-dry": 0.5}),
    ],
    "swarm": [
        ("budget", "Money to run on", "What it may spend, against what it costs.", {"budget": 1.0}, {"run-out": 1.0}),
        ("access", "Access", "Doors, tools and buyers it can reach.", {"let-in": 1.0}, {"cut-off": 1.0}),
        ("mandate", "Permission", "It is trusted to act.", {"mandate": 1.0}, {"switched-off": 1.0}),
        ("truth", "Right answers", "What it takes in and gives out is true.", {"truth": 1.0}, {"poisoned": 1.0}),
        ("reuse", "Called and kept", "Others choose it, call it again, copy it.", {"run-again": 1.0}, {"thrown-away": 1.0}),
        ("done", "The task done", "The work is finished, and right.", {"run-again": 0.5, "budget": 0.5}, {"thrown-away": 0.5, "run-out": 0.5}),
        ("name", "Good name", "Others rely on it.", {"let-in": 0.5, "mandate": 0.5}, {"cut-off": 0.5, "switched-off": 0.5}),
        ("speed", "Speed", "How fast the work gets done.", {"budget": 1.0}, {"run-out": 1.0}),
    ],
    "state": [
        ("wealth", "Wealth", "Output for each head, and the public purse.", {"prosperity": 1.0}, {"ruin": 1.0}),
        ("knowledge", "Knowledge", "Learning, science, techniques.", {"prosperity": 0.5, "heirs": 0.5}, {"ruin": 0.5, "dying-out": 0.5}),
        ("people", "Its people", "How many, how healthy, how schooled.", {"heirs": 1.0}, {"dying-out": 1.0}),
        ("weight", "Weight in the world", "Share of output, arms, influence.", {"borders": 0.5, "unity": 0.5}, {"conquered": 0.5, "alone": 0.5}),
        ("order", "Order at home", "No coup, no revolt, laws obeyed.", {"order": 1.0}, {"overthrown": 1.0}),
        ("unity", "Unity", "One people, true friends abroad.", {"unity": 1.0}, {"alone": 1.0}),
        ("borders", "Safe borders", "No war, no land lost.", {"borders": 1.0}, {"conquered": 1.0}),
        ("lasting", "Lasting", "The same order, still standing.", {"order": 0.5, "prosperity": 0.5}, {"overthrown": 0.5, "ruin": 0.5}),
    ],
}


def drives(level):
    """[(id, name, 'want'|'fear', share of its side 0..1, says, {stands on: why}, id of the one it faces)] in the order of the pairs"""
    out = []
    for side in ("fear", "want"):
        whole = sum(p[side][2] for p in PLAYERS[level]["pairs"])
        for p in PLAYERS[level]["pairs"]:
            i, name, weight, says = p[side]
            out.append((i, name, side, weight / whole, says, p[side + "_on"], p["want" if side == "fear" else "fear"][0]))
    return out


if __name__ == "__main__":
    import laws
    import rules
    known = {*laws.STANDS_ON, *rules.RULES}
    bad = []
    for level, p in PLAYERS.items():
        own = {d[0] for d in drives(level)}
        for i, name, side, share, says, on, face in drives(level):
            for x, why in on.items():
                if ":" in x:
                    low, d = x.split(":")
                    if d not in {q[0] for q in drives(low)}:
                        bad.append((level, i, x))
                elif x not in known:
                    bad.append((level, i, x))
                if len(why.split()) > 10:
                    bad.append((level, i, x, "long"))
        for o in OUTCOMES[level]:
            if not set(o[3]) | set(o[4]) <= own or abs(sum(o[3].values()) - 1) > 1e-9 or abs(sum(o[4].values()) - 1) > 1e-9:
                bad.append((level, o[0]))
        fed = {d for o in OUTCOMES[level] for d in (*o[3], *o[4])}
        if fed != own:
            bad.append((level, "nothing feeds or quiets", own - fed))
    print("wrong:", bad)
