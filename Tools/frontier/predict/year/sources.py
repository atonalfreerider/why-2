"""Writes SOURCES.md: every line of the test with its newest value, its publisher and the terms. The tables themselves stay out of the public repository (.gitignore); the fetch_*.py beside this file make them again.

    python3 sources.py
"""
import hashlib, json, os

HERE = os.path.dirname(os.path.abspath(__file__))
OPEN = ("cc by", "cc0", "public domain", "public filings", "free")


def open_to_all(s):
    """May the values themselves be printed in a public place? Only where the publisher says so."""
    t = (s.get("licence") or "").lower()
    return any(o in t for o in OPEN) and "no open licence" not in t and "no licence" not in t


def main():
    out = ["# What the test was made from", "", "Fetched on 22 December 2026 by the `fetch_*.py` in this folder, from the publishers named here; nothing behind a login. Two readers compared samples of every file with the sources. The tables themselves are not in the repository. "
           "Where a publisher names no open licence (marked *), only our own forecasts and a link are published, not the values.", ""]
    for n, title in (("matter", "Matter"), ("life", "Life"), ("us", "Mind: the United States"), ("world", "Mind: the world, firms, thinking machines")):
        p = os.path.join(HERE, "data", n + ".json")
        d = json.load(open(p))
        out += [f"## {title}", "", f"{len(d['series'])} lines. sha256 of `data/{n}.json`: `{hashlib.sha256(open(p, 'rb').read()).hexdigest()}`", "", "| Line | From | Newest | Publisher | Terms |", "| --- | --- | --- | --- | --- |"]
        out += [f"| {s['name']} ({s['unit']}) | {int(s['points'][0][0])} | {s['newest']}: {s['points'][-1][1]:g} | [{s['source'].replace('|', '/')}]({s['url']}) | {(s.get('licence') or 'not stated').replace('|', '/')}{'' if open_to_all(s) else ' *'} |" for s in d["series"]] + [""]
    d = json.load(open(os.path.join(HERE, "data", "panel.json")))
    out += ["## Countries by year", "", "| Line | Tier | Countries | Publisher | Terms |", "| --- | --- | --- | --- | --- |"]
    out += [f"| {v['name']} ({v['unit']}) | {v['tier']} | {len(v['values'])} | [{v['source'].replace('|', '/')}]({v['url']}) | {(v.get('licence') or 'not stated').replace('|', '/')} |" for v in d["lines"].values()] + [""]
    d = json.load(open(os.path.join(HERE, "data", "voices.json")))
    seen = {}
    for v in d["voices"]:
        seen.setdefault(v["who"].split(",")[0], (v["url"], v.get("licence") or "not stated", []))[2].append(v["about"])
    out += ["## What the professionals said beforehand", "", "Used only to measure our misses against theirs. *", "", "| Who | Lines | Terms |", "| --- | --- | --- |"]
    out += [f"| [{w}]({u}) | {len(a)} | {t.replace('|', '/')} |" for w, (u, t, a) in seen.items()] + [""]
    open(os.path.join(HERE, "SOURCES.md"), "w", encoding="utf-8").write("\n".join(out))
    print(len(out), "lines written")


if __name__ == "__main__":
    main()
