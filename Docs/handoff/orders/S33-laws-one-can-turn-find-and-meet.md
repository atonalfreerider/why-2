# S33: laws one can turn, find and meet

From track 1, 28 December 2026 · for track 2 · part A done (merged on 28 December), part B at work

The owner's words of 27 December: "an actual workable model for predictive capabilities", and "at all points along the timeline, all of these equations should be well understood and defined and introduced". Found by the critic of 28 December: no law card lets one change a number; 136 of 255 laws are in no view's list and on no step; the search stands only in the present and finds 21 of 66 words of the owner's own message; hunter and hunted are drawn as one curve.

## A. The book (Python, `Tools/laws/`)

1. **One number to turn.** Where the picture of a law has a number that a reader would want to change, `@curve` gets `turn=` (see the head of `core.py`; examples: `kepler-newton` in `eras/planets.py`, `lotka-volterra` in `eras/ecology.py`). Rules:
   - it is a sign of the formula, or follows from one in a single step; never two at once;
   - four to nine values (best five or seven), in order, round, **all inside what the law holds for** (its `holds` and `breaks`); `start` is the value of the book's own case, and with it the picture is the one that is there now, to the last figure;
   - `tell` says the one forecast somebody would ask for (a time, a number of people, a share, a price), as words, number, unit; not the turned number over again; and it must differ from value to value;
   - `name` in plain words ("mass of the star", not "M"), `unit` a word or "";
   - the measured points belong to the start value and stay where they are. Where the number is a constant of the law and no circumstance, `SEEK` in `shown.py` names the law: there one looks for the value that fits.
   - Not every law has such a number. A law whose picture hardly changes, or whose turned number nobody could picture, goes without. Half to two thirds of the laws will have one.
2. **Two lines** where two things belong together and the law is about both (hunter and hunted, supply and demand, two rivals): `names`, `second`. Not for decoration.
3. **Search words.** Every law gets `"words": [...]` in its entry in `eras/<era>.json`, after `"title"`: three to eight words or short phrases that somebody would type who does not know our name for it: the technical name, the everyday word, the thing it is about ("bees", "queen", "drone"). Singular and plural where both are natural. Not what stands in `name`, `title` or `who` already. `python3 Tools/laws/find.py --owner` shows which words of the owner's message still find nothing.
4. Look at **every** picture with `python3 Tools/laws/see.py OUT.png --turn --era ERA`: lines apart, none flat on the edge, the start line with nearly half of the height, the values readable, the forecast in words true. `python3 Tools/laws/check.py ERA --all` must pass.

## B. The app (C#): decided on 28 December 2026

The book is written (`Assets/Resources/Data/laws/laws.json`): 162 laws have `curve.turn` = `name`, `unit`, `values[]` (as text, four to seven), `start` (index of the book's own case), `what`, `says[]`, `lines[][]`, sometimes `seconds[][]`, sometimes `seek: true`; 20 laws have `curve.second` and `curve.names[2]`; every law has `words[]`; at the top level `times` names for each view the times whose laws rule there. Lines may start late or end early where they leave the picture. Files: `Laws/LawBook.cs, LawPlot.cs, LawCard.cs, LawColumn.cs, LawSheet.cs`, `UI/Frontier/FrontierSearch.cs`, `Frontier/FrontierPicks.cs` (`FrontierSearchables`), and what these need. Not to be touched: `Laws/Months/`, `Frontier/Person/` (but for the word "today" of point 3), `Frontier/Chain/`, `Matter/`, the drawing of The rules.

### 1. The card: a number to turn

- Under the picture stands one group, as wide as the picture: at the left the `name` of the number, quiet; at the right its value with `unit`, bright. Below it a row of cut plates, one for each value, together as wide as the picture, about 10 high, with a hit height of at least 32. The chosen one is white, the others dark steel, and the book's own value has a small notch under it, so that one finds back. Below that one sentence: `what` quiet, then `says[i]` bright.
- Click on a plate, drag across them, or the keys ← → while the card is open and nobody is typing (look first what the arrows do there today: if they move a picture or the time, take `,` and `.` and say so in the help). One small turn, one sound rule: nothing else on the card moves, its height stays the same for every value (measure the longest sentence once).
- The line glides to its new place in a quarter of a second (both lines laid on the same steps across; where one of them has no line there, it fades). The plain line stays behind it, thin and at a third of its light, as long as another value is chosen.
- What was measured: with `seek` one looks for the value that fits, so the stones stay bright and the shade of the miss follows the turned line. Without it they belong to the book's own case: they fade to a quarter and the shade goes while another value is chosen.
- A second line is half as thick and greyer (0.62 of the light), has no shade, and both lines have their `names` at their ends inside the picture, never over a stone, a line or each other.
- When a card with such a number comes up for the first time since the start of the app, the line swings once to the next value and back, slowly (a second and a half in all), so that one sees that it can be turned. Never again after that, and not if somebody has turned one already.
- Every law starts at its own value whenever its card is opened.
- All white, grey and steel; no colour.
- Upright the same on the sheet from below; plates at least 40 high to the finger. If the sheet grows too tall, the picture gives way first (not below 96).
- Fault 50 of the walk: the arrow of an axis (`↑`, `→`) never stands alone on a line (a space that cannot break). A card one came to by "The same shape: …" names that shape first, then its own.

### 2. All laws of this time

- At the foot of the column "5 rules at work here" one more line: "all 57 of this time ›" (the number of laws in the times of this view). In views without a list of their own (The rules, Old clocks) nothing changes.
- It opens a list. Wide: a glass sheet at the right edge, as wide as a law's card, from under the buttons down to above the line of time; upright: the sheet from below that is there already (`LawSheet`). Under the plain name of each time stand its laws: the name at the left, its short equation at the right, as white as it is proven; laws that fell are the darkest. One line each, 40 high, wheel and drag, a soft end above and below. The laws of the column's own list have a small cut mark.
- Pointing lights the line up; a click opens the card (wide: in the list's place, and closing the card brings the list back where one had left it). Escape closes the list. It closes when the view changes.
- The picture steps aside for the list exactly as it does for a card.

### 3. The search, everywhere on the clock

- Today it stands only in the present. It shall stand in every view of the clock: wide as the field "Find anything  /" left of the buttons, no wider than there is room, and nowhere over a title; upright at the top of the sheet "Views" (look how the present does it upright today and do the same everywhere). The key `/` opens it. Not in "Economy" and "Your life".
- It finds, besides what it finds in the present today (lands, cities, people, firms, narrow places, coming events): all 255 laws by name, title, author and `words`; the 72 steps of the clock; the views; the famous lives. What needs the present leads there; a law opens its card in the view where one is (if that view cannot show a card, in one that rules it); a step leads to its view and shows its card; a famous life to its place.
- How well a word fits: the whole name, then a whole word of the name, then the beginning of a word of the name, then a whole search word, then the beginning of one, then a part. Hyphens count as blanks, accents and capitals do not count, a plural finds its singular ("monopolies", "salaries", "bees"). Among equals: people and trades, then lands and firms, then laws and steps, then the rest ("Deep moat: …" last); among laws the better proven first.
- So "nurse" finds the nurse first (fault 11), "war" finds wars and not warm things, "Newton" the life and his laws, "TSMC" the firm, "pH" the two laws on sourness.
- The note at the right of a hit says what it is ("law", "moment", "a person today", "firm", "land", "view", "life"). In a past year of the Tree a person is "a person today", "today" stands under the name when it opens, and Escape leads back to the year one came from (fault 5).
- Nothing found: "Nothing here by that name".
- A test in `Assets/Scripts/Editor/Tests/` runs without the app's screen: the finding is a class of its own that takes entries and a word and gives the order. It checks the examples above and that every word of the owner's list (`OWNER` in `Tools/laws/find.py`, copied into the test) finds something, but for "replicating molecules" and "deep ocean vent".

### 4. How to see it

Words for the pictures (`Tools/look/README.md`): `lawcard=ID`, `turn=2` (new: the value with that index), `lawall=1` (new: the list open), `find=war` (new: the box open with that word typed). Laws worth looking at: kepler-newton, lotka-volterra (two lines, seven waves), kleiber (24 stones, seek), rotation-curve (seek, start at 0), hidden-knowledge (longest name, a step), koomey (longest sentence), nash (two lines, both turn), learning-curve, epidemic, disk-spin. Wide 1920x1080 and 1280x720, upright 1080x2160 and 1080x1920; the card also in the present and in The rules.

## Not wanted

Knobs for their own sake; a number outside what the law holds for; colour; a second row of buttons.

## Answer

Part B built on 28 December 2026: a law with a number is turned on its card by a row of cut plates (keys "," and ".", as the arrows already move time), and what rules here ends in the list of all laws of the time. One search, its finder a class of its own with a test, stands on every view of the clock and of the present; the picture words turn=, lawall= and find= are in Docs/FRONTIER.md, as Tools/look/README.md does not exist.

### After two readers (28 December 2026, evening)

Two people who had not built it looked at part B, one at the pictures, one at the code. Each finding was looked at in the app first; most were true. What is different now:

- **The card.** Under the ends of the row stand the smallest and the largest value. The one swing goes through a real turn: plate, line, value and sentence move together. A name goes with the end of its own line. A wave goes and comes instead of passing through a flat shape that means nothing. Where room is short, the picture gives way first (to 96), then the formula (to 56), then the air between them, and last the formula once more (to 40): so the number, its plates and what the law then says stand in sight together for all 162 laws at the four sizes, but for two in "What next" at 1080x1920. Upright the card ends over what stands at the foot of the screen, also after "Go there" from the present. In the present neither card nor list cuts a word of the heading in two: a row of small words there is left free or covered whole. The "kind" of a law is told by what is alike ("growth slows as room, food or buyers run out") and no longer by a title said twice.
- **The numbers one turns.** 30 of the 162 are worded anew: the answer lies inside the picture and in the unit of its axis, a single one is "1 Sun", and what came true is told as "(in truth: 336 billion)". 17 pictures have another axis: counts of a hundred instead of shares, °C instead of kelvin, from 0 where the line would leave the picture. No law and no measured number changed. `export.py` turns the shares into counts (`AXIS_TIMES`) and writes the unit of a single one (`one`).
- **The list.** "All 30 rules of this time". An equation stands whole or not at all: beside its name; where there is no room, wide while one points at the line, upright, where nothing can be pointed at, always under the name, with air before the next one. What rules in a view from another time stands at the end under that time, so that nothing of the column is missing. The way there is fixed at the foot of the upright sheet, and in a flat column it stands in the row of the head.
- **"5 rules at work here"** is back in "Where". Where the column finds no room, the line opens the list instead.
- **The search.** On the clock come views, moments, lives and laws first, then who and what there is today; in the present the other way round. Half words count only from their beginning. A hit tells the word it was found by ("law · bees") and what it is ("a life, 1770"). The hits lie over every card.
- **The mark "… began to rule here"** stands inside the ring, where it lies on no name, and comes once what stood there has gone. Where the edge of the screen leaves it no room there (upright, by the Big Bang), it stands on the other side of its point, on a soft dark; where the card covers its point or there is no room by it, it stays away. The note that passes with the light keeps off the mark, the years and the formulas by the ring, or waits unseen; so a formula there no longer fades each time a note passes.

Left as it is: the way back from the nurse of today to 1900 (half a second of dark and three headlines one after another; `Frontier/Chain/` and `Frontier/Person/` were not to be touched), the headline "Sun by 2035" (the names belong to the forecasts), and the names of The rules under a card (its drawing was not to be touched).
