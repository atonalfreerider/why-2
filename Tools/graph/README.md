# The graph of causes

What rests on what, from the light cone to the fear of starvation, worked out here and drawn by the app (key **K**). What it means: [THEORY-5.md](../../Docs/theory/THEORY-5.md). How it is drawn: [ARCHITECTURE.md](../../Docs/ARCHITECTURE.md).

```bash
python3 Tools/graph/export.py
```

writes `Assets/Resources/Data/graph/graph.json` in a few seconds; with `--check` it says whether the file is what would be written. Nothing else in this folder is read by the app.

## What stands in it

| | How many | Where they come from |
| --- | ---: | --- |
| Laws | 260, and one open step | the [book of laws](../laws/README.md) (all 18 eras including chemistry) without the ten that fell; [laws.py](laws.py) says on what each one stands |
| Rules for dealing with many and with strangers | 16 | [rules.py](rules.py), gathered 30 December 2026 |
| Players | 4 | a person, an organisation, a swarm of agents, a state: [players.py](players.py) |
| Wants and fears | 40 | five and five for each; those of a person are the first ones of this project, word for word |
| What can get better or worse | 32 | eight for each player |
| Causes | 556 | [causes.py](causes.py): each with its size, how sure it is, what speaks against it, its source |
| Players by name | 73 | 44 firms and 29 states between shrinking and growing, now, in 2027 and in 2029: [named.py](named.py), from the forecasts locked in December 2026 |
| Streams | 19 | 15 swarm-input streams plus 4 high-value swarm commercial rivers (`migration`, `brokerage`, `production`, `making`): [streams.py](streams.py); small-seller counts: [flows.py](flows.py) |

2,903 links join them. Four kinds of link mean *cannot do without* (a law on a law, a want on a law, a cause through a want, a want in a player); the others say what a cause lifts or lowers, which want an outcome feeds, what pushes what, and where a stream runs.

## How a link came to stand

1. One hand wrote 433 links between laws, each with a reason. The authors of the book had named 469 of their own before anybody thought of a graph.
2. Six readers tried to refute all 671 different ones. Of those named twice they would defend 84 in 100, of those from one hand 60, of the book's alone 24.
3. What stands is the readers' choice with six decisions of ours; [judge.py](judge.py) asked Jev about every one of them and about pairs drawn by chance beside it.

The causes were gathered by several researchers, every row was read again by a second one, and four editors gave them one voice. Jev judged which rows say the same and which law is at work; code decides.

## Why a body is as large as it is

Every law counts one, every want or fear one, a kind of player four, a cause a fifth. Each hands its count down to what it stands on, in equal parts. So size is what rests on a thing, near or far, and nobody's opinion.

## Where a body stands

[layout.py](layout.py): springs along the links, everything pushes everything else away, and height is kept: whatever stands on another stands above it. The app keeps these places as places of rest and hangs every body on a spring there.

## A list of your own

A business that stands in the throat of a stream is a gold ring in the app. Three made-up ones come with it (`sample-proposals.json`). Your own list goes into `~/.why-personal/proposals.json`, on your computer and nowhere else; the app then shows it instead: a ring with a number for each, and a list beside the picture. A run that takes pictures or tests never opens it.

```bash
python3 Tools/graph/proposals.py ~/.why-personal/proposals.json --write --page ~/.why-personal/proposals.html
```

checks the list, counts a hundred tries of each from the counted incomes of small products ([market.py](market.py)), writes them into it, and makes a page to read. The fields stand at the head of [proposals.py](proposals.py).

## What it cannot do

**It foretells nothing.** On 71 shocks of the past the links alone named the right direction in 53 of 100 cases; whoever knew only whether the news was good or bad was right in 70, and both together in 71 ([test](test/PLAN.md), [pushes.py](pushes.py)). The app shows them as "what the links say", with that sentence beside them.

Judged and not measured, and marked "≈": few, open and giant of every stream; what weighs how much for a swarm; the size of a push. Where money runs has been counted, and it does not follow what was judged ([flows.py](flows.py); [THEORY-5.md](../../Docs/theory/THEORY-5.md), part 6).

## Beside it

- [market.py](market.py): what small sellers can expect in a narrow place: a hundred tries each, starting from the counted incomes of some 15,000 small products.
- [flows.py](flows.py): two counts of where money runs, 30 December 2026: 132 small products and the largest shop of small tools. Only sums are kept here (`data/flows.json`); single incomes stay outside, as the rules of the directory they come from ask.
- [Tools/laws/swarms](../laws/swarms/PLAN.md): where the lines of agent swarms stand in June and at the end of 2027, locked on 30 December 2026.
