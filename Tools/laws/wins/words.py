"""Words of the app's picture "What holds" that are chosen by hand: which ideas have their name at first glance, one line for each
forecaster's record, how an idea is called elsewhere, and everyday words for those of specialists. Every number stands in data/ideas.json
or in ../now/data/forecasters.json; export.py checks that no one is missing and that nothing here brings a number of its own.
"""

# at most fourteen: dear old ideas that fell, and plain ones that hold
FIRST = ["first-mover", "good-to-great", "practice", "the-pose-of-power", "debt-line", "waiting-for-the-second-sweet",
         "habit-of-buyers", "rebuild-the-work", "working-age", "return-to-average", "where-one-begins", "tasks-not-jobs", "changing-firms", "judging-in-odds"]

# id: (short name, the record in one line)
FORECASTERS = {
    "superforecasters": ("Superforecasters", "Level with the best machines, far ahead of the public. Too slow on what machines can do."),
    "metaculus": ("Metaculus, the crowd", "Nearer than play money on 48 of 64 questions, about level with the money markets."),
    "polymarket": ("Polymarket, real money", "Nearest of six on the American vote of 2024. A day ahead right on 51 of 51 rate decisions."),
    "kalshi": ("Kalshi, real money", "As near as the economists on prices and jobs. A day ahead never wrong on the American rate since 2022."),
    "samotsvety": ("Samotsvety, a small team", "First in two public contests, far ahead, by its own numbers."),
    "machines": ("Machines that forecast", "Level with professionals since the summer of 2026, far behind them two years before."),
    "line-goes-on": ("The line goes on", "On the price of sun power far nearer than the large models. Fails when things turn."),
    "ai-futures": ("The authors of AI 2027", "23 of 29 statements came or are on time. A little early on what machines can do."),
    "kokotajlo": ("Daniel Kokotajlo", "19 right, 9 partly, 7 wrong. In 2025 things came at two thirds of the pace named."),
    "cotra": ("Ajeya Cotra", "Third of 421 in an open contest. Machines got there 30 to 50 of 100 faster than foretold."),
    "marcus": ("Gary Marcus", "13 of 14 right, all careful words on what will not happen."),
    "huang": ("Jensen Huang", "4 right, 1 partly. Some of it NVIDIA brings about itself."),
    "nvidia-outlook": ("NVIDIA's own outlook", "7 of 7 quarters came in above it, by 3 to 7 of 100."),
    "spf": ("Survey of Professional Forecasters", "On growth and jobs 20 to 40 of 100 nearer than 'as now', two or three quarters ahead."),
    "ecb": ("European Central Bank", "Within half a point in 58 of 100, the best of the central banks."),
    "silver": ("Nate Silver", "Nearest of all on the Senate in 2026, behind the markets in 2024."),
    "deloitte": ("Deloitte, on technology", "71 of 100 came, the best of all with more than a hundred statements."),
    "manifold": ("Manifold, play money", "Nearer than always naming the share that usually comes true, behind the money markets everywhere."),
    "sentinel": ("Sentinel, weekly dangers", "A fair score by its own count, with nobody beside it."),
    "fri-panels": ("Forecasting Research Institute", "Its experts gave 25 of 100 to four leaps of machines that came. Mostly too low."),
    "futuresearch": ("FutureSearch", "Second in an open contest. With money up by half on one market, down by a fifth on another."),
    "as-now": ("As now", "Hard to beat from two years on. Wrong for whatever grows."),
    "epoch": ("421 people asked by Epoch AI", "Near on what machines can do in 2025, but only half of the real income."),
    "metr": ("METR's line of long tasks", "Right in direction, too slow: in April 2026 machines did 4.6 times as much."),
    "aschenbrenner": ("Leopold Aschenbrenner", "About 68 of 100 came: right on machines and money, wrong on states."),
    "gwern": ("Gwern Branwen", "Twice near the top of a contest, once near its foot."),
    "kurzweil": ("Ray Kurzweil", "86 of 100 right when counted at home, 24 to 42 when counted by others."),
    "brooks": ("Rodney Brooks", "22 of 26 right when counted at home, 1 of 3 by others. Mostly says: not yet."),
    "altman": ("Sam Altman", "One right, one partly. Too few to judge."),
    "ai-researchers": ("Surveys of AI researchers", "10 near marks came where 9 were expected. Their far date moved 19 years closer in eight."),
    "ai-firms-plans": ("What AI firms told investors", "Far too low: for the end of 2026 at best 26 billion a year at Anthropic. In October it was 81."),
    "seba": ("Tony Seba", "Prices about right, the speed at which people take things up far too fast."),
    "naam": ("Ramez Naam", "Nearest on the price of sun power, counted at home, and still too slow."),
    "bnef": ("BloombergNEF", "On the price of batteries a year ahead hardly nearer than 'as last year'."),
    "eia": ("US energy office", "Within a tenth for the same year in 73 of 100. Oil in 2026: 55 said, about 96 came."),
    "imf": ("International Monetary Fund", "Growth a year ahead within half a point in 31 of 100, and too hopeful."),
    "oecd": ("OECD", "Growth a year ahead within half a point in 35 of 100, and too hopeful."),
    "fed": ("The Federal Reserve", "All five numbers for 2026 were off: it foretold a cut of its rate and raised it twice."),
    "cbo": ("US Congressional Budget Office", "From the next year on no nearer than a simple guess."),
    "banks": ("Large banks", "On average never foretold a year of falling shares. Far too low on AI spending, three years running."),
    "friedman": ("George Friedman", "4 right and 4 wrong in a book of 2009: good on clashes, wrong on collapses."),
    "eurasia-group": ("Eurasia Group", "129 of 184 risks it named came. It gives no chances."),
    "forrester": ("Forrester", "61 of 100 came, on a small count."),
    "deepwater": ("Deepwater Asset Management", "52 of 100 came."),
    "tunguz": ("Tomasz Tunguz", "50 of 100 when counted by others, three in four when counted at home."),
    "economist": ("The Economist", "58 of 100 came."),
    "amodei": ("Dario Amodei", "One partly, one wrong. Three more fall due by March 2027."),
    "musk": ("Elon Musk", "58 of 249 promises kept in time, 94 late, 66 missed."),
    "ai-heads": ("Heads of AI firms, together", "Mostly right on what machines can do, nearly always wrong on how soon firms use it."),
    "iea-sun": ("The energy agency, on the sun", "5 hits in 50. In 2024 four times as much sun power came as it had foretold for 2030."),
    "dalio": ("Ray Dalio", "Five warnings of a crisis from 2015 to 2022. One came, through the pandemic."),
    "tetlock-experts": ("Experts on politics", "A little better than chance, a little worse than drawing the line on."),
    "gartner": ("Gartner", "29 of 100 came. Deloitte, by the same counters: 71."),
    "wef": ("World Economic Forum", "3 of 20 dated marks came by their year."),
    "ark": ("ARK Invest", "16 of 100 came."),
    "hassabis": ("Demis Hassabis", "Nothing with a date has fallen due yet."),
    "brynjolfsson": ("Erik Brynjolfsson", "One bet, that work per hour grows fast: ahead, with three years to go."),
    "gordon": ("Robert Gordon", "The other side of the same bet: behind."),
    "zeihan": ("Peter Zeihan", "Nobody has counted."),
}

# id: a shorter name where the full one does not fit beside a plate; the card says the full claim
SHORT = {
    "five-forces": "The trade decides the profit", "cheap-or-different": "Cheapest or different", "disruption": "Cheap at first, it topples the leader",
    "skill-destroying-change": "Change that makes old skill worthless", "heritage-and-shakeout": "Newcomers from next door win", "network-effects": "The winner takes all",
    "data-moat": "More data, better product", "intangibles": "Things one cannot touch", "explore-and-exploit": "Run today, search for tomorrow",
    "absorptive-capacity": "Know some to learn more", "listing-dulls-invention": "The stock market dulls invention", "simple-rules": "A few simple rules, no thick plan",
    "move-money": "Move money between businesses", "cash-and-low-debt": "Cash in hand when the storm comes", "rivalry": "Hard rivals make strong firms", "learning-curve": "The more made, the cheaper",
    "buying-firms": "Buying firms seldom pays the buyer", "capital-cycle": "Much money in, little profit out", "j-curve": "First worse, then better", "rebuild-the-work": "The gain goes to who rebuilds the work",
    "weakest-link": "The slowest step sets the pace", "machine-strategists": "A machine judges a plan like experts",
    "ai-lifts-whom": "AI lifts the strong more than the weak", "what-all-can-buy": "What all can buy gives nobody a lead", "pricing-machines": "Machines that set prices", "blue-ocean": "Open a market without rivals",
    "good-to-great": "From good to great", "research": "Money for research", "computing-power": "Computers and power plants", "reforms": "Free prices and open trade", "debt-line": "Debt over 90 of 100 stops growth",
    "race-education-technology": "Schooling races with machines", "skills-age": "New skills pay first, age fastest", "social-skills": "Working well with others", "superstars": "Wider reach, more for the best",
    "weak-ties": "Work comes through people hardly known", "holes-between-groups": "Standing between groups", "practice": "Ten thousand hours", "grit": "Grit", "ability-and-diligence": "Quick wits and diligence",
    "luck-and-being-seen": "Who is seen first wins", "start-in-a-bad-year": "The year of the first job", "big-city": "The big city teaches", "founding-a-firm": "Founding pays on average, not for most",
    "broad-or-narrow": "Broad or narrow", "test-it-first": "Test your idea like a scientist", "saving": "Wealth is what one keeps", "judging-in-odds": "Think in odds, keep score",
    "one-person-with-a-machine": "What a machine adds to one person", "find-where-it-fits": "Find where the machine fits", "first-to-the-new-tool": "First to master the new tool",
    "what-you-hand-over-you-lose": "What one hands over, one unlearns", "losing-ones-trade": "What losing one's trade costs", "learning-a-new-trade": "A new trade in the middle of life",
    "being-vouched-for": "A word from somebody counts", "licences": "Work that needs a licence", "being-answerable": "Somebody must sign for the mistake", "a-teacher-of-ones-own": "A teacher of one's own",
    "waiting-for-the-second-sweet": "The child who can wait", "emotional-intelligence": "Feeling counts more than wits", "the-name-on-the-paper": "The name on the paper", "the-pose-of-power": "The pose of power", "somebody-to-ask": "Somebody to ask",
}

# id: what an idea is called elsewhere, for the search and the card; only names in common use, and none that its name here already holds. The card says "Known as ...",
# so a name must mean this idea and not its whole subject or something near it: those stand in SOUGHT
KNOWN = {
    "working-age": ["demographic dividend"], "return-to-average": ["regression to the mean"], "hands-heads-capital": ["Solow model"], "institutions": ["inclusive institutions"],
    "complexity": ["economic complexity"], "industrial-policy": ["industrial policy"], "diffusion": ["technology diffusion"], "choke-points": ["weaponized interdependence"],
    "catching-up": ["convergence", "catch-up growth"], "open-trade": ["free trade"], "trust": ["social capital"], "state-capacity": ["state capacity"], "newcomers": ["skilled immigration"],
    "reforms": ["Washington consensus"], "cheap-currency": ["undervalued currency"], "world-money": ["exorbitant privilege", "reserve currency"], "old-interests": ["institutional sclerosis"],
    "diamond": ["Porter's diamond"], "overstretch": ["imperial overstretch"], "power-transition": ["Thucydides trap"], "tariffs": ["infant industry argument", "protectionism"],
    "debt-service": ["Ferguson's law"], "resource-curse": ["resource curse"],
    "habit-of-buyers": ["switching costs"], "absorptive-capacity": ["absorptive capacity"], "friends-in-government": ["political connections"],
    "five-forces": ["five forces"], "rare-resources": ["resource-based view"], "core-competence": ["core competence"], "dynamic-capabilities": ["dynamic capabilities"],
    "complementary-assets": ["complementary assets"], "heritage-and-shakeout": ["industry shakeout"], "superstar-firms": ["superstar firms"], "intangibles": ["intangible assets"],
    "days-at-home": ["hybrid work", "working from home"], "boss-matters": ["CEO effect"], "local-say": ["decentralisation"], "test-before-building": ["lean startup"], "short-rounds": ["Scrum"],
    "planning": ["strategic planning"], "inner-markets": ["prediction markets"], "content-customers": ["customer satisfaction"], "rivalry": ["Red Queen effect"], "rivals-overlooked": ["competition neglect"],
    "learning-curve": ["learning curve", "experience curve", "Wright's law"], "make-or-buy": ["transaction costs"], "capital-cycle": ["capital cycle"], "j-curve": ["productivity J-curve"],
    "weakest-link": ["O-ring theory"], "what-all-can-buy": ["IT Doesn't Matter"], "pricing-machines": ["algorithmic collusion"], "rules-protect-the-large": ["regulatory moat"],
    "cheap-or-different": ["generic strategies", "stuck in the middle"], "disruption": ["disruptive innovation", "The Innovator's Dilemma"], "network-effects": ["network effects"],
    "lock-in": ["path dependence", "QWERTY"], "data-moat": ["data moat", "data flywheel"], "transient-advantage": ["hypercompetition", "transient advantage"],
    "explore-and-exploit": ["exploration and exploitation", "ambidextrous organisation"], "founders-stay": ["founder-led companies"], "cutting-staff": ["downsizing", "layoffs"],
    "focus": ["conglomerate discount", "diversification discount"], "old-firms-do-not-change": ["creative destruction", "structural inertia"], "seven-powers": ["7 Powers"],
    "blue-ocean": ["blue ocean strategy"], "first-mover": ["first-mover advantage"],
    "where-one-begins": ["neighbourhood effects", "Moving to Opportunity"], "schooling": ["returns to education", "human capital"], "superstars": ["superstar effect"],
    "luck-and-being-seen": ["Matthew effect"], "changing-firms": ["job hopping"], "judging-in-odds": ["superforecasting"], "country-one-works-in": ["place premium", "citizenship premium"],
    "the-name-on-the-paper": ["hiring discrimination"], "race-education-technology": ["the race between education and technology", "skill premium"], "social-skills": ["soft skills"],
    "weak-ties": ["the strength of weak ties"], "holes-between-groups": ["structural holes"], "asking-for-more": ["ask gap"],
    "big-city": ["urban wage premium"], "broad-or-narrow": ["generalists and specialists"], "owning-against-selling-work": ["r > g"], "small-bets": ["barbell strategy", "antifragile"],
    "starting-by-oneself": ["personal initiative"], "what-you-hand-over-you-lose": ["deskilling"], "learning-a-new-trade": ["reskilling"], "licences": ["occupational licensing"],
    "made-by-a-person": ["handmade effect"], "scarce-places": ["positional goods"], "a-teacher-of-ones-own": ["two sigma problem"], "what-children-cost": ["child penalty", "motherhood penalty"],
    "somebody-to-ask": ["mentoring"], "growth-mindset": ["growth mindset"], "thousand-true-fans": ["1,000 true fans"], "a-firm-of-one": ["solo founders"],
    "emotional-intelligence": ["emotional intelligence", "EQ"], "practice": ["10,000 hours", "deliberate practice"], "waiting-for-the-second-sweet": ["marshmallow test"], "the-pose-of-power": ["power posing"],
}

# id: words by which people look for an idea though they do not name it: its subject, or a thing near it. Only the search has them, the card does not say them
SOUGHT = {
    "buying-firms": ["mergers and acquisitions", "winner's curse"], "founders-stay": ["founder mode"], "rules-protect-the-large": ["regulatory capture"],
    "friends-in-government": ["crony capitalism"], "asking-for-more": ["salary negotiation"], "ability-and-diligence": ["IQ and conscientiousness"],
}

# our own counts of states: the sign as the data name it, as a reader reads it, and the states that have more of it than others. Where the data have a "(log",
# it is counted by how many times more and not by how many more, and that must be said, here or in what SAY has for the rest of the count
SIGNS = {
    "share of people aged 15 to 64, 2000": ("share of people aged 15 to 64 in 2000", "Where clearly more of the people were aged 15 to 64"),
    "children per woman, 2000 (fewer = higher)": ("children per woman in 2000", "Where women had clearly fewer children"),
    "years of school of people over 15, 2000": ("years of school of people over 15 in 2000", "Where people had clearly more years of school"),
    "investment as share of output, 1996 to 2000": ("investment as a share of output, 1996 to 2000", "Where clearly more was invested"),
    "rule of law, 1996 to 2000": ("scores for the rule of law, 1996 to 2000", "Where the rule of law was clearly better"),
    "factory goods as share of goods exports, 1998 to 2000": ("factory goods as a share of all goods sold abroad, 1998 to 2000", "Where clearly more of the goods sold abroad came from factories"),
    "spending on research as share of output, 1996 to 2001": ("spending on research as a share of output, 1996 to 2001", "Where clearly more was spent on research"),
    "fixed telephone lines per 100 people, 2000 (log)": ("fixed telephone lines per 100 people in 2000", "Where people had clearly more telephone lines"),
    "people online per 100, 2000 (log)": ("people online per 100 in 2000", "Where clearly more people were online"),
    "trade as share of output, 2000": ("trade as a share of output in 2000", "Where trade was clearly larger for the size of the economy"),
    "government that works, 1996 to 2000": ("scores for how well government works, 1996 to 2000", "Where government worked clearly better"),
    "taxes of the central state as share of output, 1996 to 2001 (without Sudan's faulty figure)": ("taxes of the central state as a share of output, 1996 to 2001 (without Sudan's faulty figure)", "Where the central state took clearly more in taxes"),
    "electricity used a head, 2000 (log)": ("electricity used a head in 2000, counted by how many times more, not by how much more", "Where people used clearly more electricity"),
    "people born abroad as share of all, 2000": ("people born abroad as a share of all in 2000", "Where clearly more of the people were born abroad"),
    "voice of citizens, 1996 to 2000": ("scores for how much voice citizens have, 1996 to 2000", "Where citizens had clearly more voice"),
    "cheapness of the currency for the income, 2000 (log of prices against the United States, turned round)": ("how cheap the currency was for the income in 2000, counted by how many times lower prices were than in the United States", "Where the currency was clearly cheaper for the income"),
    "factories as share of output, mean of 1996 to 2000": ("factories as a share of output, average of 1996 to 2000", "Where factories made a clearly larger part of output"),
    "spending on arms as share of output, 1996 to 2000": ("spending on arms as a share of output, 1996 to 2000", "Where clearly more was spent on arms"),
    "number of people, 2000 (log)": ("number of people in 2000, counted by how many times more, not by how many more", "Where clearly more people lived"),
    "interest as share of the state's income, 1996 to 2001": ("interest as a share of the state's income, 1996 to 2001", "Where interest took clearly more of the state's income"),
    "income from oil, gas, ores and wood as share of output, 2000": ("income from oil, gas, ores and wood as a share of output in 2000", "Where oil, gas, ores and wood brought in clearly more"),
    "distance of the capital from the equator": ("distance of the capital from the equator", "Where the capital lay clearly further from the equator"),
    "evenness of incomes (Gini, turned round), mean of 1996 to 2004": ("how even incomes were, average of 1996 to 2004", "Where incomes were clearly more even"),
    "length of life at birth, 2000": ("length of life at birth in 2000", "Where people lived clearly longer"),
}

# how strong a link is, said with its measure
SCALE = "on a scale from 0, no link, to 1, always together"
BOTH_WAYS = SCALE + " (below 0: the other way round)"
SPREAD = "of the distance by which pupils usually lie from the average"

# id of an idea or of a forecaster: what the data say, and how the app and the page say it to a reader who never had lessons in statistics.
# Each old piece stands exactly once in what the data say of that id; "t 4.0" in a new one is turned into words by export.py, from the number.
# "clearly[states]" stands for one step of those who counted, that is for as much as states usually lie from the average: export.py leaves "clearly" and says
# with the cases what it means. It stands where it can only belong to its own word ("a clearly stronger democracy"), never as if something were clear.
SAY = {
    # states
    "working-age": [
        ("set on 1960 to 1980, tried on the years after", "a rule drawn from 1960 to 1980, tried on the years after"),
        ("(correlation 0.78)", f"(0.78 {SCALE})"),
        ("also inside regions (+0.83, t 4.0); again from 2015 to 2025 (+1.02, t 3.3)", "The same among states of one region (+0.83 points, t 4.0) and again from 2015 to 2025 (+1.02, t 3.3)"),
        ("the best of 24 signs tried; in 1960 to 1980 the link was still faint (0.39 points, t 1.1)", "It is the best of 24 signs tried; from 1960 to 1980 the link was still faint (0.39 points, t 1.1)")],
    "return-to-average": [
        ("growth in one decade and the next correlate at only 0.1 to 0.3, while the features of states correlate at 0.6 to 0.9;", f"how fast a state grew in one decade says little about the next (0.1 to 0.3 {SCALE}), while its features hardly change (0.6 to 0.9);"),
        ("neighbouring decades correlate at 0.24 to 0.36, decades with twenty years between them at -0.02 to 0.15;", f"the link between one decade and the next is 0.24 to 0.36 {BOTH_WAYS}, with twenty years between them -0.02 to 0.15;"),
        ("correlations 0.25, 0.32, -0.03, 0.43, 0.39.", f"the link from one decade to the next was 0.25, 0.32, -0.03, 0.43 and 0.39 {BOTH_WAYS}.")],
    "hands-heads-capital": [
        ("with them held equal the poor catch up", "once these are allowed for, the poor catch up"),
        ("working age +1.29 (t 6.3) and schooling +0.63 (t 4.1) stay firm, trade +0.15 (1.8) and rule of law +0.28 (1.6) do not; together they explain 57% of the differences in growth, 51% for states left out",
         "side by side, working age (+1.29 points of growth a year, t 6.3) and schooling (+0.63, t 4.1) still count; trade (+0.15, t 1.8) and rule of law (+0.28, t 1.6) are not sure. Together they account for 57% of the differences in growth, for 51% among states that were kept aside when the rule was drawn")],
    "institutions": [
        ("under strong men", "under strong rulers"),
        ("goes with log income 0.94 higher (error 0.16)", "goes with about 2.6 times the income, far beyond chance"),
        ("against his harshest checks", "against Albouy's harshest checks"),
        ("place has at best a weak direct effect, and trade is almost never firm", "place has at best a weak direct effect, and that of trade may almost always be chance"),
        ("the link is no longer firm and the margin of error is often without limit", "the link is no longer sure, and often no limit can be set to how strong or weak it might be"),
        ("with income held equal, one step more in political rights went with 1.1 points more growth a year from 1985 and with 0.2, no longer firm, from 2005", "allowing for income, states with clearly[states] stronger political rights grew 1.1 points a year faster from 1985 and 0.2, which may be chance, from 2005"),
        ("minus in the first half, plus in the second", "In the first half of the time such states grew more slowly, in the second faster")],
    "complexity": [("but nothing among states of the same region (+0.04, t 0.2); a rough stand-in for the index", "But there is nothing in it among states of the same region (+0.04 points, t 0.2). Factory goods are only a rough stand-in for the index of complexity")],
    "pupils": [
        ("(one step of the pupils' scale)", "(as far as pupils usually lie from the average)"),
        ("the share of growth explained rises", "the share of the differences in growth accounted for rises"),
        ("one step more schooling: 0.96 points more growth a year in the first decade, still 0.70 in the second;", "states with clearly[states] more years of school grew 0.96 points a year faster in the first decade and still 0.70 in the second;"),
        ("marks: one step +0.46 points a year (t 2.1), explained 1% to 6%; among the 53 richer states 22% to 33%. In the same 91 states marks add 7 points to what is explained, years of school 9:",
         "where pupils had clearly[states] better marks, output a head grew 0.46 points a year faster (t 2.1). Together with income marks account for 6% of the differences in growth, income alone for 1%; among the 53 richer states for 33% and 22%. In the same 91 states marks add 7 points to what is accounted for, years of school 9:")],
    "research": [("the share of 2010 and growth to 2025: +0.05 (t 0.3), 110 states", "With the share of 2010 and growth from then to 2025 it is +0.05 points (t 0.3), 110 states")],
    "diffusion": [
        ("three cases of his own choice:", "three cases chosen by the author:"),
        ("electricity a head, the other old general technique: +1.60 (t 5.3), 130 states; the sign is the log of lines plus 0.1, as a plain share it is weaker (+0.54, t 2.6)",
         "For electricity a head, the other old general technique, it is +1.60 points (t 5.3), 130 states. Counted is how many times more lines a state had, not how many more; in plain numbers the link is weaker (+0.54, t 2.6)"),
        ("the answer hangs on the form of the sign: this is the log of the share plus 0.1, a plain log gives +0.79 (t 2.1), the plain share -0.10 (t 0.7); without raw-material states nothing is left in any form; from 2010 to 2025 +0.76 (t 2.0) by the plain share and +1.03 (t 2.4) by the log, without raw-material states -0.08 and +0.45 (t 1.2)",
         "The answer hangs on how one counts. This is by how many times more people were online, with a little added for every state; without that little it is +0.79 points (t 2.1), by the plain share -0.10 (t 0.7). Without states that live from raw materials nothing is left, whichever way one counts. From 2010 to 2025 it is +0.76 (t 2.0) by the plain share and +1.03 (t 2.4) by how many times more, without raw-material states -0.08 and +0.45 (t 1.2)")],
    "catching-up": [
        ("with other things held equal 1.7%", "other things being equal, 1.7%"),
        ("all states with data, nothing held equal", "all states with data, compared just as they are"),
        ("several sets of data, nothing held equal", "several sets of data, states compared just as they are"),
        ("152 states, nothing held equal, purchasing power", "152 states compared just as they are, at purchasing power")],
    "open-trade": [
        ("but only moderately firm;", "but only moderately sure;"),
        ("little sign that lower barriers to trade go firmly with growth;", "little sign that lower barriers to trade go with growth by more than chance;"),
        ("trade is almost never firm and often has the wrong sign", "the link with trade may almost always be chance and often points the wrong way"),
        ("the same sign in every span since 1960 (0.24 to 0.63), but firm in only about half of them", "The plus is there in every span since 1960 (0.24 to 0.63 points), but beyond chance in only about half of them")],
    "trust": [("no effect left, neither firm nor of any size", "no effect left, neither a sure one nor one of any size")],
    "state-capacity": [
        ("raises the median share of people above the poverty line from 57 to 60%", "raises the share of people above the poverty line in the middle town from 57 to 60%"),
        ("without states that live from raw materials even a minus (-0.60, t 2.6)", "Without states that live from raw materials there is even a minus (-0.60 points, t 2.6)")],
    "cheap-energy": [("inside regions +0.67 (t 2.2); this is use, not price", "Among states of one region it is +0.67 points (t 2.2). This is how much was used, not what it cost")],
    "newcomers": [("without states that live from raw materials -0.01", "Without states that live from raw materials it is -0.01 points")],
    "democracy": [
        ("disagree even on the sign", "disagree even on whether it helps or harms"),
        ("one step more democracy cost", "a clearly[states] stronger democracy cost"),
        ("and nothing firm after 2019", "and nothing sure after 2019"),
        ("(margin 7.9); nothing firm if one starts", "(give or take 7.9, far beyond chance); nothing sure if one starts"),
        ("no longer as firm", "no longer as sure"),
        ("ruled by one man or a few", "ruled by one person or a few")],
    "reforms": [(" (the Washington consensus)", "")],
    "cheap-currency": [
        ("0.6 points more growth per step, but only", "0.6 points more growth where money is clearly[states] cheaper, but only"),
        ("without states that live from raw materials +0.69 (t 4.2); the same from 2010 to 2025 +1.04 (t 4.2); but in 2012 to 2025 alone +0.08", "Without states that live from raw materials it is +0.69 points (t 4.2), and from 2010 to 2025, also without them, +1.04 (t 4.2); but with all states, from 2012 to 2025 alone, it is only +0.08")],
    "world-money": [("guard trust in his bonds", "guard trust in its bonds")],
    "leaders": [
        ("nobody can stop him", "nobody can stop the leader"),
        ("a worse guide to his part in it than the guess that he had none", "a worse guide to the leader's part in it than the guess that there was none"),
        ("between countries the same sign, less firm:", "between countries the same, less sure:")],
    "factories": [("less among states of the same region (+0.21, t 2.0), not firm without raw-material states (+0.25, t 1.7), nothing once children per woman are held equal (+0.07, t 0.6)", "It is less among states of the same region (+0.21 points, t 2.0) and without raw-material states (+0.25, t 1.7), and nothing once children per woman are allowed for (+0.07, t 0.6)")],
    "diamond": [("one step more specialised goes with", "being clearly[regions] more specialised goes with")],
    "overstretch": [("a small drag: a partial correlation of -0.05 to -0.11, where -1 would be a perfect one", "a small drag: -0.05 to -0.11 once other things are allowed for, on a scale from 0, no link, to -1, always opposite")],
    "middle-income-trap": [("the median state of the group", "the middle state of the group"), ("by income, median growth a head", "by income, growth a head of the middle state of each")],
    "small-open-states": [
        ("193 states, 2000 to 2024, median growth a head and usual swing from year to year", "193 states by size, 2000 to 2024: growth a head and usual swing from year to year, of the middle state in each group"),
        ("the plus belongs to the larger states", "What plus there is belongs to the larger states")],
    "computing-power": [("OpenAI and others after him", "later OpenAI and others")],
    "tariffs": [("Hamilton himself wanted", "Hamilton, whose idea it was, wanted"), ("with slower growth, often not firmly", "with slower growth, though often this may be chance")],
    "debt-service": [("growth, not power; all states, not only great ones", "This is about growth, not power, and about all states, not only great ones")],
    "resource-curse": [("also with many other things held equal", "also once many other things are allowed for"), ("nothing in 2000 to 2012 (-0.04), a clear minus in 2012 to 2025 (-0.63); none among states of one region (+0.01)", "There was nothing from 2000 to 2012 (-0.04 points) and a clear minus from 2012 to 2025 (-0.63); among states of one region there is none (+0.01)")],
    "scorecards": [
        ("median growth of output a head from then to 2025", "growth of output a head of the middle state in each group from then to 2025"),
        ("With income held equal one step more score changed nothing (-0.01 to -0.13 points, t below 1;", "Allowing for income, a clearly[states] higher score changed nothing (-0.01 to -0.13 points, which may be chance;")],
    "geography": [("with rules and policy held equal", "with rules and policy allowed for"), ("but nothing among states of the same region (+0.07, t 0.3) and nothing firm once children per woman are held equal (+0.12, t 0.8)", "But there is nothing among states of the same region (+0.07 points, t 0.3) and nothing sure once children per woman are allowed for (+0.12, t 0.8)")],
    "equality": [
        ("firm results were printed more readily", "results that looked sure were printed more readily"),
        ("a small but firm drag", "a small but sure drag"),
        ("The Gini of incomes in the World Bank's tables", "How unequal incomes are (the Gini in the World Bank's tables)"),
        ("with children per woman held equal +0.34 (t 3.0); but nothing among states of the same region (+0.02, t 0.1)", "With children per woman allowed for it is +0.34 points (t 3.0); but among states of the same region there is nothing (+0.02, t 0.1)")],
    "health": [("again from 2015 to 2025 (+1.37, t 3.3); but nothing firm among states of the same region (+0.27, t 0.7) or once children per woman are held equal (+0.23, t 0.9)", "The same again from 2015 to 2025 (+1.37 points, t 3.3); but nothing sure among states of the same region (+0.27, t 0.7) or once children per woman are allowed for (+0.23, t 0.9)")],
    "debt-line": [("beyond 90% median growth falls by about one point, average growth by much more", "beyond 90% the middle value of growth falls by about one point, the average by much more")],

    # firms
    "management-practices": [("in 2023, size, age and productivity held equal;", "in 2023, also once size, age and productivity are allowed for;")],
    "cutting-staff": [("US manufacturers, earlier results held equal", "US manufacturers, allowing for their earlier results")],
    "robots-first": [("with more people under him", "with more people to lead")],
    "friends-in-government": [
        ("at news of his health, his election and the war in Iraq", "at news of Cheney's health and election and of the war in Iraq"),
        ("after he was named for the Treasury", "after Geithner was named for the Treasury"),
        ("when his post was in doubt", "when the post was in doubt")],
    "five-forces": [("by the other measure (standard deviation) 0.28, 0.36 and 0.59", "by another measure, which brings the three closer together, 0.28, 0.36 and 0.59")],
    "rare-resources": [("correlation 0.22 between such strengths and results; 0.29 where", f"the link between such strengths and results is 0.22 {SCALE}; 0.29 where")],
    "dynamic-capabilities": [("whoever rebuilds his way of working gains", "whoever rebuilds their way of working gains"), ("(correlation 0.30)", f"(0.30 {SCALE})")],
    "heritage-and-shakeout": [("mostly studied by one man", "mostly studied by one scholar")],
    "superstar-firms": [("(the middle value of the usual index from 2,362 to 2,045)", "(by the usual measure, in the middle one of these markets, from 2,362 to 2,045)")],
    "people-and-trust": [("correlation 0.20 with results;", f"the link with results is 0.20 {SCALE};"), ("(about 4% of the differences)", "(it accounts for about 4% of the differences in results)")],
    "boss-matters": [("judge him over years", "judge them over years"), ("18,000 firm-years", "18,000 yearly results of firms"), ("his way overstates chance", "Fitza's way overstates chance")],
    "planning": [("31 studies, 87 correlations,", "31 studies with 87 measured links,")],
    "inner-markets": [("by up to 25% of the squared error", "by up to 25% when large misses weigh more")],
    "long-view": [("How long the boss must keep his shares", "How long bosses must keep their shares")],
    "content-customers": [
        ("(0.10 is 1% of the differences)", f"(0.10 {SCALE}, which accounts for 1% of the differences in results)"),
        ("let what he does count for more than what he says", "let what they do count for more than what they say"),
        ("251 correlations from 96 studies", "251 measured links from 96 studies"),
        ("0.10 on average, 0.35 at best", f"the link between content customers and results is 0.10 on average and 0.35 at best, {SCALE}")],
    "rivalry": [("did not hold (next line)", "did not hold (Campbell and Mau, 2021)"), ("the data of the study before, reckoned again", "the data of Bloom, Draca and Van Reenen, reckoned again")],
    "luck": [("two others hold that his way overstates it (Quigley and Graffin, 2017), he stands by it", "two others hold that this way overstates it (Quigley and Graffin, 2017), Fitza stands by it")],
    "early-with-ai": [("for a usual step up", "for clearly[firms] more AI staff")],
    "cheap-or-different": [
        ("why a buyer comes, because it costs less or because he cannot get it elsewhere", "why buyers come, because it costs less or because they cannot get it elsewhere"),
        ("12,849 firm-years of listed firms", "12,849 yearly results of listed firms")],
    "disruption": [
        ("counted by the forecaster himself;", "by the forecaster's own count;"),
        ("His edge lies in those he called survivors: 66% lived, against about 25% of all; he says that this held over 20,000 later forecasts", "The edge lies in those called survivors: 66% lived, against about 25% of all; by the same account this held over 20,000 later forecasts")],
    "network-effects": [("do not pay for growth as if he did", "do not pay for growth as if that were so")],
    "founders-stay": [("boss or chairman; under his heirs value falls", "boss or heads the board; under the heirs value falls")],

    # persons
    "schooling": [("in many cases the sign turns round", "in many cases it turns into a loss")],
    "superstars": [("Pay at the 99th place up about 20 per cent, share of the top 1 per cent up 57 per cent,", "Pay at the lower edge of the best-paid 1 per cent of entertainers up about 20 per cent, the share of that 1 per cent up 57 per cent,")],
    "one-person-with-a-machine": [
        ("(range 2 to 39)", "(2 to 39 once chance is allowed for)"),
        ("(range 38 faster to 9 slower)", "(38 faster to 9 slower once chance is allowed for)"),
        ("range 0.98 to 3.7, so perhaps chance", "0.98 to 3.7 once chance is allowed for, so it may be chance")],
    "judging-in-odds": [("(lower is better), a gap that may be chance (p 0.76);", "(average miss, 0 is best), a gap that may be chance;")],
    "coping-with-change": [("Average gain 20 per cent more pay for one step of reckoning;", "On average those who reckon clearly[adults] better earn 20 per cent more;")],
    "race-education-technology": [
        ("Put right, the measure (elasticity) is 4 on average and at least 2: ten per cent more graduates take 2.5, at most 5 per cent off their relative pay (our sum)",
         "Put right, ten per cent more graduates take 2.5 per cent off their relative pay, at most 5 (our sum from the study's measure, 4 on average and at least 2)")],
    "social-skills": [
        ("Return to teamwork and leading doubled, 7 to 14 per cent a step in private firms; return to thinking skill flat at 11 to 13, falling a little after 2000.",
         "What being clearly[those tested] better at teamwork and leading adds to pay in private firms doubled from 7 to 14 per cent; being clearly[those tested] better at thinking added 11 to 13 all the time, a little less after 2000.")],
    "holes-between-groups": [("(correlation 0.41, senior ranks only)", f"(0.41 {SCALE}; senior ranks only)")],
    "ability-and-diligence": [
        ("Ability and later income 0.20, occupation 0.43, schooling 0.56", f"Ability goes with later income at 0.20, with occupation at 0.43 and with schooling at 0.56, {SCALE}"),
        ("Most values 0.10 to 0.20 too high; ability 0.31 instead of 0.51, structured interviews lead with 0.42", "Most links had been put 0.10 to 0.20 too high; ability goes with good work at 0.31 instead of 0.51, structured interviews lead with 0.42 (0 is no link, 1 is always together)"),
        ("(partial correlation 0.025)", f"(0.025 {SCALE}, other things being equal)"),
        ("Ability and good work: 0.16 as observed, 0.22 corrected", f"The link between ability and good work is 0.16 as observed and 0.22 corrected, {SCALE}"),
        ("score a whole step (standard deviation) above the middle", "score above the middle by as much as people usually lie from it")],
    "owning-the-customer": [("is worth only as long as he is there", "is worth something only as long as that person is there")],
    "a-teacher-of-ones-own": [
        ("The famous two steps are in none", "The famous leap (twice the distance by which pupils usually lie from the average) is in none"),
        ("0.29 of the usual spread (0.37 in the first version of 2020): much for a school, but a seventh of the famous two steps", f"Marks rose by 0.29 {SPREAD} (0.37 in the first version of 2020): much for a school, but a seventh of the famous leap of twice that distance"),
        ("0.31 of the usual spread over all, 0.23 in English;", f"Over all, marks rose by 0.31 {SPREAD}, in English by 0.23;")],
    "somebody-to-ask": [("is not tested in what was opened", "is not tested in anything we read")],
    "grit": [
        ("Correlation with marks 0.18; with plain conscientiousness 0.84, so mostly an old trait under a new name;", f"Grit goes with marks at 0.18 and with plain conscientiousness at 0.84, {SCALE}, so it is mostly an old trait under a new name;"),
        ("One step more of grit: 54 per cent higher odds of finishing the first summer, 18 per cent of graduating;", "Cadets with clearly[cadets] more grit had 54 per cent higher odds of finishing the first summer and 18 per cent higher odds of graduating;")],
    "growth-mindset": [
        ("finds 0.14 for the pupils it is meant for;", f"finds a gain of 0.14 {SPREAD} for those it is meant for;"),
        ("0.05 of the usual spread; in the six best studies 0.02,", f"Marks rose by 0.05 {SPREAD}; in the six best studies by 0.02,"),
        ("0.14 of the usual spread of marks where those meant to gain were taught as planned (0.06 to 0.22);", f"Marks rose by 0.14 {SPREAD} where those meant to gain were taught as planned (0.06 to 0.22 once chance is allowed for);")],
    "thousand-true-fans": [("who each bring him 100 dollars", "who each bring in 100 dollars")],
    "first-to-the-new-tool": [("against him John DiNardo", "against it John DiNardo")],
    "choosing-well": [("Experts and laymen who judged", "Experts and lay people who judged"), ("no better than laymen", "no better than lay people")],
    "emotional-intelligence": [
        ("(0.22 to 0.31)", f"(0.22 to 0.31 {SCALE})"),
        ("Correlation of 0.24 to 0.30 with good work for each of three ways to measure it;", f"Each of three ways to measure it goes with good work at 0.24 to 0.30 {SCALE};"),
        ("0.29 with the boss's marks, but nothing", "A link of 0.29 with the boss's marks (0 is none, 1 is always together), but nothing")],

    # those who foretell
    "superforecasters": [("the plain average of the control group", "the plain average of a group kept for comparison"), ("(difference may be chance, p 0.76)", "(the difference may be chance)")],
    "metaculus": [("Well calibrated and better than play money;", "Its chances come true about as often as they say, and it is better than play money;"), ("the two under 'says' are told by", "two of them are told by")],
    "polymarket": [
        ("its middle price was still only 0.32.", "its middle price was still only 0.32, where 1 is certain."),
        ("skill 0.54 to 0.73; gap under 1 point where most money lies, over 3 points in the quarter with the least",
         "0.54 to 0.73 on a scale from 0, no better than naming the share that usually comes true, to 1, never wrong; price and share that came true lay under 1 point apart where most money lies, over 3 points in the quarter with the least"),
        ("the base rate", "always naming the share that usually comes true"),
        ("0.1731 for the share that usually comes true", "0.1731 for always naming the share that usually comes true")],
    "kalshi": [("this file takes the middle", "we take the middle")],
    "samotsvety": [("members' error 0.63 to 0.82 of the median user's", "its members missed by 0.63 to 0.82 of what the middle user missed by")],
    "line-goes-on": [("it did worse than a pooled panel", "it did worse than a panel whose forecasts were pooled"), ("level with the median superforecaster and expert", "level with the middle superforecaster and the middle expert"), ("only group medians came close to beating it", "only the middle forecast of a whole group came close to beating it")],
    "kokotajlo": [
        ("For 2025 his dates were about a third too fast. Watch which date he uses: the podcast of 1 December 2026 repeats his August numbers, his team's text of 10 November is earlier by a year.",
         "For 2025 the dates were about a third too fast. Watch which date is meant: the podcast of 1 December 2026 repeats the numbers of August, the team's text of 10 November is earlier by a year."),
        ("from his essay", "from the essay"),
        ("without AI (his middle date)", "without AI (Kokotajlo's middle date)"), ("top experts (his middle date)", "top experts (Kokotajlo's middle date)")],
    "cotra": [
        ("says plainly where she was too slow. She gives no number for 2027, because she may have seen confidential information.", "says plainly where the forecasts were too slow. There is no number for 2027, because Cotra may have seen confidential information."),
        ("faster than she had foretold", "faster than foretold"),
        ("(range 15 to 40)", "with a range of 15 to 40")],
    "marcus": [
        ("Almost always right because he says cautious things about what will not happen. He does not see successes coming.", "Almost always right, because these are cautious statements about what will not happen. Marcus does not see successes coming."),
        ("four of his 25 statements", "four of 25 statements"),
        ("successes on his list", "successes on the list")],
    "huang": [("partly on things his own firm brings about. Better tested through his firm's quarterly outlook (next entry).", "partly on things that NVIDIA brings about itself. Better tested through the firm's quarterly outlook (see \"NVIDIA's own outlook\").")],
    "silver": [("Nothing found from him on", "Nothing by Silver found on")],
    "manifold": [("Better than a base rate,", "Better than always naming the share that usually comes true,"), ("0.2205 for the share that usually comes true", "0.2205 for always naming the share that usually comes true")],
    "fri-panels": [("on harm by laymen", "on harm by lay people")],
    "metr": [("; start Claude 3.7 Sonnet,", "; the lines start at Claude 3.7 Sonnet,"), ("near 40 hours, range 12 to over 1,000 hours", "near 40 hours, 12 to over 1,000 once chance is allowed for")],
    "aschenbrenner": [("His fund now says", "Aschenbrenner's fund now says")],
    "gwern": [("told on his own page", "told on Gwern's own page"), ("other members of his groups", "other members of the same groups")],
    "kurzweil": [("The gap between his own 86 %", "The gap between 86 % by Kurzweil's own count"), ("his own count of 86 %", "Kurzweil's own count of 86 %")],
    "brooks": [("26 of his statements of 2018", "26 statements of 2018"), ("two years before his date", "two years before the date named")],
    "altman": [("He tends to say", "Altman tends to say"), ("by his own firm's word", "by the word of Altman's own firm")],
    "ai-researchers": [("0.19; about 9 expected, 10 came", "a miss of 0.19; about 9 marks expected, 10 came")],
    "seba": [("scored his whole list", "scored the whole list"), ("(adjusted, his count)", "(adjusted, by Seba's count)"), ("RethinkX, his own firm", "RethinkX, Seba's own firm")],
    "naam": [("by his own count", "by Naam's own count"), ("his forecasts of 2011 and 2015", "forecasts of 2011 and 2015"), ("what he had expected", "what was expected")],
    "imf": [("a moving average of the past 2.92 and 2.75", "always naming the average of the years before: 2.92 and 2.75")],
    "friedman": [("His firm's yearly report card", "The yearly report card of Friedman's firm")],
    "eurasia-group": [("the lists give no probabilities", "the lists give no chances")],
    "tunguz": [("by his own count", "by Tunguz's own count")],
    "economist": [("so nothing under 'says'", "so nothing from it stands here")],
    "iea-sun": [("Not used under 'says'.", "What it foretells is not used here.")],
    "dalio": [
        ("He warns often and a crisis comes seldom. This judges his public warnings, not the results of his fund.", "Dalio warns often and a crisis comes seldom. This judges the public warnings, not the results of the fund."),
        ("two lists of his warnings", "two lists of Dalio's warnings"),
        ("no crisis of the kind he meant followed", "no crisis of the kind that was meant followed")],
    "tetlock-experts": [("The reason why this file asks everybody for a score:", "This is why we ask everybody for a score:")],
    "hassabis": [("None of his dated statements", "None of Hassabis's dated statements")],
    "zeihan": [("whatever his fame", "whatever the fame")],
}

# numbers in SAY that the data have elsewhere or in another form: e to the power 0.94 is 2.6 times; Campbell and Mau, 2021, are a test of their own
RECKONED = {("institutions", "2.6"), ("rivalry", "2021")}

# how those who count name their measure: what their number says, for a reader; nothing where the result says it itself
_LEVEL = "0 is best, always saying fifty-fifty gives 0.25"
_HARD = "miss: 0 is best, allowing for how hard each question was"
MEASURES = {
    "Brier score": "miss: " + _LEVEL, "average Brier score over time": "miss, averaged over time: " + _LEVEL, "average daily Brier score": "miss, averaged over the days: " + _LEVEL,
    "Brier score 30, 7 and 1 days before": "miss 30, 7 and 1 days before: " + _LEVEL, "Brier score; number that came": "for the miss " + _LEVEL,
    "Brier score adjusted for how hard the question was (0 is best)": _HARD, "Brier score adjusted for how hard the question was": _HARD,
    "Brier score against the average of the sites (minus is better)": "miss compared with the average of the sites: minus is better",
    "share of days on the right side of 50 %; lead over a control group": "right side: above 50 % for what came, below for what did not",
    "average probability given to what then came": "chance given, on average, to what then came",
    "gap between price and share that came true; skill against the base rate": "", "right side of 50 % a day before": "on the right side of 50 % a day before",
    "average miss in points; right or wrong the day before": "average miss in points", "relative score (more negative is better); error against the median user": "points against the others: the further below 0 the better",
    "head-to-head score (0 is level)": "points against the professionals: 0 is level, minus is behind", "average score against the others": "average points against the others: more is better", "rank": "place",
    "distance from the median participant in standard deviations": "distance from the middle participant: 1 is as far as those who took part usually lie from the average",
    "median forecast against what came": "foretold is the middle forecast of the group", "middle of the forecast against what came": "foretold is the middle of the forecast, its range in brackets",
    "billion dollars": "billion dollars", "billion dollars a year": "billion dollars a year", "billion dollars a year; worth": "", "dollars a barrel": "dollars a barrel", "price in dollars; share of new cars": "", "price in 2020": "price in 2020",
    "gain": "gain or loss", "hours": "hours", "time to double": "time in which the length of task doubles", "measured minutes over the minutes of the line": "minutes", "new solar power in GW a year": "GW a year", "forecast for the same year as time went on": "GW a year",
    "fall of cost per year": "", "distance from what came": "", "accuracy": "", "accuracy against chance and simple rules": "", "verdict": "", "settled": "", "state of each": "", "kept": "", "kept in time": "kept in time", "in time": "in time",
    "right": "", "right or wrong": "", "right, partly, wrong": "", "right in direction or wrong": "", "hit, partly, miss": "", "hits": "hits", "hits only": "",
    "share right": "share right", "share true or weakly true": "share true or weakly true", "share that came": "share that came true", "share that came by its year": "share that came true by the year named",
    "share within half a point": "share within half a point of what came", "share within 10 % of what came": "share within 10 % of what came", "share within half a point, or within 10 % for amounts": "share within half a point of what came, or within 10 % for amounts",
    "share of the risks that came; share of the false alarms that stayed calm": "", "who beats both simple guesses (as last year; average of five years)": "beaten means: nearer than both simple guesses (as last year; average of five years)",
    "root mean square error (large misses weigh more)": "average miss, large ones weighing more", "root mean square error; lean": "average miss, large ones weighing more", "average miss": "first what was foretold, then what came",
    "result over outlook": "billion dollars: first the outlook, then what came", "per cent": "per cent: first the forecast, then the later estimate", "points": "points", "per cent a year": "per cent a year",
    "pace against the scenario": "", "pace against her forecast": "", "against its own forecast": "", "growth foretold against growth that came": "", "growth foretold and come": "", "direction and size of the miss": "", "direction": "change foretold for the year",
    "year named": "year named", "school mark": "school mark", "school mark for what the words promised by their own date": "school marks for what the words promised by their own date", "place on the list": "",
    "bet of $400": "a bet of $400", "a crisis within about two years": "a crisis within about two years", "dates against share prices": "",
}
# where what stands beside the result says already what fifty-fifty gives, or where its makers often count so that it gives 0.5 and do not say which
BESIDE = {("metaculus", 0): "miss: 0 is best", ("sentinel", 0): "miss: 0 is best", ("superforecasters", 3): "miss: 0 is best"}
