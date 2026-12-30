# S43: streams, throats and proposals

Read [S40](S40-the-graph-of-causes.md) first. Yours: `CgStreams.cs`, `CgProposals.cs`, files and shaders beginning with `CgStream` or `CgProposal`, and `Assets/Resources/Data/graph/sample-proposals.json`.

## What it says

People and swarms buy from swarms and sell to them. What a swarm buys goes from its fears and wants, as a **stream**, through a narrow place, a **throat**, to the few who can supply it. Whoever stands in the throat keeps something of what runs through. The picture must let one see at a glance **where a throat is narrow, where much runs through it, and where there is still room to stand**.

## A. The streams (group "Streams")

Data: the fifteen bodies of kind `good`. `CgPlaces.At[i]` is the middle of the throat, `CgPlaces.Radius[i]` half its breadth (few can supply it: narrow). `open` 0..1 how badly the need is met: how much runs. `giant` 0..1 how likely a giant gives it away. `room` 0..1 what is left to stand on. Links of kind `stream` lead from a swarm's fear or want to the good; `part` is that drive's share. All judged: "≈".

Each stream is drawn as **strands of light that run**: from its fears and wants they come together, squeeze through the throat and spread behind it to those who sell it today (small grey stones, one for each of `sellers`). About 40 to 120 strands a stream by `open`, thin, blue (what swarms want is mind), none dead straight, light running along them always (`WhyFlowCycles`). Think of an hourglass lying down, or of a river at a gorge, not of a cone.

The **throat** itself: a gorge of cut shards about the narrow place, dark, edged with light; its walls glow gold by `room` (gold is wealth: here one can keep something). Where `giant` is high the walls are broken: shards drift off.

While the group opens the streams grow from their drives to the throat and on. When a good is chosen its stream stays bright and the others step back (`Draw.Dim(i)`).

## B. The proposals

Businesses that would stand in a throat. Read as bodies of kind `proposal` by `CgProposals.Join(book)`, which `CgLayer` calls once before anything is drawn (`book.Add`).

**Where they come from**, in this order:
1. A run that takes pictures or tests (`PersonalProfile.Pictured`, see how `Personal/` decides it) reads **only** the made-up example `Data/graph/sample-proposals.json`, unless the person started it with `-proposalsinpictures FILE`.
2. Otherwise the person's own file `~/.why-personal/proposals.json`, if it is there. Nothing of it goes into a log, a cache or a file; if it cannot be read, one line says so without its contents, and the example is shown.
3. Otherwise the example, marked "An example" in its cards.

`look.py shots LIST --own-proposals FILE` passes the switch on, refuses an `--out` inside any Git repository, and says in one line what it did. You never open or print a file under `~/.why-personal/` or `LocalPersonal/`; for your own tests write a made-up file into your scratch folder.

The form, for both files:

```
{ "note": "…", "proposals": [ {
  "id": "short-id", "name": "at most five words", "line": "one sentence: what it is",
  "stream": "reputation", "rank": 1,
  "throat": "why this has to pass here", "pushed_by": [ { "drive": "swarm:…", "share": 60 } ],
  "sells": "…", "buyer": "…", "price": "…", "found_by": "…", "run_by_swarm": "…",
  "holds": "…", "killed_by": "…", "law": "…", "start_cost": "…", "first_30_days": [ "…" ],
  "income": { "low": 0, "middle": 0, "high": 0, "why": "…" }, "cheap_test": "…",
  "marks": [ { "name": "Need", "of100": 70 } ], "sources": [ { "name": "…", "url": "…" } ] } ] }
```

Everything but `id`, `name`, `line`, `stream` may be missing. Unknown fields are passed over; an unknown stream is an error that names the proposal's place in the list, not its words.

**How they look:** a **gold ring of cut plates** round the stream, right at its throat, the strands running through it; several at one throat stand one behind the other along the stream, the best (`rank`) nearest to the narrow place. A thin gold thread runs from each ring to the person's want for food (`person:food`): what it takes from the stream it brings home. Rank is told by the brightness of the ring; the first three carry their name, the others only when pointed at.

## C. The cards

Through `CgScreen.Fill[CgKind.Good]` and `CgScreen.Fill[CgKind.Proposal]` (S41 makes them; until then write to that form):

- **Good**: name; `says`; four bars "Few can supply it", "The need is open", "A giant may give it away", "Room left", each "≈"; what is paid (`pay`, `number` with its link); "Who stands here today" (`sellers`: name, price, income if known, link); "Who stood in such a place before" (`past`: name, since when, what broke it); the proposals at this throat, a press goes there.
- **Proposal**: name; `line`; "In the throat" (`throat`); buyer and price; what it could bring in a year, as a bar from low over middle to high, "≈"; "What holds it" and "What kills it"; "First 30 days" as a short list; "A cheap test"; the marks as bars; sources.

## D. The example

Three made-up proposals for a made-up person, Alex Mercer, good enough to show the form, each said to be an example. No real person's plan.

## Done means

Pictures, wide and upright: streams open; one good chosen with its card; a proposal chosen with its card; the whole graph with streams and proposals; six moments of the opening. A unit test for the reading (missing fields, unknown stream, broken file, nothing of the file in the log). Your list: `Tools/look/lists/graph-streams.txt`.
