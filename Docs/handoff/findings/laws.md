# Laws of competition on the Tree: what is still open
Checked on 22 December 2026 against the build of the checkpoint. "Seen": in a picture of the running app. "Read": in the code or data.

## Open, worst first
### 1. One Escape closes the "Ways to see" sheet and the law (small; seen)
A viewer opens the sheet (C) over a playing law and presses Escape to shut it. The sheet goes, and the law goes with it: they land on the resting Tree.
**Where:** Assets/Scripts/Frontier/FrontierPicks.cs:147, Assets/Scripts/UI/HudViews.cs:360.
**Do:** Escape takes only the topmost thing. FrontierPicks skips `ChainScene.Leave()` if the sheet is open, or was closed by this same key press (the order of the two updates must not matter).
**Check:** lines `mode=why law=compete lawtime=.86 wait=6`, `key=C wait=2`, `key=Escape wait=3`; the law must still be there.

### 2. "compete": the label names fewer copiers than one sees (small; seen)
"$46, two copy it" stands beside four grown copying stems, because the next two grow before they are counted. The same happens later with "four copy it" and six stems.
**Where:** Assets/Scripts/Frontier/Chain/Laws/LawCompete.cs:12 (`Grows = 0.12f`) and the count in `At`.
**Do:** Let the stems shoot up in about 0.03 instead of 0.12, so that they stand when the number and price change.
**Check:** `mode=why law=compete lawtime=.6` and `lawtime=.76`; count the side stems against the label.

### 3. "big": small firms die by nearness to Walmart (small; seen, read)
The order of dying still follows the distance to the big crown, with some chance mixed in, so the picture suggests the named giant starves them, which nobody counted. No other giant is shown, although the sentence says 7 of 100 giants go. The first critic noted that the main session had accepted this staging.
**Where:** Assets/Scripts/Frontier/Chain/Laws/LawBig.cs:48 (`order[i]`), and the word "Walmart" in `At`.
**Do:** Only if the owner wants it changed: order by chance alone, or add a few giants behind of which one falls.
**Check:** `mode=why law=big lawtime=.8`.

## Repaired since
- A click on the sentence, number, explanation or play no longer leaves the law; only empty dark does (read).
- "run": trunks climb with a rising light, leavers sink under it without going dry; all ten are named in 2016 (phone) and 2026 (wide and phone).
- "run": the 2026 list is now the app's own, with Anthropic and without Tesla.
- "learn": a tree of all panels now doubles while a heap of gold shrinks.
- "learn" and Sun and wind: "a quarter" is gone; the check also reads number words.
- "erode": years and shares carry "≈", the condition is said, the fall follows the counted curve, and the rivals are "Google's own chips" and "Amazon's own chips".
- "return": goods cross both ways, thorns are large and fall out again on both sides on the same day, and leaf colours come from the lands' data.
- "ground": leaves hold for a year, fall between months 12 and 19, Hormuz is called the counter-case, and the other causes of the slump are on the page. Not a fault: "the oil stop of 1973" names the embargo and no longer says that all oil stopped.
- "big" and "survive": labels name the year that stands, with "≈" between counted years.
- "Big stays big", "gone or bought", NVIDIA's 66 cents and the cents from the moat data are all in.
- "replace": each of the three rounds has its own legend and its own "What was counted".
- The proof lines for "survive", "compete", "erode" and "return" are now plain.
- On a phone the dimmed Tree leaves the screen while a law plays (seen).
- "What was counted?" is one button with its ring; Escape closes that page first (read).
- Turning the window while a law plays, and back, keeps the stage (seen with V; not tried on a device).
- Law, then Where, then Why brings the whole Tree back (seen with the shot words, not with real clicks).
- The way in now reads "Laws of survival" in the same brightness as its neighbours.
- At rest the waiting sign is now drawn as a seed of down (read; none appeared in the one picture).
- On a phone a finger glides over the nine marks and lets go on one (read).
- The last law is remembered, a picked thing leads back to it where it fits, and seen laws are marked.

## Could not be decided
- Whether all nine plays are beautiful: that is the owner's judgement. Eight were looked at in one or more stills; "survive" was not, and none in motion.
