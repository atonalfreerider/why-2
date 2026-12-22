# Shocks and moves: what is in `shocks.json` and `moves.json`

Gathered on 21 December 2026.

| file | rows | what | made to test |
|---|---|---|---|
| `shocks.json` | 22 | times since 1970 when a supply or a demand stopped, with five numbers for each and the effects that were measured | "what if this stops?" |
| `moves.json` | 1,419 | hostile and friendly moves of states toward each other, six pairs, in the order of time | tit for tat |

## 0. Five things to know first

1. **The rules came first.** I wrote them down before I gathered the rows. Where a rule changed on the way, A6 and B9 say so. I have run no forecast with these files, so no rule was bent to fit a result.
2. **Small effects are in on purpose.** In 8 of the 22 shocks the main effect shows no clear fall (it rose, or fell by less than 2%).
3. **In `moves.json` start with `stream` = `main`.** The other streams are long lists of routine steps. They would drown the rest.
4. **A deal of two sides has two rows.** They point at each other (`jointWith`). Count the deal once.
5. **Some fields know the ending.** A5 and B8 list them. A forecast must not see them.

Contents: A is about the shocks (A1 rule, A2 fields, A3 how effects were worked out, A4 the rows, A5 no peeking, A6 changed rules, A7 left out, A8 thin). B is about the moves (B1 what a move is, B2 one row, B3 fields, B4 streams, B5 answers, B6 lists read, B7 left out, B8 a fair test, B9 changed rules, B10 counts, B11 duty steps only counted, B12 checks, B13 thin). C says where the web stopped me, D how the files were made.

# Part A: `shocks.json`

## A1. The rule for choosing rows

An event is a row if all of this holds.

1. Since 1970 a named flow stopped or fell because of a sudden event. The flow is a supply, or the buying of one large group. The fall was at least about a tenth of what the world makes, or of what one nation gets or sells.
2. Each of the five inputs (`lost`, `months`, `stock`, `others`, `need`) can be given a number from a public source, or an estimate that says it is one.
3. At least one effect on output, trade, use or price was measured by a statistics office, a regulator, a firm in its accounts, or an official or reviewed study.
4. One row for one event and one chain of goods. If an event hit several chains, the chain with the most complete numbers is the row. The others are in `observed`.
5. If more than 22 events pass, those whose inputs rest least on known numbers go out. A script counts this. A tie goes against the row with fewer measured effects. The size of an effect never counts.

There were 24 candidates: the events named in the task that I was given. All passed rules 1 to 4. Rule 5 took out two (A7). 16 rows are stops of a supply, 6 are stops of buying.

**The greatest weakness.** These 24 are famous events, not a full list of every cut since 1970. A cut that nobody noticed does not become famous. So these rows make cuts look worse than they are on the whole. A test on them cannot say how often a cut does harm. It can say whether the engine tells the harmful ones from the harmless ones.

## A2. Fields

| field | meaning |
|---|---|
| `id`, `year`, `title` | name of the row. `year` is the year people remember it by |
| `date`, `dateExact` | the day the cut began. `dateExact` false: only the month is known, and the first of the month stands for it |
| `kind` | `supply` (somebody stopped selling or sending) or `demand` (somebody stopped buying) |
| `cut`, `seller`, `buyer`, `chain`, `zones` | what stopped, who sold, who bought, which goods, and the zone names of the app for seller and buyer |
| `lost`, `lostOf` | share of the named flow that stopped at the worst point, before others stepped in, from 0 to 1. `lostOf` names the flow |
| `months`, `lasting` | months until the flow was mostly back. `lasting` true: it never came back, or had not by the last source. Then `months` is the time measured so far, 60 at most |
| `stock` | months of normal use held in store at the start. For a stop of buying: unsold goods or orders in hand |
| `others` | `share` of the LOST part that others could replace, and in how many `months` |
| `need` | share of the buyer's output that needs the flow. For a stop of buying: share of the seller's output that went to this buyer. For oil and gas: share of all energy used |
| `observed` | list of measured effects. `change` is a share, minus means a fall. `after` is months from the start to the worst, `back` is months from the start until the old level was reached. `against` says what is compared with what. An empty `after` or `back` means no clear fall, a number for a whole year, not back yet, or not known: the `note` says which |
| `main`, `mainIs` | `main` marks the one effect to test against. `mainIs` says whose output it is: `buyer`, `seller`, or `near` (a wider total, since the buyer's own output is not published) |
| `price`, `priceOf` | highest price divided by the price before (13 rows have one). In three stops of buying it is the lowest price, so it is below 1 |
| `inputs` | for each of the five inputs: `value`, `basis`, `known`, `how`, and the source |
| `basis` | `measured` (counted by an office or a firm), `study`, `reported` (a source tells it without the count), `nature` (true by the nature of the thing: a seat on a plane cannot be stored), `estimate` (mine, `how` gives the reason) |
| `known` | `before`: the number was there before the cut and could have been found out then, even if my source is of a later day. `after`: it came about only later |
| `published` | how many of the five inputs are measured or reported |
| `circular`, `thin` | warnings on two rows |
| `source`, `url`, `read` | the main page of the row, and the day I read it |

## A3. How the effects were worked out

* American output is the Federal Reserve's monthly count of what factories, mines and power plants make. European output is Eurostat's. A script read the numbers and worked out every change.
* The change is the worst month against the month before the cut. For the slow stops of buying (phone gear 2001, homes 2006, oil rigs 2014) it is measured against the last high month. For the gas of 2022 it is measured against February, and the months are counted from March, because prices moved before the first pipe closed on 27 April.
* The worst month was looked for in the 24 months after the start, and in 48 months for the slow stops of buying and for plane makers after 2001. I chose these spans knowing how the slumps went. A tester can take other spans from the same public numbers.
* Where no clear fall shows, I compare the mean of several months, and `after` and `back` stay empty.
* All other effects are taken from the page in `url`.
* **The whole fall is not the work of the cut.** 1973, 1979, 2008, 2015 and 2022 had other causes too: dear loans, a bank crisis, cheap foreign steel, weak trade. The notes say where. So a fall in `observed` is the most that the cut can have done, not what it did.

## A4. The 22 rows

The five inputs. `~` marks an estimate of mine, `+` a flow that never came back or had not by the last source.

| id | the cut began | lost | of what | months | stock, months | others replaced | need |
|---|---|---|---|---|---|---|---|
| oil-1973 | 17 October 1973 | 7.5% | world oil output | 5 | 1.6 | ~10% in 3 months | 49% |
| oil-1979 | November 1978 | 7% | world oil output | 9 | 1.9 | 33% in 3 months | 50% |
| kobe-1995 | 17 January 1995 | 30% | Japan's container trade | 26 | ~0.5 | 93% in 12 months | ~15% |
| taiwan-1999 | 21 September 1999 | 12% | the world's memory chips | 0.33 | ~1 | ~5% in 1 month | 100% |
| telecom-2001 | February 2001 | 60% | what listed US phone firms spend on new equipment | 36+ | ~2 | ~10% in 12 months | ~60% |
| airtravel-2001 | 11 September 2001 | 33% | US air passengers | 31 | 0 | nothing | 100% |
| housing-2008 | February 2006 | 80% | new US homes started | 60+ | 5.2 | ~10% in 12 months | ~50% |
| rareearths-2010 | July 2010 | 40% | Rare earths that China let out (its own limit), at a time when it made about 97% of the world's | 18 | ~4 | 25% in 1 month | ~30% |
| japan-2011 | 11 March 2011 | 42% | Japan's output of car parts | 6.5 | ~0.3 | 60% in 4 months | 100% |
| thaifloods-2011 | 15 October 2011 | 25% | the world's hard disks | 6 | 2 | ~5% in 3 months | 100% |
| oilrigs-2015 | December 2014 | 68.2% | drilling of oil and gas wells in the United States | 60+ | ~3 | ~5% in 12 months | ~80% |
| pandemic-2020 | March 2020 | 96% | US air passengers at the worst point (the world lost 60% over the year) | 15 | 0 | nothing | 100% |
| huawei-2020 | 15 September 2020 | ~70% | the advanced chips Huawei used | 35.5 | 3.7 | ~20% in 12 months | 54% |
| carchips-2021 | February 2021 | 8.8% | chips for the world's cars, worked out from cars not built | 17 | ~1 | ~10% in 12 months | 100% |
| suez-2021 | 23 March 2021 | 12% | world goods trade | 0.2 | ~1 | ~5% in 0.5 months | ~30% |
| grain-2022 | 24 February 2022 | 8.9% | world wheat sold between countries (for maize it was 16%) | 5.2 | 3.6 | ~60% in 6 months | 19% |
| gas-2022 | 27 April 2022 | 31% | all gas used in the European Union | 54+ | 1.1 | 46% in 12 months | 25% |
| graphicscards-2022 | May 2022 | ~25% | graphics cards sold for games and mining | 60+ | 3.3 | ~nothing | 44% |
| redsea-2024 | 19 November 2023 | 8.4% | world goods trade (12% used this route and 70% of the ship tonnage left it) | 23+ | ~1 | 100% in 0.5 months | ~30% |
| fluids-2024 | 27 September 2024 | 60% | US hospital fluids | 4.6 | ~0.5 | ~40% in 2 months | ~50% |
| magnets-2025 | 4 April 2025 | 75% | magnets sold abroad by China, which makes over 90% of the world's | 7 | ~2 | ~5% in 12 months | 100% |
| hormuz-2026 | 28 February 2026 | 20% | world oil use | 8 | 3.1 | 50% in 3 months | 33.5% |

The main effect of each row, and the price.

| id | main effect | change | worst after | back after | whose | price against before |
|---|---|---|---|---|---|---|
| oil-1973 | Output of US factories, mines and power plants | -11.9% | 19 months | 38 months | buyer | 4 times |
| oil-1979 | Output of US factories, mines and power plants | -5.2% | 20 months | 25 months | buyer | 2.6 times |
| kobe-1995 | Output of Japan's factories and mines | -2.6% | 0 months | 2 months | buyer |  |
| taiwan-1999 | Personal computers sold in the world in the year | +21% |  |  | buyer | 3 times |
| telecom-2001 | Phone and network equipment made in the United States | -40.7% | 20 months | 64 months | seller |  |
| airtravel-2001 | Aircraft and parts made in the United States | -21.7% | 28 months | 59 months | seller | 0.9 times |
| housing-2008 | Building supplies made in the United States | -34% | 46 months | not back, or not known | seller | 0.7 times |
| rareearths-2010 | Cars and trucks made in the world in the year | +2.7% |  |  | buyer | 8 times |
| japan-2011 | Passenger cars made in Japan | -58.7% | 1 month | not back, or not known | buyer |  |
| thaifloods-2011 | Personal computers sold in the world | -1.4% | 2 months |  | buyer | 1.28 times |
| oilrigs-2015 | Machines for mines and oil fields made in the United States | -57.6% | 22 months | not back, or not known | seller | 0.44 times |
| pandemic-2020 | Aircraft and parts made in the United States | -30.6% | 1 month | 8 months | seller |  |
| huawei-2020 | Huawei's sales in the year | -28.6% | 15 months | not back, or not known | buyer |  |
| carchips-2021 | Cars and light trucks made in the United States | -28.6% | 7 months | 17 months | buyer | 1.3 times |
| suez-2021 | World goods trade in the month | +2.2% |  |  | near |  |
| grain-2022 | Wheat bought by Ethiopia from all sellers | +1% |  |  | buyer | 1.2 times |
| gas-2022 | Output of EU factories, mines and power plants | -3.2% | 22 months | 36 months | buyer | 2.4 times |
| graphicscards-2022 | Nvidia's sales of game cards in a quarter | -56.6% | 6 months | 36 months | seller |  |
| redsea-2024 | World goods trade in the month | +0.9% |  |  | near | 3.56 times |
| fluids-2024 | American sales of Baxter's fluids, pumps and tubes in the quarter | -8.5% | 3 months | not back, or not known | seller |  |
| magnets-2025 | Cars made in the European Union | +0.4% |  |  | buyer |  |
| hormuz-2026 | Output of EU factories, mines and power plants | +0.6% |  |  | near | 1.75 times |

In all, 68 effects are in `observed`. 12 of the 22 main effects are the buyer's own output, 7 the seller's, 3 a wider total.

## A5. No peeking: what a test may use

1. **`lost` and `months` are the question itself**: "what if this much stops for this long?" They were seen only later (`lost` could be known before in 7 rows, `months` in 1). A test may put them in as the question. It must not say that it foresaw them.
2. **`stock` and `need` could be known before the cut in all 22 rows.** `others` could be known before in 10. In the other 12 it was seen only later. (`need` for oil in 1973 is the share of that same year.)
3. **`observed`, `price`, `why`, `mainIs`, `note` and `lasting` know the ending.** They are the answer sheet.
4. **My estimates know the ending too.** 34 of the 110 inputs are estimates (13 `others`, 11 `stock`, 8 `need`, 2 `lost`). I am a language model, I made them, and I know how these events went. So run each test twice: once with the file as it is, once with one and the same plain value in place of every estimate of that kind (or without those rows). Report both.
5. **Cut off by `date`, not by `year`.** In 4 rows the cut began before the year that names it: oil-1979 in November 1978; housing-2008 in February 2006; oilrigs-2015 in December 2014; redsea-2024 on 19 November 2023.
6. **`carchips-2021` runs in a circle.** Its `lost` is worked out from the cars that were not built. It can test the timing, not the size.
7. **For "how hard does it hit the buyer?" use the rows with `mainIs` = `buyer`.** In a stop of buying the seller is hit.
8. The counts of output are today's versions. They were revised after the event.

## A6. Rules that changed on the way

One. While writing I added that an input that is true by the nature of the thing counts as known in rule 5. (A flight that nobody takes cannot be stored, so the stock is 0.) I checked the rule both ways: the same two events go out.

## A7. Left out

**Taken out by rule 5.** Both rows are complete and can be put back. They are in `predict/work/left_out.json`.

* `saline-2017` (Hurricane Maria stops small saline bags): lost 22% for 4 months. Small fluid bags sent to US hospitals, against the usual order: -50%; Sales of Baxter in the quarter: -2.5%. Inputs that rest on a published number: 2 of 5.
* `formula-2022` (Baby formula plant shuts in Michigan): lost 20% for 6 months. Formula found on US shop shelves (90% in stock before): -67%. Inputs that rest on a published number: 1 of 5.

**Known to me, but not worked out,** because the task did not name them and each needs five sourced numbers: American grain embargo 1980, Iran and Iraq at war 1980, Gulf war 1990, fire in a Japanese plant for chip resin 1993, fire at the brake maker Aisin 1997, fire in a Philips chip plant 2000, American West Coast ports 2002, hurricane Katrina 2005, ash cloud over Europe 2010, Russian ban on Western food 2014, ZTE cut off 2018, soybeans 2018, Japan's limits on chip chemicals for Korea 2019, attack on the Abqaiq oil plant 2019, Australian coal, wine and barley 2020, freeze in Texas 2021, Colonial oil pipe 2021, gallium 2023, Chinese ban on Japanese seafood 2023, the bridge of Baltimore 2024. I expect that some of them did little harm. They would make the list fairer, so they are the first thing to add.

**Second chains of a row:** neon from Ukraine 2022 (no row), masks and cars 2020 and quartz 2024 (in `observed`, or left out where nothing was measured).

## A8. What is thin

* **`others` is the weakest input.** It is an estimate in 13 of 22 rows: oil-1973, taiwan-1999, telecom-2001, housing-2008, thaifloods-2011, oilrigs-2015, huawei-2020, carchips-2021, suez-2021, grain-2022, graphicscards-2022, fluids-2024, magnets-2025.
* `stock` is an estimate in 11 rows: kobe-1995, taiwan-1999, telecom-2001, rareearths-2010, japan-2011, oilrigs-2015, carchips-2021, suez-2021, redsea-2024, fluids-2024, magnets-2025. Firms seldom tell how much they hold.
* `need` is an estimate in 8 rows: kobe-1995, telecom-2001, housing-2008, rareearths-2010, oilrigs-2015, suez-2021, redsea-2024, fluids-2024.
* `lost` is an estimate in 2 rows: huawei-2020, graphicscards-2022. Nobody has published how many graphics cards went to miners.
* `hormuz-2026`: the worst hit buyers are in Asia, and I found no monthly count of their output. Europe and the United States, which I could measure, are not the ones to look at.
* `fluids-2024`: no page that I could open counts what hospitals went without. The main effect is what the maker sold less of in that quarter, as counted, against the quarter before.
* `grain-2022`: the main effect is what one poor buyer, Ethiopia, bought. Prices rose everywhere, and that is where the harm was.
* World car counts and computer sales are read from lists on Wikipedia that name the trade body behind them.
* Facts of the American energy office and of the UN trade body come second hand, from this project's own research file, because their pages refuse automatic readers. They are marked in `source`.

# Part B: `moves.json`

## B1. What a move is

A move is an official act of one side (a government, a regulator, a law once signed) or a deal of both. It puts a cost on the other side (`hostile`) or takes one off (`friendly`). Threats, plans, talks and speeches are not moves. The word in `means` says what kind of move it is.

| `means` | in plain words | hostile | friendly |
|---|---|---|---|
| tariff | a tax on goods from the other state | 79 | 42 |
| trade-remedy duty | an extra tax on one kind of goods that are said to be sold too cheaply or with state aid | 170 | 26 |
| export control | goods, know-how or data may leave only with a permit, or not at all | 55 | 16 |
| listing | firms go on (or come off) an official list that makes dealing with them hard or forbidden. American lists: export list, unverified list, army users, firms tied to the Chinese army, forced labour. Chinese lists: punished firms, firms that get no goods an army could use | 97 | 27 |
| sanction | persons or firms are cut off: money frozen, dealings or entry forbidden. Also a law or rule that allows this, and its end | 280 | 19 |
| import ban | goods or gear of the other side may not come in | 42 | 10 |
| import limit | fewer may come in, only under harder rules, or not to offices of the state. Also flights, port fees and phone services. Friendly: such a limit is eased | 44 | 21 |
| investment limit | money may not go in or out, a firm must be sold, a licence is taken away | 36 | 3 |
| exemption | goods or firms are let off a tariff or a rule that stays in force for the rest |  | 113 |
| truce | an act is put on hold |  | 29 |
| deal | both sides agree on something, or one side stops work on such a deal (hostile) | 2 | 84 |
| probe | a formal inquiry that can end in a tax or a ban | 33 | 1 |
| tax | a tax or a lost tax gift that hits the other side but is no tariff | 6 |  |
| visa | entry of people made easier or harder | 28 | 20 |
| diplomatic penalty | consulate closed, diplomats or reporters sent home, talks broken off, games shunned, a warning not to travel | 57 |  |
| diplomatic | ties mended: arrested people swapped, limits on lawmakers lifted |  | 7 |
| arms sale | American arms sold or given to Taiwan | 33 |  |
| arms step | older pair: arms built, placed or tested, or taken away, or a promise to hold back | 23 | 20 |
| arms treaty | older pair: a signed accord on arms |  | 44 |
| war step | older pair: an army sent in or taken home, a plane shot down, a ship rammed | 5 | 2 |

A row may name two or three kinds, so the columns add up to more than the rows.

## B2. One row

* One row for one side, one day, one direction (hostile or friendly) and one stream. Acts of the same day are put together, and their sizes and counts are added up (sizes only if they cover different goods). Two acts of one day stay apart if they answer different moves.
* `date` is the day on which the act was officially told or signed. If it came into force later, that day is in `inForce`. For the American export lists it is the first of three days: told, in force, printed. For other American notices it is the day of print unless an earlier official day is known.
* An act told on one day and in force on a later one is one row, on the first of the two days. A new official act that only carries out an earlier one is a row of its own, marked `carriesOut`.
* `EU27` means acts of the bodies of the European Union. An act of a single member is a row only where the other side answered with an act of its own. These 18 rows carry `member`: Lithuania 2021 to 2023, the Netherlands and the chip maker Nexperia 2025, the internet taxes of France, Austria, Italy and Spain, German drug prices 2026, France and Germany on Hong Kong 2020.

## B3. Fields

| field | meaning |
|---|---|
| `id` | pair, day, side, `h` or `f`, and mostly a short ending for the stream. Read the stream from `stream`, not from the id |
| `pair`, `date`, `by`, `kind`, `what` | who and what. `by` is the side that acted |
| `means` | see B1 |
| `size`, `sizeUnit` | goods covered, or worth of the arms, in billions of dollars or euros. Known for 130 rows, else empty |
| `count` | number of firms, persons or bodies hit, where the act names them |
| `answers`, `wording` | id of the move that this one answers by its own official words, and what those words say, told in mine. `wording` without `answers`: it answers something that is no row (26 rows) |
| `answersLoose` | the official words point at a group of acts, or at none by name. The id is my best guess (15 rows) |
| `jointWith` | the other side's row of the same deal (156 rows, 78 deals) |
| `carriesOut` | this act only does what an earlier act or deal had already settled (104 rows). `partCarriesOut`: a part of it does (4) |
| `stream` | see B4 |
| `general` | the act hits all states alike, not only this one (124 rows). `partGeneral`: a part of it does (5) |
| `informal` | the acting state never announced it, but the other government, the firms or the press did (12 rows) |
| `approx` | the day is not sure (68 rows) |
| `court` | a court undid the act, not the government (2 rows) |
| `member` | see B2 |
| `inForce`, `note` | the day it took effect, and remarks. Both may know the future |
| `source`, `url`, `more` | where I read it. `more` holds further links |

## B4. Streams

| `stream` | rows | what is in it |
|---|---|---|
| `main` | 963 | the quarrel itself |
| `third country` | 226 | the reason given is what a firm or state did with or in a third state: Iran, Russia, North Korea, Venezuela, Cuba, Nicaragua, drugs, crime gangs abroad. For American sanctions, only names with an address or passport of China or Hong Kong count |
| `routine` | 178 | final duties (or their early whole end) from ordinary cases on goods sold too cheaply or with state aid |
| `arms sales` | 52 | American arms for Taiwan (33), and the Chinese acts that answer them (19) |

An answer goes into the stream of the act that it answers.

Some duty cases sit in `main`, because they were tied to the quarrel by the state itself or were very large. This is my judgement, so here they all are: sorghum 2018 and analog chips 2025 (China on the United States), barley and wine (China on Australia), brandy, pork and dairy (China on the EU), electric cars, hybrid cars and the end of the solar duties (EU on China), a chip gas (China on Japan). Also in `main`: the American ban on the phone maker ZTE of April 2018. Its reason was old sales to Iran and North Korea, but it became part of the trade talks.

## B5. Which move answers which

`answers` is set only when the act's own official text, or the state's spokesman, names the other act or clearly describes it. My own guess is never enough. If the text says only that the other side did such a thing "in recent days", the newest act of that kind counts, if it is at most 14 days old and the only one in those days. If the words are looser, the link goes into `answersLoose`.

For the older pair there are few such texts. There the link rests on what the page in `url` says the government gave as its reason.

| pair | answers | of which by | middle number of days | longest | within 7 days | within 30 days |
|---|---|---|---|---|---|---|
| United States and China | 68 | China 61, United States 7 | 5 | 180 | 39 | 63 |
| United States and European Union | 11 | European Union 9, United States 2 | 53 | 352 | 1 | 5 |
| China and European Union | 9 | China 8, European Union 1 | 9 | 100 | 4 | 7 |
| China and Australia | 1 | China 1 | 19 | 19 | 0 | 1 |
| China and Japan | 0 | | | | | |
| United States and Soviet Union | 16 | Soviet Union 8, United States 8 | 10.5 | 1,371 | 7 | 12 |

**Most moves get no official answer.** Of the hostile acts in `main` and `arms sales`: American ones toward China 54 of 291, Chinese ones toward the United States 4 of 98, American ones toward the EU 4 of 35, EU ones toward China 5 of 24. China says far more often than the others what it is answering. So a low number for the others may mean silence, not patience. A test of tit for tat should look at the order in time as well, not at `answers` alone.

## B6. Whole lists that were read

Famous moves are easy to find. To make the base rate fair (how often each kind of move happens anyway) I read whole lists and took every act of a written kind.

| list | how much of it |
|---|---|
| American export lists (Federal Register, the state's daily paper) | every rule since 2018 that adds or takes off a body in China, and the full text of about 160 rules on export control |
| American trade office | all 203 notices on the tariffs on China: openings, exemptions, longer times, ends |
| Papers of the American president | all 797 since 2018 by title, up to 17 December 2026 |
| 25 American offices | the titles of 4,840 notices |
| American duties on cheap or aided goods | every final order on China and on EU states (from 2,785 and 1,508 notices) |
| American sanctions | the Treasury's own list of changes, day by day, from 2018 to 10 April 2026, then every printed notice |
| American arms for Taiwan | all 47 official notices printed since 2018, and the list on Wikipedia |
| China's Finance Ministry | every notice on tariffs since 2018 |
| China's export control office | every notice since 2018 |
| China's Commerce Ministry | 649 notes and answers of its spokesmen since 2018 by title, 366 of them read |
| China's office for duties on cheap or aided goods | every notice since 2018 on the United States, the EU, Japan and Australia |
| China's Foreign Ministry | 2,122 press conferences from 12 December 2017 to 21 December 2026, its statements, and all its orders on sanctions |
| European Commission | 711 of the 721 items of its trade news (few are from before 2020), its press notes and the legal texts |
| Timelines | Peterson Institute 2017 to 2024 (99 headings) and 2025 to 2026 (178 entries), four timelines of China Briefing, Wikipedia |
| This project's own record | `power.json` "paths" and the events in `global.json` |
| Older pair | papers of the State Department, the timelines of the Federation of American Scientists on two rounds of arms talks, presidential libraries, UN treaty texts, newspapers of the time, the Arms Control Association, Wikipedia's timeline of the Cold War |

Acts that hit all states alike are rows only if a timeline of the pair, or this project's own record, treats them as aimed at the other side. Since 2025 it is enough that the Peterson timeline names them as a change of a tariff or control in force. Every notice of China's export control office is a row, whoever it hits.

Where the rows come from, by first source: Federal Register 482; China's Foreign Ministry 166; American Treasury, sanctions lists 158; Wikipedia 110; China's office for duties 73; EU trade news 53; China Briefing 48; European Commission, press notes 48; China's Finance Ministry 45; China's Commerce Ministry 44; China's export control office 38; Peterson Institute 26; American state papers 19; EU law library 17; others 92. In all the rows name 1,510 different pages.

## B7. What was left out

These came close. They are named so that you can disagree.

* **Threats, plans and drafts:** China's tariff lists of April and August 2018 (rows only when they came into force) and its plan of 31 May 2019 for a list of punished firms; the American memo of 22 March 2018, the investment memo of February 2025, the farm land plan of July 2025, the vote on telecom firms of 30 April 2026, the threat of 27 July 2026 against Chinese AI firms, the tariff plans of 24 August, 25 November and 3 December 2026; the threat of tariffs over Greenland in January 2026 and its end; the word of 13 September 2026 that the tariff on Irish whiskey will go (no order found); EU notices of coming car duties (March and June 2024), its cyber law plan of January 2026 and its package of 9 December 2026; bills not signed by 21 December 2026.
* **A list put out and taken back the same day:** firms tied to the Chinese army, 13 February 2026.
* **Words:** talks, visits, cancelled meetings, joint statements on climate or peace, words on Taiwan taken off a web page, accords that only promise joint work (science, health, oceans).
* **Secret acts:** such as the American war plan of 25 July 1980.
* **Reports by unnamed people:** such as permits for Huawei's car chips (August 2021), leave to sell the H200 chip (January 2026), the share of chip sales for the state (August 2025), the stop of Australian coal at one Chinese port (February 2019; the ministry spoke only of checks), the stop of Japanese films and concerts (late 2025).
* **Courts, police and fines on single firms or persons:** the American "China Initiative" of 2018 to 2022, the arrest and release of a Huawei manager, orders to register as a foreign agent, fines on TikTok, AliExpress and Shein, all competition cases (also the Qualcomm and NXP merger of July 2018), the telecom probe of March 2025.
* **Paper that changes nothing much:** yearly renewals of emergencies, corrections of text, changes of address on a sanctions list, relief for bodies that write technical standards, advice to firms, later changes to an arms sale that had been told before (7 notices), China's yearly list of low import tariffs.
* **Complaints and rulings at the World Trade Organization:** all.
* **Health rules for travellers:** all. But a visa stop that answers one is a row (China on Japan, January 2023).
* **Travel advice:** only a row where a state tells its people to stay away, and not because of a sickness (China on Australia, June 2020; China on Japan, November 2025).
* **Laws that mostly state a view:** American laws on Taiwan, Tibet, Asia and the origin of the virus; yearly defence laws, unless a timeline names a measure in them.
* **Small steps on persons:** single diplomats sent home, entry bans on single scholars or business people.
* **EU rules for all states that no timeline of the pair names:** limits on steel, checks on foreign buyers (2019), state buying (2022), state aid of foreign firms (2022), pressure by other states (2023), goods from forced labour (2024).
* **American rules for all states with no tariff yet:** the orders on wind turbines, robots, aircraft, minerals and the power grid of 2026, the beef quota, and the longer tariffs on solar panels and washing machines.
* **Acts of single EU states without a Chinese or American answer:** Dutch limits on chip tools (2023 to 2025), Dutch order to close Chinese police offices (2022), Swedish ban on Huawei (2020), German rules for telecom gear and two chip makers (2022), Italian orders on 5G, Pirelli and DeepSeek, Italy's leaving of the Belt and Road plan (2023), the French law on fast fashion (2026).
* **Small farm permits for single EU states:** nine, from 2019 to 2025. Rows only when they cover many states.
* **Arms help for Taiwan without a public paper:** 80 million dollars in August 2023, and old aid set free in February 2025.
* **The EU's 22nd round of sanctions over Russia, 17 December 2026:** its official text names no firm in China.
* **Starts, first findings, checks and renewals of ordinary duty cases:** only counted, see B11.

## B8. How to run a fair test

1. For a forecast made on day T use only rows with `date` up to T.
2. `note` and `inForce` may speak of later days. Never use them as inputs. For the move that you want to forecast hide everything but its `date` and `pair`.
3. Count a deal of both sides once. It is no answer of one side to the other.
4. Run the test on `main` with and without the rows that carry out an earlier act (`carriesOut`) and with and without `general`. Report all versions.
5. Compare with the base rate. If four of five moves of a side are hostile anyway, "hostile follows hostile" proves nothing yet. The question is whether a hostile move becomes MORE likely after a hostile move of the other side than it is after a friendly one, or after none.
6. "Who moves next, and how?" and "does an answer come within 30 days?" are two tests. Say which one you run.
7. The six pairs are not six separate proofs. The same government acts in several of them, often on the same day.
8. The older pair can serve to fit a rule that is then tested on the new pairs. But it is a gathered list, not a whole official one, so its base rate leans toward known events.

This gives the turns of one pair:

```python
import json
M=json.load(open('moves.json'))
def turns(pair,stream='main',steps=False):
    out=[]; seen=set()
    for m in M:                                   # in order of time within each pair
        if m['pair']!=pair or m['stream']!=stream or m.get('court'): continue
        if m.get('carriesOut') and not steps: continue
        if m.get('jointWith') in seen: continue   # a deal of both sides counts once
        seen.add(m['id'])
        out.append((m['date'],'both' if m.get('jointWith') else m['by'],m['kind'],m['id']))
    return out
```

| pair | turns | with the steps that carry out an earlier act |
|---|---|---|
| USA-CHN | 483 | 540 |
| USA-EU27 | 72 | 88 |
| CHN-EU27 | 58 | 70 |
| CHN-AUS | 36 | 43 |
| CHN-JPN | 24 | 26 |
| USA-SUN | 111 | 116 |

## B9. Rules that changed on the way

All changes were made while gathering, before any test.

* Arms for Taiwan were left out at first. But 19 Chinese acts answer them or name them as the reason, so they got a stream of their own. On the last day I read the official printed notices of these sales and three papers of the president on gifts of arms. That gave four rows more.
* The rule on "in recent days" with its 14 days (B5) was added on the same day. It turned five loose links into answers.
* At the very end I read all rows of `main` once more, kind by kind, so that the same kind of act has the same word everywhere. 56 rows got another word in `means`. The American exit from the Iran deal in 2018 and the EU law against it moved from `main` to `third country`, where the rule puts them.
* China's tariff cuts of 2018 for all states were left out at first. They are in, since this project's own record counts them.
* The American leave to buy oil from Iran (November 2018) and its end (April 2019) became rows of the `third country` stream.
* Deals of both sides were first a move and an answer. Now they are two rows that point at each other.
* Every notice of China's export control office counts, also those for all states.
* The rule on travel advice, and the rule on a visa stop that answers a health rule (both in B7), were written when the cases came up.

## B10. How many

| pair | side | hostile: main | third country | routine | arms | friendly: main | third country | routine | all |
|---|---|---|---|---|---|---|---|---|---|
| United States and China | United States | 258 | 193 | 55 | 33 | 154 | 10 | 15 | 718 |
| United States and China | China | 79 | 2 | 18 | 19 | 66 |  | 2 | 186 |
| United States and European Union | United States | 35 | 3 | 13 |  | 33 | 1 | 2 | 87 |
| United States and European Union | European Union | 8 | 1 | 2 |  | 25 |  |  | 36 |
| China and European Union | China | 21 | 2 | 7 |  | 21 | 1 | 1 | 53 |
| China and European Union | European Union | 24 | 10 | 50 |  | 10 | 2 |  | 96 |
| China and Australia | China | 20 |  |  |  | 13 |  |  | 33 |
| China and Australia | Australia | 10 |  |  |  | 3 |  |  | 13 |
| China and Japan | China | 13 |  | 11 |  | 8 |  | 2 | 34 |
| China and Japan | Japan | 5 | 1 |  |  | 2 |  |  | 8 |
| United States and Soviet Union | United States | 31 |  |  |  | 53 |  |  | 84 |
| United States and Soviet Union | Soviet Union | 20 |  |  |  | 51 |  |  | 71 |

| pair | rows | in `main` | first day | last day |
|---|---|---|---|---|
| United States and China | 904 | 557 | 4 January 2018 | 18 December 2026 |
| United States and European Union | 123 | 101 | 23 January 2018 | 13 August 2026 |
| China and European Union | 149 | 76 | 9 February 2018 | 17 December 2026 |
| China and Australia | 46 | 46 | 1 February 2018 | 1 December 2026 |
| China and Japan | 42 | 28 | 19 March 2018 | 1 December 2026 |
| United States and Soviet Union | 155 | 155 | 1 May 1960 | 12 December 1990 |

Rows in `main` by year, United States and China (hostile / friendly):

| 2018 | 2019 | 2020 | 2021 | 2022 | 2023 | 2024 | 2025 | 2026 |
|---|---|---|---|---|---|---|---|---|
| 19 / 17 | 22 / 40 | 73 / 54 | 37 / 11 | 24 / 12 | 24 / 18 | 47 / 13 | 59 / 35 | 32 / 20 |

American friendly moves look many because each new round of exemptions, and each firm taken off a list, is a row. Look at `means` before you call a year friendly.

## B11. Duty steps that are only counted

A case on goods that are said to be sold too cheaply or with state aid goes through many steps: start, first finding, final finding, order, yearly checks, a check after five years. Only the final duty (or an early whole end) is a row. The other steps are counted here by the title of the notice, 2018 to December 2026.

| who on whom | starts of new cases | starts by year | first findings | final findings | checks and renewals |
|---|---|---|---|---|---|
| United States on China | 39 | 2018: 6, 2019: 6, 2020: 6, 2021: 4, 2023: 2, 2024: 2, 2025: 6, 2026: 7 | 48 | 126 | 1,386 |
| United States on EU states | 4 | 2018: 1, 2020: 1, 2023: 1, 2024: 1 | 7 | 45 | 294 |
| China on the United States | 20 | 2018: 3, 2019: 5, 2020: 6, 2023: 1, 2024: 1, 2025: 4 | 17 | 17 | 69 |
| China on the EU | 11 | 2018: 2, 2019: 2, 2024: 4, 2026: 3 | 9 | 9 | 42 |
| China on Japan | 11 | 2018: 4, 2019: 3, 2024: 2, 2026: 2 | 10 | 10 | 50 |
| China on Australia | 4 | 2018: 2, 2020: 2 | 2 | 4 | 4 |
| EU on China, as China's ministry told it | 54 | 2018: 5, 2019: 13, 2020: 15, 2021: 6, 2022: 1, 2023: 4, 2024: 2, 2026: 8 | not counted | not counted | 9 |

810 of the American notices on China and 1,124 on the EU do not name the state in the title. They are not in the table, so the American numbers are too low. China's ministry says that the EU opened 28 cases against China from 2025 to 3 October 2026, far more than the titles show.

## B12. Checks, and what each one found

| check | found |
|---|---|
| Every link inside the file leads to a row, every answer is later than what it answers or on the same day, every deal points both ways | no fault |
| Same act under two days: 123 pairs of like-worded rows less than 75 days apart | all are different acts |
| Every Federal Register notice named exists | yes. 14 rows, and nearly all rows on arms for Taiwan, lie well before the day of print, because an earlier official day is known |
| Titles of 4,840 American notices, 797 papers of the president, the Peterson timeline of 2025 and 2026, 649 Chinese notes | about 65 missing acts, now in |
| All Chinese press conferences, read once for each pair and again for deals and easing | about a dozen missing acts, now in |
| 66 press conferences that my script had skipped because of how they write the day | no missing act |
| Questions at press conferences that tell of an act in unusual words | one missing act (the Commission and Huawei, 15 June 2023), now in |
| Four timelines of China Briefing entry by entry, all notices of the American trade office and of China's control office | about 25 missing acts, now in |
| Peterson timeline of 2017 to 2024 | every official act has a row, except those left out by rule |
| This project's own record | every move has a row, except the threat over Greenland and its end |
| The official list of arms sales to Taiwan against the one on Wikipedia | all 27 days that both name agree. Wikipedia lacks two days of late 2024. Now in |
| Sanctions of 2026 whose names are printed as pictures | numbers agree with those that the American side or reporters gave for 11 May (4) and 8 May (3). For 10 June I found 8 and a reporter said nine |

## B13. What is thin

* **The missing acts that the checks still found.** The last reading, on the last day, still gave a few. So more are missing, most likely small friendly steps, acts of single offices, and Chinese acts that were never announced.
* **China's unannounced acts.** Only 12 rows are `informal`. Goods held up at a port without a word are the kind of move that is hardest to see. Australian coal, lobsters and cotton in 2020 are examples.
* **Friendly moves are easier to miss than hostile ones,** because timelines and reporters seldom name them.
* **Japan's own duties and Australia's final duties on Chinese goods** are not in. China and Japan has only 6 hostile Japanese rows.
* **EU duties on Chinese goods before 2021** are in only as far as China's ministry reported them. Truck tyres 2018, electric bicycles 2019, a fertiliser 2019, and a plastic and a steel of 2020 are missing. China and the EU before 2020 is thin on the whole.
* **Numbers of Chinese firms in the EU's 17th and 20th rounds over Russia** are not known to me.
* **American sanctions after 10 April 2026** come from printed notices, many with names as pictures. Notices of mid December 2026 were not yet printed.
* **About half of the EU duty notices do not say** whether the duty is a first or a final one. I counted them as final.
* **American customs orders on forced labour of August 2020, and later ends of such orders; the American tax advice of 29 December 2022 on leased electric cars; farm permits given by China and the EU** are not listed as fully as the rest.
* **About 35 ordinary working days have no press conference page** that I could find. The other gaps are holidays and the two weeks of August.
* **The day of an act is not sure in 68 rows** (`approx`).
* **`size` is known for only 130 rows.** It adds up goods of very different kinds, and arms next to trade. Do not add it up across streams.
* **The older pair is a gathered list.** It has 155 rows and leans toward events that history books keep.
* **What counts as hostile is seen from the acting state's own words and the common view.** A limit on chips is hostile here even when its maker calls it a safety rule.

# Part C: where the web stopped me

* **Web search was cut off for a long part of the work.** All helpers of this task shared one allowance of 200 searches, and it ran out. Later I made 34 more searches. In between I worked from lists and pages whose addresses I knew. So facts that only a search would have found are the likeliest to be missing.
* **Some sites refuse automatic readers. I went round none of them:** the American offices for energy, labour, transport numbers, trade, audits and stock markets, Congress, the telecom regulator's own site, the arms sales agency, the International Energy Agency, the International Monetary Fund, the OECD, the UN trade body and the UN library, the Council of the EU and the EU's law library, Reuters and some other newspapers, two archives of presidential papers. Where a search had shown the text of an EU law, its address is given as the source.
* The Treasury's day pages stopped opening for days after 10 April 2026. See B13.
* The English pages of China's Commerce Ministry gave no answer, so I read the Chinese ones. All summaries are my own words.

# Part D: how the files were made

Both files are written by Python scripts from typed rows and saved official lists. The scripts and the saved pages are in `predict/work/`, a folder for temporary work: `scripts/build_shocks.py`, `scripts/build_moves.py`, `scripts/validate.py`, `scripts/counts.py`, and `scripts/readme.py`, which counts the numbers in this text. The two JSON files stand on their own without that folder. Nothing in the project's own folder was changed. All pages were read by 21 December 2026.
