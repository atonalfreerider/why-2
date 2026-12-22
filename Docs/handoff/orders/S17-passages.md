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

**Yours:** a new `Passage.cs` (plates of a passage: one mesh, one draw) with its shader, `NextStage.cs`, `NextLayer.cs`, `NextYear.cs`, `NextBar.cs`, the places in `ChainRoot.cs` and `PersonRoot.cs` that hand over.
**Pictures:** each passage as a film of 20 frames a second, looked at frame by frame; no frame may be empty or show both pictures through each other.
**Cost:** no hitch over 25 ms on the desktop.
**Good enough:** shown ten frames of passage 1, a stranger says "the crowns turned into those bands".
