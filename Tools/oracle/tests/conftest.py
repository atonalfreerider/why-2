"""Shared pytest fixtures for the why-2 oracle test suite."""
from __future__ import annotations

import pytest
from fastapi.testclient import TestClient

from Tools.oracle import Why2Oracle
from Tools.oracle.api import create_app


@pytest.fixture(scope="session")
def oracle() -> Why2Oracle:
    return Why2Oracle(base_url="http://testserver")


@pytest.fixture(scope="session")
def api_client(oracle: Why2Oracle):
    app = create_app(oracle=oracle, mount_mcp=True)
    with TestClient(app) as client:
        yield client
