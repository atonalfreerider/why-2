"""Tests for MOBIUS-1 + TypeSafe Jev dual-model classification & HITL refinement loop."""
from __future__ import annotations

import json
from pathlib import Path

from fastapi.testclient import TestClient

from Tools.oracle.api import create_app
from Tools.oracle.decisions import DecisionModelConfig, DualModelDecisionEngine


def test_jev_mobius_agreement_skips_hitl_and_disagreement_escalates(oracle, tmp_path: Path) -> None:
    def mock_jev(state, qs):
        return {
            "regime": {"choice": "politics", "confidence": 0.91, "probabilities": {"politics": 0.91, "sports": 0.09}},
            "risk_flag": {"probability": 0.88},
        }

    def mock_mobius(state, qs, model):
        return {
            "regime": {"choice": "politics", "confidence": 0.89, "probabilities": {"politics": 0.89, "sports": 0.11}},
            # Deliberate disagreement with Jev on risk_flag (0.31 vs 0.88)
            "risk_flag": {"probability": 0.31},
            # MOBIUS-only verify extension
            "grounding": {"verdict": "supported", "confidence": 0.93, "spans": [[0, 24]]},
        }

    engine = DualModelDecisionEngine(
        config=DecisionModelConfig(min_confidence=0.78, max_model_divergence=0.22),
        jev_caller=mock_jev,
        mobius_caller=mock_mobius,
        store_path=tmp_path / "hitl.jsonl",
        base_url="http://testserver",
    )
    app = create_app(oracle=oracle, decision_engine=engine, mount_mcp=True)

    payload = {
        "state": {"title": "Senate tariff vote bill", "text": "Congress considers a semiconductor tariff."},
        "questions": {
            "regime": {
                "type": "choice",
                "instructions": "Classify market domain.",
                "criteria": ["politics", "sports", "weather"],
            },
            "risk_flag": {
                "type": "noul",
                "instructions": "Does this contract carry high partisan predisposition skew?",
            },
            "grounding": {
                "type": "verify",
                "instructions": "Verify whether the text supports the tariff claim.",
            },
        },
        "domain": "prediction_markets",
    }

    with TestClient(app) as client:
        r = client.post("/v1/decisions/classify", json=payload)
        assert r.status_code == 200
        body = r.json()
        assert body["epistemic_status"] == "backtested"
        assert set(body["result"]["models_used"]) == {"typesafe-jev", "vllm-sr/mobius-1-flash"}

        decs = body["result"]["decisions"]
        # High-confidence agreement -> auto-accepted (no HITL)
        assert decs["regime"]["jev_mobius_agreed"] is True
        assert decs["regime"]["needs_hitl_refinement"] is False
        # MOBIUS verify extension succeeded cleanly
        assert decs["grounding"]["label"] == "supported"
        assert decs["grounding"]["needs_hitl_refinement"] is False
        # Jev (0.88) vs MOBIUS (0.31) disagreement -> escalated to HITL!
        assert decs["risk_flag"]["jev_mobius_agreed"] is False
        assert decs["risk_flag"]["needs_hitl_refinement"] is True
        hitl_id = decs["risk_flag"]["hitl_item_id"]
        assert hitl_id is not None

        # Verify item is in HITL queue
        q_resp = client.get("/v1/decisions/hitl/queue?status=pending")
        assert q_resp.status_code == 200
        assert q_resp.json()["pending_total"] == 1

        # Human operator refines label and updates threshold
        res_resp = client.post(
            f"/v1/decisions/hitl/{hitl_id}/resolve",
            json={
                "human_label": True,
                "reviewer": "analyst_1",
                "notes": "High partisan voter bias confirmed.",
                "updated_confidence_threshold": 0.85,
            },
        )
        assert res_resp.status_code == 200
        cal = res_resp.json()["calibration_summary"]
        assert cal["resolved_items"] == 1
        assert cal["per_model_accuracy"]["jev"]["accuracy"] == 1.0
        assert cal["per_model_accuracy"]["mobius"]["accuracy"] == 0.0
        assert cal["threshold_overrides"]["risk_flag"] == 0.85
        assert (tmp_path / "hitl.jsonl").exists()


def test_wide_menu_ece_warning_and_offline_honesty(oracle) -> None:
    # No live keys configured -> honest offline heuristic_approx fallback + HITL escalation
    engine = DualModelDecisionEngine(
        config=DecisionModelConfig(mobius_api_key="", jev_api_key="", mobius_url="https://app.vllm-sr.ai/v1/decisions"),
        base_url="http://testserver",
    )
    wide_opts = [f"option_{i}" for i in range(12)]
    env = engine.classify(
        state={"text": "option_3 semiconductor export control"},
        questions={
            "sector": {
                "type": "choice",
                "instructions": "Select sector.",
                "criteria": wide_opts,
            }
        },
    )
    assert env.epistemic_status == "heuristic_approx"
    assert env.result["offline_fallback"] is True
    assert env.calibration.beats_naive is False
    assert any("12 choice options" in w for w in env.result["warnings"])
    assert env.result["decisions"]["sector"]["needs_hitl_refinement"] is True
    assert "wide_choice_menu_ece_drift_check" in env.result["decisions"]["sector"]["hitl_reasons"]
