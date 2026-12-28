#!/usr/bin/env python3
"""Who is hard to push out, and by what. Jev reads the evidence gathered for a firm, a trade or a kind of work (research/moat/) and answers one plain
question at a time. For how deep the moat is it never sees the gatherer's own verdict (kinds, years, "says"), so the two can be set against each other.
For what keeps others out it reads the gatherer's one sentence too ("says") and sorts it into kinds. What is called a deep or a shallow moat is decided
in code (build_moats.py).

  python3 Tools/frontier/judge_moats.py [--dry]     judges what is not judged yet, writes Tools/frontier/moats-judged.json
"""
import glob, hashlib, json, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [HERE, os.path.join(ROOT, "Tools")]
OUT = os.path.join(HERE, "moats-judged.json"); RESEARCH = os.path.join(HERE, "research", "moat")

# One yes or no for each thing that can keep others out. Several can hold at once, so each is asked by itself.
KINDS = {
    "know-how": ("Would a rich newcomer fail at what `thing` does because it does not know how?",
                 "Rich rivals have tried and could not make it as well", "How to do it is widely known, or can be bought"),
    "scale": ("Can `thing` offer its goods more cheaply than smaller rivals because it is so big?",
              "It spreads its costs over far more goods than any small rival", "Small rivals offer the same for about the same price"),
    "crowd": ("Do people choose `thing` because so many other people are already there?",
              "Its use lies in the other people who use it, as with a chat app, a market place or a card", "It would serve one single customer just as well"),
    "leaving": ("Would those who use `thing` lose much money, time or work if they changed to another?",
                "Changing means rebuilding, retraining or a long wait", "They can change from one day to the next"),
    "place": ("Does `thing` earn its money from a piece of ground, an ore body, a route or a site that a newcomer cannot get?",
              "What it sells comes out of, or passes through, a place that is already taken", "It could do the same work almost anywhere"),
    "licence": ("Does a law, a patent, a licence or a state keep others from doing what `thing` does?",
                "Whoever does it without permission is stopped", "Anyone may do it"),
    "name": ("Do people choose or pay more for `thing` because they know and trust its name?",
             "Buyers ask for it by name and would pay more for it", "Buyers do not care who made it"),
    "learning": ("Does `thing` get better from the use that people make of it, faster than a newcomer can?",
                 "Every day of use teaches it something that a newcomer lacks", "Use teaches it nothing that others do not learn as well"),
    "money": ("Would a rival have to spend more money than almost anyone on earth can raise?",
              "Only a handful of the richest firms or states could pay for it", "A bank loan or a few investors would be enough"),
}
DEPTH = {"type": "score", "instructions": "If a newcomer with plenty of money set out today to take a large part of what `thing` earns, what would happen?",
         "criteria": ["It would succeed within months: many already sell the same, and buyers do not mind from whom",
                      "It would succeed in a year or two: rivals can match it, and buyers would move",
                      "It would win a part after about five years of work and losses",
                      "After ten years and great sums it would still hold only a small part",
                      "It would fail: nobody could take this place within twenty years, whatever they spend"]}
# A whole trade cannot be pushed out by one of its own kind. What counts there is how hard it is to step in.
ENTER = {"type": "score", "instructions": "How hard is it for somebody with plenty of money to open a new business in the trade `thing` belongs to, and to win buyers?",
         "criteria": ["Anyone can start within weeks, and many do", "It takes a year or two, and buyers come if the price is right",
                      "It takes about five years of building, permits and losses", "It takes ten years and great sums to win a small part",
                      "It is closed: for twenty years or more hardly anyone has managed to come in"]}
# What a moat is worth shows when the price goes up.
PRICE = {"type": "score", "instructions": "If `thing` alone raised its prices by a tenth and all others kept theirs, what would its buyers do?",
         "criteria": ["They would buy from another the same day, and lose nothing by it", "Many would leave within months",
                      "Most would grumble and stay, because changing is a nuisance or the others are worse",
                      "Nearly all would pay, because there is hardly another to go to"]}
WEAR = {"type": "score", "instructions": "What is happening now to what keeps others away from `thing`?",
        "criteria": ["It grows stronger every year", "It holds about as well as before", "It is getting weaker year by year", "It is breaking down: rivals take its buyers at great speed"]}
BY = {"type": "choice", "instructions": "Where does the force described in `wearing_it_down` come from?",
      "criteria": {"technology": "A new machine, program or way of making things does the work better or cheaper",
                   "environment": "Weather, soil, disease, war, a blocked route, or ore that runs out or is found",
                   "rules": "A state, a court or a law: tariffs, bans, price limits, support for others",
                   "rivals": "Other firms that sell the same, or large buyers who begin to make it themselves"}}


def noul(a):
    for k in ("noul", "probability", "value", "score"):
        if isinstance(a.get(k), (int, float)): return float(a[k])
    raise KeyError(str(a)[:200])


def evidence(r, name, does, kind):
    """What a person would look at: who it is, who else does it, who tried, whether it earned well, what wears it down. Not the gatherer's verdict."""
    e = {"name": name, "does": does, "is_a": kind} if kind in ("company", "place") else \
        {"name": "one of the many firms in the trade: " + name, "the_trade_does": does, "is_a": "firm like the others in its trade"}
    v = r.get("rivals") or {}
    ev = {}
    if v.get("who"): ev["rivals"] = v["who"]
    if v.get("share") is not None and v.get("shareOf"): ev["its_own_share"] = f"{round(100 * v['share'])} of 100 {v['shareOf']}"
    if r.get("tried"): ev["who_tried"] = r["tried"]
    if r.get("margin"): ev["kept_of_each_100_dollars_of_sales"] = {str(y): round(100 * m) for y, m in r["margin"]}
    more = " ".join(t for t in re.split(r"(?<=[.!?])\s+", r.get("note") or "") if "moat" not in t.lower())
    if more: ev["also"] = more
    s = {"thing": e, "evidence": ev}
    w = (r.get("wears") or {}).get("what")
    if w: s["wearing_it_down"] = w
    return s


def reasons(state, says):
    """The same, with the gatherer's sentence on why others stay out, or why they do not. The kinds are read from this one."""
    return {"thing": state["thing"], "evidence": {**state["evidence"], "why_others_stay_out_or_do_not": says}}


SORT = {k: {"type": "noul", "instructions": t, "criteria": {"true": yes, "false": no}} for k, (t, yes, no) in KINDS.items()}


def questions(state):
    q = {"depth": DEPTH if state["thing"]["is_a"] in ("company", "place") else ENTER, "price": PRICE, "wear": WEAR}
    if "wearing_it_down" in state: q["by"] = BY
    return q


# A person at work is pushed out by the next one who can do the same.
ASKS = {"type": "score", "instructions": "If `person` alone asked for a tenth more than all others who do the same, what would those who pay do?",
        "criteria": ["They would take another the same day, and lose nothing by it", "Many would find another within months",
                     "Most would grumble and pay, because changing is a nuisance or the others are worse",
                     "Nearly all would pay, because there is hardly another to go to"]}


def names():
    """What each thing is called and does: the chain's own words, then the map's companies."""
    data = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier"); n = {}
    for c in json.load(open(os.path.join(data, "companies.json"), encoding="utf-8"))["companies"]: n[c["id"]] = (c["name"], c["sells"], "company")
    for c in json.load(open(os.path.join(data, "chain.json"), encoding="utf-8"))["nodes"]:
        n[c["id"]] = (c["name"], c["does"], {"industry": "trade", "good": "trade", "place": "place"}.get(c["kind"], "company"))
    return n


def rows():
    """(key, state) for everything with a moat."""
    n = names()
    for f in sorted(glob.glob(os.path.join(RESEARCH, "moats-*.json"))):
        for r in json.load(open(f, encoding="utf-8"))["rows"]:
            if r["id"] not in n: print("no name for", r["id"], "in", os.path.basename(f)); continue
            s = evidence(r, *n[r["id"]])
            yield r["id"], [(s, questions(s)), (reasons(s, r["says"]), SORT)]
    yield from people()


def people():
    """The kinds of work of research/chain/person.json: who it is, what runs through their hands, how many do the same, what it takes."""
    data = json.load(open(os.path.join(ROOT, "Assets", "Resources", "Data", "frontier", "web.json"), encoding="utf-8"))["work"]
    for w in data:
        e = {"who": w["who"], "what_runs_through_their_hands": w["flowIs"], "what_it_takes": w["gate"]}
        if w.get("people"): e["how_many_do_the_same"] = f"{round(w['people']):,}"
        yield "work/" + w["id"], [({"person": e}, {"price": ASKS})]


def main():
    done = json.load(open(OUT, encoding="utf-8")) if os.path.exists(OUT) else {}
    only = next((a[7:].split(",") for a in sys.argv if a.startswith("--only=")), None); todo = []; seen = set()
    for k, asks in rows():
        seen.add(k)
        if only and k not in only: continue
        h = hashlib.sha256(json.dumps(asks, sort_keys=True).encode()).hexdigest()[:16]
        if done.get(k, {}).get("asked") != h: todo.append((k, asks, h))
    print(len(seen), "things,", len(todo), "to ask")
    if "--dry" in sys.argv:
        for k, asks, _ in todo[:3]: print(json.dumps([s for s, _ in asks], indent=1, ensure_ascii=False))
        return
    if todo:
        import jev
        if not jev.available(): sys.exit("no Jev credential: live judgments are not available")

        def one(t):
            k, asks, h = t; a = {}; v = {"asked": h}
            for s, q in asks: a.update(jev.call(s, q)["answers"])
            if any(i in a for i in KINDS): v["kinds"] = {i: round(noul(a[i]), 3) for i in KINDS}
            for i in ("depth", "price", "wear"):
                if i in a: v[i] = round(float(a[i]["score"]), 3)
            if "by" in a: v["by"] = a["by"].get("choice") or a["by"].get("answer")
            return k, v
        failed = []
        def save(): jev.save(OUT, {k: done[k] for k in sorted(done) if k in seen}, indent=0, ensure_ascii=False)
        for k, v in jev.ask_each(one, todo, 8, lambda t: t[0], failed): done[k] = v; save()
        save()
        jev.stop_if_failed(failed, len(todo), OUT)
    print(len(done), "judged in all")


if __name__ == "__main__": main()
