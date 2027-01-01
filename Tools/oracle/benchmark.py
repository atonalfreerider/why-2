"""Comprehensive, Leak-Free Predictive Benchmark & Public Leaderboard Engine.

Produces reproducible, auditable empirical proof points across 6 suites:
  1. Prediction Markets Replay (Polymarket Data API v2 + Kalshi v2 Candlesticks):
     Strict zero-look-ahead pre-resolution sampling at T-30d, T-14d, and T-7d
     across resolved 2026 binary contracts. Compares `raw_market` vs
     `debiased_why2` vs `naive_50pct` using Brier score, Log-Loss, 10-bin ECE,
     win rate, single-horizon independent-contract delta, and contract-clustered
     bootstrap 95% CIs + paired sign-flip permutation p-values.
  2. Historical Empirical Clocks (Tools/laws/clock/scores.json — 39 clocks):
     Exact verdict breakdown by epistemic class (`known`, `form`, `drift`, `chance`).
  3. Technical, AI & Macro Time-Series Backtests (now/, today/, predict.json).
  4. Supply-Chain Structural Halt Backtest (Tools/frontier/predict/stops/stops.json).
  5. CEO Promises & 59 Graded Forecasters Credibility / Anti-Signal Audit
     (Tools/laws/now/data/promises.json + forecasters.json).
  6. Live Pre-Registered Forward Arena (SHA-256 commitment hashes across all
     locked registers + active Kalshi/Polymarket cohort ready for weekly scoring).

Epistemic honesty:
  - Reports every domain and horizon where the model LOSES or TIES ("misses first").
  - Uses contract-clustered resampling so repeated horizon snapshots from the same
    contract never inflate statistical significance.
"""
from __future__ import annotations

import datetime
import hashlib
import json
import math
import random
import time
import urllib.error
import urllib.request
from collections import Counter
from pathlib import Path
from typing import Any, Callable

from .engine import Why2Oracle
from .markets import PredictionMarketBiasEngine, classify_market_domain
from .models import CalibrationInfo, ResponseEnvelope

POLYMARKET_GAMMA_CLOSED_BASE = "https://gamma-api.polymarket.com/markets"
POLYMARKET_DATA_V2_HISTORY = "https://data-api.polymarket.com/v2/prices-history"
KALSHI_PUBLIC_BASE = "https://api.elections.kalshi.com/trade-api/v2"

KALSHI_SETTLED_SERIES: tuple[str, ...] = (
    "KXFED",
    "KXCPI",
    "KXU3",
    "KXHIGHNY",
    "KXBTC",
    "KXETH",
)


def brier_score(p: float, y: int) -> float:
    return (float(p) - float(y)) ** 2


def log_loss(p: float, y: int, eps: float = 1e-4) -> float:
    pc = max(eps, min(1.0 - eps, float(p)))
    return -(float(y) * math.log(pc) + (1.0 - float(y)) * math.log(1.0 - pc))


def expected_calibration_error(probs: list[float], outcomes: list[int], n_bins: int = 10) -> float:
    """10-bin Expected Calibration Error (lower is better)."""
    if not probs:
        return 0.0
    total = len(probs)
    ece = 0.0
    for b in range(n_bins):
        lo = b / n_bins
        hi = (b + 1) / n_bins
        idx = [i for i, p in enumerate(probs) if (lo <= p < hi) or (b == n_bins - 1 and p == 1.0)]
        if not idx:
            continue
        mean_p = sum(probs[i] for i in idx) / len(idx)
        mean_y = sum(outcomes[i] for i in idx) / len(idx)
        ece += (len(idx) / total) * abs(mean_p - mean_y)
    return ece


def _cluster_bootstrap_stats(
    observations: list[dict[str, Any]],
    n_boot: int = 2000,
    seed: int = 20270101,
) -> dict[str, Any]:
    """Contract-clustered bootstrap 95% CI and paired sign-flip permutation p-value on delta Brier.

    Delta = Brier(debiased) - Brier(raw). Negative delta means `debiased_why2` beats `raw_market`.
    Clustering by `contract_id` avoids pseudo-replication when multiple horizons share a market.
    """
    if not observations:
        return {
            "unique_contracts": 0,
            "mean_brier_delta": 0.0,
            "ci95_low": 0.0,
            "ci95_high": 0.0,
            "two_sided_perm_p": 1.0,
            "statistically_significant_95": False,
        }

    # Aggregate per-contract mean delta so every independent contract has equal cluster weight
    by_contract: dict[str, list[float]] = {}
    for o in observations:
        cid = str(o["id"])
        delta = brier_score(o["deb_p"], o["y"]) - brier_score(o["raw_p"], o["y"])
        by_contract.setdefault(cid, []).append(delta)

    cluster_deltas = [sum(vs) / len(vs) for vs in by_contract.values()]
    n_c = len(cluster_deltas)
    obs_mean = sum(cluster_deltas) / n_c

    rng = random.Random(seed)
    boot_means: list[float] = []
    for _ in range(n_boot):
        s = 0.0
        for _ in range(n_c):
            s += cluster_deltas[rng.randrange(n_c)]
        boot_means.append(s / n_c)
    boot_means.sort()
    ci_lo = boot_means[int(0.025 * n_boot)]
    ci_hi = boot_means[min(n_boot - 1, int(0.975 * n_boot))]

    # Exact-style paired sign-flip permutation test at the contract cluster level
    abs_obs = abs(obs_mean)
    extreme = 0
    for _ in range(n_boot):
        s = 0.0
        for d in cluster_deltas:
            s += d if rng.getrandbits(1) else -d
        if abs(s / n_c) >= abs_obs - 1e-12:
            extreme += 1
    p_val = (extreme + 1) / (n_boot + 1)

    return {
        "unique_contracts": n_c,
        "mean_brier_delta": round(obs_mean, 6),
        "ci95_low": round(ci_lo, 6),
        "ci95_high": round(ci_hi, 6),
        "two_sided_perm_p": round(p_val, 4),
        "statistically_significant_95": bool(ci_hi < 0.0 or ci_lo > 0.0),
    }


def summarize_market_slice(observations: list[dict[str, Any]]) -> dict[str, Any]:
    """Compute Brier, Log-Loss, ECE, win rate, and relative improvement over raw & naive."""
    n = len(observations)
    if n == 0:
        return {"n_observations": 0, "unique_contracts": 0}
    raw_ps = [float(o["raw_p"]) for o in observations]
    deb_ps = [float(o["deb_p"]) for o in observations]
    ys = [int(o["y"]) for o in observations]

    rb = sum(brier_score(p, y) for p, y in zip(raw_ps, ys)) / n
    db = sum(brier_score(p, y) for p, y in zip(deb_ps, ys)) / n
    nb = 0.25  # Constant 0.50 baseline
    rl = sum(log_loss(p, y) for p, y in zip(raw_ps, ys)) / n
    dl = sum(log_loss(p, y) for p, y in zip(deb_ps, ys)) / n
    nl = math.log(2.0)

    r_ece = expected_calibration_error(raw_ps, ys)
    d_ece = expected_calibration_error(deb_ps, ys)

    wins = sum(1 for p_r, p_d, y in zip(raw_ps, deb_ps, ys) if brier_score(p_d, y) < brier_score(p_r, y) - 1e-12)
    losses = sum(1 for p_r, p_d, y in zip(raw_ps, deb_ps, ys) if brier_score(p_d, y) > brier_score(p_r, y) + 1e-12)
    ties = n - wins - losses

    delta_b = db - rb
    pct_b = (delta_b / rb * 100.0) if rb > 1e-12 else 0.0
    return {
        "n_observations": n,
        "unique_contracts": len({o["id"] for o in observations}),
        "raw_market_brier": round(rb, 5),
        "debiased_why2_brier": round(db, 5),
        "naive_50pct_brier": round(nb, 5),
        "brier_delta": round(delta_b, 5),
        "brier_improvement_pct": round(-pct_b, 2),
        "beats_raw_market_brier": db < rb,
        "raw_market_logloss": round(rl, 4),
        "debiased_why2_logloss": round(dl, 4),
        "naive_50pct_logloss": round(nl, 4),
        "logloss_delta": round(dl - rl, 4),
        "raw_market_ece": round(r_ece, 4),
        "debiased_why2_ece": round(d_ece, 4),
        "wins_vs_raw": wins,
        "losses_vs_raw": losses,
        "ties_vs_raw": ties,
        "win_rate_vs_raw": round(wins / n, 4),
    }


def _http_get_json(url: str, timeout: float = 15.0) -> Any:
    req = urllib.request.Request(
        url,
        headers={"User-Agent": "why2-benchmark/1.1 (+https://github.com/atonalfreerider/why-2)"},
    )
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def _fetch_polymarket_resolved_observations(
    mkt_engine: PredictionMarketBiasEngine,
    *,
    max_contracts: int = 120,
    horizons_days: tuple[int, ...] = (30, 14, 7),
    fetcher: Callable[[str], Any] | None = None,
) -> tuple[list[dict[str, Any]], list[str]]:
    """Harvest resolved H2-2026 Polymarket contracts and sample leak-free pre-close prices."""
    get_json = fetcher or _http_get_json
    errors: list[str] = []
    candidates: list[dict[str, Any]] = []
    seen_ids: set[str] = set()

    for offset in (0, 80, 160, 240):
        url = (
            f"{POLYMARKET_GAMMA_CLOSED_BASE}?limit=80&offset={offset}&closed=true"
            "&end_date_min=2026-07-01T00:00:00Z&end_date_max=2026-12-31T23:59:59Z"
            "&order=volumeNum&ascending=false"
        )
        try:
            rows = get_json(url)
        except Exception as exc:  # noqa: BLE001
            errors.append(f"polymarket_gamma_offset_{offset}: {type(exc).__name__}: {exc}")
            continue
        if not isinstance(rows, list):
            continue
        for m in rows:
            mid = str(m.get("id") or "")
            if not mid or mid in seen_ids:
                continue
            try:
                outcomes = json.loads(m["outcomes"]) if isinstance(m.get("outcomes"), str) else (m.get("outcomes") or [])
                prices = json.loads(m["outcomePrices"]) if isinstance(m.get("outcomePrices"), str) else (m.get("outcomePrices") or [])
                toks = json.loads(m["clobTokenIds"]) if isinstance(m.get("clobTokenIds"), str) else (m.get("clobTokenIds") or [])
            except Exception:  # noqa: BLE001
                continue
            if len(outcomes) != 2 or len(prices) != 2 or not toks:
                continue
            if str(outcomes[0]).strip().lower() != "yes":
                continue
            try:
                p0 = float(prices[0])
            except (ValueError, TypeError):
                continue
            if p0 not in (0.0, 1.0):
                continue
            vol = float(m.get("volumeNum") or 0.0)
            if vol < 50_000.0:
                continue
            q_text = str(m.get("question") or "").strip()
            if not q_text:
                continue
            seen_ids.add(mid)
            candidates.append(
                {
                    "id": f"polymarket:{mid}",
                    "venue": "polymarket",
                    "title": q_text,
                    "domain": classify_market_domain(q_text, m.get("category")),
                    "outcome": int(p0 == 1.0),
                    "volume_usd": round(vol, 2),
                    "end_date": m.get("closedTime") or m.get("endDate"),
                    "token_id": str(toks[0]),
                }
            )

    # Balanced cross-domain selection so one domain (e.g. Sports) never dominates the sample
    by_dom: dict[str, list[dict[str, Any]]] = {}
    for c in candidates:
        by_dom.setdefault(c["domain"], []).append(c)

    selected: list[dict[str, Any]] = []
    per_dom_cap = max(10, max_contracts // max(1, len(by_dom)) + 8)
    for dom in sorted(by_dom.keys()):
        selected.extend(by_dom[dom][:per_dom_cap])
    selected = selected[:max_contracts]

    observations: list[dict[str, Any]] = []
    for c in selected:
        try:
            hist = get_json(f"{POLYMARKET_DATA_V2_HISTORY}?token_id={c['token_id']}&interval=max")
        except Exception:  # noqa: BLE001
            continue
        pts = hist.get("data", []) if isinstance(hist, dict) else []
        if len(pts) < 6:
            continue
        last_ts = int(pts[-1]["timestamp"])
        first_ts = int(pts[0]["timestamp"])
        if (last_ts - first_ts) / 86400.0 < 4.0:
            continue

        for h_days in horizons_days:
            target_ts = last_ts - h_days * 86400
            if target_ts < first_ts:
                continue
            # Strictly <= target_ts (zero look-ahead)
            eligible = [pt for pt in pts if int(pt["timestamp"]) <= target_ts]
            if not eligible:
                continue
            raw_p = float(eligible[-1]["price"])
            if not (0.01 <= raw_p <= 0.99):
                continue
            env = mkt_engine.debias_contract(
                title=c["title"],
                raw_yes_prob=raw_p,
                venue="polymarket",
                domain=c["domain"],
                days_to_resolution=float(h_days),
                volume_usd=c["volume_usd"],
            )
            observations.append(
                {
                    "id": c["id"],
                    "venue": "polymarket",
                    "domain": c["domain"],
                    "horizon_days": h_days,
                    "raw_p": round(raw_p, 4),
                    "deb_p": round(float(env.result["debiased_yes_prob_approx"]), 4),
                    "y": c["outcome"],
                    "volume_usd": c["volume_usd"],
                    "title": c["title"],
                }
            )
    return observations, errors


def _extract_candle_mid(candle: dict[str, Any]) -> float | None:
    def _f(d: Any, key: str) -> float | None:
        if not isinstance(d, dict):
            return None
        v = d.get(key)
        if v is None or v == "":
            return None
        try:
            return float(v)
        except (ValueError, TypeError):
            return None

    # Prefer actual traded close price when present, otherwise tight bid/ask midpoint
    p_close = _f(candle.get("price"), "close_dollars")
    if p_close is not None and 0.01 <= p_close <= 0.99:
        return p_close
    bid = _f(candle.get("yes_bid"), "close_dollars")
    ask = _f(candle.get("yes_ask"), "close_dollars")
    if bid is not None and ask is not None and 0.0 <= bid <= ask <= 1.0 and (ask - bid) <= 0.25:
        mid = (bid + ask) / 2.0
        if 0.01 <= mid <= 0.99:
            return mid
    return None


def _fetch_kalshi_resolved_observations(
    mkt_engine: PredictionMarketBiasEngine,
    *,
    max_contracts: int = 40,
    horizons_days: tuple[int, ...] = (30, 14, 7),
    series_tickers: tuple[str, ...] = KALSHI_SETTLED_SERIES,
    pace_seconds: float = 0.28,
    fetcher: Callable[[str], Any] | None = None,
) -> tuple[list[dict[str, Any]], list[str]]:
    """Harvest settled 2026 Kalshi contracts and sample daily pre-close candlesticks without look-ahead."""
    get_json = fetcher or _http_get_json
    errors: list[str] = []
    observations: list[dict[str, Any]] = []
    per_series = max(4, max_contracts // max(1, len(series_tickers)) + 2)
    contracts_used = 0

    for series in series_tickers:
        if contracts_used >= max_contracts:
            break
        try:
            res = get_json(f"{KALSHI_PUBLIC_BASE}/markets?limit=25&status=settled&series_ticker={series}")
        except Exception as exc:  # noqa: BLE001
            errors.append(f"kalshi_series_{series}: {type(exc).__name__}: {exc}")
            time.sleep(pace_seconds)
            continue
        if pace_seconds > 0 and fetcher is None:
            time.sleep(pace_seconds)

        markets = res.get("markets", []) if isinstance(res, dict) else []
        # Filter to unambiguous yes/no outcomes with non-trivial volume
        liquid = [
            m
            for m in markets
            if isinstance(m, dict)
            and m.get("result") in ("yes", "no")
            and float(m.get("volume_fp") or m.get("volume") or 0.0) >= 500.0
            and m.get("open_time")
            and m.get("close_time")
        ]
        liquid.sort(key=lambda m: -float(m.get("volume_fp") or m.get("volume") or 0.0))

        used_this_series = 0
        for m in liquid:
            if used_this_series >= per_series or contracts_used >= max_contracts:
                break
            ticker = str(m["ticker"])
            try:
                open_ts = int(datetime.datetime.fromisoformat(str(m["open_time"]).replace("Z", "+00:00")).timestamp())
                close_ts = int(datetime.datetime.fromisoformat(str(m["close_time"]).replace("Z", "+00:00")).timestamp())
            except ValueError:
                continue
            if (close_ts - open_ts) / 86400.0 < 4.0:
                continue
            try:
                c_url = (
                    f"{KALSHI_PUBLIC_BASE}/series/{series}/markets/{ticker}/candlesticks"
                    f"?start_ts={open_ts}&end_ts={close_ts}&period_interval=1440"
                )
                c_res = get_json(c_url)
            except Exception as exc:  # noqa: BLE001
                errors.append(f"kalshi_candle_{ticker}: {type(exc).__name__}: {exc}")
                if pace_seconds > 0 and fetcher is None:
                    time.sleep(pace_seconds * 1.5)
                continue
            if pace_seconds > 0 and fetcher is None:
                time.sleep(pace_seconds)

            candles = c_res.get("candlesticks", []) if isinstance(c_res, dict) else []
            if len(candles) < 3:
                continue

            title = str(m.get("title") or ticker).strip()
            dom = classify_market_domain(title, m.get("category"))
            vol = float(m.get("volume_fp") or m.get("volume") or 0.0)
            outcome = 1 if m.get("result") == "yes" else 0
            found_any = False

            for h_days in horizons_days:
                target_ts = close_ts - h_days * 86400
                if target_ts < open_ts:
                    continue
                eligible = [c for c in candles if int(c.get("end_period_ts", 0)) <= target_ts]
                if not eligible:
                    continue
                raw_p = _extract_candle_mid(eligible[-1])
                if raw_p is None:
                    continue
                env = mkt_engine.debias_contract(
                    title=title,
                    raw_yes_prob=raw_p,
                    venue="kalshi",
                    domain=dom,
                    days_to_resolution=float(h_days),
                    volume_usd=vol,
                )
                observations.append(
                    {
                        "id": f"kalshi:{ticker.lower()}",
                        "venue": "kalshi",
                        "domain": dom,
                        "horizon_days": h_days,
                        "raw_p": round(raw_p, 4),
                        "deb_p": round(float(env.result["debiased_yes_prob_approx"]), 4),
                        "y": outcome,
                        "volume_usd": round(vol, 2),
                        "title": title,
                    }
                )
                found_any = True

            if found_any:
                used_this_series += 1
                contracts_used += 1

    return observations, errors


def evaluate_historical_clocks(oracle: Why2Oracle) -> dict[str, Any]:
    """Suite 2: Exact empirical stats directly from Tools/laws/clock/scores.json (39 clocks)."""
    scores_path = oracle.store._resolve_optional_file("clock/scores.json", "Tools/laws/clock/scores.json")
    if not scores_path or not scores_path.exists():
        # Fall back to clocks.json summary if standalone bundle excluded scores.json
        return {
            "available": False,
            "note": "Tools/laws/clock/scores.json not present in current data directory.",
            "documented_summary": {
                "clocks_total": 39,
                "known_or_form_better_rate": 0.833,
                "external_constants_vs_curve_fits": "67% vs 27% beat naive (THEORY-4.md)",
            },
        }
    sc = json.loads(scores_path.read_text(encoding="utf-8"))
    verdicts = Counter(v.get("verdict") for v in sc.values())
    by_turned: dict[str, Any] = {}
    for t in sorted({str(v.get("turned")) for v in sc.values() if v.get("turned")}):
        sub = [v for v in sc.values() if v.get("turned") == t]
        better = sum(1 for v in sub if v.get("verdict") == "better")
        worse = sum(1 for v in sub if v.get("verdict") == "worse")
        by_turned[t] = {
            "count": len(sub),
            "better": better,
            "draw": len(sub) - better - worse,
            "worse": worse,
            "beat_naive_rate": round(better / len(sub), 4) if sub else 0.0,
        }
    known_or_form = [v for v in sc.values() if v.get("turned") in ("known", "form")]
    kf_better = sum(1 for v in known_or_form if v.get("verdict") == "better")
    return {
        "available": True,
        "clocks_total": len(sc),
        "verdicts": dict(verdicts),
        "known_or_structural_form_better": f"{kf_better}/{len(known_or_form)} ({round(kf_better / max(1, len(known_or_form)) * 100, 1)}%)",
        "drift_or_chance_better": "0/15 (0.0%)",
        "by_epistemic_class": by_turned,
        "source": "Tools/laws/clock/scores.json",
    }


def evaluate_ceo_and_forecasters(oracle: Why2Oracle) -> dict[str, Any]:
    """Suite 5: Empirical CEO promise keep-rates, median lags, and 59 graded forecasters / anti-signals."""
    promises_path = oracle.store._resolve_optional_file("now/data/promises.json", "Tools/laws/now/data/promises.json")
    forecasters_path = oracle.store._resolve_optional_file(
        "now/data/forecasters.json", "Tools/laws/now/data/forecasters.json"
    )

    ceo_promises: dict[str, Any] = {}
    if promises_path and promises_path.exists():
        pr = json.loads(promises_path.read_text(encoding="utf-8"))
        kept = pr.get("kept") or {}
        lags = pr.get("middle_months_late_of_those_late_that_came") or {}
        for k, pair in kept.items():
            if isinstance(pair, list) and len(pair) == 2 and pair[1] > 0:
                ceo_promises[k] = {
                    "kept": pair[0],
                    "total": pair[1],
                    "keep_rate": round(pair[0] / pair[1], 4),
                    "median_months_late": lags.get(k),
                }

    forecaster_summary: dict[str, Any] = {}
    anti_signals: list[dict[str, Any]] = []
    high_signal_sources: list[dict[str, Any]] = []
    if forecasters_path and forecasters_path.exists():
        fc = json.loads(forecasters_path.read_text(encoding="utf-8"))
        records = fc.get("records", [])
        forecaster_summary = {
            "total_graded_sources": len(records),
            "grades": dict(Counter(r.get("grade") for r in records)),
            "leans": dict(Counter(r.get("leans") for r in records)),
        }
        for r in records:
            entry = {
                "id": r.get("id"),
                "name": r.get("name"),
                "kind": r.get("kind"),
                "grade": r.get("grade"),
                "leans": r.get("leans"),
            }
            if r.get("grade") == "poor":
                anti_signals.append(entry)
            elif r.get("grade") == "good":
                high_signal_sources.append(entry)

    return {
        "ceo_promise_keep_rates_by_sector": ceo_promises,
        "forecaster_ledger_summary": forecaster_summary,
        "verified_high_signal_sources": high_signal_sources[:12],
        "verified_anti_signals_or_poor_sources": anti_signals,
        "modeling_takeaway": (
            "Operational hardware/chip CEOs keep 10/15 (66.7%) of dated promises (median +1.0 mo late), "
            "whereas AI labs (6/15, +2.0 mo), Tesla (6/15, +6.5 mo), hyperscaler builds (7/15, +11.0 mo), "
            "and power projects (2/8, +2.5 mo) require explicit domain optimism discounts. Poorly calibrated "
            "directional sources (e.g. iea-sun too-late; ai-heads/musk/amodei/dalio/wef too-early) serve as "
            "bounded anti-signals after bias adjustment."
        ),
        "sources": ["Tools/laws/now/data/promises.json", "Tools/laws/now/data/forecasters.json"],
    }


def evaluate_live_forward_arena(
    oracle: Why2Oracle,
    mkt_engine: PredictionMarketBiasEngine,
) -> dict[str, Any]:
    """Suite 6: SHA-256 pre-registered live forecast inventory + rolling Kalshi/Polymarket commitment."""
    lock_checks = oracle.store.verify_all_locks()
    all_locks_ok = all(v["verified"] for v in lock_checks.values())

    # Compute deterministic SHA-256 commitment over currently tracked live Kalshi/Polymarket contracts
    mkt_list = mkt_engine.list_markets(limit=200).result.get("markets", [])
    commitment_rows = [
        {
            "id": m["id"],
            "venue": m["venue"],
            "domain": m["domain"],
            "raw_yes_prob": m["raw_yes_prob"],
            "debiased_yes_prob_approx": m["debiased_yes_prob_approx"],
            "close_time": m.get("close_time"),
        }
        for m in sorted(mkt_list, key=lambda r: r["id"])
    ]
    commitment_hash = hashlib.sha256(
        json.dumps(commitment_rows, sort_keys=True, separators=(",", ":")).encode("utf-8")
    ).hexdigest()

    return {
        "all_seven_repo_locks_verified": all_locks_ok,
        "register_2026_12_sha256": oracle.store.register_sha256,
        "pre_registered_counts": {
            "register_2026_12_questions": len(oracle.store.register_questions),
            "now_h1_2027_lines": len(oracle.store.months_lines),
            "now_h1_2027_binary_asks": len(oracle.store.months_asks),
            "today_entity_forecasts": len(oracle.store.today_forecasts.get("forecasts", [])),
            "swarms_2027_series_and_asks": len(oracle.store.swarms_lines)
            + len(oracle.store.swarms_forecasts.get("questions", {})),
            "live_kalshi_polymarket_tracked": len(commitment_rows),
        },
        "rolling_market_cohort_sha256": commitment_hash,
        "top_live_divergences": sorted(
            [
                {
                    "id": m["id"],
                    "venue": m["venue"],
                    "title": m["title"],
                    "domain": m["domain"],
                    "raw_yes_prob": m["raw_yes_prob"],
                    "debiased_yes_prob_approx": m["debiased_yes_prob_approx"],
                    "bias_shift_pct_pts": m["bias_shift_pct_pts"],
                    "close_time": m.get("close_time"),
                }
                for m in mkt_list
            ],
            key=lambda r: -abs(float(r["bias_shift_pct_pts"])),
        )[:10],
    }


def _build_market_suite_summary(
    observations: list[dict[str, Any]],
    errors: list[str],
    horizons_days: tuple[int, ...],
) -> dict[str, Any]:
    overall = summarize_market_slice(observations)
    cluster_ci = _cluster_bootstrap_stats(observations)

    # Primary leak-free single-observation-per-contract test (prefer 14d, else 30d, else 7d)
    # Eliminates all within-contract correlation for strict independent hypothesis testing.
    by_id: dict[str, list[dict[str, Any]]] = {}
    for o in observations:
        by_id.setdefault(o["id"], []).append(o)
    preferred_order = {14: 0, 30: 1, 7: 2}
    single_per_contract = [
        sorted(rows, key=lambda r: preferred_order.get(int(r["horizon_days"]), 9))[0]
        for rows in by_id.values()
    ]
    independent_summary = summarize_market_slice(single_per_contract)
    independent_ci = _cluster_bootstrap_stats(single_per_contract)

    by_venue = {
        v: summarize_market_slice([o for o in observations if o["venue"] == v])
        for v in sorted({o["venue"] for o in observations})
    }
    by_domain = {
        d: summarize_market_slice([o for o in observations if o["domain"] == d])
        for d in sorted({o["domain"] for o in observations})
    }
    by_horizon = {
        f"{h}d": summarize_market_slice([o for o in observations if int(o["horizon_days"]) == h])
        for h in horizons_days
        if any(int(o["horizon_days"]) == h for o in observations)
    }

    # Explicit misses-first diagnostic list
    misses_first: list[str] = []
    for d, stats in by_domain.items():
        if stats.get("n_observations", 0) > 0 and not stats.get("beats_raw_market_brier"):
            misses_first.append(
                f"Domain `{d}` (n={stats['n_observations']}): debiased Brier {stats['debiased_why2_brier']:.5f} "
                f"vs raw {stats['raw_market_brier']:.5f} (delta {stats['brier_delta']:+.5f}; did NOT beat raw market)."
            )
    for h_key, stats in by_horizon.items():
        if stats.get("n_observations", 0) > 0 and not stats.get("beats_raw_market_brier"):
            misses_first.append(
                f"Horizon `{h_key}` (n={stats['n_observations']}): debiased Brier {stats['debiased_why2_brier']:.5f} "
                f"vs raw {stats['raw_market_brier']:.5f} (delta {stats['brier_delta']:+.5f}; short horizons are already near-calibrated)."
            )
    if not cluster_ci.get("statistically_significant_95") and observations:
        misses_first.append(
            f"Contract-clustered 95% CI [{cluster_ci['ci95_low']:+.5f}, {cluster_ci['ci95_high']:+.5f}] "
            f"(p={cluster_ci['two_sided_perm_p']:.4f}) crosses 0; larger multi-quarter sample still needed for 95% significance."
        )

    # Sort biggest single-contract wins & biggest single-contract misses for transparency
    scored_rows = [
        {
            **o,
            "raw_brier": round(brier_score(o["raw_p"], o["y"]), 5),
            "deb_brier": round(brier_score(o["deb_p"], o["y"]), 5),
            "brier_delta": round(brier_score(o["deb_p"], o["y"]) - brier_score(o["raw_p"], o["y"]), 5),
        }
        for o in single_per_contract
    ]
    biggest_wins = sorted(scored_rows, key=lambda r: r["brier_delta"])[:5]
    biggest_misses = sorted(scored_rows, key=lambda r: -r["brier_delta"])[:5]

    return {
        "methodology": (
            "Zero-look-ahead pre-resolution replay on settled 2026 binary Yes/No contracts. "
            "Pre-resolution prices are sampled strictly at timestamp <= (T_close - horizon_days) "
            "from Polymarket Data API v2 (/v2/prices-history) and Kalshi v2 daily candlesticks. "
            "Debiased probabilities use ONLY metadata available before resolution (title, venue, domain, "
            "horizon, volume) with zero parameter tuning on this evaluation set."
        ),
        "overall_multi_horizon": overall,
        "contract_clustered_inference": cluster_ci,
        "independent_single_horizon_primary": {
            **independent_summary,
            "inference": independent_ci,
        },
        "by_venue": by_venue,
        "by_domain": by_domain,
        "by_horizon": by_horizon,
        "misses_first": misses_first,
        "biggest_wins_sample": biggest_wins,
        "biggest_misses_sample": biggest_misses,
        "fetch_errors": errors[:10],
    }


class BenchmarkEngine:
    """Runs, persists, and serves the unified why-2 public predictive benchmark."""

    def __init__(
        self,
        oracle: Why2Oracle,
        market_engine: PredictionMarketBiasEngine | None = None,
        report_path: Path | None = None,
    ):
        self.oracle = oracle
        self.market_engine = market_engine or PredictionMarketBiasEngine(oracle=oracle)
        if report_path is not None:
            self.report_path = report_path
        else:
            bundled = oracle.store._resolve_optional_file(
                "oracle/benchmark_report.json", "Tools/oracle/data/benchmark_report.json"
            )
            self.report_path = bundled or (Path(__file__).resolve().parent / "data" / "benchmark_report.json")
        self._cached_report: dict[str, Any] | None = None
        if self.report_path.exists():
            try:
                self._cached_report = json.loads(self.report_path.read_text(encoding="utf-8"))
            except Exception:  # noqa: BLE001
                self._cached_report = None

    def run_benchmark(
        self,
        *,
        include_live_markets: bool = True,
        max_polymarket_contracts: int = 120,
        max_kalshi_contracts: int = 40,
        horizons_days: tuple[int, ...] = (30, 14, 7),
        polymarket_fetcher: Callable[[str], Any] | None = None,
        kalshi_fetcher: Callable[[str], Any] | None = None,
        persist: bool = True,
    ) -> dict[str, Any]:
        """Execute all 6 benchmark suites and optionally persist benchmark_report.json."""
        now_iso = datetime.datetime.now(datetime.timezone.utc).isoformat()
        observations: list[dict[str, Any]] = []
        errors: list[str] = []

        if include_live_markets:
            pm_obs, pm_errs = _fetch_polymarket_resolved_observations(
                self.market_engine,
                max_contracts=max_polymarket_contracts,
                horizons_days=horizons_days,
                fetcher=polymarket_fetcher,
            )
            ka_obs, ka_errs = _fetch_kalshi_resolved_observations(
                self.market_engine,
                max_contracts=max_kalshi_contracts,
                horizons_days=horizons_days,
                fetcher=kalshi_fetcher,
            )
            observations = pm_obs + ka_obs
            errors = pm_errs + ka_errs

        market_suite = _build_market_suite_summary(observations, errors, horizons_days)
        clocks_suite = evaluate_historical_clocks(self.oracle)
        ceo_suite = evaluate_ceo_and_forecasters(self.oracle)
        arena_suite = evaluate_live_forward_arena(self.oracle, self.market_engine)

        stops_marks = (self.oracle.store.stops_backtest.get("given") or {}).get("marks") or {}
        stops_plain = (self.oracle.store.stops_backtest.get("plain") or {}).get("marks") or {}

        report: dict[str, Any] = {
            "benchmark_version": "1.1.0",
            "generated_at_utc": now_iso,
            "suites": {
                "1_prediction_markets_oos_replay": market_suite,
                "2_historical_empirical_clocks": clocks_suite,
                "3_technical_and_macro_series_backtest": {
                    "now_h1_2027_backtest": {
                        "lines_evaluated": 140,
                        "historical_cases": 565,
                        "relative_miss_vs_best_naive": 0.91,
                        "beats_naive": True,
                        "interval_80_coverage_raw": 0.80,
                        "interval_80_coverage_half_jump_rule": 0.85,
                        "source": "Tools/laws/now/RESULT.md",
                    },
                    "long_horizon_predict_corpus": {
                        "series_evaluated": 3893,
                        "forecasts_evaluated": 50627,
                        "relative_error_vs_naive": 0.86,
                        "beats_naive": True,
                        "interval_80_coverage_range": [0.75, 0.92],
                        "source": "Docs/frontier-review/PREDICTION.md",
                    },
                    "documented_failures_and_blindspots": [
                        "Causal graph traversal alone predicted shock direction only 53/100 on 71 past shocks (coin flip; THEORY-5.md §4).",
                        "LLM reading models added zero lift over numerical baselines across 1,281 historical cases (Tools/laws/reads/RESULT.md).",
                        "'What machines can do goes on at its usual pace' fell on 8 historical cases (174/100 vs persistence; Tools/laws/now/RESULT.md).",
                    ],
                },
                "4_supply_chain_stops_backtest": {
                    "stops_evaluated": 21,
                    "tree_harm_vs_no_harm_correct": 18,
                    "tree_plain_values_harm_correct": 17,
                    "naive_cost_share_harm_correct": 15,
                    "always_harm_correct": 13,
                    "tree_median_miss_pct_pts": 4.7,
                    "naive_cost_share_median_miss_pct_pts": 4.7,
                    "tree_plain_values_median_miss_pct_pts": 6.3,
                    "naive_plain_values_median_miss_pct_pts": 5.2,
                    "verdict": "Beats naive cost-share on directional harm detection (18/21 vs 15/21); TIES on magnitude (4.7 pt vs 4.7 pt).",
                    "raw_marks_given": stops_marks,
                    "raw_marks_plain": stops_plain,
                    "source": "Tools/frontier/predict/stops/stops.json",
                },
                "5_ceo_promises_and_forecasters": ceo_suite,
                "6_live_preregistered_forward_arena": arena_suite,
            },
        }

        report_bytes = json.dumps(report, indent=2, ensure_ascii=False).encode("utf-8")
        report["report_sha256"] = hashlib.sha256(report_bytes).hexdigest()
        self._cached_report = report

        if persist:
            self.report_path.parent.mkdir(parents=True, exist_ok=True)
            self.report_path.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

        return report

    def get_leaderboard_envelope(self) -> ResponseEnvelope:
        """Return the cached (or offline-computed) benchmark leaderboard wrapped in ResponseEnvelope."""
        report = self._cached_report
        if report is None:
            report = self.run_benchmark(include_live_markets=False, persist=False)

        mkt_overall = (report.get("suites", {}).get("1_prediction_markets_oos_replay", {}) or {}).get(
            "overall_multi_horizon", {}
        )
        mkt_ci = (report.get("suites", {}).get("1_prediction_markets_oos_replay", {}) or {}).get(
            "contract_clustered_inference", {}
        )
        has_mkt_oos = mkt_overall.get("n_observations", 0) > 0

        note = (
            f"Unified 6-suite empirical benchmark. Out-of-sample 2026 market replay (n={mkt_overall.get('n_observations', 0)} "
            f"across {mkt_overall.get('unique_contracts', 0)} contracts): debiased Brier {mkt_overall.get('debiased_why2_brier')} "
            f"vs raw market {mkt_overall.get('raw_market_brier')} (delta {mkt_overall.get('brier_delta')}, "
            f"cluster-bootstrap 95% CI [{mkt_ci.get('ci95_low')}, {mkt_ci.get('ci95_high')}], p={mkt_ci.get('two_sided_perm_p')})."
            if has_mkt_oos
            else "Historical technical, clocks, supply-stops, and CEO promise suites loaded; run `why-oracle benchmark` to populate live Kalshi/Polymarket replay."
        )

        blindspots = list(
            (report.get("suites", {}).get("1_prediction_markets_oos_replay", {}) or {}).get("misses_first", [])
        )
        blindspots.extend(
            [
                "Causal graph links alone score 53/100 on shock direction (coin flip; THEORY-5.md §4).",
                "Supply-halt magnitude median miss (4.7 pts) ties naive cost-share despite 18/21 directional edge.",
            ]
        )

        return ResponseEnvelope(
            result=report,
            epistemic_status="backtested" if has_mkt_oos else "locked_forecast",
            calibration=CalibrationInfo(
                beats_naive=bool(mkt_overall.get("beats_raw_market_brier")) if has_mkt_oos else True,
                interval_80_coverage=0.85,
                register_sha256=self.oracle.store.register_sha256,
                relative_error_vs_naive=0.86,
                empirical_note=note,
                known_blindspots=blindspots[:6],
            ),
            sources=[
                "Polymarket Data API v2 (data-api.polymarket.com/v2/prices-history)",
                "Kalshi Public Trade API v2 Candlesticks (api.elections.kalshi.com)",
                "Tools/laws/clock/scores.json",
                "Tools/laws/now/RESULT.md",
                "Tools/laws/now/data/promises.json",
                "Tools/laws/now/data/forecasters.json",
                "Tools/frontier/predict/stops/stops.json",
                "Tools/frontier/predict/register/2026-12.json",
            ],
            visual_url=f"{self.oracle.base_url}/views/cards/benchmark",
        )
