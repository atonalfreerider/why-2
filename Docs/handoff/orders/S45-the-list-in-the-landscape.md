# S45: the list of proposals in the landscape

The owner, 30 December 2026: "I want a list of proposals for this kind of business model, and I want it graphed inside of this landscape." The rings are there (S43). But at rest only the best ring has a name, and nowhere does one see them all together. Read [S43](S43-the-graph-streams-and-throats.md) for the rings and [S41](S41-the-graph-its-frame.md) for the frame. All code: `Assets/Scripts/CauseGraph/`.

## 1. The list

While the group "Streams" stands open, no body is chosen and there is at least one proposal, the place of the card holds the list of all proposals. New file `CgScreenList.cs`, or the card itself with another page: whichever is less code. It looks like the card (same panel, breadth, scrolling, `×`).

- Title "Proposals". Grey line under it: "12 in this landscape", with the true number; for the made-up examples "Examples, made up".
- One small grey line: "The bar: of 100 such tries, how many earn anything after a year."
- One row for each, by `rank`: the rank in gold, the name in white, at the right "≈ 41 of 100" (100 less `tries.year[0]`), a thin gold bar of that share, and under it in grey the name of its stream. Without `tries` neither number nor bar. All words of an own file go through `Plain` as on the card.
- Pointing at a row points at its ring (`CgState.Point`), leaving it takes that back. Pointing at a ring lights its row. A press chooses the ring (`CgPage.Go`), and the card takes the place of the list.
- Closing the card brings the list back. `×` on the list puts it away until "Streams" is opened anew.
- Wide: it comes by itself. Upright there is no room for both: over the row of groups stands one line to press, "12 proposals ›", which brings the list as a sheet from below, as high as a card may be; `×` or Escape puts it away.
- The camera leaves it the room it leaves a card (`CgScreen.Rooms`), and glides, never jumps.

## 2. Numbers at the rings

At rest every ring carries its rank as a small gold number, wide and upright; the number is what joins ring and row. The name of the best ring at rest goes. A ring that is pointed at or chosen, and those of a chosen stream, say number and name: "3  Old Model, New Model". Numbers may not lie on each other or on a name of a stream; they may lie on strands and rocks.

## 3. One way back

The card of a proposal gets a button at its foot, "All proposals", which chooses nothing (`CgState.Choose(-1)`).

## 4. Words for pictures

`glist=0|1`: hides the list on a wide screen, brings the sheet on an upright one. Written into the list of words where the others stand (`gopen`, `gnode`).

## Proof

- `look.py check`, `look.py unit` with new tests: rows by rank, the count, that a row points at its ring and a ring at its row, that `×` keeps it away until "Streams" is opened anew.
- Pictures you look at yourself, wide and upright: the list at rest; a row pointed at; a card from the list and back; the list with the three examples; and with twelve proposals from a made-up file that you write (long names among them, and one with `<b>` in its name), given with `--own-proposals`, outside the repository.
- Nothing is made anew while nothing changes: the list is written once, not every frame.
- **Never open the owner's own proposals**: neither `~/.why-personal/` nor `~/.cache/why2-graph/private/`.

## Answer
Done, 30 December 2026. The list is `CgScreenList.cs` in a second card. Pictured wide and upright with the three examples and with twelve made-up proposals. On the small upright view with the sheet up, or while a long name is pointed at, a ring in a crowded stack may lose its number. No finger and no real phone tried.
