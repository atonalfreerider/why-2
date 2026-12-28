# One person's next sixty months

What the laws and the public counts of this project say for one person: which ways are open, what each brings in thousands of lived-through lives, what decides, what a narrow place is worth.

```
node Tools/personal/page.mjs Tools/personal/sample.json /tmp/alex.html     one file in, one page out; works offline
node Tools/personal/try.mjs [FILE.json]                                    the plans as numbers
node Tools/personal/register.mjs FILE.json                                 one's own forecasts: what is due, how good they were
node Tools/personal/ahead.mjs FILE.json ~/.why-personal/ahead.json          the same for the app's scene "Your life"
node Tools/personal/test.mjs                                               24 tests
```

**A file about a real person belongs into `LocalPersonal/`**, which git ignores, and is never sent to a model or a server. `sample.json` is about Alex Mercer, who does not exist.

| Part | What it does |
| --- | --- |
| `paths.mjs` | the engine: one life month by month (slumps, illness, asking, offers, orders, launches, products, moving out and having to go back), `walk` for many lives, `decides` for which number matters most, `robust` for which plan holds when all unsure numbers are drawn anew, `learnt` for how one's own count moves the usual share |
| `sample.json` | the form of a file: `start` (a January, as "2027-01"), `person`, `world`, `ways`, `plans`, `page`. Each number says whether it is counted, told or judged, and its range |
| `half.mjs` | one part of the page, the next six months: which lines run (from `Tools/laws/now/`), what forecasters with a good record say, whether the plans hold in other worlds, tested ideas (from `Tools/laws/wins/`), the plan by month, the signs that would change it. The person's file (`page.half`) only names lines, ideas and questions and says what follows from them |
| `page.mjs` | the page: plans, floor and ceiling, what decides, narrow places, what they are worth, circles, next steps, register, own tally, laws, weak points. Each part shows only if the file has it |
| `analyze.py` | older, for the picture "How you came here": reads a folder of one's own texts into `~/.why-personal/profile.json`. It writes only what is told there, keeps a file that lay there beside the new one, and sends nothing to anyone unless it is started with `--ask-jev` |
| `ahead.mjs` | what the app draws: each way with a hundred single lives at eleven dates, and the ring of narrow places (`page.ring`). `Assets/Resources/Data/personal/sample-ahead.json` is made with it from `sample.json` |

**In the app** the scene "Your life" opens `~/.why-personal/profile.json` and the `ahead.json` beside it by itself. Under "Earlier drawing", tab "Narrate", another file can be opened while the scene runs, or a story typed in: all four pictures then show that life. An `ahead.json` in the same folder comes with a file that is called `profile.json`; without one the ways ahead say that nothing is worked out yet.

The counted numbers come from [what became of those who tried](../laws/ways/README.md). Two were set so that lives come out as others' did: how far products lie apart (17 of 100 above 1,000 dollars a month, 5 above 10,000) and how many new people one meets in an hour (at most 20 of 100 who help firms full time take in 100,000 dollars a year). `test.mjs` holds the engine to both.

**What it cannot do.** It knows nothing of joy, family or meaning; it leaves out shares, houses and coins; nobody has counted how many of those who know one say yes. It is no advice on investments, law or health.
