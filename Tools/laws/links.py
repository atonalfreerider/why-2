"""Which law does the work in each step of the app's chain of causes (Assets/Resources/Data/causes.json: 76 turning points, 106 steps)?

    python3 Tools/laws/links.py ask second   the same for the second choices (steps whose first choice fell)
    python3 Tools/laws/links.py ask third    the same for the six laws of order R27, which were written for steps that still had none
    python3 Tools/laws/links.py ask        Jev reads every pair (and three others drawn by chance beside it), writes links.json
    python3 Tools/laws/links.py            says what stands and what fell

The laws were chosen by hand from the book. Jev is the second reader: for each pair it answers whether the law describes how the cause
led to the effect, without being told which law was chosen and which were drawn by chance. A pair stands from LEAST up. A step without a law
says so: nobody has an equation for it, or the book has none.
"""
import json
import pathlib
import random
import sys

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent))
import plan  # noqa: E402

LEAST = 0.5
OUT = HERE / "links.json"

CHOSEN = {
    "big_bang > nuclei": "helium-fraction", "big_bang > atoms": "recombination", "inflation > milky_way": "structure-growth", "nuclei > first_stars": "hydrostatic-balance",
    "atoms > first_stars": "jeans-mass", "first_stars > heavy_elements": "hoyle-state", "first_stars > milky_way": "halo-numbers", "heavy_elements > solar_system": "core-collapse",
    "milky_way > solar_system": "cloud-collapse", "solar_system > earth": "hill-radius", "earth > moon": "chaos-horizon", "earth > oceans": "warm-air-water", "moon > life": "moon-tides",
    "life > photosynthesis": "monod", "oxygen > complex_cells": "endosymbiosis-energy", "complex_cells > bodies": "division-of-labour", "snowball > animals": "oxygen-size",
    "bodies > animals": "lotka-volterra", "animals > four_legs": "square-cube", "land_plants > four_legs": "trophic-tenth", "four_legs > mammals": "molecular-clock",
    "great_dying > mammals": "abundance-size", "land_plants > flowers": "predicted-forms", "asteroid > primates": "diversity-recovery", "mammals > primates": "brain-allometry",
    "flowers > primates": "breeders-equation", "grasslands > upright": "patch-leaving", "primates > upright": "fossil-mirror", "upright > tools": "caste-pareto", "tools > fire": "brain-energy",
    "fire > sapiens": "brain-energy", "ice_ages > sapiens": "orbit-ice-ages", "sapiens > out_of_africa": "out-of-africa", "out_of_africa > farming": "people-make-ideas",
    "farming > cities": "inequality-frontier", "cities > writing": "forgetting", "cities > bronze": "gravity-trade", "writing > written_law": "punishment", "bronze > iron": "choke-point",
    "iron > coins": "money-prices", "coins > ethics": "moral-equilibrium", "writing > ethics": "people-make-ideas", "iron > rome": "lanchester", "written_law > rome": "chain-of-command",
    "ethics > church": "tribal-copying", "rome > church": "adoption-curve", "church > islam": "tribal-copying", "islam > algebra": "people-make-ideas", "mongols > plague": "epidemic",
    "paper > printing": "rebound", "plague > printing": "malthus", "mongols > americas": "comparative-advantage", "printing > reformation": "adoption-curve", "printing > science": "crowd-forecast",
    "americas > company": "food-sharing", "reformation > consent": "hawk-dove", "company > steam": "compounding-luck", "americas > steam": "task-automation", "steam > railways": "learning-curve",
    "science > electricity": "maxwell-light", "science > germs": "eye-sharpness", "electricity > mass_production": "weak-link", "republic > mass_production": "learning-curve",
    "railways > great_war": "arms-race", "great_war > communism": "war-onset", "great_war > world_war": "war-sizes", "mass_production > world_war": "lanchester", "world_war > dollar": "power-shares",
    "world_war > bomb": "arms-race", "science > bomb": "mass-from-energy", "electricity > transistor": "quantum-wave", "bomb > transistor": "learning-curve", "germs > billions": "people-by-age",
    "fertilizer > billions": "malthus", "germs > pill": "size-number", "mass_production > pill": "comparative-advantage", "communism > china_opens": "agent-owner", "dollar > china_opens": "comparative-advantage",
    "transistor > smartphone": "moore", "web > smartphone": "adoption-curve", "china_opens > smartphone": "learning-curve", "smartphone > feeds": "follower-growth", "web > feeds": "goodhart",
    "transistor > ai": "compute-growth", "web > ai": "scaling-laws", "computer > ai": "task-length", "ai > now": "price-of-thought", "feeds > now": "stars-and-luck", "china_opens > now": "power-shares",
    "billions > now": "people-by-age", "pill > now": "earnings-by-school", "bomb > now": "hawk-dove",
}

# One more try, chosen by hand after the first choice had fallen (fallen ones without a line here have no better law in the book).
SECOND = {
    "steam > railways": "adoption-curve", "cities > writing": "chain-of-command", "mongols > americas": "gravity-trade", "great_dying > mammals": "diversity-recovery", "earth > moon": "kepler-newton",
    "earth > oceans": "planet-temperature", "germs > billions": "epidemic", "fertilizer > billions": "logistic-yeast", "life > photosynthesis": "selection-step", "paper > printing": "supply-demand",
    "iron > coins": "supply-demand", "animals > four_legs": "fossil-mirror", "solar_system > earth": "disk-spin", "web > feeds": "follower-growth", "coins > ethics": "reputation",
    "smartphone > feeds": "adoption-curve", "railways > great_war": "nash", "grasslands > upright": "fossil-mirror", "farming > cities": "malthus", "transistor > ai": "moore",
    "land_plants > flowers": "reciprocity", "islam > algebra": "culture-size", "mass_production > pill": "task-automation", "mass_production > world_war": "arms-race", "company > steam": "food-sharing",
    "upright > tools": "division-of-labour", "bomb > transistor": "supply-demand", "printing > science": "people-make-ideas", "great_war > world_war": "empire-cycles", "billions > now": "human-share",
}

# The six laws of Docs/handoff/orders/R27 were looked for because long arcs had none. One or two of them for a step; the likelier one stands, from LEAST up.
THIRD = {
    "oxygen > land_plants": ["light-through"], "photosynthesis > oxygen": ["stock-and-flow"], "farming > cities": ["stock-and-flow"], "writing > written_law": ["what-is-copied"],
    "written_law > rome": ["one-for-all"], "algebra > science": ["every-knob", "one-for-all"], "printing > science": ["what-is-copied", "watch-enough"], "science > germs": ["watch-enough"],
    "coins > ethics": ["one-for-all", "reciprocity"], "writing > ethics": ["what-is-copied"],          # 28 December: moral codes had no law of their own
}


def laws():
    out = {}
    for era, *_ in plan.ERAS:
        if era not in plan.WAITING:
            for x in json.loads((HERE / "eras" / f"{era}.json").read_text(encoding="utf-8"))["laws"]:
                out[x["id"]] = dict(x, era=era)
    return out


def steps():
    d = json.loads((ROOT / "Assets/Resources/Data/causes.json").read_text(encoding="utf-8"))
    name = {n["id"]: n["name"] for n in d["nodes"]}
    return [dict(key=f"{x['from']} > {x['to']}", cause=name[x["from"]], effect=name[x["to"]], how=x["how"]) for x in d["links"]]


def ask(second=False, third=False):
    from jev import ask_whole, available, call_jev, written
    if not available():
        sys.exit("No credential for Jev on this machine.")
    L, S = laws(), steps()
    tier = {e[0]: e[2] for e in plan.ERAS}
    rng = random.Random(2714 if third else 2713 if second else 2712)
    choice = {k: v[0] for k, v in THIRD.items()} if third else SECOND if second else CHOSEN
    if second:
        fell = {x["step"] for x in json.loads(OUT.read_text(encoding="utf-8"))["steps"] if x["law"] and x["part"] < LEAST}
        S = [s for s in S if s["key"] in fell and s["key"] in SECOND]
    if third:
        asked = {x["step"] for x in json.loads(OUT.read_text(encoding="utf-8"))["steps"] if x.get("third")}
        S = [s for s in S if s["key"] in THIRD and s["key"] not in standing(rounds=("second",)) and s["key"] not in asked]

    def request(job):
        s, ids = job
        q = {}
        for i in ids:
            law = f"The law: \"{L[i]['name']}\". {L[i]['says']} It foretells: {L[i]['foretells']}"
            q["whole|" + i] = {"type": "noul", "instructions": f"Does this law describe the way in which `cause` led to `effect`? {law}",
                               "criteria": {"true": "The step from cause to effect works in the way the law says.", "false": "The law speaks of something else than what happened in this step."}}
            q["part|" + i] = {"type": "noul", "instructions": f"Was what this law describes at work when `cause` led to `effect`? {law}",
                              "criteria": {"true": "What the law describes was one of the things going on in this step.", "false": "The law is about something that played no part in this step."}}
        return {"cause": s["cause"], "effect": s["effect"], "how it happened": s["how"]}, q

    def one(job):
        s, ids = job
        a = call_jev(*request(job))
        return s["key"], {i: [round(float(a[k + i]["noul"]), 3) for k in ("whole|", "part|")] for i in ids}

    jobs = []
    for s in S:
        c = choice.get(s["key"])
        t = tier[L[c]["era"]] if c else None
        mine = THIRD[s["key"]] if third else [c] if c else []
        pool = sorted(i for i in L if i not in mine and (t is None or tier[L[i]["era"]] == t) and L[i]["grade"] != "fell")
        ids = rng.sample(pool, 3) + mine
        rng.shuffle(ids)
        jobs.append((s, ids))
    # one request that fails costs only itself: the other answers wait for the next run (jev.ask_whole)
    got = dict(ask_whole(one, jobs, 8, lambda job: job[0]["key"], request, str(OUT)))
    if second or third:
        d = json.loads(OUT.read_text(encoding="utf-8"))
        for x in d["steps"]:
            if x["step"] in got and third:
                mine = THIRD[x["step"]]
                c = max(mine, key=lambda i: got[x["step"]][i][1])
                x["third"] = dict(law=c, whole=got[x["step"]][c][0], part=got[x["step"]][c][1], beside={i: got[x["step"]][i] for i in mine if i != c},
                                  others={i: p for i, p in got[x["step"]].items() if i not in mine})
            elif x["step"] in got:
                c = SECOND[x["step"]]
                x["second"] = dict(law=c, whole=got[x["step"]][c][0], part=got[x["step"]][c][1], others={i: p for i, p in got[x["step"]].items() if i != c})
        OUT.write_text(json.dumps(d, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        written(str(OUT))
        return
    out = [dict(step=s["key"], law=CHOSEN.get(s["key"]), whole=got[s["key"]].get(CHOSEN.get(s["key"]), [None] * 2)[0], part=got[s["key"]].get(CHOSEN.get(s["key"]), [None] * 2)[1], others={i: p for i, p in got[s["key"]].items() if i != CHOSEN.get(s["key"])}) for s in S]
    OUT.write_text(json.dumps(dict(note="law: chosen by hand; whole: Jev's probability that the law describes how the cause led to the effect; part: that what it describes was at work in the step (27 December 2026); others: the same two for three laws drawn by chance, asked in the same breath", least=LEAST, steps=out),
                              ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    written(str(OUT))


# Steps whose law speaks of the cause itself and not of what came of it (how a star's heart falls in, not how the Sun formed): in the app such a formula hangs at the cause.
OF_THE_CAUSE = {"heavy_elements > solar_system", "moon > life", "ice_ages > sapiens", "plague > printing"}


def standing(rounds=("second", "third")):
    """step -> law, for the steps whose law stands (first choice, else second, else third)."""
    out = {}
    for x in json.loads(OUT.read_text(encoding="utf-8"))["steps"]:
        for y in (x, *(x.get(k) for k in rounds)):
            if y and y["law"] and y["part"] >= LEAST:
                out[x["step"]] = y["law"]
                break
    return out


if __name__ == "__main__":
    unknown = [i for i in [*CHOSEN.values(), *SECOND.values(), *sum(THIRD.values(), [])] if i not in laws()] + [k for k in [*CHOSEN, *SECOND, *THIRD] if k not in {s["key"] for s in steps()}]
    if unknown:
        sys.exit(f"unknown: {unknown}")
    if sys.argv[1:2] == ["ask"]:
        ask(second=sys.argv[2:3] == ["second"], third=sys.argv[2:3] == ["third"])
    d = json.loads(OUT.read_text(encoding="utf-8"))["steps"]
    have = [x for x in d if x["law"]]
    print(f"{len(d)} steps, {len(have)} with a law chosen, {len(d) - len(have)} without")
    for n, k in enumerate(("whole", "part")):
        chance = [p[n] for x in d for p in x["others"].values()]
        print(f"  {k:5}: {sum(x[k] >= LEAST for x in have)} of {len(have)} stand; of the laws drawn by chance {sum(p >= LEAST for p in chance)} of {len(chance)}")
    for x in sorted(have, key=lambda x: x["part"]):
        print(f"  {x['part']:.2f} {x['whole']:.2f}  {x['step']:32} {x['law']}")
    for turn in ("second", "third"):
        again = [x for x in d if x.get(turn)]
        print(f"  {turn} choices: {sum(x[turn]['part'] >= LEAST for x in again)} of {len(again)} stand; of the laws drawn by chance beside them "
              f"{sum(p[1] >= LEAST for x in again for p in x[turn]['others'].values())} of {sum(len(x[turn]['others']) for x in again)}")
        for x in again:
            print(f"  {x[turn]['part']:.2f} {x[turn]['whole']:.2f}  {x['step']:32} {x[turn]['law']}")
    print(f"in the app: {len(standing())} of {len(d)} steps carry a law")
