# S41: the frame of the graph

Read [S40](S40-the-graph-of-causes.md) first. Yours: `CgScreen.cs` and files beginning with `CgScreen` in `Assets/Scripts/CauseGraph/`, and the small hooks in the shared screen that this page names.

## 1. The switch

In "Everything", in the free middle of the top edge, stands a switch one can drag: **Clock ⟷ Graph**. A track with three stops (0 clock, 0.5 both, 1 graph), the two words at its ends, a knob cut like a stone (six sides, not a circle). Drag: `CgState.Hold(0..1)`, and the bodies and the camera follow the hand at once. Let go: `CgState.Go(at)`, which goes to the nearest stop. A press on a word goes there. Key **K** goes to the graph and back.

It shows whenever the view is "Everything" (also at blend 0), and hides when `LawUi.Quiet`, in the tour, in a headset and in the present. On a phone it stands under the title.

## 2. What is open

At the foot of the graph (blend over 0.75) stands a row of words, each with a small stone before it: **People · Organisations · Swarms · States · By name · Streams** (names from `CgBook.groups`). A press calls `CgState.Ask(group, !open)`. Open ones are bright and underlined. A small grey number says how many bodies come (`many`).

With "By name" open, three years stand over the row: **Now · 2027 · 2029** (`CgState.At`). A short line says what one sees: "Left: shrinking. Right: growing. Gold: the largest."

The bar of time hides while blend is over 0.5 (`Hud.StepAside`), and so does "5 rules at work here".

## 3. The words at the upper left

Title "What rests on what" (add a way for a part to give the title, next to `Hud.Say`), small beside it "246 laws, 4 kinds of players" from the data. Sentence under it: "Each thing stands on what it cannot do without. The larger, the more rests on it." At the stair: "Every law over the moment it began to rule."

The key at the lower left keeps Matter, Life, Humans; its second line in the graph: "Up: rests on. Dark with a rim: a fear. Bright: a want."

## 4. The card

A press on a body opens a card at the right (380 wide, like the law card; a sheet from below on a phone). It must read in ten seconds: **name, one sentence, then what matters for this kind**. Long parts scroll. Escape or a press on nothing closes it. When a card is open `CgLayer.Room` gets a larger right share, so that the camera keeps the picture clear of it.

| Kind | What stands there, in this order |
| --- | --- |
| law, rule | Name; who; the equation (`LawUi.Formula` for laws of the book, `line` for rules); `says`; **"Carries N laws and M causes"** (`laws`, `people`); "Stands on" with one row for each link below: name and the reason (`why`), a press goes there; "Read the law" opens the law card (`LawDesk.Show`) for laws of the book |
| open | Name; "Nobody has shown this step yet."; `says`; Carries; Stands on |
| player | Name; what it fears and what it wants as two columns (`left`, `right`; the drives with their share as a short bar; a press goes there); what is likely next (`coming`: name, now, then with its range), if there is any; how the weights were found (`weights_how`), small |
| want or fear | "A person's fear" or "A person's want"; name; its share; what it faces (`faces`); what feeds it and what quiets it (links) |
| outcome | Name; `says`; the strongest causes that lift it and that lower it |
| cause | Name; "lifts" or "lowers" + outcome; strength in one word (weak, middling, strong) and how sure (`grade`: well shown, partly shown, thin); `found`; `how`; `against` if there is any; "Works through" (links from drives); "The law at work" (links from laws, with `why`); "One can do this oneself" if `acts`; the source as a link |
| by name | Name; size and growth at the year shown (`when[k].says`); grey note where the number comes from |
| good | see S43: it fills this card itself through `CgScreen.Say(node, build)` |
| proposal | see S43 |

Two buttons at the foot: **Without it** (`CgState.TakeAway(true)`; pressed again it comes back; the card then says "Without it, N laws and M causes have nothing to stand on.") and, for outcomes and causes, **What it pushes** (lists the links of kind `push` from its outcome with their sign, and under it, grey, `tested.says` in full: these links have been tested and foretell no better than knowing whether the news was good).

Offer a public way for others to fill the card: `CgScreen.Fill[CgKind] = (node, page) => …`, where `page` has the few calls you use yourself (Title, Text, Row, Bars, Link, Button).

## 5. Finding, keys, help, the sheet of views

- The box "Find anything" also finds causes, wants and fears, players, goods, proposals and players by name; a hit goes to the graph and chooses it. With the graph on the screen a law that is found goes to its stone.
- Escape steps back once: card, then open groups, then the clock.
- Help has a row for K. "Ways to see" has a tile "What rests on what" (`graph`), with its picture from `tiles.py`.
- `CgWords` belongs to S44, but add words you need for your own pictures (`gcard=0|1`).

## 6. Done means

Pictures, wide and upright: the plain clock with the switch; the switch half way; the graph; each group open; a card of each kind; "Without it" on `entropy`; the finder with a cause; the help sheet. No words lie on each other or on the switch, nothing under 14 px, nothing of the clock's frame shows through.
