"""Unified CLI for the why-2 Probabilistic Cause-Effect Oracle.

Commands:
  why-oracle serve           Run FastAPI REST + Discovery + Streamable HTTP MCP server
  why-oracle mcp             Run standalone MCP v2 server (stdio or streamable-http)
  why-oracle check-locks     Verify all 7 SHA-256 LOCK manifests and print JSON report
  why-oracle settle          Run automated settlement check across all locked registers
  why-oracle bundle          Stage a lightweight zero-Unity runtime bundle
  why-oracle export-surface  Write static /llms.txt, /llms-full.txt, agent.json, openapi.json
  why-oracle export-datasets Write HuggingFace / GitHub Releases dataset snapshots
"""
from __future__ import annotations

import argparse
import json
import os
import sys
from pathlib import Path

from .engine import Why2Oracle


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(prog="why-oracle", description="why-2 Probabilistic Cause-Effect Oracle CLI")
    sub = ap.add_subparsers(dest="command", required=True)

    p_serve = sub.add_parser("serve", help="Run FastAPI REST + Discovery + Streamable HTTP MCP server")
    p_serve.add_argument("--host", default=os.environ.get("WHY_ORACLE_HOST", "0.0.0.0"))
    p_serve.add_argument("--port", type=int, default=int(os.environ.get("WHY_ORACLE_PORT", "8000")))
    p_serve.add_argument("--base-url", default=os.environ.get("WHY_ORACLE_BASE_URL", "http://localhost:8000"))

    p_mcp = sub.add_parser("mcp", help="Run standalone MCP v2 server")
    p_mcp.add_argument("--transport", choices=("stdio", "streamable-http"), default="stdio")
    p_mcp.add_argument("--host", default="0.0.0.0")
    p_mcp.add_argument("--port", type=int, default=8001)
    p_mcp.add_argument("--base-url", default=os.environ.get("WHY_ORACLE_BASE_URL", "http://localhost:8000"))

    sub.add_parser("check-locks", help="Cryptographically verify all 7 SHA-256 LOCK manifests")

    p_settle = sub.add_parser("settle", help="Run automated due-settlement check across all locked registers")
    p_settle.add_argument("--year", default="2027", help="Target settlement year for today/settle.py --due")
    p_settle.add_argument("--write-report", help="Optional path prefix to write JSON + Markdown report")

    p_bundle = sub.add_parser("bundle", help="Stage a lightweight zero-Unity runtime bundle")
    p_bundle.add_argument("--out", required=True, help="Output directory for runtime bundle")
    p_bundle.add_argument("--no-views", action="store_true", help="Exclude Docs/theory static HTML views")

    p_surf = sub.add_parser("export-surface", help="Export static llms.txt, agent.json, and openapi.json")
    p_surf.add_argument("--out", required=True, help="Output directory")
    p_surf.add_argument("--base-url", default="https://oracle.why2.dev")

    p_ds = sub.add_parser("export-datasets", help="Export HuggingFace / GitHub Releases dataset snapshots")
    p_ds.add_argument("--out", required=True, help="Output directory")

    p_mkt = sub.add_parser("sync-markets", help="Pull live Kalshi & Polymarket contracts and compute cognitive-bias debiasing")
    p_mkt.add_argument("--limit", type=int, default=20, help="Contracts per venue")
    p_mkt.add_argument("--out", help="Optional JSON file to export the synced snapshot & bias summary")
    p_mkt.add_argument("--no-persist", action="store_true", help="Do not update Tools/oracle/data/market_snapshots.json")

    p_bench = sub.add_parser("benchmark", help="Run unified 6-suite predictive benchmark (Kalshi/Polymarket OOS replay + technical suites)")
    p_bench.add_argument("--offline", action="store_true", help="Skip live Polymarket/Kalshi replay network calls")
    p_bench.add_argument("--max-pm", type=int, default=120, help="Max resolved Polymarket contracts to sample")
    p_bench.add_argument("--max-kalshi", type=int, default=40, help="Max resolved Kalshi contracts to sample")
    p_bench.add_argument("--no-persist", action="store_true", help="Do not write Tools/oracle/data/benchmark_report.json")
    p_bench.add_argument("--out", help="Optional extra JSON output file")

    args = ap.parse_args(argv)

    if args.command == "serve":
        import uvicorn
        from .api import create_app

        oracle = Why2Oracle(base_url=args.base_url)
        uvicorn.run(create_app(oracle=oracle), host=args.host, port=args.port)
        return 0

    if args.command == "mcp":
        from .mcp_server import build_streamable_http_app, create_mcp_server

        oracle = Why2Oracle(base_url=args.base_url)
        mcp_srv = create_mcp_server(oracle)
        if args.transport == "stdio":
            mcp_srv.run(transport="stdio")
        else:
            import uvicorn

            uvicorn.run(
                build_streamable_http_app(mcp_srv, streamable_http_path="/mcp", stateless=True),
                host=args.host,
                port=args.port,
            )
        return 0

    if args.command == "check-locks":
        oracle = Why2Oracle()
        tr = oracle.track_record(reverify_locks=True).result["cryptographic_integrity"]
        print(json.dumps(tr, indent=2))
        return 0 if tr["all_locks_verified"] else 1

    if args.command == "settle":
        from .settlement_runner import run_settlement_audit

        report = run_settlement_audit(
            target_year=args.year,
            write_prefix=Path(args.write_report) if args.write_report else None,
        )
        print(json.dumps(report, indent=2))
        return 0 if report["all_locks_verified"] else 1

    if args.command == "bundle":
        from .bundle import stage_runtime_bundle

        repo_root = Path(__file__).resolve().parents[2]
        info = stage_runtime_bundle(repo_root, Path(args.out), include_views=not args.no_views)
        print(json.dumps(info, indent=2))
        return 0

    if args.command == "export-surface":
        from .bundle import export_static_surface

        oracle = Why2Oracle(base_url=args.base_url)
        print(json.dumps(export_static_surface(oracle, Path(args.out)), indent=2))
        return 0

    if args.command == "export-datasets":
        from .bundle import export_hf_datasets

        oracle = Why2Oracle()
        print(json.dumps(export_hf_datasets(oracle, Path(args.out)), indent=2))
        return 0

    if args.command == "sync-markets":
        from .markets import PredictionMarketBiasEngine

        oracle = Why2Oracle()
        engine = PredictionMarketBiasEngine(oracle=oracle)
        sync_info = engine.sync_live_markets(limit_per_venue=args.limit, persist=not args.no_persist)
        listing = engine.list_markets(limit=args.limit * 2).model_dump()
        payload = {"sync": sync_info, "markets": listing}
        if args.out:
            out_p = Path(args.out)
            out_p.parent.mkdir(parents=True, exist_ok=True)
            out_p.write_text(json.dumps(payload, indent=2, ensure_ascii=False), encoding="utf-8")
        print(json.dumps(sync_info, indent=2))
        return 0

    if args.command == "benchmark":
        from .benchmark import BenchmarkEngine

        oracle = Why2Oracle()
        bench = BenchmarkEngine(oracle=oracle)
        report = bench.run_benchmark(
            include_live_markets=not args.offline,
            max_polymarket_contracts=args.max_pm,
            max_kalshi_contracts=args.max_kalshi,
            persist=not args.no_persist,
        )
        if args.out:
            out_p = Path(args.out)
            out_p.parent.mkdir(parents=True, exist_ok=True)
            out_p.write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
        summary = {
            "generated_at_utc": report["generated_at_utc"],
            "report_sha256": report["report_sha256"],
            "markets_overall": report["suites"]["1_prediction_markets_oos_replay"]["overall_multi_horizon"],
            "markets_cluster_ci": report["suites"]["1_prediction_markets_oos_replay"]["contract_clustered_inference"],
            "markets_independent": report["suites"]["1_prediction_markets_oos_replay"]["independent_single_horizon_primary"],
            "clocks": report["suites"]["2_historical_empirical_clocks"],
            "ceo_promises": report["suites"]["5_ceo_promises_and_forecasters"]["ceo_promise_keep_rates_by_sector"],
        }
        print(json.dumps(summary, indent=2))
        return 0

    return 1


if __name__ == "__main__":
    sys.exit(main())
