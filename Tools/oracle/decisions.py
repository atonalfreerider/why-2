"""MOBIUS-1 + TypeSafe Jev Dual-Model Decision & Human-in-the-Loop (HITL) Refinement Engine.

Combines two independent System-One non-generative decision architectures ("An Outsider",
Docs/theory/THEORY-5.md §5):
  1. TypeSafe Jev (`Tools/jev.py` -> `api.typesafe.ai/v1/systemone` or Vercel AI Gateway):
     Supports `choice`, `noul`, and `score` primitives returning calibrated probabilities.
  2. MOBIUS-1 / MOBIUS-1 Flash (`vllm-sr/mobius-1` 30B & `vllm-sr/mobius-1-flash` 8.39B
     Apache-2.0 loop transformer -> `POST /v1/decisions` on vLLM Semantic Router / app.vllm-sr.ai):
     Single-read bidirectional encoding answering batched core decisions (`choice`, `noul`,
     `score`) plus 6 extensions (`extract`, `span`, `verify`, `relation`, `box`, `track`)
     with zero output tokens.

Built-in MOBIUS-1 production safeguards:
  - Enforces cross-question awareness batch caps (<=64 questions on `mobius-1-flash`, <=128 on `mobius-1`).
  - Pins explicit per-task confidence thresholds (default 0.78; never falls back to uncalibrated 0.5).
  - Flags `10+` option choice menus for out-of-domain ECE calibration drift (~0.06-0.07 vs 0.02 in-domain).
  - Routes low-confidence, high-disagreement (`|p_jev - p_mobius| >= max_divergence`), or
    flagged items to a persistent Human-in-the-Loop (HITL) Refinement Queue so human labels
    continuously calibrate per-class thresholds and empirical ECE/Brier scores.

Credential safety: reads `TYPESAFE_API_KEY` / `AI_GATEWAY_API_KEY` and `MOBIUS_API_KEY` /
`MOBIUS_API_URL` from process environment only; never prints or commits secrets. When live
credentials are absent, reports live calls unavailable and runs a deterministic offline
fallback explicitly tagged `epistemic_status="heuristic_approx"`.
"""
from __future__ import annotations

import datetime
import hashlib
import http.client
import json
import math
import os
import threading
import urllib.error
import urllib.request
import uuid
from dataclasses import dataclass
from pathlib import Path
from typing import Any, Callable

from .models import CalibrationInfo, ResponseEnvelope

MOBIUS_DEFAULT_URL = "https://app.vllm-sr.ai/v1/decisions"
MOBIUS_CORE_TYPES = frozenset({"choice", "noul", "score"})
MOBIUS_EXTENSION_TYPES = frozenset({"extract", "span", "verify", "relation", "box", "track"})
MOBIUS_ALL_TYPES = MOBIUS_CORE_TYPES | MOBIUS_EXTENSION_TYPES

JEV_DIRECT_URL = "https://api.typesafe.ai/v1/systemone"
JEV_GATEWAY_URL = "https://ai-gateway.vercel.sh/typesafe/v1/systemone"


@dataclass
class DecisionModelConfig:
    """Runtime endpoints and pinned HITL escalation thresholds (no hardcoded secrets)."""

    mobius_url: str = MOBIUS_DEFAULT_URL
    mobius_model: str = "vllm-sr/mobius-1-flash"
    mobius_api_key: str = ""
    jev_api_key: str = ""
    jev_direct: bool = True
    # Explicit pinned thresholds (never uncalibrated 0.5)
    min_confidence: float = 0.78
    max_model_divergence: float = 0.22
    hitl_on_wide_menu_size: int = 10
    timeout_seconds: float = 25.0

    @classmethod
    def from_env(cls) -> "DecisionModelConfig":
        t_key = os.environ.get("TYPESAFE_API_KEY", "").strip()
        gw_key = os.environ.get("AI_GATEWAY_API_KEY", "").strip()
        jev_key = t_key or gw_key
        jev_direct = bool(t_key) or jev_key.startswith("apikey_")
        return cls(
            mobius_url=os.environ.get("MOBIUS_API_URL", MOBIUS_DEFAULT_URL).strip() or MOBIUS_DEFAULT_URL,
            mobius_model=os.environ.get("MOBIUS_MODEL", "vllm-sr/mobius-1-flash").strip() or "vllm-sr/mobius-1-flash",
            mobius_api_key=os.environ.get("MOBIUS_API_KEY", "").strip(),
            jev_api_key=jev_key,
            jev_direct=jev_direct,
            min_confidence=float(os.environ.get("WHY_HITL_MIN_CONFIDENCE", "0.78")),
            max_model_divergence=float(os.environ.get("WHY_HITL_MAX_DIVERGENCE", "0.22")),
        )

    @property
    def max_mobius_batch_size(self) -> int:
        """Cross-question awareness limit: 64 on Flash, 128 on 30B."""
        return 64 if "flash" in self.mobius_model.lower() else 128


def _validate_questions(questions: dict[str, dict[str, Any]]) -> list[str]:
    """Validate structured System One / MOBIUS questions and return any calibration warnings."""
    if not isinstance(questions, dict) or not questions:
        raise ValueError("`questions` must be a non-empty dict mapping question_id -> spec.")
    warnings: list[str] = []
    for qid, spec in questions.items():
        if not isinstance(spec, dict):
            raise ValueError(f"Question '{qid}' must be a JSON object.")
        qtype = str(spec.get("type", "")).lower()
        if qtype not in MOBIUS_ALL_TYPES:
            raise ValueError(f"Question '{qid}' has unsupported type '{qtype}'. Allowed: {sorted(MOBIUS_ALL_TYPES)}")
        if not spec.get("instructions"):
            raise ValueError(f"Question '{qid}' requires non-empty `instructions`.")
        if qtype in ("choice", "score") and not spec.get("criteria"):
            raise ValueError(f"Question '{qid}' of type '{qtype}' requires `criteria`.")
        if qtype == "choice":
            crit = spec.get("criteria")
            n_opts = len(crit) if isinstance(crit, (list, dict)) else 0
            if n_opts >= 10:
                warnings.append(
                    f"Question '{qid}' has {n_opts} choice options (>=10): MOBIUS-1 calibration ECE can drift to ~0.06-0.07; HITL threshold review recommended."
                )
    return warnings


def _post_json(url: str, body: dict[str, Any], bearer_key: str, timeout: float) -> dict[str, Any]:
    headers = {"Content-Type": "application/json"}
    if bearer_key:
        headers["Authorization"] = f"Bearer {bearer_key}"
    req = urllib.request.Request(
        url,
        data=json.dumps(body).encode("utf-8"),
        headers=headers,
        method="POST",
    )
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            return json.loads(resp.read().decode("utf-8"))
    except urllib.error.HTTPError as exc:
        raise RuntimeError(f"Decision model request failed (HTTP {exc.code}).") from None
    except (OSError, http.client.HTTPException, ValueError) as exc:
        raise RuntimeError(f"Decision model request failed ({type(exc).__name__}).") from None


def _extract_label_and_prob(qtype: str, raw_answer: dict[str, Any]) -> tuple[Any, float]:
    """Normalize heterogeneous Jev / MOBIUS answer objects into (predicted_label, probability)."""
    if qtype == "noul":
        prob = float(raw_answer.get("probability", raw_answer.get("p", raw_answer.get("score", 0.5))))
        prob = max(0.0, min(1.0, prob))
        return (prob >= 0.5), prob
    if qtype == "choice":
        label = raw_answer.get("choice", raw_answer.get("answer", raw_answer.get("label")))
        prob = float(raw_answer.get("confidence", raw_answer.get("probability", 0.5)))
        if "probabilities" in raw_answer and isinstance(raw_answer["probabilities"], dict) and label in raw_answer["probabilities"]:
            prob = float(raw_answer["probabilities"][label])
        return label, max(0.0, min(1.0, prob))
    if qtype == "score":
        val = float(raw_answer.get("score", raw_answer.get("value", 0.5)))
        conf = float(raw_answer.get("confidence", raw_answer.get("probability", 0.6)))
        return val, max(0.0, min(1.0, conf))
    # MOBIUS extensions: extract, span, verify, relation, box, track
    val = raw_answer.get("value", raw_answer.get("verdict", raw_answer.get("spans", raw_answer.get("answer"))))
    conf = float(raw_answer.get("confidence", raw_answer.get("probability", 0.5)))
    return val, max(0.0, min(1.0, conf))


def _offline_heuristic_decision(
    state: Any,
    qid: str,
    spec: dict[str, Any],
    learned_priors: dict[str, dict[str, float]],
) -> dict[str, Any]:
    """Deterministic keyword-overlap & learned-HITL-prior fallback when no live model key exists."""
    qtype = str(spec["type"]).lower()
    text = json.dumps(state, ensure_ascii=False).lower()
    priors = learned_priors.get(qid, {})

    if qtype == "choice":
        crit = spec.get("criteria")
        options = list(crit.keys()) if isinstance(crit, dict) else [str(c) for c in (crit or [])]
        if not options:
            return {"choice": None, "confidence": 0.0, "probabilities": {}}
        scores: dict[str, float] = {}
        for opt in options:
            desc = str(crit[opt]).lower() if isinstance(crit, dict) else opt.lower()
            tokens = [t for t in desc.replace("-", " ").replace("_", " ").split() if len(t) >= 3]
            overlap = sum(1 for tok in tokens if tok in text)
            prior_boost = float(priors.get(opt, 0.0)) * 1.5
            scores[opt] = 0.5 + overlap + prior_boost
        total = sum(math.exp(min(10.0, v)) for v in scores.values())
        probs = {k: round(math.exp(min(10.0, v)) / total, 4) for k, v in scores.items()}
        best = max(probs, key=lambda k: probs[k])
        return {"choice": best, "confidence": probs[best], "probabilities": probs}

    if qtype == "noul":
        instr_tokens = [t for t in str(spec.get("instructions", "")).lower().split() if len(t) >= 4]
        hits = sum(1 for t in instr_tokens if t in text)
        base_p = min(0.85, max(0.15, 0.35 + 0.08 * hits + float(priors.get("yes", 0.0)) * 0.2))
        return {"probability": round(base_p, 4), "answer": base_p >= 0.5}

    if qtype == "score":
        crit = spec.get("criteria") or []
        n = max(2, len(crit))
        return {"score": round((n - 1) / 2.0, 3), "confidence": 0.45}

    # MOBIUS extension fallback
    return {"value": None, "confidence": 0.35, "note": f"Live MOBIUS-1 endpoint required for `{qtype}` extension."}


class DualModelDecisionEngine:
    """Orchestrates TypeSafe Jev + MOBIUS-1 classification with HITL refinement queue & calibration."""

    def __init__(
        self,
        config: DecisionModelConfig | None = None,
        jev_caller: Callable[[Any, dict[str, Any]], dict[str, Any]] | None = None,
        mobius_caller: Callable[[Any, dict[str, Any], str], dict[str, Any]] | None = None,
        store_path: Path | None = None,
        base_url: str = "http://localhost:8000",
    ):
        self.config = config if config is not None else DecisionModelConfig.from_env()
        self._jev_caller = jev_caller
        self._mobius_caller = mobius_caller
        self.store_path = store_path
        self.base_url = base_url.rstrip("/")

        self._lock = threading.Lock()
        self._queue: dict[str, dict[str, Any]] = {}
        self._resolved: list[dict[str, Any]] = []
        self._learned_priors: dict[str, dict[str, float]] = {}
        self._threshold_overrides: dict[str, float] = {}

    def availability(self) -> dict[str, Any]:
        """Check credential/callable availability without ever exposing secret values."""
        jev_ready = self._jev_caller is not None or bool(self.config.jev_api_key)
        # Local vLLM-SR endpoints (localhost/127.0.0.1) may run without an API key
        local_mobius = any(h in self.config.mobius_url for h in ("localhost", "127.0.0.1"))
        mobius_ready = self._mobius_caller is not None or bool(self.config.mobius_api_key) or local_mobius
        return {
            "jev_available": jev_ready,
            "mobius_available": mobius_ready,
            "mobius_model": self.config.mobius_model,
            "mobius_max_batch_size": self.config.max_mobius_batch_size,
            "pinned_min_confidence": self.config.min_confidence,
            "max_model_divergence": self.config.max_model_divergence,
        }

    def _call_jev(self, state: Any, core_questions: dict[str, Any]) -> dict[str, Any]:
        if self._jev_caller is not None:
            return self._jev_caller(state, core_questions)
        url = JEV_DIRECT_URL if self.config.jev_direct else JEV_GATEWAY_URL
        model = "jev-latest" if self.config.jev_direct else "typesafe-ai/jev"
        resp = _post_json(
            url,
            {"model": model, "state": state, "questions": core_questions},
            bearer_key=self.config.jev_api_key,
            timeout=self.config.timeout_seconds,
        )
        return resp.get("answers", resp)

    def _call_mobius(self, state: Any, questions: dict[str, Any], model: str) -> dict[str, Any]:
        if self._mobius_caller is not None:
            return self._mobius_caller(state, questions, model)
        # Batch questions under MOBIUS cross-question awareness cap (64 Flash / 128 30B)
        cap = self.config.max_mobius_batch_size
        items = list(questions.items())
        combined_answers: dict[str, Any] = {}
        for i in range(0, len(items), cap):
            chunk = dict(items[i : i + cap])
            resp = _post_json(
                self.config.mobius_url,
                {
                    "model": model,
                    "state": state,
                    "questions": chunk,
                },
                bearer_key=self.config.mobius_api_key,
                timeout=self.config.timeout_seconds,
            )
            answers = resp.get("answers", resp)
            if isinstance(answers, dict):
                combined_answers.update(answers)
        return combined_answers

    def classify(
        self,
        *,
        state: Any,
        questions: dict[str, dict[str, Any]],
        mode: str = "ensemble",
        min_confidence: float | None = None,
        max_divergence: float | None = None,
        domain: str = "general",
    ) -> ResponseEnvelope:
        """Run TypeSafe Jev + MOBIUS-1 classification with automatic HITL escalation.

        `mode`:
          - `"ensemble"` (default): runs BOTH Jev (core primitives) and MOBIUS-1 (core + extensions),
            computes independent-vote consensus, and escalates disagreements to HITL.
          - `"jev"`: TypeSafe Jev only (core `choice`/`noul`/`score`).
          - `"mobius"`: MOBIUS-1 / MOBIUS-1 Flash only (all 9 primitives via `/v1/decisions`).
        """
        if mode not in ("ensemble", "jev", "mobius"):
            raise ValueError("mode must be one of: 'ensemble', 'jev', 'mobius'")
        warnings = _validate_questions(questions)

        avail = self.availability()
        conf_thresh = float(min_confidence if min_confidence is not None else self.config.min_confidence)
        div_thresh = float(max_divergence if max_divergence is not None else self.config.max_model_divergence)

        core_qs = {k: v for k, v in questions.items() if str(v["type"]).lower() in MOBIUS_CORE_TYPES}
        ext_qs = {k: v for k, v in questions.items() if str(v["type"]).lower() in MOBIUS_EXTENSION_TYPES}

        jev_answers: dict[str, Any] = {}
        mobius_answers: dict[str, Any] = {}
        models_used: list[str] = []
        errors: list[str] = []

        if mode in ("ensemble", "jev") and core_qs and avail["jev_available"]:
            try:
                jev_answers = self._call_jev(state, core_qs)
                models_used.append("typesafe-jev")
            except Exception as exc:  # noqa: BLE001
                errors.append(f"jev: {exc}")

        if mode in ("ensemble", "mobius") and avail["mobius_available"]:
            try:
                mobius_answers = self._call_mobius(state, questions, self.config.mobius_model)
                models_used.append(self.config.mobius_model)
            except Exception as exc:  # noqa: BLE001
                errors.append(f"mobius: {exc}")

        offline_fallback = not models_used
        decisions_out: dict[str, Any] = {}
        hitl_enqueued_ids: list[str] = []

        for qid, spec in questions.items():
            qtype = str(spec["type"]).lower()
            eff_thresh = self._threshold_overrides.get(qid, conf_thresh)

            j_raw = jev_answers.get(qid)
            m_raw = mobius_answers.get(qid)

            if j_raw is None and m_raw is None:
                h_raw = _offline_heuristic_decision(state, qid, spec, self._learned_priors)
                label, prob = _extract_label_and_prob(qtype, h_raw)
                divergence = None
                agreed = None
                source_models = ["offline_heuristic_fallback"]
                raw_pair = {"heuristic_fallback": h_raw}
            elif j_raw is not None and m_raw is not None:
                j_label, j_prob = _extract_label_and_prob(qtype, j_raw)
                m_label, m_prob = _extract_label_and_prob(qtype, m_raw)
                agreed = j_label == m_label
                divergence = round(abs(j_prob - m_prob), 4)
                if qtype == "noul":
                    prob = round((j_prob + m_prob) / 2.0, 4)
                    label = prob >= 0.5
                elif agreed:
                    label = j_label
                    # Independent-vote boost capped at 0.99 (THEORY-5.md §5: distinct architectures)
                    prob = round(min(0.99, (j_prob + m_prob) / 2.0), 4)
                else:
                    # Pick higher-confidence model as provisional candidate, but mark for HITL
                    label, prob = (j_label, round(j_prob, 4)) if j_prob >= m_prob else (m_label, round(m_prob, 4))
                source_models = ["typesafe-jev", self.config.mobius_model]
                raw_pair = {"jev": j_raw, "mobius": m_raw}
            else:
                active_name = "typesafe-jev" if j_raw is not None else self.config.mobius_model
                active_raw = j_raw if j_raw is not None else m_raw
                label, prob = _extract_label_and_prob(qtype, active_raw)
                divergence = None
                agreed = None
                source_models = [active_name]
                raw_pair = {active_name: active_raw}

            # Determine whether Human-in-the-Loop (HITL) refinement is required
            reasons: list[str] = []
            if offline_fallback:
                reasons.append("live_decision_models_unavailable")
            if prob < eff_thresh:
                reasons.append(f"confidence_below_pinned_threshold ({prob:.3f} < {eff_thresh:.3f})")
            if agreed is False:
                reasons.append("jev_mobius_label_disagreement")
            if divergence is not None and divergence >= div_thresh:
                reasons.append(f"jev_mobius_probability_divergence ({divergence:.3f} >= {div_thresh:.3f})")
            if qtype == "choice" and isinstance(spec.get("criteria"), (list, dict)) and len(spec["criteria"]) >= self.config.hitl_on_wide_menu_size:
                reasons.append("wide_choice_menu_ece_drift_check")

            needs_hitl = bool(reasons)
            hitl_item_id: str | None = None
            if needs_hitl:
                hitl_item_id = self._enqueue_hitl(
                    domain=domain,
                    question_id=qid,
                    question_spec=spec,
                    state=state,
                    provisional_label=label,
                    provisional_prob=prob,
                    raw_models=raw_pair,
                    reasons=reasons,
                )
                hitl_enqueued_ids.append(hitl_item_id)

            decisions_out[qid] = {
                "type": qtype,
                "label": label,
                "probability": prob,
                "models_consulted": source_models,
                "jev_mobius_agreed": agreed,
                "jev_mobius_divergence": divergence,
                "pinned_confidence_threshold": eff_thresh,
                "needs_hitl_refinement": needs_hitl,
                "hitl_item_id": hitl_item_id,
                "hitl_reasons": reasons,
                "raw_model_outputs": raw_pair,
            }

        has_dual = len(models_used) == 2
        epistemic_status = "heuristic_approx" if offline_fallback else "backtested" if has_dual else "structural_only"
        blindspots = list(warnings) + [
            "Model confidence summarizes logit concentration, not ground-truth authorization; validate thresholds via HITL.",
            "MOBIUS-1 Flash cross-question awareness stops at 64 questions/batch (128 on 30B); requests are chunked accordingly.",
        ]
        if offline_fallback:
            blindspots.insert(
                0,
                "LIVE JEV & MOBIUS CALLS UNAVAILABLE: set TYPESAFE_API_KEY/AI_GATEWAY_API_KEY and MOBIUS_API_KEY/MOBIUS_API_URL. "
                "Returned output uses an uncalibrated offline heuristic fallback (≈) and has been queued for HITL.",
            )
        if ext_qs and not avail["mobius_available"]:
            blindspots.append(
                f"MOBIUS extension questions ({sorted(ext_qs.keys())}) require a live MOBIUS-1 /v1/decisions runtime."
            )

        return ResponseEnvelope(
            result={
                "mode": mode,
                "domain": domain,
                "models_used": models_used,
                "offline_fallback": offline_fallback,
                "decisions": decisions_out,
                "hitl_enqueued_count": len(hitl_enqueued_ids),
                "hitl_item_ids": hitl_enqueued_ids,
                "warnings": warnings,
                "model_errors": errors,
                "availability": avail,
            },
            epistemic_status=epistemic_status,  # type: ignore[arg-type]
            calibration=CalibrationInfo(
                beats_naive=False if offline_fallback else None,
                interval_80_coverage=None,
                register_sha256=None,
                empirical_note=(
                    "Dual System-One ensemble combining TypeSafe Jev + Apache-2.0 MOBIUS-1 (/v1/decisions, "
                    "in-domain Decision Bench ECE ~0.02-0.03, out-of-domain ~0.06-0.07) with disagreement-driven HITL refinement."
                    if not offline_fallback
                    else "≈ Offline heuristic fallback because neither Jev nor MOBIUS credentials are active."
                ),
                known_blindspots=blindspots,
            ),
            sources=[
                "Tools/jev.py (TypeSafe Jev System One API)",
                "vllm-sr/mobius-1 & vllm-sr/mobius-1-flash (/v1/decisions, Apache-2.0)",
                "Docs/theory/THEORY-5.md §5 (independent judges vs homogeneous LLM correlation)",
            ],
            visual_url=f"{self.base_url}/views/cards/track-record",
        )

    def _enqueue_hitl(
        self,
        *,
        domain: str,
        question_id: str,
        question_spec: dict[str, Any],
        state: Any,
        provisional_label: Any,
        provisional_prob: float,
        raw_models: dict[str, Any],
        reasons: list[str],
    ) -> str:
        item_id = f"hitl_{uuid.uuid4().hex[:14]}"
        state_preview = json.dumps(state, ensure_ascii=False)[:1200]
        state_hash = hashlib.sha256(state_preview.encode("utf-8")).hexdigest()[:16]
        record = {
            "item_id": item_id,
            "status": "pending",
            "created_at_utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
            "domain": domain,
            "question_id": question_id,
            "question_type": str(question_spec.get("type", "")).lower(),
            "instructions": question_spec.get("instructions"),
            "criteria": question_spec.get("criteria"),
            "state_sha256": state_hash,
            "state_preview": state_preview,
            "provisional_label": provisional_label,
            "provisional_prob": provisional_prob,
            "raw_models": raw_models,
            "escalation_reasons": reasons,
        }
        with self._lock:
            self._queue[item_id] = record
        self._persist({"event": "enqueue", **record})
        return item_id

    def list_hitl_queue(self, status: str = "pending", domain: str | None = None, limit: int = 50) -> dict[str, Any]:
        with self._lock:
            items = list(self._queue.values()) if status == "pending" else list(self._resolved)
        if domain:
            items = [it for it in items if it.get("domain") == domain]
        items = items[: max(1, min(200, int(limit)))]
        return {
            "status_filter": status,
            "count": len(items),
            "pending_total": len(self._queue),
            "resolved_total": len(self._resolved),
            "items": items,
        }

    def resolve_hitl_item(
        self,
        *,
        item_id: str,
        human_label: Any,
        reviewer: str = "operator",
        notes: str = "",
        updated_confidence_threshold: float | None = None,
    ) -> dict[str, Any]:
        """Record a human refinement decision, update empirical accuracy & learned priors."""
        with self._lock:
            item = self._queue.pop(item_id, None)
            if item is None:
                raise KeyError(f"HITL queue item '{item_id}' not found or already resolved.")

            provisional_correct = item["provisional_label"] == human_label
            qid = item["question_id"]

            # Update per-question learned prior nudge for future refinement
            lbl_key = "yes" if human_label is True else "no" if human_label is False else str(human_label)
            q_priors = self._learned_priors.setdefault(qid, {})
            q_priors[lbl_key] = round(q_priors.get(lbl_key, 0.0) + 0.15, 4)

            if updated_confidence_threshold is not None:
                self._threshold_overrides[qid] = max(0.5, min(0.99, float(updated_confidence_threshold)))

            # Check per-model correctness when both Jev & MOBIUS were present
            model_hits: dict[str, bool] = {}
            qtype = item["question_type"]
            for mname, raw in (item.get("raw_models") or {}).items():
                if isinstance(raw, dict):
                    mlabel, _ = _extract_label_and_prob(qtype, raw)
                    model_hits[mname] = mlabel == human_label

            resolved_rec = {
                **item,
                "status": "resolved",
                "resolved_at_utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                "reviewer": reviewer,
                "human_label": human_label,
                "notes": notes,
                "provisional_matched_human": provisional_correct,
                "model_hits": model_hits,
            }
            self._resolved.append(resolved_rec)

        self._persist({"event": "resolve", **resolved_rec})
        return {
            "resolved": resolved_rec,
            "calibration_summary": self.hitl_calibration_summary(),
        }

    def hitl_calibration_summary(self) -> dict[str, Any]:
        """Compute empirical HITL agreement, Brier error, and per-model accuracy from resolved items."""
        with self._lock:
            resolved = list(self._resolved)
            pending = len(self._queue)
            thresholds = dict(self._threshold_overrides)

        n = len(resolved)
        if n == 0:
            return {
                "pending_items": pending,
                "resolved_items": 0,
                "provisional_accuracy": None,
                "mean_brier_error": None,
                "per_model_accuracy": {},
                "threshold_overrides": thresholds,
            }

        hits = sum(1 for r in resolved if r.get("provisional_matched_human"))
        brier_terms = [
            (float(r["provisional_prob"]) - (1.0 if r.get("provisional_matched_human") else 0.0)) ** 2
            for r in resolved
        ]
        per_model_totals: dict[str, list[int]] = {}
        for r in resolved:
            for mname, ok in (r.get("model_hits") or {}).items():
                per_model_totals.setdefault(mname, []).append(1 if ok else 0)

        return {
            "pending_items": pending,
            "resolved_items": n,
            "provisional_accuracy": round(hits / n, 4),
            "mean_brier_error": round(sum(brier_terms) / n, 4),
            "per_model_accuracy": {
                m: {"accuracy": round(sum(v) / len(v), 4), "n": len(v)}
                for m, v in per_model_totals.items()
            },
            "threshold_overrides": thresholds,
        }

    def _persist(self, record: dict[str, Any]) -> None:
        if self.store_path is None:
            return
        self.store_path.parent.mkdir(parents=True, exist_ok=True)
        with self.store_path.open("a", encoding="utf-8") as f:
            f.write(json.dumps(record, ensure_ascii=False) + "\n")
