"""Tests for Story-Shield v2 debiasing (Twitter hype vs physical confirmation, cross-venue anchor, CEO discounts, anti-signals, Apify ingestion)."""
from __future__ import annotations

from pathlib import Path

from fastapi.testclient import TestClient

from Tools.oracle.api import create_app
from Tools.oracle.markets import PredictionMarketBiasEngine
from Tools.oracle.story_shield import StoryShieldSignalEngine


def test_twitter_story_shield_fade_vs_confirmed_regime_break(oracle, tmp_path: Path) -> None:
    mkt = PredictionMarketBiasEngine(oracle=oracle, snapshot_path=tmp_path / "m.json")

    # 1. Unconfirmed viral Twitter war panic => Story-Shield Fade pulls inflated price DOWN
    fade = mkt.debias_contract(
        title="Will Strait of Hormuz close before July 2027?",
        raw_yes_prob=0.40,
        venue="polymarket",
        domain="geopolitics",
        days_to_resolution=30.0,
        volume_usd=1_000_000.0,
        twitter_hype_score=0.90,
        physical_confirmation=0.05,  # AIS shipping & Brent spreads didn't budge!
    )
    assert fade.result["story_shield_report"]["regime_classification"] == "story_shield_fade"
    assert fade.result["debiased_yes_prob_approx"] < 0.40

    # 2. Same Twitter spike WITH hard physical confirmation (AIS rerouting + war-risk insurance spike) => NO fade, wider bands
    brk = mkt.debias_contract(
        title="Will Strait of Hormuz close before July 2027?",
        raw_yes_prob=0.40,
        venue="polymarket",
        domain="geopolitics",
        days_to_resolution=30.0,
        volume_usd=1_000_000.0,
        twitter_hype_score=0.90,
        physical_confirmation=0.85,
    )
    assert brk.result["story_shield_report"]["regime_classification"] == "confirmed_regime_break"
    assert brk.result["debiased_yes_prob_approx"] > fade.result["debiased_yes_prob_approx"]
    # Confirmed regime break widens uncertainty band
    w_fade = fade.result["p90_approx"] - fade.result["p10_approx"]
    w_brk = brk.result["p90_approx"] - brk.result["p10_approx"]
    assert w_brk > w_fade

    # 3. Cross-venue institutional anchor pulls single-venue retail skew (e.g. Polymarket vs Kalshi/SOFR)
    anchored = mkt.debias_contract(
        title="Will candidate X win the 2026 presidential election?",
        raw_yes_prob=0.85,
        venue="polymarket",
        domain="politics",
        days_to_resolution=14.0,
        cross_venue_prob=0.52,
    )
    assert anchored.result["story_shield_report"]["cross_venue_divergence_pct_pts"] == 33.0
    assert anchored.result["debiased_yes_prob_approx"] < 0.80


def test_ceo_story_shield_discount_and_anti_signals(oracle, tmp_path: Path) -> None:
    shield = StoryShieldSignalEngine(oracle=oracle, ledger_path=tmp_path / "claims.json")

    # Execution chip CEO (Jensen Huang: 10/15 kept, +1 mo median lag)
    huang = shield.discount_ceo_claim(
        speaker="huang",
        claim_text="Next-generation Rubin racks will ship in volume within 12 months.",
        stated_horizon_months=12.0,
        stated_prob=0.85,
        skin_in_game=0.95,
    ).result
    assert huang["sector"] == "chip"
    assert huang["signal_verdict"] == "high_credibility_operational_signal"
    assert huang["directional_truth_retained"] is True

    # Visionary / fundraising CEO (Elon Musk: poor/too early, 6/15 kept, +6.5 mo lag)
    musk = shield.discount_ceo_claim(
        speaker="musk",
        claim_text="Unsupervised robotaxis will operate nationwide within 12 months.",
        stated_horizon_months=12.0,
        stated_prob=0.85,
        incentive_context="product_launch",
        skin_in_game=0.80,
    ).result
    assert musk["sector"] == "tesla"
    assert musk["signal_verdict"] == "directional_signal_heavy_timeline_discount"
    assert musk["adjusted_delivery_window_months_approx"]["p50"] > huang["adjusted_delivery_window_months_approx"]["p50"]
    assert musk["debiased_on_time_prob_approx"] < huang["debiased_on_time_prob_approx"]

    # Verified anti-signal (`iea-sun`: poor, leans too late -> inverts conservatism upward)
    iea = shield.discount_ceo_claim(
        speaker="iea-sun",
        claim_text="Global solar additions will flatten over the next 24 months.",
        stated_horizon_months=24.0,
        stated_prob=0.50,
    ).result
    assert iea["signal_verdict"] == "anti_signal_too_late_inversion"
    assert iea["recommended_market_logit_shift_approx"] > 0


def test_apify_transcript_ingestion_and_rest_endpoints(oracle, tmp_path: Path) -> None:
    shield = StoryShieldSignalEngine(oracle=oracle, ledger_path=tmp_path / "claims_api.json", apify_token="")

    # Offline honesty when APIFY_API_TOKEN is missing
    offline = shield.ingest_from_apify(speaker="altman", dataset_id="ds_123")
    assert offline["live_apify_available"] is False
    assert "APIFY_API_TOKEN" in offline["error"]

    # Stubbed Apify Dataset ingestion extracts forward claims and discounts them
    def stub_get(url: str, token: str):
        assert "datasets/ds_pod_1/items" in url
        return [
            {
                "title": "Founder Podcast Ep 42",
                "url": "https://example.com/ep42",
                "transcript": (
                    "We had a great lunch before recording. "
                    "We expect our next frontier AI model to reach 200 billion ARR by 2027 while raising our next round. "
                    "Our new gigawatt data center cluster will ship within 18 months."
                ),
            }
        ]

    ingested = shield.ingest_from_apify(
        speaker="altman",
        dataset_id="ds_pod_1",
        get_fn=stub_get,
        persist=True,
    )
    assert ingested["live_apify_available"] is True
    assert ingested["items_processed"] == 1
    assert ingested["claims_extracted"] >= 2
    assert (tmp_path / "claims_api.json").exists()

    # REST API verification
    app = create_app(oracle=oracle, story_shield_engine=shield, mount_mcp=False)
    with TestClient(app) as client:
        r_sp = client.get("/v1/signals/speakers?only_anti_signals=true")
        assert r_sp.status_code == 200
        assert r_sp.json()["matched_count"] >= 5

        r_ceo = client.post(
            "/v1/signals/ceo-discount",
            json={
                "speaker": "huang",
                "claim_text": "Blackwell Ultra GPU racks will double data center throughput within 12 months.",
                "stated_horizon_months": 12,
            },
        )
        assert r_ceo.status_code == 200
        assert r_ceo.json()["result"]["sector"] == "chip"

        r_tx = client.post(
            "/v1/signals/transcripts/ingest",
            json={
                "speaker": "amodei",
                "podcast_or_event": "Dwarkesh Interview",
                "transcript_text": "We expect autonomous coding agents to double enterprise software productivity within 18 months.",
            },
        )
        assert r_tx.status_code == 200
        assert r_tx.json()["claims_extracted"] >= 1
