# S36: what is praised, and what holds

From track 1, 28 December 2026 · for track 2 · to be built when S34 is in (it uses the frame of "Six months")

The owner's words of 28 December: "I want the best hypotheses that have been created by business professionals, academics, researchers that would suggest corporate competitiveness, state competitiveness, and then individual competitiveness, and what are the best practices for success in a changing environment." And: "pull thought leadership, especially people who have had an accurate record of predicting the future".

Both were gathered, read twice and graded by their tests: `Tools/laws/wins/data/ideas.json` (ideas on why firms, states and persons win) and `Tools/laws/now/data/forecasters.json` (59 forecasters with counted records). The picture's data: `Assets/Resources/Data/laws/wins.json`, written by `Tools/laws/wins/export.py`. No number and no name is typed into C#.

One new picture under "What next", called **What holds**, right after "Six months" (word for the pictures: `mode=next tab=wins`; a tile among the views; its words in the search). Heading: "What is praised, and what holds." The row below it: **At a glance · States · Firms · Persons · In times of change · Who was right**.

## 1. At a glance: a sieve

- From left to right four rooms, parted by three gates of cut stone standing upright across the way, as thin and dark as the frames of the other pictures. Over each room one quiet word: "fell" · "weak so far" · "holds in part" · "well tested".
- In height three floors of dark steel: States above, Firms, Persons below (height is hierarchy), their names at the left.
- Every idea is one thin cut plate, standing on its floor like a book on a shelf, in the room of its grade. The fallen lie broken at the foot of the first gate. Those that are weak so far lean. The well tested stand upright and close. The whiter, the better tested: 0.98, 0.66, 0.40, 0.24 of the light. No other colour.
- At the right end, beyond the last gate, one blue head in profile looks at what has come through (the head of "Six months", not a new one). Now and then a light runs from a well tested plate to its eye.
- Fourteen names, marked `first` in the data: eight that hold, six that everybody knows and that fell. Each stands at its plate or has a hairline to it. All others get their name when one points at them.
- The point one must grasp in three seconds: much is praised, little gets through, and some of the best loved lie on the floor.
- Upright: the rooms stand one over the other, the well tested on top beside the head, the fallen at the foot; in each room three short rows.

## 2. States, Firms, Persons

One row for each idea, as in the groups of "Six months": the name at the left, as white as it is tested; then its tests, one small cut plate each in the order of their years, white where the test speaks for the idea, half dark where it is mixed, dark where it speaks against; at the right the word of the grade. Best tested first. Fourteen rows at a time, "more ›" for the next.

## 3. In times of change

The answer to the owner's question. Only ideas that are well tested or hold in part, and that do so also, or most, while techniques, markets and rules change (`change` in the data gives the order: by grade, then by how many more tests speak for the idea than against it). Three blocks, firms, states and persons, with at most five rows each: the name, and beside it in one sentence what one would do by it (`do`). "more ›" brings the next. Below, quiet: "When an idea holds was judged ≈ by a reading model. Its tests were counted; how well it is tested was judged from them."

## 4. Who was right

One row for each forecaster: the short name at the left, as white as its record is good, and the record in one line (`line`). Blocks "good", "mixed", "poor", "not settled yet"; the good ones fill the first page. A click opens the card: every count with who counted it and against whom ("counted at home" where it is their own), then "What they say for the next half-year" with number, day and source. The poor ones have no statements; that is on purpose.

## 5. The card of an idea

The same glass card as in "Six months": name; who and when; the name people know it by; what it claims; "How well tested" with its tests (who, year, how many cases, what came out, a small plate for or against); "The best case against it"; "What one would do by it"; "When it holds"; "What the present change does to it"; "What to watch"; "Source ›". Empty parts are left out. Everything from the data, long texts scroll.

## Rules

`Docs/handoff/forms.md` and the design rules hold: no red or green here, blue only for the head, no gold; at most fourteen names at first; nothing thin that flickers; nothing stands still for ever; dark glass for what can be pressed; a name at its own thing. Plain words: nobody says p-value, meta-analysis or Brier. Every state can be left by Escape, by a click on the dark and by the close mark. It must fit into the row of pictures at 1280 wide and upright.

## Answer

Built on 28 December 2026: "What holds" stands after "Six months", with the sieve at first glance, the three groups in rows, "In times of change", "Who was right" and a card for each idea and each forecaster, wide, at 1280 and upright. Three ways of standing were tried; plates that show their broad side to the light from the left won over blades that face the viewer and over plates lit from the head's side. Two who had not built it looked at it the same day, and what lay in the picture was mended: upright a name no longer lies over the rows, the card leaves one room of the sieve instead of a stack of lines, no row is lost between two sheets, every row on a wide screen says what its idea claims, plates of one grade are equally light, the search finds an idea by who had it.

What was open, all of it words in the data, was mended the same day. It happens on the way out (`Tools/laws/wins/export.py`, `words.py`); the gathered files keep the words of those who counted:
- **The grades** are called "well tested", "holds in part", "weak so far" (few tests, or tests that point both ways) and "tested, and it fell". The old word for the third was "hardly tested", though 23 of its 42 ideas have five tests or more.
- **Our own counts of states** all read alike: what grew faster where, whether that may be chance, how much of the differences in growth it accounts for, how near the guess came in later years. Codes of our own work, internal names of ideas and words like t, p, correlation and Brier are gone, and `export.py --check` fails if one comes back.
- **A number of a forecaster** says what it measures (`says_what`), and the line of the Superforecasters speaks of them and not of their whole project.
- **The names people know** ("five forces", "marshmallow test") stand on the card of 99 ideas (`known_as`), and the search finds them. Words that name its subject or something near it, and not the idea itself ("mergers and acquisitions", "regulatory capture"), serve the search only (`sought_as`).
- **"In times of change"** goes by grade, then by how many more tests speak for an idea than against it.
