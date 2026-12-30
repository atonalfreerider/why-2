# The book of laws

*Track 1, updated 30 December 2026. 270 equations across all 18 eras (including Chemistry that keeps a memory), from what was fixed before time began to the machines of this year, each with a function that runs, and all but four with one number it says and the number that somebody measured.*

```bash
python3 Tools/laws/check.py                 # works every check out anew (about six seconds)
python3 Tools/laws/check.py planets --all   # one era, law by law
python3 Tools/laws/check.py --table         # the table below, counted anew
```

| Era | Laws | Tested and held (law, rule) | Weaker | Middle miss in 100 |
| --- | ---: | ---: | --- | ---: |
| Before time: the space of equations | 18 | 13 | 2 + 1 untried + 2 fell | 0 |
| The first minutes: why atoms hold | 14 | 13 | 0 + 1 fell | 2 |
| Space grows | 9 | 6 | 2 + 1 untried | 3 |
| Galaxies gather | 10 | 7 | 3 | 56 |
| Stars live and die | 13 | 11 | 2 | 18 |
| A sun, planets, an Earth | 20 | 13 | 6 + 1 fell | 7 |
| Chemistry that keeps a memory | 15 | 8 | 6 + 1 untried | 9 |
| Cells | 13 | 9 | 4 | 8 |
| Genes, sex and selection | 17 | 9 | 7 + 1 untried | 19 |
| Many cells, one body | 10 | 5 | 5 | 14 |
| Eater and eaten | 13 | 9 | 4 | 22 |
| Nerves, eyes, brains | 16 | 10 | 6 | 21 |
| Kin, queens and drones | 12 | 7 | 4 + 1 fell | 14 |
| Tribes and tempers | 16 | 4 | 10 + 1 untried + 1 fell | 32 |
| Farms, cities, states | 19 | 6 | 12 + 1 fell | 15 |
| Trade and markets | 23 | 13 | 9 + 1 fell | 15 |
| People, firms and states today | 19 | 10 | 8 + 1 fell | 15 |
| Machines that think | 13 | 5 | 7 + 1 fell | 76 |

**The middle miss** is taken over the numbers a law was *not* fitted to: half the checks of that era missed by less. A miss is how much larger the larger of the two numbers is, so half as much and twice as much miss by the same. Over all of matter it is **3 in 100**, over all of life **18**, over all of mind **27**; within a tenth of the truth came 65, 39 and 31 of 100. The checks were picked by the people who wrote the entries, one for each law, so this
is a picture of the book and no measurement of nature.

**What a grade means:** *law* tested to the last digit and never seen to fail where it applies (28) · *rule* holds on the whole, with a known miss, also on cases it was not made from (130) · *model* explains what was seen, its forecasts are mixed or untried (97) · *conjecture* nobody could test it (5) · *fell* tested and failed, kept because the failure teaches something (10).

**Fell:** Why anything is left at all; A proton as a tiny black hole; The lithium that is not there; Kelvin's age of the Earth; A brain for about 150 friends; Alpha, beta, gamma, delta; The day numbers were to be endless; Worth of a network; How often coups are tried; More computing for the same power.

**Fifteen forms.** Nearly every equation here is one of fifteen kinds, listed in [plan.py](plan.py) (`FORMS`): something is kept, pulled back, grows, meets a wall, spreads, is chased, chosen, played, linked, told apart, or left to luck. The kinds are there from the beginning; what changes is what they rule.

**What lies where**

| | |
| --- | --- |
| [plan.py](plan.py) | the fifteen forms, the eighteen eras, the ids |
| `eras/<era>.json`, `eras/<era>.py` | the words and sources; the functions |
| [check.py](check.py), [results.json](results.json) | works everything out anew; what came out last |
| [CHECKS.md](CHECKS.md) | what a second reader changed in each era, and what nobody could verify |
| [clock/](clock/RESULT.md) | the clock set back 39 times, and 3,893 lines of thirteen kinds: which law would have foretold what came, and why ([scores](clock/SCORES.md), [plan](clock/PLAN.md); as a page with every clock to pull and the forecasts from today: [clocks/index.html](../../Docs/theory/clocks/index.html), its data by `clock/page.py`). Made afterwards: [knobs.py](clock/knobs.py), what one more number in a curve costs, on 5,801 lines |
| [reads/](reads/RESULT.md) | does a model that reads know more than the numbers? No, in none of four questions |
| [today/](today/README.md) | what the tested laws say from today on about states, firms and the people at their head ([plan](today/PLAN.md)) |
| [ways/](ways/README.md) | what became of others who went each of sixteen ways, what one ask brings, which places are narrow: the usual shares for [one person](../personal/README.md) |
| [now/](now/RESULT.md) | **the next six months**: 148 trend lines of technology, money and work and 59 questions with yes or no, set to 30 June 2027 and to be counted in July ([plan](now/PLAN.md), [whose forecasts came true](now/FORECASTERS.md); as a page to open in a browser: [six-months/index.html](../../Docs/theory/six-months/index.html), written by `now/site.py`; `settle.py --due` prints what to look up) |
| [wins/](wins/IDEAS.md) | why firms, states and persons win: the known ideas with their tests, and our own test on firms and states, whose recipe found nobody ([result](wins/RESULT.md), [plan](wins/PLAN.md)) |
| [export.py](export.py), [plates.py](plates.py), [shapes.py](shapes.py), [links.py](links.py) | the book as data, its formulas as pictures, and where each of them stands round E8 (`shapes.py --draw DIR` shows it), for the app |
| `@curve(…, turn=…)` in `eras/<era>.py`, [shown.py](shown.py) | which number of a law can be turned, from where to where, and what stands beside its line (162 laws, 20 with a second line), and the words that find a law; which laws stand first in which view, and where one looks for the value that fits (`SEEK`). [see.py](see.py) draws them all (`--turn --era planets`), [find.py](find.py) asks for the owner's own words |

**All 18 eras integrated:** Chemistry (`Tools/laws/eras/chemistry.json` and `.py`, 15 laws) was integrated on 30 December 2026 and connected into both the E8/clock layouts and the Graph of Causes.

The order it was written from: [R20](../../Docs/handoff/orders/R20-the-book-of-laws.md).
