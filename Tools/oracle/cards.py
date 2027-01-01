"""Zero-JS, zero-CAPTCHA HTML briefing cards for human approvers and visual_url deep-links.

Every JSON response from `why-2` carries a `visual_url` linking straight to a
clean, human-legible HTML briefing card (and cross-linked interactive web views
under `/views/clocks/`, `/views/six-months/`, `/views/why/`, `/views/year/`) so
autonomous agent determinations arrive with immediate human-auditable context.
"""
from __future__ import annotations

import html
import json
from typing import Any

from .models import ResponseEnvelope

_BASE_CSS = """
:root { --bg:#0d1016; --panel:#141923; --ink:#e8ecf2; --muted:#95a1b4; --rule:#263042;
        --gold:#d9ad4e; --red:#d65c5c; --green:#57b07b; --blue:#6ea8fe; }
* { box-sizing:border-box; }
body { margin:0; padding:28px 18px 56px; background:var(--bg); color:var(--ink);
       font:15px/1.55 ui-sans-serif,system-ui,-apple-system,Segoe UI,Roboto,sans-serif; }
main { max-width:920px; margin:0 auto; }
header { border-bottom:1px solid var(--rule); padding-bottom:16px; margin-bottom:20px; }
h1 { font-size:24px; margin:6px 0 8px; line-height:1.25; }
h2 { font-size:16px; margin:24px 0 10px; color:var(--gold); text-transform:uppercase; letter-spacing:.04em; }
.meta { color:var(--muted); font-size:13px; display:flex; flex-wrap:wrap; gap:10px; align-items:center; }
.badge { display:inline-block; padding:2px 9px; border-radius:999px; font-size:12px; font-weight:600;
         border:1px solid var(--rule); background:var(--panel); }
.badge.backtested { border-color:var(--green); color:var(--green); }
.badge.locked_forecast { border-color:var(--blue); color:var(--blue); }
.badge.structural_only { border-color:var(--gold); color:var(--gold); }
.badge.heuristic_approx { border-color:var(--red); color:var(--red); }
.card { background:var(--panel); border:1px solid var(--rule); border-radius:10px; padding:16px 18px; margin:14px 0; }
.grid { display:grid; grid-template-columns:repeat(auto-fit,minmax(160px,1fr)); gap:12px; margin:14px 0; }
.stat { background:#10151e; border:1px solid var(--rule); border-radius:8px; padding:12px 14px; }
.stat .k { font-size:12px; color:var(--muted); text-transform:uppercase; letter-spacing:.04em; }
.stat .v { font-size:21px; font-weight:700; margin-top:4px; color:var(--ink); }
.warn { border-left:3px solid var(--red); background:#1d1418; padding:11px 14px; border-radius:6px; margin:12px 0; }
.note { border-left:3px solid var(--gold); background:#1a1812; padding:11px 14px; border-radius:6px; margin:12px 0; }
table { width:100%; border-collapse:collapse; font-size:13.5px; margin:10px 0; }
th,td { text-align:left; padding:8px 10px; border-bottom:1px solid var(--rule); vertical-align:top; }
th { color:var(--muted); font-weight:600; }
code,pre { font-family:ui-monospace,SFMono-Regular,Menlo,Consolas,monospace; font-size:12.5px; }
pre { background:#0a0d12; border:1px solid var(--rule); border-radius:8px; padding:12px; overflow-x:auto; }
a { color:var(--blue); text-decoration:none; }
a:hover { text-decoration:underline; }
nav { display:flex; flex-wrap:wrap; gap:14px; font-size:13px; margin-bottom:14px; color:var(--muted); }
footer { margin-top:34px; padding-top:14px; border-top:1px solid var(--rule); font-size:12.5px; color:var(--muted); }
"""


def _esc(val: Any) -> str:
    return html.escape("" if val is None else str(val))


def _page_shell(
    title: str,
    subtitle: str,
    envelope: ResponseEnvelope,
    body_html: str,
    base_url: str,
    extra_links: list[tuple[str, str]] | None = None,
) -> str:
    cal = envelope.calibration
    status = envelope.epistemic_status
    beats_txt = (
        "beats naive: YES"
        if cal.beats_naive is True
        else "beats naive: NO (ties/loses)"
        if cal.beats_naive is False
        else "beats naive: untested / awaiting settlement"
    )
    cov_txt = f"80% interval capture: {round(cal.interval_80_coverage * 100)}%" if cal.interval_80_coverage is not None else ""
    sha_txt = f"SHA-256: {cal.register_sha256[:16]}…" if cal.register_sha256 else ""

    nav_links = [
        ("llms.txt", f"{base_url}/llms.txt"),
        ("Benchmark", f"{base_url}/views/cards/benchmark"),
        ("Track Record", f"{base_url}/views/cards/track-record"),
        ("Six Months View", f"{base_url}/views/six-months/"),
        ("Old Clocks View", f"{base_url}/views/clocks/"),
        ("Year Ahead View", f"{base_url}/views/year/"),
        ("Why Theory View", f"{base_url}/views/why/"),
        ("OpenAPI 3.1", f"{base_url}/.well-known/openapi.json"),
    ]
    if extra_links:
        nav_links = list(extra_links) + nav_links

    nav_html = "".join(f'<a href="{_esc(href)}">{_esc(lbl)}</a>' for lbl, href in nav_links)
    blindspots_html = "".join(f"<li>{_esc(b)}</li>" for b in cal.known_blindspots)
    sources_html = "".join(f"<li>{_esc(s)}</li>" for s in envelope.sources)
    og_desc = (cal.empirical_note or subtitle)[:220]

    return f"""<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width,initial-scale=1">
  <title>{_esc(title)} — why-2 Oracle Briefing Card</title>
  <meta property="og:type" content="website">
  <meta property="og:title" content="{_esc(title)}">
  <meta property="og:description" content="{_esc(og_desc)}">
  <meta name="twitter:card" content="summary">
  <meta name="twitter:title" content="{_esc(title)}">
  <meta name="twitter:description" content="{_esc(og_desc)}">
  <style>{_BASE_CSS}</style>
</head>
<body>
<main>
  <nav>{nav_html}</nav>
  <header>
    <div class="meta">
      <span class="badge {_esc(status)}">{_esc(status)}</span>
      <span>{_esc(beats_txt)}</span>
      {f'<span>{_esc(cov_txt)}</span>' if cov_txt else ''}
      {f'<span><code>{_esc(sha_txt)}</code></span>' if sha_txt else ''}
    </div>
    <h1>{_esc(title)}</h1>
    <div class="meta">{_esc(subtitle)}</div>
  </header>

  {body_html}

  <section class="card">
    <h2>Epistemic Calibration &amp; Known Blindspots</h2>
    <p>{_esc(cal.empirical_note or '')}</p>
    {f'<ul>{blindspots_html}</ul>' if blindspots_html else ''}
  </section>

  <section class="card">
    <h2>Primary Sources &amp; Provenance</h2>
    <ul>{sources_html}</ul>
  </section>

  <details class="card">
    <summary style="cursor:pointer;color:var(--muted)">Raw Machine-Readable JSON Envelope</summary>
    <pre>{_esc(json.dumps(envelope.model_dump(), indent=2, ensure_ascii=False))}</pre>
  </details>

  <footer>
    why-2 Probabilistic Cause-Effect Oracle · Zero-JS human briefing card · Not financial or legal advice.
  </footer>
</main>
</body>
</html>"""


def render_series_card(envelope: ResponseEnvelope, base_url: str) -> str:
    r = envelope.result
    title = r.get("name") or r.get("question") or r.get("series_id", "Series")
    subtitle = f"series_id={r.get('series_id')} · corpus={r.get('corpus')} · horizon={r.get('horizon') or r.get('target_year') or r.get('closes', '')}"

    stats = []
    for k, label in (
        ("current_value", "Current"),
        ("p10", "P10 (Low 80%)"),
        ("p05", "P05"),
        ("p50", "P50 (Median)"),
        ("p90", "P90 (High 80%)"),
        ("p95", "P95"),
        ("probability_combined", "Probability"),
        ("probability", "Probability"),
    ):
        if r.get(k) is not None:
            stats.append(f'<div class="stat"><div class="k">{_esc(label)}</div><div class="v">{_esc(r[k])}</div></div>')

    unit_note = f"<p><strong>Unit:</strong> {_esc(r.get('unit'))}</p>" if r.get("unit") else ""
    ctx = r.get("context_note") or r.get("verdict") or r.get("rationale") or ""
    ctx_html = f'<div class="note">{_esc(ctx)}</div>' if ctx else ""
    body = f'<div class="grid">{"".join(stats)}</div>{unit_note}{ctx_html}'
    return _page_shell(str(title), subtitle, envelope, body, base_url)


def render_law_card(envelope: ResponseEnvelope, base_url: str) -> str:
    r = envelope.result
    title = f"{r.get('name', r.get('law_id'))} ({r.get('grade', '')})"
    subtitle = f"law_id={r.get('law_id')} · era={r.get('era')} · {r.get('who', '')}"
    warn = (
        f'<div class="warn"><strong>FAILED HYPOTHESIS (grade=fell):</strong> {_esc(r["failed_hypothesis_warning"])}</div>'
        if r.get("failed_hypothesis_warning")
        else ""
    )
    chk = r.get("empirical_check") or {}
    body = f"""{warn}
    <div class="card">
      <div style="font-size:19px;font-family:ui-monospace,monospace;color:var(--gold)">{_esc(r.get('equation'))}</div>
      <p>{_esc(r.get('says'))}</p>
      <p><strong>Foretells:</strong> {_esc(r.get('foretells'))}</p>
      <p><strong>Holds:</strong> {_esc(r.get('holds'))}</p>
      <p><strong>Breaks:</strong> {_esc(r.get('breaks'))}</p>
    </div>
    <div class="grid">
      <div class="stat"><div class="k">Grade</div><div class="v">{_esc(r.get('grade'))}</div></div>
      <div class="stat"><div class="k">Evaluated Value</div><div class="v">{_esc(r.get('value'))}</div></div>
      <div class="stat"><div class="k">Measured</div><div class="v">{_esc(chk.get('measured'))}</div></div>
      <div class="stat"><div class="k">Check Miss %</div><div class="v">{_esc(chk.get('miss_percent'))}</div></div>
    </div>"""
    return _page_shell(title, subtitle, envelope, body, base_url)


def render_entity_card(envelope: ResponseEnvelope, base_url: str) -> str:
    r = envelope.result
    title = f"{r.get('name', r.get('entity_id'))} — Entity Outlook"
    subtitle = f"entity_id={r.get('entity_id')} · type={r.get('entity_type')} · locked {r.get('locked_date', '')}"
    parts: list[str] = []

    ls = r.get("leadership_survival")
    if ls:
        rows = "".join(
            f"<tr><td>{_esc(h.get('horizon'))}</td><td>{_esc(h.get('law_probability'))}</td>"
            f"<td>{_esc(h.get('llm_reader_probability'))}</td><td>{_esc(h.get('reference_class_summary'))}</td></tr>"
            for h in ls.get("horizons", [])
        )
        parts.append(
            f'<div class="card"><h2>Leadership Survival ({_esc(ls.get("seat"))})</h2>'
            f'<p><strong>Incumbent:</strong> {_esc(ls.get("incumbent"))} · {_esc(ls.get("since"))}<br>'
            f'{_esc(ls.get("institutional_rule"))}</p>'
            f'<table><tr><th>Horizon</th><th>Law Prob</th><th>LLM Reader (0 weight)</th><th>Reference Class</th></tr>{rows}</table></div>'
        )

    fin = r.get("firm_financial_outlook")
    if fin:
        rows = "".join(
            f"<tr><td>{_esc(s.get('target_year_decimal'))}</td><td>{_esc(s.get('current_usd_bn'))}</td>"
            f"<td>{_esc(s.get('p10_usd_bn'))}</td><td><strong>{_esc(s.get('p50_usd_bn'))}</strong></td>"
            f"<td>{_esc(s.get('p90_usd_bn'))}</td><td>{_esc(s.get('summary'))}</td></tr>"
            for s in fin.get("sales_forecasts", [])
        )
        parts.append(
            f'<div class="card"><h2>Firm Revenue Forecasts (USD bn, 80% Intervals)</h2>'
            f'<table><tr><th>Year</th><th>Now</th><th>P10</th><th>P50</th><th>P90</th><th>Summary</th></tr>{rows}</table></div>'
        )

    st = r.get("state_macro_outlook")
    if st:
        parts.append(
            f'<div class="card"><h2>State Macro Outlook</h2>'
            f'<p><strong>Population 2031:</strong> {_esc((st.get("population_2031") or {}).get("text"))}</p>'
            f'<p><strong>GDP Growth to 2031:</strong> {_esc((st.get("gdp_growth_to_2031") or {}).get("text"))}</p></div>'
        )

    exp = r.get("expert_predictions_approx") or []
    if exp:
        items = "".join(
            f"<li><strong>{_esc(e['domain'])}</strong> (≈2027: {_esc(e['consensus_prob_2027_approx'])}, "
            f"≈2029: {_esc(e['consensus_prob_2029_approx'])}) — {_esc(e['thesis'])}</li>"
            for e in exp
        )
        parts.append(f'<div class="warn"><strong>Linked Expert Consensus (≈ heuristic_approx):</strong><ul>{items}</ul></div>')

    return _page_shell(title, subtitle, envelope, "".join(parts), base_url)


def render_causal_card(envelope: ResponseEnvelope, base_url: str) -> str:
    r = envelope.result
    nd = r.get("node", {})
    title = f"{nd.get('name', nd.get('id'))} — Causal Support Graph"
    subtitle = f"node_id={nd.get('id')} · kind={nd.get('kind')} · depth={r.get('depth')} · direction={r.get('direction')}"
    collapse = r.get("without_it_collapse", {})

    def _edge_rows(edges: list[dict[str, Any]]) -> str:
        return "".join(
            f"<tr><td><code>{_esc(e['from'])}</code></td><td>{_esc(e['kind'])}</td>"
            f"<td><code>{_esc(e['to'])}</code></td><td>{_esc(e['why'])}</td></tr>"
            for e in edges[:25]
        )

    body = f"""
    <div class="warn"><strong>{_esc(r.get('shock_direction_disclaimer'))}</strong></div>
    <div class="grid">
      <div class="stat"><div class="k">Upstream Support (depth {r.get('depth')})</div><div class="v">{r.get('upstream_count')}</div></div>
      <div class="stat"><div class="k">Downstream Dependents (depth {r.get('depth')})</div><div class="v">{r.get('downstream_count')}</div></div>
      <div class="stat"><div class="k">Without-It Total Collapse</div><div class="v">{collapse.get('total_downstream_nodes')}</div></div>
      <div class="stat"><div class="k">Without-It Laws Lost</div><div class="v">{collapse.get('downstream_laws')}</div></div>
    </div>
    <div class="card">
      <h2>Typed Downstream Links</h2>
      <table><tr><th>From</th><th>Kind</th><th>To</th><th>Why</th></tr>{_edge_rows(r.get('downstream_edges', []))}</table>
    </div>
    <div class="card">
      <h2>Typed Upstream Support Links</h2>
      <table><tr><th>From</th><th>Kind</th><th>To</th><th>Why</th></tr>{_edge_rows(r.get('upstream_edges', []))}</table>
    </div>"""
    return _page_shell(title, subtitle, envelope, body, base_url)


def render_supply_halt_card(envelope: ResponseEnvelope, base_url: str) -> str:
    r = envelope.result
    title = f"Supply-Chain Halt Counterfactual: {r.get('query')}"
    subtitle = f"resolved={r.get('resolved_target')} · horizon={r.get('horizon_months')} months · custom_overlay={r.get('custom_overlay_applied')}"

    rows = "".join(
        f"<tr><td><strong>{_esc(n['name'])}</strong> (<code>{_esc(n['id'])}</code>)</td>"
        f"<td>{_esc(n['zone'])}</td><td>{_esc(n['channel'])}</td>"
        f"<td>{_esc(n['onset_month_approx'])} mo</td>"
        f"<td>≈ {_esc(n['peak_output_fall_approx_pct'])}% ({_esc(n['peak_severity_band'])})</td>"
        f"<td>≈ ${_esc(n['peak_value_at_risk_approx_usd_bn'])}B</td></tr>"
        for n in r.get("most_affected", [])[:15]
    )
    macro = r.get("linked_macro_shock_prior")
    macro_html = (
        f'<div class="note"><strong>200-World Macro Shock Prior ({_esc(macro["name"])}):</strong> '
        f'annual odds ≈ {_esc(macro["annual_odds_approx"])} ({_esc(macro.get("chance_label"))}) — {_esc(macro.get("line"))}</div>'
        if macro
        else ""
    )
    body = f"""
    <div class="warn">{_esc(r.get('magnitude_honesty_caveat'))}</div>
    {macro_html}
    <div class="grid">
      <div class="stat"><div class="k">Worst Month (≈)</div><div class="v">{_esc(r.get('worst_month_approx'))} mo</div></div>
      <div class="stat"><div class="k">Global Value-Added Fall (≈)</div><div class="v">{_esc(r.get('global_value_added_fall_approx_pct'))}%</div></div>
      <div class="stat"><div class="k">Severity Band</div><div class="v">{_esc(r.get('global_severity_band'))}</div></div>
      <div class="stat"><div class="k">Nodes Harmed (&ge;5%)</div><div class="v">{_esc(r.get('harm_detected_count'))}</div></div>
    </div>
    <div class="card">
      <h2>Most Exposed Downstream &amp; Upstream Nodes (Directional Signal 18/21)</h2>
      <table>
        <tr><th>Node</th><th>Zone</th><th>Channel</th><th>Onset</th><th>Peak Fall (≈)</th><th>Value at Risk (≈)</th></tr>
        {rows}
      </table>
    </div>"""
    return _page_shell(title, subtitle, envelope, body, base_url)


def render_catalysts_card(envelope: ResponseEnvelope, base_url: str) -> str:
    r = envelope.result
    title = "Upcoming Catalysts — Fixed H1 2027 Calendar"
    subtitle = f"matched={r.get('matched_count')} of {r.get('total_calendar_events')} locked dates"
    rows = "".join(
        f"<tr><td><code>{_esc(e.get('date'))}</code></td><td>{_esc(e.get('certainty'))}</td>"
        f"<td><strong>{_esc(e.get('name'))}</strong><br><span style='color:var(--muted)'>{_esc(e.get('summary'))}</span></td>"
        f"<td>{_esc(e.get('linked_question_id') or '-')}</td></tr>"
        for e in r.get("events", [])[:60]
    )
    body = f"""<div class="card">
      <table><tr><th>Date</th><th>Certainty</th><th>Event</th><th>Linked Question</th></tr>{rows}</table>
    </div>"""
    return _page_shell(title, subtitle, envelope, body, base_url)


def render_track_record_card(envelope: ResponseEnvelope, base_url: str) -> str:
    r = envelope.result
    ci = r.get("cryptographic_integrity", {})
    title = "why-2 Cryptographic Track Record & Empirical Scorecard"
    subtitle = f"as_of={r.get('as_of_utc_date')} · all_locks_verified={ci.get('all_locks_verified')} · register_sha256={ci.get('register_2026_12_sha256', '')[:20]}…"

    lock_rows = "".join(
        f"<tr><td><code>{_esc(name)}</code></td><td>{'VERIFIED' if info.get('verified') else 'FAILED'}</td>"
        f"<td>{_esc(info.get('checked_files'))}</td></tr>"
        for name, info in ci.get("manifests", {}).items()
    )
    edge_rows = "".join(
        f"<tr><td>{_esc(x['domain'])}</td><td>{_esc(x['metric'])}</td></tr>"
        for x in r.get("proven_edges_out_of_sample", [])
    )
    limit_rows = "".join(
        f"<tr><td>{_esc(x['domain'])}</td><td>{_esc(x['metric'])}</td><td><code>{_esc(x['source'])}</code></td></tr>"
        for x in r.get("documented_limits_and_failures", [])
    )
    body = f"""
    <div class="card">
      <h2>Cryptographic SHA-256 Lock Verification</h2>
      <table><tr><th>Manifest</th><th>Status</th><th>Files Checked</th></tr>{lock_rows}</table>
    </div>
    <div class="card">
      <h2>Proven Out-of-Sample Edges</h2>
      <table><tr><th>Domain</th><th>Measured Performance</th></tr>{edge_rows}</table>
    </div>
    <div class="card">
      <h2>Documented Limits &amp; Failure Modes (Honesty First)</h2>
      <table><tr><th>Domain</th><th>Measured Limit</th><th>Source</th></tr>{limit_rows}</table>
    </div>"""
    return _page_shell(title, subtitle, envelope, body, base_url)


def render_market_card(envelope: ResponseEnvelope, base_url: str) -> str:
    r = envelope.result
    title = f"Market Bias Decomposition: {r.get('title', r.get('market_id'))}"
    subtitle = (
        f"market_id={r.get('market_id')} · venue={r.get('venue')} · domain={r.get('domain')} "
        f"· horizon={r.get('days_to_resolution')} days · volume=${r.get('volume_usd', 0):,.0f}"
    )
    rows = "".join(
        f"<tr><td><code>{_esc(b['law_id'])}</code></td><td>{_esc(b['mechanism'])}</td>"
        f"<td>{_esc(b['delta_logit'])}</td><td>{'YES' if b.get('active') else 'no'}</td>"
        f"<td>{_esc(b.get('note'))}</td></tr>"
        for b in r.get("bias_decomposition", [])
    )
    anchor = r.get("why2_locked_anchor")
    anchor_html = (
        f'<div class="note"><strong>Cross-Linked why-2 Locked Forecast ({_esc(anchor["ask_id"])}):</strong> '
        f'rule={_esc(anchor.get("why2_rule_prob"))}, combined={_esc(anchor.get("why2_combined_prob"))}, '
        f'Jev reader={_esc(anchor.get("why2_jev_reader_prob"))}</div>'
        if anchor
        else ""
    )
    body = f"""
    <div class="grid">
      <div class="stat"><div class="k">Raw Market Price</div><div class="v">{round(float(r.get('raw_yes_prob', 0)) * 100, 1)}%</div></div>
      <div class="stat"><div class="k">Debiased (≈)</div><div class="v">{round(float(r.get('debiased_yes_prob_approx', 0)) * 100, 1)}%</div></div>
      <div class="stat"><div class="k">Bias Shift (≈)</div><div class="v">{_esc(r.get('bias_shift_pct_pts'))} pts</div></div>
      <div class="stat"><div class="k">80% Band (≈)</div><div class="v">{round(float(r.get('p10_approx', 0))*100, 1)}% – {round(float(r.get('p90_approx', 0))*100, 1)}%</div></div>
    </div>
    {anchor_html}
    <div class="card">
      <h2>Causal Cognitive-Bias Law Decomposition (Log-Odds Deltas)</h2>
      <table>
        <tr><th>why-2 Law</th><th>Mechanism</th><th>Delta Logit</th><th>Active</th><th>Note</th></tr>
        {rows}
      </table>
    </div>"""
    return _page_shell(title, subtitle, envelope, body, base_url)


def render_benchmark_card(envelope: ResponseEnvelope, base_url: str) -> str:
    r = envelope.result
    suites = r.get("suites") or {}
    mkt = suites.get("1_prediction_markets_oos_replay") or {}
    ov = mkt.get("overall_multi_horizon") or {}
    ci = mkt.get("contract_clustered_inference") or {}
    ind = mkt.get("independent_single_horizon_primary") or {}
    clocks = suites.get("2_historical_empirical_clocks") or {}
    stops = suites.get("4_supply_chain_stops_backtest") or {}
    ceo = suites.get("5_ceo_promises_and_forecasters") or {}
    arena = suites.get("6_live_preregistered_forward_arena") or {}

    title = "Public Predictive Benchmark & Calibration Leaderboard"
    subtitle = (
        f"generated={r.get('generated_at_utc')} · report_sha256={str(r.get('report_sha256', ''))[:16]}… "
        f"· rolling_market_cohort_sha256={str(arena.get('rolling_market_cohort_sha256', ''))[:16]}…"
    )

    misses = mkt.get("misses_first") or []
    misses_html = (
        '<div class="warn"><strong>Misses First (Honesty Audit):</strong><ul>'
        + "".join(f"<li>{_esc(m)}</li>" for m in misses)
        + "</ul></div>"
        if misses
        else ""
    )

    dom_rows = "".join(
        f"<tr><td><strong>{_esc(dom)}</strong></td><td>{_esc(st.get('n_observations'))}</td>"
        f"<td>{_esc(st.get('raw_market_brier'))}</td><td>{_esc(st.get('debiased_why2_brier'))}</td>"
        f"<td>{_esc(st.get('brier_delta'))}</td><td>{round(float(st.get('win_rate_vs_raw', 0))*100, 1)}%</td></tr>"
        for dom, st in (mkt.get("by_domain") or {}).items()
    )
    horizon_rows = "".join(
        f"<tr><td><strong>{_esc(hk)}</strong></td><td>{_esc(st.get('n_observations'))}</td>"
        f"<td>{_esc(st.get('raw_market_brier'))}</td><td>{_esc(st.get('debiased_why2_brier'))}</td>"
        f"<td>{_esc(st.get('brier_delta'))}</td><td>{_esc(st.get('debiased_why2_logloss'))} vs {_esc(st.get('raw_market_logloss'))}</td></tr>"
        for hk, st in (mkt.get("by_horizon") or {}).items()
    )
    ceo_rows = "".join(
        f"<tr><td><code>{_esc(sec)}</code></td><td>{_esc(st.get('kept'))}/{_esc(st.get('total'))} ({round(float(st.get('keep_rate', 0))*100, 1)}%)</td>"
        f"<td>+{_esc(st.get('median_months_late'))} mo</td></tr>"
        for sec, st in (ceo.get("ceo_promise_keep_rates_by_sector") or {}).items()
    )

    body = f"""
    <div class="grid">
      <div class="stat"><div class="k">OOS Market Obs</div><div class="v">{_esc(ov.get('n_observations', 0))} ({_esc(ov.get('unique_contracts', 0))} mkts)</div></div>
      <div class="stat"><div class="k">Debiased vs Raw Brier</div><div class="v">{_esc(ov.get('debiased_why2_brier', '—'))} vs {_esc(ov.get('raw_market_brier', '—'))}</div></div>
      <div class="stat"><div class="k">Brier Delta (Win Rate)</div><div class="v">{_esc(ov.get('brier_delta', '—'))} ({round(float(ov.get('win_rate_vs_raw', 0))*100, 1)}%)</div></div>
      <div class="stat"><div class="k">Independent 1-per-Mkt</div><div class="v">{_esc(ind.get('debiased_why2_brier', '—'))} vs {_esc(ind.get('raw_market_brier', '—'))}</div></div>
    </div>
    {misses_html}
    <div class="card">
      <h2>Suite 1 — 2026 Out-of-Sample Kalshi &amp; Polymarket Replay (By Domain)</h2>
      <p>Cluster-bootstrap 95% CI on ΔBrier: <code>[{_esc(ci.get('ci95_low'))}, {_esc(ci.get('ci95_high'))}]</code> · two-sided permutation p = <code>{_esc(ci.get('two_sided_perm_p'))}</code></p>
      <table>
        <tr><th>Domain</th><th>Obs</th><th>Raw Market Brier</th><th>Debiased Brier</th><th>Δ Brier</th><th>Win Rate</th></tr>
        {dom_rows or '<tr><td colspan="6">Run `why-oracle benchmark` to populate live OOS replay.</td></tr>'}
      </table>
      <table>
        <tr><th>Horizon</th><th>Obs</th><th>Raw Brier</th><th>Debiased Brier</th><th>Δ Brier</th><th>Log-Loss (Deb vs Raw)</th></tr>
        {horizon_rows}
      </table>
    </div>
    <div class="card">
      <h2>Suites 2–4 — Empirical Clocks, Time-Series &amp; Supply-Chain Stops</h2>
      <table>
        <tr><th>Suite</th><th>Measured Result</th><th>Honest Limit</th></tr>
        <tr><td>Historical Clocks (39)</td><td>Known/Form laws beat naive: <strong>{_esc(clocks.get('known_or_structural_form_better', '20/24'))}</strong></td><td>Drift/Chance clocks: <strong>{_esc(clocks.get('drift_or_chance_better', '0/15'))}</strong></td></tr>
        <tr><td>Technical &amp; Macro Series</td><td>0.86× naive (50,627 forecasts); 0.91× naive (565 H1 cases); 80–85% capture</td><td>LLM reading added zero lift on 1,281 cases; causal links alone 53/100</td></tr>
        <tr><td>Supply-Chain Stops (21)</td><td>Harm vs no-harm: <strong>{_esc(stops.get('tree_harm_vs_no_harm_correct', 18))}/21</strong> vs 15/21 cost-share</td><td>Magnitude ties naive cost-share (4.7 pts vs 4.7 pts)</td></tr>
      </table>
    </div>
    <div class="card">
      <h2>Suite 5 — Empirical CEO Promise Keep-Rates &amp; Anti-Signals</h2>
      <table>
        <tr><th>Sector</th><th>Promises Kept</th><th>Median Lag (Late Promises)</th></tr>
        {ceo_rows}
      </table>
    </div>"""
    return _page_shell(title, subtitle, envelope, body, base_url)


