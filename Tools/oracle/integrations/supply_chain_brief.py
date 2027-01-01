#!/usr/bin/env python3
"""Market Validation Integration #3: Supply-Chain Halt Counterfactual + Executive Visual Brief.

Simulates a regional or critical-supplier halt (e.g. Taiwan / TSMC) optionally
augmented with a Pro-tier enterprise custom supply-chain overlay, joins the
exposure list with locked entity outlooks and upcoming regulatory catalysts, and
renders a self-contained zero-JS Executive Visual Brief HTML file for C-suite
or risk-committee approval.

Enforces STOPS.md honesty: highlights BOTH the 18/21 directional harm-vs-no-harm
signal AND the 4.7-pt magnitude tie against naive cost-share (`≈` qualitative bands).
"""
from __future__ import annotations

import argparse
import html
import json
import sys
from pathlib import Path
from typing import Any

from ..cards import render_supply_halt_card
from ..engine import Why2Oracle, get_oracle

SAMPLE_ENTERPRISE_OVERLAY: dict[str, Any] = {
    "nodes": [
        {
            "id": "acme-ai-inference",
            "name": "Acme Corp AI Inference Fleet",
            "kind": "company",
            "zone": "USA",
            "level": 11.0,
            "usd": 1.2,
            "stays": 0.65,
        },
        {
            "id": "acme-enterprise-saas",
            "name": "Acme Corp Core SaaS Platform",
            "kind": "company",
            "zone": "USA",
            "level": 12.0,
            "usd": 2.8,
            "stays": 1.9,
        },
    ],
    "links": [
        {
            "from": "nvidia",
            "to": "acme-ai-inference",
            "need": 0.85,
            "months": 18.0,
            "stock": 4.0,
            "ofSeller": 0.002,
            "ofBuyer": 0.35,
            "what": "GPU accelerators for inference fleet",
        },
        {
            "from": "acme-ai-inference",
            "to": "acme-enterprise-saas",
            "need": 0.55,
            "months": 9.0,
            "stock": 0.5,
            "ofSeller": 0.90,
            "ofBuyer": 0.25,
            "what": "Hosted inference backend for enterprise workflows",
        },
    ],
}


def run_supply_chain_executive_brief(
    node_or_region: str = "Taiwan",
    duration_months: int = 24,
    custom_graph: dict[str, Any] | None = None,
    write_html_path: Path | None = None,
    oracle: Why2Oracle | None = None,
) -> dict[str, Any]:
    """Generate a complete supply-chain halt counterfactual + executive visual HTML brief."""
    eng = oracle if oracle is not None else get_oracle()
    halt_env = eng.supply_halt_impact(
        node_or_region=node_or_region,
        duration_months=duration_months,
        custom_graph=custom_graph,
    )

    # Pull entity outlooks for the top exposed firms that exist in today.json
    exposed_entity_outlooks = []
    seen: set[str] = set()
    for node in halt_env.result.get("most_affected", [])[:15]:
        nid = node["id"]
        if nid in seen:
            continue
        if nid.lower() in eng.store.today_firms:
            seen.add(nid.lower())
            ent = eng.entity_outlook(nid)
            exposed_entity_outlooks.append(
                {
                    "entity_id": ent.result["entity_id"],
                    "name": ent.result["name"],
                    "peak_output_fall_approx_pct": node["peak_output_fall_approx_pct"],
                    "peak_severity_band": node["peak_severity_band"],
                    "firm_financial_outlook": ent.result.get("firm_financial_outlook"),
                    "visual_url": ent.visual_url,
                }
            )
        if len(exposed_entity_outlooks) >= 5:
            break

    # Pull upcoming trade/chip/China/Taiwan regulatory catalysts
    catalysts_env = eng.upcoming_catalysts(start_date="2027-01-01", end_date="2027-06-30", domain="China")

    # Render standalone zero-JS executive HTML brief
    base_card = render_supply_halt_card(halt_env, eng.base_url)
    extra_rows = "".join(
        f"<tr><td><strong>{html.escape(e['name'])}</strong></td>"
        f"<td>≈ {html.escape(str(e['peak_output_fall_approx_pct']))}% ({html.escape(e['peak_severity_band'])})</td>"
        f"<td><a href=\"{html.escape(e['visual_url'])}\">Entity Outlook Card</a></td></tr>"
        for e in exposed_entity_outlooks
    )
    # Extract custom overlay node impacts if provided (never clipped by global top_n)
    custom_node_ids = {str(n["id"]) for n in (custom_graph or {}).get("nodes", [])}
    custom_impacts = list(halt_env.result.get("custom_node_impacts") or [])
    if custom_node_ids and not custom_impacts:
        custom_impacts = [
            n for n in halt_env.result.get("most_affected", []) if n["id"] in custom_node_ids
        ]

    custom_rows = "".join(
        f"<tr><td><strong>{html.escape(c['name'])}</strong> ({html.escape(c['id'])})</td>"
        f"<td>≈ {html.escape(str(c['peak_output_fall_approx_pct']))}% ({html.escape(c['peak_severity_band'])})</td>"
        f"<td>{html.escape(str(c['channel']))} (onset ≈ {html.escape(str(c['onset_month_approx']))} mo)</td></tr>"
        for c in custom_impacts
    )
    custom_appendix = (
        '<section class="card"><h2>Private Enterprise Supply-Chain Overlay Impact</h2>'
        f'<table><tr><th>Enterprise Node</th><th>Simulated Exposure (≈)</th><th>Channel / Onset</th></tr>{custom_rows}</table>'
        "</section>"
        if custom_rows
        else ""
    )

    exec_appendix = (
        custom_appendix
        + (
            '<section class="card"><h2>Exposed Flagship Firms (Cross-Linked Outlooks)</h2>'
            f'<table><tr><th>Firm</th><th>Simulated Exposure (≈)</th><th>Briefing Link</th></tr>{extra_rows}</table>'
            "</section>"
            if extra_rows
            else ""
        )
    )
    html_doc = base_card.replace("<footer>", f"{exec_appendix}\n  <footer>")

    if write_html_path is not None:
        out_p = Path(write_html_path)
        out_p.parent.mkdir(parents=True, exist_ok=True)
        out_p.write_text(html_doc, encoding="utf-8")

    return {
        "workflow": "supply_chain_executive_brief",
        "target": node_or_region,
        "duration_months": duration_months,
        "custom_overlay_applied": bool(custom_graph),
        "custom_node_impacts": custom_impacts,
        "halt_envelope": halt_env.model_dump(),
        "exposed_entity_outlooks": exposed_entity_outlooks,
        "related_catalysts_count": catalysts_env.result["matched_count"],
        "related_catalysts_sample": catalysts_env.result["events"][:5],
        "executive_html_bytes": len(html_doc.encode("utf-8")),
        "executive_html_path": str(write_html_path) if write_html_path else None,
        "executive_html": html_doc,
    }


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description="Generate supply-chain halt counterfactual + executive HTML brief")
    ap.add_argument("--target", default="Taiwan", help="Node ID or region (e.g. Taiwan, tsmc, asml, oil, hormuz)")
    ap.add_argument("--months", type=int, default=24)
    ap.add_argument("--with-sample-overlay", action="store_true", help="Attach sample enterprise custom supply graph")
    ap.add_argument("--html-out", help="Write self-contained executive HTML brief to this path")
    args = ap.parse_args(argv)

    brief = run_supply_chain_executive_brief(
        node_or_region=args.target,
        duration_months=args.months,
        custom_graph=SAMPLE_ENTERPRISE_OVERLAY if args.with_sample_overlay else None,
        write_html_path=Path(args.html_out) if args.html_out else None,
    )
    printable = {k: v for k, v in brief.items() if k != "executive_html"}
    print(json.dumps(printable, indent=2, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())
