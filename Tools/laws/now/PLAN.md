# The next six months: 1 January to 30 June 2027

*Track 1, 28 December 2026, a quarter to nine in the morning. Written, with the program [now.py](now.py), before I had read one of the lines that are being gathered for it (order [R28](../../../Docs/handoff/orders/R28-the-next-six-months.md)), and committed at once. What is changed later stands at the end, with the hour and the reason.*

**What the owner asked.** First a very accurate picture of where the lines stand. Then those whose forecasts have come true. Then forward: where are we in six months?

## 1. The lines

Whoever gathers does not forecast. Each line comes with the day a value is for and the day it was known. I give each line a **kind** and a **scale** from its name alone, before any score, in [kinds.json](kinds.json); a line that cannot be used is named there with the reason.

| Kind | What it is | Scale | The law I name for it, and why |
| --- | --- | --- | --- |
| `ability` | what the best machine can do, how much computing went into it | logarithm; the best so far | `usual`: many labs push at once, a single release says little, so the pace of three years knows more than that of the last months |
| `score` | the best mark on a test with a ceiling | log of done to not done; the best so far | `goes-on` |
| `cheaper` | the price of a thing that is learned to be made | logarithm | `usual` |
| `money` | sales, income, spending of firms | logarithm | `fades`: whoever has doubled cannot double for ever; growth in per cent falls as the thing grows |
| `use` | how many, or what share, use it | log of done to not done for shares, logarithm for heads | `fades` |
| `price` | what markets set every day: shares, oil, gold, currencies, interest on bonds | logarithm; plain for interest | `stays`: if one knew better, somebody would have bought already |
| `rate` | unemployment, price rises, growth, interest set by a bank | plain | `stays` |
| `count` | noisy counts by the month: job cuts, new firms, adverts | logarithm | `level`: the middle of the last twelve months |

## 2. Six laws, no more

`stays` (as it was last known) · `goes-on` (the pace of the last twelve months) · `half` (half that pace) · `fades` (that pace, which halves every twelve months) · `usual` (the middle of all paces between pairs of points in the last three years) · `level` (the middle of the last twelve months). No law has a number that is fitted by anybody. On 5,801 lines of thirteen kinds the laws with the fewest knobs foretold best ([RESULT.md](../clock/RESULT.md)); that is why there is nothing cleverer here.

## 3. Tried on yesterday first

The clock is set to the ends of December 2023, June 2024, December 2024, June 2025, December 2025 and June 2026, each time six months ahead, with nothing that became known later. For the last of them the truth is the newest value there is, if it lies at least three months after the clock. A miss is measured in the line's own usual half-year step (for a shorter time in as much less as the root of time says), at most five steps are counted.

**Who speaks for a line today:** the law I named for its kind, unless on the *other* lines of that kind another law missed by at least 10 in 100 less **and** was nearer in at least four of the six clocks (or two thirds, if there are fewer). Kinds with fewer than four other lines keep the named law.

**Ranges.** From the misses of the law that speaks: the line's own, drawn toward those of its kind (as if three more had been seen). They are widened by one factor until 80 of 100 truths at past clocks lie inside the range that was made without the line itself.

| | Question | It stands if | My chance |
| --- | --- | --- | --- |
| N1 | Are my names for the kinds worth anything? | over all lines and clocks the named laws miss at most 95 of 100 of the better of `stays` and `goes-on` | 45 |
| N2 | Does what machines can do go on at its usual pace? | in `ability`, `usual` misses at most 75 of 100 of `stays`, and it was not too high on average by more than half a step | 65 |
| N3 | Are the ranges honest? | those made on 30 June 2026 hold between 70 and 90 of 100 of what is known today | 55 |

**What spoils this test, and I cannot mend it.** The lines were picked today, because people speak of them; people speak of what has grown. So "it goes on" looks better at past clocks than it was for somebody who stood there. I say this wherever the numbers are shown, print the result for lines that already had a year of points at the end of 2023 apart, and expect to be a little too high in 2027.

## 4. Questions with yes or no

Forty to sixty, written after the lines are read, before any chance is worked out, each with the place where its truth will stand and a rule for odd cases ([questions.py](questions.py)). The chance comes

- from the line, if there is one: the share of its range beyond the mark;
- else from a counted share: how often such a thing happened in half a year before;
- **where real money is staked on it** (Polymarket, Kalshi, futures) or somebody with a counted good record has spoken: the mean of all in log odds, the market with weight 2, each such forecaster with 1, our own number with 1. Fixed here, because markets and the best forecasting groups have the longest good records and we have none on such questions.

What each said alone is locked too, so that at the end one sees who was worth listening to.

| | Question for July 2027 | It stands if | My chance |
| --- | --- | --- | --- |
| N4 | Was the mean of all better than our own number alone? | smaller mean squared miss over the questions both have answered | 70 |
| N5 | Were we too high on machines? | more than half of the `ability`, `score` and `use` lines end under our middle | 60 |

## 5. Locked

`forecasts-2027-06.json` with its fingerprint before 1 January 2027 is over, after a second reader has worked out ten lines and ten chances anew. It is never written again. In July and August 2027 [settle.py](settle.py) counts. No advice what to buy; no word on any person's health or death.

## Changes

All on 28 December 2026, before a value of any line had been seen by me.

1. **A quarter to nine.** Kinds and scales of the first two packages were given from the list of names, units and dates. Left out, each with its reason in [kinds.json](kinds.json): second countings of one thing, lines with fewer than five points, what firms say about their own future (it goes into the questions), the days between two releases (events, not a line).
2. A monthly line that swings with the seasons is turned into sums of twelve months or into per cent on a year before. The spending of the four largest builders is added up as one more line.
3. A line whose newest point is more than 270 days old serves the test at past clocks but gets no forecast.
4. **Ten minutes to nine.** The other two packages, in the same way. One kind more: `jobs`, how many work in a trade (logarithm; `fades`, because hiring and shrinking go in waves of years). Lines that are counted once a year are shown but get no forecast: their next value says nothing about June 2027.

*From here on I had seen the newest values of many lines and what markets say today, in the reports of those who gathered and checked them. No score had been run and no chance worked out when any of this was written.*

5. **Between nine and half past nine.** The fifty-nine questions stand in [questions.py](questions.py), in eight groups. Their marks were set after the newest values were known, or they could not be set at all; each was put where I did not know the answer.
6. Where a question hangs on what a firm has promised, our own number is how often firms of its kind have kept dated promises: (kept + 1) of (counted + 2). They were counted in the order in which they were made, not picked (order [R29](../../../Docs/handoff/orders/R29-whose-word-came-true.md), [promises.json](data/promises.json)): Tesla 6 of 15, robots and lorries on the road 7 of 15. For shares that a firm wants to list nobody could be counted, so there only the market speaks. The groups are small and chosen by what could be read; they are no ranking of anybody.
7. Several markets on one question are first put together in log odds. Where there is only a price for later delivery (oil), its value is the middle and our own range its breadth. For a fall of shares by a fifth the market's word is what options cost: the chance to touch the mark at least once. For the American central bank I take the market's own chance, not an average of expected rates.
8. Our own number on the 29 leaders comes from the calendar of elections ([own.py](own.py)); for Nigeria and Russia, on which money is staked, together with what the market says. The mark of 27 was set before; I had seen its chance (18 in 100) when I left it there.
9. What is counted between two days (the quarters of NVIDIA, Micron and Broadcom end elsewhere) is read off the straight line between the two counts next to 30 June, on the line's own scale. A question for a nearer day has a narrower range, by the root of the time.
10. The second readers of the lines mended 91 rows and added 31 lines. These got their kinds from their nature, before any score. Values of single firms on the market are left out: this is no advice what to buy.
11. **Counts that changed on the way**, as the second readers named them. *Ended* lines serve the test up to their last day and get no forecast. *Bridged* lines: where somebody was counted both ways, the older values are moved by that difference (OSWorld 2.0 in September 2026: one model had 31 the old way and 44 the new; OSWorld in May 2026: two models). *Not bridged, because nobody was counted both ways:* the Remote Labor Index since the summer of 2026 lets machines work longer and with their makers' own tools, so a part of its rise since April is method; paying users of ChatGPT count the seats of firms since December; Upwork counts a firm it bought since January 2026; the American survey on firms has asked about "Super Intelligence, formerly AI" since late October 2026.
12. What the four builders spend is now what they *pay* (Microsoft without its leases). Since July 2026 Microsoft has let its buildings live longer in its books, so the older way of counting shows less than is built. Seen on the way: the sum falls from 209 to 203 billion dollars in the last quarter; the marks of the two questions stay.
13. A test with a ceiling that stands at 97 of 100 or more gets no forecast: there is nothing left to foretell. For the rides of Baidu, which stood still by order in the spring, there is none either; the fall stays in the test as a miss for whoever did not see it.
14. The price of memory has not been given as a figure since March 2026, only as a direction. The question on it gets a counted share instead: two quarters after one in which prices rose, they fell 2 times out of 8 since 2023.
15. **Half past nine. Whose forecasts have come true** was counted for 53 persons, groups, markets and simple methods (order R28, part F; [forecasters.json](data/forecasters.json)). Beside our own number speak only markets with real money and those whose count is graded good. Whoever is graded mixed or poor is listed there with the reason and does not speak here. If one names a middle but no chance, we lay our own breadth around it; a chance for a longer time is spread evenly over that time; a plain claim without a chance counts as often as that forecaster's claims have come true (Deloitte 71 of 100). What was worked out from their words stands with each of them in [others.json](others.json). Most of our questions are too narrow for anybody of them to have spoken on; that leaves five.
16. What Jev and I judge about each question is written down before the chances are worked out ([reader.json](reader.json)), locked beside them and never mixed in. I am a model of the firm that two of the questions are about and know nothing of its plans.
17. **A quarter to ten. All four packages of lines have been read a second time**, and stand in [data/](data) as they were left by the second readers ([collect.py](collect.py) brings them in). They added 37 lines more on work, wheels, prices and forecasts of others; 18 of them speak here, with kinds from their nature, before any score. The French election has been moved to 11 and 25 April.
    - *Prices.* The gatherers had read raw materials, bitcoin and the shares of chip makers from a page whose terms forbid copying, and some gas and food prices from a list with all rights reserved. Their place is taken by the World Bank's monthly prices (CC BY 4.0) and by the S&P 500 after Robert Shiller (public domain): averages of a month instead of closes; the close of 24 December 2026 stands at the end as a single fact, because a price is said to stay where it is *today*. For bitcoin and chip makers' shares I found no open history: here stand two single facts of each, the rest stays on the computer where the forecasts were made and can be read at its address. The dollar is now the central bank's broad index.
    - *Nothing at all.* In August 2025 no job was cut with AI as the reason. On a scale of ratios nothing has no place, so it counts as half of the smallest number the line has ever had.
18. **What the second readers warn of.** Official counts are today's, after revision; only about half of all points carry the day on which they became known, the others get the usual delay of their kind. So whoever stands at a past clock here knows a little more than anybody did then, and the test is a little too kind to every law alike. Many numbers of firms are floors ("more than"), so a part of their steps is rounding. Part of the rise of "AI" as the reason for cutting jobs may be a new label on an old thing.
19. **A quarter to ten. The first run.** The program stopped once, at a division by nought: a kind with one other line had no misses to learn from. For a kind with fewer than four other lines the misses of all lines now stand in, the same number as for the laws. Then: **N1 stands** (91 of 100 of the better plain guess; also 91 on the 39 lines that already had a year of points at the end of 2023). **N2 falls:** in `ability` the usual pace missed 174 of 100 of what standing still missed, and was too high by 1.26 steps. Eight cases were all there were, six of them the size of the largest training run; the long lists of what machines can do were worked out anew in November 2026, so nobody could have seen them at a past clock. **N3 stands:** the ranges made on 30 June 2026 held 81 of 100. The run is kept as it was printed in [first-run.txt](first-run.txt), with this state of the program.

*From here on the first scores and the first forecasts of the lines had been seen by me; still no chance of any question.*

20. **Ten minutes to ten. Ranges made in a second way.** The first ranges held as many as they should over all lines together, and still were of no use: of the fastest sixth of the lines they held 97 of 100, of the slowest 64. A miss was measured in a line's usual step, so whatever runs fast looked as unsure as it is fast: Anthropic's income by June 2027 "between 19 and 4,405 billion dollars". Two things were changed, each tried at past clocks, every line judged without itself.
    - On scales of ratios a step counts the less the larger it is: s / (1 + s / 0.35). The 0.35 was picked from six numbers on the same past cases; between 0.25 and 0.5 it makes no difference. The fastest sixth: 78 of 100, and half as broad.
    - A line's *own* earlier misses count as they were, no longer in steps. Tried only with misses from before each clock, that says more about what came than any of the three other ways I tried.
    
    Made in this way on 30 June 2026 the ranges would have held 82 of 100. N3 stays as it was judged, by the first way.
21. **Who speaks for a kind with too few lines** (`ability` and `cheaper`). The plan gave the word to the law I had named, `usual`. N2 has fallen, so it loses it. In its place speaks `fades`, which speaks for most of what grows and, over all lines, misses as little as any (1.54 steps, as `half`). By the first rule the longest task done half of the time would stand at 177 hours in June 2027 (now 102), the largest training run at 3.1·10^27 (now 1.2·10^27), a million pieces of an o1-like thought at 0.08 cents (now 2.8 cents). The settling of July 2027 looks at both.
22. A running total (miles driven, parcels brought, power of the halls) is never said to fall, nor tariffs below nothing. And no line may be surer than the past cases of its kind allow: (n + 1) of (n + 2). For the tests with a ceiling, of which there are fifteen cases, that is 16 of 17.
23. **Two minutes to ten. Who may speak beside us** ([whose.py](whose.py), [FORECASTERS.md](FORECASTERS.md)). The records of 59 forecasters were read a second time. Seventeen are graded good, and only they count, once each, where they have said something on one of our questions: the same five rows as before. FutureSearch and Sentinel, who speak of Anthropic's income and of OpenAI's listing, are graded mixed and stay out. Written before any chance was worked out.

*From here on I had seen the first chances of all questions ([RESULT.md](RESULT.md) says what changed by each mend). At two minutes past ten two second readers reported, who had not built anything here: one worked out ten lines and ten chances from this page alone, with a program of their own; the other read all programs, ranges and questions for faults. The first got N1 91 of 100, N3 80 of 100 and a fallen N2, as we had, and eight of ten middles the same; the other two are records, for which this page did not say from what day they count. What they found wrong is mended below. Where a mend moves a number by more than a hair, it is said.*

24. **Ten past ten. What this page left open**, and the program does so:
    - *The usual half-year step* of a line is the middle of up to eight half-year changes, each a quarter of a year later than the next, at least two. A line needs three points at a clock and five months for a pace.
    - `usual` needs four points and a year, else `goes-on` speaks; pairs closer than a quarter do not count; for records it is a line through all of them, not a pace from the last. If a pace cannot be named, `stays` speaks.
    - *A record stands until it is broken:* its pace and its forecast count from the day of the clock, not from the day it was set. At past clocks that missed less (0.36 against 0.47 steps on tests with a ceiling).
    - The root of the time for a nearer day counts from the newest count, for records from today. The ends of a range have the shape of Student's t with five degrees, set so that 80 of 100 lie inside. "Miss" in a range is the root of the mean square, cut at five steps. Options are read without drift.
    - *Days until a value is known, where nobody noted them:* day 1, week 10, two weeks 20, month 40, quarter 50, half-year 75, year 150. Lines counted by model, event or record get none: where the day is noted for such lines, the middle delay is nought. This matters for one choice: with thirty days, `goes-on` would speak for tests with a ceiling and say 86 instead of 82 of 100 remote projects.
25. **Mended in the program.**
    - A list of records stands only as long as somebody looks. METR counted its list last on 20 November; since then GPT-6.3 Astra and Claude Opus 5.6 have come out, and nobody has measured them there, so silence is not standing still. The line is carried on from that day. This moves the longest task from 102 to 146 hours in the middle, and the chance of two working weeks from 64 to 82 in 100. I had seen that when I decided it; the reason is the reader's and would hold the other way round.
    - A line's own misses over a shorter time count as less by the root of the time, as part 3 says; the program had taken them raw. Ten ranges get more than a tenth broader, none much narrower.
    - What stands in our files today is known today, whatever the usual delay says (it hid the newest count of eight lines).
    - A line too young for a usual step gets no forecast; the program had let four of them stand still without a word. A price older than 45 days gets none either: it is said to stay where it is today, and nobody knows where that is.
26. **Lines mended or taken out.** Out: the share of the ten largest firms (four points); the lag of open models (the same as China's on every day: one fact, counted twice). Test only: Google's share of code written by machines (five statements in changing words); the AI income of SpaceX (computing rented out, a firm bought, adverts: not one thing). America's debt is a running total. China's new solar plants are counted by twelve months; January and February, printed as one, are cut in half. The ten-year bond ends with the close of 24 December (5.04), like the other prices, not with the average of the month (4.98). 148 lines are left.
27. **Questions made sharp.** Sources that print one decimal or whole per cent make "4.5 or more" true from 4.45 on: the marks lie there now (eleven questions; five of them move by one to five in 100, the others by less). What a firm says now and then counts for the day itself, read off the straight line between two statements, also if the later one comes by 31 October 2027; before, a silence until 30 June would have meant no, and our chances were for the day itself. The rules of the markets were read in full and are followed to the letter (a ceasefire is general and holds for ten days; for Taiwan the beginning of an attack is enough). Cars "sold in China" were cars that makers in China sell, exports counted in. Which list, which set of tasks and which recipe counts is said with each question. Jev was asked again, with the new words.
28. **The counting of July.** It now has a fingerprint itself. N5 is counted as part 4 says; the program had turned it round for lines that are said to fall. For the ability and the price of machines the law that lost its word (`usual`) is locked beside the one that speaks, and both are counted. Each line says what is counted, how often, where, what changed on the way, and where others who can be heard say something else ([beside.json](beside.json)). The first count comes in August, the final one on 31 October 2027. N4 will rest on six questions only and can say little.
29. In change 21 the numbers in brackets with "now" are what the new rule says for June 2027, not today's values (40 hours, 9.4·10^26 steps, 5.5 cents).
30. **What we know to be weak and leave as it is,** because the plan has no better word for it: a year that begins with a jump is carried on as if it were a pace (Anthropic's income, the makers of memory, the price of a passed ARC puzzle, tests that began near nought); electric cars in America are said to fall because the year before held a rush; oil and the central bank's rate are said to stay, though the market itself expects them elsewhere (that stands beside them); the money into AI may come out larger than all venture money. The questions lean on each other (firms small and large, one week and two, more and less building), so 59 questions are fewer than 59 trials.
