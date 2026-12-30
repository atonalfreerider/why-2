"""An own list of businesses that would stand in the throats of the streams: checks it, counts its tries, and makes a page of it.

The list lies on one's own computer (~/.why-personal/proposals.json) and nowhere else. The app reads it by itself and shows each as a
gold ring in its stream (key K, "Streams"); without such a file it shows the made-up one, Assets/Resources/Data/graph/sample-proposals.json.

    python3 Tools/graph/proposals.py FILE                 what is wrong with it, and what a hundred such tries came to
    python3 Tools/graph/proposals.py FILE --write         the same, and writes the tries into the file
    python3 Tools/graph/proposals.py FILE --page OUT      a page to read, with nothing in it that comes from elsewhere

One proposal: id, name, line (one sentence), stream (a good of graph.json, without "good:") must stand there; everything else may be missing:
    rank, throat, cannot_make (yesterday, an outsider, a body and a name, a permission), sells, buyer, price, worth, found_by, run_by_swarm,
    holds, killed_by, law, start_cost, cheap_test, doubt, later                                                    text
    face         {tool, says, asks, answers, unit}: what a passing swarm sees; asks and answers are the text of a JSON object
    pushed_by    [{drive: "swarm:poisoned", share: of 100}]
    first_30_days, sources [{name, url}], marks [{name, of100}], neighbours [{name, what, price, url}]: who sells next to it (page only)
    income       {low, middle, high, why}: dollars a month, a year after the start. With a sum the three numbers are written here: of ten tries one brings
                 no more than low, one more than high
    sum          {a: dollars a month of one customer, hours: of the owner for each, cost: share, grows: 0 to 1, word: 0 to 10, pond: how many such customers there are}: what market.py asks
    tries        {year: [nothing, under 1,000 dollars a month, up to 5,000, more], three: the same after three years}, in 100: written here
The file itself may hold `title`, `before` and `after` for the page: [{head, text: [paragraphs], rows: [[cells]]}].
"""
import html
import json
import math
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import flows  # noqa: E402
import market  # noqa: E402
import streams  # noqa: E402

PARTS = (("throat", "The throat"), ("cannot_make", "What no swarm can make for itself"), ("leverage", "Agentic leverage"),
         ("sells", "Sells"), ("buyer", "Buyer"), ("price", "Price"), ("worth", "What it is worth to them"),
         ("found_by", "How swarms find it"), ("run_by_swarm", "What the own swarm does"), ("holds", "What holds it"), ("killed_by", "What kills it"),
         ("doubt", "The best word against it"), ("critique", "Skeptical audit & comparison"),
         ("later", "When swarms carry a purse"), ("law", "Law"), ("start_cost", "To start"))


def checked(book):
    """what is wrong, told by the proposal's place in the list"""
    wrong, seen = [], set()
    graph = {n["id"] for n in json.loads((ROOT / "Assets/Resources/Data/graph/graph.json").read_text(encoding="utf-8"))["nodes"]}
    for k, p in enumerate(book.get("proposals") or [], 1):
        for must in ("id", "name", "line", "stream"):
            if not p.get(must):
                wrong.append(f"number {k} lacks {must}")
        if "good:" + p.get("stream", "") not in graph:
            wrong.append(f"number {k}: no such stream")
        if p.get("id") in seen:
            wrong.append(f"number {k} has the id of one before it")
        seen.add(p.get("id"))
        for d in p.get("pushed_by") or []:
            if d.get("drive") not in graph:
                wrong.append(f"number {k}: no such want or fear")
        if p.get("pushed_by") and abs(sum(d["share"] for d in p["pushed_by"]) - 100) > 1:
            wrong.append(f"number {k}: the shares of what presses do not make 100")
        for s in p.get("sources") or []:
            if not str(s.get("url", "")).startswith("http"):
                wrong.append(f"number {k}: a source without an address")
        i = p.get("income")
        if i and not i["low"] <= i["middle"] <= i["high"]:
            wrong.append(f"number {k}: low, middle and high of the income stand in the wrong order")
        if i and not p.get("sum") and i["middle"] > 0 and ((p.get("tries") or {}).get("year") or [0])[0] >= 50:
            wrong.append(f"number {k}: the middle one earns, though half or more of the tries earn nothing")
    if not book.get("proposals"):
        wrong.append("no list of proposals")
    return wrong


def near(d):
    """two figures are enough for a guess"""
    return 0 if d < 1 else int(round(d, 1 - math.floor(math.log10(d))))


def counted(book):
    S = streams.STREAMS
    for p in book["proposals"]:
        if p.get("sum"):
            rows = market.tries({"id": p["id"], "stream": p["stream"], **p["sum"]}, S)
            a = market.told(rows, 0)
            p["tries"] = {"year": market.dots(a), "three": market.dots(market.told(rows, 1))}
            p["income"] = {**(p.get("income") or {}), "low": near(a["p10"]), "middle": near(a["p50"]), "high": near(a["p90"])}


# ---------------------------------------------------------------------------------------------------------------- the page

STYLE = """:root{color-scheme:light dark;--bg:light-dark(#fff,#07080c);--panel:light-dark(#f2f2f5,#10131b);--ink:light-dark(#14151a,#f1f2f6);--soft:light-dark(#555a66,#a3a9b8);
--rule:light-dark(#d5d7de,#262b38);--mind:light-dark(#2457d6,#5b93ff);--gold:light-dark(#a87310,#ffc65c);--dim:light-dark(#d9dbe2,#2b303d);--some:light-dark(#9aa0ae,#7d8496);--more:light-dark(#cfa759,#b9924a)}
*{box-sizing:border-box;min-width:0}body{margin:0;background:var(--bg);color:var(--ink);font:16.5px/1.55 "Space Grotesk",system-ui,sans-serif}
main{max-width:1080px;margin:auto;padding:30px 18px 90px}h1{font-size:clamp(32px,5vw,50px);line-height:1.06;letter-spacing:-.02em;font-weight:600;margin:0 0 12px;max-width:26ch}
h2{font-size:clamp(23px,3vw,31px);line-height:1.15;margin:64px 0 10px;font-weight:600;max-width:34ch}h3{font-size:15px;margin:20px 0 3px;color:var(--soft);font-weight:600}p{max-width:68ch;margin:0 0 12px}
a{color:inherit;text-underline-offset:3px}small,.soft{color:var(--soft)}table{border-collapse:collapse;width:100%;font-size:15px;margin:14px 0}td,th{text-align:left;vertical-align:top;padding:9px 10px 9px 0;border-bottom:1px solid var(--rule)}
th{color:var(--soft);font-weight:500;font-size:14px}.scroll{overflow-x:auto}.one{border-top:2px solid var(--gold);margin-top:58px;padding-top:16px}.one h2{margin:0 0 6px}.lead{font-size:19px;max-width:62ch}
.two{display:grid;grid-template-columns:minmax(0,1.7fr) minmax(0,1fr);gap:10px 44px}.hundred{display:grid;grid-template-columns:repeat(10,11px);gap:4px;margin:6px 0 8px}.hundred i{width:11px;height:11px;border-radius:2px;background:var(--dim)}
.hundred .b{background:var(--some)}.hundred .c{background:var(--more)}.hundred .d{background:var(--gold)}.pair{display:flex;gap:34px;flex-wrap:wrap}.bar{height:6px;background:var(--dim);border-radius:3px;margin:3px 0 9px}.bar i{display:block;height:6px;border-radius:3px;background:var(--ink)}
.bar .fear{background:none;border:1.5px solid var(--ink)}ol,ul{padding-left:20px;margin:4px 0 12px}li{margin:0 0 5px;max-width:66ch}.strip{display:flex;height:14px;min-width:150px;border-radius:3px;overflow:hidden}.strip i{background:var(--dim)}.strip .b{background:var(--some)}.strip .c{background:var(--more)}.strip .d{background:var(--gold)}
.face{border-left:2px solid var(--mind);padding:2px 0 2px 14px;font-size:14.5px;line-height:1.45}.face p{margin:2px 0 8px}.face dl{display:grid;grid-template-columns:auto minmax(0,1fr);gap:1px 12px;margin:0 0 8px}.face dt{color:var(--soft)}.face dd{margin:0;overflow-wrap:anywhere}
@media(max-width:760px){.two{grid-template-columns:minmax(0,1fr)}}@media print{.one{break-inside:avoid-page}body{font-size:12.5px}}"""


def page(book):
    e = lambda s: html.escape(str(s))
    names = {n["id"]: n for n in json.loads((ROOT / "Assets/Resources/Data/graph/graph.json").read_text(encoding="utf-8"))["nodes"]}
    money = lambda d: "$" + format(round(d), ",")
    out = [f"<!DOCTYPE html><html lang=en><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>{e(book.get('title', 'Proposals'))}</title><style>{STYLE}</style><main>",
           f"<h1>{e(book.get('title', 'Proposals'))}</h1>"]
    anchor = lambda head: "c-" + "-".join("".join(c if c.isalnum() else " " for c in head.lower()).split())
    heads = [[s["head"] for s in book.get(k) or [] if s.get("head")] for k in ("before", "after")]
    if sum(map(len, heads)) > 3:
        way = [(anchor(h), h) for h in heads[0]] + [("c-list", "The proposals")] + [(anchor(h), h) for h in heads[1]]
        out.append("<p class=soft>" + " · ".join(f"<a href='#{a}'>{e(h)}</a>" for a, h in way) + "</p>")

    def parts(some):
        for s in some or []:
            if s.get("head"):
                out.append(f"<h2 id='{anchor(s['head'])}'>{e(s['head'])}</h2>")
            out.extend(f"<p>{e(t)}</p>" for t in s.get("text", []))
            if s.get("rows"):
                head, *rest = s["rows"]
                out.append("<div class=scroll><table><tr>" + "".join(f"<th>{e(c)}</th>" for c in head) + "</tr>" + "".join("<tr>" + "".join(f"<td>{e(c)}</td>" for c in r) + "</tr>" for r in rest) + "</table></div>")
            if s.get("links"):
                out.append("<p class=soft>" + " · ".join(f"<a href='{e(u)}'>{e(n)}</a>" for n, u in s["links"]) + "</p>")

    strip = lambda t: "<span class=strip>" + "".join(f"<i class='{c}' style='flex:{v}'></i>" for c, v in zip(("a", "b", "c", "d"), t)) + "</span>"
    dots = lambda t: "<div class=hundred>" + "".join(f"<i class='{c}'></i>" * v for c, v in zip(("a", "b", "c", "d"), t)) + "</div><small>" + ", ".join(f"{v} {w}" for v, w in zip(t, ("nothing", "a little", "some", "a living"))) + "</small>"
    def words(v):
        # lists and objects inside an answer in words, not in brackets; an empty one says so
        if isinstance(v, list):
            return ", ".join(words(x) for x in v) or "none"
        if isinstance(v, dict):
            return ", ".join(f"{k.replace('_', ' ')} {words(x)}" for k, x in v.items()) or "none"
        return v if isinstance(v, str) else {True: "yes", False: "no", None: "none"}[v] if v is None or isinstance(v, bool) else str(v)

    def fields(head, text):
        if not text:
            return ""
        try:
            some = json.loads(text)
        except ValueError:
            some = {"": text}
        some = some if isinstance(some, dict) else {"": text}
        return f"<small>{head}</small><dl>" + "".join(f"<dt>{e(k.replace('_', ' '))}</dt><dd>{e(words(v))}</dd>" for k, v in some.items()) + "</dl>"

    parts(book.get("before"))
    authors = sorted({p.get("author") for p in book["proposals"] if p.get("author")})
    if len(authors) > 1:
        out.append("<h2 id='c-compare'>Side-by-side record by author</h2><div class=scroll><table><tr><th>Author</th><th>Proposals</th><th>Median of 1-yr mid</th><th>Median of 1-yr p90</th><th>Avg share reaching $5,000+/mo (yr 1)</th><th>Avg share reaching $5,000+/mo (yr 3)</th></tr>")
        for a in authors:
            mine = [p for p in book["proposals"] if p.get("author") == a]
            mids = sorted((p.get("income") or {}).get("middle", 0) for p in mine)
            highs = sorted((p.get("income") or {}).get("high", 0) for p in mine)
            y1_live = sum(((p.get("tries") or {}).get("year") or [0, 0, 0, 0])[3] for p in mine) / max(1, len(mine))
            y3_live = sum(((p.get("tries") or {}).get("three") or [0, 0, 0, 0])[3] for p in mine) / max(1, len(mine))
            out.append(f"<tr><td><b>{e(a)}</b></td><td>{len(mine)}</td><td>{money(mids[len(mids)//2])}</td><td>{money(highs[len(highs)//2])}</td><td>{y1_live:.1f} of 100</td><td>{y3_live:.1f} of 100</td></tr>")
        out.append("</table></div>")
    out.append("<h2 id='c-list'>The proposals</h2><div class=scroll><table><tr><th></th><th>Proposal</th><th>Author / Mode</th><th>Stream</th><th>Price</th><th>Of 100 such tries, after a year</th></tr>")
    ranked = sorted(book["proposals"], key=lambda p: p.get("rank", 99))
    for p in ranked:
        t = (p.get("tries") or {}).get("year")
        tag = " · ".join(x for x in (p.get("author"), p.get("mode")) if x)
        out.append(f"<tr><td>{p.get('rank', '')}</td><td><a href='#{e(p['id'])}'><b>{e(p['name'])}</b></a><br><small>{e(p['line'])}</small></td><td><small>{e(tag)}</small></td><td>{e(names['good:' + p['stream']]['name'])}</td><td>{e(p.get('price', ''))}</td><td>{strip(t) if t else ''}</td></tr>")
    out.append("</table></div><p class=soft>Grey: nothing, then under $1,000 a month. Gold: up to $5,000, then more.</p>")
    for p in ranked:
        badge = " · ".join(x for x in (p.get("author"), p.get("mode")) if x)
        out.append(f"<section class=one id='{e(p['id'])}'><h2>{p.get('rank', '')}. {e(p['name'])}</h2>" + (f"<p class=soft>{e(badge)}</p>" if badge else "") + f"<p class=lead>{e(p['line'])}</p><div class=two><div>")
        for key, head in PARTS:
            if p.get(key):
                out.append(f"<h3>{head}</h3><p>{e(p[key])}</p>")
        out.append("</div><div>")
        good = names["good:" + p["stream"]]
        t, small = flows.taken(p["stream"]), []
        if t["read"]:
            small.append(f"{t['read']} small sellers with a measured income: the one in the middle took {money(t['middle'])} in 30 days." if t["read"] > 1 else f"One small seller with a measured income: {money(t['most'])} in 30 days.")
        if t["makers"] >= 10:
            small.append(f"In the largest shop of small tools {t['makers']} makers have a tool here that ten people used; the one in the middle had {t['users']} users in 30 days.")
        out.append(f"<h3>Its stream</h3><p>{e(good['name'])}<br><small>{e(good['says'])} Room left, judged: ≈ {round(100 * good['room'])} of 100. {' '.join(small) or 'Nobody found who is seen to earn here.'}</small></p>")
        if p.get("pushed_by"):
            out.append("<h3>What presses there</h3>")
            for d in p["pushed_by"]:
                n = names[d["drive"]]
                out.append(f"<small>{e(n['name'])}, a {'fear' if n['side'] < 0 else 'want'}: ≈ {round(d['share'])} of 100</small><div class=bar><i class='{'fear' if n['side'] < 0 else ''}' style='width:{d['share']}%'></i></div>")
        i = p.get("income")
        if i:
            out.append(f"<h3>A month, a year after the start</h3><p>≈ {money(i['middle'])}, between {money(i['low'])} and {money(i['high'])}" + (". One try in ten brings more." if p.get("sum") else "") + (f"<br><small>{e(i['why'])}</small>" if i.get("why") else "") + "</p>")
        t = p.get("tries")
        if t:
            out.append(f"<h3>Of 100 such tries</h3><div class=pair><div><small>After a year</small>{dots(t['year'])}</div><div><small>After three years</small>{dots(t['three'])}</div></div>")
        n = p.get("face")
        if n and n.get("tool"):
            out.append(f"<h3>What another swarm sees</h3><div class=face><b>{e(n['tool'])}</b><p>{e(n.get('says', ''))}</p>{fields('asks', n.get('asks'))}{fields('hears', n.get('answers'))}<small>{e(n.get('unit', ''))}</small></div>")
        if p.get("cheap_test"):
            out.append(f"<h3>The cheap test first</h3><p>{e(p['cheap_test'])}</p>")
        if p.get("first_30_days"):
            out.append("<h3>First 30 days</h3><ol>" + "".join(f"<li>{e(x)}</li>" for x in p["first_30_days"]) + "</ol>")
        out.append("</div></div>")
        if p.get("neighbours"):
            out.append("<h3>Who sells next to it</h3><p class=soft>" + " · ".join((f"<a href='{e(b['url'])}'>{e(b['name'])}</a>" if str(b.get("url", "")).startswith("http") else e(b["name"])) + (f", {e(b['what'])}" if b.get("what") else "") + (f": {e(b['price'])}" if b.get("price") else "") for b in p["neighbours"]) + "</p>")
        if p.get("sources"):
            out.append("<p class=soft>Sources: " + " · ".join(f"<a href='{e(s['url'])}'>{e(s.get('name') or 'Source')}</a>" for s in p["sources"]) + "</p>")
        out.append("</section>")
    parts(book.get("after"))
    return "\n".join(out) + "</main></html>\n"


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    file = pathlib.Path(sys.argv[1]).expanduser()
    book = json.loads(file.read_text(encoding="utf-8"))
    wrong = checked(book)
    print("\n".join(wrong) if wrong else f"{len(book['proposals'])} proposals, nothing wrong")
    if any("lacks" in w or "no such stream" in w or "no list" in w for w in wrong):
        sys.exit(1)
    counted(book)
    for p in book["proposals"]:
        if p.get("tries"):
            print(f"{p.get('rank', ''):>3} {p['stream']:11} after a year {p['tries']['year']}, after three {p['tries']['three']}")
    if "--write" in sys.argv:
        file.write_text(json.dumps(book, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    if "--page" in sys.argv:
        pathlib.Path(sys.argv[sys.argv.index("--page") + 1]).expanduser().write_text(page(book), encoding="utf-8")
    sys.exit(1 if wrong else 0)
