"""Which states grew, and what was there before (PLAN.md, part 2). Needs numpy; --fetch needs requests.

    python3 Tools/laws/wins/states.py --fetch   the World Bank's tables (CC BY 4.0) into data/states.json.gz
    python3 Tools/laws/wins/states.py --try     made-up countries whose growth is known: does the program find what makes it?
    python3 Tools/laws/wins/states.py           the test; writes states.json
"""
import gzip
import json
import pathlib
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
DATA = HERE / "data/states.json.gz"
REGIMES = HERE.parent / "today/data/regimes.json"
TABLES = {"heads": "NY.GDP.PCAP.KD", "people": "SP.POP.TOTL", "invests": "NE.GDI.TOTL.ZS", "schooled": "SE.SEC.ENRR", "open": "NE.TRD.GNFS.ZS", "makes": "NV.IND.MANF.ZS",
          "adults": "SP.POP.1564.TO.ZS", "digs": "NY.GDP.TOTL.RT.ZS", "prices": "FP.CPI.TOTL.ZG", "research": "GB.XPD.RSDV.GD.ZS", "credit": "FS.AST.PRVT.GD.ZS", "law": "GOV_WGI_RL.EST"}
CLOCKS, AHEAD, LEAST = (1970, 1980, 1990, 2000, 2010, 2014), 10, 2e6
SIGN = {"poor": 1, "invests": 1, "schooled": 1, "open": 1, "makes": 1, "working": 1, "digs": -1, "calm": 1, "voters": 1, "law": 1, "research": 1, "large": 1, "growing": 1, "borrowed": -1}
RECIPE = ("invests", "schooled", "makes", "working", "digs", "calm", "borrowed")
DRAWS = 1000


def fetch():
    import concurrent.futures as many
    import requests

    def one(name):
        code = TABLES[name]
        url = f"https://api.worldbank.org/v2/country/all/indicator/{code}?format=json&per_page=25000" + ("&source=3" if name == "law" else "")
        r = requests.get(url, headers={"User-Agent": "research-client"}, timeout=120)
        r.raise_for_status()
        return name, r.json()

    land = requests.get("https://api.worldbank.org/v2/country/all?format=json&per_page=400", headers={"User-Agent": "research-client"}, timeout=60).json()[1]
    real = {c["id"]: c["name"] for c in land if c["region"]["id"] != "NA"}
    out = {"read": "2026-12-28", "licence": "CC BY 4.0", "source": "World Bank, World Development Indicators and Worldwide Governance Indicators", "codes": TABLES, "names": real, "tables": {}}
    with many.ThreadPoolExecutor(6) as pool:
        for name, (head, rows) in pool.map(one, TABLES):
            t = {}
            for r in rows:
                if r["countryiso3code"] in real and r["value"] is not None:
                    t.setdefault(r["countryiso3code"], {})[r["date"]] = float(f"{r['value']:.5g}")
            out["tables"][name] = t
            print(name, len(t), "countries,", sum(map(len, t.values())), "values, updated", head.get("lastupdated"))
    DATA.parent.mkdir(exist_ok=True)
    with gzip.GzipFile(DATA, "wb", mtime=0) as f:
        f.write(json.dumps(out, separators=(",", ":"), ensure_ascii=False).encode())


def load():
    d = json.loads(gzip.open(DATA).read())
    t = {n: {k: {int(y): v for y, v in s.items()} for k, s in x.items()} for n, x in d["tables"].items()}
    t["voters"] = {k: {y: float(c >= 2) for y, c in v} for k, v in json.loads(REGIMES.read_text()).items()}
    return t, d["names"]


def places(v):
    out, ok = np.full(len(v), np.nan), ~np.isnan(v)
    if ok.any():
        u, inv = np.unique(v[ok], return_inverse=True)
        rank = np.empty(ok.sum())
        rank[np.argsort(v[ok], kind="stable")] = np.arange(ok.sum())
        out[ok] = ((np.bincount(inv, rank) / np.bincount(inv))[inv] + 0.5) / ok.sum()
    return out


def rest(v, x):
    """What of v is left once income has been taken out, by a straight line."""
    ok = ~np.isnan(v) & ~np.isnan(x)
    out = np.full(len(v), np.nan)
    if ok.sum() > 10:
        b, a = np.polyfit(x[ok], v[ok], 1)
        out[ok] = v[ok] - a - b * x[ok]
    return out


def table(t):
    nan, rows = float("nan"), []
    mean5 = lambda s, c: float(np.mean(v)) if len(v := [s[y] for y in range(c - 4, c + 1) if y in s]) >= 2 else nan
    for c in CLOCKS:
        for k, h in t["heads"].items():
            g = lambda n: t[n].get(k, {})
            if c not in h or c + AHEAD not in h or g("people").get(c, 0) < LEAST:
                continue
            a, cr, infl = g("adults"), g("credit"), mean5(g("prices"), c)
            rows.append((k, c, 100 * np.log(h[c + AHEAD] / h[c]) / AHEAD, np.log(h[c]), {
                "poor": -np.log(h[c]), "invests": mean5(g("invests"), c), "schooled": mean5(g("schooled"), c), "open": mean5(g("open"), c), "makes": mean5(g("makes"), c),
                "working": a[c + AHEAD] - a[c] if c in a and c + AHEAD in a else nan, "digs": mean5(g("digs"), c), "calm": -infl, "voters": mean5(g("voters"), c),
                "law": mean5(g("law"), c) if c >= 2000 else nan, "research": mean5(g("research"), c) if c >= 2000 else nan, "large": np.log(g("people")[c]),
                "growing": 10 * np.log(h[c] / h[c - 10]) if c - 10 in h else nan, "borrowed": cr[c] - cr[c - 5] if c in cr and c - 5 in cr else nan}))
    land, clock = np.array([r[0] for r in rows]), np.array([r[1] for r in rows])
    y, inc = np.array([r[2] for r in rows]), np.array([r[3] for r in rows])
    T = {n: np.array([r[4][n] for r in rows], float) for n in SIGN}
    P, Q, yq = {n: np.full(len(rows), np.nan) for n in SIGN}, {n: np.full(len(rows), np.nan) for n in SIGN}, np.full(len(rows), np.nan)
    for c in CLOCKS:
        m = clock == c
        y[m] -= y[m].mean()
        yq[m] = rest(y[m], inc[m])
        for n in SIGN:
            P[n][m] = places(T[n][m])
            Q[n][m] = places(rest(P[n][m], inc[m])) if n != "poor" else np.nan
    return land, clock, y, yq, T, P, Q


def gap(p, y, m, w=None):
    ok = m & ~np.isnan(p) & ~np.isnan(y)
    hi, lo = ok & (p >= 0.8), ok & (p < 0.2)
    if hi.sum() < 5 or lo.sum() < 5:
        return np.nan
    w = np.ones(len(p)) if w is None else w
    a, b = (w * hi).sum(), (w * lo).sum()
    z = np.nan_to_num(y)
    return (w * hi * z).sum() / a - (w * lo * z).sum() / b if a and b else np.nan


def ends(v):
    """For a yes-or-no trait: those that have it stand at the top, those that have it not at the bottom."""
    return np.where(np.isnan(v), np.nan, np.where(v > 0.5, 0.95, 0.05))


def judge(land, clock, p, y, sign, clocks, rng):
    m = np.isin(clock, clocks)
    by = {int(c): gap(p, y, clock == c) for c in clocks}
    seen = {c: v for c, v in by.items() if not np.isnan(v)}
    if not seen:
        return None
    ids, inv = np.unique(land, return_inverse=True)
    d = [gap(p, y, m, np.bincount(rng.integers(0, len(ids), len(ids)), minlength=len(ids))[inv].astype(float)) for _ in range(DRAWS)]
    lo, hi = np.nanpercentile(d, [5, 95])
    right = sum(np.sign(v) == sign for v in seen.values())
    return {"gap": gap(p, y, m), "low": lo, "high": hi, "right": right, "clocks": len(seen), "by": seen, "n": int((m & ~np.isnan(p) & ~np.isnan(y)).sum()),
            "holds": bool(right >= len(seen) - 1 and right > 0 and np.sign(lo) == np.sign(hi) == sign), "against": bool(right <= 1 and np.sign(lo) == np.sign(hi) == -sign)}


def study(t, show=True):
    rng = np.random.default_rng(28)
    land, clock, y, yq, T, P, Q = table(t)
    say = print if show else (lambda *a, **k: None)
    P["voters"], Q["voters"] = ends(T["voters"]), np.full(len(y), np.nan)
    for c in CLOCKS:                                       # a yes-or-no trait among equals: what is left of growth once income and the chance of having it at that income are out
        m = clock == c
        r = rest(np.where(np.isnan(T["voters"][m]), np.nan, (T["voters"][m] > 0.5) * 1.0), -T["poor"][m])
        Q["voters"][m] = places(r)
    say(f"{len(y)} cases, {len(set(land))} countries; by clock " + ", ".join(f"{c}: {(clock == c).sum()}" for c in CLOCKS))
    say(f"\nbest fifth less worst fifth by a trait, growth of output per head in points a year\n{'trait':<10}{'named':>5} | alone | among countries equally rich")
    res = {"cases": len(y), "countries": len(set(land)), "traits": {}}
    tell = lambda q: "      -" if q is None else f"{q['gap']:+5.2f} ({q['low']:+.2f}..{q['high']:+.2f}) {q['right']}/{q['clocks']} {'HOLDS' if q['holds'] else 'against' if q['against'] else 'no':<7}"
    for n, s in SIGN.items():
        a, b = judge(land, clock, P[n], y, s, CLOCKS, rng), judge(land, clock, Q[n], yq, s, CLOCKS, rng)
        res["traits"][n] = {"named": s, "alone": a, "equals": b}
        say(f"{n:<10}{'+' if s > 0 else '-':>5} | {tell(a)} | {tell(b)}   " + " ".join(f"{v:+.1f}" for v in (b or a)["by"].values()))
    z = np.stack([Q[n] if SIGN[n] > 0 else 1 - Q[n] for n in RECIPE])
    score = np.where((~np.isnan(z)).sum(0) >= 5, np.nanmean(np.where(np.isnan(z).all(0), 0.5, z), 0), np.nan)
    for c in CLOCKS:
        score[clock == c] = places(score[clock == c])
    r = judge(land, clock, score, yq, 1, CLOCKS, rng)
    plain = judge(land, clock, score, y, 1, CLOCKS, rng)
    res["recipe"] = {"equals": r, "alone": plain}
    big = sum(v >= 1.0 for v in r["by"].values())
    res["V1"] = bool(big >= len(r["by"]) - 1)
    say(f"\nrecipe, among equals: {tell(r)} by clock {' '.join(f'{c}: {v:+.1f}' for c, v in r['by'].items())}   V1 {'stands' if res['V1'] else 'falls'}")
    say(f"recipe against growth as it was: {tell(plain)}")
    link = {}
    for c in CLOCKS:
        m = (clock == c) & ~np.isnan(T["growing"])
        if m.sum() > 10:
            link[int(c)] = float(np.corrcoef(T["growing"][m], y[m])[0, 1])
    res["link"], res["V2"] = link, bool(sum(v < 0.4 for v in link.values()) > len(link) / 2)
    say(f"link between two decades' growth: {' '.join(f'{c}: {v:+.2f}' for c, v in link.items())}   V2 {'stands' if res['V2'] else 'falls'}")
    early, late, kept = (1970, 1980, 1990), (2000, 2010, 2014), {}
    for n, s in SIGN.items():
        for how, p, v in (("alone", P[n], y), ("equals", Q[n], yq)):
            e = judge(land, clock, p, v, s, early, rng)
            if e and e["holds"]:
                l = judge(land, clock, p, v, s, late, rng)
                kept[f"{n}, {how}"] = {"before": e["gap"], "after": l["gap"] if l else None, "same_sign": bool(l and np.sign(l["gap"]) == s)}
    res["kept"] = kept
    names = {k.split(",")[0] for k in kept}
    good = [n for n in names if any(v["same_sign"] for k, v in kept.items() if k.startswith(n + ","))]
    res["V3"] = bool(names and len(good) >= 2 / 3 * len(names))
    say("held up to 1990, and since 2000: " + "; ".join(f"{k} {v['before']:+.1f} -> {v['after']:+.1f}" for k, v in kept.items() if v["after"] is not None) + f"   V3 {'stands' if res['V3'] else 'falls'}")
    return res


def made_up(seed):
    """120 countries: growth comes from catching up, investing and few raw materials; the rest is noise."""
    rng = np.random.default_rng(seed)
    t = {n: {} for n in list(TABLES) + ["voters"]}
    for i in range(120):
        k, h = f"C{i:02d}", rng.uniform(6, 11)
        inv, dig = rng.uniform(10, 40), rng.uniform(0, 40)
        lev = {n: rng.uniform(5, 60) for n in ("schooled", "open", "makes", "research", "credit", "law", "prices")}
        for n in t:
            t[n][k] = {}
        for y in range(1960, 2026):
            h += 0.02 + 0.015 * (8.5 - h) + 0.0012 * (inv - 25) - 0.0008 * (dig - 20) + rng.normal(0, 0.03)
            t["heads"][k][y], t["people"][k][y], t["invests"][k][y], t["digs"][k][y] = float(np.exp(h)), 5e6 * (1 + i), inv + rng.normal(0, 2), dig + rng.normal(0, 2)
            t["adults"][k][y] = 60 + 5 * np.sin(i + y / 15)
            t["voters"][k][y] = float((i * 7 + y // 20) % 3 == 0)
            for n, v in lev.items():
                t[n][k][y] = v + rng.normal(0, 3)
    r = study(t, show=False)["traits"]
    found = {"invests": r["invests"]["equals"]["holds"], "digs": r["digs"]["equals"]["holds"], "poor": r["poor"]["alone"]["by"][1970] > 0.5}
    assert all(found.values()), f"what makes growth must be found: {found}"
    return [n for n in ("schooled", "open", "makes", "research", "law", "large", "voters", "calm", "borrowed") if any(q and q["holds"] for q in (r[n]["alone"], r[n]["equals"]))]


if __name__ == "__main__":
    if "--fetch" in sys.argv:
        fetch()
    elif "--try" in sys.argv:
        DRAWS = 200
        false = [made_up(s) for s in range(1, 9)]
        n = sum(map(len, false))
        assert n <= 14, false
        print(f"made-up countries, eight times: investing, raw materials and catching up are found every time; of 72 looks at traits that do nothing {n} said they do")
    else:
        t, names = load()
        r = study(t)
        (HERE / "states.json").write_text(json.dumps(r, indent=1, default=lambda v: v.item()) + "\n", encoding="utf-8")
