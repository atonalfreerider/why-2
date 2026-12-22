# Yearly accounts of 15,974 firms, 2007 to 2025

`firms-accounts.csv.gz`: 133,588 rows, one for each firm and year. `firms-names.csv.gz`: name, place (US and state, or the country), and the last year with figures. Both join on `firm`, the firm's number in the register of the US Securities and Exchange Commission.

| column | what |
|---|---|
| `sales` | the largest total the firm reports as its sales in that year (ten ways to name them, or goods plus services) |
| `op`, `net` | what was left of the work itself, and at the very end |
| `ocf`, `rd`, `gp` | cash from the work, research, sales less the direct cost |
| `assets`, `eq`, `cash` | at the end of the year (31 December only: firms whose year ends in another month are often empty here) |

All in **thousands of dollars of the day**. Empty means not reported, not nought.

**From:** the public tables of the Commission (`data.sec.gov/api/xbrl/frames`), read on 21 December 2026; its data may be used freely. **Made by:** joining one table for each figure and year; firms that changed their number are joined when the sales are the same;
181 slips of the pen (a year twenty times off its neighbours, or sales sixty times what the firm owns) are left out.

**Know before you use it**
- Reports in this form began in 2009 for the largest firms and in 2011 for the small ones. Count from 2010 or 2011, not from 2007.
- A firm that is no longer there was mostly bought (45 of 100), seldom broke (under 5): Daepp and others, 2015. For twenty large firms that still file, `last` was set to 2025 by hand.
- A firm that buys another grows by it.
- Not in it: the trade of each firm (an open order, R3 in `Docs/handoff/4-research.md`), its age, firms that are not listed, and most foreign ones.
- The studies made with it: the bases in `Tools/frontier/research/moat/laws.json` and `laws/trials_firms.py` (which still reads the workshop's own file, not this one).
