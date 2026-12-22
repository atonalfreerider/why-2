# S3: the person, cut from facets

From track 1, 22 December 2026 · for track 2 · done. Common rules: [S-common.md](S-common.md), [../forms.md](../forms.md).

**What is there.** `Frontier/Person/PersonBodies.cs` draws eleven poses of one grown body, a child and hands from nets in `person-bodies.bytes` (made by `Tools/frontier/person_bodies.py`, `person_hand.py`), with `PnBody.shader`: smooth skin, specks, colour by height (red legs, green trunk, blue head and arms).

**What exactly.**
1. *Nets of few facets.* From the nets that are there make a cut version: 500 to 900 triangles for the one who stands in front, 250 to 400 for those farther off, about 120 for a hand seen close by (fingers as three-part prisms). One topology for all eleven poses, so that a body still glides from pose to pose: collapse the net once with the errors of all poses added up (or collapse the standing pose and carry the same corners into the others), keep face, hands, knees, heels. Look at every pose for facets that fold over. Then draw un-indexed corners so that each facet knows its three corners, its number and which of its edges turn (crease over about 35 degrees in the standing pose, or outline).
   No detail of a naked body: a plain, dressed, androgynous figure, broad planes, like a cut statue.
2. *Light.* `WhyFacet.hlsl`. Each facet belongs wholly to one tier: legs and feet matter, trunk life, head, arms and hands mind, with a hard border that follows the facets. Dark faces, lit outline and ridges (jaw, shoulders, spine, shin). The specks and the soft halo go. What was drawn with specks (somebody who could stand there as well, somebody who is not there) becomes a figure with its facets apart from each other (forms.md, 5).
3. *The head is a vessel.* The facets of the skull let light through (dark glass: about a third of what is behind shows), and inside sits the **mind**: a cut stone of 60 to 80 shards, 8 to 9 centimetres in radius at the joint `Head`, slightly turned all the time. Give it a script `PersonMind.cs` with `Light(int shard, Color tier, float much)` or a small texture the river writes (S4 uses it), `Shine` (how much stays, area of light = money by `PersonLaw.Pool`, taking the place of the light in the chest), and by itself a quiet play of blue from shard to shard. Gold in its middle where today the chest shows gold (`PersonLaw.Heart`).
4. *Everybody the same way*: the one beside them, the child, those who pay, those who wait, those who work, one's own hands from close by.
5. *Ground.* The person stands on a cut slab (a hexagon of a few dark facets, lit rim), not in water: `Wet` goes.
6. Speed as before: these nets are smaller, so it should be faster.

**Yours:** `PersonBodies.cs`, `PersonHands.cs`, `PnBody.shader`, new `PersonMind.cs` and its shader, `Tools/frontier/person_bodies.py`, `person_hand.py`, `person-bodies.bytes`. In `PersonCast.cs` only the light in the chest and `Wet` (S4 works in the same file: keep it small).
**Pictures:** `mode=why person=hospital-nurse`, `person=giant-founder`, the lists in `Tools/look/lists` that have persons, `door=future`, asleep, beside someone, the child, close to the hands; a crop of the front one 1,000 pixels high.
**Good enough:** beautiful enough to be the picture on the box. The river still runs at the waist in your branch; that is S4's.

## Answer

Done on 22 December 2026 (`7168edc`, `cfbfea6`); cut a second time by S9. A person is a statue of few facets on a dark slab, with a turning cut stone in the head.
