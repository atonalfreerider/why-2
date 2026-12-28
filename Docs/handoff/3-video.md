# Track 3: scripts for the voice and for films

*For Sonnet 5.6 at effort medium. You write words and plan pictures. **You record nothing**: no call to the voice service, no video, until the owner approves it in the chat. State of 22 December 2026.*

**This track rests.** The owner on 27 December 2026: "don't re-record any videos or audio". The films in `Captures/films/` show the look of 22 December. Since then the walk has two stops more, people are heads, a moat is a set of rings, and five new pictures stand in the app; read [forms.md](forms.md) before writing a word about what one sees.

## 1. What there is

| Script | Stops | Words | Clips on this computer |
| --- | --- | --- | --- |
| The clock's tour (`tour.json`, `tour_narration.json`) | 67 | all but `rules`, 31,000 characters, about 30 minutes | 63; none for `genesis`, `origin`, `rules`, `calorie_flow` |
| The older economy tour (`economy_tour.json`, `economy_narration.json`) | 21 | 20; none for `hills_advantage` | none here |
| Two stories (`story_ai_*`, `story_revolutions_*`) | 16, 17 | all | none here |
| "Show me around" in the present (`Frontier/FrontierWalk.cs`) | 15 | one or two lines on the screen, nothing to hear | none |

The JSON files lie in `Assets/Resources/Data/Walkthrough/`, the clips in `Assets/Resources/Audio/` (Git leaves them out). The voice is called JohnV4. A film of the whole tour was recorded in November (33:15, upright and wide; how: `Tools/capture-walkthrough.sh`);
it is not in this folder any more, and the app has changed much since.

## 2. How it must sound

- To the viewer or impersonal, **never "I"**. Short sentences, one thought each. Name the thing the eye is on, then say why it is so.
- About **17 characters a second**. A stop of 20 seconds is 340 characters.
- **Numbers as one speaks them**: "seventy of a hundred dollars", at most one every ten seconds. "≈" on the screen is "about" in the voice.
- What is judged or simulated is said so: "by our reckoning", "nobody knows; this is how often it went so before".
- No sentence from [must-not-say.md](must-not-say.md). No number without a source: it stands in the app's data, or research finds one (order it, see below).
- Real people: only what [direction.md](direction.md) allows. No reasons for what private persons did, no advice on money.
- Show, then tell. If the picture says it, the voice is silent.

## 3. The work, in this order

**V1. The present, spoken.** The 15 stops of "Show me around" have lines on the screen, but no voice. Write one: 15 stops, three to four minutes in all, so that somebody who only listens understands the Tree. The lines as they stand:

1. Everything we make grows on one tree. Each crown stands on what it needs.
2. Most machines that think run on NVIDIA's chips. Those come from one firm in Taiwan.
3. Money falls from buyer to seller. What stays beyond the usual is gold. Eight firms hold 70 of 100 dollars of it.
4. By our reckoning TSMC's moat is deep: ≈ 11 years for a rival. OpenAI's is shallow: ≈ 2.
5. A few laws hold in every trade. One of them: gold draws rivals.
6. The field never stands still. Machines push from above, the ground moves from below.
7. The golden ring: those who own it all and steer it. One in a hundred owns 42 of every 100 dollars.
8. In 1900 the top was shops: on horses, on grain, on farmers. The longest chain of work was shorter: some 5 to 8 steps. Today some 10 to 14.
9. The same world as a map. Land is power. Every light is people.
10. Between states a blow mostly brings a blow: 69 times in 100. After a kindness a blow comes 50 times.
11. Money runs through every mind. What runs past, and who else could do it, decide what stays.
12. Nobody knows next year yet, so the gates stand open. Turn the year back and see what came.
13. 39 times the clock was set back, and our laws had to say what comes. For matter they beat the simple guess 9 times in 11, for people 4 in 16.
14. A head is as solid as its chance to stay in office. Of 29 leaders of states about 11 may be left at the end of 2030.
15. You stand in this too. Find your place, and the ways that lead up.

Result: `Docs/handoff/scripts/present-walk.json` in the format of `tour_narration.json`, and `present-walk.md` to read it: for each stop what one sees, the words, the seconds, the source of each number.

**V2. The clock's tour, repaired on paper.** Its pictures have changed. Seven places where the voice and the picture part (counted as of 28 December 2026, with the silent stop 8 `rules`):
- 33 `mammals_radiate` and 34 `calorie_flow`: the food chain is a layered cake now, each layer a tenth of the one below; there are no arcs that thin out. And "It will return, in money, when we reach the economy" (34) promises a scene the tour no longer leads to: it ends in the present.
- 13 `galaxies_split`: "Other galaxies drift outward, away from our track ... Watch the red layer spread and thin as space keeps expanding." Our own line no longer sends anything out; the blades are sizes, each a thousand times wider than the next, and they do not move (orders [S32](orders/S32-one-white-root-and-blades-that-turn-back.md) and [S37](orders/S37-blades-without-an-end.md)).
- 16 `sun_planets`: "The leftover disk built Jupiter and the other planets. Watch them split off here onto their own outer tracks." No tracks of planets are drawn.
- 66 `convergence`: "all three levels arrive together." At Now stand the blue streams and the red thread; the green ends before the branch.
- 67 `step_back`: "Explore any era and follow the lines from cause to effect." There are no such lines any more; beside the moments stand the equations of the laws that brought them about.
- In the older economy scene, 15 `atom_person`: "Where they stand on this hillside". The person stands alone there, without a hill.

The stops one had to see from near (44 `population_curve`, 45 `lifespans_gender`, 56 `world_wars`) are flown close since 28 December, and "a number of people shown on screen" (44, 62) still fits: the key counts them.
Walk through all 67 against the pictures of `look.py test` and list every stop where word and picture part. Result: `Docs/handoff/scripts/tour-changes.md`, old words beside new ones. Change `tour_narration.json` only after the owner has read them.

Proposed words for two of them, on paper only, 27 December 2026 (the spoken text in `tour_narration.json` is unchanged):
- 33 `mammals_radiate`: "With the dinosaurs gone, placental mammals radiated into the empty niches: whales, bats, horses, cats, dogs and primates. The little layered cakes above the tree show who lives on whom: plants below, plant eaters on them, hunters on top."
- 34 `calorie_flow`: "Plants capture sunlight, and every step up passes on only about a tenth of the energy. So each layer of the cake is a tenth of the one below. Grasses feed moths, moths feed swallows, swallows feed falcons, and very few falcons can live on it."

**V3. Five short films**, 60 to 90 seconds each, as scripts with pictures. Each has one question and one answer:
- *Who can be pushed out?* Deep and shallow moats, NVIDIA beside TSMC beside OpenAI.
- *What if it stops?* Electricity, then Taiwan. (Say that it is the worst case: [1-theory.md](1-theory.md), experiment 3.)
- *Can one predict?* The honest one: turn back to 1990, see what the rule got wrong. The web, the chips, the landline.
- *The world as large as its power*, 1980 to 2050.
- *One person in the river.* A nurse, a cashier, a founder, and you.

**V4. A teaser** of 30 seconds: from the first flash to you.

**V5.** After track 1 has decided what becomes of the older economy scene: what of its tour can be told on the Tree.

## 4. The form of a film script

One file each, `Docs/handoff/scripts/<name>.md`:

| s | What one sees (view, keys or a line for `look.py shots`) | On the screen | Voice | Source |
| --- | --- | --- | --- | --- |

Above the table: the question, the answer in one sentence, who it is for, how long, wide or upright. Below it: what is missing to film it (a camera flight, a picture), as an order for the coding track. Take the pictures of every row with `look.py shots` and look at them before you write the words:
the words for a picture nobody has seen are always wrong.

## 5. Checks

- `python3 Tools/check-narration.py tour|economy|ai|revolutions [stops]` asks Jev whether the voice contradicts the screen or claims more than it. It needs the key ([../jev-setup.md](../jev-setup.md)) and costs next to nothing. For V1 give it the lines above as the on-screen text; a small change to the
  script is welcome.
- Count the characters: seconds times 17.
- Read it aloud once, whole.
- Order missing facts from research with one line in [orders/](orders/): what, for which sentence, how exact.

## 6. Done means

The scripts lie in `Docs/handoff/scripts/`, every number has its source, the check passes or its complaint is answered, and the owner has a list of at most five questions. Then commit and push. Recording is a separate step with a yes of its own.
