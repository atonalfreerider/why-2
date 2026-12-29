# S32 One white root, blades that turn back, our own thread, gold that fades to grey

The owner's words of 28 December 2026 (word for word in [direction.md](../direction.md), message 10). They win over everything older. *Done the same day; the blades were changed once more by [S37](S37-blades-without-an-end.md).*
Three sketches show what is meant: [the overall view](S32-overall.jpg), [Cosmos](S32-cosmos.jpg), [The rules](S32-rules.jpg). They are sketches: the
app draws better (facets, light, depth), but the shapes, the places and the colours are these.

**What colours mean from now on.** Red, green and blue say only what a thing is **made of**: matter, living matter, mind. A human head is blue, everywhere.
Gold is for the most powerful, the richest and the most seen; it fades through pale grey to dark grey. The **rules are white and grey**, lines and
equations, nothing else. Steel stays for states.

| Part | What | Files | Who |
|---|---|---|---|
| G1 | One E8, everything branches off it, only equations | `Laws/Roots/*`, `Tools/laws/shapes.py`, `shapes.json`, shaders `LwRoot*` | main model |
| G2 | Blades that turn back, our own thread, icons at mid distance | `Matter/*`, shaders `WhySpace*` | main model |
| G3 | No arcs; beads and formulas on the curve; rules white in every panel | `Causes/*`, `Laws/Law*.cs`, shader `Cause` | coder |
| G4 | The map from gold to grey, and its words | `Frontier/*`, `UI/Frontier/*` | coder |
| G5 | Every human head blue | `Heads/*`, `Laws/Stays/*`, `Peoples/*`, `Frontier/Next/*`, `Frontier/Chain/Fate/*`, `Personal/*` | coder |

## For all parts

- Work only in your own worktree, mirror and scratch folder. Touch another part's files only where nothing else works, and say so.
- Take the pictures of what you will change **before** you begin, then after: 1600 x 900 and upright 1080 x 1920, each view your part touches.
  Look at each at full size as a stranger would: is anything cut, covered, crossed, unreadable, dull? Mend, look again. No films, no sound.
- Nothing stands still for good: light runs, plates breathe, icons turn slowly. Calm, never all at once.
- First glance: at most fourteen names. Equations are drawings, not names. Few plain words, British spelling, no em dashes on pages, "›" and never "►".
- The spoken words of the tours stay to the letter. Where one no longer fits what is seen, write it into your report.
- What goes away goes whole: code, shader, meta file, test, words, tests of it. No dead switches.
- Tests: change what they say to the new form, never only loosen them. Compile, `look.py unit`, `look.py race`, `look.py test` at the end.
- The frame must not cost more than before (`look.py` measures it). Allocate nothing per frame.

## G1 The rules: one white E8

**The drawing.** The 240 roots of E8 on its Coxeter plane: eight rings of thirty points (radii 0.2091, 0.3383, 0.4158, 0.5028, 0.6180, 0.6728, 0.8135,
1.0000 of the outermost) and its 6,720 edges (each point is joined to the 56 nearest). Worked out exactly by `e8.py` beside the sketches
(`~/.cache/why2-forms/scratch/s32/e8.py`): move that into `Tools/laws/` and write the points once into `shapes.json`; the edges the app works out itself or
reads as pairs. White thin lines, three greys by ring (0.55 to 1), points white. Its light must look the same at every size: the light of one edge
goes with the radius on the screen (about 0.0006 for each pixel of radius, 0.35 at most), lines never thinner than a pixel. No plates, no figures, no
colour, no wire cage in space: one flat drawing that stands upright before the eye.

**Everything branches off it.** From points of its outermost ring five main branches run, one for each question ("What stays the same?" …), white, about three
pixels thick, thinning like roots. Each branch passes through its kinds; at each kind stands **its equation** (the fifteen `form:…` items of
`formulas.json` are typeset already). Below it the stem goes on and carries the laws as twigs left and right, each twig ends in **its law's equation**,
best proven first. How white an equation is says how well it is proven: law 0.98, rule 0.74, model 0.52, conjecture 0.36, fell 0.27. Laws for which there is
no room are bare short twigs, smaller and darker downward: the root goes on. A long equation gets a row of its own rather than being shrunk below
reading. No line crosses an equation, no equation touches another: let `shapes.py` work out the layout from the measured sizes in `formulas.json`, one for wide
and one for tall screens, and check it there (`--check`).

**Where it stands.** In *The rules*: the E8 a little left of the middle in the upper half; **our own line begins at its topmost point** (the Big Bang:
white hot, then red) and runs out to the right; branches hang below and beside it. In *Everything*: at the lower left, about 90 pixels in radius at
1600 x 900, with the fifteen equations of the kinds round it (upright: seven), one white strand from it to the Big Bang. In *Cosmos*: under the Big Bang at
the left, small. Nowhere else. The five questions are quiet grey words; the names of kinds and laws come with the pointer.

**What it does.** Light: from time to time one runs from the middle of the E8 out along a branch to one equation, which shines and fades; when a law is
shown, its light runs from its equation back through the E8 into the Big Bang and along our line to the moment it began to rule (this exists: `RootsLight`). The
E8 turns by a thirtieth of a circle now and then and is the same again. Pointer on an equation: card as now (name, what it says). Click: the law's card.
Click on a kind or a question: the camera goes near, all its laws have their equations, and under each stands its plain name. Pointer on the E8: "E8:
240 points in eight dimensions, each joined to its 56 nearest. Nobody knows whether nature is built on it. Here it stands for all rules."

**What goes:** the fifteen figures with their plates, stones and motions (`RootsMotion`), the thick coloured limbs, the cone of loose planks, the other
universes, the tier legend in this view (instead: "The whiter an equation, the better it is proven."). The laws of those things stay in the book. The mark
of *The rules* on the line of time becomes a small white E8. The silent stop `rules` of the tour gets new words, for example: "There was no before. In its
place stand the rules that have held ever since: one white drawing, five questions, and at the end of every branch an equation, one for each law, with its
test. When you look round by yourself, some of them stand beside the moments they rule."

Built on 28 December 2026: the white E8 of 6,720 edges stands in *The rules*, small in *Everything* and smaller in *Cosmos*; our own line comes white hot out of
its topmost point; five branches, fifteen kinds and all 255 laws hang on it, each with its equation in the near look at its question. The whole writes, on a wide
screen, the fifteen kinds with their plain words and the 87 laws best proven, and says under each kind how many more there are ("+18 more ›"); on an upright one
the fifteen kinds, their words and those numbers. Light, pointer, card, "Go there", drag, wheel and Esc work, wide and upright. Left: an upright and a nearly
square screen have no E8 in *Cosmos* (there is no room beside the first blade).

## G2 The blades, our own thread, the icons

**The blades.** Each is a thousand times wider than the next, as now. New is their way. With `x` the length along the curve of the view and `r` the distance
outward from it, a blade that leaves the curve at `x0` runs, for `s` from 0 to `S` (e-folds):

    x(s) = x0 + a (1 - exp(-s / c)) - b s          r(s) = D (exp(s) - 1)

On the clock (`R0` = 2): `a` = 165 degrees, `c` = 1.1, `D` = 0.36, `S` = 3.2. It first goes **with** the curve, clockwise, close outside it, for about forty degrees; then
its slope turns over; then it bends outward and **back, counterclockwise**, ever faster. `b` is set so that the tip comes back to 0.72 of where the blade left
the curve, counted from the Big Bang: `b = (0.28 x0 + a (1 - exp(-S / c))) / S`. So no blade ever reaches back before the Big Bang (there was no before; at the edge of
what can be seen one sees the beginning), and since the distance only grows with `s` and the starts lie in order, **no two blades ever cross**: test both.
Where they leave: "Everything we can see" at the Big Bang itself, the Earth's size at the Earth's time, evenly between; smaller sizes as today. In the
unrolled views the same law in lengths of the straightened curve (scale `a`, `b` and `D` with it); there the tips may come back further (0.5) so that the blades lean
back clearly. Between two views it blends with the warp.

What it says: at each moment the blades are **matter far from us**. What is near runs along with us; what is far falls behind, for its light left long ago.
Words: "Each blade is a thousand times wider than the next. What is far runs with us at first, then falls behind."

The form: sails cut from flat facets as now, three rows, a bright rim, a ridge, broader from the root to two thirds, then narrowing and fading to the tip. The facets run
outward as now. Before the human branch they fade as now.

**Our own thread.** The inner curve itself is our own matter and nothing of it is spread into the blades: one solid thread of cut plates along the curve, from the
Big Bang (white hot, wide, loose plates) ever narrower and closer to the Earth, then on under life and people to the present; red as matter is. On it, at
their true times and true to their order, small: the cloud the Sun came from, the disc, the Sun, the Earth. In *Stars* and *Early Earth* one sees them
clearly on the thread. The strands that swing outward to the bodies (`MatterLayer`) go. Matter flows along the thread, slowly, toward the present.

**The icons.** The bodies that stand at the blades' outer edge now (`MatterBodies`) float **at mid distance over the fan** (between a third and two thirds of
its depth, about half a unit above the blades), well apart from one another, from names and from the thread. From each a thin grey line leads **to the
inner curve, to the moment our own matter was that**: the Milky Way when it gathered, the Sun's cloud, the Sun and the rocky planets 4.6 billion years ago
(their lines meet almost at one point: that is right and worth seeing), the Earth, the village at its true time on the human road. Take the times from
`matter.json`; where it has none, say so and use the one the source of that item gives. A small white bead where the line ends. Pointer on an icon or its line: both light
up, with the card as now; click flies there. `SpaceChain` may search the places with new costs.

**What goes:** the ladders and diamonds between the bodies (`SpaceWedges`, `WhySpaceWedge.shader`, the stop on the way down the sizes as far as it is about them),
"The small bright spot on one is the whole of the next.", all strands on the rims.

**Mind these:** `SpaceLaw`, `WhySpace.hlsl`, `ExpansionGridLayer`, `SpaceSight`, `SpaceNames`, `SpacePointer`, `MatterScale`, `SpaceLod` all rest on the old law
"one distance for each time and size". The new one gives a curve in `s`: place a vertex straight from blade and `s`; a look into the picture then finds blade and
`s`. What the readout says about a distance outward must stay true.

Built on 28 December 2026: the blades run with our line first, turn over and fall back against the clock, in every view and on the way between two; our own thread runs from
the Big Bang to the present, the cloud, the disc, the Sun and the Earth small on it; the icons float over the middle of the fan, each with a grey line to the moment our matter
was that, their places found together by `SpaceChain`. Ladders, diamonds and swinging strands are gone. After the join: the lines of the Sun and the Earth end at their own small
bodies on the curve; icons, their lines, names, dates and formulas know of each other on every shape of the screen, and what finds no good place there stays away
(our supercluster in *Everything*, and on an upright or nearly square screen in *Cosmos* too); a card at the pointer never covers what it speaks of; Esc leads back from an icon one flew to. Left: names stand over
the broad blades, where the picture has nothing darker beside them.

## G3 No arcs

The arcs that leap through the inside of the curve, beside the human branch and under the axis of the unrolled views are redundant: they go from every view, with
their mesh and the part of the shader that draws them. **The chain of causes stays**: each turning point is a bead on the curve itself in the colour of its tier, with its name
as now. The one light that runs from the Big Bang to now runs **along the curve**, and each bead shines as it passes. Touching a bead lights its causes and
effects: those beads shine, and between them the stretch of the curve. "Why are you here?" walks as before; the links taken stay lit on the curve.

**Formulas** stand white, beside the moment they rule, on the inner side of the curve (or under the axis), joined to it by a short grey line, at most three
in a view, over nothing else. Pointer and click as now.

**The rules are white and grey in every panel:** law card, list, column "rules at work here", old formulas. In a law's picture the law's curve is white, what was
measured grey points, the miss a darker band; no tier colours. What a law is about may still be said in words.

Built on 28 December 2026: the arcs are gone from every view, with their mesh and their part of the shader; each turning point is a bead on the curve itself, one light runs along it, a touched bead lights the stretch to its causes and effects, and at most three formulas stand in white beside their moments (none in "Everything", as the sketch shows none). The law card, the list, the column and the laws' pictures are white and grey. After the join: under each formula stands in words what it says, or after it in one row where the room under the names is low; it keeps off names, dates, icons and their lines, and where a view has no room it waits until one comes nearer. Left: on an upright screen "Cosmos" has no room for a formula, and the one in "Stars" stands over the blades on a dark ground of its own.

## G4 The map: gold, fading to grey

The land and its people no longer carry red, green and blue. Each light is coloured by the same thing its height says: what its people own, and how
many watch them. Dark grey (0.28, 0.29, 0.32) below $1,000, mid grey (0.46, 0.48, 0.51) at $10,000, pale grey (0.72, 0.73, 0.75) at $100,000, pale gold (0.95, 0.85, 0.60) near
$600,000, gold (1, 0.72, 0.26) from $1 million, and brighter the more; the famous gold too, by how many watch them. Smooth between, by the logarithm. The steps
must be seen from far: a few bright gold heights over a wide quiet grey. The ground and the mist round it neutral dark grey, not navy.

In every lens the same rule: the powerful and the seen are gold, the rest fades. *Power*: the lands that hold most shine gold, by their share. *Attention*: the most watched
are gold. *Money*: owners and profit above 10% gold, the rest grey. Red, green and blue stay only **inside what is made of it** and moves or lies open: a
stream of oil, of grain, of software; a head. If a lens looks like a field of red, green and blue lights, it is wrong.

Words: "Green feeds, red makes, blue knows. Drag the sea." and the keys "feeds and cares · makes and moves · knows · famous" fall. New, for example: "Gold owns most, or is
watched by millions. Drag the sea." and a key as one bar from grey to gold with "$1,000 · $100,000 · $1 million". What people live from stays in the cards.
Change what follows from it: the walk through the present (`frontier-narration` or as it is called; not the spoken tours), `Help`, `README.md`, `Docs/FRONTIER.md`,
`Docs/handoff/forms.md` where the map's colours are named. List every sentence you changed.

Built on 28 December 2026: on the map the lands, lights, stars, rivers of money and of states and the closed companies now go from dark grey to gold by what is
owned, held or watched, the key is one bar, and red, green and blue are left to goods at sea, an opened company and the cards. After the join: under Power and Attention the sparks
of single owners are grey too, and the sea falls when the lens changes. Left: among single people on poor ground
the grey is dim.

## G5 Every human head is blue

Face, glass and mind of every head that stands for a person are blue (`GraphStyle.Humans` and its lighter and darker tones), awake or asleep, near or far, in every view: who will still be
in office, chiefs, the richest, the tribe, a person in the Tree, "You", the head at the wing, the made-up life. Wealth shows as gold beside or round it (the
ring, the plates, a gold brow), a state as steel ring or ground, never as the head's own colour. Light that runs through a mind may carry the colour of
what it is about. **Our ancestors** (Hominins): living matter in which mind grows: the face goes from green to blue with the size of the brain, from a third of a
litre (green, a small blue mind) to 1.35 litres (all blue); *Homo sapiens* is all blue. Solid and loose plates in "Who stays" keep their meaning. The older economy scene
follows when order S30 is in: do not touch `Economy/*` now, but list its heads that are not blue, with file and line.

Built on 28 December 2026: every human head outside `Economy/*` is blue with a pale edge (Who stays, map, tribe, Tree folk, people in the Tree, You), with gold or steel rings at the neck in Who stays,
a gold heart for wealth in a mind, and forebears turning from green to blue with their brains; what they made, the hand axe and the hearth, is blue as well. All heads in `Economy/*` were already blue (`Economy/Layers/Hill*Layer.cs`).
Left: the flat heads of map, tribe and Tree folk have less form than the 3D heads; the gold in a founder's mind reads as a flat disc.
