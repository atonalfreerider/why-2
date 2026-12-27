"""Does a model that reads know more than the numbers? Plan: PLAN.md (locked). Judgments come from Jev, everything else from this code.

    python3 Tools/laws/reads/ask.py ask firms|states|leaders [--first N]     asks Jev, keeps the answers in the cache (each case once)
    python3 Tools/laws/reads/ask.py score                                    scores what is there, writes reads.json
    python3 Tools/laws/reads/ask.py try                                      made-up cases, no Jev, to see that the scoring does what it says

The cases lie outside the repository, one file for each test: ~/.cache/why2-laws/reads/<test>.json, a list of
    {"id": ..., "text": ..., "came": {"grew": 1, "there": null}, "numbers": {"size": 12.3, ...}}      null: not known, left out for that outcome
"""
import concurrent.futures
import json
import os
import pathlib
import sys
import time

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
CASES = pathlib.Path(os.environ.get("WHY_READS", pathlib.Path.home() / ".cache" / "why2-laws" / "reads"))
sys.path.insert(0, str(HERE.parents[1]))


def noul(text, yes, no):
    return {"type": "noul", "instructions": text, "criteria": {"true": yes, "false": no}}


ASKED = {
    "firms": {
        "hard_to_copy": noul("Would a rich newcomer need more than five years to offer what this firm offers?",
                             "The firm holds something slow to build: patents, permits, rare skill, a network, land, long approvals.",
                             "Others with money could offer much the same within a few years."),
        "few_sellers": noul("Do this firm's customers have only a few sellers to choose from?", "The text names a handful of rivals or none.", "The text speaks of many rivals or of a scattered trade."),
        "must_buy_again": noul("Do this firm's customers have to go on buying from it year after year?", "Subscriptions, supplies that are used up, long contracts, upkeep, rents.", "Single sales, projects, things bought once."),
        "few_buyers": noul("Do a few customers bring most of this firm's sales?", "The text says that one or a few customers stand for a large part of the sales.", "The sales are spread over many customers."),
        "trade_grows": noul("Is the market that this firm sells to growing fast?", "The text describes a young or quickly growing demand.", "The market is ripe, flat or shrinking."),
        "being_replaced": noul("Is what this firm sells being replaced by something newer?", "The text describes customers who move to another kind of product or channel.", "Nothing in the text points to a replacement."),
        "in_trouble": noul("Is this firm in trouble?", "The text speaks of losses, debts that weigh, closures, sales of parts, doubt about going on.", "The text describes a firm that runs normally."),
        "one_bet": noul("Does this firm's future hang on a single product or project?", "One drug, one mine, one contract, one product.", "Several products, places or customers carry it."),
        "tell": noul("Can one tell from this text which firm it is?", "The text names products, places or facts that only one firm has.", "Many firms could be meant."),
    },
    "states": {
        "one_good": noul("Does this country live mainly from selling one raw material?", "Oil, gas, one metal or one crop brings most of what it earns abroad.", "Its earnings come from many things, or from making and services."),
        "opening": noul("Is the government opening the economy or mending its rules?", "The text describes reforms under way: selling state firms, freeing prices, courting investors, balancing the budget.", "No reforms are described, or they have stalled or been turned back."),
        "fighting": noul("Is there war or armed unrest in this country?", "The text describes fighting, insurgents or its fresh aftermath.", "The country is at peace inside and at its borders."),
        "debts": noul("Does the country owe more than it can carry?", "The text speaks of debt relief, default, arrears or rescue loans.", "No such trouble is described."),
        "makes_things": noul("Does the country earn its living by making things or services that others buy?", "Factories, electronics, software, tourism, finance for customers abroad.", "Mostly farming for itself, raw materials or aid."),
        "aid": noul("Does the country depend on aid or on money sent home by its people abroad?", "The text says that aid or money sent home carries a large part of the economy.", "It lives from its own work."),
        "boom": noul("Has the economy been growing fast just before this was written?", "The text gives high growth in the years just before.", "Growth was slow, or the economy shrank."),
        "stolen": noul("Does the text complain of corruption or weak courts?", "Corruption, weak institutions or poor rule of law are named as a brake.", "Nothing of the kind is named."),
        "tell": noul("Can one tell from this text which country it is?", "The text holds facts that only one country has.", "Several countries could be meant."),
    },
    "leaders": {
        "firm_hold": noul("Does this leader have a firm hold on power?", "Long in office, no strong rivals, a rule that lets the leader stay.", "New, weak, or in an office that must be won again soon."),
        "must_go_soon": noul("Do the rules of the office make this leader leave within two years?", "A term or a limit ends soon.", "Nothing in the rules ends the time in office soon."),
        "people_angry": noul("Do the people have a reason to want this leader gone?", "Incomes have been falling, or the leader took power by force.", "Incomes have been rising and the leader came by the rules."),
        "body_fails": noul("Is the leader's age likely to end the time in office within two years?", "The leader is very old.", "The leader is young or in middle age."),
    },
}
DIRECT = {
    "firms": {"grew": noul("Over the next five years, will this firm's sales grow more than those of most other firms of its kind and size?", "Its sales will grow faster than those of the middle firm.", "Its sales will grow more slowly than those of the middle firm, or fall."),
              "there": noul("Ten years after this text, will this firm still stand on its own and publish its accounts?", "It is still there under its own management.", "It has been bought, merged, closed or taken off the market.")},
    "states": {"faster": noul("Over the next ten years, will income for each head grow faster in this country than in the middle country of the world?", "It grows faster than in most countries.", "It grows more slowly than in most countries, or falls.")},
    "leaders": {"stays": noul("Will this leader still be in office two years after this moment?", "The leader is still in office two years later.", "The leader has left the office by then, for whatever reason.")},
}


def cache(test):
    return CASES / f"{test}-answers.json"


def ask(test, first=None):
    from jev import available, call_jev
    if not available():
        sys.exit("No credential for Jev on this machine.")
    cases = json.loads((CASES / f"{test}.json").read_text())[:first]
    f = cache(test)
    have = json.loads(f.read_text()) if f.exists() else {}
    questions = {**ASKED[test], **{f"direct_{k}": q for k, q in DIRECT[test].items()}}
    todo = [c for c in cases if str(c["id"]) not in have]

    def one(c):
        for wait in (0, 3, 10, 30):
            time.sleep(wait)
            try:
                a = call_jev({"text": c["text"]}, questions)
                return str(c["id"]), {k: v for k, v in a.items()}
            except RuntimeError as e:
                last = str(e)
        return str(c["id"]), {"failed": last[:200]}                          # a failed call is a failure, never an answer

    with concurrent.futures.ThreadPoolExecutor(8) as pool:
        for n, (i, a) in enumerate(pool.map(one, todo), 1):
            if "failed" not in a:
                have[i] = a
            else:
                print("failed:", i, a["failed"])
            if n % 50 == 0 or n == len(todo):
                f.write_text(json.dumps(have))
                print(f"{test}: {n} of {len(todo)}")
    f.write_text(json.dumps(have))


def chance(answer):
    """The probability of yes out of an answer of Jev, whatever its wrapping."""
    if isinstance(answer, (int, float)):
        return float(answer)
    for k in ("probability", "noul", "value", "p", "true"):
        if isinstance(answer.get(k), (int, float)) and not isinstance(answer.get(k), bool):
            return float(answer[k])
    p = answer.get("probabilities") or {}
    for k in ("true", "yes", True):
        if k in p:
            return float(p[k])
    raise ValueError(f"cannot read {str(answer)[:120]}")


# ---------------------------------------------------------------- scoring

def curve(X, y, brake=1.0, rounds=30):
    """A logistic curve with a small brake on every weight but the first (Newton's way)."""
    X = np.column_stack([np.ones(len(X)), X])
    w, L = np.zeros(X.shape[1]), np.eye(X.shape[1]) * brake
    L[0, 0] = 1e-9
    for _ in range(rounds):
        p = 1 / (1 + np.exp(-np.clip(X @ w, -30, 30)))
        H = (X.T * (p * (1 - p))) @ X + L
        step = np.linalg.solve(H, X.T @ (p - y) + L @ w)
        w -= step
        if np.abs(step).max() < 1e-8:
            break
    return w


def tenfold(X, y, seed=2712):
    order = np.random.default_rng(seed).permutation(len(y))
    out = np.zeros(len(y))
    for k in range(10):
        test = order[k::10]
        train = np.setdiff1d(order, test)
        if X is None:
            out[test] = y[train].mean()
            continue
        m, s = X[train].mean(0), X[train].std(0) + 1e-9
        w = curve((X[train] - m) / s, y[train])
        out[test] = 1 / (1 + np.exp(-np.clip(w[0] + ((X[test] - m) / s) @ w[1:], -30, 30)))
    return out


def judge(numbers, reading, direct, y, draws=2000):
    both = np.column_stack([numbers, reading])
    said = {"half": tenfold(None, y), "numbers": tenfold(numbers, y), "reading": tenfold(reading, y), "both": tenfold(both, y), "asked": direct}
    miss = {k: (p - y) ** 2 for k, p in said.items()}
    rng = np.random.default_rng(1)
    at = rng.integers(0, len(y), (draws, len(y)))
    out = {}
    for k, m in miss.items():
        ratio = m[at].mean(1) / miss["numbers"][at].mean(1)
        up, down = said[k][y == 1], said[k][y == 0]
        auc = float((up[:, None] > down[None, :]).mean() + 0.5 * (up[:, None] == down[None, :]).mean())
        out[k] = dict(miss=float(m.mean()), ratio=float(m.mean() / miss["numbers"].mean()), low=float(np.quantile(ratio, .1)), high=float(np.quantile(ratio, .9)),
                      better=float((ratio < 1).mean()), order=auc)
    return out


def table(name, r, n, share):
    print(f"\n{name}: {n} cases, {share:.0%} yes")
    for k, v in r.items():
        print(f"    {k:8} miss {v['miss']:.4f}   against the numbers {v['ratio']:.3f} (80 of 100: {v['low']:.3f} to {v['high']:.3f})   better in {v['better']:.0%} of draws   puts the right one first in {v['order']:.0%}")


def score():
    out = {}
    for test in ASKED:
        f = CASES / f"{test}.json"
        if not f.exists() or not cache(test).exists():
            print(test, "is not there yet")
            continue
        cases, answers = json.loads(f.read_text()), json.loads(cache(test).read_text())
        for came in DIRECT[test]:
            for which in ("all", "cannot tell"):
                rows = [c for c in cases if str(c["id"]) in answers and c["came"].get(came) is not None]
                if which == "cannot tell":
                    if "tell" not in ASKED[test]:
                        continue
                    rows = [c for c in rows if chance(answers[str(c["id"])]["tell"]) < 0.5]
                if len(rows) < 60:
                    print(test, came, which, "too few:", len(rows))
                    continue
                keys = sorted(rows[0]["numbers"])
                N = np.array([[float(c["numbers"][k]) for k in keys] for c in rows])
                small = [k for k in ASKED[test] if k != "tell"]
                R = np.array([[chance(answers[str(c["id"])][k]) for k in small] for c in rows])
                D = np.array([chance(answers[str(c["id"])][f"direct_{came}"]) for c in rows])
                y = np.array([float(c["came"][came]) for c in rows])
                r = judge(N, R, D, y)
                table(f"{test} / {came} ({which})", r, len(y), y.mean())
                w = curve((np.column_stack([N, R]) - np.column_stack([N, R]).mean(0)) / (np.column_stack([N, R]).std(0) + 1e-9), y)[1:]
                out[f"{test}/{came}/{which}"] = dict(cases=len(y), yes=float(y.mean()), ways=r, weights=dict(zip(keys + small, map(float, w))))
    if out:
        ok = lambda k: out.get(k, {}).get("ways", {}).get("both", {})
        adds = lambda k: ok(k).get("ratio", 9) <= 0.97 and ok(k).get("better", 0) >= 0.9
        verdict = {"Q7": (adds("firms/grew/all") and ok("firms/there/all").get("ratio", 9) <= 1) or (adds("firms/there/all") and ok("firms/grew/all").get("ratio", 9) <= 1),
                   "Q8": adds("states/faster/all"), "Q9": adds("leaders/stays/all"),
                   "Q10": sum(out.get(k, {}).get("ways", {}).get("asked", {}).get("ratio", 9) < 1 for k in ("firms/grew/all", "firms/there/all", "states/faster/all", "leaders/stays/all")) >= 2}
        print("\n", verdict)
        (HERE / "reads.json").write_text(json.dumps(dict(verdict=verdict, tests=out), indent=1), encoding="utf-8")


def made_up():
    rng = np.random.default_rng(4)
    n = 400
    a, b, c = rng.normal(0, 1, (3, n))
    y = (rng.random(n) < 1 / (1 + np.exp(-(0.8 * a + 0.8 * b)))).astype(float)
    table("made up: the reading holds something the numbers do not", judge(a[:, None], np.column_stack([b, c]), 1 / (1 + np.exp(-b)), y), n, y.mean())
    y = (rng.random(n) < 1 / (1 + np.exp(-0.8 * a))).astype(float)
    table("made up: the reading holds nothing", judge(a[:, None], np.column_stack([b, c]), 1 / (1 + np.exp(-b)), y), n, y.mean())


if __name__ == "__main__":
    what = sys.argv[1] if len(sys.argv) > 1 else "score"
    if what == "ask":
        ask(sys.argv[2], int(sys.argv[sys.argv.index("--first") + 1]) if "--first" in sys.argv else None)
    elif what == "try":
        made_up()
    else:
        score()
