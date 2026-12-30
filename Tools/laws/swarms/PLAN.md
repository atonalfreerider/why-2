# Swarms of agents: where their lines stand in June and at the end of 2027

*Track 1, 30 December 2026, a little after nine in the morning. The rule (parts 1 to 3) is the one of [the next six months](../now/PLAN.md); my own word was written into [ahead.py](ahead.py) before the rule was run once. What is changed later stands at the end, with the hour and the reason.*

**What the owner asked.** Look at the present slice of time and forward: a new player is on the table, swarms of agents, who buy from and sell to each other.

## 1. The lines

Eleven lines from the research of 30 December ([lines.json](lines.json): every value with its day, source and how it was got: measured, derived, reported, claimed). They are young: two to seven points each, some counted by firms that sell to swarms. So this is a weaker forecast than the one of 28 December, and the ranges say so.

Left out: raw counts of payments (half of them are sellers who pay themselves), what firms say of their own future, lines with one value and no day on which the next will be printed.

## 2. Two voices

- **The rule.** `level`, the middle of all points, for money and sellers in the payment protocol, because they jump about and their counting changes. `fades`, the pace of the last twelve months which halves every twelve months, for everything else: on logarithms for counts, on the log of done to not done for shares. This is what missed least for lines of this kind in the tests at past clocks. No number in it is fitted.
- **The writer.** My own middle and the range in which I expect the truth in 80 of 100 cases, from the same points and from what the research says about the causes.

**What stands on the card:** the mean of the two on the line's own scale, and my range around it, moved by as much. Both voices are locked apart, so that in 2027 one sees who was worth listening to.

## 3. Questions with yes or no

Ten, each with a day, a place where the truth will stand, and a rule for odd cases. Only my own word stands behind them: nobody stakes money on them.

## 4. What a large platform will give away

For each of the fifteen streams of goods that swarms buy ([streams.py](../../graph/streams.py)) stands a chance, `giant`: by 30 December 2028 at least one of Amazon, Anthropic, Cloudflare, Coinbase, Google, Mastercard, Meta, Microsoft, OpenAI, Shopify, Stripe or Visa gives it to anybody who builds agents, free or as a part of something they already pay for, in a form that a buyer of ordinary means would take instead of a small seller. These fifteen chances are locked here too. Whoever builds a business on a stream bets against this number.

## 5. What would prove this wrong

| | It stands if | My chance |
| --- | --- | --- |
| W1 | At least 7 of the 11 lines end inside their ranges in 2027 | 70 |
| W2 | The mean of both voices misses less than the rule alone | 60 |
| W3 | The mean of both voices misses less than my own word alone | 50 |
| W4 | Over the ten questions my word is better than saying 50 to each (mean squared miss under 0.25) | 80 |

`forecasts-2027.json` is written once and locked before the year ends. In July and December 2027 `python3 Tools/laws/swarms/ahead.py settle FILE` counts.

## Changes

1. **09:03, after the rule had been run once and before anything was written.** Where all points lie within four months, `fades` turned two months of growth into a pace for a year (the survey of KPMG: 53, then 62 two months later, gave 87 for June). Such a line now has my word alone. It touches this one line.
