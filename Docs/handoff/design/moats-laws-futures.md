> *Design note from 22 December 2026, written before the parts were built. It is the full reasoning behind the moats, the laws, the shifting field and the futures on the Tree; what was built and where it
> differs: [CHAIN.md](../../CHAIN.md). The pictures and scripts it names were sketches made outside this repository; the app shows the result.*

# Recipe: moats, laws, the shifting field and the future on the Tree

For those who build it (parts *cups*, *laws*, *shift*, *fate*) and for whoever joins them. All numbers are from the code beside this file, which drew the pictures. Pictures 8 to 12 were drawn after the two judges had finished; what only they show is marked **(new)**.

**Who reads what.** Everyone: 1, 2, 7, 8, 11. *cups*: 3, 9, 10. *shift*: 4. *laws*: 5, and 3.2 and 3.6 for the bodies. *fate*: 6. Tests to hold your work against: 3.10, 4.1, 6.6.

| file | shows |
|---|---|
| `1-whole.png`, `6-phone.png` | the Tree at rest with its cups, wide and on the phone |
| `2-moat.png` | near: a deep moat and a shallow one, who wants in, how far they get |
| `3-shift.png` | the last year: a push from above, a push from below, what they left |
| `4-laws.png` | one law playing on the Tree, two played near by, seeds where the others wait |
| `5-future.png` | a firm on a thin cup, a firm on a deep one, a state, a person: today and in ten years |
| `film.png` | what one sees near by without touching anything |
| `8-who-is-hard-to-push-out.png`, `9-what-may-come.png` | **(new)** two questions on the whole Tree, the second at ten years |
| `10-more-laws.png` | **(new)** the five laws that picture 4 leaves out |
| `11-a-rule.png` | **(new)** a rule of a state as a push |
| `12-phone-near.png` | **(new)** a moat near by on the phone |

Draw them yourself: `cd` to this folder, `python3 form.py` (all), `python3 form.py 2 5` (some), `python3 lenses.py` (8 and 9), `python3 more.py` (10 to 12), `OUT=<your folder>` to leave these files alone. `cup.py` = the cup, `tree.py` = which cups show, the neck, names, `near.py` = near view, `field.py` = pushes, falling leaves, seeds, `chance.py` = futures, `data.py` = reads the app's own `moats.json`, `field.json`, `you.json`.

**Sizes.** Units are the Tree's (ground at .72, top crowns near 6, the wide stage 11.6 wide). Pixels are those of a picture 900 high (wide) or 900 wide (upright): multiply by screen height / 900, upright by screen width / 900. At rest one unit is about 106 px of the wide picture, 121 px of the phone's; near by it is 160 px.

---

## 1. The design on one page

**One plant, one language.** Nothing is laid over the Tree. Everything new is a part a plant has, or something that happens to plants.

| you see | it says | law | field of the data |
|---|---|---|---|
| a **cup of scales** under a crown, as a thistle or an acorn has one | a moat | one row = one year a rival with enough money would need. A row is equally high on every thing; only the width follows the crown | `Moat.years` |
| the colour of its rows | what protects | strongest kind = the rim and the largest part. From the rim down: one kind all; two .6 .4; three .5 .3 .2 | `kinds` |
| its thin lit edge | the youngest row | the only bright line of a cup | `kinds[0]` |
| a **bite** at one side of the rim, grain falling from it | what wears it | rows gone = min(.30 + .45 · wear, .68 · max(years, .2)); none if nothing wears it | `wear`, `wears` |
| a new row being laid, scale by scale | it grows deeper | | `trend` = 1 |
| no cup, one bare stem among many of its height | no moat | | `word` = none |
| the narrow neck (stands already) | nobody can go round who delivers | now under the cup, not under the crown | gate |
| a **shoot from the same ground**, its crown some rows below the rim | a rival, and how far it still is | crown stands `years` rows below the rim; as many leaves as it holds of the same stream | `Against`, `share`, `years` |
| drops falling under the bark; rain from above | money paid out; money that comes in | stand already; gold rain only where more goes out than comes in | margin |
| a leaf comes loose here, one opens there | the field shifts, always | the sum never changes: what grows faster than the whole wins leaves, what grows more slowly loses them, also while it grows | `Growth(n).now` |
| **blue light from above** on some crowns | technology pushes | | `Push.FromAbove` |
| a **wave in the line of the ground** that runs up through all that stands on it | the environment pushes | no cup holds it off | `Push.FromBelow` |
| a **steel band** that comes level from the side and closes round a neck | a rule of a state pushes | | kind `rules` |
| a **seed of down** hanging over a crown | here a law can be seen at work | one at a time | `Law.seen` |
| a leaf with only some of its grains | it is not sure | grains there = chance that the thing is at least so large | odds |
| loose light beyond the edge of today | it may become larger | the same rule, further out | odds |
| leaves on the ground (future) | how often it is gone or bought | share · leaves | `gone` |

Colours keep their one meaning: matter red, life green, mind blue, never blended; gold only money beyond the ordinary; steel only a state's hand (and the kind *licence*, which is one); white only being seen (and the kind *a trusted name*). Down is pale and grey-yellow, so it is none of these.

**What the first glance must give, without a word:** the machines that think sit at the very top on thin cups; those who feed them sit on deep ones. By the data: of the nine firms at the top three have a deep moat, of the 17 that feed them 15.

**What is taken from whom.** *Rings*: the moat as a body that belongs to the plant, right under the crown; the verdict under the name; reasons in their own colours, level with their rows; both money sentences; the ground that heaves; both sides of a push with measured gains; the law on the big Tree. *Forest*: how near the rivals stand is how near they are; each with its own root and name; laws as close scenes ("six bare stems, the gold on the floor"); the crown that dissolves, with plain odds; light from above; fallen leaves; the calm of the page. *Free*: the rival's climb as a film; the nurse who holds her crown up with a raised arm; today beside ten years on; wear at one place, with its sentence; "No moat holds it off."; the line that says who was counted.

**What is refused.** Wind that bends the Tree; roots that hang from the crown as the mark of a moat; limbs drawn across crowns; hoops on a pole; "each ring holds a year" in the future (a moat is a distance, not a countdown); verdicts written in gold or blue; lines from words to things; cups on everything at rest; target rings round the place of a blow; losses nobody counted.

---

## 2. Paint

Linear colours, as in `WhyTree.hlsl` and the kit: matter (1, .075, .045), life (.12, .95, .19), mind (.15, .38, 1), flame (1, .57, .12), aurum (1, .55, .10), lamp from (−.32, .80, −.50). New: steel (.46, .60, .80) as a body and (.26, .42, .72) as light, or it burns to white, name (.84, .86, .94), down (.80, .80, .70), none = matter · .45 + .03.

| kind | body | words on the picture | colour of the words (sRGB) |
|---|---|---|---|
| know-how | mind | others do not know how | 150 184 255 |
| learning | mind | it learns from its users | 150 184 255 |
| scale | matter | the biggest is the cheapest | 255 142 126 |
| place | matter | the only place | 255 142 126 |
| leaving | life | too costly to leave | 136 228 150 |
| crowd | life | everyone is there already | 136 228 150 |
| licence | steel | the law keeps others out | 172 190 216 |
| name | name | a trusted name | 238 240 248 |
| money | aurum | nobody else can spend as much | 255 200 112 |
| none | none | anyone can do it | 196 176 172 |

Words: told names 244 246 252; other names 226 230 240; verdicts, small sentences 196 203 218; soft lines 168 176 192. Never a coloured verdict.

Grains: solid .62 px radius far, .50 near; light .62 to .95 px; no grain over 1.2 px except the breath of light round a seed or a lifted crown. Bark lit at .115 (wide), .125 (phone), .17 (near), cups at 1.75 times the bark.

---

## 3. The moat

### 3.1 Which cups show

| when | cups | light of the body | light of the rim |
|---|---|---|---|
| at rest | companies with years ≥ 5 and at least .9 leaves: 30 today, plus the two shallow ones that are told: 32 cups, 267 rows | 1.1 · q, q = .50 on the chain of the tallest crown, .40 elsewhere, both · .7 in the ground | .30 · q |
| told at rest (five things, next line) | two shallow, three deep | 1.9 | .80 |
| hover | the thing pointed at, also if it has no cup at rest | to 1.9 in .3 s | to .80 |
| picked | the thing and the things its chain runs through, if they have one | 1.9 the thing, 1.1 the others | .80 and .40 |
| "Who is hard to push out?" | all companies with a moat, and the 24 largest trades, goods and places of the crown that have one: 66 cups, 454 rows | 1.9 | .80 |
| past years | none; they sink into the neck while the tree glides (rows shown → 0 in .6 s) and come back today | | |

`none` never has a cup. A broad rim is a long bright line, so every rim is multiplied by min(1, √(45 px / width of the cup in px)).

**Told at rest, by rule** (`told()` in `tree.py`; no names in code):
- *top* = companies whose level is within .3 of the tallest crown.
- *shallow*: of the top with `word` = shallow the two with the largest worth / max(years, .5). Today OpenAI, Anthropic.
- *deep*: among everything that holds up the top (follow `needs` with need ≥ .3 downward), companies on the chain of the tallest crown with `word` = deep, the three with the largest min(years, 15) · gate · √leaves. Today TSMC, NVIDIA, ASML.

### 3.2 The body of a cup

Row height `h`: **.0225** units wide stage, **.0290** upright stage. At most 15 rows on the whole Tree (`n = clamp(years, .12, 15)`), all rows near by.

```csharp
// at: middle of the crown, a: half its breadth (Reach), b: half its height (Tall), knot: radius of the wood that meets there
float n = Mathf.Clamp(years, .12f, most), D = n * h;                                     // how deep
float R = Mathf.Clamp(.92f * a, .45f * D, Mathf.Max(1.55f * D, .92f * a * (1 - Smooth(2, 4, n))));   // how broad at the rim
float r0 = Mathf.Min(Mathf.Max(knot * 1.08f * (1 - .62f * gate), .0045f), .8f * R);      // at the foot: the neck
R = Mathf.Max(R, 1.15f * r0);
Vector3 up = Vector3.up;                                                                 // it leans as its limb does
if (!root) { Vector3 d = (gpu.Way(l, 0) - gpu.Way(l, 6)).normalized; up += (company ? .75f : .30f) * d; up.z = 0; up.Normalize(); }   // l: the thickest limb it stands on
Vector3 rim = at - new Vector3(0, b * (.34f + .16f * Smooth(.25f, .8f, a)), 0);          // middle of the rim; foot = rim - up * D
```

The limit on R keeps a thin moat under a broad crown from becoming a plate: it stays a small cup round the neck. As a rule a cup is a little narrower than its crown; only a deep moat under a small crown is broader (ASML). It is never deeper than 1.1 times its width.

Wall, scales and shade in the shader (checked against the drawing code: the same scale under every one of 200,000 places, the wall within 6 thousandths of its breadth):

```hlsl
struct ChCup { float3 rim, up, x, z; float R, r0, n, h, seed, m, side, gone; };   // x, z: across; m scales a row; side: where it is worn; gone: rows worn there
// m = clamp(round(2*PI*R / (1.45*h)), 9, 34)

float ChCupR(ChCup c, float g) { return c.r0 + (c.R - c.r0) * pow(max(0, 1 - pow(1 - saturate(g), 2.2)), 0.62); }

float3 ChWall(ChCup c, float v, float th, float off, out float3 look)             // v: rows up from the foot; off: out from the wall
{
    float g = saturate(v / c.n), a = min(g + 0.004, 1), b = max(g - 0.004, 0), D = c.n * c.h;
    float2 o = normalize(float2(D * (a - b), ChCupR(c, b) - ChCupR(c, a)));       // outward, upward
    float w = 1 + 0.030 * sin(2 * th + c.seed) + 0.020 * sin(3 * th + 2.1 * c.seed) + 0.010 * sin(5 * th + 0.7 * c.seed);
    float3 s = cos(th) * c.x + sin(th) * c.z;
    look = s * o.x + c.up * o.y;
    return c.rim - c.up * D + s * (ChCupR(c, g) * w + o.x * off) + c.up * (v * c.h + o.y * off);
}

void ChScale(float v, float turn, float m, float key, out float row, out float num, out float x, out float up, out float edge, out float shade)
{   // turn: 0 to 1 round the cup. row, num: which scale lies on top here; x: -1 to 1 across it; up: 0 at its root, 1.5 at its tip
    float k = floor(v), f = v - k;
    float q1 = turn * m + 0.5 * fmod(k + 1, 2) + 0.13 * ChHash(float2(k - 1, key)), x1 = frac(q1) * 2 - 1, tip = 0.50 * (1 - pow(abs(x1), 2.1));
    bool over = k >= 1 && f < tip;
    float q0 = turn * m + 0.5 * fmod(k, 2) + 0.13 * ChHash(float2(k, key));
    row = over ? k - 1 : k; x = over ? x1 : frac(q0) * 2 - 1; num = fmod(floor(over ? q1 : q0), m);
    up = over ? 1 + f : f; edge = over ? tip - f : 1; shade = over ? 0 : f - tip;
}

float ChWorn(ChCup c, float th)                                                    // rows gone at this place, ragged
{
    float d = frac((th - c.side) / 6.2831853 + 0.5) * 6.2831853 - 3.1415927;
    return c.gone * pow(saturate(1 - d * d / 0.3844), 0.6) * (0.72 + 0.56 * ChNoise(9 * th + c.seed, c.seed + 5));      // ChNoise: value noise along a line, 0 to 1
}

// is there a scale here? whole scales go, never halves
bool there = row < floor(top) || (row == floor(top) && frac((num + 0.5) / m) < frac(top));                              // top: rows laid so far, normally n
there = there && row + 0.5 < top - ChWorn(c, (num + 0.5) / m * 6.2831853);
if (near) there = there && !(row >= ceil(top) - 1 && up <= 1 && up > 1 - 0.42 * pow(abs(x), 2.1));                      // near by the edge is a row of tips, not a cut

// a scale stands off the wall by h * (0.05 + 0.17 * clamp(up, 0, 1.4) * (1 - 0.55 * x * x))
float3 n2 = normalize(look + sideways * 0.50 * x + c.up * (0.10 + 0.25 * saturate(up - 1)));                            // sideways: d(place)/d(th), unit
float L = 0.05 + 1.30 * pow(max(0, dot(n2, CH_LAMP)), 1.5) + 0.48 * pow(1 - abs(dot(look, eye)), 3);
float fibre = floor((x + 1) * (near ? 5 : 2));
float grain = 0.52 + 0.62 * pow(ChHash(float2(fibre + 0.37 * num, row * 13 + key)), 1.4) + 0.30 * (ChNoise(up * 9 + 3.1 * fibre, key + row) - 0.5);
float each = 0.72 + 0.56 * ChHash(float2(num, row + key + 4));
float dark = up < 1 ? 1 - 0.72 * exp(-max(0, shade) / 0.20) : 1;                                                       // under the scale above
float lip = up >= 1 ? 1 + (near ? 1.5 : 0.7) * exp(-edge / 0.07) : 1, mid = near ? 1 + 0.35 * exp(-x * x / 0.0169) : 1;
float root = 0.30 + 0.70 * smoothstep(0.10, 1.10, up);
colour = body * (L * max(0.12, grain) * each * dark * lip * mid * root * bark * 1.75 * lit) + 0.0016;
```

`body` = the colour of the row's kind; 13 of 100 fibres take one of the thing's own three colours instead (chance by `works`), so that the cup is of the same wood as its stem. A row just laid shines 2.6 times as bright and calms down over 3 s. The cup belongs to its thing: it is dimmed, greyed, hazed and grown with it by the same functions as the leaves (`ChStands`, `ChHue`, `ChHaze`, `ChGrown`).

The inside of the far wall, seen over the rim: only the upper three rows, colour (mean of the rows · .10 + aurum · .35 · gold share of the crown), light (.10 to .35) · 4 · bark · 1.75 · lit.

**From far to near.** At rest a row is 2.4 px high: there one sees bands of colour, a fine grain and the lit edge, no scales. So that nothing flickers when the Tree turns, put the mean in place of the scales: `grain · each · dark · lip · root` has the mean .61; along one row (f = frac(v), eighths from 0) it runs .79 .72 .64 .55 .34 .49 .62 .72, which is the soft dark line under each row of tips. Below 3 px a row only .61 · (.85 + .30 · hash(row)); from 3 to 5 px the eight numbers; from 5 to 9 px blend to the scales. The rim follows single scales from 5 px a row.

### 3.3 The rim

A line of additive grains on the wall at v = top (near: .42 · |x|^2.1 lower, so that it follows the tips), .12 h off the wall. One grain every .42 px, .62 px radius (near .90), colour = strongest kind · .90 + .10, light = rim light · (.55 + .55 noise(7 th)) · (.35 + .65 · toward the viewer). Where rows are gone it drops to the tips of the scales below (those reach half a row up) at half its light. It asks the same function as the wall, or the two part.

### 3.4 Wear and growth

- **On the whole Tree** a bite shows only where the moat gets shallower (`trend` −1; of the 32 cups at rest Amazon, Oracle and OpenAI): 1.4 rows, .45 if the cup has fewer than 3. No dust.
- **Near by** it shows wherever something wears it, as deep as `wear` says (table above): TSMC .73 rows, NVIDIA .98, OpenAI 1.34, ASML .43.
- It is always at one side the viewer can see: 55° to 1.0 rad left or right of the front far off, to the right (+.82 rad) near by, because its words stand at the right.
- Dust: 150 · min(1, gone / .8) grains of .85 px in the kind's colour, falling 1.0 unit, thinning out, 1.2 · wear new ones a second. No dust on the whole Tree.
- `trend` 1: the next row is laid one scale every 2 s, until .62 of the row stands; it stays 3 s, fades, and begins again. A sign, not a count. On the whole Tree it only shows on the five told cups (today TSMC).

### 3.5 The neck

The narrow place under a crown moves down by `sunk` = .75 · min(years, 15) · h, so that one sees crown, cup, neck, limb, in this order. `Wood.girth` in `tree.py`. In the app the neck lives in `ChSap.hlsl` now:

```hlsl
b = max(0, o.whole - s - o.sunk) / high        // in ChWrist; was (o.whole - s) / high
```

`max(0, …)`: through the whole cup the wood stays as thin as at its foot, or it would swell out of it. `ChRings` keeps its rings close together from `whole` down to `sunk + 2 · high`. `sunk` travels in the free fourth number of `_ChSap` (row 5, `ChainSap.cs`: `new Vector4(Sap.x, Sap.y, Sap.z, 0)`) and glides like the other three.

### 3.6 Near by: who wants in

**Stage.** The Tree steps back 3.2 units and to .20 light, its ground line stays. The thing itself does not get a double: it glides from its place in the Tree to the stage with its own leaves (its row in the tables gets the stage's place, breadth, height and leaf size), and glides back. The camera flies in 1.6 s to 160 px a unit. In front: the thing, its rivals to the left of it, words to the right. Rims stand 2.94 units above the ground.

- Row height near: `h = .140 · min(1, 15.7 / years)`: no cup deeper than 2.2 units.
- Leaf size `K = min(.080, 1.06 / √(1.35 · leaves of the largest on the stage))`; half breadth of the crown A = K √(1.35 n), half height B = K √(n / 1.35), its lowest leaves inside the cup, its middle B · .62 above the rim, a leaf 1.22 K long. The app's own leaf (blade, rib, two halves) is what the picture means.
- Cup: as above, but R = max(1.9 r0, clamp(.92 A, .45 D, max(1.55 D, .92 A (1 − smooth(2, 4, years))))), upright.
- Stem: radius r = clamp(.0145 √(money that comes in, $bn), .05, .22), at the ground 1.75 r, at the cup r · (1 − .50 · gate), drawn together over the last .42 units.
- **Rivals** (`Against`, at most four): own root in the same ground, never on the other's stem. The tip of the stem stands at `rim − years · h`. Leaves n = max(3, own · (1 − share) / share / number of named rivals); without a `share` take .5; never more than 300 (then the crown says "many", not how many). Stem radius clamp(.030 + .0045 √n, .03, .07). The first stands max(R + gap + its half breadth, half the width of the verdict + 46 px) to the left (gap .17 deep, .30 shallow), the next ones 2 · half breadth + (.05 deep, .15 shallow) further. Colour of its wood = its own works if it stands in the Tree.
- **Money.** Drops under the bark, down: usd · (1 − margin) · .60 streaks of .22 units, .30 units a second. Rain into the crown from 2.4 units above the rim: usd · .42 streaks in the colours of its work. Where it loses money also −margin · usd · .60 streaks of gold: that is what the owners pour in. The rain begins under the words, never across them.
- **Money kept is only ever compared if `keptIs` is the same.**

**What happens there without a hand** (`film.png`; starts after 4 s untouched; one rival at a time, 6 s between them). A shoot leaves the rival's stem and climbs toward the rim for 4 s.
  - years ≤ 3: it reaches over the rim (1 s) and takes one leaf along (1.5 s, the leaf keeps its colour, 5 grains of trail).
  - between: it reaches the rim and not further, waits 1 s, sinks back.
  - years ≥ 6: it clings half way up (4 rows), slips (2 s), begins again lower. If `trend` is 1 a new row is laid meanwhile.

**No moat** (`word` none): no cup; six stems of the same height at .5 units around it, each 3 to 5 leaves, "no moat" and "anyone can do it".

**Trades and goods**: the same picture; the rivals are those the row names, or three shoots without a name.

### 3.7 What is said near by, and where

| words | size | place |
|---|---|---|
| name | 30 | middle, 62 px above the crown |
| `deep moat, ≈ 11 years` | 20 | 40 px under the name's middle, neutral, never coloured |
| each kind, its words | 18 | 22 px right of the rim, level with the middle of its own rows, in its colour. No line leads there |
| `but ` + `wears` | 15.5, two lines of ≤ 31 letters | right of the bite: 52 px above the rim's line (deep), 46 px below it (shallow) |
| rival's name | 16 | 14 px above its crown |
| what is kept | 18 | under the stem, 40 px below the ground |
| what trying cost (`tried`) | 15 | 24 px under that; in the app only, the picture leaves it out |
| `Each row of scales is a year that a rival with enough money would need.` | 15 | lower left, first visit only |

- Years: `≈ N years` from 1.75 on, `≈ 1½ years` from 1.35, `≈ a year` from .9, else `≈ N months`.
- Kept: work → `its work leaves $51 of each $100 that comes in`, below zero `its work costs $209 for each $100 that comes in`; tax → `before tax it keeps $…`; net → `after everything it keeps $…`. Year in brackets if before 2025. If `keptBy` names someone else, begin with that name or leave the line out.

### 3.8 The question "Who is hard to push out?"

All cups of the table in 3.1 at once, in .8 s, from the ground upward (.05 s a level). All else .30, sap .12, ring .6. Names of at most twelve, each with its word: the five told ones, then the seven with the largest min(years, 15) · √leaves. States' steel clamps sit right under the foot of the cup. See `8-who-is-hard-to-push-out.png`.

Top left: "The deeper the cup, the longer rivals need to get in." and bright, worked out: **"Of the nine at the top, three have a deep moat. Of the 17 that feed them, 15."** (top and feeders as in 3.1, companies only.)

### 3.9 Names on the whole Tree

Order (`first()`): the told ones, the three with most gold on the tallest crown's chain, the four largest crowns, the trunk, the thing in the ground with the largest gold · min(years, 30). Today wide: TSMC, NVIDIA, ASML, OpenAI, Anthropic, Samsung, Microsoft, Builders, Banks, Farmers, Shops, Electricity, Saudi Aramco (SK hynix finds no room). Upright ten: the same without Shops, Electricity and Saudi Aramco.

- Second line at 86 of 100 of the size, only for the told five. Two shallow neighbours less than 8 times the letter size apart share it: "OpenAI, Anthropic / shallow moats".
- Place: a crown over 110 px broad bears its name on its top; a small one above, beside or below it. Of the places tried take the cheapest: far from its own thing costs, lying on wood costs, on other crowns and cups costs more, on other words is forbidden; a one-line name never stands right under or over another. A told name is never dropped; another one is left out rather than put where it could belong to something else.
- *Worth* is `Node.value`, *need* `Link.need`, *gate* `Node.gate`, *level* `Node.level`.
- In the app: `ChainNames.Under(node, "deep moat")`, `ChainNames.Rank(node, ChainNames.Always)` for the told; the other places as `Fallbacks` of the label.

Lower left at rest: "The deeper the cup, the longer rivals need to get in." 17 px. Only until the first hover or 20 s, then it makes room for the usual sentence.

### 3.10 Test: cups on the wide Tree

| thing | leaves (gold) | years | depth D | half breadth R | foot r0 | scales a row | sunk |
|---|---|---|---|---|---|---|---|
| TSMC | 130 (75) | 11.4 | .257 | .115 | .0150 | 22 | .192 |
| NVIDIA | 263 (203) | 8.2 | .184 | .147 | .0299 | 28 | .138 |
| ASML | 26 (11) | 18.2, drawn 15 | .337 | .152 | .0092 | 29 | .253 |
| Google | 275 (110) | 11.9 | .268 | .151 | .0335 | 29 | .201 |
| Samsung | 345 (201) | 6.2 | .139 | .171 | .0414 | 33 | .105 |
| Walmart | 121 (0) | 5.7 | .128 | .097 | .0251 | 19 | .096 |
| OpenAI | 7 (0) | 2.1 | .047 | .022 | .0059 | 9 | 0 |
| Anthropic | 15 (0) | 1.1 | .025 | .033 | .0088 | 9 | 0 |

---

## 4. The field that never stands still

### 4.1 Always

One leaf is $1bn of today. A year ago the same share of a smaller world: `was = own / (1 + g) · (1 + w)`, g = `Growth(n).now`, w = growth of the whole Tree by the same sum (**.0858**, not `Whole` = .06, which is the measured world: with .0858 as many leaves are won as lost). So `More[i].w = (own − was) / own`. Today 1,565 of 49,738 leaves change their place in a year: 70 things win, 31 lose. NVIDIA +.44, Micron +.75, SK hynix +.65, OpenAI +.68, TSMC +.20, oil +.14, Google +.11, Walmart −.02, farmers −.03, banks −.04, builders −.04, shops −.05, schools −.05.

**Pace: one second is one day.** 4.3 leaves a second open, 4.3 fall; about 14 are in the air at a time. (The sheet's two minutes for a year, three days a second, puts 42 in the air. That is one number, `days`; try 1 first.)

What stands in `ChLeaf.shader` draws this already, but some 23 times too often (at NVIDIA alone seven buds a second), and always with the same leaves. Change:

```hlsl
float pace = _ChField.x / 365;                                            // days a second; 1 at rest, 0 in a past year
int beatG = floor(luck.z + _ChShow.w / 16), beatL = floor(luck.z + _ChShow.w / 32);
bool opens = grows >  0.0002 && length(v.at.xz) > 0.55 && frac(chance * 31.7 + 0.61803 * beatG) < 1.6 * grows * 16 * pace;
bool falls = grows < -0.0002 &&                           frac(chance * 31.7 + 0.61803 * beatL) < -grows * 32 * pace;
```

- A leaf that opens: 1.2 s from bud to blade, 1.5 times as bright for 6 s.
- A leaf that falls: from its twig **to the ground** (`_ChLeaf.x`), .5 units aside at most, 2.5 to 4 s, by `ChDown`; it lies 20 s, pale, and fades. Its place on the crown fills again over 6 s.
- The picture is always today's. Nothing adds up.

### 4.2 Now and then: a push goes through (weather)

First 25 s after the last touch, then every 40 s, **10 s** long. Never while something is picked, pointed at or touched, never together with a seed. Any touch ends it: everything back in .4 s. Order: technology, environment, rules in turn; within a kind by leaves moved. Today:

| push | kind | leaves won by those it lifts | first three it lifts | first three it sinks |
|---|---|---|---|---|
| Private money pours into AI | technology | 595 | SK hynix, Micron, NVIDIA | Landlords, Phones and PCs, Games |
| The Strait of Hormuz is half shut | environment | 320 | Oil, Gold, Natural gas | Airlines, Helium, Fertiliser |
| Machines do the work | technology | 171 | NVIDIA, Clouds, Anthropic | Everyone's writing, Everyone's code, Search |
| Sun and batteries | technology | 74 | Copper, Power grid, CATL | Coal, Natural gas |
| Electric cars | technology | 54 | Copper, CATL, Big batteries | Carmakers, Petrol, Oil |
| Chips cut off by states | rules | 42 | CXMT, SMIC, NAURA | NVIDIA, Lam Research, Applied Materials |

Order of the names: lifted ones by leaves won within the year; sunk ones first those that lost at least half a leaf, by leaves lost, then the others as the data lists them. The place that is shut stands in the first sentence and is not repeated.
**What a push presses down need not have shrunk.** Coal and natural gas won leaves in 2026 although sun and batteries press on them; NVIDIA nearly doubled although a rule cuts it off from China. Such a thing goes dim while the push lasts and drops no leaf. Never write a number beside a name whose growth is judged or assumed (`Growth(n).basis`: landlords, shops, schools, restaurants, supermarkets, hospitals and more).

| time | what |
|---|---|
| 0 to 1.2 s | the Tree dims to .40, those it lifts go to 1.25, those it sinks to .34 and lose three quarters of their colour |
| .3 to 1.7 s | the push itself comes (4.3) |
| .6 s | its words, 1 s to full light |
| 1.5 to 5.5 s | those it lifts put out the leaves they won in the year; at the same time as many fall from **all** that lost, in the measure of their loss: what one wins another loses. They are the crowns' own leaves, they cost nothing extra |
| 5.5 to 7.5 s | light and wave die away |
| 7.5 to 10 s | the Tree comes back; the fallen leaves lie 20 s more |

### 4.3 How the three look

**Technology, from above.** Over each lifted crown fine blue streaks: count clamp(34 + 40 √(leaves won), 24, 1000), 22 grains each, .45 to 1.2 units long, .95 px, colour mind · .88 + .10, light .20 · sin(π j)^1.2 · (.2 + .8 (1 − u)^.6), where u runs from the crown (0) to above the ring (1), spread 1.1 times the crown, a little wider toward the top. If all together are more than 1,800 streaks (phone 360), every crown gets less in the same measure (AI's money would have 3,130). The front falls at about 4 units a second. On the crown itself one breath of blue: 18 px · min(1.6, .6 + 2.2 · half breadth), light 7 · min(1, .25 + won / 120).

**The environment, from below.** The line of the ground itself moves. At place x, t seconds after it broke at x0 (the first thing in `Down`, or, if none stands in the ground, the middle):

```hlsl
float ChHeave(float x) { float d = abs(x - x0); return A * exp(-d / wide) * cos(5.2 * d - 6 * t); }      // A = .21 units, wide = 2.3 (upright stage 1.35); it runs outward at 1.15 units a second
```

A rises over .6 s, holds 4 s, dies as e^(−t / 2.5). Green seam 5 hundredths of a unit above, red 6 hundredths below, never mixed; one grain in ten is thrown up (exponential, .075 units on average). Below the line the layers of the soil go along, e^(−1.4 · depth). Everything that stands on it lifts by the same sum · .28 (at most .06 units), **deep cup or thin one alike**. From the broken place the blow runs up through all that needs it, .35 s a link: on each limb red grains 240 · length · (.35 + min(1, 4 h)), h = how strongly it needs it, light (.30 + min(1, 2.5 h)) · (.25 + .75 sin²(5.2 y − 6 t)). The stream through the broken place keeps only what still passes ("21.6m to 5.1m": 24 of 100). Said once: **"No moat holds it off."**

**Rules, from the side (new, `11-a-rule.png`).** Neither from above nor from below: level. For each thing it names, 300 grains of steel light in three lanes .03 units apart come in from the side on which the thing stands: they appear 1.5 units away (light .02), slow down and grow bright toward it (light .02 + .55 t^1.6, .75 px), 1.4 s. There they lay themselves in two rings, .05 units apart: for those it sinks **round the neck**, right under the foot of the cup (radius 2.1 r0, at least .05), and the rings draw together, neck · .55, the sap above it thins to half; for those it lifts **round the rim** (radius 1.1 R), one more row, of steel. Rings: 3 grains a pixel of their length, light .85, brighter toward the viewer. After the hold they dissolve where they are. Quiet, or it looks like jets of steam: the first drawing was three times as bright and wrong.

### 4.4 Words of a push

One line lower left (upright: lower middle, two lines), 17 px: `says` of the push, then "It lifts A, B and C. It sinks D, E and F." Names at the three lifted and two sunk things in the Tree, 14 px and 13 px soft. By hand (`Scene.Push`, key W, or the quiet line at rest "12 forces push the field now ›") the same picture held until one goes on: name 22 px, `says` 16, `number` 14.5, "since 2022" 14.5 soft; arrows, swipe or click on a named thing go on.

### 4.5 Between the years

Step by step forward only: the largest three to five pushes of that step, 1.2 s each (0 to .2 comes, .2 to .9 holds, .9 to 1.2 goes), each with its name alone, 22 px; then the Tree glides, 3 s, because of them. Leaves put out and dropped are the difference of the two trees. Backward, dragging, and skipping: no pushes, except the largest of all steps between when one skips by a click.

### 4.6 The last year as a whole (`3-shift.png`)

Four trees side by side is a page for a picture, not for the app. In the app the same thing is one Tree and time: "A year ago" (the Tree with `was` leaves), the largest push of technology, the largest of the environment, "Today": 4 · 2.5 s, from the words "about 1,600 of 50,000 leaves have changed their place".

---

## 5. The laws

### 5.1 How one meets them

**A seed of down hangs over a crown in which a law can be seen at work.** 22 fine hairs opening upward, 11 grains each, bent a little at the ends, bright tips; a stalk; a body of 14 grains in the thing's own three colours; a breath of light round it. `seed()` in `field.py`. Its size is in pixels at every distance: 12 px from the middle to the tips (phone 18). It hangs 26 px over the crown. Light: hairs .17, tips .38, body 1.0, breath 1.5 at 16 px: it is seen, it does not shine.

- At rest **one at a time**: it sails in from the nearer side (2 s, slowing down), hangs 6 s, swaying .02 units and 6° in 5 s, sails off (2 s). The next one 20 s later, at another law, at the thing of `seen` that is farthest from the last three places (distance capped at 1.6 units, minus .10 for each place down the list). Not while a push goes through.
- Point at it: it stands still, 1.6 times as bright, its sentence beside it, 15 px, 20 px to the right, level with the hairs. Click: the law plays. On a phone the first touch says it, the second plays it; the target is 44 pt.
- Everyone finds them by the words "The laws" beside the questions, key L; and from a picked thing by one quiet line, "Gold draws rivals ›", if the thing stands in a law's `seen`.

While a law plays the other eight seeds hang at their places (today: compete over grain, erode NVIDIA, big Walmart, learn sun and wind, replace coal, ground the Strait of Hormuz, return ordinary chips, run ASML; survive OpenAI). Touch one, and it plays. Foot of the page: nine small seeds in a row, the one that plays is open; arrows and swipe go on.

### 5.2 The frame of a scene

Camera 1.6 s; the Tree to .30 (its sap to .05), what the law is about to 1.5. A scene plays **8 s**: 1 s to come, 5 s to happen, 2 s to stand; 1 s dark; again, until one goes on. Sentence 22 px, medium, top (wide: left column, upright: middle); 6 px under it one number, 15 px; under that, 13.5 px soft, how well it holds: "holds mostly: others often fill the store again". Everything else behind the small *i*. Names at the things of `seen`, 14 px; pointing at one says `why`.

Near scenes stand on the stage of 3.6 (same ground, stems, cups, leaves), 480 or 640 px wide each in the pictures, K between .030 and .044. `but` begins with the word "but" in one row (*replace*): take it off before you set "holds mostly: " in front.

### 5.3 The nine

1 to 3 in `4-laws.png`, 7 as the third Tree of `3-shift.png`, the other five in `10-more-laws.png` (new; `more.py`).

1. **survive**, on the big Tree. OpenAI at 1.5. From the ring gold pours on it, 60 + 90 · loss streaks. One leaf of its own colours (3 times the size of a leaf, breath of 4 px) falls for each billion it spends beyond what comes in: 55, a little more than half on the way, the rest on the ground. At 3 s the gold thins to nothing in 1.5 s; the leaves of the crown go one after the other until it is bare; at 6 s the gold comes again and it puts out leaves. Number in the picture: "Of 100 firms that spend more than comes in, 57 are gone or bought after ten years." (`laws.json`, `bases.cash`. The app's `number` counts new workplaces: 50 of 100 after five years. The first fits the sentence better: ask for it in `field.json`.)
2. **compete**, near. Left one maker: a cup of ten rows of steel, 100 leaves, 95 of them gold. The patent ends: the rows fall from the rim down, 1 s. Six stems come up at the right, one every .4 s. With each the price falls (`curve`: 1, .61, .46, .21 at four, .05 at six) and so many gold leaves lie on the ground. End: six bare stems with five leaves between them, 95 gold ones in a heap. "one maker: $100", "six copy it: $5".
3. **erode**, near. NVIDIA with its own cup, bite and gold. Its four rivals climb to their height, two at each side, 3 s; gold leaves sail to each of them in an arc .45 units high, 2.5 s, 15 each; in the last third of the way a gold leaf takes the plain colour of the crown it comes to. After ten years behind a deep moat 80 of 100 of the lead are left, otherwise 59: so many of its gold leaves stay.
4. **big**, near, 640 px, camera looks down 9°. Left a meadow of 100 thin shoots (.62 units high, radius .011, one leaf each), right a wood of 100 giants (1.75 units, radius .030, six leaves), 20 beside each other, five deep, .30 units apart in depth, heights scattered by a sixth. Ten years in 5 s: 55 of the thin ones wither, 7 of the thick ones. A dead one turns grey (.85), dark (.30), sinks to .45 of its height; its leaves lie at its foot. Let the seven giants fall in the front row, where one sees the gaps. "small firms: 45 of 100 left", "giants: 93 of 100 left".
5. **learn**, near. Two stems of the same height (1.15 units). On each falls the same drop of money, in the colour of the work. The left one carries one leaf, always. The right one begins with one leaf and has 1,100 at the end: 22 beats in 5 s, each time as much again has been made, each time 1.375 times as many leaves; its stem grows with √leaves to .075. K .030. "$132 in 1975: 1 watt", "$132 today: 1,100 watts".
6. **replace**, near. Two stems of 1.75 units, steam and diesel, 100 leaves in all. The leaves sail over by `curve` (1940 .02, 1945 .09, 1950 .36, 1952 .56, 1956 .86, 1960 .97), five seconds for twenty years; stem radius .03 + .007 √leaves, so one grows thin as the other grows thick; the old one's light goes to .75. The year counts at the foot, 22 px, between the two names.
7. **ground**, on the big Tree. The wave of 4.3 at the Strait of Hormuz; everyone shakes alike, deep cups too.
8. **return**, near. Two crowns of 70 leaves, America and China, 1.76 units apart, in the colours of what stands in each of them in the Tree. First one leaf sails across and one comes back, twice. Then a blow: 620 grains of steel in a high arc (.34 units) from the left, five leaves fall at the right; after .8 s the answer, a flatter arc, five leaves fall at the left. The third blow is not answered. "After a blow the next answer is a blow 69 times in 100, after a kindness 50." and "holds weakly: old habits tell the next move as well as the last blow does".
9. **run**, near, 640 px. NVIDIA with one rival at its true height. Each half second a row is laid at the rim (it shines) and one crumbles at the foot (260 grains, falling .5 units): the cup stays as deep as it was. At 3.5 s nobody lays any more; the cup loses a row every quarter second and sinks, crown and all, until the rival, who never moved, stands inside and takes seven gold leaves along. "a new row every year", "it stops, and the rival is inside".

A law whose `curve` is null (big, learn, ground, return) plays with the numbers in its text, as above.

**One number each.** `Law.number` often holds two or three; on the stage stands one, the rest goes behind the *i*:

| law | its number, 15 px |
|---|---|
| survive | Of 100 firms that spend more than comes in, 57 are gone or bought after ten years. |
| compete | A medicine that six firms copy costs a twentieth. |
| erode | Of 100 firms in the best fifth, 43 are still there after five years. |
| big | After ten years 55 of 100 small listed firms are gone, of 100 giants 7. |
| learn | On average each doubling made solar panels a quarter cheaper. |
| replace | America's railways went from steam to diesel in twelve years. |
| ground | 1973: at the worst 7.5 of 100 barrels were missing, and the price rose fourfold. |
| return | After a blow the next answer is a blow 69 times in 100, after a kindness 50. |
| run | Of the world's ten most valuable firms, three are still in the list ten years later. |

---

## 6. The future: a field of chances

### 6.1 One rule for everything

A crown has n leaves today. Count its leaves from the middle outward; the leaf at place s = (rank + ½) / n is there in every future in which the crown is **at least s times as large as today**. How solid it is drawn is that share of all futures, p(s). The same rule goes on beyond today's edge: a place s > 1 has a loose grain of light as often as p(s) says. No line, no path, no fan. One sees a solid heart, an edge that comes loose, light that thins out.

**Gold goes first.** Count ranks apart for the gold leaves and for the rest, both from the middle outward:

```hlsl
float n = leaves.x, g = min(leaves.y, n), r = v.rank.y * n;                      // rank.y: 0 where the wood comes in, 1 at the edge
float s = gold ? r / max(g, 1) : (r - g) / max(n - g, 1);
float share = g / n, left = 1 - share + share * kappa;                          // kappa: how much of its lead over the middle firm is left by then
float p = ChainChance(i, gold ? s * left / kappa : s * left);                   // = ChainField.AtLeast(fate, x, years)
```

Without that change (`ChainSure(i, v.rank.y)` as it stands in the copy of *fate*) the gold, which lies nearest to the wood, is the surest thing in the crown, and that is the wrong way round. In sum both ways hold exactly what the table holds (NVIDIA 1.33 times today on average, up to four times).

| kappa after | 1 year | 3 | 5 | 10 |
|---|---|---|---|---|
| deep moat | .99 | .97 | .95 | .80 |
| all others | .92 | .76 | .61 | .59 |

(Counted for 5 and 10 years from 57 and 540 firms, `laws.json` `bases.margins.byMoat`: what is kept above the 9.8 cents of the middle firm. 1 and 3 lie on the straight line to today.)

The table on the graphics card: as in `WhyFate.hlsl` of the copy, one row a thing, 64 texels by the root of x times 16. It reaches 15.9 times, enough for all.

### 6.2 Firm, trade, state, person

| | a leaf | chance p(x) | its cup | beside it |
|---|---|---|---|---|
| **company** | $1bn a year | `AtLeast(FateOf(node), x, years)`: others of its size, pace, years of loss and moat | as today | `≈ 1 in 35: gone or bought` and that share of its leaves on the ground |
| **trade, good** | $1bn a year | the same call: what 25 American trades did since 1947 | as today | nothing is ever "gone" |
| **state** | $100bn a year | share of the app's own 200 worlds (`FrontierFutures.Income` · people) in which it is at least x times today. The picture used `bases.states.byPace`; a state must not have two futures in one app | steel; years until the next in line has caught up at present paces, at most 30 drawn 15 rows high (`more than 30 years ahead`) | "India, the next in line, would need more than 30 years." |
| **person** | $1,000 a year of pay (a hospital nurse: 100) | share of the app's own hundred lives (`FrontierLife.Pay`), for the age and work of whoever is looked at | the moat of the kind of work (`OfWork`) | "Counted for all Americans of 35. For nurses alone nobody has." |

Where `of` = sales (a firm that has no profit to count) the odds are of what it sells, and the words say so: "≈ 1 in 10: sells 2.6 times as much".

Colours of a state's leaves: all things that stand in it in the Tree, by their leaves. The person is no plant: the body of the *Person* view, one arm raised, holds the crown up by its cup.

### 6.3 What the moat does, and what it does not

1. Fewer futures in which the firm is gone: 15 of 100 after ten years instead of 29. That is already in the table of odds; nothing to add.
2. More of the gold stays: kappa.
3. **It makes nothing grow**, and it promises nothing: the firms behind it grow no faster. The cup itself stays as deep as today in every future; it is a distance, not a clock, and nobody has counted how moats change.
4. For a person it changes nothing in the odds, because nobody has counted it. Say who was counted.

### 6.4 How it is drawn

- A leaf with p < 1: near by it keeps the share p of its grains, and they come loose by (1 − p)^1.5 · .9 leaf sizes; below 3 px a leaf it is there for the share p of the time and sits (1 − p)^1.5 · 1.6 leaf sizes beside its twig (as *fate* does it: comes and goes in 8 to 16 s, soft).
- Beyond the edge: for each leaf place s = 1 … min(4, 98.5 of 100): place = middle + direction · half breadth · √s · (.93 to 1.05), upper half mostly; grains = p(s) · clamp(round(.75 · (leaf radius in px)²), 1, 26), spread K (.50 + .42 √s), .62 px, light .10 to .75, half of them again as light at .30. Slow drift: .01 units, 8 to 16 s.
- Leaves on the ground under the far crown: gone · n, gold as often as in the crown, .24 units around the stem.
- **Today beside it.** Near by: today left, the year asked right, same ground, same scale, same cup. On the whole Tree there is no room for two: today's edge stays as a fine rim, one pale grain (.80, .85, 1.0) every 5 px, light .35, that never dissolves.

### 6.5 Meeting it

- The question "What may come?": the row at the foot **today · 1 · 3 · 5 · 10 years**; it opens at today and after 2 s goes to ten by itself, once, 1.6 s. All crowns at the same time (`9-what-may-come.png`: 22,638 loose grains in the picture). Leaves, sap .12, wood stay; only leaves come loose.
- Top left, worked out: **"≈ 1 in 6 of the firms at the top are gone or bought in ten years. Of those that feed them ≈ 1 in 15."** Below: "The surer a leaf, the more solid it is."
- One thing: `Scene.Fate`, stage of 3.6, both crowns, K so that the 90-of-100 crown fits (.030 in the picture), h .036.
- **One future plays** now and then, 4 s: draw u from the seed; the crown runs through the years 1, 3, 5, 10 at the place u of each row; the leaves of that size are solid, all others go; if u < gone the stem stands bare and its leaves lie on the ground. Then 1 s back into the field; the next after 6 s.

| words | size | place |
|---|---|---|
| name; `deep moat, ≈ 8 years` | 28; 17 | over both crowns |
| `today`, `in ten years` | 15 | 25 px under the ground |
| `≈ 1 in 10: 3 times today` | 16 | 27 px over the 90-of-100 crown |
| `≈ 1 in 35: gone or bought` | 16 | 24 px under "in ten years" |
| what wears its moat, or who was counted | 14.5 | under that |
| `The surer a leaf, the more solid it is.` | 15 | foot |

One in k: below 12 whole numbers, below 60 steps of 5, then steps of 10.

### 6.6 Test: ten years, times today at 10, 25, 50, 75, 90 of 100, and gone

NVIDIA .24 .58 1.04 1.74 3.04, 1 in 35 · TSMC .27 .60 1.05 1.74 3.04, 1 in 35 · OpenAI (sales) 0 .26 .92 1.55 2.61, 1 in 4 · Anthropic 0 .44 .98 1.61 2.70, 1 in 5 · Google .24 .62 1.07 1.65 2.49 · ASML .12 .59 1.07 1.67 2.55, 1 in 20 · Intel 0 .57 .97 1.40 1.92, 1 in 6 · Walmart .46 .73 1.09 1.59 2.28 · trades 1.04 1.21 1.43 1.67 1.96 · goods .83 1.01 1.16 1.44 1.76 · China 1.09 1.25 1.43 1.60 1.83 (picture's rule) · an American of 35 .60 .88 1.08 1.31 1.93.

---

## 7. At rest, pointing, picking, near, far

| | the Tree | cups | field | laws | words |
|---|---|---|---|---|---|
| **at rest** | full light | 30 quiet, 5 told | 4.3 leaves a second; a push after 25 s, then every 40 s | one seed at a time, 10 s of every 30 | 13 names, 5 verdicts, one sentence |
| **pointing at a thing** (wide only) | others .55, what it needs and feeds .8 | its own rises in .3 s; its rivals, if they stand in the Tree, .9 | goes on; no push, no seed | | its name, its verdict with years |
| **picked** | as today: its chain in front, the rest back and dim | its own and those of its chain | stands still in the back | a quiet line if a law is at work in it | lines at the left: `deep moat, ≈ 11 years ›`, `pushed up by: … ›`, `What may become of it? ›` |
| **near** (`Scene.Moat`) | .20, 3.2 units back | one, all rows, scales, bite | off | off | 3.7 |
| **far** (map in between, over 1.6 times the first distance) | as today | rims only, below 1.2 px a row nothing | off | off | names as today |

One thing is told at a time: scene over pick over pointing over push over seed over the quiet field. `ChainScene` keeps the order; push and seed only while `ChainScene.Resting` and nothing is pointed at.

## 8. Time, all in one place

| what | seconds |
|---|---|
| cup up when pointed at / all cups of the question | .3 / .8, .05 a level |
| flight to a near view, back | 1.6, 1.2 |
| guests grow out of the ground | 1.5, one after the other by .15 |
| rival climbs / over the rim / takes a leaf / slips / pause | 4 / 1 / 1.5 / 2 / 6 |
| drops down a stem | .30 units a second |
| new row: a scale / row stays / fades | 2 / 3 / 3 |
| leaf opens / falls / lies | 1.2 / 2.5 to 4 / 20 |
| push: whole / dim / comes / leaves / dies / back | 10 / 1.2 / 1.4 / 4 / 2 / 2.5 |
| blow up a limb | .35 a link |
| seed: comes / hangs / goes / pause | 2 / 6 / 2 / 20 |
| law: comes / happens / stands / dark | 1 / 5 / 2 / 1 |
| year row of the future, one step | 1.6 |
| one future plays / dissolves / pause | 4 / 1 / 6 |
| any touch ends what plays by itself | .4 |

All curves smooth (3s² − 2s³), nothing springs, nothing blinks. If the system asks for less motion: no pushes and seeds by themselves, no climbing, fields without drift; everything can still be opened by hand. (The app has no such switch yet.) In a past year there are no cups, no seeds, no odds and no quiet exchange, because nobody looked them up; only the pushes between the years.

## 9. The phone

- Upright stage, row .0290, bark .125, halo 8 px, ring .70, vapour .75 of its grains.
- Ten names of 26 px at 900 px width, verdicts 22; the sentence in two lines of 30 px at the foot, over the row of questions.
- No pointing: the first tap picks and brings the verdict; the words at the thing's card do what a click on the cup does.
- **Near view upright (new, `12-phone-near.png`, 900 × 1600)**: the same stage at the same 160 px a unit. The thing stands at 70 of 100 of the width, its rivals left of it (gap .10; more than two: the others behind them at .5), ground at 64 of 100 of the height, rim 470 px above it. Name 46 px, verdict 29, rivals 24. What stands beside the cup on a wide screen stands **under the ground line**, in the middle, one below the other: the kinds, 28 px, in the order of the rows from the rim down and in their colours; what wears it, 24; what is kept, 24. No line is needed: order and colour say which is which.
- Laws: sentence on top over the full width, the scene in the free middle at 160 px a unit (the seven near ones fit into 4 units), nine seeds at the foot, 44 pt each. Future: today and then side by side, both crowns fit (NVIDIA needs 3.5 units, the phone has 5.6). (Neither has been drawn upright.)
- Half the cups' grid, a quarter of the loose light, no dust far off.

## 10. What it may cost

Reckoned from the counts of the pictures, not timed. The sheets' limits stand: cups .35 ms at rest, 1.2 near; laws .1 / 1.5; shift .1 / 1; fate 0 / 1 (1920 × 1080).

| part | wide | phone |
|---|---|---|
| cups on the Tree: 72 slots, each a grid of 25 × 25 points, only the slots in use drawn (32 at rest) | 45,000 vertices, 82,944 triangles | 40 slots of 17 × 17: 11,560 vertices |
| rims, one line of grains a cup | 96 a cup | 64 |
| near cup | 181 × 145 = 26,245 vertices | 97 × 81 |
| near leaves: 12 guests × 300, same mesh as the crowns; the thing itself brings its own | 3,600 leaves | 6 × 200 |
| dust near | 150 | 60 |
| falling leaves of the quiet field | none: they are the crowns' own | none |
| blue light of a push | 1,800 streaks × 22 = 39,600 grains | 360 × 22 = 7,920 |
| wave: a uniform for soil, wood, leaves, cups | blow ≤ 12,000 grains | ≤ 3,000 |
| steel of a rule, ten things at most | 400 grains a thing | 150 |
| seeds | 295 grains each, one or nine | 180 |
| loose light of the future | whole Tree about 23,000 grains at one a leaf place; near NVIDIA ≈ 3,840, TSMC ≈ 1,900, OpenAI ≈ 80 (26 a leaf place), half as many lights on top; never over 60,000 | a quarter, never over 15,000 |

## 11. How it sits on the engine

**Tables.** `More[i]` = (years, kinds, wear or trend, growth part), row 8 of `_ChNode`, read as `ChainMore(i)`. Kinds in one number: k0 + 16 k1 + 256 k2 with 1 know-how, 2 learning, 3 scale, 4 place, 5 leaving, 6 crowd, 7 licence, 8 name, 9 money, 10 none, 0 nothing. `sunk`: 3.5.

**Cups** (order 72, right after leaves at 71; opaque, `Cull Off`, writes depth, so that leaves, wood and cups hide each other truly). One mesh of (slot, row place, turn). `_ChCup`, 4 texels a slot, written only when something moves: (rim middle, R) · (axis x, axis y, r0, rows shown) · (h, side of the wear, rows worn, seed) · (kinds, light of the body, light of the rim, gold share). Vertex: `ChWall`; fragment: `ChScale` and what follows. The cup is placed from `ChainGpu.Now.At/Reach/Tall/Knot` and `Way(l, 0) − Way(l, 6)`, so it glides with the Tree by itself. A click on a cup counts as a click on its line "deep moat ›"; pick by the ellipse of its rim and foot.

**`MoatCup`**, for all others: `Draw(Vector3 rim, float R, float r0, float h, Moat moat, float rows, float light)`; laws, fate and the person call this, nobody draws a second cup.

**Guests** (once, in the part *cups*; laws and fate use it): things that stand on a near stage but not in the Tree, or in another place there: rivals, bare stems, a second crown, a land. Twelve rows after the last node and twelve links after the last limb in the same tables, so that `ChLeaf`, `ChWood` and `ChSap` draw them unchanged; `At.z` −.9. `ChainGuests.Stand(int k, Vector3 foot, float height, float radius, float leaves, float gold, Vector3 works, float light)`, `Clear()`. If that is too much for one part, a small stage of its own with the same shaders is as good.

**Field.** `_ChField` (days a second, 0, 0, 0) and `More.w` are all the quiet field needs. A push: `BodyLight` for light, `_ChWave` (x0, A, seconds, wide) in `WhyChain.hlsl` as one function `ChHeave(x)` added to y by soil, limbs, leaves, cups; grains through `ChainFlows` or a mesh of its own.

**Laws.** Actors are guests, cups and leaves; a law itself is a function of time (0 to 1) that sets their numbers, so that `lawtime=.6` gives a still picture.

**Fate.** `_ChSure` and `ChainSure` as begun; 6.1 changes the two arguments; `ChFate.shader` for the loose light.

**Names of shots.** `cup=<id>` (near view), `law=<id> lawtime=`, `push=<id> pushtime=`, `weather=<id>`, `fate=<years> story=<seed>`, `seed=<law>`.

Order of joining: core lines (More, sunk, _ChField, _ChWave) → cups with `MoatCup` and guests → shift → laws → fate.

## 12. What is measured, what is reckoned, what is judged

- **Judged** (always `≈` on the screen): years, kinds, wear, trend, whether a moat is deep. Three answers' geometric mean; deep from five years on.
- **Reckoned**: leaves that change place (from yearly growth); how many leaves a rival has (from shares); 1 and 3 years of kappa; which futures belong to which leaf.
- **Measured**: what stays with each thing (researched), growth where its basis says so, odds of firms (5,900 American firms, 2010 to 2025) and trades (25, since 1947), the curves of the laws.
- Not to be said: [must-not-say.md](../must-not-say.md).
- A leaf count in the pictures is max(what stays, people · pay). It changes only OpenAI: 7 leaves instead of 1, because what it pays its people does stay with people, whatever it loses.

## 13. Where this differs from the builders' sheets

| sheet | here | why |
|---|---|---|
| row .019 units | .0225 | .019 was an older drawing; at .0225 two rows can be told from three |
| a law waits as "a light" | a seed of down | white belongs to being seen, every other colour is taken; a shape needs no colour |
| a year in two minutes | a year in six | 14 leaves in the air instead of 42; one number |
| buds and falls in `ChLeaf.shader` | thinned out by `pace` | they show 23 times what is measured |
| gold is the surest (rank from the wood) | ranks counted apart, gold thins first | what is kept beyond the ordinary is what rivals take |
| at rest a cup's wear | only where the moat gets shallower | calm |

## 14. Open

1. 32 cups at rest: the owner has to see it on the living Tree. If it is too much, raise the 5 years to 7 (19 instead of 30) before touching the light.
2. Pictures 8 to 12 (the two questions, five laws, a rule as a push, a phone near by) were drawn after the judges had finished: nobody but me has looked at them. The wave of the ground has only been drawn on the upright stage; its reach on the wide one (2.3) is a guess.
3. A state has two sources of odds in the project (the 200 worlds, `bases.states`); this recipe says the worlds.
4. Nothing here has run in Unity. Counts are reckoned, times are the sheets'.
