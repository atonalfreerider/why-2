# S42: names, equations and heads in the graph

Read [S40](S40-the-graph-of-causes.md) first. Yours: `CgNames.cs`, `CgHeads.cs`, files beginning with those names, and a shader `Why/CgHead` if you need one.

## A. Names

Names are `LabelSpec`s with `Fixed = true` in one group (`Labels.Replace(owner, list)`), made anew only when the set changes; while bodies move, write their `Data` from `CgPlaces.At[i]` and call `MarkDirty()` (only if `CgPlaces.Moved`). A name stands beside its stone, never on it: to the right in the right half of the picture, to the left in the left half, by the stone's radius in pixels plus 8, with two or three further places to fall back to. Light it with its stone (`Draw.Dim(i)`): what steps back takes its name along.

While `CgState.Blend > 0.05` every other name of the clock is silent (`LabelSystem.Silenced`, see `RootsLayer.Silence` for the way; say it again each frame, give it back only if it is still yours). At the stair three names of the clock may stay: Big Bang, Life begins, The present.

**Which names stand.** Few, and the right ones:

| What is shown | Names |
| --- | --- |
| the graph, all shut | the four players (18 px); then the laws that carry most, by `count`, at least three of each colour, 14 names in all; 17 px for the largest down to 13 |
| one group open | the player; its five fears and five wants; its eight outcomes; its twelve strongest causes (`strength`, then those with the best `grade`); three laws |
| several groups open | players, fears and wants |
| "By name" open | the twelve largest firms and the eight largest states, and the two that shrink most of each |
| "Streams" open | all fifteen goods; proposals (gold) |
| a body under the pointer | its name (large, on a plate, always) and up to twelve of its nearest neighbours in the graph |
| a body chosen | its name, and of what it stands on and what rests right on it the sixteen that carry most |
| the stair | the ten laws that carry most, none of two that stand within 60 px of each other |

Names carry `<sup>` and `<sub>`: always `LawUi.Rich(name)`.

**Equations.** The owner wants the great laws to be seen as equations. For the six largest laws in the shut graph, and for every law that is pointed at or chosen, the equation stands in white over the name (`law.formula` from the book of laws, see `LawUi.Formula` and `Causes/CausesLayer.Formulas.cs` for a way to draw one at a point of the world). Letters between 15 and 20 px high, at most 260 px wide, or only the name.

Nothing lies on anything: no name on a name, on a stone, on the switch, on the row of words at the foot, on a card.

## B. Four heads

The four players are heads, not balls. Set `graph.Draw.Elsewhere[i] = true` for them and draw them at `CgPlaces.At[i]`, with the light of their body. Blue, faceted, nobody's portrait, no body under the neck. They keep three quarters turned toward the eye while the graph is turned.

- **A person**: the head of the app (`Heads/Head.cs`, shape "anyone"), about 1.0 world units high.
- **An organisation**: a head of the same shape made of about 160 small heads, all looking the same way. About 1.35 high.
- **A state**: a larger head made of about 420 smaller heads that fill it to the skin, as on the title page of Leviathan. About 1.75 high.
- **A swarm of agents**: a head that is not there for long: about 260 bright shards that fly, find together into the shape of the same head for some seconds, and scatter again. Never still. About 1.35 high.

One mesh and one draw for each crowd; the small heads are cut from 20 to 40 facets of your own making, their places taken from the surface of the large head's mesh and just under it. What moves, moves in the shader (`WhyFlowCycles`). At blend under 0.5 they shrink with their bodies (`CgPlaces.Radius[i]` against its full size).

At the size at which they stand in the picture (60 to 120 px) each must be told from the others at a glance, without its name. Try at least two ways for the organisation and for the swarm and keep the one a stranger names correctly.

## Done means

Pictures, wide and upright: graph shut; each group open; names; streams; pointer on `entropy`; `selection-step` chosen; the stair; each head large (`gturn` and a near camera). Your list of pictures lies in `Tools/look/lists/graph-names.txt`.
