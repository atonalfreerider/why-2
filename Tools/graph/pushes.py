"""What pushes what: the signed links between the things that can get better or worse for a person, an organisation, a swarm and a
state (players.OUTCOMES), and the spread of a push through them.

"Stands on" (laws.py) says what a thing cannot do without. "Pushes" says what moves when something moves: +0.5 means that a push
of 1 on the first gives a push of 0.5 on the second, in the same direction; a minus turns it round. The sizes are judged (≈), in
steps of a tenth; the signs rest on the causes gathered for the graph (Tools/graph/causes.py) and on the reasons written here.

Written on 30 December 2026, before anybody looked at what came of the past shocks this is tested on (Tools/graph/test/PLAN.md).
"""
import numpy as np

import players

SELF = [
    # a person
    ("person:=money", "person:=freedom", 0.5, "Savings let one say no."),
    ("person:=money", "person:=health", 0.4, "Money buys food, warmth and doctors."),
    ("person:=money", "person:=standing", 0.3, "Money is seen."),
    ("person:=skill", "person:=money", 0.6, "Skill is paid."),
    ("person:=skill", "person:=standing", 0.3, "Skill is respected."),
    ("person:=company", "person:=health", 0.4, "Ties lengthen life."),
    ("person:=company", "person:=children", 0.3, "Partners are met through others."),
    ("person:=health", "person:=money", 0.4, "The sick earn less."),
    ("person:=safety", "person:=health", 0.5, "Violence wounds and wears down."),
    ("person:=standing", "person:=company", 0.3, "The respected are sought."),
    ("person:=standing", "person:=money", 0.2, "Rank is paid."),
    ("person:=freedom", "person:=health", 0.2, "Who rules the day sleeps better."),
    ("person:=children", "person:=money", -0.3, "Children cost money and working time."),
    ("person:=children", "person:=freedom", -0.3, "Children need the day."),
    # an organisation
    ("firm:=cash", "firm:=lasting", 0.6, "Money outlives a bad year."),
    ("firm:=cash", "firm:=size", 0.4, "Growth is paid out of profit."),
    ("firm:=cash", "firm:=offspring", 0.3, "So are new things."),
    ("firm:=cash", "firm:=control", 0.3, "Who needs no lender decides alone."),
    ("firm:=cash", "firm:=people", 0.3, "Good pay keeps people."),
    ("firm:=people", "firm:=offspring", 0.4, "New things come from those who stay."),
    ("firm:=people", "firm:=cash", 0.3, "Losing staff costs money."),
    ("firm:=moat", "firm:=cash", 0.6, "Few rivals, better prices."),
    ("firm:=size", "firm:=lasting", 0.4, "Large firms die less often."),
    ("firm:=size", "firm:=cash", 0.2, "Large runs cost less apiece."),
    ("firm:=name", "firm:=cash", 0.3, "Trust sells."),
    ("firm:=name", "firm:=people", 0.2, "People like to work where the name is good."),
    ("firm:=offspring", "firm:=size", 0.4, "New things bring new buyers."),
    ("firm:=offspring", "firm:=moat", 0.3, "Others must follow."),
    ("firm:=offspring", "firm:=lasting", 0.3, "Something is left when the old one ends."),
    # a swarm
    ("swarm:=budget", "swarm:=speed", 0.5, "More money, more agents at once."),
    ("swarm:=budget", "swarm:=done", 0.4, "The run is not cut off."),
    ("swarm:=access", "swarm:=done", 0.5, "It gets through the door."),
    ("swarm:=mandate", "swarm:=done", 0.4, "It need not stop and ask."),
    ("swarm:=truth", "swarm:=done", 0.6, "No false step to build on."),
    ("swarm:=truth", "swarm:=name", 0.5, "Being right is remembered."),
    ("swarm:=done", "swarm:=reuse", 0.6, "What worked is run again."),
    ("swarm:=done", "swarm:=budget", 0.3, "Finished work is paid."),
    ("swarm:=reuse", "swarm:=budget", 0.4, "More calls, more money."),
    ("swarm:=name", "swarm:=access", 0.4, "A known name is let in."),
    # a state
    ("state:=wealth", "state:=weight", 0.5, "Weight is paid out of output."),
    ("state:=wealth", "state:=people", 0.4, "Riches build clinics and schools."),
    ("state:=wealth", "state:=order", 0.4, "Growth keeps rulers in office."),
    ("state:=wealth", "state:=knowledge", 0.3, "Riches pay for learning."),
    ("state:=knowledge", "state:=wealth", 0.5, "Better methods, more output."),
    ("state:=people", "state:=wealth", 0.3, "More and healthier hands."),
    ("state:=people", "state:=weight", 0.4, "Numbers count."),
    ("state:=order", "state:=lasting", 0.6, "What is obeyed stands."),
    ("state:=order", "state:=wealth", 0.4, "Nobody builds in a riot."),
    ("state:=unity", "state:=order", 0.5, "Camps at home end in the street."),
    ("state:=unity", "state:=weight", 0.2, "One voice is heard."),
    ("state:=borders", "state:=people", 0.4, "War kills."),
    ("state:=borders", "state:=wealth", 0.4, "War at home burns output."),
    ("state:=borders", "state:=lasting", 0.4, "Lost wars end regimes."),
    ("state:=borders", "state:=unity", -0.2, "A threat from outside closes the ranks for a while."),
    ("state:=weight", "state:=borders", 0.3, "The strong are left alone."),
]

ACROSS = [
    ("state:=wealth", "person:=money", 0.6, "Growth lifts pay."),
    ("state:=people", "person:=health", 0.6, "Clean water and vaccines reach everybody."),
    ("state:=knowledge", "person:=skill", 0.5, "Schools teach."),
    ("state:=order", "person:=safety", 0.6, "Where law holds, fewer are killed."),
    ("state:=borders", "person:=safety", 0.6, "War is the worst of violence."),
    ("state:=borders", "person:=money", 0.2, "War takes homes and pay."),
    ("state:=wealth", "firm:=cash", 0.5, "Buyers have money."),
    ("state:=wealth", "firm:=size", 0.4, "Markets grow."),
    ("state:=order", "firm:=lasting", 0.4, "Contracts are kept."),
    ("state:=knowledge", "firm:=offspring", 0.4, "New things grow out of public science."),
    ("state:=borders", "firm:=cash", 0.3, "Trade routes stay open."),
    ("firm:=cash", "person:=money", 0.4, "Firms that do well hire and pay more."),
    ("firm:=size", "person:=money", 0.4, "Growing firms hire."),
    ("firm:=lasting", "person:=money", 0.3, "A dead firm pays nobody."),
    ("firm:=moat", "person:=money", -0.2, "Buyers pay the higher price."),
    ("firm:=offspring", "person:=health", 0.1, "Medicines and safer machines."),
    ("firm:=cash", "state:=wealth", 0.5, "Taxes, pay and investment."),
    ("firm:=size", "state:=wealth", 0.3, "Output is what firms make."),
    ("firm:=offspring", "state:=wealth", 0.4, "New things raise output."),
    ("firm:=offspring", "state:=knowledge", 0.5, "Most new techniques come out of firms."),
    ("person:=money", "firm:=cash", 0.5, "Customers buy."),
    ("person:=money", "state:=order", 0.4, "The hungry rise."),
    ("person:=money", "state:=wealth", 0.3, "Spending is somebody's income."),
    ("person:=skill", "firm:=offspring", 0.4, "Skilled heads find new things."),
    ("person:=skill", "state:=knowledge", 0.6, "A state knows what its people know."),
    ("person:=health", "firm:=people", 0.2, "The sick stay away."),
    ("person:=health", "state:=people", 0.6, "A people is as healthy as its members."),
    ("person:=children", "state:=people", 0.6, "Children are the next people."),
    ("person:=company", "state:=unity", 0.4, "Trust between neighbours adds up."),
    ("person:=safety", "state:=order", 0.5, "Fear in the street unseats rulers."),
    ("swarm:=done", "firm:=cash", 0.4, "Work done cheaply."),
    ("swarm:=done", "firm:=offspring", 0.4, "More tries for the same money."),
    ("swarm:=done", "person:=skill", 0.1, "Help on call; practice lost. The studies disagree."),
    ("swarm:=done", "person:=money", -0.1, "Some first jobs go. The studies disagree."),
    ("firm:=cash", "swarm:=budget", 0.5, "Its owner pays the bill."),
    ("firm:=moat", "swarm:=access", -0.3, "Firms guard their walls."),
    ("person:=skill", "swarm:=truth", 0.2, "Experts catch its errors."),
]

LINKS = SELF + ACROSS
DAMP = 0.55         # how much of a push is handed on at each step
STEPS = 6


def names():
    return [f"{level}:={o[0]}" for level in ("person", "firm", "swarm", "state") for o in players.OUTCOMES[level]]


def matrix(links=LINKS):
    ix = {n: i for i, n in enumerate(names())}
    M = np.zeros((len(ix), len(ix)))
    for a, b, w, why in links:
        M[ix[b], ix[a]] += w
    return M, ix


def spread(first, links=LINKS, damp=DAMP, steps=STEPS):
    """first: {outcome: push} -> {outcome: push} after it has travelled; the first pushes stay in it."""
    M, ix = matrix(links)
    x = np.zeros(len(ix))
    for k, v in first.items():
        x[ix[k]] += v
    whole, wave = x.copy(), x
    for _ in range(steps):
        wave = damp * (M @ wave)
        whole = whole + wave
    return dict(zip(ix, whole))


def leaning(push):
    """{outcome: push} -> {level: (lift of the wants, weight of the fears)}: how far each kind of player is moved toward want or fear"""
    out = {}
    for level in players.PLAYERS:
        weight = {d[0]: d[3] for d in players.drives(level)}
        want = fear = 0.0
        for o in players.OUTCOMES[level]:
            p = push[f"{level}:={o[0]}"]
            want += p * sum(weight[d] * s for d, s in o[3].items())
            fear -= p * sum(weight[d] * s for d, s in o[4].items())
        out[level] = (want, fear)
    return out


if __name__ == "__main__":
    known = set(names())
    print("unknown:", [x for x in LINKS if x[0] not in known or x[1] not in known], "twice:", len(LINKS) - len({x[:2] for x in LINKS}))
    M, ix = matrix()
    print(f"{len(LINKS)} pushes; largest of the matrix's own numbers {abs(np.linalg.eigvals(DAMP * M)).max():.2f} (below 1: a push dies out)")
    for first in ({"state:=borders": -1}, {"state:=wealth": -1}, {"firm:=offspring": 1}, {"swarm:=truth": -1}):
        p = spread(first)
        print(first, " ".join(f"{k}{v:+.2f}" for k, v in sorted(p.items(), key=lambda t: -abs(t[1]))[:14]))
        print("   ", {k: f"{a:+.2f}/{b:+.2f}" for k, (a, b) in leaning(p).items()})
