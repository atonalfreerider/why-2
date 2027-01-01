"""Pure-NumPy supply-chain halt simulator matching ChainShock.cs & Tools/frontier/build_chain.py.

Implements the exact time-stepped shortage propagation, inventory buffer draw-down,
substitution ramp, and upstream demand-loss feedback of `why-2`'s Tree model, plus
optional private-graph node/link overlays for custom enterprise counterfactuals.

Epistemic honesty (see Tools/frontier/predict/stops/STOPS.md):
  - Directional harm vs. no-harm: 18/21 historical stops right (17/21 with plain values),
    vs. 15/21 for naive cost-share and 13/21 for always-harm.
  - Magnitude: median miss 4.7 percentage points, tying the naive cost-share rule (4.7 pts;
    with plain values 6.3 vs 5.2). Magnitudes MUST therefore be presented as qualitative
    bands or approximate (`≈`) figures rather than calibrated point forecasts.
"""
from __future__ import annotations

import math
from typing import Any

import numpy as np

MONTHS_DEFAULT = 36


def qualitative_band(loss_frac: float) -> str:
    """Convert a fractional output fall [0, 1] into STOPS.md-compliant qualitative severity."""
    if loss_frac < 0.02:
        return "negligible"
    if loss_frac < 0.15:
        return "a little"
    if loss_frac < 0.35:
        return "noticeable"
    if loss_frac < 0.65:
        return "about half"
    return "nearly all"


class ChainShockSimulator:
    """Exact port of `Shock` in Tools/frontier/build_chain.py (and ChainShock.cs)."""

    DAYS = 12
    PER = 2
    FALLS = 4.0
    RISES = 0.1
    FEELS = 0.03
    SPREAD = 0.5
    BUILT = 120.0
    WORN = 60.0
    SEEKS = 24.0
    FINDS = 0.5
    HALLS = 10.0
    SHOWS = 0.93

    BUILDS = frozenset(
        "steel cement copper aluminium glass timber transformers gas-turbines cooling-and-power-gear".split()
    )
    STANDS = frozenset(
        "data-centres grid electricity telecoms water ports roads railways sun-and-wind".split()
    )
    COMPUTERS = frozenset(
        "nvidia amd broadcom huawei intel tsmc samsung sk-hynix micron cxmt memory servers dell foxconn".split()
    )

    def __init__(self, rows: list[dict[str, Any]], links: list[dict[str, Any]], months: int = MONTHS_DEFAULT):
        self.rows = rows
        self.ids = [r["id"] for r in rows]
        self.id_to_idx = {rid: idx for idx, rid in enumerate(self.ids)}
        self.n = len(rows)
        self.months_horizon = max(1, min(36, int(months)))

        self.a = np.array([int(l["from"]) for l in links], dtype=int) if links else np.zeros(0, dtype=int)
        self.b = np.array([int(l["to"]) for l in links], dtype=int) if links else np.zeros(0, dtype=int)
        level = np.array([float(r.get("level", 1.0)) for r in rows], dtype=float)

        halls = {
            int(l["to"])
            for l in links
            if not l.get("daily")
            and 0 <= int(l["from"]) < self.n
            and self.ids[int(l["from"])] == "data-centres"
            and float(l.get("need", 0.0)) >= 0.9
        }
        carried = [
            1.0
            if r.get("kind") in ("company", "place")
            else 0.9
            - 0.7
            * min(
                1.0,
                max(
                    0.0,
                    math.log10(max(1.0, float(r.get("usd", 0.0)) if float(r.get("usd", 0.0)) > 0 else 1000.0)) / 3.5,
                ),
            )
            for r in rows
        ]

        m = len(links)
        self.need = np.zeros(m, dtype=float)
        self.lasts = np.zeros(m, dtype=float)
        self.wears = np.zeros(m, dtype=bool)
        self.apart = np.zeros(m, dtype=bool)

        for i, l in enumerate(links):
            fi, ti = int(l["from"]), int(l["to"])
            f, t = self.ids[fi], self.ids[ti]
            rivals = level[fi] >= self.HALLS and fi in halls and ti in halls
            self.apart[i] = f == "foxconn" and t == "apple"
            self.need[i] = 0.0 if rivals else float(l.get("need", 0.0))
            stock = float(l.get("stock", 0.0))
            if f in self.COMPUTERS and level[ti] >= self.HALLS:
                self.lasts[i] = self.WORN
                self.wears[i] = True
            elif f in self.BUILDS and t in self.STANDS:
                self.lasts[i] = max(self.BUILT, stock)
            else:
                self.lasts[i] = max(0.0, stock)

        self.months = np.maximum(0.5, np.array([float(l.get("months", 12.0)) for l in links], dtype=float)) if m else np.zeros(0)
        self.most = np.array([carried[i] for i in self.a], dtype=float) if m else np.zeros(0)
        self.group = np.array([int(l.get("group", i)) for i, l in enumerate(links)], dtype=int) if m else np.zeros(0, dtype=int)
        self.groups = int(self.group.max()) + 1 if m else 0
        self.of = np.zeros(self.groups, dtype=int)
        if m:
            self.of[self.group] = self.b
        self.share = np.array([0.0 if l.get("daily") else max(0.0, float(l.get("ofSeller", 0.0))) for l in links], dtype=float) if m else np.zeros(0)
        self.known = np.bincount(self.a, weights=self.share, minlength=self.n) if m else np.zeros(self.n)
        self.leaf = np.array(
            [
                max(0.0, float(r["stays"]) if float(r.get("stays", -1.0)) >= 0 else 0.4 * float(r.get("usd", 0.0)))
                if float(r.get("usd", 0.0)) > 0
                else 0.0
                for r in rows
            ],
            dtype=float,
        )
        self.when = [i / self.DAYS for i in range(self.DAYS + 1)] + [
            1.0 + i / self.PER for i in range(1, (self.months_horizon - 1) * self.PER + 1)
        ]

    @classmethod
    def from_chain_json(cls, chain_data: dict[str, Any], months: int = MONTHS_DEFAULT) -> "ChainShockSimulator":
        rows = list(chain_data["nodes"])
        links = list(chain_data.get("links", [])) + [
            dict(l, daily=True) for l in chain_data.get("everyday", [])
        ]
        return cls(rows, links, months=months)

    def with_custom_overlay(
        self,
        chain_data: dict[str, Any],
        custom_graph: dict[str, Any],
        months: int = MONTHS_DEFAULT,
    ) -> "ChainShockSimulator":
        """Merge a Pro-tier private supply-chain graph overlay onto chain.json."""
        rows = [dict(r) for r in chain_data["nodes"]]
        id_to_idx = {r["id"]: i for i, r in enumerate(rows)}
        links = [dict(l) for l in chain_data.get("links", [])] + [
            dict(l, daily=True) for l in chain_data.get("everyday", [])
        ]
        next_group = (max((int(l.get("group", 0)) for l in links), default=0)) + 1

        for node in custom_graph.get("nodes", []):
            nid = str(node["id"])
            if nid in id_to_idx:
                rows[id_to_idx[nid]].update(node)
            else:
                idx = len(rows)
                id_to_idx[nid] = idx
                rows.append(
                    {
                        "id": nid,
                        "name": str(node.get("name", nid)),
                        "kind": str(node.get("kind", "company")),
                        "zone": str(node.get("zone", "custom")),
                        "level": float(node.get("level", 6.0)),
                        "usd": float(node.get("usd", 1.0)),
                        "stays": float(node.get("stays", 0.4 * float(node.get("usd", 1.0)))),
                        "gate": float(node.get("gate", 0.0)),
                        "loss": 0.0,
                    }
                )

        for link in custom_graph.get("links", []):
            src = link["from"]
            dst = link["to"]
            fi = src if isinstance(src, int) else id_to_idx.get(str(src))
            ti = dst if isinstance(dst, int) else id_to_idx.get(str(dst))
            if fi is None or ti is None:
                continue
            links.append(
                {
                    "from": fi,
                    "to": ti,
                    "need": float(link.get("need", 0.8)),
                    "months": float(link.get("months", 12.0)),
                    "stock": float(link.get("stock", 1.0)),
                    "ofSeller": float(link.get("ofSeller", 0.1)),
                    "ofBuyer": float(link.get("ofBuyer", 0.1)),
                    "group": int(link.get("group", next_group)),
                    "what": str(link.get("what", "custom supply dependency")),
                    "daily": bool(link.get("daily", False)),
                }
            )
            next_group += 1

        return ChainShockSimulator(rows, links, months=months)

    def run(self, stopped_indices: list[int], duration_months: int | None = None) -> tuple[np.ndarray, np.ndarray, list[float]]:
        """Run shortage propagation and return (made, paid, months_axis)."""
        if duration_months is not None and duration_months < self.months_horizon:
            when = [t for t in self.when if t <= float(duration_months) + 1e-9]
        else:
            when = self.when

        steps, n, m = len(when), self.n, len(self.a)
        made = np.ones((steps, n), dtype=float)
        paid = np.ones((steps, n), dtype=float)
        gone = np.zeros(n, dtype=float)
        for idx in stopped_indices:
            if 0 <= idx < n:
                gone[idx] = 1.0

        need = np.where(self.apart & (gone[self.a] <= 0), 0.0, self.need) if m else np.zeros(0)
        used = np.zeros(m, dtype=float)
        since = np.full(m, np.nan, dtype=float)
        fell = np.full(n, np.nan, dtype=float)

        for k, t in enumerate(when):
            dt = t - when[max(0, k - 1)]
            was = made[max(0, k - 1)]
            if m:
                gap = (1.0 - was[self.a]) if k else gone[self.a]
                feels = (gap >= self.FEELS) & (need > 0)
                since = np.where(feels & np.isnan(since), t, since)
                used += np.where(feels, gap * dt, 0.0)
                whole = np.where(self.lasts > 0, self.lasts, 1.0)
                felt = np.where(
                    self.lasts <= 0,
                    1.0,
                    np.where(self.wears, used / whole, (used / whole - 1.0) / self.SPREAD),
                )
                carried = self.most * (1.0 - 0.5 ** ((t - np.where(np.isnan(since), t, since)) / self.months))
                lack = np.where(feels, need * gap * np.clip(felt, 0.0, 1.0) * (1.0 - carried), 0.0)
                can = np.ones(n, dtype=float)
                np.minimum.at(
                    can,
                    self.of,
                    1.0 - np.minimum(1.0, np.bincount(self.group, weights=lack, minlength=self.groups)),
                )
            else:
                can = np.ones(n, dtype=float)

            can = np.minimum(can, 1.0 - gone)
            if k:
                can = np.where(
                    can < was,
                    np.maximum(can, was - self.FALLS * dt),
                    np.minimum(can, was + self.RISES * dt),
                )
            made[k] = can
            fell = np.where((can < self.SHOWS) & np.isnan(fell), t, fell)
            if m:
                bad = 1.0 - can[self.b]
                other = np.where(
                    np.isnan(fell[self.b]),
                    1.0,
                    1.0 - self.FINDS * (1.0 - 0.5 ** ((t - np.where(np.isnan(fell[self.b]), t, fell[self.b])) / self.SEEKS)),
                )
                lost = np.bincount(self.a, weights=self.share * np.maximum(0.0, bad) * other, minlength=n)
                paid[k] = np.minimum(can, 1.0 - np.where(self.known > 1.0, lost / np.maximum(1e-9, self.known), lost))
            else:
                paid[k] = can

        return made, paid, when

    def summarize(
        self,
        stopped_indices: list[int],
        duration_months: int = MONTHS_DEFAULT,
        top_n: int = 20,
        focus_node_ids: set[str] | None = None,
    ) -> dict[str, Any]:
        """Summarize systemic global leaf-value impact and most-exposed downstream/upstream nodes."""
        made, paid, when = self.run(stopped_indices, duration_months=duration_months)
        effective = np.minimum(made, paid)
        loss_by_step = (1.0 - effective) @ self.leaf
        total_leaf = max(1.0, float(self.leaf.sum()))
        worst_step_idx = int(np.argmax(loss_by_step))
        worst_global_loss_frac = float(loss_by_step[worst_step_idx] / total_leaf)
        worst_month = float(when[worst_step_idx])
        stopped_set = set(stopped_indices)
        focus_set = focus_node_ids or set()

        affected = []
        focus_impacts = []
        for idx, row in enumerate(self.rows):
            if idx in stopped_set:
                continue
            min_made = float(made[:, idx].min())
            min_paid = float(paid[:, idx].min())
            worst_eff = min(min_made, min_paid)
            peak_loss = 1.0 - worst_eff
            is_focus = row["id"] in focus_set
            if peak_loss < 0.02 and not is_focus:
                continue
            first_hit_idx = int(np.argmax((1.0 - effective[:, idx]) >= 0.05))
            onset_month = float(when[first_hit_idx]) if (1.0 - effective[first_hit_idx, idx]) >= 0.05 else float(when[int(np.argmin(effective[:, idx]))])
            end_loss = float(1.0 - effective[-1, idx])
            channel = "supply_shortage" if min_made <= min_paid + 0.01 else "demand_loss"
            entry = {
                "id": row["id"],
                "name": row.get("name", row["id"]),
                "kind": row.get("kind", ""),
                "zone": row.get("zone", ""),
                "harm_detected": peak_loss >= 0.05,
                "channel": channel,
                "onset_month_approx": round(onset_month, 2),
                "peak_output_fall_approx_pct": round(peak_loss * 100.0, 1),
                "peak_severity_band": qualitative_band(peak_loss),
                "residual_fall_at_horizon_approx_pct": round(end_loss * 100.0, 1),
                "node_value_added_usd_bn": round(float(self.leaf[idx]), 2),
                "peak_value_at_risk_approx_usd_bn": round(float(self.leaf[idx] * peak_loss), 2),
            }
            if peak_loss >= 0.02:
                affected.append(entry)
            if is_focus:
                focus_impacts.append(entry)

        affected.sort(key=lambda r: (-r["peak_output_fall_approx_pct"], -r["node_value_added_usd_bn"]))
        focus_impacts.sort(key=lambda r: (-r["peak_output_fall_approx_pct"], -r["node_value_added_usd_bn"]))
        out: dict[str, Any] = {
            "stopped_nodes": [
                {
                    "id": self.rows[i]["id"],
                    "name": self.rows[i].get("name", self.rows[i]["id"]),
                    "kind": self.rows[i].get("kind", ""),
                    "zone": self.rows[i].get("zone", ""),
                    "revenue_usd_bn": self.rows[i].get("usd"),
                    "gate_score": self.rows[i].get("gate"),
                }
                for i in stopped_indices
                if 0 <= i < self.n
            ],
            "horizon_months": duration_months,
            "worst_month_approx": round(worst_month, 2),
            "global_value_added_fall_approx_pct": round(worst_global_loss_frac * 100.0, 3),
            "global_severity_band": qualitative_band(worst_global_loss_frac),
            "affected_node_count": len(affected),
            "harm_detected_count": sum(1 for a in affected if a["harm_detected"]),
            "most_affected": affected[:top_n],
        }
        if focus_set:
            out["custom_node_impacts"] = focus_impacts
        return out
