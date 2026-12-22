# One year ahead: old years forecast from older data, then 2027

*Track 1, 22 December 2026. The page to look at: [year/index.html](year/index.html). The plan, locked before any score: [PLAN.md](../../Tools/frontier/predict/year/PLAN.md). Sources of every line: [SOURCES.md](../../Tools/frontier/predict/year/SOURCES.md).*

195 lines of matter (energy, climate, prices, machines), life (people, food, health) and mind (work, money, firms, knowledge), fetched on 22 December 2026 from the offices that publish them. For every year from 1980 to 2025 a rule stood at the end of December, saw only what was known by then, and forecast the year after: 6,852 forecasts of 185 lines whose outcome is known. Then the same for 2027.

## What was not shown, first

1. **The rule we built is not needed.** It has four numbers for each of eleven groups. One number for everything does as well (0.934 against 0.934): *today's level, plus four fifths of the usual pace, the mean of the last five years' and the last thirty years' pace*. This was found by a checker after the scores, so it is a finding and not a prediction; 2027 will be read against both.
2. **Most of the win sits in few lines.** Twenty of 185 lines carry nearly nine tenths of it. The typical line gains almost nothing (0.015).
3. **It sits in lines that are smoothed or revised later** by those who publish them. On 35 lines that are never or hardly revised (prices, interest, climate) the rule is no better than the usual pace.
4. **For the American economy, 39 lines, no win is shown.** Professionals who read the news are better on output, unemployment and prices.
5. **The win gets smaller:** 0.13 in the years 1980 to 1994, 0.09 to 2009, 0.07 to 2021, 0.01 since 2022.
6. **A pace never sees a break.** 80 of 100 values fell inside the range that should hold 80, but 55 in 2009, 53 in 2020, 51 in 2021.
7. **The causes written down beforehand did not help enough** (0.547 against 0.558, the 90% range reaches nought). For consumer prices they did harm.
8. All numbers are today's, revised ones. Real first figures were not tested.

## What was shown

| Mean miss (1 = the change of a usual year) | All | Matter | Life | Mind |
| --- | --- | --- | --- | --- |
| **Ours: a pace is part lasting, part luck** | **0.93** | **0.90** | **1.20** | **0.85** |
| One number, found afterwards | 0.93 | 0.89 | 1.18 | 0.87 |
| The usual pace goes on | 1.02 | 0.96 | 1.33 | 0.93 |
| The best simple guess so far | 1.04 | 1.00 | 1.33 | 0.95 |
| Half the last pace | 1.11 | 1.09 | 1.52 | 0.97 |
| The last pace goes on | 1.28 | 1.20 | 1.80 | 1.13 |
| Nothing changes | 1.32 | 1.36 | 1.75 | 1.15 |

- By the plan's own measure the answer is **yes**: better than all five rivals, in all three tiers, and the 90% range of the lead over the best simple guess so far is 0.08 to 0.12. Somebody who had only the plan and the data wrote the program anew and got the same answer (0.94 against 1.04).
- **The last year tells nothing by itself.** Once the pace of five and of thirty years is known, the number learned for last year's pace is 0.00 (between -0.05 and 0.04). "What moved fast last year" is luck, on average. Exception: people, whose numbers change so evenly that last year's pace is nearly everything.
- **Prices of stuff go nowhere one can foresee.** The best guess for oil, copper or wheat next year is today's price.
- **Two heads are better than one.** The mean of our rule and the professionals beat the professionals on five of eight American lines. For growth in 155 countries the IMF's autumn forecasts were off by 2.23 points in the typical case, the usual pace by 2.24, the mean of both by 2.07.
- **No peeking.** Cutting all files at 1995, 2008 and 2019 gives the same forecasts to the last digit, and a leak planted on purpose is found.

## Which way do the causes point?

About 160 countries, 18 lines, 1960 to 2025. Does today's state of a lower tier (energy, warmth; births, health, age) help to say what an upper one will be, more than the reverse?

| Squared miss smaller by, of 100 | One year ahead | Ten years ahead |
| --- | --- | --- |
| Up: matter → life, life → mind, matter → mind | 0.2 | **6.8** (5.2 to 7.9) |
| Down: the reverse | 0.0 | -0.9 (-2.2 to 0.1) |

By the plan's measure the claim **stands**: up helps more than down at ten years (yes), and more so than at one year (yes); that down leads at one year is not proven. **But** with a country's output and its pace known to every forecast, all of it is gone (-0.2 against 0.5, both not told from nought). So the lower tiers told mainly how rich a country is. Whether they *carry* its future was not shown, and we do not say it.

## The second cut

Two checkers went over the first cut and named forecasts for 2027 that nobody who knows the subject would sign: 8.1 to 8.6 billion people, a range far too wide; Alphabet's building, from the year 2025 although nine months of 2026 are known. [second.py](../../Tools/frontier/predict/year/second.py) mends four things and says so: each line's range now follows its own past misses (lines with far too narrow a range: 8 instead of 21; far too wide: 13 instead of 27); newer quarters are used where they exist; old lines are marked; so are lines missed to the same side five years running. A fifth idea, to correct a line by its own steady error, did not help on the past and was left out. The middle values are those of the locked rule, but for the ten firm lines with newer quarters.

