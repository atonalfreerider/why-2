# The register: what we said, locked

Everything in this project that a language model judged (needs, moats, the rule of the stop) was judged by somebody who knows how history went. No test on the past can clear it of that. Only the future can. So on 22 December 2026 we wrote down what we say about it, before it came.

**Edition 2026-12: 106 questions**, closing between the end of 2026 and the end of 2036. Twenty of them can be read by the end of 2028, sixty-five by the end of 2031.

## Open since the day it was locked

The questions with all their numbers stand in [2026-12.json](2026-12.json), the script that wrote them in [make_2026_12.py](make_2026_12.py) (it ran once and refuses to run again). The owner of this project said on 22 December 2026 that they may be public.

The fingerprint `2026-12.sha256` was pushed first (commit `6ef7487`), the questions later on the same day. Whoever wants to know that not one letter was changed since:

```bash
sha256sum -c 2026-12.sha256
```

This is an experiment about how well a machine foresees, not advice on what to buy or sell. Every number here may be wrong; that is what it is for.

## Three voices for every question

| voice | who speaks |
|---|---|
| `ours` | the rule of this project that is responsible, untouched by hand: the engine of round two, the odds of firms, the years of a moat, the shares of power |
| `simple` | the best simple guess: nothing changes, the last pace goes on, half of it, the usual share. In ranges it has our width around its own middle, so that only the middle is compared |
| `hunch` | what a language model thinks after looking at the numbers of the day: Claude Opus 5.6, made by Anthropic. It is an interested party wherever Anthropic or its rivals are asked about |

For 12 questions no rule of ours speaks. There `ours` is an opinion, it is marked `judged`, and it is scored on lines of its own.

Each question also has the day it closes, the month in which it is read, the source that settles it, what counts if that source is late, changed or gone, and what we knew on the day. Shares and amounts that offices like to restate are settled *by change*, not by level.

## How it is scored

```bash
python3 score.py 2026-12 due
```

shows what can be read by today. What came goes into `outcomes.json`, the only file that grows, each with its source and the day of reading. Then

```bash
python3 score.py 2026-12
```

checks the fingerprint and prints the scores: Brier and log score for chances, pinball loss for ranges, how often the truth lay inside the middle 50 and the middle 90, and in how many families of questions which voice was nearer. Questions of one family hang together (oil and gas, the ten largest, the seventeen holds), so families are counted, not questions.

**When may one say something?** Not before ten families have been read. One good year proves nothing.

## The rules

1. An edition is never edited, not even a slip of the pen. A question that turns out to be badly put is void, and the note in `outcomes.json` says why.
2. A new edition every quarter, with a file and a fingerprint of its own: the same questions asked again where they are still open, and new ones. `lines.py` gives what the engine and the best simple guess say of any line and year.
3. Misses are told first.
4. Before each lock a fresh reader tries to find two honest people who would settle the same question differently. In this edition two readers found some forty faults, among them a rival counted wrongly, a scorer that added unlike things together, and four questions whose answer already hung on the choice of a table. All were mended before the lock.
