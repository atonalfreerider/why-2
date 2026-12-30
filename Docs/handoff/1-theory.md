# Track 1: theory, prediction, and the design as a whole

*For the deep session (Opus 5.6, effort xhigh; max for a single hard question). It thinks, tests and decides; it writes no app code, no narration and gathers no data itself. What it needs from
the others it orders (see "Orders" in [README.md](README.md)). State of 30 December 2026: five sessions of this track are done. What they did and what comes next: [part 8](#8-where-to-start).*

What this track is for: **turn a picture that explains the present into a theory that can be wrong.** The app now shows a hierarchy of causes, moats, laws, a
shifting field and fields of chances. Only a part of that has been tested, and the tests were humbling. The next step is not more pictures. It is to find which
of our sentences survive a test, to say them in one theory, and to let the design follow from it.

Contents: [1 the theory as it stands](#1-the-theory-as-it-stands) · [2 what holds, what fell](#2-what-holds-what-fell) ·
[3 the weak points](#3-the-weak-points-in-order-of-how-much-hangs-on-them) · [4 the experiments](#4-the-experiments) · [5 rules of testing](#5-rules-of-testing) ·
[6 the design as a whole](#6-the-design-as-a-whole) · [7 decisions that are the owner's](#7-decisions-that-are-the-owners) · [8 where to start](#8-where-to-start)

---

## 1. The theory as it stands

**In one sentence:** things stand on what they cannot do without; what catches a flow that others need, and is hard to go round, keeps part of it and lasts.

Three tiers, one direction of cause: matter carries life, life carries mind. Every picture in the app is one of these statements made visible.

| Statement | As a rule | Where it lives |
| --- | --- | --- |
| **Height** | level = 1 + the highest level among the things it cannot do without (need ≥ ½) | `build_chain.py`, [CHAIN.md](../CHAIN.md) |
| **Weight** | what a thing carries = what stays with it + everything that grows out of it | the wood of the Tree |
| **Fall** | when something stops, whoever needs it falls by the scarcest input, after its stock is gone, and less where a second source exists | `ChainShock.cs`, class `Shock` in `build_chain.py` |
| **Gold** | what is kept beyond ten of each hundred dollars of sales | `kept`, `gold` in `chain.json` |
| **Moat** | the years a rich newcomer would need; geometric mean of three answers; deep from 5 years | `build_moats.py` |
| **One person** | log₁₀ keeps = −2.45 + 0.36·log₁₀ flows past + 0.51·rare + 0.94·log₁₀ land; 42 kinds of work, R² .86, typical miss ×3.9 | `build_web.py` |
| **Nine laws** | survive, compete, erode, big, learn, replace, ground, return, run | `laws-play.json`, `field.json` |
| **Power of a land** | the plain mean of seven measured shares | `build_hegemony.py` |
| **What may come** | a field: what became of things of the same kind, size, pace and moat | `build_field.py`, `predict/` |

**A conjecture worth working out: one law for all three tiers.**

> what stands = the flow it catches × the part it keeps × the time it can hold it

In life this is almost an identity (living weight = food turned over × how long it stays; about a tenth of the calories pass each step). For a firm it says: value =
sales × what is kept × the years the moat holds. For a person: the river past them × the share that stays × the years they can stand there. The three handles of
the person's law, the three answers of the moat rule and the price of a share are then one thing. If that is true, moats judged in years must show in market
values (experiment 5), and firms and species must die by the same rule (experiment 10). If it is not, we should stop drawing them alike.
**The first half has been tried and did not show**: the market pays no more for a dollar of profit behind a moat that we judged longer (5a). The sum stays true, as sums do; as a law it has nothing behind it yet.

The theory in one page, eight rules and what each forbids: [THEORY-2.md](../theory/THEORY-2.md). We wrote down seven things it promised, and how sure we were. **None of the seven came true.**

**Why things change**, across all three tiers, with seven rules that can lose and the day on which each is settled: [THEORY-3.md](../theory/THEORY-3.md). What the test one year ahead said, and 2027: [YEAR.md](../theory/YEAR.md).

**The laws themselves, era by era, and how far each one sees:** [THEORY-4.md](../theory/THEORY-4.md), with 255 equations worked out ([book of laws](../../Tools/laws/README.md)), the clock set back 39 times and 522 forecasts from today. It is the newest page and the one to read first.

The older theory of the economy scene is in [THEORY.md](../hills-design/THEORY.md): every actor runs one program (money in → a mind weighs desire against fear →
money out → the next balance sheet). Two things in it are not yet in the new present: **the two rivers of desire and fear for every actor**, and **temper**
(how far one looks ahead, how much one stakes, how much one guards), which today only moves the bodies on the map.

## 2. What holds, what fell

Tested means: against what really happened, by a rule fixed before the scores. The full reports: [PREDICTION.md](../frontier-review/PREDICTION.md),
[METHOD.md](../../Tools/frontier/predict/METHOD.md), [LAWS.md](../../Tools/frontier/predict/laws/LAWS.md), [COMBINE.md](../../Tools/frontier/predict/combine/COMBINE.md).

| Holds | How sure |
| --- | --- |
| Causes forecast the number of people better than any simple guess: +22% (states), +29% (lands), ten years ahead | proven |
| "Nothing changes" is a bad forecast: beaten in 10 of 13 groups | proven |
| Our wide ranges hold 75 to 92 of 100 truths where 80 are promised | proven, except in the worst decades (as few as 58) |
| A deep moat halves the chance to vanish: 15 of 100 in ten years against 29 | counted, but small: 51 firms that a rating house called deep *before* the outcome, against look-alikes of the same size and profit. Whether *our* judged years do the same is open (experiment 5) |
| Big stays big: 93 of 100 firms twice as large as number ten are still among the ten after ten years, of the others 40 | counted |
| The machines on top stand on shallow moats, those who feed them on deep ones | judged, by one rule for all |
| The chain of work got longer: some 5 to 8 steps in 1900, some 10 to 14 today | safe against doubt about the needs; the order of the years in between is not |
| Next year = where it stands + four fifths of its usual pace (the mean of five and of thirty years): off by 0.93 of a usual year's change, the best simple guess 1.02; 185 lines, 46 years; built anew by a second reader ([YEAR.md](../theory/YEAR.md)) | proven, but small: twenty lines carry nearly all of it, none of it shows on lines never revised |
| The mean of a plain pace and of professionals beats the professionals | on five of eight American lines, and for growth in 155 countries |
| The rule of the stop tells *whether* something falls: right in 18 of 21 real stops | counted, but it hangs on where one says that harm begins |
| A law whose numbers were measured somewhere else beats the best simple guess in 67 of 100 clocks, one fitted to the curve in 27 ([RESULT.md](../../Tools/laws/clock/RESULT.md), Q1) | proven on 39 clocks that I chose, in all three tiers |
| What the others of its kind did teaches more than a thing's own past: a miss of 0.86 against 0.97, 3,893 lines, 13 of 13 kinds (Q4) | proven, on lines that nobody chose |
| The calendar of elections and the rules of the office tell who is still there: 83 of 100 of the next best count in democracies | counted, 11,279 cases since 1980; nothing gained elsewhere. So it stands since the calendar was told two more things, after its first score had been seen; at the first trial it was 87 |
| Half a year ahead, one named law for each kind of line misses 91 of 100 of the better of the two plainest guesses ([now](../../Tools/laws/now/RESULT.md), N1) | counted, 565 past cases of 140 lines of technology, money and work; tried on the future in July 2027 |
| Where a law foretells a jump larger than the range around it, about half of the jump comes (0.52; at five of six clocks between 0.41 and 0.77; for tests with a ceiling 0.90) | found on the same 55 cases, after the forecasts had been seen: a hint until July 2027 |
| A high margin lasts: 63 of 100 firms of the best fifth are still in it five years later ([wins](../../Tools/laws/wins/RESULT.md)) | counted, 24,539 firm-years of 4,367 American firms |
| Among countries equally rich, the best fifth by seven traits grew 1.8 points a year faster over ten years than the worst; 0.9 inside one part of the world | counted at five clocks; turned round once, in 1990, with the former Soviet lands |

| Fell | What the past said |
| --- | --- |
| A recipe of nine praised traits finds the firms that will win | 23 of 100 in its best tenth, 23 in its worst, 20 by luck ([wins](../../Tools/laws/wins/RESULT.md)) |
| Winners win again | 24 of 100, luck gives 20 |
| What machines can do goes on at its usual pace | missed more than "it stays as it is" in the eight cases there are; six of them are one line, so it says little either way ([now](../../Tools/laws/now/RESULT.md)) |
| The laws of competition make forecasts better | one helps by a hair (*replace*, homes, 0.7%); *big* was in from the start; seven fail or cannot be told |
| The average of several guesses beats the engine | passed in none of 13 groups; three of the four voices are one opinion |
| Big grows on big | the lead of the largest shrinks by 2.2% a year |
| The very fast fall back faster | they fell back *less* than the rule for all others thought |
| High profit foretells growth or decline of a trade | it says nothing |
| Where it narrows, money turns gold | only 22 of 100 golden dollars lie where a thing is hard to replace |
| Give and take between states is strong | weak: after a blow the next answer is a blow 69 times in 100, after a kindness still 50; old habits tell as much, and Washington moved no more often after China's blows than before them |
| One fading time for each kind of thing ("every lead has a half-life") | beats the simple guesses in 5 of 13 groups; learned before and after 1990 it does not agree ([PACE.md](../../Tools/frontier/predict/pace/PACE.md)) |
| Thrift, or a price for all, mends the stop rule | neither does. The rule itself is level with "what is missing × its share of the cost", and behind it once our guesses are taken out ([STOPS.md](../../Tools/frontier/predict/stops/STOPS.md)) |
| The market sees the same moats | correlation −0.24 over 40 firms ([SMALL.md](../../Tools/frontier/predict/small/SMALL.md)) |
| What others build on keeps less | not proven, and not even the direction is safe: 29 pairs of 15 things |
| The ranges can be widened until they hold in bad decades | no: a bad decade comes before anybody can have learned from it |
| Today's chain of work is the longest | in 72 of 100 throws of the judged needs. Longer than in 1900: in 99 |
| What moved fast last year moves fast next year | says nothing once the pace of five and thirty years is known |
| 26 causes written down beforehand (interest, oil, permits, profits …) make next year's forecast better | 2 of 100, not proven; for consumer prices they did harm |
| Matter and life foretell mind at ten years, not the reverse | true by its own measure (+6.8 against −0.9 of 100), and gone once a country's output is known |
| Gap to the richest, investment, schooling, trade explain a land's growth | fine stories; without them the forecast was no worse |
| One can see in the line which law it follows (Q2) | 3 in 100 worse than one plain law for all |
| I know beforehand which law wins (Q5) | 23 of 39, where my own sureness said 26 |
| A model that reads the page knows more than the numbers ([reads](../../Tools/laws/reads/RESULT.md)) | in none of four questions, 1,281 cases |
| Something foretells a new war between states better than the plain share | nothing did |
| Alpha, beta, gamma, delta are four kinds of people; E8 is the law of all particles; the holofractal sum gives sizes | each fell on a number ([THEORY-4.md](../theory/THEORY-4.md), part 6) |

Sentences that must not come back to the screen are collected in [must-not-say.md](must-not-say.md).

## 3. The weak points, in order of how much hangs on them

**What we would write today**, after the first seven tests ([THEORY-2.md](../theory/THEORY-2.md) itself stays as it was written):

- **Standing** (R1) holds as a way to draw. As a history it says one thing for sure: the chain is longer than in 1900.
- **Falling** (R2): the rule knows who stands on what and whether a cut reaches them. It does not know how far they fall. The largest gap is on the side of the *seller*: where shelves are full, orders fall by far more than what is missing.
- **Hold** (R3) is not one number. Until a clock that knows nothing of anybody's opinion (margins in the accounts, 5b) agrees with our judged years, a moat in years is an opinion, and is drawn and told as one.
- **Fading** (R4): a pace falls early, a fifth to a third within a few years, and what is left lasts long. Our best guess is that two things are mixed in it: a lasting pace, and the luck of the ten years in which we measured it. The free shares and "back toward the usual pace of its kind" both forecast better than our curve. **This is the best lead we have**, and it came after the scores: it needs a plan of its own.
- **Size protects** (R5) stands as before. **Peak and floor** (R7) goes back to being a story with cases on both sides. R6 and R8 have not been tried by us.

And one lesson about ourselves: we gave the seven promises 46 of 100 on average, and none came true. The register now asks the same of 106 questions about the future.

The weak points:

1. **Everything judged by a language model has seen the end of history.** Needs, months, moats, gates and the stop rule cannot be tested on the past: whoever judged them
   knows how it went. Only the future is free of that. **The clock started on 22 December 2026**: 106 questions are locked ([register](../../Tools/frontier/predict/register/README.md)). Five can be read in 2027, three of four not before 2031. Since 27 December a second set
   is locked that is settled sooner: 522 forecasts of 29 states, 44 firms and their heads, 338 of them with a reading model's word beside the count ([today](../../Tools/laws/today/README.md)); many are due at the end of 2027. Since 28 December
   a third set: 148 lines and 59 questions for 30 June 2027 ([now](../../Tools/laws/now/RESULT.md)); it is counted from July 2027 on and says first whether any of this is worth its room.
2. **The engine cannot see a turn.** Every voice looks at the last years and draws them on. Of 38 falling things, 20 stood higher ten years later; we cannot say which.
3. **It cannot see a newcomer.** It forecasts only what already exists. The crown of 2036 may be something that has no name today.
4. **What travels along a need?** The stop rule knows quantities only: what is missing, how long the stock lasts, who steps in. In 22 real disruptions a small engine of the same kind told harm from no harm 19 times, but only 12 times once every guess made by
   somebody who knew the ending was taken out. It missed 1973 and 1979 altogether (price, fear and dear loans did the harm, not the missing oil) and said far too much for planes in 2020 and magnets in 2025 (thrift, old orders, larger stocks). The Tree's own rule was never put to that test.
   **Since then it was** (experiment 3): level with the money rule, no better. So "What if it stops?" shows who and when, and tells how much in words (built on 28 December 2026, [order](orders/C-stop-in-words.md)).
5. **Futures do not know of one another.** Each firm, trade and land is thrown on its own. They do not add up, and a fall of one does not pull the others.
6. **The person's law is a pattern over 42 kinds of work**, never tried on others or over time. The ways that lead up are judged, not counted.
7. **Tribes, tempers and give and take are told, not modelled.** They were central to the first idea (genetic and mimetic tribes, personality, tit for tat → hierarchies) and are
   the least worked out.
8. **The odds are American everywhere**, for want of data on other countries' firms.
9. **The seven levers of power count alike by our choice.**

## 4. The experiments

| | state on 22 December 2026 | what is next |
| --- | --- | --- |
| 1 The register | **locked and public** | "What we said" stands in the app since 28 December ([order](orders/C-what-we-said.md)); second edition in March 2027 |
| 2 How long a pace lasts | **done: no law** | done as 2b |
| 2b Lasting part and luck | **done, one year ahead: yes**, but one number does as well as our forty-four | the same for five and ten years, with one number, on lines nobody has looked at |
| 15 The arrows between the tiers | **done: yes by its own measure, gone when output is known** | nothing, before somebody has a better question |
| 16 Who climbs when everybody has a machine that thinks | **simulated**, [LADDER.md](../../Tools/frontier/predict/ladder/LADDER.md) | feed it with counted numbers as they come |
| 17 The year 2027 | **written down on 22 December 2026**, by the pace, by one number, by professionals, by judgement | `year/` read again in January and in December 2028 |
| 18 The next six months | **written down on 28 December 2026**: 148 trend lines, 59 questions, 59 forecasters with their records ([now](../../Tools/laws/now/RESULT.md)) | counted in July and August 2027 (`python3 Tools/laws/now/settle.py --due`) |
| 19 Who wins, and what was there before | **done: for firms no recipe, for states a little** ([wins](../../Tools/laws/wins/RESULT.md)); the known ideas and their tests ([IDEAS](../../Tools/laws/wins/IDEAS.md)) | nothing before somebody has a better idea |
| 3 The stop rule | **done: thrift no, price no, level with the money rule** | **3b**: do orders fall more, the fuller the shelves? (orders R13, R1) |
| 5a Market and moats | **done: no** | 5b, as soon as each firm has its trade (order R3) |
| 7 Peak and floor | **done: not proven** | once more when the missing margins are there (order R11) |
| 11 Wider ranges | **done: no** | nothing |
| 12 The chain under doubt | **done: 72 of 100, 90 asked** | America in 2026 drawn by the rule of 2015 (order R12) |
| 4, 6, 8, 9, 10, 13, 14 | not begun | 6 needs nothing new and is the next to do; 8 is the largest |

What follows are the experiments as they were planned; the text of those done is left as it was.

Each has a question, a design, the guess it must beat, what would show on the screen, and what it needs. "Deep" is work of this track, "order" goes to another one.
Order of the list: what is learned, divided by what it costs.

### 1. The register: forecasts from today, locked

*The only honest test of everything judged.* Write 60 to 100 questions whose answer will be known between March 2027 and the end of 2036. From every part of the app: the engine's
lines, moats ("on 31 December 2029 nobody else makes the finest light machines"), odds of firms (OpenAI gone or bought within ten years: ≈1 in 4), the ten largest (we say 6 of ten
stay), levers of power (USA 22 to 46 of 100 in 2050, with a first check in 2030), the pushes, prices (a watt of solar panel), answers between states.

- Each with a chance or a range (5, 25, 50, 75, 95 of 100), **the best simple guess beside it**, the day it closes, the source that settles it, and which rule said it.
- One file per edition, `Tools/frontier/predict/register/2026-12.json`, its fingerprint in the commit; a small `score.py` (Brier score, log score, hits in the ranges). Never edited, only
  added to. A new edition every quarter.
- On the screen: "What next" gets a third button beside turning back and running on: *what we said*.
- Needs: a day of this track. Order to research: check each settling source exists and will go on existing.

### 2. How long does a pace last?

*Why does "half the last pace" beat most of our work?* In five of 13 groups half of the last pace is the best simple guess, in five others the whole pace. So paces fade, and each
kind at its own speed. One number per group says it: `x(T+h) = x(T) + pace · τ · (1 − e^(−h/τ))`, on the scale the group already has.

- Learn τ for each group and start year only from forecasts that had ended by then. Compare with the engine, nothing, the whole and half the pace, by the five questions of
  [COMBINE-PLAN.md](../../Tools/frontier/predict/COMBINE-PLAN.md), written down anew before the first run.
- If it wins it is the tenth law and the simplest one: *every lead has a half-life.* People: decades. Things at home, energy, technologies: perhaps ten years.
- If it loses: the best simple guess is luck of the period, and we say that.
- Needs nothing new: `predict/data/series.json`. Half a day.

### 3. The stop rule against 22 real disruptions

*What travels along a need: things, prices, fear?* The data are here: `predict/data/shocks.json` holds 22 disruptions from 1973 to 2026, each with five inputs (what was lost, for how long, stock, others who step in, need) and what was measured afterwards
([README-shocks.md](../../Tools/frontier/predict/data/README-shocks.md)). They were used for a small chain engine ([METHOD.md](../../Tools/frontier/predict/METHOD.md), section 8 and table I: middle miss 4.6 points; 9.9 without the guesses; "nothing happens" 6.8). The rule the Tree shows has not been tried on them.

- Four rivals: (a) the money rule: the loss is the missing thing's share of cost; (b) our rule as it is; (c) our rule with one more number, how much of a missing need thrift makes up for after one, three, six and twelve months; (d) our rule with a second channel: a small gap in something
  everybody needs raises its price for all, and all have less left for the rest. Learn the numbers of (c) and (d) without the event they are judged on.
- Scores as before: size of the miss, harm or no harm, order. Run it twice: with the inputs as given, and with plain values for the 34 of 110 that were guessed.
- Beware: these are famous events. Cuts nobody noticed are missing, so they make cuts look worse than they are.
- On the screen: the stop runs as today, but as a field: the solid leaves fall for sure, the loose ones only if nobody finds a way round; and a second wave, slower and wider, for the price.
- Needs nothing for the first run (half a day). After it a research order: published values from *before* each cut for the 34 guesses, and a dozen cuts nobody talks about, chosen by a rule ([4-research.md](4-research.md), R1). Then a small order to coding (`ChainShock.cs`; `Tools/frontier/check_stop.py` keeps the app and the tools alike).

### 4. The Tree of 2036: futures that know of one another

*Today every leaf is thrown alone.* Throw the whole network instead: a year at a time, a thousand Trees. What one buyer spends more, its suppliers earn; shares add up; a push moves all it
touches; a moat slows the loss of gold; now and then something stops (experiment 3) or somebody new comes (experiment 6).

- Start simple: growth of each thing = the whole's pace + its own fading pace (experiment 2) + the pushes it shares + a draw that is common to its trade.
- Test: start from the Trees of 1980, 2000 and 2015 (`chain-past.json`) and ask whether the next Tree lies among the thousand: who is on top, how long the longest chain is, how much of the gold the first
  eight hold. Only three tests, so say little; but many nodes in each. To beat: each thing thrown alone.
- On the screen this is the largest gain of all: under "What may come?" the whole Tree becomes a cloud in which one sees which crowns rise *together*.

### 5. Does the market see the same moats?

*The first outside check of our own moats.* (The moats of a rating house have had theirs: half as many of those firms vanish, and what they keep sits about two cents of a dollar higher after ten years. Little, but there.)
(a) For the listed firms with a judged moat: does the price per dollar of profit rise with the years of the moat, growth held equal? (b) Over all listed firms: how many years does an unusual margin take to halve in each trade, and does that order agree with the
judged moats of trades?

- To beat: no relation. A clear relation makes "≈ 11 years" more than an opinion; none means that we must call it one.
- Data are here for (a): `companies.json`, `moats.json`. For (b) the yearly accounts are here too, 15,870 firms from 2007 to 2025 ([README-firms.md](../../Tools/frontier/predict/laws/data/README-firms.md)); only the trade of each firm is missing (order R3, small).

### 6. Who is not here yet

*An arm without a name.* Count newcomers: trades that went from almost nothing to one hundredth of the economy, things that reached a tenth of all homes, firms among the ten largest that did not exist twenty years before.
Is their number per decade steady? Then their share ten and twenty years ahead can be forecast, though not who they are.

- Test at every start since 1950 against "as many as so far". Tell how much of 2036 belongs to things with no name.
- On the screen: in "What next" an arm of loose grain without a label; on the Tree one bud above the crown. This may be the most honest thing we could draw.

### 7. When the peak turns into the floor

*How long may machines that think keep gold?* For every thing in the seven Trees: what did it keep of each dollar, did others come to stand on it, and what did it keep 25 years later? Our sentence says that what others build on
keeps less. Count it over all things that have measured margins in two moments (some forty), those built on against those not built on, each against its own start.

- To beat: "unusual margins fade alike for all". If the sentence holds, it gives a range of years for today's crown, with railways, steel, power, oil, cars, computers as the cases.

### 8. From tempers to hierarchies

*The first idea of this project, finally made to run.* A small world of a few thousand people. Each has a temper (how far ahead, how much at stake, how much on guard; about 40 of 100 inherited), kin, and beliefs that spread
by copying. They meet, give and take by memory, trust those who are like them, stand in flows, found firms, dig moats, are left or followed. Five rules, no more.

- Question: can one set of rules bring forth, at once, facts that we have already counted? Fit to the first five, then look at the others:
  strangers cooperate in 38 to 49 of 100 meetings, 53 when they will likely meet again, 17 when not · the richest hundredth owns 42 of 100 · of small firms 55 of 100 are gone after ten years, of giants 7 · of the ten largest
  about five are left after ten years · of the poorest fifth 55 of 100 are still there ten years later, of the richest 61 (American taxpayers, 1996 to 2005; our own model of the decade says 58 and 66) · after a blow the next answer is a blow 69 times in 100, after a kindness 50 ·
  the lead of the largest shrinks by 2.2% a year.
- Then the questions nobody can ask of data: how much of a rise is temper, how much is place, how much is luck? What do tribes add?
- On the screen it could be a tenth play beside the nine laws: equals at the start, a tree of power at the end, grown before one's eyes. It would also tie the clock's blue tier to the Tree.
- The largest piece of work here, and the one closest to the owner's words. Two to four sessions.

### 9. Quarrel or answer

*Is there tit for tat between states, or only bursts of quarrel?* Let each move raise the chance of one's own next move (habit) and of the other's (answer), both fading. Fit until 2015, test on 2016 to 2026. If the "answer" part adds
nothing on unseen years, the law "Give back what you get" must be told as "Quarrels come in bursts".
We have 1,419 dated moves, of which 681 answers could be scored; that may be too few. Open event tables would help (order: which exist, what do their licences allow).

### 10. Do firms die like species?

*The same law in two tiers.* Half the answer is in our own data already: of 26,561 listed firms the risk to end was the same at every age, half of them gone after ten and a half years (Daepp and others, 2015, in `laws.json`). Van Valen said the very same of
lines of living things in 1973 (from memory: check). So old age protects neither. What is left: does *size* protect both? Of small firms 55 of 100 are gone after ten years, of giants 7. Is it so for lines with many species or a wide range? A yes would let the
nine laws be shown once in green and once in blue, which is what the three tiers are for. Firms are here (see 5), species are an order.

### Smaller ones

11. **Ranges that hold in bad decades**: widen them until even the worst past decade holds 70 of 100; what does it cost in good ones? (Half a day.)
12. **The length of the chain under doubt**: throw all judged needs by as much as two judges differ, a thousand times; say how often 2026 is longer than 2015, 1955 shorter than 1929. (An hour.)
13. **The person's law on a hundred more kinds of work**, and over twenty years; then the ways up from counted job changes instead of judged ones. (Order first.)
14. **Weights for the seven levers** from what they foretold: who got their way in disputes. (Order first; may well show that no weights can be told.)

## 5. Rules of testing

They cost three rounds to learn. The next tests keep them.

- **The plan first.** Question, data, scores, the rival to beat and the rule for "better" are written and fingerprinted before the first score is seen. What is thought of later is called "for information".
- **No peeking.** A forecast from 1990 may use only files that end in 1990, and the weights too are learned only from forecasts that had ended by then. A check rebuilds everything from cut files.
- **The rival is the best simple guess**, not "nothing changes".
- **Few separate stretches of time.** Since 1950 there are four or five decades, however many thousand forecasts. Ranges come from whole stretches, never from single forecasts.
- **What a language model judged is not evidence about the past.** It is evidence from the day it is locked.
- **Say the misses first.** The app shows hits and misses alike; so does every report.
- A result that hangs on one series, one war or one country is not a result. Leave it out once and see.
- "Not proven" is not "wrong". Say which one it is.

How to run what is there: [Tools/frontier/predict/README.md](../../Tools/frontier/predict/README.md) (`run_all.py`, about nine minutes). Rounds one to three are closed: their plans and reports are never edited. New rounds get folders
of their own beside `laws/` and `combine/`.

## 6. The design as a whole

### What stands and should stay

- **One hue for each tier**: matter red, life green, mind blue, never mixed. Gold only for unusual wealth, white only for being seen, steel for states. **Height is hierarchy.** Solid has happened, loose may come.
- **The form follows the law.** Position, size and colour are computed; nobody places a thing by hand to look good.
- **Objects first.** Point clouds with outlines and real occlusion; no wireframes, cones, boxes, nets. At most a dozen streams at first glance; the rest when something is picked.
- **Never a frozen moment**, and strong light only at the few places that matter.
- **Few words.** Point, do not explain. One number per label. Plain words.
- **The zoom has meaning** and nothing switches off on the way down.
- "Compressible to a timeline and also explodable to an instantaneous cross-section."

The full notes: [design/why.md](design/why.md) (the law of the Tree and the five questions every form must answer), [design/moats-laws-futures.md](design/moats-laws-futures.md), [design/one-person.md](design/one-person.md),
[design/what-next.md](design/what-next.md), [design/space.md](design/space.md). What was asked for, in the words it was asked: [direction.md](direction.md).

### What strangers read, and what they do not (22 December 2026)

Three helpers who knew nothing of the project saw six films without captions, first as a carpenter, a retired history teacher and a student of design. The sheets are made by `Tools/look/strangers.py`. What it taught, beyond the single faults (orders S14 to S17):

1. **A form carries when it is a thing people know, doing what that thing does.** Read at once by all three: a cup of scales with a treasure in it and two thin climbers that do not get over the rim; a tree with roots; slabs with a small walker; a cable that frays. Not read: petals at the wrist, blades as sizes, rings in the air, a spray from the head.
   So one meaning gets one form everywhere. The moat is a set of flat rings, one for each year, on the Tree and on an arm.
2. **What is not drawn is read as not there.** 5 of 100 dollars of 2015 were drawn, 54 of 1900, and all three saw an economy that shrank. Whoever leaves something out draws the rest as dark.
3. **The brightest thing is taken for the most important.** Gold on the unlikely roads told the opposite of the numbers.
4. **A number that changes needs a cause that is seen.** All three asked what the nurse had *done*.
5. **One thing at a time.** Six helpers on six errands were followed by nobody. One errand, its goal lit, the rest at a third.
6. **A switch of the picture is a new film.** Something known must go along: the flight from the Tree to a person was good, the cut from the Tree to the roads was not.
7. **The question behind the forecast is always "What did it not see coming?"** The answer now stands in the year itself (`events` in `Tools/frontier/predict/year/words.json`).

**The second round**, the same evening, three other strangers, the films made from the mended build (order [S19](orders/S19-what-the-second-strangers-lost.md)). Of the forms they named they were sure of 54 in 100, after 49 in the first round (the helpers 44 after 28). That is little, and with three people each time it proves nothing.
What did change is *what* gets lost: in the first round the forms themselves, now mostly a missing name or an unannounced jump. Four more lessons:

8. **What is new in the picture is named when it comes.** Six splinters round a head can be birds, ideas or broken glass. One word settles it.
9. **When the subject changes, say so before the picture changes.** From 2015 to today the Tree goes from America to the world. All three believed that farms and builders had come back.
10. **Two measures in one picture: one of them sleeps.** Along the red line runs time, along the blades runs size. Whoever is shown sizes must not read dates.
11. **For a share, take the sign everybody knows.** A wheel of a hundred blades with a golden handle was a broom to all three. A round cake with one slice pulled out needs no word.

**A third round**, on the state after S19: 55 of 100 forms named with certainty, after 49 and 54. So the last mending hardly moved the whole; only "Who keeps the money" gained clearly (50 to 59). Three viewers each time, and they are language models playing people: this finds faults, it proves nothing. What all three tripped over was no longer the forms but the telling:

12. **One film, one question.** The helpers' film changed its subject twice and the thread was gone. It is two films now, and the sizes of space no longer end in the history of life.
13. **Never change the measure in the middle.** From America in 2015 to the whole world today the Tree grows thick again, and "the eye believes the tree, whatever the words say". The film of the years stays in America. The app itself still changes land at "Today".
14. **Nothing that is there for one moment.** The chart of all work and the Tree full of small cups were each seen once, briefly, and only cost the thread. Both are cut out of the films.
15. **The first picture is the fullest one.** "Everything" shows more than thirty names; our own rule says fourteen. Order S20 was built with S23: fourteen names.

Test every new picture like this before the owner sees it. It takes two minutes; captions off, three strangers, "say so if a form tells you nothing".

### One world instead of three: tried, and the answer is no

**What the sketch showed** (22 December 2026, [design/avenue.md](design/avenue.md), with pictures): the avenue does not win, so the three modes stay. From today one sees 3 of 100 leaves of 1929, for the Trees hide each other; turned to the side they become posts; and "each taller than the last" is not true.
Two viewers who were not told what we hoped for both put the app first. What the sketch does better belongs *into* "Why", and is ordered:

- **Time stands beside the Tree** (built on 28 December, "All years"). Step back, and the older Trees stand in a straight row, true years apart ([order](orders/C-step-back.md)). Near is a moment, far is time: one movement instead of a switch.
- **Place lies beneath the Tree, when asked** (built on 28 December). Pick a firm, and one root goes down to its land ([order](orders/C-root-to-the-land.md)).
- **The future stays in "What next"** until the thousand Trees (experiment 4) can say how sure they are.

Still open: the round about the viewer, in a headset and open at the back; whether the *movement* between the forms is worth more than still pictures showed (nobody has judged it: look at the sketch for two minutes); and fewer names on the Tree at first sight, for both viewers gave the app 4 of 10 for calm.

The idea as it stood before the sketch:

The present is seen in three ways that one switches between: Where (a map), Why (the Tree), What next (a river that opens into a delta). Each is good alone. But a switch is a cut, and a cut costs the viewer the thread. All three have parts of one world:

- the **branch** of the clock is time, from west to east;
- the **Tree** is the cut through the branch at one moment. It has the same three layers as the clock: red roots, green, blue crown;
- the **land** is the ground a tree would stand on;
- the **field of chances** is what lies beyond now.

**Sketch to try first: an avenue.** The branch runs toward the viewer through seven Trees, 1900 to today, each taller than the last. Turning the year is walking along it. Beyond today's Tree the avenue goes on as loose leaves, a thousand Trees thrown over one another
(experiment 4). Roots go down into the map: pick TSMC, and its limb lights up down to the ground, where Taiwan glows. Then where, why and what next are three heights of one picture and need no switch.
Judge it by the five questions in `design/why.md`, against the three modes as they are. If it does not win clearly, keep the modes.

### Other questions, with a first opinion

1. **Desire and fear.** The first idea gave every actor two rivers. The present shows them only under Money on the map. First opinion: they belong to *why something is bought*, so they are the two sides of the sap in every stem: what is bought
   to get something, what is bought to be safe. Try it on one firm and one person before the whole Tree.
2. **One sky.** The golden ring (who owns and steers) hangs over the Tree. The white of being seen is mist on the Tree, stars on the map, vapour over a person, lines at the end of the clock. First opinion: one white cloud, the same in all pictures, beside the one ring.
3. **From the world to one person without a cut.** Today one flies six seconds from a crown to a person. The person should be *in* the leaf: a leaf opens into the people at work in it.
4. **The older economy scene** (26 views). Much of it lives on in better form. What has no heir: how a household moves up or down, other states' foundations, who holds power in Washington, the stories of revolutions and of AI. Decide view by view: move, keep, or retire.
5. **The first minute.** What does a stranger do after the opening film? Nobody has watched one yet. Five people, five questions, no help: this beats every review by a machine (see [README.md](README.md), "Five strangers").
6. **The headset.** All of this was drawn for a screen. The Tree at arm's length, to walk around, may be the best form of all; it has never been tried.

## 7. Decisions that are the owner's

- Which experiments, in which order. The list above is a proposal.
- *Decided on 22 December 2026:* the register is public ([direction.md](direction.md), message 5). The yes was given for the edition 2026-12; say so again when the next one is locked.
- What becomes of the older economy scene.
- Whether real people beyond Elon Musk, Donald Trump and Oprah Winfrey may be told as lives. Today others appear only with public figures' public data: the richest, the most followed, heads and owners of firms.
- When narration may be recorded again (not approved at present), and when films are made again (not now: the word of 27 December 2026).
- **Chemistry in the book of laws.** A safeguard stopped the helper that wrote the era of chemistry on 27 December 2026. Fifteen laws had been written before the notice came; they lie on the owner's computer, are in no commit and in no picture. Whether they go in, are written anew in another session, or stay out is the owner's to say. Until then nobody works on them.
- **The terms of the Correlates of War data.** Two clocks (new wars, the strength of the great powers) and nothing else wait for them. The page says that by downloading one agrees: no commercial use, name every data set, hand it to no third party without written leave. Copies lie on the owner's computer only, unread by any result; nothing of them is in the repository. With a yes the two clocks are run and shown; with a no the copies are deleted.
- **Six portraits that are cut at the head** (Hatshepsut, Confucius, the Buddha, Augustus, Newton, Einstein). A better cut needs their pictures again, 960 pixels wide, free, from Wikimedia Commons; the copies are not on the computer any more. Nothing is downloaded without a yes.
- **Two series whose pages name no licence**, the yearly counts of wolves on Isle Royale and the weekly cases of measles. They are shown as bare counts with their source named. With a no they leave the old clocks.
- **Seven places where the recorded voice and the picture part** since the drawing changed; they are listed in [3-video.md](3-video.md) (V2). New words need the voice; until then they stay as they are.

## 8. Where to start

**Done in the first session (22 December 2026):** the theory in one page; the register locked; experiments 2, 3, 5a, 7, 11 and 12, each with a plan that was fingerprinted and pushed before the first score, and each attacked afterwards by readers who had not seen our reasons (they found a sign read the wrong way round, three firms
with the accounts of others, and a wrong conclusion about the chain; all mended, all named in the reports); twelve orders; the sketch of one world, judged and turned down.

**Done in the second session (22 December 2026):** why things change ([THEORY-3.md](../theory/THEORY-3.md), 122 findings each opened twice, 50 objections worked in); 200 lines of public data fetched and checked; the forecast one year ahead on 46 years, locked first, then built anew by one reader and attacked by another; 2027; a small world of who climbs; the language of facets for all forms ([forms.md](forms.md)) with ten orders built by helpers; silent films.

**Done in the third session (27 December 2026):** 255 equations from before the Big Bang to this year, each with a function that runs, and all but four with a number that somebody measured ([book of laws](../../Tools/laws/README.md)); the clock set back 39 times and tried on 3,893 lines ([clock](../../Tools/laws/clock/RESULT.md)); a reading model tried on 1,281 hidden cases ([reads](../../Tools/laws/reads/RESULT.md)); 522 forecasts of leaders, firms, chiefs and the richest, locked ([today](../../Tools/laws/today/README.md)); what became of others who went each of sixteen ways ([ways](../../Tools/laws/ways/README.md)) and an engine for one person's next sixty months ([personal](../../Tools/personal/README.md)); people as heads only, the Tree more abstract, blades of space a thousand times apart; the open lists of the second session worked off, and every finished part read by somebody who had not built it; orders S20 to S29 and R20 to R27.

**Done in the fourth session (28 December 2026):** the clock drawn anew after the owner's word: one white line drawing of E8 with equations only, blades that run along and bend back, our own matter on the inner curve, icons that point to it, the map from gold to grey, heads blue everywhere (order [S32](orders/S32-one-white-root-and-blades-that-turn-back.md)); the next six months: trend lines read twice, 59 forecasters with their records, 148 lines and 59 questions locked ([now](../../Tools/laws/now/RESULT.md)); why firms, states and persons win: what is known and how well it was tested, and a test of our own ([wins](../../Tools/laws/wins/IDEAS.md)); 162 laws with a number one can turn (order [S33](orders/S33-laws-one-can-turn-find-and-meet.md)); the four orders of 22 December that nobody had built, the phone, and the older economy scene in solid stone (orders [S30](orders/S30-economy-solid.md), [S31](orders/S31-ordered-and-never-built.md)); 57 faults found by a walk through the whole app (order [S35](orders/S35-what-the-walk-found.md)).

**Done in the fifth session (30 December 2026):** one graph of what rests on what, from the smallest laws to a person, an organisation, a swarm and a state ([THEORY-5.md](../theory/THEORY-5.md), [Tools/graph](../../Tools/graph/README.md)), into which the clock turns and back; what swarms buy, where each stream gets narrow, and which narrow places last; a count of where small sellers are really paid, which did not bear out what we had judged (part 6 there); 11 lines of the trade of swarms and 10 questions locked for 2027, and 15 guesses on what a large platform will give away by the end of 2028 ([plan](../../Tools/laws/swarms/PLAN.md)); orders S40 to S45.

**Next session, in this order:**

1. Read this page, then [THEORY-5.md](../theory/THEORY-5.md), [THEORY-4.md](../theory/THEORY-4.md), then [THEORY-3.md](../theory/THEORY-3.md), parts 3 and 6.
2. **Numbers from elsewhere** (the best lead now). Q1 and Q4 say the same from two sides. Next: for each line, find beforehand the nearest lines that are not of its own kind, and see whether the gain grows with their number. The plan first, on lines that were in none of the tests.
3. **Breaks.** A pace holds in calm years and fails in 2009, 2020, 2021. The next question is not when a break comes, but what then falls and how far: rule R2 on the breaks since 1970, with the plan written first.
4. **Experiment 6**, who is not here yet. It needs nothing new, and "one bud without a name" may be the most honest thing we could draw.
5. **The hint about causes**: they helped for unemployment, output and jobs in building, and were picked out afterwards. A new plan, other countries' data, the same signs.
6. Look at what research has brought in [orders/](orders/): R3 opens 5b, R12 the chain, R11 the peak, R13 the shelves.
7. **Experiment 4**, the thousand Trees: a pace is now four fifths of the usual one.
8. **From July 2027** `python3 Tools/laws/now/settle.py --due` says what to look up for the half-year. `Tools/laws/swarms/PLAN.md` says the same for the trade of swarms. In January 2028 `python3 Tools/laws/today/settle.py --due 2027` counts the first of the 522. Every quarter a new edition of the register (the next in March 2027), and `python3 Tools/frontier/predict/register/score.py 2026-12 due`.
