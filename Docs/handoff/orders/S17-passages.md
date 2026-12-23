# S17 · Passages: one picture becomes the next

The owner: "we need to render a few view state transitions and storylines so that I can get a sense if this new design revision is successfully communicating ideas."
Three strangers saw the films on 22 December 2026. The flight from the Tree to a person was "good, big to small, like going from the map to one house". But of the way from the Tree to "What next" all three said: "that felt like another film",
"I had just learned that a trade is a crown, now it is a strand, and nothing carries me over." The same between the rows of "Next year" and the cable of "States". Starts when S11, S13 and S15 are merged.

**What exactly.** No passage fades one picture out and another in. Something the viewer knows goes along.

1. **Tree → "What next" (Work).** The dozen crowns that have a strand of their own (`next.json` strands by the ids of `chain.json`; a table of pairs, checked by a test) come loose as cut plates, fly in one bow to the left and lay themselves down as that strand, from the west to the edge,
   in the order in which they stood; stem and wood sink. Then the roads ahead open. Names fly with them: "Hospitals" stays "Hospitals" all the way. 2.2 s. Back the same way, reversed.
2. **"Next year" ↔ the other tabs.** Known plates of the fifteen roads draw together into the river and spread again into strands; the edge stays where it is on the screen the whole time (it is the same edge). 1.2 s.
3. **"States", "People", "Homes" and the others among each other:** the strands regroup at the edge; the river does not vanish. 0.8 s.
4. **Person → "What next" and back**: the broad road of the person turns and becomes the road of their kind of work.
5. Whoever has switched off motion in their system gets a cut, as elsewhere in the app.

**"Next year", words that were missing** (`year.json`, new field `events`):
6. In a year of the past the grey line under the heading says: "Reckoned from the numbers up to 2008, as they stand today. 10 of 15 came inside." (year and count worked out). For the year to come: "Tested on 46 years that are over: 80 of 100 fell inside the range."
7. In the years that stand in `events` one more line, white: "Not foreseen: " + the text, with its source on a press. Two strangers asked just that: "What did it not see coming?"

**The tab "Next year" once more** (seen in the merged build of S11):
8. The head has become a lump with a post. It stands **in profile**, looking to the right along the roads, twice as large, with brow, nose, lips and chin, the stone lying lengthwise in it; its look starts at the brow.
9. On a wide screen the gates are 60 pixels broad and a wide empty strip follows them. Gates half again as large (a lane is 52 pixels high: the gate fills it), names close beside them. While the years play, "come" stands for at least 0.6 s of each second.
10. A road that stops because its publisher has no newer figure ends in a small cut end piece, and the dots to the gate begin there.

**"States" is still a knot** (forty lands at once, each in three colours):
11. At rest only the lands with a name on the picture (at most fourteen) have a road ahead. The others go on as one quiet dark bed. A land that is chosen or found gets its road.
12. In the known river a strand thinner than 8 pixels shows no three bands but one, in the colour that weighs most in it, at half the light; only broader ones are banded. The same in every group, so that nothing looks like striped cloth.
13. Lists: `group=industry year=2015 happened=1` in one line after another group was open shows "Nobody knows yet" and 2025. Mend, if a person pressing the same buttons can meet it; else make the list words hold.

**Who builds what:** builder **A** has 1 to 5 (`Passage.cs`, `NextStage.cs`, `NextLayer.cs`, the hand-over in `ChainRoot.cs`, `PersonRoot.cs`); builder **B** has 6 to 13 (`NextYear.cs`, `NxRoad.shader`, `NextBar.cs`, `NextGpu.cs`, `NextStreams.cs`, `NxPlate.shader`, `NextWords.cs`).

**Yours:** a new `Passage.cs` (plates of a passage: one mesh, one draw) with its shader, `NextStage.cs`, `NextLayer.cs`, `NextYear.cs`, `NextBar.cs`, the places in `ChainRoot.cs` and `PersonRoot.cs` that hand over.
**Pictures:** each passage as a film of 20 frames a second, looked at frame by frame; no frame may be empty or show both pictures through each other.
**Cost:** no hitch over 25 ms on the desktop.
**Good enough:** shown ten frames of passage 1, a stranger says "the crowns turned into those bands".

## Answer

Built on 22 December 2026 (A: `0759ad4`, `ea59639`, `5b0e23c`, `4b54156`, `479da4b`, `2a26c97`; B: `4e38a65`, `843f511`, `3cfe307`), merged the same day. Crowns of the Tree fly to the river and lie down as strands; the fifteen roads draw together into the river; a person's road becomes the road of their kind of work, and home again; with motion switched off all of it is a cut. "Next year" says how past guesses fared and what nobody foresaw. "States": fourteen lands with a road, the rest one dark bed. A test checks that each pair of crown and strand is there (`43e9d92`).

Point 13: a tab pressed and the year turned at once now show the year that was turned to.

Changed when merging: the names that flew along stand for six seconds beside their strands, then the river has its fourteen names again.

Left over: from "Next year" to another tab the edge glides from 880 to 690 pixels instead of standing still; with motion switched off the way from the Tree leads to "Next year", otherwise to "Work".
