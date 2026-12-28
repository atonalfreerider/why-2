# S28 · The old lists, worked off

From track 1, 27 December 2026 · for track 2 · done, 27 December 2026

**Why.** "Just complete the graphics, coding, predictions" (the owner, 27 December 2026). The lists in [../findings/](../findings/) are from 22 December. The app has a new skin since (heads, plates, rings, blades a thousand times apart, laws, old clocks), and nobody has gone through the lists again.

**What.** Go through your list from the top. For each point: take the picture that shows it, in the build of today. Is it gone, strike it and say so. Is it there, mend it with the smallest change that solves it, and take the same picture again. Then write the list anew: "Repaired since" gets one line for each point, "Open" keeps only what is really open, with the reason.

**What nobody shall do.** No new forms, no clean-ups on the way, no change of words that are spoken (`text` in `tour.json`, `economy_tour.json`, `economy_narration.json`), no film, no sound. Nothing is downloaded, no question goes to Jev.

## The four packages

| | Lists | Files it owns |
| --- | --- | --- |
| **T, the Tree** | [fate.md](../findings/fate.md), [laws.md](../findings/laws.md), [shift.md](../findings/shift.md), [stop.md](../findings/stop.md) | `Frontier/Chain/`, `Ch*.shader`, `UI/Frontier/Chain*.cs` |
| **M, the map** | [land.md](../findings/land.md), [recolour.md](../findings/recolour.md) | `Frontier/*.cs` (not `Chain/`, `Next/`, `Person/`), `Fr*.shader`, `Core/ViewPresets.cs` (the views of the present), `FrontierReadout.cs` |
| **G, tools and data** | [tools.md](../findings/tools.md), and 22 of [clock.md](../findings/clock.md) | `Tools/` without `laws/`, `look/`, `personal/`, `frontier/predict/` |
| **K, the clock** (starts when the roots and the law cards are merged) | [clock.md](../findings/clock.md) without 12 and 22 | `UI/HudTimeTrack.cs`, `Humans/`, `Figures/`, `Causes/`, `Matter/`, `Core/{LabelSystem,DeepTime,CameraRig}.cs`, flights in `tour.json` |

## Decided, so that nobody has to ask

- **laws 3** ("big"): the small firms die in an order of chance, the same in every run, not by nearness to Walmart. The picture must not say more than was counted.
- **stop 1**: the plain cuffs go. One thing, one sign.
- **stop 5, letters at 1280 by 720**: a floor of 13 pixels for the marks of months and the names at the crowns, in the pictures of a stop. Not for the whole app: that would need every view looked at.
- **land 3, gates of past years**: we have no figure for the gates of 1985. In a year in which nobody counted them the gates fade away and the sentence about them with them. Nothing stands there that was not counted.
- **land 4, the walk**: the first stop on the map says how large the two largest lands are, from the numbers their cards show: "The same world as a map. Each land is as large as its power:" and in white "the United States 33 of 100, China 17." (numbers from the data, never typed). The stop about blows stays.
- **land 2 and 5**: try the given numbers. If a neighbouring year or the wide screen gets worse, keep the old ones and say so.
- **recolour 2**: test the suspected cause first. Mend it only if it is the cause and the count comes nearer in all three lands.
- **recolour 4, blue water**: shore glow and streams turn to steel. The sea stays dark, a little nearer to grey. Blue is for minds.
- **clock 8**: words instead of Ga, Ma and ka everywhere on the screen.
- **clock 9**: "As wide as you" for the smallest shell, if it still has a name.
- **clock 13**: say it now, on the card and in the height note. The peak years come later.
- **clock 15**: no literal animals more than there are. Only the names on our own line come back, four or five, small.
- **clock 20, the comments**: only where a comment says something false.
- **From the loose ends** in [../2-coding.md](../2-coding.md), part 6: T takes the words in bold that stand too close in its own files, the wood behind on an upright screen (half as many trees, darker), and the words that overlap there under "What may come?". M takes the names on the map of 2045, the headline over the blue strands on an upright screen, "Rest of Europe" for Turkey to Central Asia in 1985 and 1990, the seven cities that share a place, and the lanes of ships that cross the edge of the land.

## Good enough

Every point is either gone, mended and seen in a picture (wide and, where the point speaks of a phone, at 1080 by 2160), or still in the list with an honest reason. `look.py check` and `look.py test` say nothing new. The four pictures one sees first (Everything, the Tree, the map, Next year) look as before, except where a point asks for a change.

## Check

For each point a pair of pictures, before and after, under the same name in the folders `before` and `after`. A second reader who knows neither looks at the pairs first and at the code after that.

## Answer

All four packages are on `main`, each looked at by a second reader and read once more as code. Every list in [../findings/](../findings/) was written anew: what is left of the old points stands there under "Open" with its reason, worst first, and what could not be settled under "Could not be decided". Most of what is left is small, or needs something that nobody may do here: a download (six portraits), a new voice (three places of the tour), a real phone.
