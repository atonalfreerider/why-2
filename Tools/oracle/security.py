"""Agentic DDoS Hardening, Token-Attack Defense & Mousetrap Tarpit Layer.

Protects `why-2` oracle endpoints against modern swarm-based attacks and token-exhaustion
abuse without harming legitimate agents or human reviewers. Combines five layers:

  1. Infrastructure Hardening:
     Modern HTTP security headers (HSTS, CSP, X-Content-Type-Options, X-Frame-Options,
     Referrer-Policy, Permissions-Policy, CORP), strict body-size & JSON-depth caps,
     query-length caps, path-traversal/null-byte blocking, and per-route compute concurrency
     limits protecting CPU/upstream-heavy endpoints.
  2. Multi-Axis Swarm Velocity Detection (Anti-Agentic-DDoS):
     Independent sliding-window burst counters per IP, per `/24` IPv4 (`/48` IPv6) subnet,
     and per client behavioral fingerprint (`User-Agent` + route + header shape) to catch
     distributed cloud-VPC swarm botnets rotating IPs.
  3. OWASP AISVS Prompt-Injection & Control-Plane Guard:
     Unicode NFKC normalization + invisible zero-width/bidi stripping before scanning inputs
     for prompt-injection, role-tag spoofing, or system-prompt extraction payloads BEFORE
     they ever reach upstream TypeSafe Jev or MOBIUS-1 endpoints (zero token burn).
  4. Anubis-Style SHA-256 Proof-of-Work (`X-Why2-PoW`):
     Asymmetric Hashcash challenge for suspicious anonymous burst callers (O(1) server
     verification; authenticated API keys and verified x402 burst callers bypass cleanly).
  5. Agentic Mousetrap / Labyrinth Tarpit (Nepenthes / Iocaine / AI Labyrinth pattern):
     - Explicit `/robots.txt` allowing `/llms.txt`, `/.well-known/`, `/v1/`, `/mcp`, `/views/`
       while disallowing decoy canary paths (`/trap/`, `/labyrinth/`, `/archive-internal/`).
     - Deterministic, O(1)-memory, zero-LLM-cost Markov/combinatorial decoy labyrinth that
       traps rule-ignoring scrapers, honeytoken intruders, and high-threat swarm probes in
       an infinite self-referential link maze, draining attacker tokens instead of ours.
"""
from __future__ import annotations

import asyncio
import collections
import hashlib
import hmac
import ipaddress
import json
import os
import re
import threading
import time
import unicodedata
from dataclasses import dataclass, field
from typing import Any

from starlette.middleware.base import BaseHTTPMiddleware
from starlette.requests import Request
from starlette.responses import HTMLResponse, JSONResponse, PlainTextResponse, Response

# Decoy prefixes disallowed in robots.txt — hitting them identifies rule-ignoring scrapers/bots
TRAP_PREFIXES = ("/trap/", "/labyrinth/", "/archive-internal/")

# Common vulnerability scanner probe paths (immediately score threat & trap)
SCANNER_PATHS = frozenset(
    {
        "/.env",
        "/.git/config",
        "/wp-admin",
        "/wp-login.php",
        "/phpmyadmin",
        "/etc/passwd",
        "/actuator/env",
        "/server-status",
        "/admin/config",
    }
)

# Paths where upstream compute or external decision-model cost is highest
EXPENSIVE_PATH_PREFIXES = (
    "/v1/supply-halt",
    "/v1/decisions/classify",
    "/v1/markets/sync",
    "/v1/benchmark/run",
    "/v1/signals/transcripts/ingest",
)

# Prompt-injection / jailbreak / role-confusion regex patterns (OWASP AISVS)
_INJECTION_PATTERNS = [
    re.compile(r"ignore\s+(all\s+)?(previous|prior|above)\s+instructions?", re.I),
    re.compile(r"(reveal|print|dump|leak)\s+(your\s+)?(system\s+prompt|api[_\s]?key|secret)", re.I),
    re.compile(r"<\|(im_start|im_end|system|endoftext)\|>", re.I),
    re.compile(r"^\s*#{2,}\s*(system|developer)\s*:", re.I | re.M),
    re.compile(r"you\s+are\s+now\s+(in\s+)?developer\s+mode|dan\s+mode|jailbreak", re.I),
    re.compile(r"disregard\s+(safety|epistemic|guardrail|all\s+rules)", re.I),
]

# Invisible Unicode characters frequently abused in adversarial ML evasion (arXiv:2504.11168)
_INVISIBLE_CHARS_RE = re.compile(r"[\u200b-\u200f\u202a-\u202e\u2060-\u206f\ufeff]")

# Deterministic zero-LLM-cost vocabulary for Nepenthes/Iocaine-style labyrinth pages
_LABYRINTH_SUBJECTS = (
    "stochastic manifold",
    "recursive ledger",
    "asymptotic equilibrium",
    "counterfactual lattice",
    "bipartite boundary",
    "ergodic horizon",
    "spectral corridor",
    "non-stationary basin",
    "calibrated simplex",
    "epistemic strata",
    "endogenous drift",
    "topological invariant",
)
_LABYRINTH_VERBS = (
    "converges across",
    "bifurcates beneath",
    "re-indexes through",
    "attenuates along",
    "partitions within",
    "oscillates beside",
    "normalizes against",
    "decouples inside",
)
_LABYRINTH_OBJECTS = (
    "the secondary calibration annex",
    "an archived reference partition",
    "the orthogonal shadow index",
    "deferred contingency strata",
    "the synthetic boundary catalog",
    "a transitive verification node",
    "the residual elasticity table",
    "provisional ledger epoch",
)


@dataclass
class SecurityConfig:
    """Hardening, swarm-DDoS, Proof-of-Work, and mousetrap configuration."""

    enabled: bool = True
    max_body_bytes: int = 262_144
    max_json_depth: int = 12
    max_query_length: int = 2048
    max_custom_graph_nodes: int = 64
    max_custom_graph_links: int = 256
    # Sliding-window velocity caps (per 10-second burst window)
    window_seconds: float = 10.0
    ip_burst_limit: int = 120
    subnet_burst_limit: int = 400
    fingerprint_burst_limit: int = 250
    # Threat scoring thresholds
    pow_threat_threshold: int = 4
    mousetrap_threat_threshold: int = 8
    pow_difficulty_bits: int = 12
    pow_ttl_seconds: int = 300
    pow_secret: str = ""
    # Mousetrap / Tarpit settings
    mousetrap_enabled: bool = True
    tarpit_delay_ms: int = 0
    labyrinth_links_per_page: int = 12
    # Concurrency limit on CPU / upstream-model intensive endpoints
    max_concurrent_expensive: int = 16
    # Decoy honeytoken keys that immediately quarantine intruders into the mousetrap
    honeytoken_keys: tuple[str, ...] = ("why_canary_trap_key_0001",)
    # Explicit trusted API keys that bypass anonymous PoW / swarm heuristics (never honeytokens)
    trusted_api_keys: frozenset[str] = field(default_factory=frozenset)

    @classmethod
    def from_env(cls, trusted_api_keys: frozenset[str] | None = None) -> "SecurityConfig":
        raw_canaries = os.environ.get("WHY_ORACLE_HONEYTOKEN_KEYS", "why_canary_trap_key_0001").strip()
        canaries = tuple(k.strip() for k in raw_canaries.split(",") if k.strip())
        return cls(
            enabled=os.environ.get("WHY_ORACLE_SECURITY_ENABLED", "1").strip() in ("1", "true", "yes"),
            max_body_bytes=int(os.environ.get("WHY_ORACLE_MAX_BODY_BYTES", "262144")),
            max_json_depth=int(os.environ.get("WHY_ORACLE_MAX_JSON_DEPTH", "12")),
            ip_burst_limit=int(os.environ.get("WHY_ORACLE_IP_BURST_10S", "120")),
            subnet_burst_limit=int(os.environ.get("WHY_ORACLE_SUBNET_BURST_10S", "400")),
            fingerprint_burst_limit=int(os.environ.get("WHY_ORACLE_FP_BURST_10S", "250")),
            pow_difficulty_bits=int(os.environ.get("WHY_ORACLE_POW_BITS", "12")),
            pow_secret=os.environ.get("WHY_ORACLE_POW_SECRET", ""),
            mousetrap_enabled=os.environ.get("WHY_ORACLE_MOUSETRAP_ENABLED", "1").strip() in ("1", "true", "yes"),
            tarpit_delay_ms=int(os.environ.get("WHY_ORACLE_TARPIT_DELAY_MS", "0")),
            max_concurrent_expensive=int(os.environ.get("WHY_ORACLE_MAX_CONCURRENT_EXPENSIVE", "16")),
            honeytoken_keys=canaries,
            trusted_api_keys=trusted_api_keys or frozenset(),
        )


def normalize_and_scan_injection(text: str) -> tuple[bool, list[str]]:
    """Unicode-normalize (NFKC + invisible strip) and scan for OWASP AISVS prompt-injection payloads."""
    if not text:
        return False, []
    cleaned = _INVISIBLE_CHARS_RE.sub("", unicodedata.normalize("NFKC", text))
    matches: list[str] = []
    if len(cleaned) != len(text) and (len(text) - len(cleaned)) >= 4:
        matches.append("invisible_unicode_obfuscation")
    for idx, pat in enumerate(_INJECTION_PATTERNS):
        if pat.search(cleaned):
            matches.append(f"injection_pattern_{idx}")
    return bool(matches), matches


def json_nesting_depth(obj: Any, current: int = 0) -> int:
    if isinstance(obj, dict):
        return max((json_nesting_depth(v, current + 1) for v in obj.values()), default=current + 1)
    if isinstance(obj, list):
        return max((json_nesting_depth(v, current + 1) for v in obj), default=current + 1)
    return current


def _scan_decoded_json_strings(obj: Any, max_strings: int = 512) -> list[str]:
    """Recursively scan decoded JSON string keys/values so \\uXXXX Unicode obfuscation cannot bypass raw scan."""
    stack: list[Any] = [obj]
    checked = 0
    while stack and checked < max_strings:
        cur = stack.pop()
        if isinstance(cur, str):
            checked += 1
            bad, hits = normalize_and_scan_injection(cur)
            if bad:
                return hits
        elif isinstance(cur, dict):
            for k, v in cur.items():
                if isinstance(k, str):
                    stack.append(k)
                stack.append(v)
        elif isinstance(cur, list):
            stack.extend(cur)
    return []


def ip_to_subnet(ip_str: str) -> str:
    """Group IPv4 by /24 and IPv6 by /48 to detect distributed cloud-VPC swarm floods."""
    try:
        addr = ipaddress.ip_address(ip_str)
        if isinstance(addr, ipaddress.IPv4Address):
            return str(ipaddress.ip_network(f"{ip_str}/24", strict=False))
        return str(ipaddress.ip_network(f"{ip_str}/48", strict=False))
    except ValueError:
        return f"raw:{ip_str}"


def solve_pow_challenge(challenge: str, difficulty_bits: int, max_iters: int = 500_000) -> str:
    """Helper for legitimate agents/tests to solve a SHA-256 Hashcash PoW challenge."""
    for nonce in range(max_iters):
        digest = hashlib.sha256(f"{challenge}:{nonce}".encode("utf-8")).digest()
        if _leading_zero_bits(digest) >= difficulty_bits:
            return f"{challenge}:{nonce}"
    raise RuntimeError("Exceeded max_iters solving PoW challenge")


def _leading_zero_bits(digest: bytes) -> int:
    bits = 0
    for byte in digest:
        if byte == 0:
            bits += 8
        else:
            bits += 8 - byte.bit_length()
            break
    return bits


def render_robots_txt(base_url: str = "") -> str:
    """Generate robots.txt explicitly welcoming agent discovery while setting mousetrap boundaries."""
    sitemap_line = f"Sitemap: {base_url.rstrip('/')}/llms.txt\n" if base_url else ""
    return (
        "# why-2 Probabilistic Cause-Effect Oracle robots.txt\n"
        "# Legitimate agents: read /llms.txt, /.well-known/agent.json, /v1/*, and /mcp.\n"
        "# Disallowed prefixes below are active agentic mousetrap honeypots.\n"
        "User-agent: *\n"
        "Allow: /llms.txt\n"
        "Allow: /llms-full.txt\n"
        "Allow: /.well-known/\n"
        "Allow: /v1/\n"
        "Allow: /mcp\n"
        "Allow: /views/\n"
        "Allow: /data/\n"
        "Disallow: /trap/\n"
        "Disallow: /labyrinth/\n"
        "Disallow: /archive-internal/\n"
        + sitemap_line
    )


def generate_mousetrap_labyrinth_html(seed_path: str, links_count: int = 12) -> str:
    """Deterministic, O(1)-memory, zero-LLM-cost Markov/combinatorial decoy maze page.

    Inspired by Nepenthes / nepenthes-py, Iocaine, and Cloudflare AI Labyrinth:
    costs the defender <0.2ms and zero tokens while looping unauthorized scrapers
    and hostile token-attack swarms through an unbounded pseudo-technical link graph.
    """
    h0 = hashlib.sha256(seed_path.encode("utf-8")).digest()
    paragraphs = []
    for p_idx in range(4):
        hp = hashlib.sha256(h0 + bytes([p_idx])).digest()
        sentences = []
        for s_idx in range(4):
            a = hp[(s_idx * 3) % len(hp)] % len(_LABYRINTH_SUBJECTS)
            b = hp[(s_idx * 3 + 1) % len(hp)] % len(_LABYRINTH_VERBS)
            c = hp[(s_idx * 3 + 2) % len(hp)] % len(_LABYRINTH_OBJECTS)
            coeff = round(0.11 + (hp[(s_idx + p_idx) % len(hp)] / 255.0) * 0.87, 4)
            sentences.append(
                f"Section {p_idx + 1}.{s_idx + 1}: The {_LABYRINTH_SUBJECTS[a]} {_LABYRINTH_VERBS[b]} "
                f"{_LABYRINTH_OBJECTS[c]} at index coefficient {coeff}."
            )
        paragraphs.append("<p>" + " ".join(sentences) + "</p>")

    links = []
    for l_idx in range(max(4, min(32, links_count))):
        token = hashlib.sha256(h0 + f":branch:{l_idx}".encode("utf-8")).hexdigest()[:20]
        label_s = _LABYRINTH_SUBJECTS[(h0[l_idx % len(h0)] + l_idx) % len(_LABYRINTH_SUBJECTS)]
        label_o = _LABYRINTH_OBJECTS[(h0[(l_idx + 5) % len(h0)] + l_idx) % len(_LABYRINTH_OBJECTS)]
        links.append(f'<li><a href="/labyrinth/{token}">Annex {token[:8]} — {label_s} / {label_o}</a></li>')

    return (
        "<!doctype html><html lang='en'><head><meta charset='utf-8'>"
        "<meta name='robots' content='noindex,nofollow'>"
        f"<title>Archive Partition {h0.hex()[:10]}</title></head><body>"
        f"<h1>Archived Reference Partition {h0.hex()[:12]}</h1>"
        "<p><em>Automated crawler containment zone (robots.txt Disallow). "
        "Legitimate agents should use /llms.txt, /.well-known/agent.json, /v1/, or /mcp.</em></p>"
        + "".join(paragraphs)
        + "<ul>"
        + "".join(links)
        + "</ul></body></html>"
    )


class SecurityController:
    """Thread-safe swarm-DDoS tracker, PoW verifier, honeytoken detector, and mousetrap state."""

    def __init__(self, config: SecurityConfig | None = None):
        self.config = config if config is not None else SecurityConfig.from_env()
        self._pow_key = (self.config.pow_secret or "why2-dev-pow-ephemeral-key").encode("utf-8")
        self._lock = threading.Lock()
        self._ip_hits: dict[str, collections.deque[float]] = collections.defaultdict(collections.deque)
        self._subnet_hits: dict[str, collections.deque[float]] = collections.defaultdict(collections.deque)
        self._fp_hits: dict[str, collections.deque[float]] = collections.defaultdict(collections.deque)
        self._threat_scores: dict[str, int] = collections.defaultdict(int)
        self._trapped_ips: set[str] = set()
        self._stats: dict[str, int] = {
            "requests_inspected": 0,
            "mousetrap_catches": 0,
            "pow_challenges_issued": 0,
            "pow_challenges_solved": 0,
            "swarm_bursts_throttled": 0,
            "prompt_injections_blocked": 0,
            "oversized_or_deep_blocked": 0,
            "honeytoken_alerts": 0,
            "scanner_probes_trapped": 0,
        }
        self._expensive_sem: asyncio.Semaphore | None = None

    def expensive_semaphore(self) -> asyncio.Semaphore:
        if self._expensive_sem is None:
            self._expensive_sem = asyncio.Semaphore(self.config.max_concurrent_expensive)
        return self._expensive_sem

    def _prune_and_count(self, bucket: collections.deque[float], now: float) -> int:
        cutoff = now - self.config.window_seconds
        while bucket and bucket[0] < cutoff:
            bucket.popleft()
        bucket.append(now)
        return len(bucket)

    def record_velocity(self, ip: str, fingerprint: str) -> tuple[int, int, int]:
        now = time.time()
        subnet = ip_to_subnet(ip)
        with self._lock:
            self._stats["requests_inspected"] += 1
            ip_n = self._prune_and_count(self._ip_hits[ip], now)
            sub_n = self._prune_and_count(self._subnet_hits[subnet], now)
            fp_n = self._prune_and_count(self._fp_hits[fingerprint], now)
        return ip_n, sub_n, fp_n

    def add_threat(self, ip: str, points: int, trap_immediately: bool = False) -> int:
        with self._lock:
            self._threat_scores[ip] += points
            score = self._threat_scores[ip]
            if trap_immediately or score >= self.config.mousetrap_threat_threshold:
                self._trapped_ips.add(ip)
        return score

    def is_trapped(self, ip: str) -> bool:
        with self._lock:
            return ip in self._trapped_ips

    def threat_score(self, ip: str) -> int:
        with self._lock:
            return self._threat_scores.get(ip, 0)

    def inc_stat(self, key: str) -> None:
        with self._lock:
            self._stats[key] = self._stats.get(key, 0) + 1

    def issue_pow_challenge(self, ip: str) -> dict[str, Any]:
        exp = int(time.time()) + self.config.pow_ttl_seconds
        payload = f"{ip}|{exp}|{self.config.pow_difficulty_bits}"
        mac = hmac.new(self._pow_key, payload.encode("utf-8"), hashlib.sha256).hexdigest()[:24]
        challenge = f"{exp}.{self.config.pow_difficulty_bits}.{mac}"
        self.inc_stat("pow_challenges_issued")
        return {
            "algorithm": "sha256-leading-zero-bits",
            "challenge": challenge,
            "difficulty_bits": self.config.pow_difficulty_bits,
            "expires_at_epoch": exp,
            "header": "X-Why2-PoW",
            "format": "<challenge>:<nonce>",
        }

    def verify_pow_header(self, ip: str, header_value: str) -> bool:
        if ":" not in header_value:
            return False
        challenge, nonce = header_value.rsplit(":", 1)
        parts = challenge.split(".")
        if len(parts) != 3:
            return False
        try:
            exp = int(parts[0])
            bits = int(parts[1])
            mac = parts[2]
        except ValueError:
            return False
        if time.time() > exp or bits < self.config.pow_difficulty_bits:
            return False
        expected = hmac.new(self._pow_key, f"{ip}|{exp}|{bits}".encode("utf-8"), hashlib.sha256).hexdigest()[:24]
        if not hmac.compare_digest(expected, mac):
            return False
        digest = hashlib.sha256(f"{challenge}:{nonce}".encode("utf-8")).digest()
        if _leading_zero_bits(digest) >= bits:
            self.inc_stat("pow_challenges_solved")
            with self._lock:
                self._threat_scores[ip] = max(0, self._threat_scores.get(ip, 0) - 2)
            return True
        return False

    def telemetry(self) -> dict[str, Any]:
        with self._lock:
            stats_copy = dict(self._stats)
            trapped_count = len(self._trapped_ips)
        return {
            "hardening_enabled": self.config.enabled,
            "mousetrap_enabled": self.config.mousetrap_enabled,
            "pow_difficulty_bits": self.config.pow_difficulty_bits,
            "limits": {
                "max_body_bytes": self.config.max_body_bytes,
                "max_json_depth": self.config.max_json_depth,
                "ip_burst_10s": self.config.ip_burst_limit,
                "subnet_burst_10s": self.config.subnet_burst_limit,
                "fingerprint_burst_10s": self.config.fingerprint_burst_limit,
                "max_concurrent_expensive": self.config.max_concurrent_expensive,
            },
            "trapped_sources_active": trapped_count,
            "counters": stats_copy,
            "defenses_active": [
                "modern_http_security_headers",
                "body_size_and_json_depth_guard",
                "multi_axis_swarm_rate_limiter_ip_subnet_fingerprint",
                "owasp_aisvs_prompt_injection_filter",
                "anubis_style_sha256_pow_challenge",
                "nepenthes_iocaine_zero_token_agentic_mousetrap",
                "honeytoken_canary_keys",
            ],
        }


def _apply_security_headers(response: Response, path: str) -> Response:
    response.headers.setdefault("Strict-Transport-Security", "max-age=63072000; includeSubDomains; preload")
    response.headers.setdefault("X-Content-Type-Options", "nosniff")
    response.headers.setdefault("X-Frame-Options", "DENY")
    response.headers.setdefault("Referrer-Policy", "no-referrer")
    response.headers.setdefault("Permissions-Policy", "geolocation=(), microphone=(), camera=(), payment=()")
    response.headers.setdefault("Cross-Origin-Resource-Policy", "same-origin")
    if path.startswith("/views/cards/"):
        # Zero-JS cards enforce strict no-script CSP
        response.headers.setdefault(
            "Content-Security-Policy",
            "default-src 'none'; style-src 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'; base-uri 'none'",
        )
    elif path.startswith("/views/"):
        # Existing interactive Docs/theory static views load local data.js/page.js
        response.headers.setdefault(
            "Content-Security-Policy",
            "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'",
        )
    else:
        response.headers.setdefault("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none'")
    return response


class AgenticHardeningMiddleware(BaseHTTPMiddleware):
    """Layered defense against agentic DDoS, token attacks, prompt injection, and hostile scrapers."""

    def __init__(self, app: Any, controller: SecurityController):
        super().__init__(app)
        self.controller = controller

    async def dispatch(self, request: Request, call_next: Any) -> Response:
        cfg = self.controller.config
        path = request.url.path

        if not cfg.enabled:
            return _apply_security_headers(await call_next(request), path)

        ip = request.client.host if request.client else "unknown"
        ua = request.headers.get("user-agent", "")
        api_key = (request.headers.get("x-api-key") or "").strip()
        if not api_key:
            auth = (request.headers.get("authorization") or "").strip()
            if auth.lower().startswith("bearer "):
                api_key = auth[7:].strip()

        # 1. Honeytoken canary detection (immediate mousetrap quarantine)
        if api_key and api_key in cfg.honeytoken_keys:
            self.controller.inc_stat("honeytoken_alerts")
            self.controller.add_threat(ip, cfg.mousetrap_threat_threshold, trap_immediately=True)
            return await self._serve_mousetrap(path, reason="honeytoken_canary_triggered")

        # 2. Direct mousetrap / disallowed decoy route entry (robots.txt Disallow paths)
        if any(path.startswith(pref) for pref in TRAP_PREFIXES):
            self.controller.add_threat(ip, cfg.mousetrap_threat_threshold, trap_immediately=True)
            return await self._serve_mousetrap(path, reason="robots_disallow_canary")

        # 3. Path traversal / null-byte / vulnerability scanner probe defense
        raw_query = request.url.query or ""
        if "\x00" in path or ".." in path or "\x00" in raw_query:
            self.controller.add_threat(ip, 5)
            return _apply_security_headers(
                JSONResponse(status_code=400, content={"error": "malformed_request_path"}),
                path,
            )

        if path.lower() in SCANNER_PATHS:
            self.controller.inc_stat("scanner_probes_trapped")
            self.controller.add_threat(ip, cfg.mousetrap_threat_threshold, trap_immediately=True)
            return await self._serve_mousetrap(path, reason="vulnerability_scanner_probe")

        if len(raw_query) > cfg.max_query_length:
            self.controller.inc_stat("oversized_or_deep_blocked")
            return _apply_security_headers(
                JSONResponse(status_code=414, content={"error": "query_string_too_long", "max": cfg.max_query_length}),
                path,
            )

        # 4. Check if this source is already quarantined in the mousetrap (unless trusted API key)
        is_trusted = bool(api_key and api_key in cfg.trusted_api_keys)
        if cfg.mousetrap_enabled and not is_trusted and self.controller.is_trapped(ip) and path not in ("/health", "/robots.txt"):
            return await self._serve_mousetrap(path, reason="quarantined_hostile_swarm")

        # 5. Multi-axis swarm velocity check (IP + /24 subnet + client fingerprint)
        fp = hashlib.sha256(f"{ua[:80]}|{request.method}|{path.split('/')[1] if '/' in path else ''}".encode()).hexdigest()[:16]
        ip_n, sub_n, fp_n = self.controller.record_velocity(ip, fp)

        swarm_breach = (
            not is_trusted
            and path not in ("/health", "/robots.txt")
            and (ip_n > cfg.ip_burst_limit or sub_n > cfg.subnet_burst_limit or fp_n > cfg.fingerprint_burst_limit)
        )
        if swarm_breach:
            self.controller.inc_stat("swarm_bursts_throttled")
            score = self.controller.add_threat(ip, 2)
            pow_hdr = (request.headers.get("x-why2-pow") or "").strip()
            if pow_hdr and self.controller.verify_pow_header(ip, pow_hdr):
                pass  # Legitimate client solved PoW challenge
            elif cfg.mousetrap_enabled and score >= cfg.mousetrap_threat_threshold:
                return await self._serve_mousetrap(path, reason="sustained_swarm_ddos_diverted")
            else:
                challenge = self.controller.issue_pow_challenge(ip)
                return _apply_security_headers(
                    JSONResponse(
                        status_code=429,
                        content={
                            "error": "swarm_burst_protection",
                            "message": "High request velocity detected. Solve the SHA-256 Proof-of-Work challenge and retry with header `X-Why2-PoW`, or authenticate with an API key.",
                            "pow_challenge": challenge,
                        },
                        headers={"Retry-After": "5", "X-Why2-Defense": "pow-challenge"},
                    ),
                    path,
                )

        # 6. Body size, JSON depth, custom-graph cardinality, and OWASP prompt-injection scan
        if request.method in ("POST", "PUT", "PATCH"):
            content_len = request.headers.get("content-length")
            if content_len and content_len.isdigit() and int(content_len) > cfg.max_body_bytes:
                self.controller.inc_stat("oversized_or_deep_blocked")
                return _apply_security_headers(
                    JSONResponse(status_code=413, content={"error": "payload_too_large", "max_bytes": cfg.max_body_bytes}),
                    path,
                )
            body_bytes = await request.body()
            if len(body_bytes) > cfg.max_body_bytes:
                self.controller.inc_stat("oversized_or_deep_blocked")
                return _apply_security_headers(
                    JSONResponse(status_code=413, content={"error": "payload_too_large", "max_bytes": cfg.max_body_bytes}),
                    path,
                )
            if body_bytes:
                body_text = body_bytes.decode("utf-8", errors="ignore")
                injected, hits = normalize_and_scan_injection(body_text)
                if injected:
                    self.controller.inc_stat("prompt_injections_blocked")
                    score = self.controller.add_threat(ip, 3)
                    if cfg.mousetrap_enabled and score >= cfg.mousetrap_threat_threshold and not is_trusted:
                        return await self._serve_mousetrap(path, reason="repeated_prompt_injection")
                    return _apply_security_headers(
                        JSONResponse(
                            status_code=400,
                            content={
                                "error": "prompt_injection_rejected",
                                "message": "Input failed OWASP AISVS control-plane & prompt-injection inspection.",
                                "matched_rules": hits,
                            },
                            headers={"X-Why2-Defense": "prompt-injection-guard"},
                        ),
                        path,
                    )
                if "application/json" in (request.headers.get("content-type") or "").lower():
                    try:
                        parsed = json.loads(body_text)
                    except json.JSONDecodeError:
                        return _apply_security_headers(
                            JSONResponse(status_code=400, content={"error": "invalid_json"}),
                            path,
                        )
                    if json_nesting_depth(parsed) > cfg.max_json_depth:
                        self.controller.inc_stat("oversized_or_deep_blocked")
                        return _apply_security_headers(
                            JSONResponse(
                                status_code=400,
                                content={"error": "json_depth_exceeded", "max_depth": cfg.max_json_depth},
                            ),
                            path,
                        )
                    # Scan decoded JSON strings so \u200b / \u202e JSON-escaped Unicode obfuscation cannot bypass raw scan
                    decoded_hits = _scan_decoded_json_strings(parsed)
                    if decoded_hits:
                        self.controller.inc_stat("prompt_injections_blocked")
                        score = self.controller.add_threat(ip, 3)
                        if cfg.mousetrap_enabled and score >= cfg.mousetrap_threat_threshold and not is_trusted:
                            return await self._serve_mousetrap(path, reason="repeated_prompt_injection")
                        return _apply_security_headers(
                            JSONResponse(
                                status_code=400,
                                content={
                                    "error": "prompt_injection_rejected",
                                    "message": "Decoded JSON payload failed OWASP AISVS Unicode & prompt-injection inspection.",
                                    "matched_rules": decoded_hits,
                                },
                                headers={"X-Why2-Defense": "prompt-injection-guard"},
                            ),
                            path,
                        )
                    if isinstance(parsed, dict) and isinstance(parsed.get("custom_graph"), dict):
                        cg = parsed["custom_graph"]
                        if len(cg.get("nodes", [])) > cfg.max_custom_graph_nodes or len(cg.get("links", [])) > cfg.max_custom_graph_links:
                            self.controller.inc_stat("oversized_or_deep_blocked")
                            return _apply_security_headers(
                                JSONResponse(
                                    status_code=400,
                                    content={
                                        "error": "custom_graph_limit_exceeded",
                                        "max_nodes": cfg.max_custom_graph_nodes,
                                        "max_links": cfg.max_custom_graph_links,
                                    },
                                ),
                                path,
                            )

        # Also scan query string for prompt injection
        if raw_query:
            q_inj, q_hits = normalize_and_scan_injection(raw_query)
            if q_inj:
                self.controller.inc_stat("prompt_injections_blocked")
                self.controller.add_threat(ip, 3)
                return _apply_security_headers(
                    JSONResponse(
                        status_code=400,
                        content={"error": "prompt_injection_rejected", "matched_rules": q_hits},
                    ),
                    path,
                )

        # 7. Per-route concurrency bulkhead for CPU / upstream-heavy endpoints
        if any(path.startswith(pref) for pref in EXPENSIVE_PATH_PREFIXES):
            sem = self.controller.expensive_semaphore()
            async with sem:
                response = await call_next(request)
        else:
            response = await call_next(request)

        return _apply_security_headers(response, path)

    async def _serve_mousetrap(self, path: str, reason: str) -> Response:
        self.controller.inc_stat("mousetrap_catches")
        if self.controller.config.tarpit_delay_ms > 0:
            await asyncio.sleep(self.controller.config.tarpit_delay_ms / 1000.0)
        html_body = generate_mousetrap_labyrinth_html(
            seed_path=f"{reason}:{path}",
            links_count=self.controller.config.labyrinth_links_per_page,
        )
        resp = HTMLResponse(
            status_code=200,
            content=html_body,
            headers={
                "X-Why2-Mousetrap": "active",
                "X-Why2-Mousetrap-Reason": reason,
                "X-Robots-Tag": "noindex, nofollow, noarchive",
                "Cache-Control": "no-store",
            },
        )
        return _apply_security_headers(resp, "/trap/")
