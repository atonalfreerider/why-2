# The frontier: the present as land

The human branch used to end in black space, and the economy lived in another scene with 26 separate views. Now the branch
ends in a world. This page is the design and the contract for `Assets/Scripts/Frontier`. How the design was chosen, and the
five others it was chosen from, is in [frontier-review/REVIEW.md](frontier-review/REVIEW.md).

## One law

**Everyone alive has the same patch of ground. Its height is what they own.**

| Axis | Law, valid at every zoom |
| --- | --- |
| Ground area | People. One patch each, 53 millionths of a world unit wide, the same everywhere. A land is as large as its population, in its real outline. |
| Height | One step up is ten times more. In dollars: `log10(1 + owned / $1,000)`. In followers: `log10(1 + followers)`. Step 3 is $1 million or a thousand followers, step 6 a billion dollars or a million followers. Sea level is nothing owned, nobody watching. Under water is debt. |
| West to east | Who people live among, in the order the civilizations have along the branch. |
| Toward the clock | The past. The clock stands on the northern horizon and its streams of lives pour into the lands. |

What a place inside a land means: ranges rise where the night lights are bright and the big cities are. That is assumed, and said.

### Strata, bottom to top

| Stratum | Steps | Who |
| --- | --- | --- |
| Under water | below 0 | People who owe more than they own |
| Working ground | 0 to 3 | People who live on what they earn. Blue. |
| High ground | 3 to about 5 | People who live on what they own. Gold. The ground gives out at about one in 4,000 |
| The air | 6 and up | No land reaches it. Owners as gold sparks, companies as living bodies at the height of their value, the famous as white stars at the height of their following |

### Colours: one role each, never reused

People and work are blue, owners and capital gold, money spent toward a desire rose, money spent against a fear ice, the state
steel, attention white, goods crossing the sea red (they are matter). `FrontierLaw` holds them.

## One zoom

Nothing switches off on the way down; the light you fly to splits into the lights it stood for.

| Distance | What you see | One light |
| --- | --- | --- |
| 5 to 14 | The world: lands, seas, the air | 65,000 to 260,000 people |
| 1 to 5 | A land: its ranges, cities, companies, its state | 4,000 to 16,000 |
| 0.05 to 1 | A city, a company and the people under it | 16 to 1,000 |
| 0.004 to 0.05 | A neighbourhood; tribes | 1 to 4 |
| below 0.004 | One person: two rivers, a personality, the last exchanges | 1 |

## One question at a time: five lenses

A lens changes the light, never the places.

| Lens | Question | What comes up |
| --- | --- | --- |
| People | Where does everyone stand? | The ground, its people, the cities, **the sea**: drag it to an amount of money and everyone still dry has more |
| Money | Where does each dollar go? | Two rivers from people to companies (rose toward desire, ice away from fear), wages coming down in blue, ownership going up in gold. Only what stays lifts you |
| Power | Who answers to whom? | States as steel walls with their soldiers, alliances, goods crossing the sea, choke points, and the last moves between states: given or withheld, answered or not (tit for tat) |
| Attention | Who is watched? | The stars and the attention that rises to them |
| Future | What can happen next? | Solid is known, loose is possible, brighter is likelier |

## Finding yourself

Four numbers anyone knows place you: where you live, your age, what you own less what you owe, how many follow you. You land
on your patch. From there:

- **Two rivers.** Of each dollar, so many cents flee a fear, so many chase a desire, the rest stays. Only what stays lifts you.
- **A hundred of you.** The simulation runs a hundred lives from where you stand and puts them where they end up: so many slip,
  so many hold, so many climb.
- **Routes, named by their price.** Saving costs time. Building costs risk. Being seen costs privacy. Each route is a way over
  the ground, with its odds.

## How honest it is

Every number is measured, judged or assumed, and the app says which. Measured values carry their source in
`Tools/frontier/research/*.json`. What Jev judged is in `*-judged.json`. Simulated or assumed values carry "≈" on screen.
The simulated people are nobody real. Living public figures appear with their public following, or their fortune from the
Forbes list, over their company's seat, never at a residence.

## Engine

All of it is in the Why scene, under one root south of Now (`FrontierRoot`). **Frontier space** is that root's object space:
x west to east, y up, z south to north, world units; the lands span about x -5.9 to 6.7 and z -2.9 to 3.2.

| File | What |
| --- | --- |
| `FrontierLaw` | The law: steps, dollars, followers, where the ground ends, colours, `Money(…)` and `Short(…)` for text |
| `FrontierLand` | The data: tiles, zones, cities, the richest, trade, blocs; rank and height at any place; `Find`, `Raycast`, `TileAt`. Mirrors `WhyFrontier.hlsl`: change both or neither |
| `FrontierRoot` | Place, year, focus, distance; `TileSpace(i)`, `WorldAt`, `WorldGround`; `Version` changes whenever places on the ground move |
| `FrontierState` | The lens, what is picked, the year asked for, where the sea stands (`Sea`, in steps), whether the viewer is placing themselves (`Placing`) and where they stand (`You`), with their events; `Ease`, `FlyTo` |
| `FrontierGroundLayer`, `FrontierPeopleLayer` | Terrain, sea, the lights of people |
| `FrontierFlows` + `FrFlow.shader` | Packets and threads between two places; placed on the GPU |
| `FrontierLabels` | Names pinned to a place of a tile |
| `FrontierPicks`, `FrontierPointer` | What can be pointed at; hover, click, double click |
| `FrontierCards` | What the panel says about a picked thing: a writer per kind, or per kind and lens |
| `FrontierPerson` | The simulated person on a patch |
| `FrontierShots` | Frames from a list, for tests |

### Places

A place is `(tile, u, v)`: world units from the tile's centre **at the 2025 size**. Lands drift and grow with the year and
flatten a little as the camera comes down, so never store a world position. Either

- build a mesh in **tile space** and parent it to `FrontierRoot.TileSpace(tile)` (x = u, z = v, y = height in steps), or
- use `FrontierFlows`, whose shader finds both ends each frame, or
- ask `FrontierRoot.WorldAt(tile, u, v, steps)` / `WorldGround(tile, u, v)` again whenever `FrontierRoot.Version` changes.

Heights: something that floats has a height in steps from the law (`FrontierLaw.Money(dollars)`, `FrontierLaw.Followers(n)`).
Something on the ground follows it.

### A layer

```csharp
public sealed class FrontierThingLayer : GraphLayer        // found by reflection; Why scene by default
{
    public override int Order => 60;                        // after ground (40) and people (50)
    public override IEnumerable<string> RequiredTexts => new[] { "Data/frontier/thing" };
    public override void Prepare(GraphContext ctx) { … }    // worker thread: parse, lay out, fill builders; no Unity objects
    public override void Upload(GraphContext ctx)           // main thread: meshes, materials, labels, picks, cards
    {
        if (!FrontierRoot.Ready) return;
        transform.SetParent(FrontierRoot.Transform, false);
        …
    }
    public override void Tick(GraphContext ctx, CameraRig rig)
    {
        if (!FrontierRoot.Ready || FrontierRoot.Presence <= 0) return;
        FrontierState.Ease(ref shown, FrontierState.Lens == Lens.Money);
        …
    }
}
```

Get the land with `ctx.Shared<FrontierLand>(FrontierLand.SharedKey)`.

### The screen

A canvas of 1920 by 1080 (`UiFactory.CreateCanvas`). Each piece has its place, so parts made apart do not collide:

| Place | What |
| --- | --- |
| Top left, 430 wide | The view's name and one sentence: what the lens asks and how to read it |
| Top centre, 420 wide | Search |
| Left edge, x 24 to 170, y 200 to 860 | The ruler: money and followers by height, the sea's handle |
| Right edge, 380 wide, y 90 to 940 | The card of what is picked, or the panel that places you (`FrontierState.Placing`): one or the other |
| Bottom centre, 900 wide, 96 high | The five lenses and the year |
| Bottom left, 330 wide | What one light is, and what the colours mean under this lens |
| Everything else | The world. Keep labels out from under the panels with `LabelSystem.KeepClear` |

### Rules

- **Objects before lines.** A line only where it makes a point. Bodies are clouds of points with an outline, and hide what is behind them. No cones, no wireframes, no geometric primitives.
- **Nothing stands still.** Everything that flows moves on `FlowClock` (in shaders `_WhyFlowTime`, or `_FrShow.w`).
- **Quiet by default.** At most a handful of things bloom at once. A layer that does not belong to the current lens shows faintly or not at all.
- **Few words.** A label is a name and at most one number. Ten words at most. Plain English, no jargon, no abbreviations the reader has not met.
- **Every number has a source or a "≈".**
- **Cheap.** At most about 150,000 vertices and 0.3 ms of C# a frame per layer; nothing allocated in `Tick`; anything unseen has its renderer off.
- **Colours** only from `FrontierLaw`; brightness above 1 blooms.

### Testing

`python3 Tools/compile-check.py` compiles in seconds. The player takes frames of the frontier from a list:

```
why.x86_64 -smoketest -screenshots DIR -smokeonly none -smokescene why -smokeextra frontier-shots -frshots shots.txt
```

A line is a name and settings: `usa x=-4.6 z=0.6 y=0.1 yaw=0 pitch=40 dist=2.2 year=2040 wait=1.5`, `city=New_York`,
`zone=IND rank=0.3` (the place where people of that rank stand), `view=overview`, `lens=money`, `sea=10000` (dollars),
`pick=.5,.5` (a click there, in shares of the screen). A layer adds settings of its own with `FrontierShots.Setting("key", …)`.
The log says what a frame costs at each stop.

### Data

`Tools/frontier/land.py` cuts the lands out of NASA's night picture (public domain), sizes them by population and writes
`ground.bytes` and `land.json`; `--fields` remakes only the ranks. `Tools/frontier/build.py` assembles `world.json` from
`research/*.json` (each value with source, date and link), `wealth-curves.json` (World Inequality Database) and what Jev judged.
`Tools/frontier/build_companies.py` places the companies (`companies.json`). `judge_people.py`, `judge_moves.py` and
`judge_companies.py` ask Jev for the judgments; the decisions that follow from them are in code.
