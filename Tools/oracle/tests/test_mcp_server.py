"""Phase 2 tests: Official MCP v2 Server over Streamable HTTP (/mcp) and stdio transport."""
from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path

from fastapi.testclient import TestClient

MCP_HEADERS = {
    "Accept": "application/json, text/event-stream",
    "Content-Type": "application/json",
}


def test_mcp_streamable_http_tools_and_resources(api_client: TestClient) -> None:
    # Works directly on /mcp (no 307 redirect) and /mcp/
    for endpoint in ("/mcp", "/mcp/"):
        init = api_client.post(
            endpoint,
            headers=MCP_HEADERS,
            follow_redirects=False,
            json={
                "jsonrpc": "2.0",
                "id": 1,
                "method": "initialize",
                "params": {
                    "protocolVersion": "2025-03-26",
                    "capabilities": {},
                    "clientInfo": {"name": "pytest", "version": "1.0"},
                },
            },
        )
        assert init.status_code == 200
        assert init.json()["result"]["serverInfo"]["name"] == "why2-oracle"

    # List tools
    tlist = api_client.post(
        "/mcp",
        headers=MCP_HEADERS,
        json={"jsonrpc": "2.0", "id": 2, "method": "tools/list", "params": {}},
    )
    assert tlist.status_code == 200
    tools = {t["name"]: t for t in tlist.json()["result"]["tools"]}
    expected_tools = {
        "forecast_series",
        "evaluate_law",
        "entity_outlook",
        "causal_dependencies",
        "supply_halt_impact",
        "upcoming_catalysts",
        "track_record",
        "list_catalog",
        "evaluate_code_mutation_gate",
    }
    assert expected_tools.issubset(tools.keys())
    # Verify plain, explicit honesty wording in tool descriptions
    assert "53/100" in tools["causal_dependencies"]["description"]
    assert "18/21" in tools["supply_halt_impact"]["description"]
    assert "heuristic_approx" in tools["evaluate_code_mutation_gate"]["description"]

    # Call all 6 atomic tools via JSON-RPC tools/call
    tool_calls = [
        ("forecast_series", {"series_id": "metr-50-nov"}),
        ("evaluate_law", {"law_id": "kepler-newton", "params": {"a": 1.495978707e11, "M": 1.98841e30}}),
        ("entity_outlook", {"entity_id": "nvidia"}),
        ("causal_dependencies", {"node_id": "choke-point", "depth": 1, "direction": "downstream"}),
        ("supply_halt_impact", {"node_or_region": "Taiwan", "duration_months": 12}),
        ("upcoming_catalysts", {"start_date": "2027-01-01", "end_date": "2027-03-31", "domain": "AI"}),
        ("track_record", {}),
    ]
    for idx, (name, args) in enumerate(tool_calls, start=10):
        resp = api_client.post(
            "/mcp",
            headers=MCP_HEADERS,
            json={"jsonrpc": "2.0", "id": idx, "method": "tools/call", "params": {"name": name, "arguments": args}},
        )
        assert resp.status_code == 200
        body = resp.json()
        assert "error" not in body, f"MCP tool {name} errored: {body}"
        parsed = json.loads(body["result"]["content"][0]["text"])
        assert "epistemic_status" in parsed and "calibration" in parsed and "visual_url" in parsed

    # List & read MCP resources
    rlist = api_client.post(
        "/mcp",
        headers=MCP_HEADERS,
        json={"jsonrpc": "2.0", "id": 30, "method": "resources/list", "params": {}},
    )
    assert rlist.status_code == 200
    uris = {r["uri"] for r in rlist.json()["result"]["resources"]}
    assert "why2://llms.txt" in uris
    assert "why2://track-record" in uris

    rread = api_client.post(
        "/mcp",
        headers=MCP_HEADERS,
        json={"jsonrpc": "2.0", "id": 31, "method": "resources/read", "params": {"uri": "why2://llms.txt"}},
    )
    assert rread.status_code == 200
    assert "why-2 Probabilistic Cause-Effect Oracle" in rread.json()["result"]["contents"][0]["text"]


def test_mcp_stdio_handshake() -> None:
    """Verify real stdio MCP transport responds to initialize + tools/list."""
    repo_root = Path(__file__).resolve().parents[3]
    messages = (
        json.dumps(
            {
                "jsonrpc": "2.0",
                "id": 1,
                "method": "initialize",
                "params": {
                    "protocolVersion": "2025-03-26",
                    "capabilities": {},
                    "clientInfo": {"name": "stdio-test", "version": "1.0"},
                },
            }
        )
        + "\n"
        + json.dumps({"jsonrpc": "2.0", "method": "notifications/initialized"})
        + "\n"
        + json.dumps({"jsonrpc": "2.0", "id": 2, "method": "tools/list", "params": {}})
        + "\n"
    )
    proc = subprocess.run(
        [sys.executable, "-m", "Tools.oracle.mcp_server", "--transport", "stdio"],
        cwd=str(repo_root),
        input=messages,
        capture_output=True,
        text=True,
        timeout=20,
        check=False,
    )
    responses = [json.loads(line) for line in proc.stdout.splitlines() if line.strip().startswith("{")]
    by_id = {r.get("id"): r for r in responses if "id" in r}
    assert 1 in by_id and by_id[1]["result"]["serverInfo"]["name"] == "why2-oracle"
    assert 2 in by_id and len(by_id[2]["result"]["tools"]) >= 9
