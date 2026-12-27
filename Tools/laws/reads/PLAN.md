# Does a model that reads know more than the numbers?

*Track 1, 27 December 2026. Part 4 of the clock experiments ([PLAN.md](../clock/PLAN.md)). Written and locked before the first case was read and before any outcome was looked at.*

**Why.** Firms, states and leaders do things that no equation holds. A model that reads (Jev) can look at a text and say what a thoughtful person would say after a glance: is this firm easy to copy, does this country live from one mine, does this leader have the house in hand? The question is whether such answers foretell anything that counted numbers do not foretell already.

**The trap.** Jev was trained on texts written after the events. It may know how it went. So the test is lopsided, and I say so before it is run:

- If reading adds **nothing** here, where it could even have peeked, it will add nothing tomorrow. That would be a clear answer.
- If it adds something, that is only a hint. Only cases from the day they were locked can prove it (the register, and [part 5](#5-what-follows)).

To make peeking hard, names are taken out, years are taken out, very large and well-known firms are left out, and Jev is asked in the same breath whether one can tell who it is. The result is shown once for all and once without the cases that can be told.

## 1. Firms

- **Drawn:** firms in our own accounts with sales between 20 million and 5 billion dollars in 2013, sales known for 2011 and 2013, and a yearly report filed in 2014 (EDGAR-CORPUS, CC BY 4.0). 400 of them, `random.Random(2712)`.
- **Text:** Item 1 (Business), the first 6,000 characters. The words of the firm's name become "the firm", every year from 1900 to 2099 becomes "[year]".
- **What came:** (a) `grew`: sales of 2018 against 2013 grew by more than the middle one of the drawn firms that have both; (b) `there`: the firm still files accounts for 2023 or later.
- **Numbers:** logarithm of sales, growth from 2011 to 2013, what was left of the work itself (op / sales) in 2013, and whether that figure is missing.

## 2. States

- **Drawn:** all countries in the CIA World Factbook of 2000, 2005 and 2010 (Project Gutenberg, public domain) for which Maddison 2023 has income for each head ten years before, in the year itself and ten years later.
- **Text:** "Economy - overview" and the lines on government type and on disputes, without the country's name, its people's name and its capital; years taken out as above.
- **What came:** `faster`: income for each head grew more in the next ten years than in the middle country of the same edition.
- **Numbers:** logarithm of income, pace of the ten years before.
- These texts give themselves away (canals, oil, islands). So this test is the weakest of the three against peeking.

## 3. Leaders

- **Drawn:** 400 leaders of states from Archigos (public figures in public office), one moment each between 1950 and 2010, drawn from the days they were in office.
- **Text:** a few sentences made by a program from counted facts only, without name, country or year: kind of rule, years in office, age, how they came in, how often before, whether the country is rich, middling or poor for its time, whether income has been rising or falling.
- **What came:** `stays`: still in office two years later.
- **Numbers:** the share that stayed among all other leaders of the same class (democracy or not; under 2, 2 to 5, over 5 years in office), and the leader's age.
- Here text and numbers say the same. The question is whether Jev puts them together better than counting does.

## 4. What is asked, and how it is judged

The questions stand in [ask.py](ask.py), all in one place. For each case Jev answers a handful of small questions about what the text shows, and one direct question about what came. **Code** puts them together, never Jev: a logistic curve with a small brake (ridge), learned on nine tenths of the cases and tried on the last tenth, ten times round. Four ways are compared:

| | |
| --- | --- |
| `half` | everybody gets the share of all cases |
| `numbers` | the numbers alone |
| `reading` | Jev's small answers alone |
| `both` | numbers and small answers together |
| `asked` | Jev's direct answer, taken as it is |

Score: mean squared miss of the chance (Brier). The range comes from drawing the cases anew 2,000 times.

| | Question | It stands if | My chance |
| --- | --- | --- | --- |
| Q7 | Does reading add to numbers about firms? | `both` misses at most 97 of 100 of `numbers` for `grew` or for `there`, is not worse in the other, and in 90 of 100 draws `both` is the better | 35 |
| Q8 | about states? | the same for `faster` | 35 |
| Q9 | about leaders? | the same for `stays` | 25 |
| Q10 | Can one simply ask it? | `asked` is better than `numbers` in at least two of the four outcomes | 15 |

## 5. What follows

What stands here is used in the forecasts from today with the weight learned here, and marked as judged. What falls is not used: then the forecasts of people, firms and states rest on counted shares alone, and Jev's answers are shown beside them, locked, so that the coming years can settle it.
