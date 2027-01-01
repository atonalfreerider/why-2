"""Story-Shield Debiasing, CEO Optimism Discounting, Anti-Signals & Apify Transcript Pipeline.

Core thesis ("Story Shield vs. Causality Laws"):
  Public signaling — CEO keynotes, podcast interviews, Twitter/X viral waves, analyst consensus —
  is incentive-shaped (a CEO must project optimism to recruit talent, motivate teams, and keep
  cost of capital low; social algorithms amplify outrage and vivid tail fears). Rather than
  ignoring human transcripts OR naively taking them at face value, CausalityIndex:
    1. Separates DIRECTIONAL signal (high value for operational CEOs with direct P&L skin in the
       game, e.g. chip CEOs keeping 10/15 promises with +1.0 mo median lag) from TIMELINE &
       MAGNITUDE OPTIMISM (discounted empirically via Tools/laws/now/data/promises.json and
       why-2's executable `overconfidence-gap` & `status-quo-inertia` laws).
    2. Models verified `poor` directional sources from Tools/laws/now/data/forecasters.json
       (e.g. `iea-sun` too-late; `ai-heads`, `musk`, `amodei`, `dalio`, `wef` too-early;
       `gartner`, `ark` uncalibrated) as bounded ANTI-SIGNALS or zero-weight noise.
    3. Connects to Apify Actors / Datasets (`APIFY_API_TOKEN`) to ingest public podcast and
       interview transcripts, extracts falsifiable forward claims (optionally verified by
       MOBIUS-1 + TypeSafe Jev with HITL escalation), and logs every claim into a private
       longitudinal settlement ledger ("Yesterday" moat).
"""
from __future__ import annotations

import datetime
import hashlib
import json
import math
import os
import re
import threading
import urllib.error
import urllib.request
from pathlib import Path
from typing import Any, Callable

from .decisions import DualModelDecisionEngine
from .engine import Why2Oracle
from .models import CalibrationInfo, ResponseEnvelope

APIFY_API_BASE = "https://api.apify.com/v2"
DEFAULT_APIFY_TRANSCRIPT_ACTOR = "streamers~youtube-scraper"

# Fallback sector optimism priors grounded directly in Tools/laws/now/data/promises.json
DEFAULT_SECTOR_PROMISE_PRIORS: dict[str, dict[str, Any]] = {
    "chip": {"kept": 10, "total": 15, "keep_rate": 0.6667, "median_months_late": 1.0, "horizon_multiplier": 1.12},
    "scale": {"kept": 7, "total": 15, "keep_rate": 0.4667, "median_months_late": 11.0, "horizon_multiplier": 1.55},
    "lab": {"kept": 6, "total": 15, "keep_rate": 0.4000, "median_months_late": 2.0, "horizon_multiplier": 1.35},
    "tesla": {"kept": 6, "total": 15, "keep_rate": 0.4000, "median_months_late": 6.5, "horizon_multiplier": 1.75},
    "power": {"kept": 2, "total": 8, "keep_rate": 0.2500, "median_months_late": 2.5, "horizon_multiplier": 1.65},
    "software": {"kept": 8, "total": 16, "keep_rate": 0.5000, "median_months_late": 3.0, "horizon_multiplier": 1.30},
    "macro_policy": {"kept": 6, "total": 14, "keep_rate": 0.4286, "median_months_late": 4.0, "horizon_multiplier": 1.40},
    "other": {"kept": 5, "total": 12, "keep_rate": 0.4167, "median_months_late": 4.0, "horizon_multiplier": 1.40},
}

INCENTIVE_CONFLICT_PENALTIES: dict[str, float] = {
    "none": 0.0,
    "team_motivation": 0.12,
    "recruiting": 0.15,
    "product_launch": 0.18,
    "fundraising_or_ipo": 0.28,
    "regulatory_lobbying": 0.25,
    "partisan_campaign": 0.35,
}

_FORWARD_CLAIM_RE = re.compile(
    r"(?i)\b(will|expect|predict|forecast|by\s+202[6-9]|by\s+203\d|within\s+\d+\s+(?:months?|years?)|"
    r"next\s+(?:quarter|year|six\s+months|12\s+months)|q[1-4]\s+202[6-9]|on\s+track\s+to|ship|launch|"
    r"reach\s+\$?\d|exceed\s+\d|surpass|double|cut\s+rates|recession|agi|autonomous|robotaxi)\b"
)
_HORIZON_MONTHS_RE = re.compile(r"(?i)\b(?:within|in)\s+(\d+(?:\.\d+)?)\s+(months?|years?|quarters?)\b")
_TARGET_YEAR_RE = re.compile(r"\b(202[7-9]|203[0-5])\b")
_INCENTIVE_CUES: tuple[tuple[str, str], ...] = (
    ("raising", "fundraising_or_ipo"),
    ("series ", "fundraising_or_ipo"),
    ("ipo", "fundraising_or_ipo"),
    ("valuation", "fundraising_or_ipo"),
    ("hiring", "recruiting"),
    ("join our team", "recruiting"),
    ("congress", "regulatory_lobbying"),
    ("regulation", "regulatory_lobbying"),
    ("tariff", "regulatory_lobbying"),
    ("announcement", "product_launch"),
    ("keynote", "product_launch"),
    ("election", "partisan_campaign"),
    ("voters", "partisan_campaign"),
)


def _clamp(v: float, lo: float, hi: float) -> float:
    return max(lo, min(hi, float(v)))


def _logit(p: float) -> float:
    pc = _clamp(p, 0.005, 0.995)
    return math.log(pc / (1.0 - pc))


def _sigmoid(x: float) -> float:
    if x >= 0:
        return 1.0 / (1.0 + math.exp(-min(50.0, x)))
    z = math.exp(max(-50.0, x))
    return z / (1.0 + z)


def _infer_sector(text: str, speaker_id: str | None = None) -> str:
    s = f"{speaker_id or ''} {text}".lower()
    if any(k in s for k in ("nvidia", "huang", "tsmc", "asml", "blackwell", "rubin", "gpu", "wafer", "chip", "fab")):
        return "chip"
    if any(k in s for k in ("tesla", "musk", "fsd", "robotaxi", "optimus", "cybercab", "spacex", "starship")):
        return "tesla"
    if any(k in s for k in ("openai", "altman", "anthropic", "amodei", "deepmind", "hassabis", "gpt", "claude", "agi", "model")):
        return "lab"
    if any(k in s for k in ("datacenter", "data center", "gigawatt", "capex", "hyperscaler", "azure", "aws", "stargate", "cluster")):
        return "scale"
    if any(k in s for k in ("nuclear", "grid", "solar", "smr", "reactor", "power plant", "substation", "electricity", "iea")):
        return "power"
    if any(k in s for k in ("fed ", "inflation", "cpi", "gdp", "recession", "tariff", "central bank", "rate cut")):
        return "macro_policy"
    if any(k in s for k in ("saas", "software", "agent", "developer", "api", "arr", "enterprise")):
        return "software"
    return "other"


def _infer_horizon_months(text: str, default_months: float = 12.0) -> float:
    m = _HORIZON_MONTHS_RE.search(text)
    if m:
        val = float(m.group(1))
        unit = m.group(2).lower()
        if unit.startswith("year"):
            return max(1.0, val * 12.0)
        if unit.startswith("quarter"):
            return max(1.0, val * 3.0)
        return max(1.0, val)
    ym = _TARGET_YEAR_RE.search(text)
    if ym:
        yr = int(ym.group(1))
        now_yr = datetime.datetime.now(datetime.timezone.utc).year
        return max(3.0, (yr - now_yr) * 12.0 + 6.0)
    if "next quarter" in text.lower():
        return 3.0
    if "next year" in text.lower():
        return 12.0
    if "six months" in text.lower() or "6 months" in text.lower():
        return 6.0
    return default_months


def _infer_incentive_context(text: str) -> str:
    low = text.lower()
    for cue, ctx in _INCENTIVE_CUES:
        if cue in low:
            return ctx
    return "team_motivation"


def _apify_post_json(url: str, payload: dict[str, Any], token: str, timeout: float = 30.0) -> Any:
    data = json.dumps(payload).encode("utf-8")
    req = urllib.request.Request(
        url,
        data=data,
        headers={
            "Authorization": f"Bearer {token}",
            "Content-Type": "application/json",
            "User-Agent": "causalityindex-apify/1.2",
        },
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def _apify_get_json(url: str, token: str, timeout: float = 20.0) -> Any:
    req = urllib.request.Request(
        url,
        headers={
            "Authorization": f"Bearer {token}",
            "User-Agent": "causalityindex-apify/1.2",
        },
    )
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


class StoryShieldSignalEngine:
    """Empirical Story-Shield debiaser, CEO optimism discount calculator, anti-signal ledger, and Apify transcript ingestor."""

    def __init__(
        self,
        oracle: Why2Oracle,
        decision_engine: DualModelDecisionEngine | None = None,
        ledger_path: Path | None = None,
        apify_token: str | None = None,
    ):
        self.oracle = oracle
        self.decision_engine = decision_engine
        self.ledger_path = ledger_path or (Path(__file__).resolve().parent / "data" / "speaker_claims_ledger.json")
        self._apify_token = apify_token if apify_token is not None else os.environ.get("APIFY_API_TOKEN", "").strip()
        self._lock = threading.Lock()
        self.sector_priors: dict[str, dict[str, Any]] = dict(DEFAULT_SECTOR_PROMISE_PRIORS)
        self.speakers: dict[str, dict[str, Any]] = {}
        self.claims: list[dict[str, Any]] = []
        self._load_empirical_priors()

    def _load_empirical_priors(self) -> None:
        # 1. Load Tools/laws/now/data/promises.json
        promises_path = self.oracle.store._resolve_optional_file(
            "now/data/promises.json", "Tools/laws/now/data/promises.json"
        )
        if promises_path and promises_path.exists():
            pr = json.loads(promises_path.read_text(encoding="utf-8"))
            kept = pr.get("kept") or {}
            lags = pr.get("middle_months_late_of_those_late_that_came") or {}
            for sec, pair in kept.items():
                if isinstance(pair, list) and len(pair) == 2 and pair[1] > 0:
                    kr = round(pair[0] / pair[1], 4)
                    lag = float(lags.get(sec) or 2.0)
                    # Convert empirical keep rate + median lag into horizon stretch multiplier
                    mult = round(1.0 + (1.0 - kr) * 0.65 + min(0.5, lag / 24.0), 3)
                    self.sector_priors[sec] = {
                        "kept": pair[0],
                        "total": pair[1],
                        "keep_rate": kr,
                        "median_months_late": lag,
                        "horizon_multiplier": mult,
                    }

        # 2. Load Tools/laws/now/data/forecasters.json (59 empirically graded sources)
        fc_path = self.oracle.store._resolve_optional_file(
            "now/data/forecasters.json", "Tools/laws/now/data/forecasters.json"
        )
        if fc_path and fc_path.exists():
            fc = json.loads(fc_path.read_text(encoding="utf-8"))
            for r in fc.get("records", []):
                sid = str(r.get("id") or "").strip().lower()
                if not sid:
                    continue
                grade = str(r.get("grade") or "not scored").lower()
                leans = str(r.get("leans") or "not known").lower()
                kind = str(r.get("kind") or "person").lower()
                archetype = self._classify_archetype(sid, kind, grade, leans)
                self.speakers[sid] = {
                    "id": sid,
                    "name": r.get("name", sid),
                    "kind": kind,
                    "field": r.get("field", ""),
                    "grade": grade,
                    "leans": leans,
                    "archetype": archetype,
                    "is_anti_signal": grade == "poor" and leans in ("too early", "too late"),
                    "directional_weight": self._base_directional_weight(archetype, grade),
                    "why": r.get("why", ""),
                }

        # 3. Overlay persisted runtime claims ledger if present
        if self.ledger_path.exists():
            try:
                saved = json.loads(self.ledger_path.read_text(encoding="utf-8"))
                self.claims = list(saved.get("claims", []))
            except Exception:  # noqa: BLE001
                pass

    @staticmethod
    def _classify_archetype(sid: str, kind: str, grade: str, leans: str) -> str:
        if sid in ("huang",):
            return "execution_ceo"
        if sid in ("altman", "amodei", "musk", "hassabis", "ai-heads"):
            return "visionary_ceo"
        if grade == "poor":
            return "anti_signal"
        if grade == "good":
            return "verified_forecaster"
        return "mixed_source"

    @staticmethod
    def _base_directional_weight(archetype: str, grade: str) -> float:
        return {
            "execution_ceo": 0.72,
            "verified_forecaster": 0.78,
            "visionary_ceo": 0.48,       # Directionally informative, requires strong timeline discount
            "mixed_source": 0.35,
            "anti_signal": -0.22,        # Bounded negative/inverse shift on proven directional lean
        }.get(archetype, 0.35)

    def _lookup_speaker(self, speaker_id_or_name: str) -> dict[str, Any]:
        raw = speaker_id_or_name.strip()
        low = raw.lower()
        if low in self.speakers:
            return self.speakers[low]
        for sp in self.speakers.values():
            if low in str(sp["name"]).lower() or low in sp["id"]:
                return sp
        # Unknown external CEO / founder defaults to execution/visionary neutral prior
        return {
            "id": re.sub(r"[^a-z0-9]+", "-", low).strip("-") or "unknown-speaker",
            "name": raw,
            "kind": "person",
            "field": "unknown",
            "grade": "unscored",
            "leans": "not known",
            "archetype": "unscored_ceo_or_operator",
            "is_anti_signal": False,
            "directional_weight": 0.45,
            "why": "Not yet in Tools/laws/now/data/forecasters.json; applying sector empirical prior until settled claims accumulate.",
        }

    def list_speaker_ledger(self, grade: str | None = None, only_anti_signals: bool = False) -> dict[str, Any]:
        items = list(self.speakers.values())
        if grade:
            items = [s for s in items if s["grade"] == grade.strip().lower()]
        if only_anti_signals:
            items = [s for s in items if s["is_anti_signal"] or s["grade"] == "poor"]
        items.sort(key=lambda s: (-abs(float(s["directional_weight"])), s["id"]))
        return {
            "total_speakers": len(self.speakers),
            "matched_count": len(items),
            "tracked_transcript_claims": len(self.claims),
            "apify_configured": bool(self._apify_token or os.environ.get("APIFY_API_TOKEN", "").strip()),
            "sector_promise_priors": self.sector_priors,
            "speakers": items,
        }

    def discount_ceo_claim(
        self,
        *,
        speaker: str,
        claim_text: str,
        sector: str | None = None,
        stated_horizon_months: float | None = None,
        stated_prob: float = 0.80,
        direction: str = "bullish_yes",
        incentive_context: str | None = None,
        skin_in_game: float = 0.7,
    ) -> ResponseEnvelope:
        """Separate directional operator truth from Story-Shield optimism & anti-signal skew."""
        sp = self._lookup_speaker(speaker)
        sec = (sector or _infer_sector(claim_text, sp["id"])).strip().lower()
        if sec not in self.sector_priors:
            sec = "other"
        sec_prior = self.sector_priors[sec]

        horizon_m = float(stated_horizon_months) if stated_horizon_months is not None else _infer_horizon_months(claim_text)
        horizon_m = max(0.5, min(240.0, horizon_m))
        p_stated = _clamp(stated_prob, 0.05, 0.99)
        incentive = (incentive_context or _infer_incentive_context(claim_text)).strip().lower()
        incentive_pen = INCENTIVE_CONFLICT_PENALTIES.get(incentive, 0.12)
        skin = _clamp(skin_in_game, 0.0, 1.0)

        # Execute real why-2 cognitive-bias laws from Tools/laws/eras/*.py
        law_funcs = self.oracle.store.law_funcs
        overconf_share = float(law_funcs["overconfidence-gap"](0.84))      # ~0.80 above-median illusion
        confirm_share = float(law_funcs["confirmation-filter"](2.0))       # ~0.667 congenial ratio
        sq_share = float(law_funcs["status-quo-inertia"](0.42, 2.0))       # institutional inertia

        keep_rate = float(sec_prior["keep_rate"])
        med_lag = float(sec_prior["median_months_late"])
        h_mult = float(sec_prior["horizon_multiplier"])

        # Speaker directional lean adjustment (too early -> longer lag; too late -> faster than stated)
        lean = sp["leans"]
        lean_mult = 1.25 if lean == "too early" else (0.82 if lean == "too late" else 1.0)
        adj_p50_months = round(max(horizon_m * 0.5, horizon_m * h_mult * lean_mult + (0.0 if lean == "too late" else med_lag * 0.5)), 1)
        adj_p10_months = round(max(0.5, horizon_m * (0.75 if lean == "too late" else 0.95)), 1)
        adj_p90_months = round(adj_p50_months * 1.85 + med_lag, 1)

        # Probability discount on hitting the EXACT stated deadline/target:
        # Shrinks stated confidence toward sector empirical keep-rate, penalized by motivational Story Shield
        base_blend = 0.55 * keep_rate + 0.45 * p_stated
        optimism_drag = (overconf_share - 0.5) * (0.55 + incentive_pen) * (1.15 - 0.35 * skin)
        if sp["archetype"] == "execution_ceo":
            optimism_drag *= 0.60
        elif sp["archetype"] == "verified_forecaster":
            optimism_drag *= 0.35

        # Anti-signal handling: e.g., IEA solar ("too late") or chronically early hype pundits
        is_anti = bool(sp["is_anti_signal"])
        dir_sign = 1.0 if direction.strip().lower() in ("bullish_yes", "yes", "up", "faster") else -1.0

        if is_anti and lean == "too late":
            # Systematic underestimate (e.g. IEA on solar) -> actual pace tends to BEAT their conservative claim
            p_debiased = _clamp(p_stated + 0.14 * (1.0 - p_stated), 0.05, 0.95)
            recommended_logit_shift = round(0.28 * dir_sign, 4)
            verdict = "anti_signal_too_late_inversion"
        elif is_anti and lean == "too early":
            # Systematic optimism / promotional miss -> heavy discount on stated deadline, modest directional retention if operator
            p_debiased = _clamp(base_blend - optimism_drag * 1.25, 0.05, 0.90)
            # Operator CEOs still keep partial directional value; pure pundits/hype groups get faded
            if sp["archetype"] == "visionary_ceo":
                recommended_logit_shift = round(0.18 * skin * dir_sign, 4)
                verdict = "directional_signal_heavy_timeline_discount"
            else:
                recommended_logit_shift = round(-0.22 * dir_sign, 4)
                verdict = "anti_signal_fade"
        else:
            p_debiased = _clamp(base_blend - optimism_drag, 0.05, 0.95)
            cred = max(0.1, float(sp["directional_weight"])) * (0.65 + 0.35 * skin) * (1.0 - incentive_pen)
            recommended_logit_shift = round(_clamp(cred * (_logit(p_debiased) * 0.35) * dir_sign, -0.65, 0.65), 4)
            verdict = (
                "high_credibility_operational_signal"
                if sp["archetype"] in ("execution_ceo", "verified_forecaster")
                else "story_shield_discounted_signal"
            )

        story_shield_discount_pts = round((p_stated - p_debiased) * 100.0, 2)

        return ResponseEnvelope(
            result={
                "speaker": sp,
                "claim_text": claim_text,
                "sector": sec,
                "sector_empirical_prior": sec_prior,
                "incentive_context": incentive,
                "skin_in_game_score": skin,
                "stated_horizon_months": horizon_m,
                "adjusted_delivery_window_months_approx": {
                    "p10": adj_p10_months,
                    "p50": adj_p50_months,
                    "p90": adj_p90_months,
                },
                "stated_claim_prob": round(p_stated, 4),
                "debiased_on_time_prob_approx": round(p_debiased, 4),
                "story_shield_discount_pct_pts": story_shield_discount_pts,
                "directional_truth_retained": sp["archetype"] in ("execution_ceo", "visionary_ceo", "verified_forecaster"),
                "recommended_market_logit_shift_approx": recommended_logit_shift,
                "signal_verdict": verdict,
                "causality_laws_invoked": {
                    "overconfidence-gap": round(overconf_share, 4),
                    "confirmation-filter": round(confirm_share, 4),
                    "status-quo-inertia": round(sq_share, 4),
                },
                "estimate_marker": "≈",
            },
            epistemic_status="heuristic_approx",
            calibration=CalibrationInfo(
                beats_naive=None,
                interval_80_coverage=None,
                register_sha256=None,
                empirical_note=(
                    f"≈ Grounded in Tools/laws/now/data/promises.json ({sec}: {sec_prior['kept']}/{sec_prior['total']} kept, "
                    f"median +{sec_prior['median_months_late']} mo late) and forecasters.json ({sp['id']}: grade={sp['grade']}, "
                    f"leans={sp['leans']}). Composite timeline & logit shift tagged heuristic_approx until >=50 extracted "
                    "transcript claims settle out-of-sample."
                ),
                known_blindspots=[
                    "CEO statements blend real private operational visibility (direction) with motivational/fundraising Story Shields (timing).",
                    "Unscored speakers inherit sector averages until they accumulate settled claims in the longitudinal ledger.",
                ],
            ),
            sources=[
                "Tools/laws/now/data/promises.json",
                "Tools/laws/now/data/forecasters.json",
                "Tools/laws/eras/mind.py (overconfidence-gap, confirmation-filter, status-quo-inertia)",
            ],
            visual_url=f"{self.oracle.base_url}/views/cards/benchmark",
        )

    def extract_claims_from_transcript(
        self,
        *,
        transcript_text: str,
        speaker: str,
        source_url: str = "",
        podcast_or_event: str = "",
        sector: str | None = None,
        skin_in_game: float = 0.7,
        use_decision_ensemble: bool = False,
        persist: bool = True,
    ) -> dict[str, Any]:
        """Extract falsifiable forward claims from a transcript and apply Story-Shield CEO discounts."""
        # Split into clean sentences
        sentences = [s.strip() for s in re.split(r"(?<=[.!?])\s+|\n+", transcript_text) if len(s.strip()) >= 25]
        extracted: list[dict[str, Any]] = []
        now_iso = datetime.datetime.now(datetime.timezone.utc).isoformat()

        for sent in sentences:
            if not _FORWARD_CLAIM_RE.search(sent):
                continue
            env = self.discount_ceo_claim(
                speaker=speaker,
                claim_text=sent[:360],
                sector=sector,
                skin_in_game=skin_in_game,
            )
            res = env.result
            claim_id = "clm_" + hashlib.sha256(f"{speaker}|{sent[:160]}".encode("utf-8")).hexdigest()[:12]

            ensemble_check = None
            if use_decision_ensemble and self.decision_engine is not None:
                ensemble_check = self.decision_engine.classify(
                    state={"speaker": speaker, "podcast": podcast_or_event, "claim": sent[:360]},
                    questions={
                        "falsifiable_claim": {
                            "type": "noul",
                            "instructions": "Is this statement a concrete, falsifiable forward prediction rather than vague branding?",
                        },
                        "incentive_bias": {
                            "type": "choice",
                            "instructions": "Primary Story-Shield incentive shaping this statement?",
                            "options": ["operational_fact", "team_motivation", "fundraising_hype", "partisan_spin"],
                        },
                    },
                    domain="ceo_transcript",
                ).result

            record = {
                "claim_id": claim_id,
                "ingested_at_utc": now_iso,
                "speaker": res["speaker"]["name"],
                "speaker_id": res["speaker"]["id"],
                "podcast_or_event": podcast_or_event,
                "source_url": source_url,
                "claim_text": sent[:360],
                "sector": res["sector"],
                "incentive_context": res["incentive_context"],
                "stated_horizon_months": res["stated_horizon_months"],
                "adjusted_delivery_window_months_approx": res["adjusted_delivery_window_months_approx"],
                "debiased_on_time_prob_approx": res["debiased_on_time_prob_approx"],
                "recommended_market_logit_shift_approx": res["recommended_market_logit_shift_approx"],
                "signal_verdict": res["signal_verdict"],
                "ensemble_verification": ensemble_check,
            }
            extracted.append(record)
            if len(extracted) >= 20:
                break

        if persist and extracted:
            with self._lock:
                existing_ids = {c["claim_id"] for c in self.claims}
                for rec in extracted:
                    if rec["claim_id"] not in existing_ids:
                        self.claims.append(rec)
                        existing_ids.add(rec["claim_id"])
                self._persist_ledger()

        return {
            "speaker": speaker,
            "podcast_or_event": podcast_or_event,
            "source_url": source_url,
            "sentences_scanned": len(sentences),
            "claims_extracted": len(extracted),
            "claims": extracted,
            "epistemic_status": "heuristic_approx",
        }

    def ingest_from_apify(
        self,
        *,
        speaker: str,
        actor_id: str = DEFAULT_APIFY_TRANSCRIPT_ACTOR,
        actor_input: dict[str, Any] | None = None,
        dataset_id: str | None = None,
        podcast_or_event: str = "",
        sector: str | None = None,
        skin_in_game: float = 0.7,
        use_decision_ensemble: bool = False,
        persist: bool = True,
        post_fn: Callable[[str, dict[str, Any], str], Any] | None = None,
        get_fn: Callable[[str, str], Any] | None = None,
    ) -> dict[str, Any]:
        """Pull public podcast/interview transcripts via Apify REST API v2 and extract Story-Shield signals."""
        token = self._apify_token or os.environ.get("APIFY_API_TOKEN", "").strip()
        if not token and post_fn is None and get_fn is None:
            return {
                "live_apify_available": False,
                "error": "APIFY_API_TOKEN is not configured in the server environment.",
                "how_to_enable": "Set APIFY_API_TOKEN (never commit to Git) or pass raw `transcript_text` directly.",
                "claims_extracted": 0,
                "claims": [],
            }

        do_post = post_fn or _apify_post_json
        do_get = get_fn or _apify_get_json

        if dataset_id:
            url = f"{APIFY_API_BASE}/datasets/{dataset_id}/items?clean=true&limit=25"
            items = do_get(url, token)
        else:
            url = f"{APIFY_API_BASE}/acts/{actor_id}/run-sync-get-dataset-items?clean=true&timeout=60"
            items = do_post(url, actor_input or {}, token)

        if not isinstance(items, list):
            items = [items] if isinstance(items, dict) else []

        all_claims: list[dict[str, Any]] = []
        items_processed = 0
        for item in items[:25]:
            if not isinstance(item, dict):
                continue
            text = (
                item.get("transcript")
                or item.get("text")
                or item.get("subtitlesText")
                or item.get("description")
                or ""
            )
            if isinstance(text, list):
                text = " ".join(str(seg.get("text", seg) if isinstance(seg, dict) else seg) for seg in text)
            text = str(text).strip()
            if not text:
                continue
            items_processed += 1
            res = self.extract_claims_from_transcript(
                transcript_text=text,
                speaker=str(item.get("speaker") or speaker),
                source_url=str(item.get("url") or item.get("videoUrl") or ""),
                podcast_or_event=str(item.get("title") or podcast_or_event),
                sector=sector,
                skin_in_game=skin_in_game,
                use_decision_ensemble=use_decision_ensemble,
                persist=persist,
            )
            all_claims.extend(res["claims"])

        return {
            "live_apify_available": True,
            "actor_id": None if dataset_id else actor_id,
            "dataset_id": dataset_id,
            "items_processed": items_processed,
            "claims_extracted": len(all_claims),
            "claims": all_claims,
            "epistemic_status": "heuristic_approx",
        }

    def _persist_ledger(self) -> None:
        self.ledger_path.parent.mkdir(parents=True, exist_ok=True)
        self.ledger_path.write_text(
            json.dumps(
                {
                    "updated_at_utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                    "claims": self.claims[-1000:],
                },
                indent=2,
                ensure_ascii=False,
            )
            + "\n",
            encoding="utf-8",
        )
