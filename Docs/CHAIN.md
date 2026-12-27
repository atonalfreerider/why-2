# The Tree: the present arranged by cause

The map of the present ([FRONTIER.md](FRONTIER.md)) answers *where*: who stands where, how high, how many. It cannot answer *why* things are as
they are. This page is the design and the contract of the first way to see the present, `Assets/Scripts/Frontier/Chain`. Every actor leaves its
place on the land and stands where cause puts it: on what it needs, under what needs it.

Five forms of the same facts were drawn. The owner of this project chose the Tree, and it is what opens when one comes down from the clock. The
record of the choice is in [frontier-review/REVIEW.md](frontier-review/REVIEW.md).

**Everything stands on what it needs. At the top: machines that think.**

![The Tree](images/tree.jpg)

## What a stranger should see in five seconds

1. A great tree in the night. Its crown is blue and gold: machines that think.
2. It stands on limbs, the limbs on a trunk, the trunk on red roots: oil, ore, coal, sand.
3. Its crowns are thin shells of plates, most of them red, green or blue. Only a few are gold.
4. Above everything hangs a golden ring, and gold rises to it and rains back.

## The law

| What you see | What it means | From |
| --- | --- | --- |
| A plate of a crown | One billion dollars a year that **stays** there: pay, profit, rent, tax and the wear of machines. All plates together are about 42 of every 100 dollars the world makes in a year | researched, `stays.json` |
| Height | How many steps of work stand beneath a thing, one on the other, each of which the next cannot do without. What comes out of the earth is 1, and the roots lie under the ground | counted from the links |
| Where a crown grows | Out of the one thing it could least do without. Its other needs are there and show when it is picked | the strongest need, judged |
| Wood | From every plate one fibre runs down to the rock, through what the thing needs. So a limb is as thick as all the plates it carries, and under a crown it forks as often as it takes to hold the shell up | counted |
| Colour | What the thing works on: matter red, life green, knowledge blue. A crown that works on two has plates of both; no plate ever mixes them | judged |
| Gold plates | The part of what stays that an ordinary business would not keep: beyond ten of each hundred dollars of sales | computed |
| How bright a plate is | Money for each person at work there | computed |
| A neck in the wood | Nobody else could do this soon. The narrower, the longer it would take | need × months, judged |
| Drops falling under the bark | What a buyer pays a supplier | measured or estimated |
| Grains climbing at the edge | What was made, on its way to who needs it | the same link |
| Rings of panels round a crown | The moat: what keeps rivals out. One ring is one year, its colour is the kind, the strongest nearest | see below |
| Small crowns outside the rings | Those who try to get in, at the size of their share | researched, judged |
| Panels gone from the outermost ring | What wears the moat down, where it gets shallower today. A dim ring coming round: it gets deeper | researched |
| A plate that joins the rim, a plate that comes loose | One billion dollars a year won or lost. One second on the screen is one day in the world | measured growth, see below |
| Blue light from above, a wave in the ground, a pale band from the side | What pushes the field: technology, the environment, a rule made by a state | researched |
| A plate that is there only part of the time | It may be there in so many years, with that chance | counted, see below |
| A steel bar | A state can close this place: an export licence, a strait | sourced |
| The ring | Everyone alive has the same length of it, and it is as thick as what they own. The lower half of mankind is a thread, the richest hundredth a flame | measured |
| Lights inside the ring | Who steers: founders with votes, funds that vote for others, states with a hand on a gate | sourced |
| Gold rising and raining | Profit on its way to the owners; loans and new shares on their way back | measured |
| A plate that sinks away | One billion dollars a year that is no longer earned, after a stop | computed |
| White | Being seen, and nothing else | measured |

**How height is counted.** For every kind of work: one more than the highest kind of work it cannot do without (a need of a half or more). Makers
of the same thing stand level. Where two kinds of work need each other, the weaker of the two needs is left out; nothing else is. Nobody was put on
a step by hand, and which firm stands on top follows from the links. A machine counts only where so much of it was new that half of the year's work
would have stopped without it.

**The chain has about doubled, but not steadily.** Read by that one rule, the longest chain of work had 5 steps in 1900, 7 in 1929, 6 in 1955, 9 in
1980, 9 in 2000, 10 in 2015 and 11 today. In 1900 it was shops, horses and carts, grain, farmers, farmland. Today it is machines that think, clouds,
servers, their chips, the works that make chips, the machines in those works, ordinary chips, silicon plates, silicon, power, coal. The leap came with
the chip, before 1980; the internet of 2000 added no step. Each count hangs on a few judged needs: with any single one of them on the other side of
half, 1900 has 4 to 6 steps, 1955 has 5 to 8, 1980 has 7 to 11 and 2015 has 8 to 11. So the climb from 1900 to 2015 is sure, the order of neighbours is
not.

**What was the peak becomes the floor, if others work with it.** Railways, steel, power, oil, chemicals, large computers and telephones all lie beneath
a later peak; cars, radio sets and television never do. And the floor keeps less of each dollar than the peak did: electric power kept 27 cents after
taxes and interest in 1927, 14 in 1955 and about 9 in 1999. That is one reason why the gold moves on.

**Neck and gold are two marks.** They do not go together by themselves. Builders, farmers and schools are hard to do without and keep no gold; of a
hundred gold dollars only about a fifth lie where the neck is narrow. What holds is that nearly nine of ten gold dollars lie with some forty-five
single firms, through which one dollar in twenty runs.

## Moats

A stream of money draws others to it. What keeps them out is a moat, and it is told in **years: how long somebody with plenty of money would need to
take the place**. Three answers make the number, each turned into years, and the depth is their geometric mean, so that none can make a moat alone:

1. how long it took those who tried, as a researcher read the evidence;
2. how far a rich newcomer would get, as Jev reads the same evidence without the researcher's verdict;
3. what buyers would do if it alone asked a tenth more. A trade can be hard to enter and yet be full of firms that are all alike.

From five years on the moat is called **deep**, below that **shallow**. Under one year, or where nothing keeps others out, there is **none**. Nine
things can keep others out: they do not know how; the biggest is the cheapest; everyone is there because everyone is there; leaving costs too much;
the place is taken; the law forbids it; a trusted name; use makes it better; it costs more than others can raise. The rule is code
(`Tools/frontier/build_moats.py`); the judgments behind it are data (`moats-judged.json`), the evidence has its sources (`research/moat/`).

Of the 257 firms, trades, goods, gates and kinds of work that were looked into, 164 have a deep moat, 64 a shallow one and 29 none.

What the numbers said when they were in, before anybody drew them: **the machines on top stand on shallow moats, and those who feed them on deep
ones.** Of 24 new best AI models since January 2024, 22 were matched by another lab, typically after about two months. ASML's finest machines have
had no rival at all.

A person has a moat too, by the same rule: how long a newcomer needs to learn the work, and how few others could do it. Anyone learns the till in days;
a surgeon takes thirteen years.

**How it looks.** A moat is what one has to cross: rings of flat panels lie round a crown, one for each year, a half year half a ring, no moat no
ring. On the whole tree they are thin and quiet, at rest only round the few that have a word; "Power" lights those that are named and draws the
others it asks about faintly. A click comes close: one looks down on the rings, the crown stands lifted on its limbs, the words at the right point at
the rings they speak of (on a phone they stand under them, beside the stem), and the rivals stand outside
the last ring, each with a small crown of its own, and one sends a plate toward the middle as far as the moat lets it. One sentence names who tried last
and what came of it. Where there is no moat the others stand at the same height, close by.

![TSMC: a deep moat, about eleven years](images/moat.jpg)

A moat is not a promise. Of a hundred firms with a deep one, fifteen are gone or bought ten years later; of a hundred without, twenty-nine. It bends the
field a little; it does not stop it.

## The laws everyone lives by

Nine short sentences hold for a shop, a chip maker and a state. Each has a number anyone can remember, the evidence for it, what speaks against it, and
how firmly it holds (`research/moat/laws.json`).

A law is not a text here. It is a play of eight seconds that anyone could guess with the words covered: the gold falls to the ground when six others can
make the same medicine, rivals lean toward the light of a golden crown, a stream leaves one stem and runs up another. A small light waits over a crown
where a law is at work today; "Laws of survival" (key L) goes through all nine, with the same nine numbers and, beside each play, the Tree with five places
where it happens now.

| Law | The number on the screen | Holds |
| --- | --- | --- |
| Spend more than comes in, and you die. | Of 100 firms that lose money for years, 43 are gone or bought five years later | mostly: others often fill the store again |
| Where all can do it, the price falls to the cost. | When six firms copy a medicine, it costs $5 instead of $100 | firmly, for things that are alike |
| Gold draws rivals. | Of 100 firms that earn best, 43 are still at the top five years later | half: half of a lead is still there after ten years |
| Big stays big. | After ten years 55 of 100 small listed firms are gone or bought, of 100 giants only 7 | half: size protects, but it does not speed up |
| Every doubling makes it cheaper. | A watt of solar panel: $132 in 1975, 12 cents in 2025 | mostly: things made in numbers, not nuclear plants |
| The better way takes the stream. | Horse to motor: from 10 to 90 of 100 in 37 years. Steam to diesel 12, film to digital 6 | mostly, but it can take a lifetime |
| When the ground moves, all move. | The oil stop of 1973: oil four times as dear, US factories down 12 of 100 | mostly. Counter-case: Hormuz, shut in 2026, and factories in Europe and America made no less |
| Give back what you get. | A blow is answered with a blow 69 times in 100, a kindness still 50 times | weakly: old habits tell the next move as well as the last blow does |
| Run to stay where you are. | Of the ten most valuable firms, three are still in the list ten years later | mostly: by value the top changes fast, by sales slowly |

The sentences and their proofs are in `laws-play.json`, how firmly each holds and what speaks against it in `field.json`. A proof is shown only while
its numbers stand in the evidence too (`LawFacts`). **Seeing a law at work is not the same as forecasting with it.** Tested on the past, one law made
forecasts better, and only by a hair (*The better way takes the stream*, for things at home); one was in the engine from the start (*Big stays big*);
seven failed or could not be told ([PREDICTION.md](frontier-review/PREDICTION.md)).

![Gold draws rivals](images/law.jpg)

**The field never rests.** At rest one second is one day: a plate joins where a trade grew last year and one comes loose where it shrank, as many as were
really won and lost. That is about four plates of fifty thousand each second. Growth of the whole Tree is taken out, so that what one sees is one thing
gaining on another.

Then something pushes. Technology comes as light from above, the environment as a wave through the ground from below, a rule made by a state as a band
from the side. Each lifts some crowns and sinks others, and against a wave in the ground no moat helps. Twelve such pushes are under way today, and one
after the other passes through the Tree when nobody touches it. Between any two of the seven years one can see what pushed then: forty-two more, from
the assembly line to the smartphone, from the Dust Bowl to Covid.

## What may come

On the Tree the future of a firm or a state is never one line. It is a field: loose plates, thick where many futures land and thin where few do. The
years ahead of a person are roads that leave the brow, as broad as they are likely ([forms.md](handoff/forms.md)). The width comes from what really happened to firms of that size, states of that growth and people of that age, not from a feeling.

**Firms.** What became of 5,900 American firms, counted again after 1, 3, 5 and 10 years between 2010 and 2025. How far a firm's sales may go is read from firms of
its size and its last year's pace; how much of each dollar it may keep, from the class it starts in; the two are taken to share half their chance
(assumed). How many are gone or bought depends on size, on years of loss in a row and on the moat: behind a deep one about half as many are gone after
ten years. A firm that loses money has no profit to count, so its field speaks of sales.
![What may become of OpenAI](images/future.jpg)

**Trades and goods.** What 25 American trades did in every stretch of one to ten years since 1947, after rising prices.
**A plate's solidness is exactly its chance**: plate number 800 of a firm with 600 today is as solid as the share of firms like it that grew by a third.
Nothing here is a forecast of one firm (`Tools/frontier/build_field.py`, `field.json`).

## What one can do

- **Pick anything.** It becomes the trunk: what it needs are its roots, what needs it is its crown, and a short reason stands at each. The rest of
  the tree steps back.
- **What if it stops?** A shock runs up (what cannot be made) and down (who is no longer paid). The scarcest input decides, as in a field of wheat. A
  clock counts the months; stocks last a while; what finds another source comes back. Plates come loose and sink away, and the number is the sum. See below.
- **Follow the money to the ring.** The camera rises, the classes and those who steer are named, and what rains back is shown with where it lands.
- **Go back.** 1900, 1929, 1955, 1980, 2000 and 2015 (the United States) and today (the world) grow by the same rule. A trade keeps its identity
  through the years and glides to where it stood. A plate is always the same part of all that was made, so it was worth less then: $160,000 in 1900,
  $870,000 in 1929, $3.6 million in 1955, $24 million in 1980, $86 million in 2000, $150 million in 2015. The past trees hold only the trades that were
  looked up (54 of 100 dollars of all that was made in 1900, 38 in 1929, 24 in 1955, 22 in 1980, 7 in 2000, 5 in 2015), so a smaller tree does not mean
  a smaller country. Where only the world's total of a trade was found, America's part of it is taken.
- **Come down to one person:** a head that the river runs through, with what stays in the mind, what protects them as rings round the neck, and the years
  ahead as roads from the brow.

![NVIDIA: what stands on it, what it stands on](images/why-nvidia.jpg)

![One person: a nurse](images/person.jpg)

## What falls when a thing stops

Ask any of the 148 things and the Tree answers with one number: how many of all its plates are down in the worst month of the next three years.

| It stops | Plates down | |
| --- | --- | --- |
| Electricity | ≈ 67 of 100 | banks, shops and carmakers within days |
| Banks | ≈ 44 | nobody can pay anybody |
| Phone and data networks | ≈ 43 | |
| Clean water | ≈ 35 | |
| Oil | ≈ 34 | after three months, when the stocks are gone |
| Farmers | ≈ 15 | |
| Ordinary chips | ≈ 6 | carmakers first, two months in |
| TSMC | ≈ 3 | |
| NVIDIA | ≈ 1 | the machines one has keep running |
| OpenAI | less than 0.1 | |

![Taiwan stops, six months in](images/stop.jpg)

**The gold hangs at the top, the weight rests at the bottom.** What earns the most today could stop tomorrow and most of the world would go on; what
keeps nine cents of a dollar cannot stop for a week.

Every number here is judged. The rule is the same in the app (`ChainShock.cs`) and in the tool that builds the data (`Tools/frontier/build_chain.py`,
class `Shock`); compared for all 148 things, the two never differ by more than 0.3 of 100 plates. What it leans on:

- **Everyday needs.** Researchers wrote down what is special about a trade and left out what is plain: a shop needs power, a bank needs a phone line.
  Jev was asked of all 9,498 pairs of trades without a link whether the one uses the other itself, and how much of its work would stop; what it found
  was gone through by hand (`research/chain/everyday.json`). These needs draw no limb and make no step, or everything would stand on the same four
  things. They count when something stops.
- **Stock.** A buyer lives on what it has. Computers wear out over five years, a power line stands for ten without new copper.
- **Others.** Half of what others can make up for comes within the months the link names.

## Words

At rest at most fourteen names and one line. The peak is named by what it does ("Machines that think"), not by one firm. One number a label, "≈"
before anything judged or simulated.
