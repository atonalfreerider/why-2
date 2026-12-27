"""Those who govern: which share of the votes will the governing parties get next time? Recipes in plan.py ("elections"). Data: cases/fetch/elections.py.

An item is one election to a national parliament since 1950. The governing parties are those of the last cabinet begun before it that was no caretaker.
The mean of all governing parties is over the elections held before it, of all countries in the table.
"""
import json
import pathlib

from clock import law

EXTRACT = pathlib.Path.home() / ".cache/why2-laws/raw/elections/extract.json"

SOURCES = [dict(what="elections, votes by party, cabinets", source="ParlGov (Doring, Huber and Manow), tables as served", url="https://parlgov.fly.dev/data/",
                licence="none stated: the extract stays in the cache", read="2026-12-27")]
CHANGES = [
    dict(what="National parliaments only; caretaker cabinets are passed over; a member without a party is left out.",
         why="The plan does not say; a caretaker government is not one of parties.", seen_score=False),
    dict(what="An election counts only if every governing party has a share of its own, under the same number, this time and last.",
         why="Alliances, mergers and new names leave the share unknown.", seen_score=False),
    dict(what="The share of a joint list that has no number of its own (CDU+CSU) is the sum of its members. Mended after a first run.",
         why="A fault of reading the table: the list's share stands in the rows of its members.", seen_score=True),
    dict(what="The mean of all governing parties is taken over earlier elections only.", why="No looking ahead.", seen_score=False),
]
NOTE = ("The 2.25 points were measured on 282 elections from 1948 to 1997 in 19 old democracies: for the older items they come from the same elections, "
        "not from earlier ones. On the 198 elections since 1998 the ratio is 0.90, so the number holds there too. 110 elections since 1950 are left out "
        "because a governing party has no share under the same number both times (19 of Israel, 9 of Italy, 9 of France), so countries with stable parties "
        "weigh most. In 25 a governing party stood in another joint list than last time, or in none (Cyprus 1981); without them the ratio is 0.92.")


def data():
    if not EXTRACT.exists():
        raise SystemExit("elections: run cases/fetch/elections.py (no licence stated: the extract is not in the repository)")
    return {"items": json.loads(EXTRACT.read_text())}


@law("cost-of-ruling")
def cost_of_ruling(item):
    return item["last"] - 2.25                                               # Nannestad and Paldam 2002, from earlier elections


@law("stays")
def stays(item):
    return item["last"]


@law("usual")
def usual(item):
    return item["usual"]
