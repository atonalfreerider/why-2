# The frontier: the present as land

The human branch used to end in black space, and the economy lived in another scene with 26 separate views. Now the branch
ends in the present, and the present can be seen in three ways. This page is about **Where**, the lands; what opens first is
**Why**, the Tree ([CHAIN.md](CHAIN.md)). It is also the design and the contract for `Assets/Scripts/Frontier`. Six designs were drawn and three
judges scored them independently; all three put the same one first, a sea you drag to your own money, and all three wanted
it on the ground that was already running. The review is in [frontier-review/REVIEW.md](frontier-review/REVIEW.md).

## One law

**A land is as large as its share of the world's power. Its lights are its people. Its height is what they own.**

| Axis | Law, valid at every zoom |
| --- | --- |
| Ground area | Power: the plain mean of a land's shares of seven things the world has (what it makes, what it spends on arms, its atom bombs, how far its money is used, what it spends on research, what its firms are worth, what it sells abroad). The whole stays as large as it is; the outlines are the real ones, and neighbours stay neighbours. |
| Lights | People, one patch each. A patch is as wide as the land has room for: `sqrt(area / people)`, seven times as wide for an American as for an Indian. That difference is the message. At any distance one light is the same number of people in every land (`FrontierRoot.PeoplePerLight`), so India is a crowd and America a sprinkling of lamps; only where a crowd is too dense to be counted does a light in it stand for more. |
| Height | One step up is ten times more. In dollars: `log10(1 + owned / $1,000)`. In followers: `log10(1 + followers)`. Step 3 is $1 million or a thousand followers, step 6 a billion dollars or a million followers. Sea level is nothing owned, nobody watching. Under water is debt. |
| West to east | Who people live among, in the order the civilizations have along the branch. |
| Toward the clock | The past. The clock stands on the northern horizon and its streams of lives pour into the lands. |

**Why power, and which.** The map was as large as the people first. Then India, China and Africa are the giants, and nothing on it says who
leads. So the lands were bent to hegemony, year by year from 1980 on. That these seven levers count, and that they count alike, is our
choice and is said on the card; each lever is measured, with its source. With six of them Japan stood above Moscow in 1985, which nobody
who lived then would believe: atom bombs were missing. On 25 December 1991 the land called Soviet Union breaks apart within a
second, and what is left draws together into Russia. After today nobody knows a coast: the ground is whole where nearly every future
leaves it, and loosens outward to where one in twenty would bring it, by how far such shares really moved since 1980. The row under
*Who holds power?* lets the lands swell and shrink to one lever alone, or go back to people.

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

1. Every land is dry. Nine words at the top: *Land is power. Lights are people. Height is money.* And three at the ring: *Drag the sea.*
2. **Where do you stand?** A ring waits on the ruler at the left. Dragging it raises the sea to an amount of money. The
   amount stands on the waterline, and under each land's name the share of its adults who own more. Drag it to your own
   money and the map has answered.
3. Say where you live and how old you are, and a white light rises on your patch.
4. **Where do you want to stand?** Pull the ring a second time. The sea stays at your feet and a second shore climbs to the
   goal. Pull the year ahead and a hundred of you walk to where they end up; those above the goal stay lit.

### Why a land is as large as it is

The shares are in `hegemony.json`, for 20 lands and every fifth year since 1980 (`Tools/frontier/build_hegemony.py`, from gathered
sources). `PowerShares` reads them, `FrontierLand.Show` gives every land its place and size for a year.

- **By what?** Under the lens Power a quiet row takes the seven levers one by one: *All, Makes, Arms, Bombs, Money, Knows, Owns,
  Sells*. The lands swell and shrink to that one thing in a single flowing motion (`FrontierRoot.Measure`), and each says its share.
- **As large as people.** Beside it, *as large as: power, people* brings back the map on which everyone has the same room, so that one
  can lay the two over each other. Leaving the lens lays the lands out by power again.
- **A land's card** under this lens takes its power apart: seven bars, the largest first, and one sentence about what changed since 1980.
- **1991.** Until its end on 25 December 1991 the Soviet Union is one land under its own name; its shares are counted twice, just before
  and just after. When the years run over that day its ground breaks away and sinks, once (`FrontierBreakLayer`).
- **A year that has not come has no coast.** How far shares strayed in the 45 years behind us says how far they may stray in the 25 ahead.
  Ground is whole where even a bad time (1 in 20) would leave it, loosens toward the coast, and beyond it grains lie on the water as thick
  as the chance that there will be land, out to where one future in twenty brings it (`FrontierFieldLayer`). The middle of the field is the
  share as it is now: over the same years that rule missed by less than "it goes on as it did", for every lever and span tried. The app
  says it as the range that holds nine of ten futures: *China in 2050: ≈8 to 23 of every 100 of the world's power.*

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
| Working ground | 0 to 3 | People who live on what they earn, from dark grey below $1,000 over pale grey at $100,000 to pale gold |
| High ground | 3 to about 5 | People who live on what they own. Gold. Seen from afar the ground gives out at about one owner in 1,000, among people at one in 20,000; whoever owns more floats free above the peaks |
| The air | 6 and up | No land reaches it. Owners as gold sparks, companies as living bodies at the height of their value, the famous as stars at the height of their following, gold for the most watched |

### Colours: gold, fading to grey

On the map a light has the colour of what its height says. **Grey** to **gold** by what its people own, smoothly by the logarithm: dark grey below
$1,000, mid grey at $10,000, pale grey at $100,000, pale gold near $600,000, gold from $1 million and brighter the more. The famous go the same
way by how many watch them: gold from 150 million followers, pale grey at 40 million. Under Attention the lands stay grey, so that gold is the
watched alone. Under Power a light has the colour of its land's hold, gold for who holds most; under Money only owners and what a company keeps
beyond an ordinary tenth are gold. Seen from far, a few bright gold heights
stand over a wide quiet grey. The ground and the mist are neutral dark grey. **White** is the viewer, **steel** a state's hand.

**Red** (matter: makes and moves), **green** (life: feeds and cares) and **blue** (the mind: knows) are left to what a thing is made of, where it
moves or lies open: goods at sea, the grains of an opened company, the narrow places, a head, and the cards. What people live from is measured by
land and year (`tiers.json`) and told in the card of a land and of a person; that farm work sits lowest among what people own, making in the middle
and knowing on top, with much overlap, is assumed.

Toward a desire a river of money rises, opens and runs ahead; away from a fear it stays low and closes round its owner like a wall.
`FrontierTiers` holds what has which tier, `FrontierLaw` the colours of the map (`Wealth`, `Watched`, gold, steel and white).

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
| **Why** (opens first) | What stands on what, and who gets the money? | On what they need, under what needs them: a tree ([CHAIN.md](CHAIN.md)) |
| **Where** | Who stands where, how high, how many? | On the land, as high as what they own. This page |
| **What next** | What comes, how sure can one be, and would it have worked before? | A river that opens into a delta at the year one stands in |

A way of seeing exists only while a part draws it: `FrontierMode.Opening[mode]` set in `Upload` puts its word on the screen, and
`FrontierMode.Words[mode]` (`ModeWords`) gives the interface its sentence, its five questions (or none), what one grain is, its
colours, its years and where a pick made elsewhere stands in it. `FrontierMode.Shown(mode)` runs from 0 to 1 while one gives way to
another. Picks belong to a way (`FrontierPicks.Add(…, mode: …)`); picks with the same `Id` are twins.

## One zoom

Nothing switches off on the way down; the light you fly to splits into the lights it stood for.

| Distance | What you see | One light |
| --- | --- | --- |
| 5 to 14 | The world: lands, seas, the air | 260,000 to 1 million people |
| 1 to 5 | A land: its ranges, cities, companies, its state | 4,000 to 65,000 |
| 0.05 to 1 | A city, a company and the people under it | 16 to 1,000 |
| 0.004 to 0.05 | A neighbourhood; tribes | 1 to 4 |
| below 0.004 | One person: two rivers, a personality, the last exchanges | 1, a head with its mind |

### One person

At the bottom of the zoom stands one head in a pool of light (`FrontierPersonLayer`). What they earn is parted in the mind:
one river leaves it at the nape for a wall of five courses, what they fear; the other leaves at the brow and climbs to five crowns
of cut plates, what they want, one plate for each cent of their dollar. Both are as wide as the dollars a day that go there, and
coloured by what the money buys. What stays goes into the ground as gold roots, and where nothing stays it says so. Around them their people light up,
nearest first, with one outline round the kin (`FrontierTribe`). Beads of help go over and come back; whoever stops giving goes dark;
and now and then everybody turns to the same star. That is tit for tat, kin and imitation, played and not explained. The card's three
bars of temper are solid as far as such a trait is inherited, and loose grain for what life adds. The year ages the same person from
school to work to old age. The viewer's own rivers follow the split they gave when they placed themselves.

Among people everyone is as large as everyone else, in Lagos as in New York: between the distances 0.13 and 0.018 the map draws
together or apart round the land one looks at until a patch there is as wide as `FrontierRoot.PersonSide`. Heights are left alone.

Everybody but the viewer is imagined, and the app says so. A person's age follows from chance and from what they own: saving takes
years, so age and wealth go together as they do between American families (0.38 of a spread for each).

## One question at a time: five lenses

A lens changes the light, never the places. Only the small words over Power lay the lands out anew, and only while one looks through it.

| Lens | Question | What comes up |
| --- | --- | --- |
| People | Where does everyone stand? | The ground, its people, the cities, the sea |
| Money | Where does each dollar go? | Two rivers from people to companies (one leaps toward desire, one keeps low away from fear, both grey), wages coming down as grey rain. Inside a company what is kept turns gold and rises to its owners. Only what stays lifts you |
| Power | Who holds power? | How large each land is, in numbers and lever by lever. States as steel walls, as high on the ruler as what they spend per person a year, with their soldiers; goods squeezing through straits; and the moves between states as stepping stones: a favour returned lays a stone, one withheld leaves a gap |
| Attention | Who is watched? | The stars, each made of its followers, one speck a million, and the attention that rises to them |
| Future | What can happen next? | The ground comes loose. What could happen stands in it as events with odds |

**Money** is one circulation for each land (`FrontierMoneyLayer`): from everyone the two rivers gather, rise from the
summit city to the companies, turn gold where owners keep more than the ordinary, and come back as wages, a rain on the working ground. A grain is
the same amount of money a day in every land, so a rich land's rivers are thick because they are. **Power** shows a state the same
way (`FrontierTreasuryLayer`): taxes run to the capital and leave in two, against fears round the wall, toward desires to the cities.
Between states the moves lie as stepping stones, one round after the other (`FrontierMoves`): tit for tat, to be walked.

**The air** holds two kinds of people (`FrontierOwnersLayer`, `FrontierFameLayer`, both on `FrontierSky`). A gold spark is one of the
3,428 billionaires: 64 stand by name over their company's seat, the others follow a curve fitted so that each land's count and total
are met, and swarm over its cities. A star is one of the 968 most followed people alive, made of one speck for each million who
follow; a mist under them stands for everyone else with a following. Sixteen people are both, and a picked light drops a thread to the
ground that carries both of its lights. At true height the stars go out, the camera comes down, and a few gold needles are all that
stands.

There is one time control, the year. Pulled back, the lands take the size their power had. Pulled ahead, their coasts loosen into a field,
and if you have placed yourself, your hundred walk.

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
people live now (`FrontierEstuaryLayer`). "Show me around" (T) is a walk of seventeen stops through all three ways to see the present, at the viewer's pace
(`FrontierWalk`); it is not one of the clock's narrated tours.

Tab goes to the present and back to the view one was in (`GraphRoot.ToThePresentAndBack`). `FrontierRoot.Here` is the one
answer to "does the frontier have the screen": the camera looks at its lands from near enough, or is on its way into its view.
The present opens with a glance at the lands and then grows the Tree, until the viewer has chosen a way of their own (`FrontierArrival`).
Seen from beside the clock, the Tree and the river give way to the lands, which lie small on the horizon; whoever wheels out of any way
rises to the clock again (`FrontierMode.Out`).
While it is true the clock's title, key, track, number keys and names step aside, and as the camera comes down to one land the
clock's lines and surfaces go too (`FrontierRoot.Back`, the shader global `_WhyBack`). At the world's distance they stay, dimmed: the
lives of the past run into the lands. A guided tour keeps the screen for itself.

### How the hand moves

On the map a plain drag pulls the ground, for land is something one travels over. In *Why* and *What next* there is one thing to walk around
(`FrontierBody`): a plain drag turns it, the wheel goes to what is under the pointer, a drag with shift or the middle button slides it,
and backing off brings it to the middle again. A drag is never a click. Escape lets go of one thing at a time, and with nothing left to
let go of it brings the whole back.

**All ways to see (key C)** is one sheet with a picture of each: how it came to be (the clock's best views), how it is now, what may come
(`HudViews`). **Help (key H)** says in three columns what the hand, the keys and the colours do where one is (`HudHelp`).

**Find anything (key /)** stands in every view of the clock and of the present, upright at the top of the sheet of all ways to see (`FindBox` places it,
`FrontierSearch` is the box and goes where a hit leads). What fits a word, and in which order, is `Finder`'s: a class without a screen, tested by
`FinderTests`. In the present people and trades come first, on the clock views, moments, lives and laws. A person found from a past year of the
Tree is one of today; Escape leads back to that year.

**In the headset** nothing to press floats in the room. The left palm holds a small menu with the three ways, the five questions, the
year and what the picked thing offers (`XrMenu`, `XrPresent`); the right hand points.

## How honest it is

Every number is measured, judged or assumed, and the app says which. Measured values carry their source in
`Tools/frontier/research/*.json`. What Jev judged is in `*-judged.json`. Simulated or assumed values carry "≈" on screen.
The simulated people are nobody real. Living public figures appear with their public following, or their fortune from the
Forbes list, over their company's seat, never at a residence.

Weak spots worth knowing:

- **Who holds how much power** is seven shares and one judgement: that the seven count alike. Atom bombs are among them: without them
  Russia today would be a quarter as large. How many each land has is estimated, not published. Under 20,000 random weights
  (`build_hegemony.py` tries them) America always stays first, with 26 to 40 of every 100 in nine of ten; second is the European Union in
  48 of 100, China in 36, Russia in 16. Values for some lands and years are derived or estimated, each with its basis in
  `Tools/frontier/research/moat/hegemony.json`. Between the counted years the lands move evenly.
- **How a land's power lies on its parts** (the European Union and its islands, the pieces of Latin America and South Asia, Turkey and
  Central Asia) goes by what they make (World Bank), that of the Soviet Union by its people, and its bombs lie with Moscow: **assumed**.
- **Where the lands lie** follows from their sizes: springs hold neighbours together while the coasts push each other off. Only
  the order and the outlines are geography. The straits of Malacca and Hormuz are drawn wider than they are, or no ship would pass.
- **Power is a choice.** Each lever is measured, but which count and that they count alike is ours. By money alone America is 51 of 100, by goods made 26. The numbers of atom bombs are careful estimates. The European Union of 1980 to 1990 had six of today's members, and East Germany, in Moscow's alliance; the map draws it in its borders of today.
- **Who owns how much** comes from the World Inequality Database. In South Asia, the Middle East, Brazil and Taiwan it
  is inferred there from income, and so is most of Africa's and of the lands from Turkey to Central Asia. The share of
  adults who owe more than they own is modelled in nearly every land (surveys in the United States say 7.5 to 8.1%, the
  database about 10%).
- **The fortunes of billionaires** are Forbes' list of March 2026; those without a name are a curve through each land's count and total, so any single one of them is "≈".
- **Followers** are summed over four networks (2025). The same person following on all four counts four times.
- **Who owns and who steers a company** comes from filings, each stake with its source and day (`Tools/frontier/research/chain/control.json`); `build_companies.py` checks the figures it says about who steers against that file; the shares it draws (`STATE`, `RING`) are still compared by hand.
- **Other years** scale today's distribution with income per person; nobody measured who owned what in most lands in 1980.
- **Where inside a land** the rich and the poor stand is assumed from night lights and cities.
- **Your hundred lives** are American: pay, losses, illness and markets come from records of the United States, and are only scaled to other lands.
- **What states spend on what** is official for nine lands, mapped from other counts for Taiwan and Russia, an average of a few members for the groups of lands, and an estimate for Mexico, Saudi Arabia and South Asia.
- **Fear and desire** in what households and states buy are judged, purpose by purpose.

## Engine

All of it is in the Why scene, under one root south of Now (`FrontierRoot`). **Frontier space** is that root's object space:
x west to east, y up, z south to north, world units; the lands span about x -5.7 to 6.4 and z -2.8 to 2.8.

**What everything stands on**

| File | What |
| --- | --- |
| `FrontierLaw` | The law: steps, dollars, followers, where the ground ends, colours, `Money(…)` and `Short(…)` for text |
| `FrontierPowerShares`, `FrontierPowerWords` | How large each land is in each year and by which measure, and what is said about it |
| `FrontierTiers` | Which of the three tiers everything belongs to, and who does what |
| `FrontierLand` | The data: tiles, zones, cities, the richest, trade, blocs; rank and height at any place; `Find`, `Raycast`, `TileAt`. Mirrors `WhyFrontier.hlsl`: change both or neither |
| `PowerShares`, `PowerWords` | Every land's share of the world by lever and year, how far it may stray, and what is said about it: under a name, in a sentence, on the card |
| `FrontierRoot` | Place, year, focus, distance; `Measure`, what the lands are as large as; `Here` and `Back` (who has the screen); `TileSpace(i)`, `WorldAt`, `WorldGround`; `Version` changes whenever places on the ground move; `Perch` and `Touch` let the camera rest on what stands in the air |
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
| `FrontierFieldLayer` + `FrField.shader`, `FrPower.hlsl` | The coasts of a year that has not come, as chances; the grain of the ground where people have much room |
| `FrontierBreakLayer` + `FrBreak.shader` | The end of the Soviet Union |
| `FrontierNamesLayer`, `FrontierRuler`, `FrontierEstuaryLayer` | Names and the amounts on the contour lines; the ruler with its one ring; the streams that come ashore from the clock |
| `FrontierPerson` | The simulated person on a patch |
| `FrontierPersonLayer`, `FrontierTribe` | One person up close: two rivers, what stays, their people, and what passes between them (`person.json`) |
| `FrontierCompaniesLayer`, `FrontierCompanyBody` | Companies as living bodies over their headquarters, at the height of their value |
| `FrontierMoney*` | The Money lens: a land's circulation, its rivers from near, a room and its signs |
| `FrontierPowerLayer`, `FrontierTreasuryLayer`, `FrontierTradeLayer`, `FrontierMoves` | The Power lens: walls, soldiers, a state's purse, goods through straits, moves between states |
| `FrontierFleets` | Where the ships of a state are while the lands are of another size: always at sea |
| `FrontierFutureLayer`, `FrontierFutures` | The Future lens: 200 possible worlds, and events as knots of light |
| `FrontierYouLayer`, `FrontierYouPanel`, `FrontierLife` | The viewer, a hundred of them, the ways up, and the simulation behind it |
| `FrontierWalk` | "Show me around" |
| `UI/Frontier/*` | The interface: sentence and path, three ways, five words, year, search, card |

### Places

A place is `(tile, u, v)`: world units from the tile's centre **at the 2025 size**, by power. Lands drift and grow with the year and
with what they are as large as, draw together as the camera comes among people, and flatten a little on the way, so never store a world
position. `FrontierLand.Place(tile, longitude, latitude)` finds the place of a point on Earth; nothing is placed by hand. Either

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
One that reads nothing of others but the land says so, `Needs => FrontierLand.Alone`, and begins the moment the land stands, instead of
waiting for all lower tens. Files that need nothing of the land are read beside it (`FrontierReading`).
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

Nothing is done before it was looked at. One tool compiles, builds, takes pictures and tests, on a display nobody sees, while the Editor
may stay open on the project:

```
python3 Tools/look/look.py check                               all scripts compile (seconds)
python3 Tools/look/look.py race                                do two parts touch the same thing while the app loads? (under a minute)
python3 Tools/look/look.py build                               the Linux app into Builds/Look; also finds shaders that do not compile
python3 Tools/look/look.py shots Tools/look/lists/tree.txt     pictures from a list, all on one sheet
python3 Tools/look/look.py test                                every view and every stop of both tours (five minutes)
python3 Tools/look/look.py test --personal                     the scene "Your life", with the made-up person only
python3 Tools/look/look.py unit                                the Editor's own tests, without its window (about a minute)
python3 Tools/look/tiles.py --player PLAYER                    all small pictures of the sheet "Ways to see", anew (two minutes)
python3 Tools/frontier/check_stop.py                           does the app's rule for "What if it stops?" agree with the numbers the tools wrote? (seconds)
```

Ready lists lie in `Tools/look/lists`: `tree` (all ways to look at the Tree), `present` (everything the present can show, desktop and phone), `ways-out`
(from every close view back out; this is where stages stayed empty or black), `hands` (the walk, search, keys, the headset's menu), `clock` (the
views of the clock), `docs` (the pictures in these pages), `tiles` and `tiles-life` (those on the sheet of all views). What the tool runs is the app itself:

```
why.x86_64 -smoketest -screenshots DIR -smokeonly none -smokescene why -smokeextra frontier-shots -frshots shots.txt
```

A line is a name and settings: `usa x=-4.6 z=0.6 y=0.1 yaw=0 pitch=40 dist=2.2 year=2040 wait=1.5`, `city=New_York`,
`zone=IND rank=0.3` (the place where people of that rank stand; `zone=` needs its `rank=`), `view=overview`, `lens=money`, `sea=10000` and `goal=1000000`
(dollars), `true=1`, `loose=.7`, `pick=.5,.5` (what a click there would pick, in shares of the screen). `over=USA` flies to a land, `as=pay` lays the lands out by one lever,
`pickland=CHN` picks one. A layer adds settings of its own with `FrontierShots.Setting("key", …)`. The log says what a frame costs at each stop;
with `slow=1` it names every frame of that line that took longer than 50 ms, and which layers took them (also on the way there).

The list also has hands, which go through the input system and so meet the same panels, labels and lands as a viewer's:
`press=.45,.94` clicks, `press=.05,.75,.05,.55` drags, `twice=`, `scroll=.5,.5,6`, `mouse=`, `key=Tab,Digit2`, `type=New_York`.
A line that names no place leaves the camera where the last click sent it, `then=2` waits, `say=1` logs what the app now
thinks, and `film=8,.25` takes eight frames a quarter of a second apart.

For the graph of causes (list `graph`): `graph=0..1` sets the switch at once and `gfly=0..1` lets it fly, `gopen=person,firm,swarm,state,names,streams` opens
groups (`none` shuts them), `gnode=entropy` chooses a body and `ghot=` points at one, `gwithout=1` takes it away, `gwhen=0|1|2` is now, 2027 or 2029,
`gturn=30,15` turns it, `gcard=0` hides the card, `glist=0|1` puts the list of proposals away or brings it, `gscroll=0..1` moves its page. Ids stand in `graph.json`: `person`, `person:food`, `person:=money`,
`person:*union-membership`, `good:reputation`, `name:apple`.
In a film things can happen while it runs: `cue=2.5:year=2035` at its second 2.5, any word a list knows, `cue=0.1:view=earth,6` (a flight of six seconds
to a view of the clock) or `cue=1:fly=5,closer:0.8,turn:12` (to a place: `x: y: z: yaw: pitch: dist:`, or by a share `closer:` and degrees `turn:`).

`python3 Tools/look/film.py Tools/look/films/one-life.txt` makes a silent MP4 of such a list, with the captions that stand in it (`#| from to words`). In these
lists `film=` is a number of seconds. Ready ones: `helpers` (agents go out from a mind), `next-year` (old years forecast, then 2027), `one-life` (a nurse, the river through the mind, the roads ahead),
`who-keeps` (where money stays) and `years` (the same Tree from 1900 on). A film of 40 seconds takes two to three minutes to make.
Keys have the names of Unity's `Key` (`key=L`, `Digit5`, `Slash`, `Enter`, `Escape`, `RightArrow`), and in `type=` an underscore is a blank.

**All the words there are**, read from the code with the line that hears each: `python3 Tools/look/look.py words` (or `words law`, `words Clocks`). A card
that is to stand in the same picture as a new view gets a line of its own under the view's: leaving the present closes it.

The Tree has words of its own: `mode=why` or `next`, `node=nvidia` (`none` lets go), `moat=tsmc`, `law=erode lawtime=.75`, `push=ai-work pushtime=4`,
`stop=electricity month=3` (or a land, `TWN`), `fate=10` (years ahead, for the node that is picked), `person=hospital-nurse`, `door=future`,
`year=1900`. Only one of them has the stage at a time.

"What next" has a word for each picture beside the rivers, `tab=months`, `wins`, `year`, `stays`, `clocks`, `said` or `none`, and `group=` for a river by its own name. On them:
"Old clocks" takes `clock=lynx` (one clock; `none` goes back to the map of all), `run=2` (its third old year), `ran=.6` (how far the years have run; 1
is the end), `point=lynx` (the pointer rests on it) and `unfold=1` (the reason and the sources). "Who stays" takes `stays=firms` (or `states`, `richest`),
`date=3` (the third date after today), `head=fra` (its card) and `solo=fra,.6` (one head alone, as solid as 60 in 100). "Six months" takes `months=machines` (a group;
`at-a-glance`, `dates`, `yes-or-no`), `sheet=2` (its second twelve lanes), `trend=metr-50-nov` (one line, large) and `question=le-pen` (its card; `none` closes either), `date=P4-48` (a date and its card). "What holds" takes `wins=firms` (a page;
`at-a-glance`, `states`, `persons`, `change`, `record`), `winsheet=2` (the next rows, or in times of change the next of every kind), `idea=habit-of-buyers` and
`voice=metaculus` (a card by the id of the file; `none` closes it) and `winscroll=.5` (how far down the card is read). The coming years of a firm or a
state open with `coming=nvidia` or `coming=CHN`; `side=2` turns to their second side, `about=1` says how they were found.

The rules under the Big Bang take `root=stays` (`cheapest`, `likely`, `grows`, `reaches`: near one of the five questions), `rule=light-cone` (the pointer
rests on this law's equation) and `shown=light-cone` (it is chosen). A law's card opens anywhere with `lawcard=light-cone` (`lawmore=1` unfolds it,
`lawscroll=.5` moves it, `turn=2` turns its number to the value with that place in the row, from 0), the column of what rules here with `rulelist=1`, the
list of all laws of this time with `lawall=1`, the search box with a word typed in it with `find=war` (`_` for a blank), `cause=` opens a turning point of the clock by its id, and `figure=isaac_newton` follows one life (`none` lets go).

The scene "Your life" is photographed only with `look.py shots LIST --scene personal`, and then only with the made-up person: a run that takes pictures never
opens anybody's own file. Its pictures are `view=ways`, `narrow`, `came` and `before`. The ways ahead take `way=product` (one of the ways, by its id),
`date=4` (the fourth half-year from today, held) and `card=1`; with `worked=0` the scene shows what stands there while nothing has been worked out for a file.
The narrow places take `year=2` (the third year), `place=0` (its card; `none` closes it), `unfold=1` (all of the card), `throat=0` (close to its gap) and
`rerun=1` (the first seconds again); how one came here takes `chapter=2`. `told=bare` shows the made-up person with a name, a birth year and the chapters
without levels, and nothing else, to see what is said where little is told; it is made from the sample, never from an own file, and holds for the rest of
its group of lines.

### Data

`Tools/frontier/build_hegemony.py` turns the gathered shares of power into `hegemony.json` and tests the rule for the years ahead.
`Tools/frontier/land.py` cuts the lands out of NASA's night picture (public domain), sizes them by those shares, lets neighbours
pull and coasts push until every year and every lever has its layout, and writes `ground.bytes` and `land.json`. The layout is
not found twice alike, so a plain run keeps the places that `land.json` has and remakes the outlines and the ground; `--fields` remakes only the ranks,
and `--layout` looks for new places (seven minutes). After new shares of power it is needed: a run whose lands would grow into each other in their
old places stops and says so. Whatever has places is made again after it: `build.py`,
`build_rivers.py`, `build_companies.py`, `build_sky.py`, `build_future.py`, `build_power.py`. `Tools/frontier/build.py` assembles `world.json` from
`research/*.json` (each value with source, date and link), `wealth-curves.json` (World Inequality Database) and what Jev judged.
Each other file of `Assets/Resources/Data/frontier` has the script of its name: `build_companies.py`, `build_money.py`,
`build_power.py`, `build_rivers.py` (what states spend), `build_future.py`, `build_you.py` (the records behind the hundred lives).
The network of who needs whom has its own three steps, `build_chain.py`, `build_web.py` (what a person keeps) and `build_moats.py`, then
`build_field.py` (laws, pushes, odds). `judge_needs.py` asked for the needs nobody had written down; what came of it stands in
`research/chain/added.json` and `everyday.json`. The forecasts and their test against the past have a folder of their own,
`Tools/frontier/predict` ([PREDICTION.md](frontier-review/PREDICTION.md)).
The `judge_*.py` scripts ask Jev, one plain question at a time, and keep the answers in `*-judged.json`; the decisions that
follow from them are in code. A name stands among the richest only while its owner is alive (`since` in `research/summit.json`).
