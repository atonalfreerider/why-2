"""Phase 1 tests: core oracle handlers, schema integrity, SHA-256 locks, latency, and epistemic honesty."""
from __future__ import annotations

import math
import time

import pytest

from Tools.oracle import ResponseEnvelope, Why2Oracle


def test_all_seven_cryptographic_locks_verify(oracle: Why2Oracle) -> None:
    env = oracle.track_record(reverify_locks=True)
    assert isinstance(env, ResponseEnvelope)
    ci = env.result["cryptographic_integrity"]
    assert ci["all_locks_verified"] is True
    expected_manifests = {
        "register_2026_12",
        "now_h1_2027",
        "today_2026_12",
        "swarms_2027",
        "clocks_backtest",
        "year_ahead",
        "stops_experiment",
    }
    assert expected_manifests.issubset(set(ci["manifests"].keys()))
    for name, info in ci["manifests"].items():
        assert info["verified"] is True, f"Lock failed for {name}: {info}"
        assert info["checked_files"] >= 1
    assert len(ci["register_2026_12_sha256"]) == 64


def test_all_291_executable_laws_loaded(oracle: Why2Oracle) -> None:
    assert oracle.store.law_load_errors == {}
    assert len(oracle.store.laws_by_id) == 291
    assert len(oracle.store.law_funcs) == 291
    assert len(oracle.store.law_checks) >= 285


def test_evaluate_law_custom_params_and_check_mode(oracle: Why2Oracle) -> None:
    # Kepler-Newton Earth orbit: 1 AU around 1 Solar mass -> ~1 Julian year in seconds
    env = oracle.evaluate_law("kepler-newton", {"a": 1.495978707e11, "M": 1.98841e30})
    assert env.epistemic_status == "backtested"
    assert env.calibration.beats_naive is True
    assert env.result["grade"] == "law"
    assert env.result["evaluation_mode"] == "custom_params"
    years = env.result["value"] / 3.15576e7
    assert math.isclose(years, 1.0, rel_tol=0.01)

    # Book empirical check mode (params=None)
    chk_env = oracle.evaluate_law("kepler-newton")
    assert chk_env.result["evaluation_mode"] == "book_empirical_check"
    assert math.isclose(chk_env.result["value"], chk_env.result["empirical_check"]["predicted"], rel_tol=1e-3)


def test_evaluate_failed_hypothesis_honesty(oracle: Why2Oracle) -> None:
    for fell_id in ("holofractal", "social-brain", "network-value"):
        env = oracle.evaluate_law(fell_id)
        assert env.result["grade"] == "fell"
        assert env.epistemic_status == "structural_only"
        assert env.calibration.beats_naive is False
        assert "failed_hypothesis_warning" in env.result
        assert any("FAILED HYPOTHESIS" in b for b in env.calibration.known_blindspots)


def test_forecast_series_across_all_corpora(oracle: Why2Oracle) -> None:
    # 1. months.json (H1 2027)
    m = oracle.forecast_series("metr-50-nov")
    assert m.epistemic_status == "locked_forecast"
    assert m.calibration.interval_80_coverage == 0.85
    assert m.result["p10"] <= m.result["p50"] <= m.result["p90"]
    assert m.calibration.register_sha256 is not None

    # 2. months.json binary ask
    b = oracle.forecast_series("fortnight")
    assert b.result["corpus"] == "months_h1_2027_binary"
    assert 0.0 <= b.result["probability_combined"] <= 1.0

    # 3. year.json
    y = oracle.forecast_series("matter.air.co2")
    assert y.epistemic_status == "backtested"
    assert y.calibration.beats_naive is True
    assert y.calibration.interval_80_coverage == 0.81

    # 4. predict.json multi-horizon
    p = oracle.forecast_series("state.USA", horizon=10)
    assert p.epistemic_status == "backtested"
    assert p.result["horizon_years"] == 10
    assert p.result["p10"] < p.result["p50"] < p.result["p90"]
    assert len(p.sources) >= 1 and all(isinstance(s, str) for s in p.sources)

    # 5. swarms 2027
    s = oracle.forecast_series("x402-organic-usd", horizon="2027-11-30")
    assert s.epistemic_status == "locked_forecast"
    assert s.result["horizon"] == "2027-11-30"
    assert s.result["p10"] < s.result["p50"] < s.result["p90"]

    # 6. register 2026-12
    r = oracle.forecast_series("people.USA.2030")
    assert r.epistemic_status == "locked_forecast"
    assert r.calibration.register_sha256 == oracle.store.register_sha256
    assert r.result["p05"] < r.result["p50"] < r.result["p95"]

    with pytest.raises(KeyError):
        oracle.forecast_series("nonexistent-series-xyz")


def test_entity_outlook_firm_state_and_leader(oracle: Why2Oracle) -> None:
    nvda = oracle.entity_outlook("nvidia")
    assert nvda.epistemic_status == "locked_forecast"
    assert nvda.calibration.beats_naive is True
    assert nvda.result["entity_type"] == "firm"
    assert len(nvda.result["firm_financial_outlook"]["sales_forecasts"]) >= 2
    assert nvda.result["leadership_survival"]["incumbent"]
    assert any("1,281" in b for b in nvda.calibration.known_blindspots)

    chn = oracle.entity_outlook("China")
    assert chn.result["entity_id"] == "CHN"
    assert chn.result["entity_type"] == "state"
    assert chn.result["state_macro_outlook"]["population_2031"] is not None
    assert chn.result["leadership_survival"]["incumbent"] == "Xi Jinping"


def test_causal_dependencies_honesty_and_collapse_count(oracle: Why2Oracle) -> None:
    env = oracle.causal_dependencies("entropy", depth=2, direction="downstream")
    assert env.epistemic_status == "structural_only"
    assert env.calibration.beats_naive is False
    assert env.result["without_it_collapse"]["downstream_laws"] >= 200
    assert env.result["without_it_collapse"]["total_downstream_nodes"] >= 800
    assert "53/100" in env.result["shock_direction_disclaimer"]
    assert any("53/100" in b for b in env.calibration.known_blindspots)
    assert all("kind" in e and "why" in e for e in env.result["downstream_edges"])


def test_supply_halt_exact_chain_parity_and_honesty(oracle: Why2Oracle) -> None:
    # Verify exact parity against precomputed chain.json `loss`
    for nid in ("tsmc", "nvidia", "asml", "oil"):
        idx = oracle.store.chain_idx_by_id[nid]
        expected = oracle.store.chain["nodes"][idx]["loss"]
        env = oracle.supply_halt_impact(nid, duration_months=36)
        simulated = env.result["global_value_added_fall_approx_pct"] / 100.0
        assert abs(simulated - expected) < 1e-4, f"{nid}: expected={expected}, got={simulated}"

    # Verify regional halt + STOPS.md honesty caveats
    twn = oracle.supply_halt_impact("Taiwan", duration_months=24)
    assert twn.epistemic_status == "backtested"
    assert twn.calibration.beats_naive is False
    assert "18/21" in twn.result["magnitude_honesty_caveat"]
    assert "4.7" in twn.result["magnitude_honesty_caveat"]
    assert twn.result["linked_macro_shock_prior"]["id"] == "taiwan"
    assert twn.result["harm_detected_count"] >= 5


def test_supply_halt_custom_private_overlay(oracle: Why2Oracle) -> None:
    overlay = {
        "nodes": [{"id": "acme-gpu-cloud", "name": "Acme GPU Cloud", "kind": "company", "zone": "USA", "usd": 2.0}],
        "links": [{"from": "nvidia", "to": "acme-gpu-cloud", "need": 0.9, "months": 18.0, "stock": 2.0}],
    }
    env = oracle.supply_halt_impact("Taiwan", duration_months=24, custom_graph=overlay)
    assert env.epistemic_status == "heuristic_approx"
    assert env.result["custom_overlay_applied"] is True
    affected_ids = {n["id"] for n in env.result["most_affected"]}
    assert "acme-gpu-cloud" in affected_ids


def test_upcoming_catalysts_filtering(oracle: Why2Oracle) -> None:
    all_ev = oracle.upcoming_catalysts()
    assert all_ev.result["total_calendar_events"] == 78
    assert all_ev.result["matched_count"] == 78

    q1_ai = oracle.upcoming_catalysts(start_date="2027-01-01", end_date="2027-03-31", domain="AI")
    assert 1 <= q1_ai.result["matched_count"] < 78
    for ev in q1_ai.result["events"]:
        assert "2027-01-01" <= ev["date"] <= "2027-03-31"


def test_sub_100ms_query_latency_across_all_atomic_tools(oracle: Why2Oracle) -> None:
    calls = [
        lambda: oracle.forecast_series("metr-50-nov"),
        lambda: oracle.evaluate_law("kepler-newton", {"a": 1.495978707e11, "M": 1.98841e30}),
        lambda: oracle.entity_outlook("nvidia"),
        lambda: oracle.causal_dependencies("choke-point", depth=2, direction="both"),
        lambda: oracle.supply_halt_impact("Taiwan", duration_months=36),
        lambda: oracle.upcoming_catalysts("2027-01-01", "2027-06-30", "AI"),
        lambda: oracle.track_record(reverify_locks=False),
    ]
    for fn in calls:
        t0 = time.perf_counter()
        env = fn()
        elapsed_ms = (time.perf_counter() - t0) * 1000.0
        assert isinstance(env, ResponseEnvelope)
        assert elapsed_ms < 100.0, f"Query took {elapsed_ms:.2f} ms (limit <100ms)"
