"""ParlGov (parliaments and governments): the share of the votes of those who governed, election by election. No licence is stated: extract in the cache."""
import csv
import json
import pathlib

import requests

URL = "https://parlgov.fly.dev/data-csv/"
RAW = pathlib.Path.home() / ".cache/why2-laws/raw/elections"
OUT = RAW / "extract.json"


def table(name):
    path = RAW / f"data_{name}.csv"
    if not path.exists():
        RAW.mkdir(parents=True, exist_ok=True)
        path.write_bytes(requests.get(URL + f"data_{name}", timeout=200).content)
    with path.open(encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f))


if __name__ == "__main__":
    land = {c["id"]: c["name_short"] for c in table("country")}
    none = {p["id"] for p in table("party") if p["name_short"] == "none" or p["name_english"].lower() == "no party affiliation"}
    share = {(r["election_id"], r["party_id"]): float(r["vote_share"]) for r in table("election_result") if r["vote_share"]}
    under = {}                                                                               # a joint list such as CDU+CSU: its members carry the votes
    for r in table("election_result"):
        if r["alliance_id"] and r["vote_share"]:
            under.setdefault(r["alliance_id"], []).append(float(r["vote_share"]))
    for r in table("election_result"):
        if not r["vote_share"] and r["id"] in under:
            share[r["election_id"], r["party_id"]] = sum(under[r["id"]])
    elections = sorted((e for e in table("election") if e["type_id"] == "13"), key=lambda e: (e["date"], e["id"]))     # national parliaments only
    members = {}
    for m in table("cabinet_party"):
        members.setdefault(m["cabinet_id"], set()).add(m["party_id"])
    cabinets = [c for c in table("cabinet") if c["caretaker"] != "True"]
    last, earlier, items, out = {}, [], [], dict(first=0, no_cabinet=0, unknown=0)
    for e in elections:
        here, before = e["country_id"], last.get(e["country_id"])
        last[here] = e
        if before is None:
            out["first"] += 1
            continue
        had = [c for c in cabinets if c["country_id"] == here and c["start_date"] < e["date"]]
        parties = members.get(max(had, key=lambda c: c["start_date"])["id"], set()) - none if had else set()
        if not parties:
            out["no_cabinet"] += 1
            continue
        if not all((x["id"], p) in share for x in (e, before) for p in parties):
            out["unknown"] += 1
            continue
        now, then = (sum(share[x["id"], p] for p in parties) for x in (e, before))
        if e["date"] >= "1950" and earlier:
            usual = [s for d, s in earlier if d < e["date"]]
            items.append(dict(name=f"{land[here]} {e['date']}", truth=round(now, 2), last=round(then, 2), usual=round(sum(usual) / len(usual), 2)))
        earlier.append((e["date"], now))
    OUT.write_text(json.dumps(items, separators=(",", ":")), encoding="utf-8")
    print(len(items), "elections from 1950;", "left out of all years:", out)
