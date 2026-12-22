# Long yearly series: what is in `series.json`

Gathered on 21 December 2026. 1,233 series with 40,954 points, one file: `series.json` in this folder.

| group | series | points | what |
|---|---|---|---|
| `state` | 355 | 19,050 | 51 countries: output, people, working age, investment, school, exports, dollars |
| `state_more` | 47 | 2,946 | a second count of output per person, to check the first |
| `tech` | 25 | 1,536 | price or performance of technologies, one record each |
| `tech_more` | 62 | 2,695 | every other record that passed the rule |
| `adopt` | 68 | 1,521 | how many American homes or adults had each technology |
| `adopt_other` | 25 | 549 | second counts of the same things, and things not found in homes |
| `energy` | 10 | 567 | world energy by source |
| `money` | 14 | 3,498 | share prices, interest rates, recessions, billionaires, wealth |
| `top` | 220 | 2,096 | the most valuable companies and the largest by sales |
| `births` | 407 | 6,496 | children per woman, length of life, and old United Nations forecasts |

## 1. How to read the file

`{"series":[{"id","group","name","unit","better","points":[[year,value],...],"source","url","date","notes"}]}`

* `better` is `up` when more is better, `down` when less is better, `null` when neither is fair to say.
* `date` is the day or year of the source. `2026-12-16` is the day the World Bank last changed its tables.
* A year with no point is a year with no figure. We never draw lines across a gap, and we took out years that a source had filled in with a straight line.
* Months are written as decimals: January is .0, February .083, December .917. So 2020.083 is February 2020.
* United Nations figures for five years are put in the middle: 2010 to 2015 is 2013.
* An id with `.un1968`, `.un1982` and so on is a FORECAST made in that year, not a count. Its note starts with the word FORECAST. Never mix it with the counts.
* An id ending in `.count` is a helper: how many places of a company list are known in that year.
* Countries have the usual three letters. `WLD` is the world, `SUN` the Soviet Union, `YUG` Yugoslavia, `CSK` Czechoslovakia.

To rebuild a yearly list of the ten most valuable companies in the world:

```python
import json
S=json.load(open('series.json'))['series']
def top(year,prefix='top.world.'):
    r=[(v,s['name']) for s in S if s['id'].startswith(prefix) and not s['id'].endswith(('.count','.all','.share10'))
       for y,v in s['points'] if y==year]
    return sorted(r,reverse=True)
```

Look at `top.world.count` first. A year that is not named there has no list at all, which is not the same as a company being missing.

## 2. No peeking: where these numbers know too much

The brief allows figures that were revised later, if we say so. Here is what a test should watch.

1. **Almost every figure is today's version.** People in the year itself saw other numbers, often worse ones. In 1990 the United Nations put Nigeria's people for 1995, only five years ahead, 15% above what it counts for that year today.
2. **`XXX.output` between 1991 and 2010 knows the prices of 2011.** The Maddison Project counts in prices of 1990 up to 1990 and in prices of 2011 from 2011 on, and bends the years between to join the two. In 20 of 47 countries the bend is one percentage point a year or more. Growth from 1990 to 2011 in percent a year, this source against the countries' own accounts: IRN 5.5 against 2.3; NGA 5.1 against 1.9; ROU 5.3 against 2.2; NOR 4.8 against 1.9; COD -0.8 against -3.6; EGY 4.7 against 2.3; RUS 3 against 0.7; HUN 3.4 against 1.4; CHE 2.6 against 0.9; ZAF 3.1 against 1.4; UKR 0.3 against -1.2; PAK 2.7 against 1.3; MEX 2.1 against 0.8; BGD 4.8 against 3.5; BRA 3 against 1.8; DEU 2.5 against 1.5; ESP 2.4 against 1.4; ETH 1.3 against 2.5; MMR 5.4 against 7.9; CHN 5.9 against 9.2. For any test that starts or ends in those years use `XXX.output2`, or use both.
3. **Recessions are announced late.** `money.recession.told` holds the days on which the public was told: on average 12 months after the turn. A forecast must not use the flag before that day.
4. **A year's figure is known only after the year.** The yearly gain on shares is known in January of the next year, the World Bank's figures half a year to a year later, the UN's people counts one to three years later.
5. **People counts are smoothed between censuses.** A year between two censuses already knows a little about the next one.
6. **School years** are worked out from later surveys and censuses of the same people.
7. **Training runs of AI models** (`tech.ai_training`) are mostly estimates made years later by Epoch AI.
8. **Some lists are chosen with today's eyes.** The country list of group 7 holds the twenty largest of 1950 and the twenty largest of 2025. A test that starts before 2025 should use only the twenty of 1950: BGD BRA CHN DEU EGY ESP FRA GBR IDN IND ITA JPN MEX NGA PAK POL RUS UKR USA VNM. The 51 countries of group 1 are chosen by numbers for 1960, so they are safe from 1960 on.
9. **The collectors had favourites.** People gather prices of things that got cheap, and surveys keep asking about things that catch on. We kept every record that passed the rule, dear and stalled ones too, but the failures still have thinner records than the winners.

## 3. Group by group

### Group 1: `state`

**Rule.** Every country with more than 15 million people, or more than 0.3% of world output, in 1960, as counted today. Nobody was dropped for failing, splitting or shrinking. That gives 51 areas. Just missed: Bulgaria, Algeria and New Zealand (0.27% each). North Korea has no output figure for 1960 and too few people for the first half of the rule. In brackets: people in 1960 and share of world output, where they are above the line.

USA United States (180.3 million, 24.46%); SUN Soviet Union (213.7 million, 10.08%); DEU Germany (72.8 million, 6.67%); GBR United Kingdom (52.5 million, 5.41%); CHN China (654.8 million, 5.29%); RUS Russia (119.9 million, 4.98%); JPN Japan (96.4 million, 4.48%); FRA France (46.4 million, 4.12%); IND India (436.0 million, 3.90%); ITA Italy (49.5 million, 3.55%); CAN Canada (17.9 million, 1.91%); BRA Brazil (72.4 million, 1.83%); ARG Argentina (20.4 million, 1.37%); MEX Mexico (36.7 million, 1.37%); IDN Indonesia (88.3 million, 1.16%); ESP Spain (30.4 million, 1.16%); NLD Netherlands (1.14%); POL Poland (29.6 million, 1.14%); AUS Australia (1.09%); CSK Czechoslovakia (0.83%); SWE Sweden (0.78%); BEL Belgium (0.76%); VEN Venezuela (0.69%); CHE Switzerland (0.66%); TUR Turkey (28.3 million, 0.64%); ZAF South Africa (16.4 million, 0.63%); IRN Iran (21.5 million, 0.56%); AUT Austria (0.55%); YUG Yugoslavia (18.1 million, 0.51%); PHL Philippines (27.9 million, 0.50%); DNK Denmark (0.48%); COL Colombia (15.6 million, 0.48%); HUN Hungary (0.44%); NGA Nigeria (45.1 million, 0.41%); ROU Romania (18.3 million, 0.41%); PAK Pakistan (45.7 million, 0.39%); CHL Chile (0.39%); BGD Bangladesh (51.8 million, 0.36%); THA Thailand (26.9 million, 0.35%); PER Peru (0.35%); FIN Finland (0.33%); PRT Portugal (0.32%); EGY Egypt (26.9 million, 0.32%); GRC Greece (0.31%); NOR Norway (0.31%); VNM Vietnam (32.5 million, 0.30%); KOR South Korea (26.1 million); MMR Myanmar (21.7 million); COD DR Congo (15.3 million); ETH Ethiopia (21.4 million); UKR Ukraine (42.8 million).

**Ids.** `XXX.output` output per person in dollars of 2011 that buy the same in every country (output is GDP: all that a country makes and sells in a year). `XXX.people` in millions. `XXX.working` share of people aged 15 to 64. `XXX.invest` share of output spent on buildings, machines and stocks. `XXX.exports` sales abroad as a share of output. `XXX.school` average years of school. `XXX.usd` size in 2025 in billion US dollars. `XXX.output2` (group `state_more`) output per person by the countries' own accounts.

**Sources.** Output: Maddison Project 2023 to 2022, then World Bank growth to 2025. People and working age: United Nations 2024, then the World Bank for 2024 and 2025. Investment and exports: World Bank; older years from the Penn World Table 11 (investment) and from CEPII, a French research office (exports of goods); United Nations accounts where the World Bank is missing or broken. School: Lee and Lee 2016 to 2010, then the change that the United Nations Development Programme reports; for Nigeria, Ethiopia, Vietnam and Ukraine Prados de la Escosura 2022. Dollars: World Bank.

**States that split or joined.**
* Soviet Union, Yugoslavia, Czechoslovakia: the same land for the whole span. After the break-up we add up the successor states. Russia and Ukraine also have their own series, so do not count them twice with `SUN`.
* Investment for these three, and exports for Yugoslavia, exist only for the state itself, 1970 to 1990. There is no export series for the Soviet Union, and none for Czechoslovakia, because the United Nations prints its trade balance there and not its sales.
* School for these three before 2000 follows Russia, Serbia and Czechia, moved to fit the average of all parts in 2000.
* Germany is East and West together, in today's borders, for the whole span. Investment and exports before 1991 are mostly West German.
* Pakistan and Bangladesh are kept apart for the whole span, in today's borders. Vietnam is North and South together. Ethiopia's older years are the sources' own patching around Eritrea, which left in 1993.
* Ukraine's people fall in 2022 and 2023 because the UN no longer counts those who fled.

**Joining rule for investment and exports.** World Bank first. An older source is added in front only if the two move together: in five shared years their ratio may differ at most 1.3 times. It is then moved by the middle ratio (at most 2.2 times), and the leap at the join may be at most 30%. If not, the older years stay empty. Shares of under 1% or over 52% (investment) and under 0.5% or over 130% (exports) were thrown out as unit errors.

**Repairs.**
* Romania: Maddison's path for 2017 to 2022 zigzags, so those years follow World Bank growth.
* Canada: exports of 1951 left out. The source leaps from 18 to 29 and back within two years.
* Venezuela: investment for 1991 to 2011 from the Penn World Table; exports for those years empty.
* DR Congo: investment of 1991 repaired, exports only from 1994. Ethiopia: investment and exports only from 1990, to 2010 from United Nations accounts, because the World Bank's figures for those years have a unit error. Nigeria: investment only from 1991.
* Vietnam: investment for 1970 to 1990 is a flat guess by the United Nations (14.5%), not a measurement. Exports only from 1986.
* Myanmar: trade before 1993 was counted at an official exchange rate that hid most of it, so the leap in 1993 is bookkeeping.
* `XXX.output2`: Hungary starts in 1965 (the source leaps 42% that year) and Japan in 1970 (the source shows no growth in a year when all others see about 10%). None for Venezuela, SUN, YUG and CSK.

**Years covered where they differ from 1950 to 2025.** Output: UKR: 1973, 1980 to 2025. People and working age: all full. Investment: BRA ARG IDN TUR IRN ROU PAK BGD PER EGY GRC KOR: 1960 to 2025; POL HUN NOR VNM: 1970 to 2025; SUN CSK YUG: 1970 to 1990; USA JPN: 1950 to 2024; ETH UKR: 1990 to 2025; CHN: 1952 to 2025; RUS: 1988 to 2025; NGA: 1991 to 2024; CHL: 1951 to 2025; MMR: 1970 to 2024. Exports: BRA ARG IDN TUR BGD PER KOR: 1960 to 2025; POL PHL HUN ROU: 1970 to 2025; USA JPN MMR: 1950 to 2024; SUN CSK: none; RUS UKR: 1989 to 2025; CAN: 1950, 1952 to 2025; VEN: 1960 to 1990, 2012 to 2025; YUG: 1970 to 1990; NGA: 1960, 1970 to 2024; EGY: 1951 to 2025; VNM: 1986 to 2025; COD: 1994 to 2025; ETH: 1990 to 2025. School: every fifth year, 1950 to 2025; Ukraine from 1980. Output2: 1960 to 2025 except RUS from 1989; JPN from 1970; POL from 1990; HUN from 1965; ROU from 1990; VNM from 1984; ETH from 1961; UKR from 1987.

**Rough spots.** School jumps where the source changed its base: Germany 2005 (+1.4 years), Switzerland 2010 (+2.1), Greece 1960 (+2.0, then 1.1 down), South Africa 1990 (+1.7). Russia's exports of 1992 (62%) come from the fall of the rouble. Exports of Ethiopia (2025) and Nigeria (2023 and 2024) leap because their money lost value. Many countries show a peak in exports in 1951: the Korean War made raw materials dear, so that is real.

### Group 2: `tech` and `tech_more`

**Rule.** (1) Source: Our World in Data, the Performance Curve Database of the Santa Fe Institute, or Epoch AI; for things the task names and these lack, one public office or list. (2) At least 20 separate years. (3) A price, a cost or a performance of something that is made or grown: not an amount, and not a raw ore. (4) One record per technology goes into `tech`, the one that reaches nearest to today; it must reach 2010 or later. (5) Every other record that passes 1 to 3 goes into `tech_more`, with one exception that breaks the rule: `tech_more.gpu_per_dollar` has fewer than 20 points and is there only because it carries computing per dollar on to today. Records that a source had filled in with straight lines are out.

**Exceptions, named by the task.** Nuclear plant cost (stops in 1996), computing per dollar (stops in 2002) and broadband (ten points only).

**Not only winners.** Dearer or flat: nuclear plants, coal, home electricity, steel, houses, air speed (no new record since 1976), and, inside `tech_more`, college, child care and medical care. Coal's price stands in for coal power, because the US energy office refused our request.

| id | name | unit | years | points |
|---|---|---|---|---|
| `tech.transistors` | Transistors on one chip | transistors on the biggest chip so far | 1971 to 2026 | 44 |
| `tech.supercomputer` | Fastest supercomputer | billion sums per second (gigaflops) | 1993 to 2026 | 34 |
| `tech.compute_per_dollar` | Computing per dollar | million sums per second for one 2004 US dollar, best so far | 1891 to 2002 | 64 |
| `tech.ai_training` | Largest AI training run | calculations (FLOP) used to train the largest model so far | 1950 to 2026 | 51 |
| `tech.memory` | Computer memory price | 2020 US dollars per terabyte (a million million letters) | 1957 to 2023 | 56 |
| `tech.disk` | Disk storage price | 2020 US dollars per terabyte (a million million letters) | 1956 to 2023 | 54 |
| `tech.solar` | Solar panel price | 2025 US dollars per watt | 1975 to 2025 | 51 |
| `tech.wind` | Wind power cost, land | 2025 US dollars per kilowatt-hour | 1984 to 2025 | 42 |
| `tech.wind_sea` | Wind power cost, sea | 2025 US dollars per kilowatt-hour | 2000 to 2025 | 26 |
| `tech.battery` | Battery cell price | 2024 US dollars per kilowatt-hour | 1991 to 2024 | 34 |
| `tech.nuclear` | Nuclear plant building cost | 2004 US dollars per watt | 1970 to 1996 | 24 |
| `tech.coal` | Coal price, northwest Europe | 2025 US dollars per tonne | 1987 to 2025 | 39 |
| `tech.electricity` | Home electricity price, US | 2025 US dollars per kilowatt-hour | 1979 to 2025 | 47 |
| `tech.light` | Price of light, Britain | 2000 British pounds per million lumen-hours | 1800 to 2023 | 224 |
| `tech.genome` | Reading one human genome | US dollars of the day | 2001 to 2022 | 22 |
| `tech.grain` | Grain per hectare, world | tonnes per hectare | 1961 to 2024 | 64 |
| `tech.chess` | Best chess computer | chess rating points (Elo) | 1985 to 2023 | 39 |
| `tech.rocket` | Cost to reach orbit | 2021 US dollars per kilogram, cheapest so far | 1962 to 2019 | 58 |
| `tech.airfuel` | Plane energy per passenger | megajoules per passenger and kilometre | 1990 to 2021 | 32 |
| `tech.airspeed` | Air speed record | kilometres per hour, official record so far | 1906 to 2026 | 121 |
| `tech.cars` | New car mileage, US | miles per US gallon, average new car | 1975 to 2025 | 51 |
| `tech.broadband` | Fast home internet | million bits per second, one keen user | 1984 to 2023 | 10 |
| `tech.aluminium` | Aluminium price | 1998 US dollars per tonne | 1900 to 2021 | 122 |
| `tech.steel` | Steel price | price after inflation, 1900 = 100 | 1850 to 2020 | 171 |
| `tech.house` | House prices, US | price after inflation, 2010 = 100 | 1970 to 2025 | 56 |

`tech_more` holds computing by graphics chips per dollar, eleven crops and British wheat, milk per cow (world and US), coal per British miner, oil since 1861, twelve kinds of US shop prices after inflation (televisions to child care), and 33 records of the Performance Curve Database (older prices of chips, disks, plastics, gas ranges, wind, sun and earth heat, batteries, power lines, sea cables). Their ids all start with `tech_more.`

**Repairs.** Computing per dollar is cut at 2002: the last two years leap 17 and 12 times, which is a change of measure. Two units printed wrongly in the Performance Curve Database (records 130 and 154) were put right; five doubles of solar panels were left out, and so were three broken records (65 has wrong units, 202 and 206 carry a wrong label). British wheat before 1961 is out because the source filled it in. The price of light is the average of a year and the four years before it, so it lags but does not leak. "Best so far" lines (chips, AI training, rockets, chess, air speed) never turn back, by design. Left out because they are straight lines between points ten years apart: phone calls, air fares and sea freight of the OECD, the club of rich countries.

### Group 3: `adopt` and `adopt_other`

**Rule.** Every home or personal technology in the Our World in Data list of US homes; every technology the task names; and every other one that the same asker asked about at least four times (Pew, Nielsen, the US Census Bureau and its internet survey, the US health survey, Edison). One record each in `adopt`, as a share of all homes where possible. Named failures are kept even when their record is thin. Second counts and things not found in homes (car parts, container ports, payment systems of central banks) are in `adopt_other`.

| id | name | unit | years | points |
|---|---|---|---|---|
| `adopt.electricity` | Electric power at home | % of homes | 1908 to 2005 | 98 |
| `adopt.running_water` | Running water at home | % of homes | 1890 to 1989 | 7 |
| `adopt.flush_toilet` | Flush toilet at home | % of homes | 1860 to 1989 | 12 |
| `adopt.central_heating` | Central heating at home | % of homes | 1900 to 1970 | 7 |
| `adopt.landline` | Landline phone at home | % of homes | 1903 to 2025 | 107 |
| `adopt.car` | Homes with a car | % of homes | 1915 to 2005 | 91 |
| `adopt.radio` | Radio at home | % of homes | 1922 to 2009 | 88 |
| `adopt.tv` | Television at home | % of homes | 1946 to 2012 | 60 |
| `adopt.colour_tv` | Colour television at home | % of homes | 1966 to 2005 | 40 |
| `adopt.cable_tv` | Cable television at home | % of homes with TV | 1955 to 2004 | 50 |
| `adopt.satellite_tv` | Satellite television at home | % of homes with TV | 1995 to 2004 | 8 |
| `adopt.pay_tv` | Cable or satellite TV subscription | % of homes | 2017 to 2025 | 5 |
| `adopt.vcr` | Video recorder at home | % of homes with TV | 1978 to 2011 | 30 |
| `adopt.dvd` | DVD player at home | % of homes with TV | 1999 to 2018 | 10 |
| `adopt.fridge` | Fridge at home | % of homes | 1931 to 2011 | 77 |
| `adopt.freezer` | Separate freezer at home | % of homes | 1950 to 2011 | 12 |
| `adopt.washer` | Washing machine at home | % of homes | 1930 to 2008 | 79 |
| `adopt.dryer` | Clothes dryer at home | % of homes | 1950 to 2011 | 13 |
| `adopt.dishwasher` | Dishwasher at home | % of homes | 1922 to 2011 | 40 |
| `adopt.aircon` | Air conditioning at home | % of homes | 1957 to 2011 | 55 |
| `adopt.microwave` | Microwave oven at home | % of homes | 1975 to 2011 | 11 |
| `adopt.vacuum` | Vacuum cleaner at home | % of homes with power | 1922 to 1978 | 56 |
| `adopt.stove` | Modern cooking stove at home | % of homes | 1900 to 2011 | 108 |
| `adopt.electric_range` | Electric cooker at home | % of homes | 1933 to 1986 | 8 |
| `adopt.water_heater` | Electric water heater | % of homes | 1933 to 1986 | 7 |
| `adopt.iron` | Electric iron at home | % of homes with power | 1933 to 1970 | 3 |
| `adopt.computer` | Computer at home | % of homes | 1984 to 2016 | 33 |
| `adopt.prime` | Amazon Prime users | % of people | 2014 to 2018 | 5 |
| `adopt.podcast` | Ever listened to podcast | % of people over 12 | 2006 to 2015 | 10 |
| `adopt.mobile` | Mobile phone owners | % of adults | 1994 to 2026 | 29 |
| `adopt.smartphone` | Smartphone owners | % of adults | 2011 to 2026 | 13 |
| `adopt.internet` | People using the internet | % of people | 1990 to 2024 | 35 |
| `adopt.broadband` | Fast internet at home | % of adults | 2000 to 2026 | 23 |
| `adopt.dialup` | Dial-up internet at home | % of homes | 2000 to 2021 | 13 |
| `adopt.mobile_only` | Homes with only mobile phones | % of homes | 2005 to 2025 | 21 |
| `adopt.social` | Social media users | % of adults | 2005 to 2016 | 12 |
| `adopt.youtube` | YouTube users | % of adults | 2018 to 2026 | 7 |
| `adopt.facebook` | Facebook users | % of adults | 2012 to 2026 | 12 |
| `adopt.instagram` | Instagram users | % of adults | 2012 to 2026 | 12 |
| `adopt.pinterest` | Pinterest users | % of adults | 2012 to 2024 | 10 |
| `adopt.tiktok` | TikTok users | % of adults | 2021 to 2026 | 5 |
| `adopt.linkedin` | LinkedIn users | % of adults | 2012 to 2026 | 11 |
| `adopt.whatsapp` | WhatsApp users | % of adults | 2018 to 2026 | 7 |
| `adopt.snapchat` | Snapchat users | % of adults | 2018 to 2026 | 7 |
| `adopt.twitter` | Twitter (X) users | % of adults | 2012 to 2026 | 12 |
| `adopt.reddit` | Reddit users | % of adults | 2019 to 2026 | 6 |
| `adopt.tablet` | Tablet computer owners | % of adults | 2010 to 2016 | 7 |
| `adopt.ereader` | E-book reader owners | % of adults | 2009 to 2015 | 7 |
| `adopt.mp3` | Music player (iPod) owners | % of adults | 2005 to 2015 | 8 |
| `adopt.dvr` | Digital video recorder at home | % of homes with TV | 2013 to 2018 | 6 |
| `adopt.smart_tv` | Smart television at home | % of homes with TV | 2013 to 2018 | 6 |
| `adopt.streaming_box` | Streaming stick or box | % of homes with TV | 2014 to 2018 | 5 |
| `adopt.svod` | Paid online video subscription | % of homes with TV | 2013 to 2017 | 5 |
| `adopt.hdtv` | High-definition television at home | % of homes with TV | 2013 to 2017 | 5 |
| `adopt.console` | Game console at home | % of homes with TV | 2013 to 2018 | 5 |
| `adopt.wearable` | Smart watch or band users | % of adults | 2015 to 2025 | 6 |
| `adopt.smart_home` | Smart home device users | % of adults online | 2015 to 2025 | 6 |
| `adopt.smart_speaker` | Smart speaker owners | % of people over 12 | 2017 to 2026 | 10 |
| `adopt.chatgpt` | Ever used ChatGPT | % of adults | 2023 to 2026 | 4 |
| `adopt.ai_chatbot` | Ever used AI chatbot | % of adults | 2024 to 2026 | 2 |
| `adopt.ai_tools` | Adults using AI tools | % of adults 18 to 64 | 2024 to 2025 | 2 |
| `adopt.ai_work` | AI tools used at work | % of workers 18 to 64 | 2024 to 2025 | 2 |
| `adopt.cb_radio` | CB radio licences | licences per 100 homes | 1950 to 1983 | 34 |
| `adopt.payphone` | Pay phones in America | thousand phones | 1997 to 2009 | 13 |
| `adopt.videotex_uk` | Prestel screen service, Britain | thousand sets | 1979 to 1993 | 10 |
| `adopt.videotex_fr` | Minitel screens in France | thousand sets | 1983 to 2012 | 6 |
| `adopt.compuserve` | CompuServe online service subscribers | thousand people | 1980 to 1995 | 5 |
| `adopt.tv_3d` | 3D sets in television sales | % of sets sold | 2011 to 2012 | 2 |

`adopt_other`: `fridge2`, `washer2`, `cable_tv2`, `computer_any`, `computer_adults`, `internet_adults`, `internet_home`, `fast_wired`, `tablet_use`, `smart_tv_use`, `desktop_use`, `laptop_use`, `dvd_homes`, `mobile_subs`, `fixed_lines`, `broadband_lines`, `cb_radio_count`, `automatic_gears`, `power_steering`, `disk_brakes`, `radial_tires`, `electronic_ignition`, `container_ports`, `nox_controls`, `instant_bank`.

**Joins and repairs.**
* Landline: Our World in Data 1903 to 1919, census table HS-42 for 1920 to 2001, US health survey 2005 to 2025 (homes to 2018, then adults). 1970 to 1979 are out (lines were counted, not homes), so are 1981 to 1983 and 2002 to 2004.
* Radio: sets counted by the census divided by the number of homes. Television 1946 to 1949 worked out from sets; 2012 is Nielsen.
* Cable: share of all homes to 1964, then of homes with a television.
* Fridge and microwave stop in 2011 and social media in 2016, because later points in the source lie on a straight line or come from another survey.
* E-book readers: Pew's own counts, not the smooth tail that Our World in Data shows after 2014.
* Vacuum cleaner, iron and the second counts of fridge and washing machine count only homes with electric power.
* CB radio: licences read by eye from scanned census books, complete for 1950 to 1983.
* Fixed phone lines before 1975: only 1960, 1965 and 1970, because the source repeats one number between them.
* DVD 2005 is worked out from Nielsen's words "about 6 percent" more a year later.

**Thin.** Videotex is Britain (Prestel) and France (Minitel): for America only single numbers exist. 3D television has two points, and they are a share of sets sold. DVD has one point (1999) before 2005. Game consoles, video recorders on disk and high-definition television show only the top of their curves. AI tools have two to four points. Smart speakers for 2017 and 2021 to 2026 are quoted from a search service, because the Edison site did not open.

### Group 4: `energy`

**Rule.** Every source in the Our World in Data chart of world energy.

| id | name | unit | years | points |
|---|---|---|---|---|
| `energy.coal` | World energy from coal | terawatt-hours a year | 1800 to 2025 | 78 |
| `energy.oil` | World energy from oil | terawatt-hours a year | 1870 to 2025 | 71 |
| `energy.gas` | World energy from gas | terawatt-hours a year | 1890 to 2025 | 69 |
| `energy.nuclear` | World energy from nuclear | terawatt-hours a year | 1965 to 2025 | 61 |
| `energy.water` | World energy from water | terawatt-hours a year | 1890 to 2025 | 69 |
| `energy.wind` | World energy from wind | terawatt-hours a year | 1989 to 2025 | 37 |
| `energy.sun` | World energy from sun | terawatt-hours a year | 1989 to 2025 | 37 |
| `energy.wood` | World energy from wood | terawatt-hours a year | 1800 to 2015 | 23 |
| `energy.biofuel` | World energy from biofuel | terawatt-hours a year | 1965 to 2025 | 61 |
| `energy.other` | World energy, other renewables | terawatt-hours a year | 1965 to 2025 | 61 |

**Sources and gaps.** Vaclav Smil's book for one point every ten years to 1960, the Energy Institute for every year from 1965. The join between the two may hide a step of a few percent (oil perhaps a tenth). Nuclear is counted as heat, about three times its electricity; water, wind and sun as the electricity they make.

**Repairs.** Wood: only the ten-yearly points and 2015 are real. The source drew a line to the next point, which would leak the future, so the years between are out. Wind and sun start in 1989: before that the source counts no power stations in the United States, and the totals leap 8 and 26 times in one year.

### Group 5: `money`

**Rule.** The series the task names, nothing chosen by us, plus consumer prices to take out inflation.

| id | name | unit | years | points |
|---|---|---|---|---|
| `money.cape` | US share price measure (CAPE) | times ten-year average profit | 1881 to 2026 | 146 |
| `money.return` | Real yearly gain, US shares | % in the year | 1871 to 2025 | 155 |
| `money.bill3m` | US three-month interest rate | % a year | 1954 to 2026 | 73 |
| `money.bill3m.month` | US three-month interest rate, monthly | % a year | 1954 to 2026 | 875 |
| `money.bond10y` | US ten-year interest rate | % a year | 1954 to 2026 | 73 |
| `money.bond10y.month` | US ten-year interest rate, monthly | % a year | 1954 to 2026 | 875 |
| `money.recession.month` | US recession, by month | 1 is recession, 0 not | 1954 to 2026 | 875 |
| `money.recession.steps` | US recessions since 1854 | 1 is recession, 0 not | 1854 to 2020 | 70 |
| `money.recession.told` | Day a turn was announced | month of the turn, as year | 1980 to 2021 | 12 |
| `money.billionaires` | Dollar billionaires in the world | people | 1987 to 2026 | 40 |
| `money.billionwealth` | Wealth of all dollar billionaires | billion US dollars | 1987 to 2026 | 40 |
| `money.top1` | US wealth, top 1% | % of all wealth | 1913 to 2024 | 112 |
| `money.top1.fed` | US wealth, top 1%, Fed | % of all wealth | 1989 to 2026 | 38 |
| `money.prices` | US consumer prices | 1982 to 1984 is 100 | 1913 to 2026 | 114 |

**Notes.** `money.cape` is the price of US shares divided by their average profit over ten years, each January. `money.return` is price change plus dividends minus inflation, January to January, from Shiller's monthly averages. Billionaires: the counts for 1987 to 2000 and the wealth for 1987 to 2013 were read off the exact lines of a chart in Thomas Piketty's book (good to about 2 people and 4 billion dollars) and checked where both sources exist. From 1997 to 2000 Forbes counted fewer kinds of people, so the number falls while the wealth rises. The share of the top 1% has two counts that differ by two to seven points: the World Inequality Database (from 1913) and the Federal Reserve (from 1989).

### Group 6: `top`

**Rule.** Every company that was in the list in at least one year, with points only for the years in which it was there. So the losers are in, and nothing is chosen by today's fame. The note of every company starts with its trade and its country, always in the same form: `Trade: telephones. Country: Japan.`

* `top.world.*` (66 companies): the ten most valuable listed companies in the world, in billion US dollars. Lists found: middle of 1989, end of 1992, 30 September 1996 (first five only), 1997 and 1998, end of 1999, 31 March 2000 to 2005, end of 2006 to 2025, 21 December 2026. **No list was found for 1980 to 1988, 1990, 1991 and 1993 to 1995.** The day in the middle of 1989 is our reading of the source, which gives only the year.
* `top.usvalue.*`: the twenty most valuable companies of the S&P 500 (the 500 or so large US companies) at the end of 1989 to 2025 and on 18 December 2026; the ten most valuable at the end of 1980. It fills part of the hole before 1996. `top.usvalue.all` is the value of all of them, `top.usvalue.share10` the share of the ten largest.
* `top.usshare.*`: the ten largest as a share of the S&P 500 at the end of 1980, 1985 and so on to 2015. Kept because it is the only list found for 1985.
* `top.us.*`: the ten largest US companies by sales, every Fortune list from 1955 to 2025 except 2021. The year is that of the list; the sales are of the year before. Until 1994 Fortune counted only factories, mines and oil companies; shops, banks and telephone companies came in with the list of 1995.

**Repairs.** The world list for 2005 had lost its ninth company (Pfizer), put in by hand. Saudi Aramco was missing from the lists for 2019 to 2025 and was added from companiesmarketcap.com, and the last company of those lists was dropped. The 1999 list lacks NTT Docomo. In the 1992 list one bank had a plain slip and was left out. The 2021 list of sales is left out because it repeats old numbers; McKesson's figure in the 2023 list is that of the year after. A "world list of 1980" found on a broker's page was refused: it was partly guessed and did not fit the S&P's own numbers. What the notes say about renamed, merged and bankrupt companies is general knowledge, not looked up one by one.

### Group 7: `births`

**Rule.** The world, and every country that was among the twenty with most people in 1950 or in 2025: 26 countries (BGD BRA CHN COD DEU EGY ESP ETH FRA GBR IDN IND IRN ITA JPN MEX NGA PAK PHL POL RUS THA TUR UKR USA VNM). Their people are in group `state`; the world's are in `WLD.people`.

**Counts.** `XXX.births` (children a woman would have at that year's rates) and `XXX.life` (years a baby could expect to live at that year's death rates), 1950 to 2024: United Nations 2024, with the World Bank's change for 2024.

**Forecasts of the time.**

| made in | what is forecast | for whom |
|---|---|---|
| 1968, 1973, 1980 | people to 2000 | the world only |
| 1982 | people in 1985 and 2000 (the world also 1990, 1995 and to 2025); world length of life in 2025 | world, 24 countries (Germany East and West added up), the Soviet Union |
| 1984, 1998, 2002, 2017, 2019, 2022 | people to 2025 or 2050 | the world only |
| 1990 | people in 1995 and 2025; births and life 1990 to 1995 | world, 23 countries (not Germany), the Soviet Union (people only) |
| 2000 | people in 2001, 2015, 2050; births and life 2000 to 2005 | world and all 26 |
| 2010 | births and life to 2050 | world and all 26 |
| 2012 | people to 2050 | world and all 26; stands in for people in the 2010 edition |
| 2024 | people to 2050; births and life to 2100 | world and all 26 |

No forecast by country was found for 1968, 1973 and 1980. The notes say where the first figure of a forecast, one to five years ahead, was already more than 3% off, because a wrong start is not the same as a wrong forecast. Ethiopia's forecasts of 1982 and 1990 still count Eritrea.

**Repairs.** Nigeria's figure in one printed table had lost its first digit in the scan (61,930 for 161,930). Four rows of the 2000 table that the scan had shifted (the world, Mexico, Ethiopia, DR Congo) were placed by hand.

## 4. Checks

* Every file was tested by a program: years strictly rising, no empty field, no double id, names of at most five words.
* Every series was drawn and looked at by eye, and a program listed all leaps and all one-year spikes. This found the Canadian export figure of 1951 and the 1989 leap in wind and sun.
* A program looked for points that lie exactly on a straight or evenly rising line, the mark of filled-in years. What is left comes from rounding to whole numbers, and from the UN's smooth people counts.
* People, working age, births, life, investment, exports and dollars were compared with the World Bank as a second source. Working age never differs by more than 0.7 points. People differ by more than 1.5% in some years for 11 countries, at most 5.8% (Portugal 2023), probably because the UN and the World Bank treat migrants, refugees and overseas lands (France) in different ways. The world's length of life in 1960 is three years lower here than at the World Bank, which averages countries in another way; from 2007 on the two agree. The growth of output was compared too: that is how the bend in Maddison's years 1991 to 2010 came to light.
* Every world list of companies has ten names, except 1996 with five; every list of sales has ten.

The largest leaps that remain are real: wars and collapses (Ukraine 2022, Yugoslavia 1992, Nigeria 1967, Myanmar 2021, Venezuela 2016 to 2020), China's famine of 1959 to 1961, Bangladesh's war year of 1971 in length of life, Japan's births in 1966 (an unlucky year by the old calendar).

## 5. Refused, blocked or not used

* **Refused us or needs a paid or free account:** un.org, eia.gov (US energy office), bts.gov, fcc.gov speed reports, nap.nationalacademies.org, stacks.cdc.gov, multpl.com, Fortune's old archive, statista, the Census Bureau's data service, a few pages of Pew. We did not try to get around any refusal.
* **May not be passed on:** two Our World in Data charts (average battery price, AI test scores) and the Global Macro Database. Not used.
* **Searching the web was rationed.** The budget was shared by several helpers and ran out more than once, so the search for old company lists, DVD, videotex and 3D television stopped early. Those holes may be fillable.
* All data were read as web pages, PDF pages, or the CSV, text and JSON answers that public services give. No archive, program or spreadsheet was downloaded.

## 6. Thin spots, in short

1. World's ten most valuable companies: nothing before 1989, holes in 1990, 1991 and 1993 to 1995, five names in 1996.
2. Nuclear plant cost ends in 1996, computing per dollar in 2002; broadband has ten points from one person.
3. DVD before 2005, American videotex, 3D television, game consoles.
4. School only every five years, with leaps in some countries.
5. Investment and exports before 1970 rest on a second source moved to fit.
6. United Nations forecasts by country start only in 1982.
7. Billionaires before 2001 were read off a chart.

## 7. How it was built

The programs and the raw answers (`code/`, `raw/`, `out/`; hundreds of downloaded files) are not in this folder. The programs were: `build_state.py`, `build_tech.py`, `build_adopt.py`, `build_energy_money.py`, `build_top.py`, `build_births.py`, then `merge.py` and `readme.py`. Run each with `python3 -I`. All give the same file every time.
