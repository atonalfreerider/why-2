"""Phase 3 tests: automated settlement runner, zero-Unity bundle, and 3 market integrations."""
from __future__ import annotations

from pathlib import Path

from Tools.oracle import Why2Oracle
from Tools.oracle.bundle import export_hf_datasets, export_static_surface, stage_runtime_bundle
from Tools.oracle.integrations.coding_agent_gate import run_coding_agent_gate
from Tools.oracle.integrations.quant_swarm_brief import run_quant_swarm_brief
from Tools.oracle.integrations.supply_chain_brief import (
    SAMPLE_ENTERPRISE_OVERLAY,
    run_supply_chain_executive_brief,
)
from Tools.oracle.settlement_runner import run_settlement_audit


def test_settlement_runner_executes_all_scripts_and_verifies_locks(tmp_path: Path) -> None:
    report = run_settlement_audit(target_year="2027", write_prefix=tmp_path / "settlement")
    assert report["all_locks_verified"] is True
    assert report["all_scripts_ok"] is True
    assert (tmp_path / "settlement.json").exists()
    assert (tmp_path / "settlement.md").exists()
    md = (tmp_path / "settlement.md").read_text(encoding="utf-8")
    assert "register_2026_12" in md
    assert "PASS" in md


def test_zero_unity_runtime_bundle_and_exports(oracle: Why2Oracle, tmp_path: Path) -> None:
    repo_root = Path(__file__).resolve().parents[3]
    bundle_dir = tmp_path / "bundle"
    info = stage_runtime_bundle(repo_root, bundle_dir, include_views=True)
    # Confirm lightweight zero-Unity footprint (< 15 MB, zero .unity / .png / .meta files)
    assert info["total_mb"] < 15.0
    assert not list(bundle_dir.rglob("*.unity"))
    assert not list(bundle_dir.rglob("*.meta"))

    # Boot a standalone oracle strictly from the zero-Unity bundle directory
    bundled_oracle = Why2Oracle(root=bundle_dir)
    tr = bundled_oracle.track_record(reverify_locks=True)
    assert tr.result["cryptographic_integrity"]["all_locks_verified"] is True
    assert bundled_oracle.evaluate_law("kepler-newton").result["grade"] == "law"
    assert bundled_oracle.forecast_series("metr-50-nov").result["p50"] > 0
    assert bundled_oracle.store.web_views_dir() is not None

    # Static surface export
    surf = export_static_surface(oracle, tmp_path / "surface")
    assert ".well-known/agent.json" in surf["files"]
    assert "llms.txt" in surf["files"]

    # HuggingFace dataset snapshot export
    ds = export_hf_datasets(oracle, tmp_path / "hf")
    assert set(ds["datasets"].keys()) == {
        "why-empirical-laws",
        "why-causal-graph",
        "why-locked-forecasts-2026-12",
    }
    for name in ds["datasets"]:
        assert (tmp_path / "hf" / name / "SHA256SUMS").exists()


def test_market_integration_1_coding_agent_pre_merge_gate(oracle: Why2Oracle) -> None:
    halt = run_coding_agent_gate(
        files_changed=["src/auth/jwt_validator.py", "src/billing/charge.py"],
        blast_radius_nodes=48,
        total_repo_nodes=670,
        p_safe=0.07,
        repo="primitive/payments",
        commit_sha="deadbeef",
        oracle=oracle,
    )
    assert halt["decision"] == "HALT_AND_ESCALATE"
    assert halt["exit_code"] == 1
    assert halt["receipt_verified"] is True
    assert halt["envelope"]["epistemic_status"] == "heuristic_approx"
    assert "heuristic_approx" in halt["pr_markdown"]

    ok = run_coding_agent_gate(
        files_changed=["docs/typo.md"],
        blast_radius_nodes=1,
        total_repo_nodes=670,
        p_safe=0.98,
        oracle=oracle,
    )
    assert ok["decision"] == "AUTO_EXECUTE_LOCAL"
    assert ok["exit_code"] == 0


def test_market_integration_2_quant_swarm_mcp_brief(oracle: Why2Oracle) -> None:
    brief = run_quant_swarm_brief(oracle=oracle)
    assert brief["cryptographic_track_record"]["all_locks_verified"] is True
    assert len(brief["calibrated_beats_naive_signals"]) >= 2
    assert len(brief["abstained_or_unsettled_signals"]) >= 1
    assert brief["catalysts"]["matched_count"] >= 1
    assert len(brief["entity_outlooks"]) == 2
    assert brief["law_crosscheck"]["law_id"] == "price-of-thought"


def test_market_integration_3_supply_chain_executive_brief(oracle: Why2Oracle, tmp_path: Path) -> None:
    html_out = tmp_path / "taiwan-exec-brief.html"
    brief = run_supply_chain_executive_brief(
        node_or_region="Taiwan",
        duration_months=24,
        custom_graph=SAMPLE_ENTERPRISE_OVERLAY,
        write_html_path=html_out,
        oracle=oracle,
    )
    assert brief["custom_overlay_applied"] is True
    assert any(n["id"] == "acme-ai-inference" for n in brief["custom_node_impacts"])
    assert len(brief["exposed_entity_outlooks"]) >= 1
    assert html_out.exists()
    html_text = html_out.read_text(encoding="utf-8")
    assert "18/21" in html_text
    assert "4.7" in html_text
    assert "<script" not in html_text.lower()
