> *Design note from 21 December 2026, written before the part was built. It is the full reasoning behind the person in the river of money; what was built and where it differs: [CHAIN.md](../../CHAIN.md). The
> pictures and scripts it names were sketches made outside this repository; the app shows the result. Two things have changed: "the mountain behind" is the Tree now, and the web in front of the person became a field of
> chances, because the owner asked for that later ([direction.md](../direction.md)).*

# One person in the river: how to build it

Someone stands up to the belt in a river of money and holds both hands open in it. A hundred strands come. Eleven meet the hands, turn to blue light and run up the arms into the chest. The other 89 part round the body, close again behind it and pay everyone else.
In front hangs what they put out: a web that opens into the years. Above, what others see of them rises as white vapour, and most of it rains back. Far behind stands the mountain of causes. The river springs from the pool of their work, and the feelers of the web reach for the places that grow.

| Picture | Shows |
| --- | --- |
| `1-nurse.png` | first glance |
| `2-two.png` | a cashier and a founder |
| `3-handles.png` | four moments: as it is, ten times the river, one step rarer, asleep |
| `4-seen.png` | being seen |
| `5-inside.png` | from inside, with one's own hands |
| `6-phone.png` | first glance, upright |
| `film.png` | how it moves |
| `7-works.png` | the chooser: all 64 kinds of work |
| `8-kinds.png` | nine other kinds by the same law |
| `9-threads.png` | all fourteen threads: what else could go out |
| `10-pull.png` | the handles under a thumb |
| `bodies.png`, `skin.png`, `sheets.png` | proofs for the app (section 12) |

`python3 person.py [names]` drew all of them from the app's `web.json`. `flow.py` river, `web.py` web, vapour and causes, `parts.py` bodies, light and sky, `own.py` one's own hands, `places.py` camera poses for the app, `bake.py` the bodies for the app (`person-bodies.bytes`). No kind of work is built into the law; `one("surgeon")` draws a surgeon.

**What was decided.** One judge put the hand first, the other the body in the river. The owner's words decide: a person stands "in the middle of a value river" and acts "as a gateway", with "a spider web that flows out in front of them with feelers", and separately something that evaporates "into the fame cloud". That is the body in the river. Its fault was a wall: arms that shut the water off. Here the gate is open. Water goes round the body and between the fingers, and only what a hand holds stays. The hand is the last step of the way in, and the reason: the harder to replace, the closer the fingers.
- **Taken.** From the gate: the body, the hundred strands, the web ahead, the sky, the sleeper on the bank. From the hand: closing fingers, blue in the hollow of the palm, pay as an area of light, the founder's gold counted in years of a cashier, knots where pay begins, "never paid, reaches furthest". From the weir: ten people reached through one machine, years along one thread, others in the same river, "seen only by people they know". From the judges: the first line, the honest line under the handles, causes as fibres, feelers that break off before a dying place.
- **Refused, because each would make it a crowd or a lie.** Arms that shut the river, eddies, dew, empty spokes at the first glance, heavy rain over the web, a fan of nine arms, a pillar of fire in kilometres, a closed golden fist, galaxies as places of value, lane markings, glaring red banks, golden words, 5,000 followers for a nurse, a front view with a face, shares of causes that add up, words in boxes.

**What differs from section 10 of the mountain's recipe.** (1) The threads do not hang in the other hand. They spring from where they come from: head, heart, hands. Both hands are needed in the water. (2) The river does not narrow at the person. The gate is the two hands; how closed they are says how rare. (3) Threads nobody uses are not in the first picture; they hang as dots behind the word Future. (4) The camera stands 3.84 m away. The rest holds: river out of the pool, rings, vapour apart, gold from $159,692 on, mountain never out of the picture.

---

## 1. Space

Metres of the person. x to their right, y up from the water, z upstream, where they look. The water stands at the belt, the ground at y = -.93. A grown person is 1.72 m high.
In the app this is a root of its own under the parent of `ChainRoot.Transform`, not turned, with the scale `k`, so that the body lies exactly over the small figure on its pool: `k = .30/1.72 = .174` chain units a metre, upright `.42/1.72 = .244`. A pose of d metres is a pose of `d k` units.

---

## 2. The law of placing

### 2.1 The river: a hundred strands

```
W       = .42 (log10(flows) - 2)                          breadth: one notch of .42 m for each step of ten
sigma   = .0021 * 1.75^(log10(flows) - 5.955)             a strand is light e^(-d^2 / 2 sigma^2); at most .42 W/100, at least .0011
rest_i  = ((i + .5)/100 - .5) W + random(-.30 .. .30) W/100          i = 0 .. 99
```
| | flows | W | sigma | stay |
| --- | --- | --- | --- | --- |
| farmer in India | $1,130 | .44 | .0011 | 57 |
| cashier | $1.08m | 1.69 | .0022 | 3 |
| nurse | $900,900 | 1.66 | .0021 | 11 |
| nurse, ten times | $9.0m | 2.08 | .0037 | 3 |
| founder, 8% of a giant firm | $717bn | 4.14 | .0174 | 1 |

**Colour of a strand.** Sort all by `|rest| + N(0, .028 W)`. From the outside in: strands of matter, then life, mind in the middle. Whole strands that add up to a hundred (largest remainders): nurse 27, 54, 19. A strand thicker than 3 mm is a rope of `round(sigma/.003)` fine ones.

**Round a body** of half breadth a = .19, in a bed `C = max(W, 6a)`. This is the exact way of slow water round a gate in a channel; nothing collides and nothing needs steps in time.
```
al = pi a / C;   F = (phi + i s) pi / C,  phi from 0 up,  s = rest
z  = sqrt(cos(al)^2 sinh(F)^2 - sin(al)^2)        the root whose imaginary part has the sign of s
o  = asinh(z) C / pi;    x = Im o,  upstream place u = Re o
below the body, d = -u:  x = x0 + (s - x0)(1 - e^(-(d/.57)^1.6)),   x0 = x at u = 0
```
Test values (W 1.66, a .19, no random part, x at u = -1, -.2, 0, .1, .3, 1):

| strand | -1 | -.2 | 0 | .1 | .3 | 1 |
| --- | --- | --- | --- | --- | --- | --- |
| 0 | -.8217 | -.8221 | -.8222 | -.8222 | -.8221 | -.8217 |
| 25 | -.4096 | -.4347 | -.4405 | -.4381 | -.4261 | -.4082 |
| 45 | -.0857 | -.1816 | -.2036 | -.1339 | -.0859 | -.0751 |
| 50 | .0239 | .1591 | .1902 | .0174 | .0096 | .0083 |
| 75 | .4260 | .4497 | .4551 | .4530 | .4420 | .4248 |

**Round others who stand in it** (a = .24 at xw, zw): `x = xw ± sqrt((x - xw)^2 + a^2 e^(-((u - zw)/(2.4a))^2))`.

**Course.** Straight to 2.6 m, then a soft curve through (.20, 0, 5.0), (.35, 0, 8.0), (-.55, 0, 11.2), then up over the near shore of the pool of their work: shore + (0, -.72, -.66), + (0, -.37, -.17), shore. Breadth on the way times 1, .85, .55, .34, .24, .22. Below the person it bends `x = -.16 (-z - .45)^1.8` from z = -.45 on, and its light goes out from z = 0 to -2.7 (upright .15 to -1.18, handles -.02 to -1.22, upright handles .10 to -.86, two people .1 to -2.6 and .6 to -2.7, sky -1.0 to -4.2), so that it never runs under the eye. Far off it loses `e^(-(z - 2.6)/22)`. Upright: (.10, 0, 5), (.25, 0, 8), (-.45, 0, 11.2), bend times .3. Inside: (.05, 0, 5), (-.35, 0, 8), (.55, 0, 11), breadth 1, .80, .48, .28, .20, .18.
A brook narrower than the bed still finds its way round, because C never falls under 1.14 m.

**Springs** (only while a handle is used): the river rises from those who pay, 3.6 m ahead. One tenth of the strands for each of ten people, in their order from left to right. From 1.35 to .30 m before the spring a strand carries the mixture of the work, not yet one colour: whoever pays, pays for all of it. Only the river sorts it.

**Water.** Height `.010 noise(2.1x, 1.1z) + .006 noise(5.5x, 3z)`, drifting. Where the body breaks it, a bright edge 2 mm wide and one ring that runs away from .045 to .095 m.

### 2.2 Who stays: the hands

`n = round(100 share)`. The right hand takes `n - floor(n/2)`, the left the rest: those strands that pass nearest to the palm at z = palm + .10, right hand first. Under .5 of a hundred: one strand, .6 as thick, and the words "≈1 of N stays".
```
d = u - z of the fingertip that is nearest to the strand
sideways to the fingertip by   e^(-(d / (.30 + .9 |way to go| + .20 random))^1.6)
up from the water by           e^(-(d / .14)^1.5)
turned to blue light by        e^(-(d / 2.6)^1.6)
```
So they draw together like a funnel and change colour on the last two metres. Then: fingertip, hollow of the palm, wrist, elbow, shoulder, heart, side by side (28 mm apart in the palm, 17 at the wrist, 24 at the elbow, 30 at the shoulder), 1.35 times as thick (1.8 beside someone, 2.4 at the handles).

**The pose says how rare.** Wrists at x = ±(.385 + .055 rare), the left .10 further out and .17 further back, 28 mm over the water, z = .345. Finger curl `.20 + .13 rare`. In a brook the hands come together: all of it times `min(1, max(.13, .40 W)/(.385 + .055 rare))`.
In `person-bodies.bytes` this is the glide from pose `open` (rare 0) to `shut` (rare 4), and from there to `brook`.
Joints for the nurse, y from the ground: heart (0, 1.223, .061), front of the chest (-.008, 1.202, .164), nape (.003, 1.366, .042), right shoulder (.167, 1.27, .08), elbow (.397, 1.080, .143), wrist (.480, .958, .345), palm (.494, .969, .398), left palm (-.603, .969, .225), top 1.64. The file holds them for every pose (`places`).

### 2.3 What stays: light whose area is the money

One measure in every picture: `R = .098 sqrt(usd a year / 100,000)` metres, a round light at the heart, facing the eye. Of that the first $159,692 are blue; what is beyond lies in its middle as gold, `R_gold = .098 sqrt((usd - 159,692)/100,000)`, with an edge that melts into the blue (a point is gold while r < R_gold sqrt(1 + .34 N(0,1))).

| | a year | R | gold |
| --- | --- | --- | --- |
| cashier | 34,220 | .057 | |
| nurse | 100,200 | .098 | |
| ten times the river | 231,462 | .149 | .083 |
| one step rarer | 323,646 | .176 | .125 |

Each palm holds the same light, .36 as large, for half of the pay. Beads in the sky, the same measure.

**A body holds $376,000 a year** (R = .19). What is more rises over the head and is counted: one golden point for each $34,220, what a cashier keeps in a year.
`n = (usd - 376,000)/34,220`, `f = log10(1 + n)/log10(183,841)`. Ring of radius `.22 + .40 f`, its middle `.30 + .80 f` over the top of the head, leaning 24 degrees toward the eye, so that one sees that it is one. Point radius `min(.030, sqrt(.45 * 2 pi R * .075 / (n pi)))`. Under 60 they sit evenly as beads (AI lab worker: 20), more of them scatter by .045 R (boss: 506; founder: 183,840, of which 18 of 100 are in the rising stem, five arms that open: height t^.85, radius `.020 + R smoothstep(.34, 1, t)^1.5`, turn `72 g + 29 + 137.5 t` degrees).

### 2.4 The web

Middle H = front of the chest. Outward is time:
`r(years) = 1.9 (.24 + .76 ln(1 + 1.4 years)/ln 15)`: now .456, one year .923, two 1.168, three 1.335, five 1.565, ten 1.90 m.
Every kind of output has its own direction, the same for everyone: e degrees away from straight ahead, b degrees round from the top to the right.

| Thread | springs from | e | b | | Thread | springs from | e | b |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| good-name | head | 60 | -62 | | money-lent | heart | 44 | 48 |
| content (posts) | head | 57 | -38 | | rented-home | heart | 38 | 62 |
| made-once | head | 50 | -22 | | business | right hand | 28 | 75 |
| teaching | head | 45 | -7 | | hours | right hand | 18 | 64 |
| own-learning | head | 52 | 6 | | craft | left hand | 14 | -60 |
| founder-share | heart | 44 | 20 | | kin-care | heart | 33 | 113 |
| capital (savings) | heart | 36 | 33 | | votes-and-time | heart | 36 | -92 |

`dir = (sin e sin b, sin e cos b, cos e)`. End `E = H + dir r(10)`. Way: Bezier S, `S + (.7 z + .5 dir) .30 L`, `E - dir .42 L`, E, with S = the eye, the front of the chest or the tip of the middle finger. From inside, e is times .40, so that the web stands ahead and not above.

- **Thickness** `sigma = .0085 sqrt(pay / 100,000)`, at least .0013: its cut is the pay. Unpaid threads have the thickness of what they are worth (`worth`): a child 3.2 mm, thicker than savings.
- **Made of** its work: a cord in the colour of the largest part, a pale heart, beads of the other parts wound round it, one turn in .17 m.
- **May fail** (`fails` above .3): not a cord but loose grain. Not so the two that nobody ever pays for (`kin-care`, `votes-and-time`, where `fails` is 1): they are cords. And not the first thread of a kind of work (appendix): it pays already, so it is solid, with its knot at "now" and as thick as what they keep.
- **Knot** where pay begins (`until`): the larger of 1.5 sigma and 5.2 mm. Drops of money, one in .16 m, come only from the knot back to the body.
- **Silk** between neighbours at now, 1, 5, 10 years: `radius (1 - .36 t (1 - t))`. None to a thread that ends in a person, none at "now" to a hand. It hangs only between threads in use.
- **Care for a child** ends in the child's hand, wherever that is.
- **Threads not in use** (section 9): a dot in every 22 mm, small dots at the rings, an open ring where pay would begin.

### 2.5 Feelers and causes

**A feeler** goes from the end of a thread to a pool of the mountain, loose grain, because it has not happened. How much a place draws: `pull = clamp(.45 + 1.2 growth, .06, 1)`, growth a year, or `nextShare` where there is none. AI tools, data centres, slimming drugs 1.0; cloud .87; chips .76; care for old people .59; hospitals .54; cashiers .37; bank counters .29. Way: Bezier A, `+ .28 L` ahead, `.62` of the way, B.
Which: for each thread the place in its `reaches` with the greatest pull that is not already their own pool. At the first glance two feelers: that of the thread that pays most, and the one with the greatest pull. Nurse: shifts to care for old people, savings to AI tools. When a thread is touched, all its feelers. **Where a place shrinks** (`trend`) the feeler thins and breaks off at .6 of the way, before it.

**Causes** come from behind, from the left, into the nape: five bundles, `5 + 44 share` fibres each: luck 27, schooling 8, genes 24, parents 10, birthplace 27, in the colours of what they are (mind, mind, life, matter, matter), luck on top. Way: (-4.65, 1.05, 1.18), (-2.88, .85, 1.00), (-1.36, .59, .60), nape. Upright: (-1.92, .51, 1.53), (-1.19, .53, 1.05), (-.54, .50, .53), nape. Each bundle spreads .34 m high far out and .034 at the nape. No number stands beside them; they overlap.

### 2.6 Being seen

Height over the water `y = .65 + .94 (log10(followers) - 2)`: 100 followers stand as high as one's own head, 214 at .96, 1,000 at 1.59, 10,000 at 2.53, 100,000 at 3.47, a million at 4.41, ten million at 5.35 m. The sky is a curtain through the person, x from -3.4 to 10.3, .7 m deep (so it has depth when one climbs, and a step is still a step).
One point for 1,000 accounts: 223,492 points, 24,780 of them over 10,000 followers, 2,680, 181, 7. Between the counts the same slope goes on. Below 5 steps they gather in banks, stars do not. Under 1,000 followers nobody counted: haze without points, that thins out over 1.2 steps.
**A post** rises to its views on the same scale (Instagram 7,362: 2.40 m), spreads, and falls back as rain; 5 of 100 grains stay. At the first glance it is small: .42 m high, light, at the end of its thread.
**Beads** hang where money comes of it (5,000 followers $6,000, 100,000 $16,000, a million $69,000) and one on the ground: their shifts.

### 2.7 Others

- **Child**, about six, 1.10 m, on the right bank: x = W/2 + .72, z = 2.3, turned to 212 degrees (upright W/2 + .27, .75, 236; inside W/2 + 1.22, 3.5, 222).
- **Those who pay** (handles only): z = 3.6. One: .84 m high; ten: .70 to .82, side by side over 1.01 W. Beyond ten the figures stay ten and the word says how many.
- **The machine**: a ball of grain, radius .085, matter outside, mind in its core of .045, at (.60, .66, 1.70). The thread from the hand ends in it, and ten thin ones go out to ten people.
- **What is owned catches by itself.** Whoever is paid "while asleep" (`scale`) stands dry on the left bank, x = -(W/2 + .50), z = .30, turned 26 degrees, hands behind the back. A ball like the machine lies in the water at (0, .055, .10), catches their strands, and a thread with drops brings the money to the heart.
- **The founder** has people instead of the ball: 23 at work in the water, as large as he is, in rows of 5, 6, 6, 6 at z = 1.6, 3.3, 5.3, 7.6. Each has the light of their own pay. From the hands of each a thin gold thread goes to his heart. They are a sign for all who work there, not a count.
- **The queue** beside a cashier: those who could stand there as well. As large as the cashier, on the outer bank .39 m from the water, one every .95 m from 1.35 m ahead on, light .17 and each time .88 of it. As many as the rarity allows: `rare < .5`: six; `< 1.5`: four; `< 2.5`: two; above: nobody.
- **Two people** on one ground, the camera straight behind both: rivers side by side, .45 m between the banks, together centred. x_left = -T/2 + W_a/2, x_right = T/2 - W_b/2, T = W_a + .45 + W_b; both .7 m nearer than the middle of the stage. Whoever is dry stands .29 m outside the outer bank. Camera .9 T away, at least 4.2 m.
- **Others in the same river**, from inside only: two at work ahead, at (-.62, 4.3) and (-.36, 6.3), light .3.
- **Asleep**: on the bank at x = W/2 + .39, turned 78 degrees, one arm under the head, the other hand slack at the water. No strand turns blue.

### 2.8 The mountain behind

The chain's own root, made small and drawn back. Position, size and turn come from fitting it to the pictures (`places.py`); the largest miss is 9.5 px.

| | first glance | inside | upright |
| --- | --- | --- | --- |
| pool of their work at, m | (.18, .28, 13.50) | (.58, -.42, 15.39) | (-1.80, -.45, 11.01) |
| metres a chain unit, s | .550 | .614 | .384 |
| turn, Unity Euler | (-23.9, -3.5, 2.8) | (-11.6, 8.2, 1.1) | (-5.3, -6.5, -.4) |

`root = pool - s R(turn) q`, q = the pool's place in the chain. As local values beside the stage: position times k, scale `s k` (.096, .107, .094). For another kind of work q changes and nothing else: the river always springs from the same part of the picture, and the mountain stands behind it, left or right of it as it comes. If the peak would leave the picture, turn it about the pool until it stands at least 8 % inside.
It leans toward the eye, at the first glance by 24 degrees. That is on purpose: from so low one would see its pools as slits.
When the viewer turns by an angle, the mountain turns about its home pool by .8 of it. So it stays the horizon and never leaves.

---

## 3. Every mark and its meaning

| Mark | Meaning | Field |
| --- | --- | --- |
| a strand | one of a hundred parts of the money that runs past in a year | `flows` |
| breadth of the river | how much runs past, one notch a step of ten | `flows` |
| colours of the river | what the work is made of: things, care, knowledge | `tiers` |
| strands that turn blue | what stays | `share` |
| how far the hands reach, how closed the fingers | how hard to replace | `rare` |
| light in the chest | what stays, by area; gold is what lies beyond the pay that one in ten reaches | `keeps`, `goldFrom` |
| golden points over a head | more than a body holds, each a cashier's year | `keeps` |
| a thread | one thing they put out | `outputs` |
| its thickness, its knot | what it pays, when it begins to | `middle`, `until` |
| loose grain | may fail, or has not happened | `fails` |
| dots | could be, is not | |
| drops on a thread | money on its way back | |
| silk | the same year on all threads | |
| a feeler | a place that grows and is not reached yet | `reaches`, `growth` |
| white | being seen, never money | `fame` |
| a blue bead in the white | money that came of it | `income` |
| red ball with a blue core | a machine, or a thing one owns, that works alone | |
| bands from behind | what made them | `behind` |
| pale ring with a dot | one can take hold of this | |

Feet of matter, a body of life, head and hands of mind: the clock in small. No face, no sex, no skin colour, nobody seen from the front except children and those who pay, far off.

---

## 4. Light and colour

The app's own colours, those of the mountain: matter (1, .10, .06), life (.16, 1, .22), mind (.20, .42, 1), gold (1, .68, .22). Vapour (.93, .96, 1), silk (.56, .66, .86). Light that stays: `.86 mind + .12`.
Glow starts at .9. **Only six things may cross it:** the light in the chest, the palms, a strand that stays while a wave runs through it, knots, gold, a fresh post. All else under .8.

What it should measure (largest channel, 0 to 255: middle, best tenth). Trust these more than the raw numbers of the sketch, whose tone curve is another one.

| | | | |
| --- | --- | --- | --- |
| background | 13 | light in the chest | 240, 252 |
| river near the body | 102, 144 | caught strands | 137, 170 |
| river far off | 113, 135 | body | 116, 131 |
| thread of savings | 36, 128 | silk | 25, 86 |
| the post | 202, 234 | its rain | 42, 59 |
| feeler to AI tools | 44, 161 | causes | 29, 69 |
| child | 134, 172 | ring of the mountain | 206, 255 |
| pools of the mountain | 40, 60 | | |
| *two:* ring of the founder | 169, 250 | his threads | 180, 199 |
| those at work | 85, 126 | those in line | 61, 94 |
| *seen:* thick cloud | 173, 194 | thin air | 48, 107 |
| *inside:* own palm | 255 | own arm | 216 |

**Calm, as a number** (share of the picture over 200, over 120, under 24):
first glance 1.1, 7.1, 57 · two 1.7, 7.6, 43 · handles 2.0, 8.0, 53 · seen .5, 5.3, 50 · inside 4.1, 11.6, 31 · upright 1.9, 8.3, 51 · threads .9, 3.9, 80. It is brighter than the mountain (under 1, under 3, 70) because one stands in it. More than these it may not be.

**Dimming by view.** River `rest`: first glance .60, two .52 and .46, handles .46, asleep .42, sky .34, threads .26. Within it matter .70, life 1, mind 1.05: calm banks. Light of a strand: a broad faint band of half breadth .36 W/100 (`.052 + .05 pulse`), over it the strand (`.040 + .50 pulse`), `pulse = (.5 - .5 cos 2 pi q)^7`, q = u times .34 to .60 plus chance and time. Caught: `.44 + .62 pulse`, in the arm `.55 + .75 pulse`.
**Mountain behind:** pool of their work 1, a pool a feeler reaches .95, stair .55, all other .26, ring and gold .75. In the threads view .10, in the sky .10.

**Body**, dark so that it hides what is behind it: hull `.010 + .030 lamp^1.2 + .035 up`, edge `(1 - face)^3.2 (.20 + .75 lamp)`, lamp from (.35, .45, 1), specks on cloth and skin, a dark seam at the knee, under water times `.42 e^(3.2 y)`. From within, blue: `.34 e^(-(d/(.115 + 1.15 R))^2)` round the heart.

---

## 5. What moves, and how fast

Nothing stands still, nothing hurries. All of it is a function of the flow clock.
- River: the light in it runs .55 m/s, in the arms .35. Rope strands of a giant river the same: large rivers do not run faster.
- Drops of money come back at .4 m/s, light runs out along threads at .3. A thread gets one run of light every 3 s.
- Breath: chest out by 3 mm in 4 s. Light in the chest swells by 3 % with it. Fingers give way by .02 of a curl when a wave of light lands.
- A post every 9 s: up in 3.4 s, down in 5. It is the only thing that has a beginning and an end, so it is what the eye finds after a while.
- Founder: one drop of gold on each thread in 4 s, the ring turns once in 90 s.
- Silk sways by 6 mm. Feelers: grain wanders to the place and fades there, 6 s.
- The camera drifts by ±2 degrees in 40 s once nobody has touched it for 6 s. The body never turns.
- First visit: the six lines of `film.png`, four seconds each: "Money runs by." "Eleven strands meet the hands and light up." "They fill the hollow of the hand and run to the heart." "What they put out goes ahead. From the knot on, it pays back." "A post rises. By tomorrow half of it has rained back." "Asleep. Nothing stays; two threads go on." Any touch ends it and shows all.

---

## 6. Words

First glance: at most twelve names with the title, one line of twelve words, no more than one number a label, "≈" before what is worked out. All by rule:

| Where | Words |
| --- | --- |
| title | "A nurse" (appendix) |
| line | "Money runs through every hand. / The harder to replace, the more stays." For an owner: "What is owned catches by itself." |
| right hand | "11 of 100 stay", under it "≈$100,000 a year, thanks to a licence and years of training": `gate` up to the first colon or semicolon |
| the same, if `gate` begins with "nothing" or `rare` is under .5 (owners excepted) | only the sum, and a name of its own: under .5 "Anyone could stand here", "after a few days", above "Many could stand here", "after months of training", then what `gate` says after its colon (fast food and phone assembler: only that, it says the time itself) |
| beside someone, after the share | from `scale`: "until the shift ends", "piece by piece", "day and night" |
| a share under .5 | "≈1 of 2,400 stays" |
| pool of their work | its name, "≈$900,000 a year for each nurse, for things, care, knowledge", the three words in red, green, blue: the only key the picture needs |
| below the body | "89 run on", "and pay everyone and everything else" |
| a thread | its name, and when: "pays at once", "pays in ≈10 years", "may pay in ≈2 years" (`fails` above .5), "never paid", "3 of 4 get nothing" (no year known) |
| a child | "never paid, reaches furthest" |
| a feeler's place | its name, growth in words: "4 times as large in ten months", "grows 11% a year", "13% fewer by 2035" |
| causes | "What made them", "luck, schooling, genes, parents, birthplace" |
| `stock` rows | "a pile of savings, not a year's flow", and no comparison of the river with others |

Sums in two digits. Letters 34 for the title, 19 for the line, 17 names, 14 what is under them, at 900 px height; (240, 243, 250), (222, 226, 236), (152, 160, 176). Coloured words (238, 104, 84), (98, 214, 122), (132, 170, 255). Never gold words.
Names stand in the dark beside their thing. Over the river the light steps back behind them by half, softly; no plate, no box.

---

## 7. The five doors

The five words at the foot of the screen stay what they are. While someone is open they ask about this one person, and each is a door to a view. No new interface.

| Word | Question | View | Line | Camera, metres: target, distance, pitch, yaw |
| --- | --- | --- | --- | --- |
| People | Who stands here? | first glance, 1 | see above | (.54, .64, .83), 3.84, 10.6, -23 |
| Money | What stays in the hand? | in the river, 5 | "In the river" | (.13, .22, .85), 1.26, 14.5, 0; then the palm (.32, .03, .54), .41, 52.7, 13.2 |
| Power | Why does so much stay? (share under 5: so little) | the handles, 3 | "Pull the bank, the fingers or the night." | one person: (0, 0, 1.72), 4.8, 35, 0 |
| Attention | Who sees them? | the sky, 4 | "Each point is 1,000 accounts. Each step up, ten times the followers." | (3.45, 3.32, -.37), 9.13, -7, -1.1 |
| Future | What else could go out? | all threads, 9 | "Tap a dotted thread, and it grows." | (.02, .85, 1.04), 3.36, 13.4, -.5 |

Two people: (.45, .67, 0), 5.63, 12, 0. Upright first glance: (.18, .50, .86), 5.56, 22, -13.6. All for the app's lens of 45 degrees, fitted so that they show what the pictures show.
From door to door 1.6 s. What a door does not need sinks first (.4 s): in the sky web, causes and mountain; at the threads the river goes to .26.

**One zoom.** The wheel, two fingers or two hands move along one way: first glance 3.84 m, over the shoulder 1.26, own palm .41, everything between mixed by the logarithm of the distance. From 1.1 to .55 m before the nape the body fades and one's own hands come in: one steps into them. Out beyond 1.4 times the first distance one leaves (section 10).
Turning: ±35 degrees, pitch 4 to 40 (in the sky down to -12). Let go and it stays; the next door sets it right.

---

## 8. The handles

In 42 kinds of work what stays follows from three things: how much runs past, how hard to replace, in which land. They explain 86 of 100 of the differences. The first two are handles; the land comes with the work. The third handle is the night.

```
keeps = own keeps * 2.31^log10(times the river) * 3.23^(steps rarer),   never more than .85 of the river
```
.85 is the largest share there is in the data. Without this cap the pattern promises more than runs past.

Strands that stay, for the nurse (own rarity 1.72):

| rarity \ river | x .1 | x 1 | x 10 | x 100 | x 1,000 |
| --- | --- | --- | --- | --- | --- |
| 1 | 21 | 5 | 1 | ≈1 of 390 | ≈1 of 1,700 |
| 1.72 | 48 ($43,000) | 11 ($100,000) | 3 ($230,000) | 1 ($530,000) | ≈1 of 730 ($1.2m) |
| 2.72 | 85 | 36 ($320,000) | 8 ($750,000) | 2 | ≈1 of 230 |
| 4 | 85 | 85 ($770,000) | 37 | 9 | 2 |

| Handle | Where | How it is pulled | What answers |
| --- | --- | --- | --- |
| **the bank** | pale ring at the right bank, z = -.45 (upright -.02, always 44 points inside the screen) | sideways. .21 m of the bank is ten times the river; a line runs from where it was to where it is, a soft catch at whole steps. From a hundredth to ten thousand times | strands spread and thicken, those who pay step in one after another, the machine appears at three times, strands go dark from the outside of the hand |
| **the fingers** | pale ring round the right hand | up closes, down opens, 84 px a step (finger 64 points), 0 to 4 | fingers close, the hands reach out, strands turn blue one after another, nearest first; in the chest the light grows. The words of `rareIs` run beside the hand |
| **the night** | pale ring round the head | a tap | they lie down (2.2 s): the body loosens into its specks, .4 m of drift, and gathers on the bank. Caught strands go dark, then the threads that need hands. Threads with `asleep` stay and get brighter by a quarter. "Nothing stays here", "savings of $40,000 bring ≈$2 a night" |

For someone who owns, the ring of the fingers lies round the thing they own, and the night changes nothing: they lie down, and it goes on catching. That is what owning is.
What can be taken is taken within 28 px of a pointer, 44 points of a finger. While it is held, the camera and all else rest, and the river follows at once: the law is a formula, not a simulation. Numbers count along ("≈3 of 100 stay, each ten times as heavy"). Two taps on a ring bring it back; so does the word "As it is", which stands in the row while anything is pulled.
Always under it: "Worked out from a pattern in 42 kinds of work. One person can be four times off."
When a pull comes near another kind of work (within .15 steps of rarity and .3 steps of ten of the river) its name appears under the title, "as a surgeon", and a tap on it goes there. So the handles and the chooser are one field.

---

## 9. Choosing, comparing, threads, night, posts

**Another kind of work** (`7-works.png`). The title is the button. The stage sinks to .08, and all 64 stand in one field: to the right harder to replace, up more money runs past. `x = rare / 4` of the breadth, `y = (log10 flows - 2.9)/10.6` of the height. Each is the light of what stays, 8 px radius for $100,000 (gold inside by the same law); firms, states and whoever keeps over $3m a year are a flat ring, gold or steel, because no body holds it. Lights step aside until none lies on another. One's own is in a white circle. 34 names, chosen by weight, in the dark beside their light; the others say theirs when pointed at. Tap: the field goes, the same person changes. The river takes its new breadth, colours sort themselves anew, fingers open or close (1.6 s). One sees what the change of work is. Typing in the search finds them too.
A firm or a state opens no person. It goes to its pool on the mountain.

**Beside someone.** The row at the foot has the words "Asleep", "Beside someone", "Another work". "Beside someone" opens the same field with the line "Beside whom?". Then both stand on one ground (2.7), each with name, share and sum above, and under them what one can count: "Each golden point is what the cashier keeps in a year: ≈184,000 of them", or, if nobody has gold, how many of one's lights fit into the other's: "≈3 times the cashier's". "As much money as in ≈665,000 rivers like the cashier's", only when the river is more than three times as large. The handles work on whoever is touched. The word becomes "Alone".

**Threads** (`9-threads.png`). The five used ones are solid, the nine others hang in their places as dots. Tap a dotted one: it grows out of the body through the years, .35 s from ring to ring, gets its knot and its first drop, and the silk takes it in. Pull the end of a used one back to the body, or tap it and "Let go": it unravels into dots. Pull its end sideways: low, middle, high of what it pays (`low`, `middle`, `high`), three catches, the thickness follows. Touched, a thread says one line at the foot: what it needs (`needs`), when it pays, how it grows (`growsHow`), and shows its feelers. What is said there are the words of the data.
At the start everyone has the thread of their work (appendix), savings (.4 of what they keep in a year), posts to 214 followers and a child; whoever is of the class "knowing" also teaches one evening a week. For the nurse these are the five of the pictures. Only the first is a fact of the work; the others are assumed, the card says so, and a tap takes them away. Oneself has what one has said. Beside someone nobody has a web: it would be a crowd.

**Night**: the tap on the head, the word "Asleep", or the key N. It holds in every view: in the river one's hands lie slack and nothing turns blue; beside a founder the cashier lies down and he goes on standing in gold. That is the picture of the whole.

**A post.** Pull the end of the thread of posts upward and let go, or tap it. The person lifts that hand (pose `send`), the camera goes to the sky, the vapour rises to its views and rains back. Half of what will ever see it is gone after 52 minutes on X, 18 hours on Instagram, 11 days on YouTube: the tapped word changes it, and the fall slows. One's own light, the name, lies at one's followers; each post lifts it a little, and when none is sent for 20 s it sinks by a hair. "Who stops, sinks."

**Climbing into the cloud of fame.** Drag up, scroll, or tap a line of the scale: the camera climbs in the same column, step by step of ten, .9 s each, the person small below, the river a thread. At each step three things: how many are up here, what it pays, and who gets further: of 100 accounts over 10,000 about 3 pass 100,000 in a year, of 100 over that about 1 passes a million. Mist, then single lights, then a few with much black between them. At ten million the few points have names: they are the ones of the map's fame cloud, and one more step flies into it (`Where`, Attention). Down again by dragging down or with "Back to the ground".

---

## 10. Getting in, and out

**From a step of the mountain.** Zoom in on a pool, and the points of light on its shore become figures (mountain's recipe, section 10); a tap on one is the way in. The card of a pool lists who works there: "Stand in the river" with the kinds of work whose `at` is this pool (62 of the 64 have one, at 37 pools). Income tax and a member of Congress stand in no pool: their river comes out of the dark.

| Seconds | |
| --- | --- |
| 0 to 1.45 | the camera flies to the figure on its pool, .8 units away; all other light sinks |
| 1.45 to 2.4 | the mountain draws back behind the person: position straight, size by its logarithm, turn by slerp. The pool slides from under their feet, and out of it, longer every frame, runs the river |
| 2.4 to 3.0 | hands go down into the water, strands turn blue, the chest lights up |
| 3.0 to 4.4 | the web grows ring by ring, silk last; causes come from the left |
| 4.4 to 5.4 | feelers reach the mountain; words, the title first; the first post |

**From the map.** Pick a person, then the word Why, or "Why this much?" on the card. Their kind of work is found by what the map knows: `Farming`, `Making`, `Serving`, `Knowing` name the candidates (class in the appendix), the nearest is the one with the smallest `|log10(income / keeps)|`, plus .5 in another land. Rarity and share are those of the kind, the light in the chest is theirs, and the river is `income / share`. "As a nurse" under the name says that it is a likeness. At home, at school, retired: no river of their own. They stand on the bank with free hands; care, learning, savings are lit. It begins with the figure at the same place and in the same size on the screen and ends as from the pool. The word Where goes back to the same person.
The map's own scene tells what a dollar does once they have it; this one why they have it. There gold is all that is saved; here only what is beyond nine in ten. The card of each says so in half a line.

**From "Place me".** The panel gets one row, "What you do", which opens the field. The white button's next step after "Go to me" is "My river". Income, savings, followers, age and land come from what one has said, live, with every dial. The title is "You". Savings, posts and the own light at one's followers follow at once. Nothing is saved.

**From the search.** "nurse" finds the person, "NVIDIA" its pool.

**Out.** Escape, the back key, a tap on the mountain, or pulling back beyond 1.4 times the first distance: threads fold in, the river runs dry from the person to the pool, the mountain comes forward and takes them back onto it (1.6 s). The picked thing is then their pool.

---

## 11. Upright, finger, headset

**Upright** (`6-phone.png`, `10-pull.png`).
- From higher and further, the river comes from the upper right in one bend, the mountain stands above the person. Title above, the sentence below: the thumb's part stays free.
- Nine names instead of twelve ("Hospitals", "89 run on" and the list of causes go into the first tap). Letters 50, 33, 27, 21 at 900 wide.
- **Handles lie under the thumb** as three lines: "More runs past", "Harder to replace", "Asleep". The same marks as on the body: ring, dot, line, ticks. Only the ring that is being pulled shows on the body, so that nothing is hidden by the finger and nothing is there twice. The river ends above the lines (it fades from z = .10 to -.86). Pose (0, -.33, 1.49), 6.90, 35, 0. Pulling the bank itself works as well.
- Money: not two hands but one, the right, filling the lower half (third frame of `film.png`). *Not drawn upright.*
- Two people: side by side on one ground that is wider than the screen; the thumb pulls it, it catches at one or the other, a fifth of the other stays in sight. *Not drawn.*
- Threads: only the used ones and the touched one have names; what it is stands in the line above the five words. Sky: numbers at both edges, the beads a finger's breadth from the right, one step more in height. *Not drawn.*
- A third of the points, half the pieces of a strand, bodies one level coarser, 14 at work instead of 23.

**A finger** meets the same things as a mouse: the rings, lines and ends of threads are parts of the interface (`RulerTouch` as for the ruler's ring), so the camera does not hear them. The camera itself reads only a mouse today; for a touch screen it needs one finger beside the rings to turn and two to zoom (section 13).

**Headset.** The stage is life-size: a pose 1.1 m from the target (0, .345, 1.065) puts one's eyes .62 m over the water, where they are when one stands up to the belt in it.
- No body is drawn: one is it. Tracked hands move the net of the own hand (26 joints); arm to the elbow, green from the sleeve on. Skeleton lines are off here.
- The river parts round where one really stands (head seen from above, up to .6 m to the side), 1 s late, so it flows.
- **Strands meet the real hands.** Palm up and within 8 cm of the water: those nearest to it turn blue. Palm down or out of the water: nothing stays. That is the whole lesson, in the body.
- Rarity: pinch the ring at the right wrist with the left hand; from then on the own curl of four fingers is the handle (.20 to .72), until it is pinched again. Bank: pinch it and pull. Night: palms down for 3 s, or the word.
- Look up and the sky is there; no need for a door. The light in the chest lies a good 30 cm under the eyes: one sees it on looking down.
- A left palm that faces the eyes opens the app's menu today. In the river that must wait until the hand is higher than 25 cm under the eyes.
- 20,000 points as on a phone; no glow wider than a hand.

---

## 12. How it is built

`Assets/Scripts/Frontier/Person/`, all found by reflection as `GraphLayer`; those that draw at Order 82 to 88, after the chain (50 to 80).

| File | Does |
| --- | --- |
| `PersonNet` | reads `Data/frontier/web.json`; kinds, outputs, places, causes, fame; the nearest kind for somebody from the map |
| `PersonLaw` | section 2 and 8 as plain functions without Unity; the tables there are its tests |
| `PersonState` | who, river, rarity, night, threads and their size, beside whom, door; one event `Changed`. Knows nothing of drawing |
| `PersonRoot` | the root in metres, `Open` 0 to 1, poses, the one zoom, the way in and out, the mountain behind |
| `PersonBodies` | nets from `person-bodies.bytes`, glide between poses, own hands |
| `PersonRiverLayer` | table of ways, strands, drops, edge of the water |
| `PersonWebLayer` | threads, silk, knots, money, feelers, causes, dots |
| `PersonSkyLayer` | post, mist, stars, beads, golden ring |
| `PersonHandles` | rings and the thumb's lines, as interface |
| `PersonWords` | sentence, questions, names, card |

**The table of ways.** `_PerWay`, RGBAFloat, 128 x 320 (160 rows for each of two people), laid on the CPU: x, y, z, metres travelled. Rows 0 to 99 the river (a caught strand has its whole way in its row, to the heart), 100 to 113 threads, 114 to 123 feelers, 124 to 128 causes, 129 to 151 the founder's threads or those out of the machine. `_PerLook`, 4 x 320: colour, half breadth, light, nearer to the eye by, where it turns blue, chance. It is `ChainWay` with another table. Silk has no row: its vertex shader reads the two threads at the ring and hangs between them (2.4). A fibre of a cause is the row of its bundle and an offset out of its number. Places along a strand not evenly: 14 from -3.9 to -.6, 46 from there to 1.0, 12 to 2.6, 24 to the pool. While a handle moves it is laid again each frame: 100 x 60 values of 2.1 and 9,600 places. Else never.

**Strands are strips, not points.** One mesh for good: strand, piece, side; 100 x 96 x 2 = 19,200 triangles (upright 9,600). The vertex shader (`PerStrand`) reads its place and both neighbours, turns the strip to the eye, and never makes it thinner than sigma .55 px: thinner strands lose light instead, `light *= sigma/.55`. The pixel shader makes band, strand, filaments of a rope and pulses from `u`, side, clock; Blend One One, no depth written. Once strands lie more than 8 px apart each opens into seven fine ones. Threads, silk, causes, the machine's threads are the same shader. A loose thread: the same strip broken into cells of 3 mm along it, each with one grain by chance.
Light inside the arm shines through the skin: for the depth test only, the place is moved toward the eye by .08 m in the arm, .20 from the shoulder on, .17 for the heart.

**Bodies are nets, not points.** `person-bodies.bytes` (2.1 MB) into `Resources/Data/frontier/`. Eleven poses of one net: `open`, `shut`, `brook`, `stand`, `own`, `asleep`, `send`, `work0` to `work3`; three levels (19,220, 5,444, 2,642 triangles), a child (11,596), a right hand with 30 cm of arm (15,040 and 4,849; `open`, `shut`, `limp`; the left is its mirror). Head of the file: 4 bytes length, JSON with `poses`, `box`, `levels`, `places` (joints of each pose), `hand`, `arrays` (type, shape, at); then the arrays, little-endian. Places are ushort in the box. Two poses at a time in the vertex data, mixed in the shader.
Shader `PerSkin`, opaque, queue 2010 like `ChRock`: hull, edge and heart light of section 4, and the specks made in the pixel shader (`skin.png` shows it beside the sketch): in cells of 9.8 mm of the place the point has in pose `stand`, one speck a cell at `cell + .5 ± .4`; look at 2 x 2 x 2 cells; it counts when it lies within half a cell of the skin; its distance in pixels from `ddx`, `ddy` of that place, light `e^(-px^2/.38) (.5 + .9 chance)`. Lying down: cells drop out by chance and drift, while those of the other pose come in.

**Crowds that are counted are sheets** (`sheets.png`). 184,000 golden points and 199,000 points of mist must be so many and cost none. A strip or a quad knows how many points lie on a square metre of it, rho. In a cell of size c (ring 10.5 mm, mist 2.2 px) there are `m = rho c^2`. Throw the dice: a cell shows one point when the dice are under m. From about one point a cell on (`smoothstep(.35, 1.1, m)`) their mean light instead, with a grain of `1.6 / sqrt(points in this pixel)`. The brightest sixteenth is always thrown by itself: that is what glitters. Ring: a closed strip along the circle (82 of 100 points: 70 of them within .014 R, 30 within .060 R) and five strips for the stem. Mist: a picture of 400 x 64 cells made once on the worker thread by placing all 198,713 points; its sum is the count.

**Points.** `PerGrain`: `ChFlow` with this table (one triangle a grain, runs along its way).

| Part | How | Points, wide | Upright, headset |
| --- | --- | --- | --- |
| River, a hundred strands | strips | 0 | 0 |
| Single drops on the water | `PerGrain` on the rows of the river | 9,000 | 3,000 |
| Threads, silk, causes | strips | 0 | 0 |
| Drops of money, dots, beads of the other tiers | `PerGrain` | 4,500 | 1,500 |
| Feelers, two | `PerGrain`, 2,200 each | 4,400 | 1,400 |
| Post with its rain | own small shader: birth, way and curl from a number | 14,000 | 4,600 |
| Bodies, hands, child, others | nets | 0 | 0 |
| Light in chest and palms, knots, beads, handles | discs in a shader | 0 | 0 |
| Golden ring and stem; mist | sheets | 0 | 0 |
| Accounts over 10,000 followers | grains, one for 1,000 (upright one for 3,000) | 24,780 | 8,260 |
| The machine | grains in a ball | 1,500 | 500 |

First glance, inside, threads ≈32,000 (10,500); handles ≈16,000 (5,000); two ≈12,000 (4,000); sky ≈45,000 (15,000). The stage may use 60,000 (20,000). The mountain behind it a third of its own, 48,000 (16,000): shuffle each of its grain meshes once and draw the first third (`SetSubMesh`).
Triangles: first glance ≈60,000; two people at the middle level with 29 others at the coarsest ≈130,000 (upright 14 and 6, ≈80,000).

---

## 13. To change in what is there

1. **Data.** Run `Tools/frontier/build_web.py`; `Assets/Resources/Data/frontier/web.json` does not exist yet. It writes `at`, the pool of each kind and each place. Add `title` and `payer` (appendix).
2. **`ChainRoot.Behind(position, scale, turn, much)`**: mixes the root's own place with one behind the person. While `much` is over 0, `Turned` goes to 0 and rests.
3. **`_ChShow.z`** (pixels at distance 1) must be multiplied by `ChainRoot.Transform.lossyScale.x`, else every fall of the small mountain is drawn ten times too thick.
4. **Light of the mountain** through `ChainState.BodyLight` and `StreamLight` (section 4). They count only while no node is picked, and a pick of Kind `work` lets the chain's go: good. `ChainNamesLayer` hides its names by `1 - PersonRoot.Open`.
5. **Pick**: Kind `work`, Id `work:hospital-nurse`. Never the bare id: `nvidia`, `tsmc` and fifteen more are nodes of the chain too, and `ChainLayer` looks picks up by Id.
6. **Cards.** `FrontierCards.RegisterWhy` holds one writer. Make it a list, the first that answers counts.
7. **Words.** While the stage is open, `FrontierMode.Words[Why]` is the person's own `ModeWords` (Sentence, Questions, Key null, Light "Each strand is one of a hundred", Find, Aside true: the row of 9 stands where the years stand), and the chain's again afterwards. `FrontierState.LensChanged` moves between doors.
8. **From the map.** `FrontierMode.Set` flies to where Why was left. So, in `Changed`, call `FrontierMode.Forget(Mode.Why)` when a person or the viewer is picked, and wrap `Opening[Why]` to give the person's pose; the pick stays, because it has no `Stand`.
9. **`FrontierPlaces.Meet`** opens the stage for Kind `work`; `FrontierSearchables.Register("work", ...)`; the word beside a hit: "a person".
10. **Camera.** `CameraRig`: a least pitch that a part can set (now 5 in three places; the sky needs -12); `Turns`, so that a plain drag turns round the person and does not pull the ground; a second source for `HandleInput` from `Touchscreen` (one finger turns, two zoom). `Ground` and `Floor` are null in Why; leave them so.
11. **White button** (`FrontierLensBar.Steps`): a fourth, "My river". Row "What you do" in `FrontierYouPanel`, `FrontierYou.Work`. Tile "One person" on the sheet "Ways to see" (`HudViews`), a row in `HudHelp`, key N.
12. **Headset.** `XrHand` is private to `XrRig`: give out joints, pinch and a flag "holds something", so that the pinch does not pull the world; the menu's palm rule of section 11; no skeleton while own hands are drawn.
13. **Shots**: `FrontierShots.Setting` for `work=`, `door=`, `river=`, `rarer=`, `asleep=`, `beside=`, `climb=`, `threads=`.

---

## 14. Order of work

1. `PersonNet`, `PersonLaw` with its tables as tests. 2. Root, poses, bodies; a grey river: does it stand in the picture as in `1-nurse.png`? 3. Strands with who stays, light in the chest. **Now it must already explain itself without words.** 4. Mountain behind and the way in and out. 5. Web, feelers, causes. 6. Handles and night. 7. First words, doors, chooser. 8. Two people with sheets. 9. Sky and climbing. 10. Own hands. 11. From the map, "My river". 12. Upright, then headset.

---

## 15. Checked, and how to check the app

**Checked in the sketch.** Nine kinds from a farmer in India ($1,130 a year) to a founder ($717bn) by the same law, brooks, dry owners, golden rings. No word touches another in any picture. Bodies: at most 1.1 % of the points of any pose more than 3 mm off the skin. The skin without points beside the one with points. Ring and mist from sheets beside the real points: the mist sums to 197,817 of 198,713. The lens of 45 degrees: the mountain within 9.5 px of the pictures.

**To check in the app.**
- Cover the words, ask a stranger for five seconds: what is this person standing in, what happens to it, where does it end up. Then: which of two keeps more, and why.
- Count: 11 blue strands for the nurse, 3 for the cashier, 100 in all.
- Pull the bank to ten times: 3 strands, $230,000, gold in the chest. Rarer by one: 36.
- Night: no blue strand, two threads left.
- The same money, the same area: the bead of the shifts in the sky is as large as the light in the chest.
- Calm: the numbers of section 4.

**Weak spots**
- A hundred strands, a web and a mountain are many lines. It holds because one thing is bright at a time. If it gets busy, dim the river first, then the silk, never the strands that stay.
- At the first glance the hands are small, and the reason, how closed they are, is only clear with the words or a step nearer.
- The law is a pattern of 42 kinds and misses by a factor of 3.9. Handles show what usually goes together, not what would happen to this nurse. The line under them must stay.
- "Few could do it" is judged, by a reader who did not see the pay. Outputs: `until` is a guess for posts, business and good name.
- "≈$2 a night" is the mean over many years; "pay in ≈10 years" is when a loss becomes unlikely. Both are true, side by side they need the card.
- Fame: three platforms, two of them counted the same way, the top one roughly. The middle account (214) is Instagram's. A lucky post is 7,362 views, the mean there; most get less.
- Assumed for the nurse: $40,000 saved, one evening of teaching a week (four hours, $4,335 a year), 214 followers, one child.
- The founder's ring is beautiful, and beauty reads as praise. The queue, the 23 and the counted points are there against it.
- The ring of the mountain can pull the eye out of the picture; never brighter than .75.
- Hand and field body meet at the wrist; between 1.1 and .55 m look twice.
- Shaders for skin, sheets and strands are proved in numpy, not yet in Unity. Pictures marked *not drawn* are plans.

---

## Appendix: the only words that are not in the data

Class: which people of the map it may stand for.

| Kind of work | Title | Who pays | Many | Class |
| --- | --- | --- | --- | --- |
| `cashier` | A cashier | a customer | customers | serving |
| `pharmacist` | A pharmacist | a customer | customers | knowing |
| `house-agent` | A house agent | a home buyer | home buyers | serving |
| `surgeon` | A surgeon | a patient | patients | knowing |
| `hospital-nurse` | A nurse | a patient | patients | knowing |
| `home-carer` | A home carer | an old person | old people | serving |
| `landlord` | A landlord of one house | a tenant | tenants |  |
| `truck-driver` | A truck driver | a shop | shops | serving |
| `ride-driver` | A ride app driver | a passenger | passengers | serving |
| `meal-courier` | A meal courier | a guest | guests | serving |
| `garment-worker` | A sewing worker in Bangladesh | a buyer | buyers | making |
| `franchise-owner` | The owner of one McDonald's | a guest | guests | serving |
| `craft-seller` | A craft seller | a buyer | buyers | making |
| `financial-adviser` | A money adviser | a saver | savers | knowing |
| `airline-pilot` | An airline pilot | a passenger | passengers | knowing |
| `waiter` | A waiter | a guest | guests | serving |
| `fast-food-worker` | A fast food worker | a guest | guests | serving |
| `hairdresser` | A hairdresser | a customer | customers | serving |
| `childcare-worker` | A child care worker | a small child | small children | serving |
| `school-teacher` | A school teacher | a pupil | pupils | knowing |
| `software-engineer` | A software engineer | a user | users | knowing |
| `ai-lab-worker` | An AI lab worker | a user | users | knowing |
| `it-worker-india` | A software worker in India | a firm | firms | knowing |
| `phone-assembler` | A phone assembler in China | a buyer | buyers | making |
| `call-centre-agent` | A call centre worker | a caller | callers | serving |
| `mobile-money-agent` | A mobile money agent in Kenya | a sender | senders | serving |
| `us-farmer` | A farmer in the US | an eater | eaters | farming |
| `cocoa-farmer` | A cocoa farmer in Ivory Coast | an eater | eaters | farming |
| `farmer-india` | A farmer in India | an eater | eaters | farming |
| `author` | A writer of books | a reader | readers | knowing |
| `musician` | A musician | a listener | listeners | knowing |
| `video-maker-100k` | A video maker with 100,000 followers | a viewer | viewers | knowing |
| `app-maker` | An app maker | a user | users | knowing |
| `sole-trader` | Someone who works for themselves | a customer | customers | making |
| `big-firm-lawyer` | A lawyer at a top firm | a client | clients | knowing |
| `basketball-player` | A basketball player | a fan | fans |  |
| `store-manager` | The manager of a big store | a customer | customers | serving |
| `giant-founder` | A founder who still owns 8% of a giant firm | a customer | customers |  |
| `big-firm-boss` | The boss of a giant firm | a customer | customers |  |
| `share-saver` | A saver with $100,000 | a firm | firms |  |
| `member-of-congress` | A member of Congress | a taxpayer | taxpayers |  |
| `index-fund-worker` | An index fund worker | a saver | savers | knowing |

**The thread of their work.** `hours` for all, except: `craft` craft-seller, hairdresser, sole-trader, us-farmer, cocoa-farmer, farmer-india · `business` franchise-owner, mobile-money-agent, financial-adviser · `made-once` author, musician, app-maker · `content` video-maker-100k · `rented-home` landlord · `capital` share-saver · `founder-share` giant-founder.

**Names of the threads.** `hours` Shifts (where nobody works shifts "Work"; farmers' `craft` "The harvest") · `craft` A craft · `made-once` Made once, sold often · `capital` Savings · `money-lent` Savings lent · `business` A business · `founder-share` A slice of a young firm · `teaching` Teaches a night class · `kin-care` A child · `content` Posts · `good-name` A good name · `votes-and-time` A vote, an evening · `own-learning` Learning · `rented-home` A rented home.
