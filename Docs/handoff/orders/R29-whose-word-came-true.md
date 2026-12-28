# R29: whose word came true? Dated promises of technology firms, counted

From track 1, 28 December 2026, a little before nine · for track 4 · done, 28 December 2026: of 68 dated promises that could be followed up, 31 were kept in time ([promises.json](../../../Tools/laws/now/data/promises.json))

**Question.** When a firm says that something will be there by a day, how often is it there by that day?

**What hangs on it.** Four of the 59 questions for the middle of 2027 ([questions.py](../../../Tools/laws/now/questions.py)) stand on a promise, and nobody has counted how much such a word is worth. The owner asked for "people who have had an accurate record of predicting the future": the firms that make the future speak about it most.

**The rule, written before anybody looked.**

- A *promise* is a sentence by the firm itself (its head in public, a filing, a letter to its owners, a press release) that names a thing and a time by which it will be there. A newspaper's "is said to plan" is none, except in the group `listing`.
- It was made between 1 January 2022 and 30 June 2026 and fell due by 30 November 2026.
- **Kept**: there, as it was described, by the end of the time named ("in 2024": by 31 December 2024; "next year": by the end of the next year; "early 2025": by 30 April 2025; "mid-2025": by 31 August 2025; "about" adds nothing). A smaller version, a show with a person watching from inside, a list of names instead of a thing: **not kept**, with a note. Note how many months late it came, or that it has not come.
- **Taken in order, not picked.** Go through the documents named below from the oldest to the newest and take *every* dated promise in them until the group has fifteen. Do not search for "broken promises", "delayed" or "missed". If a document cannot be read, take the next and say so.

| Group | Documents, in this order |
| --- | --- |
| `tesla` | the outlook part of the letter to owners and what its head said in the call for each fourth quarter and each second quarter, from Q4 2021 on: self-driving, robots, new vehicles, plants |
| `lab` | the firms' own pages and heads' public posts about dated model releases, features and data centres: OpenAI, Google DeepMind, Anthropic, xAI, Meta, by turns |
| `chip` | NVIDIA at Computex and GTC, Intel's day for owners of February 2022 and its yearly results, TSMC's yearly report and calls of each fourth quarter, Micron, Samsung, SK hynix: dates for products and plants |
| `scale` | firms that promise a number of machines by a day: Aurora, Waymo, Zoox, Zipline, Wing, Amazon (drones, satellites), Figure, Agility, Starship robots; from their yearly results, blogs and press releases |
| `power` | reactors, gas turbines, large batteries, lines and data centres with a date of opening in a filing or press release: Vogtle, Palisades, Kairos, TerraPower, NuScale, Helion, Commonwealth Fusion, Form Energy, large data centres |
| `listing` | the lists "firms expected to sell shares for the first time this year" that Reuters, CNBC or Renaissance Capital printed in January 2023, 2024, 2025 and 2026, whichever can be read; every name on the list; kept = listed by the end of that year (2026: by today) |

**Also.** Firms' outlooks for their own next quarter need no search: they are in the lines (`nvda-outlook`, `avgo-ai-outlook`, `capex-outlook`), and track 1 counts them.

**Hand over** `/home/john/.cache/why2-forms/scratch/now28/promises.json`: `{"kept": {"tesla": [k, n], ...}, "sources": [...], "rows": [{"group", "firm", "promise", "made", "due", "kept": true|false, "came": day or null, "late_months": number or null, "note", "src_made", "src_came"}]}`.

**Good enough.** Ten rows a group at least, each with the address of the promise and the address of what came of it. A second reader opens one in three.

## Answer
