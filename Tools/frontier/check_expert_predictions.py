#!/usr/bin/env python3
"""Validates Assets/Resources/Data/frontier/expert_predictions.json against why-2's graph.json and future.json."""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PRED_PATH = ROOT / "Assets" / "Resources" / "Data" / "frontier" / "expert_predictions.json"
GRAPH_PATH = ROOT / "Assets" / "Resources" / "Data" / "graph" / "graph.json"
FUTURE_PATH = ROOT / "Assets" / "Resources" / "Data" / "frontier" / "future.json"


def main():
    preds = json.loads(PRED_PATH.read_text(encoding="utf-8"))
    graph = json.loads(GRAPH_PATH.read_text(encoding="utf-8"))
    future = json.loads(FUTURE_PATH.read_text(encoding="utf-8"))

    law_ids = {n["id"] for n in graph["nodes"] if n.get("kind") == "law"}
    event_ids = {e["id"] for e in future["events"]}

    errors = []
    items = preds.get("predictions") or []
    if len(items) < 8:
        errors.append(f"Expected >= 8 expert prediction domains, found {len(items)}")

    seen_ids = set()
    total_laws = 0
    total_sources = 0
    for p in items:
        pid = p.get("id")
        if not pid or pid in seen_ids:
            errors.append(f"Duplicate or missing prediction id: {pid}")
        seen_ids.add(pid)
        for k in ("consensus_prob_2027", "consensus_prob_2029"):
            v = p.get(k)
            if not isinstance(v, (int, float)) or not (0.0 <= v <= 1.0):
                errors.append(f"{pid}: invalid probability {k}={v}")
        laws = p.get("linked_why2_laws") or []
        if not laws:
            errors.append(f"{pid}: no linked_why2_laws")
        for lid in laws:
            if lid not in law_ids:
                errors.append(f"{pid}: unknown law id '{lid}' not in graph.json")
            total_laws += 1
        for eid in p.get("linked_future_events") or []:
            if eid not in event_ids:
                errors.append(f"{pid}: unknown future.json event id '{eid}'")
        srcs = p.get("named_expert_sources") or []
        if len(srcs) < 2:
            errors.append(f"{pid}: needs >= 2 named expert sources")
        total_sources += len(srcs)

    if errors:
        print("FAILED expert_predictions.json validation:")
        for e in errors:
            print("  -", e)
        sys.exit(1)

    print(
        f"OK expert_predictions.json: {len(items)} domains, {total_laws} validated why-2 law links, "
        f"{total_sources} named expert citations, 0 broken refs."
    )


if __name__ == "__main__":
    main()
