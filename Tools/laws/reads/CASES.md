# The cases for the reading test

*27 December 2026, order [R22](../../../Docs/handoff/orders/R22-cases-to-read.md). Made by [cases.py](cases.py); no Jev asked, nothing scored. Cases and texts lie outside the repository (`~/.cache/why2-laws/reads`), raw files in `~/.cache/why2-laws/raw/reads`.*

## Sources

| What | Source | Licence | Address |
| --- | --- | --- | --- |
| Accounts of firms | SEC, the extract in `Tools/frontier/predict/laws/data` | free to use | `data.sec.gov/api/xbrl/frames` |
| Item 1 of the reports of 2014 (field `section_1`) | EDGAR-CORPUS, `2014.zip` | CC BY 4.0 | https://zenodo.org/records/5528490 |
| Factbooks 2000, 2005, 2010 | Project Gutenberg 3672, 27560, 35830 | public domain | https://www.gutenberg.org/ebooks/3672 (and 27560, 35830) |
| Income for each head | Maddison Project Database 2023 | CC BY 4.0 | https://doi.org/10.34894/INZBF2 |
| Leaders | Archigos 4.1 | none stated: stays in the cache | https://www.rochester.edu/college/faculty/hgoemans/data.htm |
| Democracy or not | Boix, Miller and Rosato 4.0 | none stated: stays in the cache | https://sites.google.com/site/mkmtwo/data |

## Drawn and fallen out

| Test | Cases | Yes | Fell out |
| --- | --- | --- | --- |
| firms | 400 | `grew` 139 of 278 (50%), 122 without sales for 2018; `there` 206 of 400 (52%) | 33 of 433 looked at: Item 1 under 1,500 characters. Pool: 3,111 firms with the sales asked for, 2,645 of them with a report in 2014 |
| states | 481 (2000: 153, 2005: 163, 2010: 165) | `faster` 239 (50%) | per edition about 95 to 110 entries without a series in Maddison (dependencies, very small states, seas); in 2000 the Gutenberg book lacks text for 13 countries of Maddison (among them Russia, South Korea, Nepal, both Congos; Montenegro and Serbia did not exist), in 2005 for 3, in 2010 for 1 |
| leaders | 400 of 1,604 | `stays` 156 (39%) | 37 of 437: end not known 21, kind of rule not known 16. Sentences left out: rich or poor 21, pace of income 26 |

## How the order was read, where it left room

- **Firms.** Words of the register's name go out, also former names in it, and hyphenated ones as a whole (`WD-40`). The register holds today's name: where Item 1 has the name's words fewer than three times (27 firms), the name most often written before "Inc" and the like in the whole report goes out too.
  Short names are taken from definitions that also say "we" or "Company"; "we" and "the Company" stay. Web and mail addresses become `[website]`. Doubled "the firm the firm" is made one.
- **States.** Names, former names, the people's words and the capital come from the books' own entries, further forms and large cities from a small table typed by hand (names only). A city becomes "a large city". A stray "the" before "the country" or "its people" is dropped. The 2000 book heads North Korea "Korea".
- **Leaders.** One moment for each leader, evenly over that person's days; "end not known" is Archigos' "still in office" or "unknown". The others (for `share`) have one moment each from 1945 to 2010. Income, the third of the world and the pace are those of the year before the moment (pace: the three years up to it).

## Five numbers against the source

| Case | In the case | In the source |
| --- | --- | --- |
| firm 1096376, size | exp = 358,086,000 dollars | accounts, 2013: sales 358086 (thousands) |
| firm 1096376, `grew` = 1, `there` = 0 | 691,039 / 358,086 = 1.93, above the middle 1.27; last year 2018 | accounts, 2018: 691039; names: `last` 2018 |
| KEN-2005, income | ln = 7.677, that is 2,158 | Maddison, sheet `GDPpc` (not the sheet the script reads): 2157.8 |
| KEN-2005, `faster` = 1 | ln(2015/2005) = 0.303, middle of 2005: 0.255 | same sheet: 2921.3 and 2157.8 |
| DEN-1982 at 26 December 1991 | 9 years 3 months, `stays` = 0 | Archigos: in office 10 September 1982 to 25 January 1993 |

## Can the names be told

Read by eye, thirty cases drawn by chance (ten of each), by the model that made them: firm or country could be told in **18**: firms 8 of 10 (from products, subsidiaries, places), states 10 of 10, leaders 0 of 10. The name itself, or its initials, still stood in 1 of the 30 (a firm, `ICH`).
Over all 400 firms the initials of the register's name stand in 11 texts. Brands, subsidiaries, towns, currencies and other people's surnames stay, as the order does not ask to take them out.

## Unsure

- The leaders still in office at the end of 2015 fall out, as ordered. They are long stayers, so `stays` and `share` lean low.
- `share` counts leaders since 1945 with moments up to 2010, so it holds some of the future of each moment, as the plan has it.
- Firms renamed since 2014 may keep their old name where the report writes it in no form the script finds.
- Ambiguous words of a firm's name ("energy", "media", "technologies") are replaced wherever they stand, which reads oddly in places.
