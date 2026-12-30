"""Sixteen further rules, about dealing with many and with strangers: they carry the crown of the swarms and the narrow places where
somebody can collect a toll. They stand in the graph, not (yet) in the book of laws.

Gathered and read again on 30 December 2026 (research package "theory"). Three of the twenty gathered fell and are left out:
success as p to the power of n (chains of agents did far better: 74.4 of 100 passed where the sum said 41.4), one price wherever
looking costs anything (Diamond), and the free choice among offers whatever their order (buying agents take the first in 60 to
100 of 100 cases; that stands among the causes instead). The claim about the sharper agent rests on one week in one firm and
stands among the causes too.

Each: name on the screen, the rule in one line (HTML), what it says, what was said and what was measured, how sure, source, and
what it stands on with a reason of at most ten words.
"""

RULES = {
    "many-judges": {
        "name": "Many judges, if they differ", "title": "Condorcet's jury, with errors in common", "who": "Condorcet 1785; Kim and others 2025",
        "line": "n<sub>eff</sub> = n / (1 + (n &minus; 1) &phi;)",
        "signs": [["n", "judges asked"], ["&phi;", "how far they err together, 0 to 1"], ["n<sub>eff</sub>", "judges they are worth"]],
        "says": "A majority beats one judge only where the judges err differently.",
        "said": "two wrong models agree by chance: 33 in 100", "measured": "60 in 100",
        "grade": "model", "breaks": "Judges built on the same model.", "source": "Kim, Garg, Peng, Garg, ICML 2025", "url": "https://arxiv.org/html/2506.07962",
        "on": {"crowd-forecast": "Errors cancel where they differ.", "signal-detection": "Each judge must beat a coin."}},
    "vote-each-step": {
        "name": "A vote at every step buys length", "title": "First to be ahead by k votes", "who": "Meyerson and others 2025",
        "line": "P = (1 + ((1 &minus; p) / p)<sup>k</sup>)<sup>&minus;s</sup>",
        "signs": [["p", "one vote is right"], ["k", "votes ahead to be accepted"], ["s", "steps"], ["P", "all steps are right"]],
        "says": "A lead of a few votes at each tiny step carries a very long task.",
        "said": "a million steps with k = 3: at least 95 in 100", "measured": "no error in the one run of 1,048,575 steps",
        "grade": "model", "breaks": "When the voters share a mistake. One run, by its authors.", "source": "Meyerson and others, November 2025", "url": "https://arxiv.org/html/2511.09030",
        "on": {"many-judges": "It is a vote, many times over.", "weak-link": "Every step must hold."}},
    "talk-overhead": {
        "name": "Talk grows faster than heads", "title": "Pairs in a team", "who": "Brooks 1975; Kim and others 2025",
        "line": "T = 2.72 (n + 0.5)<sup>1.724</sup>",
        "signs": [["n", "agents in the team"], ["T", "turns of thinking used"]],
        "says": "Adding agents adds talk much faster than it adds hands.",
        "said": "power 2, one line for each pair", "measured": "power 1.72 (1.69 to 1.76)",
        "grade": "rule", "breaks": "Agents that never talk; larger teams than were tested.", "source": "Kim and others, April 2026", "url": "https://arxiv.org/html/2512.08296",
        "on": {"one-for-all": "Each pair needs its own line.", "circles-of-friends": "Every tie takes time."}},
    "agents-help-or-hurt": {
        "name": "More agents can hurt", "title": "Team against one agent", "who": "Kim and others 2025",
        "line": "gain = (S<sub>team</sub> &minus; S<sub>one</sub>) / S<sub>one</sub>",
        "signs": [["S<sub>team</sub>", "success of the team"], ["S<sub>one</sub>", "success of one agent"]],
        "says": "Teams help with work that splits and harm work done step after step.",
        "said": "never worse than one", "measured": "from +81 to &minus;70 in 100",
        "grade": "rule", "breaks": "The task decides; the fitted model explains under half.", "source": "Kim and others, April 2026", "url": "https://arxiv.org/abs/2512.08296",
        "on": {"division-of-labour": "Splitting pays where the parts are apart.", "talk-overhead": "Talk eats the gain.", "weak-link": "Steps in a row wait for each other."}},
    "agent-contagion": {
        "name": "A planted word can spread", "title": "Contagion between agents", "who": "Gu and others 2024",
        "line": "dc/dt = &beta; c (1 &minus; c) / 2 &minus; &gamma; c",
        "signs": [["c", "share of agents that carry it"], ["&beta;", "chance to pass it on"], ["&gamma;", "chance to lose it"]],
        "says": "A planted order dies out where agents lose it faster than they pass it on.",
        "said": "a million agents in 23 rounds or more", "measured": "27 to 31 rounds, in a simulation",
        "grade": "model", "breaks": "None was found between agents on an open network until March 2026.", "source": "Gu and others, ICML 2024", "url": "https://arxiv.org/html/2402.08567",
        "on": {"epidemic": "It spreads like a germ.", "what-is-copied": "A text that gets itself copied lasts."}},
    "critical-middleman": {
        "name": "No way round, you collect", "title": "The critical middleman", "who": "Choi, Galeotti, Goyal 2017",
        "line": "toll = 1 with no way round, 0 with a second way",
        "signs": [["toll", "share of the gain that the one in the middle keeps"]],
        "says": "Whoever cannot be gone round takes most of the gain; with a rival, little.",
        "said": "all, or nothing", "measured": "60 to 95 in 100, against 5 to 20 with a way round",
        "grade": "model", "breaks": "Small networks in a laboratory; large ones did not always follow.", "source": "Choi, Galeotti, Goyal 2017", "url": "https://repository.essex.ac.uk/15977/1/Choi_et_al-2016-Journal_of_European_Economic_Association-AM.pdf",
        "on": {"agent-bargain": "Who cannot leave gives way.", "brokers": "It bridges a gap nobody else bridges.", "choke-point": "There is no second road."}},
    "two-sellers-cost": {
        "name": "The same goods from two sellers", "title": "Price war", "who": "Bertrand 1883",
        "line": "p = c for N &ge; 2",
        "signs": [["p", "price"], ["c", "cost of one more"], ["N", "sellers of the same thing"]],
        "says": "Sell what others sell and the price falls to what it costs to make.",
        "said": "2 points", "measured": "37 with two sellers, 2 with four",
        "grade": "model", "breaks": "Two who meet again and again; goods that differ.", "source": "Dufwenberg and Gneezy 2000", "url": "https://Rady.ucsd.edu/_files/faculty-research/uri-gneezy/price-competition.pdf",
        "on": {"few-sellers": "The same, down to two.", "nash": "Each gains by going a little lower."}},
    "entry-cuts-toll": {
        "name": "Each new seller cuts the toll", "title": "Price and the number of sellers", "who": "Cournot 1838; Conrad and Lutter 2019",
        "line": "(p &minus; c) / p = 1 / (N &epsilon;)",
        "signs": [["p", "price"], ["c", "cost"], ["N", "sellers"], ["&epsilon;", "how strongly buyers react to price"]],
        "says": "Margins fall as sellers come, fast at first.",
        "said": "one rival: price at cost", "measured": "medicines 39 in 100 cheaper with 1 rival, 79 with 4, over 95 with 6",
        "grade": "rule", "breaks": "Where nobody can enter, or goods differ.", "source": "Conrad and Lutter, FDA, 2019", "url": "https://www.fda.gov/media/133509/download",
        "on": {"few-sellers": "The price falls with every seller.", "what-is-copied": "What pays is copied."}},
    "price-scatter": {
        "name": "Not everybody compares", "title": "Why one thing has many prices", "who": "Varian 1980",
        "line": "F(p) = 1 &minus; [&phi; (v &minus; p) / (I (p &minus; c))]<sup>1/(N&minus;1)</sup>",
        "signs": [["F", "share of sellers at or below p"], ["I", "buyers who compare"], ["&phi;", "buyers who do not"], ["v", "the most they pay"]],
        "says": "Prices stay apart because some buyers compare and some do not.",
        "said": "a narrower range with fewer sellers", "measured": "from 75 to 30 in 100, from 28 sellers to 10",
        "grade": "model", "breaks": "Much of the spread has other reasons.", "source": "Baye, Morgan, Scholten 2004", "url": "https://faculty.haas.berkeley.edu/rjmorgan/ppd.pdf",
        "on": {"nash": "Sellers mix so that none can guess.", "supply-demand": "Those who compare pull prices together."}},
    "learning-prices": {
        "name": "Pricing programs drift upward", "title": "Learning to be dear", "who": "Calvano and others 2020",
        "line": "&Delta; = (&pi; &minus; &pi;<sub>N</sub>) / (&pi;<sub>M</sub> &minus; &pi;<sub>N</sub>)",
        "signs": [["&pi;", "profit made"], ["&pi;<sub>N</sub>", "profit in open rivalry"], ["&pi;<sub>M</sub>", "profit of one seller alone"]],
        "says": "Programs that learn prices end above open rivalry without a word to each other.",
        "said": "no rise", "measured": "petrol margins 9 to 12 in 100 up, more where two rivals both used one",
        "grade": "rule", "breaks": "Weaker with more sellers.", "source": "Assad, Clark, Ershov, Xu 2020", "url": "https://conference.nber.org/conf_papers/f142051/f142051.pdf",
        "on": {"reward-learning": "They repeat what paid.", "few-sellers": "Few enough to feel each other."}},
    "pay-the-checker": {
        "name": "A rare badge is worth paying", "title": "The checker's mark", "who": "Lizzeri 1999",
        "line": "worth = E[q | badge] &minus; E[q]",
        "signs": [["q", "quality"], ["badge", "somebody else says it passed"]],
        "says": "Who cannot judge quality pays for the mark of one who can.",
        "said": "worth more where it is rare", "measured": "8 in 100 more sales where rare, 5 where common",
        "grade": "model", "breaks": "Where everybody has it, or the name says it already.", "source": "Elfenbein, Fisman, McManus 2015", "url": "https://sites.bu.edu/fisman/files/2015/11/ebay.pdf",
        "on": {"hidden-knowledge": "Only the seller knows.", "costly-signal": "A mark counts when it is hard to get."}},
    "good-name-premium": {
        "name": "A good name is paid", "title": "The price of a record", "who": "Klein and Leffler 1981; Resnick and others 2006",
        "line": "p<sub>known</sub> &minus; p<sub>new</sub> &gt; 0",
        "signs": [["p<sub>known</sub>", "price a known seller gets"], ["p<sub>new</sub>", "price of the same under a new name"]],
        "says": "The same goods fetch more from a seller with a record.",
        "said": "more than nothing", "measured": "8.1 in 100 more",
        "grade": "rule", "breaks": "One or two bad marks on a new name changed little.", "source": "Resnick and others 2006", "url": "https://www.cambridge.org/core/journals/experimental-economics/article/value-of-reputation-on-ebay-a-controlled-experiment/610EA11BA19583907061AFB677BE4338",
        "on": {"reputation": "A record brings trust.", "hidden-knowledge": "The buyer cannot see quality."}},
    "two-sided-price": {
        "name": "Charge the side that stays", "title": "A market with two sides", "who": "Rochet and Tirole 2003",
        "line": "p<sub>b</sub> / &eta;<sub>b</sub> = p<sub>s</sub> / &eta;<sub>s</sub>",
        "signs": [["p<sub>b</sub>, p<sub>s</sub>", "what buyers and sellers pay"], ["&eta;", "how easily each side leaves"]],
        "says": "A market place takes its toll from the side that cannot leave.",
        "said": "cap one side, the other pays", "measured": "free bank accounts down by 40 points after a cap on card fees",
        "grade": "model", "breaks": "Where the two sides can settle it between themselves.", "source": "Mukharlyamov and Sarin 2019", "url": "https://conference.nber.org/conf_papers/f129147/f129147.pdf",
        "on": {"supply-demand": "Each side goes when it costs too much.", "follower-growth": "Each side comes for the other."}},
    "bet-a-fraction": {
        "name": "Stake a part, never all", "title": "Kelly's rule", "who": "Kelly 1956",
        "line": "f = 2p &minus; 1",
        "signs": [["f", "share of the purse to stake"], ["p", "chance to win, even odds"]],
        "says": "Stake a share as large as your edge. Who stakes all ends with nothing.",
        "said": "95 in 100 reach the cap", "measured": "21 did; 28 went broke",
        "grade": "rule", "breaks": "Odds that are not known, or few rounds.", "source": "Haghani and Dewey 2017", "url": "https://arxiv.org/pdf/1701.01427",
        "on": {"compounding-luck": "Ups and downs eat growth."}},
    "pay-for-certainty": {
        "name": "Certainty costs extra", "title": "The price of sleeping well", "who": "Pratt 1964; Kahneman and Tversky 1979",
        "line": "premium = &frac12; A &sigma;<sup>2</sup>",
        "signs": [["A", "dislike of risk"], ["&sigma;<sup>2</sup>", "spread of what may come"]],
        "says": "People give up money to be sure, so a guarantee can be sold.",
        "said": "nobody takes the smaller sure sum", "measured": "80 in 100 do",
        "grade": "rule", "breaks": "For losses people gamble instead.", "source": "Kahneman and Tversky 1979", "url": "https://web.mit.edu/curhan/www/docs/Articles/15341_Readings/Behavioral_Decision_Theory/Kahneman_Tversky_1979_Prospect_theory.pdf",
        "on": {"compounding-luck": "A large loss hurts beyond its size.", "food-sharing": "Sharing evens out bad luck."}},
    "queue-patience": {
        "name": "The longer the wait, the more leave", "title": "A queue with a door", "who": "Brown, Gans, Mandelbaum and others 2005",
        "line": "P(leave) = E[W] / E[R]",
        "signs": [["E[W]", "mean wait"], ["E[R]", "mean patience"]],
        "says": "The share that gives up grows with the wait.",
        "said": "a straight line", "measured": "it is, with a patience of 446 seconds",
        "grade": "rule", "breaks": "One call centre, one year.", "source": "Brown and others 2005", "url": "https://faculty.wharton.upenn.edu/wp-content/uploads/2012/04/Brown-etal-CCdata.pdf",
        "on": {"stock-and-flow": "Who waits is who came less who left.", "patch-leaving": "There is a moment to move on."}},
}


def stands_on():
    return {i: dict(r["on"]) for i, r in RULES.items()}


if __name__ == "__main__":
    import laws
    print("unknown:", [(i, p) for i, r in RULES.items() for p in r["on"] if p not in laws.STANDS_ON and p not in RULES],
          "long:", [(i, p, w) for i, r in RULES.items() for p, w in r["on"].items() if len(w.split()) > 10],
          "already there:", [i for i in RULES if i in laws.STANDS_ON], len(RULES))
