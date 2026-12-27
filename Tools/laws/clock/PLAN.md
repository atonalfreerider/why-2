# Set the clock: which law foretells what, and why

*Track 1, 27 December 2026. Written and locked before the first score was seen and before the first line of data was fetched. What is changed later stands in CHANGES.md, with the hour and the reason; this page stays as it is.*

**The question.** The clock is set to a moment: one second after the Big Bang, an autumn in the war, last spring. What was known then is given to several laws. Then time runs, and we look which law was nearest, and whether one could have told beforehand which it would be.

**The guess, in one sentence.** A law is worth as much as the numbers it is given: it foretells well when the number that decides was known from somewhere else than from the curve it wants to foretell, and when the cause that moved the thing before the clock still moves it after.

Why I think so. A forecast goes wrong in four ways. The law has the wrong *form*: that miss grows with distance. Its *numbers* are badly known: that miss grows too, and fastest where things multiply. *Chance* adds up on the way: not at all where something pulls back to a level, with the root of time where nothing does. And something *breaks*. A curve fitted to its own beginning is weak against all four at once: from the start of an S-curve nobody can read the ceiling, so form and number are guessed from the same few points.
A number from outside, a ceiling of 763 boys, a period given by the Moon, a warming for each doubling of the gas, a pyramid of people already born, takes two of the four away. That is all the difference between Halley's comet and a hockey stick on a slide.

## 1. Forty-one clocks

[plan.py](plan.py) holds them: 11 from matter, 12 from life, 18 from mind. For each: what is asked, the clocks, the distances, the laws with their mother form and with the place their numbers come from, who should win, how sure I am, and whether I knew the ending. In most I knew it at least in part. So these clocks **show** how laws work and fail; they do not prove that I can choose. The proof is in part 2, where a program chooses.

- The program [clock.py](clock.py) cuts everything away that came after the clock, before a law is asked. A law may not open a file. `--peek` spoils what came afterwards and looks whether a forecast changes.
- All fitting is done by [fits.py](fits.py), one way for all. Nobody may tune a single case. If a recipe in the plan cannot be carried out as written, the nearest thing is done and written into CHANGES.md **before** its score is looked at.
- **The rival** is the best of four simple guesses: it stays as it is; it goes on at its last pace; at its usual pace; it goes back to its usual level. The best of them is picked *after* the fact. That is unfair to the laws, on purpose. For chances the rival is the share that lasted so far; for tables it is named in the plan.
- The questions are answered by [answers.py](answers.py), which is locked too.
- **Better** means: a miss of at most 90 of 100 of the rival's. Between 90 and 110 it is a draw. For chances, where all gains are small, better means at most 97 of 100 of the rival's mean squared miss.

| | Question | It stands if | My chance |
| --- | --- | --- | --- |
| Q1 | Does it matter where the numbers come from? | In each case take the best law of each class. The best laws with numbers from **outside** are better than the rival in at least 25 more of 100 cases than the best laws fitted to the **curve** itself; and in at least two of the three tiers those from outside or from others are better more often than those from the curve | 55 |
| Q5 | Do I know who wins? | the winner is the one I named in at least 27 of 41 clocks (my sureness adds up to 27); and my misses are not bunched among those of which I was surest | 45 |

Two laws with numbers from outside were put in to fail (`balance-kept`, `without-dark-matter`): right numbers in the wrong form.

For information, without a verdict: how far each law sees, counted in the thing's own clock (`own` in the plan: the time in which it doubles, turns or forgets). I expect about one or two turns for laws fitted to the curve, and many for those with numbers from outside.

## 2. Thousands of lines

[thousand.py](thousand.py): thirteen kinds of things, up to 400 lines each, drawn by a fixed seed: four from matter (sea level, air, rivers, glaciers), four from life (animals, harvests, catches of fish, measles), five from mind (incomes, business, first names, techniques, prices). Twelve laws. Five clocks on each line, 1, 3 and 10 steps ahead. A miss is counted in the line's own usual steps. All kinds count alike, however many lines they have.

Two ways to tell the law beforehand, both written down before any line was seen:

- **from what kind of thing it is.** The table `GROUPS` names one law for each kind, with the reason: what is pulled back, what is carried on, what is copied, what is known to all.
- **from what can be seen in the line before the clock.** The function `rule`: does it swing? Is something pulling it back? Has it a steady pace? Does the pace fade? Five numbers, a few lines. It was mended once on made-up lines whose law is known (`--try`), never on real ones.

Beside them: the law that would have been best on the line's own past; the law that was best on the *other half of its own kind*; the middle of all twelve; and the best single law, chosen on the other twelve kinds. That last one is the rival.

| | Question | It stands if | My chance |
| --- | --- | --- | --- |
| Q2 | Can one see the right law in the line itself? | the rule's miss is at most 97 of 100 of the best single law's, and it is better in at least 9 of 13 kinds | 35 |
| Q3 | Can one tell it from the kind of thing? | the law I named is the best of twelve in at least 5 of 13 kinds (luck gives 1), and within 5 of 100 of the best in at least 9 | 55 |
| Q4 | Do others of its kind teach more than its own past? | "best on the other half of its kind" beats "best on its own past" in at least 9 of 13 | 70 |

Q4 is Q1 once more, on lines nobody has chosen.

## 3. Who lasts

From the five cases where something ends (genera, empires, democracies, leaders, chiefs) we read the law of ending: `S(age) = exp(-(age / b)^k)`. With k = 1 age says nothing: it is ended from outside. Above 1 it wears out. Below 1 what has lasted goes on lasting.

| | k should lie in | because |
| --- | --- | --- |
| genera | 0.7 to 1.0 | killed from outside, whatever their age; a few broad ones live long and pull k down |
| empires | 0.9 to 1.4 | blows from outside, perhaps some wear |
| democracies | 0.5 to 0.9 | they become a habit |
| leaders | 0.7 to 1.0 | the weak go early, those who have the house in hand stay |
| chiefs of firms | 1.0 to 1.6 | they are called for a time, and tire |

Q6 stands if at least four of the five lie in their range (my chance: 40).

## 4. People, organisations, states, and a model that reads

This part gets a plan of its own before its first score: whether a model that reads (Jev) adds something to counted shares, on cases without names, about leaders, firms and countries; and then forecasts from today, locked with a date.

## 5. What is a result, and what is not

- Misses first, in every report and on the screen.
- A result that hangs on one case, one kind, one war or one country is no result. Q1 is worked out again with each case left out, Q2 to Q4 with each kind left out.
- The forty-one clocks were picked by me, with an eye for good stories and free data. They are not a sample of the world. The thirteen kinds are nearer to one, and even they are what somebody found worth counting.
- "Not proven" is not "wrong". Say which one it is.
