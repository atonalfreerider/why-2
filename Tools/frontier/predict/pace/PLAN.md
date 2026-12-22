# Fourth question: how long does a pace last?

Written by track 1 on 22 December 2026, before any of these scores was computed. The theory behind it: `Docs/theory/THEORY-2.md`, rule R4, "every lead fades".

**What I knew when I wrote it.** The scores of rounds one to three (PREDICTION.md, METHOD.md, LAWS.md, COMBINE.md). So I know that ten years ahead half the last pace was the best simple guess in 5 of 13 groups, the whole pace in 4, the usual pace in 2, standing still
in 1 and that people go on at almost their whole pace. I had not seen any fading time, for any group or any year.

## The rule

For a line that stands at x in year T, in the unit in which its group is reckoned (logarithm; for homes the log of "have it" against "have it not"), with p its last pace, exactly the one the rule "the last pace goes on" uses:

> x(T + h) = x(T) + p · τ · (1 − e^(−h/τ))

τ is the **fading time** of the kind of thing. Half of a pace is gone after 0.69 τ years. τ without end is "the last pace goes on", τ = 0 is "nothing changes".

**How τ is learned.** For each group and each year T, from forecasts that had ended by T and from nothing else. τ is taken from the list 0, 0.5, 1, 1.5, 2, 3, 4, 5, 7, 10, 14, 20, 30, 50, 100, without end. For each τ and each distance at which at least 10
independent cases have ended (number of pairs divided by the distance), the average miss is divided by the average miss of "nothing changes" on the same pairs; the τ with the smallest mean of these numbers over the distances wins; if two are equal, the shorter. The miss is the one that is
scored (points for homes, logarithm for the rest). All pairs of the past count, also those from before 1950.
Before any distance has 10 cases, τ = 10 years. Reason: the pace is measured over ten years, and without any knowledge a thing may be expected to last about as long as it has been seen.
Lands use the τ of the states, as the engine does (output, people and whole output each their own). The richest 1% and the billionaires are two groups.

## The rivals

The engine; nothing changes; the last pace; half the last pace. And one more, the fair simple one: **the picked one**, whoever of the last three had missed least in ended forecasts by year T (same measure as above; before there are enough cases: half the last pace). "The best simple guess" of the
older reports was picked after the test and is stronger than anybody could have been.

## What counts as an answer

The same 13 groups, forecasts, misses and ranges as in round three (`counted_trials`, `gain_over`, stretches of 15 years for 1 to 10 years ahead, 20 for all).

**A. Is it a law?** It holds in a group if from 1 to 25 years ahead the average miss of the fading pace is smaller than that of nothing changes, of the last pace *and* of half the last pace. It is a law if it holds in at least 9 of 13 groups.
It is a *proven* law if, besides, in at least 5 of these groups the whole 90% range of the gain over the picked one, 1 to 10 years ahead, lies above nought.

**B. Does it take the engine's place in a group?** Only if all five questions of `COMBINE-PLAN.md` have the answer yes, word for word, with the fading pace in place of the average. If it passes in at least two thirds of the groups, it speaks everywhere, unless worse by more than 2% somewhere.

**C. Is τ a property of the kind?** Learn τ twice for each group: from pairs that ended by 1989, and from pairs that began in 1990 or later. They agree if the larger is at most twice the smaller (0 agrees only with 0; "without end" and 100 count as 100). It is a property of the kind if they agree in at least 9 of 13 groups. A group with too few cases on one side
counts as not agreeing, and is named.

## For information only

a) The pace fades toward the usual pace of the group instead of toward nothing. b) One τ for all groups. c) No formula: for each distance the share of the pace that was left, learned freely; how far is that from the curve? d) The table of τ by year of forecast.

## What must hold as well

* No peeking: for three years T in each group everything is made again from files that end in T, and must be the same to the last digit; a planted leak must be found.
* The new forecasts from today for the lines the app shows are written down beside the engine's, whatever comes out.
* The report names the misses first.
