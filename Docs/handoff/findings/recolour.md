# The map: colours, people and money: what is still open
Checked on 22 December 2026 against the build of the checkpoint. "Seen": in a picture of the running app. "Read": in the code or data.

## Open, worst first
### 1. Pressing a person still picks by feet, not by the figure (serious; read)
The app says "Click one to meet them", but a press on a figure's head or chest can open a neighbour, who may wear another colour. It was not pressed again here: the crowd tried was all one colour. **Where:** Assets/Scripts/Frontier/FrontierPicks.cs:218-239 (`Person`). **Do:** test the drawn figure as FrPeople.shader sizes it (own patch x 0.66 x tall, middle 0.94 x size above the feet, half width 0.34 x size, half height size). Search cells up to 8 away, take the hit nearest the eye, and use the nearest middle only if none is hit. **Check:** `view=frontier lens=people city=Delhi dist=0.0025 pitch=14 yaw=0 wait=5`, then `press=` on several heads with `say=1`.

### 2. In the first look Africa and India show more red than green (small; seen)
A rough count of clearly coloured pixels (red/green/blue) gives Africa 50/42/6 against the table's 38/53/9, and India 51/38/10 against 44/47/9. From above Africa comes closer (44/47/8). The count shifts a lot with its brightness threshold, so it shows a direction, not an exact share. Likely cause, not tested: the resting sea is still 90 % opaque over people who owe more than they own, and their light is halved close up. **Where:** Assets/Resources/Shaders/FrSea.shader:70; FrPeople.shader (`power *= lerp(steps < 0 ? 0.5 : 1, 1, afar)` and the `under` lines). **Do:** try water alpha near 0.45 at rest and light below zero near 0.9, then count again. **Check:** `view=frontier lens=people wait=4`.

### 3. Around an opened company the lands' gold outshines its own (small; seen)
Inside Coca-Cola its golden core is a small ball among broad golden hills. Walmart, which has no gold, floats in front of bright golden ground. **Where:** nothing dims the lands; see the per-land values set in Assets/Scripts/Frontier/FrontierGroundLayer.cs:317 (`_FrZone`). **Do:** while `FrontierCompaniesLayer.Into` is set, bring lands and rivers down to about a third. **Check:** `view=frontier inside=coca-cola wait=6` and `inside=walmart`.

### 4. Blue still colours water, shore glow and streams, not only mind (small; seen)
The sea, the glow round the coasts and the streams above the first view are blue, the colour of "knows". The contour lines are now grey. **Where:** Assets/Resources/Shaders/FrGround.shader:258 and 266; FrSea.shader (water colour, above line 70); FrRuler.shader:121. **Do:** turn shore glow and ruler stream to steel or pale grey of the same brightness, and pull the sea toward dark grey. **Check:** `view=frontier wait=3`.

### 5. The ground's tint is still typed twice (small; read)
Nothing visible today, but the person's stage can drift from the map if one copy changes. **Where:** Assets/Scripts/Frontier/FrontierPersonLayer.cs:1526 (`Tint`, mirrors `FrTint` in WhyFrontier.hlsl). **Do:** add a small check that compares the two. **Check:** run that check.

## Repaired since
- Work light is balanced per land and colour; 1980 now shows China, India and Africa clearly green (seen), and the excess of blue on rich lands today is gone.
- The person's card draws wants, fears and "stays" in one grey and says in words what the money is for (seen).
- The headline names green, red and blue in their colours (seen).
- Close up in Delhi, figures stay visible under Attention, somewhat dimmer than under People (seen).
- The two money rivers: the leap is higher and small streams keep most of it (read). See also below.
- The frames have now been looked at in this check; the picture is readable.
- The guided walk no longer speaks of ice and rose (read).
- Coloured card values such as "factory work" and a star's fortune are written in their colour (seen for work, read for fortune).
- Upright, pressing the European Union and the United States opens their cards, and hovering names the land (seen).
- Light colour now changes less on approach: the cheaper settings were taken (read, not measured).
- Land cards and the legend say when work shares are assumed, keep "≈" on the three work rows and say AI judged which work is which (read; legend seen for 1980).
- Walmart's people stand in colour layers; no yellow mixture and no gold (seen).
- In an opened company the legend uses the card's words; homes, cars and clothes are worded alike (seen, read).
- Unknown profit now reads "not published", on the card and at the body (read).
- Berkshire says its profit swings with share prices, and amounts that rest on judged work shares carry "≈" (read).
- Colours as light now come from one place in the frontier code and its shader include; the second gold named is no longer in the map (read).
- The people asked to find the shares are now spread evenly, not by chance (read).
- Before about 2005 a person lives from a group of work, not a 2025 job such as software (read).

## Could not be decided
- Whether a viewer tells the desire river from the fear river in two seconds: it needs a film without names and a person new to the map.
- Cyan and magenta spots where streams cross beside a company: none seen in one SoftBank frame and one United States money frame, too few to rule them out.
- Cost of a frame, above all with a company open: needs a quiet machine and the older build side by side.
