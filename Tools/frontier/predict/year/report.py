"""Scores question A, sets it beside the professionals, and writes the forecasts for 2027 (called by engine.py run)."""
import json, os
import numpy as np
from engine import HERE, RIVALS, STAND, back, doubt, f, forecast, load, mean_miss, rows, scored, table

MS = ["luck", "picked", *RIVALS]
NAMES = dict(luck="part luck", picked="the picked one", stay="nothing changes", last="last pace", half="half pace", usual="usual pace", caused="with causes")


def judge(rs, use):
    ids, years, A = table(rs, use, MS)
    m = mean_miss(A)
    lo, hi = doubt(A, 0, 1)
    better = all(m[0] < m[i] for i in range(1, len(MS)))
    return dict(lines=len(ids), forecasts=len(rs), miss={k: round(float(v), 4) for k, v in zip(MS, m)}, lead=[round(float(lo), 4), round(float(hi), 4)], answer="yes" if better and lo > 0 else "not proven" if better else "no")


def ranges(rs):
    q = [r for r in rs if "range" in r]
    return dict(count=len(q), inside80=round(100 * float(np.mean([r["range"][0] <= r["Y"] <= r["range"][3] for r in q])), 1), inside50=round(100 * float(np.mean([r["range"][1] <= r["Y"] <= r["range"][2] for r in q])), 1))


def nowcast(l, T, L):
    """The year T as one would reckon it at its end: what is known of it, the rest at the level now."""
    x = l.cut(T)
    a = T * l.n - l.k0
    raw = [back(l.kind, x[a + i]) if a + i < len(x) and np.isfinite(x[a + i]) else back(l.kind, L) for i in range(l.n)]
    return float(f(l.kind, np.mean(raw)))


def professionals(rs, lines):
    """The November survey for the next year against ours: points of growth, or points of a rate."""
    V = json.load(open(os.path.join(HERE, "data", "voices.json")))["voices"]
    by, out = {l.id: l for l in lines}, []
    same = {"mind.us.rate3m": "mind.us.rate_3m", "mind.us.rate10y": "mind.us.rate_10y", "mind.us.homes": "mind.us.new_homes"}
    R = {(r["line"], r["T"]): r for r in rs}
    for v in V:
        if v["who"] not in ("Survey of Professional Forecasters, median", "Survey of Professional Forecasters, median, by quarter"):
            continue
        cpi = v["about"] == "mind.us.prices"
        if cpi != v["who"].endswith("by quarter"):
            continue
        l = by.get(same.get(v["about"], v["about"]))
        if l is None:
            continue
        said = {}
        for made, to, value in v["said"]:
            if abs(made % 1 - 0.8333) < 0.01:
                said.setdefault(int(made), {})[round(to, 2)] = value
        grows = l.kind == "amount" and l.id != "mind.us.new_homes"
        got = []
        for T, s in sorted(said.items()):
            r = R.get((l.id, T))
            if r is None:
                continue
            if cpi:
                if not all(round(T + 1 + i / 4, 2) in s for i in range(4)):
                    continue
                x, a = l.cut(T), T * 12 - l.k0
                level = [np.exp(np.nanmean(x[a + 3 * i:min(a + 3 * i + 3, len(x))])) for i in range(4)]
                path = [level[3]]
                for i in range(4):
                    path.append(path[-1] * (1 + s[round(T + 1 + i / 4, 2)] / 100) ** 0.25)
                theirs = 100 * (np.mean(path[1:]) / np.mean(level) - 1)
            elif T + 1 in s:
                theirs = s[T + 1] * (1000 if l.id == "mind.us.new_homes" else 1)
            else:
                continue
            if grows:
                base = nowcast(l, T, r["L"])
                mine = {m: 100 * (np.exp(r[m] - base) - 1) for m in ("luck", "picked", "stay", "usual", *(["caused"] if "caused" in r else []))}
                came = 100 * (np.exp(r["Y"] - l.year(T)) - 1)
            else:
                mine = {m: float(back(l.kind, r[m])) for m in ("luck", "picked", "stay", "usual", *(["caused"] if "caused" in r else []))}
                came = float(back(l.kind, r["Y"]))
            got.append(dict(year=T + 1, survey=round(float(theirs), 3), came=round(float(came), 3) if np.isfinite(came) else None, **{k: round(float(x), 3) for k, x in mine.items()}))
        done = [g for g in got if g["came"] is not None]
        for g in done:
            g["mix"] = round((g["survey"] + g["luck"]) / 2, 3)
        who = ["survey", "luck", "mix", "picked", "stay", "usual", *(["caused"] if done and "caused" in done[-1] else [])]
        out.append(dict(line=l.id, name=l.name, unit="percent growth" if grows else l.unit, years=[done[0]["year"], done[-1]["year"]], count=len(done), miss={w: round(float(np.mean([abs(g[w] - g["came"]) for g in done if w in g])), 3) for w in who}, all=got))
    return out


def fund():
    """The IMF's autumn forecast of growth for the year after, for all countries of the panel, against the country's usual pace."""
    P = json.load(open(os.path.join(HERE, "data", "panel.json")))["lines"]
    V = json.load(open(os.path.join(HERE, "data", "voices.json")))["voices"]
    rows_ = []
    for v in V:
        if not v["who"].startswith("IMF"):
            continue
        c = v["about"].split(".")[-1]
        if c not in P["output"]["values"] or c not in P["people"]["values"]:
            continue
        o, p = dict(P["output"]["values"][c]), dict(P["people"]["values"][c])
        g = {t: 100 * (o[t] * p[t] / (o[t - 1] * p[t - 1]) - 1) for t in o if t in p and t - 1 in o and t - 1 in p}
        for made, to, value in v["said"]:
            T = int(made)
            past = [g[t] for t in range(T - 10, T) if t in g]
            if int(to) == T + 1 and made % 1 > 0.5 and T + 1 in g and len(past) >= 7:
                rows_.append((c, T + 1, value, float(np.mean(past)), past[-1], g[T + 1]))
    a = np.array([r[2:] for r in rows_])
    miss = lambda q: round(float(np.median(np.abs(q - a[:, 3]))), 3)
    return dict(countries=len({r[0] for r in rows_}), years=[min(r[1] for r in rows_), max(r[1] for r in rows_)], count=len(rows_), median_miss=dict(fund=miss(a[:, 0]), usual=miss(a[:, 1]), last=miss(a[:, 2]), mix=miss((a[:, 0] + a[:, 1]) / 2)), too_high=round(float(np.mean(a[:, 0] - a[:, 3])), 3))


def run():
    lines = load()
    by = {l.id: l for l in lines}
    arrows = json.load(open(os.path.join(HERE, "causes.json")))["arrows"]
    rs = rows(lines)
    numbers = forecast(rs, arrows, lines)
    sc, use = scored(rs, lines)
    res = dict(all=judge(sc, use), ranges=ranges(sc))
    res["tiers"] = {t: judge([r for r in sc if r["tier"] == t], use) for t in ("matter", "life", "mind")}
    res["groups"] = {g: {**judge([r for r in sc if r["group"] == g], use), **ranges([r for r in sc if r["group"] == g]), "numbers": [round(float(x), 2) for x in numbers[STAND, g]]} for g in sorted({r["group"] for r in sc})}
    c = [r for r in sc if "caused" in r]
    ids, years, A = table(c, use, ["caused", "luck"])
    m, (lo, hi) = mean_miss(A), doubt(A, 0, 1)
    res["causes"] = dict(lines=len(ids), miss=dict(caused=round(float(m[0]), 4), luck=round(float(m[1]), 4)), lead=[round(float(lo), 4), round(float(hi), 4)], answer="yes" if lo > 0 else "no",
                         by={i: [round(float(x), 3) for x in np.nanmean(A[k], axis=0)] for k, i in enumerate(ids)})
    res["professionals"] = professionals(rs, lines)
    res["fund"] = fund()
    # 2027
    best = {g: "luck" if v["miss"]["luck"] <= v["miss"]["picked"] else "picked" for g, v in res["groups"].items()}
    left = {}
    for r in rs:
        if np.isfinite(r["Y"]) and r["T"] >= 1959:
            for m in ("luck", "picked"):
                if m in r:
                    left.setdefault((r["group"], m), []).append((r["Y"] - r[m]) / r["s"])
                    left.setdefault(("*", m), []).append((r["Y"] - r[m]) / r["s"])
    out = []
    for l in lines:
        mine = [r for r in rs if r["line"] == l.id]
        r = next((r for r in mine if r["T"] == STAND), None)
        if r is None:
            continue
        m = best.get(l.group, "luck")
        use_caused = res["causes"]["answer"] == "yes" and "caused" in r
        e = left.get((l.group, m), [])
        e = e if len(e) >= 60 else left["*", m]
        mid = r["caused"] if use_caused else r[m]
        q = np.quantile(e, [.10, .25, .75, .90])
        years = {y: l.year(y) for y in range(l.k0 // l.n, STAND + 1)}
        years = {y: v for y, v in years.items() if np.isfinite(v)}
        last = max(years) if years else None
        base = nowcast(l, STAND, r["L"]) if l.n > 1 and l.sum != "last" else (years[last] if l.sum != "last" or l.n == 1 else r["L"])
        many = l.n if l.sum == "sum" else 1
        val = lambda z: float(f"{float(back(l.kind, z)) * many:.6g}")
        out.append(dict(line=l.id, name=l.name, unit=l.unit, tier=l.tier, group=l.group, kind=l.kind, by="with causes" if use_caused else NAMES[m if m == "luck" else r["pick"]], scored=l.id in use, before=val(base), before_year=STAND if l.n > 1 else last, now=val(r["L"]), middle=val(mid), fifty=[val(mid + r["s"] * q[1]), val(mid + r["s"] * q[2])], eighty=[val(mid + r["s"] * q[0]), val(mid + r["s"] * q[3])],
                        rises=round(float(np.mean(mid + r["s"] * np.array(e) > base)), 2), rivals={k: val(r[k]) for k in ("luck", *RIVALS)},
                        miss=round(float(np.mean([abs(h[m] - h["Y"]) / use[l.id] for h in mine if h["T"] >= 1979 and np.isfinite(h["Y"])])), 2) if l.id in use else None,
                        years={y: val(v) for y, v in years.items() if y >= 1960},
                        past={h["T"] + 1: [val(h[m]), *(val(z) for z in h.get("range", [])[0::3])] for h in mine if 1979 <= h["T"] < STAND}))
    res["forecasts"] = out
    json.dump(res, open(os.path.join(HERE, "scores.json"), "w"), indent=0)
    print("ALL", res["all"], "\nRANGES", res["ranges"])
    for k in ("tiers", "groups"):
        for g, v in res[k].items():
            print(k, g, v)
    print("CAUSES", res["causes"])
    for p in res["professionals"]:
        print(p["line"], p["years"], p["count"], p["miss"])
    print("FUND", res["fund"])


if __name__ == "__main__":
    from engine import locked
    locked()
    run()
