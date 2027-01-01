"""Zero-Unity standalone bundle builder, static discovery exporter, and HF dataset snapshotter.

Bundles ONLY the ~4-5 MB of required JSON corpora, SHA-256 LOCK manifests,
18 Python era modules (Tools/laws/eras/*.py), and static Docs/theory web views —
excluding all Unity Assets/ scenes, textures, audio, meshes, and editor metadata.
"""
from __future__ import annotations

import hashlib
import json
import shutil
from pathlib import Path
from typing import Any

from .api import create_app
from .discovery import build_agent_card, build_llms_full_txt, build_llms_txt
from .engine import Why2Oracle

# Exact mapping of (repo_relative_path -> bundle_relative_path) for zero-Unity packaging
REQUIRED_DATA_FILES: list[tuple[str, str]] = [
    ("Assets/Resources/Data/graph/graph.json", "data/graph/graph.json"),
    ("Assets/Resources/Data/laws/laws.json", "data/laws/laws.json"),
    ("Assets/Resources/Data/laws/today.json", "data/laws/today.json"),
    ("Assets/Resources/Data/laws/clocks.json", "data/laws/clocks.json"),
    ("Assets/Resources/Data/frontier/months.json", "data/frontier/months.json"),
    ("Assets/Resources/Data/frontier/said.json", "data/frontier/said.json"),
    ("Assets/Resources/Data/frontier/future.json", "data/frontier/future.json"),
    ("Assets/Resources/Data/frontier/chain.json", "data/frontier/chain.json"),
    ("Assets/Resources/Data/frontier/expert_predictions.json", "data/frontier/expert_predictions.json"),
    ("Assets/Resources/Data/frontier/predict.json", "data/frontier/predict.json"),
    ("Assets/Resources/Data/frontier/year.json", "data/frontier/year.json"),
    ("Assets/Resources/Data/frontier/companies.json", "data/frontier/companies.json"),
    ("Tools/laws/results.json", "data/laws/results.json"),
    ("Tools/frontier/predict/register/2026-12.json", "data/register/2026-12.json"),
    ("Tools/frontier/predict/register/2026-12.sha256", "data/register/2026-12.sha256"),
    ("Tools/frontier/predict/stops/stops.json", "data/stops/stops.json"),
    ("Tools/frontier/predict/stops/PLAN.md", "data/stops/PLAN.md"),
    ("Tools/frontier/predict/stops/PLAN.sha256", "data/stops/PLAN.sha256"),
    ("Tools/laws/today/forecasts-2026-12.json", "data/today/forecasts-2026-12.json"),
    ("Tools/laws/now/forecasts-2027-06.json", "data/now/forecasts-2027-06.json"),
    ("Tools/laws/swarms/forecasts-2027.json", "data/swarms/forecasts-2027.json"),
    ("Tools/laws/clock/scores.json", "data/clock/scores.json"),
    ("Tools/oracle/data/market_snapshots.json", "data/oracle/market_snapshots.json"),
    ("Tools/oracle/data/benchmark_report.json", "data/oracle/benchmark_report.json"),
]

# Complete LOCK directories needed so live SHA-256 lock verification passes inside the standalone bundle
LOCK_DIRS: list[tuple[str, str]] = [
    ("Tools/laws/now", "data/now"),
    ("Tools/laws/today", "data/today"),
    ("Tools/laws/swarms", "data/swarms"),
    ("Tools/laws/clock", "data/clock"),
    ("Tools/frontier/predict/year", "data/year"),
]

WEB_VIEW_DIRS: list[str] = ["clocks", "six-months", "why", "year"]


def stage_runtime_bundle(repo_root: Path, out_dir: Path, include_views: bool = True) -> dict[str, Any]:
    """Copy minimal zero-Unity runtime data, law code, LOCK manifests, and web views to out_dir."""
    repo_root = Path(repo_root).resolve()
    out_dir = Path(out_dir).resolve()
    if out_dir.exists():
        shutil.rmtree(out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)

    copied_files = 0
    total_bytes = 0

    def _copy(src: Path, dst: Path) -> None:
        nonlocal copied_files, total_bytes
        if not src.exists():
            return
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dst)
        copied_files += 1
        total_bytes += src.stat().st_size

    # 1. Core JSON datasets
    for src_rel, dst_rel in REQUIRED_DATA_FILES:
        _copy(repo_root / src_rel, out_dir / dst_rel)

    # 2. LOCK manifests and their hashed sibling files (only files named inside each LOCK)
    for src_dir_rel, dst_dir_rel in LOCK_DIRS:
        lock_file = repo_root / src_dir_rel / "LOCK"
        if not lock_file.exists():
            continue
        _copy(lock_file, out_dir / dst_dir_rel / "LOCK")
        for line in lock_file.read_text(encoding="utf-8").splitlines():
            line = line.strip()
            if not line:
                continue
            parts = line.split()
            if len(parts) < 2:
                continue
            rel_name = line.split(None, 1)[1].strip() if len(parts[0]) == 64 else line.rsplit(None, 1)[0].strip()
            _copy(repo_root / src_dir_rel / rel_name, out_dir / dst_dir_rel / rel_name)

    # 3. Executable Python laws (core.py, plan.py, eras/*.py)
    laws_src = repo_root / "Tools" / "laws"
    for fn in ("core.py", "plan.py"):
        _copy(laws_src / fn, out_dir / "laws_code" / fn)
    for era_py in sorted((laws_src / "eras").glob("*.py")):
        _copy(era_py, out_dir / "laws_code" / "eras" / era_py.name)

    # 4. Static interactive HTML views (Docs/theory/{clocks,six-months,why,year}/)
    if include_views:
        for sub in WEB_VIEW_DIRS:
            src_sub = repo_root / "Docs" / "theory" / sub
            if src_sub.is_dir():
                for fp in sorted(src_sub.iterdir()):
                    if fp.is_file():
                        _copy(fp, out_dir / "views" / sub / fp.name)

    return {
        "bundle_dir": str(out_dir),
        "copied_files": copied_files,
        "total_bytes": total_bytes,
        "total_mb": round(total_bytes / (1024 * 1024), 2),
    }


def export_static_surface(oracle: Why2Oracle, out_dir: Path) -> dict[str, Any]:
    """Write static /llms.txt, /llms-full.txt, /.well-known/agent.json, and /.well-known/openapi.json."""
    out_dir = Path(out_dir).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)
    wk = out_dir / ".well-known"
    wk.mkdir(parents=True, exist_ok=True)

    app = create_app(oracle=oracle, mount_mcp=False)
    files_written = {
        "llms.txt": build_llms_txt(oracle),
        "llms-full.txt": build_llms_full_txt(oracle),
        ".well-known/agent.json": json.dumps(build_agent_card(oracle), indent=2, ensure_ascii=False),
        ".well-known/openapi.json": json.dumps(app.openapi(), indent=2, ensure_ascii=False),
    }
    for rel, content in files_written.items():
        (out_dir / rel).write_text(content, encoding="utf-8")

    return {"out_dir": str(out_dir), "files": sorted(files_written.keys())}


def export_hf_datasets(oracle: Why2Oracle, out_dir: Path) -> dict[str, Any]:
    """Export versioned HuggingFace / GitHub Release dataset snapshots with SHA-256 manifests."""
    out_dir = Path(out_dir).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)

    snapshots = {
        "why-empirical-laws": {
            "description": "291 empirical laws across 18 eras with epistemic grades and measured empirical check results.",
            "payload": {
                "count": len(oracle.store.laws_data.get("laws", [])),
                "laws": [
                    {
                        **lw,
                        "measured_check": oracle.store.law_results.get("laws", {}).get(lw["id"]),
                    }
                    for lw in oracle.store.laws_data.get("laws", [])
                ],
            },
        },
        "why-causal-graph": {
            "description": "1,038 nodes and 3,084 typed causal support links (structural mechanism only; 53/100 shock-direction caveat).",
            "payload": {
                "caveat": "Structural support graph ('cannot do without'). Historical shock-direction accuracy alone is 53/100 (THEORY-5.md §4).",
                "nodes": oracle.store.graph.get("nodes", []),
                "links": oracle.store.graph.get("links", []),
            },
        },
        "why-locked-forecasts-2026-12": {
            "description": "106 SHA-256 pre-registered forecast questions locked 22 December 2026 + track-record verification.",
            "payload": {
                "register_sha256": oracle.store.register_sha256,
                "register": oracle.store.register_2026_12,
                "swarms_2027": oracle.store.swarms_forecasts,
            },
        },
    }

    manifest: dict[str, Any] = {}
    for name, spec in snapshots.items():
        ds_dir = out_dir / name
        ds_dir.mkdir(parents=True, exist_ok=True)
        data_file = ds_dir / f"{name}.json"
        raw = json.dumps(spec["payload"], indent=2, ensure_ascii=False).encode("utf-8")
        data_file.write_bytes(raw)
        digest = hashlib.sha256(raw).hexdigest()
        (ds_dir / "SHA256SUMS").write_text(f"{digest}  {data_file.name}\n", encoding="utf-8")
        (ds_dir / "README.md").write_text(
            f"---\ntags:\n- causality\n- forecasting\n- calibration\n- why-2\n---\n\n"
            f"# {name}\n\n{spec['description']}\n\nSHA-256 (`{data_file.name}`): `{digest}`\n",
            encoding="utf-8",
        )
        manifest[name] = {"file": str(data_file), "bytes": len(raw), "sha256": digest}

    return {"out_dir": str(out_dir), "datasets": manifest}
