"""One year ahead: every line stands at the end of a year T with what is known then, and forecasts the year T + 1 (PLAN.md, question A).

    python3 engine.py try       the machinery on made-up lines, no real number is read
    python3 engine.py run       the test, writes scores.json (needs PLAN.md locked: LOCK holds its fingerprint)
    python3 engine.py peek      nothing from the future: files cut at T give the same forecast to the last digit
"""
import hashlib, json, os, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
STAND = 2026          # today's year T
KEYS = ("p1", "p5", "pU", "gap")
RIVALS = ("stay", "last", "half", "usual")
CUT, PULL, PULL_CAUSE = 8.0, 60.0, 20.0


def f(kind, x):
    x = np.asarray(x, float)
    if kind == "amount":
        return np.log(np.where(x > 0, x, np.nan))
    if kind == "share":
        q = np.clip(x / 100, 1e-4, 1 - 1e-4)
        return np.log(q / (1 - q))
    return x


def back(kind, z):
    if kind == "amount":
        return np.exp(z)
    if kind == "share":
        return 100 / (1 + np.exp(-np.asarray(z, float)))
    return z


class Line:
    """A line on an even grid of months, quarters, halves or years; k counts the steps since the year 0."""

    def __init__(self, s, group):
        self.id, self.kind, self.group, self.tier = s["id"], s["kind"], group, s["tier"]
        self.sum, self.name, self.unit = s.get("sum", "mean"), s["name"], s["unit"]
        t = np.array([p[0] for p in s["points"]], float)
        v = np.array([p[1] for p in s["points"]], float)
        months = np.round(t * 12).astype(int)
        gap = np.median(np.diff(months)[-24:]) if len(months) > 2 else 12
        self.step = min((1, 3, 6, 12), key=lambda q: abs(q - gap))
        k = months // self.step
        self.n = 12 // self.step
        # from the last wide hole on: a line with holes of several years is read only after them
        hole = np.where(np.diff(k) > max(2, self.n // 4))[0]
        if len(hole):
            k, v = k[hole[-1] + 1:], v[hole[-1] + 1:]
        self.k0, self.x = int(k[0]), np.full(int(k[-1] - k[0]) + 1, np.nan)
        self.x[k - k[0]] = f(self.kind, v)
        self.raw = np.full(len(self.x), np.nan)
        self.raw[k - k[0]] = v
        self.newest = int(k[-1])
        self.late = STAND * self.n + self.n - 1 - self.newest          # steps between the newest point and the end of December 2026
        self.short = group in ("prices", "money", "shares")              # the newest month alone is the level

    def cut(self, T):
        """The line as it was known at the end of December T."""
        end = T * self.n + self.n - 1 - self.late - self.k0
        return self.x[:max(end + 1, 0)]

    def year(self, y, x=None):
        """The value of a year in the line's own reckoning, or nan."""
        x = self.x if x is None else x
        a = y * self.n - self.k0
        if a < 0 or a + self.n > len(x):
            return np.nan
        q = x[a:a + self.n]
        if self.sum == "last":
            return q[-1]
        ok = ~np.isnan(q)
        if ok.sum() < 0.8 * self.n:
            return np.nan
        raw = back(self.kind, q[ok])
        return float(f(self.kind, raw.mean()))

    def known_year(self, T):
        """The newest full year known at the end of December T."""
        return (T * self.n + self.n - 1 - self.late + 1) // self.n - 1

    def stand(self, T):
        """All that a method may use at the end of December T, or None."""
        x = self.cut(T)
        n = self.n
        e = len(x) - 1
        if e + 1 < 6 * n or np.isnan(x[e]):
            return None

        def mean(a, b):
            q = x[max(a, 0):b + 1]
            ok = ~np.isnan(q)
            return q[ok].mean() if a >= 0 and ok.sum() >= 0.8 * (b - a + 1) else np.nan

        w = 1 if self.short or n < 12 or self.sum == "last" else 3
        level = mean(e - w + 1, e)
        if n > 1 and self.sum != "last" and not self.short:
            season = []
            for j in range(1, 6):
                b = e - j * n
                a = b - w + 1
                c = (a + b) / 2
                lo, hi = c - n / 2, c + n / 2
                il, ih = int(np.ceil(lo)), int(np.floor(hi))
                if il < 0 or ih > e:
                    continue
                q = x[il:ih + 1].copy()
                g = np.ones(len(q))
                if il == lo and ih == hi:
                    g[0] = g[-1] = 0.5
                ok = ~np.isnan(q)
                m = mean(a, b)
                if ok.sum() >= 0.8 * len(q) and not np.isnan(m):
                    season.append(m - (q[ok] * g[ok]).sum() / g[ok].sum())
            if len(season) >= 2:
                level -= float(np.mean(season))
        now = mean(e - n + 1, e)
        one = mean(e - 2 * n + 1, e - n)
        five = mean(e - 6 * n + 1, e - 5 * n)
        first = max(0, e + 1 - 31 * n)
        first += (e + 1 - first) % n
        old = np.nan
        while first + n <= e + 1 - n and np.isnan(old):
            old, years = mean(first, first + n - 1), (e + 1 - n - first) / n
            first += n
        if np.isnan([level, now, one, five, old]).any():
            return None
        middle = (self.k0 + e - (w - 1) / 2 + 0.5) * self.step
        goal = (T + 1) * 12 + (12 - self.step / 2 if self.sum == "last" else 6)
        ten = mean(max(0, e + 1 - 10 * n), e)
        ys = [self.year(y, x) for y in range((self.k0 + e) // n - 31, (self.k0 + e) // n + 1)]
        d = np.abs(np.diff(ys))
        d = d[~np.isnan(d)]
        if len(d) < 4 or not d.mean() > 0:
            return None
        return dict(L=level, p1=now - one, p5=(now - five) / 5, pU=(now - old) / years, d=(goal - middle) / 12, gap=ten - level if self.kind in ("rate", "plain") else 0.0, s=float(d.mean()), now=now, ten=ten)

    def usual(self):
        ys = np.array([self.year(y) for y in range(self.k0 // self.n, (self.k0 + len(self.x)) // self.n + 1)])
        d = np.abs(np.diff(ys))
        return float(np.nanmean(d)), int((~np.isnan(ys)).sum())


def features(q):
    return np.array([q["p1"] * q["d"], q["p5"] * q["d"], q["pU"] * q["d"], q["gap"]]) / q["s"]


def rivals(q):
    return dict(stay=q["L"], last=q["L"] + q["p1"] * q["d"], half=q["L"] + q["p1"] * q["d"] / 2, usual=q["L"] + q["pU"] * q["d"])


def ridge(X, z, toward, cases):
    if len(z) == 0:
        return toward.copy()
    P = np.diag(cases * np.maximum((X ** 2).mean(0), 1e-9))
    return np.linalg.solve(X.T @ X + P, X.T @ z + P @ toward)


def rows(lines, first=1950, last=STAND):
    out = []
    for l in lines:
        for T in range(first - 1, last + 1):
            q = l.stand(T)
            if q is None:
                continue
            q.update(line=l.id, group=l.group, tier=l.tier, T=T, Y=l.year(T + 1), x=features(q), known=None)
            # the first T at which the year T + 1 is known
            t = T + 1
            while l.known_year(t) < T + 1:
                t += 1
            q["known"] = t
            out.append(q)
    return out


def forecast(rs, arrows=(), lines=None, first=1950, last=STAND):
    """Goes through the years; every row gets the forecasts of all methods and its ranges, from what had ended by then."""
    byid = {l.id: l for l in lines or []}
    start = np.array([1 / 3, 1 / 3, 1 / 3, 0.0])
    years = sorted({r["T"] for r in rs})
    numbers, seen = {}, {}
    at = {(r["line"], r["T"]): r for r in rs}
    for T in years:
        done = [r for r in rs if r["known"] <= T and np.isfinite(r["Y"])]
        X = np.array([r["x"] for r in done]).reshape(-1, 4)
        z = np.clip([(r["Y"] - r["L"]) / r["s"] for r in done], -CUT, CUT)
        all_ = ridge(X, z, start, PULL)
        group = np.array([r["group"] for r in done])
        made = [r for r in done if "luck" in r]
        miss = {g: {m: [abs(r[m] - r["Y"]) / r["s"] for r in made if r["group"] == g] for m in RIVALS} for g in {r["group"] for r in rs}}
        left = [((r["Y"] - r["luck"]) / r["s"], r["group"]) for r in made]
        spread, choice = {}, {}
        for r in (r for r in rs if r["T"] == T):
            g = r["group"]
            if (T, g) not in numbers:
                k = group == g
                numbers[T, g] = ridge(X[k], z[k], all_, PULL) if k.any() else all_
            b = numbers[T, g]
            r.update(rivals(r))
            r["luck"] = r["L"] + r["s"] * float(r["x"] @ b)
            if g not in choice:
                choice[g] = min(RIVALS, key=lambda m: np.mean(miss[g][m])) if len(miss[g]["stay"]) >= 20 else "stay"
                own = [e for e, h in left if h == g]
                e = own if len(own) >= 60 else [e for e, h in left]
                spread[g] = np.quantile(e, [0.10, 0.25, 0.75, 0.90]) if len(e) >= 60 else None
            best = choice[g]
            r["picked"], r["pick"] = r[best], best
            if spread[g] is not None:
                r["range"] = [r["luck"] + r["s"] * q for q in spread[g]]
        # arrows: learned on what part luck had left over
        for to in sorted({a["to"] for a in arrows}):
            r = at.get((to, T))
            mine = [a for a in arrows if a["to"] == to and a["from"] in byid]
            if r is None or not mine:
                continue

            def drive(a, t):
                key = a["from"], a["form"], t
                if key not in seen:
                    q = byid[a["from"]].stand(t)
                    seen[key] = np.nan if q is None else (q["now"] - q["ten"] if a["form"] == "level" else q["p1"])
                return seen[key]

            past = [h for h in rs if h["line"] == to and h["known"] <= T and "luck" in h and np.isfinite(h["Y"])]
            D = np.array([[drive(a, h["T"]) for a in mine] for h in past]).reshape(-1, len(mine))
            here = np.array([drive(a, T) for a in mine])
            size = np.array([np.nanstd(np.append(D[:, i], here[i])) if np.isfinite(D[:, i]).any() else np.nan for i in range(len(mine))])
            ok = np.isfinite(here) & np.isfinite(size) & (size > 0)
            r["caused"] = r["luck"]
            if not ok.any() or len(past) < 8:
                continue
            D, here, sign = np.nan_to_num(D[:, ok] / size[ok]), here[ok] / size[ok], np.array([a["sign"] for a in mine])[ok]
            e = np.clip([(h["Y"] - h["luck"]) / h["s"] for h in past], -CUT, CUT)
            use = np.ones(len(sign), bool)
            while use.any():
                b = np.linalg.solve(D[:, use].T @ D[:, use] + PULL_CAUSE * np.eye(use.sum()), D[:, use].T @ e)
                wrong = b * sign[use] < 0
                if not wrong.any():
                    r["caused"] = r["luck"] + r["s"] * float(here[use] @ b)
                    break
                use[np.where(use)[0][wrong]] = False
    return numbers


def load(folder=None):
    folder = folder or os.path.join(HERE, "data")
    G = json.load(open(os.path.join(HERE, "groups.json")))
    out = {}
    for name in ("matter", "life", "us", "world"):
        for s in json.load(open(os.path.join(folder, name + ".json")))["series"]:
            if len(s["points"]) < 3:
                continue
            group = next(g for start, g in G["rules"] if s["id"].startswith(start))
            out[s["id"]] = Line(s, group)
    for fine, coarse in G["twins"]:
        for i in [i for i in out if i.endswith(fine)]:
            j = i[:-len(fine)] + coarse
            if j in out:
                del out[i if out[j].usual()[1] > out[i].usual()[1] else j]
    return list(out.values())


def scored(rs, lines, first=1980):
    use = {}
    for l in lines:
        usual, years = l.usual()
        if years >= 16:
            use[l.id] = usual
    return [r for r in rs if r["T"] + 1 >= first and np.isfinite(r["Y"]) and r["line"] in use], use


def table(rs, use, methods):
    """Lines x years x methods: misses in usual changes, nan where there is none."""
    ids, years = sorted({r["line"] for r in rs}), sorted({r["T"] + 1 for r in rs})
    A = np.full((len(ids), len(years), len(methods)), np.nan)
    for r in rs:
        A[ids.index(r["line"]), years.index(r["T"] + 1)] = [abs(r[m] - r["Y"]) / use[r["line"]] if m in r else np.nan for m in methods]
    return ids, years, A


def mean_miss(A):
    return np.nanmean(np.nanmean(A, axis=1), axis=0)


def doubt(A, i, j, times=2000, block=3, seed=1):
    """The 90% range of (miss of j) minus (miss of i), years drawn again in blocks."""
    rnd = np.random.default_rng(seed)
    D = A[:, :, j] - A[:, :, i]
    n = D.shape[1]
    ok, val = np.isfinite(D).astype(float), np.nan_to_num(D)
    out = []
    for _ in range(times):
        w = np.bincount((rnd.integers(0, n, n // block + 1)[:, None] + np.arange(block)).ravel()[:n] % n, minlength=n)
        c = ok @ w
        k = c > 0
        out.append(((val @ w)[k] / c[k]).mean())
    return np.quantile(out, [0.05, 0.95])


def locked():
    want = open(os.path.join(HERE, "LOCK")).read().split()
    for name, print_ in zip(want[0::2], want[1::2]):
        got = hashlib.sha256(open(os.path.join(HERE, name), "rb").read()).hexdigest()
        if got != print_:
            sys.exit(f"{name} is not the one that was locked")


def peek(T, leak):
    """All forecasts made with files that end at December T (and, for the planted leak, one step later)."""
    arrows = json.load(open(os.path.join(HERE, "causes.json")))["arrows"]
    ls = load()
    if T < STAND or leak:
        for l in ls:
            l.x = l.x[:max(len(l.cut(T)) + leak, 0)].copy()
            l.late -= leak
        ls = [l for l in ls if len(l.x)]
    rs = rows(ls, last=T)
    forecast(rs, arrows, ls)
    out = {}
    for r in rs:
        out.setdefault(r["T"], {})[r["line"]] = [r.get(m) for m in ("luck", "picked", "caused", "range")]
    return out


def made_up(kind="walk", lines=40, seed=5):
    """Lines whose truth is known: pace = lasting part + luck."""
    rnd = np.random.default_rng(seed)
    out = []
    for i in range(lines):
        lasting, luck = 0.02 + 0.02 * rnd.normal(), 0.02
        x, v = 0.0, []
        for m in range(77 * 12 - 1):
            x += lasting / 12 + luck / np.sqrt(12) * rnd.normal()
            v.append([1950 + m / 12, float(np.exp(x + 0.05 * np.sin(m * np.pi / 6)))])
        out.append(Line(dict(id=f"m{i}", kind="amount", tier="matter", sum="mean", name="", unit="", points=v), "a" if i % 2 else "b"))
    return out


if __name__ == "__main__":
    what = sys.argv[1] if len(sys.argv) > 1 else "try"
    if what == "try":
        ls = made_up()
        rs = rows(ls)
        n = forecast(rs)
        sc, use = scored(rs, ls)
        ms = ["luck", "picked", *RIVALS]
        ids, years, A = table(sc, use, ms)
        print(len(rs), "rows;", dict(zip(ms, mean_miss(A).round(3))), "numbers", n[2026, "a"].round(2))
        inside = [r["range"][0] <= r["Y"] <= r["range"][3] for r in sc if "range" in r]
        print("in the 80 range:", round(100 * np.mean(inside)), "gain over picked", doubt(A, 0, 1, 300).round(4))
    elif what == "run":
        locked()
        import report
        report.run()
    elif what == "peek":
        locked()
        from multiprocessing import Pool
        with Pool(4) as pool:
            full = pool.apply_async(peek, (STAND, 0))
            cut = {T: pool.apply_async(peek, (T, 0)) for T in (1995, 2008, 2019)}
            leak = pool.apply_async(peek, (2008, 1))
            full = full.get()
            same = lambda b, T: b[T].keys() == full[T].keys() and all(full[T][k] == b[T][k] for k in b[T])
            for T, c in cut.items():
                print(T, len(full[T]), "lines, the same to the last digit:", same(c.get(), T))
            print("a leak of one step planted in 2008 is found:", not same(leak.get(), 2008))
