#!/usr/bin/env python3
"""Market Validation Integration #2: Macro + Catalyst Calendar + Calibrated Base-Rate MCP Brief.

Demonstrates an autonomous quant/research swarm calling `why-2` strictly over
MCP Streamable HTTP (`/mcp`) to synthesize:
  1. Cryptographic SHA-256 track-record verification (`track_record`)
  2. Calibrated base-rate `p10/p50/p90` intervals (`forecast_series`)
  3. Entity outlooks (`entity_outlook`)
  4. Executable physical/economic laws (`evaluate_law`)
  5. Fixed H1 2027 regulatory & macro catalysts (`upcoming_catalysts`)

Applies explicit epistemic abstention: separates signals with `beats_naive == True`
from untested/abstained signals so quant pipelines never confuse heuristics with
calibrated base rates.
"""
from __future__ import annotations

import argparse
import json
import sys
from typing import Any

from fastapi.testclient import TestClient

from ..api import create_app
from ..engine import Why2Oracle, get_oracle

MCP_HEADERS = {
    "Accept": "application/json, text/event-stream",
    "Content-Type": "application/json",
}


def _mcp_call(client: TestClient, req_id: int, tool_name: str, arguments: dict[str, Any]) -> dict[str, Any]:
    resp = client.post(
        "/mcp",
        headers=MCP_HEADERS,
        json={
            "jsonrpc": "2.0",
            "id": req_id,
            "method": "tools/call",
            "params": {"name": tool_name, "arguments": arguments},
        },
    )
    resp.raise_for_status()
    body = resp.json()
    if "error" in body:
        raise RuntimeError(f"MCP error calling {tool_name}: {body['error']}")
    content = body["result"]["content"]
    return json.loads(content[0]["text"])


def run_quant_swarm_brief(
    series_ids: list[str] | None = None,
    entities: list[str] | None = None,
    catalyst_start: str = "2027-01-01",
    catalyst_end: str = "2027-03-31",
    catalyst_domain: str = "AI",
    oracle: Why2Oracle | None = None,
) -> dict[str, Any]:
    """Run an end-to-end MCP Streamable HTTP quant/research swarm briefing."""
    eng = oracle if oracle is not None else get_oracle()
    sids = series_ids or ["metr-50-nov", "matter.air.co2", "state.USA", "x402-organic-usd"]
    ents = entities or ["nvidia", "China"]

    app = create_app(oracle=eng, mount_mcp=True)
    with TestClient(app) as client:
        # 1. Initialize MCP session
        init = client.post(
            "/mcp",
            headers=MCP_HEADERS,
            json={
                "jsonrpc": "2.0",
                "id": 1,
                "method": "initialize",
                "params": {
                    "protocolVersion": "2025-03-26",
                    "capabilities": {},
                    "clientInfo": {"name": "quant-research-swarm", "version": "1.0.0"},
                },
            },
        )
        init.raise_for_status()

        # 2. Verify cryptographic track record first (trust before calling forecasts)
        tr = _mcp_call(client, 2, "track_record", {})
        if not tr["result"]["cryptographic_integrity"]["all_locks_verified"]:
            raise RuntimeError("Aborting quant brief: SHA-256 lock verification failed.")

        # 3. Fetch calibrated base-rate series
        req_id = 10
        high_trust_signals = []
        abstained_or_pending_signals = []
        for sid in sids:
            req_id += 1
            env = _mcp_call(client, req_id, "forecast_series", {"series_id": sid})
            summary = {
                "series_id": sid,
                "name": env["result"].get("name") or env["result"].get("question"),
                "horizon": env["result"].get("horizon") or env["result"].get("target_year"),
                "p10": env["result"].get("p10"),
                "p50": env["result"].get("p50"),
                "p90": env["result"].get("p90"),
                "unit": env["result"].get("unit"),
                "epistemic_status": env["epistemic_status"],
                "beats_naive": env["calibration"]["beats_naive"],
                "interval_80_coverage": env["calibration"]["interval_80_coverage"],
                "visual_url": env["visual_url"],
            }
            if env["calibration"]["beats_naive"] is True:
                high_trust_signals.append(summary)
            else:
                abstained_or_pending_signals.append(summary)

        # 4. Fetch entity outlooks
        entity_briefs = []
        for eid in ents:
            req_id += 1
            env = _mcp_call(client, req_id, "entity_outlook", {"entity_id": eid})
            entity_briefs.append(
                {
                    "entity_id": env["result"]["entity_id"],
                    "name": env["result"]["name"],
                    "entity_type": env["result"]["entity_type"],
                    "beats_naive": env["calibration"]["beats_naive"],
                    "interval_80_coverage": env["calibration"]["interval_80_coverage"],
                    "leadership_survival": env["result"].get("leadership_survival"),
                    "firm_financial_outlook": env["result"].get("firm_financial_outlook"),
                    "state_macro_outlook": env["result"].get("state_macro_outlook"),
                    "visual_url": env["visual_url"],
                }
            )

        # 5. Query fixed catalyst calendar
        req_id += 1
        catalysts = _mcp_call(
            client,
            req_id,
            "upcoming_catalysts",
            {"start_date": catalyst_start, "end_date": catalyst_end, "domain": catalyst_domain},
        )

        # 6. Execute an empirical scaling/cost law as a cross-check
        req_id += 1
        law_eval = _mcp_call(client, req_id, "evaluate_law", {"law_id": "price-of-thought"})

    return {
        "workflow": "quant_swarm_mcp_brief",
        "transport": "mcp_streamable_http",
        "cryptographic_track_record": {
            "all_locks_verified": tr["result"]["cryptographic_integrity"]["all_locks_verified"],
            "register_2026_12_sha256": tr["result"]["cryptographic_integrity"]["register_2026_12_sha256"],
            "visual_url": tr["visual_url"],
        },
        "calibrated_beats_naive_signals": high_trust_signals,
        "abstained_or_unsettled_signals": abstained_or_pending_signals,
        "entity_outlooks": entity_briefs,
        "catalysts": {
            "window": f"{catalyst_start}..{catalyst_end}",
            "domain": catalyst_domain,
            "matched_count": catalysts["result"]["matched_count"],
            "top_events": catalysts["result"]["events"][:10],
            "visual_url": catalysts["visual_url"],
        },
        "law_crosscheck": {
            "law_id": law_eval["result"]["law_id"],
            "grade": law_eval["result"]["grade"],
            "value": law_eval["result"]["value"],
            "empirical_check": law_eval["result"]["empirical_check"],
            "visual_url": law_eval["visual_url"],
        },
    }


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description="Run quant/research swarm MCP integration test")
    ap.add_argument("--start-date", default="2027-01-01")
    ap.add_argument("--end-date", default="2027-03-31")
    ap.add_argument("--domain", default="AI")
    args = ap.parse_args(argv)
    brief = run_quant_swarm_brief(
        catalyst_start=args.start_date,
        catalyst_end=args.end_date,
        catalyst_domain=args.domain,
    )
    print(json.dumps(brief, indent=2, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())
