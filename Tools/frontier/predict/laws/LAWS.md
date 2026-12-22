# Do the laws of competition help the engine to see further?

Part 1 is the plan. It was thought out from 00:28 on and written down on 22 December 2026 at 00:43 (Pacific time), before any score of any law was computed. Part 2 is the log: every run and every variant, in the order of the clock, also the ones that failed. Part 3 is the result in plain words. Part 4 is what is still blind.

# Part 1. The plan

## 1.1 What I knew before I wrote it

* I have read the first engine's files, its scores and its ten examples with what came of them. So I know that landlines fell, that the sun beat every forecast, that Japan slowed after 1990.
* I have read `laws.json`, `shifts.json` and the check of 21 December, 23:17. Their learning rates and swap speeds were worked out with the whole history. None of them is used here. Every rate and every speed below is worked out again from numbers known in year T.
* I know history. The list of jobs in 1.3 was made from one question only: what does a person use this thing for? It holds every line of the group that fits the question, also the newcomers that failed. But nobody can prove such a thing about himself. The tests in 1.5 are there for that reason.
* No score, no miss and no weight of any law was computed before this part was finished.

## 1.2 How a law enters the engine

A law is one more cause. It is a number for one line, one year T and one distance h, in the unit of the group: "so much per year this law pushes the line, up or down". Nought means that the law has nothing to say. It goes into the first engine's rule beside the old causes, with the same pull toward nothing (20), the same care for far-off cases, and only from examples that had ended by T. So the past alone decides how much weight a law gets.

Two things differ from the old causes, for one reason: nought must stay nought.
* A law's number is not measured against its average, but from nought.
* Where a law is silent or unknown, it pushes nothing. (An old cause that is unknown counts as average.)
A law that is known in fewer than 10 independent examples is switched off, as before.

Everything else stays as it is in the first engine: groups, lines, distances (1, 2, 3, 5, 7, 10, 15, 20, 25 years), old causes, bands from past misses, scores from 1950 on.

## 1.3 The laws as numbers

### Replace: the better way takes the stream
**Number.** Ways that do the same job share one stream. The share F of a way is its reach divided by the reach of all ways of that job known in T (homes: share of homes or people; energy: terawatt-hours; else the count). A number may be carried on for at most 3 years (energy: 10, as in the first engine).
1. z = log of F against 1 - F. Its pace is the average of the last 5 years (2 to 8) for things that homes and people buy, and of the last 10 years (5 to 15) for things that stand for decades (power, engines, horses). These are the first engine's own lengths.
2. A way takes part from the year in which its share has reached 1 of 100. Fisher and Pry (1971) say that a swap is on its way once it has "progressed as far as a few percent".
3. How much of such a pace lasts? k is learned from all jobs of all fields together: of the paces of z seen so far, which part was still there h years later, in cases that had ended by T. (Same pull of 20, between 0 and 1. Too few cases: the k of the farthest distance that has enough. None at all: 1, as the authors say.)
4. The S-curve goes on: z + h x k x pace for every way. The shares are stretched so that they add up to 1. This gives F in T + h.
5. The number: for energy (log F then - log F now) / h. For homes the reach that belongs to it, reach x F then / F now, kept between 0.5 and 99.5, as a yearly step on the first engine's scale.
A thing that does several jobs gets the average over its jobs. A thing without a known rival gets nothing.

**Jobs in homes** (all lines of the group `adopt` were asked "what for?"; the rest has no counted rival):
| job | ways |
|---|---|
| talk to someone far away | landline, mobile phone, pay phone, CB radio |
| the phone in the pocket | smartphone, plain mobile phone (mobile less smartphone) |
| news and fun at home | radio, television, internet |
| listen to talk | radio, podcast |
| how television comes in | aerial (rest), cable, satellite |
| pay for television | cable or satellite subscription, paid online video |
| the picture | colour television, black and white (television less colour) |
| films at home | video recorder, DVD player, digital recorder, paid online video |
| online films on the big screen | streaming stick, smart television |
| go online | CompuServe, internet |
| the line into the internet | dial-up, fast internet |
| a screen of one's own | computer, tablet, smartphone |
| books on a screen | e-book reader, tablet |
| music in the pocket | music player, smartphone |
| games | game console, smartphone |
| cook a meal | stove, microwave oven |
| the cooker | electric cooker, other modern stoves (stove less electric cooker) |
| friends and posts | Facebook, Instagram, Pinterest, LinkedIn, Twitter, Snapchat, WhatsApp, TikTok, Reddit, YouTube |
| pull and carry on the road | car (against horses and mules, both counted in number, 1910 to 1960) |

Failed or fallen newcomers in it: CB radio, CompuServe, e-book reader, music player, digital recorder, streaming stick. Prestel and Minitel have no rival counted in their own country, 3D television has two years only: they get no number. For quadraphonic sound, videodisc, Concorde, nuclear ships, typewriters, letters and telegrams there are no yearly counts in the data I was given, and I may not go and fetch them.

**Energy.** One job, ten ways: coal, oil, gas, nuclear, water, wind, sun, wood, biofuel, other.

**Other jobs, only to learn k** (one country or the world each): horses and mules against motor vehicles on US roads 1910 to 1960; steam against diesel engines on US rails 1935 to 1960; film against digital cameras 1999 to 2007; shops against online shops, US, 1999 to 2025; automatic gears, power steering, disk brakes, radial tyres, electronic ignition in new US cars; electric against other new cars, world, 2010 to 2025; the world's electricity by source, 1985 to 2025.

**Kept aside as a check from outside** (never used to learn anything): fixed and mobile phones in all other countries; electricity by source in all countries; electric cars by country.

**Expected sign:** plus. **Made for:** every line and year in which the number is known and not nought.

### Learn: every doubling makes it cheaper
**Number for technologies.** w x G - own pace, in "better is up".
* w = how much better per log step of all that was ever made, from the first to the last year known in T (both known). With D doublings seen so far, its own record gets the weight D / (D + 3), the middle one of all records with at least 3 doublings by T gets the rest.
* G = yearly growth of all that was ever made over the next h years, if the yearly output (average of 3 years) goes on growing at its pace of the last 5 years, kept between -20% and +100% a year.
* Counts: the 26 `made` lines. Things from the same factories share a count: transistors made also for chips, computing per dollar and supercomputers; disks also for disk density; wind power also for wind at sea.
* When output grows at a steady pace, this is the same as the thing's own pace (Sahal 1979). So the law can add something only where output speeds up or slows down. I expect little.
**Number for energy.** w x G: how much cheaper the source promises to get every year. For the sources with a price (coal, oil, sun, wind as in the first engine, and nuclear by its building cost), against all energy it has ever given. The others get nothing.
**The loop** (more made, cheaper; cheaper, more bought) is run as a variant: output follows the price with the strength that all `made` lines have shown by T.
**Expected sign:** plus in both. **Made for:** lines with a count (technologies) or a price (energy).

### Erode and compete: gold draws rivals
**States and lands: `star`.** Own pace of the last ten years less the middle pace of the 51 states in the same ten years, where it is above nought; else nought. The strength is learned only from what had ended by T. **Expected sign:** minus. **Made for:** states and years with a star above nought.
**Industries: `keeps`.** Of what a trade adds, the part that is neither pay nor tax (gross profit), less the same part of all private trades, average of the last 3 known years. From the US accounts by industry: the old list of trades 1947 to 1997 if the old file can be read, the new list from 1998 on. Each of the 25 industries is matched to the accounts by its name only; the match is written in the log before a score is computed. **Expected sign:** minus (rivals come, prices fall, its share of the economy falls). **Made for:** industries with a number. How easy it is to enter a trade is not known for the past: left out, and said so.

### Big, and run: the ten largest
**`churn`.** Of the ten names on the same list about five years ago (3 to 7), how many are still on it now. The same number for all ten. **Expected sign:** plus (a quiet time stays quiet). This is the base rate that moves with time.
**`run`.** The company's own yearly growth in size over the same years, less that of place ten. Unknown for those who were not on the list then. **Expected sign:** plus (who stands still falls out).
**Made for:** all.

### Survive: spend more than comes in, and you die
**Firms.** US companies that report to the stock market authority, 2009 to 2025 (the files of the laws' study). Number: months until the cash is gone at last year's loss of cash; nought if it loses none. Question: does it stop reporting within 1, 2, 3, 5 years? Learned only from cases that had ended by T. Measured against the usual rate, and against size alone.
**States.** Debt and what comes in: there is no table of the past in the data I have. No test. Said so.
No group of the engine holds such firms, so this law cannot change a forecast of the app, whatever comes out.

### The ground moves
**Energy: `dear`.** Log of the real oil price (average of the last 3 years) less its average over all years before. For oil itself with the sign turned. **Expected sign:** plus (dear oil sends people to the others). **Made for:** all sources from 1950 on.
**States and lands,** three numbers that belong together:
* `tide`: middle ten-year pace of the 51 states in T less the average of that number over all earlier years. Expected plus.
* `buys oil`: `dear` for everybody who is not a big seller. Expected minus.
* `sells oil`: `dear` for members of the club of oil sellers (OPEC) in year T. Expected plus.
**The stop of 1973** is worked out again with the true course of the months instead of 7.5% for five months.

### Give back
Tested in the first round: hardly any gain. No new test. It stays in the table with that word.

### People, wealth, recessions, shares
No law of the list has a number for them. They stay as they are.

## 1.4 Variants that will be run, for information
* replace: (a) no limit of 1%, (b) limit of 5%, (c) nothing damped, k = 1, (d) pace over 10 years for homes and 20 for energy, (e) the law as the backbone: the engine starts from the law's number at full weight and the past corrects it, (f) the law alone, without any other cause.
* learn: (a) with the loop, (b) only its own record, no middle one, (c) the law alone.
* erode: `star` against the state's own long pace instead of the middle of all.
* big and run: each of the two alone.
* ground: `tide` alone; the two oil numbers alone.
* All laws together in each group.

## 1.5 When a law has earned its place
The miss is counted as in the first engine (% of the number; points for homes; for the ten largest the squared miss of the odds). The gain is by how many % the average miss is smaller with the law than without it, each distance counting the same.

A law **helps** in a group only if all five hold for its main form:
1. On the lines it is made for, 1 to 10 years ahead, the gain is above nought with its whole 90% range. The range comes from separate stretches of 15 years, at least three of them. Fewer stretches: it cannot be told, and that counts as no.
2. On the same lines, 1 to 25 years ahead, the gain is above nought.
3. On the whole group, 1 to 25 years ahead, the average miss is not larger.
4. At most 4 of 99 copies do as well as the law in point 1. A copy is the same law with its numbers dealt out to the wrong lines (for numbers that are the same for all lines: to the wrong years).
5. The gain of point 1 stays above nought when any one line, or any one whole job, is left out of the count.
**If one fails, the law's weight in the engine is nought.** It stays in the table.

A variant may take the place of a main form only if it passes the same five and a sixth: somebody who in every year had looked only at forecasts that had already ended, and had picked the better of the two engines, would also have gained. The log then says that this form was picked after scores were seen.

If two laws pass in one group, both go in, if together they are no worse than the better one alone.
**The new engine of a group** is the first engine plus the laws that passed there. Where none passed, the first engine speaks.
Beside each law stand: the first engine, still, last pace, half the last pace, the usual pace. Each distance is shown alone with the range of the first round (stretches 1.5 times the distance).

The ten examples are worked out again with the new engine. Beside them stands what the engine with all laws at once would have said, whether they passed or not.

## 1.6 No peeking
The rules of `METHOD.md`, part 1, hold for every new number: shares, paces, k, learning rates, middle records, output growth, the average oil price so far, the club of oil sellers, the profit of a trade. The files are cut off after T, everything runs again, and each number must come out the same.
What still knows a little of the future: which things have a count today; the class "same job" was thought out by someone who knows how it ended; today's versions of the accounts; the oil price is cleared of inflation with today's index (its level against its own past does not change much by that).

# Part 2. The log

* **00:43** Plan written. Its fingerprint (sha256 of part 1, without empty space at its ends) is in `plan.sha256`; `check.py` compares it.
* **00:45** Extra numbers collected by `build_data.py` into `data/laws-data.json`; no score yet. The old accounts file could be read, so `keeps` exists for 21 of the 25 industries from 1947 and for software and internet from 1997. The two governments have no profit: no number. The match of names is the tables `OLD` and `NEW` in `build_data.py`. What cannot be matched well: restaurants stand under shops in the old lists; electric household goods stand under computers and chips; software and internet have no line of their own before 1997. Gross profit holds also the income of owners (farmers, doctors, lawyers) and the wear of machines, so land and houses always look rich.
* **00:45** One more variant announced, before any score: `keeps` against the trade's own average so far, because the plain number also says how much machinery a trade needs.
* **00:48** `engine.py` (copy of the first engine; the rule can now hold causes that are measured from nought), `laws.py` (the numbers) and `trials.py` (the test) are written. Without any law the copy gives the first engine's forecasts to the last digit in all groups. No score yet. Now the first run: every law alone, main form.
* **00:52** First run, main forms, each law alone (`trials/main.json`). Gain = by how many % the average miss gets smaller on the lines the law is made for, 1 to 10 years ahead, with the 90% range; then 1 to 25 years; then the whole group 1 to 25 years; then how many of 99 wrong copies did as well.

| law, group | own lines, 1 to 10 years | 1 to 25 | whole group, 1 to 25 | copies | all five? |
|---|---|---|---|---|---|
| replace, homes (40 lines) | +0.6% (+0.3 to +1.0) | +0.4 | +0.1 | 2 | yes |
| replace, energy (9) | +1.6% (-4.0 to +7.3) | +2.3 | -0.0 | 0 | no: 1, 3 |
| learn, technologies (10) | -0.7% (-4.7 to +3.4) | -0.5 | -0.2 | 95 | no: all |
| learn, energy (5) | +2.7% (-3.7 to +9.1) | +1.8 | +1.1 | 0 | no: 1 |
| erode, states (51) | +1.2% (-0.4 to +2.7) | +1.3 | +0.1 | 0 | no: 1 |
| erode, lands (20) | +4.1% (-2.6 to +10.8) | +3.6 | +1.9 | 0 | no: 1 |
| compete, industries (23) | -0.4% (-0.7 to -0.1) | -0.4 | -0.4 | 98 | no: all |
| ground, energy (10) | -0.5% (-1.4 to +0.5) | -0.5 | -0.5 | 76 | no: all |
| ground, states (51) | -2.4% (-7.9 to +3.1) | -2.1 | -2.1 | 59 | no: all |
| ground, lands (20) | -1.3% (-5.8 to +3.3) | -1.4 | -1.4 | 29 | no: all |
* **00:53** Second run, the variants that the plan had announced (`trials/variants.json`). Same columns; "picked" = what somebody would have gained who had always taken the engine that was better in the forecasts already ended.

| variant | own lines, 1 to 10 years | 1 to 25 | whole group, 1 to 25 | picked |
|---|---|---|---|---|
| replace, homes: no limit of 1% | +0.8% (+0.3 to +1.3) | +0.5 | +0.2 | +0.6 |
| replace, homes: limit of 5% | +0.5% (+0.2 to +0.9) | +0.3 | +0.1 | +0.4 |
| replace, homes: nothing damped | +1.0% (+0.5 to +1.5) | +0.7 | +0.3 | +0.9 |
| replace, homes: pace over 10 years | +0.2% (-0.1 to +0.4) | +0.1 | +0.0 | +0.1 |
| replace, homes: law as backbone | -16.8% (-48.2 to +14.7) | -15.1 | -11.0 | 0.0 |
| replace, homes: law alone | -34.5% (-48.9 to -20.2) | -29.4 | -24.1 | 0.0 |
| replace, energy: no limit of 1% | +3.3% (-1.1 to +7.8) | +3.0 | +3.0 | +2.4 |
| replace, energy: limit of 5% | -0.2% (-1.6 to +1.2) | +0.0 | -0.2 | -0.4 |
| replace, energy: nothing damped | +1.2% (-5.2 to +7.5) | +1.7 | -0.3 | -0.4 |
| replace, energy: pace over 20 years | +1.6% (-4.1 to +7.3) | +2.2 | +0.2 | -0.3 |
| replace, energy: law as backbone | +2.8% (-19.2 to +24.8) | +7.0 | -1.4 | -2.5 |
| replace, energy: law alone | -41.6% (-97.8 to +14.5) | -29.2 | -37.8 | -0.3 |
| learn, technologies: with the loop | -0.8% (-5.1 to +3.5) | -0.6 | -0.2 | -0.4 |
| learn, technologies: own record only | -1.0% (-2.4 to +0.4) | -0.6 | -0.2 | -0.2 |
| learn, technologies: law alone | +9.0% (-2.2 to +20.2) | +6.9 | -9.5 | +1.6 |
| learn, energy: own record only | +0.1% (-2.0 to +2.2) | +0.1 | +0.0 | -0.2 |
| learn, energy: law alone | -64.0% (-102.8 to -25.2) | -47.4 | -34.0 | 0.0 |
| erode, states: against its own long past | +3.4% (-1.2 to +8.0) | +3.3 (+0.1 to +6.5) | +1.6 (+1.0 to +2.2) | +2.1 |
| erode, lands: against its own long past | -1.9% (-3.7 to -0.2) | -1.3 | -1.1 | -0.7 |
| compete, industries: against its own past | -0.6% (-1.9 to +0.7) | -0.5 | -0.4 | -0.3 |
| ground, states: tide only | -1.3% (-4.5 to +1.9) | -0.9 | -0.9 | 0.0 |
| ground, states: oil only | -0.8% (-5.5 to +3.9) | -0.6 | -0.6 | -2.2 |
| ground, lands: tide only | -0.8% (-2.2 to +0.5) | -0.8 | -0.8 | 0.0 |
| ground, lands: oil only | -0.4% (-4.5 to +3.6) | -0.3 | -0.3 | -1.1 |

No variant passes where its main form had failed. In homes three variants pass the first questions as the main form does; they differ from it by less than half a percent, so the main form stays.
* **00:55** Third run, all laws of a group at once (`trials/together.json`). Energy (replace, learn, ground): +0.7% (-1.6 to +2.9) for 1 to 10 years, +0.5 for 1 to 25. States (erode, ground): -0.6% (-5.7 to +4.6), 0.0 for 1 to 25. Lands: +2.4% (-1.7 to +6.6), +2.2 for 1 to 25. None passes. Laws that each help a little do not add up.
* **00:55** Seen while reading the distances: in homes the number of a rival is known in too few ended cases for 15 years and more, so the rule leaves the law switched off there, and the gain at 15, 20 and 25 years is nought. That is what the plan says, but it means that the law has no voice where it is said to matter most.
* **00:55** Written before the run of the ten largest: in the odds rule all numbers are measured against their average, also `churn` and `run`, because a churn of nought would not mean "nothing to say".
* **00:58** The ten largest (`trials/top.json`), squared miss of the odds, against the first engine. Both numbers: +2.0% (-1.0 to +5.1) for 1 to 10 years, +1.9 for 1 to 25, 31 of 99 copies as good. `churn` alone: +2.4% (-1.2 to +6.1), +2.3, 29 copies. `run` alone: -0.1% (-0.3 to +0.1), 0.0, 21 copies. None passes (questions 1 and 4). At ten years the engine with both says 6.0 of ten stay, the first engine 6.3, and 4.6 did.
* **00:58** Written before the run on companies: the number of the law is "which part of the store a year like the last one eats": cash lost in the year / cash in store, between 0 and 4, nought if no cash was lost (that is 12 / months). Companies in the United States with more than $20 million of things (in dollars of 2025). "Gone" = no more yearly report; that is also so when a company was bought.
* **00:59** Companies (`trials/firms.json`; 62,267 company years, 15,886 of them losing cash). Against size alone, the squared miss of the odds gets smaller by 1.1% for one year ahead (better in 11 of 14 years), 0.6% for two (9 of 12), 0.2% for three (6 of 10), and larger by 0.5% for five (better in 2 of 6). Fourteen years are too few for a range. Who had store for less than a year at the last pace: 16 of 100 were gone a year later; who lost no cash: 5 of 100.
* **00:59** Written before the check from outside. Phones: 218 countries without the United States, a country counts from the year it has 5 fixed lines per 100 people; two ways, fixed and mobile. Electricity: all countries with at least two sources. k comes from the American and world jobs only, as known in each year. The rule of the first engine (own pace and how full) is learned inside the check, with and without the rival's number. Averages over 1 to 5 years with stretches of 7.5 years, because the counts are short. Old ways (fixed lines) also by themselves. Electric cars by country are left out: two ways only and 15 years, there the S-curve is the thing's own curve.
* **00:59** The check from outside (`trials/outside.json`). Phones, 159 countries (317 lines): with the rival's number the average miss over 1 to 5 years is 4.6% smaller (+1.2 to +8.0). All of that comes from the mobile phone (+7.4%, +0.8 to +14.0). For the fixed line itself nothing: -0.8% (-11.1 to +9.5). Electricity by source: +0.4% (-0.1 to +0.9). The S-curve alone, without any other cause, is worse than the first engine's rule in both, and for fixed lines worse than "nothing changes": it promises the fall too early.
* **00:59** A new test, thought of after these scores, so it can only inform and cannot put a law into the engine: **does the rival give a warning?** Only things that are not falling yet (own pace not below nought). Question: will its reach be more than a tenth lower in 5 or in 10 years? Odds learned from ended cases from its own pace and size, with and without the rival's number.
* **01:00** The warning test (`trials/warning.json`). No. Homes: of 755 cases that were not falling, 8 were a tenth lower five years later; the odds are as bad with the rival's number as without (+0.3%, -0.7 to +1.3), and for ten years worse (-2.1%). Fixed lines in 158 countries: -0.1% (-4.3 to +4.1) for five years, +1.8% for ten (no range). Electricity: +1.0% (-0.7 to +2.7) and +1.1%. World energy: too few falls to learn from. A rival's rise does not tell, as far as the past could teach it, when the old way begins to fall.
* **01:01** The ten examples with every law, helpful or not (`trials/ten.json`, made by `ten.py`). Only to look at; nothing is chosen from it. Landline 2000 to 2020: 97.6% with and without the law, because in 2000 no thing in homes had yet been watched for twenty years beside a rival, so the law was switched off. Sun 2015 to 2025: 1,140 TWh without, 1,480 with `learn`, 2,811 came. Japan 1990 to 2010: 75,200 without, 77,500 with `star`: the past up to 1990 said that the very fast fell back less than the rest, not more. That is the opposite of the sign I expected.
* **01:02** A new variant, thought of after these scores, called **voice kept**. The first engine says: where a far distance has too few cases, the rule of the farthest distance that has enough speaks. I had forgotten to say the same for a single law. So: a law that is switched off at a far distance keeps the weight (per unit of its number) that it has earned at the farthest nearer distance; the old causes are then fitted to what is left. By the plan it can enter the engine only if it passes all five questions and the sixth.
* **01:07** "Voice kept" (`trials/voice.json`). Homes: +1.3% (-0.3 to +2.9) for 1 to 10 years, +1.3 for 1 to 25, no copy as good, but the range reaches below nought: question 1 fails, so the main form stays. Energy: replace +2.2% (-4.9 to +9.3), learn +2.8% (-4.4 to +9.9), all three together +1.0% (-1.5 to +3.6). States and lands: erode as before (+1.2%, +4.1%, both ranges below nought), ground -2.0% and -0.6%. Nothing new passes.
* **01:07** **Decision by the rules of 1.5.** One law passes, in one group: *replace* in American homes. The new engine is the first engine with this one cause more in homes. In all other groups the first engine speaks, unchanged.
* **01:07** Seen while reading `../predict.json` for the export: the first engine says today that the landline falls to 4% of homes by 2035 and then **comes back** to 62% by 2045 and 68% by 2050. That is nonsense. I first took it for the gap of the entry before the last one (a cause that is switched off far ahead) and let *every* cause keep its voice (`trials_voice.py`, `trials/all_voices.json`). That changes nothing in homes, and nowhere more than luck (industries +0.6%, -0.2 to +1.3; states +0.3%, -0.4 to +1.1; wealth -1.4%, -3.5 to +0.7; the others nought). Not used.
* **01:10** The true reason (`work/landline2.py`): "past its peak" is known for everything, so it is never switched off. But 20 years ahead only five things that had passed their peak have ended cases (landline, radio, car, washer, dishwasher), and all but the landline stayed. So its weight there is nearly nought, and the usual way of things in homes, which goes up, takes over. The rule for each distance knows nothing of the rule for the distance before it.
* **01:10** A repair of the first engine, not a law, written down before its run: **step by step**, for homes only. For 15, 20 and 25 years the rules for 5 and 10 years are used again, on the numbers the forecast itself has reached after 10 and after 20 years (its height, its pace over the last five years of the forecast, its distance from its peak, its age; a rival's number is silent there). All rules are those of year T. Judged on the whole group against the first engine: 1 to 25 years and 15 to 25 years; picked by ended forecasts; without any one line. It is used only if the gain at 15 to 25 years is above nought with its whole range, also for somebody who picks by ended forecasts, and without any one line. It was thought of after seeing scores and one absurd forecast, and this is written wherever it is used.
* **01:15** Step by step (`trials_steps.py`, `trials/steps.json`), homes, all 60 lines, against the first engine: 1 to 10 years the same by build; 15 to 25 years **+5.7%** (+1.1 to +10.2, three stretches of time), the smallest gain without one line +4.8. But somebody who had picked by ended forecasts would have gained +1.1% with a range of -0.7 to +2.9, which reaches below nought. The rule written before the run asks for the whole range there too. So it is **not used**, although it would end the nonsense: with it the landline goes to 1% in 2040 and stays below that, pay TV stays near 42% instead of climbing to 83%. "Half the last pace" is still better than both far ahead (by 3 to 4%). What is left is a warning in words beside the group, and this line for whoever repairs the engine.
* **01:15** The oil stop of 1973 with its true course (`data/shocks.json` here, `work/oil1973.py`). 7.5% of the world's oil was missing only in November 1973. For the other months I have no count; I take ≈3% for the end of October, ≈7% for December, ≈5% for January, ≈4% for February, ≈3% for March, on average ≈5.3%. All together ≈0.27 months of oil were missing instead of 0.38; American stores held 1.6. So the engine's answer does not change: 0%, and -11.9% came. Only the rival "need times what is lost" changes: it says -2.6% instead of -3.7%, and its middle miss over all 22 shocks goes from 8.7 to 9.3 points. What hit America was the price, four times higher, and no law here turns a price into a fall of output.
* **01:15** The new engine as a whole (`backtest.py`, `results.json`, 106 seconds on six cores). All groups but homes, and all scores of recessions, shares, the ten largest, moves and people are the same as in the first engine, to the last digit (`work/same.py`).
* **01:16** Written before its run: the table for the app has a row for "Big grows on big". Size against number ten is a cause of the first engine already, so there is nothing new to put in. To have a number for the row I take this cause out of the first engine and look what is lost, with the same ranges (`trials_big.py`). For information; it changes nothing.
* **01:17** Without this cause the squared miss of the odds is larger: with it, it is 3.6% smaller (+1.8 to +5.5) for 1 to 10 years and 3.8% (+1.5 to +6.2) for 1 to 25 (`trials/big.json`). So this law works already in the first engine. To call it proven it needs questions 4 and 5 too: 99 copies in which the ten sizes of a list are dealt out to the wrong places, and the count without any one list and without any one ten years.
* **01:18** Size passes all five questions: no copy of 99 is as good, and without any one list or any ten years the gain stays between +2.9 and +4.3%. It says the law works, but in the engine nothing changes, for the cause was there from the beginning. (With the three "years on the list, place, trade" the first engine has four causes there; only this one was asked, because only this one is the law.)
* **01:25** No peeking (`test_no_peek.py`, `no_peek.json`): 16 sets of files that end in 1950, 1955, ... 2025, fresh processes, 39.6 million numbers, 3.5 million of them from the laws in every form that was tried. All the same to the last digit. Two leaks were planted on purpose (a record filled to the end of the file; how long a pace lasts, learned from the whole file). Both were found in every year in which they were planted.
* **01:25** The number of the rival and the new forecasts for homes were counted again with plain loops, from the words of the plan, without the engine's code (`check.py`): 56 forecasts, largest gap 0.000000000001 points.
* **01:25** Written before its run: thirteen laws in groups were tried. How many of thirteen numbers that mean nothing would pass by luck? The copies are asked the same questions as if each were a law (`trials_luck.py`). For information.
* **01:29** Luck (`trials/luck.json`, 990 copies). Of 99 meaningless numbers in homes 6 had a range wholly above nought, and 4 passed all five questions. Over the ten laws of the first run: if none of them meant anything, at least one would still have passed with a chance of ≈13 in 100. So the one new pass, *replace* in homes, is likely but not beyond doubt. What speaks for it besides: the check in 159 other countries, which had no part in the learning.
* **01:32** On how many lines does the one gain rest? (`trials_lean.py`, thought of after the scores, for information.) 22 of 40 lines miss less with the rival's number. Without the mobile phone, the landline and colour television the gain is +0.3% and its range touches nought (-0.04 to +0.69); without the best seven nothing is left. The five questions of the plan ask only about one line or one job at a time, so the law keeps its yes; but the table says how thin it is.
* **01:32** Exported (`export.py`): `predict.json` in the format of the first engine, with one more cause (`rival`) in homes, a sentence of causes in every line (`says`, made by rule in `says.py`), the table `laws`, and four new fields in the examples. The final run of the no-peeking test and of `check.py` follows; both stop at the first thing that is wrong.
* **01:39** Checking my own sentences against the numbers (`trials_sides.py`, `trials/sides.json`; thought of after the scores, for information). Two were wrong, one was too bold.
  1. The entry of 01:01 says that in 2000 *no* thing in homes had been watched for twenty years beside a rival. Wrong: seven had been (landline, car, radio, television, colour television, cable television, stove), 151 cases that count as 7.6 separate ones. The rule asks for 10. So the law was silent because it had too few cases, not none. Corrected in part 3 and in `examples.json`.
  2. A draft of part 3 said that the rival's number tells how fast a *new* thing spreads. That holds for the mobile phones of other countries, not for American homes: there the gain is +1.2% (+0.1 to +2.3) for things that no longer rise and +0.5% (-0.1 to +1.0) for things that rise. Where the law says that a thing will lose: +1.3% (+0.9 to +1.6); that it will win: +0.3% (-0.4 to +1.0). The sentence is gone. The two samples agree that something is there, not where.
  3. "The S-curve promises falls too early" was a guess in the entry of 00:59. Now counted: of 3,398 fixed lines in other countries that it said would fall, 73 of 100 stood higher five years later than it had said; of 145 things at home 81 of 100.
  4. The sentences of causes (`says`) said "faster than most". The engine compares with the usual pace of all examples of the past, not with the others of the same year; now it says "than states (things, sources) usually do". And "it is new" is now "it is new to our list", because age is counted from the first count: pay phones are not new.
* **01:45** First full run of all checks on the files of 01:39: all in order.
* **01:45** Read the brief once more and found a paragraph that was added at 01:05, after I had begun: the builder of a view had seen the landline come back, too. The brief now says: find out why, mend it by a rule that is known in T, log it as a new variant, show what it does to the test of the whole group; else leave the number out for things in decline. The first, second and fourth part are done (01:07, 01:10, 01:15). My own rule of 01:10 was harder than the brief: it asked that somebody who picks by ended forecasts gains with his whole range, and he does not (+1.1%, -0.7 to +2.9). By my rule the repair stays out; by the brief the nonsense may not stay in.
  **Decision:** I follow the brief. The repair "step by step" goes into the engine for homes, from 15 years on. The reason is the order to end the nonsense, not a new score; none was computed since 01:15. It is no law, it was made after scores were seen, and it is called that wherever it is used. Its test on the whole group: +5.7% (+1.1 to +10.2) for 15 to 25 years, nothing changes up to 10 years. From today it moves the landline (68% becomes 0.1% in 2050) and pay TV (83% becomes 42%); every other thing moves by at most 2.4 points (`work/steps_look.py`). The simple rivals stay exactly as they were: `usual` never goes in steps.
* **01:49** The engine with the repair ran as a whole (`backtest.py`, 101 seconds). Up to 10 years homes are as before. Average miss of the first engine and the new one at 15 years 7.87 and 7.53 points, at 20 years 9.20 and 8.66, at 25 years 10.16 and 9.55. The simple rivals have the same scores as before to the last digit. "Half the last pace" (7.31, 8.32, 9.19) is still better.
* **01:49** The landline of 2000 looked at once more (`trials_sides.py`), because my reason for the wrong answer was too short. The law itself said in 2000 that the landline would lose: 94.6% down to 79% in ten years. But the engine gave this voice only 4% of its weight. The past had taught it so: by 2000 there were 51 ended cases of ten years in which a rival was said to take something from an old thing at home (radio, television, stove, CB radio). Only 2 had lost anything, none a tenth. The new answer for 2020 is 97.0% instead of 97.6%. 35.2% came. Even the law taken at its word says 86%.
* **01:49** Do falling things still rise again in the forecasts? Yes, many (`trials_turns.py`, `trials/turns.json`). Of 112 forecasts since 1950 for things at home that were falling in that year, the first engine let 110 rise again by a point or more, the new one 96. That is what the past teaches: of 38 falling things whose next ten years are known, 20 stood higher ten years later (car, radio, washing machine, colour television and others). A rule cannot tell a dip from the end. So the file now marks these forecasts (`turns: true`, 29 of them), known in T, with the advice to show the years after the lowest point as "hard to say". No number changes by it.
* **01:53** The no-peeking test stopped at 1960: all numbers were the same, but the new mark `turns` was made in the export, where the test does not look. It is now made in `backtest.py` with the forecast itself, stands in `results.json`, and is tested like every number. The hand count (`check.py`) now also makes 71 forecasts for 15 to 25 years with plain loops, from the words of the log: the same to 12 digits.
* **01:53** Last full run of everything in the right order (`run.py`): back test, export, no-peeking test, results, checks. It stops at the first thing that is wrong. What it wrote is what is handed over.
* **01:59** The full run of 01:53 ended in order. Three corrections to this log, found while reading it once more. The entry of 01:45 says that no score was computed since 01:15: that is true only of the repair itself (the tests of luck, of few lines and of sides came between, all about the rival). The same entry says that all things but two move by at most 2.4 points: I had looked only at things counted in 2025. Dial-up lines, last counted in 2021, move too (2045: 14.5% becomes 0.0%). And the entry of 01:25 speaks of thirteen laws in groups; copies exist for ten of them, so the chance of ≈13 in 100 is about ten.
* **01:59** Part 3 now also shows every law at every distance. These numbers are from the first run (`trials/main.json`); nothing was computed anew.
* **02:44** **A hard critic has read everything, and I have checked each finding with programs of my own (`work/v1` to `v8`). All thirteen are true.** What was wrong:
  1. The sentences. 143 of 547 sentences that can be compared point the wrong way (the critic, who left out tiny changes, counted 130): they say only "Down", or only that a rival takes over, beside a forecast that is higher ten years on. In all 111 "Down" cases the strongest push is the usual pace, and it was never named. In 67 of 77 sentences that name a rival the rival's part is less than a tenth of the strongest other cause.
  2. The check in 159 countries. A landline that stands still, or a made-up rival of 30 or 60 phones for every 100 people, helps the forecast of mobile phones as much as the real landline (+9.5%, +9.4%, +8.1% against +7.4%). So that check proves the bend of the curve and says nothing about rivals. At home it is different: there a rival that stands still does not help (-0.25%), and the real one beats it by 0.9% (0.2 to 1.6).
  3. The ranges for falling things in homes. The 80% range held the truth in 58, 52 and 50 of 100 cases at 5, 7 and 10 years; for rising things in 86 to 90.
  4. The laws that "may be true" rest on two lines each. Without China and South Korea (not learned from, not counted) erode falls from +1.2% to -0.1% for states and from +4.1% to +0.3% for lands; learn, energy from +2.7% to -0.5% without sun and wind; replace, energy from +1.6% to -0.05% without coal and oil.
  5. The law moves forecasts of things that have no known rival, and there it makes them 0.3% worse (-0.7 to +0.2). My own plan (1.3) says: a thing without a known rival gets nothing.
  6. Twitter: 21% now, 64% in 2050, by a forecast that has its lowest point today. 7. "Big grows on big" is the wrong sentence: of companies at least twice as large as number ten 93 of 100 are still there after ten years, but their lead shrinks by about 2% a year. (The shared list of laws has the right sentence by now: "Big stays big.") 8. The repair of the far end was said to be tested on "all 60 lines": only 24 things have ended cases of 15 years and more; it made 17 of them better. 9. Numbers below 0.5% cannot be measured on our scale. 10. Some home counts lie on a dead straight line between two others: the source filled them in. 11. The S-curve runs backwards: h x k, the way that a swap still goes, shrinks with distance (in 2000: 2.0 paces after ten years, 1.1 after twenty; in 38 of 76 years even between 7 and 10 years). 12. One row of the table put the miss at ten years beside the range for 1 to 10 years. 13. My list of jobs does not hold "every line of the group that fits", as 1.1 says: homes with only mobile phones against the landline, and HD television against older sets, are missing.
* **02:44** **What I will change, written before any new score.** I know the critic's scores for some of this, so these are variants thought of after scores, and each is named as such.
  * *k never backwards* (variant 40): h x k(h) may stand still with distance but not shrink. This is how the law was meant ("the S-curve goes on"), so from now on it **is** the law, whatever the score; the five questions are asked again with it, and if it fails them, its weight is nought.
  * *The law speaks only where a rival is known* (variant 41): a thing whose rival's number is unknown gets the forecast of the rule that has never heard of rivals; so do the steps beyond ten years. Questions 1, 2, 4 and 5 are not touched by this (they are asked where a rival is known). Question 3 is asked again, and the sixth one for late variants: does somebody who picks by ended forecasts gain?
  * *Falling things get ranges of their own* (variant 42): the rule that technologies and billionaires have already (point 5 of `bands`: a kind takes its ranges from its own past misses as soon as it has ten separate ones, before that it borrows), but for starting years: falling (own pace below nought) and not falling. It stays if, at 5, 7 and 10 years together, 70 to 90 of 100 truths of falling things lie inside, if their fine (width plus ten times what lies outside) gets smaller, and if the fine of all homes does not grow by more than 2%. If it fails: variant 43, all ranges as they are, but for falling things times one factor for all distances: how much wider the ranges of ended falling forecasts would have had to be.
  * *Counts that lie on a straight line* (variant 44, about the data): four or more equal yearly steps in a row, larger than 0.2 points (up to rounding: 0.05 in a step, 0.11 over all). The counts between the two ends are marked as drawn: they teach only from the year of the far end on, and forecasts that start there are not scored. The list is written into the engine as a list of years, as for industries.
  * *Shown, not scored*: after the lowest point of a forecast that falls and rises again the numbers are left out ("hard to say"), as the brief allows. The scores go on counting them. Homes below 0.5% are shown as 0.5, which means "less than 1 in 100".
  * *Sentences*: the first word is the way the forecast goes, by the forecast's own number; the usual pace is named when it carries the forecast; a rival is named only if its part is at least a third of the strongest cause, as for every other cause. `check.py` must stop if a sentence and its forecast point different ways.
  * *Not changed*: the list of jobs. Adding the two pairs now, when it is known that they would raise the gain (the critic: from 0.6% to about 0.75%), would be choosing by the result.
* **02:51** **The law, repaired (variants 40 and 41), asked again.** With k never backwards, and the drawn counts taken out of the score (variant 44: 43 starting years in 7 lines, 25 of them since 1950), the misses of 1 to 10 years are 0.7% smaller (0.3 to 1.0) on the 40 things with a rival. All five answers stay yes: 1 to 25 years +0.4%, 2 of 99 copies as good, without the mobile phone +0.5%, without the job "talk" +0.5%. Speaking only where a rival is known, it makes the whole group +0.3% better (0.1 to 0.6) instead of +0.2% (-0.3 to +0.7): the range now lies above nought. The other nine tests of the plan give the same answers as at 00:51 (all no).
* **02:51** **Ranges for falling things: both variants fail a question.** Variant 42 (ranges of their own) holds 75 of 100 truths at 5 to 10 years instead of 53, and their fine falls from 6.33 to 5.58. But at 15 to 25 years the ranges become senseless (93 points of 100 wide), and the fine of all homes grows by 6.2%; 2% was allowed. Variant 43 (one factor, 1.36 today) lowers the fine of all homes by 0.7% but holds only 58 of 100 at 5 to 10 years; 70 was asked for.
* **02:51** **Variant 45, thought of after these two scores and written down before its own:** only falling things get ranges of their own, all others keep theirs. Up to ten years from their own past misses, as in 42. Beyond ten years, where only five falling things have ended cases, the wider one of two: their own range at ten years, and the range of all things at that distance. The same three questions decide.
* **02:51** **Variant 45 passes its three questions and is in the engine.** At 5 to 10 years 75 of 100 truths of falling things lie inside the wide range (53 before, 52 in the first engine), their fine is 5.58 instead of 6.33, and the fine of all homes is 0.1% smaller. At 15 to 25 years 76 of 100 (71 before). The price is honest and large: a falling thing can hardly be foreseen. The landline of 2035: 4.4%, range 0.5 to 32 (before: 1.9 to 10). The ranges of all other homes, and of all other groups, are as they were. The table is in `trials/falling.json`.
* **03:19** **One more leak, found by myself while I rewrote the tests.** The marks for filled-in counts kept such counts out of the scores and out of the rules, but not out of the law's own numbers: the share of the mobile phone in 1990 still used the landline's count of 1990, which lies on a straight line to 1993, and k learned from it. The effect must be tiny, but "nobody peeks" has to be true. So now shares, paces and k of a year are worked out from the counts that were known in that year (17 years between 1901 and 1992 in which the count of a landline or a stove was filled in). The test gets a second set of files, in which the filled-in counts of homes are gone, as it has for industries. All trials that were running were stopped and start again. Counts of the other jobs, energy and technology were looked through for dead straight lines, too: none.
* **03:20** The effect is not tiny but nought, to the last digit: in the years in which the count of the landline or the stove was filled in, no rival of theirs was counted at all, so the law was silent. The extra code went out again; the new test stays and watches it.
* **03:26** All trials have run again on the repaired law (`trials/*.json`); the new form is in `trials/here.json`, the rival that stands still in `trials/still.json`, the test without the two best lines in `trials/two.json`, the lead of the biggest companies in `trials/lead.json`. `replace` in the engine's form: +0.7% (+0.3 to +1.0) on its own 40 things, +0.3% (+0.1 to +0.6) on all 60, 2 of 99 copies as good, all five questions yes. By luck alone one of the ten laws would pass in 13 of 100 cases. Now the sentences, the words and the checks are written anew.
* **03:33** **What the file shows, last details.** (No score is touched by this.)
  * The app draws numbers on a scale that has no nought, so a lower edge below 0.5% is shown as 0.1, not as 0; it means "hardly any may be left".
  * Where the number for ten years ahead is left out, the causes (`why`) are left out, too: they would add up to a rise that we do not stand behind.
  * Things that 90 of 100 homes or more have already get the plain reason: "almost all have it already". The rule's own parts, on its stretched scale, had given sentences like "faster than usual" for 96 becoming 98.
  * A cause is named only where its words and its push agree. A record that has stood for years is no longer called "falling", and prices "rose" or "fell" instead of "getting better".
  * After all this: 547 sentences tested against their forecasts, none points the wrong way (143 before). 3 of them name a rival (77 before).
* **03:33** The test of the filled-in counts can fail: with the marks taken away, 90 numbers of 1955 and 91 of 1990 differ (`work/v11_canfail.py`). With the marks none does.
* **03:47** **Three corrections to entries above.** The entries stay as they were written.
  * 01:49 said: "Even the law taken at its word says 86%" for the landline of 2020. That was the S-curve running backwards. Now it stands still beyond ten years and says 79%. 35.2% came.
  * 03:19 said that no other job has a dead straight line. One has: the share of the online shops rises by 0.5 points in each of the six years from 2008 to 2014. These are published counts of the census office, one for every year, and no line drawn between two others. So they stay.
  * The first text for "erode" said that the surprise (the very fast fall back *less* than the rule for all others thought) comes from China and South Korea. Only the gain does. Without these two the surprise is weaker (today by about a third), but it is there in every year and at every distance I looked at (`work/v12_star.py`).
* **03:47** **The repair of the far end, asked once harder.** Without the three things that gain most from it (cable television, internet, air conditioning; picked after the fact) the misses of 15 to 25 years are 3.8% smaller, range -3.5 to +11.0. So the 6.2% rest on few things, too. It stays in the engine, because the brief asks to end the nonsense of things that rise from the dead, and because in no test was it worse than the first engine. It is not proven, and the text says so.
* **03:54** **The new test of the filled-in counts was wrong for 1960, not the engine.** It looked up the marks by the place of a line in the list, and a list that ends in 1960 is shorter, because some things did not exist yet. So the mark of the fridge fell on air conditioning. Now it looks up by name. With that, 1950, 1955, 1960, 1965 and 1990 come out the same.
* **03:54** **One more weak spot, found by myself: the far ranges of things that go on falling.** Of all numbers for falling things that the file would show since 1950, 49 can be checked one year ahead, 9 at five years, 2 at seven (both the landline itself), 1 at ten, none beyond (`work/v14_far_fall.py`). All the other numbers come after a lowest point, where the forecast lets the thing rise again, and those are left out. So the far numbers of the landline and of dial-up lines are not tested by anything. Yet the wide range of the landline ended at 32% in 2035, at 12% in 2040 and at 0.8% in 2050. That is too sure.
* **03:54** **What will be done (variant 46, about the file, not about a score):** for things that are falling, the upper edges of both ranges are not shown lower beyond ten years than at ten years. The rule of the first engine says "never narrower farther ahead"; it holds on the stretched scale of the rule, and now it holds in points, too, where nothing has been tested. The middle number stays. The words of the file say that nothing there is tested, and the counts of the forecasts that were shown and could be checked stand beside the others.
* **03:56** **Variant 46 is in the file writer.** No middle number, no score and no other group is touched. It concerns two lines of today: the landline, whose wide range in 2050 now ends at 32% instead of 0.8%, and dial-up lines, where nothing changes that can be seen. The new list `shownFalling` says how many of the shown numbers for falling things could be checked: 49, 35, 21, 9, 2, 1, 0, 0, 0 at 1 to 25 years, and 40, 34, 21, 9, 2, 1 of them came inside the wide range. Two countings, written separately, give the same.
* **04:06** **Everything has run again from the start** (`run.py`): the test of the past, the file for the app, the test without the future at all 16 starting years, the text, the checks. 39.7 million numbers come out the same when the future is thrown away, and all 3,654 forecasts of the app were made again from files that end in their own year. Both planted leaks were found. Twelve faults planted in a copy of `predict.json` (a sentence that points the wrong way, a falling edge, a wrong gain, a number after the lowest point and others) are all found by `check.py` (`work/v15_checks_can_fail.py`); the first try had missed one, so the check of the upper edges now goes to the last written digit.
* **04:06** **For whoever copied this folder before now** (the averaging round did at 02:07): the old copy has the faults of 3.8. The state before the repair is kept in `work/before-repair/`. New in the code: filled-in counts of homes are marked, falling things have ranges of their own, the rival speaks only where one is known, and its S-curve never runs backwards. So all forecasts for homes changed a little, those of falling things a lot; all other groups are the same to the last digit. New in `predict.json`: numbers can be empty (null) in homes after the lowest point of a forecast marked `turns`, and all causes are empty where the number for ten years ahead is; `drawn` can also stand in homes; `inside80Falling`, `trialsFalling` and `shownFalling` in the group of homes; `tenYears` in the rows of `laws`, whose misses are now of 1 to 10 years; the words `floor`, `edge`, `inside80Falling`, `shownFalling` are new, and `laws`, `says`, `turns`, `drawn`, `noPeeking` were written again; all sentences are new.
* **04:12** *Added by the third round.* Its critic found that the causes of forecasts from an older number (`known`) did not add up, here as in the first round: they were read at ten years after the older number, the forecast is shown at ten years after the starting year. One line in `cast_list` mended, and `check.py` skips these forecasts no more. The causes of 64 of the 3,654 forecasts are different now; no forecast, range or score has moved (`../combine/COMBINE.md`, part 5). For the project, all paths are worked out from the place of the file.

# Part 3. What came out

This part was written anew after a hard critic had read the first version. What he found, and what the repair changed, stands in 3.8.

## 3.1 In short

* **One new law passes the five questions, in one group: "The better way takes the stream", for things in American homes.** The gain is a hair: the misses of 1 to 10 years are 0.7% smaller (0.3 to 1.0) on the 40 things that have a rival, and 0.3% (0.1 to 0.6) on all 60. Ten years ahead alone nothing is proven (+0.4% (-0.2 to +0.9)). From 15 years on it changes next to nothing: too few cases have ended for it to learn from.
* It keeps its weight, because it keeps its five answers. But it is thin: 22 of 40 things miss less with it, seven carry the whole gain, and among ten laws that mean nothing one would pass by luck ≈13 times in 100. The check in 159 other countries, which I had called its best witness, says nothing about rivals (3.2).
* "Big stays big" passes too, but it was in the first engine from the beginning.
* **All others fail or cannot be told:** practice (learn), profit that draws rivals (compete), fast growers that come back (erode), run to stay, spend more than comes in (survive), dear oil and the pace of the time (ground), give back what you get (return).
* So the new engine is the first engine with one more cause in one group. To that come **two repairs, which are no laws**. Far ahead (15 years and more) homes now go step by step, because the first engine let the landline come back from the dead (3.4). And things that are falling have ranges of their own, because the old ones were far too narrow (3.8).
* **Of the ten examples only one gets a new answer**, the landline: 96.9% instead of 97.6%. 35.2% came. Up to ten years ahead the law moves forecasts from today by 0.3 points at most. The repairs move the far end of the landline and of dial-up lines a lot; pay TV and Twitter have no numbers there any more; all others move by at most 2.5 points.
* The three misses that led to this round (the landline, the sun, Japan) are not repaired. Why, stands in 3.4.
* The plainest rival of all is still ahead where it was ahead: "half of the last pace goes on". Middle miss of our engine against that rule: homes (points): 2.94 against 2.38 at ten years, 3.81 against 2.25 at twenty; energy (%): 26.2 against 16.3 at ten years, 65.1 against 35.2 at twenty; states (%): 15.9 against 14.8 at ten years, 32.5 against 26.7 at twenty; lands (%): 15.5 against 13.6 at ten years, 31.7 against 25.8 at twenty; technologies (%): 41.5 against 33.2 at ten years, 66.2 against 70.3 at twenty.

## 3.2 Every law, on the lines it is made for

The first six numbers are the middle miss ten years ahead: first engine, engine with the law, nothing changes, last pace, half the last pace, usual pace. For companies it is the squared miss of the odds. Then by how many % the **average** miss gets smaller with the law: for 1 to 10 years (90% range), for 1 to 25 years, and for 1 to 25 years in the whole group. Then how many of 99 meaningless copies did as well. Last, whether all five questions of 1.5 have the answer yes, and if not, which fail. "Replace, homes" stands here in the form that the engine uses: it speaks only where a rival is known.

| law, group | lines | first engine | with the law | still | last pace | half pace | usual | gain, 1 to 10 years | 1 to 25 | whole group | copies | helps? |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| replace, homes | 40 | 3.4 points | 3.5 points | 8.0 points | 4.4 points | 2.7 points | 3.8 points | +0.7% (+0.3 to +1.0) | +0.4% (+0.1 to +0.7) | +0.2% (+0.0 to +0.5) | 2 | **yes** |
| replace, energy | 9 | 21.5% | 20.2% | 23.2% | 13.9% | 10.9% | 31.9% | +1.6% (-4.0 to +7.3) | +2.3% (no range) | -0.0% (no range) | 0 | no: 1, 3 |
| learn, technologies | 10 | 154.8% | 145.3% | 1272.3% | 147.5% | 191.3% | 861.3% | -0.7% (-4.7 to +3.4) | -0.5% (no range) | -0.2% (-1.2 to +0.9) | 95 | no: 1, 2, 3, 4, 5 |
| learn, energy | 5 | 33.3% | 33.2% | 22.0% | 41.9% | 17.0% | 48.7% | +2.7% (-3.7 to +9.1) | +1.8% (no range) | +1.1% (no range) | 0 | no: 1 |
| erode, states | 51 | 16.7% | 17.1% | 31.9% | 13.2% | 14.0% | 15.2% | +1.2% (-0.4 to +2.7) | +1.3% (-1.3 to +3.9) | +0.1% (-2.3 to +2.5) | 0 | no: 1 |
| erode, lands | 20 | 19.7% | 19.8% | 39.8% | 12.5% | 17.5% | 19.3% | +4.1% (-2.6 to +10.8) | +3.6% (-4.2 to +11.4) | +1.9% (-1.5 to +5.2) | 0 | no: 1 |
| compete, industries | 23 | 10.9% | 11.1% | 13.0% | 13.9% | 11.5% | 13.0% | -0.4% (-0.7 to -0.1) | -0.4% (-0.6 to -0.2) | -0.4% (-0.6 to -0.2) | 98 | no: 1, 2, 3, 4, 5 |
| ground, energy | 10 | 26.2% | 27.3% | 34.4% | 19.9% | 16.3% | 34.3% | -0.5% (-1.4 to +0.5) | -0.5% (no range) | -0.5% (no range) | 76 | no: 1, 2, 3, 4, 5 |
| ground, states | 51 | 15.9% | 17.1% | 25.7% | 14.1% | 14.8% | 14.2% | -2.4% (-7.9 to +3.1) | -2.1% (-6.7 to +2.6) | -2.1% (-6.7 to +2.6) | 59 | no: 1, 2, 3, 4, 5 |
| ground, lands | 20 | 15.5% | 16.2% | 25.1% | 11.6% | 13.6% | 13.8% | -1.3% (-5.8 to +3.3) | -1.4% (-6.9 to +4.1) | -1.4% (-6.9 to +4.1) | 29 | no: 1, 2, 3, 4, 5 |
| run and churn, ten largest | 98 | 0.228 | 0.221 | | | | 0.296 | +2.0% (-1.0 to +5.1) | +1.9% | | 31 | no: 1, 4 |
| big (already in the first engine), ten largest | 98 | 0.238 | 0.228 | | | | 0.296 | +3.6% (+1.8 to +5.5) | +3.8% | | 0 | **yes** |
| survive, companies, 1 year ahead | 8868 | 0.0567 | 0.0560 | | | | 0.0570 | +1.1% (no range) | -0.5% at 5 years | | | no: cannot be told |

**The same by distance.** By how many % the average miss is smaller with the law, on its own lines. A star: the whole 90% range lies on one side of nought. A question mark: fewer than three separate stretches of time, no range.

| law, group | 1 y | 2 y | 3 y | 5 y | 7 y | 10 y | 15 y | 20 y | 25 y |
|---|---|---|---|---|---|---|---|---|---|
| replace, homes | +0.3 | +0.5 | +1.0* | +0.8* | +1.0* | +0.4 | +0.0? | +0.0? | +0.0? |
| replace, energy | +0.7 | +1.0 | +1.2 | +2.0 | +1.6 | +3.2 | +3.3? | +3.6? | +3.8? |
| learn, technologies | -1.7 | +0.3 | +1.3 | -0.2 | -1.7 | -1.8? | -0.8? | +0.1? | +0.0? |
| learn, energy | +2.0 | +2.3 | +2.6 | +3.9 | +4.3 | +1.1 | +0.0? | +0.0? | +0.0? |
| erode, states | +1.1 | +0.7 | +0.9 | +1.8 | +1.2 | +1.4 | +1.3? | +2.1? | +1.3? |
| erode, lands | +3.5* | +3.7 | +4.4* | +5.0* | +4.2 | +3.6 | +2.7? | +3.2? | +2.3? |
| compete, industries | -0.2 | -0.2 | -0.3* | -0.5* | -0.6* | -0.7* | -0.6? | -0.5? | -0.1? |
| ground, energy | -0.1 | -0.1 | -0.3 | -0.9 | -0.6 | -0.8 | -0.5? | -0.5? | -0.5? |
| ground, states | +0.4 | +0.1 | -0.9 | -2.6 | -5.1 | -6.5 | -4.2? | -2.2? | +2.2? |
| ground, lands | +1.0 | +0.9 | +0.3 | -0.6 | -3.5 | -5.7 | -4.2? | -2.4? | +1.6? |

59 of these numbers have a range. About 6 stars would come by luck alone, 10 came, and four of them are against a law. That is why the plan asks its questions about all near distances together, and not about the best one.

All laws at once: energy +0.7% (-1.5 to +2.9), states -0.6% (-5.7 to +4.6), lands +2.4% (-1.7 to +6.6). None passes.
"Give back": tested in the first round. Who knows the last move of the other side has odds that are 1.3% better (-0.5 to +3.2). Not tested again.

**On how many lines do the "maybe" laws rest?** On two each. The two lines that gain most (picked after the fact, so this is the hardest way to ask) are neither learned from nor counted (`trials_two.py`):

| law, group | gain, 1 to 10 years | without | gain without them |
|---|---|---|---|
| erode, states | +1.2% (-0.4 to +2.7) | China, South Korea | -0.07% (-1.05 to +0.91) |
| erode, lands | +4.1% (-2.6 to +10.8) | China, South Korea | +0.31% (-2.70 to +3.32) |
| learn, energy | +2.7% (-3.7 to +9.1) | sun, wind | -0.46% (-1.01 to +0.10) |
| replace, energy | +1.6% (-4.0 to +7.3) | coal, oil | -0.04% (-0.55 to +0.47) |
| replace, homes | +0.7% (+0.3 to +1.0) | mobile phone, landline | +0.42% (+0.00 to +0.84) |

So the gain of erode is China and South Korea, that of learn in energy is sun and wind, and that of replace in energy is coal and oil. Nothing general is left of these three gains. Only replace in homes keeps something.

**Is it the rival, or only the bend of the curve?** (`trials_still.py`) The law asked once more, with a rival that stands still where it is, and in other countries also with a made-up one.

| gain, near distances | the real rival | a rival that stands still | made up: 30 of 100 | made up: 60 of 100 | real against still |
|---|---|---|---|---|---|
| mobile phones, 159 other countries, 1 to 5 years | +7.4% (+0.8 to +14.0) | +9.5% (+2.0 to +17.1) | +9.4% (+1.6 to +17.3) | +8.1% (+1.8 to +14.3) | -2.3% (-3.8 to -0.9) |
| American homes, 1 to 10 years | +0.7% (+0.3 to +1.0) | -0.2% (-0.7 to +0.3) | | | +0.9% (+0.1 to +1.6) |

In other countries a made-up landline helps as much as the real one, or more. So that check shows only that a new thing slows down when it fills up; it says nothing about rivals. At home it is different: there a rival that stands still does not help, and the real one does.

**How sure is the one yes?** Ten numbers that mean nothing would give at least one yes with a chance of ≈13 in 100 (`trials_luck.py`). Nothing from outside speaks for it any more. At home the gain is surer for things that no longer rise (+1.2% (+0.1 to +2.3)) than for things that rise (+0.5% (-0.1 to +1.1)). So something small may be there. I would not build more on it before it has been seen in other data.

## 3.3 The law that passes, distance by distance

Homes, points. "Average" is what the gain is made from; "middle" is what the app shows.

| years ahead | forecasts | average, first | average, with the law | gain on the 40 lines | middle, first / with | middle: still / last pace / half / usual | gain on all 60 lines |
|---|---|---|---|---|---|---|---|
| 1 | 435 | 1.29 | 1.29 | +0.3% (-0.2 to +0.7) | 0.52 / 0.53 | 1.0 / 0.69 / 0.62 / 0.70 | +0.2% (-0.1 to +0.4) |
| 2 | 418 | 2.01 | 2.00 | +0.5% (-0.2 to +1.2) | 1.05 / 1.03 | 2.0 / 1.23 / 1.00 / 1.05 | +0.3% (-0.1 to +0.6) |
| 3 | 385 | 2.60 | 2.57 | +1.0% (+0.4 to +1.6) | 1.07 / 1.07 | 2.5 / 1.47 / 1.24 / 1.39 | +0.5% (+0.2 to +0.8) |
| 5 | 351 | 3.90 | 3.87 | +0.8% (+0.4 to +1.2) | 1.58 / 1.55 | 4.0 / 2.16 / 1.57 / 2.16 | +0.4% (+0.2 to +0.6) |
| 7 | 314 | 5.64 | 5.58 | +1.0% (+0.1 to +1.9) | 2.42 / 2.39 | 5.0 / 2.93 / 2.42 / 2.62 | +0.5% (-0.1 to +1.2) |
| 10 | 289 | 8.19 | 8.16 | +0.4% (-0.2 to +0.9) | 3.40 / 3.47 | 8.0 / 4.42 / 2.69 / 3.82 | +0.2% (-0.2 to +0.6) |
| 15 | 219 | 9.02 | 9.02 | +0.0% (no range) | 2.47 / 2.47 | 12.0 / 4.48 / 2.74 / 3.22 | +0.0% (no range) |
| 20 | 177 | 9.72 | 9.72 | +0.0% (no range) | 3.75 / 3.75 | 14.0 / 3.66 / 2.10 / 3.85 | +0.0% (no range) |
| 25 | 145 | 11.98 | 11.98 | +0.0% (no range) | 3.37 / 3.37 | 15.5 / 3.38 / 2.06 / 4.00 | +0.0% (no range) |

All distances from 1 to 10 years together, each counting the same: average miss 3.94 points without the law and 3.91 with it. That is the row in the table `laws` of the file.

Without any one line the gain of 1 to 10 years stays at +0.54% or more (the worst: without mobile), without any one job at +0.49% (without "talk"). Somebody who had picked the better engine in every year, by ended forecasts alone, would have gained +0.5% (+0.1 to +0.9) on these lines and +0.3% (-0.0 to +0.6) on all 60: yes, but on all 60 the range touches nought. At ten years, over all 60 lines, the new engine is no better than the first.

**The gain rests on few lines.** 22 of the 40 lines miss less with the law, the others a little more. Taking out the lines that gain most, one after the other (`trials_lean.py`): without 1 of them +0.54% (+0.19 to +0.90), without 3 of them +0.34% (-0.13 to +0.82), without 5 of them +0.13% (-0.42 to +0.68), without 7 of them +0.00% (-0.38 to +0.37). So a handful of things carries it: the mobile phone, television, colour television, the landline, dial-up, Facebook, Twitter.

**The whole engine for homes, with law and repairs.** Both engines on the same forecasts. All 60 lines up to ten years; from 15 years on only 24 things have cases that have ended (23, 22, 21 at 15, 20 and 25 years). Points.

| years ahead | average, first engine | average, new | middle, first | middle, new | average: still | last pace | half pace | usual |
|---|---|---|---|---|---|---|---|---|
| 10 | 6.43 | 6.42 | 2.95 | 2.94 | 12.08 | 6.51 | 5.94 | 7.79 |
| 15 | 8.00 | 7.60 | 3.30 | 3.10 | 16.35 | 6.90 | 7.32 | 9.32 |
| 20 | 9.14 | 8.54 | 4.15 | 3.81 | 19.26 | 8.03 | 8.25 | 10.23 |
| 25 | 9.96 | 9.26 | 4.00 | 3.20 | 21.50 | 9.69 | 8.95 | 10.69 |

The repair of the far end makes the misses of 15 to 25 years 6.2% smaller (2.0 to 10.5, three stretches of time). 18 of the 24 things miss less with it. Without the three that gain most (cable television, internet, air conditioning) +3.8% (-3.5 to +11.0) is left: no longer proven. It was made after scores were seen, so all this is a little too kind. Somebody who had chosen by ended forecasts would have gained only +1.0% (-0.7 to +2.8). Against "half the last pace" the engine is still 3.6% worse there (from 17.1% worse to 9.9% better: it cannot be told), and at 15 and 20 years the plain last pace has the smaller average miss, too.

## 3.4 What each law taught

* **Replace.** At home the rival's number is worth something where it says that a thing will lose (+1.3% (+0.9 to +1.6)), and nothing sure where it says that it will win (+0.3% (-0.4 to +1.0)). It does not tell when the *old* thing begins to fall: asked just that, the rival's number makes the odds no better (+0.3% (-0.7 to +1.3) in homes, -0.1% (-4.3 to +4.1) for fixed lines in other countries). My reading: people keep the old thing for years beside the new one, and our counts say who *has* a thing, not who *uses* it. As the only cause it is much worse than the first engine (-34.5% (-48.9 to -20.2)). Taken at its word, the S-curve promises falls too early: of the fixed lines that it said would fall, 73 of 100 stood higher five years later than it had said, and of the things at home 81 of 100.
* **The landline of 2000.** The engine now ties it to the mobile phone. The law itself said in 2000 that the landline would lose: 95% down to 79% in ten years, and no further. But the past had taught the engine to give this voice only 4% of its weight. By 2000 there were 51 ended cases of ten years in which a rival was said to take something from an old thing at home (radio, television, stove, CB radio); only 2 had lost anything. For twenty years ahead there were too few cases (seven things that count as fewer than 8 separate cases, the rule asks for 10), so there the law speaks only through the first ten years. In our list no rival had emptied a place in American homes before, so nothing said that it could happen.
* **The landline of today.** The first engine lets it fall to 4% in 2035 and rise to 68% in 2050. The reason: each distance has its own rule, and 20 years ahead only five things that had passed their peak have ended cases; four of them stayed. So the usual way of things at home, which is up, took over. The repair uses the rules of 5 and 10 years again on what the forecast has reached. Now the landline is at 1.3% in 2040 and under 1% in 2050.
* **Learn.** Where output grows at a steady pace, "cheaper with every doubling" and "its own pace goes on" are the same sentence. So it adds nothing for technologies. For the sun it would have helped: 1,480 instead of 1,140 from 2015, and 2,811 came. But over all five sources and all years the gain (+2.7% (-3.7 to +9.1)) cannot be told from luck, and it is the sun's and the wind's alone. Asked in 2010 for the same year 2025 it would have had no voice: too few cases of fifteen years had ended by then.
* **Erode.** I expected that the very fast come back faster than the rest. The past says the opposite in every year I looked at (1960, 1980, 2000, 2015, 2025) and at every distance: they fell back *less* than the rule for all others thought. So for Japan in 1990 the law would have pushed up, not down. That surprise holds without China and South Korea, too (today a third weaker); the gain does not. The variant that measures a state against its own long past looks better (+3.4% (-1.2 to +8.0)), but its range holds nought too, and for the lands it does harm.
* **Compete.** How much profit an industry keeps says nothing about its future part of the economy. The first engine does better without it. How easy it is to enter a trade, the thing that should matter, is not in any table of the past that I have.
* **Big.** Of companies at least twice as large as number ten, 93 of 100 are still among the ten after ten years (of the others 40). But they do not pull away: among those that stay, the lead over number ten shrinks by 2.2% a year (1.1 to 3.3; 17 companies). So "big stays big" is right and "big grows on big" is not.
* **Run, churn.** How many of the ten changed in the last years adds a little (+2.4% (-1.2 to +6.1)), but 29 of 99 copies did as well. How fast a company grows against number ten adds nothing (-0.1% (-0.3 to +0.1)).
* **Survive.** Companies: short of money is a true sign (16 of 100 gone within a year, against 5 of those that lost none). It makes the odds for one year 1.1% better and is gone after three to five years. Fourteen years are too few to call it proven. No line of the app is such a company.
* **Ground.** The price of oil and the pace of the world, both known in T, made no group better. The misses are 0.5 to 2.4% larger with them, and that may be luck. My guess: after a shock the own pace of each line has moved already, and a second cause for the same thing only adds noise. The stop of 1973 with its true course changes no answer.

## 3.5 The ten examples, old and new

| example | first engine | | new engine | | with all laws, also those that failed (range) | what came |
|---|---|---|---|---|---|---|
| soviet-1960 | The Soviet economy will make goods and services worth 5,980 billion dollars in 1985, in prices of 2021 (range 920 to 39,000), well below America. | inside | the same | inside | 5,940 billion dollars (range 802 to 44,000). | It made 6,107 billion dollars, far less than America. |
| chinese-people-1970 | China will have 1,500 million people in 1995 (range 670 to 3,400). | inside | the same | inside | no law has a number for it | It had 1,226 million. |
| oil-stop-1973 | The oil in store will last, so American output will not fall: 0%, give or take 5 points. | miss | the same | miss | no law has a number for it | By May 1975 the output of American factories, mines and power plants had fallen 11.9%. |
| chips-1980 | The biggest chip of 2005 will hold 6.35 million tiny switches, called transistors (range 960,000 to 42 million). | miss | the same | miss | 6.35 million switches (range 964,000 to 41.9 million). | It held 305 million. |
| richest-1980 | The richest 1% of Americans will own 20.9% of all wealth in 2005 (range 12.5 to 34.7). | inside | the same | inside | no law has a number for it | They owned 32.3% by the long count. |
| japan-1990 | Japan will make goods and services worth 75,200 dollars a person in 2010, in prices of 2021 (range 49,500 to 114,000). | near | the same | near | 75,200 dollars a person (range 48,800 to 116,000). | It made 41,650 dollars a person. |
| internet-1995 | Internet and data firms will make 0.48% of the American economy in 2015 (range 0.33 to 0.70). | miss | the same | miss | 0.48% (range 0.34 to 0.69). | They made 0.98%. |
| landline-2000 | 97.6% of American homes will still have a landline phone in 2020 (range 87.9 to 99.6). | miss | 96.9% of American homes will still have a landline phone in 2020 (range 88.0 to 99.3). | miss | the new engine has them all | Only 35.2% had one. |
| homes-2006 | With home building down by four fifths, makers of building supplies will lose 37.7%, give or take 5 points. | inside | the same | inside | no law has a number for it | By December 2009 they had lost 34% against January 2006. |
| sun-2015 | The sun will give 1,140 billion kilowatt-hours of power in 2025 (range 520 to 2,500). | near | the same | near | 1,420 billion kilowatt-hours (range 660 to 3,070). | It gave 2,811 billion kilowatt-hours. |

## 3.6 From today

Homes speak with the new engine, all other groups with the first one. The five things that changed most, all by the repair of the far end (0.5 means: less than 1 in 100):
* Landline phone at home, 2050: 67.8 before, 0.5 now.
* Dial-up internet at home, 2045: 14.5 before, 0.5 now.
* Smart watch or band users, 2050: 71.9 before, 74.4 now.
* LinkedIn users, 2050: 76.3 before, 78.5 now.
* Pinterest users, 2050: 79.6 before, 81.4 now.

Two things are falling today, and our rule would let them rise again. For them the numbers after the lowest point are now left out, too hard to say:
* Cable or satellite TV subscription: no number from 2032 on. The first engine had said 83% for 2050.
* Twitter (X) users: no number from 2026 on. The first engine had said 63% for 2050.

The law works up to 10 years. There the largest change is 0.3 points for 2030 and 0.3 for 2035. The five largest:
* Reddit users, 2035: 52.8 before, 53.1 now.
* Snapchat users, 2030: 31.5 before, 31.2 now.
* Facebook users, 2030: 76.2 before, 75.9 now.
* YouTube users, 2035: 91.9 before, 91.7 now.
* TikTok users, 2035: 65.9 before, 66.1 now.
A thing without a known rival is no longer touched by the law.

## 3.7 No peeking

`test_no_peek.py` threw away the future at 16 starting years and made everything again: all forecasts of the app, all numbers of all laws in every form that was tried, all forecasts of the trial engines in their main form. 39.7 million numbers, all the same. Both leaks that were planted on purpose were found. In a second set of files the counts that were filled in later are gone, for industries and now for homes, too: all forecasts that do not start from such a count stay the same.
Not in it: the tests that feed nothing into the app (companies, phones and electricity of other countries, warning, sides, luck, two lines out, rivals that stand still). There, too, a rule of year T is learned only from cases that had ended by T, but nobody threw the future away to prove it.

## 3.8 What the critic found, and what the repair changed

I checked every finding with programs of my own before I touched anything. All thirteen were true.

| what was wrong | what I found when I counted again | what is done now | what changed |
|---|---|---|---|
| Sentences pointed the wrong way ("Down: many have it already" beside a rising line) | 143 of 547 | The first word is the way of the forecast; the usual pace is named; a rival only if it is at least a third of the strongest cause | none of 547 points the wrong way, `check.py` stops if one does; 3 sentences name a rival (77 before) |
| "Phones in 159 countries prove the rival" | a rival that stands still, or a made-up one, does as well | the claim is gone everywhere | the law has no witness from outside |
| Ranges of falling things far too narrow | 58, 52, 47 of 100 inside at 5, 7 and 10 years (58, 50, 45 in the first engine), 80 were promised | falling things take their ranges from past misses of falling things | 73, 72, 82 of 100; the landline of 2035: 0.1 to 32% instead of 1.9 to 10% |
| Found by myself on the way: far ranges of things that go on falling were too sure | the landline: at most 32% in 2035, but at most 0.8% in 2050, and no such forecast could be checked more than ten years ahead yet | from ten years on the upper edge stands still | the landline of 2050: 0.1 to 32% |
| "May be true" laws rest on two lines | nothing is left without them | said beside each number (3.2) | erode is no longer on the list of where to look first |
| The law moved things without a known rival | their misses grew by 0.3% (between 0.7% larger and 0.2% smaller) | it speaks only where a rival is known | all 60 things: +0.3% (+0.1 to +0.6) instead of +0.2% (-0.3 to +0.7) |
| Twitter 64% in 2050, by a line whose lowest point is today | 96 of 112 forecasts for falling things rise again | numbers after the lowest point are left out | 29 forecasts in the file, 222 numbers empty |
| "Big grows on big" | big stays, but its lead shrinks | "Big stays big" | only words |
| "Tested on all 60 lines" at the far end | only 24 things count there | said so | only words |
| Numbers below 0.5% | the scale of the rule ends at 0.5% | shown as 0.5 ("less than 1 in 100"), a lower edge as 0.1 | only the file, no score |
| Counts filled in later were used as if known | 43 starting years in 7 things, 25 of them scored | they teach only from the year of the next real count on, and are not scored | average misses at ten years are 1% larger, for the first engine as for the new one |
| The S-curve ran backwards with distance | in 38 of 76 years between 7 and 10 years ahead | the way still to go may stand still, but not shrink | the gain of the law stays at 0.7% |
| One row mixed ten years with the range of 1 to 10 years | yes | misses, gain and range are all of 1 to 10 years, ten years stand beside it | 3.94 and 3.91 points |
| Two pairs of rivals were forgotten | homes with only a mobile phone against the landline, HD television against older sets | not added: that would be choosing by the result. Said in the file | nothing |

# Part 4. What is still blind

* **A dip or the end?** The engine cannot tell. Of 112 forecasts since 1950 for things at home that were falling, 96 let them rise again by a point or more (110 in the first engine). That is what the past teaches: of 38 falling things whose next ten years are known, 20 stood higher ten years later (car, radio, washing machine, colour television). For video recorders, DVD players or dial-up lines it is nonsense. The file now says "hard to say" there instead of a number. That is honest, but it is no forecast.
* **Falling things have very wide ranges.** The landline of 2035 may stand anywhere from 0.1 to 32%. The ranges rest on few things (10 at ten years, 4 at twenty) and were mended after we had seen them fail.
* **The end of a thing has not been tested.** Of all numbers for falling things that the file shows, only 49 can be checked one year ahead, 9 at five years, 2 at seven, 1 at ten and none beyond. The rest come after a lowest point and are left out. So "less than 1 in 100 homes with a landline in 2050" is our rule followed to its end, and not something that we have seen it get right.
* **The repair of the far end** was made after scores were seen. It failed one hard question that I had set myself before its run (does somebody who picks by ended forecasts gain with his whole range? +1.0% (-0.7 to +2.8)), and without its best three things its gain is no longer proven. It is in the engine because the brief asks to end the nonsense, not because it is proven.
* **Two pairs of rivals are missing** in the list of jobs: homes with only a mobile phone against the landline, and HD television against older sets. Whoever makes the next round should add them before looking at any score.
* **Having is not using.** Our counts say who has a thing. A rival takes the use first and the thing much later.
* **Few swaps, few times.** Far ahead there are only two or three separate stretches of time. The ranges are honest about it; a true law can hide in them. More data on energy (replace, learn) and on phones and grids of other countries would be the first place to look. The gain of erode is two countries. What holds without them is the surprise that the very fast fall back less than our rule thinks; that is worth a look with better data.
* **Counts that were filled in later.** We find them only where they lie on a dead straight line of four steps or more. A smoother hand would escape us.
* **Below 1 in 200** the scale of homes sees nothing, neither the beginning of a thing nor its last days.
* **What could not be tested:** quadraphonic sound, videodisc, Concorde, nuclear ships, typewriters, letters and telegrams have no yearly counts here. Prestel, Minitel and 3D television have no counted rival. Failed newcomers are fewer in the list than they were in life.
* **Some rivals are leftovers.** "Black and white television" is all television less colour, "plain mobile phones" is all less smart ones. Rounding in the counts can make such a rest jump.
* **Who is whose rival** was written down by somebody who knows how it ended.
* **Age is counted from the first year in the list.** Pay phones, game consoles, digital recorders and pay TV look newer to the rule than they are. That was so in the first engine already.
* **Prices in a shock.** No law here turns a price into a fall of output. So 1973 and 1979 stay misses.
* **States that live on debt.** There is no table of debts of the past here, so "spend more than comes in" was not asked for states.
* **How easy it is to enter a trade** is not known for the past.
* **The years in which countries joined or left the oil sellers' club** are from general knowledge, no page was opened for them. The number built on them has no weight in the engine.
* **Half the last pace** still has a smaller middle miss than this engine at ten and at twenty years in homes, energy, states and lands, and at ten years in technologies. Whoever wants the best single number that far ahead should look at that line too; the app has it under `half`.
