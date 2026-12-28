# R27: six laws for the arcs that carry none

From track 1, 27 December 2026 · for track 4 · taken

**Question.** Between "oxygen fills the air" and "plants on land", between "written law" and Rome, between algebra and science the app draws its longest arcs, and no law stands on them. Which equation does the work there, who found it, and how far does it miss a number that somebody measured?
**What hangs on it.** "At all points along the timeline all of these equations should be well understood and defined and introduced into the causal representation" (the owner, 27 December 2026). "Life", "Civilizations" and "Modern era" show no formula today. And one of the six answers the owner's other question, why some models of the future are better than others.
**Good enough.** Each law has a function that runs, one check against a number that was measured by somebody else and that the law was not fitted to, its sources opened, and an honest grade. The form is that of [R20](R20-the-book-of-laws.md), with all its rules.
**Check.** `python3 Tools/laws/check.py <era> --all` without a problem; a second reader works every number out anew and opens the sources; then Jev says for each step of the chain, without knowing which law was chosen, whether it describes how the cause led to the effect ([links.py](../../../Tools/laws/links.py)). What falls there stays in the book and off the arc.

## The six

The hints come from memory and may be wrong: check them, do not copy them.

| id | era | the thought | the step it is for |
| --- | --- | --- | --- |
| `light-through` | planets | **What a layer lets through.** Each further layer stops the same share of the light that still comes through: I = I₀ e^(−σN) (Bouguer 1729, Lambert 1760, Beer 1852). Ozone, made from oxygen, is such a layer for hard light | oxygen → plants on land |
| `stock-and-flow` | planets | **What comes in less what goes out.** A store grows while more comes in than leaves, and settles at inflow times stay: dM/dt = Z − M/τ, so M* = Zτ (Little's law, proved 1961) | photosynthesis → oxygen; farming → cities |
| `one-for-all` | civilisation | **One rule for all, or one for each pair.** n peoples have n(n − 1)/2 pairs; through one common rule, money or tongue they need n. It pays as soon as n is larger than about 1 + 2 × (cost of joining ÷ cost of one deal) | written law → Rome; Islam → algebra |
| `what-is-copied` | civilisation | **What is copied survives.** A text lives as long as one copy does: P = 1 − (1 − s)^n (Cisne 2005 on medieval copies as populations; Kestemont and others 2022 on lost tales) | writing → written law; paper → printing |
| `every-knob` | civilisation | **Every knob must pay for itself.** A rule with more knobs always fits the past better, and foretells worse unless each knob earns its place: AIC = 2k − 2 ln L (Akaike 1973; Rissanen 1978 the same as "the shortest account wins") | algebra → science |
| `watch-enough` | civilisation | **How many one must watch to be sure.** The error of a count shrinks with the root of the number watched: σ/√n; to halve the doubt one must watch four times as many (Bernoulli 1713, de Moivre 1733, Neyman and Pearson 1933) | science → germs |

### Checks to look for
- `light-through`: Kerr and McElroy, *Science* 262 (1993): over Toronto ozone fell about 4.1 per cent a year in the winters of 1989 to 1993 and light of 300 nanometres rose about 35 per cent a year; in summer about 1.8 and 6.7. Work out both from the measured cross-section of ozone at 300 nm, the thickness of the layer over Toronto and the height of the Sun there. The law was fitted to neither.
- `stock-and-flow`: prisoners in the state prisons of the United States = those who come in during a year × the mean time served (Bureau of Justice Statistics, three separate tables). Or the water in the air = rain of a day × days it stays, if the days come from a tracer and not from the division itself. Beware of numbers that were made with this very equation (methane from inverse models).
- `one-for-all`: the count itself is arithmetic and cannot fail; what can fail is that the saving is what makes common rules spread. So the check should be about that: for instance how many of all pairs of currencies are traded without the dollar (Bank for International Settlements, triennial survey), or how many of all possible treaties between pairs of states were ever signed before a common one came. Grade it by that.
- `what-is-copied`: Kestemont and others 2022: about 9 of 100 copies and 68 of 100 tales are left. With equal numbers of copies for each tale the law gives too much, with very unequal ones it comes near: work both out and say it.
- `every-knob`: the planner makes this check with open data. Write the entry with its sources and the function: expected miss on unseen cases ÷ miss on the cases it was fitted to, for k knobs and n cases.
- `watch-enough`: the field trial of the polio vaccine of 1954: with the illness as frequent as its planners expected and a vaccine that halves it, how many children were needed on each side; how many took part. And what the law does not cover: errors that all go the same way (polls miss about twice as far as the number of people asked would say; Shirani-Mehr and others 2018).
