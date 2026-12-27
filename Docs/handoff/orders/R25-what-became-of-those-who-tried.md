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

| Way | Share that got to a living, or the nearest mark counted | After | Middle / best tenth, US dollars of 2025 a year | How sure |
| --- | --- | --- | --- | --- |
| Hired specialist | 47 in 100 finish an apprenticeship; 58 in 100 graduates hold a job that asks for a degree | 6 years; ages 22 to 27 | developers 136,000 / 215,000; nurses 98,000 / 137,000; electricians 63,000 / 109,000 | high for pay; job holders only |
| Specialist for hire | 14 in 100 professional firms without staff take in 100,000 or more; 57 in 100 (EU) still at work | any age; 3 years | 17,000 / 154,000 receipts before costs, side work in | medium; receipts of those active that year |
| Adviser to firms | 45 in 100 offices with staff still open (whole professional trade); 14 in 100 without staff take in 100,000 | 5 years; any age | 17,000 / 154,000 receipts (without staff) | medium; offices of one to five not counted |
| Public grants and prizes | funded: NIH 20 in 100 persons, NSF 16 and NIH small firm 8 in 100 applications | one year | no income counted | high for NIH and NSF; prizes nobody has counted |
| New firm, own money | 54 in 100 firms with staff alive; France, one person: 28 still selling, 7 sell over 28,000 euros | 5 years | 34,000 self-employed middle; no US tenth; France 12,300 / 47,700 euros of sales | high for survival; earnings on survivors only |
| New firm, venture money | about 25 in 100 founders get anything at the end | at exit | middle 0 in all at exit; no best tenth; chiefs' pay 154,000 (living firms only) | low; old (to about 2008) |
| Software by one to three | 17 in 100 apps take 1,000 in a month | 2 years | app revenue 900 / 31,000, not pay | low; apps with income only, large sellers in |
| Buying a small firm | 58 in 100 ended searches buy (search funds) | about 2 years | pay as head 193,000; at sale 2.3 / 10.3 million in all | low to medium; only those who bought, sold, answered |
| Teaching online | Udemy: 25 in 100 make 1,000 a year, 1 in 100 over 50,000 | any age | no middle; mean 1,800 (2025) | low; a third party's model; leavers missing |
| An audience of one's own | Twitch: 0.06 in 100 of paid accounts reach a US household's middle income; YouTube: 41 in 100 reach 1,000 subscribers | 9 months; any age | no middle of all income; Patreon mean 6,600 | low; unpaid and gone left out |
| Films, music, books, games | music: 0.11 in 100 get 100,000 from Spotify; games: 3.6 in 100 makers gross 1 million in all | a year; all time | authors with book income 2,200 middle (full time 11,000) | medium to low; authors are survivors |
| Tools given away | open source: 12 in 100 live mostly on it; apps: 17 in 100 take 1,000 in a month | 2 years (apps) | apps with income: 70 / 2,500 a month | low; surveys and earners, survivors only |
| Shares | whole market gave money back after price rises in 88 of 100 windows; 48 in 100 single shares ever gain | 10 years; whole life | market years after price rises: 11 / 30 per cent | high for US history; not persons |
| Homes and land | first buyers with a loan still owners: 66 (bought 2006) to 89 in 100 (2011) | 6 years or more | price alone after price rises: 0.7 / 7.4 per cent a year | medium; cash buyers not seen |
| Patents | private inventors with a patent (Sweden): 28 in 100 earn back the cost | 11 years | no income from patents counted | low; one old sample |
| Public office | a newcomer wins Congress in 4.5 of 100 tries, the UK Commons in 9 | one election | Congress 168,000; judges 154,000 / 222,000 | high for these two; local office not counted; pay of winners only |

- **Grid place:** median 5 years to connect; 13 in 100 of power asked for runs; eases about 2029 to 2031; a small holding or skill, narrowly.
- **Power for data centres:** PJM firm capacity 29 to 338 dollars per MW-day (2024/25 to 2029/30); after 2030; not at all, or as a supplier.
- **Gas turbines:** about 5 years to deliver; orders up 70 in 100; eases about 2029 to 2030; skill only.
- **Transformers:** up to 36 to 60 months to deliver (18 in 2019); short to 2030; skill only.
- **Electricians:** 72,700 openings a year, yet building trade open posts 3.0 per cent (4.1 in 2019); skill and licence.
- **Welders:** 40,300 openings a year; factory open posts 4.1 per cent (3.0 in 2019); skill.
- **Nurses and care:** world short 5.8 million (6.2 in 2020), 4.1 by 2030; skill and licence.
- **Leading chips:** TSMC 74 in 100 of foundry work, gross margin 66 per cent (60 a year before); tight to 2028; not at all, but by skill or listed shares.
- **Memory:** prices up 8 times in 16 months to January 2026; easing seen 2027 to 2028; not at all, but by listed shares.
- **Rare earths and gallium:** China 84 in 100 of magnet earth refining, 99 of gallium; newest controls paused to January 2027; not at all, or by skill.
- **Copper:** 13,100 dollars a tonne (about 9,300 in 2021); small surplus forecast 2026; small holding or skill.
- **Homes near work:** new US house 4.7 years of income (4.0 in 2000); builders see the gap close by 2030; small holding.
- **Permits:** environmental review 2.2 years median (3.5 in 2016); easing; skill or licence.
- **Launch:** 329 tries in 2025 (114 in 2018); growing; not at all, or by skill.
- **Putting machines to work:** 20 in 100 EU firms use AI (8 in 2023); 8 in 100 name lack of skill as what stops them; skill.
- **Judging machine work:** 46 in 100 developers distrust its output; no count of waiting or pay; skill.
- **Checked human data:** good public text used up by about 2032 at the latest (a model); skill.
- **Attention:** leisure 5.2 hours a day, as in 2015; Meta's price per ad up 14 per cent; skill.
- **Trust:** 37 in 100 trust most news (40 before); reputation and skill.

**Thin:** nobody has counted a living for most ways, months to the first customer, pay in offices of one to five, income from prizes or patents, or who gave up on the platforms; what is left after costs is mostly unknown; margins are of single listed firms, not the share that goes to a narrow place; many rows added by the second readers have been read once. Dollars of 2025 use CPI-U as printed by the [Minneapolis Fed](https://www.minneapolisfed.org/about-us/monetary-policy/inflation-calculator/consumer-price-index-1913-) (bls.gov refused the program). Files: [ways](../../../Tools/laws/ways/ways.json), [narrow](../../../Tools/laws/ways/narrow.json), [weight](../../../Tools/laws/ways/weight.json) (15 findings on gaining weight).
