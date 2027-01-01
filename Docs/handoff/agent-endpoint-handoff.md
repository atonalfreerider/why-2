# `why-2` as a Probabilistic Cause-Effect Endpoint for Agentic Swarms

*Handoff brief & evaluation — 1 January 2027 (baseline commit `5fb6a4a3`). Intended for a cloud session executing the transition from visual Unity research repository to a callable, high-trust probabilistic oracle for autonomous agent swarms.*

---

## 1. Current State Audit: Two Very Different Assets Under One Roof

`why-2` currently combines an **extraordinary empirical knowledge & calibration corpus** with a **minimal, non-networked prototype wrapper**.

### A. What is genuinely strong (and rare)

1. **Structured, executable causality & law corpus**
   - `Assets/Resources/Data/graph/graph.json` (`939 KB`): `1,038` nodes and `3,084` typed dependency/causal links spanning physical laws, biological constraints, 4 player archetypes (`Person`, `Organisation`, `Swarm`, `State`), 40 drives, 556+ empirical causes, 73 named firms/states, and 19 agent-swarm streams.
   - `Assets/Resources/Data/laws/laws.json` (`1.28 MB`) + `Tools/laws/eras/*.py` ([Tools/laws/README.md](../../Tools/laws/README.md)): `291` empirical laws across `18` eras with runnable Python functions, `287` measured out-of-sample checks, explicit epistemic grades (`law`, `rule`, `model`, `conjecture`, `fell`), and `10` retained failed hypotheses.
2. **Cryptographically pre-registered, falsifiable forecast corpora**
   - `Tools/frontier/predict/register/2026-12.json` + `2026-12.sha256` ([register/README.md](../../Tools/frontier/predict/register/README.md)): `106` SHA-256-locked questions comparing `ours` vs. `simple` baselines vs. LLM `hunch`, with strict settlement rules.
   - `Assets/Resources/Data/frontier/months.json` + [Tools/laws/now/RESULT.md](../../Tools/laws/now/RESULT.md): `158` live series, `59` binary questions, and a `78`-event fixed calendar for H1 2027.
   - `Assets/Resources/Data/frontier/said.json` (`835` locked plates), [Tools/laws/today/README.md](../../Tools/laws/today/README.md) (`522` survival/growth forecasts across `29` state leaders, `44` firms/CEOs, and `10` richest individuals), `Tools/laws/swarms/forecasts-2027.json` (`11` agent-economy series, `10` binary questions, `15` platform-commoditization probabilities), `Assets/Resources/Data/frontier/future.json` (`200`-world macro shock parameters), and `Assets/Resources/Data/frontier/expert_predictions.json` (`10` 2026–2029 founder-grounded forecast domains).
3. **Ruthless empirical honesty (the repo's biggest moat)**
   - [THEORY-4.md](../theory/THEORY-4.md), [THEORY-5.md](../theory/THEORY-5.md), [PREDICTION.md](../frontier-review/PREDICTION.md), and [STOPS.md](../../Tools/frontier/predict/stops/STOPS.md) document *both* where models beat naive baselines and where they fail:
     - **Proven edge:** externally measured constants and reference-class priors beat naive guesses in `67%` of `39` historical clocks vs. `27%` for curve-fits; `0.86` relative error across `3,893` series / `50,627` forecasts; population `+22%` to `+29%` over naive; institutional election calendars cut leader-survival error to `91%` of baseline (`83%` in democracies); firm analog matching achieves `90–93%` of baseline error; calibrated 80% intervals capture `75–92%` of actuals.
     - **Documented limits:** causal-graph link traversal alone predicts shock direction only **`53/100`** (coin flip; `THEORY-5.md` §4); supply-chain stop magnitudes tie naive cost-share (`STOPS.md`); LLM reading models added zero lift over numerical baselines across `1,281` historical cases (`Tools/laws/reads/RESULT.md`).

### B. What is missing or brittle today

1. **No actual network or protocol endpoint exists yet:**
   - Zero HTTP/REST server, zero MCP server, zero OpenAPI/JSON-Schema contract, zero `/llms.txt` or `/.well-known/agent.json`, zero PyPI/npm package, zero Docker image. Everything currently lives inside a heavy Unity 6 repository.
2. **Credibility mismatch in `Tools/frontier/counterfactual_engine.py` (commit `5fb6a4a3`):**
   - Currently a 188-line local CLI script (`--demo` / `--shock-json`) implementing only one specialized method (`evaluate_code_mutation_counterfactual`, tailored to Primitive Cyberspace).
   - Loads `future.json` in `__init__` and never uses it.
   - Computes dollar loss and MTTR from **hardcoded heuristic multipliers** (`0.18 + 1.85 * blast_frac`, `chokepoint_mult = 2.4`, `loss_aversion_mult = 2.15`, `contained_review_cost_usd = 45.0`) rather than invoking the repo's backtested models (`Tools/frontier/predict/`, `Tools/laws/today/`, `Tools/laws/now/`, `Tools/laws/eras/*.py`).
   - Runs an unweighted BFS (`causal_downstream`) over `graph.json` without edge signs, weights, or the repo's `53/100` shock-direction disclaimer.
   - Exposes none of the genuinely calibrated probabilistic assets (executable equations, reference-class base rates, `p10/p50/p90` intervals, locked forecasts, or the 78-event catalyst calendar).

---

## 2. Attractiveness to Other Agentic Systems

| Dimension | Score Today | Potential (With Oracle Layer) | Assessment |
| --- | :---: | :---: | --- |
| **Underlying Epistemic Value** | 9 / 10 | 9.5 / 10 | Uncorrelated with LLM errors; pre-registered SHA-256 track record; explicit failure modes and interval calibration. |
| **Machine Discoverability** | 1 / 10 | 9 / 10 | Looks like a Unity 3D/VR repo; invisible to MCP registries, agent routers, and `llms.txt` crawlers. |
| **Protocol & Ergonomics** | 2 / 10 | 9 / 10 | Local script inside a Unity monorepo; lacks a sub-100ms typed MCP/HTTP endpoint. |
| **Output Calibration Trust** | 3 / 10 | 9 / 10 | `counterfactual_engine.py` returns uncalibrated heuristics while calibrated forecasts stay buried in static JSON. |
| **Overall Attractiveness** | **~2.5 / 10** | **~9 / 10** | High latent value; currently inaccessible and misaligned at the API boundary. |

### Why autonomous swarms *will* call `why-2` instead of just prompting an LLM

Per `THEORY-5.md` §5, token/thinking costs drop ~13× per year, so agents will **not** pay for generic LLM reasoning. They *will* call an external oracle for what a smarter model still cannot generate for itself:

1. **Uncorrelated Base Rates & Calibrated Uncertainty ("An Outsider"):** Nine homogeneous LLM judges are worth only ~2 independent votes (`THEORY-5.md` §5) because they err together. A deterministic, empirical reference-class + physical/institutional constraint oracle has *uncorrelated* errors and supplies `p10/p50/p90`, empirical coverage, and explicit abstention (`beats_naive: bool`).
2. **Auditable, Pre-Registered Track Record ("Yesterday"):** An LLM cannot retroactively fabricate a SHA-256-locked forecast register (`2026-12.sha256`) settled against real outcomes. Routing agents favor oracles with verifiable out-of-sample Brier scores.
3. **Visual Proof Bridge for Human Approvers:** Swarms run autonomously, but humans approve budgets, trades, and escalations. Every JSON response can carry a `visual_url` linking straight to the corresponding interactive web view or Unity briefing card (dependency tree, clock backtest, or forecast plate) so an agent's probabilistic determination arrives with immediate human-legible visual context.

---

## 3. Maximizing Visibility to Agentic Swarms

Grounded in `THEORY-5.md` §7's own cited findings:
- Plain, unambiguous tool descriptions win **72% of selections** vs. 20% chance (`arXiv:2602.18914v1`).
- Buying/calling agents pick the **first complete, immediate answer 60–100% of the time** (`arXiv:2510.25779`).
- *"To advertise to swarms is no matter of pictures and slogans. It is one page that a machine can read, one tool that answers at once, and a record it can check."*

### Distribution & Discovery Architecture

1. **Decouple the Oracle from the Unity Monorepo**
   - Keep `why-2` as the visual studio and research source of truth.
   - Publish a thin, zero-Unity, standalone package + hosted service (e.g., `why-oracle` / `why-mcp`) on **PyPI**, **npm**, and **Docker** bundling only the exported JSON artifacts (~3–5 MB) and pure-Python law/forecast evaluators.

2. **Ship First-Class MCP Server + OpenAPI 3.1 REST API (6 Atomic, <100ms Tools)**
   - Register in the **Official MCP Registry** (`registry.modelcontextprotocol.io`), Smithery, Glama, PulseMCP, Apify Store, and OpenAI/Anthropic connector directories.
   - Keep tool descriptions factual, concise, and explicit about inputs, outputs, and empirical accuracy:
     - `forecast_series(series_id, horizon)` — calibrated `p10/p50/p90`, empirical coverage, naive-baseline comparison, `beats_naive`, data provenance.
     - `evaluate_law(law_id, params)` — executes the actual Python function in `Tools/laws/eras/*.py`, returns value + epistemic grade (`law|rule|model|conjecture|fell`) + measured check miss.
     - `entity_outlook(entity_id)` — locked survival/growth forecasts for the 44 firms, 29 states, CEOs, and state leaders (`today.json`, `said.json`, `expert_predictions.json`).
     - `causal_dependencies(node_id, depth, direction)` — typed upstream/downstream support graph from `graph.json`, explicitly marked as structural mechanism rather than shock-direction predictor (`53/100` historical accuracy).
     - `supply_halt_impact(node_or_region)` — downstream exposure from `chain.json` + `future.json` + `stops` directional signal (`18/21` harm-vs-no-harm, with magnitude caveat).
     - `upcoming_catalysts(start_date, end_date, domain)` — fixed 78-event regulatory, earnings, and election calendar from `months.json`.
   - **Standard response envelope** on every call:
     ```json
     {
       "result": {},
       "epistemic_status": "backtested | locked_forecast | structural_only | heuristic_approx",
       "calibration": {
         "beats_naive": true,
         "interval_80_coverage": 0.85,
         "register_sha256": "...",
         "known_blindspots": ["cannot foresee exogenous regime turns"]
       },
       "sources": ["..."],
       "visual_url": "https://<host>/views/..."
     }
     ```

3. **Machine-Readable Web Surface ("Write for the agent")**
   - `/llms.txt` and `/llms-full.txt`: concise capability catalog, exact schemas, latency, live calibration stats, and auth/pricing.
   - `/.well-known/agent.json` (A2A Agent Card) and `/.well-known/openapi.json` (OpenAPI 3.1).
   - Zero-JS, zero-CAPTCHA static HTML + raw `.json` mirrors of the locked register, settlement tables, and interactive web views (`Docs/theory/clocks/index.html`, `six-months/index.html`, `why/index.html`, `year/index.html`) with `ETag` caching.

4. **Public Benchmarks & Live Settled Scorecards**
   - Publish versioned dataset snapshots (`why-empirical-laws`, `why-causal-graph`, `why-locked-forecasts-2026-12`) to **HuggingFace Datasets** and **GitHub Releases**.
   - Automate `Tools/laws/now/settle.py`, `Tools/laws/today/settle.py`, and `Tools/frontier/predict/register/score.py` to publish a continuously updated, cryptographically verifiable `GET /v1/track-record` endpoint as 2027 outcomes settle.

---

## 4. Monetization Strategy (Aligned with `THEORY-5.md`)

Key empirical constraints already established inside `THEORY-5.md` §6–7:
- **Pure agent-to-agent micropayments (x402 alone) are too small in 2027:** ~\$5k–\$11k/month total organic agent spend globally across ~88 earning sellers (`forecasts-2027.json` assigns only 20–35% odds of breakout in 2027).
- **Static facts & generic tools face 75–90% giant-platform commoditization risk.**
- **Where money actually concentrates:** *"Write for the agent, charge its owner."* Highest-earning defensible streams are **Checking & tests** (median \$310k/mo among tracked paid sellers), **Fresh/maintained data**, **Data nobody else has**, and **a record that grows by use** (11 of 17 successful small-team moats in the 58-throat study).

### Recommended 3-Tier Hybrid Funnel

| Tier | Payer | Pricing | Offering | Strategic Role |
| --- | --- | --- | --- | --- |
| **1. Open Discovery + Metered Burst** | Agents & individual developers | Free tier (e.g., 1,000 req/mo) + optional **x402 / pay-per-call** (\$0.001–\$0.01/call) | Historical causal graph, 291 executable laws, public locked register, live `/v1/track-record`, basic web visual links. | Zero-friction adoption so swarms pick `why-2` first; captures wallet-native agents without depending on x402 for core revenue. |
| **2. Pro / Swarm Operator API** *(Near-term cash flow)* | Quant/macro desks, AI startups, strategy & research swarm operators | **\$99–\$499/mo** + metered compute overage (Stripe + Anthropic/OpenAI connector billing) | Continuously updated H1/H2 series & catalyst calendars; **custom private-graph counterfactuals** (upload company supply chain or portfolio for `stops`/`future.json` shock sweeps & 15,974-firm analog matching); shareable **visual briefing cards** for human stakeholders. | Monetizes *freshness*, *private-state simulation*, and *human-ready visual proof* paid by the human org running the swarm. |
| **3. Enterprise Pre-Execution Risk Gate + Visual Cockpit** *(Highest margin & true moat)* | Engineering/AI-ops leaders, risk & compliance teams (natural bundle with Primitive) | **\$2k–\$25k+/mo** (platform + audited action volume) | Pre-execution causal/base-rate risk gate (code/infra/financial action -> calibrated risk + blast radius + signed audit receipt) + interactive **Unity/Web/Quest executive war-room** visualizing live swarm actions on the causal/economic topology. | Lands in **Checking & tests** and compounds the #1 moat (**"Yesterday"**): every gated agent action + observed outcome builds a proprietary longitudinal calibration dataset no LLM can replicate. |

---

## 5. Cloud Session Execution Plan

### Guardrails (from `AGENTS.md` & `Docs/handoff/README.md`)
- Work from the repository root and **preserve all Unity `.meta` files** (do not move/delete files under `Assets/` without updating metadata).
- **Never commit secrets, API keys, or `~/.why-personal/` data**; this repo is public.
- **Maintain epistemic honesty:** every heuristic/judged estimate must be tagged `heuristic_approx` / `≈`, never conflated with backtested calibrated outputs.
- Do not touch locked forecast files (`2026-12.json`, `forecasts-2026-12.json`, `forecasts-2027-06.json`, `forecasts-2027.json`, `LOCK`, `*.sha256`).

### Ordered Implementation Phases

#### Phase 1 — Core Backtest-Wired Oracle Module (`Tools/oracle/`)
- [ ] Build a clean, zero-Unity Python package (`Tools/oracle/`) that loads `graph.json`, `laws.json`, `months.json`, `today.json`, `said.json`, `future.json`, `chain.json`, `expert_predictions.json`, and `2026-12.json` once at startup (sub-50ms query latency).
- [ ] Implement the 6 atomic query handlers (`forecast_series`, `evaluate_law`, `entity_outlook`, `causal_dependencies`, `supply_halt_impact`, `upcoming_catalysts`) plus `/v1/track-record` summary from the locked registers.
- [ ] Refactor `Tools/frontier/counterfactual_engine.py` to delegate graph/prior lookups to `Tools/oracle/` and explicitly tag its code-mutation dollar/MTTR estimator as `epistemic_status: "heuristic_approx"` until empirically calibrated on real incident logs.
- [ ] Add unit tests verifying schema integrity, SHA-256 lock verification, sub-100ms latency, and exact honesty caveats.

#### Phase 2 — Protocol & Discovery Layer (MCP + REST + Agent Surface)
- [ ] Expose `Tools/oracle/` via both:
  - **MCP Server** (stdio + Streamable HTTP) with crisp, benchmark-tested tool descriptions.
  - **FastAPI REST API** with auto-generated OpenAPI 3.1 (`/.well-known/openapi.json`).
- [ ] Add `/llms.txt`, `/llms-full.txt`, and `/.well-known/agent.json` (A2A Agent Card).
- [ ] Wire `visual_url` deep-links in every response pointing to static web views (`Docs/theory/clocks/`, `six-months/`, `why/`, `year/`) or rendered view cards.
- [ ] Package a lightweight `pyproject.toml` + `Dockerfile` (excluding Unity `Assets/` bloat, bundling only required data JSONs and `Tools/laws/eras/*.py`).

#### Phase 3 — Live Settlement & Market Tests
- [ ] Add a GitHub Action / scheduled runner invoking `settle.py --due` and `score.py 2026-12 due` to surface upcoming settlements and update the live calibration scorecard.
- [ ] Add API-key rate limiting + Stripe metering hooks (and optional HTTP `402` / x402 payment header middleware for anonymous burst calls).
- [ ] Prepare 3 focused landing/integration tests (per `THEORY-5.md` §6) to validate human buyer willingness to pay:
  1. **Coding-agent pre-merge risk gate** (Primitive / CI integration).
  2. **Macro + catalyst-calendar + calibrated base-rate MCP** for quant/research swarms.
  3. **Supply-chain halt counterfactual + executive visual brief** for enterprise ops/risk teams.
