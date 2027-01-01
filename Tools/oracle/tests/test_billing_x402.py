"""Phase 3 tests: rate limiting, HTTP 402 / x402 burst middleware, Stripe metering, and signed Tier 3 receipts."""
from __future__ import annotations

import base64
import hashlib
import hmac
import json

from fastapi.testclient import TestClient

from Tools.oracle.api import create_app
from Tools.oracle.billing import BillingConfig, BillingController


def _make_signed_x402_header(secret: str, path: str, amount_usd: float, nonce: str = "n1") -> str:
    sig = hmac.new(
        secret.encode("utf-8"),
        f"{nonce}:{amount_usd:.6f}:{path}".encode("utf-8"),
        hashlib.sha256,
    ).hexdigest()
    payload = {"amount_usd": amount_usd, "network": "base", "nonce": nonce, "sig": sig}
    return base64.b64encode(json.dumps(payload).encode("utf-8")).decode("ascii")


def test_free_quota_http_402_and_x402_burst_payment(oracle) -> None:
    secret = "test-x402-hmac-secret"
    cfg = BillingConfig(
        enforce_billing=True,
        free_limit=2,
        x402_enabled=True,
        x402_shared_secret=secret,
        x402_pay_to="0x1111111111111111111111111111111111111111",
    )
    controller = BillingController(config=cfg)
    app = create_app(oracle=oracle, billing_controller=controller, mount_mcp=False)

    with TestClient(app) as client:
        # First 2 calls succeed on free tier
        r1 = client.get("/v1/forecast/metr-50-nov")
        assert r1.status_code == 200
        assert r1.headers["x-ratelimit-limit"] == "2"
        assert r1.headers["x-ratelimit-remaining"] == "1"
        assert r1.headers["x-why2-tier"] == "free"

        r2 = client.get("/v1/forecast/metr-50-nov")
        assert r2.status_code == 200
        assert r2.headers["x-ratelimit-remaining"] == "0"

        # 3rd call hits HTTP 402 Payment Required with x402 challenge
        r3 = client.get("/v1/forecast/metr-50-nov")
        assert r3.status_code == 402
        assert "payment-required" in r3.headers
        assert r3.json()["x402"]["asset"] == "USDC"
        price = r3.json()["x402"]["maxAmountRequiredUsd"]

        # Forged or underpaid x402 header is rejected
        bad_hdr = _make_signed_x402_header("wrong-secret", "/v1/forecast/metr-50-nov", price)
        assert client.get("/v1/forecast/metr-50-nov", headers={"X-PAYMENT": bad_hdr}).status_code == 402

        # Valid signed x402 header unlocks burst call
        good_hdr = _make_signed_x402_header(secret, "/v1/forecast/metr-50-nov", price)
        r4 = client.get("/v1/forecast/metr-50-nov", headers={"X-PAYMENT": good_hdr})
        assert r4.status_code == 200
        assert r4.headers["x-why2-tier"] == "x402_burst"

        # Discovery endpoints remain free & unthrottled even after quota exhaustion
        assert client.get("/llms.txt").status_code == 200
        assert client.get("/.well-known/agent.json").status_code == 200


def test_pro_stripe_metering_and_private_overlay_gate(oracle) -> None:
    sent_events: list[dict] = []
    cfg = BillingConfig(
        enforce_billing=True,
        free_limit=10,
        api_keys={"why_pro_testkey": {"tier": "pro", "stripe_customer_id": "cus_test_123"}},
    )
    controller = BillingController(
        config=cfg,
        stripe_transport=lambda payload: (sent_events.append(payload) or {"status": "sent_mock"}),
    )
    app = create_app(oracle=oracle, billing_controller=controller, mount_mcp=False)
    overlay_body = {
        "node_or_region": "Taiwan",
        "duration_months": 12,
        "custom_graph": {
            "nodes": [{"id": "priv-fab-user", "name": "Private Fab User", "usd": 1.0}],
            "links": [{"from": "tsmc", "to": "priv-fab-user", "need": 0.9, "months": 18.0, "stock": 1.0}],
        },
    }
    with TestClient(app) as client:
        # Anonymous free caller blocked (403) from private graph overlay when billing is enforced
        r_free = client.post("/v1/supply-halt", json=overlay_body)
        assert r_free.status_code == 403

        # Pro API key succeeds and triggers Stripe Billing Meter event
        r_pro = client.post("/v1/supply-halt", json=overlay_body, headers={"X-API-Key": "why_pro_testkey"})
        assert r_pro.status_code == 200
        assert r_pro.headers["x-why2-tier"] == "pro"
        assert len(sent_events) == 1
        assert sent_events[0]["payload"]["stripe_customer_id"] == "cus_test_123"


def test_enterprise_risk_gate_signed_receipt_and_outcome_log(oracle, tmp_path) -> None:
    cfg = BillingConfig(audit_hmac_secret="enterprise-audit-secret-test")
    controller = BillingController(config=cfg, audit_log_path=tmp_path / "audit.jsonl")
    app = create_app(oracle=oracle, billing_controller=controller, mount_mcp=False)

    with TestClient(app) as client:
        r = client.post(
            "/v1/risk-gate/code-mutation",
            json={
                "category": "auth_bypass",
                "blast_radius_nodes": 40,
                "total_repo_nodes": 670,
                "touches_critical_chokepoint": True,
                "p_safe": 0.08,
                "repo": "acme/auth",
                "commit_sha": "abc1234",
            },
        )
        assert r.status_code == 200
        body = r.json()
        assert body["epistemic_status"] == "heuristic_approx"
        receipt = body["result"]["audit_receipt"]
        assert receipt["signing_mode"] == "hmac_env_secret"
        assert controller.ledger.verify_receipt(receipt) is True

        # Tampering with receipt fails signature verification
        tampered = dict(receipt, recommended_action="AUTO_EXECUTE_LOCAL")
        assert controller.ledger.verify_receipt(tampered) is False

        # Log observed outcome to build longitudinal calibration record
        r_out = client.post(
            "/v1/risk-gate/outcomes",
            json={
                "receipt_id": receipt["receipt_id"],
                "incident_occurred": False,
                "observed_loss_usd": 0.0,
                "notes": "Blocked before merge in CI.",
            },
        )
        assert r_out.status_code == 200
        assert r_out.json()["recorded"]["receipt_found"] is True
        assert r_out.json()["ledger_stats"]["outcomes_recorded"] == 1
        assert (tmp_path / "audit.jsonl").exists()
