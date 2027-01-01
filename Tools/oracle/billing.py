"""3-Tier Hybrid Billing, Rate Limiting, Stripe Metering, x402 HTTP 402 & Signed Audit Receipts.

Aligned with Docs/theory/THEORY-5.md §6–7 and Docs/handoff/agent-endpoint-handoff.md §4:
  - Tier 1 (Open Discovery + Optional x402 Burst):
      Free monthly quota (default 1,000 req/window) for anonymous/free callers;
      when exceeded and x402 is enabled, returns HTTP 402 Payment Required with
      machine-readable x402 payment requirements ($0.001–$0.01/call) and accepts
      a verified `X-PAYMENT` / `PAYMENT-SIGNATURE` header for burst calls.
  - Tier 2 (Pro / Swarm Operator API):
      API-key authenticated (`X-API-Key` or `Authorization: Bearer ...`),
      higher quota, unlocks private supply-chain graph overlays, emits Stripe
      Billing Meter events (`POST /v1/billing/meter_events` when STRIPE_API_KEY
      is configured, or records dry-run events locally without leaking secrets).
  - Tier 3 (Enterprise Pre-Execution Risk Gate):
      API-key authenticated, signs HMAC-SHA256 audit receipts on risk-gate calls,
      and records longitudinal post-execution outcomes to build a proprietary
      empirical calibration dataset ("Yesterday" moat).
"""
from __future__ import annotations

import base64
import datetime
import hashlib
import hmac
import json
import os
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from dataclasses import dataclass, field
from pathlib import Path
from typing import Any, Callable

from starlette.middleware.base import BaseHTTPMiddleware
from starlette.requests import Request
from starlette.responses import JSONResponse, Response

# Endpoints that are ALWAYS free & unthrottled for zero-friction agent discovery
DISCOVERY_EXEMPT_PATHS = frozenset(
    {
        "/health",
        "/robots.txt",
        "/llms.txt",
        "/llms-full.txt",
        "/.well-known/agent.json",
        "/.well-known/openapi.json",
        "/openapi.json",
        "/docs",
        "/redoc",
    }
)

# Per-endpoint x402 USD micro-pricing (in USD) aligned with §4 ($0.001–$0.01/call)
ENDPOINT_PRICE_USD: dict[str, float] = {
    "/v1/forecast": 0.002,
    "/v1/laws": 0.001,
    "/v1/entities": 0.002,
    "/v1/causal": 0.001,
    "/v1/supply-halt": 0.005,
    "/v1/catalysts": 0.001,
    "/v1/track-record": 0.001,
    "/v1/risk-gate": 0.01,
    "/v1/decisions": 0.005,
    "/v1/markets": 0.002,
    "/mcp": 0.002,
}


def price_for_path(path: str) -> float:
    for prefix, usd in ENDPOINT_PRICE_USD.items():
        if path.startswith(prefix):
            return usd
    return 0.001


@dataclass
class BillingConfig:
    """Runtime billing, quota, Stripe metering, and x402 settings (no hardcoded secrets)."""

    enforce_billing: bool = False
    free_limit: int = 1000
    pro_limit: int = 50_000
    enterprise_limit: int = 1_000_000
    window_seconds: int = 30 * 86400
    x402_enabled: bool = True
    x402_network: str = "base"
    x402_asset: str = "USDC"
    x402_pay_to: str = "0x0000000000000000000000000000000000000000"
    x402_shared_secret: str = ""
    stripe_api_key: str = ""
    stripe_meter_event_name: str = "why2_oracle_api_call"
    audit_hmac_secret: str = ""
    api_keys: dict[str, dict[str, str]] = field(default_factory=dict)

    @classmethod
    def from_env(cls) -> "BillingConfig":
        """Load configuration safely from environment variables (never committing secrets)."""
        raw_keys = os.environ.get("WHY_ORACLE_API_KEYS_JSON", "").strip()
        api_keys: dict[str, dict[str, str]] = {}
        if raw_keys:
            try:
                parsed = json.loads(raw_keys)
                if isinstance(parsed, dict):
                    api_keys = parsed
            except json.JSONDecodeError:
                pass
        return cls(
            enforce_billing=os.environ.get("WHY_ORACLE_ENFORCE_BILLING", "0").strip() in ("1", "true", "yes"),
            free_limit=int(os.environ.get("WHY_ORACLE_FREE_LIMIT", "1000")),
            pro_limit=int(os.environ.get("WHY_ORACLE_PRO_LIMIT", "50000")),
            enterprise_limit=int(os.environ.get("WHY_ORACLE_ENTERPRISE_LIMIT", "1000000")),
            window_seconds=int(os.environ.get("WHY_ORACLE_WINDOW_SECONDS", str(30 * 86400))),
            x402_enabled=os.environ.get("WHY_ORACLE_X402_ENABLED", "1").strip() in ("1", "true", "yes"),
            x402_network=os.environ.get("WHY_ORACLE_X402_NETWORK", "base"),
            x402_asset=os.environ.get("WHY_ORACLE_X402_ASSET", "USDC"),
            x402_pay_to=os.environ.get(
                "WHY_ORACLE_X402_PAY_TO", "0x0000000000000000000000000000000000000000"
            ),
            x402_shared_secret=os.environ.get("WHY_ORACLE_X402_SECRET", ""),
            stripe_api_key=os.environ.get("STRIPE_API_KEY", ""),
            stripe_meter_event_name=os.environ.get("STRIPE_METER_EVENT_NAME", "why2_oracle_api_call"),
            audit_hmac_secret=os.environ.get("WHY_ORACLE_AUDIT_SECRET", ""),
            api_keys=api_keys,
        )


class StripeMeterRecorder:
    """Stripe Billing Meter hook with pluggable transport & safe dry-run capture."""

    def __init__(
        self,
        api_key: str = "",
        event_name: str = "why2_oracle_api_call",
        transport: Callable[[dict[str, Any]], dict[str, Any]] | None = None,
    ):
        self.api_key = api_key
        self.event_name = event_name
        self.transport = transport
        self.events: list[dict[str, Any]] = []
        self._lock = threading.Lock()

    def record(self, customer_id: str, path: str, units: int = 1, tier: str = "pro") -> dict[str, Any]:
        payload = {
            "event_name": self.event_name,
            "identifier": f"why2_{uuid.uuid4().hex}",
            "timestamp": int(time.time()),
            "payload": {
                "stripe_customer_id": customer_id,
                "value": str(units),
                "endpoint": path,
                "tier": tier,
            },
        }
        status = "dry_run"
        if self.transport is not None:
            res = self.transport(payload)
            status = str(res.get("status", "sent_custom"))
        elif self.api_key:
            status = self._post_stripe(payload)

        entry = {**payload, "delivery_status": status}
        with self._lock:
            self.events.append(entry)
            if len(self.events) > 2000:
                self.events = self.events[-1000:]
        return entry

    def _post_stripe(self, payload: dict[str, Any]) -> str:
        form = urllib.parse.urlencode(
            {
                "event_name": payload["event_name"],
                "identifier": payload["identifier"],
                "timestamp": str(payload["timestamp"]),
                "payload[stripe_customer_id]": payload["payload"]["stripe_customer_id"],
                "payload[value]": payload["payload"]["value"],
            }
        ).encode("utf-8")
        req = urllib.request.Request(
            "https://api.stripe.com/v1/billing/meter_events",
            data=form,
            headers={
                "Authorization": f"Bearer {self.api_key}",
                "Content-Type": "application/x-www-form-urlencoded",
            },
            method="POST",
        )
        try:
            with urllib.request.urlopen(req, timeout=5) as resp:
                return f"http_{resp.status}"
        except (urllib.error.URLError, OSError):
            return "error_network"


class AuditReceiptLedger:
    """Signs Tier 3 pre-execution risk-gate receipts and logs empirical outcomes for calibration."""

    def __init__(self, secret: str = "", log_path: Path | None = None):
        self._secret = (secret or "why2-dev-unsigned-local-receipt-key").encode("utf-8")
        self._is_production_secret = bool(secret)
        self.log_path = log_path
        self._receipts: dict[str, dict[str, Any]] = {}
        self._outcomes: list[dict[str, Any]] = []
        self._lock = threading.Lock()

    def issue_receipt(self, request_payload: dict[str, Any], gate_result: dict[str, Any]) -> dict[str, Any]:
        receipt_id = f"rcpt_{uuid.uuid4().hex[:16]}"
        issued_at = datetime.datetime.now(datetime.timezone.utc).isoformat()
        canonical_body = {
            "receipt_id": receipt_id,
            "issued_at_utc": issued_at,
            "category": gate_result.get("category"),
            "recommended_action": gate_result.get("recommended_action"),
            "epistemic_status": "heuristic_approx",
            "repo": request_payload.get("repo"),
            "commit_sha": request_payload.get("commit_sha"),
            "p_safe": request_payload.get("p_safe"),
            "blast_radius_pct": gate_result.get("blast_radius_pct"),
            "arm_a_expected_loss_usd_approx": gate_result.get("arm_a_unguarded_expected_loss_usd_approx"),
        }
        canonical_bytes = json.dumps(canonical_body, sort_keys=True, separators=(",", ":")).encode("utf-8")
        signature = hmac.new(self._secret, canonical_bytes, hashlib.sha256).hexdigest()
        receipt = {
            **canonical_body,
            "payload_sha256": hashlib.sha256(canonical_bytes).hexdigest(),
            "hmac_sha256": signature,
            "signing_mode": "hmac_env_secret" if self._is_production_secret else "dev_ephemeral_key",
        }
        with self._lock:
            self._receipts[receipt_id] = receipt
        self._append_jsonl({"type": "receipt", **receipt})
        return receipt

    def verify_receipt(self, receipt: dict[str, Any]) -> bool:
        body = {
            k: receipt.get(k)
            for k in (
                "receipt_id",
                "issued_at_utc",
                "category",
                "recommended_action",
                "epistemic_status",
                "repo",
                "commit_sha",
                "p_safe",
                "blast_radius_pct",
                "arm_a_expected_loss_usd_approx",
            )
        }
        canonical_bytes = json.dumps(body, sort_keys=True, separators=(",", ":")).encode("utf-8")
        expected = hmac.new(self._secret, canonical_bytes, hashlib.sha256).hexdigest()
        return hmac.compare_digest(expected, str(receipt.get("hmac_sha256", "")))

    def record_outcome(
        self,
        receipt_id: str,
        incident_occurred: bool,
        observed_loss_usd: float | None = None,
        observed_mttr_hours: float | None = None,
        notes: str = "",
    ) -> dict[str, Any]:
        with self._lock:
            known = receipt_id in self._receipts
            entry = {
                "receipt_id": receipt_id,
                "receipt_found": known,
                "recorded_at_utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                "incident_occurred": bool(incident_occurred),
                "observed_loss_usd": observed_loss_usd,
                "observed_mttr_hours": observed_mttr_hours,
                "notes": notes,
            }
            self._outcomes.append(entry)
        self._append_jsonl({"type": "outcome", **entry})
        return entry

    def stats(self) -> dict[str, Any]:
        with self._lock:
            n_receipts = len(self._receipts)
            n_outcomes = len(self._outcomes)
            incidents = sum(1 for o in self._outcomes if o["incident_occurred"])
        return {
            "receipts_issued": n_receipts,
            "outcomes_recorded": n_outcomes,
            "incidents_recorded": incidents,
            "calibration_ready": n_outcomes >= 50,
        }

    def _append_jsonl(self, record: dict[str, Any]) -> None:
        if self.log_path is None:
            return
        self.log_path.parent.mkdir(parents=True, exist_ok=True)
        with self.log_path.open("a", encoding="utf-8") as f:
            f.write(json.dumps(record, ensure_ascii=False) + "\n")


class BillingController:
    """In-memory rate limiter, API-key authenticator, x402 verifier, and Stripe meter router."""

    def __init__(
        self,
        config: BillingConfig | None = None,
        stripe_transport: Callable[[dict[str, Any]], dict[str, Any]] | None = None,
        x402_verifier: Callable[[str, str, float], bool] | None = None,
        audit_log_path: Path | None = None,
    ):
        self.config = config if config is not None else BillingConfig.from_env()
        self.meter = StripeMeterRecorder(
            api_key=self.config.stripe_api_key,
            event_name=self.config.stripe_meter_event_name,
            transport=stripe_transport,
        )
        self.ledger = AuditReceiptLedger(secret=self.config.audit_hmac_secret, log_path=audit_log_path)
        self._x402_verifier = x402_verifier
        self._usage: dict[str, tuple[int, float]] = {}
        self._lock = threading.Lock()

    def resolve_identity(self, headers: Any, client_host: str) -> tuple[str, str, str | None, int]:
        """Return (principal_id, tier, stripe_customer_id, limit)."""
        api_key = (headers.get("x-api-key") or "").strip()
        if not api_key:
            auth = (headers.get("authorization") or "").strip()
            if auth.lower().startswith("bearer "):
                api_key = auth[7:].strip()

        if api_key and api_key in self.config.api_keys:
            meta = self.config.api_keys[api_key]
            tier = str(meta.get("tier", "pro")).lower()
            cust = meta.get("stripe_customer_id")
            limit = (
                self.config.enterprise_limit
                if tier == "enterprise"
                else self.config.pro_limit
                if tier == "pro"
                else self.config.free_limit
            )
            return f"key:{hashlib.sha256(api_key.encode()).hexdigest()[:12]}", tier, cust, limit

        # Also support prefix conventions in non-enforced dev mode or configured keys
        if api_key and not self.config.enforce_billing:
            if api_key.startswith("why_ent_"):
                return f"dev:{api_key[:14]}", "enterprise", f"cus_dev_{api_key[8:14]}", self.config.enterprise_limit
            if api_key.startswith("why_pro_"):
                return f"dev:{api_key[:14]}", "pro", f"cus_dev_{api_key[8:14]}", self.config.pro_limit

        return f"ip:{client_host or 'unknown'}", "free", None, self.config.free_limit

    def verify_x402_payment(self, header_value: str, path: str, price_usd: float) -> bool:
        """Verify an incoming `X-PAYMENT` or `PAYMENT-SIGNATURE` header."""
        if not header_value:
            return False
        if self._x402_verifier is not None:
            return bool(self._x402_verifier(header_value, path, price_usd))

        # Decode base64 JSON x402 payload: {"amount_usd": ..., "network": ..., "nonce": ..., "sig": ...}
        try:
            raw = base64.b64decode(header_value.encode("utf-8")).decode("utf-8")
            data = json.loads(raw)
        except Exception:  # noqa: BLE001
            return False

        if not isinstance(data, dict):
            return False
        paid_usd = float(data.get("amount_usd", 0.0))
        if paid_usd + 1e-9 < price_usd:
            return False

        if self.config.x402_shared_secret:
            nonce = str(data.get("nonce", ""))
            expected = hmac.new(
                self.config.x402_shared_secret.encode("utf-8"),
                f"{nonce}:{paid_usd:.6f}:{path}".encode("utf-8"),
                hashlib.sha256,
            ).hexdigest()
            return hmac.compare_digest(expected, str(data.get("sig", "")))

        # Without a shared secret configured, require explicit well-formed receipt fields (dev/test verification)
        return bool(data.get("payer") and data.get("tx_hash") and data.get("network") == self.config.x402_network)

    def make_x402_challenge(self, path: str, price_usd: float) -> dict[str, Any]:
        return {
            "x402Version": 1,
            "scheme": "exact",
            "network": self.config.x402_network,
            "asset": self.config.x402_asset,
            "maxAmountRequiredUsd": price_usd,
            "payTo": self.config.x402_pay_to,
            "resource": path,
            "description": f"why-2 Oracle metered burst call for {path}",
            "headersAccepted": ["X-PAYMENT", "PAYMENT-SIGNATURE"],
        }

    def check_and_consume(self, principal: str, limit: int) -> tuple[bool, int, int]:
        """Increment quota counter; return (allowed, remaining, reset_epoch)."""
        now = time.time()
        with self._lock:
            count, window_start = self._usage.get(principal, (0, now))
            if now - window_start >= self.config.window_seconds:
                count, window_start = 0, now
            reset_epoch = int(window_start + self.config.window_seconds)
            if count >= limit:
                return False, 0, reset_epoch
            count += 1
            self._usage[principal] = (count, window_start)
            return True, max(0, limit - count), reset_epoch


class BillingAndX402Middleware(BaseHTTPMiddleware):
    """FastAPI/Starlette middleware enforcing rate limits, x402 HTTP 402 bursts, and Stripe metering."""

    def __init__(self, app: Any, controller: BillingController):
        super().__init__(app)
        self.controller = controller

    async def dispatch(self, request: Request, call_next: Any) -> Response:
        path = request.url.path
        if (
            path in DISCOVERY_EXEMPT_PATHS
            or path.startswith("/views/")
            or path.startswith("/data/")
        ):
            return await call_next(request)

        client_host = request.client.host if request.client else "unknown"
        principal, tier, stripe_customer_id, limit = self.controller.resolve_identity(
            request.headers, client_host
        )
        request.state.why2_tier = tier
        request.state.why2_principal = principal

        # Check API-key requirement when billing is strictly enforced on non-free endpoints
        allowed, remaining, reset_epoch = self.controller.check_and_consume(principal, limit)
        paid_via_x402 = False

        if not allowed:
            price = price_for_path(path)
            pay_header = (
                request.headers.get("x-payment")
                or request.headers.get("payment-signature")
                or ""
            ).strip()
            if self.controller.config.x402_enabled and pay_header and self.controller.verify_x402_payment(pay_header, path, price):
                paid_via_x402 = True
            elif self.controller.config.x402_enabled:
                challenge = self.controller.make_x402_challenge(path, price)
                encoded = base64.b64encode(json.dumps(challenge).encode("utf-8")).decode("ascii")
                return JSONResponse(
                    status_code=402,
                    content={
                        "error": "payment_required",
                        "message": (
                            f"Free tier quota ({limit} requests) exhausted. Supply an upgraded X-API-Key "
                            f"or attach an x402 payment header (X-PAYMENT / PAYMENT-SIGNATURE) for ${price:.3f} USD."
                        ),
                        "x402": challenge,
                    },
                    headers={
                        "PAYMENT-REQUIRED": encoded,
                        "X-Payment-Required": encoded,
                        "X-RateLimit-Limit": str(limit),
                        "X-RateLimit-Remaining": "0",
                        "X-RateLimit-Reset": str(reset_epoch),
                        "X-Why2-Tier": tier,
                    },
                )
            else:
                return JSONResponse(
                    status_code=429,
                    content={"error": "rate_limit_exceeded", "limit": limit, "reset_epoch": reset_epoch},
                    headers={
                        "X-RateLimit-Limit": str(limit),
                        "X-RateLimit-Remaining": "0",
                        "X-RateLimit-Reset": str(reset_epoch),
                        "X-Why2-Tier": tier,
                    },
                )

        response: Response = await call_next(request)

        # Record Stripe Billing Meter usage for metered Pro / Enterprise tiers on successful calls
        if tier in ("pro", "enterprise") and stripe_customer_id and response.status_code < 400:
            self.controller.meter.record(customer_id=stripe_customer_id, path=path, units=1, tier=tier)

        response.headers["X-RateLimit-Limit"] = str(limit)
        response.headers["X-RateLimit-Remaining"] = str(remaining)
        response.headers["X-RateLimit-Reset"] = str(reset_epoch)
        response.headers["X-Why2-Tier"] = "x402_burst" if paid_via_x402 else tier
        return response
