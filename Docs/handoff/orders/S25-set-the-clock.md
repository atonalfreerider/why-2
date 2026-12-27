# S25: Set the clock, and who stays

*Order of 27 December 2026, for coders. The owner: "I still want to see very clear predictive experiments run if the time clock is set to various points in history and project forward in time, and then understand why certain prediction models would be better than others. And I would like this predictive model to apply to the current moment and attempt to predict into the future the course of individual actors, organizations, and states."* Rules: [S-common.md](S-common.md), language: [../forms.md](../forms.md), sketches: [all clocks](pictures/S25-clocks.jpg), [one clock](pictures/S25-one.jpg), [who stays](pictures/S25-stays.jpg).

**The thought.** 39 times the clock was set back, up to twelve laws spoke with what was known then, and what came was laid beside it ([Tools/laws/clock](../../../Tools/laws/clock/SCORES.md)). Two things are to be seen without reading: that red plates fall onto what came while blue ones hang at the simple guess; and, for one clock, which path was nearest and why. The same way of drawing then stands at today: heads that are as solid as their chance to stay.

Two new words at the end of the row under "What next": **Who stays** and **Old clocks**. Four packages: A first, B and C side by side, D last.

## A · The data

- `Tools/laws/clock/export.py` writes `Assets/Resources/Data/laws/clocks.json` from `scores.json`, `why.py`, [screen.py](../../../Tools/laws/clock/screen.py) (titles, kinds of picture, names of the laws) and `results.json` (made by `clock.py`, not in the repository: say so if it is missing, and write nothing). `--check` as with the other exporters.
  - every case: id, tier, name, title, moment, why, more, turned, verdict, ratio, winner, my own guess and how sure, laws with name, ratio and mean miss, forecasts counted, sources (what, source, url), note.
  - **line**: the known line (at most 80 points, thinned evenly), for every clock the paths of at most five laws (the best law, the best simple guess, "It stays as it is", then the next best) at every distance asked, what came at the same moments; axis texts at both ends; logarithms where the case counts in them. Paths and lines in 0..1, texts ready made (`screen.PICTURES`: how a value is said), so that the app does no arithmetic. A case of many lines (incomes, homes, prices, firms, margins, learning, weather) gives the typical line for each clock, by the rule in `screen.py`, never the best, and its name.
  - **pairs**: at most twelve things, the nearest and the farthest third of the misses mixed as they are in the whole (every n-th of the sorted list), each with what the best law said, what the best simple guess said, what was measured.
  - **share**: at most three groups by the class the best law uses (rich third and poor third; democracies and the rest; empires by age), said and came as whole plates of a hundred, and how many there were.
  - **miss**: for each distance the miss of at most four laws.
  - **What may not be passed on** (sources with "none stated" or NC in `scores.json`: sunspots, democracies, leaders, elections) goes in as own sums only: no single year, land or person.
- `Tools/laws/today/export.py` writes `Assets/Resources/Data/laws/today.json` from the locked `forecasts-2026-12.json`, only while the lock holds: `groups` (the three words, each with its own dates, from how many cases it is counted, how it did), `heads` (id, group, front, seat, name, office, since, size, `chance` for each date after today, `reader`: the word of the reading model for the same dates, `why`, `such`: one sentence for each date), `states` (people, growth, makes, voters, war) and `firms` (sales at two dates, what it keeps, place among the ten; ids are those of `companies.json`). All sentences are ready made.
- A second reader takes ten cases and ten heads and works them out anew from the sources of the export.

## B · Old clocks

- **All clocks** (sketch): the steel bar "as before" above, the white bar "what came" below, 39 plates between them in their tiers, sorted; loose steel marks from the bar down to every plate that got away from it. When the picture opens, all plates lie on the steel bar and fall, matter first, then life, then people; most of the blue ones stay hanging. Ten names; the others on the pointer. Sentence in the free space: *The nearer to us, the less our laws help.* Under each tier: "9 of 11 laws beat 'as before'" from the data.
- A click on a plate flies into **one clock** (sketch). The known line in cut planks of the tier, up to a curtain of steel; behind it loose planks: the nearest law bright, the rest dark. Then time runs by itself: what came grows on, plank by plank, solid; the paths that go astray darken as they lose touch; at the end the names stand at the right with their miss in plain words. Below: "Nearest: *name*." and the why. "More" folds out `more`, my guess before ("I had named: …, 75 in 100 sure"), the sources and the note.
- The time bar holds the clocks of the case (small dots; keys and drags as elsewhere): moving the curtain gives every law a new chance. Left and right lead to the neighbours in the order of the overview. Esc goes back.
- **Pairs**: for each thing two plates on one rail: measured (white edge) and said (tier), a loose dark one for the simple guess; the shorter the gap, the better. **Shares**: a hundred plates as a block for each group; those said to fall are loose, then time runs and those that fell drop out; the numbers "said 97, came 96". **Miss**: planks that climb with the distance, one row for each law.
- Nothing stands still: the curtain glints, the loose planks drift by a hair; the run repeats after a pause of ten seconds, or at a click on the curtain.

## C · Who stays

- **Heads** (sketch) from `Assets/Resources/Data/frontier/heads.json`, facet by facet: with a chance of 73 in 100, 73 of 100 facets sit in place; the others hang loose around it, drift outward and down, the smaller the farther. The same facets leave in the same order whenever one looks. **No portraits and no sex**: one neutral head for all, the middle between `man` and `woman` of the file point by point (all heads there have the same net), each cut a little differently by a seed from its `id`. The count knows the seat, not the person, and the picture must not say more than the count. Names below are offices (`seat`: "Leader of Brazil"), the person's name stands in the card.
- Three words above the row: **Leaders of states** (steel; the 14 largest states in front, the others in a dim row behind), **Chiefs of large firms** (blue), **The richest** (gold; still among the ten?).
- Time bar: the `dates` of the group (states: today, end of 2027, of 2028, of 2030; firms: today, end of 2027, of 2029; the richest: today, spring 2027, spring 2031). Moving it lets the facets go or return. Order: by chance at the last date, most solid first; it does not change while one moves the bar.
- Sentence under the title: *A head is as solid as its chance.* Then from how many cases it is counted, and "Locked on 27 December 2026. The date will tell."
- **Card** of a head: name, office, since when; the four chances; the class ("Voted out if the voters wish it. Has governed for two years. No vote before 2029."); what became of such cases ("Of 100 such, 29 were still there."); what is not known to the count (`never`); and, small, the word of the reading model beside it ("A reading model that knows the names says 62") with `readerIs` behind it.

## D · A firm's and a state's coming years

- In the futures picture of a firm ("Money › …", time bar in the future) and in the card of a state: the range of the locked forecast at one, three and five years as loose planks behind the solid ones (low, middle, high), the sentence with the range in plain numbers, "still among the ten most valuable: 71 in 100", and how such forecasts did ("of 100 such ranges, 74 held").
- Where the app has shown another number for the same thing until now (`FrontierFutures`, `Fate`), the locked one replaces it, or both say what they are. Name every such place in your report.

## Good enough

- A stranger who sees "All clocks" for ten seconds says something like "the laws work for physics and not for us". One who sees one clock says which path was right, and can give the reason in his own words.
- A stranger who sees the heads says "these are safe, these are on their way out" and does not name a real person from the shape.
- At most 14 names at first; no two touch; nothing cut off at 1280 × 720 and upright; four suites with 0 problems; `look.py race` without a new entry; 60 pictures a second.
- No number on the screen that is not in the data; ranges and chances are never shown without what they were counted from.
- Pictures for me: all clocks at the start and at the end, one clock of every kind (line, pairs, share, miss) in all three tiers, three heads views at all four dates, two cards, one firm, one state.
