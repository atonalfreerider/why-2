"""Which law is at work where the clock tells its story: at each stop of the guided tour, at each of the first moments, over the ages of people?

    python3 Tools/laws/along.py ask           Jev reads every pair (and three others drawn by chance beside it), writes along.json
    python3 Tools/laws/along.py ask second    the same for the second choices, where the first fell
    python3 Tools/laws/along.py ask third     the same for the laws that took the place of one that had passed and yet did not fit
    python3 Tools/laws/along.py               says what stands and what fell

The owner, 27 December 2026: "So at all points along the timeline, all of these equations should be well understood and defined and introduced
into the causal representation." The laws were chosen by hand from the book; Jev is the second reader, as in links.py: for each pair it answers
whether what the law describes is at work in what is told, without being told which law was chosen. A pair stands from LEAST up; one that falls
is not shown. The stops that only explain how the drawing is read have no law, and say so by having none.
"""
import json
import pathlib
import random
import sys

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
DATA = ROOT / "Assets/Resources/Data"
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent))
import plan  # noqa: E402
from links import LEAST, laws  # noqa: E402

OUT = HERE / "along.json"

# The guided tour (Walkthrough/tour.json): one law for each stop that tells of something that happened.
TOUR = {
    "big_bang": "inflation", "one_in_a_billion": "nuclear-binding", "first_light": "recombination", "first_stars": "jeans-mass", "galaxies_split": "friedmann",
    "milky_way": "structure-growth", "solar_nebula": "cloud-collapse", "sun_planets": "fusion-energy", "earth_forms": "planet-temperature", "moon": "moon-tides",
    "origin_of_life": "cell-doubling", "tree_of_life": "molecular-clock", "photosynthesis": "monod", "great_oxidation": "stock-and-flow", "eukaryotes": "endosymbiosis-energy",
    "multicellular": "shared-walls", "cambrian": "lotka-volterra", "vertebrates": "short-wires", "land_plants": "rock-thermostat", "tetrapods": "predicted-forms",
    "amniotes": "size-number", "great_dying": "greenhouse", "dinosaurs": "kleiber", "chicxulub": "impact-rate", "mammals_radiate": "diversity-recovery",
    "calorie_flow": "trophic-tenth", "primates": "hamilton", "hominins": "selection-step", "tools_fire": "brain-energy", "homo_sapiens": "culture-size",
    "out_of_africa": "out-of-africa", "agriculture": "farming-wave", "farm_rises": "human-share", "matter_rises": "rebound", "civ_streams": "chain-of-command",
    "population_curve": "sex-ratio", "lifespans_gender": "gompertz-ageing", "bronze_age": "lanchester", "axial_age": "moral-equilibrium", "alexander": "empire-lifetime",
    "rome": "one-for-all", "faiths": "what-is-copied", "fall_of_rome": "empire-cycles", "mongols": "epidemic", "printing": "adoption-curve", "revolutions": "production-growth",
    "longer_lives": "people-make-ideas", "world_wars": "war-sizes", "new_balance": "growth-fade", "explosion": "malthus", "people_threads": "success-by-luck",
    "smv_intro": "people-by-age", "smv_lifelines": "value-by-age", "smv_scale": "watch-enough", "baby_boom": "people-by-age", "divorce": "matching-market",
    "branch_tip": "chaos-horizon", "convergence": "hoyle-state", "step_back": "entropy",
}

# The moments of matter that stand on our own line and are no turning points of the chain (matter.json, "epochs"): the first minutes above all.
FIRST = {
    "inflation": "inflation", "quark_epoch": "confinement", "hadron_epoch": "strong-coupling", "bbn": "nuclear-binding", "matter_radiation_equality": "matter-radiation",
    "recombination": "recombination", "dark_ages": "structure-growth", "first_stars": "jeans-mass", "cosmic_noon": "cosmic-star-history", "dark_energy": "acceleration",
    "solar_nebula_collapse": "cloud-collapse", "solar_system_forms": "fusion-energy", "moon_impact": "moon-tides",
}

# Over the ages of people: for each view the turning points of the chain (causes.json) over which a law stands in the picture, the most telling first.
OVER = {
    "civilizations": {"written_law": "moral-equilibrium", "coins": "supply-demand", "plague": "malthus", "science": "people-make-ideas", "rome": "one-for-all"},
    "modern": {"mass_production": "learning-curve", "germs": "epidemic", "billions": "people-make-ideas", "transistor": "moore"},
    "present": {"web": "adoption-curve", "ai": "scaling-laws", "china_opens": "comparative-advantage"},
    "permian_triassic": {"great_dying": "greenhouse"},
}

# One more try, chosen by hand after the first choice had fallen.
SECOND = {
    "over civilizations science": "kepler-newton", "over civilizations written_law": "punishment", "over civilizations coins": "one-for-all",
    "over present ai": "compute-growth", "over present web": "follower-growth",
    "tour axial_age": "what-is-copied", "tour branch_tip": "people-by-age", "tour people_threads": "culture-size", "tour smv_scale": "matching-market", "tour amniotes": "surface-volume",
    "tour civ_streams": "power-shares", "tour bronze_age": "moral-equilibrium", "tour fall_of_rome": "empire-lifetime", "tour longer_lives": "epidemic", "tour primates": "life-history-pace",
    "tour dinosaurs": "competitive-exclusion", "tour photosynthesis": "selection-step", "tour hominins": "fossil-mirror", "tour alexander": "leader-survival",
    "tour population_curve": "value-by-age", "tour explosion": "people-make-ideas", "tour step_back": "chaos-horizon", "tour tetrapods": "fossil-mirror",
}

# Looked over by a second reader (28 December 2026): pairs that had passed and yet did not fit by the law's own words. The law that takes the place is asked in the same way,
# and only it counts there.
THIRD = {
    "tour one_in_a_billion": "helium-fraction", "tour milky_way": "mass-luminosity", "tour great_oxidation": "light-through", "tour new_balance": "power-shares",
    "first quark_epoch": "strong-coupling", "first hadron_epoch": "confinement", "first bbn": "helium-fraction", "first solar_system_forms": "disk-spin",
}

# Places that have none after all: four stops only say how the drawing is read, six tell of something else than the law that had passed.
NONE = {
    "tour tree_of_life", "tour civ_streams", "tour population_curve", "tour smv_scale",
    "tour photosynthesis", "tour lifespans_gender", "tour alexander", "tour mongols", "tour baby_boom", "tour divorce",
}

# Against Jev, by hand: the one sentence told there does not say how machines came to answer in plain language; the law does.
BY_HAND = {"over present ai": "scaling-laws"}


def places():
    """key -> (what it is called, what is told there, the law chosen by hand)"""
    read = lambda name: json.loads((DATA / name).read_text(encoding="utf-8"))
    out = {}
    for s in read("Walkthrough/tour.json")["steps"]:
        if s["id"] in TOUR:
            out["tour " + s["id"]] = (s["title"], s["text"], TOUR[s["id"]])
    for e in read("matter.json")["epochs"]:
        if e["id"] in FIRST:
            out["first " + e["id"]] = (e["name"], e["blurb"], FIRST[e["id"]])
    nodes = {n["id"]: n for n in read("causes.json")["nodes"]}
    for view, over in OVER.items():
        for n, law in over.items():
            out[f"over {view} {n}"] = (nodes[n]["name"], nodes[n]["blurb"], law)
    missing = [k for k in [*("tour " + i for i in TOUR), *("first " + i for i in FIRST)] if k not in out]
    if missing:
        sys.exit(f"along.py: there is no place {missing}")
    return out


def ask(which):
    second = which in ("second", "third")
    from jev import ask_whole, available, call_jev, written
    if not available():
        sys.exit("No credential for Jev on this machine.")
    L, P = laws(), places()
    tier = {e[0]: e[2] for e in plan.ERAS}
    rng = random.Random({"first": 2812, "second": 2813, "third": 2814}[which])
    old = {x["at"]: x for x in json.loads(OUT.read_text(encoding="utf-8"))["places"]} if second else {}

    def request(job):
        k, ids = job
        q = {}
        for i in ids:
            law = f"The law: \"{L[i]['name']}\". {L[i]['says']} It foretells: {L[i]['foretells']}"
            q["whole|" + i] = {"type": "noul", "instructions": f"Does this law describe a main thing that `what is told` tells of? {law}",
                               "criteria": {"true": "One of the main things told works in the way the law says.", "false": "The law speaks of something else than what is told."}}
            q["part|" + i] = {"type": "noul", "instructions": f"Was what this law describes at work in what `what is told` tells of? {law}",
                              "criteria": {"true": "What the law describes was one of the things going on there.", "false": "The law is about something that played no part there."}}
        return {"title": P[k][0], "what is told": P[k][1]}, q

    def one(job):
        k, ids = job
        a = call_jev(*request(job))
        return k, {i: [round(float(a[n + i]["noul"]), 3) for n in ("whole|", "part|")] for i in ids}

    jobs = []
    for k, (_, _, law) in P.items():
        if which == "third":
            if k not in THIRD:
                continue
            law = THIRD[k]
        elif second:
            if k not in SECOND or old[k]["part"] >= LEAST:
                continue
            law = SECOND[k]
        pool = sorted(i for i in L if i != law and tier[L[i]["era"]] == tier[L[law]["era"]] and L[i]["grade"] != "fell")
        ids = rng.sample(pool, 3) + [law]
        rng.shuffle(ids)
        jobs.append((k, ids, law))
    got = dict(ask_whole(lambda j: one(j[:2]), jobs, 8, lambda j: j[0], lambda j: request(j[:2]), str(OUT)))
    chosen = {k: law for k, _, law in jobs}
    rows = [dict(at=k, law=chosen[k], whole=got[k][chosen[k]][0], part=got[k][chosen[k]][1], others={i: p for i, p in got[k].items() if i != chosen[k]}) for k in got]
    if second:
        for r in rows:
            old[r["at"]][which] = {k: v for k, v in r.items() if k != "at"}
        rows = list(old.values())
    OUT.write_text(json.dumps(dict(note="law: chosen by hand; whole: Jev's probability that the law describes a main thing told there; part: that what it describes was at work there (28 December 2026); others: the same two for three laws drawn by chance, asked in the same breath",
                                   least=LEAST, places=rows), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    written(str(OUT))


def standing():
    """{"tour": {stop: law}, "first": {moment: law}, "over": {view: [[turning point, law], …]}} for the pairs that stand."""
    out = {"tour": {}, "first": {}, "over": {}}
    P = places()
    for x in json.loads(OUT.read_text(encoding="utf-8"))["places"]:
        if x["at"] in NONE:
            continue
        hand = [dict(law=BY_HAND[x["at"]], part=1)] if x["at"] in BY_HAND else []
        for y in hand or ([x["third"]] if x.get("third") else (x, x.get("second"))):
            if y and y["part"] >= LEAST and x["at"] in P:
                what, *rest = x["at"].split(" ")
                if what == "over":
                    out["over"].setdefault(rest[0], []).append([rest[1], y["law"]])
                else:
                    out[what][rest[0]] = y["law"]
                break
    for view, rows in out["over"].items():
        rows.sort(key=lambda r: list(OVER[view]).index(r[0]))
    return out


if __name__ == "__main__":
    L = laws()
    unknown = [law for _, _, law in places().values() if law not in L] + [law for law in [*SECOND.values(), *THIRD.values(), *BY_HAND.values()] if law not in L]
    if unknown:
        sys.exit(f"unknown: {unknown}")
    if sys.argv[1:2] == ["ask"]:
        ask(sys.argv[2] if sys.argv[2:3] and sys.argv[2] in ("second", "third") else "first")
    d = json.loads(OUT.read_text(encoding="utf-8"))["places"]
    for n, k in enumerate(("whole", "part")):
        chance = [p[n] for x in d for p in x["others"].values()]
        print(f"  {k:5}: {sum(x[k] >= LEAST for x in d)} of {len(d)} stand; of the laws drawn by chance {sum(p >= LEAST for p in chance)} of {len(chance)}")
    for x in sorted(d, key=lambda x: x["part"]):
        print(f"  {x['part']:.2f} {x['whole']:.2f}  {x['at']:38} {x['law']}" + (f"   second: {x['second']['part']:.2f} {x['second']['whole']:.2f} {x['second']['law']}" if x.get("second") else "")
              + (f"   third: {x['third']['part']:.2f} {x['third']['whole']:.2f} {x['third']['law']}" if x.get("third") else "") + ("   none" if x["at"] in NONE else ""))
    s = standing()
    print("in the app:", {k: len(v) if k != "over" else sum(map(len, v.values())) for k, v in s.items()})
