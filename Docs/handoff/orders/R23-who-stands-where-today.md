# R23: who stands where today

*27 December 2026. For `researcher`. Three tables of public facts about states, their leaders and large firms, from which the forecasts of [Tools/laws/today](../../../Tools/laws/today/) are made. Rules: [4-research.md](../4-research.md), section 1.*

**Only public facts about public offices.** Name, office, first day in it, year of birth, how the person came in, when the rules of the office end the time in it. Nothing about health, family or private life, no judgement of a person. Everything opened on a page, nothing from memory: what you remember may be out of date, a good deal changed in 2026.

**As it stood on 27 December 2026.** If something is announced for later (a chief leaves in March, an election is called), write it into `announced` with the day it was made public.

## A. States and their leaders: `Tools/laws/today/states.json`

**Which.** The twenty states with the most people, the twenty with the largest output at purchasing power (IMF, World Economic Outlook, newest edition), and Taiwan and the Netherlands. Write down both lists of twenty and what they give together.

One row for each:

| Field | |
| --- | --- |
| `id`, `name` | three-letter code, plain English name |
| `people` | million, 2026 (UN, newest edition; say which); `people_2031`: the UN's own middle, low and high (80 of 100) for 2031 if it can be had |
| `output_ppp`, `output_usd` | 2026, billion dollars (IMF); `growth`: real growth of output for each of the years 2016 to 2026 and the IMF's own forecast for 2027 and, if printed, 2031 |
| `rule` | the newest class by *Regimes of the World* (V-Dem): closed autocracy, electoral autocracy, electoral democracy, liberal democracy; and the year it is for. Beside it `democracy`: true if the last two classes |
| `leader` | who really holds the power of government (as the Archigos collection counts it: the president in a presidential state, the head of government in a parliamentary one, whoever rules in others; if it is disputed say so) |
| `office`, `since` | the office and the day the person took it (first day of the unbroken time in power, also if the title changed; then `note`) |
| `born` | year |
| `came` | `regular` (by the rules of the land), `irregular` (by force or against the rules), `foreign` |
| `before` | how often in power before this time |
| `next_election` | the next regular election in which this office is at stake: the day, or the last day by which it must be held; `what`: which election |
| `can_stand` | `yes`, `no` (a rule forbids another term: which), `unclear` |
| `ends` | if the rules end the time in office on a fixed day whatever happens: that day |
| `announced` | see above |

## B. Firms and their chiefs: `Tools/laws/today/firms.json`

**Which.** The forty most valuable firms in the app's own table (`Assets/Resources/Data/frontier/companies.json`, `value`, 21 December 2026), and those whose lead the register asks about (`hold.*` in `Tools/frontier/predict/register/2026-12.json`) and that are not among the forty.

| Field | |
| --- | --- |
| `id`, `name`, `value` | from the app's table |
| `sales` | the last five business years, each with the day the year ends, currency, and in billion dollars at the mean rate of that year; from the firm's own report. If the newest year is not out, the last four quarters with `sum_of_quarters: true` |
| `op` | what was left of the work itself (operating income), same years; for banks and insurers: net income, with `net: true` |
| `chief` | name, title, first day as chief executive, year of birth, `founder` (one of those who founded the firm, true or false). Two at the top: both |
| `chief_before` | first day and last day of the chief before, if easily had |
| `cik` | the number in the register of the US Securities and Exchange Commission, if it files there |
| `announced` | see above |

## C. Lists for counting: `Tools/laws/today/lists.json`

1. `ten`: the ten most valuable listed firms of the world at the end of each year, as far back as one source or two overlapping ones go (Wikipedia, "List of public corporations by market capitalization", with its own sources; Financial Times Global 500). Names as firms are called today, with `was` if they had another name; mergers noted.
2. `richest`: who stood first on the Forbes list of billionaires each year since 1987, and how many of each year's first ten were still among the first ten a year and five years later, if it can be counted from open lists.
3. `houses`: for each national election to the US House and to the US presidency since 1948: did the party of the president lose or win the presidency, how many House seats did it gain or lose. Counted from the Clerk of the House or the American Presidency Project.

## Good enough

Every field has a source and the day it was read (`sources` in the row, short). Files parse. A small script `Tools/laws/today/check.py` (yours) tells of gaps: rows without source, days in the wrong order, a chief who took office before birth. `thin`: what is weak or missing, one line each.

## Answer

*27 December 2026. Three helpers gathered, four others read a second time, and the owner's model set the UN's table beside all 29 states: they agree.*

**Made:** [states.json](../../../Tools/laws/today/states.json) (29 states), [firms.json](../../../Tools/laws/today/firms.json) (44 firms), [lists.json](../../../Tools/laws/today/lists.json) (31 lists of the ten most valuable firms, 40 of the ten richest, 40 elections), the last four quarters of every firm ([quarters-by-hand.json](../../../Tools/laws/today/data/quarters-by-hand.json) where no open filing exists), and three small programs that look for gaps (`check_states.py`, `check_firms.py`, `check_lists.py`).

**What the second readers found:**

- *States:* eleven rows mended, most of them days of elections that an encyclopaedia had guessed (Egypt, Congo, Turkey, Russia, Vietnam). Each leader and first day was set beside a second list; no change of 2026 was missed.
- *Firms:* the first helper's yearly figures came from a data house that sorts profits its own way. They are now the lines the firms print themselves. Ten starting values moved, the most at ICBC and Roche.
- *Lists:* BHP never stood fourth in 2012: both halves of the firm had been counted at the dearer price. In six of the twenty year ends a giant was missing (Google, Facebook, PetroChina), because the table counts only listed classes of shares. The ten richest of 1988 and 1989 had only five names each.

**What is weak:** first days and birth years rest mostly on encyclopaedias and one yearbook of leaders. SpaceX, OpenAI and ByteDance print little; part of their numbers are estimates by the press. Aramco's operating profit is worked back, not read. The richest of 1988, 1989 and 1992 to 1995 rest on one table each. Vietnam's rule on further terms is unclear.

**What was made of it:** 522 forecasts, locked the same day: [Tools/laws/today](../../../Tools/laws/today/README.md).
