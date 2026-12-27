# S21: People are heads

*Order of 27 December 2026, for coders. The owner: "I don't like the way that the humans are rendered. I think we should just focus on the mind and the face of humans as actors in this causal universe."*

No bodies any more, anywhere: no trunk, no legs, no arms, no hands, no scales on forearms, no slab under feet. A person is **a face, and a mind seen through a vault of glass**. The sketch is [pictures/S21-person.jpg](pictures/S21-person.jpg), the forebears [pictures/S21-forebears.jpg](pictures/S21-forebears.jpg); they show the idea, not the last polish. Rules: [S-common.md](S-common.md), language of forms: [../forms.md](../forms.md).

**The one thought of the picture: a person is a tree lying on its side.** Roots (what made them) come up from the past into the neck. The mind is where everything passes through. What may come branches off ahead of the brow. Past on the left, future on the right, as on the bar of time.

## A · The head itself

- The shapes are ready: `python3 Tools/frontier/heads.py` writes `Assets/Resources/Data/frontier/heads.json` (146 points, 268 facets, the same net for all; `man`, `woman`, `child`, `old` and the forebears by their id in `peoples.json`). The file says what is glass, eye, face, neck, ear, which sides are drawn hard, where the mind lies and how large it is, and where brow, nape, chin, crown and neck are. Do not change the shapes by hand; if something must change, change the program and say so.
- One mesh and one shader for all heads (`HeadShapes.cs`, `WhyHead.shader`, light from `WhyFacet.hlsl`): the **face** solid and dark with light on the hard sides; the **vault** glass, one can see into it from every side (its near panes at about a tenth, their edges lit); the **eyes** two small stones that carry the light of the mind, never white; ears and neck quieter than the face. Neck ends in a clean cut.
- **Inside: the mind** (`PersonMind`, the stone of shards), as large as `mind.half` says: it must fill the vault, so that one sees at once that the head is full. Its shards light one after another. This is the brightest thing in a head.
- Heads differ (man, woman, child, old) by the kind of person in the data where it says so; else take them in turn, by the number of the person, so that it is always the same.
- It lives: the head turns by a few degrees now and then toward what is lit, the eyes first; it breathes light, not air. Nothing jumps.
- Every head of a person is **blue** (mind). The forebears are green, we ourselves blue, as today.

## B · The stage of one person (`Assets/Scripts/Frontier/Person/`)

1. **Size and place.** The head is about 3.4 times as large as a real one and stands where the middle of the river is (the river's own zero is the middle of the mind). It fills about 45 of 100 of the picture's height in the first view (upright: 35).
2. **The Tree and the river stand behind them.** In the metres of the stage the person looks along +z as before; the crown they work for, and the river that comes from it, change from ahead (+z) to behind (−z). The river draws together, enters **at the nape**, passes the mind and lights the shards.
3. **What stays, stays in the mind**: those strands end there, and the light of the mind is as large as the money, as before. **What runs on** leaves under the chin and falls away below, half as bright, in a wide curve ahead and down, gone after about two metres; it never crosses the face or the roads.
4. **The camera** stands ahead of them at their left side and a little above, so that one sees the face in three-quarter view looking to the right, the Tree small in the distance at the upper left, and to the right the years ahead. All doors (People, Money, Power, Attention, Future) keep their names and what they say; only their cameras change. The nearest view is the face with the mind in it, no longer one's own hands.
5. **What made them**: the five causes (luck, schooling, genes, parents, birthplace) as **roots**: cut limbs like those of the Tree, as thick as their share, from below left into the foot of the neck. Quiet in the first view, lit with their names when asked.
6. **The years ahead** begin **at the brow**, with small plates that grow into the first one; the roads themselves (`PersonRoads`, `PnRoad`) stay as they are. Instead of the small walking body, **a splinter of the mind** runs along the road, stops where it forks, and goes one way.
7. **The moat**: flat rings round the neck, lying level like the rings of a planet, **one ring for each year a rival would need**, each ring cut into some twelve long panels, in the colours of what the protection is made of (as in the data now). No moat, no ring. Somebody else is outside the rings. The same rings as round a crown of the Tree (order S22): put them into one class `MoatRings.cs` with one shader; whoever comes first writes it, the other takes it over.
8. **Who else is there**: their child is a child's head, lower and a little behind; "Beside someone" are two heads that look the same way, each with their own river and rings; those who work for an owner are a row of smaller heads toward the Tree, darker, all looking the same way; those who pay or wait likewise. The cake of the owner stays and stands beside the head on the side of the Tree; its gold slice runs in at the nape.
9. **Helpers** stay splinters of the mind; what stopped "before the open hand" stops before the brow, between the eyes; the light of the consent runs from the mind to the brow.
10. **Asleep**: the eyes go dark, the mind glows slowly, and what still runs is seen to run.
11. The thing made once (`PersonMade`) leaves the brow, not the hand.
12. Words: wherever a sentence speaks of hands, arms, armour or scales it is written anew for heads and rings ("each ring is a year a rival would need"). Look in `PersonWords.cs`, `Data/Walkthrough`, the tour and the films' captions. Rewrite the list files in `Tools/look/films/` that show a person, if their words or steps no longer fit.
13. Then delete what nobody uses any more: body nets and their file, `person_bodies.py`, `person_hand.py`, `PnBody.shader`, `PersonHands.cs`, and what hangs on them.

## C · The forebears and the head that looks at the next year

1. **Hominins** (`Assets/Scripts/Peoples/`): instead of walking bodies the heads of `heads.json`, in the picture's own place and order, all at **one scale**, looking the way time runs. The mind inside at its true volume, with its litres written beside it as today. The heads are at least twice as large on the screen as the heads of the bodies were; they may not cover their names or the branches. The hearth, the hand axe and the stones stay.
2. The heads that travel the map in "Out of Africa" (`MigrationLayer`) likewise.
3. **"What next"** (`NextYear.cs`): the flat head in profile becomes the head of `heads.json` with the mind in it, looking along the fifteen roads. Same place.
4. Other figures of people, if you find any (grep), the same way. The `Personal` view of the owner: use the same head if it draws a body; **never photograph that view**, and leave its data alone.

## Good enough

- A stranger who sees the first picture for five seconds says: a head, thoughts in it, something comes in from behind, ways lead on ahead.
- The face can be read as a face at 120 pixels, from the front, from the side and from three quarters.
- No picture shows a body, a hand or a scale. No name lies on a face.
- Four suites with 0 problems, `look.py race` without a new entry, wide, small and upright.
