# The frontier: the present as land

The human branch used to end in black space, and the economy lived in another scene with 26 separate views. Now the branch
ends in a world. This page is the design and the contract for `Assets/Scripts/Frontier`. Six designs were drawn and three
judges scored them independently; all three put the same one first, a sea you drag to your own money, and all three wanted
it on the ground that was already running. The review is in [frontier-review/REVIEW.md](frontier-review/REVIEW.md).

## One law

**Everyone alive has the same patch of ground. Its height is what they own.**

| Axis | Law, valid at every zoom |
| --- | --- |
| Ground area | People. One patch each, 53 millionths of a world unit wide, the same everywhere. A land is as large as its population, in its real outline. |
| Height | One step up is ten times more. In dollars: `log10(1 + owned / $1,000)`. In followers: `log10(1 + followers)`. Step 3 is $1 million or a thousand followers, step 6 a billion dollars or a million followers. Sea level is nothing owned, nobody watching. Under water is debt. |
| West to east | Who people live among, in the order the civilizations have along the branch. |
| Toward the clock | The past. The clock stands on the northern horizon and its streams of lives pour into the lands. |

What a place inside a land means: the land rises where the night lights are bright and the big cities are, and rivers cut it
back from the coast, so there are ranges, spurs and valleys and not a cone per city (`carve` in `Tools/frontier/land.py`).
Which valley is which is assumed, and said. What is exact is how many stand at each height: every place is ranked after the
carving, and the rank is turned into money by the land's own wealth curve.

Crests are bright and hollows dark, each measured against its own surroundings, so a poor land's ranges draw themselves as
clearly as a rich one's. A low evening sun from the south-west lights the slopes and lays the ranges' shadows over each other;
both are baked once at load (`FrontierLand.Crest`). From the world's distance the land also gets brighter the more its people
own; among them that light goes, and only the crests stay.

What people owe lies below the shore. Close by it is as deep as the debt is, step by step; from afar it is drawn a tenth as
deep, a dark shelf under each land and not a forest of roots (`FrontierLaw.DebtDepth`). How many people owe more than they
own is modelled in most lands, not measured (see below).

### The first minute

1. Every land is dry. Twelve words: *Land is people. Height is money. Stars are fame. Drag the sea.*
2. **Where do you stand?** A ring waits on the ruler at the left. Dragging it raises the sea to an amount of money. The
   amount stands on the waterline, and under each land's name the share of its adults who own more. Drag it to your own
   money and the map has answered.
3. Say where you live and how old you are, and a white light rises on your patch.
4. **Where do you want to stand?** Pull the ring a second time. The sea stays at your feet and a second shore climbs to the
   goal. Pull the year ahead and a hundred of you walk to where they end up; those above the goal stay lit.

### The sea is a ruler and nothing else

It is never danger, debt or ruin, and only the viewer moves it. In a crisis the land sinks, because people own less; the
sea stays where the viewer left it. People below the line go on living on dimmer ground. Text says "own more" and "own
less", never "drowned" or "under water".

### Steps of ten, and true height

Steps of ten let one picture hold a farmer and a trillionaire, and they flatter the top. So one switch on the ruler shows
**true height**, where every dollar is as high as the next: everyone you know lies flat on the water, and a few owners and
companies stand out of the plain like needles (`FrontierState.TrueHeight`, `FrontierLaw.Shown`).

### Solid has happened, loose could happen

Everything up to this year has a surface. Everything after it is loose grain, brighter where it is likelier: the land of
2040, a company's sizes in ten years, the hundred lives you might live. When the date arrives, the grain packs into a body.

### Strata, bottom to top

| Stratum | Steps | Who |
| --- | --- | --- |
| Below the shore | below 0 | People who owe more than they own |
| Working ground | 0 to 3 | People who live on what they earn. Blue. |
| High ground | 3 to about 5 | People who live on what they own. Gold. Seen from afar the ground gives out at about one owner in 1,000, among people at one in 20,000; whoever owns more floats free above the peaks |
| The air | 6 and up | No land reaches it. Owners as gold sparks, companies as living bodies at the height of their value, the famous as white stars at the height of their following |

### Colours: one role each, never reused

People and work are blue, owners and capital gold, money spent toward a desire rose, money spent against a fear ice, the state
steel, attention white (and so is the viewer's own light), goods crossing the sea red (they are matter). Kin are blue like
everyone, inside one shared outline: green belongs to life. `FrontierLaw` holds the colours.

### Temper: the same three settings for every actor

People, companies and states each have a temper (`Temper`): how far they look ahead, how much they stake on what may fail,
how much of what they do guards against others. A person's comes from the five traits (40 to 47% of the differences are
inherited, the rest is set by life). A company's and a state's were judged by Jev. It shows in how they move, not in a chart.

## One zoom

Nothing switches off on the way down; the light you fly to splits into the lights it stood for.

| Distance | What you see | One light |
| --- | --- | --- |
| 5 to 14 | The world: lands, seas, the air | 65,000 to 260,000 people |
| 1 to 5 | A land: its ranges, cities, companies, its state | 4,000 to 16,000 |
| 0.05 to 1 | A city, a company and the people under it | 16 to 1,000 |
| 0.004 to 0.05 | A neighbourhood; tribes | 1 to 4 |
| below 0.004 | One person: two rivers, a personality, the last exchanges | 1, a standing figure |

## One question at a time: five lenses

A lens changes the light, never the places.

| Lens | Question | What comes up |
| --- | --- | --- |
| People | Where does everyone stand? | The ground, its people, the cities, the sea |
| Money | Where does each dollar go? | Two rivers from people to companies (rose toward desire, ice away from fear), wages coming down in blue. Inside a company the rose turns gold and rises to its owners. Only what stays lifts you |
| Power | Who answers to whom? | States as steel walls, as high on the ruler as what they spend per person a year, with their soldiers; goods squeezing through straits; and the moves between states as stepping stones: a favour returned lays a stone, one withheld leaves a gap |
| Attention | Who is watched? | The stars, each made of its followers, one speck a million, and the attention that rises to them |
| Future | What can happen next? | The ground comes loose. What could happen stands in it as events with odds |

There is one time control, the year. Pulled ahead, the land grows and loosens, and if you have placed yourself, your hundred walk.

## Finding yourself

Four numbers anyone knows place you: where you live, your age, what you own less what you owe, how many follow you. You land
on your patch. From there:

- **Two rivers.** Of each dollar, so many cents flee a fear, so many chase a desire, the rest stays. Only what stays lifts you.
- **A hundred of you.** The simulation runs a hundred lives from where you stand and puts them where they end up: so many slip,
  so many hold, so many climb.
- **Three ways up, named by their price and shaped by it.** Saving costs time: a long gentle trail, one print a year. Building
  costs risk: a steep one that breaks off for about half within five years. Being seen costs privacy: straight up, with
  nothing beneath.
- Places inside a land go by rank, not by address, and the odds come from American records. Both are said where you land.

## Coming and going

Tab goes to the present and back to the view one was in (`GraphRoot.ToThePresentAndBack`). `FrontierRoot.Here` is the one
answer to "does the frontier have the screen": the camera looks at its lands from near enough, or is on its way into its view.
While it is true the clock's title, key, track, number keys and names step aside, and as the camera comes down to one land the
clock's lines and surfaces go too (`FrontierRoot.Back`, the shader global `_WhyBack`). At the world's distance they stay: the
lives of the past run into the lands. A guided tour keeps the screen for itself.

## How honest it is

Every number is measured, judged or assumed, and the app says which. Measured values carry their source in
`Tools/frontier/research/*.json`. What Jev judged is in `*-judged.json`. Simulated or assumed values carry "≈" on screen.
The simulated people are nobody real. Living public figures appear with their public following, or their fortune from the
Forbes list, over their company's seat, never at a residence.

Weak spots worth knowing:

- **Who owns how much** comes from the World Inequality Database. In South Asia, the Middle East, Brazil and Taiwan it
  is inferred there from income, and so is most of Africa's and of the lands from Turkey to Central Asia. The share of
  adults who owe more than they own is modelled in nearly every land (surveys in the United States say 7.5 to 8.1%, the
  database about 10%).
- **Other years** scale today's distribution with income per person; nobody measured who owned what in most lands in 1980.
- **Where inside a land** the rich and the poor stand is assumed from night lights and cities.

## Engine

All of it is in the Why scene, under one root south of Now (`FrontierRoot`). **Frontier space** is that root's object space:
x west to east, y up, z south to north, world units; the lands span about x -5.9 to 6.7 and z -2.9 to 3.2.

| File | What |
| --- | --- |
| `FrontierLaw` | The law: steps, dollars, followers, where the ground ends, colours, `Money(…)` and `Short(…)` for text |
| `FrontierLand` | The data: tiles, zones, cities, the richest, trade, blocs; rank and height at any place; `Find`, `Raycast`, `TileAt`. Mirrors `WhyFrontier.hlsl`: change both or neither |
| `FrontierRoot` | Place, year, focus, distance; `Here` and `Back` (who has the screen); `TileSpace(i)`, `WorldAt`, `WorldGround`; `Version` changes whenever places on the ground move |
| `FrontierState` | The lens, what is picked, the year asked for, where the sea stands (`Sea`, in steps), the goal's second shore (`Goal`), `TrueHeight`, whether the viewer is placing themselves (`Placing`) and where they stand (`You`), with their events; `Ease`, `FlyTo` |
| `FrontierGroundLayer`, `FrontierPeopleLayer` | Terrain, sea, the lights of people. `ZoneLight` dims lands, `Loose` turns the ground to grain |
| `FrontierFlows` + `FrFlow.shader` | Packets and threads between two places; placed on the GPU |
| `FrontierLabels` | Names pinned to a place of a tile |
| `FrontierPicks`, `FrontierPointer` | What can be pointed at; hover, click, double click |
| `FrontierCards` | What the panel says about a picked thing: a writer per kind, or per kind and lens |
| `FrontierPerson` | The simulated person on a patch |
| `Temper` | How far an actor looks ahead, how much it stakes, how much it guards |
| `FrontierShots` | Frames from a list, for tests |

### Places

A place is `(tile, u, v)`: world units from the tile's centre **at the 2025 size**. Lands drift and grow with the year and
flatten a little as the camera comes down, so never store a world position. Either

- build a mesh in **tile space** and parent it to `FrontierRoot.TileSpace(tile)` (x = u, z = v, y = height in steps), or
- use `FrontierFlows`, whose shader finds both ends each frame, or
- ask `FrontierRoot.WorldAt(tile, u, v, steps)` / `WorldGround(tile, u, v)` again whenever `FrontierRoot.Version` changes.

Heights: something that floats has a height in steps from the law (`FrontierLaw.Money(dollars)`, `FrontierLaw.Followers(n)`).
Something on the ground follows it. `WorldAt`, `PointAt` and `FrHeight` follow true height by themselves; what is built in a
tile's space does not, so it fades as `FrontierRoot.True` rises or its shader turns its heights with `FrShown`.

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
| Left edge, x 24 to 170, y 200 to 860 | The ruler: money and followers by height, the ring that moves the sea and the goal |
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
`zone=IND rank=0.3` (the place where people of that rank stand), `view=overview`, `lens=money`, `sea=10000` and `goal=1000000`
(dollars), `true=1`, `loose=.7`, `pick=.5,.5` (what a click there would pick, in shares of the screen). A layer adds settings of
its own with `FrontierShots.Setting("key", …)`. The log says what a frame costs at each stop.

The list also has hands, which go through the input system and so meet the same panels, labels and lands as a viewer's:
`press=.45,.94` clicks, `press=.05,.75,.05,.55` drags, `twice=`, `scroll=.5,.5,6`, `mouse=`, `key=Tab,Digit2`, `type=New_York`.
A line that names no place leaves the camera where the last click sent it, `then=2` waits, `say=1` logs what the app now
thinks, and `film=8,.25` takes eight frames a quarter of a second apart.

### Data

`Tools/frontier/land.py` cuts the lands out of NASA's night picture (public domain), sizes them by population and writes
`ground.bytes` and `land.json`; `--fields` remakes only the ranks. `Tools/frontier/build.py` assembles `world.json` from
`research/*.json` (each value with source, date and link), `wealth-curves.json` (World Inequality Database) and what Jev judged.
`Tools/frontier/build_companies.py` places the companies (`companies.json`). `judge_people.py`, `judge_moves.py`,
`judge_companies.py` and `judge_tempers.py` ask Jev for the judgments; the decisions that follow from them are in code.
