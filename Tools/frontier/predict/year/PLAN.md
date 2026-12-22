# Two questions about the near year and the three tiers

Written by track 1 on 22 December 2026, before any of these scores was computed. The theory behind it: rules R1 and R4 of `Docs/theory/THEORY-2.md`, the lead of experiment 2b ("a measured pace mixes a lasting part with luck"), and the research of 22 December 2026
(`Docs/theory/sources-3.md`), which found that hardly any "law" of change over time has ever been tested by forecasts made beforehand.

**What I knew when I wrote it.** All scores of the older rounds (5 to 25 years ahead, other lines). The names, units, first and last dates and newest values of the lines in `data/`. No forecast one year ahead, no correlation between lines of `data/`, nothing of question B.
From the literature: that prices of goods and shares follow a random walk closely; that output drives energy use more clearly than the reverse (Bruns, Gross and Stern 2014); that unusual growth of countries fades (Pritchett and Summers 2013).

## A. One year ahead: is a pace that is part luck the better guess?

**Lines.** Every line of `data/matter.json`, `life.json`, `us.json`, `world.json` with at least 16 full years. Shorter ones get a forecast for 2027 but are not scored. The group of each line is written in `groups.json`, fixed together with this plan.

**Where one stands.** At the end of December of a year T, with exactly as much of each line as is known today, moved back by whole years: a line whose newest point today is November 2026 is known to November T, one whose newest is 2025 is known to T − 1. (The numbers are today's, revised ones. What was
known at the time was rougher: this makes all methods look a little better than they would have been, ours and the rivals alike.)

**What is forecast.** The value of the year T + 1: mean, sum or last value of its months, as the line says. In logarithm for amounts, log odds for shares, as it is for rates and plain lines.

**Level now, L.** The newest three months (prices, rates and shares of firms: the newest month; quarterly and yearly lines: the newest quarter or year), freed of the season: from it is taken how much the same months lay above or below the twelve months round them, on average over the five years before.
For sums per month the year's value is twelve times the level (or four).

**Paces a year.** p1: the last twelve known months against the twelve before. p5: the same over five years. pU: over all years known, at most 30. d: years from the middle of the months in L to the middle of the year T + 1 (to its end if the line counts the last value).

**Rivals.** *Nothing changes*: L. *Last pace*: L + p1·d. *Half pace*: L + p1·d/2. *Usual pace*: L + pU·d. *The picked one*: whichever of these four has missed least so far in the line's group, in forecasts that had ended.

**Ours, "part luck".** L + (a·p1 + b·p5 + c·pU)·d + e·(M − L), M being the mean of the last ten years, e only for rates and plain lines. a, b, c, e are learned from forecasts that had ended by T, all lines divided by their own usual change so that they can be put together: first for all lines, then for each group,
pulled toward the numbers for all as strongly as 60 cases would, and those pulled toward a = b = c = 1/3, e = 0 as strongly as 60 cases. In learning, a change larger than eight usual ones counts as eight (the oil price of 1974 would else speak for everybody). Nothing is learned from the future; ridge regression, no other knob.

**With causes.** The same, plus the arrows listed in `causes.json`, each fixed now with its sign and its reason (for instance: the gap between long and short interest → output; oil → consumer prices; permits and rates → homes). Each has one number, learned on what "part luck" had left over in the past, never of the wrong sign,
pulled toward nought as strongly as 20 cases. It takes the place of "part luck" for the lines it speaks about only if it beats it there with the whole 90% range above nought.

**Ranges.** From the misses "part luck" itself had made by then, divided by the line's usual change, in its group (all lines, until the group has 60): the 10th, 25th, 75th and 90th of a hundred.

**Miss.** The distance between forecast and what came, divided by the line's own mean change from year to year over its whole history (for all methods the same number). First the mean within a line, then over the lines, each counting once. Target years 1980 to 2025 (2026 where the year is complete).
Doubt: years are drawn again 2,000 times in blocks of three (lines move together, so years, not lines, are the independent cases).

**What counts as an answer.** *Part luck is better* if its mean miss is smaller than that of each of the five rivals and the 90% range of the difference to the picked one lies above nought. *Not proven* if smaller than all five, but the range reaches nought. *No* otherwise. The same for each tier, for information.
*The ranges are honest* if between 75 and 85 of 100 values fall into the range that should hold 80.

**Beside the professionals.** For the lines the Survey of Professional Forecasters asks about (output, unemployment, consumer prices, both interest rates, homes, industry, profits), its November survey for the next year against ours, same years, same miss. My expectation: they win, for they know more than the line's own past.
For information: the mean of theirs and ours; the IMF's autumn forecasts for about 150 countries against "usual pace" and against a mix.

**2027.** Whatever comes out, the forecasts for 2027 are made by the winner of A for each group (the picked method if part luck fails there), written down with their ranges for every line and published with the date.

## B. Which way do the arrows point between matter, life and mind?

**The claim.** *A lower tier carries, an upper tier steers.* What a country is made of below (energy, warmth; births, length of life, the share of working age, harvests) sets slowly what can grow above it; what happens above (output, investment, schooling, trade) moves the lower tiers quickly. If so, a lower line helps to forecast an
upper one more than the reverse when one looks ten years ahead, and the reverse holds one year ahead.

**Data.** `data/panel.json`: about 160 countries, 1960 to 2025, 18 lines (the number of people is left out as a target and as a source, school years 15 to 64 too: they are inside others). Amounts in logarithm, shares in log odds.

**Forecast.** For a target y and a source x of another line, h = 1, 5, 10 years ahead: y(t+h) − y(t) from y(t), y(t) − y(t−5) and the mean change of y over all countries in the five years before t; and the same with x(t) and x(t) − x(t−5) added. Straight-line regression with a little ridge (1 on standardised numbers).
Learned only on other countries (five folds, drawn once) and only from cases that had ended by the first year of the stretch forecast; forecast in stretches of five years from 1985. A pair counts if at least 40 countries and 300 forecasts are there.

**Gain** of an arrow x → y: by how much of 100 the squared miss falls when x is added, minus the same when x is empty; each country counts once. *Empty*: every country is handed the line of another country drawn by lot (all sources by the same lot, gaps filled so that exactly the same cases are forecast), 200 lots, their mean.
The gain of a direction is the mean over its arrows. *Up*: matter → life, life → mind, matter → mind. *Down*: the three reversed. Doubt: countries are drawn again 1,000 times, and on each draw is laid the scatter of one of the 200 empty lots.
(This stands here because of a trial on scrambled numbers, before any real one was looked at. The first version, without empty lines, said "up" where there was nothing, for every further number costs a forecast something and costs more where data are short. The version above was tried on 20 empty worlds: mean of H1 0.05, of H2 -0.01, of H3 0.04; 7 of 60 answers were
"yes" or "no" where 6 would be expected. On made-up countries where matter truly drives life and life mind, it finds it.)

**What counts as an answer.** H1: at ten years up gains more than down. H2: at one year down gains more than up. H3: the lead of up over down is greater at ten years than at one. Each is *yes* if the 90% range lies wholly on its side, *no* if wholly on the other, else *not proven*. The claim stands only if H1 and H3 are yes.
What I expect: H1 a coin's throw, H2 rather yes, H3 rather yes.

**For information.** The same with output per person and its pace known to every forecast (much of what goes together does so because rich countries differ from poor ones in everything). The ten strongest arrows. What helps output most at ten years: energy, people, schooling, the net, patents?

## What must hold as well

* No peeking: for three years T in A everything is made again from files cut at T, and must be the same to the last digit; a planted leak must be found.
* The report names the misses first, and says in its first lines what was not shown.
* Nothing in this file is changed after the first score. What is learned later goes into the report.
