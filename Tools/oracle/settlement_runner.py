"""Automated settlement & cryptographic lock auditor for why-2's locked forecast registers.

Invokes the repository's canonical read-only settlement scripts without ever modifying
locked files:
  - Tools/laws/now/settle.py --due
  - Tools/laws/today/settle.py --due <year>
  - Tools/frontier/predict/register/score.py 2026-12 due
  - Tools/frontier/predict/register/score.py 2026-12
  - Tools/laws/swarms/ahead.py lock

Outputs a structured JSON + Markdown scorecard suitable for GitHub Actions summaries
and updating live calibration dashboards.
"""
from __future__ import annotations

import argparse
import datetime
import json
import subprocess
import sys
from pathlib import Path
from typing import Any

from .engine import Why2Oracle

REPO_ROOT = Path(__file__).resolve().parents[2]


def _run_script(cmd: list[str], cwd: Path) -> dict[str, Any]:
    proc = subprocess.run(
        cmd,
        cwd=str(cwd),
        capture_output=True,
        text=True,
        timeout=60,
        check=False,
    )
    lines = [ln for ln in proc.stdout.splitlines() if ln.strip()]
    return {
        "command": " ".join(cmd),
        "returncode": proc.returncode,
        "line_count": len(lines),
        "stdout_head": lines[:40],
        "stderr": proc.stderr.strip()[:1000],
    }


def run_settlement_audit(
    repo_root: Path | None = None,
    target_year: str = "2027",
    write_prefix: Path | None = None,
) -> dict[str, Any]:
    """Run all read-only settlement checks and cryptographic lock verifications."""
    root = Path(repo_root).resolve() if repo_root else REPO_ROOT
    oracle = Why2Oracle(root=root)
    tr_env = oracle.track_record(reverify_locks=True)
    tr = tr_env.result
    ci = tr["cryptographic_integrity"]

    py = sys.executable
    checks: dict[str, dict[str, Any]] = {}

    script_jobs = [
        ("register_2026_12_score", [py, "Tools/frontier/predict/register/score.py", "2026-12"]),
        ("register_2026_12_due", [py, "Tools/frontier/predict/register/score.py", "2026-12", "due"]),
        ("now_h1_2027_due", [py, "Tools/laws/now/settle.py", "--due"]),
        ("today_due", [py, "Tools/laws/today/settle.py", "--due", str(target_year)]),
        ("swarms_2027_lock", [py, "Tools/laws/swarms/ahead.py", "lock"]),
    ]

    for key, cmd in script_jobs:
        script_path = root / cmd[1]
        if script_path.exists():
            checks[key] = _run_script(cmd, cwd=root)
        else:
            checks[key] = {"command": " ".join(cmd), "returncode": -1, "skipped": True, "reason": "script not found"}

    scripts_ok = all(v.get("returncode") == 0 for v in checks.values() if not v.get("skipped"))
    report = {
        "generated_at_utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "target_year": str(target_year),
        "all_locks_verified": bool(ci["all_locks_verified"]),
        "all_scripts_ok": scripts_ok,
        "register_2026_12_sha256": ci["register_2026_12_sha256"],
        "manifests": ci["manifests"],
        "locked_forward_registers": tr["locked_forward_registers"],
        "script_checks": checks,
    }

    if write_prefix is not None:
        prefix = Path(write_prefix)
        prefix.parent.mkdir(parents=True, exist_ok=True)
        json_path = prefix.with_suffix(".json")
        md_path = prefix.with_suffix(".md")
        json_path.write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
        md_path.write_text(render_markdown_summary(report), encoding="utf-8")
        report["written_files"] = [str(json_path), str(md_path)]

    return report


def render_markdown_summary(report: dict[str, Any]) -> str:
    """Render a concise GitHub Actions / human audit Markdown summary."""
    reg = report["locked_forward_registers"]
    lines = [
        "# why-2 Live Settlement & Cryptographic Lock Audit",
        "",
        f"- **Generated (UTC):** `{report['generated_at_utc']}`",
        f"- **All SHA-256 Locks Verified:** `{report['all_locks_verified']}`",
        f"- **All Settlement Scripts OK:** `{report['all_scripts_ok']}`",
        f"- **Register 2026-12 SHA-256:** `{report['register_2026_12_sha256']}`",
        "",
        "## Cryptographic Manifests",
        "",
        "| Manifest | Verified | Files Checked |",
        "| --- | :---: | ---: |",
    ]
    for name, info in report["manifests"].items():
        lines.append(f"| `{name}` | {'PASS' if info.get('verified') else 'FAIL'} | {info.get('checked_files', 0)} |")

    lines.extend(
        [
            "",
            "## Locked Forecast Inventory",
            "",
            f"- `said.json` accountability plates: **{reg['said_plates_total']}**",
            f"- `2026-12.json` register questions: **{reg['register_2026_12_questions']}** (settled: **{reg['register_2026_12_settled']}**, due now: **{len(reg['register_2026_12_due_now'])}**)",
            f"- `months.json` H1 2027: **{reg['months_h1_2027_series']}** series, **{reg['months_h1_2027_binary_questions']}** binary questions, **{reg['months_h1_2027_catalyst_dates']}** calendar dates",
            f"- `today/forecasts-2026-12.json`: **{reg['today_entity_forecasts']}** entity forecasts",
            f"- `swarms/forecasts-2027.json`: **{reg['swarms_2027_series']}** series, **{reg['swarms_2027_questions']}** questions, **{reg['swarms_2027_giant_commoditization_odds']}** giant-commoditization odds",
            "",
            "## Next Upcoming Register Settlements",
            "",
            "| Read Month | Question ID | Closes | Question |",
            "| --- | --- | --- | --- |",
        ]
    )
    for item in reg.get("register_2026_12_next_due", []):
        lines.append(f"| `{item['read']}` | `{item['id']}` | `{item['closes']}` | {item['text']} |")

    lines.extend(["", "## Settlement Script Runs", ""])
    for key, info in report["script_checks"].items():
        lines.append(f"- `{key}`: rc=`{info.get('returncode')}`, output lines=`{info.get('line_count', 0)}`")
    return "\n".join(lines) + "\n"


def main() -> int:
    ap = argparse.ArgumentParser(description="Run why-2 automated settlement & lock audit.")
    ap.add_argument("--year", default="2027", help="Target settlement year for today/settle.py --due")
    ap.add_argument("--write-report", help="Write <prefix>.json and <prefix>.md")
    args = ap.parse_args()
    report = run_settlement_audit(
        target_year=args.year,
        write_prefix=Path(args.write_report) if args.write_report else None,
    )
    print(json.dumps(report, indent=2))
    return 0 if (report["all_locks_verified"] and report["all_scripts_ok"]) else 1


if __name__ == "__main__":
    sys.exit(main())
