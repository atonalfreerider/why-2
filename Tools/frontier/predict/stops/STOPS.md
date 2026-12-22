# What travels along a need? (experiment 3 of track 1)

22 December 2026. The plan is `PLAN.md`; it was fixed, fingerprinted and pushed (commit `6d825a4`) before the first score. Code: `stops.py`. Numbers: `stops.json`. The tables are filled in by `write_report.py`.

## The answer: neither thrift nor a price mends the rule, and the rule itself does not earn its place by the size of the falls

**With plain values in place of our guesses the rule of the Tree is behind the money rule, 6.3 points against 5.2. So the rule lives on our guesses.** (The plan ordered this into the first lines. The first text had it only in the table; a reader who tried to refute this page found that.)

1. **Thrift: no.** For every stop but the magnets of 2025 the number learned from the others is the largest we allowed (all of a missing need is made up for in time, half of it within three months). The magnets drive it: judged without themselves it is 0.15. With it the falls of Japan's cars in 2011 and of Huawei in 2020 come out far too small. The middle miss grows from 4.7 to 5.2 points. (With plain values it shrinks, from 6.3 to 5.5, while the mean grows. The range of the change holds nought, −2.9 to +0.4 in the mean. So: not shown, rather than shown to be wrong.)
2. **A price for all: no.** In 21 of 21 cases the number learned from the others is nought. 1973 and 1979 stay as they were: the rule says no fall, factories fell by 12 and 5%. No single number fits even 1973 and 1979, and the oil of 2026 and the gas of 2022 speak against one as well: far more was missing than in 1973, and factories hardly fell. Without 2026 the number learned is still nought in 19 of 20 cases.
   Somebody who had known the real price beforehand would have missed by as much; he would have told harm right once more. So "the price carried it" is not enough either.
3. **The rule of the Tree against the money rule: a tie, so no.** The plan asked for a smaller middle miss than "lost × share of the cost". Both have 4.7 points. In the mean the money rule is ahead by 1.3 points, which proves nothing (range −3.6 to +8.1).
   The tie itself is thin: the middle stop of both is phone gear in 2001, a stop of a seller, where the two rules are the same sum. On the 14 stops where they can differ the Tree has the smaller middle miss (2.8 against 3.4), the money rule the smaller mean (9.2 against 11.2), and the magnets alone make that mean. "Nothing happens" has 2.7 there: most of these stops did little.

The theory gave thrift 45 and the price 30 chances in 100. Both misses go into the table of THEORY-2.md.

**What the rule may do better: tell whether.** It told harm from no harm in 18 of 21 stops, and in 17 when all guessed inputs are replaced by plain values. Whoever always says "harm" is right in 13, the money rule in 15. But it was not a claim of the plan, three stops more are no proof, and it hangs on where harm begins: with a line at 2 points it is 18 against 15, at 3 points 18 against 17, at 4 or 5 points 17 against 19, the money rule ahead. Seven of the 18 are stops of a seller, which both rules get right.

## The scores

21 stops, points of output. "Plain values": 32 of the 34 guessed inputs replaced by the middle of the known ones (the guessed loss of Huawei in 2020 and of the game cards in 2022 stays, as in round one).

<!-- marks -->
| rule | middle miss | mean miss | harm told right, of 21 | order | *plain values:* middle | mean | harm |
|---|---|---|---|---|---|---|---|
| the rule of the Tree (b) | 4.7 | 15.0 | 18 | 0.66 | 6.3 | 17.0 | 17 |
| the money rule (a) | 4.7 | 13.6 | 15 | 0.63 | 5.2 | 15.6 | 15 |
| with thrift (c) | 5.2 | 16.0 | 16 | 0.67 | 5.5 | 17.4 | 14 |
| with a price (d) | 4.7 | 15.0 | 18 | 0.66 | 6.3 | 17.0 | 17 |
| the small chain engine of round one | 5.2 | 14.5 | 18 | 0.72 | 11.3 | 19.7 | 12 |
| lost × need | 8.2 | 17.4 | 14 | 0.57 | 11.4 | 21.6 | 14 |
| nothing happens | 8.5 | 18.6 | 8 |  | 8.5 | 18.6 | 8 |
| *the price that really came, known beforehand* | 4.7 | 15.0 | 19 | 0.71 | 6.3 | 17.0 | 18 |
<!-- end -->

If a rise counts as "no fall", as round one had it, the answers stay, but the tie becomes a loss: the Tree 4.0, the money rule 3.4, with thrift 4.7, nothing 5.2. With plain values the Tree is then no better than "nothing happens" (5.2 and 5.2). (The plan did not say how to count a rise. By its words a rise is a miss.)

## Stop by stop

Falls in percent. The star: its input was worked out from its result; it is shown and not counted.

<!-- rows -->
| stop | came | the Tree says | money rule | with thrift | with a price | the Tree with plain values | guessed inputs |
|---|---|---|---|---|---|---|---|
| oil-1973 | -11.9 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | others |
| oil-1979 | -5.2 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | none |
| kobe-1995 | -2.6 | -2.6 | -0.8 | -1.5 | -2.6 | -2.5 | stock, need |
| taiwan-1999 | 21.0 | 0.0 | -1.0 | 0.0 | 0.0 | 0.0 | stock, others |
| telecom-2001 | -40.7 | -36.0 | -36.0 | -36.0 | -36.0 | -46.2 | stock, others, need |
| airtravel-2001 | -21.7 | -33.0 | -33.0 | -33.0 | -33.0 | -33.0 | none |
| housing-2008 | -34.0 | -40.0 | -40.0 | -40.0 | -40.0 | -61.6 | others, need |
| rareearths-2010 | 2.7 | -0.2 | -1.8 | 0.0 | -0.2 | -3.6 | stock, need |
| japan-2011 | -58.7 | -29.8 | -11.7 | -21.2 | -29.8 | -6.9 | stock |
| thaifloods-2011 | -1.4 | 0.0 | -2.1 | 0.0 | 0.0 | 0.0 | others |
| oilrigs-2015 | -57.6 | -54.6 | -54.6 | -54.6 | -54.6 | -52.5 | stock, others, need |
| pandemic-2020 | -30.6 | -96.0 | -96.0 | -96.0 | -96.0 | -96.0 | none |
| huawei-2020 | -28.6 | -32.6 | -5.9 | -5.1 | -32.6 | -6.4 | lost, others |
| carchips-2021* | -28.6 | -7.5 | -0.1 | -0.2 | -7.5 | 0.0 | stock, others |
| suez-2021 | 2.2 | 0.0 | -0.5 | 0.0 | 0.0 | 0.0 | stock, others, need |
| grain-2022 | 1.0 | 0.0 | -0.5 | 0.0 | 0.0 | 0.0 | others |
| gas-2022 | -3.2 | -5.8 | -0.2 | -1.6 | -5.8 | -5.8 | none |
| graphicscards-2022 | -56.6 | -11.0 | -11.0 | -11.0 | -11.0 | -11.0 | lost, others |
| redsea-2024 | 0.9 | 0.0 | -0.4 | 0.0 | 0.0 | 0.0 | stock, need |
| fluids-2024 | -8.5 | -30.0 | -30.0 | -30.0 | -30.0 | -46.2 | stock, others, need |
| magnets-2025 | 0.4 | -73.7 | -3.4 | -67.1 | -73.7 | -30.9 | stock, others |
| hormuz-2026 | 0.6 | 0.0 | -0.1 | 0.0 | 0.0 | 0.0 | none |
<!-- end -->

## What is left of rule R2

In 7 of 22 stops more fell than need × missing on paper. Not all seven count. The car chips do not (their input was worked out from their result); phone gear and oil rigs are over by 5 and 3 points on a need that we guessed. That leaves 1973 and 1979, which had other causes too, Japan in 2011 (59 against 42), and the game cards of 2022 (57 against 11, or against 25 if the need is
taken for game cards alone). Thrift cannot help there (it makes falls smaller), and the price did not. Three possible reasons, none tested here; round one had thought of most of them already (`METHOD.md`):

* **Orders fall more than sales** (phone gear 2001, oil rigs 2014, game cards 2022). A buyer who has too much stops ordering altogether until its shelves are empty. The seller feels the change in the shelves on top of the change in use. That would be a rule with stores *on the buyer's side*, and it can be tested: it says that the seller's fall is larger, the fuller the shelves were.
* **One missing part stops the whole** (Japan 2011, car chips 2021). 42% of the parts were gone, but a car needs all its parts, so more than 42% of the cars could not be built. The Tree draws one arrow for "car parts" where there are thousands.
* **Dear money** (1973, 1979). In both cases interest rates rose steeply and other things went wrong at the same time. Whether that belongs to the stop at all cannot be told from two events.

The order for research that follows from this: `Docs/handoff/orders/`.

## What this means for the screen

* The stop may go on showing **who** falls and **when**. Its number for **how much** is not shown to be better than the share of the cost, and the screen must not make it look better: "≈", or words (a little, about half, nearly all) instead of a percentage.
* No second wave for the price. We have no rule for it.

## Still blind

* 21 famous events. Cuts that nobody noticed are missing, so cuts look worse here than they are.
* One link at a time. That a stop goes on through the whole Tree from thing to thing has not been tested by anything in here.
* For the seven stops of a seller the Tree and the money rule are the same sum, so they can only differ on the other 14.
* The money rule takes America's table of 2024 for Japan in 1995 and the world in 1973.
* I knew the events when I wrote the plan.
* **The way round is easier here than in the Tree.** The plan let everything missing come from others in time. In the Tree oil, gas, rare earths and memory are goods, and there only 23, 32, 85 and 46 of 100 can. With these limits nothing turns while our own inputs stand; with plain values the middle miss of the Tree becomes 10.3, worse than "nothing happens" (8.5). (Worked out by the reader named below.)
* What came was measured up to 46 months after the start (house building), though the plan speaks of 24 months.
* The plan promised scores for supply and demand apart. `stops.json` has buyers and sellers apart instead, which is nearly the same split (the hospital fluids of 2024 are a cut in supply, but a row of a seller). Thrift and price together: middle 5.2, mean 16.2, harm 15.

## What the second look changed

A reader rebuilt everything from the plan alone and got every number to the third digit; the copy of the Tree's rule agrees with the app's on 3,000 further stops that are partial and end. The three answers stand. Mended above: what the plan ordered into the first lines, the thinness of the tie, the line at which harm begins, the seven stops, and why the price fails.
