#!/usr/bin/env python3
"""The chain of causes behind the present: writes Assets/Resources/Data/causes.json (read by Assets/Scripts/Causes).

Every node is a turning point the graph already draws (an anchor: epoch, life event, figure, war...) or a dated moment placed beside one.
Every link says in one line HOW the cause led to the effect, with the book or paper that makes the case. Jev (TypeSafe) judges each link:
  need    Would the effect have been unlikely without the cause? (0..1; picks the main chain, and the card says it in words)
  law     Which law of its tier carried it (a Choice; the link's card says it)
Jev's answers are cached in judgments.json, so a rebuild without a key gives the same file. The links are judgments, not measurements,
and the app says so.

    python3 Tools/causes/build.py            # rebuild; asks Jev only about links it has not judged
"""
import hashlib
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import jev  # noqa: E402

OUT = os.path.join(ROOT, "Assets/Resources/Data/causes.json")
CACHE = os.path.join(HERE, "judgments.json")
NOW = 2026

# id, label, when (years ago, or ("ce", year)), anchor to stand on (None: beside `near`), tier, one line
N = [
    ("big_bang", "Big Bang", 13787e6, "epoch:big_bang", "matter", "Space, matter and energy begin expanding from an extremely hot, dense state."),
    ("inflation", "Inflation", 13786.99e6, "epoch:inflation", "matter", "Space balloons in a split second and stretches tiny quantum ripples across the sky."),
    ("nuclei", "First nuclei", 13786.9e6, "epoch:bbn", "matter", "In the first minutes protons and neutrons fuse into hydrogen and helium."),
    ("atoms", "First atoms", 13786.6e6, "epoch:recombination", "matter", "The universe cools until electrons settle into atoms, and light runs free."),
    ("first_stars", "First stars", 13687e6, "epoch:first_stars", "matter", "Gas falls together until it burns, and forges the first carbon, oxygen and iron."),
    ("milky_way", "Milky Way", 13600e6, "epoch:milky_way_forms", "matter", "Small galaxies and gas merge into the galaxy the Sun would be born in."),
    ("heavy_elements", "Heavy elements", 10300e6, "epoch:cosmic_noon", "matter", "Star formation peaks, and dying stars scatter the stuff of rock and flesh."),
    ("solar_system", "Sun and planets", 4568e6, "epoch:solar_system_forms", "matter", "A cloud of gas and dust collapses into a star with a disk of grains."),
    ("earth", "The Earth forms", 4540e6, "epoch:earth_accretion", "matter", "Colliding bodies build a planet that melts into core and mantle."),
    ("moon", "Moon", 4510e6, "epoch:moon_impact", "matter", "A Mars-sized body strikes the young Earth; the debris becomes the Moon."),
    ("oceans", "First oceans", 4400e6, "epoch:first_oceans", "matter", "The crust cools enough to hold liquid water."),
    ("life", "Life", 3700e6, "lifeevent:earliest_life", "life", "Chemistry that copies itself: microbes in the early sea."),
    ("photosynthesis", "Photosynthesis", 3000e6, "lifeevent:oxygenic_photosynthesis", "life", "Microbes split water with sunlight and release oxygen as waste."),
    ("oxygen", "Oxygen fills the air", 2400e6, "lifeevent:great_oxidation", "life", "Waste oxygen builds up, poisons many microbes and makes the ozone shield."),
    ("complex_cells", "Complex cells", 1650e6, "lifeevent:first_eukaryotes", "life", "One cell swallows another and keeps it as its power plant."),
    ("bodies", "Many-celled bodies", 1050e6, "lifeevent:first_multicellular", "life", "Cells divide the work and live, and die, for the whole body."),
    ("snowball", "Snowball Earth", 717e6, "lifeevent:snowball_earth", "life", "Ice reaches the tropics, then melts into fertile seas."),
    ("animals", "Cambrian explosion", 538.8e6, "lifeevent:cambrian_explosion", "life", "Eyes, shells and hunters: most animal body plans appear."),
    ("land_plants", "Plants on land", 470e6, "lifeevent:first_land_plants", "life", "Plants leave the water and turn rock into soil."),
    ("four_legs", "Four legs on land", 370e6, "lifeevent:tetrapods_on_land", "life", "Fish with limb-like fins walk ashore."),
    ("great_dying", "Great Dying", 251.9e6, "lifeevent:end_permian_extinction", "life", "Siberian eruptions heat and acidify the planet; most species vanish."),
    ("mammals", "First mammals", 225e6, "lifeevent:first_mammals", "life", "Small, warm-blooded and nocturnal, they live in the dinosaurs' shadow."),
    ("flowers", "Flowers and fruit", 130e6, "lifeevent:first_flowers", "life", "Plants pay animals to carry their pollen and seeds."),
    ("asteroid", "Asteroid", 66.0e6, "epoch:chicxulub", "matter", "A rock 10 km wide strikes the Yucatan and shuts off the sunlight."),
    ("primates", "Primates", 57e6, "clade:primates", "life", "Grasping hands, forward eyes and long childhoods in the trees."),
    ("grasslands", "Grasslands", 20e6, "lifeevent:grasslands_spread", "life", "The climate dries and forests open into savanna."),
    ("upright", "Walking upright", 7e6, "lifeevent:first_hominins", "life", "An African ape stands up, and its hands are free."),
    ("tools", "Stone tools", 3.3e6, "lifeevent:first_stone_tools", "life", "A sharp edge opens meat and marrow."),
    ("ice_ages", "Ice ages", 2.58e6, "epoch:ice_ages", "matter", "Climate swings between cold and warm, again and again."),
    ("fire", "Fire", 1.0e6, "lifeevent:control_of_fire", "life", "Cooking gives more energy for less gut, and evenings to talk."),
    ("sapiens", "Homo sapiens", 0.3e6, "lifeevent:homo_sapiens", "life", "Language and shared culture: knowledge builds faster than genes change."),
    ("out_of_africa", "Out of Africa", 0.07e6, "lifeevent:out_of_africa", "life", "Bands of strangers who cooperate settle every continent."),
    ("warm_climate", "A steady climate", 11.7e3, "epoch:holocene", "matter", "The last ice age ends and the weather settles down."),
    ("farming", "Farming", 11.5e3, "lifeevent:agriculture", "life", "People plant grain and herd animals, and stay."),
    ("cities", "Cities and kings", ("ce", -3500), None, "humans", "Stored grain feeds priests, smiths, soldiers and rulers."),
    ("writing", "Writing", ("ce", -3300), None, "humans", "Marks on clay count grain, debts and taxes, then keep laws and stories."),
    ("bronze", "Bronze", ("ce", -3000), None, "humans", "Copper and tin, traded over long distances, arm a small elite."),
    ("written_law", "Written law", ("ce", -1754), "figure:hammurabi", "humans", "Rules that outlive the ruler and bind strangers."),
    ("iron", "Iron", ("ce", -1200), None, "humans", "A metal found almost everywhere puts tools and weapons in many hands."),
    ("coins", "Coins", ("ce", -560), "figure:croesus", "humans", "Stamped metal lets strangers trade without trust."),
    ("ethics", "Universal ethics", ("ce", -480), "figure:buddha", "humans", "From Greece to China, teachers ask how to live with everyone, not only kin."),
    ("rome", "Roman peace", ("ce", -27), "figure:augustus", "humans", "One law, one sea and paved roads from Britain to Syria."),
    ("paper", "Paper", ("ce", 105), "figure:cai_lun", "humans", "A cheap sheet to write on."),
    ("church", "Christian empire", ("ce", 313), "figure:constantine_the_great", "humans", "A faith open to anyone becomes the empire's own."),
    ("islam", "Islam", ("ce", 622), "figure:muhammad", "humans", "One faith and one language from Spain to Central Asia."),
    ("algebra", "Algebra", ("ce", 820), "figure:al_khwarizmi", "humans", "Indian numerals and general rules for solving for the unknown."),
    ("mongols", "Mongol peace", ("ce", 1206), "figure:genghis_khan", "humans", "One power from China to the Black Sea opens Eurasia end to end."),
    ("plague", "Black Death", ("ce", 1347), None, "humans", "Plague kills about a third of Europe, and labour becomes dear."),
    ("printing", "Printing press", ("ce", 1450), "figure:gutenberg", "humans", "Ideas are copied faster than they can be banned."),
    ("americas", "Atlantic crossed", ("ce", 1492), "figure:columbus", "humans", "Two halves of humanity meet; crops, silver, disease and slaves cross the sea."),
    ("reformation", "Reformation", ("ce", 1517), "figure:martin_luther", "humans", "One monk's argument splits the church."),
    ("company", "Shareholder company", ("ce", 1602), None, "humans", "Thousands of owners pool risk in a body that does not die with them."),
    ("science", "Science", ("ce", 1687), "figure:isaac_newton", "humans", "One set of laws for falling apples and orbiting moons, tested in public."),
    ("consent", "Rule by consent", ("ce", 1689), "figure:john_locke", "humans", "Power is lent by the governed and can be taken back."),
    ("steam", "Steam engine", ("ce", 1769), "figure:james_watt", "humans", "Coal does the work of muscles."),
    ("republic", "American republic", ("ce", 1776), "figure:george_washington", "humans", "A large country without a king, under a written constitution."),
    ("electricity", "Electricity", ("ce", 1831), "figure:michael_faraday", "humans", "A moving magnet makes a current."),
    ("railways", "Railways", ("ce", 1830), "extractionevent:steam_railways", "humans", "Iron roads join markets and armies."),
    ("germs", "Germ theory", ("ce", 1862), "figure:louis_pasteur", "humans", "Disease has a cause that can be washed, boiled and vaccinated away."),
    ("mass_production", "Mass production", ("ce", 1913), "figure:henry_ford", "humans", "The moving line makes goods cheap and wages high."),
    ("fertilizer", "Nitrogen from air", ("ce", 1913), None, "humans", "Factories fix nitrogen and feed about half of everyone alive."),
    ("great_war", "First World War", ("ce", 1914), None, "humans", "Alliances and timetables turn one murder into a world war."),
    ("communism", "Party state", ("ce", 1917), "figure:lenin", "humans", "One party takes the whole state and the whole economy."),
    ("world_war", "Second World War", ("ce", 1939), None, "humans", "The deadliest contest of states in history."),
    ("dollar", "Dollar order", ("ce", 1944), None, "humans", "The one undamaged industrial power writes the rules of trade and money."),
    ("bomb", "Nuclear weapons", ("ce", 1945), "figure:j_robert_oppenheimer", "humans", "Each side can destroy the other, so neither moves first."),
    ("computer", "Computer", ("ce", 1945), "figure:alan_turing", "humans", "One machine that can follow any rules you can write down."),
    ("transistor", "Transistor", ("ce", 1947), None, "humans", "A switch without moving parts that halves in size every few years."),
    ("billions", "Billions of people", ("ce", 1950), None, "humans", "Children survive, harvests grow, and humanity triples in a lifetime."),
    ("pill", "Planned births", ("ce", 1960), "figure:betty_friedan", "humans", "Women can plan when to have children, and so plan careers."),
    ("china_opens", "China opens", ("ce", 1978), "figure:deng_xiaoping", "humans", "A fifth of humanity joins the world market."),
    ("web", "World Wide Web", ("ce", 1989), "figure:tim_berners_lee", "humans", "Every page can point to every other."),
    ("smartphone", "Smartphone", ("ce", 2007), "figure:steve_jobs", "humans", "A computer, a camera and a map in every pocket."),
    ("feeds", "Social feeds", ("ce", 2009), None, "humans", "Everyone can be seen by everyone, and attention becomes a currency."),
    ("ai", "Machine intelligence", ("ce", 2022), None, "humans", "Machines trained on what people wrote answer in plain language."),
    ("now", "Now", ("ce", 2026), "now", "humans", "Eight billion people, one economy, one network."),
]

# where a node without an anchor stands: beside an existing one (its place across the branch), at its own date
NEAR = {
    "cities": "civ:amorites", "writing": "civ:amorites", "bronze": "civ:aegeans", "iron": "civ:hittites", "plague": "civ:papacy", "company": "civ:britain",
    "fertilizer": "civ:holy_roman_empire", "great_war": "civ:holy_roman_empire", "world_war": "civ:holy_roman_empire", "dollar": "civ:united_states",
    "transistor": "civ:united_states", "billions": "civ:indians", "feeds": "civ:united_states", "ai": "civ:united_states",
}

# cause, effect, how, who makes the case
E = [
    ("big_bang", "nuclei", "For a few minutes everything was hot enough to fuse.", "Planck 2018; Weinberg 1977"),
    ("big_bang", "atoms", "Expansion cooled the glow until electrons could settle down.", "Planck 2018"),
    ("inflation", "milky_way", "Stretched quantum ripples became the dense spots where galaxies gathered.", "Planck 2018"),
    ("nuclei", "first_stars", "Hydrogen was the fuel. Gravity squeezed it until it burned.", "Bromm & Larson 2004"),
    ("atoms", "first_stars", "Freed from the grip of light, gas could fall into clumps.", "Bromm & Larson 2004"),
    ("first_stars", "heavy_elements", "Stars forge carbon, oxygen and iron, then burst and scatter them.", "Burbidge et al. 1957"),
    ("first_stars", "milky_way", "Stars and gas gathered in dark-matter halos and merged.", "Helmi 2020"),
    ("heavy_elements", "solar_system", "Dead stars had salted the gas with rock and metal.", "Burbidge et al. 1957"),
    ("milky_way", "solar_system", "The galaxy's disk held the cold cloud the Sun fell out of.", "Helmi 2020"),
    ("solar_system", "earth", "Grains stuck, collided and grew into planets.", "Chambers 2004"),
    ("earth", "moon", "A crowded young system meant giant collisions.", "Canup & Asphaug 2001"),
    ("earth", "oceans", "Steam from the molten planet rained out as the crust cooled.", "Wilde et al. 2001"),
    ("oceans", "life", "Liquid water let chemistry run until it copied itself.", "Lane 2015"),
    ("moon", "life", "Tides and a steady tilt kept the shores rhythmic and the climate mild.", "Lathe 2004 (debated)"),
    ("life", "photosynthesis", "Cells that ate sunlight never ran out of food.", "Lane 2002"),
    ("photosynthesis", "oxygen", "The waste of microbes filled the sky.", "Lyons et al. 2014"),
    ("oxygen", "complex_cells", "Burning food with oxygen yields far more energy.", "Lane 2015"),
    ("complex_cells", "bodies", "Energy-rich cells could specialise and live as one.", "Lane 2015"),
    ("snowball", "animals", "The thaw fertilised the seas, and oxygen rose.", "Knoll 2003"),
    ("bodies", "animals", "Once some bodies hunted, all the rest needed shells, eyes and speed.", "Knoll 2003"),
    ("oxygen", "land_plants", "Oxygen made the ozone shield that let life leave the water.", "Lane 2002"),
    ("animals", "four_legs", "Backbones that began in the sea later carried bodies ashore.", "Shubin 2008"),
    ("land_plants", "four_legs", "Plants built the soil, the shade and the food that animals followed.", "Shubin 2008"),
    ("four_legs", "mammals", "The first walkers' heirs split into reptiles and our own line.", "Brusatte 2022"),
    ("great_dying", "mammals", "The survivors were small, warm and awake at night.", "Brusatte 2022"),
    ("land_plants", "flowers", "Plants on land learned to trade: nectar and fruit for transport.", "Sussman 1991"),
    ("asteroid", "primates", "With the dinosaurs gone, small mammals grew into their places.", "Alvarez et al. 1980; Brusatte 2022"),
    ("mammals", "primates", "Warm blood, milk and a big brain were already there.", "Brusatte 2022"),
    ("flowers", "primates", "Fruit and insects in the trees rewarded hands and colour vision.", "Sussman 1991"),
    ("grasslands", "upright", "As forests thinned, apes that walked could cross open ground.", "Potts 1998"),
    ("primates", "upright", "Hands made for branches could carry and make.", "Shubin 2008"),
    ("upright", "tools", "Walking on two legs freed the hands.", "Harmand et al. 2015"),
    ("tools", "fire", "Meat and marrow fed the larger brain that tamed fire.", "Wrangham 2009"),
    ("fire", "sapiens", "Cooked food took over the gut's work, and brains took the energy.", "Wrangham 2009"),
    ("ice_ages", "sapiens", "Swinging climates rewarded minds that could plan and adapt.", "Potts 1998"),
    ("sapiens", "out_of_africa", "Language let strangers cooperate, so bands could go anywhere.", "Boyd & Richerson 2005"),
    ("out_of_africa", "farming", "People were everywhere when the weather settled; farming began many times.", "Diamond 1997"),
    ("warm_climate", "farming", "A steady climate made planting worth the wait.", "Richerson, Boyd & Bettinger 2001"),
    ("farming", "cities", "Stored grain fed people who did not farm.", "Diamond 1997"),
    ("cities", "writing", "Temples had to count grain, debts and taxes.", "Schmandt-Besserat 1992"),
    ("cities", "bronze", "Rulers could pay for smiths and for tin from far away.", "Diamond 1997"),
    ("writing", "written_law", "A rule on stone outlives the ruler.", "Roth 1997"),
    ("bronze", "iron", "When the tin trade collapsed, smiths turned to the metal under their feet.", "Cline 2014"),
    ("iron", "coins", "More land under the plough and more soldiers to pay: markets grew.", "Graeber 2011"),
    ("coins", "ethics", "Markets of strangers raised the question of how to treat strangers.", "Graeber 2011; Bellah 2011"),
    ("writing", "ethics", "Written down, ideas could be argued with across generations.", "Bellah 2011"),
    ("iron", "rome", "Iron armed citizen armies large enough to hold a sea.", "Diamond 1997"),
    ("written_law", "rome", "One written law could govern many peoples.", "Bellah 2011"),
    ("ethics", "church", "A message for everyone could bind an empire of strangers.", "Stark 1996"),
    ("rome", "church", "Roman roads and one sea carried it.", "Stark 1996"),
    ("church", "islam", "One God for all peoples was already the idea of the age.", "Bellah 2011"),
    ("islam", "algebra", "One language gathered Greek, Persian and Indian learning.", "Gutas 1998"),
    ("mongols", "plague", "The peace that let caravans cross Asia let plague cross too.", "McNeill 1976"),
    ("paper", "printing", "Without cheap paper there is nothing worth printing on.", "Eisenstein 1979"),
    ("plague", "printing", "With labour scarce, machines that saved it began to pay.", "Herlihy 1997"),
    ("mongols", "americas", "Tales of Asia's wealth sent Europeans looking for a way by sea.", "McNeill 1976"),
    ("printing", "reformation", "Luther's arguments outran the bishops.", "Eisenstein 1979"),
    ("printing", "science", "Scholars far apart could check the same page and correct it.", "Eisenstein 1979"),
    ("algebra", "science", "Numerals and equations gave nature a language.", "Gutas 1998"),
    ("americas", "company", "Ocean trade was too risky for one purse, so thousands bought shares.", "Micklethwait & Wooldridge 2003"),
    ("reformation", "consent", "Wars over faith taught Europe to limit what rulers may command.", "Skinner 1978"),
    ("science", "steam", "Pressure, vacuum and measurement turned craft into engineering.", "Mokyr 2016"),
    ("company", "steam", "Investors could back machines, not only voyages.", "Allen 2009"),
    ("americas", "steam", "Atlantic trade raised wages in Britain, where coal was cheap.", "Allen 2009"),
    ("consent", "republic", "The colonists built a state on the argument.", "Bailyn 1967"),
    ("americas", "republic", "Settlers an ocean away learned to govern themselves.", "Bailyn 1967"),
    ("steam", "railways", "Put the engine on wheels.", "Allen 2009"),
    ("science", "electricity", "Experiment showed that magnets and currents are one thing.", "Mokyr 2016"),
    ("science", "germs", "The microscope and the controlled trial found the culprit.", "Mokyr 2016"),
    ("electricity", "mass_production", "Electric motors let the line move and the worker stand still.", "David 1990"),
    ("republic", "mass_production", "One vast free market rewarded whoever made things cheapest.", "Chandler 1977"),
    ("electricity", "fertilizer", "Cheap power and high-pressure chemistry fixed nitrogen from the air.", "Smil 2001"),
    ("railways", "great_war", "Mobilisation by timetable could not be stopped once begun.", "Taylor 1969"),
    ("great_war", "communism", "Defeat and hunger broke the Russian state.", "Tooze 2014"),
    ("great_war", "world_war", "An unfinished peace and a ruined economy brought revenge to power.", "Tooze 2014"),
    ("mass_production", "world_war", "Factories could now arm millions.", "Tooze 2006"),
    ("world_war", "dollar", "It left one industrial power standing and the rest in its debt.", "Eichengreen 2011"),
    ("world_war", "bomb", "Fear that the enemy would build it first paid for it.", "Rhodes 1986"),
    ("science", "bomb", "Physicists knew how much energy sits in mass.", "Rhodes 1986"),
    ("world_war", "computer", "Codes and gunnery paid for the first electronic computers.", "Dyson 2012"),
    ("algebra", "computer", "A procedure anyone can follow is one a machine can follow.", "Dyson 2012"),
    ("electricity", "transistor", "Switches made from electrons, with nothing that moves.", "Miller 2022"),
    ("bomb", "transistor", "Missiles needed tiny electronics and bought the first chips.", "Miller 2022"),
    ("germs", "billions", "Clean water, vaccines and soap kept children alive.", "Deaton 2013"),
    ("fertilizer", "billions", "Harvests grew faster than people.", "Smil 2001"),
    ("germs", "pill", "When children survive, families choose to have fewer.", "Deaton 2013"),
    ("mass_production", "pill", "Offices and machines paid women for work that did not need muscle.", "Goldin & Katz 2002"),
    ("communism", "china_opens", "The plan failed so badly that the party tried markets.", "Vogel 2011"),
    ("dollar", "china_opens", "Open seas and open markets let a poor country grow by selling.", "Vogel 2011"),
    ("computer", "web", "Machines that follow rules could be taught to talk to each other.", "Abbate 1999"),
    ("bomb", "web", "The network was first built with Cold War research money.", "Abbate 1999"),
    ("transistor", "smartphone", "Sixty years of halving put a computer in a pocket.", "Miller 2022"),
    ("web", "smartphone", "There was already a world to connect to.", "Isaacson 2011"),
    ("china_opens", "smartphone", "Factories in China could make them by the hundred million.", "Miller 2022"),
    ("smartphone", "feeds", "A camera and an audience in every pocket.", "Haidt 2024"),
    ("web", "feeds", "Pages by everyone needed something to rank them.", "Haidt 2024"),
    ("transistor", "ai", "Chips made for games turned out to be made for learning.", "Miller 2022"),
    ("web", "ai", "Billions of pages became the textbook.", "Kaplan et al. 2020"),
    ("computer", "ai", "Turing asked whether machines can think, and how we would know.", "Turing 1950"),
    ("ai", "now", "Work that needed a mind can be bought by the word.", "Eloundou et al. 2023"),
    ("feeds", "now", "Fame and money now move at the speed of a feed.", "Haidt 2024"),
    ("china_opens", "now", "Two economic powers answer each other move for move.", "Vogel 2011"),
    ("dollar", "now", "Most of the world still borrows, saves and trades in dollars.", "Eichengreen 2011"),
    ("billions", "now", "More people are alive than ever, and most of them are in Asia and Africa.", "UN WPP 2024"),
    ("pill", "now", "Women earn, choose and lead, and families are small.", "Goldin & Katz 2002"),
    ("bomb", "now", "Great powers compete with tariffs and chips, not with armies.", "Schelling 1966"),
]

LAWS = {
    "gravity_and_heat": "Matter falls together, heats, cools or spreads by the laws of physics",
    "chemistry": "Atoms and molecules combine or react",
    "energy_capture": "Someone or something finds a way to get or use more energy",
    "natural_selection": "Those better suited to conditions leave more descendants",
    "chance_disaster": "A disaster clears the way for others",
    "cooperation_and_trade": "People or cells gain by working together or exchanging",
    "rivalry_and_war": "Fear of rivals or a contest between groups drives it",
    "imitation_of_ideas": "Ideas, methods or beliefs are copied and improved from mind to mind",
    "hierarchy_and_rule": "Rulers, institutions or laws organise many people",
}

# the same laws as the card says them, each with the tier it rules (None: that of the effect); LAWS stays as Jev was asked: another
# wording would be another question
SAY = {
    "gravity_and_heat": ("matter", "matter falls together, heats and cools"),
    "chemistry": ("matter", "atoms join and come apart"),
    "energy_capture": (None, "whoever finds more energy can do more"),
    "natural_selection": ("life", "the better suited leave more descendants"),
    "chance_disaster": (None, "when some fall, others take their place"),
    "cooperation_and_trade": (None, "working together pays"),
    "rivalry_and_war": ("humans", "fear of rivals drives people on"),
    "imitation_of_ideas": ("humans", "ideas are copied and improved"),
    "hierarchy_and_rule": ("humans", "rules and ranks let many act as one"),
}


def key(e):
    return hashlib.sha1("|".join(e).encode()).hexdigest()[:12]


def judge(edges, names, blurbs):
    cache = json.load(open(CACHE)) if os.path.exists(CACHE) else {}
    todo = [e for e in edges if key(e) not in cache]
    if todo and not jev.available():
        print(f"no Jev credential: {len(todo)} links keep no judgment"); return cache
    for i in range(0, len(todo), 12):
        part = todo[i:i + 12]; q = {}
        for e in part:
            link = {"cause": f"{names[e[0]]}: {blurbs[e[0]]}", "effect": f"{names[e[1]]}: {blurbs[e[1]]}", "how": e[2]}
            text = f"Cause: {link['cause']} Effect: {link['effect']} Explanation: {link['how']}"
            q["need_" + key(e)] = {"type": "noul", "instructions": f"{text} Would this effect have been unlikely, or very different, if this cause had never happened?",
                                   "criteria": {"true": "The effect depends on the cause: without it, the effect does not happen or takes a very different form", "false": "The effect would most likely have come about in much the same way anyway"}}
            q["law_" + key(e)] = {"type": "choice", "instructions": f"{text} Which kind of process does the explanation describe?", "criteria": LAWS}
        r = jev.call("Links between turning points in the history of the universe, of life and of people. Each question describes one cause, one effect and how one led to the other.", q)
        for e in part:
            a, b = r["answers"]["need_" + key(e)], r["answers"]["law_" + key(e)]
            cache[key(e)] = {"from": e[0], "to": e[1], "need": a, "law": b, "model": r.get("model")}
        json.dump(cache, open(CACHE, "w"), indent=1); print(f"judged {i + len(part)}/{len(todo)}")
    return cache


def main():
    assert SAY.keys() == LAWS.keys(), "every law needs its plain words"
    ids = [n[0] for n in N]; assert len(ids) == len(set(ids)), "duplicate node"
    names = {n[0]: n[1] for n in N}; blurbs = {n[0]: n[5] for n in N}
    ya = {n[0]: (NOW - n[2][1] if isinstance(n[2], tuple) else n[2]) for n in N}
    for a, b, how, ref in E:
        assert a in names and b in names, (a, b); assert ya[a] >= ya[b], f"{a} comes after {b}"; assert len(how) <= 80, how
    for n in ids:
        assert n in ("big_bang", "inflation", "mongols", "paper", "snowball", "great_dying", "asteroid", "grasslands", "ice_ages", "warm_climate") or any(e[1] == n for e in E), f"{n} has no cause"
        assert n == "now" or any(e[0] == n for e in E), f"{n} leads nowhere"
    cache = judge(E, names, blurbs)
    out = {"note": "The chain of causes behind the present. Nodes are turning points; links are judgments: 'need' is Jev's probability that the effect would have been unlikely or very different without the cause, 'law' the process it judged the link to describe. 'ref' is the work that argues the link.",
           "generated": "Tools/causes/build.py", "laws": [{"id": k, "text": v, "tier": SAY[k][0] or "", "say": SAY[k][1]} for k, v in LAWS.items()],
           "nodes": [{"id": n[0], "name": n[1], "yearsAgo": ya[n[0]], "year": n[2][1] if isinstance(n[2], tuple) else 0, "anchor": n[3] or "", "near": NEAR.get(n[0], ""), "tier": n[4], "blurb": n[5]} for n in N], "links": []}
    for e in E:
        c = cache.get(key(e)); need = law = sure = None
        if c:
            need, law = round(c["need"]["noul"], 2), c["law"]["choice"]; sure = round(c["law"]["probabilities"][law], 2)
        out["links"].append({"from": e[0], "to": e[1], "how": e[2], "ref": e[3], "need": need, "law": law, "lawP": sure})
    json.dump(out, open(OUT, "w"), indent=1, ensure_ascii=False)
    print(f"{len(N)} nodes, {len(E)} links -> {os.path.relpath(OUT, ROOT)}")


if __name__ == "__main__":
    main()
