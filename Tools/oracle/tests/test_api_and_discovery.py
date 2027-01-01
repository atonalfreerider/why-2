"""Phase 2 tests: FastAPI REST API, OpenAPI 3.1, discovery surface, ETag caching, and visual_url cards."""
from __future__ import annotations

from fastapi.testclient import TestClient


def test_discovery_surface_and_openapi_31(api_client: TestClient) -> None:
    llms = api_client.get("/llms.txt")
    assert llms.status_code == 200
    assert "forecast_series" in llms.text
    assert "53/100" in llms.text
    assert "18/21" in llms.text

    llms_full = api_client.get("/llms-full.txt")
    assert llms_full.status_code == 200
    assert "mcpServers" in llms_full.text
    assert "heuristic_approx" in llms_full.text

    agent = api_client.get("/.well-known/agent.json")
    assert agent.status_code == 200
    card = agent.json()
    assert card["verification"]["allLocksVerified"] is True
    assert len(card["skills"]) >= 6
    assert card["capabilities"]["mcpStreamableHttp"].endswith("/mcp")

    oa = api_client.get("/.well-known/openapi.json")
    assert oa.status_code == 200
    schema = oa.json()
    assert schema["openapi"].startswith("3.1")
    assert "/v1/forecast/{series_id}" in schema["paths"]
    assert "/v1/track-record" in schema["paths"]


def test_rest_atomic_endpoints_and_visual_url_resolution(api_client: TestClient) -> None:
    endpoints = [
        ("GET", "/v1/forecast/metr-50-nov", None),
        ("POST", "/v1/laws/kepler-newton/evaluate", {"params": {"a": 1.495978707e11, "M": 1.98841e30}}),
        ("GET", "/v1/entities/nvidia", None),
        ("GET", "/v1/causal/entropy?depth=1&direction=downstream", None),
        ("POST", "/v1/supply-halt", {"node_or_region": "Taiwan", "duration_months": 24}),
        ("GET", "/v1/catalysts?start_date=2027-01-01&end_date=2027-03-31", None),
        ("GET", "/v1/track-record", None),
    ]
    for method, url, payload in endpoints:
        resp = api_client.request(method, url, json=payload)
        assert resp.status_code == 200, f"{method} {url} -> {resp.status_code}: {resp.text}"
        body = resp.json()
        for key in ("result", "epistemic_status", "calibration", "sources", "visual_url"):
            assert key in body
        # Verify every visual_url resolves to a zero-JS HTML card!
        visual_path = body["visual_url"].replace("http://testserver", "")
        card_resp = api_client.get(visual_path)
        assert card_resp.status_code == 200, f"visual_url {visual_path} failed"
        assert "<script" not in card_resp.text.lower()
        assert body["epistemic_status"] in card_resp.text


def test_etag_304_and_static_web_views(api_client: TestClient) -> None:
    r1 = api_client.get("/data/register/2026-12.json")
    assert r1.status_code == 200
    etag = r1.headers["etag"]
    r2 = api_client.get("/data/register/2026-12.json", headers={"If-None-Match": etag})
    assert r2.status_code == 304

    sha = api_client.get("/data/register/2026-12.sha256")
    assert sha.status_code == 200
    assert "2026-12.json" in sha.text

    for view in ("/views/clocks/", "/views/six-months/", "/views/year/", "/views/why/"):
        vr = api_client.get(view)
        assert vr.status_code == 200
        assert "<html" in vr.text.lower()


def test_error_status_codes(api_client: TestClient) -> None:
    assert api_client.get("/v1/forecast/does-not-exist-xyz").status_code == 404
    assert api_client.get("/v1/entities/does-not-exist-xyz").status_code == 404
    assert api_client.get("/v1/causal/does-not-exist-xyz").status_code == 404
    assert api_client.get("/v1/supply-halt/does-not-exist-xyz").status_code == 404
    assert api_client.post("/v1/laws/kepler-newton/evaluate", json={"params": {"bad_param": 1}}).status_code == 422
    assert api_client.get("/v1/catalysts?start_date=not-a-date").status_code == 422
