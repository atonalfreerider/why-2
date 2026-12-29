# Track 2: coding

*For Sonnet 5.6 at effort medium, high where a package says so. You repair and build what is written down here or in an order ([orders/](orders/)). You do not redesign: when a task turns out to need a decision about meaning,
form or theory, stop, write the question into the order or into your report, and take the next task. State of 28 December 2026.*

## 1. Before the first change

Read [../../AGENTS.md](../../AGENTS.md), this page, the list of findings of your package, and in [ARCHITECTURE.md](../ARCHITECTURE.md) the parts "layers" and "modules". For the map also [FRONTIER.md](../FRONTIER.md), for the Tree
[CHAIN.md](../CHAIN.md): they say what every mark means and where its numbers come from. For the laws, the old clocks and the forecasts from today [../../Tools/laws/README.md](../../Tools/laws/README.md) and [DATA.md](../DATA.md); for how things look [forms.md](forms.md).
What the owner asked for is in [direction.md](direction.md), what must not be said in [must-not-say.md](must-not-say.md).

Look at the app before you touch it: `Builds/Checkpoint/why.x86_64`, or the pictures of a list (below).

## 2. The loop

One finding at a time, or a few that touch the same file:

```
python3 Tools/look/look.py check                             compiles everything, seconds
python3 Tools/look/look.py race                              only if you touched Prepare, Upload or something static (a minute)
python3 Tools/look/look.py build                             1 to 3 minutes; also the only thing that finds shaders that do not compile
python3 Tools/look/look.py shots my-list.txt --out DIR       pictures of exactly what you changed; words in FRONTIER.md, "Testing"; all of them: look.py words
                                                             the older economy scene: add --scene economy, words in Assets/Scripts/Economy/EconomyShots.cs
                                                             (name view=ID wait= tour=N group=next film=12,.5; "@1080x2160" sets the size)
python3 Tools/look/look.py test                              before you push: every view, every stop of both tours (five minutes); --personal also the scene "Your life"
python3 Tools/look/look.py unit                              the Editor's own tests, in the mirror (a minute): scales, the warp, the lock on somebody's own life
```

A list of pictures is made of groups with an **empty line** between them; each group is a fresh start of the app. A group for another screen begins with a line of its own, `@1080x2160`. Forget the empty line and that line is taken for a picture.

After a change that many pages show: `python3 Tools/look/tiles.py --player P` takes the small pictures of the sheet "Ways to see", `python3 Tools/look/docs.py --player P --try DIR` those in README.md and `Docs/` (without `--try` it puts them in their place).

1. Reproduce the fault first, in a picture or a log. If it is gone, strike it from the list and say so.
2. Make the smallest change that solves it. No clean-ups on the way.
3. **Look at the picture yourself, at full size** (Read tool on the PNG), as somebody who sees the app for the first time. "It compiles" is not "it works".
4. In the list of findings move the point to "Repaired", with one line. Commit with a sentence that says what is better for a viewer.
5. When your package is done, or at the end of the session: `git fetch`, rebase on `origin/main`, `check`, `build`, `test`, push to `main`.

In a worktree everything works as in the main folder; `look.py build` uses one shared mirror and waits its turn if somebody else is building. New assets get their `.meta` file from the build: commit both together.

## 3. How this code is made

- **Everything is built at runtime.** The scenes are nearly empty. A `GraphLayer` draws, a `GraphModule` does the rest; both are found by reflection, so a new class is enough.
- **`Order` decides the tier** (`Order / 10`). `Prepare` runs on worker threads: no Unity objects there. `Upload` runs on the main thread while higher tiers prepare: it may read only what its own or lower tiers have prepared. A layer with `Needs` begins as soon as those keys are shared, and may read nothing else.
  `look.py race` finds breaches.
- **Data space and warp**: positions are (u, y, rho); the shader bends them, `GraphWarp.ToWorld` does the same on the CPU. Never keep world positions over a change of view.
- **Data come from `Assets/Resources/Data`**, written by `Tools/`. Never type a number of the world into C#. The order in which data are built is in [FRONTIER.md](../FRONTIER.md) and [CHAIN.md](../CHAIN.md); after a change of `chain.json` run the Editor menu
  "Why/Find the best trees".
- **What stands on the screen has a source.** Judged, assumed or simulated numbers carry "≈".
- **Colours**: matter red, life green, mind blue, never mixed; gold only for unusual wealth; white only for being seen; steel for states. `HueGuard` complains in the log.
- **Words**: plain English, British spelling, sentence case, few words, no dashes as stops, one number for each label.
- **Calm**: no nets, no wireframes, no cones or boxes, nothing frozen, at most a dozen streams at first sight.
- Keep each file's line ends (some are CRLF). Comments say why, in whole sentences.

## 4. Traps that cost us hours

- The compile check does not see shader errors. Only a build does, and the thing is then simply missing or pink.
- `flat`, `half`, `line`, `point` are taken words in HLSL. On Vulkan the picture is upside down for screen offsets: multiply by `_ProjectionParams.x < 0 ? -1 : 1`.
- An effect added in `GraphRoot.SetupPostProcessing` must also be in `Assets/Settings/WhyPost.asset` and `WhyPostXr.asset`, or the build leaves its shader out.
- Statics survive a change of scene. Reset them in `GraphRoot.Awake`.
- Keys: ask `HudKit.TypingInField()` first, or typing an age switches the view.
- The Tree changes with the year: a node may be missing in 1900 (`node.Here`).
- **Under "What next" the open picture says from where it is seen** (`NextPictures.Now.Pose()`). Open the picture first and send the camera after it. On the way from the Tree a passage of plates may already be under way to the river (`Passage`): `Passage.Watch` ends it when another picture was asked for.
- A text that has never been awake cannot be measured (TextMeshPro throws). A sheet that is still closed builds nothing and measures nothing: keep what it shows as a plain list (`HudViews.Ways()`).
- In a list of pictures the arrow keys are swallowed while the long tour begins or flies. For a picture of one stop take the ones `look.py test` makes.
- What is worked out for a picture pixel by pixel belongs on all cores (`Parallel.For`) or into `Prepare`: one figure of 256 by 256 once cost the start of the app 0.4 seconds.
- **The scene "Your life" (Personal) shows the owner's private life**, if a file of it lies on the computer. A run that takes pictures never reads such a file and shows the made-up Alex Mercer instead (`PersonalProfile.Pictured`, the one place that decides it; every new reader of an own file asks there first). So `look.py shots LIST --scene personal` and `look.py test --personal` may photograph it; both give the app an empty home folder besides, and the first throws its pictures away if the log does not say "the made-up person, the made-up years ahead". Never open `~/.why-personal/` or `LocalPersonal/`, never print a value of them. `look.py test --own` runs the scene with one's own files, without a single picture; it is for the owner.
- `Builds/Linux` is the owner's own build. Never write there. Yours go to `Builds/Look`.
- The repository is public: nothing from Unity's package samples, no pictures without a free licence, no keys, no private paths.
- The Editor may be open on the project while you work. Never start a second Unity on the same folder; `look.py` uses its mirror for that reason.

## 5. What is still open

The lists of 22 December were worked off on the 27th (order [S28](orders/S28-the-old-lists.md)): of some sixty points about ten stay, most of them small. Each list names what is open first and what was repaired below it, so that nobody repairs it twice. What the parts built since then still lack stands in [new-parts.md](findings/new-parts.md).

In this order of value:

| | What | List | Files | Effort |
| --- | --- | --- | --- | --- |
| **1** | **An hour with a real phone.** Upright, the map fills the screen, the present has its list of rules and the near looks at the rules use the whole height since 28 December (order [S31](orders/S31-ordered-and-never-built.md), E and F). All of it was seen in a window on the desktop only: no finger, no pinch | [land.md](findings/land.md), [new-parts.md](findings/new-parts.md) | `Frontier/FrontierView.cs`, `Laws/LawColumn.cs` | high |
| **2** | **The older economy scene.** All its views are cut from solid stone now (order [S30](orders/S30-economy-solid.md)). Upright, forms, cards and names keep apart now in every view (seen, 28 December). Weak still: the thin lines of *Families*; small words in *Firm spending*, *Other states*, *Mobility*; the texts of "What if?" are long and cover much of an upright screen. **What becomes of this scene is the owner's to say** ([1-theory.md](1-theory.md), part 7) | [new-parts.md](findings/new-parts.md) | `Economy/Layers/`, `UI/YouPanel.cs` | high |
| **3** | What is left on the clock, the map and the Tree | [clock.md](findings/clock.md), [land.md](findings/land.md), [recolour.md](findings/recolour.md), [fate.md](findings/fate.md), [stop.md](findings/stop.md), [tools.md](findings/tools.md) | as named there | medium |
| **4** | The headset | below | `Xr/` | high |

### Speed: where it stands
Measured on 27 December 2026 on the owner's computer with nothing else running, three starts each: **2.8 to 3.3 seconds** until the first picture, against 4.2 to 4.5 for the build of 22 December. The files are read after 0.05 s, all is prepared after 2.4 to 2.8 s, the uploads take 1.3 s together. With other programs at work it takes two to three times as long.

- The dearest to prepare: the money and the ground of the map (1.1 to 1.4 s each, side by side), then the futures, the reading of the cards, power and "What next" (0.7 to 1.0 s). The dearest uploads: `SmvStage` (70 to 180 ms), `FrontierGroundLayer` (100 to 250 ms), `ChainWoodLayer` (about 110 ms), `PopularCloudsLayer` (140 ms). The log names every step over 50 ms.
- A layer with `Needs` begins as soon as the things it names are shared, instead of waiting for its whole tier: that is where most of the time came from. `slow=1` in a list of pictures writes every frame over 40 ms into the log with what was at work.
- What stopped the app for long and is mended: the names of the rules (2.2 s, letters drawn one by one on the first look) and the names of the Tree behind a person.
- The Tree at rest takes 1.5 to 1.9 ms at its slowest frame. **Not measured on a quiet machine:** the map with a company open, "What next", the scene "Your life", the opening film.
- **Nothing on the screen may change** when you make something faster: the same list before and after, compared picture by picture.

### The headset
Never tried on a device since the redesign. `Tools/build-quest.sh` makes the APK; the owner has to put on the headset. Until then only `-xr -xrmenu` on the desktop shows its menu (list `hands.txt`). 83 of the 84 shaders carry the macros for two eyes; five that worked out their light in the pixel stage without asking which eye they draw for were mended on 27 December (read, not seen on a device). `FrCheck.shader` has none and needs none: it draws into the picture of a check, never for an eye.
The pictures of the Tree, the rules and the heads were tuned for a flat screen.

## 6. Loose ends

From the builders' own notes, not checked again. Take one when you are in the file anyway.

- Warnings in the build, all harmless: a slow whole-number modulus in `WhyChain.hlsl:56, 69` (seen in `ChCut`, `ChFateWood`, `ChMoatStem`), `ChLawLight.shader:92`, `ChWood.shader:88, 298`; `PnRiver.shader:102`; in C# unused or old names in `LandStyle.cs:317`, `HillCloseUpLayer.cs:63, 70`, `HillWaveLayer.cs:790, 903`, `LandLegend.cs:44`, `Economy/UI/PersonPanel.cs:288`, `PlayerPanel.cs:150`, `PersonMade.cs:88`.
- `ChSap.hlsl` keeps functions for an older shape.
- Bold words are drawn thicker, not cut anew, and stand too far apart without `<cspace=-0.04em>`: a new bold sentence needs it, a single number does not.
- British spelling holds in the newer data; the older economy scene's data still have American words.
- The hairdresser's "At work" lands on shops. A card's "more" ("What nobody writes down", `ChainWords.Plain`) was never looked at.
- Flights from the map to the Tree and to a person take six seconds and more. "Show me how" stands close to the golden ring on the phone.
- Search ranks by the beginning of a word, not by importance. A click on Australia from the clock does not open the present.
- How the names on the Tree look for places: an unfinished rework lies in [design/names-on-the-tree.patch](design/names-on-the-tree.patch), made against the state of 22 December (the file has changed since). It asks a long name piece by piece what lies behind it, lets the names with only bad places choose
  first, and moves a name half a step to each side. Never judged against what is there now: take pictures with `Tools/look/lists/tree.txt` before and after, and drop it if one cannot tell which is better.
- Input falls back to the mouse only: `FrontierPointer` could take `Touchscreen.current` where there is no mouse.

## 7. Orders from the other tracks

New things to build come as a page in [orders/](orders/), one each, with what to build, where the data lie, what it must look like and how to check it. Do not start on something large without one. When it is done, write the result under it and set its state to *done*.
