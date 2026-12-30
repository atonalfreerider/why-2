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
