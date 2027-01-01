# `why-2` as a Probabilistic Cause-Effect Oracle & Counterfactual Engine

> **Oracle Package:** [Tools/oracle/](../../Tools/oracle/README.md) (zero-Unity FastAPI OpenAPI 3.1 REST + MCP v2 stdio/Streamable HTTP)  
> **Code-Mutation Facade:** [counterfactual_engine.py](../../Tools/frontier/counterfactual_engine.py) (oracle-backed; dollar/MTTR explicitly tagged `heuristic_approx`)  
> **Knowledge Base:** [graph.json](../../Assets/Resources/Data/graph/graph.json) (`1,038` nodes, `3,084` typed links) + [laws.json](../../Assets/Resources/Data/laws/laws.json) & `Tools/laws/eras/*.py` (`291` executable laws across `18` eras) + [months.json](../../Assets/Resources/Data/frontier/months.json) (`158` live series, `59` binary questions, `78` fixed dates) + [today.json](../../Assets/Resources/Data/laws/today.json) (`522` entity forecasts across `44` firms, `29` states, `83` heads) + [said.json](../../Assets/Resources/Data/frontier/said.json) (`835` locked plates) + [2026-12.json](../../Tools/frontier/predict/register/2026-12.json) (`106` SHA-256-locked register questions) + [chain.json](../../Assets/Resources/Data/frontier/chain.json) (`152`-node supply tree) + [future.json](../../Assets/Resources/Data/frontier/future.json) (`200`-world macro shock priors) + [expert_predictions.json](../../Assets/Resources/Data/frontier/expert_predictions.json) (`10` 2026–2029 founder-grounded forecast domains)

---

## Positioning: Uncorrelated Empirical Oracle for Autonomous Agent Swarms

Per [THEORY-5.md](THEORY-5.md) §5, token costs drop ~13× per year and nine homogeneous LLM judges are worth only ~2 independent votes because they err together. Autonomous swarms call **`why-2`** for what an LLM cannot fabricate for itself:

1. **Uncorrelated Base Rates & Calibrated Uncertainty ("An Outsider"):** Deterministic physical laws, institutional calendars, 300-peer firm analogs, and calibrated `p10/p50/p90` intervals with explicit empirical coverage and abstention (`beats_naive: bool`).
2. **Cryptographically Pre-Registered Track Record ("Yesterday"):** Seven SHA-256 `LOCK` / `.sha256` manifests verified live at `GET /v1/track-record` and audited weekly via GitHub Actions.
3. **Human Visual Proof Bridge:** Every JSON response includes a zero-JS `visual_url` briefing card plus cross-links to interactive static views (`/views/clocks/`, `/views/six-months/`, `/views/year/`, `/views/why/`) for human approvers.

---

## Epistemic Honesty Boundaries (Proven Edges vs. Documented Limits)

Every tool returns a standard `ResponseEnvelope` tagging `epistemic_status` (`backtested | locked_forecast | structural_only | heuristic_approx`):

- **Proven out-of-sample edges:**
  - External constants & reference-class laws beat naive in **67%** of `39` historical clocks vs. **27%** for curve fits ([THEORY-4.md](THEORY-4.md)).
  - Multi-horizon panel achieves **0.86** relative error across `3,893` series / `50,627` forecasts; one-year cross-tier series cut error ~29% vs. naive with **81%** capture on 80% intervals.
  - H1 6-month live series achieve **0.91** relative error across `565` past cases with **85%** capture on 80% intervals.
  - Institutional election calendars cut leader-survival error to **91%** of baseline (**83%** in democracies) across `11,279` leader-years; 300-peer firm analog matching achieves **90–93%** of baseline error.
- **Documented limits (surfaced directly in `calibration.known_blindspots`):**
  - Causal-graph link traversal (`causal_dependencies`) alone predicted shock direction only **53/100** (coin flip; [THEORY-5.md](THEORY-5.md) §4) → tagged `structural_only`, `beats_naive: false`.
  - Supply-chain halt simulation (`supply_halt_impact`) got **18/21** harm-vs-no-harm right, but its magnitude median miss (**4.7 pts**) ties naive cost-share ([STOPS.md](../../Tools/frontier/predict/stops/STOPS.md)) → `beats_naive: false` for magnitudes, reported as `≈` qualitative bands.
  - LLM reading models added **zero lift** over numerical baselines across `1,281` hidden historical cases ([reads/RESULT.md](../../Tools/laws/reads/RESULT.md)).
  - Pre-execution code-mutation dollar/MTTR risk gate (`POST /v1/risk-gate/code-mutation` and `counterfactual_engine.py`) uses uncalibrated heuristic multipliers until trained on real incident logs → explicitly tagged `heuristic_approx` (`≈`, `beats_naive: false`), with longitudinal outcome logging (`POST /v1/risk-gate/outcomes`) to build an empirical record over time.

---

## Protocols & Distribution

- **MCP v2 Server:** `why-oracle-mcp --transport stdio` or Streamable HTTP at `POST /mcp` ([server.json](../../Tools/oracle/registry/server.json))
- **OpenAPI 3.1 REST API:** `why-oracle serve` (`/.well-known/openapi.json`, `/llms.txt`, `/llms-full.txt`, `/.well-known/agent.json`, `/robots.txt`)
- **MOBIUS-1 + TypeSafe Jev HITL Ensemble:** Dual System-One classification ([decisions.py](../../Tools/oracle/decisions.py)) pairing proprietary TypeSafe Jev with Apache-2.0 MOBIUS-1 (`/v1/decisions`, core + 6 extensions, 64/128 cross-question batch cap, pinned confidence thresholds) and disagreement-driven Human-in-the-Loop refinement (`POST /v1/decisions/classify`, `/v1/decisions/hitl/*`).
- **Agentic DDoS Hardening & Mousetrap:** Multi-axis swarm rate limiting (IP + `/24` subnet + fingerprint), OWASP AISVS prompt-injection guard, Anubis-style SHA-256 Proof-of-Work (`X-Why2-PoW`), honeytoken canary keys, and zero-LLM-cost Nepenthes/Iocaine labyrinth tarpit ([security.py](../../Tools/oracle/security.py)).
- **Periodic Kalshi & Polymarket Cognitive-Bias Debiasing:** Scheduled 6-hour sync ([oracle-market-sync.yml](../../.github/workflows/oracle-market-sync.yml)) + causal log-odds debiaser ([markets.py](../../Tools/oracle/markets.py)) invoking 7 executable `why-2` cognitive-bias laws (`tail-overweight`, `present-bias`, `in-group-bias`, `confirmation-filter`, `availability-bias`, `status-quo-inertia`, `overconfidence-gap`) grounded in `arXiv:2602.19520` and `arXiv:2609.12878`, with live out-of-sample Brier scoring comparing raw market prices vs. debiased outputs.
- **Zero-Unity Packaging:** [pyproject.toml](../../pyproject.toml) + [Dockerfile](../../Dockerfile) (bundles only ~5 MB of JSON corpora + 18 Python era modules + static views)
- **3 Market-Validation Integrations:** [coding_agent_gate.py](../../Tools/oracle/integrations/coding_agent_gate.py), [quant_swarm_brief.py](../../Tools/oracle/integrations/quant_swarm_brief.py), and [supply_chain_brief.py](../../Tools/oracle/integrations/supply_chain_brief.py).
