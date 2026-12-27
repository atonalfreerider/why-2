# R24: does the calendar of elections help to foretell leaders?

*27 December 2026, written and committed before any data was fetched. For `coder`. An addition to the clock experiments ([PLAN.md](../../../Tools/laws/clock/PLAN.md)), because the forecasts from today need it: it is better to know when a leader must face the voters than only how long leaders like this one lasted.*

**Question.** On 1 January 1960, 1965, ... 2015: is each leader of a state still in office one, two and four years later?

**Who.** All leaders in the Archigos collection (4.1) in office that day, whose end is known or who were still there at its last day (31 December 2015; a horizon that goes beyond it falls out).

**Laws.** Everything is learned from what was known before the clock: the leaders in office on 1 January of every year from 1946 to the clock, with what had become of them by the clock.

1. `everybody`: the share of all leaders that stayed that long. The simple guess.
2. `by-rules`: democracies and others apart (Boix, Miller and Rosato, the year before), each in three classes of years in office (under 2, 2 to 5, over 5): the share of each class that stayed.
3. `calendar`: two numbers for democracies and two for the others.
   - `s`: the share of leaders who were still in office six months after a **regular** election in which their office was at stake (NELDA: `nelda20` yes; regular: `nelda1` no question about its being held off, `nelda6` not early, or the nearest that the code book gives);
   - `a`: the yearly rate at which leaders went at any other time.
   - An election is **expected** at the clock on the day of the last such election plus the usual gap of that land (the middle gap between its regular elections so far, in full years; at least two gaps, else four years for democracies and five for others). What really came later may not be used.
   - Chance to stay for t years = e^(-a·t') · s^(number of expected elections within t), t' = the time outside the six months after them.
   - No election known in the last ten years: only `a`, learned from such leaders alone.
4. `both`: the mean of the logarithms of the odds of 2 and 3.

**Score.** Mean squared miss of the chance (Brier) over all leaders, clocks and distances, against `everybody`. Range: leaders drawn anew 2,000 times (a leader with all its rows).

**It stands (Q11)** if `calendar` or `both` misses at most 97 of 100 of `by-rules` over the one- and two-year distances together, and is the better in 90 of 100 draws. My chance: 60 in 100. If it stands, the forecasts of leaders from today use the winner; if not, `by-rules`.

**What you make.** `Tools/laws/clock/calendar.py` (fetches nothing; reads an extract), `Tools/laws/clock/cases/fetch/calendar.py` (makes the extract), the extract itself in `Tools/laws/clock/cases/data/calendar.json` if the licences let us pass it on (Archigos and NELDA are research collections: if they say nothing clear, keep it in `~/.cache/why2-laws/raw/calendar/` and say so), and the result `Tools/laws/clock/calendar-result.json`. The Archigos and Boix tables may already lie in `~/.cache/why2-laws/raw/leaders` and `.../democracies`. Rules of [R21](R21-set-the-clock.md) apply: no tuning, changes written down before the score is seen.

`calendar.py` also gets a function `today(rows, on)` that takes rows of [states.json](R23-who-stands-where-today.md) (democracy, since, next_election, can_stand, ends) and gives the chance to be still in office at the end of 2027, 2028 and 2030, learned from all data to 2015. Where the rules of the office end it on a fixed day (`ends`), the chance after that day is the share of leaders under such a rule who stayed on beyond it (count it if NELDA or Archigos lets you, else 0.03 for democracies and 0.25 for others, marked `judged`). A leader who may not stand again: the expected election ends the time in office.

## Addition of 27 December 2026, 11:30: another source, written before any score

NELDA is handed out only through a form that a person fills in, so nobody here fetched it, and `calendar.py` waits for the owner. The same knowledge stands open in the **Database of Political Institutions 2023** (Inter-American Development Bank, CC BY 4.0): for each state and 1 January since 1975 the full years left in the chief's term (`yrcurnt`, 0 = a year of election), and the month of each election. No score of either way has been seen. What changes against the plan above:

- **Clocks:** 1 January of every year from 1980 to 2014 (the table starts in 1975, so there is less to learn from, and more clocks make up for it). One, two and four years ahead, to the last day of 2015.
- **Expected election:** the year of the clock + the years left, in the month of the last election that chose the chief; then again after one term of that land (1 + the most years left that were noted in the last ten years; four at the least noted).
- **`calendar`:** the chance to stay until T = e^(-a·t') × the product over the expected elections before T of (1 - (1 - s)·F(T - day)). New is F, the share of those who left within six months of an election that had left after so many days: a president who lost in November is still there at New Year. s, a and F are counted from the years before the clock only.
- **No years left noted** (no fixed term, or unknown): the yearly rate of such leaders alone.
- **Range:** states are drawn anew, not leaders, because the leaders of one state share its rules.
- **For information, without a verdict:** `by-term`, the counted share by democracy or not and years left (0, 1, 2, 3 and more, none).
- **It stands (Q11)** as above: `calendar` or `both` at most 97 of 100 of `by-rules` over one and two years together, and the better in 90 of 100 draws. My chance now: 65 in 100.
- **Who may not stand again:** the share that stayed on all the same is counted where the table says that no further term is allowed.
- **Program:** `Tools/laws/clock/terms.py`, extract `cases/data/terms.json` (only the columns on terms, CC BY); the spells of leaders stay in the cache.

## Answer

*27 December 2026.* Tried on 11,279 past cases, with the calendar worked out from an open table of terms, not from NELDA (its form asks for a person's name and purpose; the programs for it lie in the cache and were not run). **The calendar helps:** its miss is 93 of 100 of the law that knows only the kind of rule (between 91 and 94 in nineteen of twenty redrawings), in democracies 87, elsewhere 101, which is nothing. Later the same day two more facts were added (does the office have a fixed term, may the holder stand again), and the miss fell to 91 and 83; since the first score had been seen, that is a refinement and no second proof. Programs: [terms.py](../../../Tools/laws/clock/terms.py), [heads.py](../../../Tools/laws/today/heads.py).
