"""Which law stands on which: the lower part of the graph of causes.

A link "child <- parent" says: without the parent the child would not hold, or would look quite different. Only the nearest
parents are named, at most three. The reasons are one line each, for the card. How they came about (30 December 2026):
  1. one hand wrote 433 links down; the seventeen authors of the book had named 469 of their own before ("needs", "hands_on");
  2. six readers, one for each field, tried to refute all 671 of them and drew their own sets: laws-read.json keeps every
     verdict. Of the links that both had named they would defend 84 of 100, of those of one hand only 60, of the book's only 24;
  3. what stands here is the readers' sets with six decisions of mine: a law of life never stands on a law of mind (chance is
     then "entropy"), and conservation, seeping and the pull between planets keep their places under the laws of counting;
  4. judge.py asks Jev about every link that stands and about pairs drawn by chance beside it (laws-judged.json).
One law of life stands on laws of mind, and rightly so: "human-share", what our kind takes of all that grows.

Laws that fell are left out: what fell when tested causes nothing. "open-step" is the gap between matter and life: the book has
no law there, and the picture says so.
"""

# child: {parent: why the child cannot do without it}
STANDS_ON = {
    # ---- before: the rules that were there at the first instant
    "light-cone": {},
    "least-action": {"quantum-wave": "Waves along neighbouring ways add up only there."},
    "quantum-wave": {},
    "entropy": {},
    "noether": {"least-action": "What is kept is read off from the cheapest way."},
    "einstein-field": {"light-cone": "Near by, gravity must leave light its speed.", "noether": "Energy and momentum are kept at every small place."},
    "uncertainty": {"quantum-wave": "A wave has no single place."},
    "dirac-qed": {"quantum-wave": "The electron is a wave.", "light-cone": "The wave must obey the speed of light.", "noether": "Light acts only on charge, which is never lost."},
    "standard-model": {"dirac-qed": "It contains this law and adds two more forces.", "noether": "Each force belongs to something that stays the same."},
    "planck-radiation": {"quantum-wave": "Light comes in grains.", "entropy": "Warmth shares itself out over all ways.", "maxwell-light": "It counts the light waves that fit a space."},
    "horizon-entropy": {"einstein-field": "The edge of a black hole is bent space.", "entropy": "Its surface counts ways.", "quantum-wave": "Only quantum waves give a black hole its warmth."},
    "inflation": {"friedmann": "Energy that does not thin keeps space growing fast.", "uncertainty": "Its ripples are the restlessness of the smallest."},
    "universe-models": {"einstein-field": "Each model runs the law of space back further.", "quantum-wave": "So small a universe should itself be a wave."},
    "e8-symmetry": {"quantum-wave": "The notes are waves in a chain of magnets."},
    "maxwell-light": {"dirac-qed": "Many grains of light together are this wave.", "light-cone": "It runs at the one speed all agree on."},
    "bell-test": {"quantum-wave": "Two things can share one wave."},

    # ---- first minutes
    "coulomb": {"maxwell-light": "A charge at rest is its simplest case."},
    "strong-coupling": {"standard-model": "It is one of its three forces."},
    "confinement": {"strong-coupling": "The force grows stronger as quarks move apart.", "mass-from-energy": "Enough stored energy turns into a new pair."},
    "mass-from-energy": {"light-cone": "Energy and weight are one.", "noether": "Energy changes form but is never lost."},
    "residual-strong-force": {"confinement": "What leaks out of shut-in quarks.", "uncertainty": "A heavy messenger can only be borrowed briefly."},
    "nuclear-binding": {"residual-strong-force": "Neighbours hold each other.", "coulomb": "Protons push each other away."},
    "atom-size": {"uncertainty": "Squeezing costs speed.", "coulomb": "The nucleus pulls."},
    "time-temperature": {"friedmann": "Gravity sets how fast space thins.", "planck-radiation": "Heat alone fixed how much energy filled space.", "redshift-temperature": "Light cools as space stretches it."},
    "helium-fraction": {"time-temperature": "Fast cooling froze how many neutrons were left.", "mass-from-energy": "Neutrons weigh more, so fewer of them were made.", "residual-strong-force": "It binds two protons and two neutrons tightly."},
    "deuterium-left": {"time-temperature": "Time ran out.", "helium-fraction": "It is fuel left over from making helium.", "residual-strong-force": "One proton and one neutron hold only weakly."},
    "matter-radiation": {"redshift-temperature": "Stretched light loses energy, matter keeps its own.", "friedmann": "Space thins matter and light differently."},
    "recombination": {"atom-size": "How tightly an electron sits.", "redshift-temperature": "Space had to stretch the light cool enough.", "entropy": "Free electrons have more ways."},
    "sound-horizon": {"recombination": "Sound froze when the fog cleared.", "friedmann": "The growth of space set how far sound ran.", "inflation": "The first ripples set the gas ringing in step."},

    # ---- space grows
    "friedmann": {"einstein-field": "It is that equation for a whole even universe."},
    "redshift-temperature": {"time-stretch": "Light's beats slow down as space grows.", "planck-radiation": "Stretched light is colder light."},
    "hubble-lemaitre": {"friedmann": "Even growth makes the far run faster."},
    "acceleration": {"friedmann": "What does not thin out wins in the end."},
    "light-horizon": {"light-cone": "Light needs time.", "friedmann": "Space grew while it flew."},
    "structure-growth": {"inflation": "The first ripples.", "friedmann": "Growth of space works against falling together.", "matter-radiation": "Lumps grow once matter rules."},
    "event-horizon": {"acceleration": "Space ahead grows too fast.", "light-cone": "Light cannot catch up."},
    "time-stretch": {"friedmann": "Every beat is stretched on its way.", "light-cone": "Both beats travel the same road at one speed."},
    "sky-dipole": {"light-cone": "Moving bends where light seems to come from.", "inflation": "Early stretching should leave far galaxies evenly spread."},

    # ---- galaxies
    "jeans-mass": {"free-fall": "The cloud must fall faster than sound can cross it.", "entropy": "Warm gas pushes back."},
    "free-fall": {"einstein-field": "Only pull is left."},
    "halo-numbers": {"structure-growth": "How lumps of each size grew."},
    "virial": {"einstein-field": "Pull holds the swarm."},
    "gas-cooling": {"free-fall": "Gas must cool faster than it would fall.", "virial": "Heavier clumps make the gas in them hotter.", "dirac-qed": "Electrons in hot gas give off light when they collide."},
    "rotation-curve": {"kepler-newton": "The speed of a round tells the mass inside.", "halo-numbers": "A dark clump round the galaxy adds unseen pull.", "gas-cooling": "It decides how much gas settles into the disc."},
    "star-formation-law": {"free-fall": "Thicker gas falls together faster.", "jeans-mass": "Thick gas falls together."},
    "cosmic-star-history": {"halo-numbers": "And gas needs clumps.", "gas-cooling": "It faded as gas in heavy clumps stayed hot.", "star-formation-law": "Stars are made of thick gas."},
    "black-hole-sigma": {"eddington-limit": "Its light blows the gas away.", "virial": "How firmly the galaxy holds on.", "schwarzschild": "Gas falling to so small an edge shines fiercely."},
    "galaxy-merger": {"kepler-newton": "Two masses round each other.", "halo-numbers": "Their dark clumps drag.", "friedmann": "The age of the universe says how long they have moved."},

    # ---- stars
    "cloud-collapse": {"jeans-mass": "Beyond this weight nothing holds."},
    "hydrostatic-balance": {"einstein-field": "The weight above.", "entropy": "The push of hot gas."},
    "stefan-boltzmann": {"planck-radiation": "All its colours added up."},
    "fusion-energy": {"nuclear-binding": "Helium sits deeper.", "mass-from-energy": "Lost weight becomes light."},
    "gamow-tunnel": {"quantum-wave": "A wave leaks through a wall.", "coulomb": "The wall is the push of charges."},
    "mass-luminosity": {"hydrostatic-balance": "More weight, hotter heart.", "stefan-boltzmann": "A hotter heart holds far more light to leak out.", "fusion-energy": "The fuel divided by the brightness gives the life."},
    "star-numbers": {"cloud-collapse": "Clouds break into pieces."},
    "eddington-limit": {"hydrostatic-balance": "Pull against push.", "maxwell-light": "Light itself pushes."},
    "chandrasekhar": {"uncertainty": "Squeezed electrons push back.", "light-cone": "But never faster than light.", "hydrostatic-balance": "Against the weight above."},
    "core-collapse": {"chandrasekhar": "The dead heart grows too heavy.", "nuclear-binding": "Iron is bound so tightly that it gives no fire.", "standard-model": "Only neutrinos slip out of the dense heart quickly."},
    "neutron-star-limit": {"einstein-field": "Even pressure weighs.", "hydrostatic-balance": "Push must carry weight, or the star falls in.", "uncertainty": "Squeezed neutrons push back, but only so far."},
    "schwarzschild": {"einstein-field": "Space bent so far that no way leads out."},
    "hoyle-state": {"quantum-wave": "Waves shut in a nucleus allow only certain steps.", "residual-strong-force": "The nuclear glue sets where the step lies.", "entropy": "In hot gas a few nuclei have enough energy."},

    # ---- a sun, planets, an Earth
    "disk-spin": {"noether": "Spin is kept.", "kepler-newton": "Falling stops where the spin makes a round orbit.", "cloud-collapse": "The cloud falls in."},
    "kepler-newton": {"einstein-field": "Weak pull is Newton's pull."},
    "chaos-horizon": {"kepler-newton": "Each planet tugs a little at every other."},
    "snow-line": {"planet-temperature": "Grains get colder the further out they are.", "warm-air-water": "How cold it must be for vapour to freeze.", "disk-spin": "Ice gathers in the disk."},
    "hill-radius": {"kepler-newton": "Two pulls share out the space."},
    "radioactive-clock": {"gamow-tunnel": "Each atom may slip out at any time.", "standard-model": "The weak force makes other atoms change, such as carbon.", "nuclear-binding": "It decides which atoms are unstable."},
    "moon-tides": {"kepler-newton": "The near side is pulled harder.", "noether": "The Earth's spin goes into the Moon's way."},
    "planet-temperature": {"stefan-boltzmann": "A warm ball shines its heat away.", "noether": "What comes in must go out."},
    "greenhouse": {"light-through": "Each layer stops its share.", "planet-temperature": "Ground warms until heat out equals sunlight in again.", "warm-air-water": "Warmer air holds more water, which warms further."},
    "young-sun": {"fusion-energy": "Hydrogen turns to helium.", "hydrostatic-balance": "Fewer particles must be hotter to carry the weight."},
    "rock-thermostat": {"greenhouse": "Its gas warms.", "warm-air-water": "Warmer air brings more rain to wear the rock.", "plate-motion": "Volcanoes and new mountains bring gas and fresh rock."},
    "air-escape": {"entropy": "A few atoms are always fast.", "einstein-field": "The planet's pull holds the slower ones back."},
    "impact-rate": {"kepler-newton": "Stray rocks cross our way."},
    "sea-floor": {"plate-motion": "New floor is pushed aside.", "entropy": "Heat leaks out ever more slowly.", "hydrostatic-balance": "Colder, denser floor floats lower on the soft rock."},
    "orbit-ice-ages": {"kepler-newton": "Other planets swing our way.", "planet-temperature": "Weaker northern summer sun lets ice last the year.", "greenhouse": "Carbon dioxide falls with the ice and deepens the cold."},
    "warm-air-water": {"entropy": "Warmth sets more water free."},
    "plate-motion": {"entropy": "Heat must get out.", "einstein-field": "Cold, heavy sea floor sinks and pulls the plate along.", "radioactive-clock": "Decay keeps the inside hot."},
    "light-through": {"dirac-qed": "It decides how much light each atom catches."},
    "stock-and-flow": {"noether": "What is neither made nor lost can be counted."},

    # ---- chemistry that keeps a memory
    "gibbs": {"entropy": "Reactions run only when heat and disorder pay."},
    "arrhenius": {"gibbs": "Only reactions that can run have a speed.", "entropy": "Warmth lifts more molecules over the hill."},
    "space-delivery": {"impact-rate": "Stray stones still fell after the core formed.", "snow-line": "Outer stones carried water and carbon inside."},
    "water-origin": {"snow-line": "Cold outer ice keeps more heavy hydrogen.", "space-delivery": "Stones brought most of the sea after formation."},
    "strecker-miller": {"gibbs": "Cheaper amino acids form in greater share.", "arrhenius": "Sparks and warmth lift simple gases over the hill."},
    "proton-force": {"gibbs": "A concentration gap stores free chemical work.", "coulomb": "Charge across the wall pulls each proton."},
    "membrane-assembly": {"gibbs": "Hiding oily tails in water frees disorder.", "water-origin": "Liquid water pushes oily tails together."},
    "peptide-uphill": {"gibbs": "Drying lets steam escape and tips the balance.", "strecker-miller": "Simple amino acids must exist before chains link."},
    "molecule-lifetime": {"arrhenius": "Warmth speeds the random cutting of long chains.", "peptide-uphill": "Chains must link before water can cut them."},
    "autocatalytic-sets": {"peptide-uphill": "Chains of many kinds must form first.", "arrhenius": "Helpers work by lowering the hill to react."},
    "replicator-growth": {"molecule-lifetime": "Copies must outlast the water that cuts them.", "autocatalytic-sets": "Mutual help starts the first copying circles."},
    "mirror-hand": {"strecker-miller": "Simple reactions make both hands in equal share.", "replicator-growth": "Each hand makes itself and spoils the mirror."},
    "error-threshold": {"replicator-growth": "Copying sets the race between true and spoilt.", "molecule-lifetime": "Decay and slips limit how much a chain keeps."},
    "genetic-code": {"error-threshold": "Copying errors punish codes that swap unlike parts.", "strecker-miller": "The cheapest amino acids entered the code first.", "mirror-hand": "One handedness lets chains fold the same way."},
    "how-many-others": {"star-numbers": "It starts with how many stars are born.", "planet-temperature": "Only planets of the right warmth hold liquid water."},

    # ---- cells; "open-step" is the abiogenesis bridge from chemistry to living cells
    "open-step": {"autocatalytic-sets": "Mutual help starts circles that copy parts.", "membrane-assembly": "Self-made walls keep copying sets together.", "proton-force": "A proton wall powers the first cells."},
    "michaelis-menten": {"arrhenius": "Enzymes speed reactions by lowering the energy hill.", "entropy": "Parts must meet by chance.", "open-step": "An enzyme is a copied tool."},
    "cell-doubling": {"replicator-growth": "Free copies grow exponentially instead of stalling.", "open-step": "Something had to begin to copy itself."},
    "monod": {"michaelis-menten": "Food comes in through busy gates.", "growth-law": "Protein builders set the top speed.", "cell-doubling": "What feeds, doubles."},
    "logistic-yeast": {"cell-doubling": "First it doubles.", "monod": "Growth slows as the food thins.", "stock-and-flow": "Then the store runs out."},
    "ph-buffer": {"entropy": "Two forms share themselves out.", "coulomb": "Electric pull sets how firmly an acid holds its proton."},
    "ph-growth": {"ph-buffer": "Sourness changes the charges on the cell's working parts.", "homeostasis": "Growth ends where the cell cannot keep its inside steady."},
    "homeostasis": {"stock-and-flow": "What comes in must match what leaves.", "michaelis-menten": "An enzyme at full speed can add up an error."},
    "diffusion-time": {"entropy": "Blind steps in all directions."},
    "surface-volume": {"diffusion-time": "Food can only seep in through the skin.", "membrane-assembly": "Self-made walls bound the cell."},
    "nernst": {"entropy": "Crowded ions spread.", "coulomb": "Until their charge holds them.", "membrane-assembly": "A thin wall separates two pools of ions."},
    "growth-law": {"cell-doubling": "To double, all protein must double.", "michaelis-menten": "Each builder works at a set speed."},
    "luria-delbruck": {"cell-doubling": "Every copy is a new throw.", "entropy": "Copies go wrong by chance."},
    "endosymbiosis-energy": {"proton-force": "Power is made by pumping protons across skins.", "nernst": "Charge across skins stores energy.", "surface-volume": "One skin is not enough for a large cell."},

    # ---- genes, sex and selection
    "price-equation": {"open-step": "Without copying there are no parents and no young."},
    "selection-step": {"cell-doubling": "Copies make copies, so a small lead compounds.", "luria-delbruck": "Chance changes give it something to choose."},
    "hardy-weinberg": {"entropy": "And mixed blindly.", "open-step": "Genes are copied and handed on whole."},
    "breeders-equation": {"selection-step": "Genes of those who breed more gain share.", "hardy-weinberg": "Genes mix without blending, so differences last."},
    "drift-coalescent": {"hardy-weinberg": "In a small crowd the draw is uneven.", "entropy": "A few draws are never quite fair."},
    "fixation": {"drift-coalescent": "Luck decides at first.", "selection-step": "A lead helps."},
    "molecular-clock": {"luria-delbruck": "They arise at a steady rate.", "fixation": "Neutral changes win by luck.", "genetic-code": "Forgiving letters let neutral slips pass unharmed."},
    "mutation-balance": {"selection-step": "And are weeded out.", "luria-delbruck": "Mistakes keep coming.", "hardy-weinberg": "A rare gene sits almost only in single carriers."},
    "sex-cost-red-queen": {"selection-step": "Sex must pay.", "sex-ratio": "Half the young are sons, who bear none.", "epidemic": "Parasites chase the common type."},
    "sex-ratio": {"selection-step": "The rarer sex gains."},
    "runaway-choice": {"breeders-equation": "Taste and ornament are passed on together.", "bateman": "One sex can be choosy."},
    "costly-signal": {"selection-step": "Cheats would spread if it were cheap."},
    "bateman": {"size-number": "Eggs are dear, sperm is cheap.", "sex-ratio": "As many males as females."},
    "fitness-power-law": {"fixation": "Better types take over.", "luria-delbruck": "Chance keeps supplying new changes, a few of them good."},
    "diversity-recovery": {"selection-step": "Selection fits survivors to the places left empty.", "competitive-exclusion": "A place already taken keeps newcomers out.", "kleiber": "Giants need so much food that size has a ceiling."},
    "fossil-mirror": {"selection-step": "The world does the choosing."},
    "predicted-forms": {"selection-step": "Partners such as flower and moth shape each other.", "radioactive-clock": "Dated rocks show where to dig."},

    # ---- many cells, one body
    "clone-cooperation": {"hamilton": "Twins share every gene.", "cell-doubling": "All cells of a body are copies of one."},
    "shared-walls": {"surface-volume": "A bigger clump has less outside for its inside."},
    "cell-packing": {"cell-doubling": "Every division cuts one cell and gives neighbours a side.", "entropy": "Random cuts settle to the likeliest mix."},
    "kleiber": {"oxygen-size": "Big bodies must feed far parts through branching pipes.", "surface-volume": "Food comes in through surfaces."},
    "division-of-labour": {"clone-cooperation": "Some give up having young."},
    "multistage-cancer": {"luria-delbruck": "One mistake after another.", "clone-cooperation": "A cell leaves the pact."},
    "gompertz-ageing": {"mutation-balance": "Late harm is hardly weeded out."},
    "square-cube": {"surface-volume": "Weight grows faster than legs.", "einstein-field": "Weight is pull."},
    "oxygen-size": {"diffusion-time": "Air only wanders in.", "surface-volume": "Use grows with bulk, supply only with skin."},
    "turing-pattern": {"diffusion-time": "One wanders far, one stays."},

    # ---- eater and eaten
    "functional-response": {"stock-and-flow": "Time spent on one meal is lost to seeking."},
    "lotka-volterra": {"functional-response": "Eating feeds hunters.", "cell-doubling": "Prey doubles again."},
    "trophic-tenth": {"kleiber": "Most food is burnt to live.", "entropy": "Burnt food becomes heat that nobody can eat again.", "stock-and-flow": "What is burnt or wasted cannot become flesh."},
    "predator-prey-mass": {"trophic-tenth": "Little is left for the hunter.", "kleiber": "Big hunters and big prey both live more slowly."},
    "competitive-exclusion": {"monod": "Who grows on less lasts.", "stock-and-flow": "The winner eats the food down to its own limit."},
    "epidemic": {"cell-doubling": "One makes several.", "stock-and-flow": "Those who can still catch it run out."},
    "species-area": {"drift-coalescent": "Small crowds die out.", "stock-and-flow": "Kinds arrive and die out until the two balance.", "competitive-exclusion": "Each kind of place keeps only a few winners."},
    "abundance-size": {"kleiber": "Large bodies need more each.", "stock-and-flow": "The land grows only so much food a year."},
    "metabolic-temperature": {"kleiber": "Size sets the pace.", "arrhenius": "Warmth lifts chemical reactions over the energy hill."},
    "pace-of-life": {"kleiber": "Slow burning, slow growing.", "cell-doubling": "Living things multiply from what is already there."},
    "patch-leaving": {"functional-response": "Thinner food is eaten more slowly.", "selection-step": "Good leavers have more young."},
    "stability-complexity": {"lotka-volterra": "Each pulls at the others.", "logistic-yeast": "Crowding holds each kind back and steadies the web."},
    "human-share": {"farming-wave": "Fields replace woods.", "people-make-ideas": "New ideas fed more people, each from less land.", "trophic-tenth": "Meat takes far more plants than bread."},

    # ---- nerves, eyes, brains
    "nerve-speed": {"nernst": "The cell is charged.", "coulomb": "Charge rushing in pushes on charge further along."},
    "speed-diameter": {"nerve-speed": "A thicker core lets charge run ahead more easily.", "surface-volume": "A thick fibre has less skin for its core."},
    "brain-energy": {"nernst": "Pumps must charge each cell again.", "nerve-speed": "Each pulse lets in salt that must be pumped out."},
    "short-wires": {"speed-diameter": "Fast long wires must be thick and take room.", "selection-step": "Quicker and cheaper brains left more young."},
    "brain-allometry": {"kleiber": "The food budget grows more slowly than the body.", "brain-energy": "But each cell costs."},
    "neuron-count": {"short-wires": "How tightly it is packed."},
    "photon-noise": {"dirac-qed": "Light is given and taken in single grains.", "entropy": "They come by chance."},
    "eye-sharpness": {"maxwell-light": "Waves blur at a small opening."},
    "eye-steps": {"breeders-equation": "Each generation keeps a share of its parents' lead.", "eye-sharpness": "Each step sees a little finer."},
    "weber-fechner": {"homeostasis": "Senses reset to the usual level and notice change.", "nerve-speed": "A nerve can fire only so often each second."},
    "signal-detection": {"selection-step": "Wrong leaps cost lives.", "entropy": "Chance jitter blurs every sign."},
    "cue-combination": {"signal-detection": "Each sense has its doubt."},
    "reward-learning": {"nerve-speed": "Nerve pulses carry the surprise to links that change.", "selection-step": "Those who learnt what pays left more young."},
    "choice-time": {"signal-detection": "Each choice needs proof.", "nerve-speed": "Proof takes pulses."},
    "pursuit": {"eye-sharpness": "It must see the turn.", "nerve-speed": "And answer in time.", "selection-step": "Hunters that head prey off eat and breed more."},
    "forgetting": {"reward-learning": "New learning changes the same links and blurs the old.", "entropy": "Traces blur."},
    "synapse-wiring": {"neuron-count": "More nerve cells mean more links to wire.", "brain-energy": "Every extra synapse costs metabolic energy.", "life-history-pace": "Denser wiring stretches childhood maturation."},
    "present-bias": {"reward-learning": "Immediate surprise drives learning hardest.", "forgetting": "Distant rewards fade in working memory."},
    "loss-aversion": {"signal-detection": "Missing a threat kills faster than missing a bonus.", "reward-learning": "Pain updates behaviour harder than equal pleasure."},
    "hormone-state-switch": {"homeostasis": "Chemical signals shift set points when stakes change.", "reward-learning": "Dopamine and stress chemicals tune learning gain."},
    "anchoring-pull": {"cue-combination": "First numbers act as a strong initial prior.", "forgetting": "Adjustment stops early under working-memory limits."},
    "availability-bias": {"forgetting": "Rare dull events fade while vivid ones stay.", "hormone-state-switch": "Adrenaline and cortisol burn threats into memory.", "signal-detection": "Better to over-fear a predator than miss one."},
    "sunk-cost-trap": {"loss-aversion": "Quitting seals a felt loss that hurts twice.", "reward-learning": "Past effort biases minds to justify prior bets."},
    "endowment-gap": {"loss-aversion": "Giving up what is yours feels like a loss."},

    # ---- kin, queens and drones
    "hamilton": {"selection-step": "A gene counts its copies."},
    "haplodiploid": {"hamilton": "Sisters share most.", "sex-ratio": "The rarer sex is worth more, which sets the balance."},
    "caste-pareto": {"selection-step": "Shapes that are worse at every job die out.", "division-of-labour": "What is best for one job is poor for another."},
    "size-number": {"stock-and-flow": "One store for all young.", "selection-step": "The most survivors win."},
    "parent-offspring": {"hamilton": "A child is closer to itself than to its siblings.", "size-number": "More for one is less for another."},
    "harem-skew": {"bateman": "More mates, more young.", "rank-order": "One stands on top."},
    "hawk-dove": {"selection-step": "What pays spreads."},
    "rank-order": {"hawk-dove": "Yielding saves wounds.", "reward-learning": "One remembers who won."},
    "reciprocity": {"reward-learning": "One remembers who helped.", "selection-step": "Help spreads only if it pays back in the end."},
    "safety-in-numbers": {"functional-response": "The hunter takes one at a time.", "selection-step": "Those who pressed into the crowd lived to breed."},
    "life-history-pace": {"selection-step": "Where death comes early, late breeders leave few young.", "kleiber": "The body's energy budget sets how fast it grows.", "stock-and-flow": "Food spent on growing cannot go to young."},

    # ---- tribes and tempers
    "heritable-temper": {"hardy-weinberg": "Relatives share known parts of genes that are shuffled blindly.", "mutation-balance": "New mutations keep people's genes different."},
    "rank-two-ways": {"rank-order": "One yields to the strong.", "reputation": "Admired people are those known for skill or help.", "bateman": "Men gain more children from more mates."},
    "matching-market": {"nash": "Pairs last when nobody can do better by leaving.", "sex-ratio": "About as many of each, so most can find somebody."},
    "value-by-age": {"life-history-pace": "Women's fertile years end earlier than men's.", "bateman": "The sexes gain differently from mates, so they seek differently."},
    "mate-reach": {"matching-market": "The other side chooses too, so high aims often fail.", "signal-detection": "A message costs little, a missed chance costs more.", "male-reproductive-skew": "Male skew raises competition for top mates."},
    "men-few-women-many": {"harem-skew": "Few men had many children.", "drift-coalescent": "Lines die out."},
    "male-reproductive-skew": {"men-few-women-many": "Over history far fewer men than women reproduced.", "harem-skew": "Top status captures disproportionate mates.", "rank-two-ways": "Tribal chief standing buys reproductive access."},
    "circles-of-friends": {"forgetting": "Ties fade when unused.", "reciprocity": "Ties last only between people who keep meeting and helping."},
    "reputation": {"reciprocity": "Help goes to those who help, now seen by others.", "circles-of-friends": "News runs along ties."},
    "gossip-ostracism": {"circles-of-friends": "Dunbar bands of 150 track who keeps the rules.", "reputation": "Gossip spreads who can be trusted.", "safety-in-numbers": "Exile from the band meant exposure and death."},
    "story-shield": {"reputation": "Witnesses punish overt selfishness.", "gossip-ostracism": "Fear of exile forces noble cover stories.", "signalling": "Believing the cover makes the signal convincing."},
    "in-group-bias": {"hamilton": "Kin favouritism extends to shared tribal badges.", "circles-of-friends": "Dunbar bands of 150 define trusted insiders.", "hormone-state-switch": "Oxytocin boosts insider trust and outsider wariness."},
    "confirmation-filter": {"in-group-bias": "Minds defend their tribe's shared claims first.", "story-shield": "Friendly proof protects self-deceptive cover stories.", "reputation": "Winning arguments raises standing inside the band."},
    "halo-spillover": {"rank-two-ways": "Visible beauty or status broadcasts general quality.", "cue-combination": "One strong cue pulls uncertain ratings along.", "signalling": "Hard-to-fake beauty or rank reads as fitness."},
    "story-simulation": {"hormone-state-switch": "Dopamine and endorphins reward rehearsed survival plots.", "gossip-ostracism": "Stories transmit village gossip and hierarchy rules.", "availability-bias": "Vivid bear-attack and mate plots stick in memory."},
    "status-quo-inertia": {"endowment-gap": "The current default already feels owned.", "sunk-cost-trap": "Past commitment resists switching away.", "gossip-ostracism": "Failed change draws sharper tribal blame than staying."},
    "fundamental-blame": {"gossip-ostracism": "Tribes flag bad character fast to avoid defectors.", "story-shield": "Actors excuse their own errors as bad luck.", "reputation": "Character tags compress gossip across 150 people."},
    "tribal-copying": {"cue-combination": "When unsure, what others do counts as evidence.", "reward-learning": "Agreeing has paid off before, and standing out has cost.", "gossip-ostracism": "Fear of village exile enforces conformity."},
    "culture-size": {"what-is-copied": "A skill known to many is seldom lost altogether.", "tribal-copying": "Skill is copied.", "forgetting": "Skills fade when nobody uses or teaches them."},
    "group-against-group": {"price-equation": "Groups leave copies too.", "tribal-copying": "Copying keeps a group alike and different from its neighbours."},
    "punishment": {"reciprocity": "Cheats are answered.", "reward-learning": "Shirkers learn from being fined.", "group-against-group": "Groups that fine shirkers can outlast groups that do not."},
    "food-sharing": {"reciprocity": "Today I, tomorrow you.", "watch-enough": "The more hunters, the steadier the average catch.", "hamilton": "Kin come first."},
    "out-of-africa": {"drift-coalescent": "Each small band lost some."},
    "word-lifetime": {"tribal-copying": "Words are copied.", "forgetting": "Rare ones are lost."},

    # ---- farms, cities, states
    "farming-wave": {"logistic-yeast": "Farmers fill the land.", "diffusion-time": "Children settle a little further on."},
    "malthus": {"logistic-yeast": "Land is the wall.", "supply-demand": "Where hands are many, each is paid less."},
    "people-make-ideas": {"culture-size": "More heads, more finds.", "malthus": "More food, more heads.", "synapse-wiring": "Doubled brain wiring sparks rare technical breakthroughs."},
    "city-scaling": {"division-of-labour": "Each does one thing.", "weak-ties": "News and chances travel through many passing acquaintances."},
    "city-ranks": {"compounding-luck": "Towns grow by chance shares, whatever their size."},
    "chain-of-command": {"circles-of-friends": "One can know only a few.", "rank-two-ways": "People follow those they fear or respect."},
    "empire-lifetime": {"chain-of-command": "An empire lasts only while its ranks obey.", "war-sizes": "A ruinous war can come in any century."},
    "empire-cycles": {"malthus": "Pay falls when many seek work.", "rank-two-ways": "Too many want the top.", "chain-of-command": "There are only few posts at the top."},
    "lanchester": {"stock-and-flow": "Each side is a store that shrinks as fighters fall.", "group-against-group": "People fight as groups, at risk to themselves."},
    "arms-race": {"hawk-dove": "Neither dares to yield.", "stock-and-flow": "Arms are paid from one purse.", "group-against-group": "Rivalry has made groups wary of outsiders."},
    "war-sizes": {"compounding-luck": "Wars that go on can grow by chance multiples.", "arms-race": "Each side answers the other, so wars can grow."},
    "moral-equilibrium": {"reciprocity": "They will meet again.", "nash": "A promise holds when neither gains by breaking it.", "story-shield": "Norms hold best where witnesses strip excuses."},
    "inequality-frontier": {"malthus": "Full land keeps most people near bare need.", "kleiber": "Every body needs its food, even at rest.", "chain-of-command": "Ranks let a few collect what is left over."},
    "one-complexity": {"chain-of-command": "Size needs ranks.", "one-for-all": "Many who deal together need shared money and writing.", "people-make-ideas": "And brings tools."},
    "one-for-all": {"comparative-advantage": "Trade gives many people reason to deal together.", "nash": "Once all use one rule, nobody gains by leaving."},
    "watch-enough": {"entropy": "Chance evens out in the many."},
    "every-knob": {"watch-enough": "Few cases carry luck, and extra knobs fit that luck."},
    "what-is-copied": {"entropy": "Every copy decays."},

    # ---- trade and markets
    "comparative-advantage": {"supply-demand": "Goods flow from where they are cheap to where dear.", "moral-equilibrium": "And trusts the swap."},
    "supply-demand": {"reward-learning": "Buyers and sellers correct their offers after each surprise.", "division-of-labour": "Who makes one thing must buy the rest."},
    "nash": {"reward-learning": "Each learns to answer."},
    "hidden-knowledge": {"supply-demand": "Buyers pay for what they expect.", "signal-detection": "Buyers who cannot tell go by the odds."},
    "signalling": {"hidden-knowledge": "Something is hidden.", "nash": "Each side acts on what the other will believe."},
    "agent-owner": {"hidden-knowledge": "Effort is hard to see.", "reward-learning": "Pay steers.", "division-of-labour": "Split jobs mean one person works for another."},
    "firm-boundary": {"hidden-knowledge": "Bargaining outside costs.", "agent-bargain": "Once you have invested, a supplier can squeeze you.", "agent-owner": "Inside the firm, effort must be watched or paid for."},
    "few-sellers": {"nash": "Each reckons with the other.", "supply-demand": "Less brought, higher price."},
    "production-growth": {"people-make-ideas": "Know-how grows.", "stock-and-flow": "Machines wear out until savings only replace them.", "weak-link": "Extra machines help little when hands are the limit."},
    "ideas-harder": {"people-make-ideas": "New ideas come from people at work on them."},
    "learning-curve": {"reward-learning": "One learns by doing.", "division-of-labour": "The same step, again and again."},
    "adoption-curve": {"tribal-copying": "One takes what others have.", "stock-and-flow": "Each buyer leaves fewer who are still without."},
    "gravity-trade": {"comparative-advantage": "Both gain.", "supply-demand": "Miles add to the price, so less is bought."},
    "money-prices": {"supply-demand": "More of it is worth less.", "one-for-all": "One coin for all deals."},
    "cost-disease": {"production-growth": "Some work gets faster.", "supply-demand": "Pay follows everywhere."},
    "compounding-luck": {"watch-enough": "Over many steps luck averages out to the typical rate."},
    "firm-sizes": {"compounding-luck": "Growth by share.", "firm-survival": "Small firms close and new ones take their place."},
    "wealth-tail": {"compounding-luck": "Wealth earns wealth."},
    "choke-point": {"weak-link": "A missing part that nothing replaces stops the whole.", "comparative-advantage": "One makes it for all.", "stock-and-flow": "Stocks run out."},
    "stars-and-luck": {"firm-sizes": "A few giants make a small edge worth much.", "supply-demand": "Big firms outbid each other for the best.", "tribal-copying": "All look where others look."},
    "random-walk-prices": {"supply-demand": "News moves the price.", "nash": "Any pattern rivals can spot is soon traded away.", "watch-enough": "Separate surprises partly cancel as they add up."},
    "debt-spiral": {"stock-and-flow": "Debt is a store: interest flows in, payments flow out.", "moral-equilibrium": "A promise to pay later."},

    # ---- people, firms and states today
    "people-by-age": {"stock-and-flow": "Born, older, gone.", "gompertz-ageing": "Who dies when."},
    "earnings-by-school": {"supply-demand": "Skill is wanted.", "reward-learning": "People gain skill at school and at work."},
    "career-steps": {"compounding-luck": "Then chance adds up.", "supply-demand": "What a skill fetches can change for good."},
    "ladder-of-income": {"earnings-by-school": "School is bought.", "hamilton": "Parents spend what they have on their own children.", "career-steps": "Each life's own luck wears the lead down."},
    "success-by-luck": {"tribal-copying": "Which work takes off depends on others copying others.", "entropy": "Blind luck favours no place in the row."},
    "weak-ties": {"circles-of-friends": "Far more people are acquaintances than close friends."},
    "brokers": {"weak-ties": "Bridges carry news.", "hidden-knowledge": "Knowing what others do not is worth something."},
    "follower-growth": {"tribal-copying": "Many draw many."},
    "firm-survival": {"compounding-luck": "A bad year can end it.", "supply-demand": "Who costs more than the price must close."},
    "sales-fade": {"goodhart": "Part of a fast year was luck.", "adoption-curve": "Buyers run out."},
    "margin-fade": {"few-sellers": "High profit calls rivals.", "goodhart": "Part of a very good year was luck."},
    "leader-survival": {"moral-equilibrium": "Backers stay while they trust to be repaid.", "hawk-dove": "Rivals strike when the prize outweighs the danger.", "incumbent-vote": "Where people vote, governing costs votes."},
    "incumbent-vote": {"goodhart": "Winners were partly lucky, and luck falls back.", "reward-learning": "Hopes were too high."},
    "democracy-survival": {"moral-equilibrium": "Losers obey while they may win next time.", "hawk-dove": "Where life is good, grabbing power risks too much."},
    "war-onset": {"hawk-dove": "Fighting may pay.", "moral-equilibrium": "War starts where neither side can trust a deal."},
    "growth-fade": {"goodhart": "Part of a very good decade was luck.", "production-growth": "Copying gets harder near the front."},
    "power-shares": {"growth-fade": "Growth leads shrink, so shares shift ever more slowly.", "people-by-age": "Tomorrow's workers can already be counted."},
    "crowd-forecast": {"watch-enough": "Errors cancel in the many.", "tribal-copying": "Forecasters copy each other, so some errors are shared."},
    "tail-overweight": {"signal-detection": "Missing a jackpot feels costlier than small losses.", "present-bias": "Impatience pulls toward overnight windfalls.", "watch-enough": "Rare lucky winners stand out in small samples."},
    "framing-flip": {"loss-aversion": "Losses trigger risk-seeking while gains favour safety.", "anchoring-pull": "The wording sets the reference point."},
    "overconfidence-gap": {"confirmation-filter": "Minds collect confirming wins and forget misses.", "story-shield": "Self-deception makes projected confidence believable.", "rank-two-ways": "Confident display wins standing in the group."},
    "survivorship-blind": {"watch-enough": "Truncated samples hide the silent graveyard below.", "tail-overweight": "Visible winners dominate felt odds."},

    # ---- machines that think
    "landauer": {"entropy": "To wipe is to lose a way."},
    "moore": {"learning-curve": "Each doubling made the next cheaper.", "quantum-wave": "Chip switches work because electrons move as waves.", "rebound": "Cheaper chips sold more, which paid for the next."},
    "compute-growth": {"scaling-laws": "Bigger runs were sure to give better models.", "moore": "Chips get cheaper."},
    "scaling-laws": {"watch-enough": "The more it has read, the surer.", "every-knob": "A bigger model needs more text to earn its size."},
    "task-length": {"scaling-laws": "Fewer mistakes at each step.", "compute-growth": "Every year far more computing goes into training."},
    "price-of-thought": {"scaling-laws": "A small model that reads more can match a larger.", "learning-curve": "Better recipes with every run.", "moore": "Cheaper chips."},
    "rebound": {"supply-demand": "What is cheap is used more."},
    "weak-link": {"division-of-labour": "Split work has parts that no one tool speeds alike."},
    "task-automation": {"comparative-advantage": "Who does it for less.", "weak-link": "What is left decides.", "rebound": "Cheaper goods sell more and can bring work back."},
    "agent-bargain": {"nash": "Each reckons with the other's patience."},
    "power-queue": {"stock-and-flow": "What waits is what comes minus what goes."},
    "goodhart": {"watch-enough": "Part of a high score is luck."},
}

# laws that fell: no causes, therefore no place in the graph (the book still tells them)
FELL = ("baryon-surplus", "holofractal", "lithium-seven", "earth-cooling", "social-brain", "four-tempers", "doomsday-growth", "network-value", "coup-risk", "koomey")

OPEN = {
    "open-step": {
        "name": "How chemistry became a living cell", "era": "chemistry", "tier": "life",
        "says": "Chemistry explains parts, walls and copying circles; no lab has yet watched a whole living cell start from raw soup.",
    }
}


def order():
    """The laws from the foot up (parents first). Raises if a law stands on itself by some way round."""
    done, out, on_way = set(), [], set()

    def visit(x, way):
        if x in done:
            return
        if x in on_way:
            raise ValueError("goes round: " + " <- ".join(way[way.index(x):] + [x]))
        on_way.add(x)
        for p in STANDS_ON[x]:
            visit(p, way + [x])
        on_way.discard(x)
        done.add(x)
        out.append(x)

    for x in STANDS_ON:
        visit(x, [])
    return out


if __name__ == "__main__":
    import collections
    import json
    import pathlib

    ROOT = pathlib.Path(__file__).resolve().parents[2]
    book = {x["id"]: x for x in json.loads((ROOT / "Assets/Resources/Data/laws/laws.json").read_text(encoding="utf-8"))["laws"]}
    mine = set(STANDS_ON) - set(OPEN)
    print("in the book, not here:", sorted(set(book) - mine - set(FELL)))
    print("here, not in the book:", sorted(mine - set(book)))
    print("unknown parents:", sorted({p for v in STANDS_ON.values() for p in v} - set(STANDS_ON)))
    line, high = order(), {}
    for x in line:
        high[x] = 1 + max((high[p] for p in STANDS_ON[x]), default=-1)
    print(len(line), "laws,", sum(len(v) for v in STANDS_ON.values()), "links, highest", max(high.values()))
    print(sorted(collections.Counter(high.values()).items()))
    longest = [(w, x, p) for x, v in STANDS_ON.items() for p, w in v.items() if len(w.split()) > 10]
    print("reasons over ten words:", longest)
