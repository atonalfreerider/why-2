"""Phase 1 tests: refactored Tools/frontier/counterfactual_engine.py delegation & honesty tags."""
from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path

from Tools.frontier.counterfactual_engine import Why2PredictionEngine


def test_counterfactual_engine_delegates_and_tags_heuristic_approx(oracle) -> None:
    eng = Why2PredictionEngine(oracle=oracle)
    res = eng.evaluate_code_mutation_counterfactual(
        category="auth_bypass",
        blast_radius_nodes=42,
        total_repo_nodes=670,
        touches_critical_chokepoint=True,
        p_safe=0.06,
    )
    assert res["epistemic_status"] == "heuristic_approx"
    assert res["estimate_marker"] == "≈"
    assert res["is_calibrated_on_incident_logs"] is False
    assert res["recommended_action"] == "HALT_AND_ESCALATE"
    assert res["calibration"]["beats_naive"] is False
    assert any("53/100" in b for b in res["calibration"]["known_blindspots"])
    # Verify future.json is actually used (audit fix)
    assert res["macro_tail_context_future_json"]["worlds"] == 200
    assert len(res["macro_tail_context_future_json"]["linked_events"]) >= 2
    assert res["visual_url"].startswith("http://testserver/views/cards/")


def test_counterfactual_causal_downstream_includes_disclaimer(oracle) -> None:
    eng = Why2PredictionEngine(oracle=oracle)
    reach = eng.causal_downstream(["choke-point", "error-threshold"], max_depth=2)
    assert reach["epistemic_status"] == "structural_only"
    assert reach["beats_naive"] is False
    assert "53/100" in reach["shock_direction_disclaimer"]
    assert reach["downstream_nodes_reached"] > 2
    assert len(reach["sample_typed_edges"]) > 0


def test_counterfactual_cli_demo_and_shock_json(tmp_path: Path) -> None:
    repo_root = Path(__file__).resolve().parents[3]
    p_demo = subprocess.run(
        [sys.executable, "Tools/frontier/counterfactual_engine.py", "--demo"],
        cwd=str(repo_root),
        capture_output=True,
        text=True,
        check=True,
    )
    data = json.loads(p_demo.stdout)
    assert data["epistemic_status"] == "heuristic_approx"
    assert data["recommended_action"] == "HALT_AND_ESCALATE"

    shock_file = tmp_path / "shock.json"
    shock_file.write_text(
        json.dumps(
            {
                "category": "safe_refactor",
                "blast_radius_nodes": 2,
                "total_repo_nodes": 670,
                "touches_critical_chokepoint": False,
                "p_safe": 0.96,
            }
        ),
        encoding="utf-8",
    )
    p_custom = subprocess.run(
        [sys.executable, "Tools/frontier/counterfactual_engine.py", "--shock-json", str(shock_file)],
        cwd=str(repo_root),
        capture_output=True,
        text=True,
        check=True,
    )
    data2 = json.loads(p_custom.stdout)
    assert data2["recommended_action"] == "AUTO_EXECUTE_LOCAL"
    assert data2["epistemic_status"] == "heuristic_approx"
