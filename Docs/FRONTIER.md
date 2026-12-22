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

## Three ways to see the same moment

The land answers *where*. It cannot answer *why* things are as they are, or *what comes next*. So the present has three ways to
be seen, switched by three words at the top of the screen or with the space key. The actors, what is picked and the year stay the
same; each way keeps the place its camera was left in, and what is picked in one is found again in the others.

| Way | Question | Where things stand |
| --- | --- | --- |
| **Where** | Who stands where, how high, how many? | On the land, as high as what they own. This page |
| **Why** | What stands on what, and who gets the money? | On what they need, under what needs them |
| **What next** | What comes, how sure can one be, and would it have worked before? | A river that opens into a delta at the year one stands in |

A way of seeing exists only while a part draws it: `FrontierMode.Opening[mode]` set in `Upload` puts its word on the screen, and
`FrontierMode.Words[mode]` (`ModeWords`) gives the interface its sentence, its five questions (or none), what one grain is, its
colours, its years and where a pick made elsewhere stands in it. `FrontierMode.Shown(mode)` runs from 0 to 1 while one gives way to
another. Picks belong to a way (`FrontierPicks.Add(…, mode: …)`); picks with the same `Id` are twins.

## One zoom

Nothing switches off on the way down; the light you fly to splits into the lights it stood for.

| Distance | What you see | One light |
| --- | --- | --- |
| 5 to 14 | The world: lands, seas, the air | 65,000 to 260,000 people |
| 1 to 5 | A land: its ranges, cities, companies, its state | 4,000 to 16,000 |
| 0.05 to 1 | A city, a company and the people under it | 16 to 1,000 |
| 0.004 to 0.05 | A neighbourhood; tribes | 1 to 4 |
| below 0.004 | One person: two rivers, a personality, the last exchanges | 1, a standing figure |

### One person

At the bottom of the zoom stands one figure in a pool of light (`FrontierPersonLayer`). An ice river runs from their feet to a low
wall of five courses, what they fear; a rose river climbs to five blossoms, what they want; both are as wide as the dollars a day
that go there. What stays goes into the ground as gold roots, and where nothing stays it says so. Around them their people light up,
nearest first, with one outline round the kin (`FrontierTribe`). Beads of help go over and come back; whoever stops giving goes dark;
and now and then everybody turns to the same star. That is tit for tat, kin and imitation, played and not explained. The card's three
bars of temper are solid as far as such a trait is inherited, and loose grain for what life adds. The year ages the same person from
school to work to old age. The viewer's own rivers follow the split they gave when they placed themselves.

Everybody but the viewer is imagined, and the app says so. A person's age follows from chance and from what they own: saving takes
years, so age and wealth go together as they do between American families (0.38 of a spread for each).

## One question at a time: five lenses

A lens changes the light, never the places.

| Lens | Question | What comes up |
| --- | --- | --- |
| People | Where does everyone stand? | The ground, its people, the cities, the sea |
| Money | Where does each dollar go? | Two rivers from people to companies (rose toward desire, ice away from fear), wages coming down in blue. Inside a company the rose turns gold and rises to its owners. Only what stays lifts you |
| Power | Who answers to whom? | States as steel walls, as high on the ruler as what they spend per person a year, with their soldiers; goods squeezing through straits; and the moves between states as stepping stones: a favour returned lays a stone, one withheld leaves a gap |
| Attention | Who is watched? | The stars, each made of its followers, one speck a million, and the attention that rises to them |
| Future | What can happen next? | The ground comes loose. What could happen stands in it as events with odds |

**Money** is one circulation for each land (`FrontierMoneyLayer`): from everyone the two rivers gather, rose and ice, rise from the
summit city to the companies, turn gold where owners keep it, and come back as wages, a blue rain on the working ground. A grain is
the same amount of money a day in every land, so a rich land's rivers are thick because they are. **Power** shows a state the same
way (`FrontierTreasuryLayer`): taxes run to the capital and leave in two, against fears round the wall, toward desires to the cities.
Between states the moves lie as stepping stones, one round after the other (`FrontierMoves`): tit for tat, to be walked.

**The air** holds two kinds of people (`FrontierOwnersLayer`, `FrontierFameLayer`, both on `FrontierSky`). A gold spark is one of the
3,428 billionaires: 64 stand by name over their company's seat, the others follow a curve fitted so that each land's count and total
are met, and swarm over its cities. A white star is one of the 968 most followed people alive, made of one speck for each million who
follow; a mist under them stands for everyone else with a following. Sixteen people are both, and a picked light drops a thread to the
ground that carries both of its lights. At true height the stars go out, the camera comes down, and a few gold needles are all that
stands.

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

The human branch ends in the lands. Each living civilization's stream leaves it where its lane ends and comes ashore where its
people live now (`FrontierEstuaryLayer`). "Show me around" (T) is a walk of ten stops that the viewer sets the pace of
(`FrontierWalk`); it is not one of the clock's narrated tours.

Tab goes to the present and back to the view one was in (`GraphRoot.ToThePresentAndBack`). `FrontierRoot.Here` is the one
answer to "does the frontier have the screen": the camera looks at its lands from near enough, or is on its way into its view.
While it is true the clock's title, key, track, number keys and names step aside, and as the camera comes down to one land the
clock's lines and surfaces go too (`FrontierRoot.Back`, the shader global `_WhyBack`). At the world's distance they stay, dimmed: the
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
- **The fortunes of billionaires** are Forbes' list of March 2026; those without a name are a curve through each land's count and total, so any single one of them is "≈".
- **Followers** are summed over four networks (2025). The same person following on all four counts four times.
- **Who owns and who steers a company** comes from filings, each stake with its source and day (`Tools/frontier/research/chain/control.json`); `build_companies.py` checks every figure it says against that file.
- **Other years** scale today's distribution with income per person; nobody measured who owned what in most lands in 1980.
- **Where inside a land** the rich and the poor stand is assumed from night lights and cities.
- **Your hundred lives** are American: pay, losses, illness and markets come from records of the United States, and are only scaled to other lands.
- **What states spend on what** is official for nine lands, mapped from other counts for Taiwan and Russia, an average of a few members for the groups of lands, and an estimate for Mexico, Saudi Arabia and South Asia.
- **Fear and desire** in what households and states buy are judged, purpose by purpose.

## Engine

All of it is in the Why scene, under one root south of Now (`FrontierRoot`). **Frontier space** is that root's object space:
x west to east, y up, z south to north, world units; the lands span about x -5.9 to 6.7 and z -2.9 to 3.2.

**What everything stands on**

| File | What |
| --- | --- |
| `FrontierLaw` | The law: steps, dollars, followers, where the ground ends, colours, `Money(…)` and `Short(…)` for text |
| `FrontierLand` | The data: tiles, zones, cities, the richest, trade, blocs; rank and height at any place; `Find`, `Raycast`, `TileAt`. Mirrors `WhyFrontier.hlsl`: change both or neither |
| `FrontierRoot` | Place, year, focus, distance; `Here` and `Back` (who has the screen); `TileSpace(i)`, `WorldAt`, `WorldGround`; `Version` changes whenever places on the ground move; `Perch` and `Touch` let the camera rest on what stands in the air |
| `FrontierMode` | The three ways to see, what each writes on the screen, how far one has given way to another |
| `FrontierState` | The lens, what is picked, the year asked for, where the sea stands (`Sea`, in steps), the goal's second shore (`Goal`), `TrueHeight`, whether the viewer is placing themselves (`Placing`) and where they stand (`You`), with their events; `Ease`, `FlyTo` |
| `FrontierPicks`, `FrontierPointer`, `FrontierSearchables` | What can be pointed at and what can be looked up; hover, click, double click |
| `FrontierCards` | What the panel says about a picked thing: a writer per kind, or per kind and lens |
| `FrontierLabels` | Names pinned to a place of a tile |
| `FrontierFlows` + `FrFlow.shader`, `FrontierMoneyMesh` | Packets and threads between two places; ribbons and grains that bend, widen and change colour. Both placed on the GPU |
| `Temper` | How far an actor looks ahead, how much it stakes, how much it guards |
| `FrontierShots`, `FrontierHands` | Frames from a list, and the hands of a viewer, for tests |

**What is seen**

| File | What |
| --- | --- |
| `FrontierGroundLayer`, `FrontierPeopleLayer` | Terrain, sea, the lights of people. `Dim(who, zone, light)` dims lands (each part asks for itself, and what they ask multiplies); `Loose` turns the ground to grain |
| `FrontierNamesLayer`, `FrontierRuler`, `FrontierEstuaryLayer` | Names and the amounts on the contour lines; the ruler with its one ring; the streams that come ashore from the clock |
| `FrontierPerson` | The simulated person on a patch |
| `FrontierPersonLayer`, `FrontierTribe` | One person up close: two rivers, what stays, their people, and what passes between them (`person.json`) |
| `FrontierCompaniesLayer`, `FrontierCompanyBody` | Companies as living bodies over their headquarters, at the height of their value |
| `FrontierMoney*` | The Money lens: a land's circulation, its rivers from near, a room and its signs |
| `FrontierPowerLayer`, `FrontierTreasuryLayer`, `FrontierTradeLayer`, `FrontierMoves` | The Power lens: walls, soldiers, a state's purse, goods through straits, moves between states |
| `FrontierFutureLayer`, `FrontierFutures` | The Future lens: 200 possible worlds, and events as knots of light |
| `FrontierYouLayer`, `FrontierYouPanel`, `FrontierLife` | The viewer, a hundred of them, the ways up, and the simulation behind it |
| `FrontierWalk` | "Show me around" |
| `UI/Frontier/*` | The interface: sentence and path, three ways, five words, year, search, card |

### Places

A place is `(tile, u, v)`: world units from the tile's centre **at the 2025 size**. Lands drift and grow with the year and
flatten a little as the camera comes down, so never store a world position. Either

- build a mesh in **tile space** and parent it to `FrontierRoot.TileSpace(tile)` (x = u, z = v, y = height in steps), or
- use `FrontierFlows`, whose shader finds both ends each frame, or
- ask `FrontierRoot.WorldAt(tile, u, v, steps)` / `WorldGround(tile, u, v)` again whenever `FrontierRoot.Version` changes.

`FrontierRoot.Focus` and `Distance` are those of the last frame. What is worked out once for each change of the camera
(`Rig.Version`) must read `Rig.Pose`, or it stays wrong until the camera moves again.

Heights: something that floats has a height in steps from the law (`FrontierLaw.Money(dollars)`, `FrontierLaw.Followers(n)`).
Something on the ground follows it, by `FrontierLand.StepsDrawn`: the shaders know 512 places of each land's wealth curve and go
straight between them, which at steep places is a hundred people high beside the exact amount that `Steps` tells. `WorldAt`, `PointAt` and `FrHeight` follow true height by themselves; what is built in a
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

**Order.** `Prepare` runs on worker threads in tiers: everything below 30 together, and above that each ten is one tier (30 to 39, 40
to 49, …). A layer that reads what another shares must stand in a later ten. What two layers of the same ten both touch needs a lock.
A layer whose `RequiredTexts` are missing is simply not there, and the rest works without it.

**The sea is a dark mirror** of what is on the screen (`GraphRoot.Mirror`, URP's screen-space reflections, on `Why/FrSea`). It costs a
desktop's card about a millisecond, so it is on only while that sea is in sight, and never on a phone or a headset. Nothing may
depend on it.

### The screen

A canvas of 1920 by 1080 (`UiFactory.CreateCanvas`). Each piece has its place, so parts made apart do not collide:

| Place | What |
| --- | --- |
| Top left, 430 wide | Back to the clock; one sentence: what one is looking at; the path from everyone alive down to here; a few places to jump to |
| Top centre | The three ways to see |
| Top right | Search, left of the clock's own buttons (`Hud.ButtonsReach` says how far those reach) |
| Left edge, x 24 to 170, y 200 to 860 | The ruler: money and followers by height, the ring that moves the sea and the goal |
| Right edge, 380 wide, y 90 to 940 | The card of what is picked, or the panel that places you (`FrontierState.Placing`): one or the other |
| Bottom centre, 900 wide, 96 high | The five lenses, the one white button, the year. Another way of seeing puts its own row here |
| Bottom left, 330 wide | What one light is, and what the colours mean under this lens |
| Everything else | The world. Keep labels out from under the panels with `LabelSystem.KeepClear` |

On a phone held upright search and buttons take the first row and the three ways the second, the sentence begins under them, the
ruler stands left of the lands (the view's own `PortraitTarget`), a card slides up from below over the five words, and the year stands
at the very foot. Nothing is smaller than 14 points.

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
`zone=IND rank=0.3` (the place where people of that rank stand; `zone=` needs its `rank=`), `view=overview`, `lens=money`, `sea=10000` and `goal=1000000`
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
Each other file of `Assets/Resources/Data/frontier` has the script of its name: `build_companies.py`, `build_money.py`,
`build_power.py`, `build_rivers.py` (what states spend), `build_future.py`, `build_you.py` (the records behind the hundred lives).
The `judge_*.py` scripts ask Jev, one plain question at a time, and keep the answers in `*-judged.json`; the decisions that
follow from them are in code. A name stands among the richest only while its owner is alive (`since` in `research/summit.json`).
