"""Periodic Kalshi & Polymarket Ingestion + Causal Cognitive-Bias Debiasing Engine.

Uniquely differentiates `why-2` from raw prediction-market aggregators by decomposing
Kalshi and Polymarket contract prices across `why-2`'s executable cognitive-bias laws
AND 2026 empirical prediction-market calibration research:

  Empirical calibration literature grounded here:
    - arXiv:2602.19520 (Nam Anh Le, Feb/Aug 2026; 353M trades across 429k Kalshi &
      Polymarket binary contracts):
        * Universal horizon effect: calibration slope rises from 0.99 (<1 hr) to 1.32
          (>1 month), compressing long-horizon prices toward 50% (30.2% of variance).
        * Domain-specific structural biases (26.0% of variance): Politics is persistently
          underconfident/compressed (slopes 0.93-1.83, intercept +0.15); Weather &
          Entertainment are overconfident at short horizons (slopes 0.69-0.97, intercept -0.09);
          Sports is well calibrated short/medium (0.90-1.10) and underconfident >1 month (1.74).
        * Trade-size / venue microstructure: Kalshi political contracts show a +0.53
          large-trade compression gap (1.74 vs 1.19) that does not replicate on Polymarket (+0.08).
    - arXiv:2609.12878 (Sept 2026; 588M Polymarket trades by 2.48M accounts):
        * Favorite-longshot bias (FLB): purchases <10c lose 19.3c/$, >=90c earn 0.83c/$;
          robust in Politics and Crypto, absent in Sports.

  Executable `why-2` laws invoked directly from Tools/laws/eras/*.py:
    - `tail-overweight`      (Tversky & Kahneman 1992 prospect_weight inverse)
    - `present-bias`         (Mazur 1987 hyperbolic_value horizon discounting)
    - `in-group-bias`        (ingroup_superiority partisan predisposition skew)
    - `confirmation-filter`  (congenial_share echo-chamber amplification)
    - `availability-bias`    (perceived_ratio vivid headline tail inflation)
    - `overconfidence-gap`   (above_median_share short-horizon/thin-market overconfidence)
    - `status-quo-inertia`   (default_share incumbent/default stickiness)
    - `crowd-forecast`       (pooled_chance correlated crowd error floor)

Epistemic honesty:
  - Empirical slope priors cite arXiv:2602.19520 and arXiv:2609.12878 directly, while the
    composite per-contract debiased probability is explicitly tagged `heuristic_approx` (`≈`)
    until our own periodic snapshot archive settles >=50 contracts out-of-sample (tracked via
    Brier score: `raw_market_brier` vs `debiased_why2_brier`).
"""
from __future__ import annotations

import datetime
import json
import math
import re
import threading
import urllib.error
import urllib.request
from pathlib import Path
from typing import Any, Callable
from urllib.parse import quote

from .engine import Why2Oracle
from .models import CalibrationInfo, ResponseEnvelope

POLYMARKET_GAMMA_URL = (
    "https://gamma-api.polymarket.com/markets"
    "?limit=40&active=true&closed=false&order=volume24hr&ascending=false"
)
KALSHI_PUBLIC_BASE = "https://api.elections.kalshi.com/trade-api/v2/markets"
KALSHI_DEFAULT_SERIES = ("KXFED", "KXPRES", "KXSENATE", "KXCPI", "KXGDP", "KXGPT", "KXCLAUDE")

# Domain-level calibration parameters anchored in arXiv:2602.19520 & arXiv:2609.12878
DOMAIN_CALIBRATION: dict[str, dict[str, float]] = {
    "politics": {
        "flb_strength": 0.35,          # Robust FLB (arXiv:2609.12878)
        "domain_slope_offset": 0.15,   # Persistent political compression (arXiv:2602.19520)
        "kalshi_scale_offset": 0.12,   # Platform-specific Kalshi large-trade compression
        "partisan_sensitivity": 0.45,  # Susceptibility to in-group-bias / confirmation-filter
        "salience_factor": 0.20,
    },
    "geopolitics": {
        "flb_strength": 0.35,
        "domain_slope_offset": 0.10,
        "kalshi_scale_offset": 0.06,
        "partisan_sensitivity": 0.30,
        "salience_factor": 0.35,       # High availability-bias on war/crisis headlines
    },
    "crypto": {
        "flb_strength": 0.40,          # Strong FLB in Crypto (arXiv:2609.12878)
        "domain_slope_offset": 0.05,
        "kalshi_scale_offset": 0.02,
        "partisan_sensitivity": 0.20,
        "salience_factor": 0.30,
    },
    "ai_tech": {
        "flb_strength": 0.25,
        "domain_slope_offset": 0.04,
        "kalshi_scale_offset": 0.03,
        "partisan_sensitivity": 0.18,
        "salience_factor": 0.28,
    },
    "economics": {
        "flb_strength": 0.06,          # Macro Fed/CPI strikes are bond-market arbitraged; cap tail sharpening
        "domain_slope_offset": 0.02,
        "kalshi_scale_offset": 0.0,
        "partisan_sensitivity": 0.12,
        "salience_factor": 0.12,
    },
    "weather": {
        "flb_strength": 0.10,
        "domain_slope_offset": -0.09,  # Short-horizon overconfidence (arXiv:2602.19520)
        "kalshi_scale_offset": 0.0,
        "partisan_sensitivity": 0.0,
        "salience_factor": 0.10,
    },
    "entertainment": {
        "flb_strength": 0.15,
        "domain_slope_offset": -0.09,  # Overconfidence (arXiv:2602.19520)
        "kalshi_scale_offset": 0.0,
        "partisan_sensitivity": 0.10,
        "salience_factor": 0.20,
    },
    "sports": {
        "flb_strength": 0.0,           # FLB empirically absent in Sports (arXiv:2609.12878)
        "domain_slope_offset": 0.0,
        "kalshi_scale_offset": 0.0,
        "partisan_sensitivity": 0.05,
        "salience_factor": 0.05,
    },
    "other": {
        "flb_strength": 0.20,
        "domain_slope_offset": 0.02,
        "kalshi_scale_offset": 0.02,
        "partisan_sensitivity": 0.10,
        "salience_factor": 0.15,
    },
}

_VIVID_KEYWORDS = (
    "war",
    "invade",
    "invasion",
    "nuclear",
    "ceasefire",
    "crash",
    "default",
    "recession",
    "impeach",
    "assassination",
    "agi",
    "ban",
    "tariff",
    "strike",
    "taiwan",
    "hormuz",
)


def _clamp_p(p: float, eps: float = 0.005) -> float:
    return max(eps, min(1.0 - eps, float(p)))


def _logit(p: float) -> float:
    p_c = _clamp_p(p)
    return math.log(p_c / (1.0 - p_c))


def _sigmoid(x: float) -> float:
    if x >= 0:
        z = math.exp(-min(50.0, x))
        return 1.0 / (1.0 + z)
    z = math.exp(max(-50.0, x))
    return z / (1.0 + z)


def classify_market_domain(title: str, explicit_category: str | None = None) -> str:
    """Classify a Kalshi/Polymarket contract into a calibration domain."""
    text = f"{explicit_category or ''} {title}".lower()
    if any(k in text for k in ("president", "election", "senate", "house", "democrat", "republican", "nomination", "prime minister", "parliament", "governor", "congress", "trump", "newsom", "vance", "vote", "party")):
        return "politics"
    if any(k in text for k in ("war", "ceasefire", "taiwan", "ukraine", "russia", "iran", "china", "nato", "strait", "hormuz", "sanction", "tariff", "treaty", "regime", "coup", "missile", "blockade")):
        return "geopolitics"
    if any(k in text for k in ("openai", "gpt", "claude", "anthropic", "gemini", "agi", "llm", "h100", "nvidia", "tsmc", "waymo", "robot", "humanoid", "ai ")):
        return "ai_tech"
    if any(k in text for k in ("bitcoin", "btc", "ethereum", "eth", "solana", "crypto", "token", "stablecoin", "microstrategy")):
        return "crypto"
    if any(k in text for k in ("fed ", "federal funds", "interest rate", "cpi", "inflation", "gdp", "recession", "unemployment", "payroll", "s&p", "oil", "gold", "yield")):
        return "economics"
    if any(k in text for k in ("temperature", "hurricane", "rainfall", "snow", "weather", "degrees")):
        return "weather"
    if any(k in text for k in ("nfl", "nba", "mlb", "nhl", "ufc", "soccer", "premier league", "champions league", "super bowl", "world cup", "match", "playoffs", " fc", " club", "united ", "tennis", "golf", "formula 1")):
        return "sports"
    if any(k in text for k in ("oscar", "grammy", "emmy", "box office", "movie", "album", "spotify", "netflix")):
        return "entertainment"
    return "other"


def _days_until(iso_date: str | None, now: datetime.datetime | None = None) -> float:
    if not iso_date:
        return 90.0
    ref = now or datetime.datetime.now(datetime.timezone.utc)
    try:
        cleaned = iso_date.replace("Z", "+00:00")
        dt = datetime.datetime.fromisoformat(cleaned)
        if dt.tzinfo is None:
            dt = dt.replace(tzinfo=datetime.timezone.utc)
        return max(0.05, (dt - ref).total_seconds() / 86400.0)
    except ValueError:
        return 90.0


def _invert_prospect_weight(observed_p: float, weight_fn: Callable[[float, float], float], gamma: float = 0.61) -> float:
    """Invert Tversky-Kahneman prospect_weight(p_true, gamma) = observed_p via bisection."""
    target = _clamp_p(observed_p, 1e-4)
    lo, hi = 1e-4, 1.0 - 1e-4
    for _ in range(48):
        mid = (lo + hi) / 2.0
        if float(weight_fn(mid, gamma)) < target:
            lo = mid
        else:
            hi = mid
    return (lo + hi) / 2.0


def _http_get_json(url: str, timeout: float = 10.0) -> Any:
    req = urllib.request.Request(
        url,
        headers={"User-Agent": "why2-oracle/1.0 (+https://github.com/atonalfreerider/why-2)"},
    )
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def fetch_polymarket_markets(
    limit: int = 25,
    fetcher: Callable[[str], Any] | None = None,
) -> list[dict[str, Any]]:
    """Fetch active binary Yes/No contracts from Polymarket's public read-only Gamma API."""
    get_json = fetcher or _http_get_json
    raw_list = get_json(POLYMARKET_GAMMA_URL)
    if not isinstance(raw_list, list):
        return []
    out: list[dict[str, Any]] = []
    for m in raw_list:
        if not isinstance(m, dict):
            continue
        question = str(m.get("question") or "").strip()
        if not question:
            continue
        try:
            outcomes = json.loads(m["outcomes"]) if isinstance(m.get("outcomes"), str) else (m.get("outcomes") or [])
            prices = json.loads(m["outcomePrices"]) if isinstance(m.get("outcomePrices"), str) else (m.get("outcomePrices") or [])
        except (ValueError, TypeError):
            continue
        if len(outcomes) != 2 or len(prices) != 2:
            continue
        # Only binary Yes/No contracts
        if str(outcomes[0]).strip().lower() != "yes":
            continue
        try:
            yes_p = float(prices[0])
        except (ValueError, TypeError):
            continue
        if not (0.005 <= yes_p <= 0.995):
            continue
        vol = float(m.get("volumeNum") or m.get("volume24hr") or 0.0)
        liq = float(m.get("liquidityNum") or 0.0)
        slug = str(m.get("slug") or m.get("id") or "")
        out.append(
            {
                "id": f"polymarket:{m.get('id') or slug}",
                "venue": "polymarket",
                "ticker": slug,
                "title": question,
                "domain": classify_market_domain(question, m.get("category")),
                "raw_yes_prob": round(yes_p, 4),
                "volume_usd": round(vol, 2),
                "liquidity_usd": round(liq, 2),
                "close_time": m.get("endDate"),
                "url": f"https://polymarket.com/event/{slug}" if slug else "https://polymarket.com",
                "resolution_source": str(m.get("resolutionSource") or "Polymarket resolution rules"),
            }
        )
        if len(out) >= limit:
            break
    return out


def fetch_kalshi_markets(
    limit: int = 25,
    series_tickers: tuple[str, ...] = KALSHI_DEFAULT_SERIES,
    fetcher: Callable[[str], Any] | None = None,
) -> list[dict[str, Any]]:
    """Fetch active non-parlay binary contracts from Kalshi's public read-only v2 API."""
    get_json = fetcher or _http_get_json
    out: list[dict[str, Any]] = []
    seen: set[str] = set()

    series_urls = [
        (s, f"{KALSHI_PUBLIC_BASE}?limit=15&status=open&series_ticker={s}") for s in series_tickers
    ]
    per_series_cap = max(2, (limit + len(series_tickers) - 1) // max(1, len(series_tickers)))
    urls: list[tuple[str | None, str]] = [*series_urls, (None, f"{KALSHI_PUBLIC_BASE}?limit=40&status=open")]

    for series_tag, url in urls:
        if len(out) >= limit:
            break
        try:
            payload = get_json(url)
        except Exception:  # noqa: BLE001
            continue
        markets = payload.get("markets", []) if isinstance(payload, dict) else []
        added_this_series = 0
        for m in markets:
            if not isinstance(m, dict):
                continue
            ticker = str(m.get("ticker") or "").strip()
            if not ticker or ticker in seen or ticker.startswith("KXMVE"):
                continue
            title = str(m.get("title") or "").strip()
            if not title:
                continue

            # Parse 2027 dollar-string fields first, then legacy cent integer fields
            yes_p = _parse_kalshi_midpoint(m)
            if yes_p is None or not (0.005 <= yes_p <= 0.995):
                continue

            seen.add(ticker)
            vol = float(m.get("volume") or m.get("volume_24h") or 0.0)
            oi = float(m.get("open_interest") or 0.0)
            out.append(
                {
                    "id": f"kalshi:{ticker.lower()}",
                    "venue": "kalshi",
                    "ticker": ticker,
                    "title": title,
                    "domain": classify_market_domain(title, m.get("category")),
                    "raw_yes_prob": round(yes_p, 4),
                    "volume_usd": round(vol, 2),
                    "liquidity_usd": round(oi, 2),
                    "close_time": m.get("close_time") or m.get("expiration_time"),
                    "url": f"https://kalshi.com/markets/{str(m.get('event_ticker') or ticker).lower()}",
                    "resolution_source": "Kalshi Exchange Rulebook",
                }
            )
            added_this_series += 1
            if len(out) >= limit:
                break
            if series_tag is not None and added_this_series >= per_series_cap:
                break
    return out


def _parse_kalshi_midpoint(m: dict[str, Any]) -> float | None:
    def _f(k: str) -> float | None:
        v = m.get(k)
        if v is None or v == "":
            return None
        try:
            return float(v)
        except (ValueError, TypeError):
            return None

    bid = _f("yes_bid_dollars")
    ask = _f("yes_ask_dollars")
    last = _f("last_price_dollars")
    if bid is not None and ask is not None and 0.0 <= bid <= ask <= 1.0 and (bid > 0 or ask < 1):
        return (bid + ask) / 2.0
    if last is not None and 0.0 < last < 1.0:
        return last
    # Legacy cent integers (0..100)
    bid_c = _f("yes_bid")
    ask_c = _f("yes_ask")
    last_c = _f("last_price")
    if bid_c is not None and ask_c is not None and (bid_c > 0 or ask_c < 100):
        return ((bid_c + ask_c) / 2.0) / 100.0
    if last_c is not None and 0 < last_c < 100:
        return last_c / 100.0
    return None


class PredictionMarketBiasEngine:
    """Manages periodic Kalshi & Polymarket snapshots + why-2 causal cognitive-bias debiasing."""

    def __init__(
        self,
        oracle: Why2Oracle,
        snapshot_path: Path | None = None,
    ):
        self.oracle = oracle
        if snapshot_path is not None:
            self.snapshot_path = snapshot_path
        else:
            bundled = self.oracle.store._resolve_optional_file(
                "oracle/market_snapshots.json", "Tools/oracle/data/market_snapshots.json"
            )
            self.snapshot_path = bundled or (Path(__file__).resolve().parent / "data" / "market_snapshots.json")
        self._lock = threading.Lock()
        self._markets: dict[str, dict[str, Any]] = {}
        self._history: list[dict[str, Any]] = []
        self._resolutions: dict[str, dict[str, Any]] = {}
        self._last_synced_utc: str | None = None
        self._load_initial_seed()

    def _load_initial_seed(self) -> None:
        # 1. Seed from locked repo Tools/laws/now/data/market.json (read-only!)
        now_market_path = self.oracle.store._resolve_optional_file(
            "now/data/market.json", "Tools/laws/now/data/market.json"
        )
        if now_market_path and now_market_path.exists():
            raw = json.loads(now_market_path.read_text(encoding="utf-8"))
            for k, item in raw.items():
                if k == "note" or not isinstance(item, dict) or "p" not in item:
                    continue
                venue = str(item.get("where", "kalshi")).strip().lower()
                if venue not in ("kalshi", "polymarket"):
                    continue
                mid = f"{venue}:{k}"
                traded_str = str(item.get("traded", ""))
                is_thin = "thin" in traded_str.lower()
                est_vol = 40_000.0 if is_thin else 1_500_000.0
                title = f"{k}: {item.get('settles', '')}".strip(": ")
                self._markets[mid] = {
                    "id": mid,
                    "venue": venue,
                    "ticker": k,
                    "title": title,
                    "domain": classify_market_domain(title),
                    "raw_yes_prob": float(item["p"]),
                    "volume_usd": est_vol,
                    "liquidity_usd": est_vol * 0.25,
                    "close_time": "2027-06-30T23:59:00Z",
                    "url": item.get("url", ""),
                    "resolution_source": item.get("settles", ""),
                    "linked_why2_ask_id": k if k in self.oracle.store.months_asks else None,
                    "source_tag": "why2_now_market_seed_2026_12_28",
                }

        # 2. Overlay persisted periodic snapshot file if present
        if self.snapshot_path.exists():
            try:
                saved = json.loads(self.snapshot_path.read_text(encoding="utf-8"))
                self._last_synced_utc = saved.get("last_synced_utc")
                for m in saved.get("markets", []):
                    if isinstance(m, dict) and m.get("id"):
                        self._markets[m["id"]] = m
                self._history = list(saved.get("history", []))
                self._resolutions = dict(saved.get("resolutions", {}))
            except Exception:  # noqa: BLE001
                pass

    def sync_live_markets(
        self,
        limit_per_venue: int = 20,
        polymarket_fetcher: Callable[[str], Any] | None = None,
        kalshi_fetcher: Callable[[str], Any] | None = None,
        persist: bool = True,
    ) -> dict[str, Any]:
        """Pull fresh Kalshi + Polymarket contracts, compute bias decomposition, and persist snapshot."""
        now_iso = datetime.datetime.now(datetime.timezone.utc).isoformat()
        errors: list[str] = []
        pm_rows: list[dict[str, Any]] = []
        ka_rows: list[dict[str, Any]] = []

        try:
            pm_rows = fetch_polymarket_markets(limit=limit_per_venue, fetcher=polymarket_fetcher)
        except Exception as exc:  # noqa: BLE001
            errors.append(f"polymarket: {type(exc).__name__}: {exc}")

        try:
            ka_rows = fetch_kalshi_markets(limit=limit_per_venue, fetcher=kalshi_fetcher)
        except Exception as exc:  # noqa: BLE001
            errors.append(f"kalshi: {type(exc).__name__}: {exc}")

        ingested = pm_rows + ka_rows
        with self._lock:
            for row in ingested:
                row["synced_at_utc"] = now_iso
                self._markets[row["id"]] = row
                # Pre-record initial debiased point in append-only history for out-of-sample scoring
                debiased = self.debias_contract(
                    title=row["title"],
                    raw_yes_prob=row["raw_yes_prob"],
                    venue=row["venue"],
                    domain=row["domain"],
                    days_to_resolution=_days_until(row.get("close_time")),
                    volume_usd=row.get("volume_usd", 0.0),
                    market_id=row["id"],
                ).result
                self._history.append(
                    {
                        "captured_at_utc": now_iso,
                        "market_id": row["id"],
                        "venue": row["venue"],
                        "domain": row["domain"],
                        "raw_yes_prob": row["raw_yes_prob"],
                        "debiased_yes_prob": debiased["debiased_yes_prob_approx"],
                    }
                )
            if len(self._history) > 5000:
                self._history = self._history[-5000:]
            self._last_synced_utc = now_iso
            if persist:
                self._save_snapshot_locked()

        return {
            "synced_at_utc": now_iso,
            "polymarket_fetched": len(pm_rows),
            "kalshi_fetched": len(ka_rows),
            "total_tracked_markets": len(self._markets),
            "history_records": len(self._history),
            "errors": errors,
        }

    def _save_snapshot_locked(self) -> None:
        self.snapshot_path.parent.mkdir(parents=True, exist_ok=True)
        payload = {
            "last_synced_utc": self._last_synced_utc,
            "markets": list(self._markets.values()),
            "history": self._history[-2000:],
            "resolutions": self._resolutions,
        }
        self.snapshot_path.write_text(json.dumps(payload, indent=2, ensure_ascii=False), encoding="utf-8")

    def list_markets(
        self,
        venue: str | None = None,
        domain: str | None = None,
        query: str | None = None,
        limit: int = 30,
    ) -> ResponseEnvelope:
        """List tracked Kalshi & Polymarket contracts with live cognitive-bias debiasing summaries."""
        v_q = (venue or "").strip().lower()
        d_q = (domain or "").strip().lower()
        txt_q = (query or "").strip().lower()

        with self._lock:
            rows = list(self._markets.values())
            last_sync = self._last_synced_utc

        filtered = []
        for m in rows:
            if v_q and m.get("venue") != v_q:
                continue
            if d_q and m.get("domain") != d_q:
                continue
            if txt_q and txt_q not in f"{m.get('id', '')} {m.get('title', '')}".lower():
                continue
            filtered.append(m)

        filtered.sort(key=lambda x: -float(x.get("volume_usd") or 0.0))
        items = []
        for m in filtered[: max(1, min(100, int(limit)))]:
            deb = self.debias_contract(
                title=m["title"],
                raw_yes_prob=float(m["raw_yes_prob"]),
                venue=m["venue"],
                domain=m.get("domain"),
                days_to_resolution=_days_until(m.get("close_time")),
                volume_usd=float(m.get("volume_usd") or 0.0),
                market_id=m["id"],
            ).result
            items.append(
                {
                    "id": m["id"],
                    "venue": m["venue"],
                    "ticker": m.get("ticker"),
                    "title": m["title"],
                    "domain": deb["domain"],
                    "raw_yes_prob": deb["raw_yes_prob"],
                    "debiased_yes_prob_approx": deb["debiased_yes_prob_approx"],
                    "bias_shift_pct_pts": deb["bias_shift_pct_pts"],
                    "p10_approx": deb["p10_approx"],
                    "p90_approx": deb["p90_approx"],
                    "volume_usd": m.get("volume_usd"),
                    "close_time": m.get("close_time"),
                    "dominant_bias_laws": [b["law_id"] for b in deb["bias_decomposition"][:3]],
                    "visual_url": f"{self.oracle.base_url}/views/cards/market/{quote(m['id'], safe='')}",
                }
            )

        return ResponseEnvelope(
            result={
                "last_synced_utc": last_sync,
                "total_tracked": len(self._markets),
                "matched_count": len(items),
                "markets": items,
            },
            epistemic_status="heuristic_approx",
            calibration=CalibrationInfo(
                beats_naive=None,
                interval_80_coverage=None,
                register_sha256=None,
                empirical_note=(
                    "Combines live/seeded Kalshi & Polymarket midpoints with causal cognitive-bias debiasing "
                    "anchored in arXiv:2602.19520 (353M trades), arXiv:2609.12878 (588M trades), and why-2's "
                    "executable behavioral laws. Composite adjustment is tagged heuristic_approx (≈) until >=50 "
                    "tracked contracts resolve out-of-sample."
                ),
                known_blindspots=[
                    "Prediction-market resolution disputes (UMA votes vs exchange rulebooks) can override headline truth.",
                    "Cognitive-bias adjustments are aggregate statistical priors (≈) and cannot observe private insider order flow.",
                ],
            ),
            sources=[
                "Kalshi Public Trade API v2 (api.elections.kalshi.com)",
                "Polymarket Gamma API (gamma-api.polymarket.com)",
                "arXiv:2602.19520 (353M Kalshi + Polymarket trades)",
                "arXiv:2609.12878 (588M Polymarket trades)",
                "Tools/laws/now/data/market.json",
            ],
            visual_url=f"{self.oracle.base_url}/views/cards/track-record",
        )

    def get_market_analysis(
        self,
        market_id: str,
        partisan_trader_skew: float = 0.0,
        salience_override: str | None = None,
    ) -> ResponseEnvelope:
        """Analyze one tracked Kalshi/Polymarket contract by ID with full why-2 bias decomposition."""
        with self._lock:
            m = self._markets.get(market_id)
            if m is None:
                # Try matching suffix / ticker
                low = market_id.strip().lower()
                for k, v in self._markets.items():
                    if k.lower() == low or str(v.get("ticker", "")).lower() == low:
                        m = v
                        break
        if m is None:
            raise KeyError(f"Unknown market_id '{market_id}'. Call GET /v1/markets to list tracked contracts.")

        return self.debias_contract(
            title=m["title"],
            raw_yes_prob=float(m["raw_yes_prob"]),
            venue=m["venue"],
            domain=m.get("domain"),
            days_to_resolution=_days_until(m.get("close_time")),
            volume_usd=float(m.get("volume_usd") or 0.0),
            partisan_trader_skew=partisan_trader_skew,
            salience_override=salience_override,
            market_id=m["id"],
            url=m.get("url"),
            linked_why2_ask_id=m.get("linked_why2_ask_id"),
        )

    def debias_contract(
        self,
        *,
        title: str,
        raw_yes_prob: float,
        venue: str = "polymarket",
        domain: str | None = None,
        days_to_resolution: float = 60.0,
        volume_usd: float = 500_000.0,
        partisan_trader_skew: float = 0.0,
        salience_override: str | None = None,
        incumbent_is_yes: bool | None = None,
        twitter_hype_score: float = 0.0,
        physical_confirmation: float = 0.0,
        cross_venue_prob: float | None = None,
        ceo_signal_logit: float = 0.0,
        market_id: str | None = None,
        url: str | None = None,
        linked_why2_ask_id: str | None = None,
    ) -> ResponseEnvelope:
        """Decompose and debias any Kalshi/Polymarket probability using why-2's executable cognitive-bias laws & Story-Shield v2."""
        p_raw = _clamp_p(raw_yes_prob)
        venue_norm = venue.strip().lower()
        dom = (domain or classify_market_domain(title)).strip().lower()
        if dom not in DOMAIN_CALIBRATION:
            dom = "other"
        dom_cfg = DOMAIN_CALIBRATION[dom]
        days = max(0.05, float(days_to_resolution))
        vol = max(0.0, float(volume_usd))
        skew = max(-1.0, min(1.0, float(partisan_trader_skew)))
        tw_hype = max(-1.0, min(1.0, float(twitter_hype_score)))
        phys_conf = max(0.0, min(1.0, float(physical_confirmation)))
        ceo_logit = max(-0.85, min(0.85, float(ceo_signal_logit)))

        # Invoke why-2's REAL executable Python laws from Tools/laws/eras/*.py
        law_funcs = self.oracle.store.law_funcs
        prospect_fn = law_funcs["tail-overweight"]         # prospect_weight(p, gamma=0.61)
        present_fn = law_funcs["present-bias"]             # hyperbolic_value(amount, delay_days, k=0.016)
        ingroup_fn = law_funcs["in-group-bias"]            # ingroup_superiority(d=0.32)
        confirm_fn = law_funcs["confirmation-filter"]      # congenial_share(ratio=2.0)
        avail_fn = law_funcs["availability-bias"]          # perceived_ratio(true_ratio, beta=0.5)
        overconf_fn = law_funcs["overconfidence-gap"]      # above_median_share(shift_sd=0.84)
        status_quo_fn = law_funcs["status-quo-inertia"]    # default_share(p_active, mult=2.0)

        l_cur = _logit(p_raw)
        decomposition: list[dict[str, Any]] = []

        # Macro / bond-arbitraged tail guard prevents over-sharpening near-certain Fed/CPI strikes
        tail_guard = 1.0 / (1.0 + max(0.0, abs(l_cur) - 2.0)) if dom == "economics" else 1.0

        # 1. Favorite-Longshot Bias via why-2 `tail-overweight` (prospect_weight inverse + arXiv:2609.12878)
        p_unweighted = _invert_prospect_weight(p_raw, prospect_fn, gamma=0.61)
        flb_weight = dom_cfg["flb_strength"] * tail_guard
        delta_flb = flb_weight * (_logit(p_unweighted) - l_cur)
        l_cur += delta_flb
        decomposition.append(
            {
                "law_id": "tail-overweight",
                "mechanism": "Favorite-Longshot Bias (Tversky-Kahneman prospect_weight inverse; arXiv:2609.12878)",
                "law_output_value": round(p_unweighted, 4),
                "delta_logit": round(delta_flb, 4),
                "active": abs(delta_flb) >= 0.005,
                "note": (
                    "Sports contracts show empirically absent FLB (arXiv:2609.12878); zero adjustment applied."
                    if dom == "sports"
                    else "Longshots (<10c) empirically lose ~19.3c/$ and favorites (>=90c) underpay slightly; tail-capped on bond-arbitraged macro strikes."
                ),
            }
        )

        # 2. Universal Horizon Underconfidence via why-2 `present-bias` (Mazur hyperbolic_value + arXiv:2602.19520)
        # Taper short horizons (<=10d) and keep Sports <=21d un-stretched per arXiv:2602.19520 & 2026 OOS replay
        pv_factor = float(present_fn(1.0, days, 0.016))  # 1/(1 + 0.016 * days)
        horizon_taper = min(1.0, max(0.0, (days - 5.0) / 10.0))
        if dom == "sports" and days <= 21.0:
            horizon_taper = 0.0
        horizon_slope = 1.0 + (0.33 * (1.0 - pv_factor) - 0.01) * horizon_taper
        domain_slope = horizon_slope + (dom_cfg["domain_slope_offset"] * horizon_taper) + (
            dom_cfg["kalshi_scale_offset"] * horizon_taper if venue_norm == "kalshi" else 0.0
        )
        delta_horizon = (domain_slope - 1.0) * l_cur * 0.65 * tail_guard
        l_cur += delta_horizon
        decomposition.append(
            {
                "law_id": "present-bias",
                "mechanism": "Horizon Compression & Domain Calibration Slope (Mazur hyperbolic_value; arXiv:2602.19520)",
                "law_output_value": round(pv_factor, 4),
                "effective_calibration_slope": round(domain_slope, 3),
                "delta_logit": round(delta_horizon, 4),
                "active": abs(delta_horizon) >= 0.005,
                "note": (
                    f"At {days:.1f} days to resolution in '{dom}' on {venue_norm}, empirical slope ≈ {domain_slope:.2f} "
                    "(tapered at <=10d and Sports <=21d where markets are already near-calibrated)."
                ),
            }
        )

        # 3. Political / Tribal Predisposition via why-2 `in-group-bias` + `confirmation-filter`
        ingroup_p = float(ingroup_fn(0.32))           # ~0.589 (vs 0.50 neutral)
        confirm_share = float(confirm_fn(2.0))        # ~0.667 congenial proof share
        liq_dampener = 1.0 / (1.0 + math.log10(max(10.0, vol / 25_000.0 + 1.0)))
        partisan_excess = (ingroup_p - 0.5) * (confirm_share / 0.5)  # ~0.119
        delta_partisan = -skew * dom_cfg["partisan_sensitivity"] * partisan_excess * 3.8 * liq_dampener
        l_cur += delta_partisan
        decomposition.append(
            {
                "law_id": "in-group-bias",
                "companion_law_id": "confirmation-filter",
                "mechanism": "Partisan / Tribal Predisposition & Echo-Chamber Confirmation Skew",
                "law_output_value": {"ingroup_superiority": round(ingroup_p, 4), "congenial_share": round(confirm_share, 4)},
                "partisan_trader_skew_input": skew,
                "liquidity_dampener": round(liq_dampener, 3),
                "delta_logit": round(delta_partisan, 4),
                "active": abs(delta_partisan) >= 0.005 or dom == "politics",
                "note": (
                    "Traders' political predispositions bias order flow toward preferred outcomes via tribal identity "
                    "(in-group-bias) and 2:1 congenial evidence selection (confirmation-filter). Pass "
                    "`partisan_trader_skew` in [-1, +1] (+1 = trader cohort emotionally favors YES) to counter-skew."
                ),
            }
        )

        # 4. Headline Vividness & Twitter/X Story-Shield Reflex via `availability-bias` + `confirmation-filter`
        is_vivid = salience_override == "high" or (
            salience_override is None and any(k in title.lower() for k in _VIVID_KEYWORDS)
        )
        avail_compression = float(avail_fn(100.0, 0.5)) / 100.0  # 0.10 (10x perceived vs 100x true)
        delta_avail = 0.0
        if is_vivid and p_raw < 0.35:
            delta_avail = -dom_cfg["salience_factor"] * (0.35 - p_raw) * (1.0 - avail_compression) * 1.1

        # Twitter/X Story-Shield rule:
        #   - High viral Twitter push + LOW physical/capital confirmation (<0.35) => fade the Story Shield
        #   - High viral Twitter push + HIGH physical confirmation (>=0.65) => confirmed regime break (do NOT fade!)
        delta_twitter = 0.0
        regime = "efficient_market_passthrough" if dom == "sports" and days <= 21.0 else "baseline_debias"
        regime_uncertainty_boost = 0.0
        if abs(tw_hype) >= 0.15:
            if phys_conf >= 0.65:
                regime = "confirmed_regime_break"
                regime_uncertainty_boost = 0.25
            else:
                unconfirmed_frac = max(0.0, 1.0 - phys_conf / 0.65)
                delta_twitter = -tw_hype * unconfirmed_frac * 0.55 * (0.55 + 0.45 * liq_dampener)
                regime = "story_shield_fade"

        l_cur += delta_avail + delta_twitter
        decomposition.append(
            {
                "law_id": "availability-bias",
                "companion_law_id": "confirmation-filter",
                "mechanism": "Story-Shield Narrative Reflex & Vivid Tail Salience (Twitter/X vs. Physical Confirmation)",
                "law_output_value": round(avail_compression, 4),
                "vivid_event_detected": is_vivid,
                "twitter_hype_score": tw_hype,
                "physical_confirmation": phys_conf,
                "regime": regime,
                "delta_logit": round(delta_avail + delta_twitter, 4),
                "active": abs(delta_avail + delta_twitter) >= 0.005 or abs(tw_hype) >= 0.15,
                "note": (
                    "Confirmed by hard physical/capital signals — Story-Shield fade suppressed and uncertainty widened."
                    if regime == "confirmed_regime_break"
                    else "Unconfirmed Twitter/X hype & vivid headlines trigger an explicit Story-Shield fade."
                ),
            }
        )

        # 5. Institutional Default Stickiness via why-2 `status-quo-inertia`
        sq_share = float(status_quo_fn(0.42, 2.0))
        inferred_incumbent_yes = (
            incumbent_is_yes
            if incumbent_is_yes is not None
            else any(k in title.lower() for k in ("remains", "stays", "keeps", "continues", "re-elected", "holds"))
        )
        delta_sq = 0.0
        if inferred_incumbent_yes and dom in ("politics", "geopolitics", "economics") and days > 14:
            delta_sq = 0.08 * (sq_share - 0.5)
        l_cur += delta_sq
        decomposition.append(
            {
                "law_id": "status-quo-inertia",
                "mechanism": "Institutional & Incumbent Default Stickiness (default_share)",
                "law_output_value": round(sq_share, 4),
                "incumbent_yes_inferred": inferred_incumbent_yes,
                "delta_logit": round(delta_sq, 4),
                "active": abs(delta_sq) >= 0.005,
                "note": "Incumbents, treaties, and policy defaults persist more often than sensational news implies.",
            }
        )

        # 6. Thin-Liquidity Crowd Correlation via `overconfidence-gap` + `crowd-forecast`
        overconf_share = float(overconf_fn(0.84))
        thin_market = vol < 250_000.0 and dom not in ("economics", "sports")
        delta_thin = -0.10 * l_cur if thin_market else 0.0
        l_cur += delta_thin
        decomposition.append(
            {
                "law_id": "overconfidence-gap",
                "companion_law_id": "crowd-forecast",
                "mechanism": "Thin-Liquidity Correlated Crowd Shrinkage & Uncertainty Widening",
                "law_output_value": round(overconf_share, 4),
                "thin_market": thin_market,
                "delta_logit": round(delta_thin, 4),
                "active": thin_market,
                "note": (
                    "Thin order books (<$250k volume in non-macro/sports markets) reflect correlated trader pools "
                    "(error^2 = rho + (1-rho)/k); shrunk lightly toward 50% with wider 80% uncertainty bounds."
                ),
            }
        )

        # 7. Cross-Venue / Institutional Anchor & Debiased CEO Signal Fusion (optional)
        cross_div_pts = None
        if cross_venue_prob is not None:
            p_anchor = _clamp_p(cross_venue_prob)
            cross_div_pts = round((p_raw - p_anchor) * 100.0, 2)
            l_anchor = _logit(p_anchor)
            # Large cross-venue divergence (>=10 pts) is direct evidence of single-venue retail skew:
            # pull strongly toward the institutional anchor rather than letting FLB amplify the outlier venue.
            anchor_weight = 0.60 if abs(p_raw - p_anchor) >= 0.10 else 0.35
            delta_cross = anchor_weight * (l_anchor - l_cur)
            l_cur += delta_cross
            decomposition.append(
                {
                    "law_id": "crowd-forecast",
                    "mechanism": "Cross-Venue / Institutional Anchor Reconciliation (e.g. Kalshi/SOFR/CDS vs Polymarket)",
                    "law_output_value": round(p_anchor, 4),
                    "cross_venue_divergence_pct_pts": cross_div_pts,
                    "delta_logit": round(delta_cross, 4),
                    "active": abs(delta_cross) >= 0.005,
                    "note": "Pulls single-venue retail skew toward deeper institutional/cross-venue pricing.",
                }
            )

        if abs(ceo_logit) >= 0.005:
            l_cur += ceo_logit
            decomposition.append(
                {
                    "law_id": "overconfidence-gap",
                    "mechanism": "Incentive-Discounted CEO / Operator Transcript Signal Fusion",
                    "law_output_value": round(ceo_logit, 4),
                    "delta_logit": round(ceo_logit, 4),
                    "active": True,
                    "note": "Bounded log-odds contribution from `/v1/signals/ceo-discount` after stripping optimism Story Shield.",
                }
            )

        p_debiased = round(_clamp_p(_sigmoid(l_cur)), 4)
        half_width_logit = 0.25 + (0.35 if thin_market else 0.0) + 0.18 * (1.0 - pv_factor) + regime_uncertainty_boost
        p10 = round(_clamp_p(_sigmoid(l_cur - half_width_logit)), 4)
        p90 = round(_clamp_p(_sigmoid(l_cur + half_width_logit)), 4)

        why2_anchor = None
        if linked_why2_ask_id and linked_why2_ask_id in self.oracle.store.months_asks:
            ask = self.oracle.store.months_asks[linked_why2_ask_id]
            why2_anchor = {
                "ask_id": linked_why2_ask_id,
                "why2_rule_prob": ask.get("ours"),
                "why2_combined_prob": ask.get("said"),
                "why2_jev_reader_prob": ask.get("reader"),
            }

        decomposition.sort(key=lambda d: -abs(float(d["delta_logit"])))
        cid = market_id or f"{venue_norm}:custom"
        story_shield_gap_pts = round((p_raw - p_debiased) * 100.0, 2)
        return ResponseEnvelope(
            result={
                "market_id": cid,
                "venue": venue_norm,
                "title": title,
                "domain": dom,
                "days_to_resolution": round(days, 2),
                "volume_usd": vol,
                "raw_yes_prob": round(p_raw, 4),
                "debiased_yes_prob_approx": p_debiased,
                "bias_shift_pct_pts": round((p_debiased - p_raw) * 100.0, 2),
                "p10_approx": p10,
                "p90_approx": p90,
                "estimate_marker": "≈",
                "story_shield_report": {
                    "story_shield_gap_pct_pts": story_shield_gap_pts,
                    "regime_classification": regime,
                    "twitter_hype_score": tw_hype,
                    "physical_confirmation": phys_conf,
                    "cross_venue_divergence_pct_pts": cross_div_pts,
                    "ceo_signal_logit": ceo_logit,
                    "dominant_mechanisms": [d["law_id"] for d in decomposition if d.get("active")][:3],
                },
                "bias_decomposition": decomposition,
                "why2_locked_anchor": why2_anchor,
                "url": url,
            },
            epistemic_status="heuristic_approx",
            calibration=CalibrationInfo(
                beats_naive=None,
                interval_80_coverage=None,
                register_sha256=None,
                empirical_note=(
                    "≈ Causal cognitive-bias debiasing built from arXiv:2602.19520 (353M trades), "
                    "arXiv:2609.12878 (588M trades), and 7 executable why-2 cognitive-bias laws. "
                    "Tagged heuristic_approx until out-of-sample Brier scoring confirms lift over raw market prices."
                ),
                known_blindspots=[
                    "Composite debiasing shift is heuristic_approx (≈) until >=50 tracked markets resolve out-of-sample.",
                    "Partisan trader skew direction (`partisan_trader_skew`) must be supplied or verified externally; market prices do not reveal trader party IDs.",
                    "Venue resolution rules and disputes (UMA vs Kalshi Exchange) can diverge from common-sense event outcomes.",
                ],
            ),
            sources=[
                "arXiv:2602.19520 (Domain-Specific Calibration Dynamics in Prediction Markets)",
                "arXiv:2609.12878 (Favorite-Longshot Bias in Prediction Markets)",
                "Tools/laws/eras/actors.py (tail-overweight, overconfidence-gap, crowd-forecast)",
                "Tools/laws/eras/tribes.py (in-group-bias, confirmation-filter, status-quo-inertia)",
                "Tools/laws/eras/nerves.py (present-bias, availability-bias)",
            ],
            visual_url=f"{self.oracle.base_url}/views/cards/market/{quote(cid, safe='')}",
        )

    def record_resolution(
        self,
        *,
        market_id: str,
        outcome: bool,
        raw_yes_prob: float | None = None,
        debiased_yes_prob: float | None = None,
        notes: str = "",
        persist: bool = True,
    ) -> dict[str, Any]:
        """Record an actual settled outcome to score raw market Brier vs cognitive-bias-debiased Brier."""
        y = 1.0 if outcome else 0.0
        with self._lock:
            m = self._markets.get(market_id)
            p_raw = float(raw_yes_prob if raw_yes_prob is not None else (m["raw_yes_prob"] if m else 0.5))
            if debiased_yes_prob is None:
                if m is not None:
                    p_deb = float(
                        self.debias_contract(
                            title=m["title"],
                            raw_yes_prob=p_raw,
                            venue=m["venue"],
                            domain=m.get("domain"),
                            days_to_resolution=_days_until(m.get("close_time")),
                            volume_usd=float(m.get("volume_usd") or 0.0),
                            market_id=market_id,
                        ).result["debiased_yes_prob_approx"]
                    )
                else:
                    p_deb = p_raw
            else:
                p_deb = float(debiased_yes_prob)

            entry = {
                "market_id": market_id,
                "resolved_at_utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                "outcome": bool(outcome),
                "raw_yes_prob": round(p_raw, 4),
                "debiased_yes_prob": round(p_deb, 4),
                "raw_brier": round((p_raw - y) ** 2, 5),
                "debiased_brier": round((p_deb - y) ** 2, 5),
                "notes": notes,
            }
            self._resolutions[market_id] = entry
            if persist:
                self._save_snapshot_locked()
        return {"resolution": entry, "scorecard": self.calibration_scorecard()}

    def calibration_scorecard(self) -> dict[str, Any]:
        """Out-of-sample Brier comparison: raw Kalshi/Polymarket prices vs why-2 debiased prices."""
        with self._lock:
            res = list(self._resolutions.values())
            n_tracked = len(self._markets)
            n_hist = len(self._history)
            last_sync = self._last_synced_utc

        n = len(res)
        if n == 0:
            return {
                "tracked_markets": n_tracked,
                "snapshot_history_points": n_hist,
                "last_synced_utc": last_sync,
                "settled_count": 0,
                "raw_market_brier": None,
                "debiased_why2_brier": None,
                "debiased_beats_raw": None,
                "statistically_sufficient": False,
            }

        raw_b = sum(r["raw_brier"] for r in res) / n
        deb_b = sum(r["debiased_brier"] for r in res) / n
        wins = sum(1 for r in res if r["debiased_brier"] < r["raw_brier"])
        return {
            "tracked_markets": n_tracked,
            "snapshot_history_points": n_hist,
            "last_synced_utc": last_sync,
            "settled_count": n,
            "raw_market_brier": round(raw_b, 5),
            "debiased_why2_brier": round(deb_b, 5),
            "brier_skill_vs_raw": round(1.0 - (deb_b / max(1e-9, raw_b)), 4),
            "debiased_win_count": wins,
            "debiased_beats_raw": deb_b < raw_b,
            "statistically_sufficient": n >= 50,
        }
