# S5: the years ahead as roads

From track 1, 22 December 2026 · for track 2 · done. Common rules: [S-common.md](S-common.md), [../forms.md](../forms.md), part "The roads ahead".

**The owner's words:** "Same thing with the hands projecting the webs into the future. This should be more abstract and polygonal and literal at the same time. I want the pathways into the future to be literal paths that the human mind is pursuing in projecting into the future."

**What is there.** `PersonFieldLayer.cs` and `PnField.shader` draw 800 possible lives (`PersonLives.Way`: height in steps of ten against today, side, gold, how much of the life is there, for years 0 to 20) as 40,000 loose grains.

**What exactly.**
1. *Sorting.* In `PersonLives` (worker thread, no allocation after the first run) sort the lives at the years 0, 1, 2, 3, 5, 7, 10, 14, 20 into lanes by `Way` height h (log10 against today): under -0.5, to -0.18, to 0.3, to 0.7, to 1.5, above; and one for lives that ended or lost their work (part there under a half). For each lane and year: how many of 800, their middle height, gold, how many are known by more than 10,000 (the engine knows followers: `FrontierLife.Seen`). For each pair of neighbouring years: how many go from which lane to which. A test in `Assets/Scripts/Editor/Tests` checks that every year adds up to 800 and that what leaves a lane arrives.
   Smooth over jitter: a life changes lane only if it stays there the year after too.
2. *Roads.* One mesh of plates placed by the shader from a small table (or rewritten on change): every lane is a road from plate to plate, every change of lane with at least 2 of 100 lives a narrower one that crosses. Breadth = share of lives (all together 0.62 m; the narrowest 2.5 cm). Height as today: level with the start is "as much as today", one metre up is ten times as much; years ahead by `PersonLaw.Ahead`. To the side is only room: spread the lanes like a hand of cards so that no road hides another from the camera behind the left shoulder, higher ones toward the middle and left, lower ones toward the right, and they all leave from one plate between the hands at (0, 0.02, 0.55).
   Plates are closed, cut slabs (top, bevel, a dark underside; 2 to 4 facets on top), 8 to 12 cm long near by. Near ones lie close together; toward the 20th year gaps grow, plates shrink, tilt and drift a little (loose may come). Lives that end: the plates step down, darken and stop.
   Colour mind blue; gold beyond `GoldFrom`; edges white by the share that is widely known. `WhyFacet.hlsl`.
3. *From the hands.* Thin struts of light, two or three from each palm, hold the first plates: the web is projected by the hands. From the mind a faint, narrow, cut beam falls on the stretch of road it is thinking of.
4. *Walking them.* One road at a time is walked: chosen in turn as often as it is likely (golden-ratio sequence over the 800 lives: take life k, and follow its own lanes). A small cut figure of the same person (16 cm; `PersonBodies.Now.Add` with the coarsest net, or a simple walking figure of your own until S3 is merged) walks from today to the 20th year in about four seconds, plates light as it steps on them and stay lit for a moment. Then the next one starts. When a road is walked its words show at its 10-year plate: "10 of 100: twice as much and more", "77 of 100: about as much", "13 of 100: less" (numbers `More`, `Same`, `Less`, `Gone` as now). At rest all three can stand there quietly if there is room.
5. *Choices.* When something is switched on or off (`PersonState`), the roads move over within a second as the grains did: old breadths and heights glide into new ones. The three places that grow (`Draws`, `Lean`) keep pulling the upper roads a little their way.
6. The points across at 5, 10 and 20 years stay, as cut sleepers across the roads with the year's name.
7. The grains go. Keep the outputs' lights in the sky and the vapour of posts as they are.

**Yours:** `PersonFieldLayer.cs`, `PnField.shader` (replace by `PnRoad.shader`), `PersonLives.cs`, new `PersonRoads.cs`. `PersonWords.cs` belongs to S4: only the words for "What may come".
The river is moved up to the head by S4 in another branch: leave the room between hands and head free, roads start at the height of the hands.
**Pictures:** nurse, giant-founder, teacher, farmer with `door=people` and `door=future`, `mode=why person=…`, `lens=people you=USA,35,40000,800 way=build`, phone; a film of six seconds with a walk.
**Good enough:** asked "what is this?", a stranger says "the different ways their life could go, and the wide one is the likely one".

## Answer

Done on 22 December 2026 (`0b28904`, `195b155`); laid anew by S10. The 800 worked-out lives are sorted into lanes, each as broad as its share; a small figure walks one life at a time. The grains are gone.
