# S27: the mind that decides (the people of the older economy scene)

From track 1, 27 December 2026 · for track 2

The owner: *"I don't like the way that the humans are rendered. I think we should just focus on the mind and the face of humans as actors in this causal universe."* Everywhere else people are heads by now ([S21](S21-heads.md)). In the older economy scene five places still draw them as wire: balls of rings on a cage where a mind should be, and heads of thin lines. This order puts the head there. The hills, the rivers and the rest of that scene stay as they are.

Read [../forms.md](../forms.md) first, then [S-common.md](S-common.md). The head is there already: `Why.Head`, `HeadShapes` (`Assets/Scripts/Heads/`), light in `WhyFacet.hlsl` and `WhyHead.shader`. Use `HeadShapes.Anyone` for all of them: they are groups and made-up persons, nobody's portrait.

## A. Inside one decision (view `mind`, stop 16 of the tour there)

![the mind that decides](pictures/S27-mind.jpg)

**One look and one knows:** somebody is pushed from behind by what they fear and drawn ahead by what they want, half their mind belongs to each, and money runs through them.

1. **The head** in the middle, just under half the height of the picture, turned a little toward the viewer, looking right, as in "Lives today". It lives: eyes first, then the head, toward the want or the fear whose splinter arrives.
2. **What they want** stands ahead: five cut bowls in rose, their surface as large as their share; a road of cut plates leads from the brow to each, as wide as the share. Light runs along the road from the brow to the bowl.
3. **What they fear** presses from behind: five cut blades in ice blue, as large as their share, their points toward the back of the head. They never touch it; now and then one comes closer by a hand's breadth and draws back, and a splinter flies from its point into the mind.
4. **The mind**: of its 28 shards as many are ice as fear has of the motive, the others rose (`FearShare`). A shard brightens when a splinter or a wish passes through it. This is the only place in the app where the shards take these two colours; the face stays blue.
5. **The money** comes in at the nape as a flat stream of strands (the river's own cut strands, not lines), and runs on ahead under the chin and down: **spends**. Of the strands as many are ice as fear buys, the others rose. The part that is **saved** bends down at the neck, in gold, on to the pile of what they own; what is **borrowed** comes the other way, from ahead, in rose. Widths are the shares of the year's income.
6. **What they own and owe** lies beside the neck as two piles of cut plates, gold and rose, on one scale that can be read off (the piles say what one plate is; choose it so that the higher one has at most 12).
7. **Words**: who it is and the year over the head; under it, small, *reason 41 · the future 69 · dreams 22, of 100*. Two headings, *What they want*, *What they fear*. Each want and fear with one word and its share of 100: Food, Company, Law, Shelter, Sex · Hunger, Being alone, Murder, Cold and illness, No child (the ids stay as they are in `psyche.json`; the plain words are only for the screen, in one table in the code). *Spends, Saves, Borrows, Owns, Owes* with their numbers as they are now. No capitals throughout, nothing under 14 px at 1080p, nothing on a plate, a blade or the stream, nothing over anything else.
8. When one steps through groups or persons ("Next group", "Its mind") or runs a scenario, sizes, colours and piles go over smoothly in half a second; nothing is built anew that need not be. Pointing at a want or a fear gives its sentence (`blurb`), the others step back.

## B. One person, up close (view `atom`, stop 15)

The same head, smaller, stands with its neck on its place on the hill. The wire mind that floats over it goes away: the head itself is the mind (its shards rose and ice as in A). The rose lines to the markets and the ice ones from the threats stay, but they start at the brow and end at the back of the head; the threats are blades as in A, not balls of rings. What stood in the floating drawing becomes three short lines beside the head (who and how old; what they earn, spend, save; what they own and owe). At most eight names in the picture. The tour's pointer must not lie on the face.

## C. Cooperate or cheat? (view `dilemma`, stops 17 and 18)

Real heads in the round, all turned to the one they deal with: one in the middle, larger, the others around. A move is a cut plate that flies from mind to mind: blue for *cooperates*, red for *cheats*; the mind it leaves is lit in that colour for the length of the move. What each has won so far stands beside the neck as a small pile of gold plates, one for each point (or for three, if they get too high; say it). The strip of the last moves may stay, small, under the name.
Words: one name for each (*Family, Neighbour, Coworker, Boss, The other party, You*), under it in grey the rule in plain words (*flips a coin, never forgives, copies your last move, always cheats, forgives now and then*), and the points. They stand clear of heads, of the floor's rings and of each other, seen from the pose of the view and from the tour's. Today they lie across the heads. The long lines under the floor become two short ones.
The two rings of the groups above (stop 18) keep their meaning; draw them as the cut rings of `MoatRings` in the parties' two colours, or leave them out of the way of the heads.

## D. The others

The marker on the ladder (`ladder`), "Where do you stand?" (`you`) and the officeholders on the bedrock (`foundation`): small solid heads instead of the line heads. The many on the bedrock are one draw call.

## Rules of this one

- The spoken words of the tour (`text` in `economy_tour.json`, `economy_narration.json`) stay to the letter: nothing is recorded again. What the pictures no longer show in `key`, `reading`, the legend and the view's own sentence is put right ("the rose spheres" are bowls now, "left" and "right" are ahead and behind).
- The numbers are the model's, as now (`MindState`); nothing new is reckoned, nothing typed into the code.
- `MindDiagram.Build`, `Sphere` and `Head` go when nobody uses them any more. No wire is left in A to D except the floor of C.
- The scene's own shading, its fog and its bloom differ from those of the other scenes: look at the facets there; the glow must not eat them.
- 60 pictures a second at 1920 x 1080; the scene must not load noticeably longer (say how long before and after).
- All five upright (1080 x 2160) too, and at 1280 x 720.

**Prove it** with `look.py test` (the suites `economy-views` and `economy-tour` photograph every view and every stop) and with pictures of your own. Deliver into your scratch folder under `final/`: `mind`, `atom`, `dilemma`, `ladder`, `you`, `foundation` each at 1920 x 1080, the first three also upright and at 1280 x 720; the three stops of the tour; a sheet of 12 pictures half a second apart of `mind` and of `dilemma`; one of a change of group.
