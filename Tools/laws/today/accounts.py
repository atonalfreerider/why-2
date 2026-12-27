"""What large firms will sell and keep: which law may speak (PLAN.md, B1 and B2), tried on firms with five billion dollars of sales and more.

    python3 Tools/laws/today/accounts.py      misses of the laws, how many truths the ranges held; writes accounts.json

fade            next year's growth = middle of all firms + r x (own last growth - middle), r learned from all firms (clock case `firms`)
pace-of-all     the middle growth of all firms in the last three years
look-alikes     the middle of what the 300 firm-years did that were most alike in size and last growth (for margins: size, margin now, mean of three years)
three-year-mean the mean margin of the last three years
Only what was over by the clock is used. Amounts are thousands of dollars, margins operating income in cents of a dollar of sales. Banks and Berkshire print no
operating income: for them the same laws are tried on net income (column `net`).
Operating margins of firms that keep something: not the level of the 300, but the change they made from where they stood (Margins.near).
"""
import json
import math
import pathlib
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
CLOCK = HERE.parent / "clock"
sys.path[:0] = [str(CLOCK), str(CLOCK / "cases")]
import _accounts                                                                             # noqa: E402
import fits                                                                                  # noqa: E402

ALIKE, AHEADS, LARGE, FROM = 300, (1, 3), math.log(5e6), 2014


class Panel:
    """rows[ahead]: year, two or three features, what came, what each law said."""
    scales, laws, plain = (), (), "stays"

    def near(self, a, features, before=9999):
        """What came of the 300 firm-years most like this one, among those that were over by the year `before`: 10th, 50th and 90th of 100."""
        t = self.rows[a]
        t = t[t[:, 0] + a <= before]
        k = len(self.scales)
        d = (((t[:, 1:1 + k] - np.array(features)) / np.array(self.scales)) ** 2).sum(1)
        return np.quantile(t[np.argsort(d)[:ALIKE], 1 + k], (0.1, 0.5, 0.9))

    def alone(self, a, features):
        """Of 100 large firm-years since 2014, how many had their 300 nearer than this one? Above 95 there is hardly a firm in the past to learn from."""
        t, k = self.rows[a], len(self.scales)
        def far(x):
            return float(np.sort((((t[:, 1:1 + k] - np.array(x)) / np.array(self.scales)) ** 2).sum(1))[ALIKE])
        if not hasattr(self, "usual"):
            self.usual = {}
        if a not in self.usual:
            big = t[(t[:, 1] >= LARGE) & (t[:, 0] >= FROM)]
            self.usual[a] = np.sort([far(r[1:1 + k]) for r in big[np.random.default_rng(3).permutation(len(big))[:500]]])
        return round(100 * float(np.searchsorted(self.usual[a], far(features)) / len(self.usual[a])))

    def trial(self, a, most=2500, cap=60.0):
        t, k = self.rows[a], len(self.scales)
        big = t[(t[:, 1] >= LARGE) & (t[:, 0] >= FROM)]
        if len(big) > most:
            big = big[np.random.default_rng(3).permutation(len(big))[:most]]
        said = np.array([self.near(a, r[1:1 + k], before=r[0]) for r in big])
        true = big[:, 1 + k]
        miss = {"look-alikes": np.abs(true - said[:, 1]), **{law: np.abs(true - big[:, 2 + k + n]) for n, law in enumerate(self.laws)}}
        miss = {law: float(np.minimum(v, cap).mean()) for law, v in miss.items()}
        best = min(miss, key=miss.get)
        return dict(rows=len(big), plain=self.plain, won=best if miss[best] <= 0.97 * miss[self.plain] else self.plain,
                    miss={law: round(v, 4) for law, v in miss.items()}, of_plain={law: round(v / miss[self.plain], 3) for law, v in miss.items()},
                    held=round(float(((true >= said[:, 0]) & (true <= said[:, 2])).mean()), 3))


class Sales(Panel):
    scales, laws = (1.5, 0.15), ("stays", "last-pace", "pace-of-all", "fade")

    def __init__(self):
        _, self.sales = _accounts.drawn()
        growth = {}
        for f, v in self.sales.items():
            for y, x in v.items():
                if y - 1 in v:
                    growth.setdefault(y, {})[f] = math.log(x / v[y - 1])
        years = sorted(growth)
        middle = {y: float(np.median([g for s in years if y - 2 <= s <= y for g in growth[s].values()])) for y in years}
        own, then, self.learned = [], [], {}
        for y in years:                                                                      # as in ../clock/cases/firms.py
            for f, g in growth[y].items():
                if f in growth.get(y - 1, {}):
                    own.append(growth[y - 1][f] - middle[y - 1])
                    then.append(g - middle[y - 1])
            self.learned[y] = middle[y], fits.straight(own, then)[1] if own else 0.0
        rows = {a: [] for a in AHEADS}
        for f, v in self.sales.items():
            for y, x in v.items():
                if y - 1 in v:
                    last, (m, r) = math.log(x / v[y - 1]), self.learned[y]
                    for a in AHEADS:
                        if y + a in v:
                            rows[a].append((y, math.log(x), last, math.log(v[y + a] / x), 0.0, a * last, a * m, sum(m + r ** h * (last - m) for h in range(1, a + 1))))
        self.rows = {a: np.array(v) for a, v in rows.items()}

    def after_leaps(self, least=0.3):
        """What became of large firms whose sales had grown by more than `least` in a year: the middle growth in the next year and over three years."""
        out = {}
        for a, t in self.rows.items():
            u = t[(t[:, 1] >= LARGE) & (t[:, 2] >= math.log(1 + least)) & (t[:, 0] >= 2010)]
            out[str(a)] = dict(firms=len(u), middle=round(float(np.expm1(np.median(u[:, 3]))), 3), tenth_and_ninetieth=[round(float(np.expm1(q)), 3) for q in np.quantile(u[:, 3], (0.1, 0.9))],
                               shrank=round(float((u[:, 3] < 0).mean()), 3), leapt_again=round(float((u[:, 3] >= a * math.log(1 + least)).mean()), 3))
        return out


class Margins(Panel):
    scales, laws = (1.5, 6.0, 6.0), ("stays", "three-year-mean", "fade")

    def __init__(self, sales, column="op"):
        self.moves = column == "op"
        op = _accounts.read(column)
        cents = {f: {y: 100 * op[f][y] / x for y, x in v.items() if y in op.get(f, {})} for f, v in sales.items()}
        years = sorted({y for v in cents.values() for y in v})
        middle, keep, own, then = {y: float(np.median([v[y] for v in cents.values() if y in v])) for y in years}, {}, [], []
        for y in years:                                                                      # as in ../clock/cases/margins.py
            for v in cents.values():
                if y in v and y - 1 in v:
                    own.append(v[y - 1] - middle[y - 1])
                    then.append(v[y] - middle[y - 1])
            keep[y] = fits.straight(own, then)[1] if own else 1.0
        rows = {a: [] for a in AHEADS}
        for f, v in cents.items():
            for y, x in v.items():
                three = [v[z] for z in (y - 2, y - 1, y) if z in v]
                if len(three) == 3 and sales[f][y] >= 1e6:                                   # a billion and more: small firms lose many times their sales
                    for a in AHEADS:
                        if y + a in v:
                            rows[a].append((y, math.log(sales[f][y]), x, sum(three) / 3, v[y + a], x, sum(three) / 3, middle[y] + keep[y] ** a * (x - middle[y])))
        self.rows = {a: np.array(v) for a, v in rows.items()}

    def near(self, a, features, before=9999):
        """Operating income of a firm that keeps something: its own margin, and what the margins of its 300 did from there on. Read as levels, the 300 most like a firm that keeps
        60 cents keep 48, because few keep more, and the law would let it fall by 12 for no other reason. For who loses money, and for net income: the levels, as for sales."""
        t = self.rows[a]
        t = t[t[:, 0] + a <= before]
        i = np.argsort((((t[:, 1:4] - np.array(features)) / np.array(self.scales)) ** 2).sum(1))[:ALIKE]
        return np.quantile(features[1] + t[i, 4] - t[i, 2] if self.moves and features[1] >= 0 else t[i, 4], (0.1, 0.5, 0.9))

    def by_height(self, a=3, before_all=9999):
        """The same trial, told apart by how much a firm keeps."""
        t = self.rows[a]
        big = t[(t[:, 1] >= LARGE) & (t[:, 0] >= FROM)]
        out = {}
        for name, lo, hi in (("loses", -1e9, 0), ("0 to 20", 0, 20), ("20 to 35", 20, 35), ("35 to 50", 35, 50), ("50 and more", 50, 1e9)):
            v = big[(big[:, 2] >= lo) & (big[:, 2] < hi)]
            v = v[np.random.default_rng(3).permutation(len(v))[:400]]
            said = np.array([self.near(a, r[1:4], before=r[0]) for r in v])
            far, stays = np.minimum(np.abs(v[:, 4] - said[:, 1]), 60).mean(), np.minimum(np.abs(v[:, 4] - v[:, 2]), 60).mean()
            out[name] = dict(firms=len(v), of_stays=round(float(far / stays), 3), held=round(float(((v[:, 4] >= said[:, 0]) & (v[:, 4] <= said[:, 2])).mean()), 3))
        return out


if __name__ == "__main__":
    s = Sales()
    m = Margins(s.sales)
    out = dict(sales={str(a): s.trial(a, cap=9) for a in AHEADS}, margins={str(a): m.trial(a) for a in AHEADS},
               margins_after_three_years_by_height=m.by_height(), margins_of_net_income={str(a): Margins(s.sales, "net").trial(a) for a in AHEADS}, after_a_leap_of_30_in_100=s.after_leaps(),
               learned={str(y): dict(middle=round(v[0], 4), r=round(v[1], 3)) for y, v in s.learned.items() if y >= 2022})
    (HERE / "accounts.json").write_text(json.dumps(out, indent=1) + "\n", encoding="utf-8")
    print(json.dumps(out, indent=1))
