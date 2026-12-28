# The economy scene

`Assets/Scenes/Economy.unity`. "≈" marks what is judged, assumed, estimated, recalled or simulated. Model numbers come
from the data files or from the running app's own log; another build may print other ones.

## What the scene is

It shows the economy of the United States as a hill country whose ridges are industries and whose layers are government,
raw materials, manufacturing and infrastructure, services, and tech. The crest in front is the year shown; the years
back to 1947 lie behind it. A road of American lives since 1950 (≈ simulated) ends at the same present; it is seen in
the view "Families through time". There are 26 views in five groups, a silent tour of 21 stops, and controls for the
year and for trying changes. The scene joins measured national accounts to a model of people whose motives, choices and
mutual dealings are assumed.

## How to read it

The scene opens in 2025 on the view "The US economy", which is not the hill. Industries are cut stones as large as their
share of the year's GDP, in rows by layer. The market values of their companies are gold stones beside them, a dollar
drawn at a quarter. Earlier years are rows of thin plates to the left. On the right stand four gold stones of owners
(top 1%, next 9%, next 40%, bottom half) and a blue one of households, joined to the rows by eight roads: spending, pay,
owners' income, taxes on industries and on households, what the state buys, benefits, and public pay. Darker, with "≈",
is estimated or recalled.

On the hill:

* **Ground.** One solid body, a strip of facets every three years, older ones darker, the decades written along its edge
  (`Economy/Draw/HillGround.cs`). It is cut at the year shown; the white line on the cut is the crest.
* **Width** grows with the square root of real output without government: 11 times the output since 1947 draws the
  industries ≈ 3.3 times as wide. The steps between the layers keep their width, so the whole crest grows ≈ 2.5 times.
  The smallest industries are drawn wider than their share.
* **Height** is not output. How high a layer lies is an assumed order (≈): what others need lies lower. Within its layer
  a ridge stands higher the more of its value added goes to owners and the larger its share of output.
* **Roads** are flows: the wider, the more money or the more meetings. Bedrock, supply chains, rivers, encounters,
  betrayal and firm spending say how many of the widest they draw and what share of the whole those carry.
* **The road of lives** (view "Families through time"): one line is 100,000 people; partners' lines meet and a child's
  line begins where they join.

| Colour | Means (`Economy/EconomyStyle.cs`, `Docs/handoff/forms.md`) |
| --- | --- |
| gold | owners, capital, what is saved; who climbed |
| rose | wants; who fell; who cheats (red in "Cooperate or cheat?") |
| ice blue | fears |
| blue | people, households, wages; who cooperates |
| slate (steel) | the state, taxes; who stayed |
| red-brown | raw materials |
| sand | spending and trade, in "The US economy" and "Who holds power" |
| white | the crest; the most-followed people |

Every view has its own key at the foot, and a colour can change its meaning there: read the key first. In "Who holds
power" blue and red are the two parties; in "Repeated encounters" violet is half and half.

Most views are cut from solid stone. "The present as a contest", "Advantage through history" and "Who holds power" are
clouds of points and lines; "Families through time" is thin lines; "The price of money, and trade" is a flat chart; "Who
moved up or down" is flat streams; "The present, taken apart" is shaded surfaces and glass.

**How a thing is known:**

* **Measured:** national accounts, industries' value added, government outlays and receipts, companies' year-end values
  since 1996, audited filings, interest rates and tariffs, follower counts, votes and seats.
* **Recalled (≈):** company values before 1996 and all of those in "Companies live and die" (off by 30 to 50%), owners'
  shares of wealth before 1989, most of the psychology file.
* **Judged (≈)** by the AI model Jev or by the authors: whether a purchase answers a want or a fear, how a product is
  sold, which firm is major, advantage and its walls, how much a key moment touched an industry, how far rules bind an
  industry and it shapes them, where a firm's money moves it.
* **Estimated (≈):** 2026, from part of the year; the split between some industries before 1963, and software's before
  2017; how much of each industry's value added goes into upkeep (depreciation).
* **Simulated (≈):** every person, household group, meeting and life, and every year after 2026.

The line under the year chip keeps "MEASURED" and "MODEL" apart.

## All views

Layer files are `Assets/Scripts/Economy/Layers/<name>.cs` (the road: `Assets/Scripts/Humans/Smv/SmvLayer.cs`).
`HillWaveLayer` draws the hill on `HillGround` in the 16 views that stand on it. Ten show no hill: The US economy,
Families (it joins in the tour), Industries (only the crest it is taken from), History, Power, Money & trade, Mobility,
Mind, One person and Dilemma. Titles, sentences, keys and groups are in `HillPresets.cs`; how bright each part stands in
each view, in `Emphasis/EmphasisTable.cs`.

### The wave

At the foot: Wave, Layers, Bedrock, Supply chains, 1972, Families.

| id | title | what one sees | layer | measured | assumed, judged, recalled (≈) |
| --- | --- | --- | --- | --- | --- |
| overview | The US economy | stones by industry and company, past years, owners, households, eight roads of money | HillSweepLayer, HillSweepStones | value added, the year's accounts, market values since 1996, wealth shares since 1989 | earlier market values and wealth shares; which firms are major (Jev) |
| landscape | Layers of the economy | the hill; up to 24 plates for what government did; 25 firms as gold stones, from 2024 on | HillLandscapeLayer, HillMomentsLayer, HillActivityLayer | value added, market values | order and heights; how much a moment touched an industry, 2 to 4 (Jev) |
| foundation | Government, the bedrock | federal spending in four slabs (social programmes, military, interest, the rest), a white rail at receipts, earlier years behind, six pillars, the 14 widest roads out | HillFoundationLayer | federal outlays and receipts (OMB), state and local purchases (BEA) | who receives what (simulated groups); rule plates (Jev); 2026 (OMB's estimate) |
| roots | Industries depend on each other | the 20 widest purchases between industries, 40 of 100 such dollars | HillLandscapeLayer | input-output table of 2024 (BEA) | the same table for every year |
| y1972 | The economy in 1972 | the hill of 1972, the crest of 2025 as a white outline | HillWaveLayer, HillLandscapeLayer | real output, industries' shares | heights |
| section | Families through time | the road of lives since 1950 | SmvLayer, HillWaveLayer | totals the lives are scaled to | every life |

### The contest

At the foot: Industries, Advantage, History, Power, Other states.

| id | title | what one sees | layer | measured | assumed, judged, recalled (≈) |
| --- | --- | --- | --- | --- | --- |
| present | The present, taken apart | four terraces over the state; 88 firms as peaks (2025), width market share, height net margin, gold above a glass plane at 10% | HillPresentLayer | sales and margins, value added, all governments' outlays, who holds stock (Fed) | the Fortune 500's 10% as the normal profit; share taken from worldwide sales; small peaks; terrace heights |
| advantage | The present as a contest | firms as balance sheets in nine strata under the hill, their ties, owners as gold circles above; their history since 1947; years to 2030 | HillAdvantageLayer | 2026 market values, reports, contracts | advantage and walls (Jev); height, 55% advantage and 45% value; a likely world and eight what-ifs; every year after 2026 |
| history | Advantage through history | states, armies, firms and labs as tubes through time, moments as sparks, a cross-section at each; two stories | HillHistoryLayer | facts quoted from their pages | walls 0 to 4 (Jev); one thickness rule for unlike measures |
| politics | Who holds power | the two parties as streams since 1945, the president and seven offices below, the armed forces as a ring, trade partners, 63 key moments | HillPoliticsLayer | votes, seats, offices, military spending, trade | power: half for the presidency, a quarter for each chamber; walls (Jev); which moments count |
| regimes | What if: the US economy on another government | the US hills on the state of Sweden, China, Saudi Arabia (2024) or the Soviet Union (1980), and on their own | HillRegimeLayer | state spending, revenue and what it comes from, trade, state-held firms, top 1% shares, V-Dem's index (experts' ratings) | rules and capture per industry (Jev); the what-if itself |

### Money

At the foot: Who keeps it, Rivers, Companies, Firm spending, Money & trade, Attention.

| id | title | what one sees | layer | measured | assumed, judged, recalled (≈) |
| --- | --- | --- | --- | --- | --- |
| capture | Who keeps the money | where a household dollar goes: ≈ 41 cents to wages, 27 to owners, 14 to upkeep, 11 to imports, 7 to taxes (2025) | HillCaptureLayer | household spending; input-output table of 2024 | that table for every year; upkeep; imported parts counted as domestic; how a purchase is sold (Jev) |
| rivers | Rivers of desire and fear | the 15 widest pairs of roads from people to the industries they pay, rose for wants, ice blue for fears; saving gold, debt white | HillActivityLayer, HillWaveLayer | spending by category (BEA) | want or fear of each item (Jev); who buys what, saves and borrows (simulated households) |
| companies | Companies live and die | each company a road on its industry's ridge; a broken end failed, a bend was bought; the 30 most valuable of 49 alive and all 26 that ended | HillWaveLayer | founding years, ends | all market values (recalled); how each sells (colour, Jev) |
| strategy | Companies spend too | one large firm's year: suppliers, workers, the future, owners, the state; its years since 2015; five firms' spending on AI | HillStrategyLayer | audited filings of 25 firms, lobbying reports | supplier and worker split (from the industry's accounts); defensive or new, AI share, direction (Jev) |
| money | The price of money, and trade | federal funds, mortgage, Treasury and tariff rates as lines; exports and imports below | HillMoneyLayer | Federal Reserve, Freddie Mac, BEA | 2026, part of a year |
| social | Attention above capital | the most-followed Americans above the hill, as large as their following, placed by who follows whom on Instagram | HillSocialLayer | follower counts and follows (2025), advertising | who runs which company (Jev); creators' pay (a projection), widths of attention and spending on the loop, drawn from 2024 on |

### People

At the foot: Class, Mobility, Mind, Encounters, Betrayal.

| id | title | what one sees | layer | measured | assumed, judged, recalled (≈) |
| --- | --- | --- | --- | --- | --- |
| people | Class is height on the hill that pays you | groups of households at their income rank on the industry that pays them, the top 1% above; roads of who climbed or fell in ten years | HillActivityLayer, HillMobilityLayer | totals the lives are scaled to | the groups, their ranks and moves |
| mobility | Who moved up or down, and what came with it | five income fifths, ten years before and in the year shown; bars for what came with a move | HillMobilityLayer | US tax records 1996 to 2005 (dashed outlines; upright only while a fifth is pointed at) | the moves of simulated adults; what came with them is no proof of cause |
| mind | Inside one decision | a head, five wants ahead, five fears behind, what becomes of the money | HillMindLayer | | all of it |
| society | Repeated encounters | the 24 widest roads between groups that keep meeting: blue cooperate, rose cheat | HillLandscapeLayer, HillActivityLayer | GSS trust (opening level) | groups, meetings, strategies |
| betrayal | One betrayal | one group cheats a partner that trusted it; the rounds after | HillLandscapeLayer, HillActivityLayer | | all of it |

### One life

At the foot: One person, Ladder, Dilemma, You.

| id | title | what one sees | layer | measured | assumed, judged, recalled (≈) |
| --- | --- | --- | --- | --- | --- |
| atom | One person, up close | one simulated person (stands for 100,000): wants, fears, where the income comes from | HillCloseUpLayer, HillPersonLayer | | the person |
| ladder | The economic ladder | one life year by year as a road of plates, five events named, the parents' level as a rail | HillPersonLayer | | the life |
| dilemma | Cooperate or cheat? | the person and five others over 36 rounds; the groups of both parties as two rings | HillDilemmaLayer | | strategies, payoffs, their worth in dollars |
| you | Where do you stand? | your place by what you enter, your spending, your cushion, ten years on by fifths | HillYouLayer | national totals | the population; that your money goes where everyone's goes; 4% a year on savings |

## The hand

| Keys | Do |
| --- | --- |
| 1 2 3 4 5 | The US economy, Families, Layers, Who keeps it, Class |
| 6 7 8 9 0 | Rivers, Mind, Encounters, Bedrock, Companies |
| I, Shift+I | Advantage (again: its opening once more); there and in Industries Shift+I plays the opening backwards and returns to the first view |
| `,` `.` (Shift: ten) | year back, forward |
| R, Shift+R | play or pause the years with what changed in each, from the year shown, or from 1950 if that is 2025 or later; Shift+R always from 1950 |
| F | find a simulated American or one of the 1,139 most-followed accounts, with a forecast (≈) |
| N | next notable simulated person, or next member of the open group |
| T; then Space, Right or Enter, Left, P, Esc | tour: next, back, pause, leave |
| H or ?, V, F3, Tab, Esc | help; upright 9:16; figures; back to the universe; close |
| drag, right drag, Shift or middle drag, wheel | pull the ground, turn, slide, zoom |
| W A S D, Q E, + - | move, down and up, zoom |

The words at the foot choose a view: first the group, then the view; a group opens on the view last seen in it.
"Universe" and "Your life" beside the groups lead to the two other scenes. The help sheet (H) lists the views and the
keys. In the tour the keys for views, years, N, F and R are off; in "Advantage" and "History" those for years and N are.

* **Year chip** (top right): year, play, step, and a slider from 1950 to 2026 with marks where output fell (rose), the
  federal funds rate turned (gold) or tariffs jumped (steel). Dragging previews, letting go sets. Pointing at it tells
  how that year's accounts were made. It is hidden in the tour, in "Advantage" and in "History", which have years of
  their own. "Firm spending" and "Other states" open on 2025, "1972" on 1972; on leaving, your year comes back.
* **Explore the hill** (chip above the key, wide screens only, in Layers, Who keeps it, Class, Rivers, Supply chains and
  Companies): layers, then industry, company, group of households, one simulated person, and their mind.
* **Pointing** at a stone, a slab, a road or a line gives its name and numbers. A **click** on a hilltop flies to the
  industry, on a gold stone to the firm; a click on a road of encounters names its two groups. A click on a group's
  stone opens its panel (who they are, named employers, money, mind, encounters, one member), a double click its people.
  In "The US economy" a click on a layer's name opens the layer, in "Families" a click on a line opens that simulated
  life. Esc closes.
* **What if?** (chip, `UI/HillControls.cs`; in every view but "Families", not in the tour): pick a group, look into its
  mind, add to its reason, its fear or the sellers' pressure, let years pass; Reset undoes it all. "Sources" says what
  is judged and what assumed.
* **Panels**, each in its view: encounters and betrayal (Play, Step, Replay, Betray, and settings: forgiveness,
  mistakes, meeting again, polarisation, partner choice); firm spending (larger, smaller, largest investor); other
  states (which state; all in turn until one is picked); power (a year of its own or the chip's; five tabs: power,
  offices, army, trade, moments; portraits); history (two stories, 1945 to 2026 on AI and 1775 to 1815 on revolutions;
  moment by moment, Open, Play the story, a silent tour of 16 or 17 stops); advantage (network or history, worlds,
  years, strata, Play); mobility (who is counted); you (steppers; nothing entered is stored or sent).
* **Upright screens** show the same views with cameras of their own. The words at the foot wrap into rows. The year chip
  moves under the buttons and in most views keeps only year, play and step; dragging across it changes the year. Panels
  become sheets above the key; some stay folded until asked ("Show the reading", "Change the season", "Show all the
  numbers").

**The tour** (`Assets/Resources/Data/Walkthrough/economy_tour.json`, 21 stops, silent): families, the hill, bedrock,
money, other states, layers, companies, firm spending, advantage, owners, attention, class, rivers, mobility, one
person, mind, dilemma, games between groups, ladder, you, return. At every stop but the last the fields `measured`,
`judged` and `assumed` say which is which. It waits at "Where do you stand?", and moving the camera pauses it.

## The model

**Industries** (`Data/economy/industries.json`): 25 industries in 5 layers, value added from BEA for 1947 to 2025 and an
estimate for 2026. How each divides it is taken from 2024 for every year: pay and taxes on production from BEA's
input-output table, upkeep (depreciation) ≈ estimated, the rest to owners. Files are under `Assets/Resources/`; their
formats are in `Docs/DATA.md`.

**The money circuit** (`circuit.json`, `Model/MoneyCircuit.cs`) balances each year's money between industries, four
wealth groups of the Federal Reserve's accounts, government and the rest of the world; it scales the industries' shares
of 2024 to the year's national totals. It is computed and not drawn; the year chip's notes come from it. A second
calculation (`Land/MoneyRouting.cs`) pays the money out to the groups of households. Its 2025 line in the app's log (≈)
reads wages $15.73T, capital income $5.33T, transfers $4.95T, taxes $5.25T and household spending $21.63T, and its eight
checks pass.

**Economic lives** (`Model/EconomicLives.cs`, `LivesSimulation.cs`, `TraitSampler.cs`): 5006 lines of 100,000 people
each, 1946 to 2026, all ≈. Each has a parent's earnings rank to start from (rank-rank slope 0.34), traits, a left-right
lean (six times in ten the parent's) that each year's party shares turn into a party, a strategy for dealing with
others, and yearly work, income, spending, saving and debt. Totals are scaled to the national accounts. Model and data
in 2025 (app log):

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
room; the cut is set so that ≈ 12% of adults are in control in 2025. The chip's "driven by fear" (≈ 54% in 2025) and "on
fantasy" (≈ 19%) are fixed shares the authors gave each kind of spending (`spending.json`), times the year's mix.

**Groups and encounters.** Each year every adult falls into one of twelve groups by a rule on their own record; a spouse
without work takes the other's group (`groups.json`). The shares of adults in 2025 are the model's, from the app's log,
beside what the literature says:

| Group | Rule | 2025 ≈ | literature |
| --- | --- | --- | --- |
| The 1% | the top 1% by net worth | 1.0% | 1% |
| Business owners | self-employed and either wealthy or earning the median or more | 4.1% | 3-4% |
| Gig & freelance | self-employed otherwise | 2.7% | 2.5-4.5% |
| Professional-managerial class | employees in the top fifth of household income | 18.9% | 15-19% |
| Working poor | employees in the bottom 30% of household income | 7.0% | 4-13% |
| Public servants | other employees of government | 4.7% | 4-5% |
| Office & knowledge workers | other employees in office industries | 7.9% | 6-10% |
| Frontline & trades workers | all other employees | 20.4% | 20-25% |
| Comfortable retirees | not employed, 62 or older or on Social Security, which is less than half of their cash income | 9.7% | 11-14% |
| Social Security retirees | the same, but it is half or more | 12.9% | 9-11% |
| Students & young adults | not employed, under 25 | 3.8% | about 4% |
| Out of work | not employed otherwise | 6.9% | 6-9% |

The groups are split by industry and party into "players" (121 in 2025, ≈; `Land/PlayerCensus.cs`), small ones pooled.
The season (`games.json`, `Land/SocialSeason.cs`) is tit for tat between them for 96 rounds. Each deals with the ten it
is most exposed to, itself among them. Openings come from affinity and GSS trust. People who reason more forgive now and
then; the others repay the other party for what their own side received from it. Partners are chosen, 2 moves in 100 are
mistakes, and there are no random numbers. In the 2025 log cooperation rises from ≈ 0.33 to ≈ 0.73; with nobody
forgiving it ends at ≈ 0.43. A betrayal in round 48 can be played out.

**Running without being shown.** `LandModelLayer` and `Land/LandService.cs` build each year anew: the industries'
accounts, the groups, their money and the season, which the views use, and with them the rings, canals, falls and checks
of a bowl-shaped form that no view shows. `HillSnapshotLayer` and `Model/WorldModelLoader.cs` (the file `global.json`)
run and feed no view. The bowl's drawing layers (`LandscapeLayer`, `InhabitantsLayer`, `FlowsLayer`, `SocialLayer`,
`SectionLayer`, `IndustryWallLayer`, `LandLegend`, `LandPicker`) are not created (`EconomyLayouts.cs`). `LandViewLayer`
draws nothing but is needed: it sets a view's year, plays the season and eases every part's brightness.

## Limitations

| Measured | Modelled (≈) |
| --- | --- |
| value added, national accounts, federal budget | how money is routed between groups and industries |
| market values since 1996, filings, rates, tariffs, follower counts | every life, group and meeting |
| income mobility in tax records | motives, fears, fantasy, agency and strategies |
| state spending of other countries | those states' rules laid under US industries |

* The industry and income files keep BEA's figures from before its revision of 30 September 2026. The revision raised
  2025 GDP by 0.3% and personal income by 0.9%; taxes and saving moved more. The simulated lives use the revised saving
  rate (5.4% in 2025), the money circuit the earlier one (4.6%).
* What industries buy from each other, and how each divides its value added, is taken from 2024 for every year; only the
  totals follow the year.
* The company values in "Companies live and die" are recalled, and the years between two of them are filled in.
* One line is 100,000 people, so the top 1% of adults are ≈ 27 lines; small groups are pooled.
* The simulated pay adds up to BEA's total, not to its industries: ≈ 0.43 of BEA's figure in finance and 4.2 times it in
  hardware (2025, app log).
* The season treats each group as a crowd with a share that cooperates, not as single people; several of its settings
  are design parameters.
* Most values in the psychology file are recalled and not checked against primary sources.
* The hill's layers are an order of dependence, chosen and not measured. People are paid by an industry, not by a firm;
  the employers named in a group's panel are ≈ shares of US jobs.

## Where the code lies

All under `Assets/Scripts/Economy/` unless said otherwise.

| Part | Files |
| --- | --- |
| views, keys, camera, emphasis | `HillPresets.cs`, `EconomyViews.cs`, `Emphasis/EmphasisTable.cs` (what each view shows) |
| which scene form runs | `EconomyLayouts.cs`, `EconomyPresets.cs`, `EconomyStage.cs`; `HillSweepLayer.On` (the first view's stones; `-classicwave` turns them off) |
| data | `Data/`, `Layers/EconomyLoaderLayer.cs`; files in `Assets/Resources/Data/economy/` |
| lives, circuit, mind, games, history, regimes | `Model/` |
| players, money, season, shapes and layouts | `Land/` |
| drawing | `Layers/Hill*.cs` (tables above); `Draw/` (ground, cut stone, roads, colour checks) |
| colours and sizes | `EconomyStyle.cs` |
| chips and panels | `UI/`; shared state `EconomyState.cs`, `YouState.cs`; help `Assets/Scripts/UI/HudHelp.cs` |
| labels and replay | `HillLabels.cs`, `EconomyReplay.cs`, `UI/ReplayPanel.cs`, `Layers/HillReplayLayer.cs` |
| tour | `Assets/Scripts/Director/TourData.cs` |
| pictures from a list of views | `EconomyShots.cs` |
