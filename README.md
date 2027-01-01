# why

> **Repository Status — Superseded & Ready for Read-Only Archive**
>
> Active development has separated cleanly out of this Unity monorepo into the **CausalityIndex** ecosystem so `why-2` can be preserved intact as a read-only historical archive:
>
> - **[`why-3`](https://github.com/atonalfreerider/why-3)** — Standalone 3D WebGL & WebXR spatial observatory (TypeScript, React Three Fiber, Three.js, WebXR) consuming CausalityIndex over HTTPS and read-only visual snapshots.
> - **[`causalityindex-public`](https://github.com/atonalfreerider/causalityindex-public)** — Public Python SDK, remote MCP v2 proxy, immutable SHA-256 forecast commitments, Misses-First 6-suite benchmark leaderboard, and agent discovery endpoints (`/llms.txt`, `agent.json`, OpenAPI 3.1).
> - **`atonalfreerider/causalityindex-engine`** *(private)* — Standalone zero-Unity forecasting engine, Story-Shield v2 debiasing weights, CEO/transcript signal pipelines, MOBIUS + TypeSafe Jev HITL routing, and agentic DDoS/mousetrap hardening.

A causality graph that starts at the Big Bang and ends at the present moment. It is built to show, cleanly and at every scale, how each layer of reality made the next possible—from fundamental physics and chemistry, through the biosphere and human civilization, into today's global economy, firms, states, individual actors, and autonomous AI swarms—by which empirical law, and to use that causal structure to forecast what may come next. Every forecast can be turned backward in time and tested against what actually happened.

![Everything: the clock of deep time, the tree of life, and the human branch](Docs/images/overview.jpg)

---

## Contents

1. [Reading the Graph](#reading-the-graph)
2. [Scene 1 — Deep Time & History (`Why.unity`)](#scene-1--deep-time--history-whyunity)
   - [The Rules (E8 & 291 Empirical Laws)](#the-rules-e8--291-empirical-laws)
   - [Red — Matter & Cosmos](#red--matter--cosmos)
   - [Green — Biosphere & Evolution](#green--biosphere--evolution)
   - [Blue — Human Civilization, Lifelines & Footprint](#blue--human-civilization-lifelines--footprint)
3. [What Rests on What — The 3D Graph of Causes (`K`)](#what-rests-on-what--the-3d-graph-of-causes-k)
4. [The Present (`0` / `Tab`) — Why, Where & What Next](#the-present-0--tab--why-where--what-next)
   - [Why: The Dependency Tree & One Actor](#why-the-dependency-tree--one-actor)
   - [Where: True Earth Globe & Economic Power Cartogram](#where-true-earth-globe--economic-power-cartogram)
   - [What Next: Backtested Forecasts & Accountability](#what-next-backtested-forecasts--accountability)
5. [Scene 2 — The American Economy (`Economy.unity`, All 26 Views)](#scene-2--the-american-economy-economyunity-all-26-views)
6. [Scene 3 — Your Life (`Personal.unity`)](#scene-3--your-life-personalunity)
7. [Controls](#controls)
8. [Narration & Vertical Product Demo Pipeline](#narration--vertical-product-demo-pipeline)
9. [Meta Quest (Hand-Tracked XR)](#meta-quest-hand-tracked-xr)
10. [Project Architecture, Testing & Tooling](#project-architecture-testing--tooling)
11. [Sources](#sources)

---

## Reading the Graph

| Dimension | Meaning |
| --- | --- |
| **Path** | Time runs clockwise. From the Big Bang at 6 o'clock the path circles a super-logarithmic clock of deep time (`Ft(t) = t^(t^(-1.4 - 2.39t))`): stars and the Sun, Earth, and life near 10 o'clock. At 3 o'clock (5,000 years ago) it leaves the circle onto a straight near-linear human branch ending at the present moment. |
| **Color** | The three tiers of the universe: **red** = physical matter, **green** = biosphere & life, **blue** = human minds, civilization, and knowledge. In the present economy they encode what work acts upon (matter, life, knowledge). **Gold** marks extraordinary wealth, excess profit, and the most watched or powerful actors. Everything else stays neutral grey. |
| **Height** | The same hierarchy: matter at the bottom, life above it, humans on top. Individual human lifelines rise and fall with modeled social market value. |
| **Radius** | Distance from our lineage. The inner track is our own line—the matter that became the Sun, Earth, first cells, vertebrates, primates, and civilizations. Outward lies everything else: in red, space itself (one blade per thousandfold scale); in green, diverging branches of life; in blue, competing peoples arranged west to east. |
| **Glow** | Attention: our direct lineage, famous figures, active laws, and narration-cued highlights. |

---

## Scene 1 — Deep Time & History (`Why.unity`)

`Why.unity` renders all **18 deep-time and historical views**, the **Book of Laws**, the **3D Graph of Causes**, the **Present Frontier**, the **67-stop guided tour**, and a **9:16 vertical mode**.

### The Rules (E8 & 291 Empirical Laws)

There was no before. Under the Big Bang stands one white drawing: **E8**, 240 points in eight dimensions, each joined to its 56 nearest neighbors. Out of it grow **5 branches**, one for each fundamental question (*What stays the same? What is the best way? What is likely? What grows? What reaches what?*), along them **15 equation forms**, and on their twigs **291 laws across 18 eras**—spanning fundamental physics, physical and prebiotic chemistry, cellular evolution, ecology, neurobiology (`SRGAP2C`), evolutionary social dynamics (Dunbar's number `150`, gossip/exile, male reproductive skew), categorized cognitive biases and neurochemical storytelling circuits, market competition, and autonomous agent swarms.

**287 laws** carry measured empirical checks (`28` laws, `151` rules, `97` models, `5` conjectures, and `10` failed hypotheses shown darkest), and **275** plot live interactive curves where parameters can be tuned directly on the card. Every view displays a quiet count of the laws active there. See [Tools/laws](Tools/laws/README.md) and [THEORY-4.md](Docs/theory/THEORY-4.md).

| ![The rules: E8, five questions, fifteen kinds of equation, 291 laws](Docs/images/rules.jpg) | ![A law and its card: formula, measured test, and tunable curve](Docs/images/law-card.jpg) |
| --- | --- |
| **The rules (`view=rules`).** E8, five questions, fifteen equation forms, and 291 empirical laws across 18 eras. | **A law and its card.** Interactive formula, empirical check against measurements, and matching law forms across tiers. |

### Red — Matter & Cosmos

Space is drawn as the wheel of a compressor. **Ten blades** leave our line, each **1,000× wider than the next**—from the observable universe (`10²⁷ m`) through our supercluster, the Milky Way, the solar nebula, the rocky planets, the Sun, Earth, a country, and a village down to one person (`1 m`). Our own matter travels along the inner white-hot thread from the Big Bang to today. Point at any blade, icon, or tie-line to read its scale; press **G** for the live distance/time scale probe.

| ![Cosmos: Big Bang to the Sun](Docs/images/cosmos.jpg) | ![Stars: Galaxy, solar nebula, Sun](Docs/images/stars.jpg) | ![Early Earth: 4.6 to 3.5 billion years ago](Docs/images/earth.jpg) |
| --- | --- | --- |
| **Cosmos (`2`).** Ten logarithmic scale blades from the Big Bang to the Sun. | **Stars.** The Milky Way, collapsing solar nebula, and ignition of the Sun. | **Early Earth.** Accretion, the Theia Moon-forming impact, and the first oceans. |

### Green — Biosphere & Evolution

The **TimeTree of Life** (`1,610` families) unfolds as an expanding canopy of roots ordered by trophic food chain, with apex predators and our direct lineage glowing along the inner track. At three key epochs (Devonian seas, Mesozoic dinosaurs, Miocene grasslands), trophic pyramids visualize the **~10% caloric transfer rule** between levels. Mass-extinction views expand the end-Permian (**The Great Dying**) and end-Cretaceous (**The asteroid**) collapses and rebounds so species loss and ecological radiation are legible in detail.

| ![Life: 4.2 billion years of evolution](Docs/images/life.jpg) | ![Complex life: the last billion years](Docs/images/complex-life.jpg) | ![The Great Dying: 300 to 170 Ma](Docs/images/great-dying.jpg) |
| --- | --- | --- |
| **Life (`3`).** 4.2 billion years of evolution from LUCA to primates, our ancestors glowing on the inside track. | **Complex life.** Multicellular radiation, Ediacaran to modern phyla across the last billion years. | **The Great Dying.** End-Permian collapse (300–170 Ma): the tree narrows with lost families, then rebounds. |

| ![Mammals: the last 250 million years](Docs/images/mammals.jpg) | ![The asteroid: 100 to 30 Ma](Docs/images/asteroid.jpg) |
| --- | --- |
| **Mammals.** Last 250 million years from early synapsids through mammalian radiation. | **The asteroid.** The Chicxulub impact (66 Ma) narrowing the canopy and opening the age of mammals. |

### Blue — Human Civilization, Lifelines & Footprint

People are rendered as translucent-cranium heads whose brain volumes match fossil records across the hominin line. From *Homo sapiens* (`300,000` years ago), regional streams fan out **west to east** from the *Histomap* (Sparks 1931) continued through modern GDP shares, with **exponential population-size width scaling** flaring outward into the modern era. Inside the US band (`1950–now`), simulated gender-separated lifelines rise and fall with modeled social market value (`smv`); famous historical figures illuminate influence networks (`figure`); and regional Instagram fame clouds converge at **Lives today** (`8`). **Human footprint** (`9`) stacks the three tiers vertically: **8.3 billion people** above **livestock & crops** (biosphere biomass controlled) above **minerals & fuels** (physical Earth extracted).

| ![Hominins: the last 9 million years](Docs/images/hominins.jpg) | ![Prehistory: 300,000 years of Homo sapiens](Docs/images/prehistory.jpg) | ![Civilizations: 3000 BCE to now](Docs/images/civilizations.jpg) |
| --- | --- | --- |
| **Hominins (`4`).** True brain-volume progression along our ancestral line. | **Prehistory.** Out-of-Africa dispersion and 300,000 years of *Homo sapiens* migrations. | **Civilizations (`5`).** West-to-east streams flaring exponentially with global population to today. |

| ![Modern era: 1776 to now](Docs/images/modern.jpg) | ![Women and men: US 1950 to now](Docs/images/smv.jpg) | ![Lives today: where every line arrives](Docs/images/present.jpg) |
| --- | --- | --- |
| **Modern era (`6`).** 1776 to today by GDP power share, west to east. | **Women and men (`7`).** Simulated US cohorts (1950–now) with marriage, births, and social market value. | **Lives today (`8`).** Every regional stream converging into today's global population and fame clouds. |

| ![Human footprint: People above Biosphere above Earth](Docs/images/footprint.jpg) | ![Following Isaac Newton](Docs/images/figure.jpg) | ![Guided tour](Docs/images/tour.jpg) |
| --- | --- | --- |
| **Human footprint (`9`).** Three-tier living stack: people on top, farmed biosphere in the middle, extracted minerals below. | **Following a figure (`F`).** Isaac Newton among contemporaries, highlighting who shaped whom. | **Guided tour (`T`).** 67 stops (63 voiced in John V4) with attention beacons from the Big Bang to today. |

![Vertical 9:16 mode](Docs/images/vertical.jpg)

*Vertical mode (`V`): every view, HUD, and tour card automatically re-lays out for 9:16 phone video (`1080×1920`).*

---

## What Rests on What — The 3D Graph of Causes (`K`)

![The graph of causes: every law stands on what it cannot do without](Docs/images/graph.jpg)

The clock shows *when* something began. Pressing **K** (or dragging the top switch) morphs it into a **3D directed dependency graph** showing *what rests on what*—**1,038 nodes** and **3,084 causal links** rising from physics at the bottom to human decisions and agent swarms at the top. In 81 of 100 links, the older law sits strictly below what depends on it.

* **298 causal rules (`281` laws from the Book of Laws + `16` multi-agent/stranger interaction rules + `1` open step)** across red (matter), green (life), and blue (mind/civilization). Node size scales with downstream dependents: on **"Many ways win" (Entropy, `S = k ln W`)** stand **236 laws** (**920 total nodes**). Clicking **"Without it"** removes any node and darkens everything whose support collapses.
* **4 decision-making players** sit at the summit: **Person**, **Organisation**, **Swarm of agents**, and **State**—each driven by **5 fears** on the left and **5 wants** on the right (**40 drives** total). For a person, these are the project's canonical ten: **Starvation, Isolation, Murder, Exposure, Childless** (fears) vs **Food, Collective, Law, Shelter, Sex** (wants).
* **572 empirical causes** and **32 outcomes** unpack what raises or lowers income, status, firm trust, state stability, and storytelling/cognitive-bias dynamics—including cynical true-desire / true-fear models distinguishing root incentives from surface-level narrative shields.
* **By name (`73` entities):** **44 large firms** and **29 states** plotted as forecast clouds for today, 2027, and 2029 (locked December 2026).
* **19 Agent Swarm streams:** 15 bottlenecks showing what autonomous agent swarms buy plus 4 high-value commercial revenue rivers (enterprise migration, information/deal brokerage, bespoke video/3D production, and remote physical-digital manufacturing). Gold rings rank candidate businesses with 1-year survival odds; the repository ships with 3 synthetic sample proposals, while a user's own `~/.why-personal/proposals.json` stays strictly local and outside Git.

See [THEORY-5.md](Docs/theory/THEORY-5.md) and [Tools/graph](Tools/graph/README.md).

| ![Half way between clock and graph](Docs/images/graph-stair.jpg) | ![A person with ten canonical drives](Docs/images/graph-person.jpg) | ![The graph without entropy](Docs/images/graph-without.jpg) |
| --- | --- | --- |
| **Half way (`graph=0.5`).** Every law suspended directly above the moment on the clock when it began to rule. | **A person.** Five canonical fears (left), five canonical desires (right), and the full causal tower underneath. | **"Without it".** Removing entropy leaves 236 laws (920 total nodes) without support. |

| ![By name: 44 firms and 29 states forecast cloud](Docs/images/graph-names.jpg) | ![Agent swarm streams and ranked business proposals](Docs/images/graph-streams.jpg) |
| --- | --- |
| **By name.** 44 firms and 29 states arranged by growth trajectory through 2027 and 2029. | **19 Swarm streams.** Bottleneck throats, gold supplier benchmarks, and ranked business proposals. |

---

## The Present (`0` / `Tab`) — Why, Where & What Next

Press **0** or **Tab** to enter the present moment, navigable across three lenses (**Space** cycles between **Why**, **Where**, and **What next**; **1–5** filter by People, Money, Power, Attention, and Future). See [FRONTIER.md](Docs/FRONTIER.md), [CHAIN.md](Docs/CHAIN.md), and [DATA.md](Docs/DATA.md).

### Why: The Dependency Tree & One Actor

![The Tree: everything stands on what it needs](Docs/images/tree.jpg)

Every industry and firm stands on its physical, biological, and knowledge dependencies: frontier AI at the canopy, then clouds, servers, chips, lithography, electricity, and coal/minerals at the roots. Each plate represents **$1 billion/year** of value added; gold marks excess returns above normal profit, rising to the golden ownership ring (top 1% owning ~42% of global wealth).

| ![NVIDIA supply-chain stack](Docs/images/why-nvidia.jpg) | ![TSMC competitive moat rings](Docs/images/moat.jpg) | ![Laws of competition: gold draws rivals](Docs/images/law.jpg) |
| --- | --- | --- |
| **Firm stack (`NVIDIA`).** Live root links connecting TSMC, ASML, SK hynix, Zeiss, power, and cloud fleets. | **Moats (`TSMC`).** Each ring equals one year a well-funded rival needs to catch up (ASML ≈ 18, TSMC ≈ 11, OpenAI ≈ 2). | **Laws of competition (`L`).** Nine animated empirical laws of firm survival and margin erosion. |

| ![Shifting field: machines do the work](Docs/images/push.jpg) | ![What if Taiwan stops?](Docs/images/stop.jpg) | ![Historical Tree: 1900](Docs/images/tree-years.jpg) |
| --- | --- | --- |
| **Shifting field.** Live structural shocks pushing the tree (AI build-out, tariffs, demographics, energy). | **What if it stops? (`Taiwan`).** Shock propagation tested on 21 historical supply halts (18/21 directional accuracy). | **The years (`1900`–`Today`).** Seven historical trees showing supply chains deepening from 5–8 steps to 10–14. |

| ![What may come: OpenAI 10-year probability field](Docs/images/future.jpg) | ![One person: hospital nurse](Docs/images/person.jpg) |
| --- | --- |
| **What may come (`OpenAI`).** Loose-plate 10-year outcome field calibrated from 5,900 firm histories. | **One person (`hospital-nurse`).** Income river, protective skill moats, five roots, and forward paths. |

| ![Canonical 5 Fears and 5 Desires](Docs/images/person-drives.jpg) | ![Company hill: concentric Wage Path vs steep Wealth Climb](Docs/images/person-paths.jpg) |
| --- | --- |
| **Canonical 5+5 Actor Drives.** Five fears (`Starvation, Isolation, Murder, Exposure, Childless`) driving into the rear skull base/limbic brain; five desires (`Food, Collective, Law, Shelter, Sex`) projecting from the frontal cortex. | **Wage Orbit vs Wealth Climb.** Forward probability field contrasting a flat concentric **Wage path** orbiting a **Company hill** against a steep entrepreneurial **Wealth climb**. |

### Where: True Earth Globe & Economic Power Cartogram

The map supports a continuous geometric transition from the **true geographic 3D Earth globe** (`geoscale=1 globe=1`), unwrapping west-to-east and rescaling countries by **economic power and populated density** (shrinking uninhabited regions while elevating dense hubs of wealth), with sub-surface supply-chain dependencies curving underneath the terrain. Drag the left sea-level ruler to flood any wealth threshold; click **Place me** to simulate 100 trajectories from your starting point (offline only).

| ![True geographic 3D Earth globe](Docs/images/frontier-globe.jpg) | ![Economic power cartogram](Docs/images/frontier.jpg) |
| --- | --- |
| **True Earth globe.** Exact planet geography prior to unwrapping and economic rescaling. | **Where: Power (`lens=power`).** Each state sized by its 7-factor share of global power, lights as people, gold as wealth. |

| ![Where: Money and wealth relief](Docs/images/frontier-money.jpg) | ![Where: Global attention cloud](Docs/images/frontier-attention.jpg) |
| --- | --- |
| **Where: Money (`lens=money`).** Logarithmic wealth topography with the interactive net-worth sea-level slider. | **Where: Attention (`lens=attention`).** Global visibility and social-media fame clouds floating over regions. |

### What Next: Backtested Forecasts & Accountability

Every forecasting rule is backtested out-of-sample before being locked forward. See [PREDICTION.md](Docs/frontier-review/PREDICTION.md), [Six Months RESULT.md](Tools/laws/now/RESULT.md), [Old Clocks RESULT.md](Tools/laws/clock/RESULT.md), and [IDEAS.md](Tools/laws/wins/IDEAS.md).

| ![What next: 1990 backtest](Docs/images/next.jpg) | ![Six months: 148 tracked lines](Docs/images/six-months.jpg) | ![What holds: 165 praised ideas tested](Docs/images/what-holds.jpg) |
| --- | --- | --- |
| **What next (`1990`).** Roll the clock back to any year since 1950, fan out what was predicted, and overlay reality. | **Six months.** 148 live series, 59 yes/no questions, and a 78-day calendar locked for H1 2027. | **What holds.** 165 popular strategies for people, firms, and states graded against empirical evidence, plus 59 forecasters. |

| ![What we said: locked forecast wall](Docs/images/what-we-said.jpg) | ![Old clocks: 1980 climate backtest](Docs/images/clocks.jpg) | ![Who stays: 2028 leaders and CEOs](Docs/images/stays.jpg) |
| --- | --- | --- |
| **What we said.** Accountability wall tracking 635 locked forecasts—plates turn solid on hits and crack on misses. | **Old clocks (`1980`).** 39 historical clock backtests comparing cross-domain laws (67% beat naive) vs curve fits (27%). | **Who stays.** 522 locked survival forecasts for 29 state leaders, 44 CEOs, and the 10 richest individuals. |

---

## Scene 2 — The American Economy (`Economy.unity`, All 26 Views)

Open `Assets/Scenes/Economy.unity` (or choose **"The American economy"** via `C`) for the deep US macroeconomic topology—an interactive hill country whose strata stack **Government (bedrock) → Raw Materials → Manufacturing & Infrastructure → Services → Tech**, stretching from 1947 to the live crest with simulated American households since 1950. Press **R** to replay history year by year (`Shift + R` from 1950), **T** for its 21-stop guided tour, and **1–9, 0** for quick views. Full documentation in [Docs/ECONOMY.md](Docs/ECONOMY.md).

### The Wave, Strata & Bedrock

| ![The US economy overview](Docs/images/economy-overview.jpg) | ![Families through time](Docs/images/economy-section.jpg) | ![Layers of the economy](Docs/images/economy-landscape.jpg) |
| --- | --- | --- |
| **The US economy (`1`).** Cut-stone industry output, gold market caps, owners, households, and eight capital flows. | **Families through time (`2`).** Simulated American lifelines joining at marriage and branching at birth. | **Layers of the economy (`3`).** Industry ridges stacked from raw materials up through tech. |

| ![Government, the bedrock](Docs/images/economy-foundation.jpg) | ![Industries depend on each other](Docs/images/economy-roots.jpg) | ![The economy in 1972 vs today](Docs/images/economy-y1972.jpg) |
| --- | --- | --- |
| **Government, the bedrock (`9`).** Federal spending strata underneath every industry, with tax inflows and program outflows. | **Supply chains (`roots`).** Input-output roads linking industries weighted by annual dollar flows. | **1972 vs today (`y1972`).** Historical cross-section overlaid against today's crest. |

### The Contest, Power & Regimes

| ![The present, taken apart](Docs/images/economy-present.jpg) | ![The present as a contest](Docs/images/economy-advantage.jpg) | ![Advantage through history](Docs/images/economy-history.jpg) |
| --- | --- | --- |
| **The present, taken apart.** 88 major firms exploded by market share (width) and excess margin (gold height). | **The present as a contest (`I`).** 2026 arena of balance sheets inside market value, inter-firm flows, and owners above. | **Advantage through history.** States, armies, alliances, firms, and AI labs tracked as tubes through time. |

| ![Who holds power](Docs/images/economy-politics.jpg) | ![What if: China's government](Docs/images/economy-regimes-china.jpg) | ![What if: Saudi Arabia's government](Docs/images/economy-regimes-saudi.jpg) |
| --- | --- | --- |
| **Who holds power (`politics`).** Political parties through time, executive cascade, and armed-forces ring. | **What if: China's state.** Same US hills on a 33%-GDP state bedrock with state-owned summits (steel) vs private (gold). | **What if: Saudi Arabia's state.** Resource-revenue stratum (60% oil) and state-controlled energy/telecom summits. |

### Money, Firms & Attention

| ![Who keeps the money](Docs/images/economy-capture.jpg) | ![Rivers of desire and fear](Docs/images/economy-rivers.jpg) | ![Companies live and die](Docs/images/economy-companies.jpg) |
| --- | --- | --- |
| **Who keeps the money (`4`).** Each household dollar split across wages, owners, upkeep, imports, and taxes. | **Rivers of desire and fear (`6`).** Household spending flowing into industries—rose for wants, ice blue for fears. | **Companies live and die (`0`).** Corporate lifelines rising and falling along industry ridges by market cap. |

| ![Companies spend too](Docs/images/economy-strategy.jpg) | ![The price of money, and trade](Docs/images/economy-money.jpg) | ![Attention above capital](Docs/images/economy-social.jpg) |
| --- | --- | --- |
| **Companies spend too (`strategy`).** Filing-backed corporate spending directions with Jev causal arrows. | **Price of money & trade (`money`).** Fed funds, mortgage, Treasury yields, and tariff rates on the wave's time axis. | **Attention above capital (`social`).** Most-followed Americans floating above the hills by Instagram follow graph. |

### People, Mobility, Decisions & Games

| ![Class is height on the hill](Docs/images/economy-people.jpg) | ![Who moved up or down](Docs/images/economy-mobility.jpg) | ![Inside one decision](Docs/images/economy-mind.jpg) |
| --- | --- | --- |
| **Class on the hill (`5`).** Households positioned on the industry that pays them, with the top 1% floating above. | **10-year mobility ladder (`mobility`).** Five income rungs (2015→2025) showing climbs, falls, and tax-record validation. | **Inside one decision (`7`).** One household mind balancing wants ahead, fears behind, and capital outlay. |

| ![Repeated encounters](Docs/images/economy-society.jpg) | ![One betrayal](Docs/images/economy-betrayal.jpg) | ![One person, up close](Docs/images/economy-atom.jpg) |
| --- | --- | --- |
| **Repeated encounters (`8`).** Iterated tit-for-tat cooperation and defection between household groups. | **One betrayal (`betrayal`).** Watch retaliation propagate in rose and forgiveness restore blue rounds. | **One person, up close (`atom`).** Individual simulated actor's wants, fears, and income source. |

| ![The economic ladder](Docs/images/economy-ladder.jpg) | ![Cooperate or cheat](Docs/images/economy-dilemma.jpg) | ![Where you stand](Docs/images/economy-you.jpg) |
| --- | --- | --- |
| **The economic ladder (`ladder`).** One household's year-by-year climb or fall along the hill. | **Cooperate or cheat? (`dilemma`).** Live iterated prisoner's dilemma arena across social roles. | **Where you stand (`you`).** Place your own household on your hill, inspect runway and odds (100% offline). |

---

## Scene 3 — Your Life (`Personal.unity`)

The final word on the time bar opens `Assets/Scenes/Personal.unity`, mapping an individual's life chapters, economic mobility, narrow bottleneck opportunities, and relative standing in the 1,074-person global Instagram fame cloud. The repository ships with a synthetic sample profile (**Alex Mercer**). Anyone can generate their own offline profile locally in `~/.why-personal/` (see [Tools/personal](Tools/personal/README.md)); personal data never leaves your computer, is excluded from Git, and is never opened by headless screenshot or demo-rendering runs.

| ![Your next five years](Docs/images/ways.jpg) | ![Where it stays narrow](Docs/images/life-narrow.jpg) |
| --- | --- |
| **Your next five years (`1`).** Forward roads from the brow sized by odds of self-sufficiency and capital kept, with 100 simulated lives walking each path. | **Where it stays narrow (`2`).** Defensible economic bottlenecks, how long each stays narrow, and what tests it. |

| ![How you came here](Docs/images/life-came.jpg) | ![Your life on the causality graph](Docs/images/life-before.jpg) |
| --- | --- |
| **How you came here (`3`).** Chronological chapter plates scaled by duration and inflection points. | **Earlier 4-tier causality drawing (`4`).** Full life timeline anchored over Matter/Life/Civilization with 2026–2027 mobility rivers and the 1,074-person Fame Cloud above. |

---

## Controls

### Deep Time, History & Graph of Causes (`Why.unity`)

| Input | Action |
| --- | --- |
| Right drag | Orbit |
| Middle drag / Shift + left drag | Pan |
| Scroll | Zoom toward cursor |
| `W A S D` / `Q E` | Move camera |
| `1`–`9`, `0` | Views: Everything, Cosmos, Life, Hominins, Civilizations, Modern era, Women & men, Lives today, Human footprint, and `0` for The present |
| `C` | Visual view picker across all scenes |
| `U` / `[` `]` | Unroll timeline window around focus / widen or narrow window |
| `K` | Morph between the Clock of Deep Time and the 3D Graph of Causes (click to focus node, drag to orbit/pull, `Esc` step back) |
| `L` | Show laws active in current view (or cycle competition laws in the Tree; in unrolled windows: log / mixed / linear time) |
| `,` / `.` | Turn the interactive parameter on an open law card down or up |
| `/` | Global search: any law, cause, moment, view, historical figure, person, firm, or state |
| `T` | Guided tour (`Space`/`Right` next, `Left` back, `P` pause, `M` mute, `Esc` exit) |
| `Tab` | Jump between the Present and the Clock |
| `F` | Historical figures alive at the current moment |
| `G` | Scale probe on the matter blades (distance in meters & years per world unit) |
| `V` | Toggle 9:16 vertical video layout |
| `H` | Help overlay |

### The Present (`0` / `Tab`) & Economy Scene (`Economy.unity`)

| Input | Action |
| --- | --- |
| `Space` | In The present: cycle **Where** → **Why** → **What next** |
| `1`–`5` | In The present: filter by People, Money, Power, Attention, Future |
| Click / `Esc` | Inspect firm, state, person, or dependency stack / step back |
| Year slider / Sea-level ring | Scrub 1900–2026 Trees, 1980–2050 maps, historical backtests, or raise the wealth sea level |
| `R` / `Shift + R` | In `Economy.unity`: play/pause the economic wave through time (from current year or 1950) |
| `I` | In `Economy.unity`: open "The present as a contest" arena |

---

## Narration & Vertical Product Demo Pipeline

* **Guided Tour Narration:** Both the 67-stop `Why` tour (`Assets/Resources/Data/Walkthrough/tour.json`, 66 narration scripts) and 21-stop `Economy` tour (`economy_tour.json`) are voiced in **John V4** (ElevenLabs) and verified against on-screen captions via TypeSafe Jev. Regenerate audio locally (gitignored) with `python3 Tools/synthesize-narration-elevenlabs.py`.
* **4-Part 60-Second Vertical Product Demo Pipeline (`Tools/look/demo_render.py` + `Tools/look/film.py`):**
  1. Synthesizes narration via ElevenLabs `/with-timestamps` (key read from `$ELEVENLABS_API_KEY` or `~/.secrets/api-keys/eleven-key.txt`, never printed or committed) so every camera beat, icon pop-up, close-up zoom, and HDR label glow fires on the exact spoken word.
  2. Supports clean presentation flags (`cleanhud=1`, `cleanlabels=1`, `glow=...`), Genesis HDR E8 unfold (`unfold=`, `spiralfly=`), close-up causal node flights (`gfocus=`), true-geography globe unwrap & economic rescaling (`geoscale=`, `globefly=`, `geofly=`, `spikesfly=`), live HQ-to-tree assembly (`assemblefly=`, `nodezoom=`), and clean actor drives/paths (`drivesclean=1`, `fearfly=`, `desirefly=`, `pathsfly=`).
  3. Renders 30 fps `1080×1920` H.264 MP4s across both `Why` and `Economy` scenes (with seamless `ffmpeg xfade` cross-dissolve and `-16 LUFS` loudness normalization) plus 12-frame timestamped audit strips into gitignored `Captures/demo-v1/`.

---

## Meta Quest (Hand-Tracked XR)

All scenes run natively on **Meta Quest** (OpenXR 1.19, Android, Vulkan, single-pass instanced, XR Hands 1.10) with zero impact on desktop builds. Every view becomes a walkable room-scale diorama controlled purely by hand tracking (no controllers required):

| Hand Gesture | Action |
| --- | --- |
| Right-hand Meta aim ray + pinch | Select labels, figures, firms, laws, or panels |
| Pinch + drag (either hand) | Grab and move the world |
| Two-hand pinch | Pull/push to scale the world; twist to rotate |
| Turn left palm toward face | Open wrist menu (tour transport, chapters, scene switch, replay, recenter) |

Build with `Tools/build-quest.sh` (`--copy`, `--install`) or **Why > Quest > Build APK** (`Builds/Quest/why.apk`, `io.primitive.why`).

---

## Project Architecture, Testing & Tooling

**Engine:** Unity `6000.7.1f1`, URP `17.7`, OpenXR `1.19`. Open `Assets/Scenes/Why.unity`, `Assets/Scenes/Economy.unity`, or `Assets/Scenes/Personal.unity` and press Play—all geometry, shaders, and datasets build procedurally at runtime in ~4–8 seconds. On a fresh clone, run `Window > TextMeshPro > Import TMP Essential Resources` once in the Editor.

| Path / Tool | Purpose |
| --- | --- |
| [Docs/handoff/README.md](Docs/handoff/README.md) | Developer starting point: current state, open issues, and roadmap |
| [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md) | Data-space rendering core, GPU clock/branch/lens warp, shaders, anchors, layers, and modules |
| [Docs/DATA.md](Docs/DATA.md) | Complete schema and provenance for every dataset under `Assets/Resources/Data/` |
| [Docs/FRONTIER.md](Docs/FRONTIER.md) & [Docs/CHAIN.md](Docs/CHAIN.md) | Present-day map and dependency tree methodology, measurements, and assumptions |
| [Docs/ECONOMY.md](Docs/ECONOMY.md) | Complete reference for all 26 views and economic models in `Economy.unity` |
| [Docs/unity-6000.7.md](Docs/unity-6000.7.md) | Unity 6000.7 capabilities evaluated and adopted |
| `python3 Tools/compile-check.py` (`--editor`) | Fast out-of-Editor C# compilation check (`615` runtime / `648` editor scripts) |
| Unity EditMode Test Suite | **207 automated EditMode tests** covering Genesis curves, Frontier globe/cartogram math, canonical 5+5 drives & paths, laws, and economy models |
| `python3 Tools/look/look.py` | Headless Linux build, smoke test, and screenshot runner (`build`, `shots`, `test`) |
| `python3 Tools/look/docs.py --player Builds/Look/why.x86_64` | Rebuilds all **79 updated `1600×900` view images** in `Docs/images/` across `Why`, `Economy`, and `Personal` |
| `python3 Tools/look/demo_render.py --render` | End-to-end 4-part vertical `1080×1920` demo renderer with John V4 word-synced narration |
| `Tools/jev.py` / `Tools/jev.ps1` | TypeSafe AI **Jev** structured semantic judgments ([Docs/jev-setup.md](Docs/jev-setup.md)) |

---

## Sources

* **Cosmic Scale & Chronology:** [Observable Universe Scale](https://people.cs.umass.edu/~immerman/stanford/universe.html) · [Home in Relation to Everything](https://en.wikipedia.org/wiki/Observable_universe#/media/File:Home_in_Relation_to_Everything-Observable_Universe.png) · [Chronology of the Universe](https://en.wikipedia.org/wiki/Chronology_of_the_universe) · [Geologic Time Scale](https://en.wikipedia.org/wiki/Geologic_time_scale)
* **Phylogenetic Tree of Life:** [TimeTree of Life](http://www.timetree.org/book)
* **Human History & Population:** [The Histomap](https://www.thehistomap.com/about) · [OWID Population Growth](https://ourworldindata.org/population-growth-over-time) · [Econosystemics](https://econosystemics.com/?p=9) · [UN World Population Prospects](https://population.un.org/wpp/Download/Standard/Population/) · [US Census Fertility](https://www.census.gov/data/tables/time-series/demo/fertility/his-cps.html)
* **Demography & Life Expectancy:** [OWID Life Expectancy](https://ourworldindata.org/life-expectancy-how-is-it-calculated-and-how-should-it-be-interpreted) · [Why Women Live Longer Than Men](https://ourworldindata.org/why-do-women-live-longer-than-men) · [CDC NSFG Key Statistics](https://www.cdc.gov/nchs/nsfg/key_statistics/n-keystat.htm) · [Partner Statistics](https://bedbible.com/average-number-of-sexual-partners-promiscuity-statistics/)
