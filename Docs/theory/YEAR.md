# One year ahead: old years forecast from older data, then 2027

*Track 1, 22 December 2026. The page to look at: [year/index.html](year/index.html). The plan, locked before any score: [PLAN.md](../../Tools/frontier/predict/year/PLAN.md). Sources of every line: [SOURCES.md](../../Tools/frontier/predict/year/SOURCES.md).*

195 lines of matter (energy, climate, prices, machines), life (people, food, health) and mind (work, money, firms, knowledge), fetched on 22 December 2026 from the offices that publish them. For every year from 1980 to 2025, or from the year a line begins, a rule stood at the end of December, saw only what was known by then, and forecast the year after: 6,852 forecasts of 185 lines whose outcome is known. Then the same for 2027.

## What was not shown, first

1. **The rule we built is not needed.** It has four numbers for each of eleven groups. One number for everything does as well (0.934 against 0.934): *today's level, plus four fifths of the usual pace, the mean of the last five years' and the last thirty years' pace*. This was found by a checker after the scores, so it is a finding and not a prediction; 2027 will be read against both.
2. **Most of the win sits in few lines.** Twenty of 185 lines carry nearly nine tenths of it. The typical line gains almost nothing (0.015).
3. **It sits in lines that are smoothed or revised later** by those who publish them. On some 35 lines that are never or hardly revised (prices, interest, climate) the rule is no better than the usual pace (a second count with its own choice of such lines: 0.76 against 0.74).
4. **For the American economy, 39 lines, no win is shown.** Professionals who read the news are better on output, unemployment and prices.
5. **The win gets smaller:** 0.13 in the years 1980 to 1994, 0.09 to 2009, 0.07 to 2021, 0.01 since 2022.
6. **A pace never sees a break.** 81 of 100 values fell inside the range that should hold 80, but 55 in 2009, 53 in 2020, 51 in 2021. In the other years it was 60 to 97, in the typical one 85. The narrower range that should hold 50 held 51.
7. **The causes written down beforehand did not help enough** (0.547 against 0.558, the 90% range reaches nought). For consumer prices they did harm.
8. All numbers are today's, revised ones. Real first figures were not tested.

## What was shown

| Mean miss (1 = the change of a usual year) | All | Matter | Life | Mind |
| --- | --- | --- | --- | --- |
| **Ours: a pace is part lasting, part luck** | **0.93** | **0.90** | **1.20** | **0.85** |
| One number, found afterwards | 0.93 | 0.89 | 1.18 | 0.87 |
| The usual pace goes on | 1.02 | 0.96 | 1.33 | 0.93 |
| For each line the simple guess that was best so far | 1.04 | 1.00 | 1.33 | 0.95 |
| Half the last pace | 1.11 | 1.09 | 1.52 | 0.97 |
| The last pace goes on | 1.28 | 1.20 | 1.80 | 1.13 |
| Nothing changes | 1.32 | 1.36 | 1.75 | 1.15 |

- By the plan's own measure the answer is **yes**: better than all five rivals, in all three tiers, and the 90% range of the lead over the guess picked for each line is 0.08 to 0.12. A second reader who had only the plan and the data wrote the program anew ([rebuild.py](../../Tools/frontier/predict/year/check/rebuild.py)) and got the same answer (0.94 against 1.04 for the usual pace).
- **The last year tells nothing by itself.** Once the pace of five and of thirty years is known, the number learned for last year's pace is 0.00 (between -0.05 and 0.04). "What moved fast last year" is luck, on average. Exception: people, whose numbers change so evenly that last year's pace is nearly everything.
- **Prices of stuff go nowhere one can foresee.** On the twenty lines of prices, oil and copper and wheat among them, none of our guesses beat "nothing changes" (0.79; ours 0.84). We tried no prices from the futures markets.
- **Two heads are better than one.** The mean of our rule and the professionals beat the professionals on five of eight American lines. For growth in 155 countries the IMF's autumn forecasts were off by 2.23 points in the typical case, the usual pace by 2.24, the mean of both by 2.07.
- **No peeking.** Cutting all files at 1995, 2008 and 2019 gives the same forecasts to the last digit, and a leak planted on purpose is found.

## Which way do the causes point?

About 160 countries, 18 lines, 1960 to 2025. Does today's state of a lower tier (energy, warmth; births, health, age) help to say what an upper one will be, more than the reverse?

| Squared miss smaller by, of 100 | One year ahead | Ten years ahead |
| --- | --- | --- |
| Up: matter → life, life → mind, matter → mind | 0.1 | **6.8** (5.2 to 7.9) |
| Down: the reverse | 0.0 | -0.9 (-2.2 to 0.1) |

By the plan's measure the claim **stands**: up helps more than down at ten years (yes), and more so than at one year (yes); that down leads at one year is not proven. **But** with a country's output and its pace known to every forecast, all of it is gone (-0.2 against 0.5, both not told from nought). So the lower tiers told mainly how rich a country is. Whether they *carry* its future was not shown, and we do not say it.

## The second cut

Two checkers went over the first cut and named forecasts for 2027 that nobody who knows the subject would sign: 8.1 to 8.6 billion people, a range far too wide; Alphabet's building, from the year 2025 although nine months of 2026 are known. [second.py](../../Tools/frontier/predict/year/second.py) mends four things and says so: each line's range now follows its own past misses (lines with far too narrow a range: 8 instead of 21; far too wide: 13 instead of 27); newer quarters are used where they exist; old lines are marked; so are lines missed to the same side five years running. A fifth idea, to correct a line by its own steady error, did not help on the past and was left out (its numbers were not kept). The middle values are those of the locked rule, but for the ten firm lines with newer quarters.

A fifth mend came later the same day: the value shown for 2026 filled the months still missing without their season, so most lines of American electricity stood too high, the sun by 6 of 100, and wind stood 2 too low. It touched only the number shown beside the forecast, not the forecast and not a score.

## 2027

**What the rule says** (8 of 10 between the numbers in brackets; all 195 lines in [year/index.html](year/index.html)):

| | 2026 | 2027 |
| --- | --- | --- |
| Carbon in the air, parts per million | 429.3 | 431.9 (431.0 to 433.5) |
| Warmth against 1951 to 1980, °C | 1.33 | 1.53 (1.44 to 1.71) |
| Electricity from the sun, world, terawatt-hours | 3,390 | 4,160 (3,190 to 6,150) |
| Oil, dollars a barrel | 89 | 91 (60 to 152) |
| People, billion | 8.22 in 2025 | 8.36 (8.28 to 8.44) |
| Output, US | | +2.0% (-0.4 to +4.5) |
| Prices, US | | +2.6% (+1.3 to +4.4) |
| Unemployment, US | 4.2 | 4.3 (3.0 to 5.5) |
| Spent on data centres under construction, US, $ billion | 78 | 114 (82 to 158) |

**Where causes say something else.** These ten are my judgements, not the rule's. No test has shown yet that such reasons beat a pace. Both numbers stand here, and early 2028 decides (the last row: December 2027).

| 2027 | The pace | Professionals | Judged | 8 of 10 between | Why |
| --- | --- | --- | --- | --- | --- |
| Oil, $ a barrel, mean of three kinds | 91 | [85](https://www.eia.gov/outlooks/steo/archives/dec26.pdf), [79](https://www.worldbank.org/en/news/press-release/2026/10/28/commodity-markets-outlook-october-2026), both for Brent: about 82 and 76 for this mean | **≈81** | 60 to 125 | [more comes out than is burnt](https://www.ogj.com/general-interest/economics-markets/news/55424614/iea-cuts-2027-oil-supply-forecast-as-disruptions-intensify), by 2.5 (our sum from the IEA) to 3.8 million barrels a day (US energy office); a little above the professionals' middle, because Hormuz is not free yet |
| Warmth, °C | 1.53 | [1.70 above 1850 to 1900](https://www.metoffice.gov.uk/about-us/news-and-media/media-centre/weather-and-climate-news/2026/2027-heading-for-a-global-temperature-record), 1.43 here | **≈1.47** | 1.35 to 1.62 | [a very strong El Niño](https://cpc.ncep.noaa.gov/products/analysis_monitoring/enso_advisory/ensodisc.shtml) at its height; warmest year measured: 90 of 100 |
| Electricity from the sun, world, TWh | 4,160 | no number; [600 more in 2026, then "another strong year"](https://electrek.co/2026/07/22/iea-global-power-demand-is-surging-and-renewables-are-passing-coal/) (IEA, second hand) | **≈3,970** | 3,820 to 4,140 | [BloombergNEF expects](https://taiyangnews.info/markets/rystad-energy-662-gw-solar-159-gw-storage-in-2027) 556 gigawatts of new panels in 2026 and 582 in 2027; a new one brought about 1.01 TWh a year in 2025 and 2026 (our sum) |
| Wheat, $ a tonne | 281 | [353](https://millermagazine.com/blog/world-bank-forecasts-sharp-rise-in-grain-prices-through-2027-7100) (World Bank) | **≈310** | 245 to 400 | dear fertiliser, war round the Black Sea, El Niño; against it [record stores of grain of all kinds](https://www.fao.org/worldfoodsituation/csdb/en/) |
| Output, US | +2.0% | [2.2](https://fortune.com/2026/12/18/cbo-economic-forecast-2027-inflation-fed-rate-hikes-labor-force/) to [2.5%](https://www.federalreserve.gov/monetarypolicy/fomcprojtabl20261209.htm) (the Fed: from autumn to autumn) | **≈2.3%** | 0.6 to 3.6% | over 44 years professionals missed by less here than any pace |
| Interest set by the Fed, mean of the year | 3.9% | 4.5% by the middle, 4.6% at the end | **≈4.35%** | 3.8 to 4.8% | [raised on 9 December](https://www.federalreserve.gov/mediacenter/files/FOMCpresconf20261209.pdf) to 4 to 4.25 |
| Building by Microsoft, Alphabet, Amazon, Meta, Oracle, $ billion | 1,320 | about 1,200 (Goldman Sachs, seen only in search results) | **≈1,150** | 930 to 1,450 | the newest quarter four times over is 930; [transformers two to three years, turbines five](https://iea.blob.core.windows.net/assets/3179f7f8-01f6-4dd6-bffa-c9f7b73f1dc9/KeyQuestionsonEnergyandAI.pdf) |
| Data centres under construction, US, $ billion | 114 | none found | **≈130** | 95 to 165 | October 2026 ran at 105 a year, October 2025 at 54 |
| US firms using AI, November 2027 | 32%, last year's step again | firms themselves: 28.5% by spring | **≈33%** | 29 to 37% | in May they expected 23% by November; it became 25 |
| Payments that come from agents, Black Friday to Cyber Monday | no past | none found | **≈0.7%** | 0.3 to 2% | [under 0.5% in 2026](https://www.adyen.com/knowledge-hub/retail-trends-bfcm-2026) of all payments at one payment firm, tills in shops included; rule C7 of [THEORY-3](THEORY-3.md) |

These are forecasts about the world, no advice on what to buy or sell.

**What could break it** and is in none of these numbers: the strait of Hormuz shut again, a sudden stop of money for data centres, a war between those who make chips and those who need them, a new sickness. In a year like 2009 or 2020 half of the lines leave their range.

## Corrected after a third reading

*Later on 22 December 2026 three readers tried to refute 273 single claims of this page and of [THEORY-3](THEORY-3.md), each at its source. No score and no forecast of the rule was wrong. These sentences were, and are mended above:*

- **Electricity from the sun, judged:** I had taken the panels of 2025 and 2026 for the step from 2026 to 2027. It must be those of 2026 and 2027: ≈3,970 instead of ≈4,030.
- **Oil, judged:** the number stays, the reason was muddled. Brought to the same mean of three kinds, the professionals say about 82 and 76.
- 81 of 100 values lie in the ranges we show, not 80; that was the first cut's number.
- "The best simple guess" meant two different things (1.02 and 1.04).
- "Orders" were payments, and the record stores were of grain of all kinds, not of wheat.
