# S8: the next year, and what may come, as roads

From track 1, 22 December 2026 · for track 2 · done, mends in S11 and S13. Common rules: [S-common.md](S-common.md), [../forms.md](../forms.md). Two parts; they may be built one after the other.

**The owner's words:** "I want the pathways into the future to be literal paths that the human mind is pursuing in projecting into the future." · "I also want to see prediction results using old data, predicting old data, and then carrying these predictions into the next year, 2027."

**What is there.** The mode "What next" (`Assets/Scripts/Frontier/Next/`): what is known as a river of light, a curtain at the year one turns to, behind it 60,000 loose grains. Seven tabs (Work, States, People …). Five to twenty-five years ahead only.

## Part 1: a tab "Next year", the first of them

Data: `Assets/Resources/Data/frontier/year.json` (written by `Tools/frontier/predict/year/page.py`; do not write it by hand): `score` (what the test on the past said, ready to print), `first` (the line shown first), `lines`: fifteen, five a tier, each with `id`, `name` (short), `full`, `unit`, `tier`, `kind`, `say` (short, for the end of the road), `source`, `url`, `years` [[year, value]], `past` [[year, forecast, low, high]], `before` and `beforeYear` (the newest yearly value and its year: 2024, 2025 or 2026), `middle`, `fifty`, `eighty` (the forecast for 2027). Where `beforeYear` is before 2026 the gap is wider: nothing solid stands where nothing is known.

1. **Three terraces**, one above the other, as the three tiers stand everywhere: matter below, life in the middle, mind above. On each run five roads side by side, from the left (2012) to the right (2027), cut plates, one a year. Height of a plate: how the line stands against its value of 2012, in steps of its own usual yearly change (so that roads of oil and of people can stand side by side; the true numbers are in words and on the card). Breadth is the same for all.
2. **Solid has happened, loose may come:** the plates up to 2026 are closed and lie edge to edge. The plate of 2027 stands apart, tilted a little and drifting; thin plates above and below it, fading, reach as far as 8 of 10 should fall. A gap is left between today and it.
3. **The test on the past:** the year track below goes back to 1980. Whatever year one turns to, the roads end there, the loose plate shows what was forecast *then* for the year after, and after a breath what really came falls into its place as a solid plate: it locks in with a flash of light where it fell inside the range, it stays dark and beside it where not. Play runs through the years, one a second.
4. **Words.** At the right end of each road its `say` ("Oil: about $80, 60 to 104"). Above left: the title "The next year, 2027." and the honest line from `score` ("Tested on 46 years: 8 of 10 fell inside the range"). At most 15 names and nothing else.
5. **The mind that looks:** at the left, where the roads begin, a cut head (S3) looks along them; its beam rests on one road after the other, and that road's `say` brightens. A click on a road opens a card: all numbers, how often it was off, source.

## Part 2: the other tabs

The grains behind the curtain become roads like those of a person (S5): the many possible ways of a strand, sorted into three to five lanes at 5, 10, 15 years, breadth = share of the ways, plates that come apart and shrink with the years. The river before the curtain becomes bundles of flat strands with light that runs from facet to facet. What is asked, tested, said and written stays.

**Yours:** `Assets/Scripts/Frontier/Next/*` and their shaders; new `NextYear.cs`, `NxRoad.shader`.
**Pictures:** `mode=next`, `mode=next event=…`, the new tab with 2027, with 2008 → 2009, with 2019 → 2020, phone, a film of ten seconds that plays 2015 to 2027.
**Good enough:** a stranger says "this was known, this was guessed, and here it was wrong".

## Answer

Built on 22 December 2026 in two parts, merged the same day.

**Part 1** (`54f1037`; `NextYear.cs`, `NxRoad.shader`): the tab "Next year" comes first under "What next". Past years read well, 2027 not enough: the windows are thin as icons and nothing but the gap says that this side is guessed. Redesigned in [S11](S11-gates.md).

**Part 2** (`238c6e0`; `NextGpu.cs`, `NxPlate.shader`; `NxGrain` and `NxStream` are gone): no grains any more. The river is closed plates, what may come are loose roads, a surprise is white. A whole group after "What happened?" is still a knot, and mixed strands look like confetti: [S13](S13-calmer-roads-ahead.md).
