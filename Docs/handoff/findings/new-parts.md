# The parts built on 27 December 2026: what is still open

State: 27 December 2026. From the builders' own notes, two rounds of second readers for each part, two rounds of code readers, and my own look at the joined app.
"Seen": in a picture of the running app. "Read": in the code or data. What was mended on the way stands in the commits, not here.

## For all of them

Nobody has tried these: a real phone, a finger, a headset, a stranger. Upright was a window of 1080 x 2160 on the desktop; every click came from a list of pictures (which goes through the real input), not from a hand. Memory taken in a frame in which nothing changes was read in the code, not measured. **Do first:** the five strangers of [README](../README.md); then an hour with a phone.

## The rules (the roots under the Big Bang)

1. **Upright, the near looks use the middle of the screen only** (small; seen). The figures of a question stand side by side as on a wide screen. **Do:** one above the other, larger. **Where:** `Laws/Roots/RootsLayer.cs`, `Spread`.
2. **"The chase" reads weakly** (small; seen): its name stands beside it, and its shape is the least clear of the fifteen.
3. **In the tour the card covers the chain and a part of the star** (small; seen). The fan fills the screen; every other side would cover other figures.
4. After a view is set without a flight, as a list of pictures does, the names come 2.5 seconds later. With a flight they come as it ends.

## The cards of the laws and the formulas in the pictures

1. **34 of the 106 steps of the chain carry no law** (read), so their arcs stay bare: in "Civilizations" the long one from algebra to science, for instance. For some there may be none (a blow, a revolution after a lost war). **Do:** a law with a check first, then a pair in `Tools/laws/links.json` that Jev finds fitting; no code. A formula also needs room: a long one is left out where a short one would stand.
2. **Upright, the present has no list "rules at work here"** (seen): there is no room beside the picture. **Do:** a short line that opens a sheet from below, as the card does. An upright card hides "Signs" and "Go there" under its fold.
3. **The curve on a card has no mark at the value that was asked for** (small; read).
4. **L opens the list everywhere but under "Why"**, where it is the key for the laws of survival; there the list opens by a click.
5. Formulas are small at 1280 x 720 (seen).

## Old clocks

1. Upright, clocks with one or two groups leave half the screen empty (small; seen).
2. On narrow charts "what came" sometimes sits on the curtain (small; seen).
3. Of 294 runs only the first of each clock was looked at, and some more by chance.

## Who stays

1. **The dim heads behind have no names** (seen): one learns who they are by pointing, and on a phone they are left out.
2. Upright, the card covers the lower rows, also the head it speaks of (small; seen).
3. When the group changes, the new sentence stands over the old heads for a third of a second (small; seen). No line leads from a head to its card.
4. Between two dates the facets move and the number jumps to the nearer date (small; seen).

## Coming years

1. **"What next" counts China's people otherwise** than the card: 1.43 billion in 2025 there, 1,413 million here (seen; two sources, explained in [DATA.md](../../DATA.md)). The rivers of "What next" are in prices of 2021, the locked forecasts in dollars of the year.
2. The range of "What it makes" is worked out from the lowest and highest growth of the locked forecast over five years; it is not itself locked.
3. Countries inside a land (Germany) can only be reached by the search field.
4. At 1280 x 720 letters are under 14 px, as in the whole interface.

## Heads

1. One person's road: turned past 35 degrees it fills the lower right; its slabs are large; its widths do not clearly show 77, 13 and 10 of 100 (seen).
2. Upright with two people the second head is cut a little at the left edge; beside someone both heads are small (seen).
3. Beside habilis the hand axe stands too close (small; seen).

## Your life, and the older economy scene

Your life:

1. **Another file while the scene runs** (read): only the earlier drawing follows; the three new pictures keep the life the scene began with, and the drawer says so. **Do:** build the three layers anew when the file changes. **Where:** `PersonalCausalityLayer.SetProfile`, `LifeDesk.Other`.
2. Two names, "old colleagues" and "the climbing hall", have no room upright and at 1024 x 768 (small; seen).
3. "How you came here" leaves the upper half of a wide screen empty (small; seen).
4. While one way changes into another, words lie over a plate for less than a second (small; seen).
5. **Nobody has pressed "Save", "Load" and "Analyze" by hand** since they were mended; the unit tests and pictures say that they keep the whole file. With a life of one's own the scene was run, but no picture was taken, by the rule.

The older economy scene has heads and plates now where bodies stood; its other views are as they were:

1. The ladder, the bedrock, the overview and "You" are still drawn in many thin lines (seen). Upright the legend lies over the lower part of the ladder. **Do:** the forms of [forms.md](../forms.md), a package of its own.
2. Upright, the card of a person lies over the head it speaks of; the card of a group is a sheet from below (small; seen). **Where:** `Economy/UI/PersonInspector.cs`, `Layout`; the rule stands in `PlayerPanel.cs`.
3. In "Cooperate or cheat?" a card on its way passes over a face for a moment (small; seen).
4. The tour's arrow is gone at stops 15, 17 and 18: every place for it crossed a face or words.
5. The end of one river's name is cut by the panel "Where you stand" (small; seen). `ScreenStage` measures the panels in every frame (read).
