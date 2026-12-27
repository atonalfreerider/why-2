# What was done differently from the plan

*Made by [changes.py](changes.py) from the cases themselves; the plan, the programs and the questions are locked and unchanged.*

## For all

- **Two of the 41 clocks do not run: `wars` and `powers`.** Their data (Correlates of War) may be used by nobody who has not agreed to its terms: no commercial use, no passing on, permission to be asked for any other use. Downloading counts as agreeing. A helper downloaded them before anybody had asked the owner. Until the owner has decided, nothing from them is used or printed here. *(27 December 2026, 11:42, before the full run)*
- **Q5 is counted on 39 clocks and stands if I named the winner in at least 26.** The plan says 27 of 41, the sum of my sureness. Without the two the sum is 26.3. Both missing clocks belong to those in which the makers' first runs had shown the winner I had named, so leaving them out does not help me. *(27 December 2026, 11:42, before the full run)*
- **No case is touched any more after its second reader, whatever the full run shows.** The makers and the second readers had seen the score of their own case while they mended data. What was mended after a score had been seen is marked below. Three offers to change a case were turned down for that reason: six more price curves in `learning` (the law I named would win less clearly), the records alone instead of the monthly stair in `thinking` (the law I named would win), another reading of the two halves in `amino` (the law I named would win). *(27 December 2026, 11:42, before the full run)*

## After the score of the case had been seen

**Looking back along the light** (`sky-warmth`)

- the cloud PKS1232+0815 fell out: a first version kept its 10 K of 2000, but the last corrected reading is only 'below 9.4 K' *Why:* found in the check: the rule above was not followed. The ratio was 0.07 before and is 0.07 after

**Halley's comet, run backward** (`comet`)

- x counts from the passage itself, 9.459 February 1986, as the plan says. A first version counted from 8.474 February: that is the day in the ellipse of January 1968 (the epoch of JPL's solution 75), before the planets had pulled for 18 years more *Why:* found in the check; the miss of 'gravity' stays the same, those of the guesses change by about 1 day of 1,200 to 1,500

**The harbour of San Francisco** (`tides`)

- the simple guesses see the line from its first hour (one to two years), not only the last 365 days as the plan says *Why:* clock.py cuts a line only at the clock. Found by the second reader and left so: with 365 days the usual level would miss 0.468 and not 0.469 m, and 'it stays' would still be the best of them

**Twelve towns** (`weather`)

- Kimberley instead of East London, which was the African town at first *Why:* a fault in the source, found by the second reader: from July 2001 on GHCN-Daily gives East London the numbers of Gough Island in the South Atlantic (every daily mean of 2003 and 2010 is the same), 6 K colder; its later clocks stood in one place and remembered another. Kimberley is the next town of the African mainland with 90 of 100 days. fades-back went from 0.84 to 0.81, the usual for the date from 0.94 to 0.90; who won did not change

**Ice ages** (`ice-ages`)

- 20 points before 1,500 thousand years ago keep their half thousands (1,502.5 and so on); they had been cut to whole thousands *Why:* a fault of programming, found by the second reader; no mean miss moved by more than 0.0001

**Influenza in a school, 1978** (`flu-school`)

- the epidemic is fitted anew: g may go down to nought, and the search ends at the least miss *Why:* before, g was held above 0.05 a day, a limit the plan does not name, and the search stopped short of the least miss. On days 4 and 5 this decided the forecast and helped the law: 0.71 of the best simple guess before, 0.77 after

**Measles in England, 1944 to 1966** (`measles`)

- 1950 is put right: the week of 18 March from 1,723 to 7,165, then all 52 weeks times 0.78, so that they add up to the official count *Why:* the source has 465,795 cases in 1950, gov.uk 367,725; all other years lie within 7 of 100 of the official count. In 1950 the file stands about 1.55 times as high as the sum over 954 towns, week for week, in the other years 1.15 to 1.37 times; on 18 March 0.37 times (19 steps of the drawing for 79). Decided on this evidence before its effect was worked out. The effect: births-and-school misses by 0.449 (before 0.476) and passes two-years-ago (0.458, as before)

**Lynx in Canada, 1821 to 1934** (`lynx`)

- 1867 is 4245, as the paper prints it, and not 4254 as in the R data set. *Why:* Two figures were turned round in the copy; the total of the paper's row agrees with 4245. The other 113 years are the same in both.

**Beaks after the drought** (`finches`)

- for all-of-it the lead S is read off the bars of figure 2; before, it was the foretold value divided by 0.855 for every trait *Why:* found by a second helper: S is printed, and the caption of figure 3 says which bars were used. Foretold over lead is 0.65 to 0.67 for scandens and 0.8 to 1.1 for fortis, so one share for all was wrong. breeder against all-of-it goes from 0.96 to 0.88, the winner stays

**Kinds of animals in the sea** (`sea-life`)

- seven old ages that stand upside down in the package's table are turned round: 2,426 genera get their whole range, 999 of them are counted for the first time (thirteen stages change; Stage 3 of the Cambrian has 953 genera, not 249) *Why:* found by a second helper, and reported to the package by others (issue 4 of its repository): oldest and youngest stage were exchanged, so these ranges had no length. stays won before and after; last-pace went from 1.50 to 1.42, limit 1.57 to 1.59, doubling 2.10 to 1.98, feeds-itself 2.11 to 2.66

**Who dies out** (`genera`)

- the database's mark 'living' is not believed for ammonoids and trilobites, nor for a genus not found for 150 million years. Of the 1,500 drawn this ends Rostricellula and Hercotrema at -426.7 and Baculites at -56, with their youngest finds *Why:* found by a second helper: Sepkoski's compendium lets Rostricellula end in the Silurian and Baculites in the Cretaceous; here they lived on through every clock. by-age went from 0.93 to 0.94, by-spread from 0.97 to 0.98, the winner stays

**Fields move into Europe** (`farming`)

- Mended by the second reader: the first version took the raw radiocarbon ages (column J of the table) for calibrated ones. Now the calibrated ages (column L) are used; most sites become 700 to 1,000 years older, the oldest up to 1,900. *Why:* The plan's t is the calendar year. A fault of data, not of a law; the first score (won by last-pace) came from the wrong time scale.
- The 30 Arabian rows are left out; what remains are the 735 sites of the paper's own analysis. *Why:* Their 'calibrated' age in the table is the raw age plus 1950, to the year: there is no calendar date for them. With them, dated wrongly or by the table's other rows, the order of the laws stays the same (wave 0.94 to 0.96 of the best simple guess).
- The line is carried on to the year -3000 at its last value. *Why:* The plan asks for it (-5000 and 2,000 years on). All sites are dated by -3190, so nine tenths of them lie within the same distance ever after. Decided before the new score was seen; without this one forecast the wave stands at 0.88 instead of 0.96.

**People of the world since 1950** (`people-now`)

- Mended by the second reader: the forecasts of 1957 to 1982, 1994 and 1998 now come from the UN volumes, every five years. The first version took them from a table in a later paper, whose column 1963 repeats the 5.14 and 6.28 billion of 1957 for 1990 and 2000; the volume itself says 5,188 and 6,130 million. *Why:* Two wrong numbers, and the volumes can be had (UN Digital Library). by-age goes from 1.83 to 1.81 of the best simple guess; the winner stays.

**Empires** (`empires`)

- Mended by the second reader: the Qin Dynasty lasts from -221 to -206, as the country rows of the same file say. Its main row has lost the minus signs (221 to 206), so it ended before it began and counted as a life of no length. *Why:* A slip in the source. It bent the law of ending at every clock from 300 on (k 0.68 instead of 0.91 at 300). by-age goes from 1.02 to 1.01 of the base rate; the winner stays.

**Democracies** (`democracies`)

- Sweden now has its income. *Why:* A fault of joining: SWD in the one file is SWE in the other. by-income went from 0.892 to 0.893.

**Leaders of states** (`leaders`)

- States that the two books number differently are matched: Germany from 1991, Serbia, Yugoslavia from 1992, Pakistan to 1971, Kosovo. *Why:* A fault of joining: 51 spells had no code or a wrong one, so Germany from 1998 on counted as no democracy. by-rules went from 0.912 to 0.913.
- Age is reckoned from the day of birth, or from the middle of the year where only the year is known. *Why:* The bare year stood for 1 January, half a year too old on average. by-age went from 0.985 to 0.992.

**Heads of large firms** (`chiefs`)

- Two statements whose first day lies before the year 1600 (the years 15 and 24) are left out. *Why:* Slips in the entry; they set the first moment of the shares, and of the base rate, two thousand years back.
- A day known only to the year or the month stands in the middle of it; one known only to the decade or less is no day at all (11 entries). *Why:* Half of the first days are bare years, which Wikidata writes as 1 January: people were asked about who had not begun, and who left in a year was gone on its first day. 20058 forecasts became 19131; by-class went from 0.990 to 0.992.

**What is made in great numbers gets cheaper** (`learning`)

- not every free curve is in it: the cost of a kWh and the capacity of onshore wind, offshore wind, concentrated solar power, geothermal, hydropower and bioenergy (world, 16 to 26 years up to 2025, Our World in Data from IRENA) were overlooked and are not added *Why:* found by the check, after the score was known; choosing things then would be picking. With all six by-doublings still wins, with 0.94 instead of 0.88

**Transistors on a chip** (`chips`)

- the line holds only the 39 years that are in the table; until the check the 12 years without a row were filled with the last value *Why:* the plan takes a truth between two rows up to 5 years apart (gap=5), and a filled year is no measurement: at the clocks 1976 and 1980 it slowed the pace that the simple guesses see. Against the best of them two-years had 0.63 and doubling 0.64, now 0.88 and 0.93

**How long a task a machine can do** (`thinking`)

- the line is the best model released up to each month, so a truth is what the best machine could do on that day; the plan's straight line between two records up to a year apart (gap=1.0) is not used. So from the start, listed only by the check *Why:* the question asks for the best machine, and the table knows it for every month. But the winner hangs on it: with the records alone as the line, and the truth read between two of them, doubling-lately wins with 0.90 and last-pace has 1.04

**Those who govern** (`elections`)

- The share of a joint list that has no number of its own (CDU+CSU) is the sum of its members. Mended after a first run. *Why:* A fault of reading the table: the list's share stands in the rows of its members.

## Before it had been seen

**One second after the start** (`helium`)

- the three neutrinos count as 3.044 (they get a little of the warmth when electrons and positrons vanish), as the book has it *Why:* the plan says 'three neutrinos' and 'the book's helium-fraction'; with 3.0 the miss is 0.010 instead of 0.007

**Looking back along the light** (`sky-warmth`)

- one value for each cloud of gas, the last corrected reading in the table; upper limits, the range for HFLS3, the value of today and the second Planck stack (481 clusters chosen by their X-rays, but read from the same maps of the sky as the first) are left out *Why:* the plan does not say which rows; the table repeats some. With the second stack too the ratio stays 0.07

**380,000 years after the start** (`galaxy-ring`)

- 'light' and 'without-dark-matter' are reckoned to the same moment as 'sound' (z = 1059.94); without dark matter that moment is not shifted *Why:* the plan says 'by then' and 'the same'
- 'before the light broke free' is taken as the moment when the gas was let go by the light (z = 1059.94, as in the book), not as the slightly earlier one when the light itself ran free (z = 1089.92) *Why:* the ring is left in the gas. Listed in the check; to the earlier moment 'sound' would give 97.2 instead of 99.0, a miss of 0.044 instead of 0.026

**Mendeleev's table, 1871** (`elements`)

- the table is the long one: La under Y, Ce to Lu a stretch of period 6 with thorium to lawrencium below them; left and right are the proton numbers one less and one more within the period, also across the gap of the printed table *Why:* the plan does not say which shape of table
- densities of astatine, melting points of astatine and francium and all densities and melting points from fermium on are left out *Why:* never measured: estimates and predictions

**Halley's comet, run backward** (`comet`)

- the planets run on JPL's ellipses with slow changes and are not themselves reckoned step by step *Why:* the plan does not say where they stand; with JPL's full places (DE441) the miss is 64 days instead of 65

**The harbour of San Francisco** (`tides`)

- one-wave looks for its period on 4000 steps instead of the 400 that fits.beat takes by itself *Why:* on 400 steps between 10 and 30 hours two neighbours lie further apart than the width of the best period in a year of hours, so the grid could step over the wave that fits best
- moon-and-sun uses the 37 waves that NOAA itself lists for a harbour; M1 gets the nodal swing of O1 and goes round without the Moon's near point, L2 gets the swing of M2 *Why:* the plan says thirty or so and does not list them
- the 24 clocks stand 365 hours apart from the first hour of the second year *Why:* the plan only says spread over it

**Twelve towns** (`weather`)

- a day's mean is (highest + lowest) / 2 *Why:* most stations have no mean of their own for the whole time
- De Bilt from KNMI, no other station's ECA&D values; a station has at least 90 of 100 days of 1960 to 2024, or is the fullest of its continent (Trelew, South Orkneys, 81 to 83); Moscow and Irkutsk (83) stand beside De Bilt and Balkhash *Why:* the plan names no towns; in GHCN most of Europe comes from ECA&D, which forbids passing on
- the usual for a date is the mean of the days within seven days of it in the 30 years up to the clock; the share that stays from one day to the next is the slope through pairs of neighbouring days of those 30 years (fits.straight) *Why:* the plan leaves the sum open

**Ice ages** (`ice-ages`)

- the line begins 1,600 thousand years ago, so that the earliest clock has 800 thousand years behind it *Why:* the plan does not say where the line begins; it matters for the usual level, the memory and the orbit law
- the height of the Sun is that of Berger and Loutre 1991, mid-July *Why:* nearest thing to Berger 1978 that is given ready
- orbit: b on 0, 0.05 ... 0.95 and T on 1, 2 ... 60 thousand years, height and level by fits.straight; fitted as a free run, the forecast starts from the measured ice at the clock *Why:* the plan does not say how

**The warmth of the Earth** (`warming`)

- S is 2.0 at clocks before 1967, 2.3 from 1967, 3.0 from 1979; the middle of the last ten years is clock - 4.5 *Why:* the sum as the plan words it, written out

**What was in the dust of Bennu** (`amino`)

- Each amount is twice the right-handed (D) half, for Bennu and for the older meteorites alike; glycine is the total. *Why:* The plan does not say. The left-handed halves hold what life on Earth may have added, and several are only upper limits. The book of laws does the same.
- The older meteorites are Murchison, Tarda and Orgueil; the asteroid Ryugu in the same table is left out. A value below the limit or not measured is left out of the mean. *Why:* The plan says meteorites; Ryugu is not one.
- Seven amino acids: Ala, Asp, Glu, Ser, Val, Leu, Ile. Glycine itself, threonine (below the limit in Bennu) and proline (not in the table) are not asked. *Why:* No truth to compare with, or 1 by definition.

**Measles in England, 1944 to 1966** (`measles`)

- the record is 1948 to 1966, not 1944 to 1966, so the sixth year, and the first clock, is 1953 *Why:* the open national weekly table found begins in 1948
- one-year-ago, 52 steps ahead: the newest same date that is known, which is two years before *Why:* one year before the date asked for lies after the clock
- what the recipe leaves open: one share of reported cases for all years (the straight line of all born against all reported); births after the last full month at the pace of the last twelve; no more can fall ill than can catch it (this never came into play) *Why:* the plan gives only the formula from one step to the next

**Fifty thousand generations in a flask** (`bacteria`)

- The two curves are fitted by plain least squares on fitness itself to the mean points up to the clock: b on a fixed grid (refined twice), a for each b. *Why:* The plan names no fit of fits.py for these forms. The source paper fits its curves to fitness by least squares.
- The file is taken from Zenodo, not from Dryad. *Why:* Dryad's download asks for a token now; Zenodo holds the same record.

**Beaks after the drought** (`finches`)

- beak size and beak shape of two finches (ten episodes), not beak, wing and weight *Why:* Grant and Grant 1995 (Evolution 49: 241), with wing and weight, is closed (refused without a login). The authors' open table (figure 7.5 of their book, thirteen episodes) has beak size and shape too, and no leads
- h2 S is taken as the authors' own foretold value, read off figure 3 of Grant and Grant 2002; not reckoned here from S and h2 *Why:* the paper gives the heritabilities only as 0.5 to 0.9. Figure 3 shows foretold and seen at once, so the ending was in sight

**The dark moth fades away** (`moths`)

- one place only (Caldy Common, 1959-1998), not every place with a long record *Why:* the other long series found stand behind a login or a refusal (J. Hered. 1996, 1998) or are too short for a clock up to 1990 (Cambridge 2001-2007)

**Who dies out** (`genera`)

- finds dated no closer than 20 million years are left out (11,753); a genus runs from the older end of its first find to the younger end of its last; drawn from those begun by -30 *Why:* the plan does not say how a find or a range is dated
- the three classes are 0 or 1, 2 to 5, 6 or more finds; the shares are learned at moments 10, 20, ... million years before the clock *Why:* the plan does not give the bounds or the earlier clocks

**Fields move into Europe** (`farming`)

- The first centres are the ten probable centres of origin of the paper (nine early sites and the point of Ammerman and Cavalli-Sforza). The line has a point for every 100 years from the first dated site on. *Why:* The plan says 'the first centres' and gives no list and no step.

**People of the world, 1700 to 1950** (`people-long`)

- The line has a point every 100 years to 1700 and every 10 years after it, the steps of HYDE, though the file has every year from 1800. *Why:* Else the fits would weigh the years after 1800 ten times as much as the plan's long past.

**People of the world since 1950** (`people-now`)

- 'Printed' is the year of the UN volume (the 1968 Revision counts from 1973, the 1982 one from 1985). Between two years that a forecast prints, the straight line through the logarithms; past its last year it says nothing. *Why:* The revisions print single years only, and those of 1968 to 1978 stop at 2000.

**Incomes of countries** (`incomes`)

- Where the year asked for is missing but lies between two years no further apart than the distance, the straight line between them counts. *Why:* clock.py fills such holes; the plan asks for values in the year itself and gives no way to say so.
- catching-up: the richest four of a past stretch are those richest where it began; for the way ahead, those richest at the clock. *Why:* The plan does not say when the four are picked.

**Democracies** (`democracies`)

- West Germany goes on as Germany, Czechoslovakia as the Czech Republic, the last Yugoslavia as Serbia: one spell. *Why:* The file gives them a new number; their rule did not end.
- The income at a moment is the last one in Maddison up to ten years old; without one by-income and by-both say nothing. *Why:* Many small states are not in Maddison.
- The thirds are cut over all democratic years up to the clock, and the shares learned at the thirty moments of the base rate. *Why:* The plan does not say at which moments they are counted.

**Leaders of states** (`leaders`)

- Archigos 4.1 is read, though 5.0 is out. *Why:* The orders R22 and R24 name 4.1 too, and it covers the last clock.
- A state is a democracy at a moment if the code of the year before says so; a state without a code counts among the others. *Why:* The code is for whole years; some states are not in the file.
- The shares are learned at the thirty moments of the base rate. *Why:* The plan does not say at which moments they are counted.

**Heads of large firms** (`chiefs`)

- One without a last day whose firm has a newer entry is taken to have left on the day the next one came. *Why:* The plan says he does not count as still there, but not when he left.
- Every body in Wikidata with a chief executive counts, large or not, firm or not. *Why:* The plan says all chief executives with a first day.
- The shares are learned at the thirty moments of the base rate. *Why:* The plan does not say at which moments they are counted.
- An entry whose end is given as unknown, or lies before its beginning, is left out (18 entries). *Why:* Nobody can say when he left.

**What firms keep** (`margins`)

- what a firm keeps is its operating income (column op) over sales, not the income before tax *Why:* our accounts have the income of the work itself and the net after tax, none before tax

**What is made in great numbers gets cheaper** (`learning`)

- things: all money prices of the Performance Curve Database with 15 years of price and amount, one series for each measure (solar and wind stand in it more than once, counted in different things), and solar modules from Our World in Data; prices in the source's money, mostly deflated dollars (the Danish turbine in kroner) *Why:* Way and others 2022 could not be found as a file to fetch; fuel, acres and cows for an amount are no price

**Raw stuffs** (`prices`)

- the table's index of natural gas and its deflator (the MUV index) are not counted as goods; the averages of crude oil and of tea are. So from the start, listed only by the check *Why:* an index made of other lines is nothing one can buy; with the gas index counted in, nothing changes (stays 1.00, return 1.14)

**Those who govern** (`elections`)

- National parliaments only; caretaker cabinets are passed over; a member without a party is left out. *Why:* The plan does not say; a caretaker government is not one of parties.
- An election counts only if every governing party has a share of its own, under the same number, this time and last. *Why:* Alliances, mergers and new names leave the share unknown.
- The mean of all governing parties is taken over earlier elections only. *Why:* No looking ahead.

## The thousands of lines (all before their score)

**air**

- The mean of central England is left out, and of lines that share more than a twentieth of their years only the longest stays. *Why:* The order leaves out lines that are worked out from others. The archive holds one thermometer under two names, and records whose gaps were filled from a neighbour. A twentieth is what the order allows for filling.
- All lines that fit are kept, none are drawn. *Why:* The order draws 800 if there are thousands; about one thousand fit.

**business**

- The contest's lines on whole economies (Macro) and Other are in it too, beside firms, trades, finance and people. *Why:* They are yearly lines of the contest; the words in the plan's bracket are read as what it is about, not as a choice.

**ice**

- Years whose balance was not measured count as missing, also where only the keepers of the glacier say so and not the file. *Why:* The order leaves out lines that are filled in by a model or worked out from others; a few such years need not cost the whole line.
- Urumqi No. 1 is left out. *Why:* It split in two; since then its balance is worked out from its two branches, and the western one is among the lines.

**machines**

- Germany's numbers for each head of 1989, 1990 and 1991 are left out, so its lines end in 1988 or earlier. *Why:* CHAT's population of Germany is nearly doubled in these three years (Maddison 2023 shows it); it would halve and then double twenty lines at a stroke, though nothing happened to the machines.

**names**

- The share is taken among the listed children of the same sex, not among all births. *Why:* The office's own shares are reckoned so. Before 1937 the list holds up to twice as many girls as boys, because it rests on who later applied for a number; a share of all births would show that as a rise and fall of every name.
- A year at or under the mark inside a line that needs it (at most two in a row, a twentieth in all) keeps its real number, not a straight line. *Why:* The number is known; only what nobody knows may be filled.

**rivers**

- The years are water years, from October to September. *Why:* The USGS reckons its yearly means of these gauges so; the plan does not say which year is meant.

**sea**

- Three records that fit are left out: Sydney Fort Denison 2, Newcastle III and Murmansk II. *Why:* The order leaves out lines that are worked out from others or filled in by a model. The first is the gauge of another record read a second way, the second holds predicted data where readings are missing, the third is another record less a constant.
- Years that PSMSL flags for caution, and yearly means that hold interpolated months, are kept. *Why:* The plan takes the yearly means as PSMSL gives them; it says nothing of flags.
