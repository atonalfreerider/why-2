# S11 · The year to come as a gate

For the tab "Next year" (`NextYear.cs`, `NxRoad.shader`), built by S8 part 1.

**What was wrong (seen on 22 December 2026 in the merged build).** Fifteen roads run to a window that is as thin as an icon, and the
window is the point of the picture. Nothing says "this side is known, that side is guessed". Roads of one terrace cross each other, so
that a dark missed plate seems to belong to its neighbour. The head at the left is a second, cruder head beside the one in "Why".

**What one shall see.** Fifteen roads, each in a lane of its own, run to an edge. Behind the edge every road opens into a gate: a cut
frame, as tall as the range. In a year of the past what came flies in: through the gate, or past it, and then it lies outside, dark, at
the height where it came, tied to its gate. For 2027 the gates stand open and empty, and a few loose plates breathe in them, thickest at
the middle guess. One look answers three questions: where did it stand, where was it guessed, did it come so.

**Form.**

1. **Lanes.** The fifteen lines get fifteen lanes of the same height, five to a tier, a wider gap between the tiers. Inside its lane a
   road is drawn between the lowest and the highest value of the years shown, so it uses the lane and never leaves it.
2. **The gate has a height scale of its own, the same for all:** its frame is always the same height on the screen, about two thirds of a
   lane (at 1920 by 1080 not under 34 pixels, on the upright phone not under 44), and stands for "eight of ten". Inside, a stronger part
   stands for "half the time". What came is put where it lies *measured in ranges*: at the lower post, in the middle, at the upper post,
   or outside. More than one range outside: at the edge of the lane, broken in two. So the size of a miss can be compared between
   oil and unemployment. The card says it in numbers, as it does now.
3. **Between road and gate** the last known plate throws three loose, thin runs of plates (to the lower post, the middle, the upper
   post): the road opens. In a past year only the run nearest to what came lights up.
4. **The edge.** A thin cut blade stands across all lanes between the last known year and the gates, as the curtain does in the other tabs.
   Over the roads, small: the last known year. Over the gates: the next year and one word, "2027, guessed"; in a past year "2009, guessed
   and come". No other new words.
5. **The gates get room:** the roads take half the breadth, the gap, the runs and the gates a quarter, the names the rest.
6. **The head** is the head of "Why" (the cut of S9: `person-bodies.bytes`, brow, nose, chin, the long stone), looking along the roads.
   Its look moves from lane to lane as now, but it lights the gate and not only a line.
7. **Names** stay as they are, one line each; the one looked at is white, the others light enough to read (at least 4.5 to 1).
8. **Motion.** Turning the year: the gate closes to a plate that drops onto the end of the road, the edge steps on by one year, and a new
   gate opens. While the years play (one a second) this must stay readable: no more than 0.35 s for the closing.

**Truth.** Tiers keep their colours; a missed plate is dark in its own colour with a white edge, never another colour. Lines that miss
values for a year have no plate there. Numbers only from `year.json`.

**Also check** what S8's builder left untested: the headset's menu has no "Next year"; the tour's stop that now lands on this tab must
still say what one sees; keys, hovering, pressing a name; idle allocation; 1280 by 720.

**Good enough:** somebody who sees the picture for 2009 for ten seconds can say which lines the forecast missed, and for 2027 that
nobody knows yet.

## Answer

Built on 22 December 2026 (`7ded94d`), merged the same day. Fifteen lanes, an edge, a gate for each line; what missed lies outside on a tie, dark with a white rim. The headset's menu has the tab too, and the stop of the tour says what one sees.

Left over: past years have no inner part "half the time" (`year.json` has no such range for them); the head is a lump; the gates could be larger on a wide screen; "come" stands too short while the years play. In [S17](S17-passages.md), 6 to 10.
