# The economy scene

`Assets/Scenes/Economy.unity`. "≈" marks what is judged, assumed, estimated or simulated. Model numbers below come from
the data files or from the running app's own log; another build may print other ones.

## What the scene is

It shows the economy of the United States as one large solid: a hill country whose ridges are industries and whose
layers are government, raw materials, manufacturing and infrastructure, services, and tech. The crest in front is the
year shown; the ribs behind it are the years back to 1947. A road of American lives since 1950 (≈ simulated) runs up to
it, seen in the view "Families through time". There are 26 views in six groups, a silent tour of 21 stops, and controls
for the year and for trying changes. It joins measured national accounts to a model of people whose motives, choices and
mutual dealings are assumed.

## How to read it

The scene opens on the view "The US economy", which is not yet the hill: industries are cut stones in rows by layer,
companies' market values gold stones beside them, earlier years thin plates to the left, owners and households to the
right, joined by roads of pay and spending. Sizes are shares of each year's GDP; a dollar of company value is drawn at a
quarter. Darker, with "≈", is estimated or recalled.

On the hill:

* **The hill** is one solid body, a strip of facets every three years (`Economy/Draw/HillGround.cs`). Each industry is a
  ridge, each layer a terrace, government the bedrock under all. It is cut at the year shown; the white line is the crest.
* **Width** grows with the square root of real output: in the tour's words, 11 times the output since 1947 draws the
  industries ≈ 3.3 times as wide. **Height** is the assumed order of what depends on what, not a measured value.
* **Ribs** behind the crest are past years, labelled by decade. **Roads** are flows: the wider, the more money or the
  more meetings. Each view says how many of the widest it draws and what share they carry.
* **The road of lives** (view "Families through time"): one line is 100,000 people; partners' lines meet and a child's
  line begins where they join.

| Colour | Means (`Economy/EconomyStyle.cs`, `Docs/handoff/forms.md`) |
| --- | --- |
| gold | owners, capital, what is saved |
| rose | wants; also cheating |
| ice blue | fears |
| blue | people, households, wages; also cooperating |
| slate (steel) | the state |
| red-brown | raw materials |
| white | the crest, and what is looked at |

Some views have their own key at the foot (Republican red and Democratic blue in politics; violet for half and half).
Read the key first. Solid stone is what has happened; white is for the viewer or what was measured.
Most views are cut from solid stone. "Advantage", "History" and "Power" are drawn as point clouds and lines, and
"Industries" (the present) as shaded surfaces and glass.

**Measured, judged, simulated.** Measured: national accounts, industry value added, federal outlays and receipts,
market values, filings, rates and tariffs. Judged (≈, by the AI model Jev or by the authors): how a purchase is sold
(want or fear), which firm is major, moats, key moments, a firm's direction. Simulated (≈): every person, household
group, meeting and life, and every year after the present. The line under the year chip keeps "MEASURED" and "MODEL"
apart.

## All views

Layer files are `Assets/Scripts/Economy/Layers/<name>.cs` (the road: `Assets/Scripts/Humans/Smv/SmvLayer.cs`). Hill
views stand on `HillGround`, drawn through `HillWaveLayer`. Titles, sentences, keys and groups: `HillPresets.cs`.

### The wave

| id | title | what one sees | layer | measured | assumed or judged (≈) |
| --- | --- | --- | --- | --- | --- |
| overview | The US economy | stones by industry and company, past years, pay and spending | HillSweepLayer, HillSweepStones | value added, market values | recalled values; which firms are major |
| landscape | Layers of the economy | the hill; gold firm stones; plates for government key moments | HillLandscapeLayer, HillMomentsLayer, HillActivityLayer | value added | layer order, heights; moment scores |
| foundation | Government, the bedrock | four slabs by what federal money pays for; taxes in, programmes out | HillFoundationLayer | federal outlays and receipts (OMB, BEA) | rule plates; government as what all stands on |
| roots | Industries depend on each other | the 20 widest purchases between industries, 40 of 100 such dollars | HillLandscapeLayer | input-output (BEA, 2024 table) | |
| y1972 | The economy in 1972 | the 1972 hill, today's crest as a white outline | HillGround, HillWaveLayer | real output, industry shares | heights |
| section | Families through time | the road of lives up to the hill | SmvLayer, HillWaveLayer | calibration totals | every life |

### The contest

| id | title | what one sees | layer | measured | assumed or judged (≈) |
| --- | --- | --- | --- | --- | --- |
| present | The present, taken apart | firms as peaks, width market share, height net margin, gold above normal profit | HillPresentLayer | sales, margins, government budget | the normal-profit level (10% net margin) |
| advantage | The present as a contest | firms as balance sheets and their ties; scenarios 2027 to 2030 | HillAdvantageLayer | 2026 market values, reports, contracts | walls, powers, scenarios, every year after 2026 |
| history | Advantage through history | actors as tubes through time, with walls; two stories | HillHistoryLayer | facts quoted from pages | walls 0 to 4; thickness rule |
| politics | Who holds power | offices, army, trade and turning moments since 1945 | HillPoliticsLayer, HillMomentsLayer | elections, offices, trade | what mattered and how much |
| regimes | What if: the US economy on another government | the same hills on Sweden's, China's, Saudi Arabia's or the Soviet state | HillRegimeLayer | state spending and revenue (IMF), V-Dem | rules and capture per industry; the what-if itself |

### Money

| id | title | what one sees | layer | measured | assumed or judged (≈) |
| --- | --- | --- | --- | --- | --- |
| capture | Who keeps the money | where a household dollar goes: wages, owners, upkeep, imports, taxes | HillCaptureLayer | input-output, national accounts | shares per purchase; kind of purchase (Jev) |
| rivers | Rivers of desire and fear | spending roads to industries, rose for wants, ice blue for fears; saving and debt | HillActivityLayer, HillWaveLayer | spending by category | want or fear per kind; simulated households |
| companies | Companies live and die | each company a road on its industry's ridge; a broken end failed, a bend was bought | HillWaveLayer | market values, births, ends | how each sells (colour) |
| strategy | Companies spend too | one large firm's year: suppliers, workers, the future, owners, the state | HillStrategyLayer | latest annual filing | defensive or new, AI share, direction; supplier and worker split |
| money | The price of money, and trade | rates and tariffs over the years, exports and imports below | HillMoneyLayer | Fed, Freddie Mac, Treasury, BEA | |
| social | Attention above capital | the most-followed Americans above the economy, placed by Instagram follows | HillSocialLayer | follower counts, 2025 | widths of the loop from firms to creators and back |

### People

| id | title | what one sees | layer | measured | assumed or judged (≈) |
| --- | --- | --- | --- | --- | --- |
| people | Class is height on the hill that pays you | groups of households on the industry that pays them; the top 1% above | HillActivityLayer, HillMobilityLayer | totals calibrated to | groups, heights |
| mobility | Who moved up or down, and what came with it | five income fifths, 2015 to the year shown; measured tax records dashed | HillMobilityLayer | Treasury panel 1996-2005 | the moves of simulated adults |
| mind | Inside one decision | a head, five wants ahead, five fears behind, where the money goes | HillMindLayer | | all of it |
| society | Repeated encounters | roads between groups that keep meeting: blue cooperate, rose cheat | HillLandscapeLayer, HillActivityLayer | GSS trust (opening level) | groups, meetings, strategies |
| betrayal | One betrayal | one group cheats a partner that trusted it; the rounds after | HillLandscapeLayer, HillActivityLayer | | all of it |

### One life

| id | title | what one sees | layer | measured | assumed or judged (≈) |
| --- | --- | --- | --- | --- | --- |
| atom | One person, up close | one simulated person (stands for 100,000), drives and money | HillCloseUpLayer, HillPersonLayer | | the person |
| dilemma | Cooperate or cheat? | the person and counterparts over 36 rounds; two parties around | HillDilemmaLayer | | strategies, payoffs, their worth in dollars |
| ladder | The economic ladder | one life year by year up and down, parents' level as a rail | HillPersonLayer | | the life |
| you | Where do you stand? | your place by what you enter, spending, ten years on by fifths | HillYouLayer | national totals | the population; that you spend and earn as it does |

## The hand

| Keys | Do |
| --- | --- |
| 1 2 3 4 5 | The US economy, Families, Layers, Who keeps it, Class |
| 6 7 8 9 0 | Rivers, Mind, Encounters, Bedrock, Companies |
| I, Shift+I | Advantage; play it backwards (Shift+I works there and in the present) |
| `,` `.` (Shift: ten) | year back, forward |
| R (Shift: from the start) | replay the years from 1950 |
| F | find an actor: a simulated American, or an account |
| N | next notable person or group member |
| T; then Space or Right, Left, P, Esc | tour: next, back, pause, leave |
| H or ?, C, V, F3, Tab, Esc | help; all ways to see; upright 9:16; figures; back to the universe; close |
| drag, right drag, Shift or middle drag, scroll, W A S D Q E, + - | move and turn |

Views without a key are chosen from the words at the foot: first the group, then the view. The help sheet (H) says the
rest.

* **Year chip** (top right): year, play, step, and a slider from 1950 to the latest year with marks at turning points.
  Dragging previews, letting go sets. It is hidden in the tour, in "Advantage" and in "History". Firm spending
  and the other states open on the latest year; "1972" sets 1972 while it is shown.
* **Explore the hill** (chip above the key; layers, who keeps it, class, rivers, supply chains, companies): layers, then
  industry, company, group of households, one simulated person, and their mind. On the hill a click flies to what is
  clicked; a double click on a group's stone shows its people.
* **What if?** (chip, `UI/HillControls.cs`): change one group's reason, fear or the pressure from sellers, step the years,
  Reset undoes. Its "Sources" says what is judged and what assumed.
* **Panels**, each in its view: encounters and betrayal (Play, Step, Replay, Betray, and settings: forgiveness, mistakes,
  meeting again, polarisation, partner choice); firm spending (larger, smaller, largest investor); regimes (which state);
  power (tabs and years); history (two stories: the AI revolution and the age of revolutions, each with its moments);
  advantage (network or history, worlds, years, Play); mobility (who is counted); you (steppers; nothing entered is stored
  or sent).
* **Hover** a label for what it is; click it to focus.
* **Upright screens** show the same views with cameras of their own. The words at the foot wrap into rows, the year chip
  moves under the buttons, and panels become sheets above the key; some stay folded until asked ("Show the reading",
  "Change the season", "Show all the numbers").

**The tour** (`Assets/Resources/Data/Walkthrough/economy_tour.json`, 21 stops, silent): families, the hill, bedrock,
money, other states, layers, companies, firm spending, advantage, owners, attention, class, rivers, mobility, one person,
mind, dilemma, games between groups, ladder, you, return. Each stop's `measured` and `assumed` fields say which is which.

## The model

**Industries** (`Data/economy/industries.json`): 25 industries in 5 layers, value added from BEA, 1947 to 2025 and a
2026 estimate, with how each splits into pay, taxes on production, depreciation and owners' share. Files are under
`Assets/Resources/`; their formats are in `Docs/DATA.md`.

**The money circuit** (`circuit.json`, `Model/MoneyCircuit.cs`) balances each year's money between industries, four
wealth groups of the Federal Reserve's accounts, government and the rest of the world. It is computed and not drawn.
The 2025 money check in the app's log (≈ modelled routing) reads wages $15.73T, capital income $5.33T, transfers
$4.95T, taxes $5.25T and household spending $21.63T, and its identities close.

**Economic lives** (`Model/EconomicLives.cs`, `LivesSimulation.cs`): ≈ 5006 lines of 100,000 people each, 1946 to 2026,
each with a parent's earnings rank (rank-rank slope 0.34), a party often taken from a parent, traits, a strategy for
dealing with others, and yearly work, income, spending, saving and debt. Totals are calibrated to the national accounts.
Where the model and the data still differ (2025, app log):

| | model ≈ | data |
| --- | --- | --- |
| top 1% share of wealth | 44% | 31% |
| top 10% | 75% | 68% |
| bottom half | 1.0% | 2.5% |
| debt to disposable income | 64% | 91% |
| consumer debt to disposable income | 15% | 22% |
| homeownership | 65.0% | 65.3% |
| bottom fifth children reaching the top fifth | 7.1% | 7.5% |

A person is "in control" when their agency score (`psyche.json`) reaches a cut and their savings or business give them
room; the cut is set so that ≈ 12% of adults are in control in 2025.

**Groups and encounters.** For each year the lives are sorted into the twelve groups of `groups.json` and split by
industry and party into "players" (121 in 2025, ≈; `Land/PlayerCensus.cs`). The season (`games.json`,
`Land/SocialSeason.cs`) is tit for tat between them for 96 rounds: each player's ten largest exposures, openings from
affinity and GSS trust, forgiveness from those who reason more, loyalty to one's own side, partner choice, a mistake
now and then, and no random numbers. In the 2025 log cooperation rises from ≈ 0.33 to ≈ 0.73; with nobody forgiving it
ends at ≈ 0.43. A betrayal in round 48 can be played out.

**Running without being shown.** An earlier form of the scene drew each year as a bowl. Its layout, money routing with
canals and falls, and its other checks are still computed on every load and on a change of year (`LandModelLayer`,
`Land/LandService.cs`); of these, the shown views use the players, the season and some money figures. `LandViewLayer`
still runs. The bowl's drawing layers (`LandscapeLayer`, `InhabitantsLayer`, `FlowsLayer`, `SocialLayer`,
`SectionLayer`, `IndustryWallLayer`, `LandLegend`, `LandPicker`) are not created (`EconomyLayouts.cs`).

## Limitations

| Measured | Modelled (≈) |
| --- | --- |
| value added, national accounts, federal budget | how money is routed between groups and industries |
| market values, filings, rates, tariffs, follower counts | every life, group and meeting |
| income mobility in tax records | motives, fears, fantasy, agency and strategies |
| state spending of other countries | those states' rules laid under US industries |

* The industry and income files keep BEA's figures from before its revision of 30 September 2026; expect about 1% on
  2025 levels (the revised saving rate is used).
* One line is 100,000 people, so the top 1% of adults are ≈ 27 lines; small groups are pooled.
* The season treats each group as a crowd with a share that cooperates, not as single people; several of its settings
  are design parameters.
* Most values in the psychology file are recalled and not checked against primary sources.
* The hill's heights are an order of dependence, chosen and not measured. Companies belong to industries; people are not
  tied to the firms that employ them.

## Where the code lies

All under `Assets/Scripts/Economy/` unless said otherwise.

| Part | Files |
| --- | --- |
| views, keys, camera, emphasis | `HillPresets.cs`, `EconomyViews.cs`, `Emphasis/EmphasisTable.cs` (what each view shows) |
| which scene form runs | `EconomyLayouts.cs`, `EconomyPresets.cs`, `EconomyStage.cs` |
| data | `Data/`, `Layers/EconomyLoaderLayer.cs`; files in `Assets/Resources/Data/economy/` |
| lives, circuit, mind, games, history, regimes | `Model/` |
| players, money, season, shapes and layouts | `Land/` |
| drawing | `Layers/Hill*.cs` (table above); `Draw/` (ground, roads, labels, colour checks) |
| colours and sizes | `EconomyStyle.cs` |
| chips and panels | `UI/`; shared state `EconomyState.cs`; help `Assets/Scripts/UI/HudHelp.cs` |
| labels and replay | `HillLabels.cs`, `EconomyReplay.cs`, `Layers/HillReplayLayer.cs` |
| pictures from a list of views | `EconomyShots.cs` |
