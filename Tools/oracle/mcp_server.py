"""Official MCP v2 Server for the why-2 Probabilistic Cause-Effect Oracle.

Supports BOTH:
  - stdio transport (`python3 -m Tools.oracle.mcp_server --transport stdio`)
  - Streamable HTTP transport (`python3 -m Tools.oracle.mcp_server --transport streamable-http`,
    and also mounted at `/mcp` inside the FastAPI REST server).

Tool descriptions follow Docs/theory/THEORY-5.md §7: plain, concise, factual,
and explicit about inputs, outputs, latency, and empirical accuracy/limits.
"""
from __future__ import annotations

import argparse
import json
import os
from typing import Any

from mcp.server.mcpserver import MCPServer
from mcp.server.transport_security import TransportSecuritySettings

from .benchmark import BenchmarkEngine
from .decisions import DualModelDecisionEngine
from .discovery import build_llms_txt
from .engine import Why2Oracle, get_oracle
from .markets import PredictionMarketBiasEngine
from .security import SecurityController
from .story_shield import StoryShieldSignalEngine


def create_mcp_server(
    oracle: Why2Oracle | None = None,
    decision_engine: DualModelDecisionEngine | None = None,
    market_engine: PredictionMarketBiasEngine | None = None,
    security_controller: SecurityController | None = None,
    benchmark_engine: BenchmarkEngine | None = None,
    story_shield_engine: StoryShieldSignalEngine | None = None,
) -> MCPServer:
    """Construct the CausalityIndex MCPServer with all atomic tools, MOBIUS+Jev HITL, markets, Story-Shield, benchmarks, and resources."""
    eng = oracle if oracle is not None else get_oracle()
    decisions = decision_engine if decision_engine is not None else DualModelDecisionEngine(base_url=eng.base_url)
    markets = market_engine if market_engine is not None else PredictionMarketBiasEngine(oracle=eng)
    sec = security_controller if security_controller is not None else SecurityController()
    bench = benchmark_engine if benchmark_engine is not None else BenchmarkEngine(oracle=eng, market_engine=markets)
    shield = story_shield_engine if story_shield_engine is not None else StoryShieldSignalEngine(oracle=eng, decision_engine=decisions)

    mcp = MCPServer(
        name="why2-oracle",
        title="why-2 Probabilistic Cause-Effect Oracle",
        version="1.1.0",
        description=(
            "Deterministic empirical causality, executable laws, calibrated base-rate forecasts, "
            "MOBIUS-1 + TypeSafe Jev HITL classification, Kalshi/Polymarket cognitive-bias debiasing, "
            "and supply-chain counterfactual oracle with SHA-256 pre-registered track record."
        ),
        instructions=(
            "Use `list_catalog` if you do not know an exact ID. Inspect `epistemic_status`, "
            "`calibration.beats_naive`, and `calibration.known_blindspots` on every response. "
            "Never treat `structural_only` or `heuristic_approx` responses as calibrated forecasts."
        ),
        website_url=eng.base_url,
    )

    @mcp.tool(
        name="forecast_series",
        description=(
            "Return calibrated p10/p50/p90 forecast intervals, empirical 80% coverage, naive baseline "
            "comparison (`beats_naive`), and provenance for any of 600+ series and SHA-256-locked "
            "questions (months H1-2027, year-ahead, multi-horizon predict, swarms-2027, register 2026-12). "
            "Latency <5ms. Backtested error 0.86-0.91x naive; 75-85% empirical capture on 80% intervals."
        ),
    )
    def forecast_series(series_id: str, horizon: str | None = None) -> dict[str, Any]:
        return eng.forecast_series(series_id=series_id, horizon=horizon).model_dump()

    @mcp.tool(
        name="evaluate_law",
        description=(
            "Execute one of 291 real Python empirical law equations from Tools/laws/eras/*.py across "
            "18 eras (physics to AI). Returns computed value, parameter schema, epistemic grade "
            "(law|rule|model|conjecture|fell), and measured empirical check miss. Omit `params` to run "
            "the book's empirical check case. Explicitly flags all 10 refuted (`fell`) hypotheses. Latency <5ms."
        ),
    )
    def evaluate_law(law_id: str, params: dict[str, Any] | None = None) -> dict[str, Any]:
        return eng.evaluate_law(law_id=law_id, params=params).model_dump()

    @mcp.tool(
        name="entity_outlook",
        description=(
            "Return SHA-256-locked survival and financial/macro growth forecasts for 44 large firms, "
            "29 states, and 83 leaders/CEOs/richest individuals (today.json, said.json, plus separately "
            "tagged expert_predictions.json). Leader election-calendar rule cuts error to 0.91x naive "
            "(0.83x in democracies); 300-peer firm analog matching cuts sales/margin error to 0.90-0.93x. Latency <5ms."
        ),
    )
    def entity_outlook(entity_id: str) -> dict[str, Any]:
        return eng.entity_outlook(entity_id=entity_id).model_dump()

    @mcp.tool(
        name="causal_dependencies",
        description=(
            "Traverse typed upstream/downstream support links ('cannot do without') in graph.json "
            "(1,038 nodes, 3,084 links) and return exact 'Without it' collapse counts. "
            "STRUCTURAL ONLY (`beats_naive=false`): link traversal alone predicted past shock direction "
            "only 53/100 (coin flip; THEORY-5.md §4). Use for mechanism mapping, not shock direction. Latency <10ms."
        ),
    )
    def causal_dependencies(
        node_id: str,
        depth: int = 2,
        direction: str = "both",
    ) -> dict[str, Any]:
        return eng.causal_dependencies(node_id=node_id, depth=depth, direction=direction).model_dump()

    @mcp.tool(
        name="supply_halt_impact",
        description=(
            "Simulate 36-month shortage propagation, stock draw-down, and substitution when a supply-chain "
            "node (e.g. 'tsmc', 'asml', 'oil') or region ('Taiwan', 'CHN', 'hormuz') halts, combining "
            "chain.json, future.json macro tail odds, and trade gates. Optional `custom_graph` overlay supported. "
            "Directional harm-vs-no-harm 18/21 (vs 15/21 cost-share), but magnitude median miss (4.7 pts) "
            "ties naive cost-share (`beats_naive=false` for magnitude; read sizes as ≈ qualitative bands). Latency ~20ms."
        ),
    )
    def supply_halt_impact(
        node_or_region: str,
        duration_months: int = 36,
        custom_graph: dict[str, Any] | None = None,
    ) -> dict[str, Any]:
        return eng.supply_halt_impact(
            node_or_region=node_or_region,
            duration_months=duration_months,
            custom_graph=custom_graph,
        ).model_dump()

    @mcp.tool(
        name="upcoming_catalysts",
        description=(
            "Query the locked 78-event H1 2027 fixed calendar of regulatory deadlines, earnings, and "
            "elections from months.json (optionally including register 2026-12 closing dates), filtered "
            "by ISO `start_date`, `end_date`, and `domain` keyword. Returns certainty level, primary "
            "sources, and linked forecast probabilities. Latency <5ms."
        ),
    )
    def upcoming_catalysts(
        start_date: str | None = None,
        end_date: str | None = None,
        domain: str | None = None,
        include_register: bool = False,
    ) -> dict[str, Any]:
        return eng.upcoming_catalysts(
            start_date=start_date,
            end_date=end_date,
            domain=domain,
            include_register=include_register,
        ).model_dump()

    @mcp.tool(
        name="track_record",
        description=(
            "Verify all 7 cryptographic SHA-256 forecast LOCK manifests live and return the complete "
            "out-of-sample backtest scorecard, including both proven edges and documented failures "
            "(53/100 graph shocks, 4.7-pt stop magnitude tie, 0 LLM reader lift). Latency <10ms."
        ),
    )
    def track_record() -> dict[str, Any]:
        return eng.track_record(reverify_locks=True).model_dump()

    @mcp.tool(
        name="list_catalog",
        description=(
            "Search valid IDs across all series, 291 executable laws, firms, states, leaders, "
            "supply-chain nodes/regions, and catalyst groups. Pass `query` substring to filter."
        ),
    )
    def list_catalog(query: str | None = None, limit: int = 25) -> dict[str, Any]:
        return eng.catalog(query=query, limit=limit)

    @mcp.tool(
        name="evaluate_code_mutation_gate",
        description=(
            "Evaluate Arm A (unguarded merge) vs Arm B (Zero-Trust contained) counterfactual risk for "
            "an autonomous coding-agent mutation. Explicitly tagged `epistemic_status='heuristic_approx'` "
            "(`beats_naive=false`) because dollar/MTTR multipliers are not yet calibrated on incident logs."
        ),
    )
    def evaluate_code_mutation_gate(
        category: str,
        blast_radius_nodes: int,
        total_repo_nodes: int,
        touches_critical_chokepoint: bool,
        p_safe: float,
        agent_steps: int = 8,
        monthly_revenue_at_risk_usd: float = 250_000.0,
    ) -> dict[str, Any]:
        return eng.evaluate_code_mutation_gate(
            category=category,
            blast_radius_nodes=blast_radius_nodes,
            total_repo_nodes=total_repo_nodes,
            touches_critical_chokepoint=touches_critical_chokepoint,
            p_safe=p_safe,
            agent_steps=agent_steps,
            monthly_revenue_at_risk_usd=monthly_revenue_at_risk_usd,
        ).model_dump()

    @mcp.tool(
        name="classify_with_ensemble",
        description=(
            "Run TypeSafe Jev + open-weight MOBIUS-1 (/v1/decisions) dual-model System-One classification "
            "with pinned confidence thresholds (default 0.78) and automatic Human-in-the-Loop (HITL) "
            "escalation on disagreement or low confidence. Supports choice/noul/score + MOBIUS extensions "
            "(extract/span/verify/relation/box/track). Falls back honestly to heuristic_approx when offline."
        ),
    )
    def classify_with_ensemble(
        state: Any,
        questions: dict[str, dict[str, Any]],
        mode: str = "ensemble",
        min_confidence: float | None = None,
        max_divergence: float | None = None,
        domain: str = "general",
    ) -> dict[str, Any]:
        return decisions.classify(
            state=state,
            questions=questions,
            mode=mode,
            min_confidence=min_confidence,
            max_divergence=max_divergence,
            domain=domain,
        ).model_dump()

    @mcp.tool(
        name="list_hitl_queue",
        description=(
            "List pending or resolved Human-in-the-Loop (HITL) refinement items escalated by the "
            "TypeSafe Jev + MOBIUS-1 decision ensemble."
        ),
    )
    def list_hitl_queue(status: str = "pending", domain: str | None = None, limit: int = 50) -> dict[str, Any]:
        return decisions.list_hitl_queue(status=status, domain=domain, limit=limit)

    @mcp.tool(
        name="resolve_hitl_item",
        description=(
            "Submit a verified human ground-truth label for an escalated HITL queue item, updating "
            "per-question calibration priors, optional confidence thresholds, and Jev-vs-MOBIUS accuracy."
        ),
    )
    def resolve_hitl_item(
        item_id: str,
        human_label: Any,
        reviewer: str = "operator",
        notes: str = "",
        updated_confidence_threshold: float | None = None,
    ) -> dict[str, Any]:
        return decisions.resolve_hitl_item(
            item_id=item_id,
            human_label=human_label,
            reviewer=reviewer,
            notes=notes,
            updated_confidence_threshold=updated_confidence_threshold,
        )

    @mcp.tool(
        name="list_prediction_markets",
        description=(
            "List tracked Kalshi and Polymarket contracts alongside their why-2 cognitive-bias-debiased "
            "probabilities (≈), dominant behavioral bias laws, and 80% uncertainty bands. Filter by venue, domain, or query."
        ),
    )
    def list_prediction_markets(
        venue: str | None = None,
        domain: str | None = None,
        query: str | None = None,
        limit: int = 25,
    ) -> dict[str, Any]:
        return markets.list_markets(venue=venue, domain=domain, query=query, limit=limit).model_dump()

    @mcp.tool(
        name="analyze_market_bias",
        description=(
            "Decompose any Kalshi or Polymarket contract price across why-2's executable cognitive-bias "
            "laws (`tail-overweight`, `present-bias`, `in-group-bias`, `confirmation-filter`, "
            "`availability-bias`, `status-quo-inertia`, `overconfidence-gap`) grounded in arXiv:2602.19520 "
            "and arXiv:2609.12878. Pass `partisan_trader_skew` in [-1,+1] to debias political predisposition. "
            "Composite shift tagged heuristic_approx (≈) until out-of-sample settlement."
        ),
    )
    def analyze_market_bias(
        title: str,
        raw_yes_prob: float,
        venue: str = "polymarket",
        domain: str | None = None,
        days_to_resolution: float = 60.0,
        volume_usd: float = 500_000.0,
        partisan_trader_skew: float = 0.0,
        salience_override: str | None = None,
        incumbent_is_yes: bool | None = None,
    ) -> dict[str, Any]:
        return markets.debias_contract(
            title=title,
            raw_yes_prob=raw_yes_prob,
            venue=venue,
            domain=domain,
            days_to_resolution=days_to_resolution,
            volume_usd=volume_usd,
            partisan_trader_skew=partisan_trader_skew,
            salience_override=salience_override,
            incumbent_is_yes=incumbent_is_yes,
        ).model_dump()

    @mcp.tool(
        name="security_status",
        description=(
            "Return live non-sensitive telemetry for why-2's agentic DDoS hardening, OWASP AISVS "
            "prompt-injection filter, SHA-256 Proof-of-Work challenge, and zero-token agentic mousetrap."
        ),
    )
    def security_status() -> dict[str, Any]:
        return sec.telemetry()

    # ------------------------------------------------------------------ Verifiable MCP Resources
    @mcp.resource(
        "why2://llms.txt",
        name="why2_llms_txt",
        title="why-2 Oracle Capability Catalog",
        description="Concise machine-readable capability, schema, calibration, and pricing catalog.",
        mime_type="text/plain",
    )
    def resource_llms_txt() -> str:
        return build_llms_txt(eng)

    @mcp.resource(
        "why2://track-record",
        name="why2_track_record",
        title="why-2 Cryptographic Track Record",
        description="Live SHA-256 lock verification and honest backtest scorecard.",
        mime_type="application/json",
    )
    def resource_track_record() -> str:
        return json.dumps(eng.track_record(reverify_locks=True).model_dump(), indent=2)

    @mcp.resource(
        "why2://register/2026-12",
        name="why2_register_2026_12",
        title="Locked Forecast Register 2026-12",
        description="106 SHA-256 pre-registered questions locked 22 December 2026.",
        mime_type="application/json",
    )
    def resource_register() -> str:
        return json.dumps(eng.store.register_2026_12, indent=2)

    @mcp.resource(
        "why2://laws/index",
        name="why2_laws_index",
        title="Index of 291 Executable Empirical Laws",
        description="List of all 291 laws with era, grade, equation, and empirical check miss.",
        mime_type="application/json",
    )
    def resource_laws_index() -> str:
        items = [
            {
                "id": lw["id"],
                "name": lw.get("name"),
                "era": lw.get("era"),
                "grade": lw.get("grade"),
                "equation": lw.get("line"),
                "miss_percent": eng.store.law_results.get("laws", {}).get(lw["id"], {}).get("miss_percent"),
            }
            for lw in eng.store.laws_data.get("laws", [])
        ]
        return json.dumps({"count": len(items), "laws": items}, indent=2)

    @mcp.tool(
        name="benchmark_leaderboard",
        description=(
            "Return the unified 6-suite predictive benchmark comparing raw Kalshi & Polymarket pre-resolution "
            "odds vs CausalityIndex Story-Shield debiasing (Brier, Log-Loss, ECE, contract-clustered 95% bootstrap CI), "
            "39 historical clocks, technical/macro series, 21 supply-chain stops, CEO promise keep-rates, "
            "and live SHA-256 pre-registered forward arena. Reports misses first."
        ),
    )
    def benchmark_leaderboard() -> dict[str, Any]:
        return bench.get_leaderboard_envelope().model_dump()

    @mcp.tool(
        name="discount_ceo_claim",
        description=(
            "Separate directional operational signal from motivational Story-Shield optimism on a CEO, founder, "
            "or analyst claim using empirical keep-rates & lags (promises.json: chip 10/15 +1mo, lab 6/15 +2mo, "
            "tesla 6/15 +6.5mo, scale 7/15 +11mo) and 59 graded forecasters / anti-signals (forecasters.json)."
        ),
    )
    def discount_ceo_claim(
        speaker: str,
        claim_text: str,
        sector: str | None = None,
        stated_horizon_months: float | None = None,
        stated_prob: float = 0.80,
        incentive_context: str | None = None,
        skin_in_game: float = 0.70,
    ) -> dict[str, Any]:
        return shield.discount_ceo_claim(
            speaker=speaker,
            claim_text=claim_text,
            sector=sector,
            stated_horizon_months=stated_horizon_months,
            stated_prob=stated_prob,
            incentive_context=incentive_context,
            skin_in_game=skin_in_game,
        ).model_dump()

    @mcp.tool(
        name="list_speaker_ledger",
        description=(
            "List empirical CEO promise keep-rates by sector and 59 graded forecasters/anti-signals "
            "(e.g. huang=good, superforecasters=good, iea-sun=poor/too-late anti-signal, musk/amodei/dalio/wef=poor/too-early)."
        ),
    )
    def list_speaker_ledger(grade: str | None = None, only_anti_signals: bool = False) -> dict[str, Any]:
        return shield.list_speaker_ledger(grade=grade, only_anti_signals=only_anti_signals)

    @mcp.tool(
        name="ingest_transcript_signals",
        description=(
            "Extract falsifiable forward claims from a podcast/interview transcript (raw text or Apify Dataset/Actor "
            "when APIFY_API_TOKEN is configured) and apply Story-Shield CEO optimism & anti-signal discounts."
        ),
    )
    def ingest_transcript_signals(
        speaker: str,
        transcript_text: str | None = None,
        apify_dataset_id: str | None = None,
        podcast_or_event: str = "",
        sector: str | None = None,
    ) -> dict[str, Any]:
        if transcript_text:
            return shield.extract_claims_from_transcript(
                transcript_text=transcript_text,
                speaker=speaker,
                podcast_or_event=podcast_or_event,
                sector=sector,
                persist=False,
            )
        return shield.ingest_from_apify(
            speaker=speaker,
            dataset_id=apify_dataset_id,
            podcast_or_event=podcast_or_event,
            sector=sector,
            persist=False,
        )

    @mcp.resource(
        "why2://markets/bias-snapshot",
        name="why2_markets_bias_snapshot",
        title="Kalshi & Polymarket Cognitive-Bias Snapshot",
        description="Tracked Kalshi & Polymarket contracts with why-2 cognitive-bias debiasing.",
        mime_type="application/json",
    )
    def resource_markets_snapshot() -> str:
        return json.dumps(markets.list_markets(limit=30).model_dump(), indent=2)

    @mcp.resource(
        "why2://benchmark/leaderboard",
        name="why2_benchmark_leaderboard",
        title="Public Predictive Benchmark Leaderboard",
        description="Reproducible 6-suite Brier/Log-Loss/ECE benchmark comparing why-2 against Kalshi, Polymarket, and naive baselines.",
        mime_type="application/json",
    )
    def resource_benchmark_leaderboard() -> str:
        return json.dumps(bench.get_leaderboard_envelope().model_dump(), indent=2)

    return mcp


def build_streamable_http_app(
    mcp_server: MCPServer,
    streamable_http_path: str = "/",
    stateless: bool = True,
) -> Any:
    """Build Starlette Streamable HTTP ASGI app suitable for standalone or FastAPI mounting."""
    return mcp_server.streamable_http_app(
        streamable_http_path=streamable_http_path,
        json_response=True,
        stateless_http=stateless,
        transport_security=TransportSecuritySettings(enable_dns_rebinding_protection=False),
        host="0.0.0.0",
    )


def main() -> None:
    ap = argparse.ArgumentParser(description="Run the why-2 Probabilistic Cause-Effect MCP Server.")
    ap.add_argument(
        "--transport",
        choices=("stdio", "streamable-http"),
        default=os.environ.get("WHY_ORACLE_MCP_TRANSPORT", "stdio"),
    )
    ap.add_argument("--host", default=os.environ.get("WHY_ORACLE_HOST", "0.0.0.0"))
    ap.add_argument("--port", type=int, default=int(os.environ.get("WHY_ORACLE_MCP_PORT", "8001")))
    ap.add_argument("--base-url", default=os.environ.get("WHY_ORACLE_BASE_URL", "http://localhost:8000"))
    args = ap.parse_args()

    oracle = Why2Oracle(base_url=args.base_url)
    mcp_server = create_mcp_server(oracle)
    if args.transport == "stdio":
        mcp_server.run(transport="stdio")
    else:
        import uvicorn

        app = build_streamable_http_app(mcp_server, streamable_http_path="/mcp", stateless=True)
        uvicorn.run(app, host=args.host, port=args.port)


if __name__ == "__main__":
    main()
