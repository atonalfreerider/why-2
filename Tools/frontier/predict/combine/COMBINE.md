# Third round: is the average of simple rules a better forecaster than any one of them?

Part 1 is the plan, word for word as the main session wrote it before any score (its fingerprint is in `../COMBINE-PLAN.sha256`; `check.py` compares it). Part 2 is the log, in the order of the clock. Part 3 is the result in plain words. Part 4 is what is still blind.

# Part 1. The plan

# Third question: is the average of simple rules a better forecaster than any one of them?

Written by the main session on 22 December 2026, 01:30 (Pacific time), before any of these scores was computed. What was known when it was written: the scores of the first engine and of its simple rivals alone (METHOD.md, PREDICTION.md); one single number about an average ("a plain average of three rules would have missed 6.5% less for states' output per person"); the log of the second round (LAWS.md) up to 01:29, with the line that in homes "half the last pace" beats the engine by 3 to 4% from 15 years ahead on.

Why ask: in contests of forecasters a plain average of a few simple methods has beaten most single ones for fifty years (Bates and Granger 1969, Makridakis's contests 1982 to 2020). It needs no picking, so there is nothing in it that could peek.

## The rule, fixed now
For every line, every year T and every distance h that the engine forecasts:
**average = one quarter each of** (1) the engine (first engine plus the laws that passed), (2) nothing changes, (3) the last pace goes on, (4) half the last pace, taken in the unit in which the group is reckoned (logarithm for amounts, the engine's own scale for homes and shares). The three simple rules are exactly the ones of the first round, not retuned. No weights, no exceptions, the same for all groups. Where one of the four is missing, the rest are averaged.
The bands come from the past misses of the average itself, by the same rule as the engine's.
Not touched: recessions, the ten largest, moves between states, stops (these are odds or falls, not lines).

## Variants, only for information
a) without "nothing changes"; b) the middle one (median) of the four; c) engine and last pace only; d) weights learned from ended forecasts.

## When it takes the engine's place in a group
All of these, for the main form only:
1. 1 to 10 years ahead the average miss is smaller than the engine's, with the whole 90% range above nought (stretches of 15 years, at least three).
2. 1 to 25 years ahead it is smaller.
3. It stays smaller when any one line is left out.
4. Somebody who in every year had picked the better of the two by forecasts already ended would have gained too.
5. The far half by itself (15 to 25 years): not worse.
If one fails, the engine stays in that group, and the table says so. If they pass in at least two thirds of the groups, the average is used for ALL groups of lines (one rule is easier to trust than a patchwork), unless it is worse by more than 2% in one of them, which then keeps the engine.

## What must hold as well
* No peeking: the same test with cut files, and one planted leak.
* The ten examples are worked out again and stand beside the old ones, whatever comes out.
* The causes in the app must add up to what is shown: the engine's own causes count one quarter, "its own pace" gets what the three simple rules say.
* The landline question: does the forecast from today still come back after 2035? Say what it does.

# Part 2. The log

* **02:04** Read the brief, the plan (its fingerprint fits `COMBINE-PLAN.sha256`), METHOD.md, PREDICTION.md, LAWS.md and the code. So I know the scores of the first two rounds. The ones that say something about averages: a plain average of *three* (engine, nothing changes, last pace) had an average miss 6.5% smaller than the engine for states' output per person, 9.4% smaller for energy, 6.4% for wealth, 5.3% for homes, about the same for industries, 4.8% larger for technologies and **87.5% larger for people** (METHOD.md, part F, variant 8).
* **02:07** Copied the newest state of `laws/` to `from_laws/`: 17 files and the results of its trials. Times and sha256 of every file: `work/copied.when`, `work/copied.sha256`. A critic of the second round was at work in `laws/_break/` at that time; `laws/` itself did not change while I copied.
* **02:07** Written before any score of the average was computed: **how I read the words of the plan where they leave room.** Wherever two readings were possible I took the harder one.
  1. *The engine* is the newest state of `laws/`, as the brief orders: first engine, the rival in homes, and the repair that lets homes go step by step from 15 years on (the plan was written at 01:30, the repair went in at 01:45). For information I also run the average with the engine without the repair.
  2. *The average* exists where the engine speaks. Of the four, those that are known count the same. It is not stretched afterwards: the plan has no such step. So shares of industries need not add up to exactly 100%; I will say how far off they are.
  3. *Groups* that have a vote are the 13 of the table in PREDICTION.md: states' people, output per person and whole output; the same three for lands; industries by share and by size; technologies (25); homes; energy; the richest 1%; billionaires. Two thirds of 13 means at least 9. The other counts of the same lines (87 technologies, 22 and 29 states, 19 industries) are shown without a vote.
  4. *Average miss*: as in both rounds before (logarithm of said against true; points for homes), on the same forecasts for everybody: from 1950 on, every rival known, number counted and not drawn afterwards. Each distance counts the same: 1, 2, 3, 5, 7, 10 for "1 to 10", all nine for "1 to 25", 15, 20, 25 for the far half.
  5. *Question 1*: `gain_over` of `trials.py`, stretches of 15 years. Fewer than three: it cannot be told, and that counts as no.
  6. *Question 3*: without any one line the gain must stay above nought for 1 to 10 years and for 1 to 25 years.
  7. *Question 4*: for every distance somebody takes whoever has missed less in all forecasts of the group that had ended (`by_ended` of `trials.py`; the engine as long as too few have ended). He must gain for 1 to 10 years and for 1 to 25 years. The plan asks for no range here; I show it.
  8. *Question 5*: gain at 15 to 25 years not below nought.
  9. *Worse by more than 2%*: average miss more than 2% larger than the engine's, for 1 to 10 or for 1 to 25 years.
  10. *Ranges*: the engine's function `bands`, unchanged, fed with the misses of the average; the same pools (states and lands together, technologies we show apart from the others, the richest apart from billionaires).
  11. *Not touched* are also falls of shares and the ten-year return of shares: they stand among the events, and there "nothing changes" means something else (the average of all years so far), so the four of the plan do not exist.
  12. *Variant d, learned weights*: every year and distance, each of the four counts 1 / (average of its squared misses in all ended forecasts of the group), as Bates and Granger proposed; equal until ten independent cases have ended.
  13. What I expect: the average loses by far for people, gains for output per person, wealth and energy. For energy and billionaires there may be too few years to tell.
* **02:09** `average.py` written (sha256 before its first run: `work/average-before-scores.sha256`, copy beside it). Tested on made-up numbers and on energy, homes and industries without looking at a score (`work/test_average.py`): the parts of every forecast add up to its change (largest gap 0.000000000000002), and nowhere is one of the four missing, so the clause about that never comes into play.
* **02:09** **First scores of the average, main form, all groups** (`work/average-first-run.log`). Gain = by how many % the average miss is smaller than the engine's, with the 90% range from stretches of 15 years for 1 to 10 years and of 20 years for the others.

| group | 1 to 10 years | 1 to 25 | 15 to 25 | worst without one line (1 to 10; 1 to 25) | who picks by ended forecasts (1 to 10; 1 to 25) | five questions |
|---|---|---|---|---|---|---|
| states, people | -148.8 (-232.4 to -65.2) | -105.8 | -19.9 | -154.8; -110.2 | 0.0; 0.0 | no: 1, 2, 3, 4, 5 |
| states, output per person | +3.4 (-7.4 to +14.3) | +5.2 (-0.5 to +10.8) | +8.6 (-5.2 to +22.4) | +2.9; +4.6 | +2.2; +2.9 | no: 1 |
| states, whole output | -5.5 (-28.4 to +17.4) | -4.6 | -2.7 | -6.3; -5.7 | -3.5; -3.0 | no: 1, 2, 3, 4, 5 |
| lands, people | -243.4 (-369.4 to -117.4) | -174.7 | -37.2 | -261.0; -188.3 | 0.0; 0.0 | no: 1, 2, 3, 4, 5 |
| lands, output per person | +4.1 (-7.8 to +16.0) | +5.8 (+4.8 to +6.8) | +9.3 (no range) | +3.1; +4.3 | +2.9; +3.8 | no: 1 |
| lands, whole output | -9.3 (-28.4 to +9.8) | -9.2 | -9.1 | -11.1; -11.6 | -0.3; -0.2 | no: 1, 2, 3, 4, 5 |
| industries, share | -0.7 (-2.6 to +1.2) | -0.7 | -0.6 | -1.7; -1.4 | -0.7; -0.8 | no: 1, 2, 3, 4, 5 |
| industries, size | -6.6 (-14.1 to +0.8) | -4.9 | -1.4 | -8.2; -6.9 | -1.0; -0.7 | no: 1, 2, 3, 4, 5 |
| technologies (25) | -2.2 (-6.9 to +2.6) | -5.7 | -12.8 | -2.7; -6.9 | -1.9; -1.8 | no: 1, 2, 3, 4, 5 |
| homes | +0.3 (-6.8 to +7.4) | +3.1 (-7.4 to +13.5) | +8.6 (+6.5 to +10.7) | -1.7; +1.4 | +1.0; +0.8 | no: 1, 3 |
| energy | +1.5 (-13.2 to +16.2) | +8.3 (no range) | +21.8 (no range) | -2.5; +4.4 | +0.8; +1.1 | no: 1, 3 |
| richest 1% | +2.5 (-4.4 to +9.3) | +2.3 (-8.5 to +13.1) | +2.0 (-1.3 to +5.2) | +1.7; +1.3 | +0.8; +0.3 | no: 1 |
| billionaires | +10.7 (no range) | +18.3 (no range) | +33.4 (no range) | +8.4; +17.8 | +0.9; +0.6 | no: 1 |

* **02:10** **Decision by the rule of the plan: the average passes in 0 of 13 groups (9 are needed). The engine stays in every group.** Question 1 fails everywhere, so none of my harder readings (points 6, 7 and 9 above) made the difference. By the brief, `laws/predict.json` is handed over. For information: homes with the engine as it was before the repair in steps give the same +0.3 for 1 to 10 years and +4.4 (-6.0 to +14.8) for 1 to 25, also no.
* **02:11** The variants of the plan (`trials/average.json`), for information; they decide nothing. Gain over the engine for 1 to 10 years: main form / without "nothing changes" / the middle one of the four / engine and last pace only / weights learned from ended forecasts. The table stands in part 3. Two look better than the main form for output and energy (without "nothing changes"; engine and last pace only), and both are far worse than the engine for people. No variant would pass everywhere either, and picking one now would be picking after the scores.
* **02:11** *Thought of after the scores, decides nothing:* three of the four ways are the same number, the thing's own last pace, taken no times, once, and half a time. Their average is **exactly "half the last pace"**: (0 + 1 + 1/2) / 3 = 1/2. So the average of the four is three quarters "half the last pace" and one quarter engine. It is not four opinions but two. Bates and Granger, and the contests, promise a gain where the misses of the forecasters differ; here most of them are one forecaster in three coats.
* **02:12** `laws/` compared with the copies again: all 33 files the same. Its critic still works in `laws/_break/`.
* **02:13** *From here on everything was thought of after the scores and decides nothing about who speaks.* Forecasts that turn round (`turning.py`): the thing is falling in the starting year, and its middle forecast rises again after its lowest value, by a point (homes) or by 1% (all others). Counted for every line and year since 1950, and asked of the past: was the thing really higher later on than in the year called the lowest?
* **02:14** The answer splits the groups. Falling states, lands, whole industries, technologies and sources of energy: 79 to 100 of 100 such turns came true. Homes: 39 of 100. Shares of industries: 48 of 100. Where the forecast first falls and only later rises, the rise came true in 22 of 100 cases for homes and in 28 of 100 for shares of industries (`work/turn_size.py`).
* **02:16** Rule for the mark `turns: true`: the group's turns came true less often than two times in three, or fewer than ten have ended. That gives homes, shares of industries, people and wealth. `average.py` run a third time, now also writing the full tables (`tables.npz`): the same scores to the last digit.
* **02:17** The ten examples (`examples.py`). It first stopped because I had rounded the edges of the ranges to three digits where the file has two. Mended.
* **02:18** The file for the app (`hand_over.py`): `laws/predict.json` with 45 more marks beside the 29 on homes, and one changed sentence (`words.turns`), which had begun with "Homes only" and would have been wrong now. Without these two things it is the old file to the last byte.
* **02:19** `test_no_peek.py` tried on 1965 and 2015: all the same, both planted leaks found (weights learned from the whole file; ranges as wide as the misses of the whole file).
* **02:21** The second program (`second.py`), written from the words of the plan, of `METHOD.md` and of the description of `bands`, without a line of the other code. It first stopped: the lands have their own lines in the data (`.z.output`), which I had not known. Then everything agreed at the first comparison.
* **02:21** `test_no_peek.py` for all 16 years: 68,793,554 numbers the same, 33,015,438 of them of the average and its variants; all 3,654 forecasts of the file made again from files that end in their own year (`work/no-peek.log`).
* **02:22** Looked at why (`why.py`): how often the truth lay between the engine and "half the last pace", and who of the five came first in each group.
* **02:23** Looked at the marked forecasts once more (`work/turn_ranges.py`): for homes the wide range held only 58 of 100 true values after the lowest point (86 for all other forecasts), for shares of industries 79 (82).
* **02:25** The average of all shares of industries, stretched so that they make the whole again (`work/stretch.py`): a little worse, no answer changes.
* **02:26** Parts 3 and 4 and the draft of `PREDICTION.md` written by `write_up.py`, which fills in every number. My first text said four things that the numbers did not carry, found on reading it against the tables: that the last pace had helped for Japan ("nothing changes" had); that all four voices are too high together when a boom ends (not measured); "worse" for seven groups where it is proven only for people; and Instagram and WhatsApp among the things past their peak. Mended.
* **02:27** `check.py` found a sentence that was not true: for 1960 I had taken over "well below America" from the engine, but the average puts the Soviet economy of 1985 at 83% of the American one (the engine: 69%; it was 64%). Mended in `examples.py`.
* **02:31** `run.py` did everything again from the beginning in 206 seconds: all eight result files the same to the last byte, all checks green, `laws/` still unchanged.
* **02:32** Asked whether question 1 would come out otherwise if the plan were read in other ways (`work/readings.py`): in none of nine readings does it get a yes in more than one group. By the way it showed that the small lead of the average for output comes from forecasts made before 1990 (part 4).
* **02:33** Read everything once more. Added: by the middle miss the average looks better than by the average miss (3.2), because a reader of the table would ask. `laws/` compared a last time: no file changed since 02:07. Not done: nobody but me has looked at this round yet; its critic comes next.
* **03:26** **The repair begins.** The rule, the weights, the groups and the questions stay as they are. What is added from here on was thought of after the scores and decides nothing about who speaks. A hard critic has read this round. He wrote the test anew from the raw files and got the same averages, misses and answers for all 13 groups, and he found no peeking in any number. But he lists 14 faults around the test. I check each of them with my own programs before I change anything. `laws/` is still as it was copied, but its own critic found faults, too, and that repair is under way.
* **03:58** All 14 are true. The least expected: of the 91 forecasts that start from an older number, 57 have causes that miss the forecast by more than rounding explains. The worst is the speed of home internet from 2025: the forecast says +2,989%, the causes add up to +1,577%. The parts of the engine do add up at every distance. One line in `cast_list` reads them ten years after the older number; the forecast is shown ten years after the starting year. The first round has the same line, and the checks of both rounds knew of the gap and skipped it.
* **04:01** The line mended in the programs of both earlier rounds, as they will stand in the project (their folders here stay as they are). The first round run again: the causes of 76 forecasts are different, and nothing else in its file.
* **04:12** The second round has finished its repair (04:06). Taken over, all 57 files. From now on no copy of the engine lies here: `place.py` says where it is. Run again with the mended line: the causes of 64 forecasts are different, nothing else. New here: the mark goes by the record of the starting year (`turning.py`); `more.py` takes the place of the small programs in `work/` (the log above names them; they are not in the project).
* **04:17** The test again with the repaired engine. **0 of 13 groups pass, the engine speaks everywhere, as before.** Only homes moved: +0.5 (-6.3 to +7.3) for 1 to 10 years, +3.2 (-7.1 to +13.4) for 1 to 25, +8.5 (+4.0 to +13.1) for 15 to 25; without the landline -1.5 and +1.4; picked +1.2 and +1.0; no: 1, 3. The second program agrees. So does a third (`recount.py`): the critic's own, taken over and made to count all 13 groups.
* **04:23** `test_no_peek.py` for all 16 years: 68,790,098 numbers the same, 33,013,710 of them of the average, and all 3,654 forecasts and all 117 marks of the file made again from files that end in their own year. The old way of giving the marks is now planted as a third leak: it shows in 15 of the 16 years.
* **04:28** `check.py` written anew: it skips no forecast any more, counts the records behind the marks a second time from the raw files, and finds the turns again from the numbers in the file alone.
* **04:57** All steps run once with the final programs. The checks pass, but for one thing: `PREDICTION.md` had grown too long (1,188 words). Cut to under 1,150.
* **05:00** All words of the file read once more as a reader of fourteen would, together with the scripts that dress it for the app. Found: the app's script takes "39 of 100 for things in homes" and "48 of 100 for shares of industries" out of `words.turns`, so my new sentence would have left the app without these numbers. Written again with both in it, and `check.py` now watches over them. The sentence also says now that the rule for homes was made later, after the landline. The script works on the new file; the words it chooses for the causes are the same whichever of the two engines it asks.
* **05:09** The folder for the project put together (code, data, texts, 6.8 MB; no result that a run makes again), every path worked out from the place of the file. Copied to another place and all three rounds run there from nothing, on eight processors: 102, 212 and 198 seconds. The file for the app is the same to the last byte as the one made here, no text was changed by the run, all checks passed.
* **05:22** A few last small changes. The programs look for the app's numbers only above their own place, or where REPO says. 3.6 has one caution more for the app's words. The finished folder copied to a new place and run once more from nothing: 562 seconds, while other programs were busy on the machine. The same file to the last byte.
* **05:24** The last sentence of part 5 was wrong. It told whoever had copied the file before the repair that a few things are different now. I compared the two files field by field: nearly all sentences `says`, the laws and ten texts are, too. Mended. No forecast changes.

# Part 3. What came out

Parts 3 to 5 were written anew after a hard critic had read this round. What he found, and what the repair changed, stands in part 5.

## 3.1 In short

* **The average does not take the engine's place. It passes in none of the 13 groups; 9 were needed.** Question 1 (1 to 10 years ahead, the whole range above nought) is answered with no in every group.
* In 4 groups that is the only no: States, output per person; Lands, output per person; Wealth of the richest 1%; Billionaires. There the average misses a little less, but the gain is **not proven**. The same holds for things in homes and for energy, where the gain for 1 to 10 years also hangs on one single line (the landline; nuclear power).
* In 7 groups its average miss is larger than the engine's. For 1 to 10 years that is proven only for the number of people, and there it is large: ≈2.5 times the engine's miss for states, ≈3.4 times for lands. For 1 to 25 years the whole range lies below nought for whole output, too (-4.6 (-5.9 to -3.3) for states, -9.2 (-17.1 to -1.3) for lands).
* So the engine speaks everywhere, and the file handed over is that of the second round, with more marks on forecasts that turn round (3.6).
* The old finding of the contests holds here in its modest form. Of five forecasters (engine, nothing changes, last pace, half of it, average) the average was never worse than third for 1 to 10 years, and first in 4 of 13 groups. But the engine was first in 6.

**The gains, with every range.** By how many % the average miss of the average is smaller than the engine's (minus: larger), and what the test allows (90 of 100). A star: the whole range lies on one side of nought. "No range": fewer than three separate stretches of time. Then the smallest gain when any one line is left out, and the gain of somebody who had always picked the one with fewer misses in ended forecasts, each for 1 to 10 and for 1 to 25 years.

| group | 1 to 10 years | 1 to 25 years | 15 to 25 years | without one line | picked | five questions |
|---|---|---|---|---|---|---|
| States, people | -148.8 (-232.4 to -65.2)* | -105.8 (-187.6 to -24.1)* | -19.9 (no range) | -154.8; -110.2 | 0; 0 | no: 1, 2, 3, 4, 5 |
| Lands, people | -243.4 (-369.4 to -117.4)* | -174.7 (-282.9 to -66.4)* | -37.2 (no range) | -261.0; -188.3 | 0; 0 | no: 1, 2, 3, 4, 5 |
| States, output per person | +3.4 (-7.4 to +14.3) | +5.2 (-0.5 to +10.8) | +8.6 (-5.2 to +22.4) | +2.9; +4.6 | +2.2; +2.9 | no: 1 |
| Lands, output per person | +4.1 (-7.8 to +16.0) | +5.8 (+4.8 to +6.8)* | +9.3 (no range) | +3.1; +4.3 | +2.9; +3.8 | no: 1 |
| States, whole output | -5.5 (-28.4 to +17.4) | -4.6 (-5.9 to -3.3)* | -2.7 (no range) | -6.3; -5.7 | -3.5; -3.0 | no: 1, 2, 3, 4, 5 |
| Lands, whole output | -9.3 (-28.4 to +9.8) | -9.2 (-17.1 to -1.3)* | -9.1 (no range) | -11.1; -11.6 | -0.3; -0.2 | no: 1, 2, 3, 4, 5 |
| Industries, share of the economy | -0.7 (-2.6 to +1.2) | -0.7 (-4.3 to +3.0) | -0.6 (no range) | -1.7; -1.4 | -0.7; -0.8 | no: 1, 2, 3, 4, 5 |
| Industries, size | -6.6 (-14.1 to +0.8) | -4.9 (-21.3 to +11.5) | -1.4 (no range) | -8.2; -6.9 | -1.0; -0.7 | no: 1, 2, 3, 4, 5 |
| Technologies | -2.2 (-6.9 to +2.6) | -5.7 (-17.4 to +5.9) | -12.8 (-40.4 to +14.8) | -2.7; -6.9 | -1.9; -1.8 | no: 1, 2, 3, 4, 5 |
| Things in American homes | +0.5 (-6.3 to +7.3) | +3.2 (-7.1 to +13.4) | +8.5 (+4.0 to +13.1)* | -1.5; +1.4 | +1.2; +1.0 | no: 1, 3 |
| World energy by source | +1.5 (-13.2 to +16.2) | +8.3 (no range) | +21.8 (no range) | -2.5; +4.4 | +0.8; +1.1 | no: 1, 3 |
| Wealth of the richest 1% | +2.5 (-4.4 to +9.3) | +2.3 (-8.5 to +13.1) | +2.0 (-1.3 to +5.2) | +1.7; +1.3 | +0.8; +0.3 | no: 1 |
| Billionaires | +10.7 (no range) | +18.3 (no range) | +33.4 (no range) | +8.4; +17.8 | +0.9; +0.6 | no: 1 |

**A star from three stretches is thin.** The ranges for 1 to 25 years rest on three stretches of 20 years. With stretches of 15 years (four or five of them) three of the five stars go out: whole output of states -4.6 (-26.4 to +17.3), whole output of lands -9.2 (-28.4 to +10.0), output per person of lands +5.8 (-2.1 to +13.7). Those for people stay.

## 3.2 Ten years ahead, group by group

Average / engine. Middle miss in % (homes: points). "Inside": how many of 100 true values fell into the wide range, 80 are promised; "worst": the same in the worst ten years. "Wide": upper edge divided by lower edge (homes: points between them).

| group | middle miss | nothing changes / last pace / half of it / usual pace | average miss | inside | worst | wide |
|---|---|---|---|---|---|---|
| States, people | 3.9 / 2.0 | 10.6 / 2.9 / 4.7 / 9.4 | 0.0467 / 0.0262 | 94 / 89 | 88 / 85 | 1.23 / 1.10 |
| Lands, people | 4.3 / 1.7 | 15.5 / 2.7 / 5.7 / 7.0 | 0.0536 / 0.0241 | 92 / 91 | 86 / 90 | 1.23 / 1.10 |
| States, output per person | 13.1 / 15.9 | 25.7 / 14.1 / 14.8 / 14.2 | 0.173 / 0.19 | 78 / 77 | 73 / 65 | 1.60 / 1.67 |
| Lands, output per person | 12.1 / 15.5 | 25.1 / 11.6 / 13.6 / 13.8 | 0.168 / 0.183 | 75 / 75 | 62 / 58 | 1.54 / 1.62 |
| States, whole output | 15.2 / 14.7 | 39.0 / 13.9 / 18.2 / 17.0 | 0.186 / 0.183 | 90 / 90 | 82 / 75 | 2.06 / 1.98 |
| Lands, whole output | 14.8 / 14.8 | 44.5 / 11.7 / 20.0 / 15.7 | 0.19 / 0.176 | 89 / 92 | 80 / 85 | 2.01 / 1.92 |
| Industries, share of the economy | 11.3 / 11.1 | 13.5 / 14.0 / 11.5 / 13.5 | 0.165 / 0.162 | 82 / 83 | 64 / 59 | 1.59 / 1.60 |
| Industries, size | 15.6 / 13.1 | 37.9 / 16.6 / 19.3 / 15.8 | 0.196 / 0.179 | 86 / 84 | 78 / 71 | 1.91 / 1.72 |
| Technologies | 36.0 / 41.5 | 35.7 / 45.6 / 33.2 / 45.9 | 1.04 / 1 | 74 / 75 | 66 / 65 | 3.78 / 4.15 |
| Things in American homes | 2.1 / 2.9 | 6.0 / 2.9 / 2.4 / 3.4 | 5.8 / 6.42 | 85 / 89 | 79 / 82 | 18.75 / 17.58 |
| World energy by source | 13.5 / 26.2 | 34.4 / 19.9 / 16.3 / 34.3 | 0.347 / 0.406 | 88 / 87 | 69 / 69 | 2.93 / 3.28 |
| Wealth of the richest 1% | 8.9 / 10.1 | 9.5 / 13.1 / 9.0 / 9.5 | 0.128 / 0.131 | 80 / 79 | 62 / 60 | 1.54 / 1.51 |
| Billionaires | 34.7 / 57.7 | 88.8 / 38.4 / 27.2 / 88.8 | 0.382 / 0.519 | 94 / 80 | 100 / 100 | 13.37 / 13.45 |

**The middle miss tells a kinder story.** By it the average is ahead in 7 of 13 groups ten years ahead, most for energy (13.5% against 26.2%). But the middle miss does not feel the large misses. The plan goes by the average miss, which does, and there the lead shrinks (energy: 15% smaller, -7 to 36, not proven) or turns round (technologies: 4% larger).

Middle miss at every distance, average / engine:

| group | 1 | 2 | 3 | 5 | 7 | 10 | 15 | 20 | 25 |
|---|---|---|---|---|---|---|---|---|---|
| States, people | 0.4 / 0.1 | 0.8 / 0.2 | 1.1 / 0.3 | 1.9 / 0.7 | 2.7 / 1.2 | 3.9 / 2.0 | 5.4 / 4.0 | 6.5 / 6.7 | 7.5 / 10.0 |
| Lands, people | 0.5 / 0.1 | 1.0 / 0.2 | 1.4 / 0.3 | 2.3 / 0.6 | 3.1 / 1.0 | 4.3 / 1.7 | 5.7 / 3.7 | 6.8 / 6.3 | 8.0 / 9.4 |
| States, output per person | 2.0 / 1.8 | 3.4 / 3.3 | 4.8 / 4.8 | 7.1 / 7.9 | 9.7 / 11.0 | 13.1 / 15.9 | 19.4 / 24.5 | 24.6 / 32.5 | 28.6 / 37.2 |
| Lands, output per person | 1.9 / 1.7 | 3.1 / 2.9 | 4.4 / 4.2 | 6.3 / 7.1 | 8.5 / 10.2 | 12.1 / 15.5 | 17.5 / 24.3 | 21.2 / 31.7 | 26.7 / 34.2 |
| States, whole output | 2.2 / 1.8 | 3.8 / 3.3 | 5.3 / 4.6 | 8.1 / 7.4 | 10.8 / 10.4 | 15.2 / 14.7 | 20.4 / 21.0 | 25.4 / 27.5 | 29.6 / 31.9 |
| Lands, whole output | 2.1 / 1.7 | 3.7 / 2.8 | 5.2 / 4.1 | 7.9 / 6.8 | 10.2 / 10.0 | 14.8 / 14.8 | 22.0 / 22.3 | 29.7 / 28.5 | 35.5 / 32.4 |
| Industries, share of the economy | 2.2 / 2.2 | 3.6 / 3.6 | 4.9 / 4.8 | 6.9 / 7.1 | 8.7 / 8.8 | 11.3 / 11.1 | 16.3 / 15.8 | 19.9 / 19.9 | 24.4 / 25.4 |
| Industries, size | 2.7 / 2.6 | 4.8 / 4.2 | 6.5 / 5.8 | 9.5 / 8.3 | 12.1 / 10.3 | 15.6 / 13.1 | 21.4 / 21.3 | 24.8 / 29.8 | 30.2 / 35.3 |
| Technologies | 5.1 / 4.6 | 9.2 / 9.4 | 12.6 / 13.4 | 18.6 / 21.4 | 26.2 / 25.7 | 36.0 / 41.5 | 54.0 / 54.1 | 67.2 / 66.2 | 82.8 / 85.4 |
| Things in American homes | 0.5 / 0.4 | 0.7 / 0.7 | 1.0 / 0.9 | 1.4 / 1.2 | 1.8 / 1.9 | 2.1 / 2.9 | 2.4 / 3.1 | 2.1 / 3.8 | 1.7 / 3.2 |
| World energy by source | 2.2 / 2.1 | 3.5 / 4.0 | 4.8 / 6.1 | 7.1 / 11.3 | 9.6 / 17.0 | 13.5 / 26.2 | 22.0 / 44.6 | 22.9 / 65.1 | 26.3 / 93.5 |
| Wealth of the richest 1% | 1.7 / 1.8 | 2.7 / 2.8 | 3.3 / 3.4 | 5.3 / 5.4 | 6.6 / 7.7 | 8.9 / 10.1 | 13.5 / 15.4 | 21.8 / 21.8 | 32.1 / 29.0 |
| Billionaires | 11.5 / 11.2 | 17.2 / 16.8 | 17.7 / 18.4 | 25.7 / 27.8 | 22.1 / 33.1 | 34.7 / 57.7 | 67.5 / 131.9 | 94.9 / 215.4 | 86.9 / 295.3 |

How many of 100 true values fell into the wide range of the average, at every distance (engine):

| group | 1 | 2 | 3 | 5 | 7 | 10 | 15 | 20 | 25 |
|---|---|---|---|---|---|---|---|---|---|
| States, people | 92 (81) | 93 (83) | 93 (84) | 94 (86) | 94 (87) | 94 (89) | 94 (90) | 95 (91) | 95 (92) |
| Lands, people | 89 (86) | 91 (87) | 91 (88) | 92 (89) | 92 (90) | 92 (91) | 91 (91) | 93 (91) | 94 (92) |
| States, output per person | 83 (85) | 82 (83) | 81 (82) | 81 (81) | 81 (80) | 78 (77) | 76 (73) | 78 (75) | 80 (79) |
| Lands, output per person | 82 (83) | 80 (80) | 80 (78) | 79 (77) | 79 (78) | 75 (75) | 72 (72) | 73 (74) | 76 (76) |
| States, whole output | 86 (86) | 86 (86) | 87 (86) | 88 (88) | 89 (89) | 90 (90) | 91 (92) | 93 (93) | 95 (95) |
| Lands, whole output | 86 (86) | 87 (84) | 87 (85) | 88 (88) | 88 (91) | 89 (92) | 91 (94) | 92 (93) | 94 (96) |
| Industries, share of the economy | 79 (79) | 78 (78) | 78 (79) | 80 (80) | 80 (82) | 82 (83) | 86 (86) | 87 (86) | 89 (87) |
| Industries, size | 82 (80) | 81 (80) | 82 (80) | 84 (81) | 85 (82) | 86 (84) | 90 (86) | 91 (89) | 92 (92) |
| Technologies | 77 (76) | 79 (79) | 79 (79) | 79 (79) | 76 (76) | 74 (75) | 72 (75) | 69 (73) | 69 (74) |
| Things in American homes | 83 (82) | 85 (85) | 86 (85) | 84 (85) | 84 (87) | 85 (89) | 88 (89) | 89 (88) | 90 (91) |
| World energy by source | 86 (87) | 87 (87) | 87 (87) | 87 (87) | 88 (89) | 88 (87) | 89 (87) | 92 (92) | 95 (95) |
| Wealth of the richest 1% | 84 (84) | 84 (84) | 85 (85) | 84 (83) | 82 (81) | 80 (79) | 76 (75) | 76 (78) | 77 (79) |
| Billionaires | 87 (87) | 89 (88) | 89 (86) | 85 (88) | 87 (89) | 94 (80) | 90 (77) | 69 (66) | 47 (47) |

Not counted as inside or outside: forecasts of the first years that had no range yet, because too few forecasts had ended. At each distance these are 51 for people and as many for whole output of states, 20 and 20 for lands (all made in 1956), 14 of industries up to 5 years ahead (1953) and 15 or 16 of energy (1968 to 1970).

By how many % the average misses less than each of the others, 1 to 10 years ahead (star: the whole range on one side of nought):

| group | engine | nothing changes | last pace | half the last pace | usual pace |
|---|---|---|---|---|---|
| States, people | -149 (-232 to -65)* | +62 (+59 to +65)* | -66 (-116 to -15)* | +22 (+18 to +26)* | +46 (+33 to +59)* |
| Lands, people | -243 (-369 to -117)* | +64 (+63 to +65)* | -101 (-171 to -31)* | +24 (+21 to +27)* | +31 (+10 to +51)* |
| States, output per person | +3 (-7 to +14) | +31 (+25 to +37)* | +5 (0 to +9) | +6 (+4 to +8)* | +4 (-3 to +11) |
| Lands, output per person | +4 (-8 to +16) | +36 (+31 to +41)* | -4 (-29 to +21) | +6 (+2 to +10)* | +9 (-4 to +22) |
| States, whole output | -6 (-28 to +17) | +42 (+34 to +51)* | -5 (-25 to +16) | +10 (+8 to +12)* | +3 (-23 to +28) |
| Lands, whole output | -9 (-28 to +10) | +49 (+46 to +51)* | -16 (-52 to +19) | +12 (+10 to +15)* | +1 (-17 to +19) |
| Industries, share of the economy | -1 (-3 to +1) | +7 (+1 to +13)* | +11 (+8 to +15)* | +1 (+1 to +2)* | +7 (+1 to +13)* |
| Industries, size | -7 (-14 to +1) | +32 (+22 to +42)* | +5 (-1 to +12) | +8 (+5 to +10)* | -1 (-6 to +4) |
| Technologies | -2 (-7 to +3) | +23 (+10 to +35)* | +5 (-8 to +18) | +2 (+0.2 to +3.3)* | +21 (+9 to +33)* |
| Things in American homes | 0 (-6 to +7) | +47 (+42 to +53)* | +22 (+8 to +36)* | +4 (+1 to +7)* | +27 (+17 to +36)* |
| World energy by source | +1 (-13 to +16) | +47 (+30 to +64)* | +5 (-22 to +32) | +7 (+5 to +8)* | +36 (+13 to +60)* |
| Wealth of the richest 1% | +2 (-4 to +9) | +1 (-7 to +9) | +14 (+8 to +21)* | 0 (-2 to +3) | +1 (-7 to +9) |
| Billionaires | +11 (no range) | +24 (no range) | -3 (no range) | -4 (no range) | +24 (no range) |

By how many % the average miss of the average is smaller than the engine's, at every distance (minus: larger; star: the whole range on one side of nought; beyond 10 years there are too few stretches of time for a range):

| group | 1 | 2 | 3 | 5 | 7 | 10 | 15 | 20 | 25 |
|---|---|---|---|---|---|---|---|---|---|
| States, people | -224* | -189* | -165* | -131* | -106* | -78* | -44 | -18 | 2 |
| Lands, people | -378* | -312* | -270* | -210* | -169* | -122* | -69 | -34 | -9 |
| States, output per person | -3 | -1 | 2 | 6 | 8 | 9 | 10 | 9 | 6 |
| Lands, output per person | -2 | 0 | 3 | 7 | 8* | 8* | 10 | 10 | 8 |
| States, whole output | -9* | -8* | -7 | -5 | -2 | -2 | 0 | -2 | -6 |
| Lands, whole output | -11* | -11* | -10 | -8 | -8 | -8 | -8 | -9 | -11 |
| Industries, share of the economy | 0 | 0 | 0 | -1 | -1 | -2 | 0 | 0 | -2 |
| Industries, size | -3 | -5* | -6 | -7 | -9 | -9 | -3 | 2 | -4 |
| Technologies | -4 | -1 | -1 | -1 | -3 | -4 | -10 | -13 | -15 |
| Things in American homes | -3 | -2 | -2 | -2 | 2 | 10 | 8 | 9 | 9 |
| World energy by source | -13 | -9 | -3 | 7 | 13 | 15 | 18 | 21 | 26 |
| Wealth of the richest 1% | 2* | 2 | 1 | 2 | 4 | 3 | 4 | 2 | 0 |
| Billionaires | 2 | 2* | 5* | 10* | 19 | 26 | 32 | 34 | 34 |

The ranges of the average keep their promise about as well as the engine's. For people they are too wide: 94 of 100 inside, though 80 would do.

## 3.3 The variants, for information

Gain over the engine for 1 to 10 years.

| group | the average | without nothing changes | the middle one of the four | engine and last pace only | weights learned from ended forecasts |
|---|---|---|---|---|---|
| States, people | -148.8 (-232.4 to -65.2)* | -41.7 (-70.5 to -12.9)* | -92.0 (-145.1 to -39.0)* | -15.8 (-24.2 to -7.5)* | -20.5 (-51.9 to +10.9) |
| Lands, people | -243.4 (-369.4 to -117.4)* | -71.2 (-117.2 to -25.2)* | -151.0 (-232.1 to -69.9)* | -24.0 (-33.7 to -14.3)* | -38.2 (-96.0 to +19.5) |
| States, output per person | +3.4 (-7.4 to +14.3) | +8.6 (-2.2 to +19.4) | +1.9 (-9.1 to +12.8) | +8.6 (-2.6 to +19.7) | +3.2 (-7.0 to +13.4) |
| Lands, output per person | +4.1 (-7.8 to +16.0) | +11.9 (+1.5 to +22.3)* | +3.5 (-8.6 to +15.5) | +11.9 (-0.1 to +23.9) | +6.8 (-3.3 to +16.9) |
| States, whole output | -5.5 (-28.4 to +17.4) | +5.9 (-8.6 to +20.5) | -3.7 (-24.6 to +17.1) | +6.6 (-4.0 to +17.2) | +0.6 (-17.2 to +18.3) |
| Lands, whole output | -9.3 (-28.4 to +9.8) | +9.1 (-0.6 to +18.7) | -5.5 (-22.1 to +11.1) | +11.4 (+0.2 to +22.6)* | +1.5 (-11.1 to +14.0) |
| Industries, share of the economy | -0.7 (-2.6 to +1.2) | -2.0 (-4.5 to +0.4) | -0.5 (-2.0 to +1.0) | -2.9 (-5.74 to -0.04)* | -0.5 (-2.4 to +1.3) |
| Industries, size | -6.6 (-14.1 to +0.8) | -1.4 (-3.8 to +1.0) | -5.0 (-10.4 to +0.3) | -2.6 (-3.7 to -1.5)* | -3.5 (-9.2 to +2.3) |
| Technologies | -2.2 (-6.9 to +2.6) | +0.4 (-5.0 to +5.9) | -0.3 (-4.3 to +3.6) | -0.4 (-7.3 to +6.5) | -2.7 (-7.5 to +2.2) |
| Things in American homes | +0.5 (-6.3 to +7.3) | -0.2 (-4.6 to +4.3) | +1.7 (-3.1 to +6.5) | -6.6 (-15.9 to +2.7) | +2.0 (-3.3 to +7.2) |
| World energy by source | +1.5 (-13.2 to +16.2) | +11.4 (-2.8 to +25.5) | +2.9 (-9.2 to +14.9) | +8.6 (-0.7 to +17.9) | +8.9 (-4.9 to +22.6) |
| Wealth of the richest 1% | +2.5 (-4.4 to +9.3) | -1.2 (-9.1 to +6.7) | +3.1 (-3.3 to +9.5) | -3.4 (-10.8 to +4.0) | +2.7 (-3.6 to +9.1) |
| Billionaires | +10.7 (no range) | +16.0 (no range) | +7.5 (no range) | +16.7 (no range) | +10.8 (no range) |

* Without "nothing changes", and with engine and last pace only, output looks better still. In each of the two, one gain has its whole range above nought (lands, output per person; lands, whole output). For people both are proven worse than the engine.
* In no variant is the whole range above nought in more than one group. So none could have passed. To pick one of them now for output would be picking after the scores: it needs a new plan, and years that nobody has seen yet.

## 3.4 Why the average gained so little

* **It is two opinions, not four.** "Nothing changes", "the last pace" and "half of it" are the same number taken 0 times, once and half a time. Together they are exactly "half the last pace". So the average is three quarters "half the last pace" and one quarter engine.
* **The two miss alike.** An average beats both only where the truth lies between them. Ten years ahead that was so in 8 to 50 of 100 cases, for instance 16 for technologies and 20 for homes. They all lean on the same last years.
* **Where the last pace is right, halving it hurts.** People go on as they did. "Nothing changes" is a bad adviser there and has a quarter of the voice.

## 3.5 The ten examples, side by side

First engine, engine of the second round (range), average (range). Verdicts: first engine / second / average.

| question | what happened | first engine | engine now | average | verdicts |
|---|---|---|---|---|---|
| Will the Soviet Union pass America? (1960 to 1985, billion dollars) | 6,110 | 5,980 | 5,980 (920 to 39,000) | 5,310 (550 to 52,000) | inside / inside / inside |
| How many people will China have? (1970 to 1995, million people) | 1,230 | 1,500 | 1,500 (670 to 3,400) | 1,190 (865 to 1,630) | inside / inside / inside |
| Arab states stop selling oil to America (1973 to 1975) | fell 11.9% | 0% | as before | not touched | miss / miss / - |
| How many tiny switches fit on a chip? (1980 to 2005, switches) | 305 million | 6.35 million | 6.35 million (960,000 to 42 million) | 1.57 million (310,000 to 8 million) | miss / miss / miss |
| How much will the richest own? (1980 to 2005, % of all wealth) | 32.3 | 20.9 | 20.9 (12.5 to 34.7) | 19.8 (12.9 to 30.3) | inside / inside / near |
| How rich will Japan become? (1990 to 2010, dollars a person) | 41,600 | 75,200 | 75,200 (49,500 to 114,000) | 58,000 (41,500 to 81,200) | near / near / inside |
| Is the internet only hype? (1995 to 2015, % of the economy) | 0.975 | 0.483 | 0.483 (0.333 to 0.699) | 0.436 (0.297 to 0.638) | miss / miss / miss |
| Will every home keep its phone line? (2000 to 2020, % of homes) | 35.2 | 97.6 | 96.9 (88 to 99.3) | 96.1 (80.1 to 99.3) | miss / miss / miss |
| America stops building homes (2006 to 2009) | fell 34% | down 37.7% | as before | not touched | inside / inside / - |
| How much power from the sun? (2015 to 2025, billion kilowatt-hours) | 2,810 | 1,140 | 1,140 (520 to 2,500) | 1,740 (500 to 6,000) | near / near / inside |

Of the eight lines the average has the truth in its range in 4 (engine: 3), near it in 1 (2), and misses 3 (3). It came closer to the truth in 4, the engine in 4. It came closer for China and Japan, because "nothing changes" pulled it down, for the sun, because the last pace pulled it up, and for the landline by a hair. It was farther off for the chips, because "nothing changes" and "half the last pace" hold it back. Neither saw the web or the end of the landline. For 1985 the average put the Soviet economy at 83% of the American one, the engine at 69%; it was 64%.

## 3.6 Everything that has passed its peak

60 lines of the file stand below their highest value today (homes by at least one point, all others by at least 2%). Forecasts from today for 2035 / 2040 / 2050. "Left out": the file shows no number there. Then in words what the middle line does up to 2050: the engine; the average (changes below 1% or one point count as flat). Last: is its own last pace below nought, and does the file mark the forecast?
Units: people in millions; output in dollars a person, whole output in billion dollars (prices of 2021); industries in % of the economy, size in billion dollars of 2025; things in homes in %; the richest 1% in % of all wealth. Technologies are left out: a record cannot fall, and a falling price is the progress itself.

| what | highest so far | today | first engine | engine now | average | engine; average | falling? |
|---|---|---|---|---|---|---|---|
| Russia, people | 149 (1991) | 145 | 144 / 144 / 142 | 144 / 144 / 142 | 145 / 145 / 144 | down; flat | falling |
| Taiwan, people | 23.7 (2019) | 23.1 | 22.3 / 22.1 / 21.4 | 22.3 / 22.1 / 21.4 | 22.8 / 22.6 / 22.3 | down; down | falling |
| Japan, people | 128 (2009) | 123 | 119 / 119 / 119 | 119 / 119 / 119 | 121 / 120 / 119 | down; down | falling |
| Argentina | 29,400 (2011) | 27,900 | 35,800 / 39,900 / 52,800 | 35,800 / 39,900 / 52,800 | 29,400 / 30,000 / 31,800 | up; up | falling |
| Venezuela | 26,000 (1977) | 7,710 | 9,290 / 10,400 / 14,600 | 9,290 / 10,400 / 14,600 | 5,570 / 4,760 / 3,570 | up; down | falling |
| South Africa | 15,500 (2013) | 14,100 | 17,100 / 19,500 / 26,600 | 17,100 / 19,500 / 26,600 | 14,400 / 14,600 / 15,300 | up; up | falling |
| Iran | 22,600 (1976) | 17,200 | 22,400 / 24,900 / 30,100 | 22,400 / 24,900 / 30,100 | 19,400 / 20,500 / 22,600 | up; up | no |
| Austria | 65,800 (2022) | 64,400 | 68,100 / 72,300 / 86,800 | 68,100 / 72,300 / 86,800 | 66,700 / 68,400 / 73,100 | up; up | no |
| Nigeria | 8,890 (2015) | 8,150 | 10,400 / 11,600 / 15,100 | 10,400 / 11,600 / 15,100 | 8,370 / 8,470 / 8,760 | up; up | falling |
| Greece | 41,800 (2007) | 38,400 | 48,400 / 53,200 / 67,400 | 48,400 / 53,200 / 67,400 | 43,800 / 46,600 / 53,200 | up; up | no |
| Myanmar | 6,560 (2019) | 5,140 | 7,010 / 8,120 / 10,400 | 7,010 / 8,120 / 10,400 | 5,480 / 5,650 / 5,940 | up; up | falling |
| DR Congo | 4,090 (1974) | 1,640 | 2,080 / 2,350 / 2,870 | 2,080 / 2,350 / 2,870 | 1,830 / 1,940 / 2,140 | up; up | no |
| Ukraine | 24,400 (1989) | 16,200 | 25,500 / 29,400 / 37,900 | 25,500 / 29,400 / 37,900 | 18,400 / 19,300 / 20,900 | up; up | no |
| Middle East | 18,300 (2016) | 17,900 | 20,700 / 22,600 / 27,500 | 20,700 / 22,600 / 27,500 | 18,600 / 19,100 / 20,100 | up; up | no |
| Saudi Arabia | 151,000 (1974) | 63,100 | 64,100 / 68,900 / 89,000 | 64,100 / 68,900 / 89,000 | 65,200 / 67,300 / 73,800 | up; up | no |
| Venezuela, whole output | 705 (2013) | 220 | 268 / 294 / 385 | 268 / 294 / 385 | 155 / 130 / 93.5 | up; down | falling |
| Greece, whole output | 462 (2008) | 392 | 472 / 510 / 622 | 472 / 510 / 622 | 433 / 454 / 503 | up; up | no |
| Myanmar, whole output | 345 (2019) | 282 | 407 / 481 / 633 | 407 / 481 / 633 | 313 / 329 / 357 | up; up | no |
| Ukraine, whole output | 1,270 (1989) | 630 | 859 / 927 / 1,020 | 859 / 927 / 1,020 | 652 / 651 / 639 | up; up | falling |
| Federal government | 9.37 (1947) | 3.6 | 3.34 / 3.26 / 3.13 | 3.34 / 3.26 / 3.13 | 3.39 / 3.3 / 3.14 | down; down | falling |
| State & local government | 9.54 (2009) | 7.6 | 7.32 / 7.16 / 6.91 | 7.32 / 7.16 / 6.91 | 7.13 / 6.9 / 6.48 | down; down | falling |
| Agriculture | 8.45 (1948) | 0.884 | 0.825 / 0.82 / 0.8 | 0.825 / 0.82 / 0.8 | 0.831 / 0.812 / 0.772 | down; down | falling |
| Oil & gas | 3.78 (1981) | 1.49 | 1.5 / 1.5 / 1.47 | 1.5 / 1.5 / 1.47 | 1.37 / 1.31 / 1.19 | down; down | falling |
| Mining & metals | 3.78 (1951) | 0.534 | 0.512 / 0.516 / 0.516 | 0.512 / 0.516 / 0.516 | 0.509 / 0.5 / 0.481 | down; down | falling |
| Utilities | 2.62 (1984) | 1.53 | 1.56 / 1.58 / 1.62 | 1.56 / 1.58 / 1.62 | 1.5 / 1.48 / 1.45 | up; down | falling, marked |
| Construction | 5.05 (2006) | 4.36 | 4.33 / 4.35 / 4.43 | 4.33 / 4.35 / 4.43 | 4.54 / 4.63 / 4.85 | up; up | no |
| Manufacturing | 23.4 (1953) | 7.61 | 6.67 / 6.36 / 5.86 | 6.67 / 6.36 / 5.86 | 6.92 / 6.64 / 6.12 | down; down | falling |
| Transport & warehousing | 5.65 (1947) | 3.33 | 3.22 / 3.21 / 3.21 | 3.22 / 3.21 / 3.21 | 3.35 / 3.38 / 3.43 | down; up | no |
| Wholesale & retail trade | 15.5 (1947) | 12.4 | 11.5 / 11.1 / 10.5 | 11.5 / 11.1 / 10.5 | 12.3 / 12.2 / 12.2 | down; down | no |
| Finance & investing | 1.92 (2001) | 1.64 | 2 / 2.14 / 2.45 | 2 / 2.14 / 2.45 | 1.88 / 2 / 2.25 | up; up | no |
| Insurance | 3.12 (2016) | 2.74 | 2.84 / 2.86 / 2.9 | 2.84 / 2.86 / 2.9 | 2.64 / 2.59 / 2.48 | up; down | falling, marked |
| Legal services | 1.63 (2008) | 1.37 | 1.54 / 1.61 / 1.76 | 1.54 / 1.61 / 1.76 | 1.43 / 1.45 / 1.51 | up; up | no |
| Education (private) | 1.32 (2011) | 1.13 | 1.25 / 1.3 / 1.4 | 1.25 / 1.3 / 1.4 | 1.11 / 1.1 / 1.07 | up; down | falling, marked |
| Restaurants, bars & hotels | 3.29 (2023) | 3.17 | 3.25 / 3.28 / 3.39 | 3.25 / 3.28 / 3.39 | 3.24 / 3.28 / 3.35 | up; up | no |
| Other services | 3.12 (1947) | 2.41 | 2.41 / 2.42 / 2.47 | 2.41 / 2.42 / 2.47 | 2.39 / 2.38 / 2.37 | up; down | falling, marked |
| Computers & chips | 2.28 (1997) | 1.03 | 1.06 / 1.07 / 1.07 | 1.06 / 1.07 / 1.07 | 0.947 / 0.906 / 0.826 | up; down | falling, marked |
| Media & telecom | 4.31 (1983) | 2.25 | 2.17 / 2.13 / 2.03 | 2.17 / 2.13 / 2.03 | 1.96 / 1.82 / 1.58 | down; down | falling |
| Agriculture, size | 321 (2022) | 272 | 333 / 380 / 486 | 333 / 380 / 486 | 299 / 316 / 352 | up; up | no |
| Oil & gas, size | 712 (2008) | 459 | 604 / 694 / 895 | 604 / 694 / 895 | 491 / 509 / 542 | up; up | no |
| Mining & metals, size | 226 (1979) | 164 | 207 / 239 / 313 | 207 / 239 / 313 | 183 / 195 / 219 | up; up | no |
| Utilities, size | 482 (2023) | 471 | 629 / 730 / 983 | 629 / 730 / 983 | 539 / 578 / 663 | up; up | no |
| Computers & chips, size | 400 (2000) | 318 | 427 / 494 / 650 | 427 / 494 / 650 | 341 / 353 / 377 | up; up | falling |
| Media & telecom, size | 808 (2016) | 693 | 877 / 988 / 1,230 | 877 / 988 / 1,230 | 705 / 710 / 719 | up; up | falling |
| Landline phone at home | 94.6 (2000) | 20 | 4.43 / 11 / 67.8 | 4.42 / 1.32 / 0.5 | 8.39 / 4.78 / 1.35 | down; down | falling |
| Cable or satellite TV subscription | 72.8 (2017) | 43 | 39.8 / 55.4 / 82.6 | left out | 28.7 / 23 / 14.3 | down, then up; down | falling, marked |
| Fast internet at home | 80 (2023) | 78 | 85.9 / 89.3 / 93.7 | 85.9 / 88.9 / 93 | 82.8 / 84.8 / 88.3 | up; up | no |
| Dial-up internet at home | 40.8 (2001) | 0.5 | 3.83 / 15.3 / 11.3 | 0.5 / 0.5 / 0.5 | 0.295 / 0.231 / 0.109 | flat; flat | no |
| YouTube users | 85 (2024) | 84 | 91.9 / 94.4 / 96.8 | 91.7 / 93.7 / 96.2 | 90.5 / 92.7 / 95.6 | up; up | no |
| Snapchat users | 27 (2018) | 25 | 42.5 / 54.2 / 70.8 | 42.3 / 52.9 / 71.4 | 29.6 / 32.2 / 37.5 | up; up | no |
| Twitter (X) users | 24 (2018) | 21 | 34.7 / 45.3 / 63.3 | left out | 23.3 / 24.9 / 28 | up; up | falling, marked |
| Smart speaker owners | 36 (2023) | 35 | 56.8 / 67.2 / 79.7 | 56.8 / 66.4 / 80.5 | 47.2 / 53.2 / 64.4 | up; up | no |
| US, richest 1% (long count) | 48.7 (1929) | 34.8 | 35 / 34.5 / 34.5 | 35 / 34.5 / 34.5 | 34.5 / 34.1 / 33.8 | flat; down | falling |
| US, richest 1% (Fed count) | 30.6 (2016) | 28.2 | 28.1 / 27.5 / 27.6 | 28.1 / 27.5 / 27.6 | 27.4 / 26.9 / 26.2 | down; down | falling |
| Canada, richest 1% | 42.9 (1910) | 28.6 | 28.6 / 28.6 / 28.5 | 28.6 / 28.6 / 28.5 | 28.5 / 28.5 / 28.4 | flat; flat | falling |
| Germany, richest 1% | 52.4 (1908) | 27.8 | 27.9 / 27.9 / 27.9 | 27.9 / 27.9 / 27.9 | 28 / 28 / 28.1 | flat; flat | no |
| France, richest 1% | 56.9 (1905) | 27.7 | 28.2 / 28.3 / 28.2 | 28.2 / 28.3 / 28.2 | 28.6 / 29 / 29.8 | up; up | no |
| Britain, richest 1% | 72.8 (1896) | 21.3 | 20.7 / 20.7 / 20.8 | 20.7 / 20.7 / 20.8 | 20.6 / 20.4 / 20 | down; down | falling |
| Italy, richest 1% | 45.7 (1905) | 22 | 22 / 22 / 22 | 22 / 22 / 22 | 22 / 22 / 22 | flat; flat | falling |
| Netherlands, richest 1% | 57.7 (1899) | 14 | 13.1 / 13.1 / 13.2 | 13.1 / 13.1 / 13.2 | 12.8 / 12.4 / 11.7 | down; down | falling |
| Sweden, richest 1% | 63.2 (1910) | 27.5 | 27.3 / 27.3 / 27.3 | 27.3 / 27.3 / 27.3 | 27.2 / 27.1 / 26.8 | flat; down | falling |

* **The landline no longer comes back**, neither in the engine since its repair (4.42% in 2035, 1.32% in 2040, less than 1% in 2050) nor in the average (8.39%, 4.78% and 1.35%). In the first engine it rose from 4.43% to 68%.
* **Cable and satellite TV still turns round in the engine**, after 37.4% in 2030, for no reason we know. So the file leaves its later numbers out. The average lets it go on falling, to 14.3% in 2050.
* **The average turns round much less often**: in homes and shares of industries 47 times since 1950, the engine 322 times. Three of its four voices go straight on. That is its one clear merit, and it is not among the five questions.
* **In countries the average is the gloomier one.** Venezuela falls on to 3,570 dollars a person in the average and rises to 14,600 in the engine. Falling countries did come back later in 89 of 100 cases. But for Venezuela itself that was so in only 14 of 32, and for DR Congo in 16 of 36. These two make 38 of the 47 failures. So for them such a rise is a coin toss at best.

**Is a turn worth anything?** We asked the past: was the thing really higher later on than in the year the forecast called its lowest? By however little: a turn that came true may still be a small one.

| group | forecasts that turn, of those that were falling | ended | lines | the line with most of them | came true, of 100 | marked in the file |
|---|---|---|---|---|---|---|
| States, people | 11 of 242 | 6 | 2 | Portugal: 4, true 4 | too few | 0 of 0 |
| Lands, people | 7 of 32 | 2 | 1 | Japan: 2, true 0 | too few | 1 of 1 |
| States, output per person | 422 of 422 | 417 | 40 | DR Congo: 36, true 16 | 89 | 32 of 88 |
| Lands, output per person | 124 of 124 | 124 | 10 | Saudi Arabia: 29, true 19 | 92 | 8 of 30 |
| States, whole output | 173 of 173 | 171 | 19 | Ukraine: 21, true 11 | 90 | 0 of 31 |
| Lands, whole output | 32 of 32 | 32 | 5 | Russia: 11, true 11 | 100 | 1 of 6 |
| Industries, share of the economy | 226 of 567 | 200 | 19 | Computers & chips: 22, true 4 | 48 | 35 of 42 |
| Industries, size | 106 of 106 | 103 | 13 | Mining & metals: 27, true 24 | 79 | 4 of 25 |
| Technologies | 119 of 485 | 38 | 7 | New car mileage, US: 12, true 12 | 89 | 2 of 7 |
| Things in American homes | 96 of 112 | 64 | 17 | Landline phone at home: 17, true 0 | 39 | 29 of 29 |
| World energy by source | 13 of 13 | 12 | 4 | Nuclear: 9, true 9 | 92 | 3 of 5 |
| Wealth of the richest 1% | 11 of 246 | 1 | 1 | France, richest 1%: 1, true 1 | too few | 2 of 2 |

States, lands, whole industries, technologies and sources of energy that fall do come back most of the time: the usual growth goes on. For things in homes and shares of industries the forecast comeback came no more often than a coin falls heads. What stands behind these numbers:
* **Homes:** 64 ended turns, but 26 of them are the landline (17) and the pay phone (9), and none of these came true. Without the two it was 25 of 38 (66 of 100).
* **Energy:** 9 of the 12 are nuclear power. Technologies: 38 turns of 7 lines. Whole output of lands: 32 of 5.
* **Countries:** the engine lets every falling country rise again (422 of 422 forecasts of states). So the 89 of 100 do not say that it sees which ones will. They only say how often falling countries came back.
* Where the forecast first falls and only then rises, it was right about the rise in 22 of 100 cases (27 cases, homes) and 28 of 100 (97, shares of industries).

**What are the numbers worth after the lowest point?** The engine's forecasts that turn round, beyond their lowest point, beside all other forecasts of the group:

| group | inside the wide range, of 100 | all others | middle miss at ten years | all others | cases |
|---|---|---|---|---|---|
| States, output per person | 76 | 80 | 18.0% | 15.7% | 3333 |
| Lands, output per person | 89 | 76 | 12.8% | 15.9% | 887 |
| States, whole output | 80 | 90 | 15.7% | 14.7% | 1300 |
| Lands, whole output | 90 | 89 | 19.1% | 14.7% | 285 |
| Industries, share of the economy | 79 | 82 | 14.8% | 10.5% | 940 |
| Industries, size | 85 | 83 | 22.8% | 12.9% | 695 |
| Technologies | 97 | 76 | 16.3% | 44.6% | 288 |
| Things in American homes | 73 | 87 | 8.5 points | 2.7 points | 299 |

For homes the numbers after the lowest point are three times as far off as elsewhere. That is why the file leaves them out. (Before falling things had ranges of their own, the range held only 58 of 100 there.) For shares of industries the range holds nearly as well as elsewhere; only the turn is a coin toss. Whole industries miss more on such turns, too, but they do come back often enough to go without a mark.

**The mark `turns: true`.** Homes: every forecast that turns has it, as in the second round, which also leaves the numbers out. All other groups: the mark goes by what was known in the starting year. It is given if by then fewer than two in three of the ended turns of the group had come true, or fewer than ten had ended. For instance 15 states have it in 1990, when only 60 of 100 had come true, and none in 2020 (85 of 100).

**How the app should show it.** Homes: the line and the range end where the numbers end, and in place of the next number stands "Too hard to say. It was falling, and our rule cannot tell a dip from the end." All other lines with a mark: the wide range stays, for it held. The middle line stops at its lowest point (the smallest of today's number and the list `mid`). In place of the number stands: "It was falling. That it comes back is far from sure." For shares of industries today that means: about one time in two. "Too few such cases have ended to tell" would be wrong for 34 of the 53 marks on other lines, those of 1980 to 1995: there enough had ended, but too few had come true. The sentence of `says` stays away there, too, for it often begins with "Up". Marked forecasts stay out of headlines, sums and lists of what will grow most. All others are shown as before.

Marked today: Utilities, Insurance, Education (private), Other services, Computers & chips, Cable or satellite TV subscription, Twitter (X) users.

## 3.7 The file for the app

`predict.json` is that of the second round (`../laws/predict.json`) with three additions:
* The mark `turns: true` stands on 117 forecasts: the 29 on homes as before, 35 on shares of industries, and 53 on others (states, lands, whole industries, technologies, energy, wealth), all of them made in years when too few such turns had ended or had come true.
* The sentence `words.turns`, which explains the mark. It had begun with "Homes only", and that would be wrong now. The app's own script (`../app/finish.py`) reads two numbers out of it, so the words "of 100 for things in homes" and "of 100 for shares of industries" must stay.
* The sentence `words.known`, which was missing: what the field `known` means, and from where `why` counts then.

Nothing else differs. Without these three the file is the old one to the last byte; `hand_over.py` checks it each time, and `check.py` again.

**If an average ever speaks**, not only numbers must change. Its cause "its own pace" would then carry three quarters of the forecast. The app's words for that cause ("It grew faster than most, and that lasts a while") would be wrong; it would have to say "It has been growing" or "It has been shrinking". The parts are ready in `average.py` and add up.

## 3.8 The checks

* **No peeking:** 68,790,098 numbers are the same when the files end in the year of the forecast, 33,013,710 of them of the average, its ranges, its parts and the variants. All 3,654 forecasts of the handed-over file are among them, all 117 marks, and the counts behind the marks of every year. Three leaks were planted and found: weights learned from the whole file, ranges from the misses of the whole file, and marks given by the record of the whole file. The third is how the marks were first made; it shows in 15 of the 16 years.
* **A second program** (`second.py`), written from the words of the plan and of `../METHOD.md` without sharing code, gives the same 81,203 averages (five groups), 4,888 ranges of some years, and all numbers of the five questions for four groups. It does not count ranges that are borrowed from nearer distances.
* **A third** (`recount.py`), written by the critic from the raw files, gives the same 241,052 averages, the same 163,062 scored forecasts, and all numbers of the five questions for all 13 groups.
* **The engine beside the average is the one of the second round:** its programs are used from its own folder, no copy is left, and all its scores in `average.json` equal those of its `results.json`.

# Part 4. What is still blind

* **"Not proven" is not "worse".** For output per person of states and lands the average may well be better. With four or five separate stretches of time since 1950 the test can only see large gains.
* **But its small lead there is old.** It comes from forecasts made before 1990, most likely because growth slowed down in those years and caution paid. Among those made since 1990 the average missed more than the engine: by 8.5% for states and 4.5% for lands, 1 to 10 years ahead (not proven either).
* **Does the "no" hang on how the plan was read?** Asked afterwards in eight other ways (stretches of 10 or 20 years, all distances in one pot, misses in %, only starts since 1970 or 1990, only 5 to 10 years, only 10 years; `more.py`): question 1 gets a yes in at most 1 of 13 groups, never the 9 that were needed.
* **Far ahead the average may be the better guide.** For 15 to 25 years it misses less in 6 of 13 groups. Only for homes is the whole range above nought there: +8.5 (+4.0 to +13.1)*. But that is thin. Without the washing machine it is +4.6 (-7.1 to +16.2), and with stretches of 15 years +8.5 (-3.4 to +20.4). And the far lead is mostly old: for forecasts that began before 1970, from 1970 to 1989 and since 1990 it is +9.6, +15.2 and -2.2 for states, and +66.5, +33.3 and +14.0 for energy. The plan asked for proof at 1 to 10 years, so this decides nothing.
* **The groups are not 13 separate witnesses.** Lands are mostly states, whole output is people times output, billionaires are two lines.
* **The test was not blind.** The first round had tried an average of three on the same data, and it looked good for output per person. The plan was written with that in mind. If that helped anybody, it helped the average; it failed all the same.
* **Shares do not add up.** The average of all shares of industries makes up to 8% more than the whole at 25 years (2.4% from today). The plan did not say what to do about it. Stretched back to the whole, it does a little worse (-1.0 in place of -0.7 for 1 to 10 years, `more.py`), so no answer changes.
* **The mark has two pieces of hindsight left.** Its limits (two in three, at least ten) were chosen after the numbers were seen. And for homes the rule "every turn is marked, and the numbers are left out" was made after the landline had fooled the engine. Going by what was known at the time, 11 of the 29 marks on homes would not be there: by 2000, for instance, 86 of 100 turns in homes had come true. The mark changes no forecast and no score.
* **A mark says nothing about the others.** Some things in homes that stand a little below their peak are forecast to grow a lot: Snapchat from 25% to 71.4%, smart speakers from 35% to 80.5% in 2050. Their pace over the last five years is still up, so there is no mark. That may be just as wrong.
* **What an average cannot give:** it knows no rival, no price and no turn. All four voices look at the same past.

# Part 5. What the critic found, and what the repair changed

The critic could not break the test itself. His own programs, written from the raw files, gave the same averages, misses and answers for all 13 groups, and he found no peeking in any number, also with files that end in eight years I had not tried. He wrote the engine's own rule anew, too, from the words of `METHOD.md`, for all groups but homes, and reports the same forecasts. But he found 14 faults around the test. I checked each of them with my own programs. All 14 were true.

| | what was wrong | what was mended, and what changed |
|---|---|---|
| 1 | The engine for homes changed while this round was running: the second round had a critic, too, and mended what he found (counts that were filled in later had been scored; ranges for falling things were far too narrow). | Its finished folder was taken over at 04:12 and everything was run again. No copy is kept any more. Only homes moved: the gain for 1 to 10 years is +0.5 (-6.3 to +7.3) instead of +0.3 (-6.8 to +7.4), for 15 to 25 years +8.5 (+4.0 to +13.1)* instead of +8.6 (+6.5 to +10.7)*. No answer changed. |
| 2 | "The parts add up to the whole change" was not true for forecasts that start from an older number: in 57 of 91 the causes did not add up. The worst was the speed of home internet from 2025: the forecast says +2,989%, the causes made +1,577%. The fault was already in the first engine: the causes were read at ten years after the older number, the forecast is shown at ten years after the starting year. | One line in `cast_list`, in the programs of both rounds. No forecast, no range and no score moved; only the causes of these forecasts did. The checks had known of the gap and skipped it. Now they skip nothing. `words.known` says from where the causes count. |
| 3 | The marks on old forecasts were given by today's record. So a mark of 1980 knew what came later, though the file says that no forecast has seen its future. | The mark goes by the record of the starting year, and `test_no_peek.py` proves it year by year. Outside homes 7 old marks went and 50 new ones came. The old way is now planted in that test as a leak, and found. |
| 4 | `PREDICTION.md` had lost a confession of the first round: the rule for the ranges was changed after the first scores. | It is back, with the numbers of the rule as first planned. |
| 5 | The log shows the range for 1 to 25 years only where the average is ahead, and the text said "proven only for people". | 3.1 has every range. For 1 to 25 years the average is worse for whole output, too, and the text now says how thin a range from three stretches is. |
| 6 | "The whole range above nought" for homes at 15 to 25 years stood there without a warning. | Part 4 says that it falls without the washing machine and with shorter stretches, and that the far lead of states and energy is mostly from before 1990. |
| 7 | "39 of 100 came true" hid that the landline and the pay phone alone make 26 of the 64 cases. | 3.6 gives the lines behind every count. |
| 8 | For Venezuela I had written that the engine was right about such turns 9 times in 10. For Venezuela itself it was 14 of 32. | Said in 3.6, and also that the engine lets every falling country rise. |
| 9 | "Too far to say" was right for homes and too strong for shares of industries, whose range holds after the lowest point. | The advice for the app now keeps the range there and leaves out only the line. |
| 10 | `words.turns` said that countries and lands carry no mark. Japan's people from 2020 did. And it did not say that "came true" means higher by however little. | Written again. |
| 11 | The headline of `PREDICTION.md` left out the two groups on fortunes, one of them with the largest misses of all. | They are in it. |
| 12 | "74 forecasts of this kind" were not all on homes and shares, and "proven in 10 of 13 groups" did not say how far ahead. | Both say it now. |
| 13 | Forecasts without a range were left out of "inside" without a word. | One sentence in 3.2. |
| 14 | The text did not say what the second program does not count. | 3.8 says it, and the critic's own count was taken over as a third program. |

**For whoever copied `predict.json` before 04:12: take the new file as a whole.** The second round's repair came in with it. Forecasts and ranges moved in homes only (289 forecasts; in 29 of them numbers are empty now, null). But also different are the causes of 74 forecasts with `known`, 57 marks, the sentences `says` of 304 of the 326 lines, the scores of homes, the numbers and words of the nine laws, six of the ten examples, and ten texts in `words`, five of them new.
