# The near year: which numbers, from where, in which form

Written on 22 December 2026 for the test "one year ahead" and the forecasts for 2027. The folder holds the programs that fetch (`fetch_*.py`), what they made (`data/*.json`) and, later, the test itself.

## Rules

1. Only offices that publish the number themselves, or a data house that passes it on under a free licence (Our World in Data, World Bank, FRED for series of US offices). Nothing behind a login or a key. Nothing whose licence forbids passing it on: no S&P index from FRED, no VIX, no Case-Shiller, no ICE or Moody's spreads, no Freddie Mac rate. The licence is written down beside every line.
2. Every line runs from as early as the source goes to the newest value there is in December 2026. Nothing is filled in, drawn on or guessed. Gaps stay gaps.
3. Monthly and quarterly lines are kept as they are (season adjusted if the office does it); the year's value is made later, by one rule.
4. Raw files go to `~/.cache/why2-frontier-build/keep/predict/year/raw/`, never into the repository. A fetcher reads the raw file if it is there and less than two days old, else it fetches it anew.
5. A request never carries the name of the project or of a person. A plain browser name or the library's own is enough. No file above 60 MB.
6. The programs need Python 3 with numpy only (xlsx is a zip of XML and is read with the standard library).

## Form

`data/NAME.json`:

```
{"made": "2026-12-22", "series": [
  {"id": "mind.us.productivity", "tier": "matter | life | mind", "name": "Work per hour, US", "unit": "2017 is 100", "kind": "amount | share | rate | plain",
   "freq": "month | quarter | year", "sum": "mean | sum | last", "up": "what a rise means in three words",
   "points": [[1947.0, 21.8], ...], "newest": "2026-Q3", "source": "US Bureau of Labor Statistics through FRED, OPHNFB", "url": "https://...", "licence": "public domain", "note": "..."}]}
```

* `kind`: *amount* = can only be above nought and moves in percent (logarithm); *share* = a part of a whole in percent, 0 to 100 (odds); *rate* = interest, unemployment, inflation, in points; *plain* = can be below nought (temperature).
* `points`: time as a decimal year: a month is year + (month - 1)/12, a quarter year + (quarter - 1)/4, a year the year itself.
* `sum`: how a year is made of its months: the mean (price, rate, index), the sum (births, things made), or the last (a stock).
* At least 25 years where the source has them; shorter lines are welcome where the thing is young (computing, AI), and say so in `note`.

## Lines wanted

**matter** (about 30): carbon dioxide and methane in the air (NOAA); warmth of the globe (NASA GISTEMP); sea level; Arctic ice in September (NSIDC); world energy by source and in all, world electricity, from sun, wind, coal, nuclear (Our World in Data / Energy Institute / Ember, to 2025, Ember monthly to 2026 if free); US electricity made, by source, monthly (EIA, open files without key); prices from the World Bank Pink Sheet, monthly: oil, natural gas US and Europe, coal, copper, aluminium, iron ore, gold, silver, fertiliser; US industrial production (Federal Reserve through FRED); price of solar modules and of batteries (newest yearly figures, December 2026), wind; transistors, fastest computer and sum of the TOP500 (November 2026); compute of the largest training run, computing per dollar (Epoch AI, CC BY).

**life** (about 25): people in the world and in the US, births a year, children per woman, length of life, deaths (UN, World Bank, CDC, newest 2025 and 2026 provisional counts); share over 65; farm yields; food prices: FAO index monthly, wheat, maize, rice, soy, beef, coffee, cocoa (Pink Sheet); hungry people (FAO, 2026 report); poor people (World Bank); children who die before five; fish caught and farmed; forest; US farm output; antibiotic, vaccine or illness lines only if long and yearly.

**mind, US and markets** (about 45): real output, output per person, work per hour, hours, jobs (all, and by branch: information, computer systems design, professional services, health, building, factories, government, temporary help), unemployment, share of people at work, openings, pay per hour after prices, consumer prices and without food and energy, the Fed's rate, ten-year and three-month interest, gap between them, house prices (FHFA), new homes, retail sales, share bought online, new firms applied for and likely employers (Census), firms of one person (Census, yearly), corporate profits, share of work in income, wealth of households, share of the richest 1% and of the lower half (Fed), median income, poor, middle fifths (Census), research spending, investment in software and in computers (BEA), building of data centres and of factories (Census, monthly), money M2, federal debt to output, dollar index (Fed), exports, imports, share prices and yearly gain (Shiller's own table, with dividends and after prices), patents granted (USPTO).

**mind, world, firms and machines that think** (about 35): output and output per person of the world, US, China, India, Euro area, Germany, Japan, Britain, Brazil (World Bank to 2025; quarterly 2026 from OECD or Eurostat if free); prices in the Euro area (Eurostat); world trade (CPB or WTO); chip sales a month (SIA or WSTS, press figures); from the US stock office's open files (SEC companyfacts, no key; the SEC wants a contact in the browser name: use a plain generic one and if refused, leave it): yearly and quarterly revenue of NVIDIA, TSMC (20-F), Microsoft, Alphabet, Amazon, Meta, Apple, Broadcom, capital spending of Microsoft, Alphabet, Amazon, Meta, Oracle; share of US firms that use AI (Census BTOS, all rounds), of adults (Pew, Gallup); papers sent to arXiv a month, all and in computer science; articles in Wikipedia; people on the internet; mobile phones; new AI models a year, longest task a machine can do (METR), price for a given ability (Epoch); US workers' output in the branches that use AI most, if an office publishes it; number of billionaires.

**panel** (countries by year, 1960 to 2025, all countries with more than a million people): form `{"made", "lines": {"energy": {"tier","name","unit","kind","source","url","licence","values": {"USA": [[1965, 78000], ...]}}}}`.
matter: energy used per person, electricity per person, carbon dioxide per person (Our World in Data), warmth against the usual (Our World in Data from ERA5).
life: people, children per woman, length of life, children who die before five per 1000, share aged 15 to 64, cereal yield.
mind: output per person (constant prices, own accounts), share invested, share exported, share in towns, share on the internet, years of school, patents by residents per million, share of work outside farming.

**voices** (what professionals said beforehand, so that ours can be measured against them): Survey of Professional Forecasters, Philadelphia Fed, every round: mean and median forecasts one to four quarters and one year ahead for real output, unemployment, consumer prices, three-month and ten-year interest, housing starts, industrial production, profits; the IMF's World Economic Outlook "historical forecasts" file (autumn forecast for the year after, by country, from 1990) and its October 2026 numbers for 2026 and 2027; the Fed's own projections for 2027 of December 2026; the World Bank's commodity forecasts for 2027 (October 2026); the EIA's Short-Term Energy Outlook for 2027 (December 2026) and earlier December editions if easy. Form: `{"made", "voices": [{"who","about": "id of the line","said": [[made as decimal year, for which year, value], ...], "unit","source","url","licence","note"}]}`.
