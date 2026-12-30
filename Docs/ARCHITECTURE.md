# why-2 architecture

A causality graph from the Big Bang to the present moment: a clock of deep time that becomes a straight
human branch at 3 o'clock.
This document is the contract between the core (`Assets/Scripts/Core`, `Assets/Resources/Shaders`) and the
layers (`Matter`, `Life`, `Humans`, `Director`, `UI`).

## Visual grammar

| Axis / channel | Meaning |
| --- | --- |
| Path (clockwise) | Time. From the Big Bang at 6 o'clock (`u = 1`) the path runs clockwise around a circle on the super-logarithmic clock `Ft(t) = t^(t^(-1.4 - 2.39t))` (life begins near 10 o'clock). At 3 o'clock (5000 years ago, the dawn of civilizations) it is not a clock anymore: the human branch leaves the circle on a straight tangent line with near-linear time, ending at the present moment. Life and matter dissolve before the branch; only our lineage rises into it. |
| Radius (`rho`) | Relevance to us. `rho = 0` is the inner track (our lineage). Other matter, species and peoples split off outward and fade. |
| Height (`y`) | Hierarchy: matter (bottom), life (middle), humans (top). Inside the human layer, lifelines rise and fall with modeled social market value. |
| Hue | Exclusively the level: red = matter, green = life, blue = humans. Everything else (text, UI, ticks) is neutral grey/white. |
| Intensity / bloom | Highlight and attention (director mode, our lineage, famous figures). |
| Alpha | Dissipation with distance from our lineage, out-of-focus time, level of detail. |

## Data space

Every vertex is stored in **data space** `(u, y, rho)`:

* `u` - clock arc in `[0, 1]`, `u = DeepTime.Arc(yearsAgo)`; `1` = Big Bang, `0` = now.
* `y` - height (`GraphStyle.MatterY`, `LifeY`, `HumansY` + offsets).
* `rho` - offset outward from the base path (`>= 0` for content, negative for axis labels).

The vertex shader (`Assets/Resources/Shaders/WhyCommon.hlsl`, mirrored exactly by `GraphWarp.ToWorld` in C#, compiled by Burst: `Core/WarpMath.cs`)
maps data space to world space through the **warp**.

**Base path** (`GraphWarp.BasePath`): arc length `sigma(u)` from the Big Bang -

```
sigma = (1 - u) / (1 - uH) * R0 * 3pi/2                          (u >= uH, the circle: 6 -> 3 o'clock)
sigma = sigmaH + L * (ln(yaH + CH) - ln(ya + CH)) / ln((yaH + CH) / CH)   (u < uH, the straight branch)
```

with `uH = Arc(5000 years ago)`, `L = 8` world units and `CH = 400` years (`GraphWarp.BasePath.BranchLength`, `BranchLogOffset`: close to linear time over the last few centuries).

**Lens** (`WarpState`): a focus `uF`, `unroll` in `[0, 1]`, and a time window (`C` log offset,
`lnYaF = ln(yaF + C)`, `kLin` world units per ln unit). Arc length from the focus:

```
ya   = AgeU * Ft(u)                                 // years ago, recomputed in the shader
sLin = kLin * (lnYaF - ln(ya + C))                  // lens time: log for small C, ~linear for large C
q    = (sLin(yaH) - sLin(AgeU)) / sigmaH            // how much the lens stretches the circle part
m    = (q^(unroll^2) - 1) / (q - 1)                 // time remap: trails unroll, circle part grows geometrically
s    = lerp(sigma(u) - sigma(uF), sLin, m)
```

Geometry: the circle part bends around the focus with radius `R' = R0 q^(unroll^2) / (1 - unroll)`
(the denominator floored at `1e-3 q`), so it always turns `(1 - unroll)` of the clock's 270 degrees and
unrolling only ever opens the clock; the branch stays straight. The CPU derives the junction frame
(`_WhyJ`: position and tangent where circle meets branch, at `s = sH`); the shader then places
`s >= sH` on the line `PJ + TJ (s - sH) + rho' NJ` and `s < sH` on the circle through the junction.
At `unroll = 0` this is the base path; at `unroll = 1` the lens window is a straight timeline tangent
at the focus (past to the left, present to the right when viewed from inside). Re-scaling is only
animating these globals (`GraphWarp.AnimateTo`), with zero mesh rebuilds.

**Handoff fade**: `GraphStyle.HandoffFade(u)` (C#) / `WhyHandoffFade(u)` with material property
`_HandoffFade = 1` (`GraphMaterials.FadeBeforeHumanBranch`) dissolve life and matter between 5 million
years ago and the handoff. Labels opt in with `LabelSpec.HandoffFade`.

## Rendering

* URP (`Assets/Settings/WhyURP.asset`), HDR, MSAA 4x, post-processing volume created at runtime
  (bloom, neutral tonemapping, vignette, and the mirror on the sea of the present). A build leaves out every effect that no
  volume profile in the project uses, and it cannot see the one made at runtime: `Assets/Settings/WhyPost.asset` (desktop) and
  `WhyPostXr.asset` (headset) stand for it. An effect added in `GraphRoot.SetupPostProcessing` has to be added there too.
* `Why/Line` - screen-space expanded polylines with miter joins and analytic anti-aliasing; width is
  `widthPx + widthWorld * pixelsPerUnit`, so lines never vanish at huge scale and thicken close up.
  Additive blending, HDR color -> bloom.
* `Why/Surface` - filled bands (alpha blended) with radial dissipation and optional nebula noise.
* `Why/SpaceBlade` - space as the wheel of a radial compressor in the red layer (`Matter/ExpansionGridLayer.cs`): ten
  blades, each a thousand times wider than the next. One mesh of faces and one of lines serve every view. A vertex only
  says which blade it is on, how many panels along it and how deep under its rim; the law (`WhySpace.hlsl`) places it, so
  the blades of one view turn into those of the next without a jump. A blade is a folded wall: from its bright rim flat
  panels hang straight down and have no end. Their light falls off with depth and is gone 110 units down (one unit of
  the scene is one of Unity's metres), while the mesh goes on to 200, so nobody sees a wall end (`BladeForm` in
  `Matter/SpaceShells.cs`: the same numbers for the mesh, the shader and the code). Between two rims lie the lines of
  the sizes between them as on logarithmic paper: two clear ones at ten and at a hundred times, finer ones at two to
  nine times where the next one is far enough away on screen, and others across. The walls are drawn twice: first what
  stands whole and hides what is behind it, then what is about to go, which hides nothing (`_Part`). `Why/SpaceDepth`
  then sets the depth back, so that bodies, strands and names lie over the blades they stand on. `Why/SpaceThread` is our own matter along our own line, `Why/SpaceLead` the thin line from an icon to its moment
  there, `Why/SpaceFlash` the point of light the opening begins with. The powers of ten at the rims and the three times
  ten in one gap are names like all others (`Matter/SpaceTens.cs`, `LabelSpec.Mark`), but they look for their places
  together: the cheapest row over all blades (steps in from the tip, bends, icons of another size beside it), else over
  every second or third, among the places the label system and the icons leave free.
* The law of space is written twice, in `Matter/SpaceLaw.cs` and in `WhySpace.hlsl`:
  with `s` from the root of a blade to its tip, in e-folds, `along(s) = start + a (1 - exp(-s / c)) - b s` and
  `outward(s) = depth (exp(s) - 1)`. `start` is where our own line had the size of the blade; it runs with the line at
  first, then turns over and bends back, ever farther out. No two blades cross. The smoke check `space-law` draws the
  shader's answers and compares them with the code's in every view; `space-sight` compares the blade read out at a point
  of the screen (`Matter/SpaceSight.cs`), its room and its light with what is drawn there; `scale-of-space` wants a reading in the three views of
  cosmic time; `space-tens` lists the blades whose number found no room and fails if a name pushed one out that had a place.
* `Why/Packets` - the things that move along paths (money, goods, capital, people, promises: `PacketKind`) as small
  marks marching from each lane's source to its sink (`PacketMeshBuilder`). Lanes are expanded on screen as `Why/Line`'s
  polylines are, optionally kept a few pixels to the right of their travel so the two directions of a two-way lane pass;
  the fragment shader draws the packet nearest each pixel, placed from the lane's distance and the flow clock alone, so
  a mesh is built once and costs no CPU a frame. Alpha blended (`GraphMaterials.Packets`).
* Two shader clocks (`WhyCommon.hlsl`): `_WhyFlowTime` (`FlowClock`) never stops while the app runs - a frozen year, a
  paused tour or replay and `Time.timeScale` do not hold it - and counts from a capture's first frame, so recordings
  repeat. It is published modulo 4096 s (a float holds half a millisecond); periodic motion takes its phase from
  `WhyFlowCycles(rate)`, which keeps the wrap seamless. `Why/Line`'s flow pulses and `Why/Packets` run on it.
  `_WhyTime` (Unity's scaled `Time.time`, set by `Highlighter`) drifts `Why/Surface`'s noise.
* All meshes use 32-bit indices and infinite bounds (the vertex shader moves vertices).

### Line vertex layout (`LineMeshBuilder`)

| Attribute | Format | Content |
| --- | --- | --- |
| POSITION | float3 | data position of this point |
| TEXCOORD0 | float3 | data position of the previous point (== this for the first) |
| TEXCOORD1 | float3 | data position of the next point (== this for the last) |
| TEXCOORD2 | float4 | side (+-1), width px, width world, highlight id |
| TEXCOORD3 | float2 | intensity (HDR multiplier), flow (0..1 causal pulse) |
| COLOR | unorm8 x4 | tint rgb, alpha |

### Surface vertex layout (`SurfaceMeshBuilder`)

| Attribute | Format | Content |
| --- | --- | --- |
| POSITION | float3 | data position |
| TEXCOORD0 | float4 | highlight id, intensity, across (0 inner edge .. 1 outer edge), noise amount |
| COLOR | unorm8 x4 | tint rgb, alpha |

### Packet vertex layout (`PacketMeshBuilder`)

A lane's points are written in the order of travel. A cycle is one gap between packets: a lane at `r` packets a second
and speed `v` has `r / v` cycles per unit of path, and its packets stand where `frac(cycles + seed - WhyFlowCycles(r))`
is one half.

| Attribute | Format | Content |
| --- | --- | --- |
| POSITION | float3 | position of this point (data space, or object space with `_Raw`) |
| TEXCOORD0 | float3 | position of the previous point in the order of travel (== this for the source) |
| TEXCOORD1 | float3 | position of the next point (== this for the sink) |
| TEXCOORD2 | float4 | side (+-1), size px, size world, highlight id |
| TEXCOORD3 | float3 | intensity (HDR multiplier), kind (`PacketKind`), offset px to the right of travel |
| TEXCOORD4 | float4 | cycles from the source, cycles to the sink, packets a second (`FlowClock.SeamlessRate`), seed |
| COLOR | unorm8 x4 | tint rgb, alpha |

### Blade vertex layout (`ExpansionGridLayer`)

| Attribute | Format | Content |
| --- | --- | --- |
| POSITION | float3 | the size (log10 of the metres across: a blade's, or that of a line between two), panels along it, units under the rim (below 0: the outer edge of its lip) |
| TEXCOORD0 | float4 | the blade's rank; highlight id; which corner of the facet, or the side of the line (+-1); the facet's number, or the end of the line's piece (0, 1) |
| TEXCOORD1 | float4 | of a facet: its row. Of a line: its other end (panels along, units under the rim), its strength, and between two blades the powers of ten to the next line (below 0: it runs across) |

`SpaceLod` (`Matter/SpaceLod.cs`) says what a point of a blade stands for: a panel spans a quarter of how far away things
are on its blade, wherever it is. The grid publishes a reading of the middle of the screen from `Tick`; the pointer
(`SpacePointer`), the HUD's key and the probe (G) read any other point through `ExpansionGridLayer.Read`, which follows
the look to the first blade it meets. A reading is shown only where the blade there has at least a tenth of its light
(`ExpansionGridLayer.Shows`), never in a headset or while the graph grows from the Big Bang.

## Highlight ids

Ids are exact integers stored in floats (< 2^24). `Highlighter` uploads up to 8 inclusive id ranges
with a glow multiplier, plus a global dim factor for everything not highlighted.

| Range | Owner |
| --- | --- |
| 0 | never highlighted (axes) |
| 1 .. 999 | matter (`GraphIds.Matter(index)`): the bodies from 1 on, the epochs from 101 on, and 961 .. 999 the shells of space that are no body's (`SpaceShells.Ids`) |
| 10 000 .. 19 999 | tree of life, `10 000 + preorder node index` (10 000 .. 13 103 for the TimeTree's 3104 nodes); a clade is a contiguous range; our lineage (root -> Hominidae) is `[10 000, 10 000 + depth]` because the human-bearing child is always ordered first |
| 19 000 .. 19 005 | the tree's outline along its outer edge (`LifeLayer.OutlineId`, from the free top of the life range): 19 000 outside the mass extinctions, 19 001 + k the dip and rebound of the k-th (`LifeLayer.DipIdBase`, oldest first: end-Ordovician .. end-Cretaceous). A mass extinction's `lifeevent:` anchor carries its dip's id and those of the dips nested in its window (the end-Permian's holds the end-Triassic's); the layer logs an error if the nodes' ids ever reach 19 000 |
| 20 000 .. 29 999 | the farm (`FarmLayer`, the range its strata emphasis follows): `+0..4` livestock streams, `+50` cropland, `+100..` the domestications; `farm:all` is `[20 000, 20 099]`. The wild mammals stream is 29 000 (`farm:wild_mammals`): outside `farm:all`, so the two never light each other, but inside the farm's range, so highlighting it brings the faint farm stratum (the stream included) back to full strength |
| 50 000 .. 50 047 | calorie flow (`TrophicFlowLayer`): 16 per time slice (Devonian, Jurassic, Miocene) |
| 1 000 000 + c * 100 000 | civilization `c` block: `+0` band, `+1..999` figures of that civ (`GraphIds.Figure`), `+1000..` lifelines ordered by birth date (a generation is a contiguous range) |

## Anchors

`Anchors` maps keys to data-space points (+ id range, label, tier, blurb). Keys follow `kind:id`:
`matter:`, `epoch:`, `clade:`, `lifeevent:`, `leaf:`, `civ:`, `figure:`, `war:`, `gen:`, `smv:us`,
`smv:wave` (economy: the road of lives at the year shown, where the wave fans out; registered by SmvLayer),
`time:<yearsAgo>`, `now`. Layers register anchors while building; the director, labels and camera
resolve them through `GraphWarp.ToWorld`.

## Layers

Each layer derives from `GraphLayer` and builds in two steps so loading never blocks:

1. `Prepare(GraphContext)` - runs on a worker thread: parse data, lay out, fill builders.
   No Unity object APIs here (math structs are fine).
2. `Upload(GraphContext)` - main thread: create meshes/renderers from the builders, register labels.

`GraphRoot` loads text assets on the main thread and prepares the layers on worker threads. Everything below `Order` 30
begins at once; above that each ten is a tier, and a layer waits until all lower tiers are done. One that names what it
reads of others (`Needs`: the keys it is shared under) waits for that alone. What lower tiers have prepared is uploaded
meanwhile, for a share of every frame. Three rules follow:

* A layer's `Prepare` may read what lower tiers have shared (`GraphContext.Shared`), never what its own tier shares; and
  if it has `Needs`, only what stands there. Share a thing when it is whole: whoever needs it begins that very moment.
* Its `Upload` may read what its own and lower tiers have prepared. What a higher tier fills is there when
  `GraphRoot.Loaded` is raised.
* A layer whose `Prepare` or `Upload` throws stays dark and is not ticked; the rest goes on, and the log names it.

`look.py race` finds breaches of the first two. The log says after every start what took how long: `[Why] loading:` and
`[Why] preparing:`.

## View presets

`ViewPresets` defines named focus states (`overview`, `rules`, `cosmos`, `stars`, `earth`, `life`,
`complex_life`, `permian_triassic`, `mammals`, `kpg`, `hominins`, `prehistory`, `civilizations`, `modern`,
`footprint`, `smv`, `present`): a time window, unroll amount, log offset, radial/height scale and a camera pose.
The number keys, the HUD and the director all go through `GraphRoot.Focus(preset)`. Two narrow lenses frame the
mass extinctions, where the tree narrows with the species lost and regrows over the recovery, at a scale where the
rebound reads: `permian_triassic` ("The Great Dying", 300 to 170 million years ago: the end-Permian collapse, its
75-million-year rebound and the end-Triassic inside it, about half the screen where the complex life lens gives it a
twentieth) and `kpg` ("The asteroid", 100 to 30 million years ago: the end-Cretaceous and its 10-million-year
rebound, 14% of the lens where the mammals lens gives it 3%). They have no number key; the tour's `great_dying` and
`chicxulub` stops use them.

## Portrait / vertical mode

Tutorial videos are also recorded at 9:16 for phones. Landscape is the authored layout; every portrait branch
is keyed off `ScreenLayout.IsPortrait`, so landscape poses and layouts are untouched.

* **`ScreenLayout`** (Core) is the one source of truth for the screen shape: `IsPortrait` (height / width above
  1.05 turns portrait, below 1 / 1.05 turns back), `Aspect`, `SafeArea`, `UiScale` (short side / 1080) and
  `LabelScale` (graph labels: `UiScale`, times `PortraitLabelZoom` = 1.5 in portrait). `Refresh()` re-reads the
  screen at most once per frame and bumps `Version` / `OrientationVersion`.
* **V** (`ScreenLayout.ToggleVertical`) switches to 9:16 and back. In the Editor it sets the Game view to a fixed
  1080x1920 size (`Assets/Scripts/Editor/PortraitGameView.cs`, which drives the internal Game view size list by
  reflection; also the menu **Why > Game View > Portrait 1080x1920 / Landscape 1920x1080**). In a player it opens
  a 9:16 window 90% of the display height (e.g. 547x972 on a 1080p display) and restores the old window after.
  Record 1080x1920 videos from the Editor (that menu, or Unity Recorder at 1080x1920), not from the player window.
  A window resized to portrait by hand is laid out the same way.
* **Canvases**: `UiFactory.CreateCanvas` adds `CanvasLayout`, which (before the scaler runs) switches the scaler
  between the landscape reference (1920x1080, matched to the height) and the portrait reference
  (`UiFactory.PortraitReference`, 500x889, expanded): a 1080x1920 frame draws 2.16 px per canvas unit, so the
  13-unit HUD text is 28 px and the tour's 17-unit narration 37 px. `UiFactory.CanvasSize` / `CanvasScale` give
  the canvas the screen is about to have, for layouts made on the frame the screen flips.
* **Re-framing**: when `OrientationVersion` changes, `GraphRoot` re-applies the current preset for the new shape
  in LateUpdate (warp and camera over `GraphRoot.ReframeSeconds`) and then raises `OrientationChanged`: the
  director re-frames its stop and moves its panel, the figure tracker holds its glide until the flight ends.
* **View presets** (`ViewPreset.Pose()`, `PortraitFraming`):
  * `Turn` (unrolled windows, the default): the camera turns 90 degrees to look along the timeline into the past,
    pitched 50-60 degrees; distance and target are solved so the stretch the landscape view shows fits between
    the HUD bars (normalized device y -0.48 .. 0.76), then the view slides outward until its nearest row starts
    0.4 units inside the base path. Relevance (rho) runs across the screen, outward to the right.
  * `Narrow` (the human family, `civilizations`, `modern`, `present`, `smv`, `footprint`: views that run from west to east
    up the screen, or whose message is height): the landscape orientation stays, the time window
    is squeezed to the portrait width, the camera steps back 1.25x and heights get 1.5x.
  * Polar: the whole clock (`overview`) steps back until `PortraitWidth` (13.5 units) fits across; one arc of the
    clock (`life`) looks down more steeply (`PortraitPitch`) with its band of relevance (`PortraitRho`) fitted
    between the bars, instead of stepping back until the far side of the clock shows.
  * Time direction therefore differs: turned views put the past at the top and the present at the bottom, narrow
    and polar views keep the landscape convention (past at the left). This is deliberate; the narration never
    relies on left / right.
* **UI**: the HUD re-flows (title beside the buttons, the preset bar in balanced full-width rows along the bottom,
  legend and readout above it, the help sheet in one column); the tour panel is a full-width sheet docked at the
  bottom (above the legend) or the top (when its anchor sits low), and anchors are framed a little above the
  middle; the figure tracker's panels become sheets under the title, and its people list starts hidden (F). While
  following a figure, the glide keeps the current moment of the life between the card and the bottom bar (from
  birth just under the card to death just above the legend); the camera travels only the share of the lifeline
  that does not fit there.

## Scenes

`GraphRoot` builds one scene, named by its serialized `scene` field: `why` (the causality graph, `Why.unity`, the
default) or `economy` (`Economy.unity`). Layers and modules are still discovered by reflection, but only those that
belong to the scene are created: `[GraphScenes("why", "economy")]` on a type lists its scenes, and a type without it
belongs to `why` only, so new scenes cannot change the causality graph. `ViewPresets` keeps one catalog per scene
(`ViewPresets.Initial` is the scene's `overview`); the tour (`Data/Walkthrough/tour` or
`Data/Walkthrough/economy_tour`), narration folder, help sheet, legend and title follow the scene.

Shared by both scenes: `TimeAxisLayer`, `HumanWorldLoader`, `SmvLayer`, the HUD, the lens, the director and the loading
overlay. `SmvLayer` publishes the finished United States population as `SmvPopulation` (shared key `smv.population`) and
asks the shared key `smv.style` for an `ISmvLineStyle`; a layer of another scene with an Order below 30 can publish one to
run its own model on the finished population (inside `SmvLayer.Prepare`) and restyle every lifeline point. The causality
graph publishes none, so its lines are unchanged; `SmvSimulation.MarriageLog` records every marriage for such models.

### The landscape: geometry beside the timeline

The economy scene stands its hill country on the road of lives (`EconomyStage.Land()`, a `LandFrame`;
`Docs/ECONOMY.md`): the land's origin is the road's present, and its z runs with the road's time:

* Materials made with `GraphMaterials.Raw` set `_Raw = 1`: `WhyPlace` in `WhyCommon.hlsl` then places vertices through the
  renderer's transform (`TransformObjectToWorld`) instead of the warp, with no lens fade. The land's meshes are built in
  the land's local frame (`LandFrame`) and their GameObjects placed in it.
* Most hill layers (`Layers/Hill*.cs`) stand on one ground, `Draw/HillGround.cs`, which `HillWaveLayer` draws; ten of
  the 26 views do without it. How bright each part stands in each view is a row of `Emphasis/EmphasisTable.cs`, so a
  view change eases alphas.
* `Land/LandService` holds a snapshot per year (layout, players, money, season, circuit), built by `LandModelLayer` at
  load and on a worker when the year changes. `LandViewLayer` drives the shared view state (`LandView`) from the focused
  preset's `ViewSpec` (`EconomyViews`).
* `Anchor.Fixed` and `LabelSpec.Fixed` hold world positions; `Anchor.WorldUnder(warp)` resolves either kind. A land label
  shows while its view lists its label group and the group's alpha is at least 0.3 (`LabelSpec.Hidden`).
  `LabelSystem.SetText` changes a label's text after it was added (live readouts). While `LabelSystem.DataLabelsHidden`
  is set, only fixed labels are placed: the economy sets it in every land view, so the road's labels step aside.
* `ViewPreset.FixedTarget` / `FixedYaw` aim the camera at a world point under the scene's one shared lens, so the road
  never moves between views.
* `LineMeshBuilder.AddFlowPath` writes a path phase into the flow attribute (2 + distance): the line shader then moves
  flow pulses along the path itself rather than along time (the mobility streams, a person's wants and fears).

Label placement is deterministic: equal priorities break ties by text and position (layers add labels from several
worker threads, so insertion order alone is not reproducible).

## The present (`Assets/Scripts/Frontier`, `Why.Frontier`)

The branch ends in the present. `FrontierRoot` places a world of its own south of Now, in the same scene and under the same
camera; its layers build in **frontier space** (x west to east, y up, z toward the clock) with `_Raw` materials, so the warp and
the lens never touch them. What the rest of the graph needs to know:

* **Who has the screen.** `FrontierRoot.Here` is the one answer. While it is true the clock's title, key, time track, number
  keys and names step aside (`Hud`, `LabelSystem`), and the present's own interface stands (`UI/Frontier/`). A guided tour
  keeps the screen for itself.
* **`_WhyBack`** (global, 0 to 1, from `FrontierRoot.Back`): how far the clock's lines and surfaces have stepped back while the
  camera is over one land or before the Tree. `WhyCommon.hlsl` multiplies it into every warped surface and line.
* **`_Presence`.** The lands stand only on the clock's own path. Where a view unrolls time they fade.
* **One ground, two languages.** `FrontierLaw` and `FrontierLand` (C#) mirror `WhyFrontier.hlsl` (GPU): a place's rank, its
  wealth and its height come out the same on both sides. Change both or neither.
* **Ground under the camera.** `CameraRig.Ground` and `CameraRig.Floor` let the rig zoom to the land under the pointer and
  never through it, from 14 units away to 2 thousandths of one.
* **Tab** is `GraphRoot.ToThePresentAndBack`.

**Three ways to see it, one moment.** `FrontierMode` holds which one stands and how far one has given way to another. The actors,
what is picked, the question asked (`FrontierState.Lens`) and the year belong to all three. `FrontierArrival` opens the present in
the Tree, after a glance at the lands, unless the viewer has chosen a way or touched something.

| Way | Folder | Its contract |
| --- | --- | --- |
| **Why**: the Tree | `Frontier/Chain`, one person in `Frontier/Person` | [CHAIN.md](CHAIN.md) |
| **Where**: the lands | `Frontier/Frontier*.cs` | [FRONTIER.md](FRONTIER.md) |
| **What next**: the river | `Frontier/Next`, the engine in `Tools/frontier/predict` | [frontier-review/PREDICTION.md](frontier-review/PREDICTION.md) |

**How the Tree is made.** Nothing in it is placed by hand; every picture follows from the data and one law.

1. `ChainNet` reads `chain.json` and `chain-past.json`: things, needs, gates, owners, for today and six past years. A thing that
   exists in several years is one `Node`, so that it can glide from one year's place to the next.
2. `ChainTreeLaw` works the law out, on worker threads: how high each thing stands (steps of work beneath it), which limb it grows
   from, how many leaves it carries (drawn as cut plates), and where every crown finds room. `ChainTree` holds the result for a year or for a pick, and what
   is seen eases from one to the next.
3. `ChainGpu` hands places, sizes and states to all shaders in one buffer (`WhyChain.hlsl`, `WhyTree.hlsl`). A leaf, a fibre or a
   drop finds its own place there, so fifty thousand leaves move without the processor touching one of them.
4. Layers draw: wood and sap, leaves and those who work, the ring of owners, names, the small Trees of past years.
5. `ChainState` says what is picked and what is stopped; `ChainScene` says which play has the stage (a moat from near, a law, a push,
   a look ahead). Only one plays at a time, and everything else makes room for it.

`ChainField` holds what is not part of the network but acts on it: moats, laws, pushes, growth, and what became of firms like these
(`moats.json`, `field.json`). `ChainShift` lets it act: leaves open and fall one by one as every trade grows faster or slower than the whole.

## Heads (`Assets/Scripts/Heads`, `Why.Head`)

People are heads, wherever they stand: a face, and a mind one sees through a vault of glass ([handoff/forms.md](handoff/forms.md)). `Head` is one of them
with its material (`WhyHead.shader`), its eyes, its blinking and the light in its mind; `HeadShapes` reads the one net of points that every head shares
(`Data/frontier/heads.json`, from `Tools/frontier/heads.py`): `HeadShapes.Anyone` for a person who is nobody in particular, others for the forebears, a
child, a woman, a man. A mind has nearly the size of the brain it stands for, never larger than its glass has room for. No head is a portrait. Where dozens stand at once (`Laws/Stays/StaysMesh`) they are one mesh.

## The rules (`Assets/Scripts/Laws`, `Why.Laws`)

The book of laws ([Tools/laws](../Tools/laws/README.md)) and the forecasts from it come into the app as finished data; no law is worked out in C#, and no sentence
about a law is written there. `LawsLayer` reads them and lays them on the **desk** (`LawDesk`): the book (`LawBook`), the forecasts locked on 27 December 2026
(`TodayBook`), which law's card is open, which law the pointer is on. Whoever shows something of a law asks the desk and tells the desk, and knows nothing of the others:

| Part | What it is |
| --- | --- |
| `Laws/Roots/` | one white E8 under the Big Bang and the equations that branch off it: the view `rules` with five nearer looks (`root=` in a list of pictures), small in "Everything" and "Cosmos". `RootsData` reads where each equation, twig and stem stands (`shapes.json`; nothing is laid out in C#), `RootsSheet` makes one mesh of each layout, `RootsLayer` moves them, `RootsLight` runs a light from an equation into the Big Bang |
| `LawCard`, `LawPlot`, `LawPlates` | the card of a law: formula, sentence, what was said and what was measured, its curve, laws of the same shape, "Go there"; where a law has a number to turn (`turn` in `laws.json`), a row of plates under the curve turns it, and every line it can take is already in the file |
| `LawColumn`, `LawSheet` | "5 rules at work here": what the book lists for this view (`views` in `laws.json`, chosen in `Tools/laws/shown.py`), and from there the list of all laws of the times one looks at (`times`). Wide the few unfold as a column; upright they, and in both the long list, are a sheet |
| `LawUi` | what they share: colours, a formula as a picture (`formulas-0.png`, drawn by `Tools/laws/plates.py`), and `Quiet`, when nothing may show by itself |
| `Causes/` | beside a turning point on the curve stands the formula of the law at work (`steps` in `laws.json`) |
| `Laws/Clocks/` | "Old clocks", a picture of "What next": 39 cases, one class for each kind of picture (`ClocksLine`, `ClocksShare`, `ClocksPairs`, `ClocksMiss`) |
| `Laws/Months/` | "Six months", the first picture of "What next": fourteen lines at a glance, the groups in lanes, one line large, the questions with yes or no; everything from `Resources/Data/frontier/months.json` |
| `Laws/Wins/` | "What holds", the second: 165 ideas on why states, firms and persons win go through a sieve of three gates, the groups in rows with their tests, what one would do in times of change, those who foretell with their records; everything from `Resources/Data/laws/wins.json`, the words and the frame of the card from `Laws/Months/` |
| `Laws/Stays/` | "Who stays": leaders, chiefs and the richest as heads as solid as their chance to be there still |
| `Laws/Coming/` | the coming years on the card of a firm or a state |

A picture of "What next" that is no river stands on the river's stage: it implements `INextView` and takes its place with `NextPictures.Stand` (`Frontier/Next/NextPictures.cs`).

## What rests on what (`Assets/Scripts/CauseGraph`, `Why.CauseGraph`)

The graph of causes and the way to it from the clock. Its bodies, links and places are finished data ([Tools/graph](../Tools/graph/README.md) writes
`Data/graph/graph.json`); nothing is laid out in C#. `CgState` is all that others may ask and tell: where the switch stands (0 the clock, 0.5 "the stair", 1 the
graph), which groups are open, what is chosen, what is taken away. The view under it is always "Everything".

| Part | What it is |
| --- | --- |
| `CgLayer` | the layer (Order 66): the switch's flight, the camera (`Pose`, `Looked`, `Fit`: near what is open, clear of the panels), the pointer, the list of parts (`ICgPart`) |
| `CgBook` | the data, with what stands below, above and beside each body, and what falls when one is taken away |
| `CgPlaces` | where every body is: over its moment on the clock, on the stair, in the graph, each hung there on a spring; asleep at rest |
| `CgDraw`, `CgStone`, `CgLink`, `CgBranch` | cut stones, links and branches, each kind one mesh. All read place, size, colour and light of a body from one small table (`CgTable.hlsl`), so nothing is built anew while things move |
| `CgCuts` | the forms of the stones |
| `CgHeads`, `CgNames` | the players' heads, and the names and equations at the bodies: at most fourteen at a time |
| `CgStreams`, `CgProposals`, `CgStreamCards`, `CgScreenList` | what swarms buy: streams, throats, sellers, the gold rings of the proposals with their numbers, and the list that names them |
| `CgScreen…` | the switch, the groups and years at the foot, the card (`CgScreen.Fill[kind]` writes a page with `CgPage`), Escape and K |
| `CgWords`, `CgProof` | words for lists of pictures, and what the round of the app checks |

`CgProposals` asks `PersonalProfile.Pictured` before it opens an own file, and nothing that stands in such a file goes into a log. `_WhyBack` dims the clock behind the graph.

## One's own life (`Assets/Scripts/Personal/Ahead`)

The scene `personal` shows four pictures (`LifePicture`: ways ahead, narrow places, how one came here, and the drawing of November 2026). `LifeStage` reads whose
life it is and lays it on `LifeDesk`; one layer for each picture draws from there. When another life is opened while the scene runs, `LifeStage.Take` lays that one there, and each layer builds itself anew. The sixty months ahead are computed outside the app
([Tools/personal](../Tools/personal/README.md)) into `~/.why-personal/ahead.json`, or shown for a person who does not exist (`Data/personal/sample-ahead.json`).
**`PersonalProfile.Pictured` decides whether a file of one's own may be opened at all**: never in a run that takes pictures. Every new reader of such a file asks there first.

## Data files (`Assets/Resources/Data`)

`matter.json`, `life_traits.json`, `life_clades.json`, `civilizations.json` (+ `../powerByYearsAgo.json`),
`demography.json`, `figures.json`, `tour.json`, and `smv/*.csv` (UN US population pyramids, marriage,
divorce, partners, single-parent homes), `frontier/` (the present), `laws/` (the book of laws, the old clocks, the
forecasts locked on 27 December 2026), `graph/` (the graph of causes, and three made-up proposals) and `personal/` (the made-up person). Schemas are
documented in `Docs/DATA.md`, those of `laws/` and `graph/` at the head of the script that writes each file.
