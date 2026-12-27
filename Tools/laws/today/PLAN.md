# From today: what the tested laws say about states, firms and the people at their head

*Track 1, 27 December 2026. Written and pushed before the first of these forecasts was worked out. The facts of today were gathered first ([states.json](states.json), [firms.json](firms.json), [lists.json](lists.json), order [R23](../../../Docs/handoff/orders/R23-who-stands-where-today.md)); the program that turns them into forecasts was not. What is changed later stands at the end, with the hour and the reason.*

**The rule.** A law may speak about tomorrow only if it was tried on yesterday. For each question below, two to four laws are set to work at past clocks; the one with the smallest miss there speaks for today, whatever it says. Its range is as wide as its own misses were. Nothing is bent afterwards because it looks odd.

**What this is not.** No advice what to buy, and no likelihood of anybody's death: "leaves office" holds all causes together. No claim to know a person. A chance of 47 in 100 for a head of government says how often people in that seat, under those rules, were still there. It says nothing about character.

## 1. What is asked, and who may answer

| | Question | For whom | Laws that compete | Tried on |
| --- | --- | --- | --- | --- |
| A1 | How many people in 2031? | 29 states | the UN's count of those already born (no rival: it won the clock `people-now` or it will say so) | the UN's older forecasts |
| A2 | How much is made in 2031, in money of equal worth, for each head and in all? | 29 states | `stays-as-fast` (own pace of the last five years) · `own-ten` (of ten years) · `pace-of-all` (mean pace of all countries over twenty years) · `own-and-all` (mean of `own-ten` and `pace-of-all`) · `fade` (the pace of all + b × own distance to it, b learned) | Maddison table, countries of ten million and more, clock on every year from 1960 to 2017, five years ahead |
| A3 | Is the head still in office at the end of 2027, 2028, 2030? | 29 states | `calendar`, which won against `by-rules` this morning ([terms.py](../clock/terms.py)) | done: 11,279 cases, miss 93 of 100 of the rival's |
| A4 | Is the state ruled by the voters in 2030? (classes 2 and 3 of Regimes of the World) | 29 states | `share` (all alike) · `by-class` (the four classes) · `by-class-and-age` (the class, and whether it changed in the last ten years) | the same table since 1950, clocks 1970 to 2020, five years ahead |
| A5 | Does it enter a war between states (a thousand dead in a year) in 2027 to 2031? | 29 states | `share` · `by-size` (the ten strongest and the others) · `by-past` (had such a war in the last twenty years or not) | UCDP since 1946, windows of five years, 1971 to 2025 |
| B1 | How much does it sell in the next business year and in the third? | the firms with accounts, up to 44 | `fade`, `pace-of-all`, whichever won the clock `firms` at that distance | 800 firms, clocks 2012 to 2020 |
| B2 | What does it keep of each dollar in the third year? | the same | `fade`, `three-year-mean`, whichever won the clock `margins` | the same |
| B3 | Is it among the ten most valuable listed firms at the end of 2027 and of 2031? | the listed ones | `by-rank` (counted from the lists of the ten since 1996) · `walk` (values walk at random; the width of a step is learned from the same lists) | leave out one year at a time |
| B4 | Is the chief still there at the end of 2027 and of 2029? | 44 firms | `share` · `by-years` (in office) · `by-age` (under 55, to 62, over) · `by-both` | Wikidata, firms with three or more noted chiefs, clocks 2000 to 2020 |
| C1 | Is he or she among the ten richest on the list of 2027 and of 2031? | the ten of 2026 | `share` · `by-rank` (first three, next three, last four) | the lists of 1987 to 2026, leave out one year at a time |
| C2 | Does the party in the White House keep it in 2028? | one | counted only: elections since 1948, one term held or more | too few to try anything |

**Ranges.** For amounts the 10th and the 90th of 100 of the winner's own past misses, taken from cases that looked alike (size, last pace). Before it speaks about today, each range must have held between 70 and 90 of 100 truths at past clocks; if not, it is widened by one factor until it holds 80, and that is said.

**When a law is too weak.** If none of the competing laws beats the plain share or the plain pace by 3 in 100, the plain one speaks, and the page says that nobody knows more.

## 2. A model that reads, beside it

The user wants intelligence models used for such judgements. On 1,281 past cases the reader (Jev) added nothing to the plain numbers ([RESULT.md](../reads/RESULT.md)): all four questions fell. So its word has no weight in the forecasts. But the past was a poor field for it, because names had to be hidden. Tomorrow needs no hiding. For every yes-or-no question above it is asked with the names and the facts that stand in our files, its answer is locked beside the number of the law, and from the end of 2027 on we count who was nearer.

| | Question for the years to come | It stands if | My chance |
| --- | --- | --- | --- |
| Q12 | Does the reader, who knows the names, foretell better than the counted laws? | at the end of 2027 its mean squared miss over all questions then settled is at most 95 of 100 of the laws' | 35 |

## 3. How it is settled

Every forecast carries the day and the place where its truth will stand: the UN's and IMF's tables, V-Dem's class for 2030 (printed in March 2031), UCDP, yearly reports, the lists of 31 December (companiesmarketcap) and of March (Forbes). Heads of state and firms: who holds the office on the last day of the year. If a firm merges, is bought or splits, its own rule says so in the file. Settling is done by [settle.py](settle.py), which knows no forecast that is not in the locked file.

**Locked** is the file `forecasts-2026-12.json` with its fingerprint in `LOCK`, on the day it is pushed. A second reader works out ten of them anew before that. Later changes of mind make a new edition; the old one stays.

## 4. What I expect, so that I can be wrong

- Growth: `fade` or `own-and-all` will win, and the IMF, shown beside, will be more hopeful than they are for fast growers.
- Firms: the giants of today will grow more slowly than anyone says who looks at last year; the ranges will be shamefully wide for those that doubled.
- Heads: in democracies about half will be gone by the end of 2028, in the others about a sixth.
- The ten: two or three names will be new in a year, about half in five.

## Changes

*(none yet)*
