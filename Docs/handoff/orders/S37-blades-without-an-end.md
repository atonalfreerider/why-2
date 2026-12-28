# S37 Blades without an end, and a grid that counts to a thousand

State: built on 28 December 2026.
The owner's words of that day, about noon (message 11 in [direction.md](../direction.md)): "let's make the fan blades extend to infinity in the negative y
dimension but also fade out so that they are only apparent for maybe 100m. from the grid lines it should be clear that there are 3 orders of magnitude between
each layer".

**The wall.** The way of a blade stays that of [S32](S32-one-white-root-and-blades-that-turn-back.md) (`SpaceLaw`). What was a sail of three rows is now a wall: from
the bright rim, at the height of our own line, flat panels hang straight down, from fold to fold, and have no end. One metre is one unit of the scene. The
mesh stops at 200 units, long after the last light: the wall keeps `(1 + depth / 1.3) ^ -0.6` of its light, goes out from 45 units on and is gone at 110
(`BladeForm.Light`, `There`). So two fifths are left five units down, a tenth at fifty. The folds fade half as fast as the panels and carry the depth; every ten units a
quiet mark runs across, seen from some thirty units off. A wall that is about to go hides nothing behind it: the walls are drawn twice, first what stands
whole, which hides what is behind it, then the rest (`_Part`). From the pose of *Everything* the walls leave the picture some twenty units down; whoever looks down into the wheel, or stands
far off, sees them fade.

**The grid.** Between the rims of two blades, at the height of the rims, lie the lines of the sizes between them, placed by the same law, as on logarithmic
paper: at ten and at a hundred times two clear ones, so that there are three equal lanes; in each lane, where there is room (9 to 18 pixels to the next), finer
ones at two, three and so on up to nine times. Others run across from fold to fold. So there are three cells from every blade to the next. At the tip of each
blade stands its power of ten, the unit only at the two ends of the scale ("10²⁷ m" ... "1 m"); in one gap "×10" stands in each of the three lanes, all three or
none. The numbers look for their places together (`SpaceTens`): one row that can be read along, as far out as there is room, off names, icons and their
lines. Where not all have room every second one stands, or every third, so that what is left out is left out evenly. A number that is pointed at is its
blade: the wall lights up, the card says how wide and which power of ten, a click goes there. One sentence says in each of the four views what the walls are.

**Before the human branch** each wall ends by its own place, upright and softly however deep it hangs. What hangs behind the branch as one sees it goes dark as far
as that is long and broad, so its streams lie on black (`WhySpaceBefore`, `SpaceSight.BeforeBranch`).

**The pointer** meets no wall where something else lies before it: on the map of the present, in the room of the small rules, on an equation.

**Looked at**: every view of the clock wide and upright, from above, from far off, turned, near, and while the graph grows (`grow=9` in a list of pictures lets it
grow again). `SpaceSight` cuts the same facets for the pointer; a blade answers where it still has a fifth of its light.
