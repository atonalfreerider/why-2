# S15 · The work that is not drawn

Three strangers saw the film `years` without captions on 22 December 2026. All three read the Tree at once, two would show it to a class. And all
three drew the same false conclusion: "It looks as if the economy shrank until 2015 and then exploded. I do not believe that." They are right not to.
In every year one leaf stands for the same part of all that was made, but the trades that are drawn make up very different parts of the whole:

| 1900 | 1929 | 1955 | 1980 | 2000 | 2015 | today (world) |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 54 | 38 | 24 | 22 | 7 | 5 | 42 of 100 |

(sum of `stays` over the nodes by `gdp`, `chain-past.json` and `chain.json`; the grey line "23 of its trades" at the bottom does not tell anybody.)

**What exactly.**

1. **The forest behind.** What is not drawn is there, quiet: behind the Tree stand dark cut crowns on dark stems, a wood in the dusk, without names,
   no colour but a trace of the three tiers in the steel grey, never brighter than a quarter of the Tree. Their crowns together have as many leaves as are missing
   (`(gdp - sum of stays) / LeafWorth`), and a crown's size follows its leaves by the same law as in the Tree. Few and large rather than many and small: 8 to 16.
   As solid cut crowns, not as single leaves. So 1900 stands in a small wood, 2015 in a huge one, today in one of middle size.
   They stand behind and beside, never before the Tree, and sink into the dark towards the edges. They do not answer to the pointer, but the words do.
2. **The words.** One name in the wood: "All other work: ≈ 95 of 100 dollars". It replaces "23 of its trades" (the land stays: "United States"). For today "All other work in the world:
   ≈ 58 of 100 dollars". Worked out from the data, never typed.
3. **One grows out of the other.** From 2015 to today cups hang in the air without a branch, a thick blue limb has no trunk, and dust is everywhere ("like after an explosion").
   Every change of year grows from the ground up: trunk and limbs first, then the crowns at their ends; a cup, a ring or a leaf is never seen before the wood it sits on.
   What goes away falls (leaves sink to the ground and fade there) instead of standing as a cloud. The leaves of a trade that lives on fly from its old crown to its new one.
   Two seconds in all, the first 0.3 s after the press something moves.
4. **From America to the world.** Between 2015 and today the Tree changes from one land to the whole world. That is said where the year stands: "The world" / "United States", in the
   same size as the year, not in the small line below.
5. **The ring.** A stranger asked why the ring of the owners always looks the same. Check in `classes` of each year whether it is drawn from that year's shares (the top hundredth
   owned a different part in 1929 than in 1980). If the difference is there but cannot be seen, make the thickness of the flame's foot and the thread show it; if there are no numbers for a year, say so in your report
   and leave it.

**Yours:** `Assets/Scripts/Frontier/Chain/*` (tree, leaves, past, ring), a new `ChainWoodland.cs` and shader if needed. Do not touch `Frontier/Person`, `Frontier/Next`.
**Pictures:** `mode=why year=1900`, 1929, 1980, 2015, today, wide and upright; `lens=money`; a chosen firm (the wood goes darker still); films of 2000 → 2015 and 2015 → today, looked at frame by frame.
**Cost:** under 1.5 ms a frame more on the desktop, nothing on the phone but one mesh.
**Good enough:** a stranger who sees 1929 and 2015 side by side says: "in 2015 most of the work is somewhere else, not in this tree".

## Answer

Built on 22 December 2026 (`599c781`, `3c70b87`, `2fc16f1`), polished by S18 (`dee4b4b`), merged the same day. A dark wood holds the work that is not drawn, with its share in words, worked out from the data: in 2015 95 of 100 dollars, today 58. A change of year grows from the ground up in two seconds. "The world" or "United States" stands beside the year. The ring's flame and thread follow the shares of the year.

Found when merging and mended: the wood stood before the Tree for somebody who stands beside a person; it now goes dark there, and with a Tree that sinks (`413d9aa`).
