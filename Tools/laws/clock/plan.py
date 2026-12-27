"""What is asked of the laws, at which clock, and who should win. Locked before the first score (LOCK); the words are in PLAN.md.

Each law: (id, mother form, where its numbers come from, how it reckons). Where the numbers come from:
    outside   from elsewhere: constants, counts or measurements of something other than the thing foretold, known before the clock
    others    learned from other things of the same kind, before the clock
    half      the number that decides the shape comes from outside, the rest is fitted to the line itself
    curve     everything is fitted to the line itself
    given     uses something that came after the clock: shows what the law is worth, never counts as a forecast
    simple    a simple guess (in tables)
expect: (who wins, how sure of 100). ending: did the one who wrote this know how it went? "yes", "partly", "no".
own: the thing's own clock, in the unit of the case: the time in which it doubles, turns round or forgets.
"""

ALL = ["stays", "last-pace", "usual-pace", "usual-level"]
CASES = []


def case(id, tier, name, question, unit, kind, laws, expect, why, ending, **k):
    p = dict(id=id, tier=tier, name=name, question=question, unit=unit, kind=kind, laws=laws, expect=expect, why=why, ending=ending,
             measure="abs", simple=ALL if kind == "line" else ["base-rate"] if kind == "chance" else [i for i, _, n, _ in laws if n == "simple"], clocks=[], ahead=[])
    p.update(k)
    if p["measure"] == "log":
        p.setdefault("cap", 3.0)
    CASES.append(p)


# ============================================================== matter

case("helium", "matter", "One second after the start", "How much of all ordinary stuff will be helium twenty minutes later?", "share by weight", "table",
     [("race", "balance", "outside", "The book's helium-fraction: neutrons and protons keep their balance until space grows too fast for them; then neutrons only decay, and what is left goes into helium. "
                                    "Numbers: life of the neutron, its extra weight, three neutrinos, light for each particle."),
      ("balance-kept", "balance", "outside", "The balance holds until helium can form, at 0.07 MeV: n/p = e^(-1.293/0.07)."),
      ("as-it-stands", "symmetry", "simple", "The neutrons that the balance gives at one second (0.86 MeV) all end in helium: Y = 2n/(n+p).")],
     ("race", 97), "Two speeds are known from the laboratory, so the moment when one overtakes the other is known too.", "yes", measure="log")

case("sky-warmth", "matter", "Looking back along the light", "How warm was the sky, seen from far galaxies, when their light set out?", "kelvin", "table",
     [("stretch", "symmetry", "outside", "2.7255 K times (1 + z)."), ("stays", "symmetry", "simple", "2.7255 K at all times: a sky lit by starlight or by empty space.")],
     ("stretch", 98), "Space stretches light, and nothing else happens to it on the way.", "yes", measure="log")

case("galaxy-ring", "matter", "380,000 years after the start", "How far apart will galaxies like to stand today?", "million parsecs, times h", "table",
     [("sound", "spread", "outside", "How far sound ran in the hot soup before the light broke free, with dark matter as the first light gives it (Planck 2018), times h = 0.6736."),
      ("without-dark-matter", "spread", "outside", "The same with ordinary matter only."),
      ("light", "spread", "simple", "How far light itself could run by then.")],
     ("sound", 97), "The size of the ring was fixed in one moment and only stretched since.", "yes", measure="log")

case("elements", "matter", "Mendeleev's table, 1871", "What does an element weigh, how dense is it, at what warmth does it melt, if it is hidden and only its neighbours are known?", "", "table",
     [("table", "symmetry", "others", "The mean of the neighbours left, right, above and below in the table; at least three of the four must be there."),
      ("by-weight", "symmetry", "simple", "The mean of the two next to it in the order of weight."),
      ("usual", "symmetry", "simple", "The mean of all elements (of the logarithms).")],
     ("table", 80), "Properties come round again: the neighbours above and below know something that weight alone does not.", "partly", measure="log",
     more="Items: every element with proton number 3 to 83 that has at least three neighbours, once each for atomic weight, density of the solid or liquid and melting point in kelvin.")

case("comet", "matter", "Halley's comet, run backward", "When did the comet come before, back to 240 BC?", "days before 9 February 1986", "line",
     [("gravity", "pull", "outside", "Newton's pull of the Sun and the planets Venus to Neptune on the comet, started from its measured orbit of 1986 alone, step by step backward. No push by its own gas."),
      ("last-three", "chase", "curve", "The mean of the last three periods, again and again.")],
     ("gravity", 97), "One cause, few bodies, nothing in the way. It goes wrong when the comet passes close to the Earth, because then small errors grow.", "partly",
     clocks=[2, 5, 10, 15, 20], ahead=[1, 2, 5, 10], own=1, more="t = number of the return, counted back from 1986 (0); x = days before the return of 1986. Dates from the old records as Yeomans and Kiang (1981) list them.")

case("tides", "matter", "The harbour of San Francisco", "How high will the water stand, one month to a hundred years later?", "metres", "line",
     [("moon-and-sun", "pull", "half", "Thirty or so waves whose periods are given by the paths of the Earth, Moon and Sun; their heights and moments fitted to the last 365 days, with the 18.6-year swing of the Moon's path as theory gives it."),
      ("one-wave", "chase", "curve", "The one wave between 10 and 30 hours that fits the last 365 days best.")],
     ("moon-and-sun", 97), "The periods come from the sky, not from the harbour, and they keep for ages.", "partly", ahead=[30, 365, 3650, 18262, 36524], least=2000, gap=0.05, own=0.5,
     more="t in days. Known: hourly heights of the 365 days before the clock. 24 clocks spread over the second year of the record (runs()).")

case("weather", "matter", "Twelve towns", "How warm will the day be, one day to two weeks ahead?", "kelvin", "line",
     [("usual-for-the-date", "balance", "half", "The mean of that date (15 days around it) in the 30 years before."),
      ("fades-back", "balance", "half", "The usual for the date, plus today's distance from it, shrinking by a constant share each day; the share learned from the 30 years before.")],
     ("fades-back", 90), "The air forgets within days, the seasons do not. What is known today is worth something for a week.", "partly", ahead=[1, 2, 3, 5, 7, 10, 14], least=3000, gap=0.01, own=4,
     more="Twelve stations on all continents, daily means, 40 clocks each, picked by a fixed seed from 1990 to 2024 (runs()). For comparison only: what a great computing centre says its own miss is.")

case("sunspots", "matter", "Spots on the Sun", "How many spots will the Sun have?", "yearly mean number", "line",
     [("memory", "chase", "curve", "A line that remembers its last nine years (fits.memory, p = 9)."), ("eleven-years-ago", "chase", "half", "The same as eleven years before (22 for the longest distance)."),
      ("one-wave", "chase", "curve", "The one wave between 8 and 15 years that fits best (fits.beat).")],
     ("memory", 60), "A beat that is not strict: it is lost after one or two turns, so what remembers the last turn does best near by, and the mean far away.", "partly",
     clocks=list(range(1800, 2021, 10)), ahead=[1, 3, 5, 11, 22], own=11)

case("quakes", "matter", "Great earthquakes", "How many quakes of size 7 or more will there be in a year?", "quakes a year", "line",
     [("last-decade", "balance", "curve", "The mean of the last ten years."), ("owed", "balance", "curve", "What was missing in the last ten years is still owed: twice the usual level less the mean of the last ten years.")],
     ("usual-level", 80), "Great quakes come nearly by chance: no memory, no debt. The usual number is all there is.", "partly", clocks=list(range(1930, 2016, 5)), ahead=[1, 3, 5, 10], own=1,
     more="Known from 1918 on; before that the lists have holes.")

case("ice-ages", "matter", "Ice ages", "How much ice will lie on the land?", "oxygen-18, parts in a thousand", "line",
     [("orbit", "balance", "half", "Ice follows the summer Sun at 65 degrees north, slowly when it grows, fast when it melts (Imbrie and Imbrie 1980): dy/dt = (1 +- b)(x - y)/T. The Sun's height is reckoned (sure:); b, T, height and level fitted on the line before the clock."),
      ("one-wave", "chase", "curve", "The one wave between 60 and 140 thousand years that fits the last 800 thousand years best."), ("memory", "chase", "curve", "A line that remembers its last two steps of 5,000 years.")],
     ("orbit", 55), "The push from outside can be reckoned; but how ice answers is only half known.", "partly", clocks=list(range(-800, -99, 50)), ahead=[5, 10, 20, 40, 80], own=41,
     more="t in thousand years, today = 0.")

case("warming", "matter", "The warmth of the Earth", "How warm will the Earth be?", "kelvin above 1951 to 1980", "line",
     [("blanket", "balance", "outside", "Mean of the last ten years plus S log2(C(to) / C of the middle of those ten years). S as printed before the clock: 2.0 (Callendar 1938), 2.3 from 1967 (Manabe and Wetherald), 3.0 from 1979 (Charney). The gas goes on at its pace of the last ten years."),
      ("blanket-given-gas", "balance", "given", "The same with the gas that really came."),
      ("thirty-year-line", "growth", "curve", "The straight line through the last thirty years.")],
     ("blanket", 75), "The number that decides was known from the laboratory before the warming could be seen in the curve. That should count most at early clocks and long distances.", "partly",
     clocks=[1940, 1950, 1960, 1970, 1980, 1990, 2000, 2010], ahead=[5, 10, 20, 30, 40], own=30)

# ============================================================== life

case("amino", "life", "What was in the dust of Bennu", "How much of each amino acid is there for each glycine?", "glycine = 1", "table",
     [("cost", "disorder", "others", "e^(-(cost - cost of glycine) / 31.3 kJ), as printed in 2009 (Higgs and Pudritz)."),
      ("older-stones", "symmetry", "simple", "The mean of the older meteorites of the same table (of the logarithms)."), ("equal", "symmetry", "simple", "As much as glycine.")],
     ("older-stones", 55), "Bennu is a stone like others, and a formula cannot know more than the stones it was fitted to. But it may tell the order.", "partly", measure="log")

case("yeast", "life", "Yeast in a flask, 1913", "How much yeast will there be, hours ahead?", "amount", "line",
     [("doubling", "growth", "curve", "Steady doubling (fits.doubling, all points)."), ("limit", "limit", "curve", "An S-curve with a ceiling looked for in the curve (fits.limit).")],
     ("limit", 65), "There is a ceiling, but before the bend nobody can see how high it is: at first the doubling wins, later the limit.", "yes", measure="log",
     clocks=[4, 6, 8, 10, 12, 14], ahead=[2, 4, 6], own=2)

case("reindeer", "life", "Reindeer on an island, 1911", "How many reindeer will there be on St Paul?", "reindeer", "line",
     [("doubling", "growth", "curve", "Steady growth (fits.doubling, last ten counts)."), ("limit", "limit", "curve", "An S-curve (fits.limit, all counts).")],
     ("doubling", 40), "While there is food they grow; the end of the food is not in the curve, and nobody sees the fall.", "yes", measure="log",
     clocks=[1918, 1922, 1926, 1930, 1934, 1938, 1941], ahead=[3, 5, 9], gap=2, own=5)

case("flu-school", "life", "Influenza in a school, 1978", "How many boys will lie in bed?", "boys", "line",
     [("doubling", "growth", "curve", "Steady doubling (all points so far)."),
      ("epidemic", "chase", "half", "Those who can still catch it, those who have it, those who had it: dS = -b S I / N, dI = b S I / N - g I, with N = 763 known; b, g and the start fitted to the logarithms so far."),
      ("limit", "limit", "curve", "An S-curve (fits.limit).")],
     ("epidemic", 85), "The law knows why it must end: 763 boys, and nobody falls ill twice. The number of boys is known on the first day.", "yes", measure="log",
     clocks=[4, 5, 6, 7, 8], ahead=[1, 2, 4, 6], own=1.5)

case("measles", "life", "Measles in England, 1944 to 1966", "How many cases will there be, a month to two years ahead?", "cases in two weeks", "line",
     [("two-years-ago", "chase", "half", "As many as at the same date two years before."), ("one-year-ago", "chase", "half", "As many as at the same date one year before."),
      ("births-and-school", "chase", "half", "Those who can still catch it are refilled by births and emptied by cases; the share that catches it changes with school terms: ln I(t+1) = ln b(season) + ln S(t) + 0.97 ln I(t), fitted before the clock (Finkenstädt and Grenfell 2000).")],
     ("two-years-ago", 55), "One great year uses up the children, the next one is quiet. A beat with a reason, and the calendar keeps it in step.", "partly", measure="log",
     ahead=[2, 6, 13, 26, 52], own=52, more="t in steps of two weeks from the start of the record; clocks every 26 steps from the sixth year on (runs()).")

case("lynx", "life", "Lynx in Canada, 1821 to 1934", "How many lynx skins will be brought in?", "skins a year", "line",
     [("memory", "chase", "curve", "A line of logarithms that remembers its last two years (fits.memory, p = 2)."), ("one-wave", "chase", "curve", "The one wave between 6 and 15 years that fits the logarithms best."),
      ("ten-years-ago", "chase", "half", "As many as ten years before (at one to three years ahead the same year of the last round).")],
     ("memory", 60), "Hunter and hunted chase each other; the beat lies in the line itself, so a line that remembers two years can carry it on for some years.", "partly", measure="log",
     clocks=list(range(1850, 1931, 5)), ahead=[1, 2, 3, 5, 10], own=10)

case("wolves", "life", "Wolves and moose on Isle Royale", "How many wolves, how many moose?", "animals", "line",
     [("chase", "chase", "curve", "The yearly growth of each depends on its own number and on the other's: g = a + b ln(own) + c ln(other), fitted before the clock, run on together."),
      ("own-memory", "balance", "curve", "The same without the other: g = a + b ln(own).")],
     ("own-memory", 45), "Two kinds are not alone: ice, ticks, illness and inbreeding decide too, and each fitted number costs more than it brings.", "partly", measure="log",
     ahead=[1, 3, 5, 10], own=10, more="Both lines are asked for, clocks 1980 to 2015 every five years (runs()).")

case("bacteria", "life", "Fifty thousand generations in a flask", "How much faster than their ancestor will the bacteria grow?", "times the ancestor", "line",
     [("no-ceiling", "selection", "curve", "w = (1 + b t)^a: each gain makes the next one a little harder, without end."), ("ceiling", "limit", "curve", "w = 1 + a t / (t + b): there is a best form, and they come nearer to it.")],
     ("no-ceiling", 88), "Better can always be bettered a little. Both fit the first years; only the way ahead tells them apart.", "yes", measure="log",
     clocks=[5000, 10000, 15000, 20000], ahead=[5000, 10000, 20000, 30000], own=5000)

case("finches", "life", "Beaks after the drought", "How far do the young differ from the parents' generation, in beak, wing and weight?", "spreads (standard deviations)", "table",
     [("breeder", "selection", "outside", "R = h2 S: how much the survivors differed, times how much of it is passed on, measured in other years from parents and young."),
      ("stays", "symmetry", "simple", "No change."), ("all-of-it", "selection", "simple", "The young are like the survivors: R = S.")],
     ("breeder", 85), "Both numbers were measured before the young hatched.", "partly")

case("moths", "life", "The dark moth fades away", "Which share of the moths will be dark?", "of 100", "line",
     [("selection", "selection", "curve", "The odds of being dark change by the same factor every year: a straight line through ln(p / (100 - p)), last fifteen years."),
      ("straight", "growth", "curve", "The straight line through the share itself, last fifteen years, never below 0 or above 100.")],
     ("selection", 65), "Selection works on odds, not on shares, so it is slow at both ends and fast in the middle.", "partly", ahead=[3, 5, 10, 15], gap=4, own=10,
     more="Every place with a long record; clocks 1970, 1975, 1980, 1985, 1990 where there are five counts before (runs()).")

case("sea-life", "life", "Kinds of animals in the sea", "How many genera will there be?", "genera", "line",
     [("doubling", "growth", "curve", "Steady growth."), ("limit", "limit", "curve", "An S-curve."), ("feeds-itself", "growth", "curve", "Growth that feeds itself (fits.feeds_itself).")],
     ("stays", 40), "Great deaths break every curve. What fits the whole past best, growth that feeds itself, need not foretell anything.", "partly", measure="log",
     clocks=[-450, -400, -350, -300, -260, -200, -150, -100, -70], ahead=[10, 25, 50], gap=20, own=60, more="t in million years, today = 0.")

case("genera", "life", "Who dies out", "Is this genus still there ten million years later?", "chance", "chance",
     [("by-age", "chance", "others", "The law of ending fitted to all genera before the clock (fits.how_it_ends)."),
      ("by-spread", "chance", "others", "Three classes by the number of finds in the ten million years before the clock; for each the share that was still there ten million years later, learned at earlier clocks.")],
     ("by-spread", 85), "Age protects nobody (Van Valen 1973), breadth does: what lives in many places does not die of one blow.", "partly",
     clocks=[-400, -350, -300, -270, -220, -180, -150, -120, -100, -80, -50, -40, -30], ahead=[10], own=10,
     more="Shells and trilobites: brachiopods, bivalves, ammonoids, trilobites (Paleobiology Database). t in million years, today = 0. At most 1,500 genera drawn by a fixed seed.")

# ============================================================== mind

case("farming", "mind", "Fields move into Europe", "How far from the first fields has farming come?", "kilometres", "line",
     [("wave", "spread", "outside", "One kilometre a year from the place reached at the clock: what growth and moving house give (Ammerman and Cavalli-Sforza 1971, from peoples of today).")],
     ("wave", 50), "Neighbour takes over from neighbour: the speed hangs on births and on how far a child settles from its parents, both known from elsewhere.", "partly",
     clocks=[-8500, -8000, -7500, -7000, -6500, -6000, -5500, -5000], ahead=[500, 1000, 2000], gap=300, own=25,
     more="t = calendar year; x = distance from the nearest of the first centres within which nine tenths of the sites dated up to t lie (as the crow flies, from the table of Pinhasi and others 2005).")

case("people-long", "mind", "People of the world, 1700 to 1950", "How many people will there be?", "millions", "line",
     [("limit", "limit", "curve", "An S-curve (Verhulst 1838, Pearl 1920)."), ("feeds-itself", "growth", "curve", "More people, more ideas, more people (von Foerster 1960).")],
     ("feeds-itself", 45), "While more heads found more food the growth sped up; the curve carries that until, all at once, it does not.", "partly", measure="log",
     clocks=[1700, 1750, 1800, 1850, 1875, 1900, 1925, 1950], ahead=[25, 50, 70], gap=60, least=5, own=100, more="Known from the year 0 on.")

case("people-now", "mind", "People of the world since 1950", "How many people will there be?", "millions", "line",
     [("by-age", "balance", "outside", "The middle forecast of the United Nations printed last before the clock: births and deaths by age, carried on."),
      ("limit", "limit", "curve", "An S-curve through the years since 1900."), ("feeds-itself", "growth", "curve", "Growth that feeds itself, since 1900.")],
     ("by-age", 75), "Whoever will be twenty in twenty years is already born. The numbers come from counting, not from the curve.", "partly", measure="log",
     clocks=[1960, 1970, 1975, 1980, 1985, 1990, 1995, 2000, 2005, 2010], ahead=[5, 10, 20, 30], gap=5, own=25,
     more="A clock for which no printed forecast can be found is left out for all laws (runs()).")

case("empires", "mind", "Empires", "Is this empire still there 50 or 100 years on?", "chance", "chance",
     [("by-age", "chance", "others", "The law of ending fitted to all empires before the clock.")],
     ("base-rate", 55), "They fall by blows from outside and by quarrels, and age tells little.", "partly", clocks=[-600, -300, 0, 300, 600, 900, 1200, 1500], ahead=[50, 100], own=200)

case("wars", "mind", "Wars between states", "How many wars will begin in the next twenty years?", "wars", "line",
     [("by-pairs", "chance", "half", "As many for each pair of states and year as so far, times the pairs there are at the clock."), ("long-peace", "growth", "curve", "The straight line through the counts of all twenty-year stretches so far.")],
     ("usual-level", 55), "Wars begin like accidents: many causes, no beat. A trend is seen only by those who look at a short stretch.", "partly", clocks=list(range(1860, 2001, 10)), ahead=[20], own=20,
     more="x(t) = number of wars between states that began in the twenty years up to t (Correlates of War, with later years from UCDP).")

case("powers", "mind", "The great powers", "Which share of the world's strength will each of them hold?", "of 100", "line",
     [("fades-to-equal", "balance", "others", "Each year a share of the distance to the mean of the great powers is lost; the share learned from all of them before the clock."),
      ("half-the-pace", "growth", "half", "Goes on at half its last pace.")],
     ("stays", 40), "Strength is stock: people, steel, soldiers. It moves slowly, and nobody sees the wars that move it at once.", "partly", ahead=[5, 10, 20, 30], own=30,
     more="Ten powers (UK, France, Germany, Russia, USA, Japan, China, Austria-Hungary, Italy, Turkey) while they are in the table; clocks every ten years from 1840 to 2000 (runs()).")

case("incomes", "mind", "Incomes of countries", "What will a head earn in ten and twenty years?", "dollars of 2011", "line",
     [("pace-of-all", "growth", "others", "The mean pace of all countries over the last twenty years."), ("own-and-all", "balance", "others", "Half its own pace of the last twenty years, half that of all."),
      ("catching-up", "spread", "others", "The pace of the richest four plus b ln(their mean / own), b learned from all countries' twenty-year stretches before the clock (Lucas 2000).")],
     ("own-and-all", 50), "What was special about a country's last twenty years is mostly luck; what is common to all lasts longer.", "partly", measure="log",
     ahead=[10, 20], own=30, more="Every country with values for the clock, twenty years before it and the year asked for; clocks 1900, 1920, 1950, 1960, 1970, 1980, 1990, 2000, 2010 (runs()).")

case("democracies", "mind", "Democracies", "Is this democracy still one in five or ten years?", "chance", "chance",
     [("by-age", "chance", "others", "The law of ending fitted to all before."), ("by-income", "chance", "others", "Three classes by income for each head at the clock (thirds of all democracies so far); the share of each that lasted, learned before."),
      ("by-both", "chance", "others", "The mean of the odds of the two (of the logarithms).")],
     ("by-both", 55), "What has become a habit goes on, and rich ones can give everybody something to lose (Przeworski and Limongi 1997).", "partly",
     clocks=[1920, 1930, 1950, 1960, 1970, 1980, 1990, 2000, 2010], ahead=[5, 10], own=30)

case("leaders", "mind", "Leaders of states", "Is this leader still in office in one or five years?", "chance", "chance",
     [("by-years", "chance", "others", "The law of ending fitted to all leaders before."),
      ("by-rules", "chance", "others", "Democracies and others apart, each in three classes of years in office (under 2, 2 to 5, over 5); the share of each class that was still there, learned before."),
      ("by-age", "chance", "others", "Three classes by the leader's own age (under 50, 50 to 65, over 65), learned before.")],
     ("by-rules", 80), "The rule of the office says more than the person: a term ends when it ends.", "partly", clocks=list(range(1900, 2011, 10)), ahead=[1, 5], own=4)

case("chiefs", "mind", "Heads of large firms", "Is this chief still there in one, three or five years?", "chance", "chance",
     [("by-years", "chance", "others", "The law of ending fitted to all before."), ("by-class", "chance", "others", "Classes of years in office (under 2, 2 to 5, 5 to 10, over 10); the share of each that was still there, learned before.")],
     ("by-class", 55), "Few go in the first year, most between the fifth and the tenth, founders stay.", "no", clocks=[2000, 2004, 2008, 2012, 2016], ahead=[1, 3, 5], own=7,
     more="All chief executives with a first day in Wikidata; who has no last day counts as still there only if the firm's newest entry says so.")

case("firms", "mind", "Sales of firms", "What will a firm sell?", "dollars", "line",
     [("fade", "balance", "others", "Growth falls back to that of all firms: next year's growth = all + r (own last growth - all), r learned from all firms before."), ("pace-of-all", "growth", "others", "The middle growth of all firms in the last three years.")],
     ("fade", 60), "A lead in growth is mostly luck and is gone in two years.", "partly", measure="log", ahead=[1, 3, 5], own=5, least=4,
     more="800 firms drawn by a fixed seed from our own accounts (2007 to 2025) that have four years before the clock; clocks 2012, 2014, 2016, 2018, 2020 (runs()).")

case("margins", "mind", "What firms keep", "How much of a dollar of sales will a firm keep before tax?", "cents", "line",
     [("fade", "balance", "others", "Each year a share of the distance to the middle of all firms is lost; the share learned from all firms before."), ("three-year-mean", "balance", "curve", "The mean of the last three years.")],
     ("fade", 65), "What is unusual draws rivals or is luck; both take it back to the usual.", "partly", ahead=[1, 3, 5], own=5, least=4, cap=60, more="The same firms and clocks as in `firms`.")

case("homes", "mind", "New things in homes", "Which share of American homes will have it?", "of 100", "line",
     [("limit", "limit", "curve", "An S-curve with a ceiling looked for in the curve, at most 100."), ("limit-all-homes", "limit", "half", "An S-curve that ends at 100."),
      ("like-those-before", "spread", "others", "From the same share on, the middle of what became of all things that had passed it before the clock.")],
     ("like-those-before", 45), "The start of a curve does not show its ceiling. Others that were there before do.", "partly", ahead=[3, 5, 10, 20], gap=5, own=10,
     more="All things in the table; a clock each time a thing first passes 10, 20, 40 and 60 of 100 (runs()).")

case("learning", "mind", "What is made in great numbers gets cheaper", "What will it cost?", "dollars after inflation", "line",
     [("by-years", "growth", "curve", "The straight line through ln(price), last fifteen years, from the last price on."),
      ("by-doublings", "scaling", "curve", "Price falls by a steady share with every doubling of all that was ever made (Wright 1936); the share fitted before the clock, the making carried on at its last pace.")],
     ("by-years", 45), "While the making grows steadily the two say the same; the second has one more thing to guess.", "partly", measure="log", ahead=[3, 5, 10], own=10,
     more="Every thing for which price and amount made can be had freely for at least fifteen years; clocks 1990, 1995, 2000, 2005, 2010, 2015, 2020 (runs()).")

case("chips", "mind", "Transistors on a chip", "How many transistors will the largest processor have?", "transistors", "line",
     [("two-years", "growth", "others", "Doubles every two years (Moore 1975)."), ("doubling", "growth", "curve", "Steady doubling, fitted to all records so far."), ("limit", "limit", "curve", "An S-curve.")],
     ("two-years", 55), "A promise that a whole trade works to keep is steadier than its last few steps.", "partly", measure="log", clocks=[1976, 1980, 1985, 1990, 1995, 2000, 2005, 2010, 2015], ahead=[5, 10], gap=5, own=2)

case("thinking", "mind", "How long a task a machine can do", "How long a task (for a person) will the best machine manage half of the time?", "minutes", "line",
     [("doubling", "growth", "curve", "Steady doubling, all records so far."), ("doubling-lately", "growth", "curve", "Steady doubling, the records of the last eighteen months (at least three)."), ("feeds-itself", "growth", "curve", "Growth that feeds itself."),
      ("limit", "limit", "curve", "An S-curve.")],
     ("doubling-lately", 60), "The pace itself has changed once; the last stretch knows it, the whole does not.", "partly", measure="log", clocks=[2023.5, 2024.0, 2024.5, 2025.0, 2025.5, 2026.0], ahead=[0.25, 0.5, 1.0], gap=1.0, own=0.5)

case("prices", "mind", "Raw stuffs", "What will it cost after inflation?", "index", "line",
     [("return", "balance", "curve", "A line of logarithms that forgets (fits.memory, p = 1)."), ("half-the-pace", "growth", "half", "Goes on at half its last pace.")],
     ("stays", 60), "What everybody can know is in the price already. Over ten years a high price may call up new mines and fall.", "partly", measure="log", ahead=[1, 3, 5, 10], own=5,
     more="All goods of the World Bank's yearly table, in constant dollars, 1960 on; clocks 1980 to 2020 every five years (runs()).")

case("elections", "mind", "Those who govern", "Which share of the votes will the governing parties get next time?", "of 100", "table",
     [("cost-of-ruling", "balance", "outside", "The last result less 2.25 points (Nannestad and Paldam 2002, from earlier elections)."), ("stays", "symmetry", "simple", "The same as last time."),
      ("usual", "symmetry", "simple", "The mean of all governing parties.")],
     ("cost-of-ruling", 85), "Promises are cheaper than deeds: whoever governs loses a little, nearly everywhere.", "partly",
     more="Every election since 1950 in the free table of parliaments (ParlGov) for which the share of the parties in government before it is known now and last time.")
