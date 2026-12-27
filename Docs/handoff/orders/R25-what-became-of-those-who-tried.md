# R25: what became of those who tried

*27 December 2026. For `researcher`. Rules: [4-research.md](../4-research.md), section 1. The app asks everybody "Where do you stand?"; it cannot yet say what became of people who set out from there. The clock experiments taught that for people, firms and states the usual share is the hardest guess to beat ([scores](../../../Tools/laws/clock/SCORES.md)). So the usual shares are what is needed: for each way that one person can take, how many tried, how many got how far, how soon.*

**The usual share first, stories never.** A way without a counted share is a finding: write "nobody has counted". Surveys of those who are still there leave out those who gave up: say so each time. Newest numbers first, but at least one long series each, so that luck of one year shows. United States first, then Europe where it is easily had.

## A. Ways: `Tools/laws/ways/ways.json`

| Group | Ways |
| --- | --- |
| 1 | hired specialist (software and the machines of today; health; trades) · specialist for hire (freelance, by the day) · adviser and trainer to firms (small office of one to five) · public research money and prizes (grants for small firms, science, arts) |
| 2 | new firm with own money · new firm with venture money · software product by one to three people, sold by the month · buying a small firm that exists (search funds, loans of the state) |
| 3 | teaching online to a narrow circle (courses, memberships, workshops) · an audience of one's own (video, letters, pictures) · making films, music, books, games · tools given away, paid by few (open source, app stores) |
| 4 | owning shares broadly against choosing single ones · owning homes and land · patents and licences · public office and civic posts |

One row for each way:

| Field | |
| --- | --- |
| `id`, `name`, `what` | what exactly is tried, in one sentence |
| `tries` | how many begin in a year, where, which year |
| `reach` | list: a mark ("first paying customer", "a living", "100,000 dollars a year", "a million a year", "sold", "money back"), after how many years, share of those who began, how counted |
| `spread` | money for the person in a year: the lowest tenth, the middle, the best tenth, the best hundredth; who was counted; year; dollars |
| `first_money` | months until the first money, the middle and the slowest tenth, if counted |
| `needs` | usual starting money; usual time |
| `raises` | what raises the chance or the pay: how much, how it was found (trial with chance, a break in the rules, mere going together), source. At most five, the strongest evidence first |
| `takes` | what the middleman takes (share of the shop, the platform, the label, the agent) |
| `drift` | what changed from 2022 to 2026, above all through thinking machines, with numbers |
| `alike` | how well does a first result foretell the next (second firm, second film, second year) |
| `weak`, `sources` | what is thin; every source with the day it was read |

## B. Narrow places: `Tools/laws/ways/narrow.json`

What will be scarce from 2027 to 2031 and is needed by many: power and places on the grid, transformers, advanced chips and memory, skilled hands (electricians, nurses, welders), permits, checked data, people who can judge what machines made, trust in what is real, attention, homes near work, minerals, launch places, and what you find besides. For each: how scarce now and how it was (a number with its unit: months of waiting, price against cost, open posts for each seeker), who holds it, what is said about when it eases (offices and trade bodies, not sellers), what share of the value goes to the holder, and whether a person without great wealth can stand there: by skill, by a small holding, by a licence, or not at all. At least twelve, at most twenty.

## C. Who gains weight: `Tools/laws/ways/weight.json`

What is known, counted or tried with chance, about how a person gains influence and good chances: early in a field or late; many attempts or few; one circle or between circles; help first; partners of high standing; steady work or bursts; being seen; moving to where the field is. For each: the finding in one sentence, how much, how found, how sure, where it failed when it was tried again. At most fifteen. No portraits of persons.

## Good enough

Every number has a source that was opened, with the day; three from different rows can be found again in five minutes; files parse; `python3 Tools/laws/ways/check.py` (yours) tells of gaps, shares that do not fall with the years, spreads in the wrong order. A second reader opens every source of every third number.

## Answer

*(filled in when the work is done)*
