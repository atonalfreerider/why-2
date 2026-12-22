# The map whose lands are as large as their power: what is still open
Checked on 22 December 2026 against the build of the checkpoint. "Seen": in a picture of the running app. "Read": in the code or data.

## Open, worst first
### 1. On a phone, picking a land drops into the clock view (serious; seen, new)
On a 1080x1920 screen, after a land was picked, the top reads "The present, everyone alive today", the foot shows the clock's eras, and there is no card, lens row or year. It stayed so after the pick was let go. The land was picked with the test word, not a tap, so try a tap first. **Where:** probably the card's camera lift, Assets/Scripts/UI/Frontier/FrontierCardPanel.cs:514-515, taking the camera so far that the map counts as left (FrontierRoot.cs:485); not proven. **Do:** keep the map's chrome and the card while a pick is framed. **Check:** `@1080x1920`, then `lens=power wait=5`, `lens=power year=2050 pickland=CHN wait=6`.

### 2. On a phone the map is a small strip (serious; seen)
The lands fill about 900 by 400 pixels of 1080 by 1920, names cover much of them, and the ruler takes the left edge. **Where:** Assets/Scripts/Core/ViewPresets.cs:524 (`PortraitWidth = 15.6f`, no `PortraitPitch`). **Do:** set `PortraitPitch = 64`, lower `PortraitWidth` until the distance is about 27.5, and move `PortraitTarget` a little east. **Check:** `@1080x1920`, `lens=power wait=5`.

### 3. Past years still have today's gates (serious; seen)
In 1985 Taiwan's wall stands open under "Gates open wide where people vote", though it was then under martial law. Gates come from today's democracy figure in every year. The other parts of this finding (soldiers' lights, tariffs, dollars a day) are repaired. **Where:** Assets/Scripts/Frontier/FrontierPowerLayer.cs:563; the sentence is printed with the walls of the closer view. **Do:** shut or fade the gates away from today, or say "Gates as in 2025". **Check:** `lens=power year=1985 over=TWN wait=6`.

### 4. The tour never says who leads, by what, since when (small; read)
The ice-and-rose-river words are gone, but the power stop on the map is still the saying about blows and kindness. **Where:** Assets/Scripts/Frontier/FrontierWalk.cs:246-253. **Do:** make one stop "The United States leads, with 33 of 100 of the world's power." with the years running, and one "By bombs alone Russia is as large as America." **Check:** `python3 Tools/look/look.py test`.

### 5. In 1990 Japan still looks larger than the Soviet Union (small; seen)
The names now say 12 and 14 of 100, but Japan stands in front and reads as clearly larger. **Where:** Assets/Scripts/Core/ViewPresets.cs:523 (Pitch 46, Distance 11.1). **Do:** try Pitch 58, Distance 10.6; this narrows the error but may not remove it. **Check:** `lens=power year=1990 wait=4`.

### 6. The card still covers the north of a picked Japan (small; seen)
The large sideways jump is gone, but Japan's upper islands lie under the card. **Where:** FrontierCardPanel.cs:507 (only the point picked is tested against the card). **Do:** test the land's eastern end, within `MostAside` (190). **Check:** `lens=power pickland=JPN wait=4`.

### 7. From afar, companies float without names or stems (small; seen)
Under People, company orbs hang over Japan and Turkey with nothing tying them to their own land. The power views are clean. **Where:** Assets/Scripts/Frontier/FrontierCompaniesLayer.cs. **Do:** draw the thin stem in the far view too, or hide the orbs there. **Check:** `view=frontier wait=4`.

### 8. In 2050 the key still explains soldiers' lights that are gone (small; seen, new)
Close up in 2050 the walls and their lights have rightly given way, but the key still reads "One gray light is $1 billion a year for soldiers". **Where:** Assets/Scripts/UI/Frontier/FrontierReadout.cs:664. **Do:** drop that line and its colour entries when the walls are faded. **Check:** `lens=power year=2050 over=CHN wait=6`.

## Repaired since
- 2050 is a loose field with no walls, under All and the levers (seen).
- All is as calm as the single levers from afar (seen).
- A picked land shows its lit coast and its 1980 outline, not arcs and alliances (seen).
- Name size and numbers follow the shares, also in past years and under People (seen).
- Each possible world of the Future lens has its own land sizes and says who grew; one legend for the grain (read).
- Cards say why a land is large, "of 100 of the world's power" (seen).
- Past years and today draw today's or 1980's coast as a thin line (seen).
- Bars are true hundredths (seen).
- The levers read "Currency" and "Head count" (seen).
- Pointing gives the land's share; a pick lights the land (seen).
- Not a fault: the hint covers a name only because the pointer rests on the name.
- No "0.0 to 0.0", no companies in lever views; "1980" and "2050" can be pressed; the 1991 line ends by 1994 (seen or read).
- World view: America's ground no longer looks like a crowd of lights (seen).
- No names on foreign lands in the views tried (seen; not all years and levers).
- "How it is ruled" is offered only near today (read; 1985 cards seen without it).
- "Rest of Europe" and "Today's EU" before the 1990s, with cards naming Switzerland, Norway and Moscow's alliance; picking the Soviet Union lights its islands (seen, read).
- Sea roads are kept afloat and go by the Cape only from late 2023 (read).
- A city's hill stays within 200 km of its place (read in Tools/frontier/build.py).
- Old subtitle words are gone; the ruler's "richest person" shows only near today (seen, read).
- Phone card offers "2 more" rows; numbers under the three largest only (read, seen).

## Could not be decided
- Whether any sea road still crosses land in some year: needs the twelve key years tested.
- Whether the year rests at the end of 1991, and top and foot years agree while running: needs a moving year.
- The phone card against the year and ruler: finding 1 hid the card.
- The ultrawide screen: not pictured.
