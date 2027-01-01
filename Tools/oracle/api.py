"""FastAPI OpenAPI 3.1 REST API + Discovery Surface + Hardening/Mousetrap + MOBIUS/Jev HITL + Markets + MCP.

Exposes:
  - 6 atomic <50ms query endpoints + /v1/track-record + /v1/catalog
  - MOBIUS-1 + TypeSafe Jev dual-model classification & HITL refinement (/v1/decisions/*)
  - Periodic Kalshi & Polymarket ingestion + causal cognitive-bias debiasing (/v1/markets/*)
  - Agentic DDoS hardening, OWASP AISVS prompt-injection guard, SHA-256 PoW, /robots.txt,
    zero-token Nepenthes/Iocaine mousetrap tarpit, and /v1/security/status
  - Pre-execution coding-agent risk gate (/v1/risk-gate/code-mutation + /v1/risk-gate/outcomes)
  - Machine-readable discovery: /llms.txt, /llms-full.txt, /.well-known/agent.json, /.well-known/openapi.json
  - Raw ETag-cached JSON/SHA-256 mirrors under /data/*
  - Zero-JS HTML briefing cards under /views/cards/* + static Docs/theory web views under /views/*
  - Mounted MCP v2 Streamable HTTP endpoint at /mcp and /mcp/
  - 3-tier hybrid billing, rate limiting, Stripe Billing Meter hooks, and optional HTTP 402 / x402 burst middleware
"""
from __future__ import annotations

import hashlib
import json
import os
from contextlib import asynccontextmanager
from typing import Any

from fastapi import FastAPI, HTTPException, Query, Request, Response
from fastapi.responses import HTMLResponse, PlainTextResponse
from fastapi.staticfiles import StaticFiles

from .benchmark import BenchmarkEngine
from .billing import BillingAndX402Middleware, BillingConfig, BillingController
from .cards import (
    render_benchmark_card,
    render_catalysts_card,
    render_causal_card,
    render_entity_card,
    render_law_card,
    render_market_card,
    render_series_card,
    render_supply_halt_card,
    render_track_record_card,
)
from .decisions import DecisionModelConfig, DualModelDecisionEngine
from .discovery import build_agent_card, build_llms_full_txt, build_llms_txt
from .engine import Why2Oracle, get_oracle
from .markets import PredictionMarketBiasEngine
from .mcp_server import build_streamable_http_app, create_mcp_server
from .models import (
    CeoDiscountRequest,
    ClassifyEnsembleRequest,
    CodeMutationGateRequest,
    DebiasMarketRequest,
    EvaluateLawRequest,
    ForecastRequest,
    HitlResolveRequest,
    MarketResolutionRequest,
    ResponseEnvelope,
    RiskGateOutcomeRequest,
    SupplyHaltRequest,
    TranscriptIngestRequest,
)
from .security import (
    AgenticHardeningMiddleware,
    SecurityConfig,
    SecurityController,
    render_robots_txt,
)
from .story_shield import StoryShieldSignalEngine


def _etag_response(
    request: Request,
    content: bytes,
    media_type: str,
    cache_control: str = "public, max-age=300",
) -> Response:
    etag = f'"{hashlib.sha256(content).hexdigest()[:20]}"'
    if request.headers.get("if-none-match") == etag:
        return Response(status_code=304, headers={"ETag": etag, "Cache-Control": cache_control})
    return Response(
        content=content,
        media_type=media_type,
        headers={"ETag": etag, "Cache-Control": cache_control},
    )


def create_app(
    oracle: Why2Oracle | None = None,
    billing_controller: BillingController | None = None,
    billing_config: BillingConfig | None = None,
    security_controller: SecurityController | None = None,
    security_config: SecurityConfig | None = None,
    decision_engine: DualModelDecisionEngine | None = None,
    market_engine: PredictionMarketBiasEngine | None = None,
    benchmark_engine: BenchmarkEngine | None = None,
    story_shield_engine: StoryShieldSignalEngine | None = None,
    mount_mcp: bool = True,
) -> FastAPI:
    """Create the hardened FastAPI application with OpenAPI 3.1, discovery, HITL, markets, Story-Shield, benchmarks, billing, and MCP."""
    eng = oracle if oracle is not None else get_oracle()
    controller = (
        billing_controller
        if billing_controller is not None
        else BillingController(config=billing_config)
    )
    trusted_keys = frozenset(controller.config.api_keys.keys())
    sec_controller = (
        security_controller
        if security_controller is not None
        else SecurityController(
            config=security_config if security_config is not None else SecurityConfig.from_env(trusted_api_keys=trusted_keys)
        )
    )
    decisions = (
        decision_engine
        if decision_engine is not None
        else DualModelDecisionEngine(config=DecisionModelConfig.from_env(), base_url=eng.base_url)
    )
    markets = (
        market_engine
        if market_engine is not None
        else PredictionMarketBiasEngine(oracle=eng)
    )
    benchmark = (
        benchmark_engine
        if benchmark_engine is not None
        else BenchmarkEngine(oracle=eng, market_engine=markets)
    )
    story_shield = (
        story_shield_engine
        if story_shield_engine is not None
        else StoryShieldSignalEngine(oracle=eng, decision_engine=decisions)
    )

    mcp_server = (
        create_mcp_server(
            oracle=eng,
            decision_engine=decisions,
            market_engine=markets,
            security_controller=sec_controller,
            benchmark_engine=benchmark,
            story_shield_engine=story_shield,
        )
        if mount_mcp
        else None
    )
    mcp_http_app = (
        build_streamable_http_app(mcp_server, streamable_http_path="/", stateless=True)
        if mcp_server
        else None
    )

    @asynccontextmanager
    async def lifespan(_app: FastAPI):
        if mcp_server is not None:
            async with mcp_server.session_manager.run():
                yield
        else:
            yield

    app = FastAPI(
        title="CausalityIndex — Probabilistic Cause-Effect & Story-Shield API",
        version="1.2.0",
        summary="Hardened empirical causality, 291 executable laws, MOBIUS-1+Jev HITL, Story-Shield market/CEO debiasing, and counterfactual engine for agent swarms.",
        description=(
            "Sub-50ms typed REST + MCP v2 engine over CausalityIndex's empirical corpus (1,038 causal nodes, "
            "291 executable Python laws across 18 eras, 835 SHA-256-locked forward forecasts, "
            "152-node supply-chain shock simulator, 78 H1-2027 catalysts, MOBIUS-1 + TypeSafe Jev HITL "
            "classification, Story-Shield CEO/transcript/Twitter debiasing, and Kalshi/Polymarket replay), "
            "hardened against agentic DDoS and token attacks."
        ),
        lifespan=lifespan,
    )
    app.openapi_version = "3.1.0"

    app.state.oracle = eng
    app.state.billing = controller
    app.state.security = sec_controller
    app.state.decisions = decisions
    app.state.markets = markets
    app.state.benchmark = benchmark
    app.state.story_shield = story_shield
    app.state.mcp_server = mcp_server

    # Middleware order (Starlette executes last-added outermost):
    # Outer: AgenticHardeningMiddleware (drops/traps DDoS, prompt injections, honeytokens first!)
    # Inner: BillingAndX402Middleware (quota, Stripe metering, x402 HTTP 402 bursts)
    app.add_middleware(BillingAndX402Middleware, controller=controller)
    app.add_middleware(AgenticHardeningMiddleware, controller=sec_controller)

    # ------------------------------------------------------------------ Health, Robots & Discovery
    @app.get("/health", tags=["Discovery"], summary="Health and startup status")
    def health() -> dict[str, Any]:
        return {
            "status": "ok",
            "version": "1.1.0",
            "store_load_ms": eng.store.load_time_ms,
            "all_locks_verified": all(v.get("verified", False) for v in eng.store.lock_checks.values()),
            "register_2026_12_sha256": eng.store.register_sha256,
            "executable_laws_loaded": len(eng.store.law_funcs),
            "mcp_mounted": mount_mcp,
            "hardening_enabled": sec_controller.config.enabled,
            "mousetrap_enabled": sec_controller.config.mousetrap_enabled,
            "decision_models": decisions.availability(),
            "markets_tracked": len(markets._markets),
        }

    @app.get("/robots.txt", response_class=PlainTextResponse, tags=["Security"], summary="Agent-friendly robots.txt with mousetrap canary disallow paths")
    def robots_txt() -> PlainTextResponse:
        return PlainTextResponse(render_robots_txt(eng.base_url), media_type="text/plain; charset=utf-8")

    @app.get("/v1/security/status", tags=["Security"], summary="Live agentic DDoS hardening and mousetrap telemetry")
    def security_status() -> dict[str, Any]:
        return sec_controller.telemetry()

    @app.get("/llms.txt", tags=["Discovery"], summary="Concise machine-readable capability catalog")
    def llms_txt(request: Request) -> Response:
        data = build_llms_txt(eng).encode("utf-8")
        return _etag_response(request, data, "text/plain; charset=utf-8")

    @app.get("/llms-full.txt", tags=["Discovery"], summary="Full machine-readable schemas, examples, and MCP config")
    def llms_full_txt(request: Request) -> Response:
        data = build_llms_full_txt(eng).encode("utf-8")
        return _etag_response(request, data, "text/plain; charset=utf-8")

    @app.get("/.well-known/agent.json", tags=["Discovery"], summary="A2A Agent Card")
    def well_known_agent(request: Request) -> Response:
        data = json.dumps(build_agent_card(eng), indent=2, ensure_ascii=False).encode("utf-8")
        return _etag_response(request, data, "application/json; charset=utf-8")

    @app.get("/.well-known/openapi.json", tags=["Discovery"], summary="OpenAPI 3.1 schema mirror")
    def well_known_openapi(request: Request) -> Response:
        data = json.dumps(app.openapi(), indent=2, ensure_ascii=False).encode("utf-8")
        return _etag_response(request, data, "application/json; charset=utf-8")

    # ------------------------------------------------------------------ Core v1 Oracle Endpoints
    @app.get("/v1/track-record", response_model=ResponseEnvelope, tags=["Accountability"], summary="Live SHA-256 lock verification and honest backtest scorecard")
    def get_track_record(reverify: bool = Query(default=True, description="Re-hash all LOCK and sha256 manifests live")) -> ResponseEnvelope:
        return eng.track_record(reverify_locks=reverify)

    @app.get("/v1/catalog", tags=["Discovery"], summary="Search discoverable series, law, entity, and supply-chain IDs")
    def get_catalog(
        query: str | None = Query(default=None, description="Optional case-insensitive substring filter"),
        limit: int = Query(default=25, ge=1, le=200),
    ) -> dict[str, Any]:
        return eng.catalog(query=query, limit=limit)

    @app.get("/v1/forecast/{series_id}", response_model=ResponseEnvelope, tags=["Oracle"], summary="Calibrated p10/p50/p90 forecast for a tracked series or locked question")
    def get_forecast(
        series_id: str,
        horizon: str | None = Query(default=None, description="Optional target date (e.g. 2027-06-30) or years (1..25)"),
    ) -> ResponseEnvelope:
        try:
            return eng.forecast_series(series_id=series_id, horizon=horizon)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc

    @app.post("/v1/forecast", response_model=ResponseEnvelope, tags=["Oracle"], summary="Calibrated forecast (POST form)")
    def post_forecast(req: ForecastRequest) -> ResponseEnvelope:
        try:
            return eng.forecast_series(series_id=req.series_id, horizon=req.horizon)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc

    @app.get("/v1/laws/{law_id}", response_model=ResponseEnvelope, tags=["Oracle"], summary="Inspect law schema and run its empirical book check")
    def get_law(law_id: str) -> ResponseEnvelope:
        try:
            return eng.evaluate_law(law_id=law_id, params=None)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc

    @app.post("/v1/laws/{law_id}/evaluate", response_model=ResponseEnvelope, tags=["Oracle"], summary="Execute one of 291 Python @law equations with custom parameters")
    def post_evaluate_law(law_id: str, req: EvaluateLawRequest | None = None) -> ResponseEnvelope:
        try:
            return eng.evaluate_law(law_id=law_id, params=req.params if req else None)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc
        except ValueError as exc:
            raise HTTPException(status_code=422, detail=str(exc)) from exc

    @app.get("/v1/entities/{entity_id}", response_model=ResponseEnvelope, tags=["Oracle"], summary="Locked survival and growth outlook for firms, states, and leaders")
    def get_entity_outlook(entity_id: str) -> ResponseEnvelope:
        try:
            return eng.entity_outlook(entity_id=entity_id)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc

    @app.get("/v1/causal/{node_id}", response_model=ResponseEnvelope, tags=["Oracle"], summary="Typed upstream/downstream causal support graph (structural only; 53/100 shock disclaimer)")
    def get_causal_dependencies(
        node_id: str,
        depth: int = Query(default=2, ge=1, le=6),
        direction: str = Query(default="both", pattern="^(upstream|downstream|both)$"),
    ) -> ResponseEnvelope:
        try:
            return eng.causal_dependencies(node_id=node_id, depth=depth, direction=direction)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc
        except ValueError as exc:
            raise HTTPException(status_code=422, detail=str(exc)) from exc

    @app.get("/v1/supply-halt/{node_or_region}", response_model=ResponseEnvelope, tags=["Oracle"], summary="Simulate downstream exposure when a supply-chain node or region halts")
    def get_supply_halt(
        node_or_region: str,
        duration_months: int = Query(default=36, ge=1, le=36),
    ) -> ResponseEnvelope:
        try:
            return eng.supply_halt_impact(node_or_region=node_or_region, duration_months=duration_months)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc

    @app.post("/v1/supply-halt", response_model=ResponseEnvelope, tags=["Oracle"], summary="Simulate supply-chain halt (supports Pro-tier custom private graph overlay)")
    def post_supply_halt(req: SupplyHaltRequest, request: Request) -> ResponseEnvelope:
        tier = getattr(request.state, "why2_tier", "free")
        if req.custom_graph and controller.config.enforce_billing and tier not in ("pro", "enterprise", "x402_burst"):
            raise HTTPException(
                status_code=403,
                detail="Private supply-chain graph overlays require a Tier 2 Pro or Tier 3 Enterprise X-API-Key.",
            )
        try:
            return eng.supply_halt_impact(
                node_or_region=req.node_or_region,
                duration_months=req.duration_months,
                custom_graph=req.custom_graph,
            )
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc

    @app.get("/v1/catalysts", response_model=ResponseEnvelope, tags=["Oracle"], summary="Query the locked 78-event H1 2027 catalyst calendar")
    def get_catalysts(
        start_date: str | None = Query(default=None, description="Inclusive ISO start date YYYY-MM-DD"),
        end_date: str | None = Query(default=None, description="Inclusive ISO end date YYYY-MM-DD"),
        domain: str | None = Query(default=None, description="Domain/tier/keyword filter (e.g. AI, chips, mind, fixed)"),
        include_register: bool = Query(default=False, description="Also include 2026-12 register closing dates"),
    ) -> ResponseEnvelope:
        try:
            return eng.upcoming_catalysts(
                start_date=start_date,
                end_date=end_date,
                domain=domain,
                include_register=include_register,
            )
        except ValueError as exc:
            raise HTTPException(status_code=422, detail=str(exc)) from exc

    # ------------------------------------------------------------------ MOBIUS-1 + TypeSafe Jev HITL Classification
    @app.post("/v1/decisions/classify", response_model=ResponseEnvelope, tags=["Decisions & HITL"], summary="Run TypeSafe Jev + MOBIUS-1 dual-model classification with automatic HITL escalation")
    def post_classify_ensemble(req: ClassifyEnsembleRequest) -> ResponseEnvelope:
        try:
            return decisions.classify(
                state=req.state,
                questions=req.questions,
                mode=req.mode,
                min_confidence=req.min_confidence,
                max_divergence=req.max_divergence,
                domain=req.domain,
            )
        except ValueError as exc:
            raise HTTPException(status_code=422, detail=str(exc)) from exc

    @app.get("/v1/decisions/hitl/queue", tags=["Decisions & HITL"], summary="List pending or resolved HITL refinement queue items")
    def get_hitl_queue(
        status: str = Query(default="pending", pattern="^(pending|resolved)$"),
        domain: str | None = Query(default=None),
        limit: int = Query(default=50, ge=1, le=200),
    ) -> dict[str, Any]:
        return decisions.list_hitl_queue(status=status, domain=domain, limit=limit)

    @app.post("/v1/decisions/hitl/{item_id}/resolve", tags=["Decisions & HITL"], summary="Submit verified human refinement label for an escalated HITL item")
    def post_hitl_resolve(item_id: str, req: HitlResolveRequest) -> dict[str, Any]:
        try:
            return decisions.resolve_hitl_item(
                item_id=item_id,
                human_label=req.human_label,
                reviewer=req.reviewer,
                notes=req.notes,
                updated_confidence_threshold=req.updated_confidence_threshold,
            )
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc

    @app.get("/v1/decisions/hitl/calibration", tags=["Decisions & HITL"], summary="Empirical HITL calibration, Brier error, and Jev-vs-MOBIUS accuracy")
    def get_hitl_calibration() -> dict[str, Any]:
        return {
            "availability": decisions.availability(),
            "calibration": decisions.hitl_calibration_summary(),
        }

    # ------------------------------------------------------------------ Kalshi & Polymarket Cognitive-Bias Debiasing
    @app.get("/v1/markets", response_model=ResponseEnvelope, tags=["Prediction Markets"], summary="List tracked Kalshi & Polymarket contracts with why-2 cognitive-bias debiasing")
    def get_markets(
        venue: str | None = Query(default=None, description="kalshi or polymarket"),
        domain: str | None = Query(default=None, description="politics|geopolitics|economics|ai_tech|crypto|weather|sports"),
        query: str | None = Query(default=None, description="Substring search on contract title/ticker"),
        limit: int = Query(default=25, ge=1, le=100),
    ) -> ResponseEnvelope:
        return markets.list_markets(venue=venue, domain=domain, query=query, limit=limit)

    @app.get("/v1/markets/calibration", tags=["Prediction Markets"], summary="Out-of-sample Brier comparison: raw Kalshi/Polymarket prices vs why-2 bias-adjusted prices")
    def get_markets_calibration() -> dict[str, Any]:
        return markets.calibration_scorecard()

    @app.get("/v1/markets/{market_id:path}", response_model=ResponseEnvelope, tags=["Prediction Markets"], summary="Detailed why-2 causal cognitive-bias decomposition for one tracked market")
    def get_market_detail(
        market_id: str,
        partisan_trader_skew: float = Query(default=0.0, ge=-1.0, le=1.0),
        salience_override: str | None = Query(default=None, pattern="^(low|normal|high)$"),
    ) -> ResponseEnvelope:
        try:
            return markets.get_market_analysis(
                market_id=market_id,
                partisan_trader_skew=partisan_trader_skew,
                salience_override=salience_override,
            )
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc

    @app.post("/v1/markets/debias", response_model=ResponseEnvelope, tags=["Prediction Markets"], summary="Debias any Kalshi or Polymarket contract price across why-2 cognitive-bias laws")
    def post_debias_market(req: DebiasMarketRequest) -> ResponseEnvelope:
        return markets.debias_contract(
            title=req.title,
            raw_yes_prob=req.raw_yes_prob,
            venue=req.venue,
            domain=req.domain,
            days_to_resolution=req.days_to_resolution,
            volume_usd=req.volume_usd,
            partisan_trader_skew=req.partisan_trader_skew,
            salience_override=req.salience_override,
            incumbent_is_yes=req.incumbent_is_yes,
            twitter_hype_score=req.twitter_hype_score,
            physical_confirmation=req.physical_confirmation,
            cross_venue_prob=req.cross_venue_prob,
            ceo_signal_logit=req.ceo_signal_logit,
        )

    @app.post("/v1/markets/sync", tags=["Prediction Markets"], summary="Trigger a live read-only sync of active Kalshi and Polymarket contracts")
    def post_sync_markets(limit_per_venue: int = Query(default=15, ge=1, le=50)) -> dict[str, Any]:
        return markets.sync_live_markets(limit_per_venue=limit_per_venue, persist=True)

    @app.post("/v1/markets/resolve", tags=["Prediction Markets"], summary="Record a settled Kalshi/Polymarket outcome to score raw vs debiased Brier error")
    def post_resolve_market(req: MarketResolutionRequest) -> dict[str, Any]:
        return markets.record_resolution(
            market_id=req.market_id,
            outcome=req.outcome,
            raw_yes_prob=req.raw_yes_prob,
            debiased_yes_prob=req.debiased_yes_prob,
            notes=req.notes,
            persist=False,
        )

    # ------------------------------------------------------------------ Story-Shield: CEO Optimism Discount, Anti-Signals & Apify Transcripts
    @app.post("/v1/signals/ceo-discount", response_model=ResponseEnvelope, tags=["Story-Shield Signals"], summary="Strip motivational Story Shield from a CEO/founder claim using promises.json & forecasters.json")
    def post_ceo_discount(req: CeoDiscountRequest) -> ResponseEnvelope:
        return story_shield.discount_ceo_claim(
            speaker=req.speaker,
            claim_text=req.claim_text,
            sector=req.sector,
            stated_horizon_months=req.stated_horizon_months,
            stated_prob=req.stated_prob,
            direction=req.direction,
            incentive_context=req.incentive_context,
            skin_in_game=req.skin_in_game,
        )

    @app.get("/v1/signals/speakers", tags=["Story-Shield Signals"], summary="List empirical speaker credibility, CEO promise keep-rates, and verified anti-signals")
    def get_speakers(
        grade: str | None = Query(default=None, description="Optional filter: good|mixed|poor|not scored"),
        only_anti_signals: bool = Query(default=False, description="Only return verified anti-signal or poor-grade sources"),
    ) -> dict[str, Any]:
        return story_shield.list_speaker_ledger(grade=grade, only_anti_signals=only_anti_signals)

    @app.post("/v1/signals/transcripts/ingest", tags=["Story-Shield Signals"], summary="Ingest public podcast/interview transcripts (raw text or live Apify Actor/Dataset) and extract Story-Shield signals")
    def post_ingest_transcript(req: TranscriptIngestRequest) -> dict[str, Any]:
        if req.transcript_text:
            return story_shield.extract_claims_from_transcript(
                transcript_text=req.transcript_text,
                speaker=req.speaker,
                source_url=req.source_url,
                podcast_or_event=req.podcast_or_event,
                sector=req.sector,
                skin_in_game=req.skin_in_game,
                use_decision_ensemble=req.use_decision_ensemble,
                persist=False,
            )
        return story_shield.ingest_from_apify(
            speaker=req.speaker,
            actor_id=req.apify_actor_id or "streamers~youtube-scraper",
            actor_input=req.apify_input,
            dataset_id=req.apify_dataset_id,
            podcast_or_event=req.podcast_or_event,
            sector=req.sector,
            skin_in_game=req.skin_in_game,
            use_decision_ensemble=req.use_decision_ensemble,
            persist=False,
        )

    # ------------------------------------------------------------------ Tier 3 Enterprise Pre-Execution Risk Gate
    @app.post("/v1/risk-gate/code-mutation", response_model=ResponseEnvelope, tags=["Risk Gate"], summary="Pre-execution coding-agent counterfactual gate with signed audit receipt (heuristic_approx)")
    def post_code_mutation_gate(req: CodeMutationGateRequest) -> ResponseEnvelope:
        env = eng.evaluate_code_mutation_gate(
            category=req.category,
            blast_radius_nodes=req.blast_radius_nodes,
            total_repo_nodes=req.total_repo_nodes,
            touches_critical_chokepoint=req.touches_critical_chokepoint,
            p_safe=req.p_safe,
            agent_steps=req.agent_steps,
            monthly_revenue_at_risk_usd=req.monthly_revenue_at_risk_usd,
            repo=req.repo,
            commit_sha=req.commit_sha,
            files_changed=req.files_changed,
        )
        receipt = controller.ledger.issue_receipt(req.model_dump(), env.result)
        env.result["audit_receipt"] = receipt
        return env

    @app.post("/v1/risk-gate/outcomes", tags=["Risk Gate"], summary="Log observed post-execution incident outcome for longitudinal calibration")
    def post_risk_gate_outcome(req: RiskGateOutcomeRequest) -> dict[str, Any]:
        entry = controller.ledger.record_outcome(
            receipt_id=req.receipt_id,
            incident_occurred=req.incident_occurred,
            observed_loss_usd=req.observed_loss_usd,
            observed_mttr_hours=req.observed_mttr_hours,
            notes=req.notes,
        )
        return {"recorded": entry, "ledger_stats": controller.ledger.stats()}

    # ------------------------------------------------------------------ Raw ETag-Cached JSON & SHA-256 Mirrors
    @app.get("/data/register/2026-12.json", tags=["Raw Mirrors"], summary="Raw SHA-256-locked 2026-12 forecast register JSON")
    def raw_register_json(request: Request) -> Response:
        return _etag_response(
            request,
            eng.store.register_2026_12_path.read_bytes(),
            "application/json; charset=utf-8",
            cache_control="public, max-age=86400",
        )

    @app.get("/data/register/2026-12.sha256", tags=["Raw Mirrors"], summary="Raw SHA-256 fingerprint for 2026-12.json")
    def raw_register_sha256(request: Request) -> Response:
        return _etag_response(
            request,
            eng.store.register_2026_12_sha256_path.read_bytes(),
            "text/plain; charset=utf-8",
            cache_control="public, max-age=86400",
        )

    @app.get("/data/track-record.json", tags=["Raw Mirrors"], summary="Raw JSON mirror of live track record")
    def raw_track_record(request: Request) -> Response:
        data = json.dumps(eng.track_record(reverify_locks=True).model_dump(), indent=2).encode("utf-8")
        return _etag_response(request, data, "application/json; charset=utf-8")

    @app.get("/data/catalysts.json", tags=["Raw Mirrors"], summary="Raw JSON mirror of 78 H1 2027 catalysts")
    def raw_catalysts(request: Request) -> Response:
        data = json.dumps(eng.store.months_dates, indent=2, ensure_ascii=False).encode("utf-8")
        return _etag_response(request, data, "application/json; charset=utf-8")

    @app.get("/data/laws.json", tags=["Raw Mirrors"], summary="Raw JSON summary mirror of 291 empirical laws")
    def raw_laws(request: Request) -> Response:
        payload = [
            {
                "id": lw["id"],
                "name": lw.get("name"),
                "era": lw.get("era"),
                "grade": lw.get("grade"),
                "equation": lw.get("line"),
                "check": eng.store.law_results.get("laws", {}).get(lw["id"]),
            }
            for lw in eng.store.laws_data.get("laws", [])
        ]
        data = json.dumps({"count": len(payload), "laws": payload}, indent=2, ensure_ascii=False).encode("utf-8")
        return _etag_response(request, data, "application/json; charset=utf-8")

    # ------------------------------------------------------------------ Zero-JS Human Visual Proof Cards
    @app.get("/views/cards/series/{series_id}", response_class=HTMLResponse, tags=["Visual Cards"], summary="Zero-JS HTML briefing card for a series forecast")
    def card_series(series_id: str, request: Request, horizon: str | None = None) -> Response:
        try:
            env = eng.forecast_series(series_id, horizon=horizon)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc
        return _etag_response(request, render_series_card(env, eng.base_url).encode("utf-8"), "text/html; charset=utf-8")

    @app.get("/views/cards/law/{law_id}", response_class=HTMLResponse, tags=["Visual Cards"], summary="Zero-JS HTML briefing card for an empirical law")
    def card_law(law_id: str, request: Request) -> Response:
        try:
            env = eng.evaluate_law(law_id)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc
        return _etag_response(request, render_law_card(env, eng.base_url).encode("utf-8"), "text/html; charset=utf-8")

    @app.get("/views/cards/entity/{entity_id}", response_class=HTMLResponse, tags=["Visual Cards"], summary="Zero-JS HTML briefing card for a firm, state, or leader")
    def card_entity(entity_id: str, request: Request) -> Response:
        try:
            env = eng.entity_outlook(entity_id)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc
        return _etag_response(request, render_entity_card(env, eng.base_url).encode("utf-8"), "text/html; charset=utf-8")

    @app.get("/views/cards/causal/{node_id}", response_class=HTMLResponse, tags=["Visual Cards"], summary="Zero-JS HTML briefing card for causal dependencies")
    def card_causal(node_id: str, request: Request, depth: int = 2, direction: str = "both") -> Response:
        try:
            env = eng.causal_dependencies(node_id, depth=depth, direction=direction)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc
        return _etag_response(request, render_causal_card(env, eng.base_url).encode("utf-8"), "text/html; charset=utf-8")

    @app.get("/views/cards/supply-halt/{node_or_region}", response_class=HTMLResponse, tags=["Visual Cards"], summary="Zero-JS HTML briefing card for a supply-chain halt counterfactual")
    def card_supply_halt(node_or_region: str, request: Request, duration_months: int = 36) -> Response:
        try:
            env = eng.supply_halt_impact(node_or_region, duration_months=duration_months)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc
        return _etag_response(request, render_supply_halt_card(env, eng.base_url).encode("utf-8"), "text/html; charset=utf-8")

    @app.get("/views/cards/market/{market_id:path}", response_class=HTMLResponse, tags=["Visual Cards"], summary="Zero-JS HTML briefing card for a Kalshi/Polymarket cognitive-bias analysis")
    def card_market(market_id: str, request: Request, partisan_trader_skew: float = 0.0) -> Response:
        try:
            env = markets.get_market_analysis(market_id, partisan_trader_skew=partisan_trader_skew)
        except KeyError as exc:
            raise HTTPException(status_code=404, detail=str(exc)) from exc
        return _etag_response(request, render_market_card(env, eng.base_url).encode("utf-8"), "text/html; charset=utf-8")

    @app.get("/views/cards/catalysts", response_class=HTMLResponse, tags=["Visual Cards"], summary="Zero-JS HTML briefing card for H1 2027 catalysts")
    def card_catalysts(
        request: Request,
        start_date: str | None = None,
        end_date: str | None = None,
        domain: str | None = None,
    ) -> Response:
        env = eng.upcoming_catalysts(start_date=start_date, end_date=end_date, domain=domain)
        return _etag_response(request, render_catalysts_card(env, eng.base_url).encode("utf-8"), "text/html; charset=utf-8")

    @app.get("/v1/benchmark/leaderboard", response_model=ResponseEnvelope, tags=["Public Benchmark"], summary="Unified 6-suite predictive benchmark & Kalshi/Polymarket OOS leaderboard")
    def get_benchmark_leaderboard() -> ResponseEnvelope:
        return benchmark.get_leaderboard_envelope()

    @app.post("/v1/benchmark/run", tags=["Public Benchmark"], summary="Run a fresh reproducible predictive benchmark (offline or live Kalshi/Polymarket OOS replay)")
    def run_benchmark_endpoint(
        include_live_markets: bool = Query(default=False, description="Fetch resolved 2026 Polymarket & Kalshi pre-resolution histories live"),
        max_polymarket_contracts: int = Query(default=80, ge=10, le=200),
        max_kalshi_contracts: int = Query(default=30, ge=5, le=100),
    ) -> dict[str, Any]:
        return benchmark.run_benchmark(
            include_live_markets=include_live_markets,
            max_polymarket_contracts=max_polymarket_contracts,
            max_kalshi_contracts=max_kalshi_contracts,
            persist=False,
        )

    @app.get("/views/cards/track-record", response_class=HTMLResponse, tags=["Visual Cards"], summary="Zero-JS HTML briefing card for cryptographic track record")
    def card_track_record(request: Request) -> Response:
        env = eng.track_record(reverify_locks=True)
        return _etag_response(request, render_track_record_card(env, eng.base_url).encode("utf-8"), "text/html; charset=utf-8")

    @app.get("/views/cards/benchmark", response_class=HTMLResponse, tags=["Visual Cards"], summary="Zero-JS OpenGraph HTML public benchmark & calibration leaderboard card")
    def card_benchmark(request: Request) -> Response:
        env = benchmark.get_leaderboard_envelope()
        return _etag_response(request, render_benchmark_card(env, eng.base_url).encode("utf-8"), "text/html; charset=utf-8")

    # Mount existing static interactive web views (Docs/theory/{clocks,six-months,why,year}/)
    views_dir = eng.store.web_views_dir()
    if views_dir is not None:
        for sub in ("clocks", "six-months", "why", "year"):
            sub_dir = views_dir / sub
            if sub_dir.is_dir():
                app.mount(f"/views/{sub}", StaticFiles(directory=str(sub_dir), html=True), name=f"view_{sub}")

    # Mount Streamable HTTP MCP v2 server directly at /mcp and /mcp/ (no 307 redirect on POST)
    if mcp_http_app is not None and mcp_http_app.routes:
        from starlette.routing import Route

        mcp_endpoint = mcp_http_app.routes[0].endpoint
        app.router.routes.append(Route("/mcp", endpoint=mcp_endpoint, methods=["GET", "POST", "DELETE"]))
        app.router.routes.append(Route("/mcp/", endpoint=mcp_endpoint, methods=["GET", "POST", "DELETE"]))

    return app


def main() -> None:
    import uvicorn

    host = os.environ.get("WHY_ORACLE_HOST", "0.0.0.0")
    port = int(os.environ.get("WHY_ORACLE_PORT", "8000"))
    app = create_app()
    uvicorn.run(app, host=host, port=port)


if __name__ == "__main__":
    main()
