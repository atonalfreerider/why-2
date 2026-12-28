# S30 · The older economy scene, cut from solid stone

From track 1, 27 December 2026 · for track 2 · done, 28 December 2026

**Why.** The owner asked for the graphics to be completed. The older economy scene is the last place still drawn as thousands of lines of a hair's breadth, laid over each other in up to forty layers. Nothing in it could be told apart, and it looked like another program than the views beside it. What becomes of the scene as a whole is still the owner's decision ([1-theory.md](../1-theory.md), part 7); until then no view, no number and no spoken word of it goes.

**What.** One view, one thing. Every view of the hills is the same solid land with one subject on it.

## What stood already when this order was written

- **The land** (`Economy/Draw/HillGround.cs`): one body of facets, a strip for every three years, every industry a ridge, every layer a terrace, cut off at the year shown. It hides what is behind it. Row `wave.land` of the table says how bright it is in a view.
- **The table** (`Emphasis/EmphasisTable.cs`): in the hill views everything is 0 that is neither the ground nor the view's subject. This is the place to decide what a view shows.
- **Roads** (`Economy/Draw/Bands.cs`): many flows become a few broad roads of cut plates. Flows of one kind between the same two places are added up; the largest are drawn, each as wide as what it carries; `Drawn` says how much of the whole that is. First used for the ties of the encounters (`HillLandscapeLayer.Social`): copy it from there.
- **Pieces** (`Economy/Draw/Cut.cs`): `Cut` builds facets (`Tri`, `Quad`, `Plate`, `Stone`, `Slab`, `Ring`, `Blade`, `Splinter`), `CutPiece` draws them; `CutPiece.Follow(key)` obeys the table.
- **Words at the foot** (`UI/HudPresetBar.cs`): five chapters and the views of the chosen one, no boxes. Title, key and year stand on a soft shade, no frames.

## Rules for every part

1. No line thinner than three pixels carries anything, and nothing is a wire body. Allowed stay: the white crest, the thin leader of a name, and in 1972's view the outline of today's crest.
2. At first glance at most 14 names, the names on the cut face among them. No name lies on another, and none sinks into the ground: a text of one's own takes a material with `unity_GUIZTestMode` = Always (see `raisedText` in `HillWaveLayer`), or it goes through the label system.
3. At most 30 roads of a kind. Where not all is drawn, the key says so in a few words, with the number from `Drawn` ("the 24 widest, 81 of 100 dollars").
4. The colours are the scene's own: rose wants, ice blue fears, gold owners and what is saved, blue people and wages, steel the state, white what is looked at, red raw matter. Few facets, each one meant; light only on the edges where a form turns.
5. What can be pointed at and clicked today can be pointed at and clicked afterwards, and shows the same words.
6. Every number stays as it is computed now. The spoken words of the tour (`text` in `economy_tour.json`) and what they point at stay: read the stop of your view before you leave something out. A key or subtitle that speaks of lines is put right in few plain words.
7. Meshes are filled again only when the year, the selection or the view changes, never each frame, and are destroyed with their owner.
8. Each part touches only its own files, its own rows of the table and the words of its own views in `HillPresets.cs`.

## The parts

**A · Money.** `HillCaptureLayer`, `HillActivityLayer`.
- *Who keeps it* (capture): the dollar splits at every market. Wages as blue roads back to where the workers stand, the owners' part as gold roads up to a ring of cut gold plates over the summit (as wide as the surplus), taxes as steel roads down the cut face into the bedrock. Bundled by hill, small hills with their layer. The bar "Of each household dollar" stays.
- *Rivers*: spending as rose and ice-blue roads side by side from where people live to the markets that sell to them, about 15 pairs; the eight largest markets keep their names with want and fear in dollars, none cut off by the ground.
- *The groups of people* (activity.markers, in people, encounters, betrayal): small blue stones on the slopes, not dots; a chosen one is lit.
- *The firms* (activity.halos): cut gold stones on their ridge, sized by market value, about 20 of them in *Layers*, *1972* and *Firm spending*; no rings, no fields of points.

**B · Hills and moves.** `HillLandscapeLayer`, `HillMomentsLayer`, and `Drift` in `HillMobilityLayer`.
- *Layers* (landscape): the industries by name on their hills, the eight largest at first glance, the others when one comes near. The government's key moments (the owner's own wish: rules as ground the economy has to adapt to) as solid upright plates across the ridge they touched, in the colour of their kind, as high as the score: those of the last three years and the strongest before, at most 24, at most five named. No names of companies here.
- *Class* (people): beside the stones, on each hill a gold road up or a rose road down where its groups climbed or fell in ten years, as wide as the people it carries; the two largest moves named.
- *Encounters, One betrayal*: the roads stand; the cheated pair in the betrayal must be found at a glance.
- *Supply chains* (roots): the 20 widest purchases between industries as roads over the land (they ran under it, where nobody sees them now); title, subtitle and key say so.

**C · State and firms.** `HillFoundationLayer`, `HillStrategyLayer`, `HillRegimeLayer`.
- *Bedrock* (foundation): the four layers of federal spending as solid slabs under the land in steel tones, interest in dull gold, its years as steps on the right side; taxes as at most eight steel roads falling in, programmes as at most 16 roads (ice blue pensions and health, blue schools, police and roads, gold interest) from cut pillars to whom they serve. The rules: at the foot of each hill on the cut face a steel plate as high as Jev judged it regulated, and a gold one beside it as high as it shapes its own rules. No strands across the picture.
- *Firm spending* (strategy): the chosen firm alone sends out its roads (suppliers, workers, investment for wants and from fear, owners, state) with its white arrow; the other firms stand as gold stones that can be chosen.
- *Other states* (regimes): the summits as cut crowns, gold or steel, instead of rings; the slabs of the state solid.

**D · The wave through time.** `HillSweepLayer` (overview).
- Every industry a cut stone instead of a ball of wire, its volume as now; firms as cut gold stones close around it; what is only estimated darker and without lit edges instead of dotted. The way back through the years as a row of thin plates per layer, each as large as the layer was that year. Spending, pay and the state's flows on the right as roads of plates. At first glance about 14 names: the ten largest industries and four firms; the others when pointed at or near. The layers' names stay.

**E · Companies, attention, one life.** `HillWaveLayer` (not the ground, not the face), `HillSocialLayer`, `HillPersonLayer`, `HillYouLayer`.
- *Companies live and die*: each company's life as a narrow road of plates over its ridge in the colour of what it sells to, broader with its value; a failure ends in a broken plate, a purchase bends into the buyer. The 30 most valuable and all that ended in a named fate; at most ten names.
- *Attention*: the most followed as white cut stones sized by followers, the loop as its four broad roads, at most eight names; no threads.
- *Ladder*: the life as one road of plates (blue on wages, gold in control), its events as small stones on it, the parents' rung as a thin white rail of plates.
- *You*: the money roads and the futures as plates; no words in the ground.
- *Families* (section): about forty lives as flat strands of plates, partners joining, a child beginning where they meet; nothing else in the picture. If that lies in the lines of the road (`Humans/Smv`), say so and leave it.
- *1972*: the land, the outline of today, the shares; nothing else.

**Check.** Every view of the part at 1920x1080 and 1080x2160 before and after, at full size, with the pointer on one thing and one thing chosen; the year 1972 once in a view of the wave; `look.py check`; the tour's stops of these views (suite `economy-tour`), the pictures of all views (suite `economy-views`) without a problem. Time for a frame no longer than before.
