# R22: the cases for the reading test

*27 December 2026. For `coder`. The plan is [PLAN.md](../../../Tools/laws/reads/PLAN.md), the program [ask.py](../../../Tools/laws/reads/ask.py); both are locked. You prepare the cases; you do not ask Jev and you do not score.*

**What you make.** `Tools/laws/reads/cases.py` with three functions, each writing one file outside the repository, `~/.cache/why2-laws/reads/{firms,states,leaders}.json`, in the form that the head of ask.py describes. Nothing of the texts goes into the repository. Beside it a short `Tools/laws/reads/CASES.md`: sources with licence and address, how many were drawn, how many fell out and why, five numbers compared with the source by eye.

**Rules.** Those of [R21](R21-set-the-clock.md): data only from open places, nothing typed from memory, no installs, no names or addresses in requests, no commit, only your own files. The drawing follows the plan word by word, with `random.Random(2712)`. Whoever cannot be found falls out and is counted; nobody is put in by hand.

## Firms

- Accounts: `Tools/frontier/predict/laws/data/firms-accounts.csv.gz` and `firms-names.csv.gz` (thousands of dollars; `firm` is the number in the register of the US Securities and Exchange Commission; `last` is the last year with figures).
- Texts: EDGAR-CORPUS on Zenodo (record 5528490, CC BY 4.0), file `2014.zip`, about 500 MB: keep it in `~/.cache/why2-laws/raw/reads/`. One file for each report, named by the firm's number; field `item_1`. A firm with an empty or very short Item 1 (under 1,500 characters) falls out and the next one of the shuffled list takes its place, until there are 400.
- Clean the text: the words of the firm's name of three letters or more (without Inc, Corp, Company, Holdings, Group, International and the like) become "the firm", in any case of letters; its short name in brackets or quotation marks if the text introduces one ("ACME", "we", "the Company") becomes "the firm" too; stock symbols go; years 1900 to 2099 become "[year]"; runs of blanks become one. Then the first 6,000 characters.
- `came.grew`: 1 if sales 2018 / sales 2013 lies above the middle of all drawn firms that have both, 0 if not, null if there are no sales for 2018. `came.there`: 1 if `last` is 2023 or later, else 0.
- `numbers`: `size` (natural logarithm of sales 2013 in dollars), `growth` (ln of sales 2013 / sales 2011, cut at -1 and 1), `kept` (op / sales in 2013, cut at -1 and 1, 0 if missing), `kept_missing` (0 or 1).

## States

- Texts: Project Gutenberg, CIA World Factbook of 2000 (number 3672), 2005 (27560) and 2010 (35830), plain text. For each country "Economy - overview", "Government type" and "Disputes - international".
- Incomes: Maddison Project Database 2023 (income for each head, dollars of 2011), for the year of the edition, ten years before and ten years after (2010: use 2020; the year of the great illness is part of the ending for everybody alike).
- Clean: the country's name in its usual forms, the word for its people, its capital, its largest cities if easily had, become "the country", "its people", "the capital"; years as above. First 5,000 characters. A list of names in a small table of your own is fine.
- `came.faster` against the middle of all countries of the same edition. `numbers`: `income` (ln), `pace` (ln of the ten years before). `id` = code and edition.

## Leaders

- Archigos 4.1 (leaders of states, 1875 to 2015). Another helper fetches it for the case `leaders`; if it already lies in `~/.cache/why2-laws/raw/leaders/`, use that copy.
- One moment for each of 400 leaders, drawn evenly over the days they were in office between 1 January 1950 and 31 December 2010. Whoever's end is not known falls out.
- Kind of rule: democracy or not, from Boix, Miller and Rosato, in the year before the moment. Income for each head and its pace over the three years before from Maddison; "rich", "middling", "poor" by thirds of all countries in that year.
- The text, made by code, exactly in this form, a part that is not known is left out:
  "The leader of a democracy, aged 58, has been in office for 3 years and 8 months. The leader came to office by the usual rules. It is the first time in office. Among all countries of the time this one is rich. Income for each head has fallen by 2 percent a year over the last three years."
  Without free elections: "The leader of a state without free elections, ...". Came in by force: "The leader came to power against the usual rules."; put in from outside: "The leader was put in by a foreign power."
- `came.stays`: 1 if still in office two years after the moment. `numbers`: `share` (the share that stayed two years among all *other* leaders since 1945 of the same class at the same time in office: democracy or not, times under 2, 2 to 5, over 5 years; taken at moments drawn the same way), `age`.

When all three files are there, look at five texts of each by eye: does a name still stand in one? Count how often (out of thirty) you could tell the firm or the country yourself.

## Answer

*27 December 2026.* Done: 400 firms, 481 cases of states, 400 leaders; how they were drawn, what fell out and what is unsure stands in [CASES.md](../../../Tools/laws/reads/CASES.md). Jev answered all 1,281 (none failed). Scored once: **all four questions fell**, reading added nothing to the numbers ([RESULT.md](../../../Tools/laws/reads/RESULT.md)).
