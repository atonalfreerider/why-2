"""Machine-readable discovery surface for autonomous agent swarms.

Generates:
  - /llms.txt              (concise capability catalog, latency, calibration, auth/pricing)
  - /llms-full.txt         (full schemas, examples, blindspots, MCP config, SHA-256 proofs)
  - /.well-known/agent.json (A2A Agent Card)
"""
from __future__ import annotations

import json
from typing import Any

from .engine import Why2Oracle


def build_llms_txt(oracle: Why2Oracle) -> str:
    """Concise machine-readable capability catalog (/llms.txt) following THEORY-5.md §7."""
    tr = oracle.track_record(reverify_locks=False).result
    ci = tr["cryptographic_integrity"]
    counts = oracle.catalog(limit=1)["counts"]
    base = oracle.base_url

    return f"""# why-2 Probabilistic Cause-Effect Oracle

> Deterministic, empirically backtested cause-effect, base-rate, and counterfactual oracle for autonomous agent swarms. Uncorrelated with LLM errors; pre-registered SHA-256 track record; explicit failure modes and abstention (`beats_naive: bool`).

- Base URL: {base}
- OpenAPI 3.1: {base}/.well-known/openapi.json
- A2A Agent Card: {base}/.well-known/agent.json
- MCP Streamable HTTP: {base}/mcp
- MCP stdio command: `why-oracle-mcp` (or `python3 -m Tools.oracle.mcp_server --transport stdio`)
- Live Cryptographic Track Record: {base}/v1/track-record
- Register 2026-12 SHA-256: `{ci['register_2026_12_sha256']}` (all_locks_verified={ci['all_locks_verified']})
- Typical Query Latency: <25 ms in-memory (<5 ms for lookups; ~20 ms for 36-month supply-halt simulation)

## Core Atomic Tools (6 + Track Record)

1. `forecast_series(series_id, horizon?)` — `GET /v1/forecast/{{series_id}}`
   - Calibrated `p10/p50/p90` intervals across {counts['series_months_h1_2027']} H1-2027 lines, {counts['binary_questions_h1_2027']} binary questions, {counts['series_year_ahead']} 1-year series, {counts['series_predict_multi_horizon']} multi-horizon series, {counts['series_swarms_2027']} swarm series, and {counts['questions_register_2026_12']} SHA-256-locked register questions.
   - Empirical calibration: 0.86–0.91 relative error vs naive; 75–85% capture on 80% intervals.

2. `evaluate_law(law_id, params?)` — `POST /v1/laws/{{law_id}}/evaluate`
   - Executes {counts['executable_laws']} real Python `@law` equations across 18 eras (`before` physics to `machines`).
   - Returns computed value, epistemic grade (`law|rule|model|conjecture|fell`), and measured empirical check miss. Retains 10 refuted (`fell`) hypotheses with explicit warnings.

3. `entity_outlook(entity_id)` — `GET /v1/entities/{{entity_id}}`
   - Locked survival & growth forecasts for {counts['today_firms']} firms, {counts['today_states']} states, and {counts['today_heads']} state leaders, CEOs, and top-10 richest individuals.
   - Empirical calibration: election-calendar leader survival cuts error to 91% of baseline (83% in democracies); 300-peer firm analog matching cuts sales/margin error to 90–93%.

4. `causal_dependencies(node_id, depth?, direction?)` — `GET /v1/causal/{{node_id}}`
   - Typed upstream/downstream support graph (`{counts['graph_nodes']}` nodes, `{counts['graph_links']}` links) + "Without it" collapse count.
   - HONESTY CAVEAT: `epistemic_status="structural_only"`, `beats_naive=false` — link traversal alone predicted past shock direction only 53/100 (coin flip; THEORY-5.md §4).

5. `supply_halt_impact(node_or_region, duration_months?, custom_graph?)` — `POST /v1/supply-halt`
   - Runs the ChainShock 36-month shortage/substitution simulator over `{counts['chain_nodes']}` supply-chain nodes + `future.json` macro tail priors + export-control gates. Supports optional custom enterprise graph overlays.
   - HONESTY CAVEAT: directional harm-vs-no-harm 18/21 (vs 15/21 cost-share), but magnitude median miss (4.7 pts) ties naive cost-share (`beats_naive=false` for magnitude; read sizes as `≈` qualitative bands).

6. `upcoming_catalysts(start_date?, end_date?, domain?)` — `GET /v1/catalysts`
   - Fixed {counts['catalyst_dates']}-event H1 2027 regulatory, earnings, and election calendar with primary sources and linked forecast probabilities.

7. `track_record()` — `GET /v1/track-record`
   - Live cryptographic verification of all 7 SHA-256 LOCK manifests plus honest summary of both proven edges and documented failures.

8. `evaluate_code_mutation_gate(...)` — `POST /v1/risk-gate/code-mutation`
   - Pre-execution Arm A vs Arm B coding-agent risk gate with signed HMAC audit receipt. Explicitly tagged `epistemic_status="heuristic_approx"` (`≈`) until calibrated on incident logs.

9. `classify_with_ensemble(state, questions, mode?)` — `POST /v1/decisions/classify` (+ `/v1/decisions/hitl/*`)
   - Dual System-One ensemble pairing TypeSafe Jev with open-weight MOBIUS-1 / MOBIUS-1 Flash (`/v1/decisions`, Apache-2.0, zero output tokens, 64/128 cross-question batch cap, core + 6 extensions). Automatically escalates low-confidence (<0.78 pinned threshold) or Jev-vs-MOBIUS disagreements to the Human-in-the-Loop (HITL) Refinement Queue.

10. `analyze_market_bias(...)` & `list_prediction_markets(...)` — `GET /v1/markets`, `POST /v1/markets/debias`, `POST /v1/markets/sync`
   - Periodic Kalshi & Polymarket contract ingestion with causal cognitive-bias debiasing invoking 7 executable `why-2` laws (`tail-overweight`, `present-bias`, `in-group-bias`, `confirmation-filter`, `availability-bias`, `status-quo-inertia`, `overconfidence-gap`) grounded in arXiv:2602.19520 (353M trades) & arXiv:2609.12878 (588M trades). Composite adjustment tagged `heuristic_approx` (`≈`) until out-of-sample Brier settlement.

11. **Agentic DDoS Hardening & Mousetrap** — `GET /robots.txt`, `GET /v1/security/status`
   - Multi-axis swarm burst protection (IP + `/24` subnet + fingerprint), OWASP AISVS prompt-injection/token-attack filter, Anubis-style SHA-256 Proof-of-Work (`X-Why2-PoW`), honeytoken canary keys, and a zero-LLM-cost Nepenthes/Iocaine-style labyrinth tarpit for rule-ignoring scrapers (respects `/robots.txt`; never traps authenticated or compliant `/v1/*` / `/mcp` callers).

12. `benchmark_leaderboard()` — `GET /v1/benchmark/leaderboard` (HTML card: `{base}/views/cards/benchmark`)
   - Unified 6-suite empirical benchmark comparing raw Kalshi & Polymarket pre-resolution odds vs `why-2` cognitive-bias debiasing (Brier, Log-Loss, 10-bin ECE, contract-clustered 95% bootstrap CI), historical empirical clocks (`39`), technical/macro time-series (`50,627` forecasts), supply-chain stops (`21`), CEO promise keep-rates (`68`), and live SHA-256 pre-registered forward arena.

## Raw Mirrors & Human Visual Proof

- Raw locked register JSON: {base}/data/register/2026-12.json (ETag cached)
- Raw register SHA-256: {base}/data/register/2026-12.sha256
- Interactive static web views: `{base}/views/clocks/`, `{base}/views/six-months/`, `{base}/views/year/`, `{base}/views/why/`
- Every JSON response includes a zero-JS `visual_url` briefing card for human approvers.

## Access & Pricing Tiers

- Tier 1 (Open Discovery + Optional x402 Burst): 1,000 free req/mo + optional HTTP 402 / x402 pay-per-call ($0.001–$0.01/call).
- Tier 2 (Pro / Swarm Operator API, $99–$499/mo + metered compute): `X-API-Key` auth, private supply-chain graph overlays, Stripe Billing Meter integration.
- Tier 3 (Enterprise Pre-Execution Risk Gate, $2k–$25k+/mo): signed audit receipts + longitudinal outcome calibration log.

For complete schemas, sample payloads, and MCP setup see: {base}/llms-full.txt
"""


def build_llms_full_txt(oracle: Why2Oracle) -> str:
    """Comprehensive machine-readable guide (/llms-full.txt) with schemas, examples, and blindspots."""
    short = build_llms_txt(oracle)
    base = oracle.base_url
    sample_forecast = oracle.forecast_series("metr-50-nov").model_dump()
    sample_law = oracle.evaluate_law("kepler-newton", {"a": 1.495978707e11, "M": 1.98841e30}).model_dump()
    sample_causal = oracle.causal_dependencies("choke-point", depth=1, direction="downstream").model_dump()

    mcp_config = {
        "mcpServers": {
            "why2-oracle-stdio": {
                "command": "why-oracle-mcp",
                "args": ["--transport", "stdio"],
            },
            "why2-oracle-http": {
                "type": "streamable-http",
                "url": f"{base}/mcp",
            },
        }
    }

    return f"""{short}

---

## Standard Response Envelope (All Endpoints & MCP Tools)

Every query returns the exact same envelope:

```json
{{
  "result": {{}},
  "epistemic_status": "backtested | locked_forecast | structural_only | heuristic_approx",
  "calibration": {{
    "beats_naive": true,
    "interval_80_coverage": 0.85,
    "register_sha256": "...",
    "relative_error_vs_naive": 0.91,
    "empirical_note": "...",
    "known_blindspots": ["..."]
  }},
  "sources": ["..."],
  "visual_url": "{base}/views/cards/..."
}}
```

### Epistemic Status Semantics

- `backtested`: Scored out-of-sample on historical clocks/panels; check `calibration.beats_naive` and `calibration.interval_80_coverage`.
- `locked_forecast`: Pre-registered in a SHA-256-locked manifest before outcomes occurred; awaiting settlement date.
- `structural_only`: Dependency mechanism or theoretical model (`graph.json` 53/100 shock direction; `model`/`conjecture`/`fell` laws). Do not treat as a calibrated directional forecast.
- `heuristic_approx`: Uncalibrated heuristic or expert consensus (`≈`); never conflated with backtested forecasts.

## MCP Client Configuration

```json
{json.dumps(mcp_config, indent=2)}
```

## Example 1: `forecast_series("metr-50-nov")`

```json
{json.dumps(sample_forecast, indent=2, ensure_ascii=False)}
```

## Example 2: `evaluate_law("kepler-newton", {{"a": 1.495978707e11, "M": 1.98841e30}})`

```json
{json.dumps(sample_law, indent=2, ensure_ascii=False)}
```

## Example 3: `causal_dependencies("choke-point", depth=1, direction="downstream")`

```json
{json.dumps(sample_causal, indent=2, ensure_ascii=False)}
```

## Discovery Endpoint

Call `GET {base}/v1/catalog?query=nvidia` (or MCP tool `list_catalog`) to discover valid `series_id`, `law_id`, `entity_id`, and `chain_node` identifiers before querying.
"""


def build_agent_card(oracle: Why2Oracle) -> dict[str, Any]:
    """Build A2A Agent Card (`/.well-known/agent.json`)."""
    base = oracle.base_url
    tr = oracle.track_record(reverify_locks=False).result
    ci = tr["cryptographic_integrity"]

    return {
        "name": "why-2 Probabilistic Cause-Effect Oracle",
        "description": (
            "Hardened deterministic empirical causality, executable law, calibrated base-rate forecast, "
            "MOBIUS-1 + TypeSafe Jev HITL classification, Kalshi/Polymarket cognitive-bias debiasing, "
            "and supply-chain counterfactual oracle for autonomous agent swarms."
        ),
        "url": base,
        "version": "1.1.0",
        "protocolVersion": "0.2.0",
        "documentationUrl": f"{base}/llms-full.txt",
        "provider": {
            "organization": "why-2",
            "url": "https://github.com/atonalfreerider/why-2",
        },
        "capabilities": {
            "streaming": False,
            "pushNotifications": False,
            "stateTransitionHistory": False,
            "mcpStreamableHttp": f"{base}/mcp",
            "openapi": f"{base}/.well-known/openapi.json",
            "llmsTxt": f"{base}/llms.txt",
            "robotsTxt": f"{base}/robots.txt",
            "agenticDdosHardening": True,
            "mobiusJevHitl": True,
            "predictionMarketBiasDebiasing": True,
        },
        "authentication": {
            "schemes": ["none", "apiKey", "bearer", "x402", "pow"],
            "apiKeyHeader": "X-API-Key",
            "powHeader": "X-Why2-PoW",
            "x402Supported": True,
        },
        "defaultInputModes": ["application/json"],
        "defaultOutputModes": ["application/json", "text/html"],
        "verification": {
            "trackRecordUrl": f"{base}/v1/track-record",
            "securityStatusUrl": f"{base}/v1/security/status",
            "register202612Sha256": ci["register_2026_12_sha256"],
            "allLocksVerified": ci["all_locks_verified"],
        },
        "skills": [
            {
                "id": "forecast_series",
                "name": "Calibrated Series Forecast",
                "description": "Return calibrated p10/p50/p90 intervals, empirical 80% coverage, naive baseline comparison, and provenance across 600+ series and locked questions.",
                "tags": ["forecasting", "calibration", "base-rates", "quant"],
                "examples": ["Forecast metr-50-nov to June 2027", "Get 10-year forecast for state.USA"],
            },
            {
                "id": "evaluate_law",
                "name": "Executable Empirical Law Evaluator",
                "description": "Execute any of 291 empirical Python laws across 18 eras with epistemic grade (law|rule|model|conjecture|fell) and measured check miss.",
                "tags": ["physics", "economics", "biology", "equations", "falsification"],
                "examples": ["Evaluate kepler-newton for Earth orbit", "Inspect failed hypothesis holofractal"],
            },
            {
                "id": "entity_outlook",
                "name": "Firm, State & Leader Outlook",
                "description": "Retrieve locked survival and growth forecasts for 44 firms, 29 states, and 83 state leaders, CEOs, and top-10 richest individuals.",
                "tags": ["entities", "firms", "geopolitics", "survival"],
                "examples": ["Get locked revenue and CEO survival outlook for NVIDIA", "Get China 2031 outlook"],
            },
            {
                "id": "causal_dependencies",
                "name": "Typed Causal Support Graph",
                "description": "Traverse 1,038 nodes and 3,084 typed support links in graph.json with 'Without it' collapse counts and explicit 53/100 shock-direction caveat.",
                "tags": ["causality", "dependency-graph", "mechanisms"],
                "examples": ["Show what collapses without entropy", "Trace downstream links from choke-point"],
            },
            {
                "id": "supply_halt_impact",
                "name": "Supply-Chain Halt Counterfactual",
                "description": "Simulate 36-month shortage and substitution propagation across 152 supply-chain nodes (plus optional private enterprise overlays) with 18/21 directional backtest and 4.7-pt magnitude caveat.",
                "tags": ["supply-chain", "counterfactual", "risk", "geopolitics"],
                "examples": ["Simulate a Taiwan / TSMC supply halt", "Test a custom supplier dependency overlay"],
            },
            {
                "id": "upcoming_catalysts",
                "name": "Fixed H1 2027 Catalyst Calendar",
                "description": "Query 78 pre-registered regulatory, earnings, and election catalyst dates with primary sources and linked forecast probabilities.",
                "tags": ["calendar", "catalysts", "regulation", "events"],
                "examples": ["List AI regulatory catalysts in Q1 2027"],
            },
            {
                "id": "code_mutation_risk_gate",
                "name": "Pre-Execution Coding-Agent Risk Gate",
                "description": "Evaluate Arm A vs Arm B counterfactual risk for a code mutation with signed audit receipt (explicitly tagged heuristic_approx until incident-log calibrated).",
                "tags": ["ai-safety", "ci-gate", "coding-agents", "audit"],
                "examples": ["Gate an auth_bypass mutation touching a critical chokepoint"],
            },
            {
                "id": "mobius_jev_hitl_classification",
                "name": "MOBIUS-1 + TypeSafe Jev HITL Classification",
                "description": "Dual-model System-One classification combining TypeSafe Jev and open-weight MOBIUS-1 (/v1/decisions) with pinned thresholds and automatic Human-in-the-Loop refinement escalation.",
                "tags": ["classification", "mobius-1", "typesafe-jev", "hitl", "calibration"],
                "examples": ["Classify an entity risk event with Jev + MOBIUS-1 and escalate disagreements"],
            },
            {
                "id": "prediction_market_cognitive_debiasing",
                "name": "Kalshi & Polymarket Cognitive-Bias Debiasing",
                "description": "Ingest Kalshi and Polymarket contracts and decompose raw prices across why-2's executable cognitive-bias laws (tail-overweight, present-bias, in-group-bias, confirmation-filter, availability-bias, status-quo-inertia, overconfidence-gap).",
                "tags": ["kalshi", "polymarket", "prediction-markets", "cognitive-bias", "debiasing"],
                "examples": ["Debias a 2028 US political contract for partisan skew and long-horizon compression"],
            },
        ],
    }
