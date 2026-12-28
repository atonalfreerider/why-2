# From today

What the tested laws say, on 27 December 2026, about 29 states, 44 large firms and the people at their head. The plan was written first: [PLAN.md](PLAN.md); what was changed on the way, and why, stands at its end.

**No advice.** These are counts of what happened to others in the same place, not knowledge about a person, a firm or a share. "Leaves office" holds all causes together.

| Question | The law that speaks | How it did on past clocks |
| --- | --- | --- |
| Is the head of the state still there? | the calendar of elections, told who hangs on a parliament and who may not stand again | 11,279 cases since 1980: its miss is 91 of 100 of the next best count, in democracies 83, elsewhere no gain |
| How fast does the output grow to 2031? | half the state's own pace of ten years, half that of all | 94 of 100 of "as fast as in the last five years"; no gain since 1995 |
| How many people in 2031? | the UN's reckoning by age | for the whole world it lost against the last pace |
| A democracy in 2030? | how often states of its class, and with or without a change in the last ten years, were one five years later | 29 of 100 of "all alike"; the class alone does nearly as well (30) |
| A new war between states to 2031? | the plain share, 2 of 100 | nothing beat it |
| Sales in one and in three years | what the 300 yearly books of other firms that looked most like it went on to do | 93 and 91 of 100 of "it stays"; ranges held 77 of 100 |
| What it keeps of a dollar in three years | the change those 300 made | 90 of 100 of "it stays", nearly all of it from firms that lose money; ranges held 72 |
| Among the ten most valuable firms? | values take random steps | 78 of 100 of the plain share for one year, 71 for five |
| Is the chief of the firm still there? | one year: the plain share. Three years: by age | 96 of 100 of the plain share |
| Among the ten richest? | how often people at that place were still there | 86 and 74 of 100 of the plain share |

A reading model that knows the names gives its word to every yes-or-no question too (`reader` in the file). On 1,281 hidden past cases it had added nothing, so it has no weight; from the end of 2027 on we count who was nearer (question Q12).

## What it says

- **Heads of state.** Of today's 29 leaders about 24 are still there at the end of 2027, 19 at the end of 2028 and 10 or 11 at the end of 2030. In the 17 democracies 10 of 17 at the end of 2028, elsewhere 10 of 12. The rules of the office say more than anything known about the person.
- **Growth.** The law is more careful than the International Monetary Fund for those that grow fast: India 4.1 a year to 2031 (the Fund 6.8 in 2031), Indonesia 3.3 (5.2).
- **The ten largest firms.** About eight of today's ten are still among them at the end of 2031. The first five are nearly sure; the other five have between 61 and 70 chances in 100.
- **Large firms.** NVIDIA's sales: 405 billion dollars in the next four quarters, and 252 to 748 three years on. That width is what others in its place have shown, not a weakness of the count.
- **Chiefs.** Of 44 chiefs about 38 are there at the end of 2027 and 27 at the end of 2029.
- **Wars.** Two in 100 for each state in five years, about one in two that at least one of the 29 enters one, if they were independent, which they are not.
- **Where the reading model disagrees.** In 27 of 338 questions by 25 points or more. It gives the President of the United States 29 in 100 to be in office on 31 December 2028, though the term runs to 20 January 2029: there the calendar knows better. It gives Russia 43 in 100 for a new war by 2031, the law 2: there I would listen to the reader. The date will tell.

## Files

`states.json`, `firms.json`, `lists.json`: the facts of today, each read by a second reader (order [R23](../../../Docs/handoff/orders/R23-who-stands-where-today.md)); `check_*.py` test them. `fetch.py` and `quarters.py` get the tables in `data/`. `learn.py`, `accounts.py`, `heads.py` try the laws on past clocks. `today.py` works the forecasts out; `beside.py` asks the reading model. `forecasts-2026-12.json` is locked (`LOCK`, fingerprints of everything it stands on). `settle.py` counts once the day has come; the rules for odd cases stand in its head. `export.py` writes the file for the app.

    python3 Tools/laws/today/settle.py --due 2027

lists what can be looked up at the end of 2027, and where.
