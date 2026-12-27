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

## Answer

*(filled in when the work is done)*
