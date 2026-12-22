# Four small experiments: 5a, 7, 11 and 12

Written by track 1 on 22 December 2026, before any of these scores was computed. The theory behind them: `Docs/theory/THEORY-2.md`. Each has its own claim; none changes another.

**What I knew when I wrote it.** The list of margins of the seven Trees (I printed it to see which things have two of them, so I have seen that power, railways and telephones kept less later and Microsoft and TSMC did not); the moats and the values of the firms, as anybody who has worked on this project; the coverage of
the engine's ranges in its worst decades (table in PREDICTION.md: 70 of 100 or more in 7 of 13 groups). I had not computed any relation, throw or factor asked for below.

## 5a. Does the market pay for the years of a moat?

* **Firms**: all in `companies.json` that are listed, have a judged moat in `moats.json`, earned a profit in their last year, and have sales for 2022 and 2025 in the yearly accounts (`../laws/data/firms-accounts.csv.gz`, joined by the register number that stands in the source of their profit). About fifty, all of them filing in America.
* **Price of a dollar of profit** = value on 21 December 2026 / profit of the last year. **Moat** = the judged years. **Growth** = yearly growth of sales 2022 to 2025.
* **Score**: rank correlation between moat and price after the ranks of growth have been taken out of both (partial Spearman). Chance is judged by shuffling the moats 20,000 times (one side).
* **The claim stands** if the correlation is above nought with less than 5 in 100 by chance, *and* stays above nought when any one trade group is left out. Expected: 55 of 100.
* **Beware, and say it in the report**: who judged the moats (a language model reading evidence) knows what the market thinks of these firms. A relation is therefore weaker evidence than it looks; the lack of one would be strong evidence.
* For information: size held equal too; the margin held equal; all listed firms with a profit without growth; the three parts of the moat apart; value for a dollar of sales.

## 7. Does the peak turn into the floor?

* **Things**: whatever stands in two of the seven Trees 20 to 30 years apart (1900 and 1929, 1929 and 1955, 1955 and 1980, 1980 and 2000, 2000 and 2026) and has a known margin in both (`kept` / `usd`; a margin of exactly nought in the file means "nobody looked it up" and is left out). Main count: those whose margin was
  unusual at the start, above 10 of a hundred dollars.
* **Built upon**: in the later Tree there is a kind of work that was not in the earlier one and cannot do without this thing (need of a half or more, over any number of steps, as `levels()` counts it). A firm stands for its trade.
* **Score**: the change of the margin, less what its height at the start would lead one to expect (a straight line through all pairs). Middle of the built-upon less middle of the others. Chance by shuffling who was built upon, 20,000 times (one side).
* **The claim stands** if those built upon lost more, with less than 5 in 100 by chance. If they lost more but chance is above that: "goes that way, not proven". Fewer than 5 on one side: "cannot be told". Expected: 50 of 100.
* For information: all things with two margins, also ordinary ones; trades and firms apart; without any one thing; how many of the unusual ones are no longer in the later Tree (they are not counted, and may have fared worst).

## 11. Ranges that hold in bad decades

* **Rule**: for each group, year T and distance, the engine's 80% range is widened by the smallest factor from 1, 1.05 … 5 with which at least 70 of 100 forecasts that had ended by T lay inside, in *every* decade of starting years that had enough of them (as many as the group has lines, at least 20, as in round two). Before there is such a decade: 1.
* **Scores**, ten years ahead, on the counted forecasts of rounds two and three: how many of 100 inside in the worst decade; the interval score (width plus ten times the distance by which it was missed, the usual one for 80% ranges), against the engine's ranges as they are.
* **It goes into the app** if (1) the worst decade holds at least 70 of 100 in at least 9 of 13 groups, and (2) the average interval score is not worse by more than 5% in at least 9 of 13. A group without any decade large enough counts as not holding, and is named. Expected: 25 of 100.
* For information: all distances; the mean factor; how many are inside in the best decades.

## 12. The length of the chain under doubt

* **Second judge**: Jev is asked of every need that a researcher wrote down for the seven Trees (each pair of buyer and supplier once for each year) how much of the buyer's work would stop, with the question and the five answers of `judge_needs.py`, and with the year and the land in the state. Its answer is turned into 0 to 1 by the same scale.
  The difference of the two judges is taken for each need. No answer of the second judge replaces anything in the app.
* **A throw**: every need of the seven Trees gets a difference drawn at random from those of needs of about the same size (researcher's need below 0.25, to 0.5, to 0.75, above), with a random sign, and is kept between 0 and 1. Then `levels()` counts the longest chain of each Tree. 1,000 throws, fixed seed.
* **The claim stands** if 2026 has a longer chain than each of the other six in at least 90 of 100 throws. A tie is not longer. Expected: 70 of 100.
* For information: how often each Tree is longer than the one before; the second judge alone; the mean of the two; differences with their true sign.
* **A trap I see beforehand**: the Tree of 2026 has 152 things and links between many more kinds of work than the older ones (36 or 37 things each). More things drawn give longer chains by themselves. So, for information and in the first lines of the report: 2015 and 2026 with only the kinds of work that both have; and 2026 cut at random to
  as many kinds as 2015 has (200 cuts, the top kept).
