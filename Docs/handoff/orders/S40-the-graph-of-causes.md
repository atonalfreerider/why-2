# S40 to S44: the graph of causes

From track 1, 30 December 2026 · for the builders · read this page whole, then your own order

## What the owner asked for (30 December, in short)

A super view state: all fundamental relations of cause and effect as **one simple three-dimensional graph**, red for the laws of matter, green for life, blue for mind and civilisation. **Size = how much rests on a law.** It runs **from the bottom to the top**, and at its human end hundreds of further causes can be switched on: people, organisations, states, and the new player, swarms of agents. People keep their wants and fears. The clock of the universe and the graph **map onto each other, with a transition between the two**. And in the graph stand the streams of what swarms want and fear, with their throats, and proposals for a business that stands in such a throat.

No films, no sound. Screenshots.

## One sentence that decides everything

**Each thing stands on what it cannot do without.** Up means "rests on". The larger a stone, the more rests on it. Nothing else is said by place or size.

## How it is built

- Data: `Assets/Resources/Data/graph/graph.json`, written by `Tools/graph/export.py`. Do not edit it by hand. 982 bodies (246 laws and 16 more rules, 4 kinds of players, 40 wants and fears, 32 outcomes, 556 causes, 73 players by name, 15 goods that swarms buy), 2,847 links.
- Code: `Assets/Scripts/CauseGraph/` (namespace `Why.CauseGraph`).

| File | What it is | Whose |
| --- | --- | --- |
| `CgBook.cs` | the data, read once; `Of(id)`, `RestsOn(i)`, `StandsOn(i)` | track 1 |
| `CgState.cs` | what is shown now: where the switch stands, open groups, the body pointed at, the body chosen, the year. **All parts talk only through this** | track 1 |
| `CgPlaces.cs` | where every body is in this frame and how large (`At[i]`, `Radius[i]`, `Fallen[i]`), the springs, the way from the clock to the graph | track 1 |
| `CgLayer.cs` | order of the frame, the camera, the pointer; calls the parts | track 1 |
| `CgDraw.cs`, `CgCuts.cs`, `CgStone.shader`, `CgLink.shader`, `CgTable.hlsl` | stones and links, and which of them light | S40 |
| `CgScreen.cs` and files beginning `CgScreen` | the frame: switch, groups, years, card, finder, help, "Ways to see" | S41 |
| `CgNames.cs`, `CgHeads.cs` | names and equations at the stones; the four heads | S42 |
| `CgStreams.cs`, `CgProposals.cs`, `CgStream*.shader` | the streams, their throats, the proposals | S43 |
| `CgWords.cs`, tests, lists | words for picture lists, smoke states, unit tests, documents | S44 |

- A part is a class with `Build(CgLayer graph)`, `Tick(graph, rig, seconds, on)`, `Drop()`. It is made once and ticked every frame, after the places are worked out. Read places from `CgPlaces`, light from `graph.Draw.Light(i)` and `.Dim(i)`. **Never keep places of your own.** A part that draws a body itself sets `graph.Draw.Elsewhere[i] = true`.
- `CgState.Blend`: 0 the clock alone, 0.5 the stair (every law over its moment on the clock, as high as in the graph), 1 the graph alone.
- Order of the frame: `CgLayer.Tick` (Order 66) runs after all layers of the clock. Time only from `GraphTime.Delta` and `FlowClock`.
- If you need something of another part or of track 1's files, add the one or two lines and name them in your report. Do not rebuild what another order owns.

## Looks (what the owner has said, and it holds)

- Dark ground. Red, green, blue only for what a thing is made of. Gold only for wealth. White and grey for everything else. A **fear is a hollow dark stone with a bright rim, a want a full bright one**; no further colours.
- Facets, "future punk, techno, polygonal": cut stones, shards, real hiding of what is behind. **Not** wanted: clutter of lines, frozen pictures, wireframes, cones, stock primitives, views hard to understand.
- Heads only: blue, faceted, nobody's portrait, no bodies.
- At first sight at most 14 names. Few plain words, British spelling, sentence case. Numbers only from the data; judged ones carry "≈".
- Test everything at 1920 by 1080 and upright at 1080 by 2160.

## Words for lists of pictures

`graph=0..1` the switch, at once · `gfly=0..1` the same with its flight · `gopen=person,firm,swarm,state,names,streams` or `none` · `gnode=ID` or `none` what is chosen · `ghot=ID` what the pointer is on · `gwithout=0|1` · `gwhen=0|1|2` · `gturn=YAW,PITCH`. First line of every group: `x0 view=overview arrive=0 wait=3`. Ids: `entropy`, `person`, `person:food`, `person:=money`, `person:*…`, `good:reputation`, `name:apple` (see graph.json).

## Rules of the house

[S-common.md](S-common.md) holds, all of it. In short: a worktree, a branch and a mirror of your own; the app and Unity only through `Tools/look/look.py`; never the main folder, never `Builds/Linux`; no films, no sound; look at every picture at full size as a stranger would, at least four rounds; commit to your branch, do not push, do not merge; no downloads; nothing of anybody's private files. Two files in the main folder, `Tools/laws/eras/chemistry.*`, are nobody's to read or touch.
