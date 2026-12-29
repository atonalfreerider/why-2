"""What is set for which day until the end of June 2027: the dates that matter most, chosen on 28 December 2026 from the 174 events that the four
readers gathered (data/P1.json to P4.json, "events"). Written after the forecasts were locked, and nothing here is a forecast: the day, how sure it
is and the source stay in the data; here stand only the words for the screen, what a date is made of and what of ours hangs on it.

    (package, number in its list, the day as a check, name, made of, one or two sentences, what of ours hangs on it: a question or a line, "" for none)

Made of: "mind" for rules, votes and courts and for models, "matter" for machines and plants, "money" for reports, shares, rates and prices.
Those in NAMED have their names in the picture at rest.
"""
EPOCH = "Epoch AI reads the day off pictures from above and off filings; it is not the firm's own."
YEAR_AGO = "No day is named yet; this is where the same report fell a year ago."

D = [
    # what is left of December, and January
    ("P3", 0, "2026-12-29", "China: a licence to sell strong walking robots abroad", "mind", "It is for strong, fast or rugged machines on legs, for powerful joints and for the software of all walking robots. Most robots on two legs fall outside the rule for machines.", "humanoids_half"),
    ("P1", 1, "2027-01-01", "New York: safety duties for the largest AI", "mind", "Makers of the largest models must publish how they keep them safe, and report what goes wrong within 72 hours.", ""),
    ("P1", 2, "2027-01-01", "Illinois: a law on the safety of AI", "mind", "Yearly checks of the large makers by outsiders follow in 2028 or later.", ""),
    ("P3", 3, "2027-01-01", "Colorado: duties where programs decide about people", "mind", "In hiring, for example. Makers owe papers on such programs from this day; some duties come later.", ""),
    ("P3", 4, "2027-01-01", "California: a mass layoff must say when AI is the cause", "mind", "The notice of a mass layoff must say so when AI or automation is a substantial cause.", "cuts_ai_named"),
    ("P4", 7, "2027-01-01", "California: platforms must show where a picture comes from", "mind", "Large platforms must keep and show where content comes from. Chatbots in toys are forbidden.", ""),
    ("P1", 6, "2027-01-01", "Google: its small models cost twice as much", "money", "Gemini 3.6 Flash and 3.8 Flash: 1.50 dollars for a million pieces of words read, 7.50 for a million written. The lower price ends with the year.", ""),
    ("P4", 10, "2027-01-01", "European Union: no more liquefied gas from Russia", "mind", "The ban now holds for long contracts too.", "gas_eu"),
    ("P4", 11, "2027-01-01", "America: higher tariffs on furniture", "mind", "For lands without a deal: upholstered furniture 25 to 30 per cent, kitchen cupboards 25 to 50. So it stood on 3 November 2026.", "tariff-8"),
    ("P4", 13, "2027-01-01", "Britain: a charge on carbon at the border", "mind", "Records are kept from now on; registration follows in 2028.", ""),
    ("P4", 14, "2027-01-01", "China: no more tax rebate on batteries sold abroad", "mind", "It ends in January; the day is not named. Batteries could get dearer by it.", ""),
    ("P4", 15, "2027-01-03", "America: a new Congress, both houses Democratic", "mind", "The 120th Congress opens, with Democratic majorities in both houses.", "one-ai-law"),
    ("P3", 5, "2027-01-05", "Waymo tells its plans in Las Vegas", "matter", "On how its cars run, and on the cities to come.", "waymo-1500"),
    ("P3", 7, "2027-01-06", "Agility shows its robot Digit 5", "matter", "At the fair in Las Vegas, 6 to 9 January. The firm promises first customers in the first half of 2027 and open sale by the end of the year.", "humanoids_half"),
    ("P3", 8, "2027-01-07", "Job cuts of 2026, and how many name AI", "mind", "Challenger counts every month what American firms announce. This count closes the year.", "cuts_ai_named"),
    ("P3", 10, "2027-01-08", "America's jobs in December", "mind", "", "unemp_all"),
    ("P4", 18, "2027-01-12", "European Union: leaving a cloud costs nothing", "mind", "Under the Data Act a cloud may no longer charge for taking one's data elsewhere.", ""),
    ("P1", 8, "2027-01-13", "xAI: the training of its next model should end", "mind", "It is to have 3.6 trillion parameters. The day is worked out from what Musk said on 24 December; earlier dates of his slipped.", "compute-max"),
    ("P2", 7, "2027-01-14", "TSMC reports on its year", "money", "What it sold in the last quarter of 2026.", "tsmc-600"),
    ("P1", 9, "2027-01-15", "Anthropic begins to train its next large model", "mind", "Put off by at least six weeks from November, to gain time for safety. Only the month is known.", "claude-6"),
    ("P2", 8, "2027-01-15", "Meta's plant Prometheus: about 0.9 gigawatts", "matter", "One more hall in Ohio. " + EPOCH, "capex-meta"),
    ("P4", 21, "2027-01-16", "Nigeria elects its president", "mind", "And its parliament. The governors of its states follow on 6 February.", ""),
    ("P4", 23, "2027-01-20", "European Union: new rules for machines", "mind", "The Machinery Regulation applies from this day.", ""),
    ("P1", 10, "2027-01-22", "South Korea: fines under its AI law may begin", "mind", "The time without fines was to last at least a year. No official end was found.", ""),
    ("P2", 10, "2027-01-27", "Microsoft and Meta report", "money", YEAR_AGO, "capex-four"),
    ("P4", 25, "2027-01-27", "America's central bank sets its rate", "money", "", "fed-475"),
    ("P4", 28, "2027-01-30", "Germany elects its president", "mind", "The Federal Convention votes, not the people.", ""),
    ("P3", 12, "2027-01-31", "XPENG promises: its robot IRON in series", "matter", "Building in series begins in January, it says; firms get the first ones in the second quarter.", "humanoids_half"),
    # February
    ("P2", 15, "2027-02-03", "Alphabet reports", "money", YEAR_AGO, "capex-four"),
    ("P2", 16, "2027-02-04", "Amazon reports", "money", YEAR_AGO, "capex-four"),
    ("P3", 16, "2027-02-05", "America's jobs in January", "mind", "With it the counts of last year are set right.", "unemp_all"),
    ("P2", 17, "2027-02-05", "Colossus 2: about 1.5 gigawatts", "matter", "The plant of SpaceX for xAI. " + EPOCH, "ai-dc-power"),
    ("P4", 32, "2027-02-09", "America: a tariff on parts of drones", "mind", "25 per cent on certain parts.", "tariff-8"),
    ("P2", 18, "2027-02-10", "DeepSeek may ask to sell shares in Shanghai", "money", "Sources of Reuters speak of early February and of about 250 billion dollars. Nothing is final.", ""),
    ("P4", 33, "2027-02-15", "India: Uttar Pradesh votes", "mind", "In February or March; the day is not set.", ""),
    ("P2", 20, "2027-02-24", "NVIDIA reports on its year", "money", YEAR_AGO, "nvda-dc"),
    ("P3", 18, "2027-02-28", "Aurora promises 200 lorries without a driver", "matter", "More than 200 by the end of February, it told its owners.", "lorries-200"),
    ("P2", 21, "2027-02-28", "SK hynix opens its first hall at Yongin", "matter", "Its first wafers come late in 2027 or later.", "skhynix-op"),
    # March
    ("P2", 23, "2027-03-01", "OpenAI's plant at Lordstown: about 0.2 gigawatts", "matter", "A part of Stargate. " + EPOCH, "ai-dc-power"),
    ("P4", 35, "2027-03-05", "China: the People's Congress opens", "mind", "The day is expected, not yet announced.", "gdp_cn"),
    ("P2", 25, "2027-03-05", "Colossus 2: about 1.8 gigawatts", "matter", "The plant of SpaceX for xAI. " + EPOCH, "ai-dc-power"),
    ("P3", 21, "2027-03-05", "America's jobs in February", "mind", "", "unemp_all"),
    ("P4", 37, "2027-03-15", "NVIDIA shows what comes next", "matter", "Its own fair, GTC, in San Jose, 15 to 18 March.", "nvda-dc"),
    ("P4", 38, "2027-03-17", "America's central bank sets its rate", "money", "And tells what it expects for the years ahead.", "fed-475"),
    ("P4", 41, "2027-03-19", "America: money for part of the government runs out", "money", "And with it the law on surface transport.", "us_debt"),
    ("P4", 42, "2027-03-29", "America against Amazon: the trial begins", "mind", "The trade commission brought it, over competition.", ""),
    ("P1", 11, "2027-03-31", "ARC-AGI-4, a new test for machines", "mind", "Its makers aim at the first quarter.", "new-games"),
    ("P3", 25, "2027-03-31", "Tesla hopes: its driving allowed in all of the EU", "matter", "With a driver who watches. No later than the first quarter, it said.", "tesla_fsd_subs"),
    ("P2", 30, "2027-03-31", "Anthropic's plant Lake Mariner: about 0.4 gigawatts", "matter", EPOCH, "anthropic-compute-quarter"),
    # April
    ("P3", 27, "2027-04-02", "America's jobs in March", "mind", "", "unemp_all"),
    ("P4", 43, "2027-04-05", "Hanover: the fair of factories", "matter", "5 to 8 April.", "robots_world"),
    ("P4", 44, "2027-04-11", "France elects its president: the first round", "mind", "The Élysée named the day on 23 December 2026; the decree is still to come.", "le-pen"),
    ("P4", 46, "2027-04-18", "Finland elects its parliament", "mind", "", ""),
    ("P4", 48, "2027-04-25", "France elects its president", "mind", "The second round. The Élysée named the day on 23 December 2026; the decree is still to come.", "le-pen"),
    ("P4", 49, "2027-04-26", "America: the report on tariffs for robots is due", "mind", "On the talks about imported robots and machines for factories. Tariffs can follow.", "robots_us"),
    ("P2", 32, "2027-04-28", "Microsoft, Meta and Alphabet report", "money", YEAR_AGO, "builders-250"),
    ("P4", 50, "2027-04-28", "America's central bank sets its rate", "money", "", "fed-475"),
    ("P3", 29, "2027-04-30", "Tesla hopes: its robot Optimus with a new chip", "matter", "In about April, it said.", "humanoids_half"),
    # May
    ("P1", 12, "2027-05-01", "California: who may check AI", "mind", "By this day the state must say what an outside checker of AI has to be able to do.", ""),
    ("P2", 35, "2027-05-06", "Meta's plant Prometheus: about 1.2 gigawatts", "matter", "Six more buildings in Ohio. " + EPOCH, "capex-meta"),
    ("P3", 33, "2027-05-07", "America's jobs in April", "mind", "", "unemp_all"),
    ("P3", 35, "2027-05-16", "Figure hopes: a robot for the chores at home", "matter", "Within six months it would do long chores in any home, its head said on 16 November 2026, and called that a hope, not a promise.", "humanoids_half"),
    ("P2", 36, "2027-05-17", "Anthropic's people may sell their shares", "money", "About 180 days after the listing the bar ends for staff and some holders. The founders wait 365 days.", "rev-anthropic"),
    ("P2", 37, "2027-05-19", "NVIDIA reports", "money", YEAR_AGO, "nvidia-140"),
    ("P4", 55, "2027-05-23", "Spain: towns and regions vote", "mind", "", ""),
    ("P4", 57, "2027-05-24", "America names its tariff on Chinese chips", "mind", "About the latest day to say how high it is. It begins on 23 June.", ""),
    # June
    ("P4", 58, "2027-06-01", "Taipei: the fair of chips", "matter", "Computex, 1 to 4 June.", "nvda-dc"),
    ("P3", 39, "2027-06-04", "America's jobs in May", "mind", "", "jobless-45"),
    ("P4", 59, "2027-06-06", "Mexico elects its lower house", "mind", "", ""),
    ("P4", 61, "2027-06-09", "America's central bank sets its rate", "money", "And tells what it expects for the years ahead.", "fed-475"),
    ("P4", 65, "2027-06-21", "Geneva: the states talk about AI", "mind", "The AI summit of 2027, on 21 and 22 June.", ""),
    ("P4", 66, "2027-06-23", "America: the tariff on Chinese chips begins", "mind", "How high it is must be said about a month before.", ""),
    ("P2", 42, "2027-06-30", "OpenAI may sell its first shares", "money", "Put off from 2026 to 2027. It hopes for the first half of the year; there is no day and no price.", "openai-listed"),
    ("P2", 45, "2027-06-30", "Micron: the first wafers from Idaho", "matter", "About the middle of the year.", "micron-revenue"),
    ("P3", 43, "2027-06-30", "Volvo promises robots at work in Ghent", "matter", "The robots AEON of Hexagon, by the middle of the year. How many is not said.", "humanoids_half"),
    ("P3", 42, "2027-06-30", "Tesla hopes: owners' cars drive for others", "matter", "Around the second quarter, if the offices allow it.", "tesla-owners"),
    ("P4", 68, "2027-06-30", "America's highest court: the last rulings", "mind", "Apple against Epic, heard on 11 January, is expected to be among them.", ""),
    ("P4", 69, "2027-06-30", "America reaches the limit of its debt", "money", "41.1 trillion dollars, some time between winter and midsummer. Special measures can then put off a default by months.", "us_debt"),
]

# (package, number): the twelve with names at rest, two for each month
NAMED = [("P3", 4), ("P4", 15), ("P2", 20), ("P3", 18), ("P4", 35), ("P4", 42), ("P4", 48), ("P4", 49), ("P3", 35), ("P4", 57), ("P4", 65), ("P2", 42)]

# Nobody has named these days: the plate stands at the day in the list, the words say what was said (a year is put behind them on the card). What is
# "expected" and does not stand here reads "about" and its day. The third part is there where the data call a day "announced" of which only the
# month, the quarter or the half year was announced.
WHEN = {
    ("P1", 9): ("January", "expected"), ("P3", 12): ("January", "expected"), ("P4", 14): ("January", "expected"),
    ("P1", 10): ("not before 22 January",), ("P2", 18): ("early February",), ("P4", 33): ("February or March",),
    ("P2", 21): ("about 28 February", "expected"), ("P3", 18): ("by 28 February",),
    ("P1", 11): ("by 31 March", "expected"), ("P3", 25): ("by 31 March",), ("P3", 29): ("about April",), ("P3", 35): ("by 16 May",),
    ("P4", 57): ("about 24 May", "expected"), ("P2", 42): ("by 30 June",), ("P2", 45): ("about 30 June", "expected"), ("P3", 42): ("about April to June",),
    ("P3", 43): ("by 30 June", "expected"), ("P4", 68): ("by about 30 June",), ("P4", 69): ("by about 30 June",),
}


def told(package, n, day, sure):
    """How sure the day is, and the words for the time where nobody has named the day; no words where the day itself is meant."""
    words = WHEN.get((package, n), ())
    sure = words[1] if len(words) > 1 else sure
    if words:
        return sure, words[0]
    y, m, d = day.split("-")
    return sure, f"about {int(d)} {MONTHS[int(m) - 1]}" if sure == "expected" else ""


MONTHS = ("January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December")

# how sure the day is, in the words of the card
SURE = {"fixed": "The day is fixed.", "announced": "Announced; the day may move.", "expected": "Expected; no day is fixed."}
