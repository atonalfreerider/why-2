# The clock: what is still open
From one critic who used the whole clock on 22 December 2026 as a stranger would, and one reader of its code; a second reader tried to refute the code findings, and only those that held are here.
"Seen": in a picture of the running app. "Read": in the code. Kept as it is, because it works: the opening film, "Why are you here?", the walking human family, following one famous life, the streams that pour into the lands.

## Words and names (one session: package A)
### 1. Zoomed into Rome, the key says "Matter: gravity gathers it" (serious; seen)
**Where:** `UI/HudTimeTrack.cs:500-535`, `Look`. **Do:** when no sample lies inside (best <= 0), take the time of the camera's target and shrink the window around it; never leave the centre at 0. **Check:** `view=civilizations`, then scroll into Rome.
### 2. Caesar's and Augustus's stream is labelled Byzantium (serious; seen)
**Where:** `Humans/Bands/StreamNames.cs:449`, `Move`. **Do:** use `NameIn(s.Civ, year, world.NowYear)` for the last name too, and hide it when it says the same as the first. Look at "Holy Roman Empire / Germany" as well.
### 3. The branch never says which side is women, which men (serious; seen)
**Where:** `Humans/Lives/LifelinesLayer.cs:152-160`, `SidesFromPx` (l. 48). **Do:** priority 10 → about 60 (famous names have 36), size 14 → 18, both words or neither, `SidesFromPx` 170 → about 110; write them once in the widest stream of Civilizations and of the modern era at rest.
### 4. The market value of women and men is titled "United States" (serious; seen)
**Where:** `UI/Hud.cs:72`, `UI/HudTimeTrack.cs:99`. **Do:** title and strip "Women and men", with "United States, since 1950" as the small grey line; the same words in the help (`UI/HudHelp.cs`).
### 5. The next person's card opens with someone else's sentence (serious; seen)
**Where:** `Figures/FigureTracker.cs:500`, `AddLinks`. **Do:** print the reason under the linked name and leave the person's own sentence alone; or react to pointing only once the pointer has moved since the card was filled.
### 6. First picture: moving names run into fixed names and the button "Why are you here?" (serious; seen)
**Where:** `Causes/CausePanel.cs:618`, `Caption`. **Do:** keep the name between the foot of "Big Bang" and the top of the button, left of the dates, and leave it out where a fixed label already says it.
### 7. Two names for one event flicker (small; seen)
"Great Dying" and "The Great Dying", "Heavy elements" and "Most stars are born", "First mammals" twice. **Where:** `Causes/CausesLayer.cs:957` (`HideTwins`) sets `Hidden`, and `Matter/ViewNames.cs:180-187` takes it back on the next frame. **Do:** a flag of its own on `LabelSpec` (say `Silenced`), tested beside `Hidden` in the layout (`Core/LabelSystem.cs:1071`), set and cleared by `HideTwins`; for names that are not event anchors compare the text, skipping only the chain's own labels.
### 8. The dates read Ga, Ma and ka (small; seen)
**Where:** `Core/DeepTime.cs:145-147`. **Do:** "13.8 billion", "500 million", "100,000"; "years ago" on the large ticks only.
### 9. "Now" stands above 2000, and "You" at the branch's beginning (small; seen)
**Do:** hide "Now" in the overview ("The present" already says it); call the smallest shell "As wide as you" (`Matter/SpaceNames.cs`), like its neighbour "As wide as a village", and write "You" at the end of the branch.
### 10. Africa and the Americas vanish between Prehistory and Civilizations (small; seen)
**Where:** the note exists in `Humans/Bands/BandAnnotations.cs:279` ("width: the Histomap of 1931"). **Do:** show it in Civilizations too and add "it leaves out most of Africa, the Americas and Oceania".
### 11. After a change of the window's size the names are not chosen anew (small; read)
**Where:** `Humans/Bands/StreamNames.cs:188`, `Humans/Lives/FamousLives.cs:366`, `Humans/Lives/LifelineLod.cs:116` listen to `rig.Version`. **Do:** let `CameraRig.Apply` (`Core/CameraRig.cs`, about l. 480) raise `Version` also when `Cam.pixelWidth` or `Cam.pixelHeight` has changed: one place settles all readers.

## Bodies, light and small things (one session: package B)
### 12. Cosmos at rest: one does not see space inside space (serious; seen)
**Where:** `Matter/SpaceNames.cs`, `Director/Genesis.cs`. **Do:** put every name on the rim of its own shell, with its width under it (the card under the pointer has both); when Cosmos opens, play the shell-by-shell opening once for this view (`Genesis.Play(seconds, end, skippable)` exists); over a body let the key use that body's own scale. The law behind it: [design/space.md](../design/space.md).
### 13. Famous people's lines show a typical curve, not their own life (serious; seen)
Oprah Winfrey peaks in 1977. **Do now:** say it, in the height note (`Humans/Smv/SmvStage.cs:412`) and on the followed person's card: "Height: the model's curve for a woman or man of that age, not this person's own story". **Do later**, when research has delivered a peak year for each person (order R7): put the top of the curve there (`Humans/Lives/FigureLines.cs:211`).
### 14. Bodies and horns do not answer the pointer, only their names do (small; seen)
**Do:** give bodies and horns the same pick id as their label, so the same card opens; on a horn add the amount in the pointed year.
### 15. Mammals are a whale, and our own line lost its station names (small; seen)
**Do:** draw a horse or an elephant for mammals (`life_figures.json`), and bring back four or five of the names on our own line as small labels.
### 16. The Moon goes out with a jerk (small; read)
Key 1, then key 3. **Where:** `Matter/MatterBodiesLayer.cs:379, 403, 495`. **Do:** in `OnFocus`: `Body before = earth; earth = null;` and after the line that reads `earth.Now.Value`: `earth ??= before;`. Then the old Earth carries the Moon while both fade.
### 17. "Women" and "Men" keep the upright screen's offsets (small; read)
**Where:** `Humans/Smv/SmvStage.cs:644`. **Do:** `if (tall && i >= 4)`.
### 18. "1 line = N people" stays over one's own life (small; read)
**Do:** `HumansLod.Publish(0, "")` in `GraphRoot.Awake` (`Humans/Shared/HumansLod.cs`).
### 19. One broken data file stops every key (small; read)
Without `causes.json`, `CausesLayer.Tick` throws every frame, and all layers after it and the keys V and Tab are dead. **Where:** `Causes/CausesLayer.cs:191, 302`. **Do:** in `Upload` `if (Web == null) return;` before `Current = this`, in `Tick` `if (view == null) return;`. Better for all: `GraphRoot` remembers a layer whose Prepare or Upload failed and does not tick it.
### 20. The rest (small; read)
- `Director/Genesis.cs:129`: if the screen turns while the film plays, take `end.Pose()` anew (`ScreenLayout.OrientationVersion` changed).
- `Humans/Bands/CrowdLayer.cs:185`: move `material.SetFloat(SizeId, PointPx * LabelSystem.UiScale)` above the early return.
- `Humans/Lives/FamousLives.cs:371`: a closure is made every frame; put the search into a method of its own, called only when the key has changed.
- `Xr/XrMenu.cs:19, 113`: "next continues into the economy" is no longer true: "next leads into the present".
- `Domination/FootprintLayer.cs:154`: correct the comment (the outline lights with the whole stratum, `farm:all`, `extraction:all`).
- `Axis/TimeAxisLayer.cs:16, 110, 138, 408`: comments speak of a post at the Big Bang that is gone; keep the nudge, it now keeps the date clear of the name.
- `WhyStream.shader:13, 50, 96-97, 100`: `_Seam` is never set; remove it.

## The tour (package A for the flights and pictures, the video track for the words)
### 21. The tour describes what cannot be seen (serious; seen)
Stops 43 `population_curve`, 44 `lifespans_gender`, 55 `world_wars`, 32 `mammals_radiate`, 33 `calorie_flow`. **Do:** let 43 and 44 fly close to `civ:egyptians` and `civ:greeks` until the side words and names show; reword 32 and 33 to the layered cake ("each layer a tenth of the one below"). Spoken words change only on paper: see [3-video.md](../3-video.md).
### 22. Six portraits are cut off at the head (serious; seen)
**Where:** `Docs/research/pictures/plan.json`: `popcurve-hatshepsut`, `axial-confucius`, `axial-buddha`, `rome-augustus`, `isaac-newton-kneller`, `einstein-vienna-1921`. **Do:** `"focus": "top"` or a `"box"` round head and shoulders, then `Tools/images/pictures.py` for these six.
**Still so on 27 December** (all six cards looked at). The six have no `focus` in the plan, so each is cut about the middle. **Why open:** the originals are not on this computer; the six thumbnails of 960 pixels would have to be downloaded again, which needs the owner's yes.

## Not looked at
How the narration sounds with the pictures; the headset; dragging the strip of time; the whole tour upright.
