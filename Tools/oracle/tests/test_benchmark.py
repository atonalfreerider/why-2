"""Tests for the unified 6-suite predictive benchmark & Kalshi/Polymarket OOS replay engine."""
from __future__ import annotations

from pathlib import Path

from fastapi.testclient import TestClient

from Tools.oracle.api import create_app
from Tools.oracle.benchmark import (
    BenchmarkEngine,
    brier_score,
    expected_calibration_error,
    log_loss,
)
from Tools.oracle.markets import PredictionMarketBiasEngine


def test_proper_scoring_rules_and_ece() -> None:
    assert abs(brier_score(0.5, 1) - 0.25) < 1e-12
    assert abs(brier_score(0.9, 1) - 0.01) < 1e-12
    assert log_loss(0.9, 1) < log_loss(0.5, 1)
    assert expected_calibration_error([0.0, 1.0], [0, 1]) == 0.0
    assert expected_calibration_error([0.9, 0.9], [0, 0]) > 0.8


def test_benchmark_engine_leak_free_replay_with_stub_venues(oracle, tmp_path: Path) -> None:
    mkt_engine = PredictionMarketBiasEngine(oracle=oracle, snapshot_path=tmp_path / "snaps.json")
    bench = BenchmarkEngine(oracle=oracle, market_engine=mkt_engine, report_path=tmp_path / "bench.json")

    base_ts = 1_790_000_000  # ~Sept 2026

    def stub_pm(url: str):
        if "gamma-api.polymarket.com" in url:
            if "offset=0" not in url:
                return []
            return [
                {
                    "id": "pm-geo-1",
                    "question": "Will Iran ceasefire hold through November 2026?",
                    "outcomes": '["Yes", "No"]',
                    "outcomePrices": '["0", "1"]',
                    "clobTokenIds": '["tok-geo-1"]',
                    "volumeNum": 1_200_000,
                    "closedTime": "2026-12-01T00:00:00Z",
                },
                {
                    "id": "pm-pol-1",
                    "question": "Will Candidate A win the 2026 Senate election?",
                    "outcomes": '["Yes", "No"]',
                    "outcomePrices": '["1", "0"]',
                    "clobTokenIds": '["tok-pol-1"]',
                    "volumeNum": 2_500_000,
                    "closedTime": "2026-11-05T00:00:00Z",
                },
            ]
        # Data API v2 prices-history: last point is at base_ts + 40d, terminal jump occurs AFTER
        if "tok-geo-1" in url:
            return {
                "data": [
                    {"timestamp": base_ts + d * 86400, "price": 0.12 if d < 39 else 0.0}
                    for d in range(40)
                ]
            }
        if "tok-pol-1" in url:
            return {
                "data": [
                    {"timestamp": base_ts + d * 86400, "price": 0.72 if d < 39 else 1.0}
                    for d in range(40)
                ]
            }
        return {"data": []}

    def stub_kalshi(url: str):
        if "status=settled&series_ticker=KXCPI" in url:
            return {
                "markets": [
                    {
                        "ticker": "KXCPI-26NOV-T0.4",
                        "title": "Will CPI rise more than 0.4% in November 2026?",
                        "result": "no",
                        "volume_fp": "85000.00",
                        "open_time": "2026-10-01T15:00:00Z",
                        "close_time": "2026-12-10T13:29:00Z",
                    }
                ]
            }
        if "/candlesticks" in url:
            open_ts = 1_790_866_800
            return {
                "candlesticks": [
                    {
                        "end_period_ts": open_ts + d * 86400,
                        "price": {"close_dollars": "0.14"},
                    }
                    for d in range(70)
                ]
            }
        return {"markets": []}

    report = bench.run_benchmark(
        include_live_markets=True,
        max_polymarket_contracts=10,
        max_kalshi_contracts=5,
        polymarket_fetcher=stub_pm,
        kalshi_fetcher=stub_kalshi,
        persist=True,
    )
    assert (tmp_path / "bench.json").exists()
    assert len(report["report_sha256"]) == 64

    mkt_suite = report["suites"]["1_prediction_markets_oos_replay"]
    ov = mkt_suite["overall_multi_horizon"]
    assert ov["unique_contracts"] == 3
    assert ov["n_observations"] == 9  # 3 contracts x 3 horizons (30d, 14d, 7d)
    assert "polymarket" in mkt_suite["by_venue"]
    assert "kalshi" in mkt_suite["by_venue"]
    # All 3 contracts moved toward truth (geo 0.12->lower vs y=0; pol 0.72->higher vs y=1; cpi 0.14->lower vs y=0)
    assert ov["debiased_why2_brier"] < ov["raw_market_brier"]
    assert mkt_suite["independent_single_horizon_primary"]["unique_contracts"] == 3

    # Verify technical suites populated
    clocks = report["suites"]["2_historical_empirical_clocks"]
    assert clocks["clocks_total"] == 39
    ceo = report["suites"]["5_ceo_promises_and_forecasters"]
    assert ceo["ceo_promise_keep_rates_by_sector"]["chip"]["kept"] == 10
    assert len(ceo["verified_anti_signals_or_poor_sources"]) >= 5


def test_benchmark_rest_endpoint_and_opengraph_html_card(oracle, tmp_path: Path) -> None:
    bench = BenchmarkEngine(oracle=oracle, report_path=tmp_path / "bench_api.json")
    app = create_app(oracle=oracle, benchmark_engine=bench, mount_mcp=False)
    with TestClient(app) as client:
        r_lb = client.get("/v1/benchmark/leaderboard")
        assert r_lb.status_code == 200
        body = r_lb.json()
        assert body["visual_url"].endswith("/views/cards/benchmark")
        assert "1_prediction_markets_oos_replay" in body["result"]["suites"]
        assert "6_live_preregistered_forward_arena" in body["result"]["suites"]

        r_run = client.post("/v1/benchmark/run?include_live_markets=false")
        assert r_run.status_code == 200
        assert len(r_run.json()["report_sha256"]) == 64

        r_card = client.get("/views/cards/benchmark")
        assert r_card.status_code == 200
        assert 'property="og:title"' in r_card.text
        assert "<script" not in r_card.text.lower()
        assert "Public Predictive Benchmark" in r_card.text
