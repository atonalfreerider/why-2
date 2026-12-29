# S38: "Six months" says its answer, shows the robots, and what is set for which day

*Track 1, 28 December 2026. Goes on from [S34](S34-the-next-six-months-in-the-app.md). A reader took the owner's words of 28 December one by one and looked for each in the app: the numbers were all there, but the picture did not say them, the work of hands was missing from it, and what is already set for a day of the half year stood nowhere.*

**What the owner asked.** "We are fully automating human labor in an intellectual and physical dimension." · "It would be useful to first have a very accurate picture of the current trend lines, and then to pull thought leadership […] project forward in time and see where we are going to go in the next 6 months."

**What stays as it is.** The forecasts are locked (`Tools/laws/now/LOCK`): no line gets a forecast that had none, no chance changes. Not locked are `export.py`, `words.py`, `dates.py`, `page.py`, `site.py`, `whose.py` and `RESULT.md`. The words are written: `words.TITLES`, `words.COUNTED`, `words.GROUPS` (new order) and `dates.py`. They are the content of this order; mend a word only where it does not fit, and say so.

## 1. Every page says its answer at its top

`words.TITLES` has a white sentence and a grey one for each page, and the numbers they rest on. `export.py` checks each number against the lines (`"now"`, `"middle"`, `"times"` = middle by now, `"year"` = the last count by the one a year before) and refuses to write the file if one lies outside; `--check` does the same. The two sentences go into `months.json` and the app shows them where "What runs, and what stands still." and the grey line stand now. "Trial numbers" stays where it is. The sentence on the tile under "Ways to see" stays.

At a glance the words "Jobs and electricity hardly move" have to be seen in the picture: the names of those two lines (`jobs_computer_services`, `us-electricity-generation`) read as brightly as the first ones.

## 2. A group "Robots": counted, nothing foretold

Ten lines in `words.COUNTED`, their counts in `data/P3.json`. They go into `months.json` with their points, `now`, `source`, `url`, and without `middle`, `half`, `eighty`; mark them (`"counted": true`). `MonthsBook` lets such a line through, everything else still needs its range.

- **The page "Robots"**: lanes as on the other pages, but all on one long axis from 2014 to today, for these counts are yearly. The road runs up to the thin blade of today, which stands nearly at the right edge. Right of it stand, where the other pages have the middle and the range, how many times as much it is as a year before ("× 1.09 in a year"; only where there is a count at least a year older than the last one; worked out on the last count, between two counts on a scale of tens) and grey: "nothing foretold". No loose shards, no frame, no head.
- `waymo_fleet` and `zipline` stand on the page "Wheels" among the others, at its end, on its own axis, also without loose shards and with the same two words.
- Large (`trend=…`) such a line has its road, its points, its card with the sentence, the source and "Only counted: nothing was foretold here." Nothing of what may come, no hollow marks.
- The road of a price that falls (`humanoid_cheapest`) runs down; that is right.

## 3. A page "Dates": what is set for which day

`dates.py` holds 78 dates (package, number in its list, day, name, made of, sentences, what of ours hangs on it) and the twelve that are named at rest. `export.py` takes day, certainty (`fixed`, `announced`, `expected`) and source from `data/P1.json` to `P4.json`, refuses to write if a day differs, and writes them into `months.json` (`dates`).

- **After "Prices", before "Yes or no", in the row of pages.** Settings for lists: `months=dates`, `date=P4-48`.
- **The picture.** Time runs from left to right, from today to 30 June 2027, one column for each week (27), under it the months; the blade of today at the left edge, a thin one at 30 June. Every date is one cut plate like those of "Yes or no", over its week, stacked upon each other, the earliest day of a week at the bottom. A fixed day lies tight; an announced one hangs a little loose; an expected one is loose and turned, as there. Colour by what it is made of (mind blue, matter red, money grey).
- **Names at rest**: the twelve of `NAMED`, on a wide screen above the piles with a hairline down to their plate, in up to three rows, none over another, the day in grey before the name ("25 April  France elects its president"). Pointing at any plate shows its name in the same way and dims the rest.
- **Upright**: the picture in the upper half, under it the twelve as a list, day grey, name white, each a target of at least 44 pt.
- **A press on a plate or a name**: a card as in the other pages: the name; the day in full and how sure it is ("The day is fixed." · "Announced; the day may move." · "Expected; no day is fixed.", `dates.SURE`); its sentences; **"What hangs on it"**: the question or the line named there, with its chance or with today and the middle, one press leads to it; the source, which opens its page. `‹` and `›` go to the date before and after.
- The search finds a date by its name (`FrontierSearch`), under the same heading as the lines and questions.
- The other way round, on the card of a line and of a question: "Set for it: 27 January, Microsoft and Meta report ›", at most two, the next ones first.

## 4. Yes or no

On a wide screen the chance stands over the words also at rest, not only while pointing.

## 5. Pages

`RESULT.md` (`page.py`): first, before "Misses first", the four speeds in one table and two sentences, as in [THEORY-4](../../theory/THEORY-4.md) part 11 ("Ability runs in months, money follows it, use takes years, and work as a whole does not show it yet."); after the lines a table "Machines that do the work of hands: counted, nothing foretold"; after the questions the dates by month, with how sure and the source. The web page (`site.py`, `Docs/theory/six-months/`): the eight robots as small roads under the lines, and a part "What is set for which day" with the plates by week and a list by month under it; same colours and words as in the app, light and dark, from 360 px width.

## Tests

`export.py --check`, `page.py --check`, `site.py --check`, the unit tests of `Months` with new ones (a counted line comes through and draws nothing of what may come; every date has its plate; no two names at rest on each other, wide and upright; a title whose number is wrong is refused), `look.py race`, the four suites. Pictures wide (1920x1080, 1600x900), upright (1080x1920, 1080x2160), on a phone's width; of every page, of five dates, of three counted lines large, of the way there and back (Escape, V, another view).

## What was built

All five parts, on 28 December 2026. Different from the order, or added:

- **A day that nobody has named is told in words.** Of the 78 dates 32 are fixed, 13 are announced for a day and 33 only expected; many of these said a day that only our own list had chosen. `dates.py` now has the words for 34 of them ("January", "about 24 February", "by 31 March", "not before 22 January", "February or March"), and they stand everywhere: over the plates, on the card, at the arrows, under "Set for it", in the search, in `RESULT.md` and on the web page. What is only an aim of its makers is "expected", no longer "announced".
- **"What hangs on it" is empty where nothing does.** The tariff on Chinese chips and the talks in Geneva decide none of our questions; that had been said, and it was not true.
- The search finds the 59 questions too, each by all its words, and leads from anywhere to its card.
- A number that lies just between two is rounded up from its own digits, the same in the app, on the page and in the table (45.55 is 45.6). The locked numbers did not change.

**Open.** Between two pages the grey line stands alone for a moment (small; seen). Upright at 1080 x 1920 the twelve named dates are a small wall of words (seen). At 1024 x 768 the search field covers "Views" (seen).
