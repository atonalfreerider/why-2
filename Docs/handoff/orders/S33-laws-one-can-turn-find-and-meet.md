# S33: laws one can turn, find and meet

From track 1, 28 December 2026 · for track 2 · at work: part A in three pieces (matter, life, mind), part B when S32 is in

The owner's words of 27 December: "an actual workable model for predictive capabilities", and "at all points along the timeline, all of these equations should be well understood and defined and introduced". Found by the critic of 28 December: no law card lets one change a number; 136 of 255 laws are in no view's list and on no step; the search stands only in the present and finds 21 of 66 words of the owner's own message; hunter and hunted are drawn as one curve.

## A. The book (Python, `Tools/laws/`)

1. **One number to turn.** Where the picture of a law has a number that a reader would want to change, `@curve` gets `turn=` (see the head of `core.py`; examples: `kepler-newton` in `eras/planets.py`, `lotka-volterra` in `eras/ecology.py`). Rules:
   - it is a sign of the formula, or follows from one in a single step; never two at once;
   - four to nine values (best five or seven), in order, round, **all inside what the law holds for** (its `holds` and `breaks`); `start` is the value of the book's own case, and with it the picture is the one that is there now, to the last figure;
   - `tell` says the one forecast somebody would ask for (a time, a number of people, a share, a price), as words, number, unit; not the turned number over again; and it must differ from value to value;
   - `name` in plain words ("mass of the star", not "M"), `unit` a word or "";
   - the measured points belong to the start value and stay where they are.
   - Not every law has such a number. A law whose picture hardly changes, or whose turned number nobody could picture, goes without. Half to two thirds of the laws will have one.
2. **Two lines** where two things belong together and the law is about both (hunter and hunted, supply and demand, two rivals): `names`, `second`. Not for decoration.
3. **Search words.** Every law gets `"words": [...]` in its entry in `eras/<era>.json`, after `"title"`: three to eight words or short phrases that somebody would type who does not know our name for it: the technical name, the everyday word, the thing it is about ("bees", "queen", "drone"). Singular and plural where both are natural. Not what stands in `name`, `title` or `who` already. `python3 Tools/laws/find.py --owner` shows which words of the owner's message still find nothing.
4. Look at **every** picture with `python3 Tools/laws/see.py OUT.png --turn --era ERA`: lines apart, none flat on the edge, the start line with nearly half of the height, the values readable, the forecast in words true. `python3 Tools/laws/check.py ERA --all` must pass.

## B. The app (C#), once the drawing of S32 is in

1. **The card**: under the picture one row: the name of the number, its value, a bar to drag (and the keys ‹ ›); the line moves with it in a quarter of a second, the plain line stays behind it faint, the measured stones fade while the value is not theirs, and one sentence says what the law foretells now. A second line has its name at its end.
2. **The column** "5 rules at work here": at its foot "all 57 of this time ›", which opens the list of all laws of these times (`times` in laws.json), under the names of the times, each with its short formula; a click opens the card. In every view, upright too.
3. **The search** answers in every view of the clock, not only in the present, and knows the search words.

## Not wanted

Knobs for their own sake; a number outside what the law holds for; colour; a second row of buttons.

## Answer
