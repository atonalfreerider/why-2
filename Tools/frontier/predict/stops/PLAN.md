# Third experiment: what travels along a need?

Written by track 1 on 22 December 2026, before any of these scores was computed. The theory behind it: `Docs/theory/THEORY-2.md`, rule R2.

**What I knew when I wrote it.** All 22 stops of `../data/shocks.json` with what happened, and what the small chain engine of round one said of each (middle miss 4.6 points; 9.9 with plain values for the guesses; "nothing happens" 6.8). So the events are no secret to me, and I say so. I had not run the rule of the Tree on them, nor
seen any number for thrift or for the price. From the inputs alone I can see one thing by a sum in the head: a price channel that is one number times spending times gap cannot be large for 1973 (7.5% of the oil missing, a small share of spending) and small for 2026 (20% missing, about the same share). So I expect claim 2 to fail.

## The rivals

Every rival says one number for each stop: the largest fall within 24 months (or within the stop, if it is shorter), in 100ths.

* **nothing**: no fall.
* **all of it**: lost × need. No store, no way round.
* **(a) the money rule**: lost × the share of the cost that the missing thing makes up. The share is the flow between two trades divided by the output of the buying trade, from the table of 2024 (`circuit.json`, `io`): oil-1973, oil-1979, hormuz-2026, gas-2022: oil and gas to manufacturing; kobe-1995: transport to manufacturing;
  suez-2021, redsea-2024: transport to trade; taiwan-1999, thaifloods-2011, huawei-2020: hardware to hardware; rareearths-2010, magnets-2025: mining and metals to manufacturing; japan-2011: manufacturing to manufacturing; carchips-2021: hardware to manufacturing; grain-2022: agriculture to manufacturing.
  Where the main effect is that of a seller, the money that is missing is lost × need. The table is of today and of America; for old and foreign stops that is a makeshift.
* **(old) the small chain engine** of round one, as scored (`shock_fall`).
* **(b) the rule of the Tree**, as `ChainShock.cs` and `build_chain.py` (class `Shock`) have it, for one link: lack = need × gap × clip((used / store − 1) / 0.5, 0, 1) × (1 − way round), steps of 12 in the first month and 2 in each later one, a fall of at most 4 and a rise of at most 0.1 a month, a gap below 3% is not felt.
  The gap is `lost` while the stop lasts, then 0. The way round is 1 − 2^(−t / half), half worked out from `others` as in round one; its ceiling is 1, because who stopped is a firm or a place in every row. Where the main effect is that of a seller, the Tree takes lost × need at once, without a store; so do we.
  Before it is used it must agree with class `Shock` on a full stop, to the last digits.
* **(c) = (b) with thrift**: lack × (1 − G × (1 − 2^(−t / 3))), t in months since the gap began. One number G from 0, 0.05 … 1. Only for a buyer that lacks something, not for a seller.
* **(d) = (b) with a price**: added to the lack: A × e × gap × (1 − way round), whether the store lasts or not. e is the share of all spending that goes to the good, A one number from 0, 5 … 200. Only for the seven stops whose main effect is a whole economy's industry or trade (the list `WHOLE` that round one made): there everybody buys the thing.
  e, my estimates from rough sums (amount × price before / size of the economy), written down now and not changed later: oil-1973 1.7% (17.3 million barrels a day at $3.9, economy $1,425bn), oil-1979 4.2% (18.8 at $14.5, $2,350bn), hormuz-2026 2.2% (104 at $68, $117,000bn), gas-2022 1.3% (4,000 TWh at €47, €14,500bn),
  kobe-1995 0.5%, suez-2021 and redsea-2024 0.7% (carrying goods by sea).

G and A are learned **without the event they are judged on**: the value with the smallest mean miss on the other events (without `carchips-2021`); if two are equal, the smaller.

## How it is scored

On 21 events: `carchips-2021` is left out, because its input was worked out from its result; it is shown. A miss is the distance between said and happened, in points. Middle miss; mean miss; harm or no harm (a fall of 2 points or more), how many of 21 right; order (rank correlation, Spearman).
Everything twice: **inputs as given**, and **plain values** (the 34 guessed inputs replaced by the middle of the known ones, as in round one). For differences between two rules a 90% range from drawing the 21 events again 4,000 times, with a fixed seed.

## The claims, and what counts as an answer

1. **Thrift** stands if (c) has a smaller middle miss than (b), with the inputs as given. It **goes into the Tree** only if, with both sets of inputs, middle and mean miss are smaller, harm is told no worse, and the 90% range of the gain in mean miss with the inputs as given lies above nought.
2. **Price** stands if (d) at least halves the miss of (b) for oil-1973 *and* for oil-1979, and makes no other miss larger by more than 1 point. It goes into the Tree on the same terms as thrift.
3. **The rule of the Tree** keeps its place as it is if its middle miss is smaller than that of "nothing" and of the money rule, with the inputs as given. If it is not smaller with plain values, the report says so in the first lines: then the rule lives on our guesses.

For information only: thrift and price together; (d) with the price that really came (e × (price / before − 1), only where one is known): this knows the ending, so it is no forecast, but it tells whether a price *would* carry the fall; scores for supply and for demand apart; the falls larger than lost × need, named.

The report names the misses first. With 21 famous events, chosen because they were noticed, little can be proven; "not proven" is a likely outcome and will be written so.
