"""Zero-Unity, single-load in-memory corpus store and cryptographic lock verifier.

Loads all why-2 empirical datasets and all 18 executable Python law era modules
once at startup so query latency stays well under 50ms. Works identically from:
  1. A full why-2 repository checkout (Assets/Resources/Data + Tools/), or
  2. A lightweight standalone package/Docker bundle (WHY_ORACLE_DATA_DIR or _bundle/).
"""
from __future__ import annotations

import hashlib
import importlib.util
import inspect
import json
import os
import sys
import threading
import time
from collections import defaultdict
from pathlib import Path
from typing import Any, Callable

from .shock import ChainShockSimulator

# Module-level cache for the 291 @law / @check / @curve functions so multiple
# OracleStore instantiations never double-register decorators in Tools/laws/core.py.
_LAW_REGISTRY_LOCK = threading.Lock()
_LAW_REGISTRY_CACHE: dict[str, Any] | None = None


def _is_hex64(value: str) -> bool:
    return len(value) == 64 and all(c in "0123456789abcdefABCDEF" for c in value)


def verify_manifest_file(manifest_path: Path) -> dict[str, Any]:
    """Verify every SHA-256 line in a LOCK or *.sha256 manifest without mutating anything."""
    if not manifest_path.exists():
        return {
            "manifest": str(manifest_path),
            "exists": False,
            "verified": False,
            "checked_files": 0,
            "missing_files": [],
            "mismatched_files": [],
            "hashes": {},
        }

    base_dir = manifest_path.parent
    checked = 0
    missing: list[str] = []
    mismatched: list[dict[str, str]] = []
    hashes: dict[str, str] = {}

    for raw_line in manifest_path.read_text(encoding="utf-8").splitlines():
        line = raw_line.strip()
        if not line or line.startswith("#"):
            continue
        parts = line.split()
        if len(parts) < 2:
            continue
        if _is_hex64(parts[0]):
            expected_hash = parts[0].lower()
            rel_name = line.split(None, 1)[1].strip().lstrip("*")
        elif _is_hex64(parts[-1]):
            expected_hash = parts[-1].lower()
            rel_name = line.rsplit(None, 1)[0].strip()
        else:
            continue

        target = base_dir / rel_name
        checked += 1
        hashes[rel_name] = expected_hash
        if not target.exists():
            missing.append(rel_name)
            continue
        actual = hashlib.sha256(target.read_bytes()).hexdigest().lower()
        if actual != expected_hash:
            mismatched.append({"file": rel_name, "expected": expected_hash, "actual": actual})

    return {
        "manifest": manifest_path.name,
        "path": str(manifest_path),
        "exists": True,
        "verified": checked > 0 and not missing and not mismatched,
        "checked_files": checked,
        "missing_files": missing,
        "mismatched_files": mismatched,
        "hashes": hashes,
    }


def _load_law_functions(laws_dir: Path) -> dict[str, Any]:
    """Load all 18 era Python modules once via Tools/laws/core.py and return callable registries."""
    global _LAW_REGISTRY_CACHE
    with _LAW_REGISTRY_LOCK:
        if _LAW_REGISTRY_CACHE is not None:
            return _LAW_REGISTRY_CACHE

        laws_dir_str = str(laws_dir)
        if laws_dir_str not in sys.path:
            sys.path.insert(0, laws_dir_str)

        import core as laws_core  # type: ignore[import-not-found]
        import plan as laws_plan  # type: ignore[import-not-found]

        loaded_eras: list[str] = []
        load_errors: dict[str, str] = {}

        if not laws_core.LAWS:
            for era, _, _, _ in laws_plan.ERAS:
                era_path = laws_dir / "eras" / f"{era}.py"
                if not era_path.exists():
                    load_errors[era] = f"missing {era_path}"
                    continue
                mod_name = "why_oracle_era_" + era.replace("-", "_")
                spec = importlib.util.spec_from_file_location(mod_name, era_path)
                if spec is None or spec.loader is None:
                    load_errors[era] = f"cannot create import spec for {era_path}"
                    continue
                mod = importlib.util.module_from_spec(spec)
                try:
                    spec.loader.exec_module(mod)
                    loaded_eras.append(era)
                except Exception as exc:  # noqa: BLE001
                    load_errors[era] = f"{type(exc).__name__}: {exc}"
        else:
            loaded_eras = [era for era, _, _, _ in laws_plan.ERAS]

        signatures: dict[str, list[dict[str, Any]]] = {}
        for lid, fn in laws_core.LAWS.items():
            sig = inspect.signature(fn)
            params_meta = []
            for p in sig.parameters.values():
                params_meta.append(
                    {
                        "name": p.name,
                        "required": p.default is inspect._empty
                        and p.kind not in (inspect.Parameter.VAR_POSITIONAL, inspect.Parameter.VAR_KEYWORD),
                        "default": None if p.default is inspect._empty else p.default,
                        "kind": p.kind.name.lower(),
                    }
                )
            signatures[lid] = params_meta

        _LAW_REGISTRY_CACHE = {
            "laws": dict(laws_core.LAWS),
            "checks": dict(laws_core.CHECKS),
            "curves": dict(laws_core.CURVES),
            "turns": dict(laws_core.TURNS),
            "signatures": signatures,
            "loaded_eras": loaded_eras,
            "load_errors": load_errors,
        }
        return _LAW_REGISTRY_CACHE


class OracleStore:
    """In-memory indexed store over all why-2 empirical datasets and executable law modules."""

    def __init__(self, root: Path | str | None = None):
        t0 = time.perf_counter()
        self.root = self._resolve_root(root)
        self.data_bundle_mode = (self.root / "data" / "graph" / "graph.json").exists()

        # Core JSON datasets
        self.graph = self._load_json("graph/graph.json", "Assets/Resources/Data/graph/graph.json")
        self.laws_data = self._load_json("laws/laws.json", "Assets/Resources/Data/laws/laws.json")
        self.today = self._load_json("laws/today.json", "Assets/Resources/Data/laws/today.json")
        self.clocks = self._load_optional_json("laws/clocks.json", "Assets/Resources/Data/laws/clocks.json") or {}
        self.months = self._load_json("frontier/months.json", "Assets/Resources/Data/frontier/months.json")
        self.said = self._load_json("frontier/said.json", "Assets/Resources/Data/frontier/said.json")
        self.future = self._load_json("frontier/future.json", "Assets/Resources/Data/frontier/future.json")
        self.chain = self._load_json("frontier/chain.json", "Assets/Resources/Data/frontier/chain.json")
        self.expert = self._load_json(
            "frontier/expert_predictions.json", "Assets/Resources/Data/frontier/expert_predictions.json"
        )
        self.predict = self._load_optional_json("frontier/predict.json", "Assets/Resources/Data/frontier/predict.json") or {
            "groups": [],
            "series": [],
        }
        self.year = self._load_optional_json("frontier/year.json", "Assets/Resources/Data/frontier/year.json") or {
            "lines": []
        }
        self.companies = self._load_optional_json(
            "frontier/companies.json", "Assets/Resources/Data/frontier/companies.json"
        ) or {"companies": []}

        # Locked registers and backtest artifacts
        self.register_2026_12_path = self._resolve_file(
            "register/2026-12.json", "Tools/frontier/predict/register/2026-12.json"
        )
        self.register_2026_12 = json.loads(self.register_2026_12_path.read_text(encoding="utf-8"))
        self.register_2026_12_sha256_path = self._resolve_file(
            "register/2026-12.sha256", "Tools/frontier/predict/register/2026-12.sha256"
        )
        outcomes_path = self.register_2026_12_path.parent / "outcomes.json"
        self.register_outcomes = (
            json.loads(outcomes_path.read_text(encoding="utf-8")) if outcomes_path.exists() else {}
        )

        self.today_forecasts = self._load_optional_json(
            "today/forecasts-2026-12.json", "Tools/laws/today/forecasts-2026-12.json"
        ) or {"forecasts": []}
        self.now_forecasts = self._load_optional_json(
            "now/forecasts-2027-06.json", "Tools/laws/now/forecasts-2027-06.json"
        ) or {"lines": {}, "questions": []}
        self.swarms_forecasts = self._load_optional_json(
            "swarms/forecasts-2027.json", "Tools/laws/swarms/forecasts-2027.json"
        ) or {"lines": {}, "questions": {}, "giants": {}}
        self.stops_backtest = self._load_optional_json(
            "stops/stops.json", "Tools/frontier/predict/stops/stops.json"
        ) or {}
        self.law_results = self._load_optional_json(
            "laws/results.json", "Tools/laws/results.json"
        ) or {"laws": {}}

        # Executable 291 Python laws
        laws_code_dir = self._resolve_laws_dir()
        registry = _load_law_functions(laws_code_dir)
        self.law_funcs: dict[str, Callable[..., Any]] = registry["laws"]
        self.law_checks: dict[str, Callable[[], Any]] = registry["checks"]
        self.law_curves: dict[str, Callable[..., Any]] = registry["curves"]
        self.law_turns: dict[str, dict[str, Any]] = registry["turns"]
        self.law_signatures: dict[str, list[dict[str, Any]]] = registry["signatures"]
        self.law_load_errors: dict[str, str] = registry["load_errors"]

        # Build fast lookup indices
        self._build_indices()

        # Verify cryptographic locks once at startup (also re-verifiable on demand)
        self.lock_checks = self.verify_all_locks()
        self.register_sha256 = hashlib.sha256(self.register_2026_12_path.read_bytes()).hexdigest()

        # Initialize pure-NumPy ChainShock simulator
        self.shock_sim = ChainShockSimulator.from_chain_json(self.chain, months=36)
        self.load_time_ms = round((time.perf_counter() - t0) * 1000.0, 2)

    @staticmethod
    def _resolve_root(root: Path | str | None) -> Path:
        if root is not None:
            return Path(root).resolve()
        env_dir = os.environ.get("WHY_ORACLE_DATA_DIR", "").strip()
        if env_dir:
            p = Path(env_dir).resolve()
            if p.exists():
                return p
        pkg_bundle = Path(__file__).resolve().parent / "_bundle"
        if (pkg_bundle / "data" / "graph" / "graph.json").exists():
            return pkg_bundle
        return Path(__file__).resolve().parents[2]

    def _resolve_file(self, bundle_rel: str, repo_rel: str) -> Path:
        p1 = self.root / "data" / bundle_rel
        if p1.exists():
            return p1
        p2 = self.root / repo_rel
        if p2.exists():
            return p2
        raise FileNotFoundError(f"Required why-2 data file not found at {p1} or {p2}")

    def _resolve_optional_file(self, bundle_rel: str, repo_rel: str) -> Path | None:
        p1 = self.root / "data" / bundle_rel
        if p1.exists():
            return p1
        p2 = self.root / repo_rel
        if p2.exists():
            return p2
        return None

    def _resolve_laws_dir(self) -> Path:
        for candidate in (
            self.root / "laws_code",
            self.root / "Tools" / "laws",
            Path(__file__).resolve().parents[1] / "laws",
        ):
            if (candidate / "core.py").exists() and (candidate / "eras").is_dir():
                return candidate
        raise FileNotFoundError("Could not locate Tools/laws/core.py and eras/*.py")

    def _load_json(self, bundle_rel: str, repo_rel: str) -> Any:
        return json.loads(self._resolve_file(bundle_rel, repo_rel).read_text(encoding="utf-8"))

    def _load_optional_json(self, bundle_rel: str, repo_rel: str) -> Any | None:
        p = self._resolve_optional_file(bundle_rel, repo_rel)
        if p is None:
            return None
        return json.loads(p.read_text(encoding="utf-8"))

    def _build_indices(self) -> None:
        # Graph nodes & typed directed links
        self.graph_nodes: dict[str, dict[str, Any]] = {n["id"]: n for n in self.graph.get("nodes", [])}
        self.graph_nodes_by_name: dict[str, str] = {}
        for n in self.graph.get("nodes", []):
            name = str(n.get("name", "")).strip().lower()
            if name and name not in self.graph_nodes_by_name:
                self.graph_nodes_by_name[name] = n["id"]

        self.graph_out_links: dict[str, list[dict[str, Any]]] = defaultdict(list)
        self.graph_in_links: dict[str, list[dict[str, Any]]] = defaultdict(list)
        for lk in self.graph.get("links", []):
            src = lk.get("from") or lk.get("source")
            dst = lk.get("to") or lk.get("target")
            if src and dst:
                edge = {
                    "from": src,
                    "to": dst,
                    "kind": lk.get("kind", "stands"),
                    "why": lk.get("why", ""),
                }
                self.graph_out_links[src].append(edge)
                self.graph_in_links[dst].append(edge)

        # Laws metadata
        self.laws_by_id: dict[str, dict[str, Any]] = {lw["id"]: lw for lw in self.laws_data.get("laws", [])}
        self.law_eras_by_id: dict[str, dict[str, Any]] = {e["id"]: e for e in self.laws_data.get("eras", [])}

        # Series across months, year, predict, swarms, and register
        self.months_lines: dict[str, dict[str, Any]] = {x["id"]: x for x in self.months.get("lines", [])}
        self.months_asks: dict[str, dict[str, Any]] = {x["id"]: x for x in self.months.get("asks", [])}
        self.months_dates: list[dict[str, Any]] = list(self.months.get("dates", []))
        self.year_lines: dict[str, dict[str, Any]] = {x["id"]: x for x in self.year.get("lines", [])}
        self.predict_groups: dict[str, dict[str, Any]] = {g["id"]: g for g in self.predict.get("groups", [])}
        self.predict_series: dict[str, dict[str, Any]] = {s["id"]: s for s in self.predict.get("series", [])}
        self.swarms_lines: dict[str, dict[str, Any]] = dict(self.swarms_forecasts.get("lines", {}))
        self.swarms_questions: dict[str, dict[str, Any]] = dict(self.swarms_forecasts.get("questions", {}))
        self.swarms_giants: dict[str, dict[str, Any]] = dict(self.swarms_forecasts.get("giants", {}))
        self.register_questions: dict[str, dict[str, Any]] = {
            q["id"]: q for q in self.register_2026_12.get("questions", [])
        }

        # Entities: firms (44), states (29), heads (83), companies (138), named graph nodes (73), said plates (835)
        self.today_firms: dict[str, dict[str, Any]] = {f["id"].lower(): f for f in self.today.get("firms", [])}
        self.today_states: dict[str, dict[str, Any]] = {s["id"].upper(): s for s in self.today.get("states", [])}
        self.today_heads: dict[str, dict[str, Any]] = {h["id"].lower(): h for h in self.today.get("heads", [])}
        self.today_heads_by_name: dict[str, dict[str, Any]] = {
            str(h.get("name", "")).lower(): h for h in self.today.get("heads", [])
        }
        self.companies_by_id: dict[str, dict[str, Any]] = {
            c["id"].lower(): c for c in self.companies.get("companies", [])
        }
        self.said_by_id: dict[str, dict[str, Any]] = {p["id"]: p for p in self.said.get("plates", [])}

        self.today_forecasts_by_entity: dict[str, list[dict[str, Any]]] = defaultdict(list)
        for item in self.today_forecasts.get("forecasts", []):
            keys = set()
            for field in ("firm", "state"):
                if item.get(field):
                    keys.add(str(item[field]).lower())
            if item.get("who"):
                keys.add(str(item["who"]).lower())
            prefix = str(item.get("id", "")).split(".", 1)[0].lower()
            if prefix:
                keys.add(prefix)
            for k in keys:
                self.today_forecasts_by_entity[k].append(item)

        # Chain nodes and zone mappings
        self.chain_nodes: dict[str, dict[str, Any]] = {n["id"].lower(): n for n in self.chain.get("nodes", [])}
        self.chain_idx_by_id: dict[str, int] = {
            n["id"].lower(): idx for idx, n in enumerate(self.chain.get("nodes", []))
        }
        self.chain_nodes_by_zone: dict[str, list[int]] = defaultdict(list)
        for idx, n in enumerate(self.chain.get("nodes", [])):
            z = str(n.get("zone", "")).upper()
            if z:
                self.chain_nodes_by_zone[z].append(idx)

        # Future macro events & lands
        self.future_events: dict[str, dict[str, Any]] = {e["id"].lower(): e for e in self.future.get("events", [])}
        self.future_lands: dict[str, dict[str, Any]] = {l["id"].upper(): l for l in self.future.get("lands", [])}

        # Expert predictions
        self.expert_by_id: dict[str, dict[str, Any]] = {
            p["id"]: p for p in self.expert.get("predictions", [])
        }

    def verify_all_locks(self) -> dict[str, dict[str, Any]]:
        """Cryptographically verify all pre-registered forecast registers and experiment LOCK files."""
        manifest_specs = [
            ("register_2026_12", "register/2026-12.sha256", "Tools/frontier/predict/register/2026-12.sha256"),
            ("now_h1_2027", "now/LOCK", "Tools/laws/now/LOCK"),
            ("today_2026_12", "today/LOCK", "Tools/laws/today/LOCK"),
            ("swarms_2027", "swarms/LOCK", "Tools/laws/swarms/LOCK"),
            ("clocks_backtest", "clock/LOCK", "Tools/laws/clock/LOCK"),
            ("year_ahead", "year/LOCK", "Tools/frontier/predict/year/LOCK"),
            ("stops_experiment", "stops/PLAN.sha256", "Tools/frontier/predict/stops/PLAN.sha256"),
        ]
        results: dict[str, dict[str, Any]] = {}
        for name, bundle_rel, repo_rel in manifest_specs:
            p = self._resolve_optional_file(bundle_rel, repo_rel)
            if p is not None:
                res = verify_manifest_file(p)
                # Keep relative paths clean in public API responses
                res.pop("path", None)
                results[name] = res
        return results

    def web_views_dir(self) -> Path | None:
        """Locate static Docs/theory web views (clocks/, six-months/, why/, year/)."""
        for candidate in (self.root / "views", self.root / "Docs" / "theory"):
            if (candidate / "clocks" / "index.html").exists():
                return candidate
        return None
