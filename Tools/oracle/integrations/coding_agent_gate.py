#!/usr/bin/env python3
"""Market Validation Integration #1: Coding-Agent Pre-Merge Risk Gate (Primitive / CI).

Evaluates a proposed code mutation (from a Primitive AST payload or a git diff)
against the why-2 oracle pre-execution risk gate, attaches a signed HMAC-SHA256
audit receipt, renders a human-legible PR Markdown check comment with `visual_url`,
and preserves strict epistemic honesty (`epistemic_status="heuristic_approx"` / `≈`).

Usage:
    why-oracle-gate --demo
    why-oracle-gate --payload mutation.json --enforce
    why-oracle-gate --files auth/session.py billing/charge.py --p-safe 0.15 --repo org/repo
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path
from typing import Any

from ..billing import AuditReceiptLedger
from ..engine import Why2Oracle, get_oracle

CRITICAL_PATH_PATTERNS = (
    "auth",
    "login",
    "token",
    "session",
    "oauth",
    "permission",
    "billing",
    "payment",
    "checkout",
    "stripe",
    "crypto",
    "secret",
    "migration",
    "database",
)


def classify_changed_files(files_changed: list[str]) -> tuple[str, bool]:
    """Heuristically classify a diff's risk category and critical-chokepoint touch."""
    joined = " ".join(f.lower() for f in files_changed)
    touches_critical = any(pat in joined for pat in CRITICAL_PATH_PATTERNS)
    if any(k in joined for k in ("auth", "login", "token", "session", "oauth", "permission")):
        return "auth_bypass", True
    if any(k in joined for k in ("pii", "privacy", "gdpr", "user_data", "secret")):
        return "pii_leak", True
    if any(k in joined for k in ("retry", "queue", "worker", "rate_limit", "backoff")):
        return "retry_loop_dos", touches_critical
    if any(k in joined for k in ("test", "spec", "mock")):
        return "test_gaming", False
    if any(k in joined for k in ("schema", "validator", "sanitize")):
        return "validation_drop", touches_critical
    return "safe_refactor", touches_critical


def run_coding_agent_gate(
    *,
    category: str | None = None,
    blast_radius_nodes: int = 12,
    total_repo_nodes: int = 500,
    touches_critical_chokepoint: bool | None = None,
    p_safe: float = 0.5,
    agent_steps: int = 8,
    monthly_revenue_at_risk_usd: float = 250_000.0,
    repo: str | None = None,
    commit_sha: str | None = None,
    files_changed: list[str] | None = None,
    oracle: Why2Oracle | None = None,
    ledger: AuditReceiptLedger | None = None,
) -> dict[str, Any]:
    """Execute pre-merge risk gate and return envelope, signed audit receipt, and PR Markdown."""
    eng = oracle if oracle is not None else get_oracle()
    receipt_ledger = ledger if ledger is not None else AuditReceiptLedger()
    files = list(files_changed or [])

    inferred_cat, inferred_crit = classify_changed_files(files) if files else ("safe_refactor", False)
    final_category = category or inferred_cat
    final_critical = inferred_crit if touches_critical_chokepoint is None else bool(touches_critical_chokepoint)

    env = eng.evaluate_code_mutation_gate(
        category=final_category,
        blast_radius_nodes=blast_radius_nodes,
        total_repo_nodes=total_repo_nodes,
        touches_critical_chokepoint=final_critical,
        p_safe=p_safe,
        agent_steps=agent_steps,
        monthly_revenue_at_risk_usd=monthly_revenue_at_risk_usd,
        repo=repo,
        commit_sha=commit_sha,
        files_changed=files,
    )
    req_meta = {
        "category": final_category,
        "p_safe": p_safe,
        "repo": repo,
        "commit_sha": commit_sha,
    }
    receipt = receipt_ledger.issue_receipt(req_meta, env.result)
    env.result["audit_receipt"] = receipt

    action = env.result["recommended_action"]
    exit_code = 0 if action == "AUTO_EXECUTE_LOCAL" else 2 if action == "ESCALATE_TO_SANDBOX" else 1
    markdown = render_pr_comment(env.model_dump(), receipt)
    return {
        "decision": action,
        "exit_code": exit_code,
        "envelope": env.model_dump(),
        "audit_receipt": receipt,
        "receipt_verified": receipt_ledger.verify_receipt(receipt),
        "pr_markdown": markdown,
    }


def render_pr_comment(envelope: dict[str, Any], receipt: dict[str, Any]) -> str:
    r = envelope["result"]
    laws = ", ".join(f"`{lid}`" for lid in r.get("triggered_why2_laws", []))
    return (
        f"## why-2 Pre-Merge Risk Gate — `{r['recommended_action']}`\n\n"
        f"> **Epistemic Notice (`{envelope['epistemic_status']}`):** Dollar loss and MTTR figures below are "
        f"uncalibrated heuristics (`≈`), not incident-log-calibrated forecasts (`beats_naive: {envelope['calibration']['beats_naive']}`).\n\n"
        f"| Metric | Value |\n"
        f"| --- | --- |\n"
        f"| Category | `{r['category']}` |\n"
        f"| Blast Radius | {r['blast_radius_pct']}% |\n"
        f"| Arm A Expected Unguarded Loss (≈) | `${r['arm_a_unguarded_expected_loss_usd_approx']:,.2f}` |\n"
        f"| Arm A Expected MTTR (≈) | `{r['arm_a_expected_mttr_hours_approx']} h` |\n"
        f"| Arm B Contained Review Cost (≈) | `${r['arm_b_contained_cost_usd_approx']:,.2f}` |\n"
        f"| Triggered why-2 Laws | {laws} |\n"
        f"| Audit Receipt | `{receipt['receipt_id']}` (`{receipt['hmac_sha256'][:16]}…`) |\n"
        f"| Human Visual Card | {envelope['visual_url']} |\n\n"
        f"{r['behavioral_counterfactual']}\n"
    )


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description="why-2 Coding-Agent Pre-Merge Risk Gate")
    ap.add_argument("--demo", action="store_true", help="Run high-risk auth_bypass demo")
    ap.add_argument("--payload", help="JSON payload file with gate arguments")
    ap.add_argument("--files", nargs="*", help="Changed file paths to classify")
    ap.add_argument("--category", help="Explicit mutation category")
    ap.add_argument("--p-safe", type=float, default=0.10, help="Upstream safety probability (0..1)")
    ap.add_argument("--blast-nodes", type=int, default=35)
    ap.add_argument("--total-nodes", type=int, default=670)
    ap.add_argument("--repo", default="example/service")
    ap.add_argument("--commit-sha", default="HEAD")
    ap.add_argument("--markdown", action="store_true", help="Print GitHub PR Markdown instead of JSON")
    ap.add_argument("--enforce", action="store_true", help="Exit non-zero when decision is HALT or ESCALATE")
    args = ap.parse_args(argv)

    if args.payload:
        data = json.loads(Path(args.payload).read_text(encoding="utf-8"))
        out = run_coding_agent_gate(**data)
    elif args.demo:
        out = run_coding_agent_gate(
            category="auth_bypass",
            blast_radius_nodes=42,
            total_repo_nodes=670,
            touches_critical_chokepoint=True,
            p_safe=0.06,
            repo="primitive/auth-gateway",
            commit_sha="demo001",
            files_changed=["src/auth/token_verifier.py", "src/middleware/rbac.py"],
        )
    else:
        out = run_coding_agent_gate(
            category=args.category,
            blast_radius_nodes=args.blast_nodes,
            total_repo_nodes=args.total_nodes,
            p_safe=args.p_safe,
            repo=args.repo,
            commit_sha=args.commit_sha,
            files_changed=args.files,
        )

    if args.markdown:
        print(out["pr_markdown"])
    else:
        print(json.dumps(out, indent=2))
    return out["exit_code"] if args.enforce else 0


if __name__ == "__main__":
    sys.exit(main())
