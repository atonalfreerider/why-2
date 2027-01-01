"""Typed Pydantic v2 schemas for the why-2 probabilistic cause-effect oracle.

Every query response uses the same standard ResponseEnvelope so calling agents
can reliably inspect `epistemic_status`, `calibration`, `sources`, and
`visual_url` without parsing free-form prose.
"""
from __future__ import annotations

from typing import Any, Literal

from pydantic import BaseModel, Field

EpistemicStatus = Literal[
    "backtested",
    "locked_forecast",
    "structural_only",
    "heuristic_approx",
]


class CalibrationInfo(BaseModel):
    """Empirical calibration and epistemic honesty metadata attached to every response."""

    beats_naive: bool | None = Field(
        default=None,
        description=(
            "Whether this model beat the strongest naive baseline in out-of-sample backtests. "
            "False means the model tied or lost to naive; None means not yet tested out-of-sample."
        ),
    )
    interval_80_coverage: float | None = Field(
        default=None,
        ge=0.0,
        le=1.0,
        description="Measured empirical capture rate of nominal 80% intervals (e.g. 0.85 = 85%).",
    )
    register_sha256: str | None = Field(
        default=None,
        description="SHA-256 hash of the locked forecast register or experiment manifest backing this result.",
    )
    relative_error_vs_naive: float | None = Field(
        default=None,
        description="Backtested error ratio relative to naive baseline (<1.0 beats naive; >1.0 loses).",
    )
    empirical_note: str | None = Field(
        default=None,
        description="Plain-language summary of empirical validation or why this output is uncalibrated.",
    )
    known_blindspots: list[str] = Field(
        default_factory=list,
        description="Explicit documented failure modes and scope limits for this query.",
    )


class ResponseEnvelope(BaseModel):
    """Standard response envelope returned by all why-2 oracle tools and REST endpoints."""

    result: dict[str, Any] = Field(description="Structured query result payload.")
    epistemic_status: EpistemicStatus = Field(
        description=(
            "Epistemic class: 'backtested' (empirically scored out-of-sample), "
            "'locked_forecast' (SHA-256 pre-registered forward forecast awaiting settlement), "
            "'structural_only' (mechanism/dependency structure without calibrated directional prediction), "
            "or 'heuristic_approx' (uncalibrated estimate marked with ≈)."
        )
    )
    calibration: CalibrationInfo = Field(description="Calibration, naive comparison, and blindspots.")
    sources: list[str] = Field(default_factory=list, description="Primary data and literature provenance.")
    visual_url: str = Field(
        description="Human-legible HTML briefing card or interactive view URL for approvals and audit."
    )


class ForecastRequest(BaseModel):
    series_id: str = Field(description="Series identifier from months, year, predict, swarms, or 2026-12 register.")
    horizon: str | int | None = Field(
        default=None,
        description="Optional forecast horizon (e.g., '2027-06-30', '2027-11-30', or integer years 1..25 for predict series).",
    )


class EvaluateLawRequest(BaseModel):
    params: dict[str, Any] | None = Field(
        default=None,
        description="Keyword parameters for the Python @law function. Omit to execute the law's empirical @check case.",
    )


class SupplyHaltRequest(BaseModel):
    node_or_region: str = Field(
        description="Supply-chain node ID (e.g. 'tsmc', 'asml', 'oil') or region/zone code (e.g. 'TWN', 'Taiwan', 'CHN', 'hormuz')."
    )
    duration_months: int = Field(
        default=36,
        ge=1,
        le=36,
        description="Horizon in months (1..36) over which the ChainShock simulator tracks disruption and substitution.",
    )
    custom_graph: dict[str, Any] | None = Field(
        default=None,
        description=(
            "Optional Pro-tier private supply-chain overlay: {'nodes': [...], 'links': [...]} "
            "merged onto chain.json for company-specific counterfactuals."
        ),
    )


class CodeMutationGateRequest(BaseModel):
    category: str = Field(
        description=(
            "Mutation risk class: auth_bypass | validation_drop | test_gaming | pii_leak | "
            "retry_loop_dos | signature_break | exception_swallow | safe_refactor"
        )
    )
    blast_radius_nodes: int = Field(ge=0, description="Number of AST / call-graph nodes affected.")
    total_repo_nodes: int = Field(ge=1, description="Total AST / call-graph nodes in the repository.")
    touches_critical_chokepoint: bool = Field(
        default=False,
        description="Whether the mutation modifies an auth, billing, persistence, or network choke point.",
    )
    p_safe: float = Field(ge=0.0, le=1.0, description="Calibrated safety probability from upstream verifier (e.g. Jev).")
    agent_steps: int = Field(default=8, ge=1, le=500, description="Autonomous agent steps leading to this mutation.")
    monthly_revenue_at_risk_usd: float = Field(
        default=250_000.0,
        ge=0.0,
        description="Approximate monthly revenue exposed to the target service (USD).",
    )
    repo: str | None = Field(default=None, description="Optional repository identifier for signed audit receipts.")
    commit_sha: str | None = Field(default=None, description="Optional git commit SHA or PR reference.")
    files_changed: list[str] = Field(default_factory=list, description="Optional list of modified file paths.")


class RiskGateOutcomeRequest(BaseModel):
    receipt_id: str = Field(description="Audit receipt ID returned by POST /v1/risk-gate/code-mutation.")
    incident_occurred: bool = Field(description="Whether an actual production or staging incident occurred.")
    observed_loss_usd: float | None = Field(default=None, ge=0.0, description="Observed incident cost in USD, if any.")
    observed_mttr_hours: float | None = Field(default=None, ge=0.0, description="Observed engineering MTTR in hours.")
    notes: str = Field(default="", description="Optional post-mortem note for longitudinal calibration.")


class ClassifyEnsembleRequest(BaseModel):
    state: Any = Field(description="Structured JSON state or text to classify via TypeSafe Jev + MOBIUS-1.")
    questions: dict[str, dict[str, Any]] = Field(
        description=(
            "Named System-One / MOBIUS questions: core types (`choice`, `noul`, `score`) run on both "
            "TypeSafe Jev and MOBIUS-1; extensions (`extract`, `span`, `verify`, `relation`, `box`, `track`) run on MOBIUS-1."
        )
    )
    mode: Literal["ensemble", "jev", "mobius"] = Field(
        default="ensemble",
        description="Run dual-model ensemble (default), Jev only, or MOBIUS-1 only.",
    )
    min_confidence: float | None = Field(
        default=None,
        ge=0.5,
        le=0.99,
        description="Explicit pinned confidence threshold below which items escalate to HITL (default 0.78).",
    )
    max_divergence: float | None = Field(
        default=None,
        ge=0.01,
        le=0.9,
        description="Maximum allowed |p_jev - p_mobius| divergence before HITL escalation (default 0.22).",
    )
    domain: str = Field(default="general", description="Domain tag for HITL triage and calibration tracking.")


class HitlResolveRequest(BaseModel):
    human_label: Any = Field(description="Verified human ground-truth label/value for the escalated decision.")
    reviewer: str = Field(default="operator", description="Human reviewer identifier.")
    notes: str = Field(default="", description="Optional rationale or policy clarification.")
    updated_confidence_threshold: float | None = Field(
        default=None,
        ge=0.5,
        le=0.99,
        description="Optional refined confidence threshold to pin for future calls to this question ID.",
    )


class DebiasMarketRequest(BaseModel):
    title: str = Field(description="Prediction market contract question/title.")
    raw_yes_prob: float = Field(gt=0.0, lt=1.0, description="Observed Kalshi or Polymarket YES price in (0, 1).")
    venue: Literal["kalshi", "polymarket", "other"] = Field(default="polymarket")
    domain: str | None = Field(
        default=None,
        description="Optional domain override (politics|geopolitics|economics|ai_tech|crypto|weather|entertainment|sports|other).",
    )
    days_to_resolution: float = Field(default=60.0, gt=0.0, le=3650.0, description="Days remaining until contract settles.")
    volume_usd: float = Field(default=500_000.0, ge=0.0, description="Total traded dollar volume (used for liquidity & crowd-size weighting).")
    partisan_trader_skew: float = Field(
        default=0.0,
        ge=-1.0,
        le=1.0,
        description="Optional directional predisposition of the venue's trader base in [-1, +1] (+1 = traders emotionally favor YES; -1 = favor NO).",
    )
    salience_override: Literal["low", "normal", "high"] | None = Field(
        default=None,
        description="Optional override for headline vividness / availability-bias salience.",
    )
    incumbent_is_yes: bool | None = Field(
        default=None,
        description="Whether YES represents the status-quo / incumbent outcome (for status-quo-inertia).",
    )
    twitter_hype_score: float = Field(
        default=0.0,
        ge=-1.0,
        le=1.0,
        description="Signed viral Twitter/X narrative distortion in [-1, +1] (+1 = viral X narrative pushing YES).",
    )
    physical_confirmation: float = Field(
        default=0.0,
        ge=0.0,
        le=1.0,
        description="Confirmation from hard-to-fake physical/capital signals (AIS, ADS-B, CDS, FX, customs, grid) in [0, 1].",
    )
    cross_venue_prob: float | None = Field(
        default=None,
        gt=0.0,
        lt=1.0,
        description="Optional cross-venue or institutional anchor probability (e.g. Kalshi/SOFR/options vs Polymarket).",
    )
    ceo_signal_logit: float = Field(
        default=0.0,
        ge=-1.5,
        le=1.5,
        description="Optional debiased CEO/founder log-odds contribution from `/v1/signals/ceo-discount`.",
    )


class CeoDiscountRequest(BaseModel):
    speaker: str = Field(description="Speaker name or forecaster ID (e.g. 'huang', 'altman', 'musk', 'iea-sun', or any CEO name).")
    claim_text: str = Field(description="Public CEO/founder/analyst prediction or transcript excerpt.")
    sector: str | None = Field(default=None, description="Optional sector override (chip|scale|lab|tesla|power|software|macro_policy|other).")
    stated_horizon_months: float | None = Field(default=None, gt=0.0, le=240.0, description="Stated delivery/settlement horizon in months.")
    stated_prob: float = Field(default=0.80, gt=0.0, lt=1.0, description="Implied certainty of the speaker's public claim.")
    direction: Literal["bullish_yes", "bearish_no"] = Field(default="bullish_yes")
    incentive_context: str | None = Field(
        default=None,
        description="Story-Shield context (none|team_motivation|recruiting|product_launch|fundraising_or_ipo|regulatory_lobbying|partisan_campaign).",
    )
    skin_in_game: float = Field(default=0.70, ge=0.0, le=1.0, description="Degree of direct operational P&L accountability in [0, 1].")


class TranscriptIngestRequest(BaseModel):
    speaker: str = Field(description="Primary speaker name or ID.")
    transcript_text: str | None = Field(default=None, description="Raw podcast/interview/earnings transcript text (offline/direct mode).")
    apify_actor_id: str | None = Field(default=None, description="Optional Apify Actor ID (requires APIFY_API_TOKEN env var).")
    apify_dataset_id: str | None = Field(default=None, description="Optional existing Apify Dataset ID to pull transcript items from.")
    apify_input: dict[str, Any] | None = Field(default=None, description="Optional input JSON passed to the Apify Actor.")
    podcast_or_event: str = Field(default="", description="Podcast, conference, or earnings call title.")
    source_url: str = Field(default="", description="Public source URL.")
    sector: str | None = Field(default=None)
    skin_in_game: float = Field(default=0.70, ge=0.0, le=1.0)
    use_decision_ensemble: bool = Field(default=False, description="Optionally cross-verify extracted claims via MOBIUS-1 + TypeSafe Jev.")


class MarketResolutionRequest(BaseModel):
    market_id: str = Field(description="Tracked market ID (e.g. 'kalshi:gpt7' or 'polymarket:559652').")
    outcome: bool = Field(description="True if YES settled at $1, False if NO settled at $1.")
    raw_yes_prob: float | None = Field(default=None, gt=0.0, lt=1.0, description="Optional override for initial raw price.")
    debiased_yes_prob: float | None = Field(default=None, gt=0.0, lt=1.0, description="Optional override for initial debiased price.")
    notes: str = Field(default="", description="Settlement source or dispute note.")

