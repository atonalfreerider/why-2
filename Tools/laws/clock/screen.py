"""Words and choices for the picture "Old clocks" (order S25). Nothing here changes a score.

PICTURES: id -> (kind, first clock, title as a question, how a value is said)
    line     one line, the laws' paths behind the clock, what came
    pairs    things side by side: it said, it was measured
    share    a hundred plates for each group: so many were said to stay, so many stayed
    miss     only the misses by distance (the source's numbers may not be passed on)
A title has room for the year: "{clock}". The line shown where a clock has many lines is the typical one, never the best: the line whose miss
(best law against the best simple guess) lies nearest to the case's own ratio, among the middle half by the size of the miss, chosen by export.py
and named on the screen.
"""
PICTURES = {
    "helium":      ("pairs", None, "One second after the start. How much will be helium?", "{:.0%} by weight"),
    "sky-warmth":  ("pairs", None, "How warm was the sky, far back?", "{:.1f} K"),
    "galaxy-ring": ("pairs", None, "380,000 years after the start. How far apart will galaxies stand?", "{:.0f}"),
    "elements":    ("pairs", None, "1871. What belongs in the empty places?", "{:,.4g}"),
    "comet":       ("line", 2, "1986. When did Halley's comet come before?", "{:.0f} days"),
    "tides":       ("line", 1, "San Francisco. How high will the water stand?", "{:.2f} m"),
    "weather":     ("line", None, "How warm will it be next week?", "{:.0f} °C"),
    "sunspots":    ("miss", None, "How many spots will the Sun have?", "{:.0f} spots"),
    "quakes":      ("line", 1990, "{clock}. How often will the Earth shake?", "{:.0f} a year"),
    "ice-ages":    ("line", -150, "150,000 years ago. How much ice will lie on the land?", "{:.1f}"),
    "warming":     ("line", 1980, "{clock}. How warm will the Earth be?", "{:+.1f} °C"),
    "amino":       ("pairs", None, "2023. What is in the dust of Bennu?", "{:.2f}"),
    "yeast":       ("line", 8, "1913. How much yeast will there be?", "{:.0f}"),
    "reindeer":    ("line", 1934, "{clock}. How many reindeer will there be?", "{:,.0f}"),
    "flu-school":  ("line", 5, "January 1978. How many boys will lie in bed?", "{:.0f}"),
    "measles":     ("line", None, "England, the fifties. How many will have measles?", "{:,.0f}"),
    "lynx":        ("line", 1900, "{clock}. How many lynx will there be?", "{:,.0f}"),
    "wolves":      ("line", 1995, "{clock}. How many wolves will the island have?", "{:,.0f}"),
    "bacteria":    ("line", 10000, "Generation 10,000. How much better can they become?", "{:.2f} times"),
    "finches":     ("pairs", None, "After the drought. How will the young differ?", "{:+.2f}"),
    "moths":       ("line", 1980, "{clock}. How many moths will be dark?", "{:.0f} of 100"),
    "sea-life":    ("line", -200, "200 million years ago. How many kinds will there be?", "{:,.0f}"),
    "genera":      ("share", None, "Who will still be there in ten million years?", "{:.0f} of 100"),
    "farming":     ("line", -7000, "7000 BCE. How far will the fields have come?", "{:,.0f} km"),
    "people-long": ("line", 1900, "{clock}. How many people will there be?", "{:,.0f} million"),
    "people-now":  ("line", 1980, "{clock}. How many people will there be?", "{:,.0f} million"),
    "empires":     ("share", 1200, "Which empires will last a hundred years?", "{:.0f} of 100"),
    "incomes":     ("line", 1980, "{clock}. What will people earn?", "{:,.0f} dollars"),
    "democracies": ("share", None, "Which democracies will last ten years?", "{:.0f} of 100"),
    "leaders":     ("share", None, "Who will still be in office in five years?", "{:.0f} of 100"),
    "chiefs":      ("share", None, "Who will still lead the firm in five years?", "{:.0f} of 100"),
    "firms":       ("line", 2016, "{clock}. What will a firm sell?", "{:,.1f} billion"),
    "margins":     ("line", 2016, "{clock}. What will a firm keep of a dollar?", "{:.0f} cents"),
    "homes":       ("line", 1930, "{clock}. How many will have it?", "{:.0f} of 100"),
    "learning":    ("line", 2005, "{clock}. What will a watt of solar panel cost?", "{:,.2f} dollars"),
    "chips":       ("line", 1990, "{clock}. How many switches will fit on a chip?", "{:,.0f}"),
    "thinking":    ("line", 2025, "{clock}. How long a task will a machine do alone?", "{:,.0f} minutes"),
    "prices":      ("line", 2000, "{clock}. What will it cost?", "{:,.0f}"),
    "elections":   ("share", None, "They govern. Will they lose votes?", "{:.0f} of 100"),
}

# the simple guesses have the same name everywhere
GUESS = {"stays": "It stays as it is", "last-pace": "On at the last pace", "usual-pace": "On at the usual pace", "usual-level": "Back to the usual", "base-rate": "The usual share",
         "doubling": "It keeps doubling", "limit": "It meets a ceiling", "feeds-itself": "Growth feeds growth", "one-wave": "One steady wave", "memory": "It remembers",
         "usual": "The usual", "by-age": "By age", "doubling-lately": "Doubling as of late", "half-the-pace": "Half the pace"}

# the others have their own
NAMES = {
    "helium": {"race": "Two speeds race", "balance-kept": "The balance holds", "as-it-stands": "As it stands"},
    "sky-warmth": {"stretch": "Space stretches light", "stays": "Always as today"},
    "galaxy-ring": {"sound": "As far as sound came", "without-dark-matter": "Without dark matter", "light": "As far as light came"},
    "elements": {"table": "Mendeleev's table", "by-weight": "The next in weight", "usual": "The usual"},
    "comet": {"gravity": "Sun and planets pull", "last-three": "As the last three times"},
    "tides": {"moon-and-sun": "Moon and Sun pull"},
    "weather": {"usual-for-the-date": "The usual for the date", "fades-back": "Today's warmth fades"},
    "sunspots": {"eleven-years-ago": "As eleven years ago"},
    "quakes": {"last-decade": "As in the last ten years", "owed": "Quiet years are owed"},
    "ice-ages": {"orbit": "The Earth's path"},
    "warming": {"blanket": "The gas warms", "blanket-given-gas": "The gas warms, gas known", "thirty-year-line": "The line of thirty years"},
    "amino": {"cost": "What each one costs", "older-stones": "As in older stones", "equal": "All the same"},
    "flu-school": {"epidemic": "Who had it is safe"},
    "measles": {"two-years-ago": "As two years ago", "one-year-ago": "As a year ago", "births-and-school": "Births and school"},
    "lynx": {"ten-years-ago": "As ten years ago"},
    "wolves": {"chase": "They chase each other", "own-memory": "Each remembers itself"},
    "bacteria": {"no-ceiling": "Always a little better", "ceiling": "There is a best"},
    "finches": {"breeder": "What is passed on", "stays": "Nothing is passed on", "all-of-it": "All is passed on"},
    "moths": {"selection": "The fitter are more", "straight": "A straight line"},
    "genera": {"by-spread": "By how far spread"},
    "farming": {"wave": "One kilometre a year"},
    "people-now": {"by-age": "Count them by age"},
    "incomes": {"pace-of-all": "The pace of all", "own-and-all": "A tenth of its own", "catching-up": "The poor catch up"},
    "democracies": {"by-income": "By income", "by-both": "By income and age"},
    "leaders": {"by-years": "By years in office", "by-rules": "By the kind of rule"},
    "chiefs": {"by-years": "By years in office", "by-class": "As others so long in the job"},
    "firms": {"fade": "Great leaps fade", "pace-of-all": "The pace of all"},
    "margins": {"fade": "Rivals take it back", "three-year-mean": "As the last three years"},
    "homes": {"limit-all-homes": "In the end all have it", "like-those-before": "As with older things"},
    "learning": {"by-years": "By the calendar", "by-doublings": "By how much was made"},
    "chips": {"two-years": "Twice every two years"},
    "prices": {"return": "Back to the old level"},
    "elections": {"cost-of-ruling": "Who governs loses", "stays": "As last time"},
}


# Which law of the book (Tools/laws/eras) each voice is, so that the app leads from one to the other. Where the book has none, nothing stands here. An S-curve
# whose ceiling is looked for in the curve is the book's wall, whatever grows; what knew the future (blanket-given-gas) is left out.
BOOK = {
    "helium": {"race": "helium-fraction"},
    "sky-warmth": {"stretch": "redshift-temperature"},
    "galaxy-ring": {"sound": "sound-horizon"},
    "comet": {"gravity": "kepler-newton"},
    "ice-ages": {"orbit": "orbit-ice-ages"},
    "warming": {"blanket": "greenhouse"},
    "yeast": {"limit": "logistic-yeast", "doubling": "cell-doubling"},
    "reindeer": {"limit": "logistic-yeast", "doubling": "cell-doubling"},
    "flu-school": {"epidemic": "epidemic", "limit": "logistic-yeast", "doubling": "cell-doubling"},
    "measles": {"births-and-school": "epidemic"},
    "wolves": {"chase": "lotka-volterra"},
    "bacteria": {"no-ceiling": "fitness-power-law"},
    "finches": {"breeder": "breeders-equation"},
    "moths": {"selection": "selection-step"},
    "sea-life": {"limit": "logistic-yeast", "doubling": "cell-doubling", "feeds-itself": "doomsday-growth"},
    "farming": {"wave": "farming-wave"},
    "people-long": {"feeds-itself": "doomsday-growth", "limit": "logistic-yeast"},
    "people-now": {"by-age": "people-by-age", "feeds-itself": "doomsday-growth", "limit": "logistic-yeast"},
    "incomes": {"own-and-all": "growth-fade"},
    "democracies": {"by-income": "democracy-survival"},
    "leaders": {"by-years": "leader-survival"},
    "firms": {"fade": "sales-fade"},
    "margins": {"fade": "margin-fade"},
    "homes": {"limit-all-homes": "adoption-curve", "limit": "logistic-yeast"},
    "learning": {"by-doublings": "learning-curve"},
    "chips": {"two-years": "moore", "limit": "logistic-yeast"},
    "thinking": {"doubling-lately": "task-length", "feeds-itself": "doomsday-growth", "limit": "logistic-yeast"},
    "prices": {"stays": "random-walk-prices"},
    "elections": {"cost-of-ruling": "incumbent-vote"},
}


def name(case, law):
    return NAMES.get(case, {}).get(law) or GUESS[law]


if __name__ == "__main__":
    import json
    import pathlib
    r = json.loads((pathlib.Path(__file__).parent / "scores.json").read_text(encoding="utf-8"))
    assert set(PICTURES) == set(r), set(PICTURES) ^ set(r)
    for c, v in r.items():
        print(f"{c:12s} {PICTURES[c][0]:6s} {PICTURES[c][2]:70s}", " · ".join(name(c, k) for k in v["laws"] if v["laws"][k]["miss"] is not None))
