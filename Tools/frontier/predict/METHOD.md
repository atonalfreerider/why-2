# How the forecasts are made and tested

Written on 21 December 2026, before any score was computed. Part 1 to 9 are the plan. Part 10 is the log: every variant that was run, with its score, also the ones that failed. If the plan had to change, the log says when and why. The main method is the one in this plan, whatever the scores say.

## 1. The one rule: no peeking

* A forecast made in year T sees only numbers for years up to T.
* A rule is a set of weights. The rule used in year T for h years ahead is fitted only on pairs of years (s, s + h) with s + h not later than T. So the outcome of every example was already known in T.
* Bands (the ranges) in year T are made only from misses of forecasts whose end was already known in T.
* Scales too (averages, spreads, "how rough is this line") are worked out from years up to T only.
* A test in `backtest.py` throws away every number after T, runs everything again, and checks that the forecast of year T comes out the same to the last digit.

What still knows a little of the future, and cannot be helped:
* All figures are today's versions. People in year T saw older, rougher ones.
* Output per person is counted in prices of 2021. The growth is each country's own, but how rich one country looks beside another uses prices of a later year.
* Of the 25 industries, eleven lines before 1963 (banking, finance, insurance, legal, professional, other services, software, internet, media and telecom, and the split of government into federal and local) were cut out of wider lines with the shares of 1963. Software before 2017 is drawn between a few counted years. So forecasts made before 1963 for these lines are too easy.
* What industries buy from each other is known here only for 2024. It stands in for the whole past. A forecast of 1960 therefore uses a map of trade it could not have had.
* People counts between two censuses are smoothed.
* The 51 states were chosen by numbers of 1960, the technologies by which records exist today. Records of things that worked are kept better than records of failures.
* I know history. I chose the causes. I tried to take only causes that a textbook of the time would have named, but nobody can prove such a thing about himself. This is why causes are weighed by the past and can come out at nothing.

One thing I had already seen before writing this: while reading the shocks file I worked the shock formula of the task through by hand, roughly, for its 22 rows. It missed many of them (it says nothing happens in 1973 and 1979, it says far too much for magnets in 2025). The formula was given by the task and is not changed because of what I saw.

## 2. What is forecast

Whole groups, failures in. Distances: 1, 2, 3, 5, 7, 10, 15, 20 and 25 years ahead, from every year that has enough past. Scores count forecasts made from 1950 on. Older forecasts are made as well, but only to teach the rules and the bands.

| group | what | how many | past from |
|---|---|---|---|
| industry | share of the US economy | 25 | 1947 |
| industry size | the same in dollars of 2025 | 25 | 1947 |
| state | output per person, own accounts | 51 | 1900 where known |
| state people | number of people | 51 | 1950 |
| state total | people times output per person | 51 | 1950 |
| land | the same three for the 20 lands of the app | 20 | 1950 |
| tech | price or performance | 25 (rules learn from all 87 records) | 1800 on, mostly 1950 on |
| adopt | share of American homes or adults | 68 | 1860 on |
| energy | world use by source | 10 | 1800, yearly from 1965 |
| wealth | share of the richest 1% (US, two counts, and 7 countries), wealth of all billionaires as a share of world output, number of billionaires | 11 | 1890 on |
| top ten | how many of today's ten largest companies are still among them, and from which trade the ten come | 3 lists | 1955 |
| events | US recession within 12 and 24 months; shares 30% lower at some point within 1, 3, 5 and 10 years; real yearly return of shares over the next ten years | | 1954 and 1881 |

Every number is turned into a line that moves evenly: the logarithm (equal steps are equal percentages) for all, except shares of homes, where it is the log of "have it" against "have it not" (that turns an S-curve into a straight line; shares are kept between 0.5% and 99.5% for this).
For technologies up is always better: prices are turned upside down.

## 3. The three forecasters

* **Still.** Nothing changes: same share, same level.
* **Trend.** Its own last pace goes on. The pace is the average of the last 10 years (at least 5). For things in homes, the last 5 years (at least 2), as an S-curve.
* **Causes.** Pace to come = usual pace + sum of (weight x cause). Each cause is a number known in year T, with a written reason. The weights are fitted on the past of the whole group.

How the weights are fitted, in one line: **each cause gets the weight that would have fitted the known past best, and is then pulled toward zero; it keeps half its weight when 20 independent past cases back it, and more with more cases.** (This is ridge regression with the penalty 20.)

Settings, all chosen by reason and none by trial:
* Examples that overlap are not independent: ten forecasts for ten years ahead made in ten following years look at nearly the same ten years. So each example counts 1/h.
* One world war should not set the rule. Examples that lie far off the rule count less (Huber weights, cut at 1.345 robust spreads, 3 rounds).
* Causes are measured against their average in the examples, in units of their usual spread. An unknown cause counts as average. A cause that is known in fewer than 10 independent examples is switched off.
* A rule needs at least 10 independent examples. If there are too few for a far distance, the rule for the farthest possible distance is used as far as it goes, and after that only the home pace goes on.
* "Home" is what the forecast falls back to when there is little evidence. By reason: for people and for technology it is the thing's own pace (these are known to be steady). For output per person, homes and energy it is the usual pace of the group. For shares of a whole (industries, wealth) it is standing still, because not all shares can grow.
* For shares of a whole a cause at zero pushes nothing, and there is no usual pace. Industry shares are stretched at the end so that they add up to 100%.

### A fourth line, to be honest about the causes
"Pace only" is the same machine with one cause, its own pace. It shows how much of the gain comes only from calming the trend down. What the other causes are worth together is the step from "pace only" to "causes".

## 4. The causes and the reason for each

**Industry (share of the economy)**
| cause | number | reason |
|---|---|---|
| own pace | yearly change of its share, last 10 years | what grows has buyers, skills and money, and these last for a while |
| buyers' pace | average pace of those who buy from it, weighted by how much each buys; sales to homes and the state count as zero | if your customers grow, you sell more |
| suppliers' pace | the same for those it buys from | fast suppliers bring new or cheaper inputs |
| size | how large it already is, against the average industry | the large ones have less room |
| price | how fast its price rose against all prices, last 10 years | what gets cheaper sells more, but earns less for each piece; the past must say which side wins |
| wants | how its share moved when people got richer so far, times the usual rise in income | richer people spend a smaller part on food and a larger one on health |
Industry size adds one line: the whole economy, whose pace is half that of the last ten years and half that of all years since 1947.

**State (output per person)**
| cause | number | reason |
|---|---|---|
| own pace | last 10 years | habits, rules and builders last; but fast growers slow down, so the weight should come out well below one |
| distance to the richest | how far below the five richest of the group | who is behind can copy |
| working age now | share of people aged 15 to 64 | more hands for each mouth |
| working age to come | how the number of people of working age will change in up to 15 years, counting only those already born, less the pace of all people | the workers of the next 15 years are alive today |
| share invested | average of the last 5 years | machines and roads made today are used tomorrow |
| schooling | years of school | skills |
| openness | exports as a share of output, last 5 years | trade brings ideas and large markets |

**State people**: own pace; whether the pace is turning (last 3 years against last 10); children per woman; share under 15; share over 64; how rich. Reason: today's children are tomorrow's parents, and rich countries have fewer children.
**State total** is the two added; its extra cause is "more people".
**Lands** use the rule of the states without change. Only their bands are their own (until 10 independent forecasts of their own have ended, they borrow the states').

**Tech**: own pace; the pace of its whole life so far against the last 10 years; the part of its pace that may be mere chance (an unsteady line with a short past proves little: Farmer and Lafond's random walk with drift); how fast the total ever made has been growing (Wright: practice makes cheap).
**Adopt**: usual pace of the group (an S-curve); own pace; how full already; how far it has fallen from its peak; how old it is.
**Energy**: usual pace; own pace; whether the pace is turning (last 5 years against last 10); its share of all energy; how its price moved (known for coal, oil, sun and wind).
**Wealth**: own pace; how high it stands against its own past; how dear shares are (US and billionaires only); share returns of the last 10 years against the usual.

## 5. Bands

The 80% band is as wide as the same method's own misses, at the same distance, in earlier forecasts that had already ended: it is the line that 80% of them stayed inside. The 50% band likewise. No formula says how good we are; only past misses do.
* Misses are divided by how rough the line is (half its own usual yearly wobble over the last 20 years, half the middle wobble of the group), and multiplied back. So a rough line gets a wider band.
* With few misses the line is moved outward (level q x (1 + 1/n), n independent misses).
* Fewer than 10 independent ended forecasts at a distance (5 for a single line): the band of the next shorter distance is taken and widened in step with the years.
* All past misses count the same, also those of the world wars. So bands of 1950 will be wide.

## 6. Scores

For each group and distance, over all forecasts from 1950 on whose end is known:
* **typical miss**: the middle miss, in % of what happened to be the number (percentage points for homes);
* the same for still, trend and pace only;
* **inside 80, inside 50**: how often the truth lay in the band;
* **direction**: how often "up or down against today" was right, beside how often the more common direction came anyway; and how often "faster or slower than the middle of the group" was right (a coin gets 50);
* **winners**: rank correlation in each year between forecast and real change (1 is the perfect order, 0 is chance), averaged over years;
* **better than still, better than trend, better than pace only**: by how many % the average miss is smaller, with a 90% range. Forecasts of neighbouring years overlap, so the range is made by drawing whole blocks of years (as long as the distance, at least 5) 1,000 times, with a fixed seed. The number of blocks is given: with 3 blocks no range can be trusted;
* **worth of a cause**: leave it out, fit again in every year on past data only, and see how much larger the average miss gets, averaged over all distances. Minus means the forecast got better without it.
* For events: the Brier score (average of the squared gap between the odds and what came, 0 is perfect) beside that of the base rate (how often it came so far).

## 7. Top ten, and events

**Top ten.** Three lists in one pool: the world by value, the US by value, the US by sales. A company is "still there" if it is in the list again h years later (a merged company counts under its new name as the data file does). Odds of staying come from a rule for yes and no (logistic, same pull toward the base rate, same 1/h): place in the list, size against number ten, years on the list so far, how the number of its trade's places changed in 5 years. Still: all ten stay. Trend: as many stay as stayed over the last h years. Trades: each expected free place goes half to the trades as they stand now and half to the trades of the newcomers of the last 10 years. Trades are put into nine broad ones: oil and gas; banks, insurance and payments; telephones; computers, chips, software and internet; shops; medicine and health; food, drink, tobacco and household goods; makers of cars, engines, steel, chemicals and aircraft; mining, power and other.

**Recession.** From every month: will any of the next 12 (24) months be a month of recession? Causes: the ten-year rate less the three-month rate; how far unemployment is above its lowest of the last 12 months; how low unemployment is against the last 10 years. A month's label is taken as known only 12 months later, because that is how long the announcement takes on average. The same pull (20 independent cases, each month counts 1/12 or 1/24). Rival: the base rate so far. Scored for all months, and also only for months outside a recession.

**Fall of 30%.** From every January: will the real value of shares with dividends (monthly averages) at some time within 1, 3, 5, 10 years be 30% or more below today's? Causes: price against ten-year profit; rise of the last 3 years; rise of the last 12 months. Rival: base rate so far.

**Ten-year return.** Real yearly return over the next ten years = usual + weight x log of price against ten-year profit. Still: the average of all years so far. Trend: the last ten years again.

## 8. Shocks

One small chain engine, the inputs as given in `shocks.json`, never adjusted:
1. Missing at time t = lost x (1 - replaced by time t). What others replace grows along a curve that halves the rest every so many months; the half time is worked out from "share replaced in so many months".
2. Stock fills the hole first. Nothing is lost until the summed hole is larger than the stock.
3. Fall in output = need x largest hole that stock no longer covers, as long as the cut lasts.
4. The fall is passed on to the next buyers by the share this input has in what they use (table of 2024).
Rivals: "nothing happens" and "need x lost" without stock and without others. Compared with the main effect of each row: size of the miss, whether harm (a fall of 2% or more) was told from no harm, and rank order. Run twice: with the inputs as given, and with one plain value in place of every estimate of a kind (the middle of the known ones of that kind), since the estimates were made by someone who knew the ending.
Variant fixed now: stock spread evenly over the time of the cut in place of being used up first.

## 9. Tit for tat

Data: `moves.json`, stream `main`, in order of time, acts that only carry out an earlier act left out, a deal of both sides counts once as a friendly last move of both and is not itself predicted.
Test 1: when a side moves, is the move hostile or friendly? Guesses: (a) what this side did most often so far, (b) the same as its own last move, (c) the same as the last move of the other side. Then odds from a counting table of all earlier moves of all pairs: by nothing, by own last move, by the other's last move, by both. Scored by share right and by Brier score. Only moves with an earlier date count as known.
Test 2: does a hostile move come within 30 days after a hostile move of the other side more often than in any 30 days of the same year?
Reported for each pair and together, also with the carrying out acts, and without acts that hit all states alike.

## 10. Variants planned before the first score

1. pull 5 in place of 20; 2. pull 80; 3. no Huber weights; 4. pace from the last 5 years; 5. pace from the last 20 years; 6. bands without the roughness; 7. bands only from forecasts of the last 30 years; 8. the plain average of still, trend and causes; 9. states: home is the own pace; 10. states: only the past since 1950; 11. states: the Maddison figures as they are (they know prices of 2011); 12. industries: home is the own pace; 13. industries: only years since 1963; 14. industries: buyers' pace through all links of the chain, not only the next one; 15. tech: home is the usual pace of the group; 16. tech: one more cause, "bits, not atoms" (we know today that it matters, so it is hindsight); 17. homes: trend as a straight line in percentage points; 18. homes: home is the own pace; 19. shocks: stock spread evenly.
Anything tried after the first score is listed under "after the first score".

## Log

Every number below is written by `log.py` from the results. Nothing is copied by hand, except a few counts that the two outside checks reported. A star means: the 90% range leaves out zero, so it is probably more than luck.

### A. Settled after the plan but before the first score, because the plan was silent

* The US list by sales counted only factories, mines and oil until 1994, and all trades from 1995. Pairs of years across that break are left out.
* The recession rule sees the unemployment of the month before, because the count of a month comes out in the next.
* A shock that lasts for good is followed for 24 months.
* In the size of a miss of a shock, a rise counts as "no fall".
* The counting tables of tit for tat are lent one hostile and one friendly case, and are scored once 10 earlier moves are known.
* For the return of shares "still" is the average of all years so far. A fourth line, "no gain at all", is shown as well.
* A miss is counted the same way up and down: a forecast of twice the true number and one of half the true number are both a miss of 100%.
* Lines with too few points get no forecast: running water at home, flush toilet at home, central heating at home, ever used AI chatbot, adults using AI tools, AI tools used at work, 3d sets in television sales. From 2025 there is none for lines whose last number is older than five years: 39 of the 68 things in homes, 3 of the 25 technologies (computing per dollar, nuclear plant building cost, cost to reach orbit), and wood.
* The Soviet Union, Yugoslavia and Czechoslovakia overlap states of today. They stay in the test, and get no forecast after 1990 in the app.

### B. The first version: what went wrong, and what was changed

1. **The test for peeking failed at first (before any score was read).** Records such as "largest chip so far" were filled up to their next known point, and that looked ahead. The first repair let a record stand up to the last point of its line. **That still looked ahead**, and the test of that time could not see it. This log then said that every number of five years stayed the same to the last digit. For technology that was wrong: when the files really end in the year, 2,212 of the 2,241 technology numbers in that test change. See C 1 and C 2.
2. **Wrong order in one score (after the first score).** The rank order for the return of shares compared levels, not changes. Repaired. No forecast changed.
3. **Shocks passed on far too much (after the first score).** The table of who buys from whom knows all factories as one line. The first version passed on the fall of one product as if every factory had fallen as much: the empty planes of 2020 would have cut house building by almost 20%. That is nonsense. Now a fall is passed on only where the row is about a whole industry. This step has no score, because the shocks file holds no clean measure of the second ring.
4. **A range that got narrower farther ahead (after the first score, seen on a picture).** The lands borrowed the range of the states until they had enough misses of their own. For Japan in 1990 it was wide at 20 years and three times narrower at 25. A range must not do that. The repair changed only the lands' output per person: true values inside the wide range at 10, 15, 20 and 25 years were 82, 72, 61, 50 of 100 as planned, and 86, 84, 82, 79 with the repair. The whole rule has been replaced since (C 4).

### C. The second version: what two outside checks found, and what was changed

One check tried to break the engine, the other compared the data with their sources. What they found was real. The first version stays in the folder `before/`, so everything here can be counted again.

**What in the plan above no longer holds.**
* Part 1, the test: it is a program of its own now, `test_no_peek.py`, and it starts from files that really end in the year.
* Part 1 and part 4, the table of who buys from whom: it is of 2024, so the two causes made from it (buyers' pace, suppliers' pace) are gone from the rule for industries. They live on as variants 14, 22 and 23.
* Part 5, the ranges: another rule (C 4). It was written after the first scores had been read, and 13 rules were tried (part G). So "inside the range" is no clean test any more. The clean number is the one of the rule as first planned, and it is printed beside the new one everywhere.
* Part 6, "better than": the 90% ranges are made in another way (C 5), and two harder rivals were added (C 6).
* Nothing else in the plan was changed: groups, distances, causes, reasons, pull and all other settings are the ones written down before the first score.

| nr | what was wrong | what is done now | what it did |
|---|---|---|---|
| 1 | Records of technology looked ahead: a record was known to stand because its line goes on later. | Every number carries the year in which it was known (`stand` in `engine.py`). A record stands for at most ten years after it was set. | The leak had earned nothing. Lead over "last pace" at ten years: +8 (-9 to +24) then, +9 (-16 to +34) now. With the leak the average miss is 1.0% larger, which may be luck. |
| 2 | The first test for peeking was blind to that leak. | `test_no_peek.py` writes files that end in the year and starts fresh programs that can read nothing else. 16 years, 36 million numbers, all the same. It plants the old leak on purpose and finds it. Run once for every single year from 1950 to 2025, it compared 170 million numbers: all the same. | It also found a leak that I had built in myself while repairing the ranges: how fast misses grow with distance had been asked of lines that nobody had heard of yet (computers in 1955). In the files that end in 1955 five ranges were off by less than one part in a thousand. Repaired. |
| 3 | The odds of a recession "asked only outside a recession" were the odds of all months. Rule and rival had both learned from months inside recessions, where the answer is nearly always yes. | For this question both learn only from months outside a recession. | Odds today 27 then, 18 now (usual 16); within two years 44 then, 38 now (31). Against this fair rival the first rule was +9 (-37 to +55) and +9 (-20 to +39) % better, the new one is +20 (-8 to +49) and +25 (+6 to +44)*. |
| 4 | The ranges held on average but not in bad times: 51 states that miss together in one year had been counted as 51 cases. | A new rule (docstring of `bands` in `engine.py`): the level is read off by leaving out one stretch of time after the other; how much a rough line misses more is learned; states and lands share one pool; far distances widen as fast as misses have grown. | Output per person of states, ten years ahead: 67 of 100 inside then, 77 now (80 is promised). Over all groups and distances the worst ten years held 68 of 100 on average then and 72 now; they were below 60 in 15 of 79 cases then and in 5 now. **So a range can still fail when times change.** The repair the check proposed would give 81 and 0, but 90 of 100 inside on average and much wider ranges. |
| 5 | The 90% ranges of the gains, and the stars, promised too much. | Stretches of time of 1.5 times the distance (at least 7.5 years) count as one case each, and the range is read from their spread (Student's t). Fewer than three stretches: no range. | On made-up data with nothing to find, a star appears in 9 to 16 of 100 cases, where 10 is right. The first version gave 13 to 38. Of 168 gains over "nothing changes" and "last pace" at up to ten years, 118 had a star then and 109 have one now. |
| 6 | A fair rival was missing. "Better than the last pace" is mostly a prize for caution. | Two more simple guesses are scored: half of the own last pace, and the usual pace of the group. Our rule is held against the best of the four, picked after the test. | This changes the story most. Ten years ahead only the forecasts of people are proven better than the best simple guess (part D). |
| 7 | The table of who buys from whom is of 2024, but was used for every year since 1947. | Both causes made from it are out of the rule. | They would have made the average miss 1.4% smaller (-1.0 to 3.7), or 0.5% if the table is scaled to the sizes of each year. Not proven. |
| 8 | The list of industries is of today, and software was drawn between a few counted years. | Forecasts that start from a number nobody had counted yet are not scored and do not teach. A second score is made with 19 lines that a person of 1950 could have listed. | Lead over "nothing changes" at ten years: +16 (+10 to +22) then, +11 (-6 to +29) now, +9 (0 to +18)* with the 19 lines. |
| 9 | People: between two countings of all people the yearly numbers are a smooth curve that already knows the next count. | Two scores: 22 states that write down every birth and death, and the 29 others. | Lead over "last pace" at ten years: +7 (-9 to +22) for the 22, +30 (+7 to +52)* for the 29. How much of the second is smoothing cannot be told from these files, so trust the first. |
| 10 | The app showed only the better numbers of a changed rule. | `inside80Plan` and `inside50Plan` stand beside the new ones. | Words only. |
| 11 | The app was silent about hindsight, and "best" named a winner that nobody could know at the time. | `knowsTooMuch` for every group; `best` says that it is known only today; `bestThenTen` names who led in each year as far as one could know. | Words only. |
| 12 | Three digits are too coarse for the narrow ranges of people. | Five digits where the wide range is narrower than 2%. | Who counts from the file now finds the printed scores. |
| 13 | Some scores had no forecasts in the file. | They stand apart, under `alsoScored`, with the reason. | Words only. |
| 14 | The star of "trade with others" meant nothing: copies of other states did as well. | A cause counts as proven only if its range lies above zero and at most 4 of 99 copies taken from other lines are worth as much. | Trade is no longer said to help. See part E. |
| 15 | A yes or no question got a star from 2.7 stretches of time. | The rule of C 5 holds here, too. | The 30% fall within ten years: +10 (+4 to +24)* then, +10 now, without a range. A fall counts only when the whole span has ended. |
| 16 | The yearly return of shares runs to January of the next year. | The cause uses the return of the year before. | One month of peeking, worth nothing: the average miss of the richest 1% changed by at most 0.2% at any distance. |
| 17 | The data changed while the check was running, and nobody would have noticed. | The fingerprints of all data files stand in `results.json` and `no_peek.json`, and `check.py` compares them. | No number changed. |

**From the check of the data** (`data/CORRECTIONS.md`): eight rows were corrected or got a note, and one of them moves a score. The loss of hospital fluids in 2024 was the maker's own forecast, not a count: -5.3% then, -8.5% now. The middle miss of the shock engine stays 4.6 points. The simple rivals get worse: "nothing happens" from 5.2 to 6.8, plain values from 8.3 to 9.9. So one single row widens our lead.
One country now gets one range. In the first version Japan was a miss as a state and a hit as a land with the same middle forecast. Now both share one pool of misses.
A later check found one more number that is too large: 7.5% of the world's oil was missing in November 1973, not in all five months. It changes nothing, because the engine says 0 for every smaller loss as well.
At the very end the program was made faster (it no longer waits between its two rounds, and works each level of the ranges out once). `results.json` kept every byte.

### D. Scores of the main method

Middle miss in % (points for homes). "Inside" is how many of 100 true values fell inside the wide and the narrow range (80 and 50 are promised); in brackets the wide one with the rule as first planned. "Worst" is the worst ten starting years for the wide range ("-" where the bad years hold too few forecasts to be counted). "Better" is how many % smaller our average miss is, with a 90% range. The best simple guess is picked after the test, so it is a hard rival. Where fewer than three separate stretches of time can be compared there is no range.

| group | years | trials | middle miss: our rule / nothing changes / last pace / half of it / usual pace | inside | worst | up or down right (the common one anyway) | order (last pace) | better than "nothing changes" | better than "last pace" | better than the best simple guess |
|---|---|---|---|---|---|---|---|---|---|---|
| industry share | 1 | 1,611 | 2.2 / 2.4 / 2.3 / 2.2 / 2.4 | 79, 49 (78) | 68 from 1970 | 61 (54) | 0.28 (0.26) | +4 (+2 to +6)* | +3 (+2 to +4)* | half of it: 0 (0 to +1) |
|  | 5 | 1,511 | 7.1 / 8.3 / 8.0 / 7.0 / 8.3 | 80, 53 (81) | 65 from 1970 | 63 (55) | 0.39 (0.30) | +9 (+3 to +15)* | +15 (+10 to +19)* | half of it: +3 (0 to +5)* |
|  | 10 | 1,332 | 11.1 / 13.5 / 14.0 / 11.5 / 13.5 | 83, 54 (83) | 59 from 1970 | 66 (57) | 0.42 (0.35) | +11 (-6 to +29) | +21 (+12 to +31)* | half of it: +4 (0 to +8) |
|  | 20 | 915 | 19.9 / 23.6 / 25.3 / 20.2 / 23.6 | 86, 55 (83) | 69 from 1970 | 72 (59) | 0.53 (0.48) | +14 | +26 | half of it: +3 |
| industry size | 1 | 1,611 | 2.6 / 4.4 / 2.5 / 3.0 / 2.9 | 80, 52 (79) | 66 from 1970 | 79 (79) | 0.28 (0.26) | +22 (+14 to +30)* | +3 (+1 to +4)* | last pace: +3 (+1 to +4)* |
|  | 5 | 1,511 | 8.3 / 18.3 / 9.4 / 11.2 / 9.0 | 81, 53 (81) | 70 from 1970 | 87 (87) | 0.39 (0.30) | +39 (+30 to +49)* | +13 (+10 to +17)* | usual pace: +5 (0 to +11) |
|  | 10 | 1,332 | 13.1 / 37.9 / 16.6 / 19.3 / 15.8 | 84, 53 (82) | 71 from 1970 | 92 (92) | 0.42 (0.35) | +49 (+20 to +78)* | +20 (+19 to +21)* | usual pace: +7 (-13 to +28) |
|  | 20 | 915 | 29.8 / 79.4 / 33.1 / 30.6 / 31.8 | 89, 47 (86) | 84 from 2000 | 95 (95) | 0.53 (0.48) | +52 | +21 | usual pace: +5 |
| state, output per person | 1 | 3,753 | 1.8 / 3.1 / 1.8 / 2.2 / 2.0 | 85, 55 (82) | 81 from 1980 | 80 (81) | 0.29 (0.32) | +27 (+21 to +32)* | +2 (-2 to +7) | last pace: +2 (-2 to +7) |
|  | 5 | 3,549 | 7.9 / 13.1 / 7.1 / 8.0 / 7.5 | 81, 51 (74) | 69 from 1980 | 85 (87) | 0.25 (0.35) | +29 (+18 to +40)* | 0 (-12 to +12) | usual pace: -2 (-11 to +8) |
|  | 10 | 3,294 | 15.9 / 25.7 / 14.1 / 14.8 / 14.2 | 77, 46 (67) | 65 from 1980 | 88 (88) | 0.21 (0.33) | +29 (+22 to +37)* | +3 (-19 to +26) | usual pace: -4 (-14 to +5) |
|  | 20 | 2,784 | 32.5 / 53.8 / 31.2 / 26.7 / 24.7 | 75, 41 (52) | 65 from 1970 | 90 (90) | 0.07 (0.27) | +32 | +14 | usual pace: -9 |
| state, whole output | 1 | 3,519 | 1.8 / 4.0 / 1.8 / 2.5 / 2.1 | 86, 58 (84) | 83 from 2010 | 87 (87) | 0.34 (0.36) | +39 (+33 to +45)* | +1 (-5 to +6) | last pace: +1 (-5 to +6) |
|  | 5 | 3,315 | 7.4 / 18.8 / 7.0 / 9.7 / 8.7 | 88, 63 (85) | 76 from 1980 | 92 (93) | 0.35 (0.41) | +47 (+38 to +56)* | 0 (-13 to +13) | last pace: 0 (-13 to +13) |
|  | 10 | 3,060 | 14.7 / 39.0 / 13.9 / 18.2 / 17.0 | 90, 66 (89) | 75 from 1980 | 94 (94) | 0.41 (0.40) | +49 (+36 to +63)* | +4 (-20 to +28) | last pace: +4 (-20 to +28) |
|  | 20 | 2,550 | 27.5 / 82.8 / 32.0 / 32.1 / 31.4 | 93, 72 (91) | 89 from 1980 | 95 (95) | 0.47 (0.37) | +55 | +20 | usual pace: +9 |
| state, people | 1 | 3,519 | 0.1 / 1.0 / 0.2 / 0.5 / 0.9 | 81, 53 (83) | 61 from 2020 | 97 (91) | 0.96 (0.92) | +88 (+84 to +92)* | +42 (+34 to +50)* | last pace: +42 (+34 to +50)* |
|  | 5 | 3,315 | 0.7 / 5.1 / 1.2 / 2.4 / 4.4 | 86, 63 (89) | 67 from 2020 | 94 (91) | 0.94 (0.91) | +83 (+80 to +87)* | +30 (+23 to +37)* | last pace: +30 (+23 to +37)* |
|  | 10 | 3,060 | 2.0 / 10.6 / 2.9 / 4.7 / 9.4 | 89, 65 (91) | 85 from 2000 | 92 (92) | 0.91 (0.89) | +79 (+74 to +84)* | +22 (+8 to +35)* | last pace: +22 (+8 to +35)* |
|  | 20 | 2,550 | 6.7 / 21.9 / 7.4 / 8.1 / 20.4 | 91, 67 (92) | 78 from 1950 | 90 (94) | 0.89 (0.89) | +71 | +12 | last pace: +12 |
| land, output per person | 1 | 1,400 | 1.7 / 2.9 / 1.6 / 2.0 / 1.9 | 83, 54 (85) | 76 from 1960 | 81 (82) | 0.36 (0.47) | +30 (+25 to +35)* | -5 (-13 to +2) | last pace: -5 (-13 to +2) |
|  | 5 | 1,320 | 7.1 / 12.4 / 5.9 / 7.4 / 7.0 | 77, 52 (88) | 64 from 1970 | 88 (88) | 0.33 (0.54) | +34 (+27 to +40)* | -10 (-32 to +11) | last pace: -10 (-32 to +11) |
|  | 10 | 1,220 | 15.5 / 25.1 / 11.6 / 13.6 / 13.8 | 75, 46 (82) | 58 from 1960 | 91 (90) | 0.32 (0.52) | +35 (+26 to +43)* | -8 (-48 to +32) | last pace: -8 (-48 to +32) |
|  | 20 | 1,020 | 31.7 / 49.1 / 25.5 / 25.8 / 25.1 | 74, 39 (61) | 59 from 1950 | 93 (92) | 0.27 (0.43) | +36 | +5 | usual pace: +1 |
| land, whole output | 1 | 1,380 | 1.7 / 4.2 / 1.6 / 2.4 / 2.0 | 86, 59 (85) | 80 from 1970 | 90 (90) | 0.38 (0.50) | +47 (+43 to +51)* | -6 (-15 to +3) | last pace: -6 (-15 to +3) |
|  | 5 | 1,300 | 6.8 / 21.0 / 6.0 / 10.0 / 7.6 | 88, 62 (91) | 82 from 1980 | 96 (96) | 0.42 (0.57) | +55 (+50 to +60)* | -9 (-30 to +13) | last pace: -9 (-30 to +13) |
|  | 10 | 1,200 | 14.8 / 44.5 / 11.7 / 20.0 / 15.7 | 92, 64 (91) | 85 from 1980 | 98 (98) | 0.50 (0.55) | +58 (+50 to +65)* | -2 (-38 to +33) | last pace: -2 (-38 to +33) |
|  | 20 | 1,000 | 28.5 / 101.4 / 26.6 / 40.9 / 28.0 | 93, 71 (93) | 87 from 1980 | 98 (98) | 0.61 (0.47) | +61 | +13 | usual pace: +9 |
| land, people | 1 | 1,380 | 0.1 / 1.4 / 0.2 / 0.7 / 0.7 | 86, 61 (84) | 64 from 2020 | 98 (96) | 0.96 (0.94) | +92 (+90 to +95)* | +50 (+42 to +59)* | last pace: +50 (+42 to +59)* |
|  | 5 | 1,300 | 0.6 / 7.3 / 1.1 / 3.0 / 3.5 | 89, 70 (88) | 70 from 2020 | 97 (96) | 0.95 (0.93) | +88 (+86 to +91)* | +37 (+27 to +48)* | last pace: +37 (+27 to +48)* |
|  | 10 | 1,200 | 1.7 / 15.5 / 2.7 / 5.7 / 7.0 | 91, 72 (92) | 90 from 1960 | 97 (97) | 0.94 (0.93) | +85 (+83 to +87)* | +29 (+11 to +47)* | last pace: +29 (+11 to +47)* |
|  | 20 | 1,000 | 6.3 / 34.4 / 8.2 / 10.2 / 15.6 | 91, 69 (90) | 73 from 1950 | 96 (98) | 0.90 (0.90) | +77 | +19 | last pace: +19 |
| tech (25) | 1 | 1,087 | 4.6 / 3.5 / 5.8 / 5.3 / 3.8 | 76, 45 (74) | 68 from 1980 | 73 (74) | 0.35 (0.31) | +7 (+3 to +10)* | +15 (+7 to +24)* | half of it: +5 (0 to +11) |
|  | 5 | 999 | 21.4 / 23.3 / 24.4 / 18.2 / 21.6 | 79, 50 (69) | 71 from 1950 | 78 (82) | 0.63 (0.62) | +30 (+21 to +39)* | +3 (-11 to +17) | half of it: +3 (-3 to +8) |
|  | 10 | 879 | 41.5 / 35.7 / 45.6 / 33.2 / 45.9 | 75, 51 (69) | 65 from 1970 | 79 (82) | 0.67 (0.66) | +37 (+16 to +59)* | +9 (-16 to +34) | half of it: +6 (-6 to +18) |
|  | 20 | 644 | 66.2 / 59.1 / 75.0 / 70.3 / 103.1 | 73, 54 (78) | 60 from 1960 | 84 (82) | 0.65 (0.55) | +41 | +14 | last pace: +14 |
| tech, all 87 records | 1 | 3,292 | 3.2 / 2.8 / 3.7 / 3.4 / 2.7 | 78, 43 (76) | 72 from 1980 | 71 (72) | 0.28 (0.27) | +8 (+4 to +11)* | +12 (+6 to +19)* | half of it: +5 (+1 to +8)* |
|  | 5 | 2,953 | 10.5 / 12.2 / 11.2 / 10.2 / 15.5 | 79, 51 (79) | 75 from 1950 | 81 (82) | 0.51 (0.51) | +31 (+24 to +38)* | +3 (-8 to +14) | last pace: +3 (-8 to +14) |
|  | 10 | 2,529 | 19.6 / 21.8 / 20.3 / 17.1 / 34.8 | 80, 54 (79) | 77 from 1950 | 84 (85) | 0.52 (0.51) | +38 (+23 to +52)* | +10 (-9 to +28) | half of it: +6 (-2 to +15) |
|  | 20 | 1,732 | 37.0 / 41.7 / 43.1 / 31.4 / 75.6 | 79, 60 (81) | 72 from 1970 | 87 (87) | 0.50 (0.43) | +39 | +17 | half of it: +12 |
| homes (points) | 1 | 945 | 0.4 / 1.0 / 0.5 / 0.5 / 0.5 | 81, 55 (82) | 75 from 2000 | 87 (83) | 0.58 (0.59) | +42 (+33 to +50)* | +21 (+16 to +25)* | half of it: +7 (0 to +13)* |
|  | 5 | 810 | 1.3 / 3.4 / 1.6 / 1.6 / 2.0 | 84, 58 (89) | 69 from 2000 | 91 (88) | 0.56 (0.60) | +50 (+40 to +59)* | +26 (+15 to +37)* | half of it: +7 (-3 to +17) |
|  | 10 | 664 | 2.9 / 6.0 / 2.8 / 2.4 / 3.4 | 87, 61 (90) | 83 from 1990 | 92 (92) | 0.49 (0.59) | +47 (+33 to +62)* | +2 (-14 to +18) | half of it: -7 (-34 to +20) |
|  | 20 | 444 | 4.2 / 11.0 / 2.6 / 2.3 / 4.5 | 89, 43 (90) | 88 from 1950 | 94 (94) | 0.08 (0.47) | +52 | -12 | last pace: -12 |
| energy | 1 | 455 | 2.1 / 3.9 / 2.2 / 2.5 / 3.6 | 87, 59 (84) | 73 from 2000 | 87 (89) | 0.70 (0.67) | +51 (+43 to +59)* | +10 (0 to +21) | last pace: +10 (0 to +21) |
|  | 5 | 420 | 11.3 / 16.2 / 9.0 / 9.0 / 17.1 | 87, 61 (88) | 63 from 2000 | 94 (94) | 0.79 (0.74) | +45 (+37 to +52)* | 0 (-23 to +23) | half of it: -2 (-18 to +15) |
|  | 10 | 378 | 26.2 / 34.4 / 19.9 / 16.3 / 34.3 | 87, 61 (88) | 69 from 2000 | 97 (97) | 0.80 (0.72) | +38 (+34 to +42)* | -2 (-12 to +7) | half of it: -11 (-33 to +11) |
|  | 20 | 287 | 65.1 / 68.8 / 43.7 / 35.2 / 71.9 | 92, 65 (90) | 78 from 2000 | 100 (100) | 0.77 (0.64) | +31 | -6 | half of it: -16 |
| richest 1% | 1 | 502 | 1.8 / 1.8 / 1.9 / 1.7 / 1.8 | 84, 57 (85) | 77 from 1960 | 55 (51) | 0.03 (0.06) | -2 (-5 to +2) | +2 (-1 to +6) | half of it: -3 (-5 to 0)* |
|  | 5 | 467 | 5.4 / 5.8 / 6.5 / 5.3 / 5.8 | 83, 56 (87) | 71 from 1990 | 54 (55) | 0.09 (0.09) | -1 (-14 to +13) | +14 (+4 to +24)* | half of it: -2 (-10 to +6) |
|  | 10 | 433 | 10.1 / 9.5 / 13.1 / 9.0 / 9.5 | 79, 59 (89) | 60 from 1960 | 61 (58) | -0.07 (-0.05) | -5 (-22 to +13) | +22 (+1 to +42)* | nothing changes: -5 (-22 to +13) |
|  | 20 | 352 | 21.8 / 18.0 / 31.9 / 22.4 / 18.0 | 78, 56 (91) | 66 from 1980 | 57 (60) | -0.02 (-0.03) | -10 | +27 | nothing changes: -10 |
| billionaires | 1 | 67 | 11.2 / 13.2 / 10.4 / 11.2 / 13.2 | 87, 61 (76) | - | 66 (70) | - (-) | +3 (-6 to +12) | -5 (-14 to +4) | last pace: -5 (-14 to +4) |
|  | 5 | 59 | 27.8 / 39.4 / 22.2 / 23.0 / 39.4 | 88, 76 (83) | - | 86 (90) | - (-) | +20 (+6 to +35)* | -12 (-42 to +18) | half of it: -13 (-24 to -2)* |
|  | 10 | 49 | 57.7 / 88.8 / 38.4 / 27.2 / 88.8 | 80, 73 (92) | - | 96 (98) | - (-) | +22 | -42 | half of it: -50 |
|  | 20 | 29 | 215.4 / 332.3 / 64.4 / 74.3 / 332.3 | 66, 62 (93) | - | 97 (100) | - (-) | +12 | -108 | last pace: -108 |
| industry share, 19 lines of 1950 | 1 | 1,338 | 2.0 / 2.1 / 2.0 / 1.9 / 2.1 | 78, 48 (75) | 61 from 1970 | 60 (53) | 0.27 (0.26) | +4 (+1 to +7)* | +3 (+1 to +4)* | half of it: 0 (-1 to +1) |
|  | 5 | 1,262 | 5.8 / 6.9 / 6.7 / 5.9 / 6.9 | 79, 54 (78) | 62 from 1970 | 63 (54) | 0.36 (0.30) | +8 (+1 to +15)* | +16 (+10 to +22)* | half of it: +3 (-1 to +6) |
|  | 10 | 1,103 | 10.0 / 12.0 / 12.1 / 10.0 / 12.0 | 83, 57 (81) | 63 from 1970 | 66 (54) | 0.41 (0.35) | +9 (0 to +18)* | +22 (-3 to +47) | half of it: +5 (-14 to +23) |
|  | 20 | 741 | 16.3 / 19.7 / 21.7 / 15.8 / 19.7 | 88, 62 (86) | 72 from 1970 | 68 (53) | 0.47 (0.47) | +11 | +29 | half of it: +2 |
| people, 22 states that count every year | 1 | 1,518 | 0.1 / 0.5 / 0.2 / 0.3 / 1.0 | 76, 45 (78) | 47 from 2020 | 94 (88) | 0.89 (0.77) | +75 (+69 to +82)* | +33 (+24 to +43)* | last pace: +33 (+24 to +43)* |
|  | 5 | 1,430 | 0.8 / 2.6 / 1.0 / 1.4 / 5.4 | 85, 57 (88) | 68 from 2020 | 89 (89) | 0.81 (0.71) | +66 (+61 to +71)* | +18 (+10 to +27)* | last pace: +18 (+10 to +27)* |
|  | 10 | 1,320 | 2.1 / 5.1 / 2.2 / 2.8 / 11.5 | 89, 63 (92) | 73 from 2000 | 87 (91) | 0.70 (0.64) | +56 (+46 to +67)* | +7 (-9 to +22) | last pace: +7 (-9 to +22) |
|  | 20 | 1,100 | 6.3 / 9.9 / 5.3 / 4.8 / 26.3 | 90, 67 (91) | 73 from 2000 | 83 (94) | 0.65 (0.65) | +38 | -19 | half of it: -27 |
| people, 29 other states | 1 | 2,001 | 0.1 / 1.7 / 0.2 / 0.8 / 0.7 | 85, 59 (86) | 71 from 2020 | 98 (93) | 0.96 (0.90) | +91 (+88 to +95)* | +47 (+38 to +57)* | last pace: +47 (+38 to +57)* |
|  | 5 | 1,885 | 0.7 / 8.8 / 1.4 / 3.9 / 3.5 | 87, 67 (89) | 66 from 2020 | 98 (92) | 0.93 (0.87) | +88 (+85 to +91)* | +37 (+26 to +47)* | last pace: +37 (+26 to +47)* |
|  | 10 | 1,740 | 1.9 / 18.6 / 3.5 / 7.5 / 7.1 | 90, 67 (91) | 82 from 2010 | 97 (93) | 0.88 (0.84) | +85 (+81 to +89)* | +30 (+7 to +52)* | last pace: +30 (+7 to +52)* |
|  | 20 | 1,450 | 7.0 / 41.2 / 9.8 / 14.1 / 14.3 | 92, 67 (92) | 76 from 1950 | 96 (93) | 0.83 (0.81) | +79 | +25 | last pace: +25 |

**Read plainly, ten years ahead:**

* Against "nothing changes" our rule is proven better in 11 of 14 rows. Not proven: the shares of industries (+11 (-6 to +29); proven at 1 year, +4 (+2 to +6)*, and at 5, +9 (+3 to +15)*).
* **For the richest 1% our rule is no better than "nothing changes"**: -5 (-22 to +13). For billionaires there are too few years.
* Much of the lead over "nothing changes" is easy: output, people and energy mostly grow, and anybody who says "it grows" wins.
* Against the best simple guess our rule is proven better only for people: +22 (+8 to +35)* for states and +29 (+11 to +47)* for lands. Everywhere else the difference may be luck, and in 7 of 14 rows the simple guess was ahead.
* Up or down: where nearly everything grows we are right no more often than who always says "up". For industry shares it is 66 against 57.

### E. What each cause is worth

How many % larger the average miss gets without the cause, over all distances. Minus: the forecast is better without it. **Proven** means two things: the range lies above zero, and at most 4 of 99 copies are worth as much. A copy is the same cause taken from another line, so it means nothing. Groups that borrow a rule (sizes, whole output, lands) also need the proof in the group the rule was made for. "All together" is the step from the own pace alone to all causes.

| group | proven | no proof | seems to mislead | all together |
|---|---|---|---|---|
| industry share | how large already +3.1 (+0.8 to +5.4) | what richer people want +2.2, its own pace +1.1 | its price so far -1.2 (-2.1 to -0.3) | +4.4 (+2.1 to +6.6)* |
| industry size | the whole economy +63.0 (+17.5 to +108.5) | what richer people want +1.8, its own pace +1.1, how large already +0.3, its price so far -0.9 | - | +1.0 (-3.4 to +5.4) |
| state, output per person | - | the usual pace +27.4, workers still to come +1.6, trade with others +0.8, people of working age +0.7, distance to the richest +0.4, share invested -0.8, its own pace -1.4, years of school -2.2 | - | -0.5 (-13.2 to +12.2) |
| state, whole output | - | the usual pace +25.8, more people +15.4, workers still to come +1.8, people of working age +1.2, trade with others +0.8, its own pace +0.3, distance to the richest -0.5, share invested -0.9, years of school -3.3 | - | -1.3 (-7.1 to +4.4) |
| state, people | pace turning +17.5 (+11.3 to +23.6), its own pace +2.6 (+1.0 to +4.2) | what trends miss +6.0, children per woman +3.5, share of children 0.0, how rich -0.3, share of old people -0.5 | - | +27.3 (+15.0 to +39.5)* |
| land, output per person | - | the usual pace +31.5, workers still to come +2.5, distance to the richest +2.3, people of working age +2.0, its own pace +0.4, trade with others +0.4, share invested -1.3, years of school -1.7 | - | +1.9 (+0.7 to +3.1) |
| land, whole output | - | the usual pace +31.5, more people +31.1, workers still to come +2.9, people of working age +2.3, distance to the richest +2.0, its own pace +0.8, trade with others +0.4, share invested -1.4, years of school -2.4 | - | +1.8 (-2.7 to +6.3) |
| land, people | pace turning +23.2 (+18.2 to +28.3) | what trends miss +10.3, children per woman +4.5, its own pace +4.1, share of children 0.0, how rich -0.1, share of old people -0.5 | - | +37.2 (+26.0 to +48.5)* |
| tech (25) | - | what trends miss +3.3, its pace since birth +2.0, how much is made +0.2, its own pace 0.0, part that is luck -0.4 | - | +1.8 (-1.2 to +4.9) |
| tech, all 87 records | what trends miss +8.8 (+7.6 to +10.0) | its pace since birth +2.3, its own pace +1.1, how much is made +0.1, part that is luck -0.2 | - | +2.6 (+1.4 to +3.9)* |
| homes (points) | the usual pace +72.6 (+5.7 to +139.5), its own pace +15.6 (+6.8 to +24.5) | how full already +0.7, past its peak +0.4, how old it is -0.3 | - | +0.8 (-8.0 to +9.6) |
| energy | - | the usual pace +64.8, its own pace +20.8, share of all energy +5.5, pace turning +1.9, its price so far +0.3 | - | +8.1 |
| richest 1% | - | its own pace +2.6, gains of shares -0.1, how dear shares are -0.3, height against its past -5.6 | - | -5.9 (-27.1 to +15.3) |
| billionaires | - | its own pace +13.4, gains of shares +0.5, height against its past -0.6, how dear shares are -0.7 | - | -1.1 |

7 causes had a range above zero and were held against copies. 7 passed.

In plain words: beyond a thing's own pace, the causes help for **people** (much: +27 (+15 to +40)*), a little for **industries** (+4.4 (+2.1 to +6.6)*) and for **technology when all 87 records are counted** (+2.6 (+1.4 to +3.9)*). **For output per person of states and lands, for homes and for the wealth of the richest they add nothing that we can prove.** The gap to the richest, investment, schooling and trade are fine stories, and in this test they did not make the forecast better. For energy and billionaires the past is too short to say.

### F. Every variant

How much larger (+) or smaller (-) the average miss is than with the main method, in %, over all distances, with a 90% range. The main method was not changed after seeing this. Variants 1 to 19 were in the plan. Those from 20 on were tried after the first score.

| nr | variant | industry | state | people | tech | homes | energy | wealth |
|---|---|---|---|---|---|---|---|---|
| 1 | pull 5 | -0.5 (-3.1 to +2.1) | +2.1 (-0.9 to +5.0) | -2.9 (-5.0 to -0.7)* | +2.1 (-8.3 to +12.6) | -0.9 (-5.0 to +3.2) | -8.9 | +3.3 (-5.4 to +12.0) |
| 2 | pull 80 | +2.5 (-1.2 to +6.2) | -2.2 (-4.5 to +0.1) | +5.0 (+1.3 to +8.7)* | +1.1 (-14.2 to +16.4) | +3.7 (-4.6 to +12.0) | +15.4 | -0.3 (-9.7 to +9.1) |
| 3 | no Huber weights | +0.6 (-1.2 to +2.5) | +3.9 (-1.9 to +9.8) | -0.2 (-2.2 to +1.8) | +13.7 (+7.4 to +20.0)* | -0.1 (-4.6 to +4.4) | -2.7 | +0.4 (-2.5 to +3.3) |
| 4 | pace of 5 years | +0.2 (-1.8 to +2.1) | -0.9 (-6.0 to +4.2) | -1.8 (-2.8 to -0.8)* | +1.8 (-1.0 to +4.5) |  | +2.3 | +2.9 (-0.5 to +6.4) |
|  | the simple guess "last pace" itself with that pace | +14.4 (+7.1 to +21.6)* | +3.0 (-1.9 to +7.9) | -14.4 (-18.9 to -9.9)* | +9.6 (-10.4 to +29.6) |  | -6.3 (-13.7 to +1.1) | +13.2 (-7.5 to +33.8) |
| 5 | pace of 20 years | -0.6 (-1.4 to +0.2) | -0.2 (-1.5 to +1.1) | +1.8 (-0.3 to +3.8) | +2.4 (-6.3 to +11.0) |  | +0.5 | 0.0 (-6.2 to +6.1) |
|  | the simple guess "last pace" itself with that pace | -11.8 (-18.7 to -4.9)* | +0.9 (-1.2 to +2.9) | +21.4 (+11.6 to +31.2)* | +0.1 (-10.7 to +10.8) |  | +6.3 (-9.9 to +22.6) | -6.7 (-23.4 to +10.0) |
| 8 | plain average of the three | +0.2 (-2.9 to +3.3) | -6.5 (-12.1 to -0.9)* | +87.5 (+19.3 to +155.7)* | +4.8 (-5.6 to +15.2) | -5.3 (-13.9 to +3.4) | -9.4 | -6.4 (-14.7 to +1.8) |
| 9 | home is its own pace |  | -4.5 (-11.2 to +2.1) |  |  |  |  |  |
| 10 | only the past since 1950 |  | -4.7 (-22.9 to +13.4) |  |  |  |  |  |
| 12 | home is its own pace | +8.2 (+0.2 to +16.3)* |  |  |  |  |  |  |
| 13 | only the past since 1963 | +2.0 (-0.2 to +4.2) |  |  |  |  |  |  |
| 14 | buyers and suppliers, table of 2024, whole chain | -1.2 (-2.9 to +0.6) |  |  |  |  |  |  |
| 15 | home is the usual pace of the group |  |  |  | +18.2 (-20.8 to +57.1) |  |  |  |
| 16 | one more cause: bits, not atoms |  |  |  | -2.2 (-13.7 to +9.2) |  |  |  |
| 17 | trend as a straight line in points |  |  |  |  | +8.0 (-15.8 to +31.7) |  |  |
|  | that straight line against the main method |  |  |  |  | +22.1 (+16.1 to +28.0)* |  |  |
| 18 | home is its own pace |  |  |  |  | -0.4 (-17.2 to +16.3) |  |  |
| 20 | whoever was best so far | +1.3 (-0.5 to +3.2) | +0.6 (+0.4 to +0.9)* | +1.8 (-1.5 to +5.0) | -0.1 (-4.9 to +4.6) | +1.8 (-5.2 to +8.9) | +3.9 | -0.2 (-1.4 to +0.9) |
| 22 | buyers and suppliers, table of 2024 (as first published) | -1.4 (-3.7 to +1.0) |  |  |  |  |  |  |
| 23 | the same table scaled to the sizes of each year | -0.5 (-3.2 to +2.2) |  |  |  |  |  |  |
| 24 | records filled to the last point of the file (as first published, peeks) |  |  |  | +1.0 (-6.3 to +8.2) |  |  |  |
| 25 | half of its own last pace | +2.7 (-2.6 to +8.0) | +1.7 (-7.3 to +10.6) | +164.3 (+40.2 to +288.4)* | +8.9 (-6.6 to +24.3) | -0.1 (-17.0 to +16.8) | -1.1 | -7.6 (-19.2 to +4.0) |
| 28 | the usual pace of the group |  | -2.0 (-12.7 to +8.7) | +290.3 (+213.8 to +366.9)* | +42.5 (-19.4 to +104.4) | +26.8 (+13.7 to +39.8)* | +40.9 |  |

Variant 11, states with the Maddison figures as they are (they know the prices of 2011): middle miss of our rule / nothing changes / last pace 1 year 1.7 / 3.2 / 1.8; 5 years 6.9 / 14.0 / 7.1; 10 years 14.5 / 27.2 / 15.6; 20 years 26.2 / 58.9 / 32.5. Better than "last pace" at ten years: +10 (-4 to +23). It looks better than the main method because these figures know a later year, so it is not used.

Variant 19, stock spread evenly over the cut: middle miss 5.3 points in place of 4.6, harm told right 18 of 22 in place of 19. Variants 6, 7, 21, 26 and 27 are other rules for the ranges and stand in part G.

What the variants say:
* The pull of 20 is a fair middle: a weaker one would have been better for people (-2.9 (-5.0 to -0.7)*), a stronger one perhaps for states (-2.2 (-4.5 to +0.1)).
* Not trusting outliers mattered for technology (without it +13.7 (+7.4 to +20.0)*), and so did letting industries fall back to standing still (else +8.2 (+0.2 to +16.3)*).
* **For output per person the plain average of the three (our rule, nothing changes, last pace) is better than our rule**: -6.5 (-12.1 to -0.9)*. Falling back to the state's own pace in place of the usual pace of all looks better too (-4.5 (-11.2 to +2.1)), and so do rules that start in 1950 (-4.7 (-22.9 to +13.4)), but that may be luck. The usual pace carries the boom after 1945 forward for too long. The main method stays as planned, with its worse score.
* For output per person two guesses with nothing fitted are as good as our rule: half of the last pace +1.7 (-7.3 to +10.6), the usual pace of the group -2.0 (-12.7 to +8.7). For people they are far worse (+164 (+40 to +288)* and +290 (+214 to +367)*).
* "Bits, not atoms" is worth nothing that we can prove (-2.2 (-13.7 to +9.2)), although it was chosen with hindsight.
* Following whoever had been best so far (variant 20) never helped. For states it did a little harm (+0.6 (+0.4 to +0.9)*). Who won yesterday is a poor guide to who wins tomorrow.

### G. Every rule for the ranges

All pairs of the nine groups that teach and of the distances 1 to 25 years. "Off" is how far the share inside is from 80 on average. "Fine" adds how wide a range is to how far the truth lies outside, against the rule as first planned (1): smaller is better.

| nr | rule | inside 80 | off | worst ten years, average | worst below 60 | fine |
|---|---|---|---|---|---|---|
| 21 | as first planned | 82 | 7.2 | 68 | 15 of 79 | 1.00 |
| 26 | as first published: never narrower farther ahead | 82 | 7.2 | 68 | 15 of 79 | 1.00 |
| 27 | the repair the check proposed: counts starting years, not lines | 90 | 11.3 | 81 | 0 of 79 | 1.36 |
| 6 | as first planned, without the roughness | 74 | 10.6 | 64 | 18 of 79 | 1.11 |
| 7 | as first planned, only the last 30 years | 82 | 6.1 | 66 | 22 of 79 | 1.00 |
| now | **the rule now** | 82 | 5.0 | 72 | 5 of 79 | 1.11 |

So the new rule fails less often in bad times and misses its promise by less, but **its ranges are not sharper**: by the count "fine" they are a little worse than the planned ones (1.11, and 1.01 without the two lines of billionaires, whose ranges became very wide). They became better for homes, output and the richest 1%, worse for technology, energy and billionaires.

The rule now was chosen in a small laboratory on the first version (`work/lab.py`; nine groups at 1, 5, 10 and 20 years, all numbers against the first version). All 13 rules that were tried:

|  | rule | inside 80 | off | worst ten years, average | worst below 60 | width | fine |
|---|---|---|---|---|---|---|---|
| A | as first published | 83 | 7.4 | 63 | 12 | 1.00 | 1.00 |
| B | counts starting years, not lines (the repair the critic proposed) | 91 | 11.9 | 78 | 1 | 1.74 | 1.44 |
| C | as first published, without the roughness | 81 | 4.3 | 66 | 8 | 1.01 | 1.01 |
| L | level by leaving out one stretch of time after the other | 81 | 6.9 | 64 | 11 | 0.92 | 0.96 |
| P | L, and the weight of the wobble learned, pulled toward full weight | 80 | 5.8 | 64 | 9 | 0.90 | 0.94 |
| Q | L, and the weight of the wobble learned, pulled toward none | 80 | 4.6 | 64 | 8 | 0.91 | 0.95 |
| N | **the new rule: Q, one pool for states and lands, kinds apart, widening as the misses have grown** | 82 | 5.1 | 69 | 5 | 0.95 | 0.96 |
| Ns | N, states and lands apart | 82 | 5.1 | 68 | 6 | 0.96 | 0.97 |
| Nt | N, all 87 technologies in one pot | 81 | 5.5 | 69 | 4 | 0.93 | 0.96 |
| Nw | N without any wobble | 82 | 5.2 | 69 | 3 | 1.02 | 1.01 |
| Ng | N, widening only in step with the years | 80 | 4.5 | 65 | 9 | 0.92 | 0.95 |
| Nl | N with the old formula for the level | 82 | 5.0 | 69 | 4 | 0.94 | 0.96 |
| N3 | N, but three ended stretches needed in place of two | 81 | 4.6 | 70 | 3 | 0.94 | 0.95 |

Why this one: a range should keep its promise in bad times too, without becoming so wide that it says nothing. The rule that counts starting years is safest in bad times (78 against 69), but 91 of 100 fall inside where 80 are promised, and its ranges are 1.8 times as wide. This was a choice made with the test years in view, so trust the column of the first plan more than the new one.

### H. After the first score

**Too high or too low?** How many of 100 true values came lower than said, ten years ahead, by the time the forecast was made. 50 is fair.

| group | made 1950 to 1972 | made 1973 to 1989 | made since 1990 |
|---|---|---|---|
| industry share | 48 | 44 | 52 |
| industry size | 61 | 48 | 68 |
| state, output per person | 29 | 84 | 65 |
| state, whole output | 36 | 84 | 64 |
| state, people | 67 | 49 | 49 |
| land, output per person | 31 | 77 | 65 |
| land, whole output | 35 | 78 | 65 |
| land, people | 69 | 50 | 54 |
| tech (25) | 47 | 55 | 51 |
| tech, all 87 records | 59 | 55 | 55 |
| homes (points) | 42 | 81 | 65 |
| energy | 70 | 70 | 64 |
| richest 1% | 65 | 14 | 37 |
| billionaires | - | - | 2 |

The rule always believes in the time that has just been. Before the end of the boom it said too little for output per person, after it far too much, and it still says too much. It did not expect the richest to gain as much as they did, and it said far too little for billionaires. Read the looks ahead to 2050 with this in mind.

**Beside the United Nations.** Growth of people as the UN forecast it, against our rule in the same year. Middle miss in %. Our past figures are today's, theirs were the figures of the time, so this is a little unfair to them.

| made in | for | countries | UN | ours | last pace | nothing changes | ours closer |
|---|---|---|---|---|---|---|---|
| 1982 | 1985 to 2000 | 25 | 4.7 | 5.6 | 6.5 | 25.5 | 8 of 25 |
| 2000 | 2001 to 2015 | 26 | 3.1 | 3.5 | 4.8 | 14.5 | 14 of 26 |
| 2012 | 2015 to 2025 | 26 | 1.4 | 1.7 | 4.2 | 8.7 | 14 of 26 |

**Tit for tat, 30 days before against 30 days after.** Hostile moves come in clusters, so "after" alone proves nothing. China moved against the United States within 30 days after a hostile US move in 64 of 100 cases, and in the 30 days before it in 53: +11 (+2 to +20)* points. The other way round it is 79 after and 95 before: -16 (-30 to -2)*. So Washington mostly moved first and Beijing answered. For the other pairs there are too few cases.

**How much, not when.** The shock engine names the size of a fall, not its month: phone gear was worst after 20 months, not 3, and house building after 46, not 7.

**Stars by luck.** Made-up misses with nothing to find, 1,200 tries for each row: how many of 100 get a star? 10 is right for gains (5 on each side), 5 for the worth of a cause.

| what | starting years | years ahead | memory from year to year | now: above + below | first version |
|---|---|---|---|---|---|
| gain over a rival | 75 | 1 | 0 | 4.2 + 4.4 | 6.2 + 6.8 |
| gain over a rival | 75 | 1 | 0.5 | 6.3 + 5.0 | 10.2 + 10.8 |
| gain over a rival | 60 | 1 | 0 | 4.2 + 5.5 | 5.8 + 8.2 |
| gain over a rival | 60 | 1 | 0.5 | 6.2 + 5.5 | 11.1 + 11.6 |
| gain over a rival | 75 | 5 | 0 | 8.2 + 6.3 | 11.4 + 10.8 |
| gain over a rival | 75 | 5 | 0.5 | 8.0 + 6.4 | 13.1 + 13.6 |
| gain over a rival | 60 | 5 | 0 | 7.8 + 6.1 | 14.2 + 12.7 |
| gain over a rival | 60 | 5 | 0.5 | 9.5 + 6.0 | 15.0 + 14.9 |
| gain over a rival | 75 | 10 | 0 | 8.8 + 6.1 | 16.9 + 16.9 |
| gain over a rival | 75 | 10 | 0.5 | 7.7 + 5.5 | 16.8 + 15.8 |
| gain over a rival | 60 | 10 | 0 | 7.0 + 4.8 | 17.1 + 17.8 |
| gain over a rival | 60 | 10 | 0.5 | 8.1 + 5.3 | 20.3 + 18.1 |
| worth of a cause | 75 | all | 0 | 8.5 + 8.1 | - |
| worth of a cause | 75 | all | 0.5 | 8.4 + 8.6 | - |
| worth of a cause | 60 | all | 0 | 9.0 + 9.2 | - |
| worth of a cause | 60 | all | 0.5 | 9.2 + 9.8 | - |

### I. Yes or no, shares, top ten, shocks, moves

| event | trials | came | Brier | Brier of the usual rate | better by % | told apart | worth of causes | odds now (usual) |
|---|---|---|---|---|---|---|---|---|
| US recession within a year | 708 | 173 | 0.173 | 0.195 | +11 (-12 to +35) | 73 | long against short rate +16, more people without work 0, few people without work -1 | 27 (25) |
| The same, asked only outside a recession (12 months) | 600 | 96 | 0.111 | 0.140 | +20 (-8 to +49) | 87 | long against short rate +26, more people without work -1, few people without work -1 | 18 (16) |
| US recession within two years | 564 | 185 | 0.203 | 0.244 | +16 (-2 to +35) | 77 | long against short rate +21, more people without work 0, few people without work -1 | 44 (39) |
| The same, asked only outside a recession (24 months) | 462 | 102 | 0.154 | 0.205 | +25 (+6 to +44)* | 90 | long against short rate +29, more people without work -1, few people without work 0 | 38 (31) |
| US shares fall by 30% within 1 year | 76 | 2 | 0.028 | 0.027 | -3 (-25 to +18) | 84 | how dear shares are -6, rise of three years -1, rise of last year -1 | 3 (5) |
| US shares fall by 30% within 3 years | 74 | 8 | 0.099 | 0.100 | +1 (-21 to +22) | 62 | how dear shares are +1, rise of three years -1, rise of last year +2 | 26 (13) |
| US shares fall by 30% within 5 years | 72 | 12 | 0.139 | 0.144 | +4 (-13 to +20) | 61 | how dear shares are +5, rise of three years -1, rise of last year +1 | 33 (18) |
| US shares fall by 30% within 10 years | 27 | 9 | 0.209 | 0.233 | +10 | 68 | how dear shares are +11, rise of three years 0, rise of last year 0 | 45 (29) |

Only one of these eight is proven better than the usual rate: a recession within two years, asked outside a recession. Of the three signs only the long rate against the short rate helps. Of falls in shares we foresee nothing that we can prove.

**Ten-year return of shares:** 67 forecasts, middle miss 4.0 points a year (average so far 4.1, last ten years again 6.4, no gain 7.7). Better than the average so far by +5 (0 to +10) %. Order 0.10. Inside the wide range 78. The price against profit helps far less than its fame.

**Top ten.** How many of ten are still there. The last pace is known in fewer years, so our own miss in just those years stands behind it.

| years | trials | stayed | we said | our miss | all stay | usual share | last pace (ours in the same years), trials | who stays, told apart | trades: seats missed, ours / same trades |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 132 | 8.5 | 8.7 | 0.98 | 1.47 | 1.02 | 1.03 (0.98), 128 | 82 | 1.37 / 1.22 |
| 2 | 126 | 7.9 | 8.3 | 1.04 | 2.13 | 1.09 | 1.02 (1.01), 119 | 80 | 1.89 / 1.79 |
| 3 | 121 | 7.3 | 7.8 | 1.17 | 2.69 | 1.26 | 1.39 (1.15), 111 | 80 | 2.26 / 2.18 |
| 5 | 110 | 6.5 | 7.3 | 1.26 | 3.51 | 1.47 | 1.27 (1.20), 95 | 80 | 2.75 / 2.67 |
| 7 | 98 | 5.6 | 6.7 | 1.54 | 4.43 | 1.80 | 1.18 (1.29), 77 | 79 | 3.30 / 3.22 |
| 10 | 82 | 4.6 | 6.3 | 1.92 | 5.43 | 2.33 | 1.10 (1.47), 52 | 77 | 3.81 / 3.76 |
| 15 | 55 | 3.0 | 6.3 | 3.35 | 7.04 | 3.80 | 0.75 (3.13), 12 | 77 | 4.38 / 4.36 |
| 20 | 33 | 2.0 | 6.6 | 4.57 | 8.00 | 4.72 | 0.00 (4.34), 1 | 82 | 4.81 / 4.73 |

Up to 5 years our rule and the last pace are about equal. At 10 years the last pace is better, and beyond that it has too few trials to judge. Our rule thinks too well of the giants: it says that more stay than do. In the trades of the ten to come we are no better than "the same trades as today".

**Shocks**, 22 of them, points of output:

| method | middle miss | average miss | harm or no harm told right | order |
|---|---|---|---|---|
| engine | 4.6 | 13.5 | 19 of 22 | 0.74 |
| plain values | 9.9 | 18.8 | 12 of 22 | 0.31 |
| stock spread evenly | 5.3 | 13.6 | 18 of 22 | 0.61 |
| need x lost only | 8.7 | 16.2 | 15 of 22 | 0.56 |
| nothing happens | 6.8 | 17.7 | 8 of 22 | - |

With one plain value in place of each guessed input the engine falls from 19 to 12 right and its miss grows from 4.6 to 9.9. So a good part of its success sits in guesses made by people who knew the ending (34 of 110 inputs).

| shock | said % | happened % | said with plain values % | guessed inputs |
|---|---|---|---|---|
| oil-1973 | 0.0 | -11.9 | 0.0 | others |
| oil-1979 | 0.0 | -5.2 | 0.0 | none |
| kobe-1995 | -2.8 | -2.6 | 0.0 | stock, need |
| taiwan-1999 | 0.0 | 21.0 | 0.0 | stock, others |
| telecom-2001 | -34.9 | -40.7 | -12.1 | stock, others, need |
| airtravel-2001 | -33.0 | -21.7 | -33.0 | none |
| housing-2008 | -37.7 | -34.0 | 0.0 | others, need |
| rareearths-2010 | 0.0 | 2.7 | 0.0 | stock, need |
| japan-2011 | -35.1 | -58.7 | 0.0 | stock |
| thaifloods-2011 | 0.0 | -1.4 | 0.0 | others |
| oilrigs-2015 | -53.5 | -57.6 | -18.4 | stock, others, need |
| pandemic-2020 | -96.0 | -30.6 | -96.0 | none |
| huawei-2020 | -34.1 | -28.6 | 0.0 | lost, others |
| carchips-2021 | -7.9 | -28.6 | 0.0 | stock, others |
| suez-2021 | 0.0 | 2.2 | 0.0 | stock, others, need |
| grain-2022 | 0.0 | 1.0 | 0.0 | others |
| gas-2022 | -6.3 | -3.2 | -6.3 | none |
| graphicscards-2022 | -11.0 | -56.6 | 0.0 | lost, others |
| redsea-2024 | 0.0 | 0.9 | 0.0 | stock, need |
| fluids-2024 | -23.6 | -8.5 | 0.0 | stock, others, need |
| magnets-2025 | -74.1 | 0.4 | -30.7 | stock, others |
| hormuz-2026 | 0.0 | 0.6 | 0.0 | none |

What it misses, and why: 1973 and 1979 (price, fear and dear loans, not missing oil); plane makers in 2001 and 2020 (they lived on old orders); Japan 2011 (one missing part stops a whole car); game cards in 2022 (full shops, so orders fell far more than sales); hospital fluids in 2024 and magnets in 2025 (thrift, larger stocks, and licences that came in time). Car chips in 2021 is no fair test, because its input was worked out from the result.

**Tit for tat.** Is the next move hostile or friendly?

| moves counted | moves | hostile % | right: as mostly | right: own last again | right: as the other just did | Brier: nothing / own / other / both | other adds to own, % | other beats nothing, % |
|---|---|---|---|---|---|---|---|---|
| main | 681 | 67 | 65.3 | 59.3 | 60.2 | 0.2253 / 0.2233 / 0.2205 / 0.2203 | +1.3 (-0.5 to +3.2) | +2.2 (-0.6 to +4.9) |
| with acts that carry out earlier ones | 776 | 64 | 63.5 | 60.4 | 60.7 | 0.2321 / 0.2270 / 0.2253 / 0.2231 | +1.7 (-1.4 to +4.8) | +2.9 (-1.0 to +6.9) |
| without acts that hit all states | 573 | 66 | 65.1 | 59.0 | 59.0 | 0.2270 / 0.2247 / 0.2215 / 0.2215 | +1.4 (-0.1 to +2.9) | +2.4 (+0.8 to +4.1)* |

After a hostile move of the other side the next one was hostile 73 times in 100 (398 cases), after a friendly one 58 (283 cases). So there is some answering, but not enough to beat the simple guess "as mostly so far", and the gain in odds may be luck.

### J. The ten examples

`examples.py` takes their numbers from the final forecasts and stops if a sentence no longer fits. The middle forecasts hardly moved, but the ranges did, so 4 verdicts turned: chips-1980 from "inside" to "miss", japan-1990 from "miss" to "near", internet-1995 from "near" to "miss", sun-2015 from "inside" to "near". Now it is 4 inside, 2 near, 4 miss (before: 6 inside, 1 near, 3 miss). The new rule for the ranges was settled before the examples were worked out again.

How the ten were picked: ten questions and six in reserve were written down before any single line was looked up (the first turn or saying that a history book names for each field). Two were then swapped: a hit (nuclear power from 1975) went out for the widest miss we saw (landline phones), and a miss that depends on how output is counted (China from 1980) for one that does not (Japan from 1990).

### K. How to run it

`python3 run.py` does all of this in the right order and stops at the first thing that is wrong:

1. `backtest.py`: all forecasts, scores and variants (`results.json`)
2. `export.py`: the file for the app (`predict.json`), with the ten examples from `examples.py`
3. `test_no_peek.py`: the proof that nobody peeks (`no_peek.json`); `python3 test_no_peek.py all` does it for every single year (`no_peek_all_years.json`)
4. `log.py`: this log
5. `prediction.py`: the short document (`PREDICTION.md`)
6. `sheet.py`: the picture (`sheet.png`)
7. `check.py`: the tests

`python3 -I prepare.py` joined the data and `python3 work/lab.py` made the two laboratories of parts G and H; both ran once. Plain Python 3 with numpy (the picture also needs Pillow). On a machine with 32 processors that was busy with other work everything took a little over a minute; on four processors it takes about three. On one machine the results are the same to the last byte every time, whether 1, 4 or 32 processes share the work.

### L. Mended after the third round

The critic of the third round (`combine/`) found a fault that was here from the start. Where the newest number is older than the starting year (field `known`), the causes of a forecast were read at ten years after that number, but the forecast is shown at ten years after the starting year. So they did not add up: for the speed of home internet from 2025 the forecast says +2,989%, the causes made only +1,577%. Our check had known of the gap and skipped these forecasts. Now one line in `cast_list` (`backtest.py`) reads the causes at the right place, and `check.py` skips nothing. The causes of 76 of the 3,654 forecasts are different now. No forecast, no range and no score has moved.

Also changed for the project: every path is worked out from the place of the file. Not in this folder: the programs that only wrote documents (`log.py`, `prediction.py`, `sheet.py`), the small programs of the lab (`work/`), the state before the critic came (`before/`), and the downloaded pages. `PREDICTION.md` of this round has been replaced by `combine/PREDICTION.md`. `run.py` runs four steps: the test, the file for the app, the proof that nobody peeked, the checks.
