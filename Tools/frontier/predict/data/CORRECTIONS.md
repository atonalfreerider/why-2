# Corrections to the data, 21 December 2026

I opened the sources again for the rows where a wrong number would change the story: all 26 sayings, the main effect of all 22 shocks, 37 numbers of the eras that carry the story, and 41 lines. For 36 of the lines I compared every point I could reach, not only the ends. Most rows are right. Eight rows got a correction or a note. Nothing in `eras.json` and `series.json` had to change.

## 1. What I changed

### `shocks.json`

| row | field | before | now | why |
|---|---|---|---|---|
| fluids-2024 | main effect | -5.3%, Baxter's hospital business and drugs, **as it expected** to lose | **-8.5%**, its American sales of fluids, pumps and tubes, **as counted** | A plan is no measurement, and Baxter wrote in February 2025 that the loss had been smaller. Counted: 561 million dollars in the last quarter of 2024, 613 in the quarter before, 573 a year before (so 2.1% down against the year before) |
| fluids-2024 | `back` | 5 | empty | The plant was back at its old output by February 2025. When the sales came back I do not know |
| rareearths-2010 | second effect | -74% | **-63%** | The old number set the sales of 2012 against the **limit** of 2009. China really sold 43,923 tonnes in 2009, 39,816 in 2010, 16,859 in 2011 and 16,266 in 2012 |
| rareearths-2010 | `lost`: `lostOf`, `how`, `basis` | "China's rare earth exports", measured | "rare earths that China let out", reported | 50,145 and 30,258 tonnes are the limits China set. What left was only 9% lower in 2010. Buyers abroad even counted more than in 2009, so much went out without papers. The value 0.4 stays, because it is the size of the order |
| kobe-1995 | `back` | empty | 2 | By the monthly count of the OECD output stood above December again in March 1995 |
| gas-2022, airtravel-2001 | `note` | | one sentence more | The numbers hang on where we stop looking. Gas: 4.7% down in May 2024, after our 24 months. Planes: 26.9% down in September 2005, one month after our 48 |

I chose the new number for `fluids-2024` by the rule of README-shocks (worst against just before the cut). It lies nearer to what the engine says (-23.6%). That is not why I took it, and the engine still misses by 15 points.

Sources: Baxter, results for the [fourth](https://investor.baxter.com/investors/events-and-news/news/press-release-details/2025/Baxter-Reports-Fourth-Quarter-and-Full-Year-2024-Results/default.aspx) and the [third](https://investor.baxter.com/investors/events-and-news/news/press-release-details/2024/Baxter-Reports-Third-Quarter-2024-Results/default.aspx) quarter of 2024. Rare earths: [Mineral Economics 2019, table 2](https://link.springer.com/article/10.1007/s13563-019-00214-2/tables/2). Kobe: [OECD count at FRED](https://fred.stlouisfed.org/series/JPNPROINDMISMEI). Gas: Eurostat, monthly output. Planes: Federal Reserve, G.17.

### `said.json`

| row | what changed |
|---|---|
| kahn-japan-1970 | `secondHand` is now true: the source is TIME's review, not the book. New note: 49 for every 100 is in dollars of the day; in the prices our forecasts use Japan stood at 33 in 2000 |
| samuelson-soviet-1961 | New note: 36 for every 100 is in prices of 2011; in the prices our forecasts use it is 64 in 1985. By neither count did it ever pass 75 |
| iea-solar-2002 | "solar panels" is now "solar power", and the note says why: that report counted every kind of solar power together |

## 2. What is old now

**Done since:** the second version of the engine was run with these numbers, and the four lines of `README-shocks.md` are put right (see the log in `METHOD.md`, part C). What follows is how it stood before.

The engine reads one of these changes, the main effect of `fluids-2024`. I tried it on a copy: `backtest.py`, `log.py`, `export.py` and `check.py` all run, all tests pass, and only this moves:

| | before | after |
|---|---|---|
| engine, middle miss; harm told right | 4.6; 19 of 22 | the same |
| plain values, middle miss | 8.3 | 9.9 |
| "nothing happens", middle miss | 5.2 | 6.8 |

**So the engine's lead over the two simple rivals grows, and one single row does it.** With 22 shocks such a lead is weak proof.

To do: run the four scripts again in `predict/`. Until then `predict.json` and `METHOD.md` (the shock table, the sentence below it, the row of `fluids-2024`) show the old numbers. By hand: `README-shocks.md`, lines 81, 103, 120 and 159.

## 3. Right, but know it

* **Two measures of one country.** Soviet output against American is 36 for every 100 (saying) or 64 (our lines). Japan in 2000 is 49 or 33. Do not show both without a word.
* **China grew by two different amounts.** Output for each person rose 7.9 times from 1980 to 2005 by the World Bank and 3.4 times by the Maddison count. Our forecast of 1980 is a miss by the first and a hit by the second.
* **The richest 1%.** In 2005 they own 32.3% by the long count and 27.1% by the Fed's.
* **The oil of 1973 is counted at its worst.** 7.5% of the world's oil was missing in November 1973, not in all five months. (Another check found this later; the row is as it was.) The engine says 0 either way: American stores cover even the larger loss.
* **Kobe is right by luck.** The engine opens the gap after 2.1 months. In truth output fell in the first month and was back in the third.
* **The shock engine tells how much, not when.** Its worst month against the real one: phone gear 3 and 20, house building 7 and 46, oil rigs 5 and 22, gas 4 and 22, planes 0 and 28.
* **housing-2008** starts in February 2006. The name holds the year people remember.
* **moore-1965:** the 35,000 parts are read off a chart.
* **tech.transistors:** the points after 2021 come from Wikipedia and were not opened again.
* **money.return:** one year, 1932, is 4.02 here and 4.33 in my own sum. All other years agree.

## 4. Every row I opened again

**Sayings, 26 of 26.** The figure said and the figure that came agree with the sources for all: keynes-work-1930, ibm-1953, hubbert-oil-1956, samuelson-soviet-1961, moore-1965, un-people-1968, ehrlich-hunger-1968, kahn-japan-1970, limits-co2-1972, moore-1975, cia-oil-1977, simon-metals-1980, mckinsey-phones-1980, ipcc-heat-1990, stoll-internet-1995, greenspan-shares-1996, shiller-shares-1998, iea-solar-2002, goldman-brics-2003, imf-2008, iea-solar-2010, iea-solar-2015, hinton-scans-2016, grace-essays-2016, hypermind-maths-2021, bachmann-gas-2022.

**Shocks, 22 of 22, the main effect.** Right as they stood: oil-1973, oil-1979, kobe-1995, taiwan-1999, telecom-2001, airtravel-2001, housing-2008, rareearths-2010, japan-2011, thaifloods-2011, oilrigs-2015, pandemic-2020, huawei-2020, carchips-2021, suez-2021, grain-2022, gas-2022, graphicscards-2022, redsea-2024, magnets-2025, hormuz-2026. Changed: fluids-2024.

**Eras, 37 numbers.** 1900: the country's output (18.7 billion dollars), railway takings, income, workers and wages, the price and profit of Carnegie Steel, Carnegie's part. 1929: the country's output (103.1), cars, trucks, sales and staff of General Motors, railway workers. 1955: cars, trucks, the profit of General Motors. 1980: the world's oil, Saudi oil, the price, the sales of Exxon. 2000: takings and growth of internet firms, takings of phone networks, mobile phones. 2015: takings and number of smartphones, takings, iPhone sales and income of Apple. The price levels of the six years and of 2025.

**Lines, every point:** energy from coal, oil, gas, nuclear, water, wind, sun and wood; light, steel, aluminium, solar panels, supercomputers, batteries, transistors to 2021; the richest 1% by both counts, prices, shares against profit, yearly gain of shares; output for each person in the USA, China, Japan, the Soviet Union, Brazil, India, Argentina, Nigeria, Iran and Venezuela to 2022; people in the USA, China, the world, Japan and Nigeria to 2023; internet firms from 1997 (this line stands in the app's own file).

**Lines, the ends:** number and wealth of billionaires, landline phones, homes with only mobile phones, the largest AI training run.

## 5. What I could not open again

* The pages of the research service of the American Congress (rare earths) and of Japan's ministry (2011) refused me. I read the copies saved in `predict/work/pages/`.
* The Fortune lists did not answer. Exxon's sales of 1980 stand in the Christian Science Monitor of 30 April 1981, and the profit of General Motors in 1955 stands in TIME. IBM in 1980: a search page showed the same numbers from the list, no more. The sales of General Motors in 1955: not seen, but TIME says they rose 27% in that year, which fits.
