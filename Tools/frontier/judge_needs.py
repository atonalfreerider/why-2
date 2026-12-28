#!/usr/bin/env python3
"""Which needs did nobody write down? The researchers looked up what each trade needs; what is plain to everyone (hospitals need medicines) they left
out now and then. Jev is asked of every pair of trades that has no link yet, two plain questions: does the one use the other itself, and how much of its
work would stop without it. What it finds is only a list to go through by hand: the rows are written, with a reason for each, into research/chain/added.json,
or, where nearly every trade needs the same (power, water, a phone line, a bank), into research/chain/everyday.json, which takes the size of a need from here.

  python3 Tools/frontier/judge_needs.py [--chain=FILE] [--dry]     asks what was not asked yet, writes Tools/frontier/needs-judged.json, prints the list
"""
import json, os, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [HERE, os.path.join(ROOT, "Tools")]
OUT = os.path.join(HERE, "needs-judged.json"); DATA = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier", "chain.json")
EACH = 40                                                    # so many suppliers in one request: they share the buyer, which is read once
STOPS = ["Its work goes on as before; it hardly notices", "A small part of its work stops, or it becomes a little slower and dearer", "About half of its work stops",
         "Most of its work stops; a few places carry on with makeshifts", "All of its work stops: it cannot be done without this"]


def own(s): return {"type": "noul", "instructions": f"Does `buyer` itself buy or use {s['name'].lower()} (which {s['does']}) in its own daily work?",
                    "criteria": {"true": "Its own people or machines use it or have it in their hands", "false": "Only those who supply it use this, or nobody it has to do with"}}


def stops(s): return {"type": "score", "instructions": f"Suppose nobody in the world could get {s['name'].lower()} (which {s['does']}) any more, and all stocks are used up. How much of the daily work of `buyer` stops?", "criteria": STOPS}


def main():
    chain = json.load(open(next((a[8:] for a in sys.argv if a.startswith("--chain=")), DATA), encoding="utf-8")); N = chain["nodes"]
    done = json.load(open(OUT, encoding="utf-8")) if os.path.exists(OUT) else {}
    kinds = lambda links: {(N[l["from"]]["kindOf"], N[l["to"]]["kindOf"]) for l in links}
    linked = kinds(chain["links"]); written = linked | kinds(chain.get("everyday", []))
    trades = [n for n in N if n["kind"] in ("industry", "good")]
    todo = []
    for b in trades:
        new = [s for s in trades if s is not b and (s["kindOf"], b["kindOf"]) not in linked and f"{s['id']}>{b['id']}" not in done]
        for i in range(0, len(new), EACH): todo.append((b, new[i:i + EACH]))
    print(sum(len(s) for _, s in todo), "pairs to ask in", len(todo), "requests;", len(done), "answered before")
    if "--dry" in sys.argv: return

    import jev
    def ask(job):
        b, some = job
        q = {}
        for k, s in enumerate(some): q[f"own{k}"], q[f"stops{k}"] = own(s), stops(s)
        for wait in (2, 6, 15, None):
            try: a = jev.call_jev({"buyer": {"name": b["name"], "what_it_does": b["does"]}}, q); break
            except RuntimeError:
                if wait is None: raise
                time.sleep(wait)
        return {f"{s['id']}>{b['id']}": [round(a[f"own{k}"]["noul"], 3), round(a[f"stops{k}"]["score"], 3)] for k, s in enumerate(some)}

    failed = []
    def save(): jev.save(OUT, done, ensure_ascii=False, indent=0, sort_keys=True)
    for r in jev.ask_each(ask, todo, 16, lambda j: f"{j[0]['id']} ({len(j[1])} suppliers from {j[1][0]['id']} on)", failed): done.update(r); save()
    save()
    name = {n["id"]: n for n in N}
    found = sorted(((o * s, k, o, s) for k, (o, s) in done.items() if o >= .7 and s >= 1.8), reverse=True)
    for w, k, o, s in found:
        a, b = k.split(">")
        if a in name and b in name and (name[a]["kindOf"], name[b]["kindOf"]) not in written: print(f"{b:22} needs {a:22} uses it itself {o:.2f}   stops {s:.2f}")
    jev.stop_if_failed(failed, len(todo), OUT)       # after the list, which goes only through answers that are there


if __name__ == "__main__": main()
