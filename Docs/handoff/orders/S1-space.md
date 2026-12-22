# S1: finish the compressor of space

From track 1, 22 December 2026 · for track 2 · done. Common rules: [S-common.md](S-common.md), [../forms.md](../forms.md).

**What is there.** `Why/SpaceBlade` (`Assets/Resources/Shaders/WhySpaceBlade.shader`) with its mesh in `Assets/Scripts/Matter/ExpansionGridLayer.cs`: named sizes are blades that peel off our line and end in a tip, fins stand between them, facets run outward. The owner's words: "draw it and render it and three-dimensionally sculpt it more like a radial compressor with fan blades that peel off and scale. And then between each layer, there is however many orders of magnitude of space change. And this will be useful to appreciate the scale of the universe". The form is liked by track 1; keep it.

**What exactly.**
1. *Names at the tips.* Each named blade that has a name in a view carries it at its tip, clear of the blade, with a second, quieter line that says how wide it is in plain words ("93 billion light-years", "100,000 light-years", "150 million km", "12,700 km", "3 km"). The widths come from `SpaceShells.cs`; round to what people say. `SpaceNames.cs` today looks for a place along the rim by time (`Ya`): replace that by the tip (`_Ends`; the angle is `BladeOnClock`, `BladeInLens`).
2. *How many times.* In the gap between two neighbouring named blades, close to where the fins stand, stands how many times wider the outer one is: "1,000 times wider". In cosmos, stars and earth: two to four of these. On the opening picture: two or three. Fins under it light up one after the other, from the smaller blade to the larger, one for each ten times (the light runs once every six seconds or so), so that one can count them: three fins, three zeros. Exact powers or rounded ones only, worked out from the sizes.
   At most 14 names on a picture in all; drop lesser ones.
3. *Lines beyond the tips.* Long red lines run on from the tips of the great cluster, the Milky Way and the Sun up out of the picture. Find where they come from (most likely the strands of `MatterLayer`) and let each end at its blade's tip.
4. *Peeling off.* When a view of cosmic time or the opening is reached, the blades peel off the line one after the other, the largest first, each opening from the line outward within about a second, all within three; and when the time is dragged they follow it. When the pointer is on a blade it lights as before.
5. *The light on what counts.* `SpaceSight.cs` works out on the processor what the old shells showed (limits of angle, room of a cell, `GapFrom`/`GapTo`) and `SpaceLod.cs`, `SpacePointer.cs`, `Hud*.cs` say "a cell of the grid": bring them in line with the blades (`Reaches` in the shader: angle 1.35 to 0.40 over 1.9 e-folds; a facet 0.25 e-folds long, 3 rows) or remove what no longer means anything. The words a stranger reads: "One facet here is about 40,000 light-years long."
6. *Life in it.* The facets must be seen running outward (film). In the views of life, humans and today the blades stay behind the story, dark and quiet, as the shells were.
7. *Tests.* `Assets/Scripts/Editor/Tests/MatterScaleTests.cs` and the smoke checks `scale-of-space`, `space-law`, `space-sight` must check the new form honestly: mend what they measure, do not widen limits until they pass. Remove the old `WhySpaceShell.shader` and constants nobody uses once nothing refers to them.

**Yours:** `Assets/Scripts/Matter/{Expansion,Space}*.cs`, `WhySpace*.shader`, `WhySpace.hlsl`, `MatterScaleTests.cs`, the lines about shells in `Hud.cs`, `HudLegend.cs`, and the strands' ends in `MatterLayer.cs`.
**Pictures:** views `overview`, `cosmos`, `stars`, `earth`, `life`, `hominins`, wide and `@1080x2160`; films: `view=overview then view=cosmos`, cosmos at rest for six seconds.
**Good enough:** a stranger who sees "stars" says: these are layers of size, each so many times larger than the next.

## Answer

Done on 22 December 2026 (`d9b05cd`, `36e3b67`). Eleven blades, cut from facets, from a village to everything we can see; each peels off our own line, carries its width at the tip, and between two of them stand the fins, one for every ten times wider, with the count in words ("1,000 times wider"). Pointing at a blade reads the facet that is drawn.
Thin: on the opening picture the fins are small; upright, on a phone, two widths are lost; in the cosmos view one of the counts is hidden; behind the view of life the blades stand as large dark walls. Film: `Tools/look/films/space.txt`.
