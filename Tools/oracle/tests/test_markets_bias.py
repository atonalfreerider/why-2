"""Tests for periodic Kalshi & Polymarket ingestion and causal cognitive-bias debiasing."""
from __future__ import annotations

from pathlib import Path

from fastapi.testclient import TestClient

from Tools.oracle.api import create_app
from Tools.oracle.markets import PredictionMarketBiasEngine


def test_cognitive_bias_debiasing_politics_vs_sports_and_partisan_skew(oracle, tmp_path: Path) -> None:
    engine = PredictionMarketBiasEngine(oracle=oracle, snapshot_path=tmp_path / "markets.json")

    # 1. Political contract with long horizon + pro-YES partisan trader predisposition
    neutral_pol = engine.debias_contract(
        title="Will the incumbent party win the 2028 US Presidential Election?",
        raw_yes_prob=0.65,
        venue="kalshi",
        domain="politics",
        days_to_resolution=180.0,
        volume_usd=300_000.0,
        partisan_trader_skew=0.0,
    )
    skewed_pol = engine.debias_contract(
        title="Will the incumbent party win the 2028 US Presidential Election?",
        raw_yes_prob=0.65,
        venue="kalshi",
        domain="politics",
        days_to_resolution=180.0,
        volume_usd=300_000.0,
        partisan_trader_skew=0.7,  # Traders emotionally predisposed toward YES
    )

    assert neutral_pol.epistemic_status == "heuristic_approx"
    laws_used = {b["law_id"] for b in neutral_pol.result["bias_decomposition"]}
    assert {
        "tail-overweight",
        "present-bias",
        "in-group-bias",
        "availability-bias",
        "status-quo-inertia",
        "overconfidence-gap",
    }.issubset(laws_used)

    # Long-horizon political underconfidence (arXiv:2602.19520) decompresses 65% upward when neutral
    assert neutral_pol.result["debiased_yes_prob_approx"] > 0.65
    # Strong pro-YES partisan trader skew pulls debiased probability LOWER than neutral
    assert skewed_pol.result["debiased_yes_prob_approx"] < neutral_pol.result["debiased_yes_prob_approx"]

    # 2. Sports contract: FLB empirically absent (arXiv:2609.12878 -> tail-overweight delta_logit == 0)
    sports = engine.debias_contract(
        title="Will Team A win tonight's NBA game?",
        raw_yes_prob=0.12,
        venue="polymarket",
        domain="sports",
        days_to_resolution=0.5,
        volume_usd=2_000_000.0,
    )
    flb_entry = next(b for b in sports.result["bias_decomposition"] if b["law_id"] == "tail-overweight")
    assert flb_entry["delta_logit"] == 0.0

    # 3. Vivid geopolitical tail event activates availability-bias downward discount
    geo = engine.debias_contract(
        title="Will there be a direct war over the Taiwan Strait before June 2027?",
        raw_yes_prob=0.15,
        venue="polymarket",
        domain="geopolitics",
        days_to_resolution=150.0,
        volume_usd=800_000.0,
    )
    avail_entry = next(b for b in geo.result["bias_decomposition"] if b["law_id"] == "availability-bias")
    assert avail_entry["vivid_event_detected"] is True
    assert avail_entry["delta_logit"] < 0.0


def test_kalshi_polymarket_sync_brier_tracking_and_endpoints(oracle, tmp_path: Path) -> None:
    engine = PredictionMarketBiasEngine(oracle=oracle, snapshot_path=tmp_path / "snap.json")

    def mock_pm(_url: str):
        return [
            {
                "id": "99001",
                "slug": "dem-nominee-2028",
                "question": "Will Candidate X win the 2028 presidential nomination?",
                "endDate": "2028-08-15T00:00:00Z",
                "outcomes": '["Yes", "No"]',
                "outcomePrices": '["0.28", "0.72"]',
                "volumeNum": 1_250_000.0,
                "liquidityNum": 320_000.0,
            }
        ]

    def mock_kalshi(url: str):
        if "KXFED" not in url:
            return {"markets": []}
        return {
            "markets": [
                {
                    "ticker": "KXFED-27JUN-T4.50",
                    "event_ticker": "KXFED-27JUN",
                    "title": "Will the Federal Funds rate exceed 4.50% after the June 2027 Fed meeting?",
                    "yes_bid_dollars": "0.18",
                    "yes_ask_dollars": "0.22",
                    "volume": 95000,
                    "open_interest": 42000,
                    "close_time": "2027-06-18T18:00:00Z",
                }
            ]
        }

    sync_res = engine.sync_live_markets(
        limit_per_venue=10,
        polymarket_fetcher=mock_pm,
        kalshi_fetcher=mock_kalshi,
        persist=True,
    )
    assert sync_res["polymarket_fetched"] == 1
    assert sync_res["kalshi_fetched"] == 1
    assert (tmp_path / "snap.json").exists()

    app = create_app(oracle=oracle, market_engine=engine, mount_mcp=True)
    with TestClient(app) as client:
        # List markets
        r_list = client.get("/v1/markets?venue=kalshi")
        assert r_list.status_code == 200
        assert r_list.json()["result"]["matched_count"] >= 1

        # Detail & zero-JS visual card
        r_det = client.get("/v1/markets/polymarket:99001?partisan_trader_skew=0.35")
        assert r_det.status_code == 200
        visual_path = r_det.json()["visual_url"].replace("http://testserver", "")
        r_card = client.get(visual_path)
        assert r_card.status_code == 200
        assert "<script" not in r_card.text.lower()
        assert "tail-overweight" in r_card.text

        # Ad-hoc POST debias
        r_deb = client.post(
            "/v1/markets/debias",
            json={
                "title": "Will OpenAI release GPT-7 before June 2027?",
                "raw_yes_prob": 0.57,
                "venue": "kalshi",
                "days_to_resolution": 150,
                "volume_usd": 40000,
            },
        )
        assert r_deb.status_code == 200
        assert r_deb.json()["epistemic_status"] == "heuristic_approx"

        # Record settled resolution & check Brier scorecard
        r_res = client.post(
            "/v1/markets/resolve",
            json={"market_id": "polymarket:99001", "outcome": False, "notes": "Settled NO"},
        )
        assert r_res.status_code == 200
        sc = r_res.json()["scorecard"]
        assert sc["settled_count"] == 1
        assert sc["raw_market_brier"] is not None
        assert sc["debiased_why2_brier"] is not None

        # Verify MCP tool `analyze_market_bias` works end-to-end
        r_mcp = client.post(
            "/mcp",
            headers={"Accept": "application/json, text/event-stream", "Content-Type": "application/json"},
            json={
                "jsonrpc": "2.0",
                "id": 99,
                "method": "tools/call",
                "params": {
                    "name": "analyze_market_bias",
                    "arguments": {
                        "title": "Will the incumbent party keep the Senate in 2028?",
                        "raw_yes_prob": 0.60,
                        "venue": "kalshi",
                        "partisan_trader_skew": 0.5,
                    },
                },
            },
        )
        assert r_mcp.status_code == 200
        assert "tail-overweight" in r_mcp.text
