# `why-oracle` — Probabilistic Cause-Effect Endpoint for Agentic Swarms

A zero-Unity, sub-50ms **MCP v2 + OpenAPI 3.1 REST** oracle exposing `why-2`'s empirical causality corpus, `291` executable Python laws across `18` eras, `835` SHA-256-locked forward forecasts, `152`-node supply-chain halt simulator, and `78`-event H1 2027 catalyst calendar.

Every response uses the same typed envelope (`result`, `epistemic_status`, `calibration`, `sources`, `visual_url`), surfaces `beats_naive: bool` and `known_blindspots`, and links to a zero-JS HTML briefing card for human approvers.

## Quickstart

```bash
# Editable install (from repo root)
pip install -e ".[dev]"

# Verify all 7 cryptographic SHA-256 LOCK manifests
why-oracle check-locks

# Start FastAPI REST API + Discovery Surface + Streamable HTTP MCP (/mcp)
why-oracle serve --host 0.0.0.0 --port 8000

# Or run standalone MCP v2 over stdio (Claude Desktop, Cursor, agent frameworks)
why-oracle-mcp --transport stdio
```

### Docker (Zero-Unity Slim Image)

```bash
docker build -t why-oracle:latest .
docker run --rm -p 8000:8000 why-oracle:latest
```

The image excludes all Unity scenes, textures, audio, meshes, and `.meta` files, bundling only the required ~5 MB JSON corpora, `Tools/laws/eras/*.py`, SHA-256 `LOCK` manifests, and static `Docs/theory/` HTML views.

## Atomic Tools & Endpoints

| Tool | REST Endpoint | Epistemic Status & Calibration |
| --- | --- | --- |
| `forecast_series(series_id, horizon?)` | `GET /v1/forecast/{series_id}` | `backtested` / `locked_forecast`; `p10/p50/p90`, 0.86–0.91× naive error, 75–85% capture on 80% intervals |
| `evaluate_law(law_id, params?)` | `POST /v1/laws/{law_id}/evaluate` | Executes real Python `@law` in `Tools/laws/eras/*.py`; returns grade (`law\|rule\|model\|conjecture\|fell`) & check miss |
| `entity_outlook(entity_id)` | `GET /v1/entities/{entity_id}` | Locked forecasts for 44 firms, 29 states, 83 heads; leader survival 0.91× naive (0.83× democracies); firms 0.90–0.93× |
| `causal_dependencies(node_id, depth?, direction?)` | `GET /v1/causal/{node_id}` | `structural_only` (`beats_naive=false`): typed support graph + "Without it" collapse; **53/100 shock-direction caveat** |
| `supply_halt_impact(node_or_region, duration_months?, custom_graph?)` | `POST /v1/supply-halt` | ChainShock 36-mo simulation + `future.json` priors + export gates; **18/21 harm directional**, **4.7 pt magnitude tie** (`beats_naive=false`) |
| `upcoming_catalysts(start_date?, end_date?, domain?)` | `GET /v1/catalysts` | Locked 78-event H1 2027 fixed calendar with certainty tags and linked question odds |
| `track_record()` | `GET /v1/track-record` | Live SHA-256 verification of all 7 LOCK manifests + full honest scorecard |
| `evaluate_code_mutation_gate(...)` | `POST /v1/risk-gate/code-mutation` | `heuristic_approx` (`≈`, `beats_naive=false`): Arm A vs Arm B pre-merge risk gate + HMAC-SHA256 audit receipt |
| `classify_with_ensemble(state, questions)` | `POST /v1/decisions/classify` | Dual System-One ensemble (**TypeSafe Jev + Apache-2.0 MOBIUS-1 `/v1/decisions`**) with pinned confidence thresholds & automatic HITL refinement queue |
| `analyze_market_bias(...)` / `list_prediction_markets` | `GET /v1/markets`, `POST /v1/markets/debias` | Periodic **Kalshi & Polymarket** ingestion + causal cognitive-bias debiasing via 7 executable `why-2` laws (`arXiv:2602.19520`, `arXiv:2609.12878`; `heuristic_approx` until settled) |
| `security_status()` | `GET /v1/security/status`, `GET /robots.txt` | Agentic DDoS hardening, OWASP AISVS prompt-injection guard, Anubis-style SHA-256 PoW, honeytokens, and zero-LLM-cost Nepenthes/Iocaine mousetrap tarpit |
| `benchmark_leaderboard()` | `GET /v1/benchmark/leaderboard`, `GET /views/cards/benchmark` | Unified 6-suite leak-free OOS benchmark (Polymarket + Kalshi replay, 39 clocks, 50,627 time-series, 21 stops, CEO promise keep-rates, live SHA-256 arena) |

## Machine Discovery Surface

- `/llms.txt` — concise capability, latency, calibration, and pricing catalog
- `/llms-full.txt` — full schemas, example envelopes, and MCP client config
- `/.well-known/agent.json` — A2A Agent Card
- `/.well-known/openapi.json` — OpenAPI 3.1 schema mirror
- `/robots.txt` — welcomes `/llms.txt`, `/v1/`, `/mcp` while setting disallowed canary traps (`/trap/`, `/labyrinth/`)
- `/mcp` — MCP v2 Streamable HTTP endpoint (no redirect)
- `/data/register/2026-12.json` & `/data/register/2026-12.sha256` — raw `ETag`-cached mirrors
- `/views/cards/...` (including OpenGraph `/views/cards/benchmark`) & `/views/{clocks,six-months,why,year}/` — zero-JS human briefing cards & interactive views

## MOBIUS-1 + TypeSafe Jev HITL Classification

Configure via environment variables (never commit keys):

- `TYPESAFE_API_KEY` or `AI_GATEWAY_API_KEY` — enables TypeSafe Jev (`choice`, `noul`, `score`)
- `MOBIUS_API_URL` (default `https://app.vllm-sr.ai/v1/decisions`), `MOBIUS_MODEL` (`vllm-sr/mobius-1-flash` or `vllm-sr/mobius-1`), `MOBIUS_API_KEY` — enables MOBIUS-1 single-read classification + 6 extensions (`extract`, `span`, `verify`, `relation`, `box`, `track`), automatically respecting the 64/128 cross-question batch cap and pinning explicit confidence thresholds (`WHY_HITL_MIN_CONFIDENCE=0.78`, `WHY_HITL_MAX_DIVERGENCE=0.22`).
- Disagreements or low-confidence items enqueue to `GET /v1/decisions/hitl/queue`; human operators refine labels via `POST /v1/decisions/hitl/{item_id}/resolve` and track empirical accuracy via `GET /v1/decisions/hitl/calibration`.

## Agentic DDoS Hardening & Mousetrap Tarpit

- **Multi-axis swarm rate limiting:** independent sliding-window burst counters per IP, `/24` IPv4 (`/48` IPv6) subnet, and client behavioral fingerprint.
- **OWASP AISVS prompt-injection & token-attack defense:** Unicode NFKC + invisible character stripping (raw + decoded JSON strings) + injection pattern rejection BEFORE any upstream Jev/MOBIUS call (zero token burn).
- **Anubis-style SHA-256 Proof-of-Work (`X-Why2-PoW`):** asymmetric Hashcash challenge for high-velocity anonymous bursts; authenticated API keys bypass cleanly.
- **Nepenthes/Iocaine-style zero-LLM-cost Agentic Mousetrap:** rule-ignoring scrapers entering `/trap/*` or `/labyrinth/*`, vulnerability scanners (`/.env`, `/wp-admin`), or callers using decoy honeytoken keys (`WHY_ORACLE_HONEYTOKEN_KEYS`) are trapped in a deterministic O(1)-memory decoy labyrinth that burns attacker tokens instead of ours.

## Periodic Kalshi & Polymarket Sync + Cognitive-Bias Debiasing

- Run on demand: `why-oracle sync-markets --limit 20` or `POST /v1/markets/sync` (automated every 6 hours via `.github/workflows/oracle-market-sync.yml`).
- Invokes 7 executable `why-2` behavioral laws (`tail-overweight`, `present-bias`, `in-group-bias`, `confirmation-filter`, `availability-bias`, `status-quo-inertia`, `overconfidence-gap`) calibrated with `arXiv:2602.19520` (353M trades) & `arXiv:2609.12878` (588M trades).
- Track out-of-sample Brier scores comparing raw market prices vs. `why-2` debiased probabilities via `POST /v1/markets/resolve` and `GET /v1/markets/calibration`.

## Public Predictive Benchmark & Weekly Scorecard

- Run reproducible leak-free OOS benchmark: `why-oracle benchmark --max-pm 150 --max-kalshi 45` (automated weekly via `.github/workflows/oracle-benchmark.yml`).
- Samples pre-resolution historical prices strictly before close from Polymarket Data API v2 (`/v2/prices-history`) and Kalshi v2 daily candlesticks, computes Brier, Log-Loss, 10-bin ECE, single-horizon independent metrics, and contract-clustered 95% bootstrap CIs alongside all technical, clock, supply-stop, and CEO-promise suites.

## 3-Tier Hybrid Billing, Stripe Metering & x402 Middleware

Configure via environment variables (never commit secrets):

- `WHY_ORACLE_ENFORCE_BILLING=1` — enable strict Pro/Enterprise gates for private graph overlays
- `WHY_ORACLE_FREE_LIMIT=1000` — free monthly quota per caller before HTTP `402` / `429`
- `WHY_ORACLE_X402_ENABLED=1`, `WHY_ORACLE_X402_PAY_TO`, `WHY_ORACLE_X402_SECRET` — return HTTP `402 Payment Required` with x402 challenge (`$0.001–$0.01/call`) and verify `X-PAYMENT` / `PAYMENT-SIGNATURE` headers
- `WHY_ORACLE_API_KEYS_JSON` — JSON map of API keys to `{tier, stripe_customer_id}`
- `STRIPE_API_KEY`, `STRIPE_METER_EVENT_NAME` — emit Stripe Billing Meter events on metered calls
- `WHY_ORACLE_AUDIT_SECRET` — HMAC-SHA256 signing key for Tier 3 pre-execution risk-gate receipts

## Market Validation Integrations

1. **Coding-Agent Pre-Merge Risk Gate:** `why-oracle-gate --demo --markdown` ([coding_agent_gate.py](integrations/coding_agent_gate.py))
2. **Quant / Research Swarm MCP Brief:** `python3 -m Tools.oracle.integrations.quant_swarm_brief` ([quant_swarm_brief.py](integrations/quant_swarm_brief.py))
3. **Supply-Chain Halt Executive Brief:** `python3 -m Tools.oracle.integrations.supply_chain_brief --target Taiwan --with-sample-overlay --html-out /tmp/brief.html` ([supply_chain_brief.py](integrations/supply_chain_brief.py))

## Testing, Benchmarks & Settlement Audits

```bash
pytest -v Tools/oracle/tests
why-oracle settle --year 2027
why-oracle sync-markets --limit 15
why-oracle benchmark --max-pm 150 --max-kalshi 45
```
