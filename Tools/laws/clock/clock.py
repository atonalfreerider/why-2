"""Set the clock: a law sees only what was known before it; then time runs, and we look who was nearest.

    python3 Tools/laws/clock/clock.py                 all cases that are there, writes results.json
    python3 Tools/laws/clock/clock.py yeast comet     only these, writes nothing
    python3 Tools/laws/clock/clock.py --peek          tries to catch a law that looks ahead
    python3 Tools/laws/clock/clock.py --try           made-up cases, to see that this program does what it says

What is asked, when, and who should win stands in plan.py and was locked before the first score. A case file (cases/<id>.py) holds only the
data and the laws. It has

    SOURCES = [dict(what=, source=, url=, licence=, read=)]
    def data(): ...                 everything, also what came afterwards. Only this program calls it
    @law("limit")                   the id of a law in the plan
    def limit(known, to): ...       what it says for the moment `to`; may return None if it cannot say anything

Three kinds of case (`kind` in the plan):

    line     data() -> {"main": [(t, x), ...], "other": [(t, x), ...]}. A law gets known.lines (all cut at the clock), known.name (the line that is
             asked for, usually "main"), known.main (its points), known.clock. Time must grow; for looking back use minus years.
             A line whose name begins with "sure:" is not cut: it can be reckoned beforehand (the height of the Sun, a calendar). One that begins with
             "given:" is not cut either, but a law that uses it is marked "given" in the plan: it shows what the law would have said, had one
             known the rest, and never counts as a winner.
             A case may define runs(lines, plan) -> [(name, clock), ...] when each line has clocks of its own.
    chance   data() -> {"units": [dict(id=, start=, end=None or t, feature=[(t, value), ...] or value, ...)]}. A law gets known.units (all that had
             begun, later ends and later features cut away) and `unit`, one of those still there; it returns the chance that it is still there
             at `to`. Its signature is (known, unit, to). "last_look" beside "units" is the last moment up to which the data are complete.
    table    data() -> {"items": [dict(name=, truth=, ...)]}. A law gets one item without its truth: (item) -> value.
             Simple guesses of a table case are laws whose `numbers` are "simple" in the plan.
"""
import builtins
import hashlib
import importlib.util
import io
import json
import math
import pathlib
import random
import statistics
import sys

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(1, str(HERE.parent))

_now = {}                                             # the laws of the case that is being loaded


def law(name):
    def keep(f):
        if name in _now:
            raise SystemExit(f"law {name} is there twice")
        _now[name] = f
        return f
    return keep


class Known:
    def __init__(self, clock, lines=None, name="main", units=None):
        self.clock, self.name, self.units = clock, name, units
        self.lines = {k: v if k.startswith(("sure:", "given:")) else [(t, x) for t, x in v if t <= clock] for k, v in (lines or {}).items()}

    @property
    def main(self):
        return self.lines[self.name]

    @property
    def now(self):
        return self.main[-1][1]


# ---------------------------------------------------------------- the simple guesses, the same for every line

def _scale(measure):
    return (math.log, math.exp) if measure == "log" else (float, float)


def stays(known, to, measure):
    return known.main[-1][1]


def last_pace(known, to, measure):
    """Goes on as fast as over the last stretch that was as long as the way ahead."""
    f, g = _scale(measure)
    t1, x1 = known.main[-1]
    before = [p for p in known.main[:-1] if p[0] <= t1 - (to - known.clock)]
    t0, x0 = before[-1] if before else known.main[0]
    if t1 == t0:
        return x1
    return g(f(x1) + (f(x1) - f(x0)) / (t1 - t0) * (to - t1))


def usual_pace(known, to, measure):
    f, g = _scale(measure)
    (t0, x0), (t1, x1) = known.main[0], known.main[-1]
    return x1 if t1 == t0 else g(f(x1) + (f(x1) - f(x0)) / (t1 - t0) * (to - t1))


def usual_level(known, to, measure):
    f, g = _scale(measure)
    return g(sum(f(x) for _, x in known.main) / len(known.main))


SIMPLE = {"stays": stays, "last-pace": last_pace, "usual-pace": usual_pace, "usual-level": usual_level}


def base_rate(known, to):
    """The share of those who were there at earlier moments and still were so much later: learned only from what had ended before the clock."""
    ahead, seen, left = to - known.clock, 0, 0
    first = min(u["start"] for u in known.units)
    for k in range(1, 31):
        then = known.clock - ahead - (k - 1) * (known.clock - ahead - first) / 30
        if then <= first:
            break
        for u in known.units:
            if u["start"] <= then and (u["end"] is None or u["end"] > then):
                seen += 1
                left += u["end"] is None or u["end"] > then + ahead
    return (left + 1) / (seen + 2)


# ---------------------------------------------------------------- loading and cutting

def load(id_):
    global _now
    _now = {}
    path = HERE / "cases" / f"{id_.replace('-', '_')}.py"
    if not path.exists():
        return None
    spec = importlib.util.spec_from_file_location(f"case_{id_.replace('-', '_')}", path)
    mod = importlib.util.module_from_spec(spec)
    sys.modules.setdefault("clock", sys.modules[__name__])
    spec.loader.exec_module(mod)
    mod.LAWS, _now = _now, {}
    return mod


class shut:
    """While the laws speak nobody may ask for the data again, nor open a file."""
    def __init__(self, mod):
        self.mod = mod

    def __enter__(self):
        def no(*a, **k):
            raise SystemExit(f"{self.mod.__name__}: a law asked for data() or opened a file. It may only use what it is given.")
        self.open, builtins.open, self.io, io.open, self.mod.data = builtins.open, no, io.open, no, no

    def __exit__(self, *a):
        builtins.open, io.open = self.open, self.io


def truth_at(points, t, gap):
    """The measured value at t: the point itself, or the straight line between two neighbours that lie no further apart than `gap`."""
    for (a, x), (b, y) in zip(points, points[1:]):
        if a <= t <= b:
            if t == a:
                return x
            if t == b:
                return y
            return x + (y - x) * (t - a) / (b - a) if b - a <= gap else None
    return points[-1][1] if points and points[-1][0] == t else (points[0][1] if points and points[0][0] == t else None)


def cut_units(units, clock):
    out = []
    for u in units:
        if u["start"] > clock:
            continue
        v = {}
        for k, x in u.items():
            if isinstance(x, list) and x and isinstance(x[0], (list, tuple)):
                x = [p for p in x if p[0] <= clock]
            v[k] = x
        if v["end"] is not None and v["end"] > clock:
            v["end"] = None
        out.append(v)
    return out


def miss(measure, said, true):
    if said is None or (isinstance(said, float) and (math.isnan(said) or math.isinf(said))):
        return None
    if measure == "log":
        return abs(math.log(max(said, 1e-300) / true)) if true > 0 else None
    return abs(said - true)


# ---------------------------------------------------------------- running a case

def run_line(plan, mod, lines):
    runs = mod.runs(lines, plan) if hasattr(mod, "runs") else [("main", c) for c in plan["clocks"]]
    laws = {**{k: (lambda kn, to, f=f: f(kn, to, plan["measure"])) for k, f in SIMPLE.items() if k in plan["simple"]}, **mod.LAWS}
    rows = []
    for name, clock in runs:
        known = Known(clock, lines, name)
        if len(known.main) < plan.get("least", 3):
            continue
        for ahead in plan["ahead"]:
            true = truth_at(lines[name], clock + ahead, plan.get("gap", ahead))
            if true is None:
                continue
            said = {}
            for k, f in laws.items():
                try:
                    said[k] = f(known, clock + ahead)
                except (ValueError, ZeroDivisionError, OverflowError):
                    said[k] = None
            rows.append(dict(line=name, clock=clock, ahead=ahead, true=true, said=said))
    return rows


def run_chance(plan, mod, data):
    units, rows = data["units"], []
    for clock in plan["clocks"]:
        known = Known(clock, units=cut_units(units, clock))
        ends = {u["id"]: u["end"] for u in units}
        look = data.get("last_look")
        for ahead in plan["ahead"]:
            if look is not None and clock + ahead > look:
                continue
            usual = base_rate(known, clock + ahead)
            for u in known.units:
                if u["end"] is not None:
                    continue
                end = ends[u["id"]]
                said = {"base-rate": usual}
                for k, f in mod.LAWS.items():
                    p = f(known, u, clock + ahead)
                    said[k] = None if p is None else min(max(p, 0.01), 0.99)
                rows.append(dict(line=str(u["id"]), clock=clock, ahead=ahead, true=float(end is None or end > clock + ahead), said=said))
    return rows


def run_table(plan, mod, data):
    rows = []
    for item in data["items"]:
        bare = {k: v for k, v in item.items() if k != "truth"}
        rows.append(dict(line=item["name"], clock=None, ahead=None, true=item["truth"], said={k: f(bare) for k, f in mod.LAWS.items()}))
    return rows


def score(plan, rows):
    """Mean miss of each law over all forecasts of the case. Where a law says nothing it gets the miss of the worst simple guess; `silent` counts it."""
    measure, chance = plan["measure"], plan["kind"] == "chance"
    simple = [k for k in rows[0]["said"] if k in plan["simple"]] if rows else []
    names = sorted({k for r in rows for k in r["said"]})
    out = {}
    for k in names:
        total, by, silent, n = 0.0, {}, 0, 0
        for r in rows:
            m = (r["said"][k] - r["true"]) ** 2 if chance and r["said"].get(k) is not None else miss(measure, r["said"].get(k), r["true"]) if not chance else None
            if m is None:
                silent += 1
                others = [miss(measure, r["said"][s], r["true"]) if not chance else (r["said"][s] - r["true"]) ** 2 for s in simple if r["said"].get(s) is not None]
                others = [x for x in others if x is not None]
                if not others:
                    continue
                m = max(others)
            m = min(m, plan.get("cap", 1e9))
            total, n = total + m, n + 1
            by.setdefault(r["ahead"], []).append(m)
        out[k] = dict(miss=total / n if n else None, n=n, silent=silent, by={str(a): sum(v) / len(v) for a, v in by.items()})
    best = min((k for k in simple if out[k]["miss"] is not None), key=lambda k: out[k]["miss"], default=None)
    if best:
        for k in names:
            out[k]["ratio"] = out[k]["miss"] / out[best]["miss"] if out[best]["miss"] else None
            out[k]["ratio_by"] = {a: (m / min(out[s]["by"][a] for s in simple if a in out[s]["by"]) if min(out[s]["by"][a] for s in simple if a in out[s]["by"]) else None)
                                  for a, m in out[k]["by"].items()}
    given = {k for k, _, numbers, *_ in plan["laws"] if numbers == "given"}
    won = min((k for k in names if out[k]["miss"] is not None and k not in given), key=lambda k: out[k]["miss"], default=None)
    return dict(laws=out, best_simple=best, won=won)


def run(plan, garbage=None, mod=None):
    mod = mod or load(plan["id"])
    if mod is None:
        return None
    data = mod.data()
    if garbage:                                          # in place, so that a law which kept its own hold on the data sees the nonsense too
        new = garbage(plan, data)
        if plan["kind"] == "line":
            for k in data:
                data[k][:] = new[k]
        elif plan["kind"] == "chance":
            for u, v in zip(data["units"], new["units"]):
                u.update(v)
    missing = [k for k, *_ in plan["laws"] if k not in mod.LAWS]
    extra = [k for k in mod.LAWS if k not in [x[0] for x in plan["laws"]]]
    with shut(mod):
        rows = dict(line=run_line, chance=run_chance, table=run_table)[plan["kind"]](plan, mod, data)
    return dict(id=plan["id"], rows=rows, missing=missing, extra=extra, sources=getattr(mod, "SOURCES", []), note=getattr(mod, "NOTE", ""),
                **score(plan, rows))


# ---------------------------------------------------------------- catching a law that looks ahead

def spoil(plan, data):
    """Everything after the last clock is replaced by nonsense. No forecast made at the first clock may change."""
    rng, first = random.Random(5), min(plan["clocks"]) if plan.get("clocks") else None
    if plan["kind"] == "line" and first is not None:
        return {k: v if k.startswith(("sure:", "given:")) else [(t, x if t <= first else x * rng.uniform(0.2, 5) + rng.uniform(0, 1)) for t, x in v]
                for k, v in data.items()}
    if plan["kind"] == "chance":
        us = []
        for u in data["units"]:
            v = dict(u)
            if v["end"] is not None and v["end"] > first:
                v["end"] = first + rng.uniform(0.01, 60)
            for k, x in list(v.items()):
                if isinstance(x, list) and x and isinstance(x[0], (list, tuple)):
                    v[k] = [(t, y) if t <= first else (t, (y * 3 if isinstance(y, (int, float)) and not isinstance(y, bool) else y)) for t, y in x]
            us.append(v)
        return {**data, "units": us}
    return data


def peek(plans, mods=None):
    bad = 0
    for p in plans:
        if p["kind"] == "table" or not p.get("clocks"):
            print(f"  {p['id']:20} not tried ({'a table: truths are taken away before' if p['kind'] == 'table' else 'its clocks hang on its lines'})")
            continue
        a, b = [run(p, garbage=g, mod=mods[p["id"]]() if mods else None) for g in (None, spoil)]
        if a is None:
            continue
        first = min(p["clocks"])
        key = lambda r: (r["line"], r["clock"], r["ahead"])
        there = {key(r): r["said"] for r in b["rows"] if r["clock"] == first}
        caught = {k for r in a["rows"] if r["clock"] == first and key(r) in there for k, v in r["said"].items() if there[key(r)].get(k) != v}
        print(f"  {p['id']:20} {'LOOKS AHEAD: ' + ', '.join(sorted(caught)) if caught else 'clean'}")
        bad += bool(caught)
    return bad


# ---------------------------------------------------------------- the report

def show(plan, r):
    print(f"\n{plan['id']}: {plan['name']}  ({len(r['rows'])} forecasts, won by {r['won']}, expected {plan['expect'][0]} at {plan['expect'][1]})"
          + (f"  missing: {r['missing']}" if r["missing"] else "") + (f"  not in the plan: {r['extra']}" if r["extra"] else ""))
    for k, v in sorted(r["laws"].items(), key=lambda kv: kv[1]["miss"] if kv[1]["miss"] is not None else 9e9):
        ratio = f"{v['ratio']:.2f}" if v.get("ratio") is not None else "   -"
        by = "  ".join(f"{a}: {x:.3g}" for a, x in v["by"].items()) if len(v["by"]) > 1 else ""
        print(f"    {k:22} miss {v['miss'] if v['miss'] is None else format(v['miss'], '.4g'):>9}  against the best simple guess {ratio}   {by}" + (f"  silent {v['silent']}" if v["silent"] else ""))


def locked():
    """The plan and this program must be what was locked. Later changes are listed in CHANGES.md and locked again under a new name."""
    lock = HERE / "LOCK"
    if not lock.exists():
        return ["there is no LOCK yet"]
    bad = []
    for row in lock.read_text().splitlines():
        if row.strip() and not row.startswith("#"):
            want, name = row.split()
            if hashlib.sha256((HERE / name).read_bytes()).hexdigest() != want:
                bad.append(f"{name} is not the file that was locked")
    return bad


def made_up():
    """Three made-up cases, one law in them looks ahead on purpose. Says nothing about the world; it shows that this program does what it says."""
    import types

    import fits
    rng = random.Random(3)
    everything = [(t, 100 * math.exp(0.05 * t) * rng.uniform(0.97, 1.03)) for t in range(40)]
    first = list(everything)

    def fresh():
        everything[:] = first
        return {"main": everything}
    one = lambda: types.SimpleNamespace(__name__="line", data=fresh, SOURCES=[], NOTE="", LAWS={
        "doubling": lambda kn, to: fits.doubling(kn.main)[0](to), "limit": lambda kn, to: fits.limit(kn.main)[0](to), "cheat": lambda kn, to: dict(kept).get(to)})
    kept = everything
    units = []
    for i in range(400):
        a = rng.uniform(0, 100)
        long = i % 2
        units.append(dict(id=i, start=a, end=a + rng.expovariate(1 / (30 if long else 5)), long=long))

    def by_kind(known, u, to):
        k, b = fits.how_it_ends([v for v in known.units if v["long"] == u["long"]], known.clock)
        return fits.still_there(known.clock - u["start"], to - known.clock, k, b)
    two = lambda: types.SimpleNamespace(__name__="chance", data=lambda: {"units": [dict(u) for u in units]}, LAWS={"by-kind": by_kind})
    three = lambda: types.SimpleNamespace(__name__="table", data=lambda: {"items": [dict(name=str(i), truth=2.0 * i, half=i) for i in range(1, 9)]},
                                          LAWS={"twice": lambda it: 2.0 * it["half"], "same": lambda it: it["half"]})
    base = dict(name="made up", expect=("", 0))
    every = ["stays", "last-pace", "usual-pace", "usual-level"]
    plans = [dict(base, id="line", kind="line", measure="log", simple=every, clocks=[15, 20, 25], ahead=[1, 5, 10], laws=[(k, "", "curve", "") for k in ("doubling", "limit", "cheat")]),
             dict(base, id="chance", kind="chance", measure="abs", simple=["base-rate"], clocks=[40, 60, 80], ahead=[5], laws=[("by-kind", "", "others", "")]),
             dict(base, id="table", kind="table", measure="log", simple=["same"], laws=[("twice", "", "outside", ""), ("same", "", "simple", "")])]
    mods = {"line": one, "chance": two, "table": three}
    for p in plans:
        show(p, run(p, mod=mods[p["id"]]()))
    print("\nthe law called cheat knows the end; it must be caught:")
    peek(plans, mods)


def main(argv):
    if "--try" in argv:
        return made_up()
    from plan import CASES
    want = [a for a in argv if not a.startswith("-")]
    plans = [p for p in CASES if not want or p["id"] in want]
    for line in locked():
        print("NOTE:", line)
    if "--peek" in argv:
        return 1 if peek(plans) else 0
    results = {}
    for p in plans:
        r = run(p)
        if r is None:
            print(f"\n{p['id']}: no case file yet")
            continue
        show(p, r)
        results[p["id"]] = r
    if not want:
        (HERE / "results.json").write_text(json.dumps(results, ensure_ascii=False, indent=1, default=float), encoding="utf-8")
    return 0


if __name__ == "__main__":
    sys.modules["clock"] = sys.modules["__main__"]
    sys.exit(main(sys.argv[1:]))
