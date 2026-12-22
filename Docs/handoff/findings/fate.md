# The futures as fields of chances: what is still open

Checked on 22 December 2026 against the build of the checkpoint. "Seen": in a picture of the running app. "Read": in the code or data.

## Open, worst first

### 1. On a phone, names and numbers over a pair run into each other (serious; seen)
With Shops beside NVIDIA at 540x960 the name is cut off at the left edge ("hops and online stores"), and "≈ 1 in 10: 2 times today" lies across "shallow moat, ≈ 4 years". With Shops alone, the large name also lies on the "All › Shops and online stores" line under the headline.
**Where:** `Assets/Scripts/Frontier/Chain/Fate/ChainFatePanel.cs`: `Lay` for one thing, line 656 (the "1 in 10" line is placed without regard to the name), lines 659 to 678 (a long name is broken only when it stands alone; `at` may reach the headline).
**Do:** On an upright screen, break long names in pairs too and keep each within its half. Keep the "1 in 10" line below that side's moat line, and keep the name below the breadcrumb.
**Check:** list starting `@540x960`: `a mode=why node=shops lens=future fate=10 wait=8`, then `b beside=nvidia wait=6`.

### 2. On a phone, the source and the rule of solid leaves are missing (serious; seen)
In the near scenes, "Counted from …" does not appear at all, nor does "Counted for all trades together. For shops alone nobody has." With one thing, "The surer a leaf, the more solid it is." is gone too. In a pair, the "What wears its moat" lines are left half faded and unreadable.
**Where:** same file, lines 614 and 618: the text is faded out (`Clear`, line 518) when it would reach below `floor` = 276, and on a phone it always does.
**Do:** Make room on upright screens: put the rule and a short source first, directly under the odds, and leave out "What wears its moat" where both do not fit. Never show a line half faded.
**Check:** `a mode=why node=nvidia lens=future fate=10 wait=8` at `@540x960`: rule and source are readable. Then `b beside=shops wait=6`.

## Repaired since

- Whole tree, open against settled: at ten years the firms at the top throw off dust and trades change little (seen; areas and light not measured again).
- A single future that ends now drops its leaves and leaves a bare stem (seen).
- Drag on the whole tree or on the stage no longer throws one out; crowns swing back; the wheel is limited (drag seen, wheel read).
- A single future now plays over a faded field, after 12 s or a click, says "one single future, year N" and hides the odds (seen).
- Loss near by: today's dotted edge is drawn and crowns open inside it (seen); dust takes the leaf's light (read).
- The top sentence now says how many are larger than today, or gone or bought (seen).
- The rule of solid leaves is on wide near scenes (seen). The phone is open item 2.
- Things nobody counted keep their colour and say so (click seen, hover and colour read).
- Deep against shallow moat now says "Of firms of every size" (seen).
- Trades are now "American trades", with their own source for goods (seen wide, goods read).
- A click on the dark goes back to the whole tree under the same question; a second click soon after a choice is swallowed (seen, read).
- "Dotted: today's edge" is promised on the whole tree only when near (read).
- Old and new words now fade one after the other (read). Wide pairs keep clear of the buttons (read).
- China says "ahead of India" and "worlds this app played" (seen).
- Search opens the stage, and key V there and back keeps the right distance (seen once each).
- Money nobody counted: the screen says the crown stands for today (seen with Shipping).
- At three years the fallen leaves lie on the ground; none hang in the air (seen).
- Odds read "≈ 1 in 13"; the year knob glides to a counted year when let go (seen, read).
- The company card on the map uses the field's odds and names the 5,900 firms (read).
- Today's crown no longer frays (seen).
- The map's event words are limited to Where (read).
- `ChainReasons` no longer lays out without a title (read).
- A past year says why nothing happens (seen); "Show me how" walks through the years ahead (read).

## Could not be decided

- A search missing the stage in some tries: one try worked; the 50 in a row that were asked for were not run.
- The cost of the words' panel at rest: layout now runs only on changes (read), but time and allocations were not measured.
