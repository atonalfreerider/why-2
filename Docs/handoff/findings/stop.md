# "What if it stops?": what is still open

Checked on 22 December 2026 against the build of the checkpoint. "Seen": in a picture of the running app. "Read": in the code or data.
Picture lines start with `mode=why`.

## Open, worst first

### 1. Plain steel cuffs stand beside the state hands (small; seen)
Under Power the line says "At each ring of steel a state can stop the flow", but some rings are closed cuffs from an older drawing, with no hand and no holder.
What they say is true (a state can close that neck too), but one thing should have one sign. They also stay in every stop picture. **Where:** ChainWoodLayer.cs:320. **Do:** make `there` false, so no cuff is drawn. **Check:** `lens=power`.

### 2. "It climbs no further" and "runs short" ignore things that fall further later (small; seen)
At month 18 of a stop of America the line is still "TSMC runs short too" while TSMC reads ≈ 0 of 100 (seen). `Further` only asks whether anything is *first* hit later, so something already hit may still fall a long way after that sentence.
**Where:** ChainWordsStop.cs:675 (`Further`). **Do:** also return true if anything with 20 leaves or more loses over a tenth more after that month.
**Check:** `stop=USA month=9`, then `month=18`.

### 3. A named crown loses income at month 0 without saying why (small; seen)
Taiwan stops: NVIDIA and Broadcom read ≈ 89 and ≈ 88 of 100 while the headline speaks of stock that lasts. ASML beside them says "paid".
**Where:** ChainWordsStop.cs:443. **Do:** drop `!Named.Contains(n) &&`, so named ones say "paid" too. **Check:** `stop=TWN month=0`.

### 4. The button is small and far from the picked thing (small; seen)
With TSMC picked, "What if it stops?" sits in the card at the top left, far from the crown. Upright there are no offers under Future.
**Where:** ChainReasons.cs:771; ChainStopBar.cs:61 (`!ScreenLayout.IsPortrait`). **Do:** put the button under the picked name, 44 px high; show two offers upright.
**Check:** `node=tsmc`; at `@1080x2160`, `lens=future`.

### 5. In a 1280 x 720 window the letters are tiny (small; seen)
Month marks and names at the crowns are hard to read. **Where:** the label scale of the whole app. **Do:** set a floor of about 14 px, once for all parts.
**Check:** `@1280x720`, `stop=electricity month=3`.

### 6. Old words remain in code comments (small; read)
"Rock" still means the ground in comments in `ChainTree.cs` and `ChainTreeLaw.cs`. Nobody sees it in the app. **Do:** rename to "ground". **Check:** `grep -rn rock`.

## Repaired since

- "Oil has used up its stock" beside oil that reads ≈ 99 of 100: where a way is closed it now says "begins to run short" (seen, after this check).
- "Run short" covered anything from 20 to 92 of 100: above 85 it now says "a little short" (seen, after this check).
- Banks and railways have the needs they lacked: sixteen things need banks, four need railways (`everyday` in `chain.json`; seen).
- The headline now follows falls as they happen: ASML tells TSMC, then NVIDIA and Apple (seen).
- What still stands keeps its light (seen).
- The pace follows the event, and running numbers go in fives (read; seen in part).
- Empty months: the run can end with "It stays like this.", and Hospitals get honest words (read; words seen).
- Harm no longer heals almost fully: electricity leaves banks ≈ 26 and hospitals ≈ 32 after two years (seen).
- A click during a stop now has a card with the reason and "What if this stops instead?"; the pointer says what is left (card read, pointer seen).
- Space pauses the months, and the map keeps "… is stopped" with "Let it run again" (read).
- Playing years stop when something stops (read).
- State hands are larger during a stop, and stand open before they shut (seen open; shutting read).
- The final frames have now been seen.
- The stopped thing says "stopped" or "closed" from the start (seen).
- The months' play button can no longer reach the years during the return (read).
- Upright marks read "3 months", "2 years", "3 years" (seen).
- Steel and other built things last for years; computers wear out slowly (read; steel seen).
- Time is computed in fine steps and can be told in days (read).
- "All others still stand" is gone, and others are now checked (read; the rest is item 2).
- "The stock is gone" now names whose stock (seen).
- A land stops only its part of the world's metals and solar, and the headline says "largest firms" (read).
- The loss is now a part of all work in the world, with "≈" (seen).
- Rival clouds no longer stand on each other (read).
- Hormuz says at month 0 that the war of 2026 cut the flow by three quarters (seen).
- The natural gas and bank ring words are corrected (read).
- A pause between months gets the sentence of that moment (read).
- People and services are no longer called a stock (read).

## Could not be decided

- Where the card lands after a click during a stop: the pictures were taken too soon after the click.
- How many seconds each fall takes on screen: the pace was read in the code, not timed.
- Whether the rule matches what oil and fuel did in 2026: the app shows no such test, and checking it needs research.
