#!/usr/bin/env python3
"""What keeps others from taking the stream a firm, a trade or a person lives on, and how deep that moat is. Reads research/moat/ (every number with its
source) and Jev's judgments (judge_moats.py); writes Assets/Resources/Data/frontier/moats.json. The laws of competition, what shifts the field and what may
become of each: build_field.py.

  python3 Tools/frontier/build_moats.py [--out=DIR] [--print]

THE RULE. The depth of a moat is told in years: how long somebody with plenty of money would need to take the place. Three answers make it, each turned
into years, and the depth is their middle on the scale of doublings (their geometric mean), so that none of them can make a moat alone:
  1. how long it took those who tried, as the gatherer read the evidence (research/moat, "years");
  2. how far a rich newcomer would get, as Jev reads the same evidence without the gatherer's verdict;
  3. what buyers would do if it alone asked a tenth more. A trade may be hard to enter and yet full of firms that are all alike.
For a person at work the first is how long a newcomer needs to learn it, the second how few others could do it (web-judged.json).
From five years on a moat is called deep, below that shallow. Under one year (for a person's work under half a year), or where nothing at all is
found that keeps others out, there is none.
"""
import glob, json, math, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
RESEARCH = os.path.join(HERE, "research", "moat"); DATA = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier")
DEEP, NONE, NONE_WORK = 5.0, 1.0, 0.5
NEWCOMER = [.3, 1.5, 5, 10, 25]      # the five answers to "what would a rich newcomer reach", in years
PRICE = [.5, 3, 10, 25]              # the four answers to "a tenth more", in years
RARE = [.05, 1, 5, 12, 25]           # how few others could do a kind of work (web-judged.json), in years
LIKELY, NAMED = .6, .4               # what counts as a kind: likely as Jev reads it, or half likely and named by the gatherer too


def years(level, scale):
    """A level between two answers lies between their years, on the scale of doublings."""
    i = min(len(scale) - 2, max(0, int(level))); a, b = math.log(scale[i]), math.log(scale[i + 1])
    return math.exp(a + (b - a) * (level - i))


def middle(*of): return math.exp(sum(math.log(max(.05, y)) for y in of) / len(of))


def kinds(named, sure):
    """At most three things that keep others out, the surest first. What the gatherer found and Jev reads too weighs a little more."""
    k = [(sure[x] + (.1 if x in named else 0), x) for x in sure if sure[x] >= LIKELY or x in named and sure[x] >= NAMED]
    return [x for _, x in sorted(k, reverse=True)[:3]]


def word(depth, kinds, none=NONE): return "none" if depth < none or not kinds else "deep" if depth >= DEEP else "shallow"


def marked(text, shares):
    """A share nobody counted gets its sign where a sentence states it, the firm's own or a rival's of the same market: the same number of 100, or
    "half", "two thirds" or "nine of ten" said bare (with "nearly" or "more than" before them they say it themselves). The sign and its number are not
    torn apart at the end of a line."""
    text = re.sub(r"(?<![\d.\u2248\u00a0])(?<!\u2248 )\d+(?:\.\d+)?(?=%| of (?:every )?100\b)", lambda n: "\u2248\u00a0" + n[0] if any(abs(float(n[0]) - 100 * s) < .5 for s in shares) else n[0], text)
    for words, part in (("half of", .5), ("two thirds of", 2 / 3), ("nine of ten", .9), ("nine tenths of", .9)):
        if any(abs(part - s) < .04 for s in shares): text = re.sub(rf"(?<!than )(?<!nearly )(?<!about )(?<!almost )(?<!\u2248 )(?<!\u2248\u00a0)\b{words}\b", "\u2248\u00a0" + words, text)
    return text.replace("\u2248 ", "\u2248\u00a0")


def margin(text):
    """("operating, of UMC") -> how what is kept was counted (work: from the work itself; tax: before tax; net; other), and whose it is where a trade
    has none of its own (for a firm: a remark)."""
    t = text or ""
    for start, kind in (("operating", "work"), ("before interest, tax and wear", "work"), ("before interest and tax", "work"), ("before tax", "tax"), ("net", "net")):
        if t.startswith(start): return kind, re.sub(r"^of ", "", t[len(start):].strip(" ,()")) or None
    return "other", t or None


def load(name): return json.load(open(os.path.join(RESEARCH, name), encoding="utf-8"))


def moats():
    judged = json.load(open(os.path.join(HERE, "moats-judged.json"), encoding="utf-8")); out = []
    for f in sorted(glob.glob(os.path.join(RESEARCH, "moats-*.json"))):
        for r in json.load(open(f, encoding="utf-8"))["rows"]:
            j = judged.get(r["id"])
            if j is None: print("not judged:", r["id"]); continue
            k = kinds(r["kinds"], j["kinds"]) if r["kinds"] != ["none"] or max(j["kinds"].values()) >= .8 else []; d = round(middle(r["years"], years(j["depth"], NEWCOMER), years(j["price"], PRICE)), 1); v = r.get("rivals") or {}; w = r.get("wears") or {}
            m = {"id": r["id"], "word": word(d, k), "years": d, "kinds": k, "says": r["says"]}
            if v.get("who"): m["rivals"] = v["who"]
            if v.get("n") is not None: m["n"] = v["n"]
            if v.get("share") is not None and v.get("shareOf"): m["share"], m["shareOf"], m["shareIs"] = round(v["share"], 3), v["shareOf"], v.get("shareBasis") or ("estimate" if r["basis"] == "measured" else r["basis"])
            if r.get("tried"): m["tried"] = r["tried"]
            if r.get("margin"):
                m["margin"] = [[y, round(x, 3)] for y, x in r["margin"]]; m["keptIs"], whose = margin(r.get("marginIs"))
                if whose: m["keptBy"] = whose
            if w.get("what"): m["by"], m["wears"] = w["by"], w["what"]
            m["wear"], m["price"], m["trend"] = round(j["wear"], 2), round(j["price"], 2), r.get("trend") or 0
            m["basis"], m["source"], m["url"] = r["basis"], r["source"], r.get("url") or ""
            out.append(m)
    loose = {}
    for m in out:
        if m.get("shareIs") in ("estimate", "derived"): loose.setdefault(m["shareOf"], []).append(m["share"])
    for m in out:
        for key in ("says", "tried", "wears"):
            if key in m: m[key] = marked(m[key], loose.get(m.get("shareOf"), []))
    return out


SAME = {"hormuz": "strait-of-hormuz", "saudi-oil": "saudi-aramco"}      # gates of web.json that are things of the chain under another name


def work(things):
    """Kinds of work, and the gates that are firms or states. One that is a thing of the chain itself has the thing's moat, not a second one."""
    of = {m["id"]: m for m in things}; judged = json.load(open(os.path.join(HERE, "moats-judged.json"), encoding="utf-8")); rare = {w["id"]: w["rare"] for w in json.load(open(os.path.join(DATA, "web.json"), encoding="utf-8"))["work"]}; out = []
    for p in load("laws.json")["people"]:
        if p["id"] not in rare: print("no such work:", p["id"]); continue
        t = of.get(SAME.get(p["id"], p["id"]))
        if t: out.append({**{k: t[k] for k in ("word", "years", "kinds", "says", "by", "wears") if k in t}, "id": p["id"]}); continue
        d = middle(p["years"], years(rare[p["id"]], RARE), years(judged["work/" + p["id"]]["price"], PRICE)); d = round(d, 1 if d >= 1 else 2); k = [x for x in p["kinds"] if x != "none"]
        out.append({"id": p["id"], "word": word(d, k, NONE_WORK), "years": d, "kinds": k if d >= NONE_WORK else [], "says": p["says"],
                    "by": p["wears"]["by"], "wears": p["wears"]["what"]})
    return out


def build():
    things = moats(); return {"moats": things, "work": work(things)}


def main():
    m = build(); out = next((a[6:] for a in sys.argv if a.startswith("--out=")), DATA)
    if "--print" in sys.argv:
        for x in sorted(m["moats"], key=lambda x: x["years"]): print(f"{x['years']:5} {x['word']:8}{x['id']:26}{', '.join(x['kinds']):32} price {x['price']:.1f} wear {x['wear']:.1f}/{x['trend']:+d} {x.get('by', '-')}")
        for x in sorted(m["work"], key=lambda x: x["years"]): print(f"{x['years']:5} {x['word']:8}{x['id']:26}{', '.join(x['kinds']):32} {x['says']}")
    json.dump(m, open(os.path.join(out, "moats.json"), "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    n = [sum(x["word"] == w for x in m["moats"]) for w in ("deep", "shallow", "none")]
    print(len(m["moats"]), "moats:", n[0], "deep,", n[1], "shallow,", n[2], "none;", os.path.getsize(os.path.join(out, "moats.json")) // 1024, "KB")


if __name__ == "__main__": main()
