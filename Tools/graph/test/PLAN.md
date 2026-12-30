# Does the graph foretell which way things go after a shock?

Written on 30 December 2026, before anybody who made the graph had seen what came of the shocks.

## What is tested

`Tools/graph/pushes.py` holds the signed links between 32 things that can get better or worse for a person, an organisation, a
swarm and a state. A push on some of them spreads through the links. The claim is only about **direction**: up or down.

## The cases

About sixty past shocks (wars and politics; money and trade; machines and discoveries; people, plagues, births and moves) with
what was measured within about ten years, gathered by four helpers who were not told about the graph and who wrote their list
down before they looked for results; a second reader opened the sources again. Files: `shocks-*.json`.

A case is one reading: this shock, this outcome of the person, the firm or the state, up or down. Readings of "no change" are
counted apart.

## What the graph is given

Only the two sentences that say what happened and what changed **at once**. Jev reads them and says for each of the 24 outcomes
whether the event itself struck it at once, and in which direction. It does not see the readings, the name of the test or the
links. An outcome counts as struck when the probability is at least 0.6; its push is then ±1. Code spreads the pushes
(`spread`, damping 0.55, 6 steps, not tuned on these cases) and the sign of the sum is the forecast.

## What it is measured against

1. **All the same**: always the commoner direction of all readings.
2. **Good news, bad news**: Jev says once for each shock whether it was good or bad for the people it struck; every outcome gets
   that sign.
3. **Asked outright**: Jev is asked for each reading which way the outcome went in the ten years after. It may know the answer
   from what it has read; this is the ceiling, not a fair rival.
4. **Links by chance**: the same graph with the ends of its links dealt out anew, 500 times.

## What counts

The share of readings whose direction is right, each shock weighing the same. The graph's spread is shown in the app as a forecast
only if it beats 1 and 2 by at least five in a hundred and beats 95 in 100 of the graphs of 4. If it does not, the app shows the
spread as "what the links say" with the share it got right in this test, and says that a simple rule does as well.
The readings that lie on an outcome that was itself struck at once are easy; the result is given with and without them.

## First round: failed (30 December 2026, 08:45)

72 shocks, 208 readings that went up or down. Right directions: the graph 53 in 100, always "down" 55, good news or bad news 70,
Jev asked outright 69, links dealt by chance 54. The graph fails; as laid down above it is not shown as a forecast.

One half of the shocks (33, chosen by a hash of their names, `half() == 0`) was then looked at to learn why. The main fault lies
in the coding of the first push: asked "did the event raise this at once?" and "did it lower this at once?", Jev said yes to both
for the same thing (the bombing of Japan: health raised 0.92, lowered 0.94). Plus and minus cancelled, and 23 shocks had no first
push at all. The question mixed whether something was struck with which way it went.

## Second round, laid down before it was run (30 December 2026, 08:55)

What changes: only how the first push is found. The links stay as they were.
1. For every outcome two questions: was it struck by the event itself (yes or no), and if so, which way did it go (better or
   worse). Push = chance that it was struck times (chance of better less chance of worse), where the chance of a strike is at least 0.5.
2. The causes at the human end of the graph (Tools/graph/causes.py, gathered by others, blind to the shocks) are used: is the
   event a case of this cause? Where Jev says so with at least 0.7, the cause pushes its outcome by its sign times its strength / 3.
   A cause whose source is also the source of a reading of that shock is not used for it.
3. Where the links say little, good news or bad news may speak: sum = spread + weight times (good news less bad news).

The half that was looked at (33 shocks) decides which of 1, 1+2, 1+3, 1+2+3 is taken and the weight in 3 (0.1, 0.2, 0.4, 0.8).
The other half (39 shocks) is then scored **once**, against good news or bad news alone. The graph is shown as a forecast if it is
right more often than that on this half and overall; otherwise the app says what is true: that a plain guess does as well.

### What came of the second round (30 December 2026, 09:05)

On the half that was looked at the best of the ten ways was the links with the news mixed in at 0.4: 80 in 100 right, against 78 for
the news alone (the links alone 76, with the causes 79). On the closed half, scored once: 63 in 100 for that way, 64 for the news
alone. On all 71 shocks: 71 against 70.

**Verdict: the graph does not foretell better than knowing whether the news was good or bad.** What the first round got wrong was the
coding, not only the links (53 before, about 70 after), but the links add nothing that can be measured. So the app shows them as "what
the links say", with this result beside them, and never as a forecast. What the graph is good for is the other question: what stands on
what, and by which way something works.
