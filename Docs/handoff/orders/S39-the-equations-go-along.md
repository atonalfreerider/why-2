# S39: the equations go along with the story

*Track 1, 28 December 2026. A reader took the owner's words of 27 December one by one and looked for each in the app. Behind a press nearly all of it is there; in the pictures it is hardly seen: the guided tour goes through 13.8 billion years and shows equations at one stop of 67, the ages of people show none at all, and at the very beginning, where the owner wanted them first, there are only dates.*

**What the owner asked.** "So at all points along the timeline, all of these equations should be well understood and defined and introduced into the causal representation." · "We then start with the most important equations at that moment in time. So for example, the strong force and the fundamental ion charges and how these equations make it so that the atoms of the universe don't rip apart at the very beginning." · "And then they persist as the underlying causal definition of the universe."

**What stays as it is.** One white E8 with equations only ([S32](S32-one-white-root-and-blades-that-turn-back.md)); at most fourteen names at first glance; no inner arcs; the spoken words of the tour (`text`) to the letter; no film, no sound.

**The choice of laws is made** and stands in the book the app reads (`Data/laws/laws.json`, written by `Tools/laws/export.py` from `Tools/laws/along.py`): `tour` (stop → law, 51 stops), `first` (moment of matter → law, 13), `over` (view → turning point and law). Each pair was judged by a second reader; what fell is left out on purpose. A stop or a moment without a law shows nothing.

## 1. In the guided tour: one line under the words

Under the text of a stop that has a law, above the buttons:

- a small grey word **"At work"**, then the law's plain name in white with "›", and under it, small, its typeset formula (the pictures of formulas that the cards use), left-aligned with the text, at most 26 px high at 1080p; if a formula is wider than the panel, it shrinks to fit, never under half that height; then only the name.
- It comes a breath after the stop has settled (about 1.5 s), softly, so that the words are read first, and it needs no voice.
- **A press opens the law's card** as the search does. The tour waits while the card is open and goes on where it was when it is closed. Escape closes the card first, and only a second one leaves the tour.
- The panel grows by these lines; it must still cover neither what the arrow points at, nor the picture beside it, nor the bar, wide and upright, on a phone too (`PanelPlacement`, `TourPictures`).

## 2. At the beginning: three equations on the white line

In **Cosmos** the white line runs from the E8 to the Big Bang, and left of the Big Bang it is dark. There hang, on short white branches from that line, in the same hand as in "The rules", three typeset equations with their plain names under them, from the line outward:

- `residual-strong-force`, "How far the nuclear glue reaches"
- `coulomb`, "How charges push and pull"
- `friedmann`, "How fast space grows, and how old"

Each opens its card. Over them, small and grey: "From the first minutes on". They belong to the picture at rest; what has no room upright gives way in this order: Friedmann, Coulomb. They are gone where the E8 is gone (nearer, other views), and in the tour they stand at the stops of Cosmos that leave room.

**The eight first moments** ("Quarks 10⁻¹² s" and the others) open a card on a press. The card says its whole sentence (today it breaks off at "about one extra matter particle per billi…") and names its law from `first`, as the cards of the turning points do ("The law at work: Why a quark is never alone ›"). The same for the later moments of matter on our own line.

## 3. Over the ages of people

In **Civilizations**, **Modern era** and **Lives today** the dark above the streams is free. There stand the laws of `over`: the typeset formula, its plain name under it, and from its foot a thin grey plumb line straight down to the mark of its moment on our own line, drawn behind the streams (seen in the gaps between them only); the moment's own name stands at its mark as always, and it is one of those named at rest. As many as fit without covering a name, a number of people or the edge, the first of the list first; on a wide screen up to four, upright up to two. In **The Great Dying** the same for its one law, where there is room.

In **Women and men** there is no moment, but the drawn curve is itself a law: `value-by-age` stands, small, beside the words "A typical man is most sought after at 42, in this model"; between the two halves, where they are joined, `matching-market`, "Who ends up with whom", with a thin grey line up to the men's picture and one down to the women's.

A formula opens the law's card; pointing at it lights its plumb line and its moment. They count as names: `FirstGlance` and the rule "no word on another word, on a bright thing or closer than 24 px to the edge" hold for them.

## 4. Under it all

The last line of the column of rules, in every view of the clock and of the present: grey **"Under it all since the first instant:"**, white **"nothing is lost · nothing outruns light · disorder grows ›"**. A press leads to the times "Before time" in the list of all rules. Not in the view "The rules" itself.

## 5. The card says the known name too

Under a law's plain name, small and grey, stands the name by which it is known (`title` in the book: "Nash: each side's choice is a best reply to the other", "Hamilton's rule of kin selection"), on the front of the card, wide and upright. Where both are the same it is left out.

## 6. What is only proposed for the beginning

For the place before the Big Bang the owner named four things: E8, the holofractal, the cones of light of past and future, models of whole universes. All four are in the book of laws. In **The rules** one sees the cone of light and the E8 chain; the other two stand behind "+4 more", dark, because they are not proven, and nobody finds them.

At the lower left of The rules, under "The whiter an equation, the better it is proven." (`UI/HudLegend.cs`), stands a second line, small and grey: **"Proposed for the beginning itself, not proven:"** and after it, white, each with "›" and each pressable:

- **"E8 as the root of all particles"** opens the card `e8-symmetry` (which says what was seen in two magnets and what fell)
- **"the holofractal proton"** opens `holofractal`
- **"a universe without a first edge"** opens `universe-models`

A press on one also lights its place in the picture, where it stands on a twig or behind "more". Upright the line breaks into four short ones under each other if there is room under the last equation; if there is none, it is left out there and the search finds them as before.

## Tests

Unit tests for what can be tested without a picture (every law of `tour`, `first` and `over` is in the book; every stop's id exists; the choice of places leaves no two on each other), `look.py race`, the four suites. Pictures wide (1920x1080, 1600x900), upright (1080x1920, 1080x2160), on a phone's width: all 67 stops of the tour on two sheets, each view of parts 2 and 3 at rest and with one formula pointed at, a card opened out of the tour and closed again. Before each picture is called good, somebody who has not built it looks at it.

## What was built

All six parts, on 28 December 2026. Different from the order, or added:

- **41 stops of the tour name a law, not 51.** Ten pairs were weak (the law said something true, but not of that stop) and were left out before anything was drawn; 26 stops show nothing, on purpose. 13 first moments and 12 places over the ages of people carry a law.
- **The formula in the tour is larger than ordered:** its letters are at least 14 px high at 1080p, and the whole at most about 50 px. At 26 px a tall fraction had letters of 7 to 10 px.
- **The three equations of Cosmos** stand left of the white line, which now rises on their right, with letters of 15 px. "Big Bang" and every other name keep off that line (`RootsLayer.ClearOfWood`). Upright there is no E8 in Cosmos and so no line and no equations.
- **The last line of the column** says "charge is never lost · nothing outruns light · disorder grows": energy is not kept while space itself grows, so "nothing is lost" would have been wrong there.
- **Upright an equation over the ages says its moment itself**, in white over the law's name ("Mass production · Cheaper with every doubling"): under our line there is no room for that name beside the key.
- **The card of a first moment** says how soon after the beginning it came, not "13.8 billion years ago", which tells none of them apart. It stays where its name was when one moves away, closes alone with Escape, and gives way to the next name with one press. In a headset the lines only tell; a card is opened by the column there.
- **The card of E8** says in its first sentence that as a law of all particles it fell, and the line of the three proposals says before one opens a card which two fell and which one is open.
- While the pointer is on the line of time in "The rules", the line of the three proposals gives way to the time told there.

**Open**, all small, seen by somebody who had not built it (28 December 2026):

- "Modern era" shows three of its four laws and "Lives today" one of three; upright there are one or two. The others find no free place in the dark.
- In "The rules" a press on "the holofractal proton" or "a universe without a first edge" opens the card, but lights no place in the picture, because their equations stand behind "+4 more". Pressed after it, the lit equation of E8 may lie off the left edge.
- "What rules here" does not name the laws that stand over the streams first, so one view answers the same question twice.
- The plumb lines run through some grey words ("503 million people on Earth"), and the ground of the equation in "Lives today" lies on the lines of the most followed people.
- A few cards of laws draw a long formula past the margins of their text.
- Tour, wide: the Moon covers the end of "Life begins" at stop 17, the bacterium touches "Animals" at stop 24; at 1600 x 1200 the card of the first stop covers part of the crystals.
- Tour, upright: the captions of the two photographs are cut at stop 45, "Homo sapiens" touches the Neanderthal's head at stop 38, the name covers its own ring at stops 46 and 51, and at stops 37, 48, 49, 54 and 66 the panel lies on the upper part of the picture while black is left below.
- Not tried: a finger, a phone, a headset.
