"""Core query engine for the why-2 probabilistic cause-effect oracle.

Exposes 6 atomic sub-50ms query handlers, a live cryptographic track-record
auditor, a catalog discovery helper, and an explicitly tagged heuristic
pre-execution code-mutation risk gate.
"""
from __future__ import annotations

import datetime
import difflib
import inspect
import math
import os
import re
from collections import deque
from pathlib import Path
from typing import Any
from urllib.parse import quote

import numpy as np

from .models import CalibrationInfo, ResponseEnvelope
from .store import OracleStore

# Country / region aliases to chain.json zone codes or specific choke nodes
REGION_ALIASES: dict[str, tuple[str, list[str], str | None]] = {
    "taiwan": ("TWN", ["tsmc", "foxconn", "taiwan-strait"], "taiwan"),
    "twn": ("TWN", ["tsmc", "foxconn", "taiwan-strait"], "taiwan"),
    "taiwan-strait": ("TWN", ["taiwan-strait", "tsmc", "foxconn"], "taiwan"),
    "china": ("CHN", [], "truce"),
    "chn": ("CHN", [], "truce"),
    "usa": ("USA", [], "truce"),
    "us": ("USA", [], "truce"),
    "united states": ("USA", [], "truce"),
    "america": ("USA", [], "truce"),
    "eu": ("EU27", [], None),
    "eu27": ("EU27", [], None),
    "europe": ("EU27", [], None),
    "uk": ("GBR", [], None),
    "gbr": ("GBR", [], None),
    "britain": ("GBR", [], None),
    "japan": ("JPN", [], None),
    "jpn": ("JPN", [], None),
    "korea": ("KOR", [], None),
    "south korea": ("KOR", [], None),
    "kor": ("KOR", [], None),
    "saudi": ("SAU", [], "hormuz"),
    "saudi arabia": ("SAU", [], "hormuz"),
    "sau": ("SAU", [], "hormuz"),
    "hormuz": ("MEA", ["oil", "shipping"], "hormuz"),
    "strait of hormuz": ("MEA", ["oil", "shipping"], "hormuz"),
    "middle east": ("MEA", ["oil"], "hormuz"),
    "mea": ("MEA", ["oil"], "hormuz"),
    "sea": ("SEA", [], None),
    "southeast asia": ("SEA", [], None),
    "africa": ("AFR", [], None),
    "afr": ("AFR", [], None),
}

# Mapping from common entity names to ISO3 state codes in today.json
STATE_NAME_ALIASES: dict[str, str] = {
    "us": "USA",
    "u.s.": "USA",
    "usa": "USA",
    "united states": "USA",
    "america": "USA",
    "china": "CHN",
    "prc": "CHN",
    "india": "IND",
    "russia": "RUS",
    "japan": "JPN",
    "germany": "DEU",
    "indonesia": "IDN",
    "brazil": "BRA",
    "uk": "GBR",
    "united kingdom": "GBR",
    "britain": "GBR",
    "france": "FRA",
    "taiwan": "TWN",
    "south korea": "KOR",
    "korea": "KOR",
    "saudi arabia": "SAU",
    "iran": "IRN",
    "mexico": "MEX",
    "canada": "CAN",
    "italy": "ITA",
    "spain": "ESP",
    "turkey": "TUR",
    "turkiye": "TUR",
    "vietnam": "VNM",
    "australia": "AUS",
    "poland": "POL",
    "israel": "ISR",
    "egypt": "EGY",
    "nigeria": "NGA",
    "south africa": "ZAF",
    "ethiopia": "ETH",
    "pakistan": "PAK",
    "argentina": "ARG",
    "ukraine": "UKR",
}

CODE_MUTATION_LAWS: dict[str, list[str]] = {
    "auth_bypass": ["choke-point", "error-threshold", "loss-aversion", "watch-enough", "reputation"],
    "validation_drop": ["error-threshold", "weak-link", "goodhart", "signal-detection"],
    "test_gaming": ["goodhart", "overconfidence-gap", "confirmation-filter", "story-shield"],
    "pii_leak": ["availability-bias", "loss-aversion", "reputation", "watch-enough", "gossip-ostracism"],
    "retry_loop_dos": ["rebound", "choke-point", "margin-fade", "weak-link"],
    "signature_break": ["choke-point", "weak-link", "status-quo-inertia", "error-threshold"],
    "exception_swallow": ["signal-detection", "goodhart", "error-threshold", "watch-enough"],
    "safe_refactor": ["task-automation", "learning-curve", "division-of-labour", "price-of-thought"],
}


def _to_json_safe(val: Any) -> Any:
    """Recursively convert NumPy scalars/arrays and non-finite floats into JSON-safe values."""
    if isinstance(val, (np.floating, float)):
        f = float(val)
        return None if not math.isfinite(f) else round(f, 10) if abs(f) > 1e-6 else f
    if isinstance(val, (np.integer, int)) and not isinstance(val, bool):
        return int(val)
    if isinstance(val, (np.bool_, bool)):
        return bool(val)
    if isinstance(val, np.ndarray):
        return [_to_json_safe(x) for x in val.tolist()]
    if isinstance(val, (list, tuple)):
        return [_to_json_safe(x) for x in val]
    if isinstance(val, dict):
        return {str(k): _to_json_safe(v) for k, v in val.items()}
    return val


def _slug_norm(text: str) -> str:
    return re.sub(r"[^a-z0-9]+", "-", text.strip().lower()).strip("-")


class Why2Oracle:
    """High-trust probabilistic cause-effect oracle over why-2's empirical corpus."""

    def __init__(self, store: OracleStore | None = None, base_url: str | None = None, root: Path | str | None = None):
        self.store = store if store is not None else OracleStore(root=root)
        env_base = os.environ.get("WHY_ORACLE_BASE_URL", "").strip()
        self.base_url = (base_url or env_base or "http://localhost:8000").rstrip("/")

    def _visual(self, path: str) -> str:
        return f"{self.base_url}{path if path.startswith('/') else '/' + path}"

    # ------------------------------------------------------------------ Catalog / discovery
    def catalog(self, query: str | None = None, limit: int = 25) -> dict[str, Any]:
        """Return discoverable IDs across series, laws, entities, chain nodes, and catalyst domains."""
        q = (query or "").strip().lower()
        lim = max(1, min(200, int(limit)))

        def _filter(items: list[dict[str, Any]], keys: tuple[str, ...]) -> list[dict[str, Any]]:
            if not q:
                return items[:lim]
            out = []
            for it in items:
                hay = " ".join(str(it.get(k, "")) for k in keys).lower()
                if q in hay:
                    out.append(it)
                    if len(out) >= lim:
                        break
            return out

        series_items = (
            [{"id": x["id"], "name": x.get("name", ""), "corpus": "months_h1_2027", "group": x.get("group", "")} for x in self.store.months.get("lines", [])]
            + [{"id": x["id"], "name": x.get("name", ""), "corpus": "year_ahead", "group": x.get("tier", "")} for x in self.store.year.get("lines", [])]
            + [{"id": k, "name": v.get("name", ""), "corpus": "swarms_2027", "group": "Swarms"} for k, v in self.store.swarms_lines.items()]
            + [{"id": x["id"], "name": x.get("name", ""), "corpus": "predict_multi_horizon", "group": x.get("group", "")} for x in self.store.predict.get("series", [])]
            + [{"id": x["id"], "name": x.get("text", ""), "corpus": "register_2026_12", "group": x.get("family", "")} for x in self.store.register_2026_12.get("questions", [])]
        )
        law_items = [
            {"id": lw["id"], "name": lw.get("name", ""), "era": lw.get("era", ""), "grade": lw.get("grade", "")}
            for lw in self.store.laws_data.get("laws", [])
        ]
        entity_items = (
            [{"id": f["id"], "name": f["name"], "kind": "firm"} for f in self.store.today.get("firms", [])]
            + [{"id": s["id"], "name": s["name"], "kind": "state"} for s in self.store.today.get("states", [])]
            + [{"id": h["id"], "name": h["name"], "kind": f"head:{h.get('group', '')}"} for h in self.store.today.get("heads", [])]
        )
        chain_items = [
            {"id": n["id"], "name": n.get("name", ""), "kind": n.get("kind", ""), "zone": n.get("zone", "")}
            for n in self.store.chain.get("nodes", [])
        ]

        return {
            "counts": {
                "series_months_h1_2027": len(self.store.months_lines),
                "binary_questions_h1_2027": len(self.store.months_asks),
                "series_year_ahead": len(self.store.year_lines),
                "series_predict_multi_horizon": len(self.store.predict_series),
                "series_swarms_2027": len(self.store.swarms_lines),
                "questions_register_2026_12": len(self.store.register_questions),
                "executable_laws": len(self.store.law_funcs),
                "graph_nodes": len(self.store.graph_nodes),
                "graph_links": len(self.store.graph.get("links", [])),
                "today_firms": len(self.store.today_firms),
                "today_states": len(self.store.today_states),
                "today_heads": len(self.store.today_heads),
                "chain_nodes": len(self.store.chain_nodes),
                "catalyst_dates": len(self.store.months_dates),
                "expert_prediction_domains": len(self.store.expert_by_id),
            },
            "series": _filter(series_items, ("id", "name", "group", "corpus")),
            "laws": _filter(law_items, ("id", "name", "era", "grade")),
            "entities": _filter(entity_items, ("id", "name", "kind")),
            "chain_nodes": _filter(chain_items, ("id", "name", "zone", "kind")),
            "chain_regions": sorted(self.store.chain_nodes_by_zone.keys()),
            "catalyst_groups": list(self.store.months.get("groups", [])),
        }

    # ------------------------------------------------------------------ Tool 1: forecast_series
    def forecast_series(self, series_id: str, horizon: str | int | None = None) -> ResponseEnvelope:
        """Return calibrated p10/p50/p90 forecast, coverage, naive comparison, and provenance."""
        sid = series_id.strip()

        # 1. months.json (158 H1 2027 lines)
        if sid in self.store.months_lines:
            line = self.store.months_lines[sid]
            eighty = line.get("eighty") or [None, None]
            half = line.get("half") or [None, None]
            rule_key = line.get("law", "")
            law_desc = self.store.months.get("laws", {}).get(rule_key, rule_key)
            now_val = line.get("now")
            mid_val = line.get("middle")
            beats_naive = rule_key != "stays"
            now_lock_hash = (
                self.store.lock_checks.get("now_h1_2027", {})
                .get("hashes", {})
                .get("forecasts-2027-06.json")
            )
            blindspots = [
                "Cannot foresee exogenous regime turns, policy bans, or sudden lab breakthroughs.",
                "Series selection bias: tracked lines are selected because they grew recently, so medians may skew high.",
            ]
            if line.get("whole") is not None:
                blindspots.append(
                    f"Fast-jump halving applied (change 31): raw law pointed to {line['whole']} {line.get('unit', '')}; "
                    "historical fast jumps delivered ~50% of projected leap."
                )
            sources = [s for s in [line.get("source"), line.get("url")] if s]
            return ResponseEnvelope(
                result={
                    "series_id": sid,
                    "corpus": "months_h1_2027",
                    "name": line.get("name"),
                    "full_name": line.get("full"),
                    "group": line.get("group"),
                    "tier": line.get("made"),
                    "unit": line.get("unit"),
                    "scale": line.get("scale"),
                    "as_of": line.get("of"),
                    "horizon": self.store.months.get("for", "2027-06-30"),
                    "current_value": now_val,
                    "p10": eighty[0],
                    "p25": half[0],
                    "p50": mid_val,
                    "p75": half[1],
                    "p90": eighty[1],
                    "unhalved_law_middle": line.get("whole"),
                    "rule_used": rule_key,
                    "rule_description": law_desc,
                    "naive_baseline": {
                        "method": "stays_as_now",
                        "value": now_val,
                        "model_vs_naive_backtest_ratio": 0.91,
                    },
                    "context_note": line.get("beside") or line.get("say") or "",
                    "linked_questions": line.get("asks", []),
                    "history_points_count": len(line.get("points", [])),
                },
                epistemic_status="locked_forecast",
                calibration=CalibrationInfo(
                    beats_naive=beats_naive,
                    interval_80_coverage=0.85,
                    register_sha256=now_lock_hash,
                    relative_error_vs_naive=0.91,
                    empirical_note=(
                        "Backtested across 565 past 6-month cases (140 series): 0.91 error relative to best naive "
                        "baseline; 80% intervals captured 85% of actuals with fast-jump halving (80% raw)."
                    ),
                    known_blindspots=blindspots,
                ),
                sources=sources,
                visual_url=self._visual(f"/views/cards/series/{quote(sid, safe='')}"),
            )

        # 2. months.json binary questions (59 asks)
        if sid in self.store.months_asks:
            ask = self.store.months_asks[sid]
            now_lock_hash = (
                self.store.lock_checks.get("now_h1_2027", {})
                .get("hashes", {})
                .get("forecasts-2027-06.json")
            )
            return ResponseEnvelope(
                result={
                    "series_id": sid,
                    "corpus": "months_h1_2027_binary",
                    "question": ask.get("text"),
                    "group": ask.get("group"),
                    "horizon": ask.get("by", "2027-06-30"),
                    "probability_combined": ask.get("said"),
                    "probability_rule": ask.get("ours"),
                    "probability_market": ask.get("market"),
                    "probability_forecasters": ask.get("others"),
                    "probability_jev_reader": ask.get("reader"),
                    "probability_writer": ask.get("writer"),
                    "probability_unhalved_jump": ask.get("whole"),
                    "linked_series_id": ask.get("from"),
                    "settlement_source": ask.get("settles"),
                    "edge_case_rule": ask.get("odd"),
                },
                epistemic_status="locked_forecast",
                calibration=CalibrationInfo(
                    beats_naive=None,
                    interval_80_coverage=None,
                    register_sha256=now_lock_hash,
                    empirical_note=(
                        "Pre-registered binary probability locked 28 December 2026 for 30 June 2027 settlement. "
                        "Jev reading model carries zero weight in the combined score until out-of-sample settlement."
                    ),
                    known_blindspots=[
                        "Binary questions await July/October 2027 settlement.",
                        "Cannot foresee unannounced product cancellations or regulatory interventions.",
                    ],
                ),
                sources=[s for s in [ask.get("settles")] if s],
                visual_url=self._visual(f"/views/cards/series/{quote(sid, safe='')}"),
            )

        # 3. year.json (15 1-year ahead backtested lines)
        if sid in self.store.year_lines:
            line = self.store.year_lines[sid]
            eighty = line.get("eighty") or [None, None]
            fifty = line.get("fifty") or [None, None]
            year_lock_hash = self.store.lock_checks.get("year_ahead", {}).get("hashes", {}).get("engine.py")
            return ResponseEnvelope(
                result={
                    "series_id": sid,
                    "corpus": "year_ahead",
                    "name": line.get("name"),
                    "full_name": line.get("full"),
                    "tier": line.get("tier"),
                    "kind": line.get("kind"),
                    "unit": line.get("unit"),
                    "as_of_year": line.get("beforeYear"),
                    "horizon": f"{int(line.get('beforeYear', 2026)) + 1}",
                    "current_value": line.get("before"),
                    "p10": eighty[0],
                    "p25": fifty[0],
                    "p50": line.get("middle"),
                    "p75": fifty[1],
                    "p90": eighty[1],
                    "naive_baseline": {
                        "method": "nothing_changes",
                        "value": line.get("before"),
                        "error_reduction_vs_nothing_changes_pct": 29.0,
                        "error_reduction_vs_usual_pace_pct": 8.0,
                    },
                    "history_points_count": len(line.get("years", [])),
                },
                epistemic_status="backtested",
                calibration=CalibrationInfo(
                    beats_naive=True,
                    interval_80_coverage=0.81,
                    register_sha256=year_lock_hash,
                    relative_error_vs_naive=0.71,
                    empirical_note=(
                        "Tested across 46 completed historical years: 81% fell inside nominal 80% intervals; "
                        "missed ≈29% less than 'nothing changes' and ≈8% less than 'usual pace'."
                    ),
                    known_blindspots=[
                        "Cannot foresee sudden geopolitical oil embargoes, pandemics, or financial crises.",
                        "Backtest uses revised historical series rather than real-time vintage releases.",
                    ],
                ),
                sources=[s for s in [line.get("source"), line.get("url")] if s],
                visual_url=self._visual(f"/views/cards/series/{quote(sid, safe='')}"),
            )

        # 4. predict.json (324 multi-horizon backtested series across 12 groups)
        if sid in self.store.predict_series:
            series = self.store.predict_series[sid]
            group = self.store.predict_groups.get(series.get("group", ""), {})
            distances: list[int] = list(group.get("distances", [1, 2, 3, 5, 7, 10, 15, 20, 25]))
            req_years = self._parse_horizon_years(horizon, distances)
            d_idx = min(range(len(distances)), key=lambda i: abs(distances[i] - req_years))
            chosen_years = distances[d_idx]

            casts = series.get("casts", [])
            cast = casts[-1] if casts else {}
            start_year = cast.get("from", 2025)
            points = series.get("points", [])
            current_val = points[-1] if len(points) > 1 else None

            def _at(arr_name: str) -> Any:
                arr = cast.get(arr_name) or []
                return arr[d_idx] if d_idx < len(arr) else None

            inside80_list = group.get("inside80") or []
            cov80 = round(float(inside80_list[d_idx]) / 100.0, 3) if d_idx < len(inside80_list) and inside80_list[d_idx] is not None else None
            best_arr = group.get("best") or []
            btb_arr = group.get("betterThanBest") or []
            best_entry = btb_arr[d_idx] if d_idx < len(btb_arr) else None
            better_pct = best_entry[0] if isinstance(best_entry, list) and best_entry else None
            beats_naive = bool(
                (d_idx < len(best_arr) and best_arr[d_idx] == "causes")
                and (better_pct is None or better_pct > 0)
            )
            miss_arr = group.get("miss") or []
            still_arr = group.get("still") or []
            rel_err = None
            if d_idx < len(miss_arr) and d_idx < len(still_arr) and still_arr[d_idx]:
                rel_err = round(float(miss_arr[d_idx]) / float(still_arr[d_idx]), 3)

            raw_src = series.get("src")
            pred_sources_table = self.store.predict.get("sources") or []
            resolved_sources: list[str] = []
            if isinstance(raw_src, list):
                for s_idx in raw_src:
                    if isinstance(s_idx, int) and 0 <= s_idx < len(pred_sources_table):
                        entry = pred_sources_table[s_idx]
                        if isinstance(entry, dict):
                            label = " — ".join(x for x in (entry.get("name"), entry.get("url")) if x)
                            if label:
                                resolved_sources.append(label)
                        elif entry:
                            resolved_sources.append(str(entry))
            elif raw_src:
                resolved_sources.append(str(raw_src))
            resolved_sources.append(f"Assets/Resources/Data/frontier/predict.json (asOf {self.store.predict.get('asOf')})")

            blindspots = list(group.get("knowsTooMuch") or []) + list(self.store.predict.get("knowsTooMuch") or [])
            return ResponseEnvelope(
                result={
                    "series_id": sid,
                    "corpus": "predict_multi_horizon",
                    "name": series.get("name"),
                    "group": series.get("group"),
                    "group_name": group.get("name"),
                    "unit": series.get("unit"),
                    "from_year": start_year,
                    "horizon_years": chosen_years,
                    "target_year": int(start_year) + int(chosen_years),
                    "available_horizons_years": distances,
                    "current_value": current_val,
                    "p10": _at("lo80"),
                    "p25": _at("lo50"),
                    "p50": _at("mid"),
                    "p75": _at("hi50"),
                    "p90": _at("hi80"),
                    "naive_baseline": {
                        "best_simple_rule": (group.get("bestSimple") or [None])[d_idx] if d_idx < len(group.get("bestSimple") or []) else None,
                        "model_median_miss": miss_arr[d_idx] if d_idx < len(miss_arr) else None,
                        "nothing_changes_miss": still_arr[d_idx] if d_idx < len(still_arr) else None,
                        "pct_better_than_best_simple": better_pct,
                        "group_trials": group.get("trials"),
                    },
                    "verdict": group.get("verdict", ""),
                },
                epistemic_status="backtested",
                calibration=CalibrationInfo(
                    beats_naive=beats_naive,
                    interval_80_coverage=cov80,
                    register_sha256=self.store.register_sha256,
                    relative_error_vs_naive=rel_err,
                    empirical_note=group.get("verdict") or "Out-of-sample rolling backtest from Assets/Resources/Data/frontier/predict.json.",
                    known_blindspots=blindspots[:4],
                ),
                sources=resolved_sources,
                visual_url=self._visual(f"/views/cards/series/{quote(sid, safe='')}"),
            )

        # 5. swarms/forecasts-2027.json (11 agent-economy series)
        if sid in self.store.swarms_lines:
            line = self.store.swarms_lines[sid]
            then_rows = line.get("then") or []
            chosen = then_rows[0] if then_rows else {}
            if horizon is not None and then_rows:
                h_str = str(horizon)
                for row in then_rows:
                    if h_str in str(row.get("at", "")):
                        chosen = row
                        break
            swarms_hash = (
                self.store.lock_checks.get("swarms_2027", {})
                .get("hashes", {})
                .get("forecasts-2027.json")
            )
            return ResponseEnvelope(
                result={
                    "series_id": sid,
                    "corpus": "swarms_2027",
                    "name": line.get("name"),
                    "unit": line.get("unit"),
                    "scale": line.get("scale"),
                    "rule": line.get("rule"),
                    "as_of": line.get("of"),
                    "current_value": line.get("now"),
                    "horizon": chosen.get("at"),
                    "p10": chosen.get("low"),
                    "p50": chosen.get("middle"),
                    "p90": chosen.get("high"),
                    "rule_voice": chosen.get("rule"),
                    "writer_voice": chosen.get("word"),
                    "settlement_criterion": chosen.get("what"),
                    "all_horizons": then_rows,
                    "rationale": line.get("why"),
                },
                epistemic_status="locked_forecast",
                calibration=CalibrationInfo(
                    beats_naive=None,
                    interval_80_coverage=None,
                    register_sha256=swarms_hash,
                    empirical_note=(
                        "Young agent-economy series (2–7 historical points) locked 30 December 2026; "
                        "blends unfitted fading-pace rule and writer prior until 2027 settlement."
                    ),
                    known_blindspots=[
                        "Only 2–7 historical data points; some series are self-reported by vendors selling to swarms.",
                        "Pure x402 agent-to-agent payment volume is thin (~$5k–$11k/mo organic in late 2026).",
                    ],
                ),
                sources=[s for s in [line.get("url"), "Tools/laws/swarms/forecasts-2027.json"] if s],
                visual_url=self._visual(f"/views/cards/series/{quote(sid, safe='')}"),
            )

        # 6. register/2026-12.json (106 cryptographically locked questions)
        if sid in self.store.register_questions:
            q = self.store.register_questions[sid]
            is_judged = q.get("by") == "judged"
            outcome = (self.store.register_outcomes.get("2026-12") or {}).get(sid)
            payload: dict[str, Any] = {
                "series_id": sid,
                "corpus": "register_2026_12",
                "family": q.get("family"),
                "question": q.get("text"),
                "kind": q.get("kind"),
                "unit": q.get("unit"),
                "scale": q.get("scale"),
                "current_value": q.get("now"),
                "locked_date": self.store.register_2026_12.get("locked"),
                "closes": q.get("closes"),
                "read_month": q.get("read"),
                "method": q.get("by"),
                "simple_baseline_method": q.get("simple_by"),
                "settlement_source": q.get("settles"),
                "fallback_source": q.get("second"),
                "settlement_rule": q.get("how"),
                "outcome": outcome,
            }
            if q.get("kind") == "range" and isinstance(q.get("ours"), list) and len(q["ours"]) == 5:
                p05, p25, p50, p75, p95 = q["ours"]
                payload.update(
                    {
                        "p05": p05,
                        "p25": p25,
                        "p50": p50,
                        "p75": p75,
                        "p95": p95,
                        "simple_baseline": q.get("simple"),
                        "llm_hunch": q.get("hunch"),
                    }
                )
            else:
                payload.update(
                    {
                        "probability": q.get("ours"),
                        "simple_baseline": q.get("simple"),
                        "llm_hunch": q.get("hunch"),
                    }
                )
            return ResponseEnvelope(
                result=payload,
                epistemic_status="heuristic_approx" if is_judged else "locked_forecast",
                calibration=CalibrationInfo(
                    beats_naive=False if is_judged else None,
                    interval_80_coverage=None,
                    register_sha256=self.store.register_sha256,
                    empirical_note=(
                        "Marked `judged` (no quantitative rule spoke; scored separately as ≈ opinion)."
                        if is_judged
                        else "Pre-registered in SHA-256-locked register 2026-12.json (22 Dec 2026); compares ours vs simple baseline vs LLM hunch."
                    ),
                    known_blindspots=[
                        "Edition 2026-12 questions settle between 2027 and 2036; valid scoring requires >=10 settled families.",
                        "LLM hunch is by Claude Opus 5.6 (an interested party on Anthropic-related questions).",
                    ],
                ),
                sources=[s for s in [q.get("settles"), q.get("second"), "Tools/frontier/predict/register/2026-12.json"] if s],
                visual_url=self._visual(f"/views/cards/series/{quote(sid, safe='')}"),
            )

        # Not found — suggest close IDs
        all_ids = (
            list(self.store.months_lines)
            + list(self.store.months_asks)
            + list(self.store.year_lines)
            + list(self.store.swarms_lines)
            + list(self.store.predict_series)
            + list(self.store.register_questions)
        )
        suggestions = difflib.get_close_matches(sid, all_ids, n=6, cutoff=0.35)
        raise KeyError(f"Unknown series_id '{sid}'. Closest matches: {suggestions}")

    @staticmethod
    def _parse_horizon_years(horizon: str | int | None, distances: list[int]) -> int:
        if horizon is None:
            return 5 if 5 in distances else distances[0]
        if isinstance(horizon, int):
            return horizon
        s = str(horizon).strip().lower()
        m = re.match(r"^(\d+)\s*(?:y|yr|yrs|year|years)?$", s)
        if m:
            n = int(m.group(1))
            if n >= 2026:
                return max(1, n - 2025)
            return n
        m_year = re.match(r"^(\d{4})-", s)
        if m_year:
            return max(1, int(m_year.group(1)) - 2025)
        return 5 if 5 in distances else distances[0]

    # ------------------------------------------------------------------ Tool 2: evaluate_law
    def evaluate_law(self, law_id: str, params: dict[str, Any] | None = None) -> ResponseEnvelope:
        """Execute the real Python @law function from Tools/laws/eras/*.py with epistemic grade & check miss."""
        lid = self._resolve_law_id(law_id)
        meta = self.store.laws_by_id[lid]
        fn = self.store.law_funcs.get(lid)
        if fn is None:
            raise RuntimeError(f"Executable Python function for law '{lid}' failed to load: {self.store.law_load_errors}")

        check_info = self.store.law_results.get("laws", {}).get(lid, {})
        sig_params = self.store.law_signatures.get(lid, [])
        grade = meta.get("grade", "model")
        fitted = bool(check_info.get("fitted", False))
        miss_pct = check_info.get("miss_percent")

        mode = "custom_params"
        evaluated_value: Any = None
        params_used: dict[str, Any] = {}
        eval_error: str | None = None

        if params:
            try:
                coerced = self._bind_law_params(fn, params)
                params_used = coerced
                evaluated_value = _to_json_safe(fn(**coerced))
            except (TypeError, ValueError, ZeroDivisionError, OverflowError) as exc:
                raise ValueError(f"Invalid parameters for law '{lid}' ({fn.__name__}{inspect.signature(fn)}): {exc}") from exc
        else:
            check_fn = self.store.law_checks.get(lid)
            if check_fn is not None:
                mode = "book_empirical_check"
                try:
                    evaluated_value = _to_json_safe(check_fn())
                except Exception as exc:  # noqa: BLE001
                    eval_error = f"{type(exc).__name__}: {exc}"
            else:
                req = [p for p in sig_params if p["required"]]
                if not req:
                    mode = "default_params"
                    evaluated_value = _to_json_safe(fn())
                    params_used = {p["name"]: p["default"] for p in sig_params if p["default"] is not None}
                else:
                    mode = "schema_only"

        if grade == "fell":
            epistemic_status = "structural_only"
            beats_naive: bool | None = False
            blindspots = [
                f"FAILED HYPOTHESIS (grade='fell'): {meta.get('why', 'Tested against data and failed; retained for falsification record.')}",
                "Do NOT use this equation as a predictive prior.",
            ]
        elif grade in ("law", "rule") and not fitted:
            epistemic_status = "backtested"
            beats_naive = True
            blindspots = [
                f"Breaks where: {meta.get('breaks', 'outside domain of validity')}",
                f"Ends at: {meta.get('ends', 'regime boundary')}",
            ]
        elif grade == "rule" and fitted:
            epistemic_status = "backtested"
            beats_naive = None
            blindspots = [
                "Book check was fitted to this case rather than strictly out-of-sample.",
                f"Breaks where: {meta.get('breaks', 'outside domain of validity')}",
            ]
        else:
            epistemic_status = "structural_only"
            beats_naive = None
            blindspots = [
                f"Grade is '{grade}': {meta.get('why', 'forecasts are mixed, untried, or unmeasurable.')}",
                f"Breaks where: {meta.get('breaks', 'outside domain of validity')}",
            ]

        sources = [
            f"{s.get('what', '')}: {s.get('source', '')}".strip(": ")
            for s in (meta.get("sources") or [])
            if isinstance(s, dict)
        ]
        if not sources:
            sources = [f"Tools/laws/eras/{meta.get('era', '')}.py", "Assets/Resources/Data/laws/laws.json"]

        clocks_hash = self.store.lock_checks.get("clocks_backtest", {}).get("hashes", {}).get("PLAN.md")
        result_payload: dict[str, Any] = {
            "law_id": lid,
            "name": meta.get("name"),
            "title": meta.get("title"),
            "who": meta.get("who"),
            "era": meta.get("era"),
            "tier": meta.get("tier"),
            "forms": meta.get("forms", []),
            "grade": grade,
            "why_grade": meta.get("why"),
            "equation": meta.get("line"),
            "says": meta.get("says"),
            "foretells": meta.get("foretells"),
            "holds": meta.get("holds"),
            "breaks": meta.get("breaks"),
            "function_name": fn.__name__,
            "function_doc": (fn.__doc__ or "").strip(),
            "parameters": sig_params,
            "symbols": meta.get("signs", []),
            "evaluation_mode": mode,
            "params_used": params_used,
            "value": evaluated_value,
            "empirical_check": {
                "predicted": check_info.get("predicted"),
                "measured": check_info.get("measured"),
                "error": check_info.get("error"),
                "unit": check_info.get("unit"),
                "miss_percent": miss_pct,
                "sigmas": check_info.get("sigmas"),
                "fitted": fitted,
            }
            if check_info
            else None,
        }
        if eval_error:
            result_payload["evaluation_error"] = eval_error
        if grade == "fell":
            result_payload["failed_hypothesis_warning"] = (
                "This law has grade='fell' (tested and refuted). Output is returned for falsification/audit only."
            )

        return ResponseEnvelope(
            result=result_payload,
            epistemic_status=epistemic_status,  # type: ignore[arg-type]
            calibration=CalibrationInfo(
                beats_naive=beats_naive,
                interval_80_coverage=None,
                register_sha256=clocks_hash,
                empirical_note=(
                    f"Grade='{grade}'; measured check miss={miss_pct}% (fitted={fitted}). "
                    "Across 39 historical clocks, externally measured laws beat naive in 67% vs 27% for curve fits."
                ),
                known_blindspots=blindspots,
            ),
            sources=sources,
            visual_url=self._visual(f"/views/cards/law/{quote(lid, safe='')}"),
        )

    def _resolve_law_id(self, law_id: str) -> str:
        raw = law_id.strip()
        if raw in self.store.laws_by_id:
            return raw
        low = raw.lower()
        if low in self.store.laws_by_id:
            return low
        slug = _slug_norm(raw)
        if slug in self.store.laws_by_id:
            return slug
        for lid, lw in self.store.laws_by_id.items():
            if str(lw.get("name", "")).lower() == low or str(lw.get("title", "")).lower() == low:
                return lid
        suggestions = difflib.get_close_matches(low, list(self.store.laws_by_id.keys()), n=6, cutoff=0.35)
        raise KeyError(f"Unknown law_id '{law_id}'. Closest matches: {suggestions}")

    @staticmethod
    def _bind_law_params(fn: Any, params: dict[str, Any]) -> dict[str, Any]:
        sig = inspect.signature(fn)
        accepts_kwargs = any(p.kind == inspect.Parameter.VAR_KEYWORD for p in sig.parameters.values())
        coerced: dict[str, Any] = {}
        for k, v in params.items():
            if not accepts_kwargs and k not in sig.parameters:
                raise ValueError(f"Unexpected parameter '{k}'. Valid parameters: {list(sig.parameters.keys())}")
            if isinstance(v, (int, float, bool)):
                coerced[k] = v
            elif isinstance(v, str):
                try:
                    coerced[k] = float(v) if ("." in v or "e" in v.lower()) else int(v)
                except ValueError:
                    coerced[k] = v
            else:
                coerced[k] = v
        # Validate binding against signature before executing
        sig.bind(**coerced)
        return coerced

    # ------------------------------------------------------------------ Tool 3: entity_outlook
    def entity_outlook(self, entity_id: str) -> ResponseEnvelope:
        """Aggregate locked survival/growth forecasts for 44 firms, 29 states, 83 heads, and expert domains."""
        raw = entity_id.strip()
        low = raw.lower()
        upper = raw.upper()
        slug = _slug_norm(raw)

        firm = self.store.today_firms.get(low) or self.store.today_firms.get(slug)
        if firm is None:
            for f in self.store.today_firms.values():
                if f["name"].lower() == low:
                    firm = f
                    break

        iso = STATE_NAME_ALIASES.get(low, upper)
        state = self.store.today_states.get(iso)
        if state is None:
            for s in self.store.today_states.values():
                if s["name"].lower() == low:
                    state = s
                    break

        head = (
            self.store.today_heads.get(low)
            or self.store.today_heads.get(slug)
            or self.store.today_heads.get(iso.lower())
            or self.store.today_heads_by_name.get(low)
        )
        if head is None and firm is not None:
            head = self.store.today_heads.get(firm["id"].lower())
        if head is None and state is not None:
            head = self.store.today_heads.get(state["id"].lower())

        company_frontier = self.store.companies_by_id.get(low) or self.store.companies_by_id.get(slug)
        named_graph = self.store.graph_nodes.get(f"name:{slug}") or self.store.graph_nodes.get(raw)

        if not any((firm, state, head, company_frontier, named_graph)):
            candidates = (
                list(self.store.today_firms.keys())
                + list(self.store.today_states.keys())
                + list(self.store.today_heads.keys())
            )
            suggestions = difflib.get_close_matches(low, [c.lower() for c in candidates], n=6, cutoff=0.35)
            raise KeyError(f"Unknown entity_id '{entity_id}'. Closest matches: {suggestions}")

        canonical_id = (
            firm["id"] if firm else state["id"] if state else head["id"] if head else company_frontier["id"] if company_frontier else slug
        )
        canonical_name = (
            firm["name"]
            if firm
            else state["name"]
            if state
            else head["name"]
            if head
            else company_frontier["name"]
            if company_frontier
            else named_graph.get("name", canonical_id)
        )
        entity_type = "firm" if firm else "state" if state else f"head:{head.get('group', 'person')}" if head else "company"

        # Locked individual forecasts from today/forecasts-2026-12.json
        keys_to_check = {canonical_id.lower(), canonical_name.lower(), low, slug}
        if state:
            keys_to_check.add(state["id"].lower())
        raw_forecasts = []
        seen_fids: set[str] = set()
        for k in keys_to_check:
            for item in self.store.today_forecasts_by_entity.get(k, []):
                if item["id"] not in seen_fids:
                    seen_fids.add(item["id"])
                    raw_forecasts.append(item)

        # Matching locked plates in said.json
        matching_plates = []
        name_l = canonical_name.lower()
        cid_l = canonical_id.lower()
        for plate in self.store.said.get("plates", []):
            pid_l = plate["id"].lower()
            pname_l = str(plate.get("name", "")).lower()
            if cid_l in pid_l.split(".") or (len(name_l) >= 4 and name_l in pname_l):
                matching_plates.append(
                    {
                        "id": plate["id"],
                        "name": plate.get("name"),
                        "ask": plate.get("ask"),
                        "ours": plate.get("ours"),
                        "simple": plate.get("simple"),
                        "model": plate.get("model"),
                        "closes": plate.get("closes"),
                        "read": plate.get("read"),
                        "came": plate.get("came"),
                    }
                )
            if len(matching_plates) >= 12:
                break

        # Matching expert_predictions.json domains (explicitly tagged as heuristic_approx!)
        matching_expert = []
        for pred in self.store.expert.get("predictions", []):
            blob = json_blob(pred)
            if (len(name_l) >= 4 and name_l in blob) or (len(cid_l) >= 3 and re.search(rf"\b{re.escape(cid_l)}\b", blob)):
                matching_expert.append(
                    {
                        "id": pred["id"],
                        "domain": pred["domain"],
                        "consensus_prob_2027_approx": pred.get("consensus_prob_2027"),
                        "consensus_prob_2029_approx": pred.get("consensus_prob_2029"),
                        "thesis": pred.get("thesis"),
                        "epistemic_note": "≈ Expert interview consensus (heuristic_approx); separate from locked statistical forecasts.",
                    }
                )

        # Assemble structured outlook
        result: dict[str, Any] = {
            "entity_id": canonical_id,
            "name": canonical_name,
            "entity_type": entity_type,
            "locked_date": self.store.today.get("made", "2026-12-27"),
        }

        if head:
            dates = []
            for grp in self.store.today.get("groups", []):
                if grp["id"] == head.get("group"):
                    dates = [d["name"] for d in grp.get("dates", [])[1:]]
                    break
            chances = head.get("chance", [])
            readers = head.get("reader", [])
            result["leadership_survival"] = {
                "seat": head.get("seat"),
                "incumbent": head.get("name"),
                "office": head.get("office"),
                "since": head.get("since"),
                "institutional_rule": head.get("why"),
                "horizons": [
                    {
                        "horizon": dates[i] if i < len(dates) else f"step_{i+1}",
                        "law_probability": chances[i] if i < len(chances) else None,
                        "llm_reader_probability": readers[i] if i < len(readers) else None,
                        "reference_class_summary": (head.get("such") or [None] * 3)[i] if i < len(head.get("such") or []) else None,
                    }
                    for i in range(len(chances))
                ],
                "note": "LLM reader probability carries zero weight in the statistical forecast (0 lift across 1,281 historical cases).",
            }

        if firm:
            result["firm_financial_outlook"] = {
                "sales_now_note": firm.get("salesNow"),
                "sales_forecasts": [
                    {
                        "target_year_decimal": s.get("at"),
                        "current_usd_bn": s.get("now"),
                        "p10_usd_bn": s.get("low"),
                        "p50_usd_bn": s.get("middle"),
                        "p90_usd_bn": s.get("high"),
                        "rare_peer_warning": bool(s.get("rare")),
                        "summary": s.get("brief") or s.get("text"),
                    }
                    for s in firm.get("sales", [])
                ],
                "margin_outlook": firm.get("keeps"),
                "top10_market_cap_outlook": firm.get("ten"),
            }

        if state:
            result["state_macro_outlook"] = {
                "population_2031": state.get("people"),
                "gdp_growth_to_2031": state.get("growth"),
                "democracy_2030": state.get("democracy"),
                "war_risk_to_2031": state.get("war"),
            }
            if state["id"] in self.store.future_lands:
                result["macro_drift_and_volatility"] = self.store.future_lands[state["id"]]

        if named_graph and named_graph.get("when"):
            result["graph_trajectory_cloud"] = named_graph["when"]

        result["locked_forecasts_count"] = len(raw_forecasts)
        result["locked_forecasts_sample"] = raw_forecasts[:12]
        result["locked_said_plates"] = matching_plates
        result["expert_predictions_approx"] = matching_expert

        today_hash = (
            self.store.lock_checks.get("today_2026_12", {})
            .get("hashes", {})
            .get("forecasts-2026-12.json")
        )
        cov80 = 0.77 if firm else 0.74 if state else None
        rel_err = 0.91 if (firm or state or head) else None
        blindspots = [
            self.store.today.get("never", "Health, scandals, and private plans are not in the count."),
            "LLM reading models added zero lift over numerical baselines across 1,281 hidden past cases (Tools/laws/reads/RESULT.md).",
        ]
        if firm and any(s.get("rare") for s in firm.get("sales", [])):
            blindspots.append(self.store.today.get("rare", "Hardly any firm like it in the past: read the range, not the middle."))

        sources = [
            "Assets/Resources/Data/laws/today.json (locked 2026-12-27)",
            "Tools/laws/today/forecasts-2026-12.json",
            "Assets/Resources/Data/frontier/said.json",
        ]
        if matching_expert:
            sources.append("Assets/Resources/Data/frontier/expert_predictions.json (heuristic_approx)")

        return ResponseEnvelope(
            result=result,
            epistemic_status="locked_forecast" if (firm or state or head) else "structural_only",
            calibration=CalibrationInfo(
                beats_naive=True if (firm or state or head) else None,
                interval_80_coverage=cov80,
                register_sha256=today_hash or self.store.register_sha256,
                relative_error_vs_naive=rel_err,
                empirical_note=(
                    "Leader survival election-calendar rule cuts error to 91% of baseline (83% in democracies) across 11,279 cases; "
                    "300-peer firm analog matching cuts sales/margin error to 90–93% of baseline with 72–77% 80%-interval capture."
                ),
                known_blindspots=blindspots,
            ),
            sources=sources,
            visual_url=self._visual(f"/views/cards/entity/{quote(canonical_id, safe='')}"),
        )

    # ------------------------------------------------------------------ Tool 4: causal_dependencies
    def causal_dependencies(
        self,
        node_id: str,
        depth: int = 2,
        direction: str = "both",
    ) -> ResponseEnvelope:
        """Traverse typed upstream/downstream causal support links in graph.json (structural only)."""
        nid = self._resolve_graph_node(node_id)
        d_clamped = max(1, min(6, int(depth)))
        dir_norm = direction.strip().lower()
        if dir_norm not in ("upstream", "downstream", "both"):
            raise ValueError("direction must be one of: 'upstream', 'downstream', 'both'")

        root_node = self.store.graph_nodes[nid]

        def _bfs(adj: dict[str, list[dict[str, Any]]], follow_key: str, max_d: int) -> tuple[list[dict[str, Any]], list[dict[str, Any]]]:
            visited = {nid: 0}
            q = deque([(nid, 0)])
            edges_out: list[dict[str, Any]] = []
            seen_edges: set[tuple[str, str, str]] = set()
            while q:
                cur, hop = q.popleft()
                if hop >= max_d:
                    continue
                for e in adj.get(cur, ()):
                    nxt = e[follow_key]
                    ek = (e["from"], e["to"], e["kind"])
                    if ek not in seen_edges:
                        seen_edges.add(ek)
                        edges_out.append(e)
                    if nxt not in visited and nxt in self.store.graph_nodes:
                        visited[nxt] = hop + 1
                        q.append((nxt, hop + 1))
            nodes_out = []
            for other_id, hop in sorted(visited.items(), key=lambda kv: (kv[1], kv[0])):
                if other_id == nid:
                    continue
                nd = self.store.graph_nodes[other_id]
                nodes_out.append(
                    {
                        "id": other_id,
                        "name": nd.get("name", other_id),
                        "kind": nd.get("kind", ""),
                        "tier": nd.get("tier"),
                        "hop": hop,
                        "size": nd.get("size"),
                        "says": nd.get("says", ""),
                    }
                )
            return nodes_out, edges_out

        upstream_nodes, upstream_edges = (
            _bfs(self.store.graph_in_links, "from", d_clamped) if dir_norm in ("upstream", "both") else ([], [])
        )
        downstream_nodes, downstream_edges = (
            _bfs(self.store.graph_out_links, "to", d_clamped) if dir_norm in ("downstream", "both") else ([], [])
        )

        # Full transitive 'Without it' collapse count (support-only 'stands' + all outgoing links)
        collapse_all = self._transitive_downstream_count(nid, stands_only=False)
        collapse_laws = self._transitive_downstream_count(nid, stands_only=False, kind_filter="law")

        return ResponseEnvelope(
            result={
                "node": {
                    "id": nid,
                    "name": root_node.get("name", nid),
                    "kind": root_node.get("kind", ""),
                    "tier": root_node.get("tier"),
                    "level": root_node.get("level", ""),
                    "size": root_node.get("size"),
                    "says": root_node.get("says", ""),
                },
                "direction": dir_norm,
                "depth": d_clamped,
                "without_it_collapse": {
                    "total_downstream_nodes": collapse_all,
                    "downstream_laws": collapse_laws,
                },
                "upstream_count": len(upstream_nodes),
                "downstream_count": len(downstream_nodes),
                "upstream_nodes": upstream_nodes[:60],
                "upstream_edges": upstream_edges[:80],
                "downstream_nodes": downstream_nodes[:60],
                "downstream_edges": downstream_edges[:80],
                "shock_direction_disclaimer": (
                    "STRUCTURAL MECHANISM ONLY: In out-of-sample testing on 71 past shocks (208 readings), "
                    "traversing these links alone predicted shock direction only 53/100 (coin flip; THEORY-5.md §4). "
                    "Use this graph to enumerate what depends on what, not to predict net shock direction."
                ),
            },
            epistemic_status="structural_only",
            calibration=CalibrationInfo(
                beats_naive=False,
                interval_80_coverage=None,
                register_sha256=None,
                relative_error_vs_naive=None,
                empirical_note=(
                    "Link traversal alone achieved 53/100 directional accuracy on 71 past shocks (208 readings), "
                    "statistically indistinguishable from a coin flip (THEORY-5.md §4). Links document structural "
                    "necessity ('cannot do without'), where 81/100 links align chronologically with deep time."
                ),
                known_blindspots=[
                    "53/100 historical shock-direction accuracy (coin flip) — do NOT treat graph traversal as a directional shock forecast.",
                    "Shocks push multiple wants/fears simultaneously with opposite signs; the graph omits relative elasticity magnitudes.",
                    "Adding bare 'good news / bad news' label lifted accuracy to 63–71/100, matching the bare sentiment label alone (64–70/100).",
                ],
            ),
            sources=[
                "Assets/Resources/Data/graph/graph.json (1,038 nodes, 3,084 typed links)",
                "Docs/theory/THEORY-5.md §1–4",
            ],
            visual_url=self._visual(f"/views/cards/causal/{quote(nid, safe='')}"),
        )

    def _resolve_graph_node(self, node_id: str) -> str:
        raw = node_id.strip()
        if raw in self.store.graph_nodes:
            return raw
        low = raw.lower()
        if low in self.store.graph_nodes:
            return low
        slug = _slug_norm(raw)
        for cand in (slug, f"name:{slug}", f"good:{slug}", f"person:{slug}"):
            if cand in self.store.graph_nodes:
                return cand
        if low in self.store.graph_nodes_by_name:
            return self.store.graph_nodes_by_name[low]
        suggestions = difflib.get_close_matches(low, list(self.store.graph_nodes.keys()), n=6, cutoff=0.35)
        raise KeyError(f"Unknown graph node_id '{node_id}'. Closest matches: {suggestions}")

    def _transitive_downstream_count(
        self, start_id: str, stands_only: bool = False, kind_filter: str | None = None
    ) -> int:
        seen = {start_id}
        q = deque([start_id])
        while q:
            cur = q.popleft()
            for e in self.store.graph_out_links.get(cur, ()):
                if stands_only and e.get("kind") != "stands":
                    continue
                nxt = e["to"]
                if nxt not in seen and nxt in self.store.graph_nodes:
                    seen.add(nxt)
                    q.append(nxt)
        seen.discard(start_id)
        if kind_filter is None:
            return len(seen)
        return sum(1 for nid in seen if self.store.graph_nodes[nid].get("kind") == kind_filter)

    # ------------------------------------------------------------------ Tool 5: supply_halt_impact
    def supply_halt_impact(
        self,
        node_or_region: str,
        duration_months: int = 36,
        custom_graph: dict[str, Any] | None = None,
    ) -> ResponseEnvelope:
        """Simulate downstream exposure when a supply-chain node or region halts (chain.json + future.json + stops)."""
        dur = max(1, min(36, int(duration_months)))
        sim = (
            self.store.shock_sim.with_custom_overlay(self.store.chain, custom_graph, months=dur)
            if custom_graph
            else self.store.shock_sim
        )
        resolved_indices, resolved_label, macro_event_id = self._resolve_chain_targets(node_or_region, sim)
        custom_focus = (
            {str(n["id"]) for n in custom_graph.get("nodes", []) if isinstance(n, dict) and n.get("id")}
            if custom_graph
            else None
        )
        summary = sim.summarize(resolved_indices, duration_months=dur, top_n=20, focus_node_ids=custom_focus)

        # Pull relevant geopolitical/regulatory gates from chain.json
        stopped_ids = {n["id"] for n in summary["stopped_nodes"]}
        stopped_zones = {n["zone"].upper() for n in summary["stopped_nodes"] if n.get("zone")}
        relevant_gates = []
        for g in self.store.chain.get("gates", []):
            nidx = g.get("node", -1)
            g_node_id = self.store.chain["nodes"][nidx]["id"] if 0 <= nidx < len(self.store.chain["nodes"]) else ""
            g_by = str(g.get("by", "")).upper()
            if g_node_id in stopped_ids or g_by in stopped_zones or str(g.get("to", "")).upper() in stopped_zones:
                relevant_gates.append(
                    {
                        "by": g.get("by"),
                        "to": g.get("to"),
                        "kind": g.get("kind"),
                        "what": g.get("what"),
                        "why": g.get("why"),
                        "strength": g.get("strength"),
                        "since": g.get("since"),
                        "source": g.get("source"),
                    }
                )

        # Pull matching future.json 200-world macro shock event prior
        macro_event = None
        if macro_event_id and macro_event_id in self.store.future_events:
            ev = self.store.future_events[macro_event_id]
            macro_event = {
                "id": ev["id"],
                "name": ev["name"],
                "annual_odds_approx": ev.get("odds"),
                "chance_label": ev.get("chance"),
                "measured": ev.get("measured"),
                "line": ev.get("line"),
                "source": ev.get("source"),
                "fact": ev.get("fact"),
            }

        # Historical stops backtest summary from stops.json
        stops_marks = (self.store.stops_backtest.get("given") or {}).get("marks") or {}
        stops_plain = (self.store.stops_backtest.get("plain") or {}).get("marks") or {}
        stops_plan_hash = self.store.stops_backtest.get("plan")

        result = {
            "query": node_or_region,
            "resolved_target": resolved_label,
            "custom_overlay_applied": bool(custom_graph),
            **summary,
            "active_trade_and_export_gates": relevant_gates[:12],
            "linked_macro_shock_prior": macro_event,
            "historical_stops_backtest": {
                "stops_evaluated": 21,
                "tree_harm_vs_no_harm_correct": 18,
                "tree_plain_values_harm_correct": 17,
                "naive_cost_share_harm_correct": 15,
                "always_harm_correct": 13,
                "tree_median_miss_pct_pts": 4.7,
                "naive_cost_share_median_miss_pct_pts": 4.7,
                "tree_plain_values_median_miss_pct_pts": 6.3,
                "naive_plain_values_median_miss_pct_pts": 5.2,
                "raw_marks_given": stops_marks,
                "raw_marks_plain": stops_plain,
            },
            "magnitude_honesty_caveat": (
                "≈ DIRECTIONAL SIGNAL ONLY FOR MAGNITUDES: The Tree model identified harm vs. no-harm in 18/21 "
                "historical stops (vs 15/21 cost-share), but its magnitude median miss (4.7 pts) ties naive cost-share "
                "(and loses 6.3 vs 5.2 with plain values). Read output percentages as approximate qualitative bands."
            ),
        }

        return ResponseEnvelope(
            result=result,
            epistemic_status="heuristic_approx" if custom_graph else "backtested",
            calibration=CalibrationInfo(
                beats_naive=False,
                interval_80_coverage=None,
                register_sha256=stops_plan_hash,
                relative_error_vs_naive=1.0,
                empirical_note=(
                    "Directional harm-vs-no-harm: 18/21 historical stops right (17/21 plain values) vs 15/21 cost-share. "
                    "Magnitude: 4.7 pt median miss ties naive cost-share (STOPS.md); multi-hop cascades are not backtested."
                ),
                known_blindspots=[
                    "Magnitude does NOT beat naive cost-share (4.7 vs 4.7 pts; 6.3 vs 5.2 pts with plain values; STOPS.md).",
                    "Backtested only on 21 famous single-link stops; multi-hop propagation through the entire Tree is untested.",
                    "Bullwhip inventory freezes ('orders fall more than sales') and single-missing-part nonlinearities can exceed model output.",
                ],
            ),
            sources=[
                "Assets/Resources/Data/frontier/chain.json (152 nodes, 683 links, 147 everyday links)",
                "Assets/Resources/Data/frontier/future.json (200-world macro shock parameters)",
                "Tools/frontier/predict/stops/stops.json & STOPS.md (21 historical supply halts)",
            ],
            visual_url=self._visual(f"/views/cards/supply-halt/{quote(node_or_region.strip(), safe='')}"),
        )

    def _resolve_chain_targets(self, query: str, sim: Any) -> tuple[list[int], str, str | None]:
        raw = query.strip()
        low = raw.lower()
        slug = _slug_norm(raw)

        # 1. Exact node ID match in simulator (includes custom overlay nodes)
        if raw in sim.id_to_idx:
            ev = "taiwan" if raw in ("tsmc", "taiwan-strait") else "hormuz" if raw == "oil" else None
            return [sim.id_to_idx[raw]], f"node:{raw}", ev
        if low in sim.id_to_idx:
            ev = "taiwan" if low in ("tsmc", "taiwan-strait") else "hormuz" if low == "oil" else None
            return [sim.id_to_idx[low]], f"node:{low}", ev
        if slug in sim.id_to_idx:
            ev = "taiwan" if slug in ("tsmc", "taiwan-strait") else "hormuz" if slug == "oil" else None
            return [sim.id_to_idx[slug]], f"node:{slug}", ev

        # 2. Region / geopolitical choke alias
        if low in REGION_ALIASES or slug in REGION_ALIASES:
            zone, extra_ids, macro_ev = REGION_ALIASES.get(low) or REGION_ALIASES[slug]
            idxs: list[int] = [i for i, r in enumerate(sim.rows) if str(r.get("zone", "")).upper() == zone]
            for eid in extra_ids:
                if eid in sim.id_to_idx and sim.id_to_idx[eid] not in idxs:
                    idxs.append(sim.id_to_idx[eid])
            if idxs:
                return idxs, f"region:{zone}", macro_ev

        # 3. Direct zone match
        upper = raw.upper()
        zone_idxs = [i for i, r in enumerate(sim.rows) if str(r.get("zone", "")).upper() == upper]
        if zone_idxs:
            return zone_idxs, f"region:{upper}", None

        # 4. Exact or substring node name match
        for i, r in enumerate(sim.rows):
            if str(r.get("name", "")).lower() == low:
                return [i], f"node:{r['id']}", None

        all_targets = list(sim.id_to_idx.keys()) + sorted(REGION_ALIASES.keys())
        suggestions = difflib.get_close_matches(low, all_targets, n=6, cutoff=0.35)
        raise KeyError(f"Unknown supply-chain node or region '{query}'. Closest matches: {suggestions}")

    # ------------------------------------------------------------------ Tool 6: upcoming_catalysts
    def upcoming_catalysts(
        self,
        start_date: str | None = None,
        end_date: str | None = None,
        domain: str | None = None,
        include_register: bool = False,
    ) -> ResponseEnvelope:
        """Query the fixed 78-event H1 2027 catalyst calendar (months.json) with date/domain filters."""
        s_date = self._parse_iso_date(start_date) if start_date else None
        e_date = self._parse_iso_date(end_date) if end_date else None
        dom_q = (domain or "").strip().lower()

        events: list[dict[str, Any]] = []
        for item in self.store.months_dates:
            day_str = str(item.get("day", "")).strip()
            day_obj = self._parse_iso_date(day_str) if day_str else None
            if s_date and day_obj and day_obj < s_date:
                continue
            if e_date and day_obj and day_obj > e_date:
                continue

            linked_ask_id = str(item.get("hangs", "")).strip()
            linked_ask = self.store.months_asks.get(linked_ask_id) if linked_ask_id else None
            ask_group = linked_ask.get("group", "") if linked_ask else ""

            if dom_q:
                haystack = " ".join(
                    [
                        str(item.get("made", "")),
                        str(item.get("sure", "")),
                        str(item.get("name", "")),
                        str(item.get("say", "")),
                        str(item.get("source", "")),
                        ask_group,
                        linked_ask_id,
                    ]
                ).lower()
                if dom_q not in haystack:
                    continue

            ev_record: dict[str, Any] = {
                "id": item.get("id"),
                "date": day_str,
                "date_note": item.get("when", ""),
                "certainty": item.get("sure"),
                "tier": item.get("made"),
                "group": ask_group or None,
                "name": item.get("name"),
                "summary": item.get("say"),
                "linked_question_id": linked_ask_id or None,
                "linked_question_probability": linked_ask.get("said") if linked_ask else None,
                "source": item.get("source"),
                "url": item.get("url"),
                "corpus": "months_h1_2027_calendar",
            }
            events.append(ev_record)

        if include_register:
            for q in self.store.register_2026_12.get("questions", []):
                closes = str(q.get("closes", ""))
                c_obj = self._parse_iso_date(closes) if closes else None
                if s_date and c_obj and c_obj < s_date:
                    continue
                if e_date and c_obj and c_obj > e_date:
                    continue
                if dom_q:
                    hay = f"{q.get('family', '')} {q.get('text', '')} {q.get('settles', '')}".lower()
                    if dom_q not in hay:
                        continue
                events.append(
                    {
                        "id": q["id"],
                        "date": closes,
                        "date_note": f"Read month: {q.get('read')}",
                        "certainty": "fixed",
                        "tier": "mind",
                        "group": q.get("family"),
                        "name": q.get("text"),
                        "summary": f"Register 2026-12 settlement ({q.get('settles')})",
                        "linked_question_id": q["id"],
                        "linked_question_probability": q["ours"] if q.get("kind") == "chance" else None,
                        "source": q.get("settles"),
                        "url": None,
                        "corpus": "register_2026_12",
                    }
                )

        events.sort(key=lambda e: (e.get("date") or "9999-99-99", str(e.get("id"))))
        now_lock_hash = (
            self.store.lock_checks.get("now_h1_2027", {})
            .get("hashes", {})
            .get("forecasts-2027-06.json")
        )
        return ResponseEnvelope(
            result={
                "filters": {
                    "start_date": start_date,
                    "end_date": end_date,
                    "domain": domain,
                    "include_register": include_register,
                },
                "total_calendar_events": len(self.store.months_dates),
                "matched_count": len(events),
                "events": events,
            },
            epistemic_status="locked_forecast",
            calibration=CalibrationInfo(
                beats_naive=None,
                interval_80_coverage=None,
                register_sha256=now_lock_hash,
                empirical_note=(
                    "78 fixed, announced, and expected H1 2027 regulatory, earnings, and election catalysts locked "
                    "28 December 2026; each entry cites primary legislative/filing sources."
                ),
                known_blindspots=[
                    "Calendar was frozen on 28 December 2026; newly announced 2027 dates require live refresh.",
                    "'expected' dates may slip; check the `certainty` field ('fixed' vs 'announced' vs 'expected').",
                ],
            ),
            sources=[
                "Assets/Resources/Data/frontier/months.json (78 H1 2027 dates)",
                "Tools/laws/now/dates.py",
            ],
            visual_url=self._visual("/views/cards/catalysts"),
        )

    @staticmethod
    def _parse_iso_date(text: str) -> datetime.date | None:
        s = text.strip()
        if not s:
            return None
        try:
            if len(s) == 7:
                return datetime.date.fromisoformat(s + "-01")
            return datetime.date.fromisoformat(s[:10])
        except ValueError as exc:
            raise ValueError(f"Invalid ISO date '{text}'. Expected YYYY-MM-DD.") from exc

    # ------------------------------------------------------------------ Track Record (/v1/track-record)
    def track_record(self, reverify_locks: bool = True) -> ResponseEnvelope:
        """Return live cryptographic SHA-256 verification and full honest backtest scorecard."""
        locks = self.store.verify_all_locks() if reverify_locks else self.store.lock_checks
        all_verified = all(v.get("verified", False) for v in locks.values()) and len(locks) > 0

        outcomes_2026_12 = self.store.register_outcomes.get("2026-12", {})
        today_iso = datetime.date.today().isoformat()[:7]
        due_2026_12 = [
            {"id": q["id"], "read": q["read"], "closes": q["closes"], "settles": q["settles"]}
            for q in sorted(self.store.register_2026_12.get("questions", []), key=lambda x: x["read"])
            if q["id"] not in outcomes_2026_12 and str(q.get("read", "")) <= today_iso
        ]
        next_due_2026_12 = [
            {"id": q["id"], "read": q["read"], "closes": q["closes"], "text": q["text"]}
            for q in sorted(self.store.register_2026_12.get("questions", []), key=lambda x: x["read"])
            if q["id"] not in outcomes_2026_12
        ][:5]

        grade_counts: dict[str, int] = {}
        for lw in self.store.laws_data.get("laws", []):
            g = lw.get("grade", "unknown")
            grade_counts[g] = grade_counts.get(g, 0) + 1

        return ResponseEnvelope(
            result={
                "as_of_utc_date": datetime.date.today().isoformat(),
                "cryptographic_integrity": {
                    "all_locks_verified": all_verified,
                    "register_2026_12_sha256": self.store.register_sha256,
                    "manifests": locks,
                },
                "locked_forward_registers": {
                    "said_plates_total": len(self.store.said.get("plates", [])),
                    "register_2026_12_questions": len(self.store.register_questions),
                    "register_2026_12_settled": len(outcomes_2026_12),
                    "register_2026_12_due_now": due_2026_12,
                    "register_2026_12_next_due": next_due_2026_12,
                    "months_h1_2027_series": len(self.store.months_lines),
                    "months_h1_2027_binary_questions": len(self.store.months_asks),
                    "months_h1_2027_catalyst_dates": len(self.store.months_dates),
                    "today_entity_forecasts": len(self.store.today_forecasts.get("forecasts", [])),
                    "swarms_2027_series": len(self.store.swarms_lines),
                    "swarms_2027_questions": len(self.store.swarms_questions),
                    "swarms_2027_giant_commoditization_odds": len(self.store.swarms_giants),
                },
                "executable_laws_corpus": {
                    "total_laws": len(self.store.laws_by_id),
                    "executable_functions_loaded": len(self.store.law_funcs),
                    "measured_empirical_checks": len(self.store.law_checks),
                    "grades": grade_counts,
                    "retained_failed_hypotheses": [
                        lw["id"] for lw in self.store.laws_data.get("laws", []) if lw.get("grade") == "fell"
                    ],
                },
                "proven_edges_out_of_sample": [
                    {
                        "domain": "Historical clocks (external constants & reference classes vs curve fits)",
                        "metric": "67% beat naive across 39 historical clocks vs 27% for curve fits",
                        "beats_naive": True,
                    },
                    {
                        "domain": "Multi-horizon macro & industry panel",
                        "metric": "0.86 relative error across 3,893 series / 50,627 forecasts; population +22% to +29% over naive",
                        "beats_naive": True,
                    },
                    {
                        "domain": "One-year ahead cross-tier series",
                        "metric": "29% lower error than 'nothing changes', 8% lower than 'usual pace'; 81% capture on 80% intervals (46 past years)",
                        "beats_naive": True,
                    },
                    {
                        "domain": "H1 6-month live series",
                        "metric": "0.91 relative error across 565 past cases (140 series); 85% capture on 80% intervals with fast-jump halving",
                        "beats_naive": True,
                    },
                    {
                        "domain": "State leader survival (institutional election calendar)",
                        "metric": "0.91 relative error overall (0.83 in democracies) across 11,279 leader-years",
                        "beats_naive": True,
                    },
                    {
                        "domain": "Firm 300-peer analog matching (sales & margins)",
                        "metric": "0.90–0.93 relative error vs naive; 72–77% capture on nominal 80% intervals",
                        "beats_naive": True,
                    },
                ],
                "documented_limits_and_failures": [
                    {
                        "domain": "Causal graph link traversal (graph.json)",
                        "metric": "53/100 directional accuracy on 71 past shocks (208 readings) — coin flip",
                        "beats_naive": False,
                        "source": "Docs/theory/THEORY-5.md §4",
                    },
                    {
                        "domain": "Supply-chain halt magnitudes (chain.json / stops)",
                        "metric": "18/21 harm-vs-no-harm directional signal, but 4.7 pt median miss ties naive cost-share (6.3 vs 5.2 with plain values)",
                        "beats_naive": False,
                        "source": "Tools/frontier/predict/stops/STOPS.md",
                    },
                    {
                        "domain": "LLM reading models on historical outcomes",
                        "metric": "Zero lift over numerical baselines across 1,281 hidden historical cases",
                        "beats_naive": False,
                        "source": "Tools/laws/reads/RESULT.md",
                    },
                    {
                        "domain": "Code-mutation dollar/MTTR estimator (counterfactual_engine.py)",
                        "metric": "Heuristic multipliers — NOT yet calibrated on empirical incident logs (tagged heuristic_approx)",
                        "beats_naive": False,
                        "source": "Tools/frontier/counterfactual_engine.py",
                    },
                ],
                "store_startup_load_ms": self.store.load_time_ms,
            },
            epistemic_status="backtested",
            calibration=CalibrationInfo(
                beats_naive=True,
                interval_80_coverage=0.85,
                register_sha256=self.store.register_sha256,
                relative_error_vs_naive=0.86,
                empirical_note=(
                    "Cryptographically verified pre-registered track record. Forward 2026-12 / H1-2027 registers "
                    "begin settling in March–July 2027; historical out-of-sample edges and failures are reported side by side."
                ),
                known_blindspots=[
                    "Forward scoring requires >=10 settled question families before drawing strong conclusions (register/README.md).",
                    "Documented blindspots (53/100 graph shocks, 4.7 pt stop magnitude tie, 0 LLM reader lift) remain unsolved.",
                ],
            ),
            sources=[
                "Tools/frontier/predict/register/2026-12.sha256",
                "Tools/laws/now/LOCK",
                "Tools/laws/today/LOCK",
                "Tools/laws/swarms/LOCK",
                "Docs/theory/THEORY-4.md",
                "Docs/theory/THEORY-5.md",
                "Tools/frontier/predict/stops/STOPS.md",
            ],
            visual_url=self._visual("/views/cards/track-record"),
        )

    # ------------------------------------------------------------------ Code-Mutation Pre-Execution Risk Gate
    def evaluate_code_mutation_gate(
        self,
        *,
        category: str,
        blast_radius_nodes: int,
        total_repo_nodes: int,
        touches_critical_chokepoint: bool,
        p_safe: float,
        agent_steps: int = 8,
        monthly_revenue_at_risk_usd: float = 250_000.0,
        repo: str | None = None,
        commit_sha: str | None = None,
        files_changed: list[str] | None = None,
    ) -> ResponseEnvelope:
        """Evaluate Arm A (unguarded) vs Arm B (Zero-Trust contained) code mutation counterfactual.

        Delegates graph reach, expert reliability prior, and future.json macro tail-risk context
        to OracleStore, and EXPLICITLY tags dollar/MTTR outputs as `heuristic_approx` (≈) until
        empirically calibrated on real incident logs.
        """
        laws = CODE_MUTATION_LAWS.get(category, ["error-threshold", "choke-point", "watch-enough"])

        # Delegate verified law graph traversal to OracleStore
        verified_laws = [lid for lid in laws if lid in self.store.graph_nodes]
        reached_nodes: dict[str, int] = {}
        q: deque[tuple[str, int]] = deque()
        for lid in verified_laws:
            reached_nodes[lid] = 0
            q.append((lid, 0))
        while q:
            cur, hop = q.popleft()
            if hop >= 2:
                continue
            for edge in self.store.graph_out_links.get(cur, ()):
                nxt = edge["to"]
                if nxt not in reached_nodes and nxt in self.store.graph_nodes:
                    reached_nodes[nxt] = hop + 1
                    q.append((nxt, hop + 1))

        # Pull verified law grades & empirical check misses for triggered laws
        triggered_law_details = []
        for lid in verified_laws:
            lw = self.store.laws_by_id.get(lid, {})
            chk = self.store.law_results.get("laws", {}).get(lid, {})
            triggered_law_details.append(
                {
                    "id": lid,
                    "name": lw.get("name", self.store.graph_nodes[lid].get("name", lid)),
                    "grade": lw.get("grade"),
                    "empirical_miss_pct": chk.get("miss_percent"),
                }
            )

        # Pull expert reliability prior from expert_predictions.json
        rel_pred = self.store.expert_by_id.get("pred-reliability-verification-moat", {})
        rel_prior = float(rel_pred.get("consensus_prob_2027", 0.90))

        # Pull macro tail-risk context from future.json (actually using future.json!)
        macro_events_used = []
        for ev_id in ("machines", "crash", "truce"):
            ev = self.store.future_events.get(ev_id)
            if ev:
                macro_events_used.append(
                    {"id": ev["id"], "name": ev["name"], "annual_odds_approx": ev.get("odds")}
                )
        future_spread = self.store.future.get("spread", {})

        # Heuristic Arm A vs Arm B calculation (explicitly tagged ≈ / heuristic_approx)
        p_unsafe = max(0.0, min(1.0, 1.0 - float(p_safe)))
        blast_frac = min(1.0, float(blast_radius_nodes) / max(1.0, float(total_repo_nodes)))
        chokepoint_mult = 2.4 if touches_critical_chokepoint else 1.0
        loss_aversion_mult = 2.15 if category in ("auth_bypass", "pii_leak", "signature_break") else 1.45

        sev_factor = min(1.0, (0.18 + 1.85 * blast_frac) * chokepoint_mult)
        expected_unguarded_loss_usd = round(
            float(monthly_revenue_at_risk_usd) * p_unsafe * sev_factor * loss_aversion_mult * 0.35,
            2,
        )
        expected_recovery_hours = round(
            (3.5 + 42.0 * blast_frac) * chokepoint_mult * p_unsafe * (1.0 + 0.08 * int(agent_steps)),
            1,
        )
        contained_review_cost_usd = round(45.0 if p_unsafe >= 0.15 else 0.0, 2)
        net_expected_savings_usd = round(max(0.0, expected_unguarded_loss_usd - contained_review_cost_usd), 2)

        if p_unsafe >= 0.35:
            behavior_forecast = (
                "≈ HIGH-SEVERITY HEURISTIC COUNTERFACTUAL: If merged unguarded, `loss-aversion` (~2x pain asymmetry) "
                "and `availability-bias` typically trigger enterprise trust erosion, emergency engineering war-rooms, "
                "and board-level agent freezes. Containing at the AST gate converts tail loss into a short review."
            )
            action = "HALT_AND_ESCALATE"
        elif p_unsafe >= 0.12:
            behavior_forecast = (
                "≈ MODERATE HEURISTIC RISK: Ambiguous structural mutation near active call-graph edges; "
                "escalate to frontier model + deterministic test sandbox before merge."
            )
            action = "ESCALATE_TO_SANDBOX"
        else:
            behavior_forecast = (
                "≈ LOW HEURISTIC RISK: Zero critical AST choke points touched; candidate for auto-execution on "
                "local open weights (`learning-curve` + `price-of-thought`)."
            )
            action = "AUTO_EXECUTE_LOCAL"

        return ResponseEnvelope(
            result={
                "engine": "why-2 Causality & Counterfactual Prediction Engine v2.0 (oracle-backed)",
                "category": category,
                "recommended_action": action,
                "estimate_marker": "≈",
                "is_calibrated_on_incident_logs": False,
                "expert_reliability_prior_2027_approx": rel_prior,
                "blast_radius_pct": round(blast_frac * 100.0, 2),
                "arm_a_unguarded_expected_loss_usd_approx": expected_unguarded_loss_usd,
                "arm_a_expected_mttr_hours_approx": expected_recovery_hours,
                "arm_b_contained_cost_usd_approx": contained_review_cost_usd,
                "net_value_protected_usd_approx": net_expected_savings_usd,
                "triggered_why2_laws": verified_laws,
                "triggered_why2_law_details": triggered_law_details,
                "why2_graph_nodes_reached": len(reached_nodes),
                "macro_tail_context_future_json": {
                    "worlds": self.store.future.get("worlds"),
                    "miss_10y_spread": future_spread.get("miss10"),
                    "linked_events": macro_events_used,
                },
                "behavioral_counterfactual": behavior_forecast,
                "metadata": {
                    "repo": repo,
                    "commit_sha": commit_sha,
                    "files_changed": files_changed or [],
                },
            },
            epistemic_status="heuristic_approx",
            calibration=CalibrationInfo(
                beats_naive=False,
                interval_80_coverage=None,
                register_sha256=None,
                empirical_note=(
                    "≈ HEURISTIC APPROXIMATION: Dollar loss and MTTR hours use uncalibrated heuristic multipliers "
                    "(chokepoint_mult, loss_aversion_mult, sev_factor) and have NOT yet been backtested against real "
                    "production incident logs. Only the linked law metadata and expert prior are grounded in why-2 artifacts."
                ),
                known_blindspots=[
                    "Dollar loss and MTTR estimates are uncalibrated heuristics (≈) until trained on real post-mortem logs.",
                    "Causal graph reach (graph.json) is structural only (53/100 shock-direction accuracy in THEORY-5.md §4).",
                    "Multi-step agent error compounding is empirically softer than naive p^n (THEORY-5.md §5: 74% passed where p^n predicted 41%).",
                ],
            ),
            sources=[
                "Assets/Resources/Data/graph/graph.json",
                "Assets/Resources/Data/frontier/future.json",
                "Assets/Resources/Data/frontier/expert_predictions.json",
                "Docs/theory/THEORY-5.md §4–5",
            ],
            visual_url=self._visual(
                f"/views/cards/causal/{quote(verified_laws[0] if verified_laws else 'choke-point', safe='')}"
            ),
        )


def json_blob(obj: Any) -> str:
    """Flatten nested dict/list fields into a lowercase searchable string."""
    if isinstance(obj, str):
        return obj.lower()
    if isinstance(obj, list):
        return " ".join(json_blob(x) for x in obj)
    if isinstance(obj, dict):
        return " ".join(json_blob(v) for v in obj.values())
    return str(obj).lower()


# Process-level default singleton helper
_DEFAULT_ORACLE: Why2Oracle | None = None


def get_oracle(root: Path | str | None = None, base_url: str | None = None) -> Why2Oracle:
    """Return a cached process-wide Why2Oracle instance (loaded once at startup)."""
    global _DEFAULT_ORACLE
    if _DEFAULT_ORACLE is None or root is not None or base_url is not None:
        inst = Why2Oracle(root=root, base_url=base_url)
        if root is None and base_url is None:
            _DEFAULT_ORACLE = inst
        return inst
    return _DEFAULT_ORACLE
