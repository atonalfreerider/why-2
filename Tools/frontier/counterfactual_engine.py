#!/usr/bin/env python3
"""why-2 Causality, Behavior & Economic Counterfactual Prediction Engine.

Delegates empirical graph traversal, macro tail-risk priors (`future.json`),
and 2026-2029 Expert Prediction priors (`expert_predictions.json`) to the
canonical `Tools/oracle` engine.

Epistemic honesty notice:
  - The code-mutation dollar-loss and MTTR estimator uses heuristic multipliers
    and is explicitly tagged `epistemic_status: "heuristic_approx"` (`≈`) until
    empirically calibrated on real incident logs.
  - Causal graph traversal (`graph.json`) documents structural dependency
    ("cannot do without"), NOT directional shock prediction (53/100 on 71 past
    shocks in Docs/theory/THEORY-5.md §4).
  - For calibrated, backtested, or SHA-256-locked forecasts, call the atomic
    `Tools/oracle` queries (`forecast_series`, `evaluate_law`, `entity_outlook`,
    `supply_halt_impact`, `upcoming_catalysts`, `track_record`).

Usage:
    python3 Tools/frontier/counterfactual_engine.py --demo
    python3 Tools/frontier/counterfactual_engine.py --shock-json payload.json
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[2]
if str(ROOT) not in sys.path:
    sys.path.insert(0, str(ROOT))

from Tools.oracle import Why2Oracle  # noqa: E402


class Why2PredictionEngine:
    """Thin oracle-backed facade exposing counterfactual evaluations with epistemic honesty."""

    def __init__(self, why2_root: Path | str = ROOT, oracle: Why2Oracle | None = None):
        self.root = Path(why2_root).resolve()
        self.oracle = oracle if oracle is not None else Why2Oracle(root=self.root)
        # Keep backwards-compatible read-only handles onto the loaded store
        self.graph = self.oracle.store.graph
        self.future = self.oracle.store.future
        self.expert = self.oracle.store.expert
        self.nodes = self.oracle.store.graph_nodes
        self.expert_by_id = self.oracle.store.expert_by_id

    def causal_downstream(self, seed_laws: list[str], max_depth: int = 3) -> dict[str, Any]:
        """Delegate directed downstream reach across `graph.json` to `Tools/oracle`.

        Includes typed edges and the explicit 53/100 shock-direction caveat from THEORY-5.md §4.
        """
        verified = [lid for lid in seed_laws if lid in self.nodes]
        combined_nodes: dict[str, dict[str, Any]] = {}
        combined_edges: list[dict[str, Any]] = []
        seen_edges: set[tuple[str, str, str]] = set()

        for lid in verified:
            env = self.oracle.causal_dependencies(lid, depth=max_depth, direction="downstream")
            combined_nodes.setdefault(
                lid,
                {
                    "id": lid,
                    "name": self.nodes[lid].get("name", lid),
                    "kind": self.nodes[lid].get("kind", ""),
                    "hop": 0,
                },
            )
            for nd in env.result["downstream_nodes"]:
                prev = combined_nodes.get(nd["id"])
                if prev is None or nd["hop"] < prev["hop"]:
                    combined_nodes[nd["id"]] = {
                        "id": nd["id"],
                        "name": nd["name"],
                        "kind": nd["kind"],
                        "hop": nd["hop"],
                    }
            for e in env.result["downstream_edges"]:
                ek = (e["from"], e["to"], e["kind"])
                if ek not in seen_edges:
                    seen_edges.add(ek)
                    combined_edges.append(e)

        ordered = sorted(combined_nodes.values(), key=lambda x: (x["hop"], x["id"]))
        return {
            "seed_laws_verified": verified,
            "downstream_nodes_reached": len(ordered),
            "sample_downstream": ordered[:12],
            "sample_typed_edges": combined_edges[:20],
            "epistemic_status": "structural_only",
            "beats_naive": False,
            "shock_direction_disclaimer": (
                "Structural mechanism only: graph link traversal predicted shock direction only 53/100 "
                "on 71 past shocks (Docs/theory/THEORY-5.md §4)."
            ),
        }

    def evaluate_code_mutation_counterfactual(
        self,
        *,
        category: str,
        blast_radius_nodes: int,
        total_repo_nodes: int,
        touches_critical_chokepoint: bool,
        p_safe: float,
        agent_steps: int = 8,
        monthly_revenue_at_risk_usd: float = 250_000.0,
    ) -> dict[str, Any]:
        """Run Arm A (unguarded) vs Arm B (contained) via `Tools/oracle`, tagged `heuristic_approx`."""
        env = self.oracle.evaluate_code_mutation_gate(
            category=category,
            blast_radius_nodes=blast_radius_nodes,
            total_repo_nodes=total_repo_nodes,
            touches_critical_chokepoint=touches_critical_chokepoint,
            p_safe=p_safe,
            agent_steps=agent_steps,
            monthly_revenue_at_risk_usd=monthly_revenue_at_risk_usd,
        )
        res = env.result
        # Return both the canonical standard envelope metadata and backwards-compatible flat fields
        return {
            "engine": res["engine"],
            "epistemic_status": env.epistemic_status,
            "estimate_marker": res["estimate_marker"],
            "is_calibrated_on_incident_logs": res["is_calibrated_on_incident_logs"],
            "category": res["category"],
            "recommended_action": res["recommended_action"],
            "expert_reliability_prior_2027": res["expert_reliability_prior_2027_approx"],
            "blast_radius_pct": res["blast_radius_pct"],
            "arm_a_unguarded_expected_loss_usd": res["arm_a_unguarded_expected_loss_usd_approx"],
            "arm_a_expected_mttr_hours": res["arm_a_expected_mttr_hours_approx"],
            "arm_b_contained_cost_usd": res["arm_b_contained_cost_usd_approx"],
            "net_value_protected_usd": res["net_value_protected_usd_approx"],
            "triggered_why2_laws": res["triggered_why2_laws"],
            "triggered_why2_law_details": res["triggered_why2_law_details"],
            "why2_graph_nodes_reached": res["why2_graph_nodes_reached"],
            "macro_tail_context_future_json": res["macro_tail_context_future_json"],
            "behavioral_counterfactual": res["behavioral_counterfactual"],
            "calibration": env.calibration.model_dump(),
            "sources": env.sources,
            "visual_url": env.visual_url,
        }


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--demo", action="store_true", help="Run a demonstration counterfactual check")
    ap.add_argument("--shock-json", help="Evaluate a JSON shock payload")
    args = ap.parse_args()

    eng = Why2PredictionEngine()
    if args.shock_json:
        payload = json.loads(Path(args.shock_json).read_text(encoding="utf-8"))
        res = eng.evaluate_code_mutation_counterfactual(**payload)
        print(json.dumps(res, indent=2))
        return

    res = eng.evaluate_code_mutation_counterfactual(
        category="auth_bypass",
        blast_radius_nodes=42,
        total_repo_nodes=670,
        touches_critical_chokepoint=True,
        p_safe=0.06,
    )
    print(json.dumps(res, indent=2))


if __name__ == "__main__":
    main()
